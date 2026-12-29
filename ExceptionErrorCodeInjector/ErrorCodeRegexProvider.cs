using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

//This class and its methods were requested via AI and finalized with personal updates...
//Programming without a "functional paradigm" (and 'prop drilling' / "intermediary" parameters).
//Architectural decision: Accessing fields. (*versus* passing parameters in private methods)

namespace ExceptionErrorCodeInjector
{
    #region Notes
    /*
     * Note-01: Random() - .NET docs.
     * 'x = new Random()' This seems like a terrible idea, considering the multi-thread. So, use "x = Random.Shared" instead.
     *
     * 
     * Note-02: Patterns (about)
     * -------------------------------------------------------------------------
     * Shortcut - Meaning in general Regex                       - Equivalent
     * \d         Digits (numbers)                                 [0-9]
     * \w         Word characters (letters, numbers, and _)        [A-Za-z0-9_]
     * \s         Whitespace (space, tab, line break)              [ \t\r\n]
     * \D         Everything except a digit                        [^0-9]
     * \W         Everything except word characters                [^A-Za-z0-9_]
     * \S         Everything except whitespace                     [^ \t\r\n]
     * --------------------------------------------------------------------------
     *
     *     
     * Note-03: REGEX ANCHORS (^ and $)
     * -------------------------------------------------------------------------
     * 1. WITH ^ and $  ->  ^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]$
     *    Validates the ENTIRE string (exact match).
     *    - "[ERR-P7S5O]"        -> TRUE
     *    - "[ERR-P7S5O] error"  -> FALSE (contains extra text at the end)
     *    - "Log: [ERR-P7S5O]"   -> FALSE (contains extra text at the beginning)
     *
     * 2. WITHOUT ^ and $  ->  [ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]
     *    Searches for the pattern ANYWHERE in the string (Contains).
     *    - "[ERR-P7S5O]"        -> TRUE
     *    - "[ERR-P7S5O] error"  -> TRUE
     *    - "Log: [ERR-P7S5O]"   -> TRUE
     *
     * 3. WITH ^ ONLY  ->  ^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]
     *    Requires the string to START with the pattern (StartsWith), but allows text afterward.
     *    - "[ERR-P7S5O] error"  -> TRUE
     *    - "Log: [ERR-P7S5O]"   -> FALSE
     *
     * 4. WITH $ ONLY  ->  \[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]$
     *    Requires the string to END with the pattern (EndsWith), but allows text beforehand. *    - "Log: [ERR-P7S5O]"   -> TRUE
     *    - "[ERR-P7S5O]"        -> TRUE
     *    - "[ERR-P7S5O] erro"   -> FALSE (does not end with the pattern)
     * -------------------------------------------------------------------------
     */
    #endregion

    internal sealed class ErrorCodeRegexProvider : IErrorCodeProvider
    {
        #region Nested Structs

        private readonly record struct Token(string Pool, int MinCount, int MaxCount);
        private readonly record struct NextToken(string Pool, int Index);
        private readonly record struct Quantifier(int NextIndex, int Min, int Max);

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

        #endregion

        #region Public Constructors

        public ErrorCodeRegexProvider(string regexPattern)
        {
            if (string.IsNullOrEmpty(regexPattern))
                throw new ArgumentException($"Argument: '{nameof(regexPattern)}' is null or empty.");

            //'^' and '$' must be removed for use in ParseQuantifier
            _cleanPattern = PatternClean(regexPattern);

            //remove spaces after '^' and before '$'
            //gerate codes with one space at end
            //but valid without space at end
            string trimmedPattern = PatternTrimAnchorWhitespace(regexPattern);

            _regex = new Regex(trimmedPattern, RegexOptions.Compiled); //see Note-03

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
#if DEBUG
                Console.WriteLine($"CompileTokens(): cleanPattern='{_cleanPattern}', index={index})");
#endif
                NextToken parseNextToken = ParseNextToken(index);
                index = parseNextToken.Index;

#if DEBUG
                Console.WriteLine($"parseNextTokenResult: cleanPattern='{parseNextToken.Pool}', index={parseNextToken.Index})");
#endif

                Quantifier quantifier = ParseQuantifier(index);
                index = quantifier.NextIndex;

#if DEBUG
                Console.WriteLine($"QuantifierResult: NextIndex={quantifier.NextIndex}, 'Min={quantifier.Min}, Max={quantifier.Max}");
#endif
                Token token = new(parseNextToken.Pool, quantifier.Min, quantifier.Max);
                _tokens.Add(token);
            }
        }

        private NextToken ParseNextToken(int index)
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

                return new NextToken(stringPool, index);
            }

            if (current == '[')
            {
                int endBracket = _cleanPattern.IndexOf(']', index + 1);
                if (endBracket == -1)
                    throw new FormatException("Unclosed '[' in regex pattern.");

                string charClass = _cleanPattern.Substring(index + 1, endBracket - index - 1); //string
                index = endBracket + 1;

                stringPool = ExpandCharacterClass(charClass);

                return new NextToken(stringPool, index);
            }

            index++;
            stringPool = current.ToString();
  
            return new NextToken(stringPool, index);
        }

        private Quantifier ParseQuantifier(int index)
        {
            if (index >= _cleanPattern.Length || _cleanPattern[index] != '{')
                return new Quantifier(index, 1, 1);

            int endBrace = _cleanPattern.IndexOf('}', index + 1);
            if (endBrace == -1)
                throw new FormatException("Unclosed '{' in regex pattern.");

            string inside = _cleanPattern.Substring(index + 1, endBrace - index - 1);
            string[] parts = inside.Split(',');

            int min = int.Parse(parts[0]);
            int max = parts.Length > 1 ? int.Parse(parts[1]) : min;

            return new Quantifier(endBrace + 1, min, max);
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


        private string PatternClean(string regexPattern)
        {
            return regexPattern.TrimStart('^').TrimEnd('$');
        }

        private string PatternTrimAnchorWhitespace(string regexPattern)
        {
            bool hasStart = regexPattern.StartsWith('^');
            bool hasEnd = regexPattern.EndsWith('$');

            string cleanPattern = PatternClean(regexPattern);

            string trimmed = cleanPattern.Trim();
 
            
            return $"{(hasStart ? "^" : "")}{trimmed}{(hasEnd ? "$" : "")}";
        }

        #endregion

    }
}
