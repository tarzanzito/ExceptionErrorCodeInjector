using System;
using System.Collections.Generic;
using System.Text;

namespace ExceptionErrorCodeInjector
{
    //Operation: "clean up the 'functional paradigm' and the bad ideas of 'Mads Torgersen'"
    //record: I'm not interested
    //expression-bodied property '=>': I'm not interested

    internal sealed class ExceptionErrorCodeRewriterStatisticElement
    {
        #region Public Properties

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
}
