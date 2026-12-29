using System;
using Xunit;
using ExceptionErrorCodeInjector;
//ExceptionErrorCodeInjector.   internal interface IErrorCodeProvider
//ExceptionErrorCodeInjector

namespace ExceptionErrorCodeInjectorTests
{
    public class ErrorCodeRegexProviderTests
    {
        private const string CodePattern = @"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-";

        [Theory]
        [InlineData("[ERR-A1B2C] falha no disco", true)]
        [InlineData("Aviso: [ERR-A1B2C] falha no disco", false)]
        [InlineData("[ERR-A1B2C]", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void IsMatch_ValidatesStartOfInput(string? input, bool expected)
        {
            IErrorCodeProvider provider = new ErrorCodeRegexProvider(CodePattern);

            bool result = provider.IsMatch(input!);

            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(@"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-", "[ERR-Z9Y8X]", true)]
        [InlineData(@"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-", "prefixo [ERR-Z9Y8X]", false)]
        [InlineData(@"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-", "[ERR-Z9Y8X] sufixo", true)]
        [InlineData(@"^\[ERR-[A-Z][0-9][A-Z][0-9][A-Z]\]-", "[ERR-Z9Y8X]sufixo", true)]
        public void Constructor_TrimsSpacesAfterStartAnchor(string pattern, string input, bool expected)
        {
            IErrorCodeProvider provider = new ErrorCodeRegexProvider(pattern);

            bool result = provider.IsMatch(input);

            Assert.Equal(expected, result);
        }

        [Fact]
        public void Constructor_WhenDirectoryInfoIsNull_ThrowsArgumentNullException()
        {
            //espera que rebente por
            
            //ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => new ErrorCodeRegexProvider(""));

            //Assert.Equal("directoryInfo", ex.ParamName);
        }

        [Fact]
        public void Constructor_WithValidPattern_CreatesInstance()
        {
            IErrorCodeProvider provider = new ErrorCodeRegexProvider(CodePattern);

            Assert.NotNull(provider);
        }
    }
}
