using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One flock of glass rays: where it circles, how wide and high, and the road it sometimes sweeps over.</summary>
    public struct RayFlock
    {
        /// <summary>The foot of the landmark it circles (y is the ground there).</summary>
        public Vector3 Centre;
        /// <summary>No ray comes nearer to the landmark's upright axis than this, metres.</summary>
        public float Keep;
        /// <summary>The radius of the circle and its height over the ground, metres.</summary>
        public float Radius, Height;
        /// <summary>How fast the leader flies, metres a second.</summary>
        public float Speed;
        /// <summary>Where on the circle the flock starts, radians.</summary>
        public float Phase;
        /// <summary>Rays in the flock, 5 to 9.</summary>
        public int Count;
        /// <summary>True when the flock has a road to sweep over.</summary>
        public bool HasSweep;
        /// <summary>The two ends of the stretch of road (y is the road), flown from A to B.</summary>
        public Vector3 SweepA, SweepB;
        /// <summary>Whole circles flown between two sweeps.</summary>
        public int Rounds;
        /// <summary>Set by SetSweep: the bearing of the road's start from the landmark, the angle the sweep covers, and
        /// the seconds from one sweep to the next.</summary>
        public float BearA, Across, CycleSeconds;
    }

    /// <summary>Where the great drifter is at one moment.</summary>
    public struct DrifterSpot
    {
        public Vector3 Position, Forward;
        /// <summary>False between two crossings: it is beyond the edge of the map.</summary>
        public bool Visible;
        /// <summary>-1 where it enters, 0 at the middle of its line, 1 where it leaves.</summary>
        public float Along;
        /// <summary>Which crossing of the session this is (0 the first).</summary>
        public int Crossing;
    }

    /// <summary>
    /// The paths of the flying life (pure, tested by SkyLifeTests): flocks of glass rays that circle a landmark and now
    /// and then sweep low along a road, the great drifter that crosses the map every five minutes, and the lantern
    /// moths that flutter round a light and scatter. Everything is a function of the time, so nothing is stored and
    /// nothing can drift apart. No ray is ever lower than 8 m over its ground or nearer to its landmark than Keep.
    /// </summary>
    public static class SkyLifeRules
    {
        /// <summary>The most rays and the most moths (or dragonflies) drawn at once.</summary>
        public const int MaxFlyers = 40, MaxMoths = 24, MaxDragonflies = 10;
        public const int FlockMin = 5, FlockMax = 9;
        /// <summary>The band a flock circles in, over the ground, and the height of a low sweep.</summary>
        public const float OrbitLow = 60f, OrbitHigh = 120f, SweepHeight = 15f;
        /// <summary>No ray flies lower than this over the ground.</summary>
        public const float FloorClear = 8f;
        /// <summary>Seconds a sweep takes, and a flock farther than this from the eye is not drawn.</summary>
        public const float SweepSeconds = 30f, FlockReach = 900f;
        /// <summary>How far apart two rays of one flock are in the formation: sideways, and in seconds of flight.</summary>
        public const float RankSide = 5.2f, RankLag = 0.62f;

        /// <summary>The drifter: its length, one crossing every Period seconds that lasts Cross seconds.</summary>
        public const float DrifterLength = 60f, DrifterPeriod = 300f, DrifterCross = 200f;
        /// <summary>The first crossing passes the middle of its line this many seconds into the session.</summary>
        public const float DrifterFirstMiddle = 80f;
        public const float DrifterLow = 200f, DrifterHigh = 400f;
        /// <summary>Its line never passes farther from the middle of the map than this.</summary>
        public const float MiddleReach = 300f;
        /// <summary>It calls once on each crossing, when it passes this point of its line.</summary>
        public const float CallAlong = -0.3f;

        private const float Tau = 6.2831853f;

        private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>How many rays the flock of a land has: 5 to 9, another number for every land.</summary>
        public static int FlockSize(int land) { return FlockMin + Mathf.Abs(land * 3 + 2) % (FlockMax - FlockMin + 1); }

        /// <summary>
        /// The flock of a land. keep is the room the landmark needs round its axis; roofs is the height of the tallest
        /// roof under the circle (over the same ground), so the flock stays above it where the band allows.
        /// </summary>
        public static RayFlock Flock(int land, Vector3 centre, float keep, float roofs)
        {
            RayFlock f = new RayFlock();
            f.Centre = centre;
            f.Keep = Mathf.Max(keep, 6f) + 10f;
            f.Count = FlockSize(land);
            // The outermost ray of the formation must still clear the landmark.
            f.Radius = Mathf.Max(f.Keep + (f.Count / 2) * RankSide + 8f, 52f + 9f * (Mathf.Abs(land) % 4));
            f.Height = Mathf.Clamp(Mathf.Max(66f + 11f * (Mathf.Abs(land) % 5), roofs + 16f), OrbitLow + 6f, OrbitHigh - 6f);
            f.Speed = 10f + 0.6f * (Mathf.Abs(land) % 4);
            f.Phase = land * 2.4f;
            f.Rounds = 2 + Mathf.Abs(land) % 2;
            return f;
        }

        /// <summary>
        /// Gives the flock a stretch of road to sweep over, flown in the sense of the circle. Refused (false) when the
        /// stretch is too short, comes too near the landmark or lies too far away.
        /// </summary>
        public static bool SetSweep(ref RayFlock f, Vector3 a, Vector3 b)
        {
            f.HasSweep = false;
            float length = new Vector2(b.x - a.x, b.z - a.z).magnitude;
            if (length < 60f || length > 420f) return false;
            float room = f.Keep + (f.Count / 2) * RankSide + 14f;
            if (SegmentDistance(f.Centre, a, b) < room) return false;
            if (Flat(a - f.Centre) > 380f || Flat(b - f.Centre) > 380f) return false;
            // Flown the way the circle turns (the bearing grows), and never more than half way round.
            float turn = Mathf.DeltaAngle(Bearing(f.Centre, a) * Mathf.Rad2Deg, Bearing(f.Centre, b) * Mathf.Rad2Deg);
            if (turn < 0f) { Vector3 t = a; a = b; b = t; }
            f.SweepA = a;
            f.SweepB = b;
            f.BearA = Bearing(f.Centre, a);
            f.Across = Mathf.Repeat(Bearing(f.Centre, b) - f.BearA, Tau);
            f.CycleSeconds = (Tau * f.Rounds + Tau - f.Across) / (f.Speed / Mathf.Max(f.Radius, 1f)) + SweepSeconds;
            f.HasSweep = true;
            return true;
        }

        private static float Flat(Vector3 v) { return Mathf.Sqrt(v.x * v.x + v.z * v.z); }

        private static float Bearing(Vector3 from, Vector3 to) { return Mathf.Atan2(to.z - from.z, to.x - from.x); }

        /// <summary>The distance on the ground from a point to a stretch between two points.</summary>
        public static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        {
            float dx = b.x - a.x, dz = b.z - a.z, l = dx * dx + dz * dz;
            float t = l < 1e-6f ? 0f : Mathf.Clamp01(((p.x - a.x) * dx + (p.z - a.z) * dz) / l);
            float x = a.x + dx * t - p.x, z = a.z + dz * t - p.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>The ground a flock must stay over: the highest of its landmark's foot and its road.</summary>
        public static float Ground(RayFlock f)
        {
            return f.HasSweep ? Mathf.Max(f.Centre.y, Mathf.Max(f.SweepA.y, f.SweepB.y)) : f.Centre.y;
        }

        /// <summary>Seconds from one sweep to the next (the circles between them and the sweep itself).</summary>
        public static float Cycle(RayFlock f)
        {
            float w = f.Speed / Mathf.Max(f.Radius, 1f);
            return f.HasSweep ? f.CycleSeconds : Tau / w;
        }

        /// <summary>How far into a low sweep the flock's leader is at a time: 0 on the circle, 1 right over the road.</summary>
        public static float SweepShare(RayFlock f, float time)
        {
            if (!f.HasSweep) return 0f;
            float cycle = Cycle(f), local = Mathf.Repeat(time, cycle), circles = cycle - SweepSeconds;
            if (local < circles) return 0f;
            float u = (local - circles) / SweepSeconds;
            return Smooth(u / 0.28f) * Smooth((1f - u) / 0.28f);
        }

        /// <summary>
        /// Where the head of the flock is at a time: on its circle, or, during a sweep, drawn down to the road and
        /// along it and back up. The circle's clock runs so that the flock leaves the circle beside the road's start
        /// and meets it again beside the road's end, so the way down never cuts through the landmark.
        /// </summary>
        public static Vector3 Lead(RayFlock f, float time)
        {
            float w = f.Speed / Mathf.Max(f.Radius, 1f);
            float angle, share = 0f, u = 0f;
            if (!f.HasSweep) angle = f.Phase + w * time;
            else
            {
                float a = f.BearA, across = f.Across;
                float cycle = f.CycleSeconds, local = Mathf.Repeat(time, cycle), circles = cycle - SweepSeconds;
                if (local < circles) angle = a + across + w * local;
                else
                {
                    u = (local - circles) / SweepSeconds;
                    angle = a + across * u;
                    share = Smooth(u / 0.28f) * Smooth((1f - u) / 0.28f);
                }
            }
            Vector3 p = new Vector3(f.Centre.x + Mathf.Cos(angle) * f.Radius, f.Centre.y + f.Height, f.Centre.z + Mathf.Sin(angle) * f.Radius);
            if (share > 0f)
            {
                float along = Smooth((u - 0.14f) / 0.72f);
                Vector3 road = Vector3.Lerp(f.SweepA, f.SweepB, along);
                road.y += SweepHeight;
                p = Vector3.Lerp(p, road, share);
            }
            return p;
        }

        /// <summary>The rank of a ray in the wedge behind the leader (0 the leader) and its side (-1 left, 1 right).</summary>
        public static int Rank(int index) { return (index + 1) / 2; }
        public static float Side(int index) { return index == 0 ? 0f : (index % 2 == 1 ? 1f : -1f); }

        /// <summary>
        /// Where ray number index of the flock is at a time: behind the leader on the same path, set off to its side
        /// of the wedge, a little higher or lower, pushed out of the landmark's room and held over the floor.
        /// </summary>
        public static Vector3 Ray(RayFlock f, int index, float time)
        {
            int rank = Rank(index);
            float side = Side(index), t = time - rank * RankLag;
            Vector3 p = Lead(f, t), q = Lead(f, t + 0.3f);
            float dx = q.x - p.x, dz = q.z - p.z, l = Mathf.Sqrt(dx * dx + dz * dz);
            if (l > 1e-4f)
            {
                // The right hand of the path, on the ground.
                float rx = dz / l, rz = -dx / l, off = side * rank * RankSide;
                p.x += rx * off;
                p.z += rz * off;
            }
            // Low over a road the wedge flies flat; up on the circle it is stacked and breathes.
            float flat = 1f - 0.75f * SweepShare(f, t);
            p.y += (side * rank * 1.1f + 1.3f * Mathf.Sin(time * 0.31f + index * 1.9f)) * flat;
            // Never through the landmark.
            float ox = p.x - f.Centre.x, oz = p.z - f.Centre.z, o = Mathf.Sqrt(ox * ox + oz * oz);
            if (o < f.Keep)
            {
                if (o < 1e-3f) { ox = 1f; oz = 0f; o = 1f; }
                p.x = f.Centre.x + ox / o * f.Keep;
                p.z = f.Centre.z + oz / o * f.Keep;
            }
            float floor = Ground(f) + FloorClear;
            if (p.y < floor) p.y = floor;
            return p;
        }

        /// <summary>The way a ray flies at a time (unit length).</summary>
        public static Vector3 Heading(RayFlock f, int index, float time)
        {
            Vector3 d = Ray(f, index, time + 0.2f) - Ray(f, index, time - 0.2f);
            float l = d.magnitude;
            return l > 1e-4f ? d / l : new Vector3(1f, 0f, 0f);
        }

        /// <summary>
        /// The size of a ray's wing beat at a time, 0 to 1: a few slow beats, then a long glide on spread wings. In a
        /// low sweep they glide.
        /// </summary>
        public static float Beat(RayFlock f, int index, float time)
        {
            float s = Mathf.Sin(time * 0.23f + index * 1.7f + f.Phase);
            return Mathf.Lerp(0.18f, 1f, Smooth((s + 0.15f) / 0.7f)) * (1f - 0.7f * SweepShare(f, time));
        }

        /// <summary>The size of a ray, metres from wing tip to wing tip (3 to 5).</summary>
        public static float Span(int land, int index)
        {
            return 3.9f + 1.1f * Mathf.Abs(Mathf.Sin(land * 7.3f + index * 2.9f)) - (index == 0 ? 0f : 0.5f * ((index * 5 + land) % 3) / 2f);
        }

        // ------------------------------------------------------------------ the great drifter

        /// <summary>How long half the drifter's line is for a view distance: it enters and leaves at the edge of sight.</summary>
        public static float DrifterHalf(float viewDistance) { return Mathf.Clamp(viewDistance * 0.9f, 700f, 1400f); }

        /// <summary>The number of the crossing that is flown, or was flown last, at a time of the session.</summary>
        public static int Crossing(float session)
        {
            return Mathf.FloorToInt((Mathf.Max(session, 0f) + DrifterCross * 0.5f - DrifterFirstMiddle) / DrifterPeriod);
        }

        /// <summary>The direction of a crossing on the ground (unit length): every crossing comes from another side.</summary>
        public static Vector3 DrifterWay(int crossing)
        {
            float h = 0.6f + crossing * 2.39996f;
            return new Vector3(Mathf.Sin(h), 0f, Mathf.Cos(h));
        }

        /// <summary>
        /// The middle point of a crossing's line: beside the middle of the map, drawn towards where the player was
        /// when it began (toPlayer, from the middle), but never farther out than MiddleReach.
        /// </summary>
        public static Vector3 DrifterMiddle(int crossing, Vector3 middle, Vector3 toPlayer)
        {
            Vector3 way = DrifterWay(crossing);
            float beside = 90f * Mathf.Sin(crossing * 1.7f + 0.5f);
            Vector3 off = new Vector3(toPlayer.x + way.z * beside, 0f, toPlayer.z - way.x * beside);
            float l = Mathf.Sqrt(off.x * off.x + off.z * off.z), most = MiddleReach - 10f;
            if (l > most) off *= most / l;
            return new Vector3(middle.x + off.x, middle.y, middle.z + off.z);
        }

        /// <summary>
        /// Where the drifter is at a time of the session. The first crossing is already under way when the session
        /// starts and passes its middle after DrifterFirstMiddle seconds; after that one crossing every five minutes.
        /// </summary>
        public static DrifterSpot Drifter(float session, Vector3 middle, Vector3 toPlayer, float half)
        {
            session = Mathf.Max(session, 0f);
            float shifted = session + DrifterCross * 0.5f - DrifterFirstMiddle;
            int n = Mathf.FloorToInt(shifted / DrifterPeriod);
            float local = shifted - n * DrifterPeriod;
            DrifterSpot d = new DrifterSpot();
            d.Crossing = n;
            d.Visible = local < DrifterCross;
            d.Along = Mathf.Clamp(local / DrifterCross * 2f - 1f, -1f, 1f);
            d.Forward = DrifterWay(n);
            Vector3 mid = DrifterMiddle(n, middle, toPlayer);
            float height = 300f + 60f * Mathf.Sin(n * 1.3f) + 12f * Mathf.Sin(local * 0.09f);
            d.Position = new Vector3(mid.x + d.Forward.x * d.Along * half, middle.y + Mathf.Clamp(height, DrifterLow + 5f, DrifterHigh - 5f), mid.z + d.Forward.z * d.Along * half);
            return d;
        }

        /// <summary>True in the one moment of a crossing when the drifter calls (it passed CallAlong since the last look).</summary>
        public static bool CallDue(float alongBefore, float alongNow) { return alongBefore < CallAlong && alongNow >= CallAlong; }

        /// <summary>
        /// Where the drifter's shadow lies on ground of a height, for a direction towards the sun. A low sun would throw
        /// it kilometres away, so the slant is held.
        /// </summary>
        public static Vector3 ShadowSpot(Vector3 drifter, Vector3 toSun, float ground)
        {
            float up = Mathf.Max(toSun.y, 0.35f), h = Mathf.Max(drifter.y - ground, 0f);
            return new Vector3(drifter.x - toSun.x / up * h, ground, drifter.z - toSun.z / up * h);
        }

        /// <summary>How dark the shadow is, 0 to 1: only with the sun up, the sky clear and the day bright.</summary>
        public static float ShadowStrength(float sunHeight, float night, float rain)
        {
            return Mathf.Clamp01((sunHeight - 0.12f) * 3f) * Mathf.Clamp01(1f - night * 2f) * Mathf.Clamp01(1f - rain * 2f);
        }

        // ------------------------------------------------------------------ moths and dragonflies

        /// <summary>True when the lantern moths are out: at night, with "Reduced effects" off.</summary>
        public static bool MothsOut(float night, bool reducedEffects) { return night > 0.55f && !reducedEffects; }

        /// <summary>True when the glass dragonflies are out: by day.</summary>
        public static bool DragonfliesOut(float night) { return night < 0.35f; }

        /// <summary>True when the player startles the moths at a light: running close by, or striking near it.</summary>
        public static bool Startles(float playerSpeed, float distance, bool struck)
        {
            return (playerSpeed > 4.5f && distance < 6f) || (struck && distance < 10f);
        }

        /// <summary>How far a startled moth is from its light, 0 to 1, so many seconds after the fright: out fast, back slowly.</summary>
        public static float Scatter(float secondsSince)
        {
            if (secondsSince < 0f) return 0f;
            float gone = Smooth(secondsSince / 0.35f), back = Smooth((secondsSince - 2.2f) / 3.3f);
            return gone * (1f - back);
        }

        /// <summary>
        /// Where moth number index flutters at a time: round its light in a small restless knot, and flung outwards and
        /// up by scatter (0 to 1). away is the unit direction from the player to the light on the ground.
        /// </summary>
        public static Vector3 Moth(Vector3 light, int index, float time, float scatter, Vector3 away)
        {
            float a = index * 2.399f, r = 0.45f + 0.75f * Mathf.Abs(Mathf.Sin(index * 1.31f + 0.4f));
            float t = time * (1.1f + 0.35f * Mathf.Sin(index * 3.1f)) + a;
            Vector3 p = new Vector3(
                Mathf.Cos(t) * r + 0.25f * Mathf.Sin(t * 2.7f + a),
                0.35f * Mathf.Sin(t * 1.7f + index) + 0.15f * Mathf.Sin(t * 4.3f),
                Mathf.Sin(t * 1.13f) * r + 0.25f * Mathf.Cos(t * 3.1f + a));
            float fan = a + time * 0.4f;
            Vector3 flee = new Vector3(away.x * 3.6f + Mathf.Cos(fan) * 1.8f, 1.4f + 1.3f * Mathf.Abs(Mathf.Sin(a * 1.7f)), away.z * 3.6f + Mathf.Sin(fan) * 1.8f);
            return light + p + flee * scatter;
        }

        /// <summary>Where dragonfly number index hangs and darts over a patch of grass at a time.</summary>
        public static Vector3 Dragonfly(Vector3 patch, int index, float time)
        {
            // It hangs still, then darts to the next point: the path is a chain of stops.
            float beat = time * 0.55f + index * 0.37f, step = Mathf.Floor(beat), u = Smooth((beat - step - 0.62f) / 0.38f);
            Vector3 from = Stop(index, step), to = Stop(index, step + 1f);
            Vector3 p = Vector3.Lerp(from, to, u);
            p.y += 0.04f * Mathf.Sin(time * 9f + index);
            return patch + p;
        }

        private static Vector3 Stop(int index, float step)
        {
            float k = index * 12.9898f + step * 78.233f;
            float x = Mathf.Sin(k) * 43758.547f, z = Mathf.Sin(k + 3.7f) * 24634.63f, y = Mathf.Sin(k + 9.1f) * 9341.3f;
            x -= Mathf.Floor(x); z -= Mathf.Floor(z); y -= Mathf.Floor(y);
            return new Vector3((x - 0.5f) * 7f, 0.5f + y * 1.2f, (z - 0.5f) * 7f);
        }
    }
}
