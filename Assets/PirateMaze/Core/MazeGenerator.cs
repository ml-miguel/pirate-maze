using System;
using System.Collections.Generic;

namespace PirateMaze.Core
{
    /// <summary>
    /// Генератор лабиринта-графа: случайное остовное дерево (обход в глубину),
    /// затем лишние рёбра — они и создают циклы и короткие пути.
    /// </summary>
    public static class MazeGenerator
    {
        public static Maze Generate(MazeGenConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (config.Width < 2 || config.Height < 2)
                throw new ArgumentException("Лабиринт должен быть минимум 2x2");

            var rng = new Rng(config.Seed);
            var maze = new Maze(config.Width, config.Height);

            CarveSpanningTree(maze, rng);
            AddCycles(maze, config, rng);

            maze.ShipRoom = PickShipRoom(maze, rng);
            maze.DistanceFromShip = maze.Distances(maze.ShipRoom);
            maze.MaxDistance = MaxOf(maze.DistanceFromShip);

            return maze;
        }

        /// <summary>Обход в глубину: получаем длинные извилистые коридоры, как в лабиринте.</summary>
        private static void CarveSpanningTree(Maze maze, Rng rng)
        {
            var visited = new bool[maze.RoomCount];
            var stack = new Stack<int>();
            var candidates = new List<int>(4);

            visited[0] = true;
            stack.Push(0);

            while (stack.Count > 0)
            {
                int v = stack.Peek();
                candidates.Clear();

                GridPos p = maze.Rooms[v];
                for (int d = 0; d < GridPos.Directions.Length; d++)
                {
                    GridPos np = p.Plus(GridPos.Directions[d]);
                    if (!maze.InBounds(np.X, np.Y)) continue;
                    int n = maze.IndexOf(np.X, np.Y);
                    if (visited[n]) continue;
                    candidates.Add(n);
                }

                if (candidates.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                int picked = candidates[rng.Next(candidates.Count)];
                visited[picked] = true;
                maze.Link(v, picked);
                stack.Push(picked);
            }
        }

        /// <summary>Добавляем рёбра, которых нет в дереве. Каждое даёт ровно один новый цикл.</summary>
        private static void AddCycles(Maze maze, MazeGenConfig config, Rng rng)
        {
            int target = (int)Math.Round((maze.RoomCount - 1) * config.ExtraEdgeRatio);
            if (target <= 0) return;

            var candidates = new List<Maze.Edge>();
            for (int y = 0; y < maze.Height; y++)
            {
                for (int x = 0; x < maze.Width; x++)
                {
                    int a = maze.IndexOf(x, y);

                    if (x + 1 < maze.Width)
                    {
                        int b = maze.IndexOf(x + 1, y);
                        if (!maze.AreLinked(a, b)) candidates.Add(new Maze.Edge(a, b));
                    }
                    if (y + 1 < maze.Height)
                    {
                        int b = maze.IndexOf(x, y + 1);
                        if (!maze.AreLinked(a, b)) candidates.Add(new Maze.Edge(a, b));
                    }
                }
            }

            rng.Shuffle(candidates);

            int added = 0;
            for (int i = 0; i < candidates.Count && added < target; i++)
            {
                maze.Link(candidates[i].A, candidates[i].B);
                added++;
            }
        }

        /// <summary>Корабль ставим на край карты: он стоит у берега.</summary>
        private static int PickShipRoom(Maze maze, Rng rng)
        {
            List<int> border = maze.BorderRooms();
            if (border.Count == 0) return 0;
            return border[rng.Next(border.Count)];
        }

        private static int MaxOf(int[] values)
        {
            int max = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] > max) max = values[i];
            }
            return max;
        }
    }
}
