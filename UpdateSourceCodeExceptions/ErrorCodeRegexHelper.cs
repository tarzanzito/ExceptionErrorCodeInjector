using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace UpdateSourceCodeExceptions
{
    //Function via IA with updates...
    //" = new Random()" tambem parece ser muito mau por causa da concurencia. Então usar " = Random.Shared"

    //----------------------------------------------------------------------------
    // Atalho   Significado no Regex geral                        Equivalente
    // \d       Dígitos(números)                                  [0-9]
    // \w       Caracteres de palavra(letras, números e _)        [A-Za-z0-9_]
    // \s       Espaços em branco(espaço, tab, quebra de linha)   [ \t\r\n]
    // \D       Tudo exceto dígitos                               [^0-9]
    // \W       Tudo exceto caracteres de palavra                 [^A-Za-z0-9_]
    // \S       Tudo exceto espaços em branco                     [^ \t\r\n]
    //----------------------------------------------------------------------------
    //
    internal sealed class ErrorCodeRegexHelper
    {
        private const string Digits = "0123456789";
        private const string LargeLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"; //original inclue '_' at end
        private const string SmallLetters = "abcdefghijklmnopqrstuvwxyz"; //original inclue '_' at end
        private const string AllLetters = LargeLetters + SmallLetters + Digits; //original inclue '_' at end
        private const string NonWordChars = "!\"#$%&'()*+,-./:;<=>?@[\\]^`{|}~ ";
        private const string NonDigits = AllLetters + NonWordChars;

        private readonly record struct Token(string Pool, int MinCount, int MaxCount);
        private readonly record struct ParseNextTokenResult(string Pool, int Index);
        private readonly record struct QuantifierResult(int NextIndex, int Min, int Max);
        private readonly List<Token> _tokens = new();
        private readonly Regex _regex;

        public string Pattern { get; }

        public ErrorCodeRegexHelper(string regexPattern)
        {
            //regexPattern = @"^[A-Z]{3}-\d{4}$";
            if (string.IsNullOrEmpty(regexPattern))
                throw new ArgumentException("Paramter: 'regexPattern' is null or empty.");

         
            Pattern = regexPattern;
            _regex = new Regex(regexPattern, RegexOptions.Compiled); //can throw !!

            string cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');

            CompileTokens(cleanPattern);
        }

        public string Generate()
        {

            StringBuilder stringBuilder = new();

            foreach (Token token in _tokens)
            {
                int count = token.MinCount == token.MaxCount
                    ? token.MinCount
                    : Random.Shared.Next(token.MinCount, token.MaxCount + 1);

                string pool = token.Pool;

                if (pool.Length == 1)
                {
                    stringBuilder.Append(pool[0], count);
                    //pos += count;
                }
                else
                {
                    for (int c = 0; c < count; c++)
                    {
                        stringBuilder.Append(pool[Random.Shared.Next(pool.Length)]);
                    }
                }
            }

            return stringBuilder.ToString();
        }

        public bool IsValid(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            return _regex.IsMatch(input);
        }
        
        private void CompileTokens(string cleanPattern)
        {
            int index = 0;

            while (index < cleanPattern.Length)
            {
                //Console.WriteLine($"CompileTokens(): cleanPattern='{cleanPattern}', index={index})");

                ParseNextTokenResult parseNextTokenResult = ParseNextToken(cleanPattern, index);
                index = parseNextTokenResult.Index;

                //Console.WriteLine($"parseNextTokenResult: cleanPattern='{parseNextTokenResult.Pool}', index={parseNextTokenResult.Index})");

                QuantifierResult quantifier = ParseQuantifier(cleanPattern, index);
                index = quantifier.NextIndex;

                //Console.WriteLine($"QuantifierResult: NextIndex={quantifier.NextIndex}, 'Min={quantifier.Min}, Max={quantifier.Max}");

                Token token = new(parseNextTokenResult.Pool, quantifier.Min, quantifier.Max);
                _tokens.Add(token);
            }
        }

       
        private static ParseNextTokenResult ParseNextToken(string cleanPattern, int index)
        {
            string stringPool;

            char current = cleanPattern[index];

            if ((current == '\\') && (index + 1 < cleanPattern.Length))
            {
                char escapedChar = cleanPattern[index + 1];
                index += 2;

                switch (escapedChar)
                {
                    case 'd':
                        stringPool = Digits; // [0-9]
                        break;
                    case 'D':
                        stringPool = NonDigits; // [^0-9] (tudo exceto dígitos)
                        break;
                    case 'w':
                        stringPool = AllLetters; //[A-Za-z0-9]
                        break;
                    case 'W':
                        stringPool = NonWordChars; // [^A-Za-z0-9_]
                        break;
                    default:
                        stringPool = escapedChar.ToString();
                        break;
                }

                return new ParseNextTokenResult(stringPool, index);
            }

            if (current == '[')
            {
                int endBracket = cleanPattern.IndexOf(']', index + 1);
                if (endBracket == -1)
                    throw new FormatException("Unclosed '[' in regex pattern.");

                string content = cleanPattern.Substring(index + 1, endBracket - index - 1); //endBracket - (index + 1)
                index = endBracket + 1;

                stringPool = ExpandCharacterClass(content);

                return new ParseNextTokenResult(stringPool, index);
            }

            index++;
            stringPool = current.ToString();
  
            return new ParseNextTokenResult(stringPool, index);
        }

        private static string ExpandCharacterClass(string content)
        {
            HashSet<char> chars = new();

            for (int j = 0; j < content.Length; j++)
            {
                if (j + 2 < content.Length && content[j + 1] == '-')
                {
                    char start = content[j];
                    char end = content[j + 2];
                    for (char ch = start; ch <= end; ch++)
                    {
                        chars.Add(ch);
                    }
                    j += 2;
                }
                else
                {
                    chars.Add(content[j]);
                }
            }

            return string.Concat(chars);
        }

        private static QuantifierResult ParseQuantifier(string pattern, int index)
        {
            if (index >= pattern.Length || pattern[index] != '{')
                return new QuantifierResult(index, 1, 1);

            int endBrace = pattern.IndexOf('}', index + 1);
            if (endBrace == -1)
                throw new FormatException("Unclosed '{' in regex pattern.");

            string inside = pattern.Substring(index + 1, endBrace - (index + 1));
            string[] parts = inside.Split(',');

            int min = int.Parse(parts[0]);
            int max = parts.Length > 1 ? int.Parse(parts[1]) : min;

            return new QuantifierResult(endBrace + 1, min, max);
        }
    }
}
