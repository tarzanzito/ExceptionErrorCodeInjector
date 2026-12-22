using System;
using System.IO;

namespace UpdateSourceCodeExceptions
{
    //Negotiated with Gemini AI

    internal static class CommandLineParser
    {
        private const string DefaultErrorCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";
        //or private const string DefaultErrorCodePattern = @"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] ";

        private const string CodePatternLongOption = "--code-pattern";
        private const string CodePatternShortOption = "-p";
        private const string BackupFilesLongOption = "--backup-files";
        private const string BackupFilesShortOption = "-f";
        private const string BackupZipLongOption = "--backup-zip-file";
        private const string BackupZipShortOption = "-z";
        private const string StatisticFileLongOption = "--statistic-file";
        private const string StatisticFileShortOption = "-s";

        public static CommandLineOptions Parse(string[] args)
        {
            try
            {
                if (args == null || args.Length == 0)
                    throw new ArgumentException("The 'ProjectFolder' argument is required.");

                string rootFolderPath = args[0];

                if (string.IsNullOrWhiteSpace(rootFolderPath) || IsOption(rootFolderPath))
                    throw new ArgumentException("The first argument must be the path to 'ProjectFolder'.");

                DirectoryInfo rootFolder = new DirectoryInfo(Path.GetFullPath(rootFolderPath));
                if (!rootFolder.Exists)
                    throw new ArgumentException($"'RootFolder' folder does not exist: [{rootFolder.FullName}]");


                string codePattern = DefaultErrorCodePattern;
                bool backupFiles = false;
                FileInfo? zipFile = null;
                FileInfo? statisticFile = null;

                for (int i = 1; i < args.Length; i++)
                {
                    string current = args[i];

                    if (IsCodePatternOption(current))
                    {
                        if (i + 1 >= args.Length || IsOption(args[i + 1]))
                           throw new ArgumentException($"Missing pattern value after [{current}].");

                        i++;
                        // if (string.IsNullOrWhiteSpace(args[i]))
                        //    throw new ArgumentException($"Pattern value after [{current}] cannot be empty.");
                        if (!string.IsNullOrWhiteSpace(args[i]))
                            codePattern = args[i];

                        continue;
                    }

                    if (IsBackupFilesOption(current))
                    {
                        backupFiles = true;
                        continue;
                    }

                    if (IsBackupZipOption(current))
                    {
                        if (i + 1 >= args.Length || IsOption(args[i + 1]))
                            throw new ArgumentException($"Missing fullFileName after [{current}].");

                        i++;
                        zipFile = new FileInfo(Path.GetFullPath(args[i]));

                        if (zipFile.Directory == null || !zipFile.Directory.Exists)
                            throw new ArgumentException($"Destination folder for ZIP file does not exist: [{zipFile.DirectoryName}]");

                        continue;
                    }

                    if (IsStatisticFileOption(current))
                    {
                        if (i + 1 >= args.Length || IsOption(args[i + 1]))
                            throw new ArgumentException($"Missing fullFileName after [{current}].");

                        i++;
                        statisticFile = new FileInfo(Path.GetFullPath(args[i]));

                        if (statisticFile.Directory == null || !statisticFile.Directory.Exists)
                            throw new ArgumentException($"Destination folder for statistic file does not exist: [{statisticFile.DirectoryName}]");

                        continue;
                    }

                    throw new ArgumentException($"Unknown argument: [{current}]");
                }

                return new CommandLineOptions(rootFolder, codePattern, backupFiles, zipFile, statisticFile);
            }
            catch
            {
                PrintUsage();
                throw;
            }
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Usage:");
            Console.WriteLine(
                $"  BackupConsoleApp.exe <rootFolder> " +
                $"[{CodePatternShortOption} | {CodePatternLongOption} <pattern>] " +
                $"[{BackupFilesShortOption} | {BackupFilesLongOption}] " +
                $"[{BackupZipShortOption} | {BackupZipLongOption} <fullFileName>] " +
                $"[{StatisticFileShortOption} | {StatisticFileLongOption} <fullFileName>]");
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

        private static bool IsOption(string token)
        {
            return token.StartsWith("-");
        }

        private static bool IsCodePatternOption(string token)
        {
            return string.Equals(token, CodePatternLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, CodePatternShortOption, StringComparison.Ordinal);
        }

        private static bool IsStatisticFileOption(string token)
        {
            return string.Equals(token, StatisticFileLongOption, StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, StatisticFileShortOption, StringComparison.Ordinal);
        }
    }
}
