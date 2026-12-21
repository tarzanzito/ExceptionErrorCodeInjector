using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace UpdateSourceCodeExceptions
{
    internal class Program
    {
        private const string DefaultErrorCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";
        //or private const string DefaultErrorCodePattern = @"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] ";
        private static readonly Encoding DefaultEncoding = Encoding.UTF8;

        public static int Main(string[] args)
        {
            Console.WriteLine("Process Started.");
#if DEBUG
            args[0] = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\UpdateSourceCodeExceptions\Example\";
            //run before 'Init.bat' in folder
#endif
            try
            {
                ArgumentsData argumentsData = ValidateArguments(args);

                Console.WriteLine($"Project to process: {argumentsData.ProjectDir}");
                Console.WriteLine($"CodeFormat to apply   : {argumentsData.ErrorCodePattern}");

                CreateZipFileBackup(argumentsData.ProjectDir);

                IErrorCodeProvider errorCodeProvider = new ErrorCodeRegexProvider(argumentsData.ErrorCodePattern);

                //string errCode = errorCodeRegexHelper.Generate();  //Test Only
                //Tests.TestsFor_ProcessLine(); //Test Only

                List<ExceptionErrorCodeRewriterStatistics> resultList = ProcessProject(argumentsData.ProjectDir, errorCodeProvider);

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

        private static ArgumentsData ValidateArguments(string[] args)
        {
            if (args.Length == 0 || args.Length > 2)
                throw new ArgumentException("Arguments needed: $(ProjectDir), optional 'codePattern'.");

            //Path.GetFullPath removes the extra "." and returns the cleaned path.
            string projectDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[0]));
            string errorCodePattern;

            if (args.Length == 2)
                errorCodePattern = args[1];
            else
                errorCodePattern = DefaultErrorCodePattern;

            ValidateProjectDirectory(projectDir);

            ValidateCodePattern(errorCodePattern);

            return new ArgumentsData(projectDir, errorCodePattern);

            // Exemple: read file inside Directory project
            //string configPath = Path.Combine(projectDir, "appsettings.json");
        }

        private static void ValidateProjectDirectory(string projectDir)
        {
            if (!Directory.Exists(projectDir))
                throw new Exception("Project Directory not found: '$(ProjectDir)'.");
        }

        private static void ValidateCodePattern(string codePattern)
        {
            _ = new Regex(codePattern); //can throw exceptions
        }

        private static List<ExceptionErrorCodeRewriterStatistics> ProcessProject(string projectDir, IErrorCodeProvider errorCodeProvider)
        {
            List<ExceptionErrorCodeRewriterStatistics> list = new();

            ProcessDirectory(projectDir, projectDir, errorCodeProvider, list);

            return list;
        }

        private static void ProcessDirectory(string currentDir, string rootDir, IErrorCodeProvider errorCodeProvider, List<ExceptionErrorCodeRewriterStatistics> list)
        {
            // 1. Processes all .cs files in the current Directory
            string[] fileArray = Directory.GetFiles(currentDir, "*.cs");
            foreach (string fullFileName in fileArray)
            {
                if (fullFileName.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase))
                    continue;

                ExceptionErrorCodeRewriterStatistics statistics = ProcessFile(fullFileName, rootDir, errorCodeProvider);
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
                ProcessDirectory(fullDirName, rootDir, errorCodeProvider, list);
            }
        }

        private static ExceptionErrorCodeRewriterStatistics ProcessFile(string fullFileName, string rootDir, IErrorCodeProvider errorCodeProvider)
        {
            //1. First - Backup file 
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

        private static void CreateZipFileBackup(string rootDir)
        {
            string fileName = Path.GetFileName(rootDir);
            string targetZipFile = Path.Combine(rootDir, $"{fileName}.zip");

            if (File.Exists(targetZipFile))
                File.Delete(targetZipFile);

             using ZipBuilder zipBuilder = new();
            zipBuilder.Compress(rootDir, targetZipFile, "bin, obj, .git, .vs");
        }

        private static void ExportResults(List<ExceptionErrorCodeRewriterStatistics> statisticList)
        {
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

                foreach (KeyValuePair<int, ExceptionErrorCodeRewriterStatisticElement> elem in item.Dictionary)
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


