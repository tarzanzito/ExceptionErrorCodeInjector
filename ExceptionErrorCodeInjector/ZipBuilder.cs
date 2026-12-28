using System;
using System.IO;
using System.IO.Compression;


namespace ExceptionErrorCodeInjector
{
    internal class ZipBuilder : IDisposable
    {
        private string? _rootDir;
        private string? _ZipFileName;
        private ZipArchive? _zipArchive;
        private bool _disposed = false;
        private string[]? _ignoredDirectoriesArray;

        //VisualStudio C#: "bin, obj, .git, .vs"

        public void Compress(DirectoryInfo projectFolder, FileInfo fileInfo, string[] ignoredDirectories)
        {
            _zipArchive?.Dispose();

            if (!projectFolder.Exists)
                throw new DirectoryNotFoundException($"'ProjectFolder' folder not exist. [{projectFolder.FullName}]");

            //_ignoredDirectoriesArray = ignoredDirectories.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            _ignoredDirectoriesArray = ignoredDirectories;

            if (fileInfo.Exists)
                fileInfo.Delete();

            _rootDir = projectFolder.FullName;
            _ZipFileName = fileInfo.FullName;

            _zipArchive = ZipFile.Open(fileInfo.FullName, ZipArchiveMode.Create);

            AddDirectory(_rootDir);
        }

        private void AddDirectory(string currentDir)
        {
            if (_zipArchive == null)
                throw new NullReferenceException($"'{nameof(_zipArchive)} is null.");
        
            // Add all files from the current Directory
            foreach (string fileName in Directory.GetFiles(currentDir))
            {
                string entryName = Path.GetRelativePath(_rootDir!, fileName);

                //ignore if the file found is the working ZIP file
                if (!fileName.Equals(_ZipFileName, StringComparison.OrdinalIgnoreCase))
                    _zipArchive.CreateEntryFromFile(fileName, entryName, CompressionLevel.SmallestSize);
            }

            // Cycle through all subDirectories
            foreach (string subDir in Directory.GetDirectories(currentDir))
            {
                string nameDir = Path.GetFileName(subDir);

                if (IgnoreDirectory(nameDir))
                    continue;

                AddDirectory(subDir);
            }
        }

        private bool IgnoreDirectory(string nameDir)
        {
            foreach (string ignored in _ignoredDirectoriesArray!)
            {
                if (nameDir.Equals(ignored, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
        
        public void Dispose()
        {
            if (!_disposed)
            {
                if (_zipArchive != null)
                {
                    _zipArchive.Dispose();
                    _zipArchive = null;
                }
                _disposed = true;
            }
        }
    }
}
