using System;

namespace PirateMaze.Core
{
    /// <summary>
    /// Карта, которую пират ведёт по ходу поисков: что он уже видел и какие
    /// стены запомнил. Живёт дольше одной вылазки — знание острова и есть
    /// прогресс, поэтому карта не сбрасывается при возврате на корабль.
    /// </summary>
    public sealed class ExpeditionMap
    {
        /// <summary>Сколько клеток видно вперёд по коридору.</summary>
        public const int ForwardRange = 2;

        /// <summary>Сколько клеток видно в стороны.</summary>
        public const int SideRange = 1;

        /// <summary>Сколько клеток видно назад.</summary>
        public const int BackRange = 1;

        private readonly bool[] _visited;
        private readonly bool[] _walls;

        /// <summary>Примерное место клада: центр области и её радиус.</summary>
        public readonly int HintRoom;

        public readonly int HintRadius;

        public ExpeditionMap(int roomCount, int hintRoom = -1, int hintRadius = 3)
        {
            if (roomCount < 0) throw new ArgumentOutOfRangeException(nameof(roomCount));

            _visited = new bool[roomCount];
            _walls = new bool[roomCount * 4];

            HintRoom = hintRoom;
            HintRadius = hintRadius;
        }

        public int RoomCount
        {
            get { return _visited.Length; }
        }

        public int VisitedCount { get; private set; }

        public bool IsVisited(int room)
        {
            return room >= 0 && room < _visited.Length && _visited[room];
        }

        /// <summary>Известна ли стена с этой стороны клетки.</summary>
        public bool HasWall(int room, int side)
        {
            if (room < 0 || room >= _visited.Length) return false;
            if (!_visited[room]) return false;

            return _walls[room * 4 + (((side % 4) + 4) % 4)];
        }

        /// <summary>Есть ли повод считать клетку частью подсказки о кладе.</summary>
        public bool IsHinted(int room, Maze maze)
        {
            if (HintRoom < 0 || room < 0 || room >= _visited.Length) return false;

            GridPos a = maze.Rooms[HintRoom];
            GridPos b = maze.Rooms[room];

            return Math.Abs(a.X - b.X) <= HintRadius && Math.Abs(a.Y - b.Y) <= HintRadius;
        }

        /// <summary>
        /// Отмечает всё, что пират видит из комнаты: саму клетку, до двух клеток
        /// вперёд по коридору, по одной в стороны и одну назад.
        /// </summary>
        public void Observe(Maze maze, int room, int facing)
        {
            if (maze == null) throw new ArgumentNullException(nameof(maze));
            if (room < 0 || room >= maze.RoomCount) return;
            if (!maze.IsOpen(room)) return;

            facing = ((facing % 4) + 4) % 4;

            MarkRoom(maze, room);
            MarkSides(maze, room, facing);
            MarkBehind(maze, room, facing);

            int current = room;

            for (int step = 0; step < ForwardRange; step++)
            {
                int next = Neighbour(maze, current, facing);

                if (!IsPassable(maze, current, next)) return;

                MarkRoom(maze, next);
                MarkSides(maze, next, facing);

                current = next;
            }
        }

        private void MarkSides(Maze maze, int room, int facing)
        {
            Mark(maze, room, facing + 1);
            Mark(maze, room, facing - 1);
        }

        private void MarkBehind(Maze maze, int room, int facing)
        {
            Mark(maze, room, facing + 2);
        }

        private void Mark(Maze maze, int room, int side)
        {
            int other = Neighbour(maze, room, side);

            if (!IsPassable(maze, room, other)) return;

            MarkRoom(maze, other);
        }

        private static bool IsPassable(Maze maze, int from, int to)
        {
            if (to < 0) return false;
            if (!maze.IsOpen(to)) return false;

            return maze.AreLinked(from, to);
        }

        private static int Neighbour(Maze maze, int room, int side)
        {
            GridPos cell = maze.Rooms[room].Plus(GridPos.Directions[((side % 4) + 4) % 4]);

            if (!maze.InBounds(cell.X, cell.Y)) return -1;

            return maze.IndexOf(cell.X, cell.Y);
        }

        /// <summary>Запоминает клетку и стены вокруг неё.</summary>
        private void MarkRoom(Maze maze, int room)
        {
            if (room < 0) return;

            if (!_visited[room])
            {
                _visited[room] = true;
                VisitedCount++;
            }

            for (int side = 0; side < 4; side++)
            {
                int other = Neighbour(maze, room, side);
                bool linked = other >= 0 && maze.IsOpen(other) && maze.AreLinked(room, other);

                _walls[room * 4 + side] = !linked;

                if (other < 0 || !maze.IsOpen(other)) continue;

                // Стена между двумя клетками общая: с той стороны она тоже известна.
                _walls[other * 4 + Opposite(side)] = !linked;
            }
        }

        private static int Opposite(int side)
        {
            return (side + 2) % 4;
        }
    }
}
