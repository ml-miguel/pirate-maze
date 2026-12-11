namespace PirateMaze.Core
{
    /// <summary>Параметры наполнения лабиринта.</summary>
    public sealed class DungeonConfig
    {
        public int Seed = 1;

        /// <summary>Шанс, что тупик окажется с сундуком.</summary>
        public double ChestChancePerLeaf = 0.6d;

        public int ChestLootMin = 25;
        public int ChestLootMax = 45;

        /// <summary>Сколько комнат засыпать монетками. -1 = посчитать от размера.</summary>
        public int CoinRoomCount = -1;

        public int CoinMin = 2;
        public int CoinMax = 5;

        public int MonsterCount = 6;
        public int MonsterLevelMax = 4;
    }
}
