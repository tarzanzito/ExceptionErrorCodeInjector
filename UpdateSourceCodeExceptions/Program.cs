using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.ConstrainedExecution;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace UpdateSourceCodeExceptions
{
    internal class Program
    {
        private const string DefaultErrorCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";
        //or
        //private const string DefaultErrorCodePattern = @"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] ";
        private static readonly Encoding DefaultEncoding = Encoding.UTF8;

        public static int Main(string[] args)
        {
#if DEBUG
            args[0] = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\SequencialFixedFile\SequenciaFixedlFile";
            args[0] = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\UpdateSourceCodeExceptions\Example";
#endif
            try
            {
                ArgumentsData argumentsData = ValidateArguments(args);

                IErrorCodeProvider errorCodeProvider = new ErrorCodeRegexProvider(argumentsData.ErrorCodePattern);
#if DEBUG
                //string errCode = errorCodeRegexHelper.Generate();  //Test Only
                //Tests.TestsFor_ProcessLine();
#endif   
                List<ExceptionErrorCodeRewriterResult> resultList = ProcessProject(argumentsData.ProjectDir, errorCodeProvider);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}.");
                return 1;
            }

            return 0;
        }


        //estou aqui
        //public static string AdicionarCodigoErro(string xpto, string codigo = "ERR-ABCDE ")
        //{
        //    int idxAspa = xpto.IndexOf('"');

        //    // Caso 1: Não tem aspas nenhuma -> throw new(); ou throw new(   Function()   );
        //    if (idxAspa == -1)
        //    {
        //        return string.IsNullOrWhiteSpace(xpto)
        //            ? $"\"{codigo}\""
        //            : $"\"{codigo}\" + {xpto.TrimStart()}";
        //    }
            
        //    // Caso 2: A aspa está no início (só há espaços, '$' ou '@' antes dela)
        //    string antesDaAspa = xpto.Substring(0, idxAspa).Trim();
        //    if (antesDaAspa == "" || antesDaAspa == "$" || antesDaAspa == "@")
        //    {
        //        return xpto.Insert(idxAspa + 1, codigo);
        //    }

        //    // Caso 3: Há código antes da primeira aspa -> Function() + "=Alfa"
        //    return $"\"{codigo}\" + {xpto.TrimStart()}";
        //}



        private static ArgumentsData ValidateArguments(string[] args)
        {
            if (args.Length == 0 || args.Length > 2)
                throw new ArgumentException("Arguments needed: $(ProjectDir), optional 'codePattern'.");

            //Path.GetFullPath removes the extra "." and returns the cleaned path.
            string projectDir = Path.GetFullPath(args[0]);
            string errorCodePattern;

            if (args.Length == 2)
                errorCodePattern = args[1];
            else
                errorCodePattern = DefaultErrorCodePattern;

            //Validate ProjectDir
            ValidateProjectFolder(projectDir);

            //Validate CodeFormat
            ValidateCodePattern(errorCodePattern);

            Console.WriteLine($"Project to process: {projectDir}");
            Console.WriteLine($"CodeFormat to apply   : {errorCodePattern}");

            return new ArgumentsData(projectDir, errorCodePattern);

            // Exemple: read file inside folder project
            //string configPath = Path.Combine(projectDir, "appsettings.json");
        }

        private static void ValidateProjectFolder(string projectFolder)
        {
            if (!Directory.Exists(projectFolder))
                throw new Exception("Project folder not found: '$(ProjectDir)'.");
        }

        private static void ValidateCodePattern(string codePattern)
        {
            _ = new Regex(codePattern); //can throw exceptions
        }

        private static List<ExceptionErrorCodeRewriterResult> ProcessProject(string projectDir, IErrorCodeProvider errorCodeProvider)
        {
            List<ExceptionErrorCodeRewriterResult> list = new();

            ProcessDirectory(projectDir, projectDir, errorCodeProvider, list);

            return list;
        }

        private static void ProcessDirectory(string currentDir, string rootDir, IErrorCodeProvider errorCodeProvider, List<ExceptionErrorCodeRewriterResult> list)
        {
            // 1. Processa todos os ficheiros .cs na pasta atual
            string[] fileArray = Directory.GetFiles(currentDir, "*.cs");
            foreach (string fullFileName in fileArray)
            {
                if (fullFileName.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase))
                    continue;

                ExceptionErrorCodeRewriterResult result = ProcessFile(fullFileName, rootDir, errorCodeProvider);
                list.Add(result);
            }

            // 2. Percorre recursivamente as subpastas
            string[] dirArray = Directory.GetDirectories(currentDir);
            foreach (string fullDirName in dirArray)
            {
                string folderName = Path.GetFileName(fullDirName);

                // Ignora as pastas indesejadas antes de fazer a chamada recursiva
                if (folderName.Equals("bin", StringComparison.OrdinalIgnoreCase)
                    || folderName.Equals("obj", StringComparison.OrdinalIgnoreCase))
                    continue;

                // Chamada recursiva para a subpasta
                ProcessDirectory(fullDirName, rootDir, errorCodeProvider, list);
            }
        }

        //private static List<SourceCodeStatistics> ProcessProject(string projectDir, IErrorCodeProvider errorCodeProvider)
        //{
        //    List<SourceCodeStatistics> list = new();

        //    string[] fileNameArray = Directory.GetFiles(projectDir, "*.cs", SearchOption.AllDirectories);

        //    foreach (string fileName in fileNameArray)
        //    {
        //        string shortFolder = fileName.Replace($"{projectDir}{System.IO.Path.DirectorySeparatorChar}", "");

        //        //folders and files exception
        //        if (shortFolder.StartsWith("bin"))
        //            continue;

        //        if (shortFolder.StartsWith("obj"))
        //            continue;

        //        if (shortFolder.EndsWith(".Designer.cs"))
        //            continue;

        //        SourceCodeResult result = ProcessFile(fileName, errorCodeProvider);
        //        list.Add(result.StatisticsResult);
        //    }

        //    return list;
        //}

        private static ExceptionErrorCodeRewriterResult ProcessFile(string fullFileName,string rootDir, IErrorCodeProvider errorCodeProvider)
        {
            //First - Backup file 
            File.Copy(fullFileName, $"{fullFileName}.back", true);

            //read file
            SourceFileData sourceFileData = ReadSourceFile(fullFileName);

            string originalSourceCode = sourceFileData.Content;
            var rewriter = new ErrorCodeSyntaxRewriter(errorCodeProvider);

            ExceptionErrorCodeRewriterResult result = rewriter.Process(fullFileName, rootDir, originalSourceCode);

            //Rewrite file
            //if (result.ContentFiletResult.Length > 0)
            if (result.Statistics.UpdatedCount > 0)
            {
                TargetFileData targetFileData = new(sourceFileData.Name, sourceFileData.Encoding, result.ContentFiletResult);
                RewriteSourceFile(targetFileData);

            }

            return result;
        }

        ////////////////////////
     
        private static SourceFileData ReadSourceFile(string fullFileName)
        {
            //TODO: Detect Encoding

            string content = File.ReadAllText(fullFileName);

            Console.WriteLine($"File uploaded successfully. Total characters: {content.Length}");

            return new SourceFileData(fullFileName, DefaultEncoding, content);
        }

        //private static SourceFileData ReadSourceFile2(string sourceFileName)
        //{
        //    // Get the exact file size to pre-allocate memory in the StringBuilder.
        //    long fileSize = new FileInfo(sourceFileName).Length;
        //    StringBuilder stringBuilder = new((int)fileSize);
        //    Encoding? originalEncoding;

        //    // Reads the file in small 4 KB chunks (without creating a giant string)
        //    // The 'detectEncodingFromByteOrderMarks: true' ensures that the original UTF-8/BOM is maintained
        //    using StreamReader streamReader = new(sourceFileName, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        //    char[] buffer = new char[4096];
        //    int charsRead;

        //    while ((charsRead = streamReader.Read(buffer, 0, buffer.Length)) > 0)
        //        stringBuilder.Append(buffer, 0, charsRead);

        //    // Saves the detected encoding for later use when saving
        //    originalEncoding = streamReader.CurrentEncoding;

        //    // At this point, 'stringBuilder' has the entire file ready to be navigated via stringBuilder[i]
        //    Console.WriteLine($"File uploaded successfully. Total characters: {stringBuilder.Length}");

        //    return new SourceFileData(sourceFileName, originalEncoding, stringBuilder);
        //}

        //private static SourceFileData ReadSourceFile2(string sourceFileName)
        //{
        //    // Get the exact file size to pre-allocate memory in the StringBuilder.
        //    long fileSize = new FileInfo(sourceFileName).Length;
        //    StringBuilder stringBuilder = new((int)fileSize);
        //    Encoding? originalEncoding;

        //    // Reads the file in small 4 KB chunks (without creating a giant string)
        //    // The 'detectEncodingFromByteOrderMarks: true' ensures that the original UTF-8/BOM is maintained
        //    using StreamReader streamReader = new(sourceFileName, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        //    char[] buffer = new char[4096];
        //    int charsRead;

        //    while ((charsRead = streamReader.Read(buffer, 0, buffer.Length)) > 0)
        //        stringBuilder.Append(buffer, 0, charsRead);

        //    // Saves the detected encoding for later use when saving
        //    originalEncoding = streamReader.CurrentEncoding;

        //    // At this point, 'stringBuilder' has the entire file ready to be navigated via stringBuilder[i]
        //    Console.WriteLine($"File uploaded successfully. Total characters: {stringBuilder.Length}");

        //    return new SourceFileData(sourceFileName, originalEncoding, stringBuilder);
        //}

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
        //private static void RewriteSourceFile2(SourceFileData sourceFileData)
        //{
            //if (sourceFileData.StringBuilder == null) return;

            //using StreamWriter streamWriter = new(sourceFileData.FileName, append: false, sourceFileData.Encoding);

            //char[] buffer = new char[4096];

            //for (int i = 0; i < sourceFileData.StringBuilder.Length; i += buffer.Length)
            //{
            //    int blockSize = Math.Min(buffer.Length, sourceFileData.StringBuilder.Length - i);
            //    sourceFileData.StringBuilder.CopyTo(i, buffer, 0, blockSize);
            //    streamWriter.Write(buffer, 0, blockSize);
            //}
        //}

        //private static bool ValidCodeFormatRegEx(ArgumentsData argumentsData, string text)
        //{
        //    if (text.Length < argumentsData.CodePattern.Length)
        //        return false;

        //    //5 de comprimento, cada um pode ser letras ou numeros e espaço no fim
        //    // @"^\[ERR-[a-zA-Z0-9]{5}\] $";

        //    //5 de comprimento, cada um pode ser letras grandes ou numeros e espaço no fim
        //    // @"^\[ERR-[A-Z0-9]{5}\] $";

        //    //5 de comprimento, 1 letra grande, 2 numero, 3 letra grande, 4, numero, 5 letra grande e espaço no fim
        //    // @"^\[ERR-[A-Z][0-9][-zA-Z][0-9][a-zA-Z]\] $";

        //    //bool isValid = Regex.IsMatch(text, pattern);    // true

        //    return true;
        //}

        //private static int InsertErrorCode(StringBuilder stringbuilder, int pos, string data)
        //{
        //    stringbuilder.Insert(pos, data);

        //    return data.Length;
        //}
    }
}

    
