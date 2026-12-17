using System;
using System.Collections.Generic;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    internal sealed class SourceStatisticsResult
    {
        public string SourceFileName { get; init; } = string.Empty;
        public List<string> CodeAdded { get; } = new();
        public List<string> CodeReplaced { get; } = new();
        public List<string> CodeRemoved { get; } = new();

        public SourceStatisticsResult(string sourceFileName)
        {
            SourceFileName = sourceFileName;
        }
    }
}
