using System;
using System.Collections.Generic;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    internal readonly record struct ParametersData(string ProjectDir, string CodePattern);

    //Like

    //internal readonly struct ParametersData
    //{
    //    public string ProjectDir { get; }
    //    //public string ProjectDir { get; init; } //init é ignorado numa struct se nao for readonly!!
    //    public string CodePattern { get; }
    //    //public string CodePattern { get; init; } //init é ignorado numa struct se nao for readonly!!
    //
    //    public ParametersData(string projectFolder, string codePattern)
    //    {
    //        ProjectDir = projectFolder;
    //        CodePattern = codePattern;
    //    }

}
