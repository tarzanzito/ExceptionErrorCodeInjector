using System;
using System.IO;
using System.Reflection;

namespace ExceptionErrorCodeInjector
{
     internal sealed class AppInfo
    {
        #region Public Properties

        public string AssemblyName { get; } = string.Empty;
        public string ExecutableName { get; } = string.Empty;
        public string Version { get; } = string.Empty;
        public string Company { get; } = string.Empty;
        public string Authors { get; } = string.Empty;
        public string Product { get; } = string.Empty;

        #endregion

        #region Private Static Fields

        private static AppInfo? _instance;

        #endregion

        #region Private Constructors

        private AppInfo()
        {
            try
            {
                Assembly assembly = GetAssembly();
                AssemblyName = GetAssemblyName(assembly);
                ExecutableName = GetExecutableName();
                Version = GetVersion(assembly);
                Company = GetCompany(assembly);
                Authors = GetAuthors(assembly);
                Product = GetProduct(assembly);
            }
            catch { }
        }

        #endregion

        #region Public Static Methods

        public static AppInfo GetInstance()
        {
            if (_instance is null)
                _instance = new AppInfo();

            return _instance;
        }

        #endregion

        #region Private Static Methods

        private static Assembly GetAssembly()
        {
            return Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        }

        private static string GetAssemblyName(Assembly assembly)
        {
            return assembly.GetName().Name ?? string.Empty;
        }
        
        private static string GetExecutableName()
        {
           return Path.GetFileName(Environment.ProcessPath) ?? string.Empty;
        }

        private static string GetVersion(Assembly assembly)
        {
            AssemblyInformationalVersionAttribute? infoVersion =
                assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();

            if (infoVersion is not null)
                return infoVersion.InformationalVersion.Split('+')[0];
            else
            {
                Version? assemblyVersion = assembly.GetName().Version;
                if (assemblyVersion is not null)
                    return assemblyVersion.ToString();
            }

            return string.Empty;
        }

        private static string GetCompany(Assembly assembly)
        {
            AssemblyCompanyAttribute? companyAttr =
                assembly.GetCustomAttribute<AssemblyCompanyAttribute>();
                
            return companyAttr is not null ? companyAttr.Company : string.Empty;
        }

        private static string GetAuthors(Assembly assembly)
        {
            foreach (AssemblyMetadataAttribute attrib in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
            {
                if (attrib.Key == "Authors")
                {
                    if (attrib.Value is not null)
                        return attrib.Value;
                }
            }

            return string.Empty;
        }

        private static string GetProduct(Assembly assembly)
        {
            AssemblyProductAttribute? productAttr =
                assembly.GetCustomAttribute<AssemblyProductAttribute>();

            return productAttr is not null ? productAttr.Product : string.Empty;
        }

        #endregion
    }
}

