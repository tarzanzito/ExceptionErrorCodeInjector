using System;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace UpdateSourceCodeExceptions
{
    internal sealed class ErrorCodeSyntaxRewriter : CSharpSyntaxRewriter
    {
        #region Private Fields

        private readonly IErrorCodeProvider _errorCodeProvider;
        private ExceptionErrorCodeRewriterStatistics? _rewriterStatistics;

        #endregion

        #region Public Properties

        public bool HasChanges
        {
            get
            {
                if (_rewriterStatistics is null)
                    return false;

                return _rewriterStatistics.HasChanges;
            }
        }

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
            _rewriterStatistics = new();

            string shortFileName = Path.GetRelativePath(rootDir, fullFileName);

            if (string.IsNullOrEmpty(sourceCodeContent))
                return new ExceptionErrorCodeRewriterResult(shortFileName, fullFileName, _rewriterStatistics, string.Empty);

            //core - Ini
            SyntaxTree tree = CSharpSyntaxTree.ParseText(sourceCodeContent);
            SyntaxNode root = tree.GetRoot();
            SyntaxNode? newRoot = Visit(root); //note: this start process
            //core - End

            string newContent = string.Empty;

            //if (newRoot == null || ReferenceEquals(root, newRoot)) //Has changes
            if (HasChanges)
                newContent = newRoot.ToFullString();

            return new ExceptionErrorCodeRewriterResult(shortFileName, fullFileName, _rewriterStatistics, newContent);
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
                var updatedCreation = RewriteObjectCreation(node, creation);
                return node.WithExpression(updatedCreation);
            }

            return base.VisitThrowStatement(node);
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
        }

        #endregion

        #region Private Methods

        private BaseObjectCreationExpressionSyntax RewriteObjectCreation(
            SyntaxNode parentThrowNode,
            BaseObjectCreationExpressionSyntax creation)
        {
            if (creation == null)
                throw new ArgumentNullException(nameof(creation), "Object 'creation' syntax node cannot be null.");

            int lineNumber = parentThrowNode.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            string parentExpr = parentThrowNode.ToFullString();
            string newErrorCode;

            // Case 1: Empty constructor -> throw new(); or throw new Exception();
            if (creation.ArgumentList == null || creation.ArgumentList.Arguments.Count == 0)
            {
                newErrorCode = _errorCodeProvider.Generate();

                ExpressionSyntax newExpression = SyntaxFactory.ParseExpression($"\"{newErrorCode}\"");
                ArgumentSyntax newArg = SyntaxFactory.Argument(newExpression);
                ArgumentListSyntax newArgList = SyntaxFactory.ArgumentList(
                    SyntaxFactory.SingletonSeparatedList(newArg));

                //Statistics
                string newExpr = newExpression.ToFullString();
                //string creationExpr = creation.ToFullString();
                StatisticsAddUpdated(lineNumber, parentExpr, newErrorCode, string.Empty, newExpr);

                return creation.WithArgumentList(newArgList);
            }

            SeparatedSyntaxList<ArgumentSyntax> args = creation.ArgumentList.Arguments;
            ArgumentSyntax firstArg = args[0];
            string exprText = firstArg.Expression.ToFullString();

            // Case 2: Already has a valid code -> do nothing
            if (_errorCodeProvider.IsMatch(exprText))
            {
                //Statistics
                StatisticsAddSkipped(lineNumber, parentExpr);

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

            //Statistics
            StatisticsAddUpdated(lineNumber, parentExpr, newErrorCode, exprText, updatedExprText);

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

        private void StatisticsAddUpdated(int lineNumber, string exprTextParent, string errorCode, string exprTextBefore, string exprTextAfter)
        {
            ArgumentNullException.ThrowIfNull(_rewriterStatistics);
            _rewriterStatistics.AddUpdated(lineNumber, exprTextParent, errorCode, exprTextBefore, exprTextAfter);

        }
        
        private void StatisticsAddSkipped(int lineNumber, string exprTextParent)
        {
            ArgumentNullException.ThrowIfNull(_rewriterStatistics);
            _rewriterStatistics.AddSkipped(lineNumber, exprTextParent);
        }

        #endregion
    }
}
