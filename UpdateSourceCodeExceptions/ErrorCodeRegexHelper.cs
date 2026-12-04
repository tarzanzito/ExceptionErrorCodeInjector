using System;
using System.Collections.Generic;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.RegularExpressions;

    internal class ErrorCodeRegexHelper 
    {
        private readonly string _cleanPattern;
        private readonly Regex _regex;
        private readonly Random _random;

        public string Pattern { get; private set; }
    
        
        public ErrorCodeRegexHelper(string regexPattern)
        {
            if (regexPattern == null)
            {
                throw new ArgumentNullException(nameof(regexPattern));
            }

            this.Pattern = regexPattern;
            this._cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');
            this._regex = new Regex(regexPattern, RegexOptions.Compiled);
            this._random = new Random();
        }

        public ErrorCodeRegexHelper(string regexPattern, Random random)
        {
            if (regexPattern == null)
            {
                throw new ArgumentNullException(nameof(regexPattern));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            this.Pattern = regexPattern;
            this._cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');
            this._regex = new Regex(regexPattern, RegexOptions.Compiled);
            this._random = random;
        }

        public string Generate()
        {
            StringBuilder result = new StringBuilder();
            int index = 0;

            while (index < this._cleanPattern.Length)
            {
                string charPool = this.ParseNextToken(ref index);
                int count = this.ParseQuantifier(ref index);

                for (int c = 0; c < count; c++)
                {
                    int randomIndex = this._random.Next(charPool.Length);
                    result.Append(charPool[randomIndex]);
                }
            }

            return result.ToString();
        }

        public bool IsValid(string input)
        {
            if (input == null)
            {
                return false;
            }

            return this._regex.IsMatch(input);
        }


        private string ParseNextToken(ref int index)
        {
            char current = this._cleanPattern[index];

            if (current == '\\' && index + 1 < this._cleanPattern.Length)
            {
                char escapedChar = this._cleanPattern[index + 1];
                index += 2;
                return escapedChar.ToString();
            }

            if (current == '[')
            {
                int endBracket = this._cleanPattern.IndexOf(']', index + 1);
                if (endBracket == -1)
                {
                    throw new FormatException("Unclosed '[' in regex pattern.");
                }

                string content = this._cleanPattern.Substring(index + 1, endBracket - index - 1);
                index = endBracket + 1;
                return this.ExpandCharacterClass(content);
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
            if (index >= this._cleanPattern.Length || this._cleanPattern[index] != '{')
            {
                return 1;
            }

            int endBrace = this._cleanPattern.IndexOf('}', index + 1);
            if (endBrace == -1)
            {
                throw new FormatException("Unclosed '{' in regex pattern.");
            }

            string inside = this._cleanPattern.Substring(index + 1, endBrace - index - 1);
            index = endBrace + 1;

            if (inside.Contains(","))
            {
                string[] parts = inside.Split(',');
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

                return this._random.Next(min, max + 1);
            }

            return int.Parse(inside);
        }
    }

}
