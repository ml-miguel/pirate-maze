namespace PirateMaze.Core
{
    /// <summary>
    /// Добыча, лежащая в комнате: монетки (подбираются самим входом)
    /// или сундук (требует отдельного действия и хода времени).
    /// </summary>
    public sealed class Pickup
    {
        public readonly int Room;
        public readonly int Amount;
        public readonly bool IsChest;
        public bool Taken;

        public Pickup(int room, int amount, bool isChest)
        {
            Room = room;
            Amount = amount < 0 ? 0 : amount;
            IsChest = isChest;
        }
    }
}
