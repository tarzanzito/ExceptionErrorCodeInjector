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


namespace UpdateSourceCodeExceptions
{
    internal class SourceCodeManipulator
    {
        //estas forma de lançar exception leva a grande reformulação
        //ArgumentNullException.ThrowIf(apanha ThrowIfNull, ThrowIfNullOrEmpty e ThrowIfNullOrWhiteSpace)
        //ArgumentException.ThrowIf(apanha ThrowIfNullOrEmpty e ThrowIfNullOrWhiteSpace)
        //ArgumentOutOfRangeException.ThrowIf(apanha todos os 9 métodos numéricos e de comparação)
        //ObjectDisposedException.ThrowIf(apanha o ThrowIf)

        //private const string DefultCodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] $";
        //private const string DefultCodePattern = @"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\] ";

        // [a-zA-Z] -  apenas uma letra
        // [A-Z] -  apenas uma letra grande
        // [a-z] -  apenas uma letra pequena
        // [0-9] -  apenas um número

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

        private readonly StringBuilder _stringBuilder;
        private readonly IErrorCodeHelper _errorCodeHelper;
        private readonly string _sourceFile;

        //public  string CodePattern { get { return ErrorCodeHelper.Pattern; }}

        public SourceCodeManipulator(string sourceFile, StringBuilder stringBuilder, IErrorCodeHelper errorCodeHelper)
        {
            _stringBuilder = stringBuilder;
            _errorCodeHelper = errorCodeHelper;
            _sourceFile = sourceFile;
            //this.CodePattern = codePattern;

            //Validade codePattern e stringbuilder
        }

        public SourceStatisticsResult ProcessContent()
        {
            if (_stringBuilder == null)
                throw new Exception("ProcessContent() - StringBuilder is null");

            SourceStatisticsResult sourceResultStatistics = new(_sourceFile);

            int pos = 0;
            int len = _stringBuilder.Length;

            // Get statement by statment
            while (pos < len)
            {
                /// 1. Salta espaços e linhas em branco antes da próxima instrução
                while (pos < len && char.IsWhiteSpace(_stringBuilder[pos]))
                    
                    pos++;

                if (pos >= len)
                    break;

                // 2. Pede à função o índice final (inclusivo, onde está o ';', '{' ou '}')
                int end = GetNextUnitEndV2(_stringBuilder, pos);
                int length = (end - pos);

                // 3. Chama o teu parser (passa end + 1 porque o teu método usa fim exclusivo)
                string statementBefore = _stringBuilder.ToString(pos, length); ///test
                Console.Write($"{statementBefore}");
                //if (statementBefore.Contains("throw"))
                //{
                //    Console.WriteLine($"{statementBefore}");
                //}
                StatementPosition statementPosition = new( pos, end);
                ExceptionMessagePosition res = SearchThrowNewMessagePosition(statementPosition);

                int charsInserted = 0; //adicionar o que eu inserir
                string? message = null;

                if (res.Found)
                {
                    string errCode = "[ERR-A1B2C] ";

                    message = GetExceptionMessage(res);
                    
                    int ttt = res.StartMessage == -1 ? res.AfterOpenParen : res.StartMessage;

                    charsInserted = InsertErrorCode(_stringBuilder, ttt, errCode);
                    //string statement = sourceData.StringBuilder.ToString(pos, length);
                    //string m1 = sourceData.StringBuilder.ToString(res.AfterOpenParen, res.BeforeCloseParen - res.AfterOpenParen);
                    //string m2 = sourceData.StringBuilder.ToString(res.StartMessage, res.MessageEnd - res.StartMessage);
                    //Console.WriteLine($"{statement}");
                }






                //string statementAfter = sourceData.StringBuilder.ToString(pos, length + charsInserted);
                //Console.WriteLine($"[{pos}..{end + charsInserted}] -> {statement}\n");

                // 4. Avança para a instrução seguinte descontando o texto inserido

                if (charsInserted != 0)
                    len += charsInserted;

                pos = end + charsInserted;
            }

            Console.WriteLine($"TERMINATE...");

            return sourceResultStatistics;
        }


        //#region Complex

