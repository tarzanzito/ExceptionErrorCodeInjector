using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

//Programming without a "functional paradigm" (and 'prop drilling' / "intermediary" parameters).
//Architectural decision: Accessing fields. (*versus* passing parameters in private methods)
//
namespace UpdateSourceCodeExceptions
{
    //Function requested via IA with personal updates...
    //
    //Note-01: Random() - .NET docs.
    //'x = new Random()' This seems like a terrible idea, considering the multi-thread. So, use "x = Random.Shared" instead.
    //
    //Patterns
    //----------------------------------------------------------------------------
    // Shortcut - Meaning in general Regex                       - Equivalent
    // \d         Digits (numbers)                                 [0-9]
    // \w         Word characters (letters, numbers, and _)        [A-Za-z0-9_]
    // \s         Whitespace (space, tab, line break)              [ \t\r\n]
    // \D         Everything except a digit                        [^0-9]
    // \W         Everything except word characters                [^A-Za-z0-9_]
    // \S         Everything except whitespace                     [^ \t\r\n]
    //----------------------------------------------------------------------------
    //
    internal sealed class ErrorCodeRegexProvider : IErrorCodeProvider
    {
        #region Nested Structs

        private readonly record struct Token(string Pool, int MinCount, int MaxCount);
        private readonly record struct ParseNextTokenResult(string Pool, int Index);
        private readonly record struct QuantifierResult(int NextIndex, int Min, int Max);

        #endregion

        #region Constants

        private const string Digits = "0123456789";
        private const string LargeLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"; //original include '_' at end
        private const string SmallLetters = "abcdefghijklmnopqrstuvwxyz"; //original include '_' at end
        private const string AllLetters = LargeLetters + SmallLetters + Digits; //original include '_' at end
        private const string NonWordChars = "!\"#$%&'()*+,-./:;<=>?@[\\]^`{|}~ ";
        private const string NonDigits = AllLetters + NonWordChars;

        #endregion

        #region Private Fields

        private readonly List<Token> _tokens = new();
        private readonly Regex _regex;
        private readonly string _cleanPattern;

        #endregion

        #region Public Properties

        public string Pattern { get; }

        #endregion

        #region Constructors

        public ErrorCodeRegexProvider(string regexPattern)
        {
            if (string.IsNullOrEmpty(regexPattern))
                throw new ArgumentException($"Argument: '{nameof(regexPattern)}' is null or empty.");
         
            Pattern = regexPattern;
            _regex = new Regex(regexPattern, RegexOptions.Compiled); //can throw exceptions !
            _cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');

            CompileTokens();
        }

        #endregion

        #region Public Methods

        public string Generate()
        {
            StringBuilder stringBuilder = new();

            foreach (Token token in _tokens)
            {
                int count = token.MinCount == token.MaxCount
                    ? token.MinCount
                    : Random.Shared.Next(token.MinCount, token.MaxCount + 1); //NOTE-01

                string pool = token.Pool;

                if (pool.Length == 1)
                    stringBuilder.Append(pool[0], count);
                else
                {
                    for (int c = 0; c < count; c++)
                        stringBuilder.Append(pool[Random.Shared.Next(pool.Length)]); //NOTE-01
                }
            }

            return stringBuilder.ToString();
        }
        
        public bool IsMatch(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            return _regex.IsMatch(input);
        }
                      
        public bool IsValidPattern(string pattern)
        {
            if (string.IsNullOrEmpty(pattern))
                return false;

            try
            {
                _ = new Regex(pattern);
                return true;
            }
            catch(Exception)
            {
                return false;
            }
        }

        #endregion

        #region Private Methods

        private void CompileTokens()
        {
            int index = 0;

            while (index < _cleanPattern.Length)
            {
                //Console.WriteLine($"CompileTokens(): cleanPattern='{cleanPattern}', index={index})");

                ParseNextTokenResult parseNextTokenResult = ParseNextToken(index);
                index = parseNextTokenResult.Index;

                //Console.WriteLine($"parseNextTokenResult: cleanPattern='{parseNextTokenResult.Pool}', index={parseNextTokenResult.Index})");

                QuantifierResult quantifierResult = ParseQuantifier(index);
                index = quantifierResult.NextIndex;

                //Console.WriteLine($"QuantifierResult: NextIndex={quantifier.NextIndex}, 'Min={quantifier.Min}, Max={quantifier.Max}");

                Token token = new(parseNextTokenResult.Pool, quantifierResult.Min, quantifierResult.Max);
                _tokens.Add(token);
            }
        }

        private ParseNextTokenResult ParseNextToken(int index)
        {
            string stringPool;

            char current = _cleanPattern[index];

            if ((current == '\\') && (index + 1 < _cleanPattern.Length))
            {
                char escapedChar = _cleanPattern[index + 1];
                index += 2;

                switch (escapedChar)
                {
                    case 'd':
                        stringPool = Digits; // [0-9]
                        break;
                    case 'D':
                        stringPool = NonDigits; // [^0-9] (everything except digits)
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
                int endBracket = _cleanPattern.IndexOf(']', index + 1);
                if (endBracket == -1)
                    throw new FormatException("Unclosed '[' in regex pattern.");

                string charClass = _cleanPattern.Substring(index + 1, endBracket - index - 1);
                index = endBracket + 1;

                stringPool = ExpandCharacterClass(charClass);

                return new ParseNextTokenResult(stringPool, index);
            }

            index++;
            stringPool = current.ToString();
  
            return new ParseNextTokenResult(stringPool, index);
        }

        private QuantifierResult ParseQuantifier(int index)
        {
            if (index >= _cleanPattern.Length || _cleanPattern[index] != '{')
                return new QuantifierResult(index, 1, 1);

            int endBrace = _cleanPattern.IndexOf('}', index + 1);
            if (endBrace == -1)
                throw new FormatException("Unclosed '{' in regex pattern.");

            string inside = _cleanPattern.Substring(index + 1, endBrace - index - 1);
            string[] parts = inside.Split(',');

            int min = int.Parse(parts[0]);
            int max = parts.Length > 1 ? int.Parse(parts[1]) : min;

            return new QuantifierResult(endBrace + 1, min, max);
        }

        #endregion

        #region Private Static Methods

        private static string ExpandCharacterClass(string charClass)
        {
            HashSet<char> chars = new();

            for (int j = 0; j < charClass.Length; j++)
            {
                if (j + 2 < charClass.Length && charClass[j + 1] == '-')
                {
                    char start = charClass[j];
                    char end = charClass[j + 2];

                    if (start > end)
                        throw new ArgumentException($"Invalid range in character class: '{start}-{end}'.");

                    for (char ch = start; ch <= end; ch++)
                        chars.Add(ch);

                    j += 2;
                }
                else
                    chars.Add(charClass[j]);
            }

            return string.Concat(chars);
        }

        #endregion
 
    }
}
