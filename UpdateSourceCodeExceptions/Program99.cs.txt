//using System.ComponentModel.Design;
//using System.Diagnostics;
//using System.Dynamic;
//using System.Numerics;
//using System.Runtime.InteropServices;
//using System.Runtime.Serialization;
//using System.Text;
//using System.Xml;
//using static System.Net.Mime.MediaTypeNames;
//using static System.Runtime.InteropServices.JavaScript.JSType;

//namespace UpdateSourceCodeExceptions
//{
//    internal class Program
//    {
//        //MSBuild Properties) or Build Macros
//        //$(Configuration) Configuração ativa da compilação.Debug ou Release
//        //$(Platform) Plataforma alvo definida.AnyCPU, x86 ou x64
//        //$(ProjectDir) Caminho completo da pasta do projeto.C:\Projetos\MinhaApp\
//        //$(SolutionDir) Caminho completo da pasta da solução.C:\Projetos\
//        //$(TargetDir) Pasta de destino onde o ficheiro final é gerado.	C:\Projetos\MinhaApp\bin\Debug\
//        //$(ProjectName) Nome do projeto atual.	MinhaApp

//        //call "$(ProjectDir)meu_script.bat" "$(Configuration)" "$(TargetDir)"
//        //powershell -ExecutionPolicy Bypass -File "$(ProjectDir)script.ps1" -Config "$(Configuration)" -OutPath "$(TargetDir)"
//        //"C:\Caminho\Para\SuaApp.exe" "$(ProjectDir)."

//        private const string CharsDomain = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
//        private const string CharsDomainEven = "0123456789";
//        private const string CharsDomainOdd = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
//        private const string PhraseException = "Exception";
//        private const string PhraseThrowNew = "throw new";
//        private const string DefultCodeFormat = "[ERR-?????] "; // "?" variable char

//        private static string _projectDir = string.Empty;
//        private static string _codeFormat = "[ERR-?????] "; // "?" variable char

//        public static int Main(string[] args)
//        {
//            if (args.Length == 0 || args.Length > 2)
//            {
//                Console.WriteLine("Error: Parameters needed: $(ProjectDir), option codeFormat.");
//                //return 1;
//            }

//            //Path.GetFullPath limpa o "." extra e devolve o caminho limpo
//            _projectDir = Path.GetFullPath(args[0]);
//            _projectDir = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\SequencialFixedFile\SequenciaFixedlFile";

//            if (args.Length == 1)
//                _codeFormat = DefultCodeFormat;

//            if (args.Length == 2)
//                _codeFormat = args[1];

//            //Validate ProjectDir
//            if (!ValidateProjectDirParameter())
//                if (!Directory.Exists(_projectDir))
//            {
//                Console.WriteLine($"Error: Folder not exists:'{_projectDir}'.");
//                return 1;
//            }

//            //Validate CodeFormat
//            if (!ValidCodeFormatParameter())
//            {
//                Console.WriteLine($"Error: 'CodeFormat' must contain at least one character '?'.");
//                return 1;
//            }

//            Console.WriteLine($"Project to process: {_projectDir}");
//            Console.WriteLine($"Format to apply   : {_codeFormat}");

//            // Exemple: read file inside folder project
//            //string configPath = Path.Combine(projectDir, "appsettings.json");

//            int result = ProcessProject();

//            return result;
//        }

//        private static bool ValidateProjectDirParameter()
//        {
//            return Directory.Exists(_projectDir);
//        }

//        private static bool ValidCodeFormatParameter()
//        {
//            int len = _codeFormat.Length;

//            for (int i = 0; i < len; i++)
//            {
//                if (_codeFormat[i] == '?')
//                    return true;
//            }

//            return false;
//        }

//        private static bool HasValidCodeFormat(string text)
//        {
//            if (text.Length < _codeFormat.Length)
//                return false;

//            int len = text.Length;
//            for (int i = 0; i < len; i++)
//            {
//                if (_codeFormat[i] != '?' && text[i] != _codeFormat[i])
//                    return false;
//            }

//            return true;
//        }

//        //private static int GetTotaltariableEntries()
//        //{
//        //    int totalEntries = 0;

