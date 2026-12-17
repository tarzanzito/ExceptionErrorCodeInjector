using System;
using System.Collections.Generic;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    internal readonly record struct ArgumentsData(string ProjectDir, string ErrorCodePattern);

    //Like

    //internal readonly struct ArgumentsData
    //{
    //    public string ProjectDir { get; }
    //    //public string ProjectDir { get; init; } //init é ignorado numa struct se nao for readonly!!
    //    public string ErrorCodePattern { get; }
    //    //public string ErrorCodePattern { get; init; } //init é ignorado numa struct se nao for readonly!!
    //
    //    public ParametersData(string projectFolder, string errorCodePattern)
    //    {
    //        ProjectDir = projectFolder;
    //        ErrorCodePattern = errorCodePattern;
    //    }

}
