using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.IO;
using System.Net;
using System.Runtime.ConstrainedExecution;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

//Programming without a "functional paradigm" (and *prop drilling* / "intermediary" components).
//Architectural decision: Accessing fields *versus* passing parameters in private methods.
//
//Decisão de Arquitetura: Acesso a Fields vs. Passagem de Parâmetros em Métodos Privados
//Optou-se por aceder diretamente aos fields da classe nos métodos privados em vez de passar os dados por parâmetro.
//• Manutenibilidade: Evita o repasse desnecessário de parâmetros em cadeia (prop drilling / Middle Man) entre métodos pai, filho e neto que apenas transportam dados sem os usar.
//• Legibilidade: Mantém as assinaturas dos métodos internos limpas, focadas apenas nos argumentos que variam a cada chamada.
//• Segurança e Performance: Os fields de instância são marcados como readonly sempre que possível para garantir imutabilidade após o construtor, sem qualquer penalização de performance face à passagem por argumento.
//• Exceção: Apenas métodos utilitários totalmente independentes do estado da classe devem ser marcados como private static e receber parâmetros explicitamente.
//
//Guarda esta regra de bolso de 5 segundos para o dia a dia:
//1.Tem lógica de negócio, serviços ou muitos campos (DTOs, Entidades)? ➔ class (ou record se for só dados imutáveis).
//2.É um retorno rápido de 2 ou 3 valores entre métodos privados? ➔ (Tipo1, Tipo2) (ValueTuple). Zero trabalho, zero lixo na memória.
//3. É um pacote pequeno (até 3 ou 4 campos) usado muitas vezes dentro de loops ou fluxos internos? ➔ readonly record struct (como o teu SourceData).

//ArgumentNullException.ThrowIfNull("regexPattern");  //esta forma de lançar exception leva a grande reformulação

namespace UpdateSourceCodeExceptions
{
  

    internal class Program
    {
        //ArgumentException.ThrowIfNullOrWhiteSpace(regexPattern);  //poderá ter de reformular todo o codigo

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

        private const string CharsDomain = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"; //^\[ERR-[a-zA-Z0-9]{5}\] $
        //string texto = "[ERR-A1B2C] ";
        //string padrao = @"^\[ERR-[a-zA-Z0-9]{5}\] $";
        //string padrao = @"^\[ERR-[a-zA-Z][0-9][a-zA-Z][0-9][a-zA-Z]\] $";
        //bool isValido = Regex.IsMatch(texto, padrao); // Retorna true

        //1. [a-zA-Z] — 1º?: apenas uma letra
        //2. [0 - 9] — 2º?: apenas um número
        //3. [a-zA-Z] — 3º?: apenas uma letra
        //4. [0 - 9] — 4º?: apenas um número
        private const string CharsDomainEven = "0123456789"; //0
        private const string CharsDomainOdd = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"; //?
        private const string DefultCodeFormat = "[ERR-?????] "; // "?" is variable char
         //private const string DefultCodePattern = "@\"^\\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\\] $\";"; // "?" is variable char

        //explanation:
        //^     begin char
        // \[   treats it only as a character (constant char)
        //ERR-  constants caracters
        //[     open roles
        //[A-Z] calculate char in Large letters
        //[0-9] calculate char in Digits
        //repeat, repeat, repeat (total 5 chars)
        //]     close roles
        //      one space constant char
        //$     end char
        private const string DefultCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";

        //parameters
        //private static string _projectDir = string.Empty;
        //private static string _codeFormat = string.Empty;

