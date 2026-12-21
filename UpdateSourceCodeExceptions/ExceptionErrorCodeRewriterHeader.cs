using System;

namespace UpdateSourceCodeExceptions
{
    //Operation: "clean up the 'functional paradigm' and the bad ideas of 'Mads Torgersen'"
    //record: I'm not interested
    //expression-bodied property '=>': I'm not interested

    internal class ExceptionErrorCodeRewriterHeader
    {
        #region Public Fields

        public string ShortFileName { get; init; }
        public string FullFileName { get; init; }
        public ExceptionErrorCodeRewriterStatistics Statistics { get; init; }

        public bool HasChanges
        {
            get { return Statistics.HasChanges; }
        }

        #endregion

        public ExceptionErrorCodeRewriterHeader(string shortFileName, string fullFileName, ExceptionErrorCodeRewriterStatistics statistics)
        {
            ShortFileName = shortFileName;
            FullFileName = fullFileName;
            Statistics = statistics;
        }

    }
}
