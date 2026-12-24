using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The feel rules of a fight as numbers, free of the engine: how long a press is remembered, how long a hit pauses, how
    /// often time may slow and how often the whole screen may flash. CombatDirector, PlayerCombat and the HUD ask here.
    /// </summary>
    public static class FightFeelRules
    {
        // ---- a press is remembered ----
        /// <summary>A press this many seconds too early still counts (light, heavy, dodge, swap, special, far move).</summary>
        public const float Memory = 0.25f;

        /// <summary>True while a press made at pressedAt still counts at now.</summary>
        public static bool Remembered(float now, float pressedAt) { return pressedAt >= 0f && now - pressedAt <= Memory && now >= pressedAt; }

        // ---- the pause of a hit ----
        /// <summary>The shortest and the longest pause of a hit, and the pause of the lightest hits when one follows another closely.</summary>
        public const float PauseMin = 0.05f, PauseMax = 0.12f, PauseApart = 0.15f;

        /// <summary>
        /// The pause a hit really gets. asked is what the hit wished for by its weight. Reduced effects keep their own short
        /// pauses. A light tick (asked below the shortest pause) is lifted to it, but not more often than every PauseApart
        /// seconds, so a beam or a flurry does not stutter. sinceLast: seconds since the last pause began.
        /// </summary>
        public static float Pause(float asked, bool reduced, float sinceLast)
        {
            if (asked <= 0f) return 0f;
            if (reduced) return Mathf.Min(asked, PauseMax);
            if (asked < PauseMin && sinceLast < PauseApart) return 0f;
            return Mathf.Clamp(asked, PauseMin, PauseMax);
        }

        /// <summary>The pause of a blow of the main hand by its weight: light 0.05, heavy 0.07, a counter 0.095, more for a kill or a broken guard.</summary>
        public static float BlowPause(bool heavy, bool counter, bool killed, bool broke)
        {
            float s = counter ? 0.095f : heavy ? 0.07f : PauseMin;
            if (broke) s += 0.014f;
            if (killed) s += 0.014f;
            return Mathf.Min(s, PauseMax);
        }

        // ---- one short slow moment ----
        /// <summary>At least this long between two slow moments, the longest one may last, and the slowest it may run.</summary>
        public const float SlowApart = 2.5f, SlowLongest = 0.6f, SlowSlowest = 0.25f;

        /// <summary>The length and speed of the slow moment of a big move.</summary>
        public const float BigSeconds = 0.4f, BigSpeed = 0.35f;

        /// <summary>An ask of this length or more is a show of its own (a boss's last blow, the last stand): it is rare, keeps its length and is not refused.</summary>
        public const float ShowFrom = 0.75f;

        /// <summary>May a slow moment begin now? earned: the player made it himself with a Slip, which is never refused.</summary>
        public static bool SlowAllowed(float now, float lastBegan, bool earned) { return earned || now - lastBegan >= SlowApart; }

        /// <summary>A slow moment is short, whoever asks. An earned one keeps its own length.</summary>
        public static float SlowSeconds(float asked, bool earned) { return earned ? Mathf.Max(0f, asked) : Mathf.Clamp(asked, 0f, SlowLongest); }

        /// <summary>Was a heavy hit charged enough to count as a charged hit?</summary>
        public const float ChargedFrom = 0.5f;

        // ---- flashes of the whole screen ----
        /// <summary>At most this many flashes of the whole screen in so many seconds. A refused one shows at SmallShare of its strength.</summary>
        public const int Flashes = 3;
        public const float FlashWindow = 10f, SmallShare = 0.22f;

        /// <summary>A light this strong and this wide, with the camera inside its reach, lights the whole picture.</summary>
        public const float StrongLight = 6f, WideLight = 14f;

        /// <summary>Is this light of the world a flash of the whole screen?</summary>
        public static bool WholeScreen(float intensity, float range, float toCamera) { return intensity >= StrongLight && range >= WideLight && toCamera <= range; }

        /// <summary>
        /// Asks for one flash of the whole screen. times holds when the last ones began (oldest first, length Flashes). True, and
        /// the time is written down, when fewer than Flashes began in the last FlashWindow seconds.
        /// </summary>
        public static bool FlashAllowed(float[] times, float now)
        {
            if (times == null || times.Length == 0) return true;
            if (now - times[0] < FlashWindow) return false;
            for (int i = 1; i < times.Length; i++) times[i - 1] = times[i];
            times[times.Length - 1] = now;
            return true;
        }
    }

    /// <summary>The one counter of whole screen flashes that every system shares (the red hit picture, the Veil's violet pulse).</summary>
    public static class ScreenFlashes
    {
        private static readonly float[] _at = { -99f, -99f, -99f };

        public static void ResetStatics() { for (int i = 0; i < _at.Length; i++) _at[i] = -99f; }

        /// <summary>May the whole screen flash now? A yes is counted.</summary>
        public static bool Ask() { return FightFeelRules.FlashAllowed(_at, Time.unscaledTime); }

        /// <summary>How many flashes began in the last ten seconds (for the debug read out).</summary>
        public static int Recent
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _at.Length; i++) if (Time.unscaledTime - _at[i] < FightFeelRules.FlashWindow) n++;
                return n;
            }
        }
    }
}
