using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    //Operation "Clean Up Mads Torgersen"
    //internal record ExceptionErrorCodeRewriterStatistics(List<string> CodeAdded, List<string> CodeReplaced, List<string> CodeRemoved)

    internal sealed class ExceptionErrorCodeRewriterStatisticElement
    {
        public string ExpressionTextParent { get; init; }
        public bool Updated { get; init; }
        public string ErrorCode { get; init; }
        public string ExpressionTextBefore { get; init; } 
        public string ExpressionTextAfter { get; init; }

        public ExceptionErrorCodeRewriterStatisticElement(string expressionTextParent, bool updated, string errorCode, string expressionTextBefore, string expressionTextAfter)
        {
            ExpressionTextParent = expressionTextParent;
            Updated = updated;
            ErrorCode = errorCode;
            ExpressionTextBefore = expressionTextBefore;
            ExpressionTextAfter = expressionTextAfter;
        }
    }

    internal sealed class ExceptionErrorCodeRewriterStatistics
    {
        public Dictionary<int, ExceptionErrorCodeRewriterStatisticElement> Dictionary { get; } = new();
        public int UpdatedCount { get; private set; }
        public int SkippedCount { get; private set; }
        public void AddUpdated(int lineNumber, string exprTextParent, string errorCode, string exprTextBefore, string exprTextAfter)
        {
            ExceptionErrorCodeRewriterStatisticElement element = new(exprTextParent,true, errorCode, exprTextBefore, exprTextAfter);
            Dictionary.Add(lineNumber, element);
            UpdatedCount++;
        }
        public void AddSkipped(int lineNumber, string exprTextTextParent)
        {
            ExceptionErrorCodeRewriterStatisticElement element = new(exprTextTextParent, false, string.Empty, string.Empty, string.Empty);
            Dictionary.Add(lineNumber, element);
            SkippedCount++;
        }
        //public bool HasChanges => UpdatedCount > 0; //expression-bodied property)
        public bool HasChanges { get { return (UpdatedCount > 0); } }
    }
}
