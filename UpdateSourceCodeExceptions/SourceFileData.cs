using System;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    internal readonly record struct SourceFileData(string FileName, Encoding Encoding, String Content);
    //internal readonly record struct SourceFileData(string FileName, Encoding Encoding, StringBuilder StringBuilder);

    //Like

    //internal  readonly struct SourceFileData
    //{
    //    public string FileName { get; }
    //    //public string FileName { get; init; }  //init é ignorado numa struct se nao for readonly!!
    //    public StringBuilder StringBuilder { get; }
    //    //public StringBuilder StringBuilder { get; init; }  //init é ignorado numa struct se nao readonly !!
    //    public Encoding Encoding { get; }
    //    //public Encoding Encoding { get; init; }  //init é ignorado numa struct se nao for readonly!!
    //
    //    public SourceData(string fileName, Encoding encoding, StringBuilder stringBuilder)
    //    {
    //        FileName = fileName;
    //        StringBuilder = stringBuilder;
    //        Encoding = encoding;
    //    }
    //}
}
