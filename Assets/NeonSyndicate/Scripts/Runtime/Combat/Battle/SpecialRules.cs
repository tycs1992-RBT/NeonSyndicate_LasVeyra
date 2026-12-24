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
            Row("Rending turn", "Two turns of burning claws around you.", MeleeAnim.SpinSlash, 0.62f, 0.18f, 3.0f, 180f, 25f, 40f, 9f, 5f),
            Row("Lightning ring", "A ring of wire that ties up to three.", MeleeAnim.SpinSlash, 0.60f, 0.24f, 5f, 180f, 28f, 60f, 9f, 6f),
            Row("Reaping pull", "A dark ring that drags them in and cuts.", MeleeAnim.SpinSlash, 0.70f, 0.30f, 6f, 180f, 42f, 80f, 10f, 6f),
            Row("Glass rain", "Five arrows of ice fall on one place.", MeleeAnim.Overhead, 0.56f, 0.22f, 26f, 26f, 20f, 40f, 9f, 5f),
            Row("Fault line", "The ground bursts in a line.", MeleeAnim.Slam, 0.86f, 0.42f, 11f, 14f, 58f, 120f, 11f, 6.5f),
            Row("Storm spear", "Plants a spear that shocks for a while.", MeleeAnim.Overhead, 0.66f, 0.30f, 4.2f, 180f, 22f, 70f, 9f, 7f),
            Row("Throw down", "Throws one enemy down on the others.", MeleeAnim.Overhead, 0.70f, 0.26f, 10f, 30f, 44f, 110f, 9f, 5.5f),
            Row("Mirror pair", "Two fans turn bolts back for a while.", MeleeAnim.SpinSlash, 0.60f, 0.16f, 3.6f, 180f, 24f, 50f, 9f, 7f)
        };

        /// <summary>The special of a form.</summary>
        public static HandSpecial Of(ArmKind k)
        {
            int i = (int)k;
            return Rows[i < 0 ? 0 : i >= Rows.Length ? Rows.Length - 1 : i];
        }
    }
}