//        //    foreach (char c in _codeFormat)
//        //    {
//        //        if (c == '?')
//        //            totalEntries++;
//        //    }

//        //    return totalEntries;
//        //}

//        private static int ProcessProject()
//        {
//            string[] sourceFileArray = Directory.GetFiles(_projectDir, "*.cs", SearchOption.AllDirectories);

//            foreach (string sourceFile in sourceFileArray)
//            {
//                string shortFolder = sourceFile.Replace($"{_projectDir}{System.IO.Path.DirectorySeparatorChar}", "");

//                //folder exception
//                if (shortFolder.StartsWith("bin"))
//                    continue;
//                if (shortFolder.StartsWith("obj"))
//                    continue;

//                //if ().Designer.cs
//                _ = ProcessSourceFile(sourceFile);
//            }

//            return 0;
//        }

//        private static int ProcessSourceFile(string sourceFile)
//        {
//            //Backup file 
//            //File.Copy(sourceFile, $"{sourceFile}.back", true);


//            string[] sourceCodeArray = File.ReadAllLines(sourceFile, Encoding.UTF8);
//            int numberLines = sourceCodeArray.Length;

//            for (int i = 0; i < numberLines; i++)
//            {

//                string? newLine = ProcessLine(sourceCodeArray[i]);
//                if (newLine != null)
//                    sourceCodeArray[i] = newLine;
//            }

//            // File.WriteAllLines(sourceFile, sourceCodeArray, Encoding.UTF8);

//            return 0;
//        }

//        bool _hasThrow = false;
//        bool _hasNew = false;
//        bool _hasException = false;


//        private static int GetMessageEndPosition(string line)
//        {
//            int pos = line.LastIndexOf(")");

//            return pos;
//        }

//        private static int GetMessageStartPosition(string line, int startAt)
//        {
//            int pos;
//            string temp = line.Substring(startAt);

//            //throw new()
//            //throw new Exception()
//            //pos = temp.IndexOf("Exception");
//            //if (pos == -1)
//            //    pos = 0;


//            //prever não encontrar
//            //pos = temp.IndexOf("(", startAt);
//            pos = line.IndexOf("(", startAt);

//            char chr = line[pos + 1];
//            if (chr == '$')
//                pos++;

//            pos++;

//            return pos;
//        }

//        /// <summary>
//        /// All constructors of class derived from Exception must have first argument : string Message 
//        /// </summary>
//        /// <param name="line"></param>
//        /// <param name="startAt"></param>
//        /// <returns></returns>
//        private static string GetMessage(string line, int startAt, int endAt)
//        {
//            char chr = line[startAt];
//            if (chr == '$')
//                startAt++;
//            //int pos;
//            string temp = line.Substring(startAt, endAt - startAt);

//            ////throw new()
//            ////throw new Exception()
//            //pos = temp.IndexOf("Exception");
//            //if (pos == -1)
//            //    pos = 0;


//            ////prever não encontrar
//            //int posI = temp.IndexOf("(", pos);
//            //int posE = temp.LastIndexOf(")");

//            //posI++;

//            //temp = temp.Substring(posI, posE - posI);

//            ////posAdd = posAdd + posI;


//            return temp;
//        }

//        private static int GetThrowNNewEndPosition(string line)
//        {
//            //tenho de prever que throw \newline new \newline 
//            int pos = line.IndexOf("throw new");

//            if (pos > -1)
//                pos = pos + "throw new".Length;

//            return pos;

//        }
//        private static int GetExceptionEndPosition(string line, int startAt)
//        {
//            int pos = line.IndexOf("Exception", startAt);

//            if (pos == -1)
//                pos = startAt;
//            else
//                pos = pos + "Exception".Length;

//            return pos;
//        }

//        private static string? ProcessLine(string line)
//        {
//            line  = "                throw new(\"aa\");";
//            line = "                throw new();"; //Ok len =0 
//            line = "                throw new(\"\");"; //

//            string? newLine = null;
//            int pos;

//            //empty line
//            string temp = line.Trim();
//            if (temp.Length == 0)
//                return null;

//            //Comment line
//            if (line.StartsWith("//"))
//                return null;


