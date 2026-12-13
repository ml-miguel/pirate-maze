using System;
using System.Collections.Generic;
using PirateMaze.Core;

namespace PirateMaze.Tests
{
    internal static class Checks
    {
        private static int _failed;

        public static int RunAll()
        {
            _failed = 0;

            Check("генератор: все комнаты достижимы", AllRoomsReachable);
            Check("генератор: корабль стоит на краю карты", ShipOnBorder);
            Check("генератор: число циклов соответствует настройке", CycleRankMatches);
            Check("генератор: одинаковый seed даёт одинаковый лабиринт", Deterministic);
            Check("генератор: ratio=0 даёт дерево без циклов", TreeHasNoCycles);
            Check("генератор: закрытые клетки не имеют проходов", ClosedCellsHaveNoLinks);
            Check("генератор: форма не прямоугольная", ShapeIsOrganic);

            Check("движение: нельзя пройти сквозь стену", CannotWalkThroughWalls);

            Check("монстры: блуждают только по проходам", MonstersWanderAlongLinks);
            Check("монстры: забредший в комнату монстр даёт бой", MonsterInRoomTriggersCombat);
            Check("монстры: не делят комнату и не проходят друг через друга", MonstersKeepTheirSpace);

            Check("содержимое: сундуки только в тупиках", ChestsOnlyInDeadEnds);
            Check("содержимое: монетки подбираются при входе", CoinsCollectedOnEntry);
            Check("содержимое: вскрытие сундука стоит хода", ChestCostsTurn);

            Check("возврат: пират доходит до корабля и банкует добычу", ReturnBanksLoot);
            Check("возврат: если путь перекрыт — шлюпка без добычи", RescueLosesLoot);

            Check("давление: корабль уплывает на дедлайне", ShipLeavesOnDeadline);
            Check("давление: успел на корабль — добыча сохранена", BoardedKeepsLoot);
            Check("прилив: корабль не тонет никогда", ShipNeverFloods);
            Check("прилив: на первом уровне тонут самые дальние комнаты", DeepFloodsFirst);

            Check("бой: пират 1 уровня бьёт монстра 1 уровня", PlayerBeatsSameLevel);
            Check("баланс: бой стоит около 15% запаса HP", FightCostsAboutFifteenPercent);
            Check("баланс: два боя подряд почти всегда переживаются", TwoFightsSafe);
            Check("баланс: шесть боёв обычно переживаются", SixFightsSurvivable);
            Check("баланс: семь боёв обычно заканчиваются смертью", SevenFightsFatal);

            Check("карта: вперёд видно две клетки", MapSeesTwoAhead);
            Check("карта: стена останавливает взгляд", MapStopsAtWall);
            Check("карта: в стороны и назад по одной клетке", MapSeesSidesAndBack);
            Check("карта: увиденное не забывается", MapKeepsMemory);
            Check("клад: вскрытие дальнего сундука приносит победу", TreasureChestWins);

            return _failed;
        }

        private static void Check(string name, Func<string> body)
        {
            try
            {
                string note = body();
                string suffix = string.IsNullOrEmpty(note) ? string.Empty : "   [" + note + "]";
                Console.WriteLine("  OK   " + name + suffix);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("  FAIL " + name + " -> " + ex.Message);
            }
        }

        // ---------- генератор ----------

        private static string AllRoomsReachable()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var config = new MazeGenConfig(5 + seed % 4, 4 + seed % 3, seed, 0.2f);
                Maze maze = MazeGenerator.Generate(config);

                if (!maze.IsConnected()) throw new Exception("seed " + seed + ": граф несвязен");

