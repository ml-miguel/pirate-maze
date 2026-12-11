namespace PirateMaze.Core
{
    /// <summary>Состояние одной вылазки: где пират, сколько прошло ходов, сколько добычи.</summary>
    public sealed class RunSession
    {
        public readonly Maze Maze;
        public readonly IPressure Pressure;

        public int PlayerRoom { get; private set; }
        public int Turn { get; private set; }
        public int MaxHp { get; private set; }
        public int Hp { get; private set; }

        /// <summary>Добыча, которую ещё не донесли до корабля. Потеряется при провале.</summary>
        public int Loot { get; private set; }

        /// <summary>Добыча, уже занесённая на корабль. Её не отнять.</summary>
        public int BankedLoot { get; private set; }

        public bool Over { get; private set; }
        public string OverReason { get; private set; }

        public RunSession(Maze maze, IPressure pressure, int maxHp)
        {
            Maze = maze;
            Pressure = pressure;
            PlayerRoom = maze.ShipRoom;
            MaxHp = maxHp;
            Hp = maxHp;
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

        /// <summary>Переход в соседнюю комнату. Тратит ход и запускает давление.</summary>
        public bool TryMove(int targetRoom)
        {
            if (Over) return false;
            if (targetRoom < 0 || targetRoom >= Maze.RoomCount) return false;
            if (!Maze.AreLinked(PlayerRoom, targetRoom)) return false;
            if (Pressure != null && !Pressure.CanEnter(this, targetRoom)) return false;

            PlayerRoom = targetRoom;
            Turn++;

            if (Pressure != null) Pressure.OnTurnEnd(this);
            return true;
        }

        public void AddLoot(int amount)
        {
            if (amount > 0) Loot += amount;
        }

        /// <summary>
        /// Переждать ход. Обычно плохая идея: давление никуда не денется.
        /// Нужно, чтобы игрок не завис, когда все выходы перекрыты.
        /// </summary>
        public bool Wait()
        {
            if (Over) return false;
            Turn++;
            if (Pressure != null) Pressure.OnTurnEnd(this);
            return true;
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
    }
}
