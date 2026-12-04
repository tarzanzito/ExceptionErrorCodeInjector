//using System;
//using System.Collections.Generic;
//using System.Text;
//using System.Text.RegularExpressions;

//namespace UpdateSourceCodeExceptions
//{
//    internal static class ErrorCodeHelper
//    {

//        private const string UppercaseLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
//        private const string LowercaseLetters = "abcdefghijklmnopqrstuvwxyz";
//        private const string AllLetters = UppercaseLetters + LowercaseLetters;
//        private const string Digits = "0123456789";
//        private const string Alphanumeric = AllLetters + Digits;

//        /// <summary>
//        /// Generates a random string based on a mask:
//        /// L = Uppercase letter (A-Z)
//        /// l = Lowercase letter (a-z)
//        /// ? = Any letter (A-Z, a-z)
//        /// 0 = Digit (0-9)
//        /// A = Alphanumeric (letter or digit)
//        /// \ = Escape character (keeps the next character literal)
//        /// </summary>
//        public static string GenerateCodeFomMask(string mask)
//        {
//            //ArgumentNullException.ThrowIfNull(mask);

//            StringBuilder stringBuilder = new(mask.Length);
//            bool escapeNext = false;

//            foreach (char c in mask)
//            {
//                if (escapeNext)
//                {
//                    stringBuilder.Append(c);
//                    escapeNext = false;
//                    continue;
//                }

//                switch (c)
//                {
//                    case '\\':
//                        escapeNext = true;
//                        break;
//                    case 'L':
//                        stringBuilder.Append(GetRandomChar(UppercaseLetters));
//                        break;
//                    case 'l':
//                        stringBuilder.Append(GetRandomChar(LowercaseLetters));
//                        break;
//                    case '?':
//                        stringBuilder.Append(GetRandomChar(AllLetters));
//                        break;
//                    case '0':
//                        stringBuilder.Append(GetRandomChar(Digits));
//                        break;
//                    case 'A':
//                        stringBuilder.Append(GetRandomChar(Alphanumeric));
//                        break;
//                    default:
//                        stringBuilder.Append(c);
//                        break;
//                }
//            }

//            return stringBuilder.ToString();
//        }

//        private static char GetRandomChar(string pool)
//        {
//            return pool[Random.Shared.Next(pool.Length)];
//        }



//        private readonly Regex _validator;
//        private readonly Random _random;


//        //public static GenerateCodeFomPattern(string regexPattern)
//        //{
//        //    if (regexPattern == null)
//        //        throw new ArgumentNullException(nameof(regexPattern));

//        //    Pattern = regexPattern;
//        //    _cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');
//        //    _validator = new Regex(regexPattern, RegexOptions.Compiled);
//        //    _random = random ?? new Random();
//        //}

//        public static string GenerateCodeFomPattern(string regexPattern)
//        {
//           //     if (regexPattern == null)
//           //         throw new ArgumentNullException(nameof(regexPattern));

//        //    Pattern = regexPattern;
//        string cleanPattern = regexPattern.TrimStart('^').TrimEnd('$');
//            //    
//            //    _random = random ?? new Random();

//            Random random = new ();

//            StringBuilder result = new();
//            int index = 0;

//            while (index < cleanPattern.Length)
//            {
//                string charPool = ParseNextToken(ref index);
//                int count = ParseQuantifier(ref index);

//                for (int c = 0; c < count; c++)
//                {
//                    result.Append(charPool[random.Next(charPool.Length)]);
//                }
//            }

//            return result.ToString();
//        }

//        public static bool IsValid(string regexPattern, string text)
//        {
//            Regex validator = new Regex(regexPattern, RegexOptions.Compiled);
//            return validator.IsMatch(text);
//        }

//        private static string ParseNextToken(string cleanPattern, ref int index)
//        {
//            char current = cleanPattern[index];

//            // Escape literal character (e.g. \[ or \])
//            if (current == '\\' && index + 1 < cleanPattern.Length)
//            {
//                char escapedChar = cleanPattern[index + 1];
//                index += 2;
//                return escapedChar.ToString();
//            }

//            // Character class (e.g. [A-Z], [0-9], [a-zA-Z0-9])
//            if (current == '[')
//            {
//                int endBracket = cleanPattern.IndexOf(']', index + 1);
//                if (endBracket == -1)
//                    throw new FormatException("Unclosed '[' in regex pattern.");

//                string content = cleanPattern.Substring(index + 1, endBracket - index - 1);
//                index = endBracket + 1;

//                return ExpandCharacterClass(content);
//            }

//            // Plain literal character
//            index++;
//            return current.ToString();
//        }

//        private static string ExpandCharacterClass(string content)
//        {
//            HashSet<char> chars = new HashSet<char>();

//            for (int j = 0; j < content.Length; j++)
//            {
//                if (j + 2 < content.Length && content[j + 1] == '-')
//                {
//                    char start = content[j];
//                    char end = content[j + 2];
//                    for (char ch = start; ch <= end; ch++)
//                    {
//                        chars.Add(ch);
//                    }
//                    j += 2;
//                }
//                else
//                {
//                    chars.Add(content[j]);
//                }
//            }

//            return new string(new List<char>(chars).ToArray());
//        }

//        private static int ParseQuantifier(string cleanPattern, ref int index)
//        {
//            if (index >= cleanPattern.Length || cleanPattern[index] != '{')
//                return 1;

//            int endBrace = cleanPattern.IndexOf('}', index + 1);
//            if (endBrace == -1)
//                throw new FormatException("Unclosed '{' in regex pattern.");

//            string inside = cleanPattern.Substring(index + 1, endBrace - index - 1);
//            index = endBrace + 1;

//            if (inside.Contains(","))
//            {
//                string[] parts = inside.Split(',');
//                int min = int.Parse(parts[0]);
//                int max = string.IsNullOrWhiteSpace(parts[1]) ? min + 5 : int.Parse(parts[1]);
//                return random.Next(min, max + 1);
//            }

//            return int.Parse(inside);
//        }
//    }


//}
