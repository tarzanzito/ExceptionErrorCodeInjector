using System;

namespace ExceptionErrorCodeInjector
{
    internal interface IErrorCodeProvider
    {
        string Generate();
        bool IsMatch(string input);
        bool IsValidPattern(string pattern);
    }
}
