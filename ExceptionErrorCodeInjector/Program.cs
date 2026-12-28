using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Metadata;
using System.Text;
using System.Text.Json;
using System.Text.Unicode;
using static System.Net.Mime.MediaTypeNames;

namespace ExceptionErrorCodeInjector
{
    internal class Program
    {
        #region Constants and Readonly

        //string[] ignoredFolderSuffixes = args.Length > 1
        //    ? args[1].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        //    : defaultIgnoredFolderSuffixes;

        //CommandLine
        //BackupConsoleApp.exe "C:\Data" --code-pattern "*.cs" --backup-files --backup-zip-file "C:\Backups\data.zip" --statistic-file "C:\Backups\stats.json"
        //BackupConsoleApp.exe "C:\Data" -p "*.cs" -f -z "C:\Backups\data.zip" -s "C:\Backups\stats.txt"

        #endregion

        #region Main

        public static int Main(string[] args)
        {
            AppInfo appInfo = AppInfoParser.Parse();

            Console.WriteLine($"{appInfo.AssemblyName} (v{appInfo.Version}), by {appInfo.Company}");

            try
            {
                //read args and validate entries
                CommandLineOptions commandLineOptions = ReadCommandLine(args);

                DisplayCommandLine(commandLineOptions);

                //Zip backups
                if (commandLineOptions.BackupZip)
                    CreateZipFileBackup(commandLineOptions.RootDirectory, commandLineOptions.BackupZipFile, commandLineOptions.IgnoredDirectories);

                //ErrorCodeProvider
                IErrorCodeProvider errorCodeProvider = new ErrorCodeRegexProvider(commandLineOptions.CodePattern);

                //Process
                List<ExceptionErrorCodeRewriterStatistics> resultList = ProcessRootTree(commandLineOptions.RootDirectory, errorCodeProvider, commandLineOptions.IgnoredDirectories, commandLineOptions.BackupFiles, commandLineOptions.DryRun);

                //Statistcs
                if (commandLineOptions.OutputStatistics)
                    ExportResultsJson(commandLineOptions.StatisticsFile, resultList);

            }
            catch (HelpCommandLineParserException)
            {
                CommandLineParser.PrintHelp(appInfo.ExecutableName);
                return 0;
            }
            catch (UsageCommandLineParserException ex)
            {
                CommandLineParser.PrintUsage(appInfo.ExecutableName);
                Console.WriteLine($"Error: {ex.Message}\n");
                return 1;
            }
            catch (Exception ex)
            {
                WriteExceptionChain(ex);
                return 1;
            }
            
            Console.WriteLine("Program finished successfully (exit code: 0)");

            return 0;
        }

        #endregion

        #region Process

        private static List<ExceptionErrorCodeRewriterStatistics> ProcessRootTree(DirectoryInfo rootDirectoryInfo, IErrorCodeProvider errorCodeProvider, string[] ignoredDirectories, bool backupFiles, bool dryRun)
        {
            List<ExceptionErrorCodeRewriterStatistics> resultList = new();

            //create instante for roo directory
            //DirectoryInfo rootDirectoryInfo = new(rootDirectory.FullName);
            ProcessDirectory(rootDirectoryInfo, rootDirectoryInfo, errorCodeProvider, ignoredDirectories, backupFiles, dryRun, resultList);

            return resultList;
        }

        private static void ProcessDirectory(DirectoryInfo directoryInfo, DirectoryInfo rootDirectoryInfo, IErrorCodeProvider errorCodeProvider, string[] ignoredDirectories, bool backupFiles, bool dryRun, List<ExceptionErrorCodeRewriterStatistics> resultList)
        {
            // 1. Processes all .cs files in the current Directory
            FileInfo[] fileInforray = directoryInfo.GetFiles("*.cs");

            foreach (FileInfo fileInfoItem in fileInforray)
            {
                if (fileInfoItem.Name.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase))
                    continue;

                ExceptionErrorCodeRewriterStatistics statistics = ProcessFile(fileInfoItem, rootDirectoryInfo, errorCodeProvider, backupFiles, dryRun);
                resultList.Add(statistics);
            }

