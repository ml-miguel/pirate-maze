using System;
using System.Collections.Generic;

namespace PirateMaze.Core
{
    /// <summary>
    /// Генератор лабиринта: сначала выращиваем связную форму случайным заливом
    /// от центра (остров), затем внутри неё — остовное дерево и лишние рёбра.
    /// Прямоугольник получается только при BlockedRatio = 0.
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

            GrowShape(maze, config, rng);
            CarveSpanningTree(maze, rng);
            AddCycles(maze, config, rng);

            maze.ShipRoom = PickShipRoom(maze, rng);
            maze.DistanceFromShip = maze.Distances(maze.ShipRoom);
            maze.MaxDistance = MaxOf(maze.DistanceFromShip);

            return maze;
        }

        /// <summary>
        /// Случайный залив от центра: открываем по одной клетке с границы роста.
        /// Форма выходит рваная, а связность обеспечена самим способом роста.
        /// </summary>
        private static void GrowShape(Maze maze, MazeGenConfig config, Rng rng)
        {
            int total = maze.RoomCount;
            int target = (int)Math.Round(total * (1.0 - config.BlockedRatio));
            if (target < 4) target = 4;
            if (target > total) target = total;

            int startX = config.Width / 2;
            int startY = config.Height / 2;
            int start = maze.IndexOf(startX, startY);

            maze.Open[start] = true;

            var frontier = new List<int>();
            AddFrontier(maze, start, frontier);

            int opened = 1;

            while (opened < target && frontier.Count > 0)
            {
                int pick = rng.Next(frontier.Count);
                int cell = frontier[pick];
                frontier.RemoveAt(pick);

                if (maze.Open[cell]) continue;

                maze.Open[cell] = true;
                opened++;
                AddFrontier(maze, cell, frontier);
            }
        }

        private static void AddFrontier(Maze maze, int cell, List<int> frontier)
        {
            GridPos p = maze.Rooms[cell];

            for (int d = 0; d < GridPos.Directions.Length; d++)
            {
                GridPos np = p.Plus(GridPos.Directions[d]);
                if (!maze.InBounds(np.X, np.Y)) continue;

                int n = maze.IndexOf(np.X, np.Y);
                if (maze.Open[n]) continue;

                frontier.Add(n);
            }
        }

        /// <summary>Обход в глубину по открытым клеткам: длинные извилистые коридоры.</summary>
        private static void CarveSpanningTree(Maze maze, Rng rng)
        {
            int start = -1;
            for (int i = 0; i < maze.RoomCount; i++)
            {
                if (maze.IsOpen(i))
                {
                    start = i;
                    break;
                }
            }
            if (start < 0) return;

            var visited = new bool[maze.RoomCount];
            var stack = new Stack<int>();
            var candidates = new List<int>(4);

            visited[start] = true;
            stack.Push(start);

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
                    if (!maze.IsOpen(n) || visited[n]) continue;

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

        /// <summary>Добавляем рёбра, которых нет в дереве. Каждое даёт ровно один цикл.</summary>
        private static void AddCycles(Maze maze, MazeGenConfig config, Rng rng)
        {
            int target = (int)Math.Round((maze.OpenCount - 1) * config.ExtraEdgeRatio);
            if (target <= 0) return;

            var candidates = new List<Maze.Edge>();

            for (int y = 0; y < maze.Height; y++)
            {
                for (int x = 0; x < maze.Width; x++)
                {
                    int a = maze.IndexOf(x, y);
                    if (!maze.IsOpen(a)) continue;

                    if (x + 1 < maze.Width)
                    {
                        int b = maze.IndexOf(x + 1, y);
                        if (maze.IsOpen(b) && !maze.AreLinked(a, b)) candidates.Add(new Maze.Edge(a, b));
                    }
                    if (y + 1 < maze.Height)
                    {
                        int b = maze.IndexOf(x, y + 1);
                        if (maze.IsOpen(b) && !maze.AreLinked(a, b)) candidates.Add(new Maze.Edge(a, b));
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

        /// <summary>Корабль — на открытой клетке у берега: море рядом, но не под ногами.</summary>
        private static int PickShipRoom(Maze maze, Rng rng)
        {
            var best = new List<int>();
            int bestScore = int.MaxValue;

            for (int i = 0; i < maze.RoomCount; i++)
            {
                if (!maze.IsOpen(i)) continue;

                GridPos p = maze.Rooms[i];
                int score = Math.Min(Math.Min(p.X, maze.Width - 1 - p.X), Math.Min(p.Y, maze.Height - 1 - p.Y));

                if (score < bestScore)
                {
                    bestScore = score;
                    best.Clear();
                }

                if (score == bestScore) best.Add(i);
            }

            if (best.Count == 0) return 0;
            return best[rng.Next(best.Count)];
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
