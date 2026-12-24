using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One language of light and shape for each crystal family, the same for the hero and for the crews: the ribbon a
    /// weapon draws while it cuts, what a blow looks like where it lands, and what a move leaves on the ground.
    /// Ember: a wide torn ribbon, wedges and orange sparks that rise, cracks that cool. Storm: a jagged line that is new
    /// every frame, a fork star whose arcs jump to the floor, a branch burn. Void: a black ribbon with a violet edge, a
    /// pull inward and a dull thump, stones that float. Glass: thin sheets of ice that hang and break, a crack star and
    /// aqua splinters, a frost patch. Looks only. Everything is pooled, nothing is allocated in a fight, and all of it is
    /// drawn in two draw calls (see BattleFx.FamilyParts.cs). No light is added with reduced effects.
    /// </summary>
    public static partial class BattleFx
    {
        private const int SwingCap = 8, Slices = 20, SwingSub = 3, PaneCap = 48, LaterCap = 16;

        private struct FSwing
        {
            public WarFamily F;
            public Transform Mid, Tip;
            public float Age, Window, Power, Debt, Rib;
            public int Count, Head, Seed;
            public bool Live, HasLast;
            public Vector3 LastM, LastT, FedM, FedT;
            public bool Fed;
        }

        private struct FPane
        {
            public Vector3 M0, T0, M1, T1;
            public float Age;
            public int Id;
            public bool Live;
        }

        private struct FLater
        {
            public Vector3 At, N;
            public float Power, Delay;
            public bool Live;
        }

        private static readonly FSwing[] _sw = new FSwing[SwingCap];
        private static readonly Vector3[] _swMid = new Vector3[SwingCap * Slices], _swTip = new Vector3[SwingCap * Slices];
        private static readonly float[] _swAt = new float[SwingCap * Slices];
        private static readonly FPane[] _pane = new FPane[PaneCap];
        private static readonly FLater[] _later = new FLater[LaterCap];
        private static BattleFxFamilyRunner _famRunner;
        private static int _swLive, _paneLive, _laterLive, _paneId, _famFaults;
        private static float _voidShare = 1f, _voidNext;
        private static Material _voidA, _voidB;
        private static readonly Color[] _voidBase = new Color[6];
        private static readonly Transform[] _dbg = new Transform[8];
        private static readonly Vector3[] _dbgPivot = new Vector3[4], _dbgRight = new Vector3[4], _dbgUp = new Vector3[4];
        private static readonly float[] _dbgT = new float[4];

        /// <summary>How much of its day light Void crystal shows now: 1 by day, 0.6 at full night.</summary>
        public static float VoidGlow { get { return _voidShare; } }

        /// <summary>How many swing ribbons are alive.</summary>
        public static int FamilySwings { get { return _swLive; } }

        private static void ResetFamily()
        {
            // Crystal that was dimmed for the night gets its day light back before it is forgotten.
            VoidSkin(_voidA, 0, 1f);
            VoidSkin(_voidB, 3, 1f);
            _voidA = null; _voidB = null; _voidShare = 1f; _voidNext = 0f;
            _famRunner = null;
            _swLive = 0; _paneLive = 0; _laterLive = 0; _paneId = 0; _famFaults = 0;
            for (int i = 0; i < SwingCap; i++) _sw[i] = new FSwing();
            for (int i = 0; i < PaneCap; i++) _pane[i].Live = false;
            for (int i = 0; i < LaterCap; i++) _later[i].Live = false;
            for (int i = 0; i < _dbg.Length; i++) _dbg[i] = null;
            for (int i = 0; i < _dbgT.Length; i++) _dbgT[i] = -1f;
            ResetParts();
        }

        private static bool FamilyReady()
        {
            if (_offline) return true;
            if (_famRunner != null && _fRend != null) return true;
            Transform root = Root;
            if (root == null || !PartsReady()) return false;
            if (_famRunner == null) _famRunner = root.gameObject.AddComponent<BattleFxFamilyRunner>();
            return true;
        }

        // ------------------------------------------------------------------ the three calls

        /// <summary>
        /// The ribbon of a cut: one sharp ribbon between two points ON the weapon (its middle and its tip), alive for the
        /// hit window (seconds) and 0.12 s more. Power 0.5 light, 1 heavy, 1.6 charged. A second call for the same tip
        /// while its ribbon still runs keeps that ribbon instead of starting another. For the hero and for crews.
        /// </summary>
        public static void Swing(WarFamily f, Transform mid, Transform tip, float seconds, float power)
        {
            if (!_offline && (mid == null || tip == null)) return;
            if (!FamilyReady()) return;
            seconds = Mathf.Clamp(seconds, 0.02f, 3f);
            power = Mathf.Clamp(power, 0.3f, 1.6f);
            int free = -1, oldest = 0;
            for (int i = 0; i < SwingCap; i++)
            {
                if (!_sw[i].Live) { if (free < 0) free = i; continue; }
                if (!_offline && _sw[i].Tip == tip && _sw[i].Age <= _sw[i].Window + 0.03f)
                {
                    _sw[i].F = f;
                    _sw[i].Mid = mid;
                    _sw[i].Window = Mathf.Max(_sw[i].Window, _sw[i].Age + seconds);
                    _sw[i].Power = Mathf.Max(_sw[i].Power, power);
                    _sw[i].Rib = BattleFxFamilyRules.RibbonSeconds(f, _sw[i].Power);
                    return;
                }
                if (_sw[i].Age - _sw[i].Window > _sw[oldest].Age - _sw[oldest].Window) oldest = i;
            }
            int s = free >= 0 ? free : oldest;
            _sw[s] = new FSwing { Live = true, F = f, Mid = mid, Tip = tip, Window = seconds, Power = power, Rib = BattleFxFamilyRules.RibbonSeconds(f, power), Seed = (int)(FRnd() * 100000f) };
            _swLive++;
            _famAwake = true;
        }

        /// <summary>
        /// Keeps the ribbon of this tip running a little longer (call it every frame while the cut is live). False when
        /// there is no running ribbon for it: then start one with Swing.
        /// </summary>
        public static bool SwingHold(Transform tip)
        {
            if (tip == null) return false;
            for (int i = 0; i < SwingCap; i++)
            {
                if (!_sw[i].Live || _sw[i].Tip != tip || _sw[i].Age > _sw[i].Window + 0.03f) continue;
                _sw[i].Window = Mathf.Max(_sw[i].Window, _sw[i].Age + 0.05f);
                return true;
            }
            return false;
        }

        /// <summary>
        /// A blow of a family lands: Ember a wedge burst upward with orange sparks, Storm a fork star with arcs that jump
        /// to the floor, Void a pull inward and then a dull thump with violet dust, Glass a crack star with white
        /// splinters that fall. Normal points from what was hit towards who hit it. Power 0.5 light, 1 heavy, 1.6 charged.
        /// </summary>
        public static void Hit(WarFamily f, Vector3 at, Vector3 normal, float power)
        {
            if (!FamilyReady()) return;
            CamNow();
            bool calm = FCalm;
            power = Mathf.Clamp(power, 0.3f, 1.6f);
            normal = normal.sqrMagnitude < 1e-4f ? -_camFwd : normal.normalized;
            float big = 0.7f + 0.4f * power;
            switch (f)
            {
                case WarFamily.Ember:
                {
                    Vector3 axis = (Vector3.up + normal * 0.45f).normalized, side = Vector3.Cross(axis, _camFwd);
                    if (side.sqrMagnitude < 1e-4f) side = _camRight;
                    side.Normalize();
                    int n = calm ? 3 : power >= 0.9f ? 7 : 5;
                    for (int k = 0; k < n; k++)
                    {
                        int i = NewPart();
                        if (i < 0) break;
                        float lean = n < 2 ? 0f : Mathf.Lerp(-0.74f, 0.74f, k / (float)(n - 1)) + FRnd(-0.08f, 0.08f);
                        Vector3 d = (axis * Mathf.Cos(lean) + side * Mathf.Sin(lean) + normal * FRnd(-0.1f, 0.2f)).normalized;
                        float len = (0.34f + 0.26f * FRnd()) * big * (1f - 0.45f * Mathf.Abs(lean));
                        Vector3 w = Vector3.Cross(d, _camFwd);
                        if (w.sqrMagnitude < 1e-4f) w = side;
                        _fp[i].Kind = KWedge; _fp[i].F = f; _fp[i].Home = at; _fp[i].U = d * len; _fp[i].W = w.normalized * (len * FRnd(0.10f, 0.16f));
                        _fp[i].Life = FRnd(0.26f, 0.38f);
                        _fp[i].C0 = Tone(new Color(1f, 0.38f, 0.07f), 0.62f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(f), 0.7f);
                    }
                    n = BattleFxFamilyRules.Count(10, power, calm);
                    for (int k = 0; k < n; k++)
                    {
                        int i = NewPart();
                        if (i < 0) break;
                        _fp[i].Kind = KStreak; _fp[i].F = f; _fp[i].P = at + FDir() * 0.05f; _fp[i].V = axis * FRnd(1.8f, 4.4f) + FDir() * 1.3f;
                        _fp[i].Grav = 2.5f; _fp[i].Drag = 1.2f; _fp[i].Life = FRnd(0.35f, 0.6f); _fp[i].Su = 0.12f; _fp[i].Sw = 0.026f;
                        _fp[i].C0 = Tone(BattleFxFamilyRules.Core(f), 1f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(f), 0.8f);
                    }
                    break;
                }
                case WarFamily.Storm:
                {
                    int n = calm ? 4 : 6;
                    for (int k = 0; k < n; k++)
                    {
                        float a = (k + FRnd(-0.3f, 0.3f)) * 6.2832f / n, len = (0.28f + 0.30f * FRnd()) * big;
                        Vector3 d = (_camRight * Mathf.Cos(a) + _camUp * Mathf.Sin(a) + normal * 0.2f).normalized;
                        NewBolt(f, at, at + d * len, 0.016f, 0.05f, 0.15f, 0f, 4, false);
                        if ((k & 1) != 0) continue;
                        float b = a + ((k & 2) == 0 ? 0.85f : -0.85f);
                        Vector3 e = (_camRight * Mathf.Cos(b) + _camUp * Mathf.Sin(b)).normalized;
                        NewBolt(f, at + d * (len * 0.5f), at + d * (len * 0.5f) + e * (len * 0.45f), 0.010f, 0.03f, 0.15f, 0f, 3, false);
                    }
                    // Arcs that jump from the blow to the floor.
                    Vector3 g = FloorUnder(at);
                    if (at.y - g.y > 0.15f && at.y - g.y < 3.5f)
                    {
                        n = calm ? 1 : power >= 0.9f ? 3 : 2;
                        for (int k = 0; k < n; k++)
                        {
                            float a = FRnd() * 6.2832f, r = FRnd(0.35f, 0.9f);
                            Vector3 out2 = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), to = g + out2 * r + Vector3.up * 0.02f;
                            NewBolt(f, at, to, 0.020f, 0.11f, 0.2f, 0.03f * k, 6, false);
                            NewBolt(f, to, to + (out2 + new Vector3(out2.z, 0f, -out2.x) * 0.7f) * 0.2f, 0.010f, 0.03f, 0.15f, 0.03f * k + 0.03f, 2, false);
                            NewBolt(f, to, to + (out2 - new Vector3(out2.z, 0f, -out2.x) * 0.9f) * 0.16f, 0.010f, 0.03f, 0.15f, 0.03f * k + 0.03f, 2, false);
                        }
                    }
                    break;
                }
                case WarFamily.Void:
                {
                    // It darkens first: black needles are pulled into the point. The thump follows a tenth of a second later.
                    int n = calm ? 4 : 7;
                    for (int k = 0; k < n; k++)
                    {
                        int i = NewPart();
                        if (i < 0) break;
                        float a = (k + FRnd(-0.4f, 0.4f)) * 6.2832f / n;
                        _fp[i].Kind = KPull; _fp[i].F = f; _fp[i].Home = at; _fp[i].U = (_camRight * Mathf.Cos(a) + _camUp * Mathf.Sin(a) + normal * FRnd(-0.25f, 0.25f)).normalized;
                        _fp[i].Su = FRnd(0.28f, 0.66f) * big; _fp[i].Sw = FRnd(0.22f, 0.36f) * big; _fp[i].Life = BattleFxFamilyRules.VoidHush; _fp[i].Dark = true;
                        _fp[i].C0 = Tone(new Color(0.012f, 0.008f, 0.02f), 0.92f); _fp[i].C1 = Tone(BattleFxFamilyRules.Core(f), 0.7f);
                    }
                    for (int k = 0; k < LaterCap; k++)
                    {
                        if (_later[k].Live) continue;
                        _later[k] = new FLater { Live = true, At = at, N = normal, Power = power, Delay = BattleFxFamilyRules.VoidHush };
                        _laterLive++;
                        _famAwake = true;
                        break;
                    }
                    break;
                }
                default:
                {
                    // A burst of three to five clear splinters of uneven length, one of them long: each is a faceted
                    // sliver of ice (one face lit, one in shade) with one hard white line on its cut edge.
                    int n = BattleFxFamilyRules.GlassSplinters(power, calm);
                    float turn = FRnd() * 6.2832f;
                    int longest = (int)(FRnd() * n) % n;
                    for (int k = 0; k < n; k++)
                    {
                        int i = NewPart();
                        if (i < 0) break;
                        float a = turn + (k + FRnd(-0.3f, 0.3f)) * 6.2832f / n;
                        float len = BattleFxFamilyRules.GlassSplinterLength(k == longest, FRnd()) * big;
                        Vector3 d = (_camRight * Mathf.Cos(a) + _camUp * Mathf.Sin(a) + normal * 0.2f).normalized;
                        Vector3 w = Vector3.Cross(d, _camFwd);
                        if (w.sqrMagnitude < 1e-4f) w = _camRight;
                        w = w.normalized * (len * 0.11f);
                        _fp[i].Kind = KWedge; _fp[i].F = f; _fp[i].Home = at; _fp[i].U = d * len; _fp[i].W = w;
                        _fp[i].Life = FRnd(0.24f, 0.32f);
                        _fp[i].C0 = BattleFxFamilyRules.IceTone(0.85f, 0.8f); _fp[i].C1 = BattleFxFamilyRules.IceTone(0.4f, 0.55f);
                        // The hard line runs along the lit face from the root to the tip.
                        NewBolt(f, at + w * 0.3f, at + d * len, 0.011f, 0f, 0.26f, 0f, 1, true);
                    }
                    Vector3 g = FloorUnder(at);
                    n = BattleFxFamilyRules.Count(11, power, calm);
                    for (int k = 0; k < n; k++)
                    {
                        int i = NewPart();
                        if (i < 0) break;
                        Vector3 u = FDir();
                        _fp[i].Kind = KShard; _fp[i].F = f; _fp[i].P = at + FDir() * 0.06f; _fp[i].V = normal * FRnd(0.6f, 2.2f) + FDir() * 1.3f + Vector3.up * 0.8f;
                        _fp[i].Su = FRnd(0.04f, 0.10f); _fp[i].Sw = FRnd(0.008f, 0.016f); _fp[i].U = u * _fp[i].Su; _fp[i].W = Vector3.Cross(u, FDir()).normalized * _fp[i].Sw;
                        _fp[i].Om = FDir() * FRnd(6f, 14f); _fp[i].Grav = 9.8f; _fp[i].Drag = 0.3f; _fp[i].Floor = g.y < at.y ? g.y + 0.012f : float.NegativeInfinity; _fp[i].Life = FRnd(0.7f, 1f);
                        // Splinters of ice: a cut edge that cools to the aqua body. Never white.
                        _fp[i].C0 = BattleFxFamilyRules.IceTone(1f, 1f); _fp[i].C1 = BattleFxFamilyRules.IceTone(0.5f, 0.75f);
                    }
                    break;
                }
            }
            if (!_offline && f != WarFamily.Void && power >= 0.9f) Glint(at + normal * 0.25f, f, 1.1f * power, 3f, 0.1f);
        }

        /// <summary>The second half of a Void blow: black blocks that fall and violet dust, a dull thump.</summary>
        private static void Thump(Vector3 at, Vector3 normal, float power)
        {
            bool calm = FCalm;
            Vector3 g = FloorUnder(at);
            int n = BattleFxFamilyRules.Count(6, power, calm);
            for (int k = 0; k < n; k++)
            {
                int i = NewPart();
                if (i < 0) break;
                float a = FRnd() * 6.2832f;
                Vector3 u = FDir();
                _fp[i].Kind = KBlock; _fp[i].F = WarFamily.Void; _fp[i].Dark = true; _fp[i].P = at + FDir() * 0.05f;
                _fp[i].V = (_camRight * Mathf.Cos(a) + _camUp * Mathf.Sin(a)) * FRnd(0.8f, 2f) + normal * FRnd(0.2f, 0.9f) + Vector3.up * FRnd(0.3f, 1.2f);
                _fp[i].Su = FRnd(0.025f, 0.055f) * (0.8f + 0.3f * power); _fp[i].Sw = _fp[i].Su; _fp[i].U = u * _fp[i].Su; _fp[i].W = Vector3.Cross(u, FDir()).normalized * _fp[i].Su;
                _fp[i].Om = FDir() * FRnd(2f, 6f); _fp[i].Grav = 9f; _fp[i].Drag = 0.5f; _fp[i].Floor = g.y < at.y ? g.y + _fp[i].Su : float.NegativeInfinity; _fp[i].Life = FRnd(0.6f, 0.9f);
                _fp[i].C0 = Tone(new Color(0.012f, 0.008f, 0.02f), 1f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(WarFamily.Void), 0.7f);
            }
            n = BattleFxFamilyRules.Count(8, power, calm);
            for (int k = 0; k < n; k++)
            {
                int i = NewPart();
                if (i < 0) break;
                float a = FRnd() * 6.2832f;
                _fp[i].Kind = KDust; _fp[i].F = WarFamily.Void; _fp[i].P = at + FDir() * 0.08f;
                _fp[i].V = (_camRight * Mathf.Cos(a) + _camUp * Mathf.Sin(a)) * FRnd(0.3f, 0.9f) + Vector3.up * 0.15f;
                _fp[i].Drag = 2.5f; _fp[i].Life = FRnd(0.4f, 0.65f); _fp[i].Su = FRnd(0.012f, 0.022f);
                _fp[i].C0 = Tone(BattleFxFamilyRules.Deep(WarFamily.Void), 0.75f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(WarFamily.Void), 0.3f);
            }
            if (!_offline && power >= 0.9f) Glint(at + normal * 0.25f, WarFamily.Void, 0.9f * power, 2.6f, 0.1f);
        }

        /// <summary>
        /// What a hero move leaves on the ground, around a point on the floor and along the way the move went, about size
        /// metres: Ember cracks that glow and cool to black in 2.5 s, Storm a branch burn that flickers 1.5 s, Void stones
        /// that float 1.2 s, drop and leave a dent, Glass a frost patch with thin slivers for 2 s. Never a ring, a line or
        /// a cone: those are enemy signs.
        /// </summary>
        public static void Trace(WarFamily f, Vector3 ground, Vector3 along, float size)
        {
            if (!FamilyReady()) return;
            CamNow();
            bool calm = FCalm;
            size = Mathf.Clamp(size, 0.3f, 4f);
            NewMark(f, ground, along, size);
            Vector3 z = new Vector3(along.x, 0f, along.z);
            if (z.sqrMagnitude < 1e-4f) z = Vector3.forward;
            z.Normalize();
            Vector3 x = new Vector3(z.z, 0f, -z.x);
            switch (f)
            {
                case WarFamily.Ember:
                    for (int k = 0; k < (calm ? 2 : 6); k++)
                    {
                        int i = NewPart();
                        if (i < 0) break;
                        _fp[i].Kind = KStreak; _fp[i].F = f; _fp[i].P = ground + z * (FRnd(-0.3f, 0.9f) * size) + x * (FRnd(-0.1f, 0.1f) * size) + Vector3.up * 0.05f;
                        _fp[i].V = Vector3.up * FRnd(0.5f, 1.3f) + FDir() * 0.2f; _fp[i].Grav = -0.3f; _fp[i].Drag = 1f; _fp[i].Life = FRnd(0.5f, 0.9f); _fp[i].Su = 0.08f; _fp[i].Sw = 0.022f;
                        _fp[i].C0 = Tone(BattleFxFamilyRules.Core(f), 1f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(f), 0.7f);
                    }
                    break;
                case WarFamily.Storm:
                    for (int k = 0; k < (calm ? 0 : 3); k++)
                    {
                        Vector2 e = _tmpB[Mathf.Min(BattleFxFamilyRules.TraceSegments - 1, 2 + k * 5)];
                        Vector3 from = ground + x * e.x + z * e.y + Vector3.up * 0.03f;
                        NewBolt(f, from, from + Vector3.up * FRnd(0.2f, 0.4f) + FDir() * 0.08f, 0.011f, 0.05f, 0.15f, 0.1f + 0.35f * k, 3, false);
                    }
                    break;
                case WarFamily.Void:
                    for (int k = 0; k < (calm ? 3 : 6); k++)
                    {
                        int i = NewPart();
                        if (i < 0) break;
                        Vector3 u = FDir();
                        _fp[i].Kind = KFloat; _fp[i].F = f; _fp[i].Dark = true; _fp[i].Home = ground + x * (FRnd(-0.45f, 0.45f) * size) + z * (FRnd(-0.5f, 0.55f) * size);
                        _fp[i].H = FRnd(0.25f, 0.6f); _fp[i].Su = FRnd(0.04f, 0.08f); _fp[i].Sw = _fp[i].Su; _fp[i].U = u * _fp[i].Su; _fp[i].W = Vector3.Cross(u, FDir()).normalized * _fp[i].Su;
                        _fp[i].Om = FDir() * FRnd(0.4f, 1.2f); _fp[i].Life = BattleFxFamilyRules.TraceSeconds(f); _fp[i].P = _fp[i].Home;
                        _fp[i].C0 = Tone(new Color(0.012f, 0.008f, 0.02f), 1f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(f), 0.6f);
                    }
                    break;
                default:
                    for (int k = 0; k < (calm ? 3 : 6); k++)
                    {
                        int i = NewPart();
                        if (i < 0) break;
                        Vector2 e = _tmpB[Mathf.Min(BattleFxFamilyRules.TraceSegments - 1, k * 3)];
                        Vector3 up = (Vector3.up + FDir() * 0.35f).normalized, w = Vector3.Cross(up, _camFwd);
                        if (w.sqrMagnitude < 1e-4f) w = x;
                        _fp[i].Kind = KStand; _fp[i].F = f; _fp[i].Home = ground + (x * e.x + z * e.y) * 0.8f + Vector3.up * 0.03f;
                        _fp[i].U = up * (FRnd(0.10f, 0.24f) * Mathf.Clamp(size, 0.6f, 1.5f)); _fp[i].W = w.normalized * 0.012f; _fp[i].H = FRnd(0.1f, 1.2f); _fp[i].Life = BattleFxFamilyRules.TraceSeconds(f);
                        _fp[i].C0 = BattleFxFamilyRules.IceTone(1f, 0.9f); _fp[i].C1 = BattleFxFamilyRules.IceTone(0.6f, 0.7f);
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ one frame

        /// <summary>One frame of the family effects, after every body has its pose. Guarded: a fault never comes back every frame for good.</summary>
        internal static void StepFamily(float dt)
        {
            if (!_offline && (_fRend == null || _gRend == null)) return;
            if (!_famAwake || dt <= 0f) return;
            try
            {
                bool calm = FCalm;
                PartsBegin();
                StepDebug(dt);
                for (int i = 0; i < LaterCap; i++)
                {
                    if (!_later[i].Live) continue;
                    _later[i].Delay -= dt;
                    if (_later[i].Delay > 0f) continue;
                    _later[i].Live = false;
                    _laterLive--;
                    Thump(_later[i].At, _later[i].N, _later[i].Power);
                }
                StepTraces(dt, calm);
                StepSwings(dt, calm);
                StepPanes(dt, calm);
                StepPieces(dt);
                StepNeedles(dt, calm);
                PartsEnd();
                _famAwake = _swLive + _paneLive + _laterLive + _fpLive + _fbLive + _fmLive > 0 || _fn + _gn > 0 || DebugRuns();
            }
            catch (System.Exception e)
            {
                _famFaults++;
                if (_famFaults <= 3) Log.Exception("Battle family effects", e);
                if (_famFaults >= 3) ResetSwings();
            }
        }

        /// <summary>For the offline preview: where the two points of a swing are in the coming frame, given by hand instead of read from bones.</summary>
        internal static void SwingFeed(int swing, Vector3 mid, Vector3 tip)
        {
            if (swing < 0 || swing >= SwingCap) return;
            _sw[swing].Fed = true; _sw[swing].FedM = mid; _sw[swing].FedT = tip;
        }

        private static void ResetSwings()
        {
            for (int i = 0; i < SwingCap; i++) _sw[i].Live = false;
            _swLive = 0;
        }

        /// <summary>Slice u of a swing (0 the newest sample, whole numbers are samples), smoothed between the samples.</summary>
        private static void Slice(int s, int count, float u, out Vector3 mid, out Vector3 tip, out float at)
        {
            int i = Mathf.Clamp((int)u, 0, count - 1), b = s * Slices;
            float k = u - i;
            if (k < 0.001f || i >= count - 1)
            {
                mid = _swMid[b + i]; tip = _swTip[b + i]; at = _swAt[b + i];
                return;
            }
            int i0 = Mathf.Max(0, i - 1), i2 = i + 1, i3 = Mathf.Min(count - 1, i + 2);
            mid = Smooth(_swMid[b + i0], _swMid[b + i], _swMid[b + i2], _swMid[b + i3], k);
            tip = Smooth(_swTip[b + i0], _swTip[b + i], _swTip[b + i2], _swTip[b + i3], k);
            at = Mathf.Lerp(_swAt[b + i], _swAt[b + i2], k);
        }

        private static Vector3 Smooth(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * b) + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
        }

        private static void StepSwings(float dt, bool calm)
        {
            _swLive = 0;
            for (int s = 0; s < SwingCap; s++)
            {
                if (!_sw[s].Live) continue;
                FSwing w = _sw[s];
                w.Age += dt;
                bool open = w.Age <= w.Window && (w.Fed || (w.Mid != null && w.Tip != null));
                int b = s * Slices;
                Vector3 nowM = Vector3.zero, nowT = Vector3.zero;
                if (open)
                {
                    if (w.Fed) { nowM = w.FedM; nowT = w.FedT; }
                    else { nowM = w.Mid.position; nowT = w.Tip.position; }
                    int n = Mathf.Min(w.Count, Slices - 1);
                    for (int i = n; i > 0; i--) { _swMid[b + i] = _swMid[b + i - 1]; _swTip[b + i] = _swTip[b + i - 1]; _swAt[b + i] = _swAt[b + i - 1]; }
                    _swMid[b] = nowM; _swTip[b] = nowT; _swAt[b] = w.Age;
                    w.Count = Mathf.Min(w.Count + 1, Slices);
                    w.Head++;
                }
                while (w.Count > 0 && w.Age - _swAt[b + w.Count - 1] > w.Rib) w.Count--;
                if (w.Age >= w.Window + BattleFxFamilyRules.SwingTail && (w.F != WarFamily.Glass || !w.HasLast))
                {
                    _sw[s].Live = false;
                    continue;
                }
                _swLive++;
                float end = open ? 1f : 1f - Mathf.Clamp01((w.Age - w.Window) / BattleFxFamilyRules.SwingTail), strong = 0.75f + 0.25f * w.Power;
                if (w.F == WarFamily.Glass)
                {
                    // Hard panes: one is set down every 16 cm of the tip's way and hangs there.
                    if (open)
                    {
                        if (!w.HasLast) { w.HasLast = true; w.LastM = nowM; w.LastT = nowT; }
                        else if ((nowT - w.LastT).sqrMagnitude >= 0.16f * 0.16f)
                        {
                            NewPane(w.LastM, w.LastT, nowM, nowT);
                            w.LastM = nowM; w.LastT = nowT;
                        }
                        else DrawPane(w.LastM, w.LastT, nowM, nowT, 0f, _paneId + 1);
                    }
                    else if (w.HasLast)
                    {
                        w.HasLast = false;
                        if (w.Count > 0 && (_swTip[b] - w.LastT).sqrMagnitude > 0.03f * 0.03f) NewPane(w.LastM, w.LastT, _swMid[b], _swTip[b]);
                    }
                    _sw[s] = w;
                    continue;
                }
                int steps = (w.Count - 1) * SwingSub;
                if (w.Count >= 2)
                {
                    Vector3 m0, t0, m1, t1;
                    float a0, a1;
                    Slice(s, w.Count, 0f, out m0, out t0, out a0);
                    int seed = calm ? w.Seed + w.Head : w.Seed + _fFrame * 77;
                    float flick = calm || w.F != WarFamily.Storm ? 1f : BattleFxFamilyRules.Hash(_fFrame, w.Seed) > 0.3f ? 1f : 0.35f, wild = 0.045f * (0.7f + 0.5f * w.Power);
                    Vector3 j0 = t0;
                    for (int j = 1; j <= steps; j++)
                    {
                        Slice(s, w.Count, j / (float)SwingSub, out m1, out t1, out a1);
                        float f0 = Mathf.Clamp01((w.Age - a0) / w.Rib), f1 = Mathf.Clamp01((w.Age - a1) / w.Rib);
                        int id = w.Head * SwingSub - j;
                        switch (w.F)
                        {
                            case WarFamily.Ember:
                            {
                                float k0 = Mathf.Pow(1f - f0, 1.3f) * end * strong, k1 = Mathf.Pow(1f - f1, 1.3f) * end * strong;
                                Vector3 l0 = Vector3.up * (f0 * f0 * 0.10f), l1 = Vector3.up * (f1 * f1 * 0.10f);
                                Vector3 i0 = Vector3.Lerp(m0, t0, 0.55f + 0.45f * BattleFxFamilyRules.Tear(f0, id + 1)) + l0, i1 = Vector3.Lerp(m1, t1, 0.55f + 0.45f * BattleFxFamilyRules.Tear(f1, id)) + l1;
                                // Kept under the point where red and orange would burn out to yellow or white.
                                Color deep = BattleFxFamilyRules.Deep(w.F), body = new Color(0.62f, 0.085f, 0.01f), hot = new Color(0.92f, 0.34f, 0.06f);
                                Vector3 e0 = Vector3.Lerp(t0, m0, 0.07f) + l0, e1 = Vector3.Lerp(t1, m1, 0.07f) + l1;
                                if (Vector3.Dot(i0 - e0, m0 - t0) < 0f) i0 = e0;
                                if (Vector3.Dot(i1 - e1, m1 - t1) < 0f) i1 = e1;
                                FQuad(false, i0, e0, e1, i1, Tone(deep, 0f), Tone(body, 0.72f * k0), Tone(body, 0.72f * k1), Tone(deep, 0f));
                                // The cutting edge itself: a thin hot band on the tip.
                                FQuad(false, e0, t0 + l0, t1 + l1, e1, Tone(hot, 0.85f * k0), Tone(hot, 0.95f * k0), Tone(hot, 0.95f * k1), Tone(hot, 0.85f * k1));
                                break;
                            }
                            case WarFamily.Storm:
                            {
                                float k0 = (1f - f0) * end * flick * strong, k1 = (1f - f1) * end * flick * strong;
                                Vector3 j1 = t1 + (_camRight * BattleFxFamilyRules.Jag(seed, j, steps + 1) + _camUp * BattleFxFamilyRules.Jag(seed + 5, j, steps + 1)) * wild;
                                FLine(false, j0, j1, 0.070f, 0.070f, Tone(BattleFxFamilyRules.Deep(w.F), 0.55f * k0), Tone(BattleFxFamilyRules.Deep(w.F), 0.55f * k1));
                                FLine(false, j0, j1, 0.024f, 0.022f, Tone(BattleFxFamilyRules.Core(w.F), k0), Tone(BattleFxFamilyRules.Core(w.F), k1));
                                j0 = j1;
                                break;
                            }
                            default:
                            {
                                float k0 = Mathf.Pow(1f - f0, 0.8f) * end, k1 = Mathf.Pow(1f - f1, 0.8f) * end, rim = Mathf.Clamp01((w.Age - 0.04f) / 0.05f) * _voidShare * strong;
                                Vector3 l0 = Vector3.up * (f0 * 0.04f), l1 = Vector3.up * (f1 * 0.04f), i0 = Vector3.Lerp(m0, t0, 0.5f) + l0, i1 = Vector3.Lerp(m1, t1, 0.5f) + l1;
                                Color black = new Color(0.015f, 0.008f, 0.03f), violet = BattleFxFamilyRules.Core(w.F);
                                FQuad(true, i0, t0 + l0, t1 + l1, i1, Tone(black, 0f), Tone(black, k0), Tone(black, k1), Tone(black, 0f));
                                Vector3 o0 = t0 + (t0 - m0).normalized * 0.075f + l0, o1 = t1 + (t1 - m1).normalized * 0.075f + l1;
                                FQuad(false, t0 + l0, o0, o1, t1 + l1, Tone(violet, k0 * rim), Tone(violet, 0.6f * k0 * rim), Tone(violet, 0.6f * k1 * rim), Tone(violet, k1 * rim));
                                break;
                            }
                        }
                        m0 = m1; t0 = t1; a0 = a1;
                    }
                }
                if (open && w.F == WarFamily.Storm)
                {
                    // The weapon itself crackles, and short forks leave its path.
                    int seed = calm ? w.Seed : w.Seed + _fFrame * 53;
                    Vector3 last = nowM;
                    for (int k = 1; k <= 3; k++)
                    {
                        Vector3 to = Vector3.Lerp(nowM, nowT, k / 3f) + (_camRight * BattleFxFamilyRules.Jag(seed, k, 3) + _camUp * BattleFxFamilyRules.Jag(seed + 9, k, 3)) * 0.03f;
                        FLine(false, last, to, 0.014f, 0.014f, Tone(BattleFxFamilyRules.Core(w.F), 0.9f * strong), Tone(BattleFxFamilyRules.Core(w.F), 0.9f * strong));
                        last = to;
                    }
                    for (int k = 0; k < (calm ? 1 : 2) && w.Count >= 2; k++)
                    {
                        Vector3 from = _swTip[b + (int)(BattleFxFamilyRules.Hash(seed, 30 + k) * (w.Count - 1))];
                        Vector3 d = new Vector3(BattleFxFamilyRules.Signed(seed, 40 + k), BattleFxFamilyRules.Signed(seed, 50 + k), BattleFxFamilyRules.Signed(seed, 60 + k)) * (0.12f + 0.14f * w.Power);
                        FLine(false, from, from + d * 0.55f + _camUp * 0.03f, 0.012f, 0.010f, Tone(BattleFxFamilyRules.Core(w.F), 0.9f), Tone(BattleFxFamilyRules.Core(w.F), 0.8f));
                        FLine(false, from + d * 0.55f + _camUp * 0.03f, from + d, 0.010f, 0.003f, Tone(BattleFxFamilyRules.Core(w.F), 0.8f), Tone(BattleFxFamilyRules.Deep(w.F), 0.5f));
                    }
                }
                if (open && w.Count >= 2 && (w.F == WarFamily.Ember || w.F == WarFamily.Void))
                {
                    // The tail tears into sparks that rise (Ember), or lifts dust (Void).
                    w.Debt += dt * (w.F == WarFamily.Ember ? 80f : 22f) * w.Power * (calm ? 0.4f : 1f);
                    while (w.Debt >= 1f)
                    {
                        w.Debt -= 1f;
                        int i = NewPart();
                        if (i < 0) { w.Debt = 0f; break; }
                        int at = b + Mathf.Min(w.Count - 1, 1 + (int)(FRnd() * (w.Count - 1)));
                        Vector3 p = Vector3.Lerp(_swMid[at], _swTip[at], FRnd(0.3f, 1f));
                        _fp[i].F = w.F; _fp[i].P = p;
                        if (w.F == WarFamily.Ember)
                        {
                            _fp[i].Kind = KStreak; _fp[i].V = Vector3.up * FRnd(1f, 2.6f) + FDir() * 0.5f + (_swTip[b] - _swTip[b + 1]) * (0.15f / Mathf.Max(0.004f, _swAt[b] - _swAt[b + 1]));
                            _fp[i].Grav = -0.8f; _fp[i].Drag = 2f; _fp[i].Life = FRnd(0.3f, 0.55f); _fp[i].Su = 0.10f; _fp[i].Sw = 0.024f;
                            _fp[i].C0 = Tone(BattleFxFamilyRules.Core(w.F), 1f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(w.F), 0.8f);
                        }
                        else
                        {
                            _fp[i].Kind = KDust; _fp[i].V = Vector3.up * FRnd(0.25f, 0.6f) + FDir() * 0.15f; _fp[i].Drag = 1f; _fp[i].Life = FRnd(0.45f, 0.7f); _fp[i].Su = FRnd(0.010f, 0.018f);
                            _fp[i].C0 = Tone(BattleFxFamilyRules.Deep(w.F), 0.8f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(w.F), 0.35f);
                        }
                    }
                }
                _sw[s] = w;
            }
        }

        // ------------------------------------------------------------------ the panes of Glass

        private static void NewPane(Vector3 m0, Vector3 t0, Vector3 m1, Vector3 t1)
        {
            _paneId++;
            for (int i = 0; i < PaneCap; i++)
            {
                if (_pane[i].Live) continue;
                _pane[i] = new FPane { Live = true, M0 = m0, T0 = t0, M1 = m1, T1 = t1, Id = _paneId };
                _paneLive++;
                _famAwake = true;
                return;
            }
            _fDropped++;
        }

        private static void StepPanes(float dt, bool calm)
        {
            if (_paneLive == 0) return;
            _paneLive = 0;
            for (int i = 0; i < PaneCap; i++)
            {
                if (!_pane[i].Live) continue;
                _pane[i].Age += dt;
                FPane p = _pane[i];
                if (p.Age < BattleFxFamilyRules.PaneHang)
                {
                    _paneLive++;
                    DrawPane(p.M0, p.T0, p.M1, p.T1, p.Age, p.Id);
                    continue;
                }
                // It breaks: splinters that keep its place for a blink and fall.
                _pane[i].Live = false;
                Vector3 c = (p.M0 + p.T0 + p.M1 + p.T1) * 0.25f;
                for (int k = 0; k < (calm ? 2 : 3); k++)
                {
                    int n = NewPart();
                    if (n < 0) break;
                    Vector3 corner = k == 0 ? p.T0 : k == 1 ? p.T1 : p.M1, u = (corner - c) * 0.38f, w = Vector3.Cross(u, Vector3.Cross(p.T1 - p.M0, p.T0 - p.M1));
                    _fp[n].Kind = KShard; _fp[n].F = WarFamily.Glass; _fp[n].P = Vector3.Lerp(c, corner, 0.45f); _fp[n].Su = Mathf.Max(0.02f, u.magnitude); _fp[n].Sw = _fp[n].Su * 0.42f;
                    _fp[n].U = u.normalized * _fp[n].Su; _fp[n].W = (w.sqrMagnitude < 1e-8f ? _camRight : w.normalized) * _fp[n].Sw;
                    _fp[n].V = (corner - c) * FRnd(0.6f, 1.6f) + FDir() * 0.25f; _fp[n].Om = FDir() * FRnd(3f, 9f); _fp[n].Grav = 6f; _fp[n].Drag = 0.5f; _fp[n].Life = FRnd(0.3f, 0.45f);
                    _fp[n].C0 = Tone(k == 0 ? BattleFxFamilyRules.IcePrism(p.Id) : BattleFxFamilyRules.IceEdge, 0.5f); _fp[n].C1 = BattleFxFamilyRules.IceTone(0.5f, 0.25f);
                }
            }
        }

        /// <summary>
        /// One thin sheet of ice between two places of the weapon. A sheet you see through: an aqua body that covers at most
        /// a third of what is behind it and thins out fast, a darker teal towards the hand, one bright cut edge with a dark
        /// line beside it (so it reads against a day sky), a small split of cold colours outside that edge, and a few facet
        /// lines inside. Seen edge on, the lines inside are left out, so the sheets never pile up into a bar.
        /// </summary>
        private static void DrawPane(Vector3 m0, Vector3 t0, Vector3 m1, Vector3 t1, float age, int id)
        {
            Vector3 c = (m0 + t0 + m1 + t1) * 0.25f;
            // Each pane stands a little apart from the next, so the row reads as panes and not as one ribbon.
            m0 = Vector3.Lerp(m0, c, 0.07f); t0 = Vector3.Lerp(t0, c, 0.07f); m1 = Vector3.Lerp(m1, c, 0.07f); t1 = Vector3.Lerp(t1, c, 0.07f);
            bool calm = FCalm;
            float cover = BattleFxFamilyRules.PaneCover(age), keep = BattleFxFamilyRules.PaneEdge(age);
            Vector3 flat = Vector3.Cross(t1 - m0, t0 - m1), eye = _camPos - c;
            float fm = flat.magnitude, em = eye.magnitude;
            float inside = fm > 1e-7f && em > 1e-5f ? BattleFxFamilyRules.PaneInside(Vector3.Dot(flat, eye) / (fm * em)) : 0f;
            // The colour goes through the family light, which is twice as bright as a white wall: the body is written at
            // half, so it stains what is behind it aqua instead of lighting it up.
            Color body = BattleFxFamilyRules.IceTone(0.5f, 1f), thin = BattleFxFamilyRules.IceTone(0.62f, 1f), deep = BattleFxFamilyRules.IceDeep, edge = BattleFxFamilyRules.IceEdge;
            body = new Color(body.r * 0.5f, body.g * 0.5f, body.b * 0.5f); thin = new Color(thin.r * 0.6f, thin.g * 0.6f, thin.b * 0.6f);
            // The teal under it: deepest at the hand, nothing at the cut edge.
            FQuad(true, m0, t0, t1, m1, Tone(deep, 0.80f * cover * inside), Tone(deep, 0f), Tone(deep, 0f), Tone(deep, 0.80f * cover * inside));
            FQuad(false, m0, t0, t1, m1, Tone(body, 0.55f * cover * inside), Tone(thin, cover * inside), Tone(thin, cover * inside), Tone(body, 0.55f * cover * inside));
            // The cut edge, a dark line inside it and the split of colour outside it.
            Vector3 out0 = t0 - m0, out1 = t1 - m1;
            float l0 = out0.magnitude, l1 = out1.magnitude;
            out0 = l0 > 1e-5f ? out0 / l0 : Vector3.zero; out1 = l1 > 1e-5f ? out1 / l1 : Vector3.zero;
            FLine(true, t0 - out0 * 0.014f, t1 - out1 * 0.014f, 0.014f, 0.014f, Tone(deep, 0.60f * keep), Tone(deep, 0.60f * keep));
            FLine(false, t0, t1, 0.011f, 0.011f, Tone(edge, keep), Tone(edge, keep));
            if (!calm)
            {
                Color p0 = BattleFxFamilyRules.IcePrism(id), p1 = BattleFxFamilyRules.IcePrism(id + 1);
                FLine(false, t0 + out0 * 0.010f, t1 + out1 * 0.010f, 0.006f, 0.006f, Tone(p0, 0.70f * keep), Tone(p0, 0.70f * keep));
                FLine(false, t0 + out0 * 0.018f, t1 + out1 * 0.018f, 0.005f, 0.005f, Tone(p1, 0.45f * keep), Tone(p1, 0.45f * keep));
            }
            if (inside > 0.02f)
            {
                float k = keep * inside;
                FLine(false, m1, t1, 0.006f, 0.008f, Tone(edge, 0.30f * k), Tone(edge, 0.70f * k));
                FLine(false, m0, t0, 0.004f, 0.005f, Tone(thin, 0.25f * k), Tone(edge, 0.40f * k));
                if (!calm)
                {
                    // Facet lines: a kite from the hand side to the middle of the cut edge, and one line across.
                    Vector3 top = (t0 + t1) * 0.5f, a = Vector3.Lerp(m0, t0, 0.55f), b = Vector3.Lerp(m1, t1, 0.55f);
                    FLine(false, m0, top, 0.003f, 0.004f, Tone(edge, 0.12f * k), Tone(edge, 0.42f * k));
                    FLine(false, top, m1, 0.004f, 0.003f, Tone(edge, 0.42f * k), Tone(edge, 0.12f * k));
                    FLine(false, a, b, 0.003f, 0.003f, Tone(edge, 0.26f * k), Tone(edge, 0.26f * k));
                }
            }
            // One glint that runs along the cut edge while the pane is new.
            float run = age / 0.1f;
            if (run >= 0f && run < 1f)
            {
                Vector3 g0 = Vector3.Lerp(t0, t1, Mathf.Clamp01(run - 0.12f)), g1 = Vector3.Lerp(t0, t1, Mathf.Clamp01(run + 0.12f));
                FLine(false, g0, g1, 0.020f, 0.020f, Tone(edge, 1f), Tone(edge, 1f));
            }
        }

        // ------------------------------------------------------------------ Void crystal at night

        /// <summary>Twice a second: Void crystal (gauntlets, crews, beaten bodies) shows 0.6 of its day light at night.</summary>
        private static void StepVoidNight(float dt)
        {
            _voidNext -= dt;
            if (_voidNext > 0f) return;
            _voidNext = 0.5f;
            float share = BattleFxFamilyRules.VoidShare(Game.Atmo != null ? Game.Atmo.NightFactor : 0f);
            if (Mathf.Abs(share - _voidShare) < 0.01f && _voidA != null) return;
            _voidShare = share;
            Material a = LookArmShape.Skin("void"), b = LookArmShape.Skin("voidlit");
            if (a != _voidA) { _voidA = a; VoidKeep(a, 0); }
            if (b != _voidB) { _voidB = b; VoidKeep(b, 3); }
            VoidSkin(_voidA, 0, share);
            VoidSkin(_voidB, 3, share);
        }

        private static void VoidKeep(Material m, int at)
        {
            if (m == null || !m.HasProperty("_HeartColor") || !m.HasProperty("_HotColor") || !m.HasProperty("_EmissionColor")) return;
            _voidBase[at] = m.GetColor("_EmissionColor"); _voidBase[at + 1] = m.GetColor("_HeartColor"); _voidBase[at + 2] = m.GetColor("_HotColor");
        }

        private static void VoidSkin(Material m, int at, float share)
        {
            if (m == null || !m.HasProperty("_HeartColor") || !m.HasProperty("_HotColor") || !m.HasProperty("_EmissionColor")) return;
            Color e = _voidBase[at], h = _voidBase[at + 1], t = _voidBase[at + 2];
            m.SetColor("_EmissionColor", new Color(e.r * share, e.g * share, e.b * share, e.a));
            m.SetColor("_HeartColor", new Color(h.r * share, h.g * share, h.b * share, h.a));
            m.SetColor("_HotColor", new Color(t.r * share, t.g * share, t.b * share, t.a));
        }

        // ------------------------------------------------------------------ for pictures

        /// <summary>
        /// Shows a family look 2.5 m in front of the camera, at once: family 0 Ember, 1 Storm, 2 Void, 3 Glass (anything
        /// else: all four side by side); what 0 a swing, 1 a hit, 2 a ground trace, 3 all three.
        /// </summary>
        public static void DebugFamily(int family, int what)
        {
            if (!FamilyReady()) return;
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            Vector3 eye = cam != null ? cam.position : (Game.Player != null ? Game.Player.ChestPosition : Vector3.zero);
            Vector3 fwd = cam != null ? cam.forward : Vector3.forward, flat = new Vector3(fwd.x, 0f, fwd.z);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 right = new Vector3(flat.z, 0f, -flat.x);
            bool all = family < 0 || family > 3;
            for (int i = all ? 0 : family; i <= (all ? 3 : family); i++)
            {
                WarFamily f = (WarFamily)i;
                Vector3 at = eye + flat * 2.5f + right * (all ? (i - 1.5f) * 1.7f : 0f), gn, ground = Ground(at, out gn);
                if (ground.y >= at.y) ground = at - Vector3.up * 1.4f;
                Vector3 chest = new Vector3(at.x, ground.y + 1.25f, at.z);
                if (what == 1 || what == 3) Hit(f, chest + right * (what == 3 ? 0.5f : 0f), -flat, 1f);
                if (what == 2 || what == 3) Trace(f, ground, flat, 1.2f);
                if (what != 0 && what != 3) continue;
                if (_dbg[i * 2] == null)
                {
                    _dbg[i * 2] = new GameObject("Family debug mid " + i).transform;
                    _dbg[i * 2 + 1] = new GameObject("Family debug tip " + i).transform;
                    _dbg[i * 2].SetParent(Root, false);
                    _dbg[i * 2 + 1].SetParent(Root, false);
                }
                _dbgPivot[i] = chest - right * (what == 3 ? 0.35f : 0f) + Vector3.up * 0.1f;
                _dbgRight[i] = right;
                _dbgUp[i] = Vector3.up;
                _dbgT[i] = 0f;
                _famAwake = true;
                PlaceDebug(i);
                Swing(f, _dbg[i * 2], _dbg[i * 2 + 1], 0.26f, 1f);
            }
        }

        private static bool DebugRuns()
        {
            for (int i = 0; i < 4; i++) if (_dbgT[i] >= 0f) return true;
            return false;
        }

        private static void StepDebug(float dt)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_dbgT[i] < 0f) continue;
                _dbgT[i] += dt;
                if (_dbgT[i] > 0.3f || _dbg[i * 2] == null) { _dbgT[i] = -1f; continue; }
                PlaceDebug(i);
            }
        }

        /// <summary>A slash from the upper left to the lower right, like a blade of 1.1 m on an arm.</summary>
        private static void PlaceDebug(int i)
        {
            float a = Mathf.Lerp(-1.25f, 1.35f, Mathf.Clamp01(_dbgT[i] / 0.26f));
            Vector3 d = _dbgRight[i] * Mathf.Sin(a) + _dbgUp[i] * Mathf.Cos(a);
            _dbg[i * 2].position = _dbgPivot[i] + d * 0.5f;
            _dbg[i * 2 + 1].position = _dbgPivot[i] + d * 1.1f;
        }
    }

    /// <summary>Moves the family effects along after every body has its pose (the gauntlets follow the bones at 2100), so a ribbon sits on the weapon of this very frame.</summary>
    [DefaultExecutionOrder(2200)]
    public sealed class BattleFxFamilyRunner : MonoBehaviour
    {
        private void LateUpdate() { BattleFx.StepFamily(Time.deltaTime); }
    }
}
