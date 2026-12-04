using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace UpdateSourceCodeExceptions
{
    //Function via IA and minimal updates...

    internal class ErrorCodeRegexHelper 
    {
        private readonly string _cleanPattern;
        private readonly Regex _regex;
        private readonly Random _random;

        public string Pattern { get; private set; }
    
        
        public ErrorCodeRegexHelper(string regexPattern)
        {
            if (regexPattern == null)
                throw new ArgumentNullException(nameof(regexPattern));

            Pattern = regexPattern;

            _cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');
            _regex = new Regex(regexPattern, RegexOptions.Compiled);
            _random = new Random();
        }

        public ErrorCodeRegexHelper(string regexPattern, Random random)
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

            while ( inx < len)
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
    }

}
