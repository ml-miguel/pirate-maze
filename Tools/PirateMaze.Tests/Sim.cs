using System;
using PirateMaze.Core;

namespace PirateMaze.Tests
{
    /// <summary>Отчёт по балансу и пример лабиринта. Запуск: dotnet run -- sim</summary>
    internal static class Sim
    {
        public static void Run()
        {
            FighterStats player = Balance.Player(1);
            FighterStats enemy = Balance.Enemy(1);

            Console.WriteLine("== Баланс: серия боёв с монстрами своего уровня ==");
            Console.WriteLine("Пират 1 ур.: " + player.MaxHp + " HP, атака " + player.Attack + ", защита " + player.Defense);
            Console.WriteLine("Монстр 1 ур.: " + enemy.MaxHp + " HP, атака " + enemy.Attack + ", защита " + enemy.Defense);
            Console.WriteLine("Начало каждой серии — с полным запасом HP, без лечения.");
            Console.WriteLine();
            Console.WriteLine(" боёв | средний HP | смертей");
            Console.WriteLine("------+------------+---------");

            for (int fights = 1; fights <= 8; fights++)
            {
                double avgHp;
                double deathRate;
                Simulate(fights, 20000, out avgHp, out deathRate);
                Console.WriteLine(string.Format("{0,5} | {1,10:0.0} | {2,8:0.0}%", fights, avgHp, deathRate * 100));
            }

            Console.WriteLine();
            Console.WriteLine("== Лабиринт 7x5, лишних рёбер 20% ==");

            Maze maze = MazeGenerator.Generate(new MazeGenConfig(7, 5, 2024, 0.2f));
            Console.WriteLine("клеток: " + maze.RoomCount
                              + ", из них проходимых: " + maze.OpenCount
                              + ", рёбер: " + maze.Edges.Count
                              + ", независимых циклов: " + maze.CycleRank
                              + ", глубина от корабля: " + maze.MaxDistance);
            Console.WriteLine();
            Console.WriteLine("S — корабль, o — тупик (место для сокровища), # — стена");
            Console.WriteLine();
            Console.Write(MazeRenderer.ToAscii(maze));
        }

        private static void Simulate(int fights, int runs, out double avgHp, out double deathRate)
        {
            var rng = new Rng(12345);
            long hpSum = 0;
            int deaths = 0;

            for (int i = 0; i < runs; i++)
            {
                int hp = Balance.Player(1).MaxHp;
                bool dead = false;

                for (int f = 0; f < fights; f++)
                {
                    CombatResult result = CombatResolver.Resolve(Balance.PlayerAt(1, hp), Balance.Enemy(1), rng);
                    if (!result.PlayerWon)
                    {
                        dead = true;
                        hp = 0;
                        break;
                    }
                    hp = result.PlayerHpLeft;
                }

                if (dead) deaths++;
                hpSum += hp;
            }

            avgHp = hpSum / (double)runs;
            deathRate = deaths / (double)runs;
        }
    }
}
