namespace NeonSyndicate
{
    /// <summary>
    /// True while a fight that has its own room runs: a breach, a bout in the ring, or a hidden place whose doors are shut.
    /// The street keeps its news to itself then: no land fight strip, no world event line, no street event begins.
    /// </summary>
    public static class FightQuiet
    {
        public static bool Now { get { return HordeSystem.InBreach || RingSystem.BoutRunning || PlaceSystem.Fighting; } }
    }
}
