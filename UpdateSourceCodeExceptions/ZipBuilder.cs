using System;
using System.IO;
using System.IO.Compression;


namespace UpdateSourceCodeExceptions
{
    internal class ZipBuilder : IDisposable
    {
        private string? _rootDir;
        private string? _targetZipFile;

        private ZipArchive? _zipArchive;
        private bool _disposed = false;

        private string[]? _ignoredDirectoriesArray;

        //VisualStudio C#: "bin, obj, .git, .vs"

        public void Compress(string rootDir, string targetZipFile, string ignoredDirectories)
        {
            _zipArchive?.Dispose();

            if (!Directory.Exists(rootDir))
                throw new DirectoryNotFoundException($"Root Dir not exist. [{rootDir}]");

            _ignoredDirectoriesArray = ignoredDirectories.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (File.Exists(targetZipFile))
                File.Delete(targetZipFile);

            _rootDir = Path.GetFullPath(rootDir);
            _targetZipFile = Path.GetFullPath(targetZipFile);

            _zipArchive = ZipFile.Open(targetZipFile, ZipArchiveMode.Create);

            AddDirectory(rootDir);
        }

        private void AddDirectory(string currentDir)
        {
            // Add all files from the current Directory
            foreach (string fileName in Directory.GetFiles(currentDir))
            {
                string entryName = Path.GetRelativePath(_rootDir!, fileName);

                //ignore if the file found is the working ZIP file
                if (!fileName.Equals(_targetZipFile, StringComparison.OrdinalIgnoreCase))
                    _zipArchive!.CreateEntryFromFile(fileName, entryName, CompressionLevel.SmallestSize);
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
