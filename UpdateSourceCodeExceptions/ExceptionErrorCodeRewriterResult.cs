using System;

namespace UpdateSourceCodeExceptions
{
    //Operation "Clean Up Mads Torgersen"
    //internal record SourceCodeResult( string ShortFileName, string FullFileName, SourceCodeStatistics Statistics, string ContentResult); 
    
    internal sealed class ExceptionErrorCodeRewriterResult
    {
        public string ShortFileName { get; init; }
        public string FullFileName { get; init; }
        public ExceptionErrorCodeRewriterStatistics Statistics { get; init; }
        public string ContentFiletResult { get; init; }

        public bool HasChanges
        {
            get { return (Statistics.UpdatedCount > 0); }
        }

        public ExceptionErrorCodeRewriterResult(string shortFileName, string fullFileName, ExceptionErrorCodeRewriterStatistics statistics, string contentFileResult)
        {
            ShortFileName = shortFileName;
            FullFileName = fullFileName;
            Statistics = statistics;
            ContentFiletResult = contentFileResult;
        }
    }
}
