using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What pressing reload again during a reload did.</summary>
    public enum GunReloadPress { Ignored, Perfect, Missed }

    /// <summary>
    /// The reload of the crystal guns as plain maths (engine-free, tested offline): it vents the heat in three beats
    /// (open, fresh crystal, close), has one perfect moment per reload and its own length per maker. Also the rule that
    /// an empty charge pool fills itself far enough for the next shot, so the player is never helpless.
    /// </summary>
    public static class GunReloadRules
    {
        /// <summary>When the three beats play (shares of the reload; they match the hand in HumanoidPose.Weapons).</summary>
        public const float BeatOpen = 0.16f, BeatCrystal = 0.62f, BeatClose = 0.88f;
        /// <summary>The longest a reload may ever take, the cost of a miss included.</summary>
        public const float LongestReload = 2f;
        /// <summary>The most a missed press may cost, in seconds.</summary>
        public const float MissCost = 0.4f;
        /// <summary>The reward of a perfect reload: seconds, damage and heat per shot.</summary>
        public const float PerfectSeconds = 4f, PerfectDamage = 1.15f, PerfectHeat = 0.7f;
        /// <summary>The perfect moment is never shorter than this, in seconds.</summary>
        public const float ShortestPerfect = 0.17f;
        /// <summary>The pool refills itself this long after the last shot, this fast (per second).</summary>
        public const float TrickleDelay = 0.35f, TricklePerSecond = 14f;

        private static readonly float[] OddwirePlaces = { 0.34f, 0.56f, 0.43f, 0.62f };

        /// <summary>Seconds of a reload: the kind of gun, its maker, and shorter for a cool gun (down to 62 percent).</summary>
        public static float Seconds(CrystalBehavior b, int maker, float heat)
        {
            float full = Mathf.Min(LongestReload - MissCost, GunFeelRules.Kind(b).Reload * GunFeelRules.Maker(maker).Reload);
            return full * Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(heat));
        }

        /// <summary>
        /// Where the bright zone of this reload lies (shares of the reload). Oddwire moves it every time, in a loop of four
        /// places that can be learned; the other makers always keep theirs.
        /// </summary>
        public static void Zone(int maker, int reloads, float seconds, out float from, out float to)
        {
            GunMakerFeel m = GunFeelRules.Maker(maker);
            float at = maker == (int)LootMaker.Oddwire ? OddwirePlaces[Mathf.Abs(reloads) % OddwirePlaces.Length] : m.PerfectAt;
            float wide = Mathf.Max(m.PerfectWide, ShortestPerfect / Mathf.Max(0.2f, seconds));
            from = Mathf.Clamp(at, 0.1f, 0.94f - wide);
            to = from + wide;
        }

        /// <summary>Reload pressed again at progress t: perfect inside the zone, a miss outside, ignored once it was tried.</summary>
        public static GunReloadPress Press(float t, float from, float to, bool tried)
        {
            // The press that started the reload may bounce: the first moment never counts.
            if (tried || t < 0.06f || t >= 1f) return GunReloadPress.Ignored;
            return t >= from && t <= to ? GunReloadPress.Perfect : GunReloadPress.Missed;
        }

        /// <summary>Seconds a miss adds: a fifth of the reload, never more than MissCost and never past LongestReload.</summary>
        public static float Cost(float seconds)
        {
            return Mathf.Clamp(seconds * 0.22f, 0f, Mathf.Min(MissCost, Mathf.Max(0f, LongestReload - seconds)));
        }

        /// <summary>A dodge breaks the reload off only once the fresh crystal is in (the heat vented so far stays gone).</summary>
        public static bool DodgeCancels(float t) { return t >= BeatCrystal; }

        /// <summary>
        /// Charge that comes back by itself this frame: only while the pool is below what the gun in hand needs for its
        /// next shot, and only after a short pause without firing. Melee stays the fast way to fill the pool.
        /// </summary>
        public static float Trickle(float charge, float need, float sinceShot, float dt)
        {
            if (!(dt > 0f) || sinceShot < TrickleDelay || charge >= need) return 0f;
            return Mathf.Min(need - charge + 0.01f, TricklePerSecond * Mathf.Min(dt, 0.2f));
        }

        /// <summary>The least charge an empty pool fills itself up to: about a second of steady fire.</summary>
        public const float OneBurst = 9f;

        /// <summary>The charge a gun needs to be useful again: one shot, or one second of the beam.</summary>
        public static float Need(CrystalBehavior b)
        {
            return b == CrystalBehavior.PrismThread ? 12f : CrystalCombatPolicy04F.ShotCost(b, false);
        }
    }
}
