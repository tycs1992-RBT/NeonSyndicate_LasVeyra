using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How much show a beaten enemy gets when it turns to crystal and breaks. Auto lets the rules choose; Full freezes a
    /// crystal copy of the body, Quick turns the body itself to stone for a blink, Pop only throws a few pieces.
    /// </summary>
    public enum ShatterTier { Auto, Full, Quick, Pop }

    /// <summary>
    /// The plain rules behind breaking crystal bodies: which tier a fall gets, how many pieces fly, how a piece of each
    /// family leaves the body and lands, how the stump rises and sinks, and how many sounds may start. No engine calls.
    /// Ember breaks upward, Storm outward and flat, Void straight down, Glass tips over and slides.
    /// </summary>
    public static class ShatterRules
    {
        /// <summary>How many bodies may be frozen as a crystal copy at once (fewer with calmer effects).</summary>
        public const int FullCap = 6, FullCapCalm = 3;

        /// <summary>More falls than this within the last second, and every further one only pops.</summary>
        public const int PopCrowd = 20, PopCrowdCalm = 12;

        /// <summary>Beyond this many metres from the player a fall only pops.</summary>
        public const float PopMetres = 25f;

        /// <summary>The most loose pieces alive at once, the triangles of one piece, the most stumps and crystals of a stump.</summary>
        public const int ShardCap = 600, ShardTriangles = 12, StumpCap = 24, StumpCrystals = 6;

        /// <summary>
        /// The times of a full break: crystal creeps over the body from the hit, the statue holds one breath, then it
        /// breaks. A quick body has no hold.
        /// </summary>
        public const float TurnSeconds = 0.22f, HoldSeconds = 0.12f;

        /// <summary>A body breaks into this many pieces cut from its own outline; each piece has this many triangles.</summary>
        public const int PiecesMin = 14, PiecesMax = 24, PieceTriangles = 20;

        /// <summary>The most cut pieces alive at once, and the most triangles and draw calls one full break may cost.</summary>
        public const int CutCap = 192, FullTriangleBudget = 2500, DrawCallBudget = 4;

        /// <summary>Crystals that stand off a turning body (needles on shoulders and arms for Storm, none for Void).</summary>
        public const int SproutsMax = 14;

        /// <summary>Void pieces are pulled to the middle of the body within this time, shrink to this share and drop as grit.</summary>
        public const float InwardSeconds = 0.20f, InwardShrink = 0.3f;

        /// <summary>The most crystals on their way to the gauntlet at once.</summary>
        public const int GemCap = 48;

        /// <summary>At most this many shatter sounds may start within the window.</summary>
        public const int VoiceCap = 4;

        /// <summary>The window of the sound limit in seconds.</summary>
        public const float VoiceWindow = 0.1f;

        /// <summary>How long a quick body stands as stone before it breaks.</summary>
        public const float QuickStoneSeconds = 0.15f;

        /// <summary>A Void body shrinks to this share of its size, within this many seconds, right before it breaks.</summary>
        public const float VoidShrink = 0.7f, VoidShrinkSeconds = 0.08f;

        /// <summary>A stump comes out of the ground, stays, and sinks.</summary>
        public const float StumpRiseSeconds = 0.22f, StumpSeconds = 8f, StumpSinkSeconds = 1f;

        /// <summary>A crystal for the gauntlet arcs out, waits, and flies home.</summary>
        public const float GemOutSeconds = 0.35f, GemWaitSeconds = 0.4f, GemHomeSeconds = 0.3f;

        /// <summary>
        /// The tier of a fall. Rank 0 is an ordinary fighter, 1 an elite, 2 a captain. Far away or in a crowd that breaks
        /// faster than the eye can follow it only pops. Elites and captains get the full show while a copy is free, and so
        /// does anybody who falls alone (nothing else broke within the last second: a duel, or the last one standing).
        /// </summary>
        public static ShatterTier Tier(int rank, float metres, int fullBusy, int brokenLastSecond, bool calm)
        {
            if (metres > PopMetres) return ShatterTier.Pop;
            if (brokenLastSecond > (calm ? PopCrowdCalm : PopCrowd)) return ShatterTier.Pop;
            bool free = fullBusy < (calm ? FullCapCalm : FullCap);
            if (free && (rank >= 1 || brokenLastSecond <= 0)) return ShatterTier.Full;
            return ShatterTier.Quick;
        }

        /// <summary>The rank a body size stands for (the crews use 1 for ordinary, 1.2 for elite, 1.5 for a captain).</summary>
        public static int RankOf(float size)
        {
            return size >= 1.4f ? 2 : size >= 1.15f ? 1 : 0;
        }

        /// <summary>
        /// How many small loose pieces a fall throws beside the pieces cut from the body: 16 crumbs for a full break
        /// (the cut pieces carry the show), 12 for a quick one, 6 for a pop, half of it with calmer effects.
        /// </summary>
        public static int Shards(ShatterTier tier, bool calm)
        {
            int n = tier == ShatterTier.Pop ? 6 : tier == ShatterTier.Quick ? 12 : 16;
            return calm ? n / 2 : n;
        }

        /// <summary>
        /// How many pieces a full break cuts out of the body: 16 for an ordinary fighter, 20 for an elite, 24 for a
        /// captain, 14 with calmer effects. Glass breaks into fewer, larger panes (14 to 17).
        /// </summary>
        public static int Pieces(WarFamily f, float size, bool calm)
        {
            int n = calm ? PiecesMin : 16 + 4 * RankOf(size);
            if (f == WarFamily.Glass) n = PiecesMin + (n - PiecesMin) / 3;
            return Mathf.Clamp(n, PiecesMin, PiecesMax);
        }

        /// <summary>How many crystals stand off a turning body of a family.</summary>
        public static int Sprouts(WarFamily f, bool calm)
        {
            int n = f == WarFamily.Storm ? SproutsMax : f == WarFamily.Void ? 0 : f == WarFamily.Ember ? 5 : 4;
            return calm ? n / 2 : n;
        }

        /// <summary>
        /// The most triangles one full break draws beside the body itself: the cut pieces, the crumbs, the crystals
        /// that stood off the body and the stump.
        /// </summary>
        public static int FullTriangles(WarFamily f, float size, bool calm)
        {
            return Pieces(f, size, calm) * PieceTriangles + (Shards(ShatterTier.Full, calm) + Sprouts(f, calm) + StumpCrystals + 3) * ShardTriangles;
        }

        /// <summary>The seconds from the last hit to the break: turn and hold for a full one, a blink for a quick one, none for a pop.</summary>
        public static float BreakSeconds(ShatterTier tier)
        {
            return tier == ShatterTier.Pop ? 0f : tier == ShatterTier.Quick ? QuickStoneSeconds : TurnSeconds + HoldSeconds;
        }

        /// <summary>How far crystal has crept over the body (0 at the hit, 1 everywhere): fast at first, then slower.</summary>
        public static float Front(float age)
        {
            float t = Mathf.Clamp01(age / TurnSeconds);
            return 1f - (1f - t) * (1f - t);
        }

        /// <summary>How many blades the stump has: 3 to 6, more for a bigger body. A Storm bush always has at least 5.</summary>
        public static int StumpCount(float size, float roll)
        {
            int n = 3 + (int)(Mathf.Clamp01(roll) * 2.999f) + (size >= 1.4f ? 1 : 0);
            return Mathf.Clamp(n, 3, StumpCrystals);
        }

        /// <summary>The same for a family: Storm grows a bush of five or six needles.</summary>
        public static int StumpCount(WarFamily f, float size, float roll)
        {
            int n = StumpCount(size, roll);
            return f == WarFamily.Storm ? Mathf.Max(n, StumpCrystals - 1) : n;
        }

        /// <summary>
        /// How long blade k of a stump is as a share of the tallest (blade 0 is 1): every blade is shorter than the one
        /// before, down to about a third, so no two are alike.
        /// </summary>
        public static float StumpBlade(int k, int count, float roll)
        {
            if (k <= 0) return 1f;
            float step = 0.62f / Mathf.Max(1, count - 1);
            return Mathf.Clamp(1f - step * (k - 0.35f + 0.5f * Mathf.Clamp01(roll)), 0.3f, 0.95f);
        }

        /// <summary>
        /// The light left in a stump at this age: 1 while it rises, going out evenly until it stands dark when it sinks.
        /// The shader lets the light leave from the top down.
        /// </summary>
        public static float StumpGlow(float age)
        {
            return Mathf.Clamp01(1f - (age - StumpRiseSeconds) / (StumpSeconds - StumpRiseSeconds - 0.5f));
        }

        /// <summary>The light left in a loose Ember piece: it leaves the body glowing and cools to black before it is gone.</summary>
        public static float Cool(float age, float life)
        {
            if (life <= 0.0001f) return 0f;
            float t = Mathf.Clamp01(age / (life * 0.8f));
            return (1f - t) * (1f - t);
        }

        /// <summary>
        /// Where a Void piece is on its way inward at this age, as the share of the way from its place to the middle
        /// of the body, and its size. False when it has arrived and drops as grit.
        /// </summary>
        public static bool Inward(float age, out float share, out float size)
        {
            float t = Mathf.Clamp01(age / InwardSeconds);
            share = 0.88f * t * t;
            size = Mathf.Lerp(1f, InwardShrink, t);
            return age < InwardSeconds;
        }

        /// <summary>How tall the tallest crystal of a stump is in metres: 0.3 to 0.5.</summary>
        public static float StumpHeight(float size, float roll)
        {
            return Mathf.Clamp(0.3f + 0.1f * Mathf.Clamp01(roll) + 0.2f * (size - 1f), 0.3f, 0.5f);
        }

        /// <summary>How many crystals fly to the gauntlet: 1 to 3.</summary>
        public static int Gems(ShatterTier tier, float roll)
        {
            if (tier == ShatterTier.Pop) return 1;
            int n = (tier == ShatterTier.Full ? 2 : 1) + (roll > 0.5f ? 1 : 0);
            return Mathf.Clamp(n, 1, 3);
        }

        /// <summary>The pitch of the chime of the n-th crystal that arrives from one fall: each one higher.</summary>
        public static float ChimePitch(int n)
        {
            return 1.25f + 0.2f * Mathf.Clamp(n, 0, 4);
        }

        /// <summary>How many of these moments lie within the window before now.</summary>
        public static int Recent(float[] times, float now, float window)
        {
            int n = 0;
            if (times == null) return 0;
            for (int i = 0; i < times.Length; i++) if (times[i] <= now && now - times[i] < window) n++;
            return n;
        }

        /// <summary>
        /// Writes now over the oldest moment of the list and gives true, unless the whole list lies within the window
        /// (then nothing is written and the answer is false). A list of four with a window of 0.1 s allows four sounds
        /// in a tenth of a second.
        /// </summary>
        public static bool Allow(float[] times, float now, float window)
        {
            if (times == null || times.Length == 0) return true;
            int oldest = 0;
            for (int i = 0; i < times.Length; i++)
            {
                if (times[i] > now) times[i] = now - window;
                if (times[i] < times[oldest]) oldest = i;
            }
            if (now - times[oldest] < window) return false;
            times[oldest] = now;
            return true;
        }

        /// <summary>The same direction without its height, of length one (forward when it has none).</summary>
        public static Vector3 Flat(Vector3 v)
        {
            float m = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            return m < 0.0001f ? new Vector3(0f, 0f, 1f) : new Vector3(v.x / m, 0f, v.z / m);
        }

        /// <summary>
        /// The speed a piece leaves the body with. Away points from the middle of the body to the piece, blow is the way
        /// the last hit travelled; a and b are two rolls from 0 to 1. Every family moves away from the blow.
        /// </summary>
        public static Vector3 Launch(WarFamily f, Vector3 away, Vector3 blow, float size, float a, float b)
        {
            Vector3 flat = Flat(away), dir = Flat(blow);
            if (blow.x * blow.x + blow.z * blow.z < 0.0001f) dir = Vector3.zero;
            float s = Mathf.Sqrt(Mathf.Clamp(size, 0.4f, 3f));
            switch (f)
            {
                case WarFamily.Ember:
                    // A fountain: everything goes up first.
                    return (flat * (0.5f + 0.9f * b) + dir * 1.7f + new Vector3(0f, 3.8f + 2.8f * a, 0f)) * s;
                case WarFamily.Storm:
                    {
                        // Darts in one flat fan, away from the blow.
                        Vector3 way = flat + dir * 0.9f;
                        float m = Mathf.Sqrt(way.x * way.x + way.z * way.z);
                        way = m < 0.05f ? dir : way * (1f / m);
                        return way * ((6f + 4.5f * a) * s) + new Vector3(0f, 0.5f * b, 0f);
                    }
                case WarFamily.Void:
                    // Heavy blocks: they only fall.
                    return flat * (0.25f * b) + dir * (0.35f + 0.3f * a) + new Vector3(0f, -1f - 1.5f * a, 0f);
                default:
                    // Panes: a push at the foot, then they tip and slide.
                    return (flat * (0.5f * b) + dir * (1.5f + 1.5f * a)) * s + new Vector3(0f, 0.4f * b, 0f);
            }
        }

        /// <summary>How hard the ground pulls at a piece of a family.</summary>
        public static float Pull(WarFamily f)
        {
            return f == WarFamily.Ember ? 9.5f : f == WarFamily.Storm ? 2.5f : f == WarFamily.Void ? 26f : 12f;
        }

        /// <summary>
        /// Moves a piece for one frame and tells whether it lies on the ground now. Ember bounces once or twice, a Storm
        /// needle sticks where it lands, a Void block stays where it drops, a Glass pane keeps sliding and slows down.
        /// </summary>
        public static bool Fly(WarFamily f, ref Vector3 pos, ref Vector3 vel, float floor, float dt)
        {
            if (dt <= 0f) return pos.y <= floor + 0.0001f;
            if (dt > 0.05f) dt = 0.05f;
            float drag = f == WarFamily.Storm ? 3.2f : 0.25f;
            vel.y -= Pull(f) * dt;
            float keep = Mathf.Max(0f, 1f - drag * dt);
            vel.x *= keep;
            vel.z *= keep;
            pos += vel * dt;
            if (pos.y > floor) return false;
            pos.y = floor;
            switch (f)
            {
                case WarFamily.Ember:
                    if (vel.y < -1.4f) { vel.y = -vel.y * 0.32f; vel.x *= 0.6f; vel.z *= 0.6f; }
                    else vel = Vector3.zero;
                    break;
                case WarFamily.Glass:
                    {
                        float slide = Mathf.Max(0f, 1f - 2.4f * dt);
                        vel = new Vector3(vel.x * slide, 0f, vel.z * slide);
                        break;
                    }
                default:
                    vel = Vector3.zero;
                    break;
            }
            return true;
        }

        /// <summary>
        /// How deep a stump is in the ground at this age, as a share of its height: 1 buried, 0 standing. It shoots up,
        /// stands for eight seconds and sinks within one.
        /// </summary>
        public static float StumpBuried(float age)
        {
            if (age < 0f) return 1f;
            if (age < StumpRiseSeconds)
            {
                float t = 1f - age / StumpRiseSeconds;
                return t * t;
            }
            if (age < StumpSeconds) return 0f;
            return Mathf.Clamp01((age - StumpSeconds) / StumpSinkSeconds);
        }

        /// <summary>True when a stump of this age is gone.</summary>
        public static bool StumpGone(float age)
        {
            return age >= StumpSeconds + StumpSinkSeconds;
        }

        /// <summary>
        /// Where a crystal for the gauntlet is at this age: from the body to its resting place in an arc, waiting there,
        /// then into the hand faster and faster. Gives false when it has arrived.
        /// </summary>
        public static bool Gem(float age, Vector3 from, Vector3 rest, Vector3 hand, out Vector3 at)
        {
            if (age < GemOutSeconds)
            {
                float u = Mathf.Clamp01(age / GemOutSeconds), e = 1f - (1f - u) * (1f - u);
                at = Vector3.Lerp(from, rest, e) + new Vector3(0f, 0.7f * 4f * u * (1f - u), 0f);
                return true;
            }
            float wait = age - GemOutSeconds;
            if (wait < GemWaitSeconds)
            {
                at = rest + new Vector3(0f, 0.05f * Mathf.Sin(wait * 9f), 0f);
                return true;
            }
            float h = (wait - GemWaitSeconds) / GemHomeSeconds;
            if (h >= 1f) { at = hand; return false; }
            at = Vector3.Lerp(rest, hand, h * h) + new Vector3(0f, 0.35f * Mathf.Sin(h * Mathf.PI), 0f);
            return true;
        }

        /// <summary>The size of a crystal on its way to the gauntlet: it grows as it leaves and shrinks into the hand.</summary>
        public static float GemSize(float age)
        {
            float grow = Mathf.Clamp01(age / 0.12f);
            float home = Mathf.Clamp01((age - GemOutSeconds - GemWaitSeconds) / GemHomeSeconds);
            return grow * (1f - 0.6f * home * home);
        }

        /// <summary>A steady roll from 0 to 1 out of two whole numbers, for things that must look the same every frame.</summary>
        public static float Roll(int seed, int k)
        {
            unchecked
            {
                uint h = (uint)(seed * 73856093) ^ (uint)(k * 19349663) ^ 0x9E3779B9u;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
