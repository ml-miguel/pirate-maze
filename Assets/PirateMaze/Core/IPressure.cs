namespace PirateMaze.Core
{
    /// <summary>
    /// Источник давления на вылазку. Именно это различает биомы:
    /// прилив в храме, погоня в джунглях, шторм у берега.
    /// Ядро игры про конкретную реализацию не знает.
    /// </summary>
    public interface IPressure
    {
        /// <summary>Стабильный идентификатор для логов и сохранений.</summary>
        string Id { get; }

        /// <summary>Вызывается в конце каждого хода игрока.</summary>
        void OnTurnEnd(RunSession session);

        /// <summary>Может ли игрок войти в комнату (например, она уже затоплена).</summary>
        bool CanEnter(RunSession session, int room);
    }
}
