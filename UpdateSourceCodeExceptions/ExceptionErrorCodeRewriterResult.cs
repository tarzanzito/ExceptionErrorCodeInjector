using System;

namespace UpdateSourceCodeExceptions
{
    //Operation: "clean up the 'functional paradigm' and the bad ideas of 'Mads Torgersen'"
    //record: I'm not interested
    //expression-bodied property '=>': I'm not interested

    internal sealed class ExceptionErrorCodeRewriterResult
    {
        #region Public Fields

        public string ShortFileName { get; init; }
        public string FullFileName { get; init; }
        public ExceptionErrorCodeRewriterStatistics Statistics { get; init; }
        public string ContentFiletResult { get; init; }
        public bool HasChanges
        {
            get { return (Statistics.UpdatedCount > 0); }
        }

        #endregion

        #region Consructors

        public ExceptionErrorCodeRewriterResult(string shortFileName, string fullFileName, ExceptionErrorCodeRewriterStatistics statistics, string contentFileResult)
        {
            ShortFileName = shortFileName;
            FullFileName = fullFileName;
            Statistics = statistics;
            ContentFiletResult = contentFileResult;
        }

        #endregion
    }
}