            // 2. Recursively traverses subdirectories
            DirectoryInfo[] DirectoryInfoArray = directoryInfo.GetDirectories();
            foreach (DirectoryInfo directoryInfoItem in DirectoryInfoArray)
            {
                // 1. Ignore Directories
                if (DirectoryEndsWithAny(directoryInfoItem.Name, ignoredDirectories))
                    continue;

                // 2.Recursive call to sub Directory
                ProcessDirectory(directoryInfoItem, rootDirectoryInfo, errorCodeProvider, ignoredDirectories, backupFiles, dryRun, resultList);
            }
        }

        private static ExceptionErrorCodeRewriterStatistics ProcessFile(FileInfo fileInfo, DirectoryInfo rootDirectoryInfo, IErrorCodeProvider errorCodeProvider, bool backupFiles, bool dryRun)
        {
            //1. First - Backup file 
            if (backupFiles && !dryRun)
                File.Copy(fileInfo.FullName, $"{fileInfo.FullName}.back", true);

            //2. read file
            SourceCodeFileData sourceCodeFileData = ReadSourceFile(fileInfo);

            //3. Process Source Code (CORE)
            string originalSourceCode = sourceCodeFileData.Content;
            ErrorCodeSyntaxRewriter rewriter = new(errorCodeProvider);
            ExceptionErrorCodeRewriterResult result = rewriter.Process(fileInfo.FullName, rootDirectoryInfo.FullName, originalSourceCode);

            //4. Rewrite file with new content
            if (result.HasChanges && !dryRun)
            {
                SourceCodeFileData newSourceCodeFileData = new(sourceCodeFileData.FileInfo, sourceCodeFileData.Encoding, result.ContentFiletResult);
                RewriteSourceFile(newSourceCodeFileData);
            }

            return result.Statistics;
        }

        private static SourceCodeFileData ReadSourceFile(FileInfo fileInfo)
        {
            // Without Detecting Encoding
            //string content = File.ReadAllText(fileInfo.FullName);
            //Console.WriteLine($"File uploaded successfully. Total characters: {content.Length}");

            // With Detecting Encoding
            try
            {
                Encoding encoding;
                string content;

                byte[] bytes = File.ReadAllBytes(fileInfo.FullName);

                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                {
                    encoding = new UTF8Encoding(true, true);
                    content = encoding.GetString(bytes, 3, bytes.Length - 3);
                }
                else
                {
                    encoding = new UTF8Encoding(false, true);
                    content = encoding.GetString(bytes);
                }

                Console.WriteLine($"File uploaded successfully. Total characters: {content.Length}");

                return new SourceCodeFileData(fileInfo, encoding, content);
            }
            catch (DecoderFallbackException ex)
            {
                throw new InvalidDataException(
                    $"Unsupported encoding in '{fileInfo.FullName}'. Only UTF-8 and UTF-8 with BOM are supported. {ex.Message}",
                    ex);
            }
        }

        private static void RewriteSourceFile(SourceCodeFileData sourceCodeFileData)
        {
            File.WriteAllText(sourceCodeFileData.FileInfo.FullName, sourceCodeFileData.Content, sourceCodeFileData.Encoding);
        }

        #endregion

        #region Support

        private static CommandLineOptions ReadCommandLine(string[] args)
        {
            CommandLineOptions options = CommandLineParser.Parse(args);

            return options;
        }

        private static void DisplayCommandLine(CommandLineOptions commandLineOptions)
        {
            Console.WriteLine($"Root Folder to process : '{commandLineOptions.RootDirectory}'");
            Console.WriteLine($"Code Pattern to apply  : '{commandLineOptions.CodePattern}'");
            Console.WriteLine($"Ignored Folders     y  : '{commandLineOptions.IgnoredDirectories}'");
            Console.WriteLine($"Back each file before  : '{commandLineOptions.BackupFiles}'");
            Console.WriteLine($"Back to zip file before: '{commandLineOptions.BackupZip}'");
            Console.WriteLine($"Back zip file name     : '{commandLineOptions.BackupZipFile}'");
            Console.WriteLine($"OutputStatistics       : '{commandLineOptions.OutputStatistics}'");
            Console.WriteLine($"Statistics file name   : '{commandLineOptions.StatisticsFile}'");
            
            if (commandLineOptions.DryRun)
            {
                Console.WriteLine($" Set Backup zip   to 'false'");
                Console.WriteLine($" Set Backup files to 'false'");
            }

            Console.WriteLine("");
        }

