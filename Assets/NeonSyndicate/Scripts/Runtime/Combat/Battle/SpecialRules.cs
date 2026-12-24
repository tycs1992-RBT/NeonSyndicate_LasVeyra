namespace NeonSyndicate
{
    /// <summary>One off hand special: how it moves, how far it reaches and what it is worth.</summary>
    public struct HandSpecial
    {
        public string Name, Text;
        public MeleeAnim Anim;
        /// <summary>Length of the whole move, the moment it acts, and the pose solver's parts of it.</summary>
        public float Whole, At, Windup, Active;
        /// <summary>Reach in metres and half the angle in degrees (180: all round).</summary>
        public float Reach, Half;
        public float Damage, Poise, Cost, Wait;
    }

    /// <summary>
    /// The special of every form in the off hand, free of the engine. It costs a little crystal energy, needs five seconds or so
    /// and sets off at most two marks (MarkRules.SpecialMost).
    /// </summary>
    public static class SpecialRules
    {
        private static HandSpecial Row(string name, string text, MeleeAnim anim, float whole, float at, float reach, float half, float damage, float poise, float cost, float wait)
        {
            return new HandSpecial
            {
                Name = name, Text = text, Anim = anim, Whole = whole, At = at, Windup = at / whole * 0.92f, Active = 0.22f, Reach = reach, Half = half,
                Damage = damage, Poise = poise, Cost = cost, Wait = wait
            };
        }

        private static readonly HandSpecial[] Rows =
        {
            Row("Flare", "A ring of fire around you.", MeleeAnim.SpinSlash, 0.56f, 0.20f, 3.4f, 180f, 42f, 60f, 8f, 5f),
            Row("Thunderclap", "A cone of thunder that jumps on.", MeleeAnim.ShieldBash, 0.50f, 0.18f, 6.5f, 34f, 36f, 55f, 8f, 5f),
            Row("Ground slam", "Drags everyone close to you.", MeleeAnim.Slam, 0.78f, 0.36f, 5.5f, 180f, 40f, 90f, 10f, 6f),
            Row("Splinters", "A fan of ice that staggers.", MeleeAnim.SlashRight, 0.50f, 0.18f, 5.5f, 70f, 34f, 100f, 8f, 5f),
            Row("Burning leap", "Leaps on one enemy and tears.", MeleeAnim.Flurry, 0.60f, 0.24f, 7.5f, 60f, 64f, 70f, 9f, 5f),
            Row("Live noose", "Pulls everyone in front to you.", MeleeAnim.SlashRight, 0.60f, 0.24f, 9f, 42f, 30f, 60f, 9f, 6f),
            Row("Black tide", "A dark ring that drags and cuts.", MeleeAnim.SpinSlash, 0.70f, 0.30f, 6f, 180f, 44f, 80f, 10f, 6f),
            Row("Five arrows", "A fan of arrows of ice.", MeleeAnim.Thrust, 0.56f, 0.22f, 26f, 26f, 26f, 40f, 9f, 5f),
            Row("Fault line", "The ground bursts in a line.", MeleeAnim.Slam, 0.86f, 0.42f, 11f, 14f, 58f, 120f, 11f, 6.5f),
            Row("Lightning rod", "Plants the spear: lightning all round.", MeleeAnim.Overhead, 0.66f, 0.30f, 6f, 180f, 40f, 70f, 9f, 6f),
            Row("Haul", "Hooks one enemy and pulls it in.", MeleeAnim.HomeRun, 0.60f, 0.22f, 14f, 22f, 46f, 110f, 8f, 5f),
            Row("Mirror turn", "Turns every bolt back and cuts.", MeleeAnim.SpinSlash, 0.80f, 0.16f, 3.6f, 180f, 38f, 50f, 9f, 6f)
        };

        /// <summary>The special of a form.</summary>
        public static HandSpecial Of(ArmKind k)
        {
            int i = (int)k;
            return Rows[i < 0 ? 0 : i >= Rows.Length ? Rows.Length - 1 : i];
        }
    }
}
