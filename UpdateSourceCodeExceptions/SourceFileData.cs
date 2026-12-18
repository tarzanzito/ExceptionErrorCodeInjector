using System;
using System.Text;

//Nome Conotação no.NET	Quando usar
//SourceFileData	Representa a carga útil (payload), incluindo o conteúdo em si.	Quando transportas o texto/bytes do ficheiro em memória (o teu caso atual).
//SourceFileInfo	Sugere apenas metadados (nome, caminho, tamanho, datas), sem o conteúdo.	Se a estrutura tivesse apenas FileName e Encoding, sem a propriedade Content.

//Nota: readonly nas structs
//Uma struct imutavel só é garantida com readonly na definição:
//
//internal readonly struct Xpto
//{
//    public string Name { get; }
//}
//----------------------------------------
//sem readonly não é totalmente imutavel porque internamente ser alterado.
//internal struct Xpto
//{
//    public string Name { get; init; }
//
//    public void EstragarTudo()
//    {
//        // O compilador deixa substituir a struct inteira por uma nova!
//        this = new Xpto { Name = "Hackeado" };
//    }
//}
//
//Este problema não acontece nas classes.   this = new Xpto { Name = "Hackeado" }; dá erro
//
namespace UpdateSourceCodeExceptions
{
    //Operation "Clean Up Mads Torgersen"
    //internal readonly record struct SourceFileData(string Name, Encoding Encoding, string Content);

    internal readonly struct SourceFileData
    {
        public string Name { get; }
        public Encoding Encoding { get; }
        public string Content { get; }

        public SourceFileData(string name, Encoding encoding, string content)
        {
            Name = name;
            Encoding = encoding;
            Content = content;
        }
    }
}