        private static void CreateZipFileBackup(DirectoryInfo rootirectoryInfo, FileInfo? OutputfileInfo, string[] ignoredDirectories)
        {
            if (OutputfileInfo == null)
                return;

            using ZipBuilder zipBuilder = new();
            zipBuilder.Compress(rootirectoryInfo, OutputfileInfo, ignoredDirectories);
        }

        private static void ExportResultsJson(FileInfo? fileInfo, List<ExceptionErrorCodeRewriterStatistics> statisticList)
        {
            if (fileInfo == null)
                throw new NullReferenceException($"{nameof(fileInfo)} is null.");

            if (fileInfo.Exists)
                fileInfo.Delete();

            //Object topLevel = new
            //{
            //    Name = "RewriterReport",
            //    StatisticList = statisticList
            //};

            JsonSerializerOptions options = new()
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            // 1. Serializes directly to UTF-8 bytes (without BOM) using the Source Generator
            //byte[] utf8Bytes = JsonSerializer.SerializeToUtf8Bytes(statisticList, opcoes);

            string jsonString = JsonSerializer.Serialize(statisticList, options);
            File.WriteAllText(fileInfo.FullName, jsonString);

            //2. 100% guaranteed to be free of a BOM in any version of .NET:
            //File.WriteAllText("e:\\utilizador.json", jsonString, new System.Text.UTF8Encoding(false));
        }

        private static void ExportResultsCsv(FileInfo? fileInfo, List<ExceptionErrorCodeRewriterStatistics> statisticList)
        {
            if (fileInfo == null)
                throw new NullReferenceException($"{nameof(fileInfo)} is null.");

            string csvFileName = $"{fileInfo.FullName}.csv";

            if (File.Exists(csvFileName))
                File.Delete(csvFileName);

            UTF8Encoding encoding = new(encoderShouldEmitUTF8Identifier: true);
            using StreamWriter writer = new(csvFileName, false, encoding);

            string[] headers =
                [
                "ShortFileName",
                "FullFileName",
                "UpdatedCount",
                "SkippedCount",
                "Key",
                "ErrorCode",
                "Updated",
                "ExpressionTextParent",
                "ExpressionTextBefore",
                "ExpressionTextAfter"
                ];

            string firstLine = string.Join(';', headers);

            writer.WriteLine(firstLine);

            foreach (ExceptionErrorCodeRewriterStatistics item in statisticList)
            {
                string shortFileName = FormatCsvText(item.ShortFileName);
                string fullFileName = FormatCsvText(item.FullFileName);

                foreach (KeyValuePair<int, ExceptionErrorCodeRewriterStatisticElement> elem in item.StatisticDict)
                {
                    string line = string.Join(";",
                        shortFileName,
                        fullFileName,
                        item.UpdatedCount,
                        item.SkippedCount,
                        elem.Key,
                        FormatCsvText(elem.Value.ErrorCode),
                        elem.Value.Updated,
                        FormatCsvText(elem.Value.ExpressionTextParent),
                        FormatCsvText(elem.Value.ExpressionTextBefore),
                        FormatCsvText(elem.Value.ExpressionTextAfter));

                    writer.WriteLine(line);
                }
            }
        }

        private static string FormatCsvText(string text)
        {
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        private static bool DirectoryEndsWithAny(string value, string[] suffixes)
        {
            foreach (string suffix in suffixes)
            {
                if (value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static void WriteExceptionChain(Exception exception)
        {
            Console.WriteLine("Program terminated with errors. (exit code 1).\n");
            Console.WriteLine($"Error: {exception.Message}\n");
            Console.WriteLine($"Trace: {exception.StackTrace}\n");

            int depth = 1;
            Exception? current = exception.InnerException;

            while (current != null)
            {
                Console.Error.WriteLine($"  {depth.ToString("00")}: {current.Message}\n");
                Console.Error.WriteLine($"  {depth.ToString("00")}: {current.StackTrace}\n");

                current = current.InnerException;
                depth++;
            }
        }

        #endregion
    }
}


