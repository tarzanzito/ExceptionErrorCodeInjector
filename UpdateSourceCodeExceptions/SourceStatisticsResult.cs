using System;
using System.Collections.Generic;
using System.Text;

namespace UpdateSourceCodeExceptions
{
   // private readonly record struct SourceResultStatistics(string SourceFile, List<string> CodeAdded, int MaxCount);
    internal struct SourceStatisticsResult
    {
        public string SourceFile { get; init; } = string.Empty;
        public List<string> CodeAdded { get; } = new();
        public List<string> CodeReplaced { get; } = new();
        public List<string> CodeRemoved { get; } = new();

        public SourceStatisticsResult(string sourceFile)
        {
            SourceFile = sourceFile;
        }
    }
}