        private ExceptionMessagePosition SearchThrowNewMessagePosition(StatementPosition statementPosition)
        {
            if (_stringBuilder == null)
                throw new Exception("StringBuilder is null");

            int afterOpenParent = -1;
            int beforeCloseParent = -1;
            int messageStart = -1;
            int messageEnd = -1;

            int length = statementPosition.EndStatement - statementPosition.StartStatement;// + 1;

            if (statementPosition.StartStatement < 0
                || statementPosition.EndStatement > _stringBuilder.Length
                || length <= 0)
                return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

            string statement = _stringBuilder.ToString(statementPosition.StartStatement, length); //string
            ReadOnlySpan<char> span = statement.AsSpan();

            int offset = statementPosition.StartStatement;

            // 1 & 2. Procura pela palavra "throw" seguida de espaço (ignora "if (...) " ou "else " antes)
            int throwIdx = -1;
            bool inQuotes = false;

            for (int i = 0; i <= span.Length - 6; i++)
            {
                if (span[i] == '\\' && inQuotes) { i++; continue; }
                if (span[i] == '"') { inQuotes = !inQuotes; continue; }
                if (inQuotes) continue;

                if (span[i] == 't' && span.Slice(i, 5).SequenceEqual("throw") && char.IsWhiteSpace(span[i + 5]))
                {
                    if (i == 0 || (!char.IsLetterOrDigit(span[i - 1]) && span[i - 1] != '_'))
                    {
                        throwIdx = i;
                        break;
                    }
                }
            }

            if (throwIdx == -1)
                return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

            // Avança para logo após "throw " e atualiza o offset
            span = span.Slice(throwIdx + 6);
            offset += throwIdx + 6;

            ///////////////////////////////////////////////////////


            // 3. Trim left spaces before "new" - - advance to not WhiteSpace
            int spacesBeforeNew = 0;
            while (spacesBeforeNew < span.Length && char.IsWhiteSpace(span[spacesBeforeNew]))
                spacesBeforeNew++;

            span = span.Slice(spacesBeforeNew);
            offset += spacesBeforeNew;

            // 4. Check for "new" followed by a space or '('
            if (span.Length <= 3 || !span.StartsWith("new") || (!char.IsWhiteSpace(span[3]) && span[3] != '('))
                return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

            // 5. Look for parenthesis
            int startParenthesis = span.IndexOf('(');
            int endParenthesis = span.LastIndexOf(')');

            if (startParenthesis == -1 || endParenthesis <= startParenthesis)
                return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

            afterOpenParent = offset + startParenthesis + 1;
            beforeCloseParent = offset + endParenthesis;

            // 6. Locates the exact boundaries of the content within the parentheses
            int contentStart = startParenthesis + 1;
            int contentEnd = endParenthesis - 1;

            while (contentStart <= contentEnd && char.IsWhiteSpace(span[contentStart]))
                contentStart++;

            while (contentEnd >= contentStart && char.IsWhiteSpace(span[contentEnd]))
                contentEnd--;

            // 7. If it is empty (e.g.: throw new()), there is no message (msgStart and msgEnd become -1)
            if (contentStart > contentEnd)
                return new ExceptionMessagePosition(true, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

            // 8. Checks for valid string prefixes attached to the quotes: $"...", @"...", $@"...", or @$"..."
            if (span[contentStart] == '$')
            {
                contentStart++;
                if (contentStart <= contentEnd && span[contentStart] == '@')
                    contentStart++;
            }
            else if (span[contentStart] == '@')
            {
                contentStart++;
                if (contentStart <= contentEnd && span[contentStart] == '$')
                    contentStart++;
            }

            // 9. Checks for quotation marks and calculates the absolute positions of the message content.
            int contentLength = contentEnd - contentStart + 1;
            if (contentLength >= 2 && span[contentStart] == '"' && span[contentEnd] == '"')
            {
                messageStart = offset + contentStart + 1; // First character immediately after the opening quotation mark
                messageEnd = offset + contentEnd;     // Last character before the closing quotation mark
            }

            return new ExceptionMessagePosition(true, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

            //2.Um bug subtil no Passo 9 se houver aspas escapadas ou concatenação:
            //Imagina este statement:
            //throw new("texto 1" + "texto 2");
            //• span[contentStart] é '"'(a primeira aspa de "texto 1").
            //• span[contentEnd] é '"'(a última aspa de "texto 2").
            //• O teu if (span[contentStart] == '"' && span[contentEnd] == '"') vai achar que é uma única string, e vai marcar MessageStart no início de "texto 1" e MessageEnd no fim de "texto 2"(engolindo o " + " lá no meio!).
            //• Se depois fizeres sb.Insert(MessageStart, "[ERR-123] "), até funciona bem("[ERR-123] texto 1" + "texto 2"), mas se fizeres sb.Remove(MessageStart, length) para substituir a mensagem toda, vais apagar o " + "!

            // 9. Checks for quotation marks and calculates the absolute positions of the message content.
            //int contentLength = contentEnd - contentStart + 1;
            //if (contentLength >= 2 && span[contentStart] == '"' && span[contentEnd] == '"')
            //{
            //    // Garante que não há outra aspa no meio (ex: "a" + "b")
            //    bool hasInnerUnescapedQuote = false;
            //    for (int k = contentStart + 1; k < contentEnd; k++)
            //    {
            //        if (span[k] == '\\')
            //        {
            //            k++; // Salta o carácter escapado (ex: \")
            //            continue;
            //        }
            //        if (span[k] == '"')
            //        {
            //            hasInnerUnescapedQuote = true;
            //            break;
            //        }
            //    }

            //    if (!hasInnerUnescapedQuote)
            //    {
            //        messageStart = offset + contentStart + 1;
            //        messageEnd = offset + contentEnd - 1;
            //    }



            //e esta cena  ?!?!?!?!
            //if (content[0] == '$')
            //    content = content.Slice(1).Trim();


            //if (content.Length >= 2 && content[0] == '"' && content[^1] == '"')
            //{
            //    ReadOnlySpan<char> message = content.Slice(1, content.Length - 2);

            //    if (message.IsEmpty)
            //        return string.Empty;

            //    return message.Contains("\\\"", StringComparison.Ordinal)
            //        ? message.ToString().Replace("\\\"", "\"")
            //        : message.ToString();
            //}

        }


        private string? GetExceptionMessage(ExceptionMessagePosition exceptionMessagePosition)
        {
            if (!exceptionMessagePosition.Found)
                return null;

            string? message = null;
            if (exceptionMessagePosition.StartMessage != -1)
            {
                // CASO 1: Tem string literal ("content" ou "")
                int msgLength = exceptionMessagePosition.EndMessage - exceptionMessagePosition.StartMessage + 1; // + 1?!?!
                message = msgLength > 0
                    ? _stringBuilder.ToString(exceptionMessagePosition.StartMessage, msgLength)
                    : string.Empty;
            }
            else
            {
                // CASO 2 e 3: Não tem aspas (pode ser throw new() vazio ou throw new(Function()))
                int innerLength = exceptionMessagePosition.BeforeCloseParen - exceptionMessagePosition.AfterOpenParen;
                message = innerLength > 0
                    ? _stringBuilder.ToString(exceptionMessagePosition.AfterOpenParen, innerLength).Trim()
                    : string.Empty;
            }
            //no caso de  () AfterOpenParen == BoforeCloseParen, StartMessage = -1 , 
            return message;
        }


        //Aqui está a GetNextUnitEnd reescrita totalmente em guard clauses(if + continue / return),
        //sem um único else à vista.Fica muito mais limpa, linear e fácil de ler de cima para baixo:
        static int GetNextUnitEndV2(StringBuilder code, int start)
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
                    if (c == '\n') return i + 1; // +1 (fim exclusivo)
                    continue;
                }
                if (inBlockComment)
                {
                    if (c == '*' && next == '/') return i + 2; // +2 (depois do '/')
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

                if (c == ';' || c == '{' || c == '}') return i + 1; // +1 (depois do ';', '{' ou '}')
            }

            return code.Length; // sem o -1
        }

        static int GetNextUnitEndV1(StringBuilder code, int start)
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

                // 1. Comentários
                if (inLineComment)
                {
                    if (c == '\n') return i + 1;
                    continue;
                }
                if (inBlockComment)
                {
                    if (c == '*' && next == '/') { inBlockComment = false; return i + 2; }
                    continue;
                }

                // 2. Strings e Chars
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
                    if (c == ';' || c == '{' || c == '}')
                    {
                        return i + 1;
                    }
                }
            }

            return code.Length;
        }


        /// ///////////////////////////////////////////////////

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
