using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    //Operation: "clean up the 'functional paradigm' and the bad ideas of 'Mads Torgersen'"
    //record: I'm not interested
    //expression-bodied property '=>': I'm not interested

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
        public bool HasChanges { get { return (UpdatedCount > 0); } }
    }
}
