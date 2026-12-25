using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace ExceptionErrorCodeInjector
{
    internal static class AppInfoParser
    {
        public static AppInfo Parse()
        {
            string assemblyName = string.Empty;
            string executableName = string.Empty;
            string version = string.Empty;
            string company = string.Empty;
            string authors = string.Empty;
            string product = string.Empty;

            try
            {
                Assembly? assembly = Assembly.GetEntryAssembly();
                if (assembly is null)
                    assembly = Assembly.GetExecutingAssembly();

                //assemblyName
                assemblyName = assembly.GetName().Name ?? string.Empty;
                if (assemblyName is null)
                    assemblyName = string.Empty;

                //executableName
                if (Environment.ProcessPath is not null)
                    executableName = Path.GetFileName(Environment.ProcessPath);

                //version
                AssemblyInformationalVersionAttribute? infoVersion =
                    assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
                if (infoVersion is not null)
                    version = infoVersion.InformationalVersion.Split('+')[0];
                else
                {
                    Version? assemblyVersion = assembly.GetName().Version;
                    if (assemblyVersion is not null)
                        version = assemblyVersion.ToString();
                }

                //company
                AssemblyCompanyAttribute? companyAttr =
                    assembly.GetCustomAttribute<AssemblyCompanyAttribute>();
                if (companyAttr is not null)
                    company = companyAttr.Company;

                //author
                foreach (AssemblyMetadataAttribute attrib in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
                {
                    if (attrib.Key == "Authors")
                    {
                        if (attrib.Value is not null)
                            authors = attrib.Value;
                        break;
                    }
                }

                //product
                AssemblyProductAttribute? productAttr =
                    assembly.GetCustomAttribute<AssemblyProductAttribute>();
                if (productAttr is not null)
                    product = productAttr.Product;
            }
            catch { }

            return new AppInfo(assemblyName, executableName, version, company, authors, product);
        }
    }
}

