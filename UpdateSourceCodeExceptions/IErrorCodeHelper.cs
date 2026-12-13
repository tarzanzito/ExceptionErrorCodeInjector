using System;


namespace UpdateSourceCodeExceptions
{
    internal interface IErrorCodeHelper
    {
        string Pattern { get; }
        string Generate();
        bool IsMatch(string input);
        bool IsValidPattern(string pattern);
    }
}
