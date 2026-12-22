using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace UpdateSourceCodeExceptions
{
    internal class Program
    {
        private static readonly Encoding DefaultEncoding = Encoding.UTF8;

        //CommandLine
        //BackupConsoleApp.exe "C:\Data" --code-pattern "*.cs" --backup-files --backup-zip-file "C:\Backups\data.zip" --statistic-file "C:\Backups\stats.txt"
        //BackupConsoleApp.exe "C:\Data" -p "*.cs" -f -z "C:\Backups\data.zip" -s "C:\Backups\stats.txt"
        public static int Main(string[] args)
        {
            Console.WriteLine("Process Started.");
#if DEBUG
            args[0] = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\UpdateSourceCodeExceptions\Example\";
            //run before 'Init.bat' in folder
#endif
            try
            {
                CommandLineOptions commandLineOptions = ValidateCommandLine(args);

                Console.WriteLine($"Project to process: [{commandLineOptions.ProjectFolder}]");
                Console.WriteLine($"CodePattern to apply: '{commandLineOptions.CodePattern}'");

                if (commandLineOptions.BackupZip)
                    CreateZipFileBackup(commandLineOptions.ProjectFolder, commandLineOptions.BackupZipFile);

                IErrorCodeProvider errorCodeProvider = new ErrorCodeRegexProvider(commandLineOptions.CodePattern);

                //string errCode = errorCodeRegexHelper.Generate();  //Test Only
                //Tests.TestsFor_ProcessLine(); //Test Only

                List<ExceptionErrorCodeRewriterStatistics> resultList = ProcessProject(commandLineOptions, errorCodeProvider);

                ExportResults(resultList);

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}.");
                Console.WriteLine($"Trace: {ex.StackTrace}.");
                return 1;
            }

            Console.WriteLine("Process Finished.");

            return 0;
        }

        private static CommandLineOptions ValidateCommandLine(string[] args)
        {
            CommandLineOptions options = CommandLineParser.Parse(args);

            ValidateCodePattern(options.CodePattern);

            return options;

            //return new ArgumentsData(options.RootFolder, options.errorCodePattern, backupType);







            //if (args.Length == 0 || args.Length > 3)
            //    throw new ArgumentException("Arguments needed: $(ProjectDir), optional 'codePattern'.");

            //Path.GetFullPath removes the extra "." and returns the cleaned path.
            //string projectDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[0]));
            //string errorCodePattern;
            //string backupType;

            //if (args.Length > 1)
            //    errorCodePattern = args[1];
            //else
            //    errorCodePattern = DefaultErrorCodePattern;
            //
            //if (args.Length > 2)
            //    backupType = args[2];
            //else
            //    backupType = string.Empty;

            //ValidateProjectDirectory(projectDir);

            //ValidateCodePattern(errorCodePattern);

            //return new ArgumentsData(projectDir, errorCodePattern, backupType);

            // Exemple: read file inside Directory project
            //string configPath = Path.Combine(projectDir, "appsettings.json");
        }

        //private static void ValidateProjectDirectory(string projectDir)
        //{
        //    if (!Directory.Exists(projectDir))
        //        throw new Exception("Project Directory not found: '$(ProjectDir)'.");
        //}

        private static void ValidateCodePattern(string codePattern)
        {
            _ = new Regex(codePattern); //can throw exceptions
        }

        private static List<ExceptionErrorCodeRewriterStatistics> ProcessProject(string projectDir, IErrorCodeProvider errorCodeProvider, bool backupFiles)
        {
            List<ExceptionErrorCodeRewriterStatistics> list = new();

            ProcessDirectory(projectDir, projectDir, errorCodeProvider, list, backupFiles);

            return list;
        }

        private static void ProcessDirectory(string currentDir, string rootDir, IErrorCodeProvider errorCodeProvider, List<ExceptionErrorCodeRewriterStatistics> list, bool backupFiles)
        {
            // 1. Processes all .cs files in the current Directory
            string[] fileArray = Directory.GetFiles(currentDir, "*.cs");
            foreach (string fullFileName in fileArray)
            {
                if (fullFileName.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase))
                    continue;

                ExceptionErrorCodeRewriterStatistics statistics = ProcessFile(fullFileName, rootDir, errorCodeProvider, backupFiles);
                list.Add(statistics);
            }

            // 2. Recursively traverses subdirectories
            string[] dirArray = Directory.GetDirectories(currentDir);
            foreach (string fullDirName in dirArray)
            {
                string dirName = Path.GetFileName(fullDirName);

                // 2.1. Ignore unwanted folders before making the recursive call
                if (dirName.Equals("bin", StringComparison.OrdinalIgnoreCase)
                    || dirName.Equals("obj", StringComparison.OrdinalIgnoreCase)
                    || dirName.Equals(".vs", StringComparison.OrdinalIgnoreCase)
                    || dirName.Equals(".git", StringComparison.OrdinalIgnoreCase))
                    continue;

                // 2.2. Recursive call to sub Directory
                ProcessDirectory(fullDirName, rootDir, errorCodeProvider, list, backupFiles);
            }
        }

        private static ExceptionErrorCodeRewriterStatistics ProcessFile(string fullFileName, string rootDir, IErrorCodeProvider errorCodeProvider, bool backupFiles)
        {
            //1. First - Backup file 
            if (backupFiles)
                File.Copy(fullFileName, $"{fullFileName}.back", true);

            //2. read file
            SourceFileData sourceFileData = ReadSourceFile(fullFileName);

            //3. Process Soure Code
            string originalSourceCode = sourceFileData.Content;
            ErrorCodeSyntaxRewriter rewriter = new(errorCodeProvider);
            ExceptionErrorCodeRewriterResult result = rewriter.Process(fullFileName, rootDir, originalSourceCode);

            //4. Rewrite file with new content
            if (result.HasChanges)
            {
                TargetFileData targetFileData = new(sourceFileData.Name, sourceFileData.Encoding, result.ContentFiletResult);
                RewriteSourceFile(targetFileData);
            }

            return result.Statistics;
        }

        private static SourceFileData ReadSourceFile(string fullFileName)
        {
            //TODO: Detect Encoding

            string content = File.ReadAllText(fullFileName);

            Console.WriteLine($"File uploaded successfully. Total characters: {content.Length}");

            return new SourceFileData(fullFileName, DefaultEncoding, content);
        }

        private static void RewriteSourceFile(TargetFileData targetFileData)
        {
            File.WriteAllText(targetFileData.Name, targetFileData.Content, targetFileData.Encoding);

            //if (sourceFileData.StringBuilder == null) return;

            //using StreamWriter streamWriter = new(sourceFileData.FileName, append: false, sourceFileData.Encoding);

            //char[] buffer = new char[4096];

            //for (int i = 0; i < sourceFileData.StringBuilder.Length; i += buffer.Length)
            //{
            //    int blockSize = Math.Min(buffer.Length, sourceFileData.StringBuilder.Length - i);
            //    sourceFileData.StringBuilder.CopyTo(i, buffer, 0, blockSize);
            //    streamWriter.Write(buffer, 0, blockSize);
            //}
        }

        private static void CreateZipFileBackup(DirectoryInfo projectFolder, FileInfo? fileInfo)
        {
            if (fileInfo == null)
                return;

            //string fileName = Path.GetFileName(rootDir);
            //string targetZipFile = Path.Combine(rootDir, $"{fileName}.zip");

            //if (fileInfo.Exists)
            //    fileInfo.Delete(); 

             using ZipBuilder zipBuilder = new();
            zipBuilder.Compress(projectFolder, fileInfo, "bin, obj, .git, .vs");
        }

        private static void ExportResults(List<ExceptionErrorCodeRewriterStatistics> statisticList)
        {
            //Object temp = new
            //{
            //    Name = "RewriterReport",
            //    StatisticList = statisticList
            //};

            JsonSerializerOptions opcoes = new() 
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            // 1. Serializa diretamente para bytes UTF-8 (sem BOM) usando o Source Generator
            //byte[] utf8Bytes = JsonSerializer.SerializeToUtf8Bytes(statisticList, opcoes);
    
            string jsonString = JsonSerializer.Serialize(statisticList, opcoes);
            File.WriteAllText("e:\\utilizador.json", jsonString);

            //2. 100% garantido sem BOM em qualquer versão do .NET:
            //File.WriteAllText("e:\\utilizador.json", jsonString, new System.Text.UTF8Encoding(false));


            using var writer = File.CreateText("e:\\output.txt");

            foreach (ExceptionErrorCodeRewriterStatistics item in statisticList)
            {
                //result.ShortFileName
                writer.WriteLine("SoureCode:");
                writer.WriteLine($"Name:{item.ShortFileName}");
                writer.WriteLine($"FullNameitem:{item.FullFileName}");
                writer.WriteLine($"Ex. Updated:{item.UpdatedCount}");
                writer.WriteLine($"Ex. Skipped:{item.SkippedCount}");
                writer.WriteLine($".");

                foreach (KeyValuePair<int, ExceptionErrorCodeRewriterStatisticElement> elem in item.StatisticDict)
                {
                    writer.WriteLine($"  Line changed:{elem.Key}");
                    writer.WriteLine($"    ErrorCode:{elem.Value.ErrorCode}");
                    writer.WriteLine($"    Updated:[{elem.Value.Updated}]");
                    writer.WriteLine($"    Parent:[{elem.Value.ExpressionTextParent}]");
                    writer.WriteLine($"    Before:[{elem.Value.ExpressionTextBefore}]");
                    writer.WriteLine($"    After :[{elem.Value.ExpressionTextAfter}]");
                    writer.WriteLine("");
                }
                writer.WriteLine($"...");

            }
        }
    }
}


