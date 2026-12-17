using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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
    internal class SourceCodeManipulator
    {
        #region Nested Structs

        private readonly record struct StatementPosition(int StartStatement, int EndStatement);
        private readonly record struct ExceptionMessagePosition(bool Found, int AfterOpenParen, int BeforeCloseParen, int StartMessage, int EndMessage);

        #endregion

        private readonly StringBuilder _stringBuilder;
        private readonly IErrorCodeProvider _errorCodeProvider;
        private readonly string _sourceFile;

        //public  string CodePattern { get { return ErrorCodeHelper.Pattern; }}

        public SourceCodeManipulator(string sourceFile, StringBuilder stringBuilder, IErrorCodeProvider errorCodeProvider)
        {
            _stringBuilder = stringBuilder;
            _errorCodeProvider = errorCodeProvider;
            _sourceFile = sourceFile;
            //this.CodePattern = codePattern;

            //Validade codePattern e stringbuilder
        }

        public SourceStatisticsResult ProcessContent(string sourceFileData)
        {
   
            if (_stringBuilder == null)
                throw new Exception("ProcessContent() - StringBuilder is null");

            SourceStatisticsResult sourceResultStatistics = new(_sourceFile);

            int pos = 0;
            int len = _stringBuilder.Length;

            // cycle for each C Sharp declaration found
            while (pos < len)
            {
                /// 1. jump spaces and blank lines before the next instruction
                while (pos < len && char.IsWhiteSpace(_stringBuilder[pos]))
                    pos++;

                if (pos >= len)
                    break;

                // 2. Ask the function for the end index (inclusive, where the ';', '{', or '}' is located)
                int end = GetNextUnitEndV2(_stringBuilder, pos);
                int length = (end - pos);

                // 3. Call your parser (pass `end + 1` because your method uses an exclusive end)
                //string statementBefore = _stringBuilder.ToString(pos, length); ///test confirm
                //Console.Write($"{statementBefore}");

                //if (statementBefore.Contains("throw"))
                //{
                //    Console.WriteLine($"{statementBefore}");
                //}

                StatementPosition statementPosition = new( pos, end);
                ExceptionMessagePosition exceptionMessagePosition = SearchThrowNewMessagePositionV4(statementPosition);

                int charsInserted = 0; //adicionar o que eu inserir
                string message;

                if (exceptionMessagePosition.Found)
                {
                    string statementA = _stringBuilder.ToString(statementPosition.StartStatement, statementPosition.EndStatement - statementPosition.StartStatement);
                    string statementB = _stringBuilder.ToString(exceptionMessagePosition.AfterOpenParen, exceptionMessagePosition.BeforeCloseParen - exceptionMessagePosition.AfterOpenParen);
                    string statementC = _stringBuilder.ToString(exceptionMessagePosition.StartMessage, exceptionMessagePosition.EndMessage - exceptionMessagePosition.StartMessage);



                    message = GetExceptionMessageV2(exceptionMessagePosition);

                    bool containsPattern = message.Length > 0 ? _errorCodeProvider.IsMatch(message) : false;
                    if (containsPattern)
                        continue;

                    //string errCode = "[ERR-A1B2C] ";
                    string errCode = _errorCodeProvider.Generate(); //só faz se for preciso

                    //show statement (DEBUG)
                    string statement = _stringBuilder.ToString(statementPosition.StartStatement, statementPosition.EndStatement - statementPosition.StartStatement);

                    //calcula posição de inserção
                    int ttt = exceptionMessagePosition.StartMessage == -1
                        ? exceptionMessagePosition.AfterOpenParen 
                        : exceptionMessagePosition.StartMessage;


                    //rules
                    if (exceptionMessagePosition.StartMessage == exceptionMessagePosition.EndMessage) //sem conteudo
                        errCode = errCode.Trim();

                    if (exceptionMessagePosition.StartMessage == -1) //sem aspas
                        errCode = $"\"{errCode.Trim()}\"";


                    //TODO: saber se message tem '"'
                    //Se sim insert 'errCode' após '"'
                    //se não adiciona '"' antes e depois de errCode
                    //
                    //caso: new(function()) ou new( "aa" + function()) ou new( function() + "aa" )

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

        #region Complex IA based

        private ExceptionMessagePosition SearchThrowNewMessagePositionV1(StatementPosition statementPosition)
        {
            if (_stringBuilder == null)
                throw new Exception("StringBuilder is null");

            int afterOpenParent = -1;
            int beforeCloseParent = -1;
            int messageStart = -1;
            int messageEnd = -1;

            int length = statementPosition.EndStatement - statementPosition.StartStatement;// + 1;

            //valida comprimentos
            if (statementPosition.StartStatement < 0
                || statementPosition.EndStatement > _stringBuilder.Length
                || length <= 0)
                return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

            //Cria sub string 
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

                //que faz span[i] == 't' ?!?!?!?!
                if (span[i] == 't' && span.Slice(i, 5).SequenceEqual("throw") && char.IsWhiteSpace(span[i + 5]))
                {
                    if (i == 0 || (!char.IsLetterOrDigit(span[i - 1]) && span[i - 1] != '_')) // que faz span[i - 1] != '_') ?!?!??!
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
        private ExceptionMessagePosition SearchThrowNewMessagePositionV2(StatementPosition statementPosition)
        {
            if (_stringBuilder == null)
                throw new Exception("StringBuilder is null");

            int afterOpenParent = -1;
            int beforeCloseParent = -1;
            int messageStart = -1;
            int messageEnd = -1;

            int length = statementPosition.EndStatement - statementPosition.StartStatement;// + 1;

            //valida comprimentos
            if (statementPosition.StartStatement < 0
                || statementPosition.EndStatement > _stringBuilder.Length
                || length <= 0)
                return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

            //Cria sub string 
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

                //que faz span[i] == 't' ?!?!?!?!
                if (span[i] == 't' && span.Slice(i, 5).SequenceEqual("throw") && char.IsWhiteSpace(span[i + 5]))
                {
                    if (i == 0 || (!char.IsLetterOrDigit(span[i - 1]) && span[i - 1] != '_')) // que faz span[i - 1] != '_') ?!?!??!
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

            // =========================================================================
            // [NOVO - Passo 5.1] Procura a 1.ª vírgula fora de aspas e parênteses aninhados
            // =========================================================================
            int firstComma = -1;
            int parenDepth = 0;
            inQuotes = false;

            for (int i = startParenthesis + 1; i < endParenthesis; i++)
            {
                char c = span[i];
                if (c == '\\' && inQuotes) { i++; continue; }
                if (c == '"') { inQuotes = !inQuotes; continue; }
                if (inQuotes) continue;

                if (c == '(') parenDepth++;
                else if (c == ')') parenDepth--;
                else if (c == ',' && parenDepth == 0)
                {
                    firstComma = i;
                    break;
                }
            }
            // =========================================================================


            // 6. Locates the exact boundaries of the content within the parentheses
            int contentStart = startParenthesis + 1;
            //int contentEnd = endParenthesis - 1;
            int contentEnd = (firstComma != -1 ? firstComma : endParenthesis) - 1;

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
            //if (contentLength >= 2 && span[contentStart] == '"' && span[contentEnd] == '"')
            if (contentLength >= 2 && span[contentStart] == '"')
            {
                //messageStart = offset + contentStart + 1; // First character immediately after the opening quotation mark
                messageStart = offset + contentStart; // First character immediately after the opening quotation mark
                //messageEnd = offset + contentEnd;     // Last character before the closing quotation mark
                //messageEnd = offset + contentEnd + (span[contentEnd] == '"' ? 0 : 1);
                messageEnd = offset + contentEnd + 1;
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

        //base on 'SearchThrowNewMessagePositionV2' but try reduce complexity
        private ExceptionMessagePosition SearchThrowNewMessagePositionV4(StatementPosition statementPosition)
        {
            var invalid = new ExceptionMessagePosition(false, -1, -1, -1, -1);

            if (_stringBuilder == null)
                throw new Exception("StringBuilder is null");

            int length = statementPosition.EndStatement - statementPosition.StartStatement;
            if (statementPosition.StartStatement < 0 || statementPosition.EndStatement > _stringBuilder.Length || length <= 0)
                return invalid;

            string statement = _stringBuilder.ToString(statementPosition.StartStatement, length);
            ReadOnlySpan<char> span = statement.AsSpan();
            int offset = statementPosition.StartStatement;

            // 1. Localiza "throw " fora de aspas e fora de comentários
            int throwIdx = FindThrowKeyword(span);
            if (throwIdx == -1)
                return invalid;

            span = span.Slice(throwIdx + 6);
            offset += throwIdx + 6;

            // 2. Avança espaços e valida "new"
            int spaces = CountLeadingWhitespace(span);
            span = span.Slice(spaces);
            offset += spaces;

            if (span.Length <= 3 || !span.StartsWith("new") || (!char.IsWhiteSpace(span[3]) && span[3] != '('))
                return invalid;

            // 3. Limites dos parênteses e 1.ª vírgula (imune a /*"() */ e //...)
            int openParen = FindFirstOpenParen(span);
            if (openParen == -1 || !FindConstructorBounds(span, openParen, out int closeParen, out int firstComma))
                return invalid;

            int afterOpenParent = offset + openParen + 1;
            int beforeCloseParent = offset + closeParen;

            // 4. Isola o 1.º argumento (pára na 1.ª vírgula de topo, se existir)
            int argStart = openParen + 1;
            int argEnd = (firstComma != -1 ? firstComma : closeParen) - 1;

            while (argStart <= argEnd && char.IsWhiteSpace(span[argStart]))
                argStart++;

            while (argEnd >= argStart && char.IsWhiteSpace(span[argEnd]))
                argEnd--;

            // Construtor vazio: throw new()
            if (argStart > argEnd)
                return new ExceptionMessagePosition(true, afterOpenParent, beforeCloseParent, -1, -1);

            // 5. Verifica se o 1.º argumento começa com string (incluindo prefixos $, @, $@, @$)
            int quoteIdx = SkipStringPrefixes(span, argStart, argEnd);
            int messageStart = -1;
            int messageEnd = -1;

            if (quoteIdx <= argEnd && span[quoteIdx] == '"')
            {
                messageStart = offset + argStart; // Inclui prefixos ($/@) e aspa inicial
                messageEnd = offset + argEnd + 1; // Inclui todo o 1.º argumento até antes da vírgula/)
            }

            return new ExceptionMessagePosition(true, afterOpenParent, beforeCloseParent, messageStart, messageEnd);
        }

        private static int FindThrowKeyword(ReadOnlySpan<char> span)
        {
            for (int i = 0; i <= span.Length - 6; i++)
            {
                if (TrySkipCommentOrString(span, ref i))
                    continue;

                if (span[i] == 't' && span.Slice(i, 5).SequenceEqual("throw") && char.IsWhiteSpace(span[i + 5]))
                {
                    if (i == 0 || (!char.IsLetterOrDigit(span[i - 1]) && span[i - 1] != '_'))
                        return i;
                }
            }

            return -1;
        }

        private static int FindFirstOpenParen(ReadOnlySpan<char> span)
        {
            for (int i = 0; i < span.Length; i++)
            {
                if (TrySkipCommentOrString(span, ref i))
                    continue;

                if (span[i] == '(')
                    return i;
            }

            return -1;
        }

        private static bool FindConstructorBounds(
            ReadOnlySpan<char> span,
            int openParen,
            out int closeParen,
            out int firstComma)
        {
            closeParen = -1;
            firstComma = -1;
            int parenDepth = 0;

            for (int i = openParen; i < span.Length; i++)
            {
                if (TrySkipCommentOrString(span, ref i))
                    continue;

                char c = span[i];

                if (c == '(')
                {
                    parenDepth++;
                }
                else if (c == ')')
                {
                    parenDepth--;
                    if (parenDepth == 0)
                    {
                        closeParen = i;
                        return true;
                    }
                }
                else if (c == ',' && parenDepth == 1 && firstComma == -1)
                {
                    firstComma = i;
                }
            }

            return false;
        }

        private static bool TrySkipCommentOrString(ReadOnlySpan<char> span, ref int i)
        {
            char c = span[i];

            // Salta comentários de bloco: /* ... */
            if (c == '/' && i + 1 < span.Length && span[i + 1] == '*')
            {
                i += 2;
                while (i + 1 < span.Length && !(span[i] == '*' && span[i + 1] == '/'))
                    i++;
                i++; // Avança até ao '/' de fecho (o for faz i++ a seguir)
                return true;
            }

            // Salta comentários de linha: // ...
            if (c == '/' && i + 1 < span.Length && span[i + 1] == '/')
            {
                while (i < span.Length && span[i] != '\n')
                    i++;
                return true;
            }

            // Salta strings: "..." (ignorando aspas escapadas \")
            if (c == '"')
            {
                i++;
                while (i < span.Length)
                {
                    if (span[i] == '\\')
                    {
                        i += 2;
                        continue;
                    }
                    if (span[i] == '"')
                        break;
                    i++;
                }
                return true;
            }

            return false;
        }

        private static int CountLeadingWhitespace(ReadOnlySpan<char> span)
        {
            int count = 0;
            while (count < span.Length && char.IsWhiteSpace(span[count]))
                count++;
            return count;
        }

        private static int SkipStringPrefixes(ReadOnlySpan<char> span, int start, int end)
        {
            if (start > end)
                return start;

            if (span[start] == '$')
            {
                start++;
                if (start <= end && span[start] == '@')
                    start++;
            }
            else if (span[start] == '@')
            {
                start++;
                if (start <= end && span[start] == '$')
                    start++;
            }

            return start;
        }

        private string GetExceptionMessageV1(ExceptionMessagePosition exceptionMessagePosition)
        {
            if (!exceptionMessagePosition.Found)
                return string.Empty;

            string message = string.Empty;
            if (exceptionMessagePosition.StartMessage != -1)
            {
                // CASE 1: Has a string literal ("content" or "")
                int msgLength = exceptionMessagePosition.EndMessage - exceptionMessagePosition.StartMessage + 1; // + 1?!?!
                message = msgLength > 0
                    ? _stringBuilder.ToString(exceptionMessagePosition.StartMessage, msgLength)
                    : string.Empty;
            }
            else
            {
                // CASE 2 e 3: There are no quotation marks (it could be an empty `throw new()` or `throw new(Function())`)
                int innerLength = exceptionMessagePosition.BeforeCloseParen - exceptionMessagePosition.AfterOpenParen;
                message = innerLength > 0
                    ? _stringBuilder.ToString(exceptionMessagePosition.AfterOpenParen, innerLength).Trim()
                    : string.Empty;
            }

            //no caso de  () AfterOpenParen == BoforeCloseParen, StartMessage = -1 , 
            return message;
        }

        private string GetExceptionMessageV2(ExceptionMessagePosition exceptionMessagePosition)
        {
            if (!exceptionMessagePosition.Found)
                return string.Empty;

            //mensagem vazia
            int innerLength = exceptionMessagePosition.BeforeCloseParen - exceptionMessagePosition.AfterOpenParen;
            if (innerLength <= 0)
                return string.Empty;

            string allArgs = _stringBuilder.ToString(exceptionMessagePosition.AfterOpenParen, innerLength);

            // Isola apenas o primeiro argumento (antes da primeira vírgula de nível 0)
            string firstArg = ExtractFirstArgument(allArgs).Trim();

            if (string.IsNullOrEmpty(firstArg))
                return string.Empty;

            // Se o primeiro argumento for uma string literal (ex: "aa" ou $"aa {x}")
            int firstQuote = firstArg.IndexOf('"');
            int lastQuote = firstArg.LastIndexOf('"');

            if (firstQuote != -1 && lastQuote > firstQuote)
            {
                return firstArg.Substring(firstQuote + 1, lastQuote - firstQuote - 1);
            }

            // Caso contrário, devolve a expressão/variável (ex: Function() ou mensagemVar)
            return firstArg;
        }

        private string ExtractFirstArgument(string args)
        {
            int parenDepth = 0;
            bool inQuotes = false;

            for (int i = 0; i < args.Length; i++)
            {
                char c = args[i];

                if (c == '"' && (i == 0 || args[i - 1] != '\\'))
                {
                    inQuotes = !inQuotes;
                }
                else if (!inQuotes)
                {
                    if (c == '(') parenDepth++;
                    else if (c == ')') parenDepth--;
                    else if (c == ',' && parenDepth == 0)
                    {
                        return args.Substring(0, i);
                    }
                }
            }

            return args;
        }
        /////////////////////////////////////////////////////

        //Find the End of next C Sharp statement
        //--------------------------------------
        //Here is GetNextUnitEnd, completely rewritten using 'guard clauses' (if + continue / return),
        //without a single 'else' in sight. It is much cleaner, linear, and easier to read from top to bottom:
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

        #endregion
    
        private static int InsertErrorCode(StringBuilder stringbuilder, int pos, string data)
        {
            stringbuilder.Insert(pos, data);

            return data.Length;
        }
    }
}
