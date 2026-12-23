using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How the guns of one maker handle: the numbers behind "you can tell who built it with your eyes closed".</summary>
    public sealed class GunMakerFeel
    {
        /// <summary>The maker's name on the F2 page.</summary>
        public string Name = "";
        /// <summary>One plain line that says what the player should feel.</summary>
        public string Line = "";
        /// <summary>Times the kick of the gun kind (GunKindFeel.Kick).</summary>
        public float Up = 1f;
        /// <summary>Sideways part of the kick, as a share of the upward kick (the pattern gives the direction).</summary>
        public float Side = 0.2f;
        /// <summary>How fast the view comes back to rest (share per second).</summary>
        public float Recover = 9f;
        /// <summary>Share of the upward kick that stays until the player pulls it down (0 to 1).</summary>
        public float Stay = 0.15f;
        /// <summary>Share of the sideways kick that stays.</summary>
        public float StaySide;
        /// <summary>Seconds over which one kick arrives (a slow push or a sharp snap).</summary>
        public float Push = 0.05f;
        /// <summary>Degrees of the small crystal shiver after a shot.</summary>
        public float Shiver;
        /// <summary>Times the spread added per shot, and times how fast it closes again.</summary>
        public float Bloom = 1f, Close = 1f;
        /// <summary>Times the spread from the hip, while aiming and while moving.</summary>
        public float Hip = 1f, Aim = 1f, Move = 1f;
        /// <summary>Spread of the first shot after a short rest, as a share of the normal spread.</summary>
        public float First = 0.6f;
        /// <summary>Times the camera punch and the controller rumble of the gun kind.</summary>
        public float Punch = 1f, Rumble = 1f;
        /// <summary>Times the reload length.</summary>
        public float Reload = 1f;
        /// <summary>Where the perfect moment of the reload starts and how wide it is (shares of the reload).</summary>
        public float PerfectAt = 0.5f, PerfectWide = 0.15f;
        /// <summary>Pitch of the reload sounds (a heavy maker sounds deeper).</summary>
        public float Pitch = 1f;
    }

    /// <summary>How one kind of crystal gun handles before the maker changes it.</summary>
    public sealed class GunKindFeel
    {
        /// <summary>Degrees the view kicks up per shot (for the beam: the most it climbs).</summary>
        public float Kick;
        /// <summary>Degrees of spread from the hip and while aiming, at rest.</summary>
        public float Hip, Aim;
        /// <summary>Degrees added at full running speed from the hip.</summary>
        public float Move;
        /// <summary>Degrees added per shot, and the most that can pile up.</summary>
        public float Bloom, BloomMax;
        /// <summary>Camera punch per shot (shake, 0 to 1).</summary>
        public float Punch;
        /// <summary>Controller motors (deep, fine) and seconds.</summary>
        public float Low, High, Seconds;
        /// <summary>Seconds of a full reload before the maker changes it.</summary>
        public float Reload;
    }

    /// <summary>
    /// How the guns handle, as plain tables and maths (engine-free, tested offline): recoil patterns, spread, first shot
    /// accuracy, punch, rumble and hit pauses per maker and per kind of crystal gun. Applied after
    /// CrystalCombatPolicy04F.Convert; the saved guns and their maker modifiers are never touched.
    /// </summary>
    public static class GunFeelRules
    {
        /// <summary>The row for guns without a maker (fixed guns).</summary>
        public const int NoMaker = 6;
        /// <summary>Rows in the maker table: the six makers and "none".</summary>
        public const int MakerRows = 7;
        /// <summary>Rows in the kind table: CrystalBehavior None to Mirrorwake, then submachine gun, rifle, shotgun and hand cannon.</summary>
        public const int KindRows = 11;
        /// <summary>Seconds without a shot after which a burst starts again from its first step.</summary>
        public const float BurstPause = 0.55f;
        /// <summary>The most one burst may leave the view above where it started, in degrees.</summary>
        public const float MaxClimb = 7f;
        /// <summary>The widest honest cone in degrees.</summary>
        public const float MaxSpread = 9f;
        /// <summary>The hit pause of a heavy single shot, in seconds.</summary>
        public const float HeavyPause = 0.03f;

        private static readonly GunMakerFeel[] Makers =
        {
            new GunMakerFeel { Name = "Saltglass", Line = "small kick, straight back to where you aimed", Up = 0.6f, Side = 0.1f, Recover = 15f, Stay = 0f, Push = 0.03f, Bloom = 0.7f, Close = 1.4f, Hip = 0.8f, Aim = 0.6f, Move = 0.9f, First = 0.35f, Punch = 0.6f, Rumble = 0.7f, Reload = 0.95f, PerfectAt = 0.46f, PerfectWide = 0.12f, Pitch = 1.16f },
            new GunMakerFeel { Name = "Brassjaw", Line = "slow heavy push up, pull it down", Up = 1.6f, Side = 0.16f, Recover = 4.8f, Stay = 0.32f, Push = 0.13f, Bloom = 1.15f, Close = 0.8f, Hip = 1.05f, Aim = 1.1f, Move = 1.2f, First = 0.6f, Punch = 1.7f, Rumble = 1.5f, Reload = 1.06f, PerfectAt = 0.58f, PerfectWide = 0.17f, Pitch = 0.78f },
            new GunMakerFeel { Name = "Veyra", Line = "soft pull with a crystal shiver", Up = 0.85f, Side = 0.3f, Recover = 8f, Stay = 0.12f, Push = 0.09f, Shiver = 0.22f, Bloom = 0.85f, Close = 1.1f, Hip = 0.9f, Aim = 0.8f, Move = 0.8f, First = 0.5f, Punch = 0.8f, Rumble = 0.9f, Reload = 1f, PerfectAt = 0.5f, PerfectWide = 0.15f, Pitch = 1.06f },
            new GunMakerFeel { Name = "Cinderline", Line = "fast zigzag that climbs, keep pulling down", Up = 0.8f, Side = 0.85f, Recover = 11f, Stay = 0.46f, Push = 0.025f, Bloom = 1.35f, Close = 1f, Hip = 1.2f, Aim = 1.25f, Move = 1f, First = 0.7f, Punch = 1.05f, Rumble = 1.15f, Reload = 0.8f, PerfectAt = 0.42f, PerfectWide = 0.14f, Pitch = 1.1f },
            new GunMakerFeel { Name = "Dunehold", Line = "steady roll to the right, lean against it", Up = 0.95f, Side = 0.9f, Recover = 6.5f, Stay = 0.2f, StaySide = 0.3f, Push = 0.08f, Bloom = 0.95f, Close = 0.9f, Hip = 1f, Aim = 0.95f, Move = 1.1f, First = 0.55f, Punch = 1.15f, Rumble = 1.2f, Reload = 1.04f, PerfectAt = 0.55f, PerfectWide = 0.16f, Pitch = 0.88f },
            new GunMakerFeel { Name = "Oddwire", Line = "a strange loop of eight kicks, always the same eight", Up = 1f, Side = 0.8f, Recover = 9f, Stay = 0.16f, Push = 0.045f, Shiver = 0.06f, Bloom = 1.05f, Close = 1.1f, Hip = 1.1f, Aim = 1f, Move = 1f, First = 0.6f, Punch = 1.1f, Rumble = 1.1f, Reload = 1f, PerfectAt = 0.34f, PerfectWide = 0.14f, Pitch = 0.98f },
            new GunMakerFeel { Name = "No maker", Line = "a plain, honest kick", Up = 1f, Side = 0.22f, Recover = 9f, Stay = 0.12f, Push = 0.05f, PerfectAt = 0.5f, PerfectWide = 0.15f }
        };

        private static readonly GunKindFeel[] Kinds =
        {
            new GunKindFeel { Kick = 0.7f, Hip = 1.8f, Aim = 0.4f, Move = 1.2f, Bloom = 0.4f, BloomMax = 2f, Punch = 0.05f, Low = 0.12f, High = 0.25f, Seconds = 0.07f, Reload = 1.4f },
            new GunKindFeel { Kick = 0.85f, Hip = 1.4f, Aim = 0.26f, Move = 1f, Bloom = 0.5f, BloomMax = 2.4f, Punch = 0.045f, Low = 0.1f, High = 0.32f, Seconds = 0.07f, Reload = 1.3f },
            new GunKindFeel { Kick = 1.3f, Hip = 0.9f, Aim = 0.16f, Move = 0.7f, Bloom = 0.05f, BloomMax = 1f, Punch = 0.02f, Low = 0.08f, High = 0.16f, Seconds = 0.12f, Reload = 1.45f },
            new GunKindFeel { Kick = 1.7f, Hip = 1.2f, Aim = 0.3f, Move = 0.9f, Bloom = 0.7f, BloomMax = 1.6f, Punch = 0.1f, Low = 0.32f, High = 0.3f, Seconds = 0.11f, Reload = 1.45f },
            new GunKindFeel { Kick = 2.8f, Hip = 1.5f, Aim = 0.35f, Move = 1.1f, Bloom = 1f, BloomMax = 2f, Punch = 0.19f, Low = 0.65f, High = 0.3f, Seconds = 0.18f, Reload = 1.5f },
            new GunKindFeel { Kick = 1.3f, Hip = 1.9f, Aim = 0.55f, Move = 1f, Bloom = 0.6f, BloomMax = 1.8f, Punch = 0.08f, Low = 0.22f, High = 0.3f, Seconds = 0.14f, Reload = 1.4f },
            new GunKindFeel { Kick = 3.2f, Hip = 2.2f, Aim = 0.06f, Move = 1.6f, Bloom = 1.4f, BloomMax = 2.4f, Punch = 0.17f, Low = 0.5f, High = 0.6f, Seconds = 0.15f, Reload = 1.5f },
            // The ordinary guns with triggers of their own (GunActionRules.FeelRow): submachine gun, rifle, shotgun, hand cannon.
            new GunKindFeel { Kick = 0.34f, Hip = 1.7f, Aim = 0.42f, Move = 1.1f, Bloom = 0.17f, BloomMax = 2.4f, Punch = 0.024f, Low = 0.08f, High = 0.26f, Seconds = 0.05f, Reload = 1.25f },
            new GunKindFeel { Kick = 0.5f, Hip = 1.5f, Aim = 0.2f, Move = 1.2f, Bloom = 0.22f, BloomMax = 2.1f, Punch = 0.036f, Low = 0.14f, High = 0.28f, Seconds = 0.06f, Reload = 1.4f },
            new GunKindFeel { Kick = 2.6f, Hip = 1.1f, Aim = 0.55f, Move = 0.8f, Bloom = 0.7f, BloomMax = 1.6f, Punch = 0.18f, Low = 0.62f, High = 0.4f, Seconds = 0.16f, Reload = 1.5f },
            new GunKindFeel { Kick = 2.7f, Hip = 1.5f, Aim = 0.12f, Move = 1.2f, Bloom = 1.1f, BloomMax = 2.2f, Punch = 0.14f, Low = 0.45f, High = 0.5f, Seconds = 0.13f, Reload = 1.45f }
        };

        private static readonly float[] LoopUp = { 1f, 0.4f, 1.5f, 0.7f, 1.1f, 0.3f, 1.6f, 0.9f };
        private static readonly float[] LoopSide = { 0f, 1f, -0.6f, 0.8f, -1f, 0.2f, -0.8f, 0.4f };

        /// <summary>The handling of a maker row (anything outside the table is "no maker").</summary>
        public static GunMakerFeel Maker(int maker) { return Makers[maker >= 0 && maker < Makers.Length ? maker : NoMaker]; }

        /// <summary>The handling of a kind of crystal gun.</summary>
        public static GunKindFeel Kind(CrystalBehavior b)
        {
            int i = (int)b;
            return Kinds[i >= 0 && i < Kinds.Length ? i : 0];
        }

        /// <summary>The maker row of a weapon (fixed guns have none).</summary>
        public static int MakerOf(WeaponDef d) { return d != null && d.Loot != null ? (int)d.Loot.Maker : NoMaker; }

        /// <summary>
        /// How strong the upward kick of shot number "shot" in a burst is (0 is the first shot): around 1, always the same
        /// for the same shot, never outside 0.2 to 1.8.
        /// </summary>
        public static float PatternUp(int maker, int shot)
        {
            int n = Mathf.Max(0, shot);
            switch (maker)
            {
                case (int)LootMaker.Brassjaw: return n == 0 ? 1.15f : 1f;
                case (int)LootMaker.Cinderline: return Mathf.Min(1.5f, 0.85f + 0.08f * n);
                case (int)LootMaker.Dunehold: return n == 0 ? 1.1f : 0.9f;
                case (int)LootMaker.Oddwire: return LoopUp[n % LoopUp.Length];
                default: return 1f;
            }
        }

        /// <summary>
        /// Which way shot number "shot" of a burst pushes sideways: -1 is full left, 1 full right. Brassjaw rocks slowly,
        /// Cinderline zigzags wider and wider, Dunehold always rolls right, Oddwire runs its loop, Veyra sways.
        /// </summary>
        public static float PatternSide(int maker, int shot)
        {
            int n = Mathf.Max(0, shot);
            switch (maker)
            {
                case (int)LootMaker.Saltglass: return n % 2 == 0 ? 0.3f : -0.3f;
                case (int)LootMaker.Brassjaw: return n % 4 < 2 ? 0.6f : -0.6f;
                case (int)LootMaker.Veyra: return Mathf.Sin(n * 0.9f) * 0.8f;
                case (int)LootMaker.Cinderline: return (n % 2 == 0 ? 1f : -1f) * Mathf.Min(1f, 0.45f + 0.12f * n);
                case (int)LootMaker.Dunehold: return Mathf.Min(1f, 0.6f + 0.15f * n);
                case (int)LootMaker.Oddwire: return LoopSide[n % LoopSide.Length];
                default: return n % 2 == 0 ? 0.5f : -0.5f;
            }
        }

        /// <summary>
        /// Degrees of kick for one shot. charged is the stronger shot of the gun; steady is how well the parts handle
        /// (WeaponDef.Handling); zoom is the view angle against a normal one, so a scope does not throw the target away.
        /// </summary>
        public static void Kick(CrystalBehavior b, int maker, int shot, bool charged, bool crouched, float steady, float zoom, out float up, out float side)
        {
            GunKindFeel k = Kind(b);
            GunMakerFeel m = Maker(maker);
            float size = k.Kick * m.Up * (charged ? 1.45f : 1f) * (crouched ? 0.82f : 1f) * Mathf.Clamp(zoom, 0.35f, 1f)
                / Mathf.Clamp(0.6f + 0.4f * steady, 0.8f, 1.25f);
            up = size * PatternUp(maker, shot);
            side = size * m.Side * PatternSide(maker, shot);
        }

        /// <summary>
        /// The one honest spread in degrees, used by the shots and by the crosshair. bloom is what the last shots added,
        /// rest is 0 right after a shot and 1 once the gun has settled (the first shot is the best one). Aiming is never
        /// wider than firing from the hip.
        /// </summary>
        public static float Spread(CrystalBehavior b, int maker, bool aiming, float speed, bool crouched, float bloom, float rest, float steady)
        {
            float hip = SpreadOf(b, maker, false, speed, crouched, bloom, rest, steady);
            return aiming ? Mathf.Min(hip, SpreadOf(b, maker, true, speed, crouched, bloom, rest, steady)) : hip;
        }

        private static float SpreadOf(CrystalBehavior b, int maker, bool aiming, float speed, bool crouched, float bloom, float rest, float steady)
        {
            GunKindFeel k = Kind(b);
            GunMakerFeel m = Maker(maker);
            float s = aiming ? k.Aim * m.Aim : k.Hip * m.Hip;
            s *= Mathf.Lerp(1f, m.First, Mathf.Clamp01(rest));
            s += Mathf.Clamp(speed / 6f, 0f, 1.3f) * k.Move * m.Move * (aiming ? 0.3f : 1f);
            s += Mathf.Clamp(bloom, 0f, k.BloomMax * 1.4f) * (aiming ? 0.45f : 1f);
            if (crouched) s *= 0.75f;
            s /= Mathf.Clamp(0.5f + 0.5f * steady, 0.8f, 1.25f);
            return Mathf.Clamp(s, 0f, MaxSpread);
        }

        /// <summary>The spread piled up after one more shot.</summary>
        public static float AddBloom(CrystalBehavior b, int maker, float bloom, bool charged)
        {
            GunKindFeel k = Kind(b);
            GunMakerFeel m = Maker(maker);
            return Mathf.Min(k.BloomMax * Mathf.Max(1f, m.Bloom), bloom + k.Bloom * m.Bloom * (charged ? 1.3f : 1f));
        }

        /// <summary>Degrees of spread that close per second: slowly between the shots of a burst, quickly after it.</summary>
        public static float BloomClose(int maker, float sinceShot)
        {
            return (sinceShot < 0.3f ? 1.3f : 5f) * Maker(maker).Close;
        }

        /// <summary>How settled the gun is: 0 right after a shot, 1 after BurstPause without one.</summary>
        public static float Rest(float sinceShot) { return Mathf.Clamp01((sinceShot - 0.2f) / (BurstPause - 0.2f)); }

        /// <summary>
        /// The beam's steady push while it burns: how strong it is after "seconds" of burning, 0 to 1. It grows over two
        /// seconds, and the shake grows with it.
        /// </summary>
        public static float BeamGrow(float seconds) { return Mathf.Clamp01(seconds / 2f); }

        /// <summary>
        /// The pause of a gun hit in seconds: only a heavy single shot (Mirrorwake, Sunderheart) that kills or strikes a
        /// weak point, never on a boss's death and never twice within half a second. Everything else is 0.
        /// </summary>
        public static float HitPause(CrystalBehavior b, bool killed, bool weakPoint, bool boss, bool reduced, float sinceLast)
        {
            if (b != CrystalBehavior.Mirrorwake && b != CrystalBehavior.Sunderheart) return 0f;
            if (!killed && !weakPoint) return 0f;
            if (killed && boss) return 0f;
            if (!(sinceLast >= 0.5f)) return 0f;
            return reduced ? HeavyPause * 0.5f : HeavyPause;
        }

        /// <summary>Pixels from the middle of the screen to the edge of the cone (for a screen height and a view angle).</summary>
        public static float ConePixels(float degrees, float height, float viewAngle)
        {
            float half = Mathf.Tan(Mathf.Clamp(viewAngle, 5f, 120f) * 0.5f * Mathf.Deg2Rad);
            return Mathf.Tan(Mathf.Clamp(degrees, 0f, 30f) * Mathf.Deg2Rad) / half * height * 0.5f;
        }
    }
}
