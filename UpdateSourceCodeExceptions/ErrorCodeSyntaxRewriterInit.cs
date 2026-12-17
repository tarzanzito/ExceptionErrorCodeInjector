using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Runtime.Intrinsics.X86;

namespace UpdateSourceCodeExceptions
{
    internal sealed class SourceCodeResult2
    {
        public SourceStatisticsResult StatisticsResult { get; init; }
        public string ResultFile { get; init; } //= string.Empty;
     
        public SourceCodeResult2(SourceStatisticsResult statisticsResult, string resultFile)
        {
            StatisticsResult = statisticsResult;
            ResultFile = resultFile;
        }
    }

    internal sealed class ErrorCodeSyntaxRewriter2 : CSharpSyntaxRewriter
    {
        #region Private Fields

        private readonly IErrorCodeProvider _errorCodeProvider;
        private SourceStatisticsResult _sourceStatisticsResult;

        #endregion

        #region Constructors

        public ErrorCodeSyntaxRewriter2(IErrorCodeProvider errorCodeProvider)
        {
            _errorCodeProvider = errorCodeProvider;
            _sourceStatisticsResult = new(""); //TODO: isto é escusado
        }

        #endregion

        #region Public Methods

        public SourceCodeResult Process(string sourceFileName, string sourceCode)
        {
            _sourceStatisticsResult = new(sourceFileName);

            if (string.IsNullOrEmpty(sourceCode))
                return new SourceCodeResult(_sourceStatisticsResult, string.Empty); 

            _sourceStatisticsResult = new SourceStatisticsResult(sourceFileName);

            //core - Ini
            SyntaxTree tree = CSharpSyntaxTree.ParseText(sourceCode);
            SyntaxNode root = tree.GetRoot();
            SyntaxNode? newRoot = Visit(root); //start process
            //core - End

            if (newRoot == null || ReferenceEquals(root, newRoot)) //aqui posso mudar pelas estatisticas
                return new SourceCodeResult(_sourceStatisticsResult, String.Empty);

            return new SourceCodeResult(_sourceStatisticsResult, newRoot.ToFullString());
        }

        #endregion

        #region Overrides Methods

        // Handles standard statements: throw new Exception("...");
        public override SyntaxNode? VisitThrowStatement(ThrowStatementSyntax node)
        {
#if DEBUG
            Console.WriteLine($"NodeFull={node.ToFullString()}");
            Console.WriteLine($"Node    ={node.ToString()}");
#endif
            if (node.Expression is BaseObjectCreationExpressionSyntax creation)
            {
                var updatedCreation = RewriteObjectCreation(creation);
                return node.WithExpression(updatedCreation);
            }

            return base.VisitThrowStatement(node);
        }

        // Handles inline expressions: x ?? throw new Exception("...");
        public override SyntaxNode? VisitThrowExpression(ThrowExpressionSyntax node)
        {
#if DEBUG
            Console.WriteLine($"NodeFull={node.ToFullString()}");
            Console.WriteLine($"Node    ={node.ToString()}");
#endif

            if (node.Expression is BaseObjectCreationExpressionSyntax creation)
            {
                var updatedCreation = RewriteObjectCreation(creation);
                return node.WithExpression(updatedCreation);
            }

            return base.VisitThrowExpression(node);

            // 1.Operador Null - Coalescing(??)
            //Muito comum na validação de parâmetros ou valores nulos antes de atribuir a uma variável:
            // csharp
            //string connectionString = config.GetConnectionString("Default")
            //?? throw new InvalidOperationException("Connection string missing");

            //2.Operador Ternário(? :)
            //Quando o throw é um dos ramos de uma condição inline:
            //csharp
            //decimal discount = isVip
            //? 0.20m
            // : throw new UnauthorizedAccessException("User is not VIP");


           // 3.Expression - bodied members(=>)
           //Quando um método, propriedade ou construtor é escrito com => sem chavetas { }:
           //csharp
           // Em métodos de uma linha:
           // public void NotImplementedYet() => throw new NotImplementedException("Coming soon");
           // Em propriedades:
           //public string UserId => _userId ?? throw new InvalidOperationException("User not loaded");
        }

        #endregion

        #region Private Methods

        private BaseObjectCreationExpressionSyntax RewriteObjectCreation(BaseObjectCreationExpressionSyntax creation)
        {
            if (creation == null)
                throw new ArgumentNullException(nameof(creation), "Object 'creation' syntax node cannot be null.");

            var args = creation.ArgumentList?.Arguments ?? default;

            string newErrorCode;
            // Case 1: Empty constructor -> throw new(); or throw new Exception();
            if (args.Count == 0)
            {
                newErrorCode = _errorCodeProvider.Generate();

                var newArg = SyntaxFactory.Argument(
                    SyntaxFactory.ParseExpression($"\"{newErrorCode}\""));
                //_sourceStatisticsResult.add

                ArgumentListSyntax newArgList = SyntaxFactory.ArgumentList(
                    SyntaxFactory.SingletonSeparatedList(newArg));

                return creation.WithArgumentList(newArgList);
            }

            var firstArg = args[0];
            string exprText = firstArg.Expression.ToFullString();

            if (_errorCodeProvider.IsMatch(exprText)) // Adjust to your validation method name
                return creation; // Already has a valid code -> do nothing and don't consume a new code

            newErrorCode = _errorCodeProvider.Generate();

            // Case 2: Has arguments -> modify only the first argument
            string updatedExprText = PrependErrorCodeToExpression(exprText, newErrorCode);
            var updatedExpression = SyntaxFactory.ParseExpression(updatedExprText)
                .WithTriviaFrom(firstArg.Expression);

            var updatedArgs = args.Replace(firstArg, firstArg.WithExpression(updatedExpression));
            var updatedArgList = creation.ArgumentList!.WithArguments(updatedArgs);

            return creation.WithArgumentList(updatedArgList);
        }

        private static string PrependErrorCodeToExpression(string expression, string errorCode)
        {
            int quoteIndex = expression.IndexOf('"');

            // Case 1: No quotes (e.g., Function() or variable)
            if (quoteIndex == -1)
                return $"\"{errorCode}\" + {expression.TrimStart()}";

            // Case 2: Quote is at the beginning (only whitespace, '$', or '@' before it)
            string beforeQuote = expression.Substring(0, quoteIndex).Trim();
            if (beforeQuote == "" || beforeQuote == "$" || beforeQuote == "@" || beforeQuote == "$@" || beforeQuote == "@$")
                return expression.Insert(quoteIndex + 1, errorCode);

            // Case 3: Code appears before the first quote (e.g., Function() + "=Alfa")
            return $"\"{errorCode}\" + {expression.TrimStart()}";
        }

        #endregion
    }
}
