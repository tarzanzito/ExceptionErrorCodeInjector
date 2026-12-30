namespace ExceptionErrorCodeInjector
{
     internal sealed class AppInfo
    {
        #region Public Properties

        public string AssemblyName { get; init; }
        public string ExecutableName { get; init; }
        public string Version { get; init; }
        public string Company { get; init; }
        public string Authors { get; init; }
        public string Product { get; init; }

        #endregion

        #region Public Constructors

        public AppInfo(string assemblyName, string executableName, string version, string company, string authors, string product)
        {
            AssemblyName = assemblyName;
            ExecutableName = executableName;
            Version = version;
            Company = company;
            Authors = authors;
            Product = product;
        }

        #endregion
    }
}

