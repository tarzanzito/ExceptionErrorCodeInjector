//using System;
//using System.Text;

//private ExceptionMessagePosition SearchThrowNewMessagePosition(StatementPosition statementPosition)
//{
//    if (_stringBuilder == null)
//        throw new Exception("StringBuilder is null");

//    int afterOpenParent = -1;
//    int beforeCloseParent = -1;
//    int messageStart = -1;
//    int messageEnd = -1;

//    int length = statementPosition.EndStatement - statementPosition.StartStatement;// + 1;

//    if (statementPosition.StartStatement < 0
//        || statementPosition.EndStatement > _stringBuilder.Length
//        || length <= 0)
//        return new ExceptionMessagePosition(false, afterOpenParent, beforeCloseParent, messageStart, messageEnd);

//    string statement = _stringBuilder.ToString(statementPosition.StartStatement, length); //string
//    ReadOnlySpan<char> span = statement.AsSpan();

//    int offset = statementPosition.StartStatement;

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

//    ///////////////////////////////////////////
//    // 5.1. Procura a 1.ª vírgula fora de aspas e fora de parênteses aninhados (para isolar o 1.º argumento)
//    int firstComma = -1;
//    int parenDepth = 0;
//    inQuotes = false;

//    for (int i = startParenthesis + 1; i < endParenthesis; i++)
//    {
//        char c = span[i];
//        if (c == '\\' && inQuotes) { i++; continue; }
//        if (c == '"') { inQuotes = !inQuotes; continue; }
//        if (inQuotes) continue;

//        if (c == '(') parenDepth++;
//        else if (c == ')') parenDepth--;
//        else if (c == ',' && parenDepth == 0)
//        {
//            firstComma = i;
//            break;
//        }
//    }
//    ///////////////////////////////////////////////////
//    // 6. Locates the exact boundaries of the 1st argument (antes da vírgula, se houver, ou antes do ')')
//    int contentStart = startParenthesis + 1;
//    int contentEnd = (firstComma != -1 ? firstComma : endParenthesis) - 1;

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

//    // 9. Se o 1.º argumento começar com aspa, calcula o início da mensagem e o fim do bloco do 1.º argumento
//    int contentLength = contentEnd - contentStart + 1;
//    if (contentLength >= 2 && span[contentStart] == '"')     //////////difff
//    {
//        messageStart = offset + contentStart + 1; // Logo após a primeira aspa: "aa" -> aponta para 'a'
//        messageEnd = offset + contentEnd + (span[contentEnd] == '"' ? 0 : 1); // Fim do bloco antes da vírgula/parêntese
//    }

//    return new ExceptionMessagePosition(true, afterOpenParent, beforeCloseParent, messageStart, messageEnd);
//}
