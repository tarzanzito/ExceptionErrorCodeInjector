using System;
using System.IO;

namespace UpdateSourceCodeExceptions
{
    //Negotiated with Gemini AI

    internal sealed class CommandLineOptions
    {
        public DirectoryInfo RootFolder { get; init; }
        public string CodePattern { get; init; }
        public bool BackupFiles { get; init; }
        public bool BackupZip { get; init; }
        public FileInfo? BackupZipFile { get; init; }
        public FileInfo? StatisticsFile { get; init; }
        public bool OutputStatistics { get; init; }

        public CommandLineOptions(DirectoryInfo rootFolder, string codePattern, bool backupFiles, FileInfo? backupZipFile, FileInfo? statisticsFile)
        {
            if (rootFolder == null)
                throw new ArgumentNullException("'ProjectFolder' is null.");

            if (!rootFolder.Exists)
                throw new DirectoryNotFoundException($"Folder does not exist: [{rootFolder.FullName}]");

            if (backupZipFile != null)
            {
                DirectoryInfo? zipDirectory = backupZipFile.Directory;
                if (zipDirectory == null || !zipDirectory.Exists)
                    throw new DirectoryNotFoundException($"Destination folder for ZIP file does not exist: [{backupZipFile.FullName}");
            }

            RootFolder = rootFolder;
            CodePattern = codePattern;
            BackupFiles = backupFiles;
            BackupZipFile = backupZipFile;
            StatisticsFile = statisticsFile;

            BackupZip = backupZipFile != null;
            OutputStatistics = StatisticsFile != null;
        }
    }
}
