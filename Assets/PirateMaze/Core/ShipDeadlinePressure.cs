namespace PirateMaze.Core
{
    /// <summary>
    /// Простейшее давление: корабль уходит через N ходов.
    /// Успел вернуться — добыча твоя, не успел — уплыл без тебя.
    /// Это базовая механика для первого биома.
    /// </summary>
    public sealed class ShipDeadlinePressure : IPressure
    {
        public int Deadline { get; private set; }

        public ShipDeadlinePressure(int deadlineTurns)
        {
            Deadline = deadlineTurns < 1 ? 1 : deadlineTurns;
        }

        public string Id
        {
            get { return "ship-deadline"; }
        }

        public void OnTurnEnd(RunSession session)
        {
            if (session.Over) return;

            if (session.Turn >= Deadline)
            {
                session.EndRun(session.AtShip ? "boarded" : "ship-left");
            }
        }

        public bool CanEnter(RunSession session, int room)
        {
            return true;
        }
    }
}
