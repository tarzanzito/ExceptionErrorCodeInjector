using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ExceptionErrorCodeInjector
{
    #region Exceptions class

    internal sealed class UsageCommandLineParserException(Exception inner) : Exception(inner.Message, inner);

    internal sealed class HelpCommandLineParserException() : Exception("Help was requested.");

    #endregion

    internal sealed class CommandLineOptions
    {
        #region Constantes

        //Read Note-03: REGEX ANCHORS (^ and $)" at ErrorCodeRegexProvider.cs
        private const string DefaultErrorCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-";
        private const string DefaultIgnoredDirectoriesSuffixes = "bin, obj, .vs, .git";

        private const string HelpLongOption = "--help";
        private const string HelpShortOption = "-h";
        private const string CodePatternLongOption = "--code-pattern";
        private const string CodePatternShortOption = "-p";
        private const string IgnoredFoldersLongOption = "--ignored-folders";
        private const string IgnoredFoldersShortOption = "-i";
        private const string BackupFilesLongOption = "--backup-files";
        private const string BackupFilesShortOption = "-f";
        private const string BackupZipLongOption = "--backup-zip-file";
        private const string BackupZipShortOption = "-z";
        private const string StatisticFileLongOption = "--statistic-file";
        private const string StatisticFileShortOption = "-s";
        private const string DryRunLongOption = "--dry-run";
        private const string DryRunShortOption = "-n";

        #endregion

        #region Public Properties

        public DirectoryInfo RootDirectory { get; }
        public string CodePattern { get; }
        public string[] IgnoredDirectories { get; }
        public bool BackupFiles
        {
            get => field && !DryRun;
        }
        public bool BackupZip
        {
            get => !DryRun && BackupZipFile != null;
        }

        public FileInfo? BackupZipFile
        {
            get => !DryRun ? field : null;
        }
        public bool OutputStatistics => StatisticsFile != null;
        public FileInfo? StatisticsFile { get; }
        public bool DryRun { get; }

        #endregion

        #region Private Fields

        private DirectoryInfo _rootDirectory;
        private string _codePattern;
        private string[] _ignoredDirectories;
        private bool _backupFiles = false;
        private FileInfo? _backupZipFile = null;
        private FileInfo? _statisticsFile = null;
        private bool _dryRun = false;

        #endregion

        #region Private Static Fields

        private static CommandLineOptions? _instance;

        #endregion

        #region Private Constructors

        private CommandLineOptions(string[] args)
        {
            Materialize(args);

            Validate();

            ArgumentNullException.ThrowIfNull(_rootDirectory);
            ArgumentNullException.ThrowIfNull(_codePattern);
            ArgumentNullException.ThrowIfNull(_ignoredDirectories);

            RootDirectory = _rootDirectory;
            CodePattern = _codePattern;
            IgnoredDirectories = _ignoredDirectories;
            BackupFiles = _backupFiles;
            BackupZipFile = _backupZipFile;
            StatisticsFile = _statisticsFile;
            DryRun = _dryRun;
        }

        #endregion

        #region Private Methods

        private void Materialize(string[] args)
        {
            try
            {
                if (args == null || args.Length == 0)
                    throw new ArgumentException("Arguments required.");

                //Help
                if (args.Length == 1 && IsHelpOption(args[0]))
                    throw new HelpCommandLineParserException();

                //Root Direcorty
                string rootDirectoryPath = args[0];

                if (string.IsNullOrWhiteSpace(rootDirectoryPath) || IsOption(rootDirectoryPath))
                    throw new ArgumentException("The first argument must be the path to 'RootFolder'.");

                _rootDirectory = new(Path.GetFullPath(rootDirectoryPath));

                string? codePatternTemp = null;
                string? ignoredDirsTemp = null;
                _backupFiles = false;
                _backupZipFile = null;
                _statisticsFile = null;
                _dryRun = false;

                for (int i = 1; i < args.Length; i++)
                {
                    string current = args[i];

                    //CodePattern
                    if (IsCodePatternOption(current))
                    {
                        if (i + 1 >= args.Length || IsOption(args[i + 1]))
                            throw new ArgumentException($"Missing pattern value after [{current}].");

                        i++;
                        codePatternTemp = args[i];

                        continue;
                    }

                    //IgnoredDirectories
                    if (IsIgnoredFoldersOption(current))
                    {
                        if (i + 1 >= args.Length || IsOption(args[i + 1]))
                            throw new ArgumentException($"Missing IgnoredFolders value after [{current}].");

                        i++;
                        ignoredDirsTemp = args[i];

                        continue;
                    }

                    //BackupFiles
                    if (IsBackupFilesOption(current))
                    {
                        _backupFiles = true;
                        continue;
                    }

                    //BackupZip
                    if (IsBackupZipOption(current))
                    {
                        if (i + 1 >= args.Length || IsOption(args[i + 1]))
                            throw new ArgumentException($"Missing fullFileName after [{current}].");

                        i++;
                        _backupZipFile = new FileInfo(Path.GetFullPath(args[i]));

                        continue;
                    }

                    if (IsStatisticFileOption(current))
                    {
                        if (i + 1 >= args.Length || IsOption(args[i + 1]))
                            throw new ArgumentException($"Missing fullFileName after [{current}].");

                        i++;
                        _statisticsFile = new FileInfo(Path.GetFullPath(args[i]));

                        continue;
                    }

                    //BackupFiles
                    if (IsDryRunOption(current))
                    {
                        _dryRun = true;
                        continue;
                    }

                    //Help
                    if (IsHelpOption(current))
                        throw new HelpCommandLineParserException();

                    throw new ArgumentException($"Unknown argument: [{current}]");
                }

                _codePattern = ResolveCodePattern(ignoredDirsTemp);
                _ignoredDirectories = ResolveIgnoreDirectories(ignoredDirsTemp);

            }
            catch (HelpCommandLineParserException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new UsageCommandLineParserException(ex);
            }
        }

        private void Validate()
        {
            ValidateRootDirectory(_rootDirectory);
            ValidateCodePattern(_codePattern);
            ValidateIgnoredDirectories(_ignoredDirectories);
            ValidateBackupZipFile(_backupZipFile);
            ValidateStatisticsFile(_statisticsFile);
            ValidateDryRun(_dryRun, _statisticsFile);
        }

        #endregion

        #region Public Static Methods

        public static CommandLineOptions GetInstance(string[] args)
        {
            if (_instance is null)
                _instance = new CommandLineOptions(args);

            return _instance;
        }

        public static void PrintUsage(string executableName)
        {
            Console.WriteLine("Usage:");
            Console.WriteLine(
                $"  {executableName} <rootFolder> " +
                $"[{CodePatternShortOption} | {CodePatternLongOption} <pattern>] " +
                $"[{IgnoredFoldersShortOption} | {IgnoredFoldersLongOption} <pattern>] " +
                $"[{BackupFilesShortOption} | {BackupFilesLongOption}] " +
                $"[{BackupZipShortOption} | {BackupZipLongOption} <fullFileName>] " +
                $"[{StatisticFileShortOption} | {StatisticFileLongOption} <fullFileName>]\n");
        }

        public static void PrintHelp(string executableName)
        {
            Console.WriteLine($"""

        Objective:
          - Starting from an initial folder, process all C# source code files within a directory tree by adding unique error codes to the beginning of each exception.
          - The error code is defined by 'code-pattern'.
          - Default Code-Pattern: '^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $'
          - Default Ignored-folders: 'bin, obj, .vs, .git'
        
        Usage:
          {executableName} <source-directory> [options]

        Arguments:
          <source-directory>              Path to the root folder to process (required).

        Options:
          -p, --code-pattern <pattern>    Pattern for ErrorCode.
          -i, --ignored-folders <folders> Ignored folders.
          -f, --backup-files              Create an individual backup before processing each file (in the same folder).
          -z, --backup-zip-file <path>    First, create a backup of all files into a ZIP archive at the specified file path.
          -s, --statistic-file <path>     Write final statistics to a file (.json).
          -h, --help                      Show this help message and exit.

        Examples:
          BackupConsoleApp.exe "C:\Source" --code-pattern "regexPattern" --ignored-folders "bin, obj" --backup-files --backup-zip-file "C:\Backups\data.zip" --statistic-file "C:\stats.json"
          BackupConsoleApp.exe "C:\Source" -p "regexPattern" -i "bin, obj" -f -z "C:\backups.zip" -s "C:\stats.txt"

        """);

        }

        #endregion

        #region Private Static Methods



        private static void ValidateRootDirectory(DirectoryInfo directoryInfo)
        {
            ArgumentNullException.ThrowIfNull(directoryInfo);

            if (!directoryInfo.Exists)
                throw new DirectoryNotFoundException($"Root Folder does not exist: [{directoryInfo.FullName}]");
        }

        private static void ValidateBackupZipFile(FileInfo? fileInfo)
        {
            if (fileInfo != null)
            {
                DirectoryInfo? zipDirectory = fileInfo.Directory;
                if (zipDirectory == null || !zipDirectory.Exists)
                    throw new DirectoryNotFoundException($"Destination folder for ZIP file does not exist: [{fileInfo.FullName}");
            }
        }

        private static void ValidateStatisticsFile(FileInfo? fileInfo)
        {
            if (fileInfo != null)
            {
                DirectoryInfo? staDirectory = fileInfo.Directory;
                if (staDirectory == null || !staDirectory.Exists)
                    throw new DirectoryNotFoundException($"Destination folder for Statistics file does not exist: [{fileInfo.FullName}");
            }
        }

        private static void ValidateDryRun(bool dryRun, FileInfo? fileInfo)
        {
            if (dryRun)
            {
                if (fileInfo == null)
                    throw new DirectoryNotFoundException($"Run with option 'Dry Run' without Statistics file do not make sence.");
            }
        }

        private static void ValidateCodePattern(string codePattern)
        {
            _ = new Regex(codePattern); //throw exceptions
        }

        private static void ValidateIgnoredDirectories(string[] ignoredDirectories)
        {
            ArgumentNullException.ThrowIfNull(ignoredDirectories);
        }

        private static string ResolveCodePattern(string? codePattern)
        {
            if (codePattern == null)
                return DefaultErrorCodePattern;

            return codePattern;
        }

        private static string[] ResolveIgnoreDirectories(string? ignoredDirectories)
        {
            string temp;
            if (ignoredDirectories == null)
                temp = DefaultIgnoredDirectoriesSuffixes;
            else
                temp = ignoredDirectories;

            return temp.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static bool IsOption(string token)
        {
            return token.StartsWith('-');
        }

        private static bool IsHelpOption(string token)
        {
            return string.Equals(token, HelpLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, HelpShortOption, StringComparison.Ordinal);
        }

        private static bool IsBackupFilesOption(string token)
        {
            return string.Equals(token, BackupFilesLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, BackupFilesShortOption, StringComparison.Ordinal);
        }

        private static bool IsBackupZipOption(string token)
        {
            return string.Equals(token, BackupZipLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, BackupZipShortOption, StringComparison.Ordinal);
        }

        private static bool IsCodePatternOption(string token)
        {
            return string.Equals(token, CodePatternLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, CodePatternShortOption, StringComparison.Ordinal);
        }

        private static bool IsIgnoredFoldersOption(string token)
        {
            return string.Equals(token, IgnoredFoldersLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, IgnoredFoldersShortOption, StringComparison.Ordinal);
        }

        private static bool IsStatisticFileOption(string token)
        {
            return string.Equals(token, StatisticFileLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, StatisticFileShortOption, StringComparison.Ordinal);
        }

        private static bool IsDryRunOption(string token)
        {
            return string.Equals(token, DryRunLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, DryRunShortOption, StringComparison.Ordinal);
        }

        #endregion
    }
}
