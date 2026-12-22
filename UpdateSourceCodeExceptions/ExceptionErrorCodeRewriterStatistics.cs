using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace UpdateSourceCodeExceptions
{
    //Operation: "clean up the 'functional paradigm' and the bad ideas of 'Mads Torgersen'"
    //record: I'm not interested
    //expression-bodied property '=>': I'm not interested

    internal sealed class ExceptionErrorCodeRewriterStatisticElement
    {
        #region Public Fields

        public string ExpressionTextParent { get; init; }
        public bool Updated { get; init; }
        public string ErrorCode { get; init; }
        public string ExpressionTextBefore { get; init; } 
        public string ExpressionTextAfter { get; init; }

        #endregion

        #region Public Constructors

        public ExceptionErrorCodeRewriterStatisticElement(string expressionTextParent, bool updated, string errorCode, string expressionTextBefore, string expressionTextAfter)
        {
            ExpressionTextParent = expressionTextParent;
            Updated = updated;
            ErrorCode = errorCode;
            ExpressionTextBefore = expressionTextBefore;
            ExpressionTextAfter = expressionTextAfter;
        }
        
        #endregion
    }

    internal sealed class ExceptionErrorCodeRewriterStatistics
    {
        #region Public Fields

        public string ShortFileName { get; init; }
        public string FullFileName { get; init; }

        //[JsonPropertyName("StatisticElements")]
        public Dictionary<int, ExceptionErrorCodeRewriterStatisticElement> StatisticDict { get; } = new();
        public int UpdatedCount { get; private set; }
        public int SkippedCount { get; private set; }

        public bool HasChanges
        {
            get { return (UpdatedCount > 0); }
        }

        #endregion

        #region Public Constructors

        public ExceptionErrorCodeRewriterStatistics(string shortFileName, string fullFileName)
        {
            ShortFileName = shortFileName;
            FullFileName = fullFileName;
        }

        #endregion

        #region Public Methods

        public void AddUpdated(int lineNumber, string exprTextParent, string errorCode, string exprTextBefore, string exprTextAfter)
        {
            ExceptionErrorCodeRewriterStatisticElement element = new(exprTextParent,true, errorCode, exprTextBefore, exprTextAfter);
            StatisticDict.Add(lineNumber, element);
            UpdatedCount++;
        }

        public void AddSkipped(int lineNumber, string exprTextTextParent)
        {
            ExceptionErrorCodeRewriterStatisticElement element = new(exprTextTextParent, false, string.Empty, string.Empty, string.Empty);
            StatisticDict.Add(lineNumber, element);
            SkippedCount++;
        }

        #endregion
    }
}