//            pos = GetThrowNNewEndPosition(line);
//            if (pos == -1)
//                return null;

//            pos = GetThrowNNewEndPosition(line);
//            if (pos == -1)
//                return null;

//            //throw line
//            //tenho de prever que throw \newline new \newline 
//            //pos = line.IndexOf("throw new");
//            //if (pos == -1)
//            //    return null;

//            pos = GetExceptionEndPosition(line, pos);

//            int posI = GetMessageStartPosition(line, pos);
//            int posE = GetMessageEndPosition(line);

//            //inside () or (""), or ($"")
//            string message = GetMessage(line, posI, posE);

//            //string temp1 = line.Substring(posAdd);
//            bool xx = HasValidCodeFormat(message, _format);
//            if (xx)
//                return null;

//            string newCode = CodeGenerate();
//            ///////////////////////
//            //Tem de ser tratado - se exite "throw new " tem de existir pelo menos Exception();

//            string final;
//            switch (message.Length)
//            {
//                case 0:
//                    final = line.Insert(posI, "\"[ERR-abcde] \"");
//                    break;
//                case 1:
//                    final = "ERROR naõ pde ser um";
//                    break;
//                case 2:
//                    final = line.Insert(posI + 1, "[ERR-abcde]"); //apenas ""
//                    break;
//                case > 2:
//                    if (ValidFormat(message, _format))
//                        final = "";
//                    else
//                        final = line.Insert(posI + 1, "[ERR-abcde]"); //apenas ""
//                    break;
//                default:
//                    final = "ERROR naõ pde ser um";
//                    break;
//            }






//            ////throw new("
//            //pos = temp1.IndexOf("(");
//            ////int posB = pos;
//            //found = (pos != -1);

//            ////throw new Exception
//            //pos = temp1.IndexOf("Exception");
//            //if (pos == -1)
//            //    pos = 0;


//            ////prever não encontrar
//            //int posI = temp1.IndexOf("(", pos);
//            //int posE = temp1.LastIndexOf(")");

//            //posI++;

//            //string temp2 = temp1.Substring(posI, posE - posI);

//            //posAdd = posAdd + posI;



//            //////////////////////nao entro

//            //bool isOption2 = false;
//            //pos = line.IndexOf(_phraseException1);
//            //if (pos == -1)
//            //{
//            //    pos = line.IndexOf(_phraseException2);
//            //    if (pos == -1)
//            //        return null;
//            //    isOption2 = true;
//            //}

//            //if (isOption2)
//            //    pos = pos + _lenPhraseException2 + 1;
//            //else
//            //    pos = pos + _lenPhraseException1;

//            ///////////////////////////////////////////////////////////////////////
//            //private static string _format = "[ERR-?????]"; //rule : split by "-" and "?" variable char
//                                                           ///////////////////////////////////////////////////////////////////////
//           // string temp = line.Substring(pos);
//            //if (temp.lenhth)

//          // if (temp.StartsWith("["])
//            return null;
//            //return newLine;
//        }

//        private static string CodeGenerate()
//        {
//            // domains of possible characters for '?'
//            char[] result = new char[_format.Length];

//            for (int i = 0; i < _format.Length; i++)
//            {
//                if (_format[i] == '?')
//                {
//                    //result[i] = charsDomain[Random.Shared.Next(charsDomain.Length)]; 
//                    if (i % 2 == 0) //IsEven 
//                        result[i] = charsDomainEven[Random.Shared.Next(charsDomainEven.Length)];
//                    else
//                        result[i] = charsDomainOdd[Random.Shared.Next(charsDomainOdd.Length)];
//                }
//                else
//                    result[i] = _format[i];
//            }

//            return new string(result);
//        }
//    }

//}
//public class AppException : Exception
//{
//    public string ErrorId { get; }

//    //Exception() Initializes a new instance of the Exception class.

//    //Exception(String) Initializes a new instance of the Exception class with a specified error message.

//    //Exception(String, Exception)

//    public AppException() : base()
//    { }

//    public AppException(string message) : base(message)
//    {
//    }

//    public AppException(string message, Exception? innerException)
//        : base(message, innerException)
//    {
//    }

//    /// //////////////////

