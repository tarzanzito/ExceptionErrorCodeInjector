using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace UpdateSourceCodeExceptions
{
    internal enum BackupType
    {
        InitalTreeZip,
        FileByFileBefore,
        Both
    }
    //Operation "Clean Up Mads Torgersen"
    //internal readonly record struct ArgumentsData(string ProjectDir, string ErrorCodePattern);
    internal sealed class ArgumentsData
    {
        public string ProjectDir { get; init; }
        public string ErrorCodePattern { get; init; }
        public BackupType BackupType { get; init; }

        public ArgumentsData(string projectFolder, string errorCodePattern, string backupType)
        {
            ProjectDir = projectFolder;
            ErrorCodePattern = errorCodePattern;

            string backup = backupType is null ? "" : backupType.ToUpper();

            if (backup.Contains("ZIP"))
                BackupType = BackupType.InitalTreeZip;
            else if (backup.Contains("FILE"))
                BackupType = BackupType.FileByFileBefore;
            else
                BackupType = BackupType.Both;
        }
    }
}

//class Program
//{
//    static async Task<int> Main(string[] args)
//    {
//        var rootFolderArg = new Argument<DirectoryInfo>("root-folder", "Pasta raiz");
//        var patternOption = new Option<string>(new[] { "--pattern", "-p" }, () => "*.cs", "Padrão de ficheiros");
//        var backTypeOption = new Option<BackType>(new[] { "--back-type", "-b" }, () => BackType.A, "Tipo de backup");

//        var rootCommand = new RootCommand("Ferramenta xpto")
//        {
//            rootFolderArg,
//            patternOption,
//            backTypeOption
//        };

//        // Zero lambdas! Aponta direto para o teu método tradicional:
//        rootCommand.SetHandler(ExecutarXpto, rootFolderArg, patternOption, backTypeOption);

//        return await rootCommand.InvokeAsync(args);
//    }

//    // O teu método normal, limpo, fácil de ler e fazer debug:
//    static void ExecutarXpto(DirectoryInfo rootFolder, string pattern, BackType backType)
//    {
//        Console.WriteLine($"Pasta: {rootFolder.FullName}");
//        Console.WriteLine($"Pattern: {pattern}");
//        Console.WriteLine($"BackType: {backType}");
//    }
//}

//1.As 3 Peças Fundamentais de uma CLI


//Peça	Sintaxe	Obrigatório?	Exemplo	Quando usar
//Comando / Subcomando	Palavra simples	Opcional	git commit ou dotnet build	Quando a ferramenta faz várias ações distintas (ex: analyze, fix).
//Argumento	Sem hífen (-)	Geralmente Sim	meuapp.exe C:\Projeto Para o alvo principal da ação (ex: ficheiro ou pasta a processar).
//Opção (Flag)	--nome ou -n	Geralmente Não	--format Xml ou -f Xml	Para configurações, filtros ou modificadores com valor por defeito.

//1. As 3 Peças Fundamentais de uma CLIExportar para Sheets

//2. Regras de Ouro das Opções (-- vs -)

//• Nome completo (--kebab-case): Usa sempre dois hífens e letras minúsculas separadas por hífen (nunca camelCase nem PascalCase).
//	• ✅ --output-file, --dry-run, --export-format
//	• ❌ --OutputFile, --exportFormat
//• Atalho curto (- + 1 letra): Usa apenas um hífen e uma única letra para as opções mais frequentes.
//	• ✅ -o (para --output), -f (para --format), -v (para --verbose)
//	• ❌ -out (um hífen com várias letras viola o padrão POSIX; em CLIs modernas, -abc significa juntar -a -b -c).
//• Opções Booleanas (Flags): Não devem pedir true ou false. A simples presença ativa a opção.
//	• ✅ meuapp.exe --dry-run (ativa o modo de simulação)
//	• ❌ meuapp.exe --dry-run true
//• Opções padrão obrigatórias em qualquer boa CLI:
//	• -h / --help: Mostra os comandos, opções e exemplos.
//	• --version: Mostra a versão da ferramenta.

//3. Exemplos Reais aplicados ao teu Rewriter

//Vê como o utilizador pode invocar a tua ferramenta de forma natural seguindo estas regras:

//Exemplo A: Execução simples(usa os valores por defeito)


//class Program
//{
//    static async Task<int> Main(string[] args)
//    {
//        // 1. Argumento obrigatório: rootFolder
//        var rootFolderArg = new Argument<DirectoryInfo>(
//            name: "root-folder",
//            description: "Pasta raiz a processar");

//        // 2. Opção com parâmetro de texto: pattern
//        var patternOption = new Option<string>(
//            aliases: new[] { "--pattern", "-p" },
//            getDefaultValue: () => "*.cs",
//            description: "Padrão de pesquisa de ficheiros (ex: *.cs)");

//        // 3. Opção restrita ao Enum (a, b ou c): backType
//        var backTypeOption = new Option<BackType>(
//            aliases: new[] { "--back-type", "-b" },
//            getDefaultValue: () => BackType.A,
//            description: "Tipo de backup (A, B ou C)");

//        // 4. Montar o comando raiz
//        var rootCommand = new RootCommand("Ferramenta xpto")
//        {
//            rootFolderArg,
//            patternOption,
//            backTypeOption
//        };

//        // 5. Executar a lógica com os valores já validados
//        rootCommand.SetHandler((DirectoryInfo rootFolder, string pattern, BackType backType) =>
//        {
//            Console.WriteLine($"Pasta: {rootFolder.FullName}");
//            Console.WriteLine($"Pattern: {pattern}");
//            Console.WriteLine($"BackType: {backType}");

//            // Chama aqui o teu código!
//        }, rootFolderArg, patternOption, backTypeOption);

//        return await rootCommand.InvokeAsync(args);
//    }
//}