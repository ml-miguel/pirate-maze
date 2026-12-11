namespace PirateMaze.Core
{
    /// <summary>
    /// Прилив для храма. Вода приходит из глубины: сначала тонут самые дальние
    /// комнаты, корабль не тонет никогда. На высоком приливе корабль уходит.
    /// Уровень прилива = ходы / RiseInterval.
    /// </summary>
    public sealed class TidePressure : IPressure
    {
        public int RiseInterval { get; private set; }
        public int MaxLevel { get; private set; }
        public int Level { get; private set; }

        public TidePressure(int riseInterval, int maxLevel)
        {
            RiseInterval = riseInterval < 1 ? 1 : riseInterval;
            MaxLevel = maxLevel < 1 ? 1 : maxLevel;
        }

        public string Id
        {
            get { return "tide"; }
        }

        public void OnTurnEnd(RunSession session)
        {
            if (session.Over) return;

            Level = session.Turn / RiseInterval;
            if (Level > MaxLevel) Level = MaxLevel;

            if (IsFlooded(session, session.PlayerRoom))
            {
                session.EndRun("drowned");
                return;
            }

            if (Level >= MaxLevel)
            {
                session.EndRun(session.AtShip ? "high-tide-board" : "high-tide");
            }
        }

        public bool CanEnter(RunSession session, int room)
        {
            return !IsFlooded(session, room);
        }

        public bool IsFlooded(RunSession session, int room)
        {
            if (room == session.Maze.ShipRoom) return false;

            int distance = session.Maze.DistanceFromShip[room];
            if (distance < 0) return true;

            return distance > session.Maze.MaxDistance - Level;
        }
    }
}
