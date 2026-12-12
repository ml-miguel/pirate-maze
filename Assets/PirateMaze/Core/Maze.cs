using System.Collections.Generic;

namespace PirateMaze.Core
{
    /// <summary>
    /// Лабиринт как граф комнат. Клетки бывают проходимые и закрытые — вода,
    /// скалы, заросли. Закрытые не имеют проходов и не достижимы.
    /// Рёбер намеренно больше, чем V-1: лишние рёбра — это циклы.
    /// </summary>
    public sealed class Maze
    {
        private readonly List<int>[] _links;

        public readonly GridPos[] Rooms;
        public readonly List<Edge> Edges = new List<Edge>();

        /// <summary>Проходимая клетка.</summary>
        public readonly bool[] Open;

        /// <summary>Суша: проходимые клетки и скалы. Всё, что не суша, — море.</summary>
        public readonly bool[] Land;

        public readonly int Width;
        public readonly int Height;

        /// <summary>Комната, где стоит корабль (база вылазки).</summary>
        public int ShipRoom;

        /// <summary>Кратчайшие расстояния до корабля, по индексу комнаты. -1 = недостижима.</summary>
        public int[] DistanceFromShip;

        /// <summary>Самое дальнее расстояние от корабля (глубина лабиринта).</summary>
        public int MaxDistance;

        public Maze(int width, int height)
        {
            Width = width;
            Height = height;
            Rooms = new GridPos[width * height];
            Open = new bool[Rooms.Length];
            Land = new bool[Rooms.Length];
            _links = new List<int>[Rooms.Length];

            for (int i = 0; i < Rooms.Length; i++)
            {
                int x = i % width;
                int y = i / width;
                Rooms[i] = new GridPos(x, y);
                _links[i] = new List<int>(4);
            }
        }

        public int RoomCount
        {
            get { return Rooms.Length; }
        }

        public int OpenCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Open.Length; i++)
                {
                    if (Open[i]) count++;
                }
                return count;
            }
        }

        public bool IsOpen(int room)
        {
            return room >= 0 && room < Open.Length && Open[room];
        }

        public bool IsLand(int room)
        {
            return room >= 0 && room < Land.Length && Land[room];
        }

        /// <summary>Море: клетка не входит в остров.</summary>
        public bool IsWater(int room)
        {
            return room >= 0 && room < Land.Length && !Land[room];
        }

        public int IndexOf(int x, int y)
        {
            return y * Width + x;
        }

        public bool InBounds(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public IReadOnlyList<int> Links(int room)
        {
            return _links[room];
        }

        public bool AreLinked(int a, int b)
        {
            if (!IsOpen(a) || !IsOpen(b)) return false;
            return _links[a].Contains(b);
        }

        public void Link(int a, int b)
        {
            if (a == b || !IsOpen(a) || !IsOpen(b) || AreLinked(a, b)) return;

            _links[a].Add(b);
            _links[b].Add(a);
            Edges.Add(new Edge(a, b));
        }

        public int Degree(int room)
        {
            return _links[room].Count;
        }

        /// <summary>Тупики: степень 1. Классическое место для сокровища.</summary>
        public List<int> Leaves()
        {
            var result = new List<int>();
            for (int i = 0; i < RoomCount; i++)
            {
                if (IsOpen(i) && _links[i].Count == 1) result.Add(i);
            }
            return result;
        }

        /// <summary>Проходимые комнаты на краю карты (там логично ставить корабль).</summary>
        public List<int> BorderRooms()
        {
            var result = new List<int>();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (x != 0 && y != 0 && x != Width - 1 && y != Height - 1) continue;

                    int room = IndexOf(x, y);
                    if (IsOpen(room)) result.Add(room);
                }
            }
            return result;
        }

        /// <summary>Поиск в ширину по проходимым комнатам. Остальные получают -1.</summary>
        public int[] Distances(int from)
        {
            var dist = new int[RoomCount];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;

            if (!IsOpen(from)) return dist;

            var queue = new Queue<int>();
            dist[from] = 0;
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                int v = queue.Dequeue();
                IReadOnlyList<int> neighbours = _links[v];

                for (int i = 0; i < neighbours.Count; i++)
                {
                    int n = neighbours[i];
                    if (dist[n] != -1) continue;
                    if (!IsOpen(n)) continue;

                    dist[n] = dist[v] + 1;
                    queue.Enqueue(n);
                }
            }
            return dist;
        }

        /// <summary>Все проходимые комнаты достижимы друг из друга.</summary>
        public bool IsConnected()
        {
            int start = -1;
            for (int i = 0; i < RoomCount; i++)
            {
                if (IsOpen(i))
                {
                    start = i;
                    break;
                }
            }

            if (start < 0) return false;

            int[] dist = Distances(start);
            for (int i = 0; i < dist.Length; i++)
            {
                if (IsOpen(i) && dist[i] < 0) return false;
            }
            return true;
        }

        /// <summary>Число независимых циклов связного графа: E - V + 1.</summary>
        public int CycleRank
        {
            get
            {
                int rooms = OpenCount;
                if (rooms <= 0) return 0;
                return Edges.Count - rooms + 1;
            }
        }

        public readonly struct Edge
        {
            public readonly int A;
            public readonly int B;

            public Edge(int a, int b)
            {
                A = a;
                B = b;
            }
        }
    }
}
