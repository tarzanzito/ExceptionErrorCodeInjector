
using System;
using System.IO;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    internal class Program2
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

        private const string CharsDomain = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        private const string CharsDomainEven = "0123456789";
        private const string CharsDomainOdd = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string DefultCodeFormat = "[ERR-?????] "; // "?" is variable char

        private static string _projectDir = string.Empty;
        private static string _codeFormat = string.Empty;

        public static int MainA(string[] args)
        {
            if (args.Length == 0 || args.Length > 2)
            {
                Console.WriteLine("Error: Parameters needed: $(ProjectDir), option codeFormat.");
                return 1;
            }

            //Path.GetFullPath limpa o "." extra e devolve o caminho limpo
            _projectDir = Path.GetFullPath(args[0]);
            _projectDir = @"E:\_MEGA_DRIVE\__GitHub\__Synchronized\C_Sharp\SequencialFixedFile\SequenciaFixedlFile";

            if (args.Length == 1)
                _codeFormat = DefultCodeFormat;

            if (args.Length == 2)
                _codeFormat = args[1];

            //Validate ProjectDir
            if (!ValidateProjectDirParameter())
            {
                Console.WriteLine($"Error: Folder not exists:'{_projectDir}'.");
                return 1;
            }

            //Validate CodeFormat
            if (!ValidateCodeFormatParameter())
            {
                Console.WriteLine($"Error: 'CodeFormat' must contain at least one character '?'.");
                return 1;
            }

            Console.WriteLine($"Project to process: {_projectDir}");
            Console.WriteLine($"CodeFormat to apply   : {_codeFormat}");

            // Exemple: read file inside folder project
            //string configPath = Path.Combine(projectDir, "appsettings.json");

            //Tests INI
            string testIn = string.Empty;
            string? testOut;

            testIn = "                throw    new   (     \"aa\"        );";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new();"; //OK
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new(\"\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new($\"\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new(\"aa\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new($\"bb\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new(\"[ERR-P7S5O] cc\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new($\"[ERR-L2N3Q] dd\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);


            testIn = "                throw new Exception();";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new Exception(\"\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new Exception($\"\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new Exception(\"aa\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new Exception($\"bb\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new Exception(\"[ERR-Q8P4N] cc\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            testIn = "                throw new Exception($\"[ERR-F1V3E] dd\");";
            Console.WriteLine(testIn);
            testOut = ProcessLine(testIn);
            Console.WriteLine(testOut);

            //Tests END

            int result = ProcessProject();

            return result;
        }

        private static int ProcessProject()
        {
            string[] sourceFileArray = Directory.GetFiles(_projectDir, "*.cs", SearchOption.AllDirectories);

            foreach (string sourceFile in sourceFileArray)
            {
                string shortFolder = sourceFile.Replace($"{_projectDir}{System.IO.Path.DirectorySeparatorChar}", "");

                //folder exception
                if (shortFolder.StartsWith("bin"))
                    continue;
                if (shortFolder.StartsWith("obj"))
                    continue;

                //if ().Designer.cs
                _ = ProcessSourceFile(sourceFile);
            }

            return 0;
        }

        private static int ProcessSourceFile(string sourceFile)
        {
            //Backup file 
            //File.Copy(sourceFile, $"{sourceFile}.back", true);


            string[] sourceCodeArray = File.ReadAllLines(sourceFile, Encoding.UTF8);
            int numberLines = sourceCodeArray.Length;

            for (int i = 0; i < numberLines; i++)
            {

                string? newLine = ProcessLine(sourceCodeArray[i]);
                if (newLine != null)
                    sourceCodeArray[i] = newLine;
            }

            // File.WriteAllLines(sourceFile, sourceCodeArray, Encoding.UTF8);

            return 0;
        }

        private static string? ProcessLine(string line)
        {
            int pos;

            //is a empty line
            string temp = line.Trim();
            if (temp.Length == 0)
                return null;

            //is aComment line
            if (line.StartsWith("//"))
                return null;

            //throw new
            pos = GetThrowNNewEndPosition(line);
            if (pos == -1)
                return null;

            pos = GetThrowNNewEndPosition(line);
            if (pos == -1)
                return null;

            //throw line
            //tenho de prever que throw \newline new \newline 
            //pos = line.IndexOf("throw new");
            //if (pos == -1)
            //    return null;

            //Exception
            //pos is in Exception Start Position. no need GetExceptionStartPosition
            pos = GetExceptionEndPosition(line, pos);

            //Message
            int posI = GetMessageStartPosition(line, pos);
            int posE = GetMessageEndPosition(line);

            //inside () or (""), or ($"")
            string message = GetMessage(line, posI, posE);

            //Exist codeFormat inside message
            bool hasCodeFomat = HasValidCodeFormat(message);
            if (hasCodeFomat)
                return null;

            //Generate and insert
            string newCode = GenerateCodeFormat();

            string? newLine;

            switch (message.Length)
            {
                case 0:
                    newLine = line.Insert(posI, $"\"{newCode.Trim()}\"");
                    break;
                case 1:
                    newLine = null;
                    break;
                case 2:
                    newLine = line.Insert(posI + 1, newCode.Trim()); //apenas ""
                    break;
                case > 2:
                    if (HasValidCodeFormat(message))
                        newLine = null;
                    else
                        newLine = line.Insert(posI + 1, newCode); //"with content"
                    break;
                default:
                    newLine = null;
                    break;
            }

            return newLine;
        }

        private static bool ValidateProjectDirParameter()
        {
            return Directory.Exists(_projectDir);
        }

        private static bool ValidateCodeFormatParameter()
        {
            int len = _codeFormat.Length;

            for (int i = 0; i < len; i++)
            {
                if (_codeFormat[i] == '?')
                    return true;
            }

            return false;
        }

        private static bool HasValidCodeFormat(string text)
        {
            if (text.Length < _codeFormat.Length)
                return false;

            int len = text.Length;

            for (int i = 0; i < len; i++)
            {
                char ccf = _codeFormat[i];
                char ctx = text[i];

                if (_codeFormat[i] != '?' && text[i] != _codeFormat[i])
                    return false;
            }

            return true;
        }

        //private static int GetTotaltariableEntries()
        //{
        //    int totalEntries = 0;

        //    foreach (char c in _codeFormat)
        //    {
        //        if (c == '?')
        //            totalEntries++;
        //    }

        //    return totalEntries;
        //}



        //bool _hasThrow = false;
        //bool _hasNew = false;
        //bool _hasException = false;


        private static int GetMessageEndPosition(string line)
        {
            int pos = line.LastIndexOf(')');

            return pos;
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

        private static string GetMessage(string line, int startAt, int endAt)
        {
            string tmp = line.Substring(startAt, endAt - startAt);

            int t = endAt - startAt;

            for(int i = startAt; i < endAt; i++)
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

        //private static int GetThrowNNewEndPosition(string line)
        //{
        //    //Problem !!! tenho de prever que throw \newline new \newline
        //    //catch
        //    //{
        //    //    throw
        //    //    new
        //    //    Exception("xpto");
        //    //}

        //    int pos = line.IndexOf("throw new");

        //    if (pos > -1)
        //        pos = pos + "throw new".Length; // pos += "throw new".Length;

        //    return pos;

        //}

        private static int GetExceptionEndPosition(string line, int startAt)
        {
            int pos = line.IndexOf("Exception", startAt);

            if (pos == -1)
                pos = startAt;
            else
                pos = pos + "Exception".Length; // pos += "Exception".Length;

            return pos;
        }

       

        private static string GenerateCodeFormat()
        {
            // domains of possible characters for '?'
            char[] result = new char[_codeFormat.Length];

            int len = _codeFormat.Length;

            for (int i = 0; i < len; i++)
            {
                if (_codeFormat[i] == '?')
                {
                    //result[i] = charsDomain[Random.Shared.Next(charsDomain.Length)]; //same for all
                    if (i % 2 == 0) //IsEven 
                        result[i] = CharsDomainEven[Random.Shared.Next(CharsDomainEven.Length)];
                    else
                        result[i] = CharsDomainOdd[Random.Shared.Next(CharsDomainOdd.Length)];
                }
                else
                    result[i] = _codeFormat[i];
            }

            return new string(result);
        }
    }

}