                for (int i = 0; i < maze.DistanceFromShip.Length; i++)
                {
                    if (!maze.IsOpen(i)) continue;
                    if (maze.DistanceFromShip[i] < 0)
                        throw new Exception("seed " + seed + ": открытая комната " + i + " недостижима");
                }
            }
            return "200 лабиринтов";
        }

        private static string ClosedCellsHaveNoLinks()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                Maze maze = MazeGenerator.Generate(new MazeGenConfig(7, 6, seed, 0.2f));

                for (int i = 0; i < maze.RoomCount; i++)
                {
                    if (maze.IsOpen(i)) continue;
                    if (maze.Degree(i) != 0)
                        throw new Exception("seed " + seed + ": закрытая клетка " + i + " имеет проход");
                }
            }
            return "100 лабиринтов";
        }

        private static string ShapeIsOrganic()
        {
            int ragged = 0;

            for (int seed = 1; seed <= 100; seed++)
            {
                Maze maze = MazeGenerator.Generate(new MazeGenConfig(8, 6, seed, 0.2f));

                double expected = maze.RoomCount * 0.75;
                double actual = 0;

                for (int i = 0; i < maze.RoomCount; i++)
                {
                    if (maze.IsLand(i)) actual++;
                }

                if (Math.Abs(actual - expected) > expected * 0.15)
                    throw new Exception("seed " + seed + ": суши " + actual + " из " + maze.RoomCount + ", ждали около " + expected);

                for (int x = 0; x < maze.Width; x++)
                {
                    if (maze.IsLand(maze.IndexOf(x, 0))) continue;
                    ragged++;
                    break;
                }
            }

            if (ragged < 90) throw new Exception("прямоугольников слишком много: " + ragged + " из 100");
            return "рваных берегов: " + ragged + " из 100";
        }

        private static string ShipOnBorder()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                Maze maze = MazeGenerator.Generate(new MazeGenConfig(6, 5, seed, 0.2f));
                GridPos p = maze.Rooms[maze.ShipRoom];
                bool onBorder = p.X == 0 || p.Y == 0 || p.X == maze.Width - 1 || p.Y == maze.Height - 1;
                if (!onBorder) throw new Exception("seed " + seed + ": корабль в центре карты");
            }
            return "100 лабиринтов";
        }

        private static string CycleRankMatches()
        {
            int total = 0;

            for (int seed = 1; seed <= 50; seed++)
            {
                Maze maze = MazeGenerator.Generate(new MazeGenConfig(6, 5, seed, 0.2f));
                int expected = (int)Math.Round((maze.OpenCount - 1) * 0.2);

                // Скалы съедают часть соседних пар, поэтому циклов может быть
                // меньше запланированного, но больше — никогда.
                if (maze.CycleRank > expected)
                    throw new Exception("seed " + seed + ": циклов " + maze.CycleRank + ", больше ожидаемых " + expected);

                total += maze.CycleRank;
            }

            if (total == 0) throw new Exception("ни одного цикла не добавилось");
            return "суммарно " + total + " циклов на 50 лабиринтов";
        }

        private static string Deterministic()
        {
            Maze a = MazeGenerator.Generate(new MazeGenConfig(7, 5, 42, 0.25f));
            Maze b = MazeGenerator.Generate(new MazeGenConfig(7, 5, 42, 0.25f));

            if (a.ShipRoom != b.ShipRoom) throw new Exception("разные комнаты корабля");
            if (a.Edges.Count != b.Edges.Count) throw new Exception("разное число рёбер");

            for (int i = 0; i < a.Edges.Count; i++)
            {
                if (a.Edges[i].A != b.Edges[i].A || a.Edges[i].B != b.Edges[i].B)
                    throw new Exception("ребро " + i + " отличается");
            }
            return "seed 42";
        }

        private static string TreeHasNoCycles()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(6, 5, 7, 0f));
            if (maze.CycleRank != 0) throw new Exception("циклов " + maze.CycleRank + " вместо 0");
            return "E = V - 1";
        }

        // ---------- движение ----------

        private static string CannotWalkThroughWalls()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(5, 4, 3, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(999), 100);

            int far = -1;
            for (int i = 0; i < maze.RoomCount; i++)
            {
                if (!maze.AreLinked(run.PlayerRoom, i))
                {
                    far = i;
                    break;
                }
            }
            if (far < 0) throw new Exception("не нашли комнату без прохода");

            if (run.TryMove(far)) throw new Exception("пират прошёл сквозь стену");
            return "стена держит";
        }

        // ---------- давление ----------

        private static string ShipLeavesOnDeadline()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(6, 5, 11, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(maze.MaxDistance + 3), 200);

            WalkDeeper(run, maze);
            if (run.Over) throw new Exception("вылазка кончилась слишком рано");

            int a = run.PlayerRoom;
            int b = NonShipNeighbour(maze, a);

            int guard = 0;
            while (!run.Over && guard++ < 500)
            {
                run.TryMove(b);
                if (run.Over) break;
                run.TryMove(a);
            }

            if (!run.Over) throw new Exception("корабль не уплыл");
            if (run.AtShip) throw new Exception("пират оказался на корабле");
            if (run.OverReason != "ship-left") throw new Exception("причина: " + run.OverReason);

            return "ход " + run.Turn + ", причина " + run.OverReason;
        }

        private static string BoardedKeepsLoot()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(5, 4, 21, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(2), 100);

            run.AddLoot(50);
            int neighbour = maze.Links(run.PlayerRoom)[0];
            if (!run.TryMove(neighbour)) throw new Exception("первый ход не принят");
            run.AddLoot(30);

            if (!run.TryMove(maze.ShipRoom)) throw new Exception("обратный ход не принят");

            if (!run.Over) throw new Exception("на дедлайне вылазка не закончилась");
            if (!run.AtShip) throw new Exception("пират не на корабле");
            if (run.BankedLoot != 80) throw new Exception("на корабле " + run.BankedLoot + " вместо 80");
            if (run.Loot != 0) throw new Exception("остался незабанкованный лут");

            return "80 монет на корабле";
        }

        private static string ShipNeverFloods()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(5, 4, 5, 0.2f));
            var pressure = new TidePressure(1, maze.MaxDistance + 2);
            var run = new RunSession(maze, pressure, 500);

            int guard = 0;
            while (!run.Over && guard++ < 200)
            {
                if (pressure.IsFlooded(run, maze.ShipRoom)) throw new Exception("корабль затопило");

                int next = TryFirstEnterable(run, maze, pressure);
                if (next < 0)
                {
                    // заперт водой: пережидаем — прилив всё равно догонит
                    run.Wait();
                    continue;
                }
                run.TryMove(next);
            }

            if (!run.Over) throw new Exception("прилив не закончил вылазку за " + guard + " ходов");
            if (pressure.IsFlooded(run, maze.ShipRoom)) throw new Exception("корабль затопило в конце");

            return "вылазка кончилась на ходу " + run.Turn + ", причина " + run.OverReason;
        }

        private static string DeepFloodsFirst()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(6, 5, 9, 0.2f));
            var pressure = new TidePressure(1, maze.MaxDistance + 3);
            var run = new RunSession(maze, pressure, 500);

            int next = FirstEnterable(run, maze, pressure);
            if (!run.TryMove(next)) throw new Exception("первый ход не принят");

            int flooded = 0;
            for (int room = 0; room < maze.RoomCount; room++)
            {
                if (!maze.IsOpen(room)) continue;
                if (!pressure.IsFlooded(run, room)) continue;
                flooded++;
                if (maze.DistanceFromShip[room] != maze.MaxDistance)
                    throw new Exception("затопило комнату на расстоянии " + maze.DistanceFromShip[room] + " из " + maze.MaxDistance);
            }

            if (flooded == 0) throw new Exception("на первом уровне ничего не затопило");
            return "затоплено " + flooded + " комнат(ы) на глубине " + maze.MaxDistance;
        }

        // ---------- бой и баланс ----------

        private static string PlayerBeatsSameLevel()
        {
            var rng = new Rng(1);
            for (int i = 0; i < 100; i++)
            {
                CombatResult result = CombatResolver.Resolve(Balance.Player(1), Balance.Enemy(1), rng);
                if (!result.PlayerWon) throw new Exception("пират 1 уровня проиграл монстру 1 уровня");
                if (result.PlayerDamageTaken <= 0) throw new Exception("бой прошёл без урона");
            }
            return "100 из 100 побед";
        }

        private static string FightCostsAboutFifteenPercent()
        {
            var rng = new Rng(99);
            long damage = 0;
            int runs = 20000;

            for (int i = 0; i < runs; i++)
            {
                CombatResult result = CombatResolver.Resolve(Balance.Player(1), Balance.Enemy(1), rng);
                damage += result.PlayerDamageTaken;
            }

            double average = damage / (double)runs;
            double share = average / Balance.Player(1).MaxHp * 100.0;

            if (share < 13.0 || share > 17.0)
                throw new Exception("средний урон " + share.ToString("0.0") + "% HP");

            return share.ToString("0.0") + "% HP за бой";
        }

        private static string TwoFightsSafe()
        {
            double deathRate = SimulateDeathRate(2, 777, 5000);
            if (deathRate > 0.01) throw new Exception("смертей " + Percent(deathRate));
            return Percent(deathRate) + " смертей";
        }

        private static string SixFightsSurvivable()
        {
            double deathRate = SimulateDeathRate(6, 777, 5000);
            if (deathRate > 0.10) throw new Exception("смертей " + Percent(deathRate));
            return Percent(deathRate) + " смертей";
        }

        private static string SevenFightsFatal()
        {
            double deathRate = SimulateDeathRate(7, 777, 5000);
            if (deathRate < 0.60) throw new Exception("смертей всего " + Percent(deathRate));
            return Percent(deathRate) + " смертей";
        }

        private static double SimulateDeathRate(int fights, int seed, int runs)
        {
            var rng = new Rng(seed);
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
                        break;
                    }
                    hp = result.PlayerHpLeft;
                }

                if (dead) deaths++;
            }

            return deaths / (double)runs;
        }

        private static string Percent(double rate)
        {
            return (rate * 100.0).ToString("0.0") + "%";
        }

        // ---------- монстры и возврат ----------

        private static string MonstersWanderAlongLinks()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(6, 5, 3, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(99999), 100, 1, new Rng(7));
            run.WanderChance = 1.0;

            var monster = new Monster(maze.IndexOf(0, 0), 1);
            run.AddMonster(monster);

            int previous = monster.Room;
            int moves = 0;

            for (int i = 0; i < 100 && monster.Alive; i++)
            {
                run.TickMonsters();
                if (!monster.Alive) break;

                if (monster.Room == previous) continue;

                if (!maze.AreLinked(previous, monster.Room))
                    throw new Exception("монстр телепортировался из " + previous + " в " + monster.Room);

                previous = monster.Room;
                moves++;
            }

            if (moves == 0) throw new Exception("монстр ни разу не сдвинулся");
            return "шагов: " + moves;
        }

        private static string MonsterInRoomTriggersCombat()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(5, 4, 4, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(99999), 100, 1, new Rng(1));
            run.WanderChance = 0;

            int neighbour = maze.Links(run.PlayerRoom)[0];
            var monster = new Monster(neighbour, 1);
            run.AddMonster(monster);

            if (!run.TryMove(neighbour)) throw new Exception("ход не принят");
            if (monster.Alive) throw new Exception("монстр жив после боя");
            if (run.MonstersDefeated != 1) throw new Exception("побеждённых: " + run.MonstersDefeated);
            if (run.Loot != Balance.MonsterLoot(1)) throw new Exception("добыча " + run.Loot + " вместо " + Balance.MonsterLoot(1));

            return "трофей " + run.Loot + " монет";
        }

        private static string ReturnBanksLoot()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(6, 5, 11, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(99999), 200, 1, new Rng(2));
            run.WanderChance = 0;

            WalkDeeper(run, maze);
            run.AddLoot(40);

            if (!run.ReturnToShip()) throw new Exception("возврат не сработал");
            if (!run.AtShip) throw new Exception("пират не на корабле");
            if (run.Over) throw new Exception("возврат не должен заканчивать вылазку");
            if (run.BankedLoot != 40) throw new Exception("на корабле " + run.BankedLoot + " вместо 40");

            return "ходов: " + run.Turn;
        }

        private static string RescueLosesLoot()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(6, 5, 13, 0.2f));
            var pressure = new ToggleBlockPressure();
            var run = new RunSession(maze, pressure, 200, 1, new Rng(3));
            run.WanderChance = 0;

            int neighbour = maze.Links(run.PlayerRoom)[0];
            if (!run.TryMove(neighbour)) throw new Exception("первый ход не принят");
            run.AddLoot(70);

            pressure.BlockAll = true;
            if (run.HasRouteToShip()) throw new Exception("путь есть, хотя всё перекрыто");
            if (!run.ReturnToShip()) throw new Exception("возврат не сработал");

            if (!run.AtShip) throw new Exception("пират не на корабле");
            if (!run.Over) throw new Exception("вылазка не закончилась");
            if (run.OverReason != "rescued") throw new Exception("причина: " + run.OverReason);
            if (run.Loot != 0) throw new Exception("добыча не потеряна");
            if (run.BankedLoot != 0) throw new Exception("добыча почему-то банкована");

            return "шлюпка забрала пирата";
        }

        // ---------- содержимое комнат ----------

        private static string MonstersKeepTheirSpace()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(8, 6, 17, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(99999), 100000, 1, new Rng(11));
            run.WanderChance = 1.0;

            var rooms = new List<int>();
            for (int i = 0; i < maze.RoomCount; i++)
            {
                if (i != maze.ShipRoom && maze.DistanceFromShip[i] >= 2) rooms.Add(i);
            }
            if (rooms.Count < 10) throw new Exception("мало места для десяти монстров");

            for (int i = 0; i < 10; i++) run.AddMonster(new Monster(rooms[i], 1));

            for (int tick = 0; tick < 40; tick++)
            {
                int count = run.Monsters.Count;
                var before = new int[count];
                for (int i = 0; i < count; i++) before[i] = run.Monsters[i].Alive ? run.Monsters[i].Room : -1;

                run.TickMonsters();

                var seen = new HashSet<int>();
                for (int i = 0; i < count; i++)
                {
                    Monster monster = run.Monsters[i];
                    if (!monster.Alive) continue;
                    if (!seen.Add(monster.Room))
                        throw new Exception("двое в комнате " + monster.Room + " на тике " + tick);
                }

                for (int i = 0; i < count; i++)
                {
                    for (int j = i + 1; j < count; j++)
                    {
                        if (before[i] < 0 || before[j] < 0) continue;
                        if (!run.Monsters[i].Alive || !run.Monsters[j].Alive) continue;

                        bool swapped = before[i] != before[j]
                                       && before[i] == run.Monsters[j].Room
                                       && before[j] == run.Monsters[i].Room;

                        if (swapped) throw new Exception("монстры поменялись местами на тике " + tick);
                    }
                }
            }

            return "40 тиков, 10 монстров";
        }

        private static string ChestsOnlyInDeadEnds()
        {
            int chests = 0;

            for (int seed = 1; seed <= 50; seed++)
            {
                Maze maze = MazeGenerator.Generate(new MazeGenConfig(7, 5, seed, 0.2f));
                Dungeon dungeon = DungeonBuilder.Build(maze, new DungeonConfig { Seed = seed });

                for (int i = 0; i < dungeon.Pickups.Count; i++)
                {
                    Pickup pickup = dungeon.Pickups[i];
                    if (!pickup.IsChest) continue;

                    chests++;
                    if (maze.Degree(pickup.Room) != 1)
                        throw new Exception("сундук в комнате со степенью " + maze.Degree(pickup.Room));
                }
            }

            if (chests == 0) throw new Exception("сундуков не нашлось вообще");
            return "сундуков: " + chests;
        }

        private static string CoinsCollectedOnEntry()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(5, 4, 4, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(99999), 100, 1, new Rng(1));
            run.WanderChance = 0;

            int neighbour = maze.Links(run.PlayerRoom)[0];
            run.AddPickup(new Pickup(neighbour, 4, false));

            if (!run.TryMove(neighbour)) throw new Exception("ход не принят");
            if (run.Loot != 4) throw new Exception("добыча " + run.Loot + " вместо 4");

            return "4 монеты";
        }

        private static string ChestCostsTurn()
        {
            Maze maze = MazeGenerator.Generate(new MazeGenConfig(5, 4, 4, 0.2f));
            var run = new RunSession(maze, new ShipDeadlinePressure(99999), 100, 1, new Rng(1));
            run.WanderChance = 0;

            int neighbour = maze.Links(run.PlayerRoom)[0];
            run.AddPickup(new Pickup(neighbour, 30, true));

            if (!run.TryMove(neighbour)) throw new Exception("ход не принят");
            if (run.Loot != 0) throw new Exception("сундук выдался сам, без вскрытия");
            if (!run.HasChest(neighbour)) throw new Exception("сундук потерялся");

            if (!run.OpenChestHere()) throw new Exception("сундук не открылся");
            if (run.Turn != 2) throw new Exception("вскрытие не потратило ход: " + run.Turn);
            if (run.Loot != 30) throw new Exception("добыча " + run.Loot + " вместо 30");
            if (run.HasChest(neighbour)) throw new Exception("сундук остался невскрытым");

            return "1 ход за 30 монет";
        }

        // ---------- вспомогательное ----------

        private static int TryFirstEnterable(RunSession run, Maze maze, IPressure pressure)
        {
            foreach (int n in maze.Links(run.PlayerRoom))
            {
                if (pressure.CanEnter(run, n)) return n;
            }
            return -1;
        }

        private static void WalkDeeper(RunSession run, Maze maze)
        {
            int guard = 0;
            while (!run.Over)
            {
                if (guard++ > 1000) throw new Exception("не смогли уйти вглубь");

                int current = run.PlayerRoom;
                int next = -1;
                foreach (int n in maze.Links(current))
                {
                    if (maze.DistanceFromShip[n] == maze.DistanceFromShip[current] + 1)
                    {
                        next = n;
                        break;
                    }
                }

                if (next < 0) return;
                if (!run.TryMove(next)) return;
            }
        }

        // ---------- карта ----------

        /// <summary>Прямой коридор шириной в одну клетку.</summary>
        private static Maze Corridor(int length, int brokenLink = -1)
        {
            var maze = new Maze(length, 1);

            for (int i = 0; i < length; i++) maze.Open[i] = true;

            for (int i = 0; i + 1 < length; i++)
            {
                if (i == brokenLink) continue;
                maze.Link(i, i + 1);
            }

            return maze;
        }

        /// <summary>Крест: центр, четыре соседа, все связаны с центром.</summary>
        private static Maze Cross(out int center)
        {
            var maze = new Maze(3, 3);
            center = maze.IndexOf(1, 1);

            maze.Open[center] = true;

            for (int side = 0; side < 4; side++)
            {
                GridPos cell = maze.Rooms[center].Plus(GridPos.Directions[side]);
                int room = maze.IndexOf(cell.X, cell.Y);

                maze.Open[room] = true;
                maze.Link(center, room);
            }

            return maze;
        }

        private static string TreasureChestWins()
        {
            Maze maze = Corridor(4);
            maze.ShipRoom = 0;

            var dungeon = new Dungeon();
            dungeon.Pickups.Add(new Pickup(1, 10, true));
            dungeon.Pickups.Add(new Pickup(3, 50, true));

            var run = new RunSession(maze, new ToggleBlockPressure(), 100, 1, new Rng(7));
            run.ApplyDungeon(dungeon);

            if (run.TreasureRoom != 3)
                throw new Exception("клад назначен не в дальнем сундуке: " + run.TreasureRoom);

            for (int room = 1; room <= 3; room++)
            {
                if (!run.TryMove(room)) throw new Exception("шаг в комнату " + room + " не прошёл");
            }

            if (!run.OpenChestHere()) throw new Exception("сундук не открылся");

            if (!run.Over) throw new Exception("вылазка не завершилась");
            if (!run.Success) throw new Exception("победа не засчитана");

            return run.OverReason;
        }

        private static string MapSeesTwoAhead()        {
            Maze maze = Corridor(6);
            var map = new ExpeditionMap(maze.RoomCount);

            map.Observe(maze, 0, 1);

            if (!map.IsVisited(0) || !map.IsVisited(1) || !map.IsVisited(2))
                throw new Exception("не видно текущую клетку и две впереди");

            if (map.IsVisited(3))
                throw new Exception("видно дальше двух клеток вперёд");

            return "видно 3 клетки из 6";
        }

        private static string MapStopsAtWall()
        {
            Maze maze = Corridor(6, 1);
            var map = new ExpeditionMap(maze.RoomCount);

            map.Observe(maze, 0, 1);

            if (!map.IsVisited(1)) throw new Exception("ближняя клетка не видна");

            if (map.IsVisited(2))
                throw new Exception("взгляд прошёл сквозь стену");

            return "стена держит";
        }

        private static string MapSeesSidesAndBack()
        {
            Maze maze = Cross(out int center);
            var map = new ExpeditionMap(maze.RoomCount);

            map.Observe(maze, center, 1);

            int checkedRooms = 0;

            for (int side = 0; side < 4; side++)
            {
                if (side == 1) continue;

                GridPos cell = maze.Rooms[center].Plus(GridPos.Directions[side]);
                int room = maze.IndexOf(cell.X, cell.Y);

                if (!map.IsVisited(room))
                    throw new Exception("не видно соседа с направления " + side);

                checkedRooms++;
            }

            return "видны стороны и тыл: " + checkedRooms;
        }

        private static string MapKeepsMemory()
        {
            Maze maze = Corridor(6);
            var map = new ExpeditionMap(maze.RoomCount);

            map.Observe(maze, 0, 1);
            map.Observe(maze, 4, 3);

            if (!map.IsVisited(0))
                throw new Exception("забыл стартовую клетку");

            if (!map.IsVisited(5))
                throw new Exception("не запомнил новую клетку");

            return "посещено " + map.VisitedCount;
        }

        private static int NonShipNeighbour(Maze maze, int room)
        {
            foreach (int n in maze.Links(room))
            {
                if (n != maze.ShipRoom) return n;
            }
            throw new Exception("у комнаты " + room + " нет соседа кроме корабля");
        }

        private static int FirstEnterable(RunSession run, Maze maze, IPressure pressure)
        {
            foreach (int n in maze.Links(run.PlayerRoom))
            {
                if (pressure.CanEnter(run, n)) return n;
            }
            throw new Exception("все выходы перекрыты");
        }

        /// <summary>Тестовое давление: умеет разом перекрыть весь лабиринт.</summary>
        private sealed class ToggleBlockPressure : IPressure
        {
            public bool BlockAll;

            public string Id
            {
                get { return "test-toggle"; }
            }

            public void OnTurnEnd(RunSession session)
            {
            }

            public bool CanEnter(RunSession session, int room)
            {
                return !BlockAll;
            }
        }
    }
}
