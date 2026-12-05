using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text.RegularExpressions;


//Técnicas chave para aplicares nos teus outros cenários com Substring:

//• ReadOnlySpan<char> em vez de string: Sempre que precisares de ler partes de uma string (como num parser ou leitura de ficheiros/logs), usa str.AsSpan().Slice(start, length). É apenas um ponteiro + tamanho na stack, com custo zero de memória.
//• int.Parse(span) / double.Parse(span): Desde o .NET Core 2.1, os métodos .Parse() e .TryParse() aceitam ReadOnlySpan<char> diretamente, dispensando o .Substring() ou .Split() antes de converter texto em números.
//• stackalloc + Span<char>: Para construir strings pequenas (até ~256/512 caracteres) em métodos chamados com muita frequência, montar o resultado na stack com stackalloc e chamar new string(buffer) no final evita o uso de StringBuilder e reduz a pressão no Garbage Collector.
//• string.Create: Quando precisas mesmo de criar uma string nova a partir de uma coleção ou cálculo, string.Create aloca diretamente a memória final da string e deixa-te preencher os caracteres lá dentro, evitando criar um char[] intermédio.
namespace UpdateSourceCodeExceptionsSpan
{
    //Function via IA and minimal updates...
    //string !! alertei IA por existencia de string que diminui a performance
    //" = new Random" tambem parece ser muito mau por causa da concurencia. usar " = Random.Shared"

    internal sealed class ErrorCodeRegexHelperSpan
    {
        private readonly record struct Token(string CharPool, int MinCount, int MaxCount);
        private readonly record struct ParseNextTokenResult(string CharPool, int Index);
        private readonly record struct QuantifierResult(int NextIndex, int Min, int Max);
        private readonly List<Token> _tokens = new();
        private readonly Regex _regex;
        private int _maxOutputLength;

        public string Pattern { get; }

        public ErrorCodeRegexHelperSpan(string regexPattern)
        {
            if (string.IsNullOrEmpty(regexPattern))
                throw new ArgumentException("Paramter: 'regexPattern' is null or empty.");

          

            Pattern = regexPattern;
            _regex = new Regex(regexPattern, RegexOptions.Compiled); //can throw !!

            ReadOnlySpan<char> cleanSpan = regexPattern.AsSpan().TrimStart('^').TrimEnd('$');

            CompileTokens(cleanSpan);
        }

        public string Generate()
        {
            Span<char> buffer = _maxOutputLength <= 256
                ? stackalloc char[_maxOutputLength]
                : new char[_maxOutputLength];

            int pos = 0;

            foreach (Token token in _tokens)
            {
                int count = token.MinCount == token.MaxCount
                    ? token.MinCount
                    : Random.Shared.Next(token.MinCount, token.MaxCount + 1);

                //string pool = token.CharPool; //only copy reference
                ReadOnlySpan<char> pool = token.CharPool; // Conversão implícita sem alocação

                int poolLength = pool.Length;

                if (poolLength == 1)
                {
                    buffer.Slice(pos, count).Fill(pool[0]);
                    pos += count;
                }
                else
                {
                    for (int c = 0; c < count; c++)
                    {
                        buffer[pos++] = pool[Random.Shared.Next(poolLength)];
                    }
                }
            }

            return new string(buffer.Slice(0, pos));
        }

        public bool IsValid(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            return _regex.IsMatch(input);
        }
        
        //private static int CalculateMaxOutputLength(ReadOnlySpan<char> pattern)
        //{
        //    int maxLength = 0;
        //    int index = 0;

        //    while (index < pattern.Length)
        //    {
        //        string charPool = ParseNextToken(pattern, ref index);
        //        QuantifierResult quantifier = ParseQuantifier(pattern, index);
        //        index = quantifier.NextIndex;

        //        tokens.Add(new Token(charPool, quantifier.Min, quantifier.Max));
        //        maxLength += quantifier.Max;
        //    }

        //    // Lógica de cálculo...
        //    return calculatedLength;
        //}

        private void CompileTokens(ReadOnlySpan<char> pattern)
        {
            _maxOutputLength = 0;
            int index = 0;

            while (index < pattern.Length)
            {
                ParseNextTokenResult parseNextTokenResult = ParseNextToken(pattern, index);
                string charPool = parseNextTokenResult.CharPool;  //string
                index = parseNextTokenResult.Index;

                QuantifierResult quantifier = ParseQuantifier(pattern, index);
                index = quantifier.NextIndex;

                Console.WriteLine($"charPool='{charPool}', Min={quantifier.Min}, Max={quantifier.Max}");

                _tokens.Add(new Token(charPool, quantifier.Min, quantifier.Max));
                _maxOutputLength += quantifier.Max;
            }
        }

        private const string digits = "0123456789";
        private const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        
        //private static string ParseNextToken(ReadOnlySpan<char> pattern, ref int index)
        private static ParseNextTokenResult ParseNextToken(ReadOnlySpan<char> pattern, int index)
        {
            char current = pattern[index];
            string charPool;

            if (current == '\\' && index + 1 < pattern.Length)
            {
                char escapedChar = pattern[index + 1];
                index += 2;

                switch (escapedChar)
                {
                    case 'd':
                        charPool = digits;
                        break;
                    case 'w':
                        //'w' => "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_",
                        charPool = letters;
                        break;
                    default:
                        charPool = escapedChar.ToString();
                        break;
                }

                return new ParseNextTokenResult(charPool, index);
            }

            if (current == '[')
            {
                int relativeEnd = pattern.Slice(index + 1).IndexOf(']');
                if (relativeEnd == -1)
                    throw new FormatException("Unclosed '[' in regex pattern.");

                ReadOnlySpan<char> content = pattern.Slice(index + 1, relativeEnd);
                index += relativeEnd + 2;

                charPool = ExpandCharacterClass(content);
                return new ParseNextTokenResult(charPool, index);
            }

            index++;
            charPool = current.ToString();
  
            return new ParseNextTokenResult(charPool, index);
        }

        private static string ExpandCharacterClass(ReadOnlySpan<char> content)
        {
            var chars = new HashSet<char>();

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

            return string.Create(chars.Count, chars, static (span, set) =>
            {
                int i = 0;
                foreach (char c in set)
                {
                    span[i++] = c;
                }
            });
        }

        private static QuantifierResult ParseQuantifier(ReadOnlySpan<char> pattern, int index)
        {
            if (index >= pattern.Length || pattern[index] != '{')
                return new QuantifierResult(index, 1, 1);

            int relativeEnd = pattern.Slice(index + 1).IndexOf('}');
            if (relativeEnd == -1)
                throw new FormatException("Unclosed '{' in regex pattern.");

            ReadOnlySpan<char> inside = pattern.Slice(index + 1, relativeEnd);
            int nextIndex = index + relativeEnd + 2;

            int commaIndex = inside.IndexOf(',');
            if (commaIndex != -1)
            {
                int min = int.Parse(inside.Slice(0, commaIndex));
                ReadOnlySpan<char> maxSpan = inside.Slice(commaIndex + 1);

                int max = maxSpan.IsWhiteSpace()
                    ? min + 5
                    : int.Parse(maxSpan);

                return new QuantifierResult(nextIndex, min, max);
            }

            int exact = int.Parse(inside);
            return new QuantifierResult(nextIndex, exact, exact);
        }
    }
}
