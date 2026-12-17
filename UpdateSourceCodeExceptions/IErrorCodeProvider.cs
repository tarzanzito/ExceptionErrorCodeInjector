using System;


//Por que evitar Helper, Handler e Manager aqui?

//• Por que não Manager? A interface não gere estado, sessões, nem o ciclo de vida de coleções de objetos. Apenas gera e valida strings.
//• Por que não Handler? Não reage a um evento, comando ou pedido HTTP específico (não tem um método Handle()).
//• Por que não Helper? Em C#, Helpers são geralmente classes static sem interface. Se criou uma interface para injetar via Dependency Injection (DI), o sufixo Helper não faz sentido.

//Sugestões de nomes mais adequados (em ordem de preferência)

//1. IErrorCodeProvider (Recomendado): É o padrão da Microsoft quando uma classe é responsável por fornecer/gerar um valor específico (Generate()) e encapsular a lógica associada a ele (como o Pattern).
//2. IErrorCodeFormatter ou IErrorCodeStrategy: Excelente se você tiver várias implementações diferentes desta interface (ex: NumericErrorCodeStrategy, AlphanumericErrorCodeStrategy) usando o Strategy Pattern.
//3. IErrorCodeService: Um termo neutro e seguro caso a geração do código dependa de fatores externos (como consultar uma base de dados ou configuração).

namespace UpdateSourceCodeExceptions
{
    internal interface IErrorCodeProvider
    {
        string Pattern { get; }
        string Generate();
        bool IsMatch(string input);
        bool IsValidPattern(string pattern);
    }
}
