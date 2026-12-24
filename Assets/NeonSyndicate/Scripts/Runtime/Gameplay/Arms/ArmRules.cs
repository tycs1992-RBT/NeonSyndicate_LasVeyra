using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The forms of Malik's two crystal gauntlets. The first four come with the story, in the order he earns them; the others
    /// are won at the Proving Ring, from bosses and captains and at the Forge. The family is the number modulo four.
    /// </summary>
    public enum ArmKind
    {
        /// <summary>A long burning blade.</summary>
        Ember = 0,
        /// <summary>A crown of prisms that throws lightning.</summary>
        Storm = 1,
        /// <summary>A huge heavy fist.</summary>
        Void = 2,
        /// <summary>A curved shield of clear ice.</summary>
        Glass = 3,
        /// <summary>Three burning claws on the hand.</summary>
        EmberClaws = 4,
        /// <summary>A long chain of charged prisms.</summary>
        StormWhip = 5,
        /// <summary>A great curved blade of black crystal.</summary>
        VoidScythe = 6,
        /// <summary>A bow of ice whose string is light.</summary>
        GlassBow = 7,
        /// <summary>A huge hammer of burning rock.</summary>
        EmberMaul = 8,
        /// <summary>A long spear that comes back when thrown.</summary>
        StormSpear = 9,
        /// <summary>An anchor hook on a chain.</summary>
        VoidHook = 10,
        /// <summary>Two folding fans of mirror glass.</summary>
        GlassFans = 11
    }

    /// <summary>One slash of the Ember blade: the swing, its timing (parts of the whole), its reach and what it does.</summary>
    public struct ArmSlash
    {
        /// <summary>The swing the pose solver plays.</summary>
        public MeleeAnim Anim;
        /// <summary>Length of the whole swing, and when the cut starts and how long it lasts as parts of it.</summary>
        public float Seconds, Windup, Active;
        /// <summary>Reach in metres, half the width of the arc in degrees, damage and stagger.</summary>
        public float Range, Arc, Damage, Poise;
    }

    /// <summary>
    /// Every number and table of the four arm weapons, free of the engine so it can be tested: when they are earned, what they
    /// cost, how a charge grows, what the shield stops, and how the crystal grows out of the bracer.
    /// </summary>
    public static class ArmRules
    {
        /// <summary>How many arm weapons there are.</summary>
        public const int Count = 4;
        /// <summary>Holding the button this long opens the wheel while the arm is folded, and a little longer while a blade or fist is out.</summary>
        public const float WheelHold = 0.25f, WheelHoldOut = 0.45f;
        /// <summary>The arm folds back this many seconds after its last use.</summary>
        public const float StayOut = 4f;
        /// <summary>Seconds to grow and to fold.</summary>
        public const float GrowSeconds = 0.25f, FoldSeconds = 0.35f;
        /// <summary>Seconds after a slash in which the next one still belongs to the same combo.</summary>
        public const float ComboWindow = 0.8f;
        /// <summary>Seconds for a full charge of the cannon, the shortest press that counts as charging, and the reach of its bolt.</summary>
        public const float FullCharge = 1.2f, ChargeFrom = 0.22f, BoltRange = 60f, JumpRange = 9f;
        /// <summary>The punch: longest lunge, how far it looks for somebody to hit, and the time in which a second tap slams.</summary>
        public const float LungeLength = 5f, LungeLook = 7.5f, SlamWindow = 1f, SlamRadius = 6f;
        /// <summary>Damage of the punch, of a wall behind the target, and of the slam.</summary>
        public const float PunchDamage = 62f, WallDamage = 36f, SlamDamage = 40f, WallSeconds = 1.1f;
        /// <summary>The shield: seconds in which a hit is thrown back, half the angle it covers, and how much it can take.</summary>
        public const float ParrySeconds = 0.25f, ShieldAngle = 75f, ShieldStrength = 260f;
        /// <summary>Crystal energy a raised shield uses per second, and the shortest time it stays up after a tap.</summary>
        public const float GuardDrain = 3f, ShortestGuard = 0.45f;
        /// <summary>The thrown pane: speed, how far it flies, how wide it cuts and its damage on each way.</summary>
        public const float DiscSpeed = 25f, DiscRange = 17f, DiscWidth = 1.0f, DiscDamage = 34f;
        /// <summary>The fire wave of the last slash: how far, how fast, how wide and its damage.</summary>
        public const float WaveRange = 14f, WaveSpeed = 24f, WaveWidth = 1.3f, WaveDamage = 38f;

        /// <summary>The names the player reads.</summary>
        public static readonly string[] Names = { "Ember blade", "Storm cannon", "Void fist", "Glass shield" };

        /// <summary>One line for the wheel.</summary>
        public static readonly string[] Blurbs =
        {
            "Tap three times: left, right, overhead.",
            "Tap: small bolt. Hold: a big one that jumps.",
            "Tap: lunge punch. Tap again: ground slam.",
            "Hold: stop everything in front. Let go: throw it."
        };

        /// <summary>The short text of the move card.</summary>
        public static readonly string[] Lessons =
        {
            "Tap to grow a burning blade and slash. Tap again for the next cut. The third one throws fire.",
            "Tap for a quick bolt. While the cannon is out, hold to charge and let go. A full bolt jumps to three more enemies.",
            "Tap to punch forward and throw enemies into walls. Tap again at once to slam the ground and pull them in.",
            "Tap to raise the shield for a moment and throw its front pane. While it is out, hold to stay behind it. A hit in the first moment flies back."
        };

        /// <summary>The three slashes: left, right, overhead.</summary>
        public static readonly ArmSlash[] Slashes =
        {
            new ArmSlash { Anim = MeleeAnim.SlashRight, Seconds = 0.42f, Windup = 0.28f, Active = 0.26f, Range = 2.9f, Arc = 80f, Damage = 46f, Poise = 45f },
            new ArmSlash { Anim = MeleeAnim.SlashLeft, Seconds = 0.42f, Windup = 0.28f, Active = 0.26f, Range = 2.9f, Arc = 80f, Damage = 50f, Poise = 45f },
            new ArmSlash { Anim = MeleeAnim.Overhead, Seconds = 0.58f, Windup = 0.38f, Active = 0.18f, Range = 3.3f, Arc = 48f, Damage = 78f, Poise = 90f }
        };

        private static readonly string[] Families = { "ember", "storm", "void", "glass" };
        private static readonly ResonanceState[] Marks = { ResonanceState.Kindled, ResonanceState.Stormlit, ResonanceState.Unmoored, ResonanceState.Glassbound };

        /// <summary>The crystal family a weapon is made of.</summary>
        public static string Family(ArmKind k) { return Families[(int)k % 4]; }

        /// <summary>The mark it leaves, so a gun can burst it.</summary>
        public static ResonanceState Mark(ArmKind k) { return Marks[(int)k % 4]; }

        /// <summary>The four story forms, one after another: the blade from the very first minute, then one more after each story mission. Free Roam has all four.</summary>
        public static bool Unlocked(ArmKind k, int storyDone, bool freeRoam) { return (int)k < Count && (freeRoam || storyDone >= (int)k); }

        /// <summary>How many of the four are there now.</summary>
        public static int Owned(int storyDone, bool freeRoam) { return freeRoam ? Count : Mathf.Clamp(storyDone + 1, 0, Count); }

        /// <summary>Crystal energy for one use. Follow means the next slash of a combo or the slam after a punch.</summary>
        public static float Cost(ArmKind k, float charge, bool follow)
        {
            switch (k)
            {
                case ArmKind.Ember: return follow ? 0f : 7f;
                case ArmKind.Storm: return Mathf.Lerp(4f, 16f, Mathf.Clamp01(charge));
                case ArmKind.Void: return follow ? 6f : 9f;
                default: return 6f;
            }
        }

        /// <summary>Seconds before it can be used again.</summary>
        public static float Cooldown(ArmKind k, float charge)
        {
            switch (k)
            {
                case ArmKind.Ember: return 1.2f;
                case ArmKind.Storm: return Mathf.Lerp(0.40f, 1.8f, Mathf.Clamp01(charge));
                case ArmKind.Void: return 2.2f;
                default: return 1.8f;
            }
        }

        /// <summary>How full the cannon is after the button was held this long. A quick tap stays at 0.</summary>
        public static float Charge(float held) { return held < ChargeFrom ? 0f : Mathf.Clamp01((held - ChargeFrom) / (FullCharge - ChargeFrom)); }

        /// <summary>Damage of a bolt.</summary>
        public static float BoltDamage(float charge) { return Mathf.Lerp(22f, 96f, Mathf.Pow(Mathf.Clamp01(charge), 1.25f)); }

        /// <summary>How many more enemies a bolt jumps to.</summary>
        public static int Jumps(float charge) { return charge < 0.2f ? 0 : charge < 0.6f ? 2 : 3; }

        /// <summary>Damage of a jump (0 is the first one): each is weaker than the one before.</summary>
        public static float JumpDamage(float charge, int jump) { return BoltDamage(charge) * 0.62f * Mathf.Pow(0.8f, jump); }

        /// <summary>How far the punch carries him: up to arm's length of the target, or most of the way when nobody is there.</summary>
        public static float Lunge(float distance, bool target) { return target ? Mathf.Clamp(distance - 1.15f, 0f, LungeLength) : LungeLength * 0.8f; }

        /// <summary>The push that brings somebody to the middle of the slam.</summary>
        public static Vector3 Pull(Vector3 centre, Vector3 at)
        {
            Vector3 d = centre - at;
            d.y = 0f;
            float far = d.magnitude;
            return far < 0.4f ? Vector3.up * 2f : d / far * Mathf.Clamp(far * 2.1f, 1.5f, 9f) + Vector3.up * 2.4f;
        }

        /// <summary>True when a hit that flies along this way comes from the front of somebody who looks forward.</summary>
        public static bool Frontal(Vector3 forward, Vector3 hitDirection)
        {
            Vector3 a = new Vector3(forward.x, 0f, forward.z), b = new Vector3(-hitDirection.x, 0f, -hitDirection.z);
            if (a.sqrMagnitude < 0.0001f || b.sqrMagnitude < 0.0001f) return true;
            return Vector3.Dot(a.normalized, b.normalized) >= Mathf.Cos(ShieldAngle * Mathf.Deg2Rad);
        }

        /// <summary>
        /// The part of a hit from the front that still gets past the shield. A blow nobody can block keeps half its force, and
        /// falls and cars are not stopped at all.
        /// </summary>
        public static float PastShield(DamageType type, bool unblockable)
        {
            float past = PastShield(type);
            return unblockable ? Mathf.Max(0.5f, past) : past;
        }

        private static float PastShield(DamageType type)
        {
            switch (type)
            {
                case DamageType.Bullet:
                case DamageType.Melee: return 0f;
                case DamageType.Power: return 0.2f;
                case DamageType.Explosion: return 0.35f;
                case DamageType.Fire: return 0.4f;
                default: return 1f;
            }
        }

        /// <summary>What a thrown back hit does to the one who made it.</summary>
        public static float Reflect(float amount) { return Mathf.Clamp(amount * 2.5f, 45f, 260f); }

        /// <summary>How cracked the shield looks, 0 whole to 1 about to break.</summary>
        public static float Cracks(float taken) { return Mathf.Clamp01(taken / ShieldStrength); }

        /// <summary>The quarter of the wheel a stick or mouse points at: up, right, down, left. Inside the dead zone the old pick stays.</summary>
        public static int Pick(float x, float y, float dead, int now)
        {
            if (x * x + y * y < dead * dead) return now;
            float turn = Mathf.Repeat(Mathf.Atan2(x, y) * Mathf.Rad2Deg, 360f);
            return Mathf.RoundToInt(turn / 90f) % Count;
        }

        /// <summary>
        /// How big one piece is while the arm grows. Growth runs from 0 (folded) to 1 (out); every piece has its own start and end
        /// in it, overshoots a little and settles.
        /// </summary>
        public static float Piece(float growth, float from, float to)
        {
            float t = Mathf.Clamp01((growth - from) / Mathf.Max(0.01f, to - from));
            if (t <= 0f) return 0f;
            float u = t - 1f;
            return 1f + 2.2f * u * u * u + 1.2f * u * u;
        }
    }
}
