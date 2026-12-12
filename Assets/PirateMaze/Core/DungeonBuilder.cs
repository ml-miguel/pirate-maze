using System;
using System.Collections.Generic;

namespace PirateMaze.Core
{
    /// <summary>
    /// Раскладывает по лабиринту содержимое: сундуки в тупики, монетки по комнатам,
    /// монстров — тем глубже, чем дальше от корабля.
    /// </summary>
    public static class DungeonBuilder
    {
        public static Dungeon Build(Maze maze, DungeonConfig config)
        {
            if (maze == null) throw new ArgumentNullException(nameof(maze));
            if (config == null) config = new DungeonConfig();

            var rng = new Rng(config.Seed);
            var dungeon = new Dungeon();

            PlaceChests(maze, config, rng, dungeon);
            PlaceCoins(maze, config, rng, dungeon);
            PlaceMonsters(maze, config, rng, dungeon);

            return dungeon;
        }

        /// <summary>Сундук — награда за то, что свернул в тупик.</summary>
        private static void PlaceChests(Maze maze, DungeonConfig config, Rng rng, Dungeon dungeon)
        {
            List<int> leaves = maze.Leaves();

            for (int i = 0; i < leaves.Count; i++)
            {
                int room = leaves[i];
                if (room == maze.ShipRoom) continue;
                if (rng.NextDouble() >= config.ChestChancePerLeaf) continue;

                int amount = rng.Range(config.ChestLootMin, config.ChestLootMax + 1);
                dungeon.Pickups.Add(new Pickup(room, amount, true));
            }
        }

        /// <summary>Монетки — мелкая добыча, которая не требует остановки.</summary>
        private static void PlaceCoins(Maze maze, DungeonConfig config, Rng rng, Dungeon dungeon)
        {
            int roomsToFill = config.CoinRoomCount > 0
                ? config.CoinRoomCount
                : Math.Max(3, maze.RoomCount / 4);

            var rooms = new List<int>();
            for (int i = 0; i < maze.RoomCount; i++)
            {
                if (i == maze.ShipRoom) continue;
                if (!maze.IsOpen(i)) continue;
                rooms.Add(i);
            }

            rng.Shuffle(rooms);

            for (int i = 0; i < rooms.Count && i < roomsToFill; i++)
            {
                int amount = rng.Range(config.CoinMin, config.CoinMax + 1);
                dungeon.Pickups.Add(new Pickup(rooms[i], amount, false));
            }
        }

        /// <summary>Монстры: у корабля мелочь, в глубине — злее.</summary>
        private static void PlaceMonsters(Maze maze, DungeonConfig config, Rng rng, Dungeon dungeon)
        {
            var spawnable = new List<int>();
            for (int i = 0; i < maze.RoomCount; i++)
            {
                if (i == maze.ShipRoom) continue;
                if (!maze.IsOpen(i)) continue;
                if (maze.DistanceFromShip[i] < 2) continue;
                spawnable.Add(i);
            }

            rng.Shuffle(spawnable);

            int maxDistance = maze.MaxDistance < 1 ? 1 : maze.MaxDistance;

            for (int i = 0; i < spawnable.Count && i < config.MonsterCount; i++)
            {
                int room = spawnable[i];
                int depth = maze.DistanceFromShip[room];

                int level = 1 + (depth - 2) * (config.MonsterLevelMax - 1) / maxDistance;
                if (level < 1) level = 1;
                if (level > config.MonsterLevelMax) level = config.MonsterLevelMax;

                dungeon.Monsters.Add(new Monster(room, level));
            }
        }
    }
}
