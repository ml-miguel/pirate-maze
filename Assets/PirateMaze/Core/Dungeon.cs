using System.Collections.Generic;

namespace PirateMaze.Core
{
    /// <summary>Готовое содержимое лабиринта: кто бродит и что лежит.</summary>
    public sealed class Dungeon
    {
        public readonly List<Monster> Monsters = new List<Monster>();
        public readonly List<Pickup> Pickups = new List<Pickup>();
    }
}
