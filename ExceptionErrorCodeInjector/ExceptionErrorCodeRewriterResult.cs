using System;

namespace ExceptionErrorCodeInjector
{
    //Operation: "clean up the 'functional paradigm' and the bad ideas of 'Mads Torgersen'"
    //record: I'm not interested
    //expression-bodied property '=>': I'm not interested

    internal sealed class ExceptionErrorCodeRewriterResult
    {
        #region Public Properties

        public ExceptionErrorCodeRewriterStatistics Statistics { get; init; }
        public string ContentFiletResult { get; init; }

        public bool HasChanges
        {
            get { return Statistics.HasChanges; }
        }

        #endregion

        #region Consructors

        public ExceptionErrorCodeRewriterResult(ExceptionErrorCodeRewriterStatistics statistics, string contentFileResult)
        {
            Statistics = statistics;
            ContentFiletResult = contentFileResult;
        }

        #endregion
    }

}
