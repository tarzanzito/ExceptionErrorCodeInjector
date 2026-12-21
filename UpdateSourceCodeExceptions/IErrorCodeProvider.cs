using System;

namespace UpdateSourceCodeExceptions
{
    internal interface IErrorCodeProvider
    {
        string Generate();
        bool IsMatch(string input);
        bool IsValidPattern(string pattern);
    }
}
