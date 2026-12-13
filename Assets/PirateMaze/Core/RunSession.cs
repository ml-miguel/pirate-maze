using System.Collections.Generic;

namespace PirateMaze.Core
{
    /// <summary>
    /// Состояние одной вылазки: где пират, сколько прошло ходов, кто бродит рядом,
    /// что лежит в комнатах и сколько добычи ещё не донесено до корабля.
    /// </summary>
    public sealed class RunSession
    {
        public readonly Maze Maze;
        public readonly IPressure Pressure;
        public readonly List<Monster> Monsters = new List<Monster>();
        public readonly List<Pickup> Pickups = new List<Pickup>();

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
        public int ChestsOpened { get; private set; }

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
            get { return Over && TreasureFound; }
        }

        /// <summary>Комната с кладом — самый дальний сундук. Найдёшь его, и день удался.</summary>
        public int TreasureRoom { get; private set; }

        public bool TreasureFound { get; private set; }

        /// <summary>
        /// Есть ли ещё путь до корабля. Если нет — вид меняет кнопку «вернуться»
        /// на «сбежать»: ждать, пока вода догонит, игрока не заставляем.
        /// </summary>
        public bool HasRouteToShip()
        {
            int[] distance = PassableDistances(Maze.ShipRoom);
            return distance[PlayerRoom] >= 0;
        }

        public void ApplyDungeon(Dungeon dungeon)
        {
            if (dungeon == null) return;

            Monsters.AddRange(dungeon.Monsters);
            Pickups.AddRange(dungeon.Pickups);

            TreasureRoom = FarthestChest();
        }

        /// <summary>Клад — самый дальний сундук: до него и надо дожить за день.</summary>
        private int FarthestChest()
        {
            int best = -1;
            int bestDistance = -1;

            // У собранного генератором лабиринта дистанции уже посчитаны,
            // у собранного вручную их может не быть.
            int[] distances = Maze.DistanceFromShip;
            if (distances == null || distances.Length != Maze.RoomCount)
            {
                distances = Maze.Distances(Maze.ShipRoom);
            }

            for (int i = 0; i < Pickups.Count; i++)
            {
                Pickup pickup = Pickups[i];
                if (!pickup.IsChest) continue;

                int distance = pickup.Room < distances.Length ? distances[pickup.Room] : -1;
                if (distance <= bestDistance) continue;

                bestDistance = distance;
                best = pickup.Room;
            }

            return best;
        }

        public void AddMonster(Monster monster)
        {
            if (monster == null) return;
            Monsters.Add(monster);
        }

        public void AddPickup(Pickup pickup)
        {
            if (pickup == null) return;
            Pickups.Add(pickup);
        }

        /// <summary>Лежит ли в комнате невскрытый сундук.</summary>
        public bool HasChest(int room)
        {
            return FindChest(room) != null;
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

            CollectCoinsHere();

            if (Pressure != null) Pressure.OnTurnEnd(this);
            if (Over) return true;

            FightMonstersHere();
            if (Over) return true;

            TickMonsters();
            return true;
        }

        /// <summary>
        /// Вскрыть сундук в текущей комнате. Стоит хода: время — это и есть цена добычи.
        /// </summary>
        public bool OpenChestHere()
        {
            if (Over) return false;

            Pickup chest = FindChest(PlayerRoom);
            if (chest == null) return false;

            Turn++;
            if (Pressure != null) Pressure.OnTurnEnd(this);
            if (Over) return true;

            FightMonstersHere();
            if (Over) return true;

            chest.Taken = true;
            ChestsOpened++;
            AddLoot(chest.Amount);

            if (chest.Room == TreasureRoom)
            {
                TreasureFound = true;
                Over = true;
                OverReason = "клад найден";
                return true;
            }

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
        /// Если пути нет — шлюпка снимает пирата сразу, но добычу бросаем.
        /// </summary>
        public bool ReturnToShip()
        {
            if (Over) return false;

            while (!Over && !AtShip)
            {
                int next = NextStepTowards(Maze.ShipRoom);
                if (next < 0)
                {
                    EscapeByBoat();
                    return true;
                }

                if (!TryMove(next)) return false;
            }

            if (AtShip) BankLoot();
            return true;
        }

        /// <summary>Аварийное спасение: пират на корабле, добыча потеряна, вылазка кончена.</summary>
        public void EscapeByBoat()
        {
            if (Over) return;

            Loot = 0;
            PlayerRoom = Maze.ShipRoom;
            EndRun("rescued");
        }

        /// <summary>
        /// Монстры делают шаг. Двое не могут встать в одну комнату и не могут
        /// поменяться местами — то есть пройти друг через друга.
        /// </summary>
        public void TickMonsters()
        {
            var blocked = new HashSet<int>();
            for (int i = 0; i < Monsters.Count; i++)
            {
                if (Monsters[i].Alive) blocked.Add(Monsters[i].Room);
            }

            for (int i = 0; i < Monsters.Count; i++)
            {
                Monster monster = Monsters[i];
                if (!monster.Alive) continue;
                if (Rng.NextDouble() >= WanderChance) continue;

                IReadOnlyList<int> links = Maze.Links(monster.Room);
                if (links.Count == 0) continue;

                int first = Rng.Next(links.Count);

                for (int step = 0; step < links.Count; step++)
                {
                    int target = links[(first + step) % links.Count];
                    if (blocked.Contains(target)) continue;

                    monster.Room = target;
                    blocked.Add(target);
                    break;
                }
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

        private void CollectCoinsHere()
        {
            for (int i = 0; i < Pickups.Count; i++)
            {
                Pickup pickup = Pickups[i];
                if (pickup.Taken || pickup.IsChest || pickup.Room != PlayerRoom) continue;

                pickup.Taken = true;
                AddLoot(pickup.Amount);
            }
        }

        private Pickup FindChest(int room)
        {
            for (int i = 0; i < Pickups.Count; i++)
            {
                Pickup pickup = Pickups[i];
                if (!pickup.Taken && pickup.IsChest && pickup.Room == room) return pickup;
            }
            return null;
        }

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

        /// <summary>Расстояния от цели по комнатам, которые давление пропускает.</summary>
        private int[] PassableDistances(int target)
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

            return distance;
        }

        /// <summary>Следующий шаг к цели по проходимым комнатам. -1, если пути нет.</summary>
        private int NextStepTowards(int target)
        {
            int[] distance = PassableDistances(target);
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