        //private static StringBuilder? _stringBuilder;
        //private static Encoding _originalEncoding = Encoding.UTF8;
        private static ErrorCodeRegexHelper? _errorCodeRegexHelper;
        public static int Main(string[] args)
        {
            _errorCodeRegexHelper = new ErrorCodeRegexHelper(DefultCodePattern);
            string ress = _errorCodeRegexHelper.Generate();


            //string ress2 = ErrorCodeRegexHelper..GenerateFromRegex(DefultCodePattern);



            if (args.Length == 0 || args.Length > 2)
            {
                Console.WriteLine("Error: Parameters needed: $(ProjectDir), option codeFormat.");
                return 1;
            }

            //Path.GetFullPath limpa o "." extra e devolve o caminho limpo
            string projectDir = Path.GetFullPath(args[0]);
            projectDir = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\SequencialFixedFile\SequenciaFixedlFile";

            string codeFormat = DefultCodeFormat;
            if (args.Length == 2)
                codeFormat = args[1];

            //Validate ProjectDir
            if (!ValidateProjectFolder(projectDir))
            {
                Console.WriteLine($"Error: Folder not exists:'{projectDir}'.");
                return 1;
            }

            //Validate CodeFormat
            if (!ValidateCodeFormat(codeFormat))
            {
                Console.WriteLine($"Error: 'CodeFormat' must contain at least one character '?'.");
                return 1;
            }

            Console.WriteLine($"Project to process: {projectDir}");
            Console.WriteLine($"CodeFormat to apply   : {codeFormat}");

            // Exemple: read file inside folder project
            //string configPath = Path.Combine(projectDir, "appsettings.json");

            ParametersData parametersData = new(projectDir, codeFormat);

            //tests
            TestsFor_ProcessLine();


            int result = ProcessProject(parametersData);


            //string sourceFile = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\SequencialFixedFile\SequenciaFixedlFile\SequentialFixedFile.cs";
            //ReadSourceFile(sourceFile);
            //ProcessSourceFile();
            ////RewriteSourceFile();

            return 0;

        }
        private static bool ValidateProjectFolder(string projectFolder)
        {
            return Directory.Exists(projectFolder);
        }

        private static bool ValidateCodeFormat(string codeFormat)
        {
            int len = codeFormat.Length;

            for (int i = 0; i < len; i++)
            {
                if (codeFormat[i] == '?')
                    return true;
            }

            return false;
        }

        private static int ProcessProject(ParametersData parametersData)
        {
            string[] sourceFileArray = Directory.GetFiles(parametersData.ProjectDir, "*.cs", SearchOption.AllDirectories);

            foreach (string sourceFile in sourceFileArray)
            {
                string shortFolder = sourceFile.Replace($"{parametersData.ProjectDir}{System.IO.Path.DirectorySeparatorChar}", "");

                //folder exception
                if (shortFolder.StartsWith("bin"))
                    continue;

                if (shortFolder.StartsWith("obj"))
                    continue;

                if (shortFolder.EndsWith(".Designer.cs"))
                    continue;

                int res = ProcessSourceFile(parametersData, sourceFile);
            }

            return 0;
        }

        private static int ProcessSourceFile(ParametersData parametersData, string sourceFile)
        {
            //Backup file 
            //File.Copy(sourceFile, $"{sourceFile}.back", true);

            SourceData sourceData = ReadSourceFile(sourceFile);
 
            ProcesSourceContent(parametersData, sourceData); //passar a stringbuilder

            RewriteSourceFile(sourceData);

            return 0;
        }

        private static void ProcesSourceContent(ParametersData parametersData, SourceData sourceData)
        {
            if (sourceData.StringBuilder == null) return;

            int pos = 0;
            int len = sourceData.StringBuilder.Length;

            while (pos < len)
            {
                /// 1. Salta espaços e linhas em branco antes da próxima instrução
                while (pos < sourceData.StringBuilder.Length && char.IsWhiteSpace(sourceData.StringBuilder[pos]))
                    pos++;

                if (pos >= len)
                    break;

                // Apanha a próxima instrução (ou cabeçalho de bloco como 'if (...) {')
                // 2. Pede à função o índice final desta instrução
                int end = GetNextUnitEnd(sourceData.StringBuilder, pos);

                // 3. Aqui tens a instrução completa entre [pos] e [end]
                int length = (end - pos) + 1;

                // string statement = code.ToString(pos, length); // (só se precisares de a ler como string)
                // --- Fazes aqui a tua verificação e o code.Insert(...) ---
                ProcessStatement(parametersData, sourceData,pos, end);

                // 4. Avança para a instrução seguinte (soma o que inseriste, se tiveres inserido texto)
                string statement = sourceData.StringBuilder.ToString(pos, length);

                Console.WriteLine($"STATEMENT...");
                Console.WriteLine($"[{pos}..{end}] -> {statement}\n");

                pos = end + 1;
            }

            Console.WriteLine($"TERMINATE...");
        }



