using System;

namespace PirateMaze.Tests
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length > 0 && (args[0] == "sim" || args[0] == "--sim"))
            {
                Sim.Run();
                return 0;
            }

            Console.WriteLine("Проверки ядра PirateMaze");
            Console.WriteLine(new string('-', 52));

            int failed = Checks.RunAll();

            Console.WriteLine(new string('-', 52));
            if (failed == 0)
            {
                Console.WriteLine("Все проверки прошли.");
                return 0;
            }

            Console.WriteLine("Провалено проверок: " + failed);
            return 1;
        }
    }
}
