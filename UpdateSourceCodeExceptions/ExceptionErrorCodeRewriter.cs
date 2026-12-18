using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.IO;

namespace UpdateSourceCodeExceptions
{
    internal sealed class ErrorCodeSyntaxRewriter : CSharpSyntaxRewriter
    {
        #region Private Fields

        private readonly IErrorCodeProvider _errorCodeProvider;
        private ExceptionErrorCodeRewriterStatistics? _rewriterStatistics;

        #endregion

        #region Constructors

        public ErrorCodeSyntaxRewriter(IErrorCodeProvider errorCodeProvider)
        {
            _errorCodeProvider = errorCodeProvider;
        }

        #endregion

        #region Public Methods

  
        public ExceptionErrorCodeRewriterResult Process(string fullFileName, string sourceCodeContent)
        {
            return Process(fullFileName, string.Empty, sourceCodeContent);
        }

        public ExceptionErrorCodeRewriterResult Process(string fullFileName, string rootDir, string sourceCodeContent)
        {
            string shortFileName = Path.GetRelativePath(rootDir, fullFileName);

            _rewriterStatistics = new();

            if (string.IsNullOrEmpty(sourceCodeContent))
                return new ExceptionErrorCodeRewriterResult(shortFileName, fullFileName, _rewriterStatistics, string.Empty);

            //core - Ini
            SyntaxTree tree = CSharpSyntaxTree.ParseText(sourceCodeContent);
            SyntaxNode root = tree.GetRoot();
            SyntaxNode? newRoot = Visit(root); //this start process
            //core - End

            //_rewriterStatistics.HasChanges
            //if (newRoot == null || !_sourceStatisticsResult.HasChanges)
            if (newRoot == null || ReferenceEquals(root, newRoot)) //aqui posso mudar pelas estatisticas
                return new ExceptionErrorCodeRewriterResult(shortFileName, fullFileName, _rewriterStatistics, String.Empty);

            return new ExceptionErrorCodeRewriterResult(shortFileName, fullFileName, _rewriterStatistics, newRoot.ToFullString());
        }

        #endregion

        #region Overrides Methods

