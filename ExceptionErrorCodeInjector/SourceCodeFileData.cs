using System;
using System.IO;
using System.Text;

namespace ExceptionErrorCodeInjector
{
    //Operation: "clean up the 'functional paradigm' and the bad ideas of 'Mads Torgersen'"
    //record: I'm not interested
    //expression-bodied property '=>': I'm not interested

    internal sealed class SourceCodeFileData
    {
        public FileInfo FileInfo { get; init; }
        public Encoding Encoding { get; init; }
        public string Content { get; init; }

        public SourceCodeFileData(FileInfo fileInfo, Encoding encoding, string content)
        {
            FileInfo = fileInfo;
            Encoding = encoding;
            Content = content;
        }
    }
}
