using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a crystal power is for.</summary>
    public enum PowerKind
    {
        /// <summary>Quick and cheap, for every few seconds.</summary>
        Fast,
        /// <summary>Slow and expensive, for a crowd.</summary>
        Heavy,
        /// <summary>Moves Malik.</summary>
        Move,
        /// <summary>Keeps Malik alive or unseen.</summary>
        Guard,
        /// <summary>Helps outside the fight itself.</summary>
        Help
    }

    /// <summary>The learned ranks of the Crystal skill tree, read once per cast and handed to the rules.</summary>
    public struct CrystalRanks
    {
        public int EmberHeart, TwinSuns, HotQuartz, LongFire, SecondSky;
        public int StormHeart, ForkedLance, LiveWire, LongCall, DoubleStep;
        public int VoidHeart, FourthShard, ShortNight, DeepWell, EventEdge;
        public int GlassHeart, FineEdge, ClearWater, TallGarden, Through;
    }

    /// <summary>What the game knows when it decides which powers are open.</summary>
    public struct PowerUnlockFacts
    {
        public bool FreeRoam;
        /// <summary>Story missions passed (the prologue is the first).</summary>
        public int Story;
        /// <summary>Spell Stones found.</summary>
        public int Stones;
        /// <summary>An older power of the family is already known.</summary>
        public bool KnowsStorm, KnowsVoid, KnowsGlass;
    }

    /// <summary>
    /// The numbers and shapes of the crystal powers, free of the engine: which family each power belongs to, what the five
    /// newer ones do (Cinderfall, Volt Dash, Null Dart, Glass Needles, Shardfall Garden), what the Crystal skill tree
    /// changes, and when each opens. Damage here is before Abilities.PowerScale.
    /// </summary>
    public static class CrystalPowerRules
    {
        // Places in Abilities.Spells. That order is the save order: only ever append.
        public const int EmberChain = 0, QuartzWard = 1, MirageStep = 2, StaticLance = 3, GravityWell = 4, GlassSight = 5;
        public const int CanalMend = 6, RocCall = 7, GhostFrequency = 8, DriveSigil = 9, Sunbolt = 10, ShardGaze = 11;
        public const int Cinderfall = 12, VoltDash = 13, NullDart = 14, GlassNeedles = 15, ShardfallGarden = 16;
        /// <summary>The first of the newer powers.</summary>
        public const int First = Cinderfall;
        public const int Count = 17;

        private static readonly WarFamily[] Families =
        {
            WarFamily.Ember, WarFamily.Ember, WarFamily.Void, WarFamily.Storm, WarFamily.Void, WarFamily.Glass,
            WarFamily.Glass, WarFamily.Storm, WarFamily.Void, WarFamily.Storm, WarFamily.Ember, WarFamily.Ember,
            WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass, WarFamily.Glass
        };

        private static readonly PowerKind[] Kinds =
        {
            PowerKind.Fast, PowerKind.Guard, PowerKind.Move, PowerKind.Fast, PowerKind.Heavy, PowerKind.Help,
            PowerKind.Guard, PowerKind.Heavy, PowerKind.Guard, PowerKind.Help, PowerKind.Fast, PowerKind.Fast,
            PowerKind.Heavy, PowerKind.Move, PowerKind.Fast, PowerKind.Fast, PowerKind.Heavy
        };

        /// <summary>The crystal family of a power.</summary>
        public static WarFamily FamilyOf(int index)
        {
            return index >= 0 && index < Families.Length ? Families[index] : WarFamily.Ember;
        }

        /// <summary>What a power is for.</summary>
        public static PowerKind KindOf(int index)
        {
            return index >= 0 && index < Kinds.Length ? Kinds[index] : PowerKind.Help;
        }

        /// <summary>The family name the look helpers use.</summary>
        public static string Key(WarFamily f)
        {
            return f == WarFamily.Ember ? "ember" : f == WarFamily.Storm ? "storm" : f == WarFamily.Void ? "void" : "glass";
        }

        /// <summary>The family name for the player.</summary>
        public static string FamilyName(WarFamily f)
        {
            return f == WarFamily.Ember ? "Ember" : f == WarFamily.Storm ? "Storm" : f == WarFamily.Void ? "Void" : "Glass";
        }

        /// <summary>What a power is for, in one word.</summary>
        public static string KindName(PowerKind k)
        {
            return k == PowerKind.Fast ? "fast" : k == PowerKind.Heavy ? "heavy" : k == PowerKind.Move ? "movement" : k == PowerKind.Guard ? "defence" : "helper";
        }

        // ------------------------------------------------------------------ Cinderfall

        public const float CinderRange = 35f, CinderWarn = 0.7f, CinderRadius = 6.5f, CinderCore = 2.2f, CinderDamage = 200f;
        /// <summary>Share of the impact left at the edge of the ring.</summary>
        public const float CinderRim = 0.4f;
        public const float FireRadius = 4.4f, FireSeconds = 4f, FireTick = 0.5f, FireDamage = 9f;
        /// <summary>The second ring of the Second Sky skill: later and smaller.</summary>
        public const float SecondDelay = 0.9f, SecondShare = 0.55f, SecondRadius = 4.6f;

        /// <summary>Impact damage at a distance from the middle: full in the core, less to the rim, nothing outside.</summary>
        public static float CinderImpact(float distance, float radius, float damage)
        {
            if (distance > radius) return 0f;
            return damage * Mathf.Lerp(1f, CinderRim, Mathf.InverseLerp(Mathf.Min(CinderCore, radius * 0.5f), radius, distance));
        }

        /// <summary>How fast a normal enemy is thrown outward, and up, by the impact.</summary>
        public static Vector3 CinderPush(Vector3 fromCentre, float radius)
        {
            fromCentre.y = 0f;
            float d = fromCentre.magnitude;
            Vector3 dir = d > 0.05f ? fromCentre / d : Vector3.forward;
            float k = 1f - 0.5f * Mathf.Clamp01(d / Mathf.Max(0.1f, radius));
            return dir * (8f * k) + Vector3.up * (4.5f * k);
        }

        public static float FireTime(CrystalRanks r) { return FireSeconds + 2f * r.LongFire; }
        public static float FireReach(CrystalRanks r) { return FireRadius * (1f + 0.15f * r.LongFire); }

        // ------------------------------------------------------------------ Volt Dash

        public const float DashRange = 12f, DashMin = 1.5f, DashSeconds = 0.11f, DashHalfWidth = 1.1f, DashDamage = 45f;
        public const float DashRingRadius = 3.5f, DashRingDamage = 20f;
        /// <summary>Time in which the second dash of the Double Step skill can follow the first.</summary>
        public const float DashAgain = 0.18f;
        public const float WireEnergy = 3f;
        public const int WireMost = 5;

        public static float DashReach(CrystalRanks r) { return DashRange + 4f * r.LiveWire; }

        /// <summary>Energy the Live Wire skill gives back for the foes on the line.</summary>
        public static float DashRefund(CrystalRanks r, int foes) { return r.LiveWire > 0 ? WireEnergy * Mathf.Min(foes, WireMost) : 0f; }

        /// <summary>Way done (0 to 1) after a part of the dash time: fast at once, soft at the end.</summary>
        public static float DashEase(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        /// <summary>
        /// True when a body at rel (feet, seen from the start of a line) stands in a flat lane of a length and half width.
        /// Bodies up to low below and high above the start count.
        /// </summary>
        public static bool InLane(Vector3 rel, Vector3 dir, float length, float halfWidth, float body, float low, float high)
        {
            if (rel.y < -low || rel.y > high) return false;
            float along = rel.x * dir.x + rel.z * dir.z;
            if (along < -body || along > length + body) return false;
            float sx = rel.x - dir.x * along, sz = rel.z - dir.z * along;
            float reach = halfWidth + body;
            return sx * sx + sz * sz <= reach * reach;
        }

        // ------------------------------------------------------------------ Null Dart

        public const int Darts = 3;
        public const float DartDamage = 22f, DartSpeed = 36f, DartRange = 45f, DartGap = 0.085f, DartTurn = 200f, DartFindAngle = 14f;
        public const float DartTug = 1.5f, DartRefund = 2f;

        public static int DartCount(CrystalRanks r) { return Darts + r.FourthShard; }

        /// <summary>How far the last dart pulls a normal enemy toward Malik, never closer than 1.6 m.</summary>
        public static float TugDistance(CrystalRanks r, float distance)
        {
            float want = r.EventEdge > 0 ? DartTug * 2.4f : DartTug;
            return Mathf.Clamp(distance - 1.6f, 0f, want);
        }

        /// <summary>Turns a flight direction toward another by at most a number of radians.</summary>
        public static Vector3 Steer(Vector3 dir, Vector3 want, float most)
        {
            Vector3 a = dir.normalized, b = want.normalized;
            if (b.sqrMagnitude < 0.5f) return a;
            float dot = Mathf.Clamp(Vector3.Dot(a, b), -1f, 1f), angle = Mathf.Acos(dot);
            if (angle <= most) return b;
            Vector3 side = b - a * dot;
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(a, Mathf.Abs(a.y) < 0.9f ? Vector3.up : Vector3.right);
            return a * Mathf.Cos(most) + side.normalized * Mathf.Sin(most);
        }

        // ------------------------------------------------------------------ Glass Needles

        public const int Needles = 5;
        public const float NeedleDamage = 15f, NeedleSpeed = 62f, NeedleRange = 26f, NeedleFan = 16f, NeedleClose = 4f, NeedleFar = 22f;
        /// <summary>Needles in one body that leave the mark.</summary>
        public const int NeedleMark = 2;

        public static int NeedleCount(CrystalRanks r) { return Needles + r.FineEdge; }

        /// <summary>Damage of one needle after a flight: half as much again up close, a little over half far away.</summary>
        public static float NeedleHit(float travelled)
        {
            return NeedleDamage * Mathf.Lerp(1.5f, 0.6f, Mathf.InverseLerp(NeedleClose, NeedleFar, travelled));
        }

        /// <summary>Direction of one of count shots spread level over a number of degrees around dir.</summary>
        public static Vector3 Fan(Vector3 dir, int i, int count, float degrees)
        {
            float a = count < 2 ? 0f : (i / (count - 1f) - 0.5f) * degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(dir.x * c + dir.z * s, dir.y, dir.z * c - dir.x * s).normalized;
        }

        // ------------------------------------------------------------------ Shardfall Garden

        public const float GardenStart = 1.8f, GardenLength = 14f, GardenGap = 1.2f, GardenDelay = 0.05f, GardenHalfWidth = 1.3f, GardenDamage = 110f;

        public static float GardenReach(CrystalRanks r) { return GardenLength + 3f * r.TallGarden; }
        public static float GardenHit(CrystalRanks r) { return GardenDamage * (1f + 0.15f * r.TallGarden); }

        /// <summary>How many blades stand on the line.</summary>
        public static int Blades(float reach) { return 1 + Mathf.Max(0, Mathf.FloorToInt((reach - GardenStart) / GardenGap + 0.001f)); }

        /// <summary>Distance of a blade from Malik.</summary>
        public static float BladeAt(int i) { return GardenStart + i * GardenGap; }

        /// <summary>Seconds after the cast when a blade breaks out.</summary>
        public static float BladeTime(int i) { return 0.08f + i * GardenDelay; }

        // ------------------------------------------------------------------ the Crystal tree on every power

        /// <summary>Damage factor from the family's own skill (6 percent for each rank).</summary>
        public static float FamilyDamage(WarFamily f, CrystalRanks r)
        {
            int rank = f == WarFamily.Ember ? r.EmberHeart : f == WarFamily.Storm ? r.StormHeart : f == WarFamily.Void ? r.VoidHeart : r.GlassHeart;
            return 1f + 0.06f * rank;
        }

        /// <summary>Energy a power costs after the Crystal tree.</summary>
        public static float Cost(int index, float usual, CrystalRanks r)
        {
            switch (index)
            {
                case MirageStep: return usual * (r.ShortNight > 0 ? 0.75f : 1f);
                case CanalMend: return usual * (r.ClearWater > 0 ? 0.75f : 1f);
                case RocCall: return usual * (1f - 0.15f * r.LongCall);
                default: return usual;
            }
        }

        /// <summary>Seconds a power recharges after the Crystal tree.</summary>
        public static float Cooldown(int index, float usual, CrystalRanks r)
        {
            switch (index)
            {
                case EmberChain:
                case Sunbolt: return usual * (1f - 0.2f * r.TwinSuns);
                case MirageStep: return usual - (r.ShortNight > 0 ? 1f : 0f);
                case GravityWell: return usual * (1f - 0.15f * r.DeepWell);
                case CanalMend: return usual - (r.ClearWater > 0 ? 4f : 0f);
                case RocCall: return usual * (1f - 0.2f * r.LongCall);
                default: return usual;
            }
        }

        /// <summary>Quartz Ward with Hot Quartz: heat around Malik, twice a second.</summary>
        public const float WardHeatRadius = 4f, WardHeatTick = 0.5f, WardHeatDamage = 10f;
        /// <summary>Brass Gravity Well with Deep Well: the crush after the pull, per rank.</summary>
        public const float CrushDelay = 0.8f, CrushDamage = 25f, CrushRadius = 7f;
        /// <summary>Static Lance with Forked Lance: how far a fork jumps and what it keeps of the lance.</summary>
        public const float ForkRadius = 9f, ForkShare = 0.6f;

        // ------------------------------------------------------------------ when they open

        /// <summary>True when one of the five newer powers is open. Everything a save already holds counts, so old saves get them too.</summary>
        public static bool Open(int index, PowerUnlockFacts f)
        {
            if (f.FreeRoam) return index >= First && index < Count;
            switch (index)
            {
                case GlassNeedles: return f.Story >= 1 || f.KnowsGlass;
                case VoltDash: return f.Story >= 2 || f.KnowsStorm;
                case NullDart: return f.Story >= 3 || f.KnowsVoid;
                case Cinderfall: return f.Story >= 4 || f.Stones >= 2;
                case ShardfallGarden: return f.Story >= 5 || f.Stones >= 3;
                default: return false;
            }
        }

        /// <summary>How to get a power, in one short sentence.</summary>
        public static string HowToGet(int index)
        {
            switch (index)
            {
                case Sunbolt: return "The first mission gives it to you.";
                case ShardGaze: return "Comes with the Super Leap after the first mission.";
                case GlassNeedles: return "Finish the first mission or find a Glass power.";
                case VoltDash: return "Finish 2 story missions or find a Storm power.";
                case NullDart: return "Finish 3 story missions or find a Void power.";
                case Cinderfall: return "Finish 4 story missions or find 2 Spell Stones.";
                case ShardfallGarden: return "Finish 5 story missions or find 3 Spell Stones.";
                default: return "Find its Spell Stone in the city.";
            }
        }
    }
}
