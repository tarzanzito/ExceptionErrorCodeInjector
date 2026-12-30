using System.IO;
using System.Text;

namespace ExceptionErrorCodeInjector
{
    internal sealed class SourceCodeFileData
    {
        #region Public Properties

        public FileInfo FileInfo { get; init; }
        public Encoding Encoding { get; init; }
        public string Content { get; init; }

        #endregion

        #region Public Constructors

        public SourceCodeFileData(FileInfo fileInfo, Encoding encoding, string content)
        {
            FileInfo = fileInfo;
            Encoding = encoding;
            Content = content;
        }

        #endregion
    }
}
