namespace PirateMaze.Core
{
    /// <summary>Параметры генерации лабиринта.</summary>
    public sealed class MazeGenConfig
    {
        public int Width = 5;
        public int Height = 4;
        public int Seed = 1;

        /// <summary>
        /// Доля лишних рёбер от (V-1). 0 — чистый лабиринт-дерево,
        /// 0.2 — умеренная закольцованность, 0.5 — почти открытая карта.
        /// </summary>
        public float ExtraEdgeRatio = 0.2f;

        public MazeGenConfig()
        {
        }

        public MazeGenConfig(int width, int height, int seed, float extraEdgeRatio)
        {
            Width = width;
            Height = height;
            Seed = seed;
            ExtraEdgeRatio = extraEdgeRatio;
        }
    }
}
