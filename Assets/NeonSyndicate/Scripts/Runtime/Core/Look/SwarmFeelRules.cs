using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers behind the look of a swarm, as plain maths: which body and which draw call a swarmer goes into, whether
    /// the camera can see it, how a foot steps, how a piece of a broken body flies, how the three numbers of a swarmer are
    /// packed for the graphics card, and the caps on bursts and sounds. The swarm shader (Resources/Look/Shaders/NeonSwarmURP.shader)
    /// repeats the step and the flight of the pieces line by line: change both together.
    /// </summary>
    public static class SwarmFeelRules
    {
        /// <summary>One draw call for each kind and level, and the most swarmers one call carries (far under the limit of 1023).</summary>
        public const int Slots = SwarmMesh.Kinds * SwarmMesh.Levels, SlotMost = 128, InstancedLimit = 1023;
        /// <summary>The most draw calls the main pass may take, and the most the slots can ever need.</summary>
        public const int MainCallsMost = 12;
        /// <summary>How far around its ground point a living swarmer reaches, and how much farther its pieces fly.</summary>
        public const float BodyReach = 2.2f, PieceReach = 4.5f;

        /// <summary>The share of a step a foot stands on the ground, for each kind.</summary>
        public static readonly float[] Planted = { 0.5f, 0.32f, 0.6f, 0.5f };
        /// <summary>How high a foot is lifted in its swing, and how far the body bobs, in metres at size 1.</summary>
        public static readonly float[] FootLift = { 0.10f, 0.20f, 0.15f, 0f };
        public static readonly float[] Bob = { 0.035f, 0.07f, 0.05f, 0f };

        /// <summary>Kills: the most bursts and sounds in any stretch of this many seconds.</summary>
        public const int BurstsMost = 10, SoundsMost = 4;
        public const float CapSeconds = 0.1f;
        /// <summary>A chain: seconds between two jumps, how long it waits for the next jump before it ends, and how far the next jump may start from the end of the last.</summary>
        public const float HopSeconds = 0.05f, ChainEndsAfter = 0.14f, ChainJoin = 1.5f;
        /// <summary>How hard the pieces fall, and the fastest push that is believed.</summary>
        public const float PieceGravity = 22f, PushMost = 12f;

        // ------------------------------------------------------------------ sorting and culling

        /// <summary>0 for the full body, 1 for the simple one, by the squared distance to the eye.</summary>
        public static int Level(float distanceSquared)
        {
            return distanceSquared > SwarmMesh.FarFrom * SwarmMesh.FarFrom ? 1 : 0;
        }

        /// <summary>The draw call of a kind and level. A wrong kind is drawn as the nearest right one.</summary>
        public static int Slot(int kind, int level)
        {
            int k = kind < 0 ? 0 : kind >= SwarmMesh.Kinds ? SwarmMesh.Kinds - 1 : kind;
            int l = level <= 0 ? 0 : SwarmMesh.Levels - 1;
            return k * SwarmMesh.Levels + l;
        }

        /// <summary>Only the full bodies throw shadows.</summary>
        public static bool CastsShadow(int slot) { return slot % SwarmMesh.Levels == 0; }

        /// <summary>How far a swarmer reaches around the point that is tested against the camera.</summary>
        public static float Reach(float size, float dying, float lift)
        {
            float s = size > 0f ? Clean(size, 0.2f, 4f) : 1f;
            return BodyReach * s + (dying > 0f ? PieceReach : 0f) + Clean(lift, 0f, 200f) * 0.5f;
        }

        /// <summary>
        /// True when a ball around a point touches the inside of all planes. A plane is (normal, distance) and looks inward,
        /// as the camera gives them. Without planes everything is seen.
        /// </summary>
        public static bool Seen(Vector4[] planes, int count, Vector3 at, float radius)
        {
            if (planes == null) return true;
            for (int i = 0; i < count && i < planes.Length; i++)
            {
                Vector4 p = planes[i];
                if (p.x * at.x + p.y * at.y + p.z * at.z + p.w < -radius) return false;
            }
            return true;
        }

        /// <summary>True when a swarmer is drawn at all: it has a size, it has not finished breaking and its numbers are real.</summary>
        public static bool Drawn(float size, float dying, Vector3 at)
        {
            if (!(size > 0f) || !(dying < 1f)) return false;
            return Real(at.x) && Real(at.y) && Real(at.z);
        }

        /// <summary>True for a number that is neither missing nor without end.</summary>
        public static bool Real(float v) { return !float.IsNaN(v) && !float.IsInfinity(v); }

        /// <summary>A number kept between two limits; a number that is not real becomes the lower limit.</summary>
        public static float Clean(float v, float low, float high)
        {
            if (float.IsNaN(v)) return low;
            return v < low ? low : v > high ? high : v;
        }

        // ------------------------------------------------------------------ packing for the graphics card

        /// <summary>The number of the swarmer and its hurt flash in one number: the whole part and the part behind the point.</summary>
        public static float PackHurt(int index, float hurt)
        {
            int i = index < 0 ? 0 : index % 512;
            return i + Clean(hurt, 0f, 1f) * 0.9f;
        }

        /// <summary>The crystal mark (0 none, else family plus 1) and the rise out of the tear in one number.</summary>
        public static float PackMark(int mark, float rise)
        {
            int m = mark < 0 ? 0 : mark > 4 ? 4 : mark;
            return m + Clean(rise, 0f, 1f) * 0.49f;
        }

        /// <summary>What the shader reads back from PackHurt.</summary>
        public static float UnpackHurt(float packed) { return Mathf.Clamp01((packed - Mathf.Floor(packed)) / 0.9f); }

        /// <summary>What the shader reads back from PackMark.</summary>
        public static int UnpackMark(float packed) { return (int)Mathf.Floor(packed); }
        public static float UnpackRise(float packed) { return Mathf.Clamp01((packed - Mathf.Floor(packed)) / 0.49f); }

        /// <summary>A push the shader can use: real, and no faster than PushMost.</summary>
        public static Vector3 CleanPush(Vector3 push)
        {
            if (!Real(push.x) || !Real(push.y) || !Real(push.z)) return Vector3.zero;
            float m = push.magnitude;
            return m > PushMost ? push * (PushMost / m) : push;
        }

        // ------------------------------------------------------------------ the step

        /// <summary>
        /// Where a foot is in its step, in metres at size 1: along the way the body looks, and above the ground. Phase is
        /// the metres walked, moment the share of the step at which this limb swings (0 to 1), air how far the body has
        /// left the ground (0 walking, 1 in a leap or thrown). While the foot stands, along falls exactly as fast as phase
        /// rises, so it does not slide.
        /// </summary>
        public static void Foot(int kind, float phase, float moment, float air, out float along, out float up)
        {
            int k = kind < 0 ? 0 : kind >= SwarmMesh.Kinds ? SwarmMesh.Kinds - 1 : kind;
            float stride = SwarmMesh.Stride[k], planted = Planted[k], reach = planted * stride;
            float turn = Clean(phase, -1e6f, 1e6f) / stride + Clean(moment, 0f, 1f);
            float cycle = turn - Mathf.Floor(turn);
            if (cycle < planted)
            {
                along = (0.5f - cycle / planted) * reach;
                up = 0f;
            }
            else
            {
                float u = (cycle - planted) / (1f - planted), eased = u * u * (3f - 2f * u);
                along = (eased - 0.5f) * reach;
                up = Mathf.Sin(u * Mathf.PI) * FootLift[k];
            }
            float a = Clean(air, 0f, 1f);
            along = Mathf.Lerp(along, -0.18f * SwarmMesh.Tall[k], a);
            up = Mathf.Lerp(up, 0.10f * SwarmMesh.Tall[k], a);
        }

        /// <summary>True while a foot with this moment stands on the ground at this phase.</summary>
        public static bool Stands(int kind, float phase, float moment)
        {
            int k = kind < 0 ? 0 : kind >= SwarmMesh.Kinds ? SwarmMesh.Kinds - 1 : kind;
            float turn = phase / SwarmMesh.Stride[k] + moment;
            return turn - Mathf.Floor(turn) < Planted[k];
        }

        /// <summary>How far the body is off the ground for the feet: 0 walking, 1 from 20 cm up.</summary>
        public static float Air(float lift) { return Mathf.Clamp01(Clean(lift, 0f, 100f) * 5f); }

        // ------------------------------------------------------------------ thrown by the blow that kills

        /// <summary>Metres a second a killing blow throws a body: the lightest and the heaviest, and how high it arcs in metres.</summary>
        public const float ThrowSlow = 6f, ThrowFast = 9f, ThrowArc = 0.55f;
        /// <summary>Seconds a jump of the chain stands, and the share of its width that is the bright core.</summary>
        public const float ChainSeconds = 0.3f, ChainCore = 0.32f;

        /// <summary>
        /// The flat speed a killing blow gives the body: along the push, 6 to 9 metres a second (a harder push and luck
        /// make it faster). A blow without a direction throws nothing.
        /// </summary>
        public static Vector3 Throw(Vector3 push, float random)
        {
            if (!Real(push.x) || !Real(push.z)) return Vector3.zero;
            Vector3 flat = new Vector3(push.x, 0f, push.z);
            float m = flat.magnitude;
            if (m < 0.05f) return Vector3.zero;
            float share = Mathf.Clamp01((m - 3f) / 9f) * 0.7f + Clean(random, 0f, 1f) * 0.3f;
            return flat * ((ThrowSlow + (ThrowFast - ThrowSlow) * share) / m);
        }

        /// <summary>How far a dying body is through its flight (0 to 1); it stays 1 while it breaks.</summary>
        public static float Flying(float dying) { return Mathf.Clamp01(Clean(dying, 0f, 1f) / SwarmMesh.ThrownShare); }

        /// <summary>How far a dying body is through its breaking (0 while it still flies whole, 1 gone). The piece rules below take this number.</summary>
        public static float Breaking(float dying) { return Mathf.Clamp01((Clean(dying, 0f, 1f) - SwarmMesh.ThrownShare) / (1f - SwarmMesh.ThrownShare)); }

        /// <summary>Metres a thrown body is above the ground: a low arc that lands as the breaking begins.</summary>
        public static float ThrowLift(float dying) { return Mathf.Sin(Flying(dying) * Mathf.PI) * ThrowArc; }

        // ------------------------------------------------------------------ breaking apart

        /// <summary>How far a piece is through its own flight (0 to 1). Pieces with a higher random number start a little later.</summary>
        public static float PieceTime(float dying, float random)
        {
            float start = Clean(random, 0f, 1f) * 0.2f;
            return Mathf.Clamp01((Clean(dying, 0f, 1f) - start) / (1f - start));
        }

        /// <summary>
        /// How far a piece has flown from its place in the body, in metres: away from the push, out from the middle of the
        /// body and up, then down. Outward is the direction from the middle of the body to the piece.
        /// </summary>
        public static Vector3 PieceFlight(float dying, float random, Vector3 push, Vector3 outward)
        {
            float r = Clean(random, 0f, 1f), t = PieceTime(dying, r), seconds = t * SwarmMesh.DyingSeconds;
            float r2 = Frac(r * 7.13f), r3 = Frac(r * 13.7f);
            Vector3 o = outward.sqrMagnitude > 1e-8f ? outward.normalized : Vector3.up;
            Vector3 v = CleanPush(push) * (0.35f + 0.5f * r) + o * (1.6f + 2.2f * r2) + Vector3.up * (2.0f + 2.5f * r3);
            return v * seconds + Vector3.down * (0.5f * PieceGravity * seconds * seconds);
        }

        /// <summary>How big a piece still is (1 whole, 0 gone). Every piece is gone when the breaking ends.</summary>
        public static float PieceSize(float dying, float random)
        {
            float t = PieceTime(dying, random), e = Mathf.Clamp01((t - 0.7f) / 0.3f);
            return 1f - e * e * (3f - 2f * e);
        }

        /// <summary>How far a piece has turned, in radians.</summary>
        public static float PieceTurn(float dying, float random) { return PieceTime(dying, random) * (5f + 9f * Clean(random, 0f, 1f)); }

        /// <summary>The loose pieces a kill throws beside the breaking body: four to six.</summary>
        public static int KillShards(int kind, float random)
        {
            int n = 4 + (int)(Clean(random, 0f, 0.999f) * 3f);
            return n < 4 ? 4 : n > 6 ? 6 : n;
        }

        // ------------------------------------------------------------------ the chain

        /// <summary>The width of the arc of a jump, in metres: thicker with each jump.</summary>
        public static float ChainWidth(int hop)
        {
            int h = hop < 0 ? 0 : hop;
            float w = 0.22f + 0.01f * h;
            return w > 0.28f ? 0.28f : w;
        }

        /// <summary>True when a new jump carries on the chain that jumped last: it starts where that one ended, soon enough.</summary>
        public static bool ChainGoesOn(Vector3 from, Vector3 lastTo, float secondsSinceLast)
        {
            return secondsSinceLast >= 0f && secondsSinceLast <= 0.6f && (from - lastTo).sqrMagnitude <= ChainJoin * ChainJoin;
        }

        /// <summary>The moment a jump is shown: at once, or HopSeconds after the jump before it when they were asked for together.</summary>
        public static float ChainShowAt(float now, float lastShownAt, bool goesOn)
        {
            if (!goesOn) return now;
            float next = lastShownAt + HopSeconds;
            return next > now ? next : now;
        }

        /// <summary>How fast the roar of a wave plays: a tone higher with each wave, a fifth at most.</summary>
        public static float RoarPitch(int wave)
        {
            int w = wave < 1 ? 1 : wave > 6 ? 6 : wave;
            return Mathf.Pow(2f, (w - 1) * 1.4f / 12f);
        }

        private static float Frac(float v) { return v - Mathf.Floor(v); }
    }

    /// <summary>
    /// A gate that lets at most so many things through in any stretch of time: the kills of a sweep all break in the
    /// shader, but only some of them also burst and sound.
    /// </summary>
    public sealed class SwarmGate
    {
        private readonly float[] _at;
        private readonly float _seconds;
        private int _next;

        /// <summary>How many it let through and how many it held back since Clear.</summary>
        public int Passed, Held;

        public SwarmGate(int most, float seconds)
        {
            _at = new float[most < 1 ? 1 : most];
            _seconds = seconds;
            Clear();
        }

        /// <summary>Forgets everything, as at the start.</summary>
        public void Clear()
        {
            for (int i = 0; i < _at.Length; i++) _at[i] = float.NegativeInfinity;
            _next = 0;
            Passed = 0;
            Held = 0;
        }

        /// <summary>Asks to pass at this moment. A clock that jumped back (a new game) opens the gate.</summary>
        public bool Ask(float now)
        {
            float oldest = _at[_next];
            if (now < oldest) { for (int i = 0; i < _at.Length; i++) _at[i] = float.NegativeInfinity; oldest = float.NegativeInfinity; }
            if (now - oldest < _seconds) { Held++; return false; }
            _at[_next] = now;
            _next = (_next + 1) % _at.Length;
            Passed++;
            return true;
        }
    }
}
