namespace PirateMaze.Core
{
    /// <summary>Характеристики бойца. Мутировать не нужно: бой идёт по копиям.</summary>
    public struct FighterStats
    {
        public readonly string Name;
        public readonly int MaxHp;
        public readonly int Attack;
        public readonly int Defense;

        public FighterStats(string name, int maxHp, int attack, int defense)
        {
            Name = name;
            MaxHp = maxHp;
            Attack = attack;
            Defense = defense;
        }
    }

    /// <summary>
    /// Кривые роста. Всё, что относится к балансу, живёт здесь,
    /// чтобы крутить цифры, не трогая код боя и лабиринта.
    /// </summary>
    public static class Balance
    {
        public static FighterStats Player(int level)
        {
            int hp = 100 + 12 * (level - 1);
            int attack = 12 + 2 * (level - 1);
            int defense = 3 + (level - 1) / 2;
            return new FighterStats("Пират", hp, attack, defense);
        }

        /// <summary>Пират, который уже потрёпан: старт боя с текущим запасом HP.</summary>
        public static FighterStats PlayerAt(int level, int currentHp)
        {
            FighterStats baseStats = Player(level);
            return new FighterStats(baseStats.Name, currentHp, baseStats.Attack, baseStats.Defense);
        }

        public static FighterStats Enemy(int level)
        {
            int hp = 40 + 14 * (level - 1);
            int attack = 10 + 2 * (level - 1);
            int defense = 2 + (level - 1) / 2;
            return new FighterStats("Монстр", hp, attack, defense);
        }

        /// <summary>Сколько монет выпадает с побеждённого монстра.</summary>
        public static int MonsterLoot(int level)
        {
            return 8 + 4 * (level - 1);
        }
    }
}
