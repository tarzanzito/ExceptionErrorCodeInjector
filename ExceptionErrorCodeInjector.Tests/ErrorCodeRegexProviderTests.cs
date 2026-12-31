using System;
using Xunit;
using ExceptionErrorCodeInjector;
using System.ComponentModel;
//ExceptionErrorCodeInjector.   internal interface IErrorCodeProvider
//ExceptionErrorCodeInjector

namespace ExceptionErrorCodeInjectorTests
{
    public class ErrorCodeRegexProviderTests
    {
        //Note: Pattern
        //with '^' at begin                   - is like   'codePattern*'
        //with '^' at begin and '$' aten end  - is equals 'codePattern'
        //with '$' aten end                   - is like   '*codePattern'
        //without '^' and without '$'         - is like   '*codePattern*'

        private const string CodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-";
        private const string InvalidCodePattern = @"^[\ERR-A-Z][0-9][A-Z][0-9][A-Z]\]-";

        [Theory]
        [InlineData("", false)]
        [InlineData("[ERR-A1B2C]-", true)]
        [InlineData("[ERR-A1B2C]", false)]
        [InlineData("[ERR-A1B2C]-Disk failure", true)]
        [InlineData("Prefix [ERR-Z9Y8X]-", false)]
        [InlineData("[ERR-Z9Y8X]-Suffix", true)]
        [InlineData("Prefix [ERR-Z9Y8X]-Sufixo", false)]
        public void IsMatch_Validations_Same_CodePattern(string input, bool expected)
        {
            IErrorCodeProvider provider = new ErrorCodeRegexProvider(CodePattern);

            bool result = provider.IsMatch(input);

            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(@"^\[E.R.R-[A-Z][0-9][A-Z]\] = ", "[E.R.R-Z9Y] = ", true)]
        [InlineData(@"^\[WRN-[A-Z][0-9][A-Z][0-9][0-9]\]-", "Prefix [WRN-Z9Y85]-", false)]
        [InlineData(@"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-", "Prefix [ERR-Z9Y8X]-Suffix", true)]
        [InlineData(@"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]$", "Prefix [ERR-Z9Y8X]", true)]
        [InlineData(@"\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-$", "[ERR-Z9Y8X]-Suffix", false)]
        public void IsMatch_Validations_Different_CodePattern(string pattern, string input, bool expected)
        {
            IErrorCodeProvider provider = new ErrorCodeRegexProvider(pattern);

            bool result = provider.IsMatch(input);

            Assert.Equal(expected, result);
        }

        [Fact]
        public void Constructor_WithEmptyPattern_CreatesInstance()
        {
            Assert.Throws<ArgumentException>(
                () => new ErrorCodeRegexProvider(""));

            //if need ex
            //ArgumentException ex = Assert.Throws<ArgumentException>(
            //    () => new ErrorCodeRegexProvider(""));

            //Assert.Equal("directoryInfo", ex.ParamName);
        }

        [Fact]
        public void Constructor_WithInValidPattern_CreatesInstance()
        {
            Assert.Throws<System.Text.RegularExpressions.RegexParseException>(
               () => new ErrorCodeRegexProvider(InvalidCodePattern));
        }

        [Fact]
        public void Generate()
        {
            IErrorCodeProvider provider = new ErrorCodeRegexProvider(CodePattern);

            string code = provider.Generate();
            bool result = provider.IsMatch(code);

            Assert.True(result);

        }
    }
}
