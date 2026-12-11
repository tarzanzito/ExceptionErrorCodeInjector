using System;
using System.Text;

namespace UpdateSourceCodeExceptions
{
    internal static class Tests
    {
        internal static void TestsFor_ProcessLine()
        {
            Console.WriteLine("BEGIN...");

            TestsFor_ProcessLine_Unit("                throw new();"); //false, startStatement=-1, endStatement=-1
            TestsFor_ProcessLine_Unit("                throw new(\"\");"); //false, startStatement=27, endStatement=26
            TestsFor_ProcessLine_Unit("                throw new($\"\");"); //false, StartMessage=28, MessageEnd=27

            TestsFor_ProcessLine_Unit("                throw    new   (     \"aa\"        );"); //true, StartMessage=38, MessageEnd=39
            TestsFor_ProcessLine_Unit("                throw new(\"aa\");"); //true, StartMessage=27, MessageEnd=28
            TestsFor_ProcessLine_Unit("                throw new($\"bb\");"); //true, StartMessage=28, MessageEnd=29

            TestsFor_ProcessLine_Unit("                throw new Exception();"); //false, startStatement=-1, endStatement=-1
            TestsFor_ProcessLine_Unit("                throw new Exception(\"\");"); //false, StartMessage=37, MessageEnd=36
            TestsFor_ProcessLine_Unit("                throw new Exception($\"\");"); //false, StartMessage = 38, MessageEnd = 37

            TestsFor_ProcessLine_Unit("                throw new Exception(            \"aa\"             );"); //true, StartMessage = 49, MessageEnd = 50
            TestsFor_ProcessLine_Unit("                throw new Exception(\"aa\");"); //true, StartMessage=37, MessageEnd=38
            TestsFor_ProcessLine_Unit("                throw new Exception($\"bb\");"); //true, StartMessage=38, MessageEnd=39

            TestsFor_ProcessLine_Unit("                throw    new   (   Function()       );"); // true, StartMessage = -1, MessageEnd = -1
            TestsFor_ProcessLine_Unit("                throw    new   (   \"Alfa=\" + Function()       );"); // true, StartMessage = -1, MessageEnd = -1
            TestsFor_ProcessLine_Unit("                throw    new   (  Function() +   \"Alfa=\"         );"); //true, StartMessage = -1, MessageEnd = -1



            TestsFor_ProcessLine_Unit("                throw new(\"[ERR-P7S5O] cc\");");
            TestsFor_ProcessLine_Unit("                throw new($\"[ERR-L2N3Q] dd\");");
            TestsFor_ProcessLine_Unit("                throw new Exception(\"[ERR-Q8P4N] cc\");");
            TestsFor_ProcessLine_Unit("                throw new Exception($\"[ERR-F1V3E] dd\");");

            Console.WriteLine("END...");
        }

        private static void TestsFor_ProcessLine_Unit(string input)
        {
            Console.WriteLine("===============================================");

            StringBuilder stringBuilder = new();
            string testIn = string.Empty;

            stringBuilder.Append(input);
            int startStatement = 0;
            int endStatement = stringBuilder.Length;

            Console.WriteLine($"input='{input}', startStatement={startStatement}, endStatement={endStatement}");

            //Program.StatementPosition statementPosition = new(stringBuilder, startStatement, endStatement);
            //Program.ExceptionMessagePosition res = Program.SearchThrowNewMessagePosition(statementPosition);
            //string? message = Program.GetExceptionMessage(stringBuilder, res);

           // Console.WriteLine($"Message='{message}'");
           // Console.WriteLine($"Found={res.Found}, AfterOpenParen={res.AfterOpenParen}, BeforeCloseParen={res.BeforeCloseParen}, StartMessage={res.StartMessage}, MessageEnd={res.MessageEnd}");
        }
    }
}
