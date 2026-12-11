using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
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
        //MSBuild Properties) or Build Macros
        //$(Configuration) Configuração ativa da compilação.Debug ou Release
        //$(Platform) Plataforma alvo definida.AnyCPU, x86 ou x64
        //$(ProjectDir) Caminho completo da pasta do projeto.C:\Projetos\MinhaApp\
        //$(SolutionDir) Caminho completo da pasta da solução.C:\Projetos\
        //$(TargetDir) Pasta de destino onde o ficheiro final é gerado.	C:\Projetos\MinhaApp\bin\Debug\
        //$(ProjectName) Nome do projeto atual.	MinhaApp

        //call "$(ProjectDir)meu_script.bat" "$(Configuration)" "$(TargetDir)"
        //powershell -ExecutionPolicy Bypass -File "$(ProjectDir)script.ps1" -Config "$(Configuration)" -OutPath "$(TargetDir)"
        //"C:\Caminho\Para\SuaApp.exe" "$(ProjectDir)."

        //Consts
        private const string DefultCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";
        //private const string DefultCodePattern = @"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] ";

        //parameters
        //private static StringBuilder? _stringBuilder;
        //private static Encoding _originalEncoding = Encoding.UTF8;

        public static int Main(string[] args)
        {
            try
            {
#if DEBUG
                args[0] = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\SequencialFixedFile\SequenciaFixedlFile";
                args[0] = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\aa";
#endif
                ParametersData parametersData = ValidateArguments(args);

                IErrorCodeHelper errorCodeHelper = new ErrorCodeRegexHelper(parametersData.CodePattern);
#if DEBUG
                //string errCode = errorCodeRegexHelper.Generate();  //Test Only
                //Tests.TestsFor_ProcessLine();
#endif   
                _ = ProcessProject(parametersData.ProjectDir, errorCodeHelper);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}.");
                return 1;
            }

            return 0;
        }

        private static ParametersData ValidateArguments(string[] args)
        {
            if (args.Length == 0 || args.Length > 2)
                throw new ArgumentException("Parameters arguments needed: $(ProjectDir), optional 'codePattern'.");

            //Path.GetFullPath removes the extra "." and returns the cleaned path.
            string projectDir = Path.GetFullPath(args[0]);
            string codePattern;

            if (args.Length == 2)
                codePattern = args[1];
            else
                codePattern = DefultCodePattern;

            //Validate ProjectDir
            ValidateProjectFolder(projectDir);

            //Validate CodeFormat
            ValidateCodePattern(codePattern);

            Console.WriteLine($"Project to process: {projectDir}");
            Console.WriteLine($"CodeFormat to apply   : {codePattern}");

             return new ParametersData(projectDir, codePattern);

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

        private static List<SourceStatisticsResult> ProcessProject(string projectDir, IErrorCodeHelper errorCodeHelper)
        {
            List<SourceStatisticsResult> list = new();

            string[] sourceFileArray = Directory.GetFiles(projectDir, "*.cs", SearchOption.AllDirectories);

            foreach (string sourceFile in sourceFileArray)
            {
                string shortFolder = sourceFile.Replace($"{projectDir}{System.IO.Path.DirectorySeparatorChar}", "");

                //folders and files exception
                if (shortFolder.StartsWith("bin"))
                    continue;

                if (shortFolder.StartsWith("obj"))
                    continue;

                if (shortFolder.EndsWith(".Designer.cs"))
                    continue;

                SourceStatisticsResult result = ProcessSourceFile(sourceFile, errorCodeHelper);
                list.Add(result);
            }

            return list;
        }

        private static SourceStatisticsResult ProcessSourceFile(string sourceFile, IErrorCodeHelper errorCodeHelper)
        {
            //First - Backup file 
            //File.Copy(sourceFile, $"{sourceFile}.back", true);

            //read file
            SourceData sourceData = ReadSourceFile(sourceFile);

            SourceCodeManipulator sourceCodeManipulator = new(sourceFile, sourceData.StringBuilder, errorCodeHelper);
            SourceStatisticsResult result = sourceCodeManipulator.ProcessContent();
            
            //Rewrite file
            RewriteSourceFile(sourceData);

            return result;
        }

        ////////////////////////

        private static SourceData ReadSourceFile(string sourceFile)
        {
            // Get the exact file size to pre-allocate memory in the StringBuilder.
            long fileSize = new FileInfo(sourceFile).Length;
            StringBuilder stringBuilder = new((int)fileSize);
            Encoding? originalEncoding;

            // Reads the file in small 4 KB chunks (without creating a giant string)
            // The 'detectEncodingFromByteOrderMarks: true' ensures that the original UTF-8/BOM is maintained
            using StreamReader streamReader = new(sourceFile, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            
            char[] buffer = new char[4096];
            int charsRead;

            while ((charsRead = streamReader.Read(buffer, 0, buffer.Length)) > 0)
                stringBuilder.Append(buffer, 0, charsRead);

            // Saves the detected encoding for later use when saving
            originalEncoding = streamReader.CurrentEncoding;

            // At this point, 'stringBuilder' has the entire file ready to be navigated via stringBuilder[i]
            Console.WriteLine($"Ficheiro carregado com sucesso. Total de caracteres: {stringBuilder.Length}");

            return new SourceData(sourceFile, originalEncoding, stringBuilder);
        }

        private static void RewriteSourceFile(SourceData sourceData)
        {
            if (sourceData.StringBuilder == null) return;

            using StreamWriter streamWriter = new(sourceData.FileName, append: false, sourceData.Encoding);

            char[] buffer = new char[4096];

            for (int i = 0; i < sourceData.StringBuilder.Length; i += buffer.Length)
            {
                int blockSize = Math.Min(buffer.Length, sourceData.StringBuilder.Length - i);
                sourceData.StringBuilder.CopyTo(i, buffer, 0, blockSize);
                streamWriter.Write(buffer, 0, blockSize);
            }
        }

        ////////////////////////

        //#region Complex

        //private ExceptionMessagePosition SearchThrowNewMessagePosition(StatementPosition statementPosition)
        //{
        //    if (this..StringBuilder == null)
        //        throw new Exception("StringBuilder is null");

        //    int afterOpenParent = -1;
        //    int beforeCloseParent = -1;
        //    int messageStart = -1;
        //    int messageEnd = -1;

        //    int length = statementPosition.EndStatement - statementPosition.StartStatement;// + 1;

        //    if (statementPosition.StartStatement < 0
        //        || statementPosition.EndStatement > this.StringBuilder.Length
        //        || length <= 0)
        //        return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

        //    string statement = this.StringBuilder.ToString(statementPosition.StartStatement, length); //string
        //    ReadOnlySpan<char> span = statement.AsSpan();

        //    int offset = statementPosition.StartStatement;




        //    //// 1. Initial left trim - advance to not WhiteSpace
        //    //int trimStart = 0;
        //    //while (trimStart < span.Length && char.IsWhiteSpace(span[trimStart]))
        //    //    trimStart++;

        //    //span = span.Slice(trimStart);
        //    //offset += trimStart;

        //    //// 2. Check for "throw" followed by a space
        //    //if (span.Length <= 5 || !span.StartsWith("throw") || !char.IsWhiteSpace(span[5]))
        //    //    return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

        //    //span = span.Slice(6);
        //    //offset += 6;

        //    ////////////////////////////////////////////////////////////

        //    // 1 & 2. Procura pela palavra "throw" seguida de espaço (ignora "if (...) " ou "else " antes)
        //    int throwIdx = -1;
        //    bool inQuotes = false;

        //    for (int i = 0; i <= span.Length - 6; i++)
        //    {
        //        if (span[i] == '\\' && inQuotes) { i++; continue; }
        //        if (span[i] == '"') { inQuotes = !inQuotes; continue; }
        //        if (inQuotes) continue;

        //        if (span[i] == 't' && span.Slice(i, 5).SequenceEqual("throw") && char.IsWhiteSpace(span[i + 5]))
        //        {
        //            if (i == 0 || (!char.IsLetterOrDigit(span[i - 1]) && span[i - 1] != '_'))
        //            {
        //                throwIdx = i;
        //                break;
        //            }
        //        }
        //    }

        //    if (throwIdx == -1)
        //        return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

        //    // Avança para logo após "throw " e atualiza o offset
        //    span = span.Slice(throwIdx + 6);
        //    offset += throwIdx + 6;

        //    ///////////////////////////////////////////////////////


        //    // 3. Trim left spaces before "new" - - advance to not WhiteSpace
        //    int spacesBeforeNew = 0;
        //    while (spacesBeforeNew < span.Length && char.IsWhiteSpace(span[spacesBeforeNew]))
        //        spacesBeforeNew++;

        //    span = span.Slice(spacesBeforeNew);
        //    offset += spacesBeforeNew;

        //    // 4. Check for "new" followed by a space or '('
        //    if (span.Length <= 3 || !span.StartsWith("new") || (!char.IsWhiteSpace(span[3]) && span[3] != '('))
        //        return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

        //    // 5. Look for parenthesis
        //    int startParenthesis = span.IndexOf('(');
        //    int endParenthesis = span.LastIndexOf(')');

        //    if (startParenthesis == -1 || endParenthesis <= startParenthesis)
        //        return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

        //    afterOpenParent = offset + startParenthesis + 1;
        //    beforeCloseParent = offset + endParenthesis;

        //    // 6. Locates the exact boundaries of the content within the parentheses
        //    int contentStart = startParenthesis + 1;
        //    int contentEnd = endParenthesis - 1;

        //    while (contentStart <= contentEnd && char.IsWhiteSpace(span[contentStart]))
        //        contentStart++;

        //    while (contentEnd >= contentStart && char.IsWhiteSpace(span[contentEnd]))
        //        contentEnd--;

        //    // 7. If it is empty (e.g.: throw new()), there is no message (msgStart and msgEnd become -1)
        //    if (contentStart > contentEnd)
        //        return new ExceptionMessagePosition(true, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

        //    // 8. Checks for valid string prefixes attached to the quotes: $"...", @"...", $@"...", or @$"..."
        //    if (span[contentStart] == '$')
        //    {
        //        contentStart++;
        //        if (contentStart <= contentEnd && span[contentStart] == '@')
        //            contentStart++;
        //    }
        //    else if (span[contentStart] == '@')
        //    {
        //        contentStart++;
        //        if (contentStart <= contentEnd && span[contentStart] == '$')
        //            contentStart++;
        //    }

        //    // 9. Checks for quotation marks and calculates the absolute positions of the message content.
        //    int contentLength = contentEnd - contentStart + 1;
        //    if (contentLength >= 2 && span[contentStart] == '"' && span[contentEnd] == '"')
        //    {
        //        messageStart = offset + contentStart + 1; // First character immediately after the opening quotation mark
        //        messageEnd = offset + contentEnd;     // Last character before the closing quotation mark
        //    }

        //    return new ExceptionMessagePosition(true, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

        //    //2.Um bug subtil no Passo 9 se houver aspas escapadas ou concatenação:
        //    //Imagina este statement:
        //    //throw new("texto 1" + "texto 2");
        //    //• span[contentStart] é '"'(a primeira aspa de "texto 1").
        //    //• span[contentEnd] é '"'(a última aspa de "texto 2").
        //    //• O teu if (span[contentStart] == '"' && span[contentEnd] == '"') vai achar que é uma única string, e vai marcar MessageStart no início de "texto 1" e MessageEnd no fim de "texto 2"(engolindo o " + " lá no meio!).
        //    //• Se depois fizeres sb.Insert(MessageStart, "[ERR-123] "), até funciona bem("[ERR-123] texto 1" + "texto 2"), mas se fizeres sb.Remove(MessageStart, length) para substituir a mensagem toda, vais apagar o " + "!

        //    // 9. Checks for quotation marks and calculates the absolute positions of the message content.
        //    //int contentLength = contentEnd - contentStart + 1;
        //    //if (contentLength >= 2 && span[contentStart] == '"' && span[contentEnd] == '"')
        //    //{
        //    //    // Garante que não há outra aspa no meio (ex: "a" + "b")
        //    //    bool hasInnerUnescapedQuote = false;
        //    //    for (int k = contentStart + 1; k < contentEnd; k++)
        //    //    {
        //    //        if (span[k] == '\\')
        //    //        {
        //    //            k++; // Salta o carácter escapado (ex: \")
        //    //            continue;
        //    //        }
        //    //        if (span[k] == '"')
        //    //        {
        //    //            hasInnerUnescapedQuote = true;
        //    //            break;
        //    //        }
        //    //    }

        //    //    if (!hasInnerUnescapedQuote)
        //    //    {
        //    //        messageStart = offset + contentStart + 1;
        //    //        messageEnd = offset + contentEnd - 1;
        //    //    }



        //    //e esta cena  ?!?!?!?!
        //    //if (content[0] == '$')
        //    //    content = content.Slice(1).Trim();


        //    //if (content.Length >= 2 && content[0] == '"' && content[^1] == '"')
        //    //{
        //    //    ReadOnlySpan<char> message = content.Slice(1, content.Length - 2);

        //    //    if (message.IsEmpty)
        //    //        return string.Empty;

        //    //    return message.Contains("\\\"", StringComparison.Ordinal)
        //    //        ? message.ToString().Replace("\\\"", "\"")
        //    //        : message.ToString();
        //    //}

        //}


        //private static string? GetExceptionMessage(StringBuilder stringBuilder, ExceptionMessagePosition exceptionMessagePosition)
        //{
        //    if (!exceptionMessagePosition.Found)
        //        return null;

        //    string? message = null;
        //    if (exceptionMessagePosition.StartMessage != -1)
        //    {
        //        // CASO 1: Tem string literal ("content" ou "")
        //        int msgLength = exceptionMessagePosition.EndMessage - exceptionMessagePosition.StartMessage + 1; // + 1?!?!
        //        message = msgLength > 0
        //            ? stringBuilder.ToString(exceptionMessagePosition.StartMessage, msgLength)
        //            : string.Empty;
        //    }
        //    else
        //    {
        //        // CASO 2 e 3: Não tem aspas (pode ser throw new() vazio ou throw new(Function()))
        //        int innerLength = exceptionMessagePosition.BeforeCloseParen - exceptionMessagePosition.AfterOpenParen;
        //        message = innerLength > 0
        //            ? stringBuilder.ToString(exceptionMessagePosition.AfterOpenParen, innerLength).Trim()
        //            : string.Empty;
        //    }
        //    //no caso de  () AfterOpenParen == BoforeCloseParen, StartMessage = -1 , 
        //    return message;
        //}


        ////Aqui está a GetNextUnitEnd reescrita totalmente em guard clauses(if + continue / return),
        ////sem um único else à vista.Fica muito mais limpa, linear e fácil de ler de cima para baixo:
        //static int GetNextUnitEndV2(StringBuilder code, int start)
        //{
        //    int parens = 0;
        //    bool inString = false;
        //    bool inVerbatimString = false;
        //    bool inChar = false;
        //    bool inLineComment = false;
        //    bool inBlockComment = false;

        //    for (int i = start; i < code.Length; i++)
        //    {
        //        char c = code[i];
        //        char next = (i + 1 < code.Length) ? code[i + 1] : '\0';

        //        // 1. Comentários ativos
        //        if (inLineComment)
        //        {
        //            if (c == '\n') return i + 1; // +1 (fim exclusivo)
        //            continue;
        //        }
        //        if (inBlockComment)
        //        {
        //            if (c == '*' && next == '/') return i + 2; // +2 (depois do '/')
        //            continue;
        //        }

        //        // 2. Strings e Chars ativos
        //        if (inVerbatimString)
        //        {
        //            if (c == '"' && next == '"') { i++; continue; }
        //            if (c == '"') inVerbatimString = false;
        //            continue;
        //        }
        //        if (inString)
        //        {
        //            if (c == '\\') { i++; continue; }
        //            if (c == '"') inString = false;
        //            continue;
        //        }
        //        if (inChar)
        //        {
        //            if (c == '\\') { i++; continue; }
        //            if (c == '\'') inChar = false;
        //            continue;
        //        }

        //        // 3. Abertura de comentários ou strings
        //        if (c == '/' && next == '/') { inLineComment = true; i++; continue; }
        //        if (c == '/' && next == '*') { inBlockComment = true; i++; continue; }
        //        if (c == '@' && next == '"') { inVerbatimString = true; i++; continue; }
        //        if (c == '"') { inString = true; continue; }
        //        if (c == '\'') { inChar = true; continue; }

        //        // 4. Delimitadores de código
        //        if (c == '(') { parens++; continue; }
        //        if (c == ')') { parens--; continue; }

        //        if (parens > 0) continue;

        //        if (c == ';' || c == '{' || c == '}') return i + 1; // +1 (depois do ';', '{' ou '}')
        //    }

        //    return code.Length; // sem o -1
        //}

        //static int GetNextUnitEndV1(StringBuilder code, int start)
        //{
        //    int parens = 0;
        //    bool inString = false;
        //    bool inVerbatimString = false;
        //    bool inChar = false;
        //    bool inLineComment = false;
        //    bool inBlockComment = false;

        //    for (int i = start; i < code.Length; i++)
        //    {
        //        char c = code[i];
        //        char next = (i + 1 < code.Length) ? code[i + 1] : '\0';

        //        // 1. Comentários
        //        if (inLineComment)
        //        {
        //            if (c == '\n') return i + 1;
        //            continue;
        //        }
        //        if (inBlockComment)
        //        {
        //            if (c == '*' && next == '/') { inBlockComment = false; return i + 2; }
        //            continue;
        //        }

        //        // 2. Strings e Chars
        //        if (inVerbatimString)
        //        {
        //            if (c == '"' && next == '"') { i++; continue; }
        //            if (c == '"') inVerbatimString = false;
        //            continue;
        //        }
        //        if (inString)
        //        {
        //            if (c == '\\') { i++; continue; }
        //            if (c == '"') inString = false;
        //            continue;
        //        }
        //        if (inChar)
        //        {
        //            if (c == '\\') { i++; continue; }
        //            if (c == '\'') inChar = false;
        //            continue;
        //        }

        //        // 3. Detetar início de comentários ou strings
        //        if (c == '/' && next == '/') { inLineComment = true; i++; continue; }
        //        if (c == '/' && next == '*') { inBlockComment = true; i++; continue; }
        //        if (c == '@' && next == '"') { inVerbatimString = true; i++; continue; }
        //        if (c == '"') { inString = true; continue; }
        //        if (c == '\'') { inChar = true; continue; }

        //        // 4. Delimitadores de código C#
        //        if (c == '(') parens++;
        //        else if (c == ')') parens--;
        //        else if (parens == 0)
        //        {
        //            if (c == ';' || c == '{' || c == '}')
        //            {
        //                return i + 1;
        //            }
        //        }
        //    }

        //    return code.Length;
        //}


        /// ///////////////////////////////////////////////////

        //private static string GenerateCodeFormat(ParametersData parametersData)
        //{
        //    int len = parametersData.CodePattern.Length;
        //    // domains of possible characters for '?'
        //    char[] result = new char[len];

        //    for (int i = 0; i < len; i++)
        //    {
        //        if (parametersData.CodePattern[i] == '?')
        //        {
        //            //result[i] = charsDomain[Random.Shared.Next(charsDomain.Length)]; //same for all
        //            if (i % 2 == 0) //IsEven 
        //                result[i] = CharsDomainEven[Random.Shared.Next(CharsDomainEven.Length)];
        //            else
        //                result[i] = CharsDomainOdd[Random.Shared.Next(CharsDomainOdd.Length)];
        //        }
        //        else
        //            result[i] = parametersData.CodePattern[i];
        //    }

        //    return new string(result);
        //}

        //public static string GenerateCodeFromMaskRegEx()
        //{
        //    //        private const string UppercaseLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        //    //private const string LowercaseLetters = "abcdefghijklmnopqrstuvwxyz";
        //    //private const string AllLetters = UppercaseLetters + LowercaseLetters;
        //    //private const string Digits = "0123456789";
        //    //private const string Alphanumeric = AllLetters + Digits;

        //    const string letras = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        //    const string numeros = "0123456789";

        //    // No .NET 6 ou superior, podes usar Random.Shared diretamente
        //    char c1 = letras[Random.Shared.Next(letras.Length)];
        //    char c2 = numeros[Random.Shared.Next(numeros.Length)];
        //    char c3 = letras[Random.Shared.Next(letras.Length)];
        //    char c4 = numeros[Random.Shared.Next(numeros.Length)];
        //    char c5 = letras[Random.Shared.Next(letras.Length)];

        //    return "";
        //    //return $"[ERR-{c1}{c2}{c3}{c4}{c5}] ";
        //}

        //private static bool HasValidCodeFormat(ParametersData parametersData, string text)
        //{
        //    if (text.Length < parametersData.CodePattern.Length)
        //        return false;

        //    int len = text.Length;

        //    for (int i = 0; i < len; i++)
        //    {
        //        char ccf = parametersData.CodePattern[i];
        //        char ctx = text[i];

        //        if (parametersData.CodePattern[i] != '?' && text[i] != parametersData.CodePattern[i])
        //            return false;
        //    }

        //    return true;
        //}

        private static bool ValidCodeFormatRegEx(ParametersData parametersData, string text)
        {
            if (text.Length < parametersData.CodePattern.Length)
                return false;

            //5 de comprimento, cada um pode ser letras ou numeros e espaço no fim
            // @"^\[ERR-[a-zA-Z0-9]{5}\] $";

            //5 de comprimento, cada um pode ser letras grandes ou numeros e espaço no fim
            // @"^\[ERR-[A-Z0-9]{5}\] $";

            //5 de comprimento, 1 letra grande, 2 numero, 3 letra grande, 4, numero, 5 letra grande e espaço no fim
            // @"^\[ERR-[A-Z][0-9][-zA-Z][0-9][a-zA-Z]\] $";

            //bool isValid = Regex.IsMatch(text, pattern);    // true

            return true;
        }

        private static int InsertErrorCode(StringBuilder stringbuilder, int pos, string data)
        {
            stringbuilder.Insert(pos, data);

            return data.Length;
        }
    }
}
