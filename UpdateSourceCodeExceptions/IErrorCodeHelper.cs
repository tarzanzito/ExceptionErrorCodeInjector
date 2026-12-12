using System;


namespace UpdateSourceCodeExceptions
{
    internal interface IErrorCodeHelper
    {
        string Pattern { get; }
        string Generate();
        bool IsValid(string input);
    }
}
