namespace NeonSyndicate
{
    /// <summary>When a new body may come into a street where he fights. Plain numbers, tested offline.</summary>
    public static class FightHushRules
    {
        /// <summary>Seconds of a fight in which nobody new comes.</summary>
        public const float Still = 45f;

        /// <summary>Seconds between two newcomers in a longer fight.</summary>
        public const float Gap = 3f;

        /// <summary>A person of the story this near (metres) still comes: he would look at an empty place.</summary>
        public const float Beside = 12f;

        public static bool MayCome(float fight, float sinceLast) { return fight <= 0f || (fight > Still && sinceLast >= Gap); }
    }
}
