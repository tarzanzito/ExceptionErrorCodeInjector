using System;
using System.Collections.Generic;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    //Operation "Clean Up Mads Torgersen"
    //internal readonly record struct ArgumentsData(string ProjectDir, string ErrorCodePattern);
    internal sealed class ArgumentsData
    {
        public string ProjectDir { get; init; }
        public string ErrorCodePattern { get; init; }

        public ArgumentsData(string projectFolder, string errorCodePattern)
        {
            ProjectDir = projectFolder;
            ErrorCodePattern = errorCodePattern;
        }
    }
}
