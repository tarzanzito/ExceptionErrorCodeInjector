using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace ExceptionErrorCodeInjector
{
    internal sealed class AppInfo
    {
        public string AssemblyName { get; init; }
        public string ExecutableName { get; init; }
        public string Version { get; init; }
        public string Company { get; init; }
        public string Authors { get; init; }
        public string Product { get; init; }

        public AppInfo(string assemblyName, string executableName, string version, string company, string authors, string product)
        {
            AssemblyName = assemblyName;
            ExecutableName = executableName;
            Version = version;
            Company = company;
            Authors = authors;
            Product = product;
        }
    }
}

