namespace PirateMaze.Core
{
    /// <summary>Монстр, который бродит по лабиринту.</summary>
    public sealed class Monster
    {
        public int Room;
        public int Level;
        public bool Alive;

        public Monster(int room, int level)
        {
            Room = room;
            Level = level < 1 ? 1 : level;
            Alive = true;
        }
    }
}
