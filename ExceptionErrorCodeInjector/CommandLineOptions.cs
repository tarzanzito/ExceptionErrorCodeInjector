using System;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace ExceptionErrorCodeInjector
{
    //Negotiated with Gemini AI

    internal sealed class CommandLineOptions
    {
        #region Public Properties

        public DirectoryInfo RootDirectory { get; init; }
        public string CodePattern { get; init; }
        public string[] IgnoredDirectories { get; init; }
        public bool BackupFiles
        {
            get => field && !DryRun;
            init;
        }
        public bool BackupZip => !DryRun && BackupZipFile != null;
        public FileInfo? BackupZipFile
        {
            get => !DryRun ? field : null;
            init;
        }
        public bool OutputStatistics => StatisticsFile != null;
        public FileInfo? StatisticsFile { get; init; }
        public bool DryRun { get; init; }

        #endregion
        
        #region Constructors
        
        public CommandLineOptions(DirectoryInfo rootDirectory, string codePattern,
            string[] ignoredDirectories, bool backupFiles, FileInfo? backupZipFile,
            FileInfo? statisticsFile, bool dryRun)
        {
            RootDirectory = rootDirectory;
            CodePattern = codePattern;
            IgnoredDirectories = ignoredDirectories;
            BackupFiles = backupFiles;
            BackupZipFile = backupZipFile;
            StatisticsFile = statisticsFile;
            DryRun = dryRun;
        }

        #endregion

    }
}