        private static SourceData ReadSourceFile(string sourceFile)
        {
            // 1. Obtém o tamanho exato do ficheiro para pré-alocar a memória no StringBuilder
            long fileSize = new FileInfo(sourceFile).Length;
            StringBuilder stringBuilder = new((int)fileSize);
            Encoding? originalEncoding;

            // 2. Lê o ficheiro em pequenos blocos de 4 KB (sem criar uma string gigante)
            // O 'detectEncodingFromByteOrderMarks: true' garante que mantém o UTF-8/BOM original
            using (StreamReader streamReader = new(sourceFile, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            {
                char[] buffer = new char[4096];
                int charsRead;

                while ((charsRead = streamReader.Read(buffer, 0, buffer.Length)) > 0)
                {
                    stringBuilder.Append(buffer, 0, charsRead);
                }

                // Guarda a codificação detetada para usar mais tarde ao gravar
                originalEncoding = streamReader.CurrentEncoding;
            }

            // Neste ponto, 'sb' tem o ficheiro todo pronto a ser navegado via sb[i]
            Console.WriteLine($"Ficheiro carregado com sucesso. Total de caracteres: {stringBuilder.Length}");

            return new SourceData(sourceFile, stringBuilder, originalEncoding);
        }


        private static void RewriteSourceFile(SourceData sourceData)
        {
            if (sourceData.StringBuilder == null) return;

            using (var streamWriter = new StreamWriter(sourceData.FileName, append: false, sourceData.Encoding))
            {
                char[] buffer = new char[4096];

                for (int i = 0; i < sourceData.StringBuilder.Length; i += buffer.Length)
                {
                    int blockSize = Math.Min(buffer.Length, sourceData.StringBuilder.Length - i);
                    sourceData.StringBuilder.CopyTo(i, buffer, 0, blockSize);
                    streamWriter.Write(buffer, 0, blockSize);
                }
            }
        }

        private static void ProcessStatement(ParametersData parametersData, SourceData sourceData, int startAt, int endAt)
        {

            //throw new SequentialFixedFileException($"'fileName'=[{_fileName}] not exists or not valid.");

            if (sourceData.StringBuilder == null) return;

            int length = (endAt - startAt) + 1;

            string statement = sourceData.StringBuilder.ToString(startAt, length); // (só se precisares de a ler como string)

            //mudar o nome da func
            string? res = ProcessLine(parametersData, sourceData, statement);

            if (res != null)
                return;

            //// Exemplo: encontraste a palavra "var resultado" no índice 120
            //int inicioInstrucao = 120;
            //int fimInstrucao = EncontrarFimDaInstrucao(sb, inicioInstrucao);

            //// Calcular o tamanho total da instrução (mesmo que tenha 10 linhas)
            //int tamanho = (fimInstrucao - inicioInstrucao) + 1;

            //// Podes ler a instrução inteira (se precisares de a analisar)
            //string instrucaoCompleta = sb.ToString(inicioInstrucao, tamanho);

            //// Ou apagá-la / substituí-la diretamente no StringBuilder sem criar strings extra:
            //sb.Remove(inicioInstrucao, tamanho);
            //sb.Insert(inicioInstrucao, "var resultado = NovoMetodo();");









        }

        private static string? ProcessLine(ParametersData parametersData, SourceData sourceData, string statement)
        {
            int pos;

            ////is a empty line
            //string temp = statement.Trim();
            //if (temp.Length == 0)
            //    return null;

            ////is aComment line
            //if (line.StartsWith("//"))
            //    return null;

            //throw new
            pos = GetThrowNNewEndPosition(statement);
            if (pos == -1)
                return null;

           // pos = GetThrowNNewEndPosition(statement);
           // if (pos == -1)
           //     return null;

            //throw line
            //tenho de prever que throw \newline new \newline 
            //pos = line.IndexOf("throw new");
            //if (pos == -1)
            //    return null;

            //Exception
            //pos is in Exception Start Position. no need GetExceptionStartPosition
            pos = GetExceptionEndPosition(statement, pos);

            //Message
            int posI = GetMessageStartPosition(statement, pos);
            int posE = GetMessageEndPosition(statement);

            //inside () or (""), or ($"")
            string message = GetMessage(statement, posI, posE);

            //Exist codeFormat inside message
            //bool hasCodeFomat = HasValidCodeFormat(message);
            //if (hasCodeFomat)
            //    return null;

            //Generate and insert
            string newCode = "";// GenerateCodeFormat();

            string? newLine;

            switch (message.Length)
            {
                case 0:
                    newLine = statement.Insert(posI, $"\"{newCode.Trim()}\"");
                    break;
                case 1:
                    newLine = null;
                    break;
                case 2:
                    newLine = statement.Insert(posI + 1, newCode.Trim()); //apenas ""
                    break;
                //case > 2:
                    //if (HasValidCodeFormat(message))
                    //    newLine = null;
                    //else
                    //    newLine = statement.Insert(posI + 1, newCode); //"with content"
                    //break;
                default:
                    newLine = null;
                    break;
            }

            return newLine;
        }



        private static string GenerateCodeFormat(ParametersData parametersData)
        {
            int len = parametersData.CodePattern.Length;
            // domains of possible characters for '?'
            char[] result = new char[len];

            for (int i = 0; i < len; i++)
            {
                if (parametersData.CodePattern[i] == '?')
                {
                    //result[i] = charsDomain[Random.Shared.Next(charsDomain.Length)]; //same for all
                    if (i % 2 == 0) //IsEven 
                        result[i] = CharsDomainEven[Random.Shared.Next(CharsDomainEven.Length)];
                    else
                        result[i] = CharsDomainOdd[Random.Shared.Next(CharsDomainOdd.Length)];
                }
                else
                    result[i] = parametersData.CodePattern[i];
            }

            return new string(result);
        }

        public static string GenerateCodeFromMaskRegEx()
        {
            //        private const string UppercaseLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            //private const string LowercaseLetters = "abcdefghijklmnopqrstuvwxyz";
            //private const string AllLetters = UppercaseLetters + LowercaseLetters;
            //private const string Digits = "0123456789";
            //private const string Alphanumeric = AllLetters + Digits;

            const string letras = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string numeros = "0123456789";

            // No .NET 6 ou superior, podes usar Random.Shared diretamente
            char c1 = letras[Random.Shared.Next(letras.Length)];
            char c2 = numeros[Random.Shared.Next(numeros.Length)];
            char c3 = letras[Random.Shared.Next(letras.Length)];
            char c4 = numeros[Random.Shared.Next(numeros.Length)];
            char c5 = letras[Random.Shared.Next(letras.Length)];

            return "";
            //return $"[ERR-{c1}{c2}{c3}{c4}{c5}] ";
        }

        private static bool HasValidCodeFormat(ParametersData parametersData, string text)
        {
            if (text.Length < parametersData.CodePattern.Length)
                return false;

            int len = text.Length;

            for (int i = 0; i < len; i++)
            {
                char ccf = parametersData.CodePattern[i];
                char ctx = text[i];

                if (parametersData.CodePattern[i] != '?' && text[i] != parametersData.CodePattern[i])
                    return false;
            }

            return true;
        }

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


        private static int GetMessageEndPosition(string line)
        {
            int pos = line.LastIndexOf(')');

            return pos;
        }

        private static string GetMessage(string line, int startAt, int endAt)
        {
            string tmp = line.Substring(startAt, endAt - startAt);

            ///////////////_=AdvanceWhileSpaceAvailable(ne, int startAt)

            int t = endAt - startAt;

            for (int i = startAt; i < endAt; i++)
            {
                char chr1 = line[i];
                if (chr1 != ' ')
                {
                    startAt += i;
                    break;
                }
            }


            char chr = line[startAt];
            if (chr == '$')
                startAt++;

            chr = line[startAt];
            if (chr == '"')
                startAt++;

            chr = line[endAt];
            if (chr == '"')
                endAt--;

            string temp = line.Substring(startAt, endAt - startAt); //line[startAt..endAt];

            ////throw new()
            ////throw new Exception()
            //pos = temp.IndexOf("Exception");
            //if (pos == -1)
            //    pos = 0;


            ////prever não encontrar
            //int posI = temp.IndexOf("(", pos);
            //int posE = temp.LastIndexOf(")");

            //posI++;

            //temp = temp.Substring(posI, posE - posI);

            ////posAdd = posAdd + posI;


            return temp;
        }

        private static int GetMessageStartPosition(string line, int startAt)
        {
            int pos;
            //string temp = line.Substring(startAt);

            //prever não encontrar
            //pos = temp.IndexOf("(", startAt);
            pos = line.IndexOf('(', startAt);

            char chr = line[pos + 1];
            if (chr == '$')
                pos++;

            pos++;

            return pos;
        }

        private static int GetExceptionEndPosition(string line, int startAt)
        {
            int pos = line.IndexOf("Exception", startAt);

            if (pos == -1)
                pos = startAt;
            else
                pos = pos + "Exception".Length; // pos += "Exception".Length;

            return pos;
        }

        private static int GetThrowNNewEndPosition(string line)
        {
            //Problem !!! tenho de prever que throw \newline new \newline
            //catch
            //{
            //    throw
            //    new
            //    Exception("xpto");
            //}

            int pos = line.IndexOf("throw "); //with space at last !!!

            if (pos == -1)
                return -1;

            pos = pos + "throw ".Length;     // pos += "throw new".Length;
            pos = AdvanceWhileSpaceAvailable(line, pos);

            string snew = line.Substring(pos, 3);// pode dar erro
            if (snew != "new")
                return -1;

            pos = pos + "new".Length; // pos += "throw new".Length;

            pos = AdvanceWhileSpaceAvailable(line, pos);

            return pos;
        }

        private static int AdvanceWhileSpaceAvailable(string line, int startAt)
        {
            int endAt = line.Length;

            for (int i = startAt; i < endAt; i++)
            {
                char chr1 = line[i];
                if (chr1 != ' ')
                    return i;
            }

            return startAt;
        }


  



        //Aqui está a GetNextUnitEnd reescrita totalmente em guard clauses(if + continue / return),
        //sem um único else à vista.Fica muito mais limpa, linear e fácil de ler de cima para baixo:
        static int GetNextUnitEndNovo(StringBuilder code, int start)
        {
            int parens = 0;
            bool inString = false;
            bool inVerbatimString = false;
            bool inChar = false;
            bool inLineComment = false;
            bool inBlockComment = false;

            for (int i = start; i < code.Length; i++)
            {
                char c = code[i];
                char next = (i + 1 < code.Length) ? code[i + 1] : '\0';

                // 1. Comentários ativos
                if (inLineComment)
                {
                    if (c == '\n') return i;
                    continue;
                }
                if (inBlockComment)
                {
                    if (c == '*' && next == '/') return i + 1;
                    continue;
                }

                // 2. Strings e Chars ativos
                if (inVerbatimString)
                {
                    if (c == '"' && next == '"') { i++; continue; }
                    if (c == '"') inVerbatimString = false;
                    continue;
                }
                if (inString)
                {
                    if (c == '\\') { i++; continue; }
                    if (c == '"') inString = false;
                    continue;
                }
                if (inChar)
                {
                    if (c == '\\') { i++; continue; }
                    if (c == '\'') inChar = false;
                    continue;
                }

                // 3. Abertura de comentários ou strings
                if (c == '/' && next == '/') { inLineComment = true; i++; continue; }
                if (c == '/' && next == '*') { inBlockComment = true; i++; continue; }
                if (c == '@' && next == '"') { inVerbatimString = true; i++; continue; }
                if (c == '"') { inString = true; continue; }
                if (c == '\'') { inChar = true; continue; }

                // 4. Delimitadores de código
                if (c == '(') { parens++; continue; }
                if (c == ')') { parens--; continue; }

                if (parens > 0) continue;

                if (c == ';' || c == '{' || c == '}') return i;
            }

            return code.Length - 1;
        }

        static int GetNextUnitEnd(StringBuilder code, int start)
        {
            int parens = 0; // Conta ( ) para não parar nos ';' dentro de um 'for (int i=0; ...)'
            bool inString = false;
            bool inVerbatimString = false; // Suporta @"..."
            bool inChar = false;
            bool inLineComment = false;
            bool inBlockComment = false;

            for (int i = start; i < code.Length; i++)
            {
                char c = code[i];
                char next = (i + 1 < code.Length) ? code[i + 1] : '\0';

                // 1. Comentários
                if (inLineComment)
                {
                    if (c == '\n') return i; // Devolve o comentário como uma unidade ou ignora
                    continue;
                }
                if (inBlockComment)
                {
                    if (c == '*' && next == '/') { inBlockComment = false; i++; return i; }
                    continue;
                }

                // 2. Strings e Chars
                if (inVerbatimString)
                {
                    if (c == '"' && next == '"') { i++; continue; } // Aspas duplas escapadas ""
                    if (c == '"') inVerbatimString = false;
                    continue;
                }
                if (inString)
                {
                    if (c == '\\') { i++; continue; } // Ignora \"
                    if (c == '"') inString = false;
                    continue;
                }
                if (inChar)
                {
                    if (c == '\\') { i++; continue; } // Ignora \'
                    if (c == '\'') inChar = false;
                    continue;
                }

                // 3. Detetar início de comentários ou strings
                if (c == '/' && next == '/') { inLineComment = true; i++; continue; }
                if (c == '/' && next == '*') { inBlockComment = true; i++; continue; }
                if (c == '@' && next == '"') { inVerbatimString = true; i++; continue; }
                if (c == '"') { inString = true; continue; }
                if (c == '\'') { inChar = true; continue; }

                // 4. Delimitadores de código C#
                if (c == '(') parens++;
                else if (c == ')') parens--;
                else if (parens == 0)
                {
                    // ';' termina uma instrução normal (mesmo que tenha 10 linhas)
                    // '{' termina o cabeçalho de uma classe/método/if para entrar lá dentro
                    // '}' fecha o bloco atual
                    if (c == ';' || c == '{' || c == '}')
                    {
                        return i;
                    }
                }
            }

            return code.Length - 1;
        }

        public static int EncontrarFimDaInstrucao(StringBuilder sb, int inicio)
        {
            int chavetas = 0;       // Conta níveis de { }
            int parenteses = 0;     // Conta níveis de ( ) (útil para 'for (int i=0; i<10; i++)')
            bool emString = false;
            bool emChar = false;
            bool emComentarioLinha = false;
            bool emComentarioBloco = false;

            for (int i = inicio; i < sb.Length; i++)
            {
                char c = sb[i];
                char proximo = (i + 1 < sb.Length) ? sb[i + 1] : '\0';

                // 1. Gerir Comentários de Linha (// ...)
                if (emComentarioLinha)
                {
                    if (c == '\n') emComentarioLinha = false;
                    continue;
                }

                // 2. Gerir Comentários de Bloco (/* ... */)
                if (emComentarioBloco)
                {
                    if (c == '*' && proximo == '/')
                    {
                        emComentarioBloco = false;
                        i++; // Salta o '/'
                    }
                    continue;
                }

                // 3. Gerir Strings ("...") e Chars ('...')
                if (emString)
                {
                    if (c == '\\') { i++; continue; } // Ignora caracteres escapados como \"
                    if (c == '"') emString = false;
                    continue;
                }
                if (emChar)
                {
                    if (c == '\\') { i++; continue; } // Ignora \'
                    if (c == '\'') emChar = false;
                    continue;
                }

                // 4. Detetar início de comentários ou aspas
                if (c == '/' && proximo == '/') { emComentarioLinha = true; i++; continue; }
                if (c == '/' && proximo == '*') { emComentarioBloco = true; i++; continue; }
                if (c == '"') { emString = true; continue; }
                if (c == '\'') { emChar = true; continue; }

                // 5. Contar parênteses e chavetas
                if (c == '(') parenteses++;
                else if (c == ')') parenteses--;
                else if (c == '{') chavetas++;
                else if (c == '}')
                {
                    chavetas--;
                    // Se fechou a última chaveta de um bloco (ex: if, while, método), a instrução acabou aqui
                    if (chavetas == 0 && parenteses == 0)
                    {
                        return i;
                    }
                }
                // 6. Fim de instrução simples (;) fora de chavetas e parênteses
                else if (c == ';' && chavetas == 0 && parenteses == 0)
                {
                    return i;
                }
            }

            return sb.Length - 1; // Caso chegue ao fim do ficheiro
        }









        /// <summary>
        /// TESTS
        /// </summary>
        private static void TestsFor_ProcessLine()
        {
            //string testIn = string.Empty;
            //string? testOut;

            //testIn = "                throw    new   (     \"aa\"        );";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new();"; //OK
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new(\"\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new($\"\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new(\"aa\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new($\"bb\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new(\"[ERR-P7S5O] cc\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new($\"[ERR-L2N3Q] dd\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);


            //testIn = "                throw new Exception();";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new Exception(\"\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new Exception($\"\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new Exception(\"aa\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new Exception($\"bb\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new Exception(\"[ERR-Q8P4N] cc\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //testIn = "                throw new Exception($\"[ERR-F1V3E] dd\");";
            //Console.WriteLine(testIn);
            //testOut = ProcessLine(testIn);
            //Console.WriteLine(testOut);

            //Console.WriteLine("END");
            ////Tests END
        }





    }









}
