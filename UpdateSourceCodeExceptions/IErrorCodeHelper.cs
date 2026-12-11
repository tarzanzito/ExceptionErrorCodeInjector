using System;
using System.Buffers;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace UpdateSourceCodeExceptions
{
    //Function via IA with updates...
    //" = new Random()" tambem parece ser muito mau por causa da concurencia. Então usar " = Random.Shared"

    //----------------------------------------------------------------------------
    // Atalho   Significado no Regex geral                        Equivalente
    // \d       Dígitos(números)                                  [0-9]
    // \w       Caracteres de palavra(letras, números e _)        [A-Za-z0-9_]
    // \s       Espaços em branco(espaço, tab, quebra de linha)   [ \t\r\n]
    // \D       Tudo exceto dígitos                               [^0-9]
    // \W       Tudo exceto caracteres de palavra                 [^A-Za-z0-9_]
    // \S       Tudo exceto espaços em branco                     [^ \t\r\n]
    //----------------------------------------------------------------------------
    //
    
    internal interface IErrorCodeHelper
    {
        string Pattern { get; }
        string Generate();
        bool IsValid(string input);
    }
}
