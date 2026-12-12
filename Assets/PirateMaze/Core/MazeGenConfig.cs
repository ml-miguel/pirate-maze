namespace PirateMaze.Core
{
    /// <summary>Параметры генерации лабиринта.</summary>
    public sealed class MazeGenConfig
    {
        public int Width = 5;
        public int Height = 4;
        public int Seed = 1;

        /// <summary>
        /// Доля закрытых клеток: вода, скалы, заросли. 0 — ровный прямоугольник,
        /// 0.12 — рваный остров с заливами, но суши много.
        /// </summary>
        public float BlockedRatio = 0.12f;

        /// <summary>Доля суши, занятая скалами и зарослями. Непроходимо, но это не море.</summary>
        public float RockRatio = 0.15f;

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
