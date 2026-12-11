using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace UpdateSourceCodeExceptions
{
    //Function via IA and minimal updates...
    //string !! alertei IA por existencia de string que diminui a performance
    //" = new Random" tambem parece ser muito mau por causa da concurencia. usar " = Random.Shared"
    internal class ErrorCodeRegexHelper99
    {
        private readonly string _cleanPattern;
        private readonly Regex _regex;
        private readonly Random _random;

        public string Pattern { get; private set; }


        public ErrorCodeRegexHelper99(string regexPattern)
        {
            if (regexPattern == null)
                throw new ArgumentNullException(nameof(regexPattern));

            Pattern = regexPattern;

            _cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');
            _regex = new Regex(regexPattern, RegexOptions.Compiled);
            _random = new Random();
        }

        public ErrorCodeRegexHelper99(string regexPattern, Random random)
        {
            if (regexPattern == null)
                throw new ArgumentNullException(nameof(regexPattern));

            if (random == null)
                throw new ArgumentNullException(nameof(random));

            Pattern = regexPattern;
            _random = random;

            _cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');
            _regex = new Regex(regexPattern, RegexOptions.Compiled);
        }

        public string Generate()
        {
            StringBuilder result = new();
            int inx = 0;
            int len = _cleanPattern.Length;

            while (inx < len)
            {
                string charPool = ParseNextToken(ref inx); //string !!
                int count = ParseQuantifier(ref inx);

                for (int c = 0; c < count; c++)
                {
                    int randomIndex = _random.Next(charPool.Length);
                    result.Append(charPool[randomIndex]);
                }
            }

            return result.ToString();
        }

        public bool IsValid(string input)
        {
            if (input == null)
                return false;

            return _regex.IsMatch(input);
        }


        private string ParseNextToken(ref int index)
        {
            char current = _cleanPattern[index];

            if (current == '\\' && index + 1 < _cleanPattern.Length)
            {
                char escapedChar = _cleanPattern[index + 1];
                index += 2;
                return escapedChar.ToString();
            }

            if (current == '[')
            {
                int endBracket = _cleanPattern.IndexOf(']', index + 1);
                if (endBracket == -1)
                {
                    throw new FormatException("Unclosed '[' in regex pattern.");
                }

                string content = _cleanPattern.Substring(index + 1, endBracket - index - 1); // string!!
                index = endBracket + 1;
                return ExpandCharacterClass(content);
            }

            index++;
            return current.ToString();
        }

        private string ExpandCharacterClass(string content)
        {
            HashSet<char> chars = new HashSet<char>();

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

            char[] resultArray = new char[chars.Count];
            chars.CopyTo(resultArray);
            return new string(resultArray);
        }

        private int ParseQuantifier(ref int index)
        {
            if (index >= _cleanPattern.Length || _cleanPattern[index] != '{')
            {
                return 1;
            }

            int endBrace = _cleanPattern.IndexOf('}', index + 1);
            if (endBrace == -1)
            {
                throw new FormatException("Unclosed '{' in regex pattern.");
            }

            string inside = _cleanPattern.Substring(index + 1, endBrace - index - 1);
            index = endBrace + 1;

            if (inside.Contains(","))
            {
                string[] parts = inside.Split(','); //string
                int min = int.Parse(parts[0]);
                int max;

                if (string.IsNullOrWhiteSpace(parts[1]))
                {
                    max = min + 5;
                }
                else
                {
                    max = int.Parse(parts[1]);
                }

                return _random.Next(min, max + 1);
            }

            return int.Parse(inside);
        }


        public static string GenerateFromRegex(string pattern)
        {
            // Strip start (^) and end ($) anchors if present
            string cleanPattern = Regex.Replace(pattern, @"^\^|\$$", "");

            var result = new StringBuilder();
            int i = 0;

            while (i < cleanPattern.Length)
            {
                // Escaped characters (e.g., \[, \], \d)
                if (cleanPattern[i] == '\\' && i + 1 < cleanPattern.Length)
                {
                    char next = cleanPattern[i + 1];
                    if (next == 'd')
                        result.Append(Random.Shared.Next(0, 10));
                    else
                        result.Append(next);

                    i += 2;
                }
                // Character classes (e.g., [A-Z], [0-9])
                else if (cleanPattern[i] == '[')
                {
                    int endBracket = cleanPattern.IndexOf(']', i);
                    if (endBracket != -1)
                    {
                        string content = cleanPattern.Substring(i + 1, endBracket - i - 1);
                        result.Append(GenerateFromClass(content));
                        i = endBracket + 1;
                    }
                    else
                    {
                        result.Append(cleanPattern[i++]);
                    }
                }
                // Regular literal text (e.g., "ERR-", spaces, etc.)
                else
                {
                    result.Append(cleanPattern[i++]);
                }
            }

            return result.ToString();
        }


        public static string GenerateFromRegex2(string pattern)
        {
            if (string.IsNullOrEmpty(pattern))
                return string.Empty;

            string cleanPattern = pattern.Trim();

            // 1. Remove literal C# string wrappers if the input came from text/config (e.g., @"...";)
            if (cleanPattern.EndsWith(";"))
                cleanPattern = cleanPattern.Substring(0, cleanPattern.Length - 1).Trim();

            if (cleanPattern.StartsWith("@\"") && cleanPattern.EndsWith("\""))
                cleanPattern = cleanPattern.Substring(2, cleanPattern.Length - 3);
            else if (cleanPattern.StartsWith("\"") && cleanPattern.EndsWith("\""))
                cleanPattern = cleanPattern.Substring(1, cleanPattern.Length - 2);

            // 2. Strip start (^) and end ($) regex anchors
            cleanPattern = Regex.Replace(cleanPattern, @"^\^|\$$", "");

            var result = new StringBuilder();
            int i = 0;

            while (i < cleanPattern.Length)
            {
                // Escaped characters (e.g., \[, \], \d)
                if (cleanPattern[i] == '\\' && i + 1 < cleanPattern.Length)
                {
                    char next = cleanPattern[i + 1];
                    if (next == 'd')
                        result.Append(Random.Shared.Next(0, 10));
                    else
                        result.Append(next);

                    i += 2;
                }
                // Character classes (e.g., [A-Z], [0-9])
                else if (cleanPattern[i] == '[')
                {
                    int endBracket = cleanPattern.IndexOf(']', i);
                    if (endBracket != -1)
                    {
                        string content = cleanPattern.Substring(i + 1, endBracket - i - 1);
                        result.Append(GenerateFromClass(content));
                        i = endBracket + 1;
                    }
                    else
                    {
                        result.Append(cleanPattern[i++]);
                    }
                }
                // Regular literal text (e.g., "ERR-", spaces, etc.)
                else
                {
                    result.Append(cleanPattern[i++]);
                }
            }

            return result.ToString();
        }


        private static char GenerateFromClass(string charClass)
        {
            // Supports simple ranges like A-Z, a-z, 0-9
            if (charClass.Length == 3 && charClass[1] == '-')
            {
                return (char)Random.Shared.Next(charClass[0], charClass[2] + 1);
            }

            // Fallback for explicit character lists (e.g., [ABC])
            return charClass[Random.Shared.Next(charClass.Length)];
        }
    }

}