//    public AppException(bool genCode)
//    : base()
//    {
//    }
//    public AppException(string message, bool genCode)
//    : base(message)
//    {
//    }

//    public AppException(string message, Exception? innerException, bool genCode)
//        : base(message, innerException)
//    {
//    }

//}

//// Uso (cada throw tem o seu ID único de 5 chars):
////throw new AppException("a9f3c", "Cliente não encontrado.");
////throw new AppException("7b2e1", "Saldo insuficiente para a operação.");

////class Program
////{
////    static void Main(string[] args)
////    {
////        if (args.Length == 0 || !Directory.Exists(args))
////            return;

////        var ficheiros = Directory.GetFiles(args, "*.cs", SearchOption.AllDirectories)
////            .Where(f => !f.Contains(@"\bin\") && !f.Contains(@"\obj\") && !f.EndsWith(".Designer.cs"));

////        var rewriter = new ExceptionIdRewriter();

////        foreach (var ficheiro in ficheiros)
////        {
////            string codigoOriginal = File.ReadAllText(ficheiro, Encoding.UTF8);
////            SyntaxTree tree = CSharpSyntaxTree.ParseText(codigoOriginal);

////            // O Roslyn analisa a estrutura real do C# e reescreve apenas onde é seguro
////            SyntaxNode novaRaiz = rewriter.Visit(tree.GetRoot());
////            string codigoNovo = novaRaiz.ToFullString();

////            if (codigoOriginal != codigoNovo)
////            {
////                File.WriteAllText(ficheiro, codigoNovo, Encoding.UTF8);
////                Console.WriteLine($"ID injetado com segurança em: {Path.GetFileName(ficheiro)}");
////            }
////        }
////    }
////}

////class ExceptionIdRewriter : CSharpSyntaxRewriter
////{
////    public override SyntaxNode VisitThrowStatement(ThrowStatementSyntax node)
////    {
////        // Verifica se é um "throw new ...Exception(...)"
////        if (node.Expression is ObjectCreationExpressionSyntax creation &&
////            creation.Type.ToString().EndsWith("Exception") &&
////            creation.ArgumentList != null &&
////            creation.ArgumentList.Arguments.Count > 0)
////        {
////            var primeiroArg = creation.ArgumentList.Arguments;

////            // Caso 1: String normal -> throw new Exception("Erro...")
////            if (primeiroArg.Expression is LiteralExpressionSyntax literal &&
////                literal.IsKind(SyntaxKind.StringLiteralExpression))
////            {
////                string textoAtual = literal.Token.ValueText;

////                if (!JaTemId(textoAtual))
////                {
////                    string novoTexto = $"[{GerarId()}] {textoAtual}";
////                    var novoLiteral = SyntaxFactory.LiteralExpression(
////                        SyntaxKind.StringLiteralExpression,
////                        SyntaxFactory.Literal(novoTexto));

////                    return node.ReplaceNode(literal, novoLiteral);
////                }
////            }
////            // Caso 2: String interpolada -> throw new Exception($"Erro no id {id}")
////            else if (primeiroArg.Expression is InterpolatedStringExpressionSyntax interpolada)
////            {
////                var primeiroConteudo = interpolada.Contents.FirstOrDefault();
////                string textoInicial = (primeiroConteudo as InterpolatedStringTextSyntax)?.TextToken.ValueText ?? "";

////                if (!JaTemId(textoInicial))
////                {
////                    // Cria o nó de texto "[A1B2C3] " e insere no início da interpolação
////                    var tokenId = SyntaxFactory.Token(
////                        SyntaxTriviaList.Empty,
////                        SyntaxKind.InterpolatedStringTextToken,
////                        $"[{GerarId()}] ",
////                        $"[{GerarId()}] ",
////                        SyntaxTriviaList.Empty);

////                    var novoTextoNo = SyntaxFactory.InterpolatedStringText(tokenId);
////                    var novaInterpolada = interpolada.WithContents(interpolada.Contents.Insert(0, novoTextoNo));

////                    return node.ReplaceNode(interpolada, novaInterpolada);
////                }
////            }
////        }

////        return base.VisitThrowStatement(node);
////    }