        // Handles standard statements: throw new Exception("...");
        public override SyntaxNode? VisitThrowStatement(ThrowStatementSyntax node)
        {
            try
            {
#if DEBUG
                Console.WriteLine($"NodeFull={node.ToFullString()}");
                Console.WriteLine($"Node    ={node.ToString()}");
#endif
                if (node.Expression is BaseObjectCreationExpressionSyntax creation)
                {
                    var updatedCreation = RewriteObjectCreation(node, creation);
                    return node.WithExpression(updatedCreation);
                }

                return base.VisitThrowStatement(node);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        // Handles inline expressions: x ?? throw new Exception("...");
        public override SyntaxNode? VisitThrowExpression(ThrowExpressionSyntax node)
        {
            try
            {
#if DEBUG
                Console.WriteLine($"NodeFull={node.ToFullString()}");
                Console.WriteLine($"Node    ={node.ToString()}");
#endif

                if (node.Expression is BaseObjectCreationExpressionSyntax creation)
                {
                    var updatedCreation = RewriteObjectCreation(node, creation);
                    return node.WithExpression(updatedCreation);
                }

                return base.VisitThrowExpression(node);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }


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

        private BaseObjectCreationExpressionSyntax RewriteObjectCreation(
     SyntaxNode parentThrowNode,
     BaseObjectCreationExpressionSyntax creation)
        {
            try { 

            if (creation == null)
                throw new ArgumentNullException(nameof(creation), "Object 'creation' syntax node cannot be null.");

                int lineNumber = parentThrowNode.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                string parentExpr = parentThrowNode.ToFullString();
                string newErrorCode = string.Empty;

            //novo ini
            //SeparatedSyntaxList <ArgumentSyntax> args = creation.ArgumentList.Arguments;

                //    if (creation.ArgumentList == null)
                //    {
                //        string aaaa = "";
                //    }
                //    if (creation.ArgumentList == null)
                //    { }

                //        ArgumentSyntax firstArg = args[0];//////////
                //string exprText = firstArg.Expression.ToFullString();
                //novo end

                // Case 1: Empty constructor -> throw new(); or throw new Exception();
            if (creation.ArgumentList == null || creation.ArgumentList.Arguments.Count == 0)
            {
                newErrorCode = _errorCodeProvider.Generate();

                ExpressionSyntax newExpression = SyntaxFactory.ParseExpression($"\"{newErrorCode}\"");
                ArgumentSyntax newArg = SyntaxFactory.Argument(newExpression);
                ArgumentListSyntax newArgList = SyntaxFactory.ArgumentList(
                    SyntaxFactory.SingletonSeparatedList(newArg));

                    //Statistics OK
                    string newExpr = newExpression.ToFullString();
                    //string creationExpr = creation.ToFullString();
                    _rewriterStatistics?.AddUpdated(lineNumber, parentExpr, newErrorCode, string.Empty, newExpr);

                    return creation.WithArgumentList(newArgList);
            }

            /////
            SeparatedSyntaxList<ArgumentSyntax> args = creation.ArgumentList.Arguments;
            ArgumentSyntax firstArg = args[0];
            string exprText = firstArg.Expression.ToFullString();
            ///

            // Case 2: Already has a valid code -> do nothing
            if (_errorCodeProvider.IsMatch(exprText))
            {
                //Statistics
                _rewriterStatistics?.AddSkipped(lineNumber, parentExpr);
                
                    return creation;
            }

            // Case 3: Has arguments without code -> prepend error code
            newErrorCode = _errorCodeProvider.Generate();
            string updatedExprText = PrependErrorCodeToExpression(exprText, newErrorCode);

            ExpressionSyntax updatedExpression = SyntaxFactory.ParseExpression(updatedExprText)
                .WithTriviaFrom(firstArg.Expression);

            ArgumentSyntax updatedFirstArg = firstArg.WithExpression(updatedExpression);
            SeparatedSyntaxList<ArgumentSyntax> updatedArgs = args.Replace(firstArg, updatedFirstArg);
            ArgumentListSyntax updatedArgList = creation.ArgumentList.WithArguments(updatedArgs);

             //Statistics OK
             _rewriterStatistics?.AddUpdated(lineNumber, parentExpr, newErrorCode, exprText, updatedExprText);

             return creation.WithArgumentList(updatedArgList);

        }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        //private BaseObjectCreationExpressionSyntax RewriteObjectCreationV1(BaseObjectCreationExpressionSyntax creation)
        //{
        //    if (creation == null)
        //        throw new ArgumentNullException(nameof(creation), "Object 'creation' syntax node cannot be null.");

        //    var args = creation.ArgumentList?.Arguments ?? default;

        //    string newErrorCode;
        //    // Case 1: Empty constructor -> throw new(); or throw new Exception();
        //    if (args.Count == 0)
        //    {
        //        newErrorCode = _errorCodeProvider.Generate();

        //        var newArg = SyntaxFactory.Argument(
        //            SyntaxFactory.ParseExpression($"\"{newErrorCode}\""));
        //        //_sourceStatisticsResult.add

        //        ArgumentListSyntax newArgList = SyntaxFactory.ArgumentList(
        //            SyntaxFactory.SingletonSeparatedList(newArg));

        //        return creation.WithArgumentList(newArgList);
        //    }

        //    var firstArg = args[0];
        //    string exprText = firstArg.Expression.ToFullString();

        //    if (_errorCodeProvider.IsMatch(exprText)) // Adjust to your validation method name
        //        return creation; // Already has a valid code -> do nothing and don't consume a new code

        //    newErrorCode = _errorCodeProvider.Generate();

        //    // Case 2: Has arguments -> modify only the first argument
        //    string updatedExprText = PrependErrorCodeToExpression(exprText, newErrorCode);
        //    var updatedExpression = SyntaxFactory.ParseExpression(updatedExprText)
        //        .WithTriviaFrom(firstArg.Expression);

        //    var updatedArgs = args.Replace(firstArg, firstArg.WithExpression(updatedExpression));
        //    var updatedArgList = creation.ArgumentList!.WithArguments(updatedArgs);

        //    return creation.WithArgumentList(updatedArgList);
        //}

        private static string PrependErrorCodeToExpression(string expression, string errorCode)
        {
            try { 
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
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return "null";
            }
        }

        #endregion
    }
}
