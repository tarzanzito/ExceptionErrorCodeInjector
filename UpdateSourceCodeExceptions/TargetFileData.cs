using System;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    //Operation: "clean up the 'functional paradigm' and the bad ideas of 'Mads Torgersen'"
    //record: I'm not interested
    //expression-bodied property '=>': I'm not interested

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
