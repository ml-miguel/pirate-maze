using System;

namespace PirateMaze.Core
{
    /// <summary>Позиция комнаты на сетке лабиринта.</summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int X;
        public readonly int Y;

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>Четыре направления, по которым бывают проходы.</summary>
        public static readonly GridPos[] Directions =
        {
            new GridPos(0, 1),
            new GridPos(1, 0),
            new GridPos(0, -1),
            new GridPos(-1, 0)
        };

        public GridPos Plus(GridPos other)
        {
            return new GridPos(X + other.X, Y + other.Y);
        }

        public bool Equals(GridPos other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridPos other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked((X * 397) ^ Y);
        }

        public override string ToString()
        {
            return "(" + X + "," + Y + ")";
        }
    }
}
