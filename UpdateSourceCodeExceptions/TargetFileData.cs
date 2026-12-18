using System;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    //Operation "Clean Up Mads Torgersen"
    //internal readonly record struct SourceFileData(string Name, Encoding Encoding, string Content);

    internal readonly struct TargetFileData
    {
        public string Name { get; }
        public Encoding Encoding { get; }
        public string Content { get; }

        public TargetFileData(string name, Encoding encoding, string content)
        {
            Name = name;
            Encoding = encoding;
            Content = content;
        }
    }
}
