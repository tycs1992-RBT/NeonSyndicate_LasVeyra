using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How much the game helps to aim on a controller.</summary>
    public enum AimHelpLevel { Off = 0, Light = 1, Strong = 2, Normal = 3 }

    /// <summary>
    /// The aim help for the controller as plain maths (engine-free, tested offline): the stick slows down near a target,
    /// the view follows a moving target a little, pressing aim snaps to the nearest one in a narrow cone and shots bend a
    /// touch. Off means exactly nothing. Keyboard and mouse get none of it, only a slightly larger hit area on very small
    /// fast creatures.
    /// </summary>
    public static class AimHelpRules
    {
        /// <summary>The most a shot may bend toward a target while aiming, in degrees.</summary>
        public const float MaxMagnet = 1.2f;
        /// <summary>The widest cone in which pressing aim may snap to a target, in degrees.</summary>
        public const float MaxSnap = 14f;
        /// <summary>The reach of the aim help in metres.</summary>
        public const float Reach = 65f;
        /// <summary>A weak point is preferred when the crosshair is already this close to it, in degrees.</summary>
        public const float WeakPointCone = 2.4f;
        /// <summary>Extra hit area on very small fast creatures for everyone, in metres, and the most it may bend a shot.</summary>
        public const float SmallExtra = 0.2f, SmallMaxBend = 1f;

        /// <summary>A saved or broken number as a level.</summary>
        public static AimHelpLevel Level(int saved) { return saved == (int)AimHelpLevel.Normal ? AimHelpLevel.Normal : (AimHelpLevel)Mathf.Clamp(saved, 0, 2); }

        /// <summary>The level an old on or off setting becomes.</summary>
        public static AimHelpLevel FromOld(bool on) { return on ? AimHelpLevel.Strong : AimHelpLevel.Off; }

        /// <summary>The next level when the settings button is pressed.</summary>
        public static AimHelpLevel Next(AimHelpLevel level) 
        {
            switch (level)
            {
                case AimHelpLevel.Off: return AimHelpLevel.Light;
                case AimHelpLevel.Light: return AimHelpLevel.Normal;
                case AimHelpLevel.Normal: return AimHelpLevel.Strong;
                default: return AimHelpLevel.Off;
            }
        }

        /// <summary>How fast pressing aim turns to the target.</summary>
        public static float SnapSpeed(AimHelpLevel level) { return level == AimHelpLevel.Strong ? 22f : level == AimHelpLevel.Normal ? 17f : 13f; }

        /// <summary>The word on the settings button.</summary>
        public static string Word(AimHelpLevel level) { return level == AimHelpLevel.Off ? "OFF" : level == AimHelpLevel.Light ? "LIGHT" : level == AimHelpLevel.Normal ? "NORMAL" : "STRONG"; }

        private static float Of(AimHelpLevel level) { return level == AimHelpLevel.Strong ? 1f : level == AimHelpLevel.Normal ? 0.75f : level == AimHelpLevel.Light ? 0.5f : 0f; }

        /// <summary>
        /// How much help each kind of gun gets: the fast shards need the most, the beam a little less (it sweeps), the
        /// seeking choir and the wide blasts the least.
        /// </summary>
        public static float KindShare(CrystalBehavior b)
        {
            switch (b)
            {
                case CrystalBehavior.Shardwake: return 1f;
                case CrystalBehavior.PrismThread: return 0.8f;
                case CrystalBehavior.GyreCrescent: return 0.9f;
                case CrystalBehavior.Sunderheart: return 0.6f;
                case CrystalBehavior.MirageChoir: return 0.5f;
                case CrystalBehavior.Mirrorwake: return 0.9f;
                default: return 0.7f;
            }
        }

        /// <summary>
        /// Times the stick's speed near a target: 1 away from it, slower over it. angle is from the crosshair to the target
        /// and size is how big the target looks, both in degrees. Weaker from the hip.
        /// </summary>
        public static float Slow(AimHelpLevel level, CrystalBehavior b, bool aiming, float angle, float size)
        {
            float k = Of(level) * KindShare(b);
            if (k <= 0f) return 1f;
            float edge = SlowCone(level, aiming, size);
            if (!(angle < edge)) return 1f;
            float near = Mathf.Clamp01((edge - angle) / Mathf.Max(0.5f, edge * 0.6f));
            return 1f - (aiming ? 0.58f : 0.36f) * k * near;
        }

        /// <summary>Degrees around a target in which the stick slows down.</summary>
        public static float SlowCone(AimHelpLevel level, bool aiming, float size)
        {
            if (level == AimHelpLevel.Off) return 0f;
            return Mathf.Clamp(size, 0f, 8f) + (aiming ? 3f : 2.2f);
        }

        /// <summary>The share of a target's movement across the view that the camera follows by itself.</summary>
        public static float Follow(AimHelpLevel level, CrystalBehavior b, bool aiming, float angle, float size)
        {
            float k = Of(level) * KindShare(b);
            float edge = SlowCone(level, aiming, size) + 1f;
            if (k <= 0f || !(angle < edge)) return 0f;
            return (aiming ? 0.62f : 0.32f) * k * Mathf.Clamp01((edge - angle) / 2f);
        }

        /// <summary>How fast the crosshair is drawn to the target while it or Malik moves (share per second, aiming only).</summary>
        public static float Pull(AimHelpLevel level, CrystalBehavior b, bool aiming, float angle, float size)
        {
            if (!aiming || !(angle < SlowCone(level, true, size))) return 0f;
            return 1.7f * Of(level) * KindShare(b);
        }

        /// <summary>The cone in which pressing aim snaps to a target.</summary>
        public static float SnapCone(AimHelpLevel level, CrystalBehavior b)
        {
            return MaxSnap * Of(level) * Mathf.Lerp(0.7f, 1f, KindShare(b));
        }

        /// <summary>The most degrees a shot bends toward the target (0 when off).</summary>
        public static float Magnet(AimHelpLevel level, CrystalBehavior b, bool aiming)
        {
            return MaxMagnet * Of(level) * KindShare(b) * (aiming ? 1f : 0.7f);
        }

        /// <summary>
        /// A shot direction bent toward a target direction by at most "most" degrees, and only when the target is no
        /// further than most plus size away. Otherwise the direction comes back unchanged.
        /// </summary>
        public static Vector3 Bend(Vector3 dir, Vector3 to, float most, float size)
        {
            if (!(most > 0f) || dir.sqrMagnitude < 1e-8f || to.sqrMagnitude < 1e-8f) return dir;
            Vector3 a = dir.normalized, b = to.normalized;
            float angle = Mathf.Acos(Mathf.Clamp(Vector3.Dot(a, b), -1f, 1f)) * Mathf.Rad2Deg;
            if (angle < 0.001f || angle > most + Mathf.Max(0f, size)) return dir;
            float t = Mathf.Min(1f, most / angle);
            // Between two directions this close together a straight blend is the turn.
            return (a + (b - a) * t).normalized;
        }

        /// <summary>
        /// The better target of two for the aim help: the angle counts, a far target a little less, the one the player
        /// locked on to much more. Lower is better.
        /// </summary>
        public static float Score(float angle, float distance, bool locked)
        {
            return (locked ? angle * 0.3f : angle) + Mathf.Clamp(distance, 0f, Reach) * 0.03f;
        }

        /// <summary>True for a creature so small and quick that every shot gets a slightly larger hit area on it.</summary>
        public static bool SmallAndFast(float radius, float speed) { return radius <= 0.28f && speed >= 2f; }

        /// <summary>The bend a shot gets on a very small fast creature at this distance (degrees), for mouse and controller.</summary>
        public static float SmallBend(float distance)
        {
            return Mathf.Min(SmallMaxBend, Mathf.Atan(SmallExtra / Mathf.Max(1f, distance)) * Mathf.Rad2Deg);
        }

        /// <summary>How big something of this radius looks at this distance, in degrees.</summary>
        public static float LookSize(float radius, float distance)
        {
            return Mathf.Atan(Mathf.Max(0f, radius) / Mathf.Max(0.5f, distance)) * Mathf.Rad2Deg;
        }
    }
}
