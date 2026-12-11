using System.Collections.Generic;

namespace PirateMaze.Core
{
    /// <summary>
    /// Состояние одной вылазки: где пират, сколько прошло ходов, кто бродит рядом
    /// и сколько добычи ещё не донесено до корабля.
    /// </summary>
    public sealed class RunSession
    {
        public readonly Maze Maze;
        public readonly IPressure Pressure;
        public readonly List<Monster> Monsters = new List<Monster>();

        public int PlayerRoom { get; private set; }
        public int Turn { get; private set; }
        public int MaxHp { get; private set; }
        public int Hp { get; private set; }
        public int PlayerLevel { get; private set; }

        /// <summary>Добыча, которую ещё не донесли до корабля. Потеряется при провале.</summary>
        public int Loot { get; private set; }

        /// <summary>Добыча, уже занесённая на корабль. Её не отнять.</summary>
        public int BankedLoot { get; private set; }

        public int MonstersDefeated { get; private set; }

        public bool Over { get; private set; }
        public string OverReason { get; private set; }

        /// <summary>Вероятность, что монстр за ход шагнёт в соседнюю комнату.</summary>
        public double WanderChance { get; set; }

        public Rng Rng { get; private set; }

        /// <summary>Результат последнего боя — вид проигрывает его по шагам.</summary>
        public CombatResult LastCombat { get; private set; }

        public RunSession(Maze maze, IPressure pressure, int maxHp, int playerLevel = 1, Rng rng = null)
        {
            Maze = maze;
            Pressure = pressure;
            PlayerRoom = maze.ShipRoom;
            MaxHp = maxHp;
            Hp = maxHp;
            PlayerLevel = playerLevel < 1 ? 1 : playerLevel;
            Rng = rng ?? new Rng(1);
            WanderChance = 0.5;
            OverReason = string.Empty;
        }

        public bool AtShip
        {
            get { return PlayerRoom == Maze.ShipRoom; }
        }

        /// <summary>Вылазка закончилась, и пират успел на корабль.</summary>
        public bool Success
        {
            get { return Over && AtShip; }
        }

        public void AddMonster(Monster monster)
        {
            if (monster == null) return;
            Monsters.Add(monster);
        }

        /// <summary>Переход в соседнюю комнату. Тратит ход, будит давление и монстров.</summary>
        public bool TryMove(int targetRoom)
        {
            if (Over) return false;
            if (targetRoom < 0 || targetRoom >= Maze.RoomCount) return false;
            if (!Maze.AreLinked(PlayerRoom, targetRoom)) return false;
            if (Pressure != null && !Pressure.CanEnter(this, targetRoom)) return false;

            PlayerRoom = targetRoom;
            Turn++;

            if (Pressure != null) Pressure.OnTurnEnd(this);
            if (Over) return true;

            FightMonstersHere();
            if (Over) return true;

            TickMonsters();
            return true;
        }

        /// <summary>
        /// Переждать ход. Нужно, чтобы пропустить монстра мимо, — но время идёт,
        /// а давление и блуждание монстров никуда не деваются.
        /// </summary>
        public bool Wait()
        {
            if (Over) return false;

            Turn++;
            if (Pressure != null) Pressure.OnTurnEnd(this);
            if (Over) return true;

            FightMonstersHere();
            if (Over) return true;

            TickMonsters();
            return true;
        }

        /// <summary>
        /// Домой по кратчайшему пути: каждый шаг — честный ход, со всеми тиками.
        /// Если путь перекрыло — шлюпка снимает пирата, но добычу бросаем.
        /// </summary>
        public bool ReturnToShip()
        {
            if (Over) return false;

            while (!Over && !AtShip)
            {
                int next = NextStepTowards(Maze.ShipRoom);
                if (next < 0)
                {
                    Loot = 0;
                    PlayerRoom = Maze.ShipRoom;
                    EndRun("rescued");
                    return true;
                }

                if (!TryMove(next)) return false;
            }

            if (AtShip) BankLoot();
            return true;
        }

        /// <summary>Монстры делают шаг. Если кто-то забрёл к пирату — бой.</summary>
        public void TickMonsters()
        {
            for (int i = 0; i < Monsters.Count; i++)
            {
                Monster monster = Monsters[i];
                if (!monster.Alive) continue;
                if (Rng.NextDouble() >= WanderChance) continue;

                IReadOnlyList<int> links = Maze.Links(monster.Room);
                if (links.Count == 0) continue;

                monster.Room = links[Rng.Next(links.Count)];
            }

            FightMonstersHere();
        }

        public void AddLoot(int amount)
        {
            if (amount > 0) Loot += amount;
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0) return;
            Hp -= amount;
            if (Hp <= 0)
            {
                Hp = 0;
                EndRun("wounded");
            }
        }

        public void Heal(int amount)
        {
            if (amount <= 0) return;
            Hp += amount;
            if (Hp > MaxHp) Hp = MaxHp;
        }

        /// <summary>Занести добычу на корабль. Работает только на корабле.</summary>
        public bool BankLoot()
        {
            if (!AtShip) return false;
            BankedLoot += Loot;
            Loot = 0;
            return true;
        }

        /// <summary>Конец вылазки. На корабле добыча автоматически заносится.</summary>
        public void EndRun(string reason)
        {
            if (Over) return;
            Over = true;
            OverReason = reason;

            if (AtShip) BankLoot();
        }

        // ---------- внутреннее ----------

        private void FightMonstersHere()
        {
            for (int i = 0; i < Monsters.Count; i++)
            {
                Monster monster = Monsters[i];
                if (!monster.Alive || monster.Room != PlayerRoom) continue;

                CombatResult result = CombatResolver.Resolve(
                    Balance.PlayerAt(PlayerLevel, Hp),
                    Balance.Enemy(monster.Level),
                    Rng);

                LastCombat = result;

                if (!result.PlayerWon)
                {
                    Hp = 0;
                    EndRun("defeated");
                    return;
                }

                Hp = result.PlayerHpLeft;
                monster.Alive = false;
                MonstersDefeated++;
                AddLoot(Balance.MonsterLoot(monster.Level));
            }
        }

        /// <summary>Следующий шаг к цели по проходимым комнатам. -1, если пути нет.</summary>
        private int NextStepTowards(int target)
        {
            var distance = new int[Maze.RoomCount];
            for (int i = 0; i < distance.Length; i++) distance[i] = -1;

            var queue = new Queue<int>();
            distance[target] = 0;
            queue.Enqueue(target);

            while (queue.Count > 0)
            {
                int v = queue.Dequeue();
                IReadOnlyList<int> links = Maze.Links(v);
                for (int i = 0; i < links.Count; i++)
                {
                    int n = links[i];
                    if (distance[n] != -1) continue;
                    if (Pressure != null && !Pressure.CanEnter(this, n)) continue;

                    distance[n] = distance[v] + 1;
                    queue.Enqueue(n);
                }
            }

            if (distance[PlayerRoom] < 0) return -1;

            IReadOnlyList<int> here = Maze.Links(PlayerRoom);
            for (int i = 0; i < here.Count; i++)
            {
                if (distance[here[i]] == distance[PlayerRoom] - 1) return here[i];
            }
            return -1;
        }
    }
}
