using System;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace ExceptionErrorCodeInjector
{
    //Negotiated with Gemini AI

    internal sealed class CommandLineOptions
    {
        private const string DefaultErrorCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";
        //or private const string DefaultErrorCodePattern = @"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] ";
        private static readonly string[] DefaultIgnoredDirectoriesSuffixes = ["bin", "obj", ".vs", ".git"];

        public DirectoryInfo RootDirectory { get; private set; }
        public string CodePattern { get; private set; }
        public string[] IgnoredDirectories { get; private set; }
        public bool BackupFiles { get; private set; }
        public bool BackupZip { get; private set; }
        public FileInfo? BackupZipFile { get; private set; }
        public bool OutputStatistics { get; private set; }
        public FileInfo? StatisticsFile { get; private set; }
        public bool DryRun { get; private set; }

        public CommandLineOptions(
            DirectoryInfo rootDirectory,
            string? codePattern,
            string? ignoredDirectories,
            bool backupFiles,
            FileInfo? backupZipFile,
            FileInfo? statisticsFile,
            bool dryRun)
        {
            RootDirectory = rootDirectory;
            CodePattern = string.Empty;
            IgnoredDirectories = [];
            BackupFiles = backupFiles && !dryRun;
            BackupZipFile = !dryRun ? backupZipFile : null;
            StatisticsFile = statisticsFile;
            DryRun = dryRun;

            OutputStatistics = StatisticsFile != null;
            BackupZip = backupZipFile != null && !dryRun;

            ValidateRootDirecory();
            ValidateCodePattern(codePattern);
            ValidateIgnoredDirectories(ignoredDirectories);
            ValidateBackupZipFile();
            ValidateStatisticsFile();
            ValidateDryRun();
        }

        private void ValidateRootDirecory()
        {
            if (RootDirectory == null)
                throw new ArgumentNullException("'Root Folder' is null.");

            if (!RootDirectory.Exists)
                throw new DirectoryNotFoundException($"Folder does not exist: [{RootDirectory.FullName}]");
        }

        private void ValidateCodePattern(string? codePattern)
        {
            if (codePattern == null)
                CodePattern = DefaultErrorCodePattern;
            else
                CodePattern = codePattern;

            _ = new Regex(CodePattern); //throw exceptions
        }

        private void ValidateIgnoredDirectories(string? ignoredDirectories)
        {
            if (ignoredDirectories == null)
                IgnoredDirectories = DefaultIgnoredDirectoriesSuffixes;
            else
                IgnoredDirectories = ignoredDirectories.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private void ValidateBackupZipFile()
        {
            if (BackupZipFile != null)
            {
                DirectoryInfo? zipDirectory = BackupZipFile.Directory;
                if (zipDirectory == null || !zipDirectory.Exists)
                    throw new DirectoryNotFoundException($"Destination folder for ZIP file does not exist: [{BackupZipFile.FullName}");
            }
        }

        private void ValidateStatisticsFile()
        {
            if (StatisticsFile != null)
            {
                DirectoryInfo? staDirectory = StatisticsFile.Directory;
                if (staDirectory == null || !staDirectory.Exists)
                    throw new DirectoryNotFoundException($"Destination folder for Statistics file does not exist: [{StatisticsFile.FullName}");
            }
        }

        private void ValidateDryRun()
        {
            if (DryRun)
            {
                if (StatisticsFile != null)
                    throw new DirectoryNotFoundException($"Run with option 'Dry Run' without Statistics file do not sence.");
            }
        }
    }
}
