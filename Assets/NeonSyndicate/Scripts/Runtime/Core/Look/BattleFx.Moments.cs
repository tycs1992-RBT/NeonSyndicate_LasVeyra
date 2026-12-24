using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The three moments of a fight nobody may miss, and the small ones beside them. Catch: the bolt stops in front of the
    /// off hand, winds into it in three turns, and the arm wears a crystal of the caught colour with three shards circling
    /// it until the charge is spent. Slip: a ghost of glass panes stays where he stood, the blow goes through it and breaks
    /// it. Clash: the picture of its end. Parry: one small check mark of light. Every moment is one painted sheet (one draw
    /// call) plus at most three pooled crystals, runs on real time and is gone within its seconds.
    /// </summary>
    public static partial class BattleFx
    {
        private const int MomentCap = 6, SheetQuads = 320;
        private const int MomentCatch = 0, MomentSlip = 1, MomentParry = 2, MomentClashEnd = 3, MomentClashArc = 4, MomentClashDemo = 5;

        private static readonly MomentBody[] _moments = new MomentBody[MomentCap];
        private static int[] _sheetTris;
        private static MomentBody _caught;
        private static int _debugTurn;
        private static float _clashEndedAt = -9f;

        /// <summary>Forgets every moment and the flash. BattleFx.ResetStatics calls it (through ResetAnswers).</summary>
        internal static void ResetMoments()
        {
            for (int i = 0; i < MomentCap; i++) _moments[i] = null;
            _sheetTris = null;
            _caught = null;
            _debugTurn = 0;
            _clashEndedAt = -9f;
            ResetFlash();
        }

        private static int[] SheetTris
        {
            get
            {
                if (_sheetTris == null)
                {
                    _sheetTris = new int[SheetQuads * 6];
                    for (int q = 0; q < SheetQuads; q++)
                    {
                        int v = q * 4, t = q * 6;
                        _sheetTris[t] = v; _sheetTris[t + 1] = v + 1; _sheetTris[t + 2] = v + 2;
                        _sheetTris[t + 3] = v; _sheetTris[t + 4] = v + 2; _sheetTris[t + 5] = v + 3;
                    }
                }
                return _sheetTris;
            }
        }

        private static float Hash(int a, int b)
        {
            float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        // ------------------------------------------------------------------ what the builder calls

        /// <summary>The same as Answer, with the arm that answers: the forearm and the hand of the off arm for a Catch.</summary>
        public static void Answer(BattleAnswer a, Vector3 at, Vector3 from, WarFamily f, float size, Transform forearm, Transform hand)
        {
            if (a == BattleAnswer.Catch && forearm != null && hand != null) Catch(forearm, hand, from, f, PlayerCombat.CaughtSeconds, size);
            else Answer(a, at, from, f, size);
        }

        /// <summary>
        /// A bolt is caught by this arm: it stops in front of the palm, winds in, and the forearm wears the caught crystal
        /// for holdSeconds or until CatchSpent. On the player the look follows PlayerCombat.HasCaught by itself.
        /// </summary>
        public static void Catch(Transform forearm, Transform hand, Vector3 from, WarFamily f, float holdSeconds, float size)
        {
            if (Root == null || hand == null) return;
            MomentBody m = PutMoment(MomentCatch, f, Mine, hand.position, from - hand.position, size);
            if (m == null) return;
            m.Arm = forearm;
            m.Hand = hand;
            m.Hold = Mathf.Max(0f, holdSeconds);
            PlayerController player = Game.Player;
            m.OnPlayer = player != null && player.Rig != null && player.Rig.HandL == hand;
            if (_caught != null && _caught != m && _caught.Live) _caught.Free();
            _caught = m;
        }

        /// <summary>The caught bolt goes into a blow: the crystal on the arm bursts and its shards fly that way.</summary>
        public static void CatchSpent(Vector3 toward)
        {
            if (_caught != null && _caught.Live && _caught.Kind == MomentCatch) _caught.Spend(true, toward);
        }

        /// <summary>
        /// Plays one moment at the player for a picture: 0 Catch, 1 Slip, 2 Clash won, 3 Clash lost, 4 Parry, 5 Guard. Each
        /// call takes the next family, Ember, Storm, Void, Glass.
        /// </summary>
        public static void DebugMoment(int what)
        {
            PlayerController player = Game.Player;
            if (player == null || Root == null) return;
            WarFamily f = (WarFamily)(_debugTurn & 3);
            _debugTurn++;
            Vector3 ahead = new Vector3(player.transform.forward.x, 0f, player.transform.forward.z).normalized, chest = player.ChestPosition;
            Transform arm = player.Rig != null ? player.Rig.ForearmL : null, hand = player.Rig != null ? player.Rig.HandL : null;
            switch (what)
            {
                case 0:
                    if (hand != null)
                    {
                        Catch(arm, hand, hand.position + ahead * 4f, f, 3f, 1f);
                        if (_caught != null) _caught.OnPlayer = false;
                        ScreenVignette(Tint(f), AnswerFeel.Of(BattleAnswer.Catch, Calm).Vignette, 0.3f);
                    }
                    else Answer(BattleAnswer.Catch, chest + ahead * 0.5f, chest + ahead * 4f, f, 1f);
                    break;
                case 1: Answer(BattleAnswer.Slip, chest, chest + ahead * 2f, f, 1f); break;
                case 2:
                case 3:
                    MomentBody m = PutMoment(MomentClashDemo, Mine, f == Mine ? (WarFamily)(((int)f + 1) & 3) : f, chest + ahead * 0.5f, ahead, 1f);
                    if (m != null) m.Won = what == 2;
                    break;
                case 4: Answer(BattleAnswer.Parry, chest + ahead * 0.5f, chest + ahead * 2f, f, 1f); break;
                default: Answer(BattleAnswer.Guard, chest + ahead * 0.5f, chest + ahead * 2f, f, 1f); break;
            }
        }

        // ------------------------------------------------------------------ the pool

        private static MomentBody PutMoment(int kind, WarFamily f, WarFamily other, Vector3 at, Vector3 back, float size)
        {
            if (Root == null) return null;
            MomentBody best = null;
            for (int i = 0; i < MomentCap; i++)
            {
                MomentBody m = _moments[i];
                if (m == null || m.Root == null)
                {
                    m = new MomentBody(i);
                    _moments[i] = m;
                }
                if (!m.Live) { best = m; break; }
                // The loaded arm is never taken away for something else; of the rest the oldest gives way.
                if (m == _caught && m.Kind == MomentCatch) continue;
                if (best == null || m.Left < best.Left) best = m;
            }
            if (best == null) return null;
            if (best.Live) best.Free();
            best.Begin(kind, f, other, at, back, size);
            return best;
        }

        private static void StepMoments()
        {
            if (GameTime.Paused) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            for (int i = 0; i < MomentCap; i++)
            {
                MomentBody m = _moments[i];
                if (m != null && m.Live) m.Step(dt);
            }
        }

        // ------------------------------------------------------------------ the crystals of the loaded arm

        /// <summary>
        /// The crystal an arm wears after a Catch, around a forearm that runs from 0 to minus 1 along y: wedges for Ember,
        /// needles for Storm, blocks for Void, blades for Glass, all swept back towards the elbow.
        /// </summary>
        private static Mesh SheathMesh(WarFamily f)
        {
            return Kept("sheath " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                int count = f == WarFamily.Ember ? 9 : f == WarFamily.Storm ? 14 : f == WarFamily.Void ? 6 : 7;
                float thick = f == WarFamily.Ember ? 0.30f : f == WarFamily.Storm ? 0.14f : f == WarFamily.Void ? 0.52f : 0.22f;
                for (int k = 0; k < count; k++)
                {
                    float a = k * 2.39996f, y = -(0.12f + 0.78f * (k + 0.5f) / count);
                    Vector3 r = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float h = f == WarFamily.Void ? 0.95f + 0.2f * (k % 2) : f == WarFamily.Storm ? 1.5f + 0.2f * (k % 4) : 1.3f + 0.2f * (k % 3);
                    LookGear.Shard(p, n, t, r * 0.5f + Vector3.up * y, (r * 0.8f + Vector3.up * 0.6f).normalized, thick, h, a);
                }
                return Bake(p, n, t);
            });
        }

        /// <summary>One to three shards on a circle of radius one around the y axis, a third of a turn apart, tips towards the hand.</summary>
        private static Mesh OrbitMesh(WarFamily f, int shards)
        {
            shards = Mathf.Clamp(shards, 1, AnswerFeel.CatchShards);
            return Kept("orbit " + f + shards, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                float thick = f == WarFamily.Ember ? 0.16f : f == WarFamily.Storm ? 0.11f : f == WarFamily.Void ? 0.22f : 0.14f;
                for (int k = 0; k < shards; k++)
                {
                    float a = k * Mathf.PI * 2f / AnswerFeel.CatchShards;
                    LookGear.Shard(p, n, t, new Vector3(Mathf.Cos(a), 0.42f, Mathf.Sin(a)), Vector3.down, thick, 0.84f, a);
                }
                return Bake(p, n, t);
            });
        }

        // ------------------------------------------------------------------ one painted sheet

        /// <summary>
        /// One mesh that is painted anew every frame from flat pieces that face the camera: lines with a hot middle, kites,
        /// arcs. Corners carry their own colour, so a whole moment is one draw call. Nothing is allocated while it runs.
        /// </summary>
        internal sealed class MomentSheet
        {
            public readonly MeshRenderer Render;
            /// <summary>Where the camera is and how it stands, read once a frame in Begin.</summary>
            public Vector3 Eye, Right, Up, Ahead;

            private readonly Mesh _mesh;
            private readonly Vector3[] _v = new Vector3[SheetQuads * 4];
            private readonly Color32[] _c = new Color32[SheetQuads * 4];
            private Vector3 _origin;
            private float _light;
            private bool _plain;
            private int _n;

            public MomentSheet(Transform parent)
            {
                Render = Part("Moment sheet", parent, null, TellMat);
                _mesh = new Mesh { name = "Battle moment sheet" };
                _mesh.MarkDynamic();
                Render.GetComponent<MeshFilter>().sharedMesh = _mesh;
                Render.enabled = false;
            }

            /// <summary>Starts a new frame around this point of the world.</summary>
            public void Begin(Vector3 origin)
            {
                _n = 0;
                _origin = origin;
                _light = AnswerFeel.Light(Calm);
                _plain = _tellPlain;
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Transform t = cam.transform;
                    Eye = t.position; Right = t.right; Up = t.up; Ahead = t.forward;
                }
                else
                {
                    Eye = origin + new Vector3(0f, 1.5f, -4f); Right = Vector3.right; Up = Vector3.up; Ahead = Vector3.forward;
                }
                Render.transform.SetPositionAndRotation(origin, Quaternion.identity);
            }

            /// <summary>Shows what was painted since Begin.</summary>
            public void End()
            {
                if (_n == 0) { Render.enabled = false; return; }
                _mesh.Clear();
                _mesh.SetVertices(_v, 0, _n);
                _mesh.SetColors(_c, 0, _n);
                _mesh.SetTriangles(SheetTris, 0, _n / 4 * 6, 0, false);
                _mesh.bounds = new Bounds(Vector3.zero, new Vector3(16f, 16f, 16f));
                Render.enabled = true;
            }

            public void Hide() { Render.enabled = false; }

            /// <summary>A colour for a corner. bright 1 glows fully, alpha is how much it covers what lies behind.</summary>
            public Color32 Ink(Color c, float bright, float alpha)
            {
                float k = Mathf.Max(0f, bright) * _light;
                if (_plain) return new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha * Mathf.Min(1f, k)));
                return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), Mathf.Clamp01(alpha));
            }

            /// <summary>Black that covers: the heart of everything Void.</summary>
            public Color32 Dark(float alpha) { return new Color(0f, 0f, 0f, Mathf.Clamp01(alpha)); }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
            {
                if (_n + 4 > _v.Length) return;
                _v[_n] = a - _origin; _v[_n + 1] = b - _origin; _v[_n + 2] = c - _origin; _v[_n + 3] = d - _origin;
                _c[_n] = ca; _c[_n + 1] = cb; _c[_n + 2] = cc; _c[_n + 3] = cd;
                _n += 4;
            }

            private bool Side(Vector3 a, Vector3 b, out Vector3 side)
            {
                side = Vector3.Cross(b - a, Eye - (a + b) * 0.5f);
                float m = side.magnitude;
                if (m < 1e-7f) return false;
                side /= m;
                return true;
            }

            /// <summary>A plain band from a to b that faces the camera, half widths wa and wb.</summary>
            public void Line(Vector3 a, Vector3 b, float wa, float wb, Color32 ca, Color32 cb)
            {
                Vector3 s;
                if (!Side(a, b, out s)) return;
                Quad(a - s * wa, a + s * wa, b + s * wb, b - s * wb, ca, ca, cb, cb);
            }

            /// <summary>A band with a hot middle whose edges fade to nothing: a sharp line of light, never a blob.</summary>
            public void Glow(Vector3 a, Vector3 b, float wa, float wb, Color core, Color rim, float bright, float alphaA, float alphaB)
            {
                Vector3 s;
                if (!Side(a, b, out s)) return;
                Color32 ma = Ink(core, bright, alphaA), mb = Ink(core, bright, alphaB), ea = Ink(rim, bright, 0f), eb = Ink(rim, bright, 0f);
                Quad(a - s * wa, a, b, b - s * wb, ea, ma, mb, eb);
                Quad(a, a + s * wa, b + s * wb, b, ma, ea, eb, mb);
            }

            /// <summary>A line in the way of a family: Void is black stone with violet only on its edge, the others a hot core in their colour.</summary>
            public void Bar(WarFamily f, Vector3 a, Vector3 b, float wa, float wb, float bright, float alphaA, float alphaB)
            {
                if (f == WarFamily.Void)
                {
                    Line(a, b, wa * 0.62f, wb * 0.62f, Dark(0.85f * alphaA), Dark(0.85f * alphaB));
                    Vector3 s;
                    if (!Side(a, b, out s)) return;
                    Color violet = BattleFx.Hot(f);
                    Glow(a + s * wa * 0.7f, b + s * wb * 0.7f, wa * 0.42f, wb * 0.42f, violet, BattleFx.Tint(f), bright, alphaA, alphaB);
                    Glow(a - s * wa * 0.7f, b - s * wb * 0.7f, wa * 0.42f, wb * 0.42f, violet, BattleFx.Tint(f), bright, alphaA, alphaB);
                    return;
                }
                Glow(a, b, wa, wb, BattleFx.Hot(f), BattleFx.Tint(f), bright, alphaA, alphaB);
            }

            /// <summary>A flat crystal: a kite from its tail at a point to its tip, widest a third of the way.</summary>
            public void Kite(Vector3 at, Vector3 dir, float length, float width, Color32 tail, Color32 tip)
            {
                Vector3 end = at + dir * length, s;
                if (!Side(at, end, out s)) return;
                Vector3 mid = at + dir * (length * 0.32f);
                Quad(at, mid + s * (width * 0.5f), end, mid - s * (width * 0.5f), tail, tip, tip, tail);
            }

            /// <summary>A flat crystal of a family: for Void a black block with a violet rim.</summary>
            public void Crystal(WarFamily f, Vector3 at, Vector3 dir, float length, float width, float bright, float alpha)
            {
                if (f == WarFamily.Void)
                {
                    Kite(at - dir * (length * 0.06f), dir, length * 1.12f, width * 1.5f, Ink(BattleFx.Tint(f), bright, alpha * 0.9f), Ink(BattleFx.Hot(f), bright, alpha * 0.9f));
                    Kite(at, dir, length * 0.94f, width * 1.05f, Dark(alpha), Dark(alpha));
                    return;
                }
                Kite(at, dir, length, width, Ink(BattleFx.Tint(f), bright * 0.9f, alpha * 0.85f), Ink(BattleFx.Hot(f), bright, alpha));
            }

            /// <summary>Part of a circle that faces the camera, from angle a0 to a1 in radians (0 is the camera's right, a quarter turn its up).</summary>
            public void Arc(WarFamily f, Vector3 centre, float radius, float a0, float a1, float width, float bright, float alpha, int steps)
            {
                Vector3 was = centre + (Right * Mathf.Cos(a0) + Up * Mathf.Sin(a0)) * radius;
                for (int i = 1; i <= steps; i++)
                {
                    float u = i / (float)steps, a = Mathf.Lerp(a0, a1, u);
                    Vector3 p = centre + (Right * Mathf.Cos(a) + Up * Mathf.Sin(a)) * radius;
                    // Thin at both ends, so an arc is a blade and not a hoop.
                    float w0 = width * Mathf.Sin(Mathf.PI * (i - 1) / steps), w1 = width * Mathf.Sin(Mathf.PI * u);
                    Bar(f, was, p, Mathf.Max(0.004f, w0), Mathf.Max(0.004f, w1), bright, alpha, alpha);
                    was = p;
                }
            }

            /// <summary>The angle on the screen (as Arc counts it) of a direction of the world.</summary>
            public float Angle(Vector3 dir) { return Mathf.Atan2(Vector3.Dot(dir, Up), Vector3.Dot(dir, Right)); }
        }

        // ------------------------------------------------------------------ one pooled moment

        internal sealed class MomentBody
        {
            public Transform Root;
            public bool Live, Won, OnPlayer;
            public int Kind;
            public WarFamily Family, Other;
            public float Age, Life, Size, Hold;
            public Vector3 At, Back;
            public Transform Arm, Hand;

            private readonly MomentSheet _sheet;
            private readonly MeshRenderer _a, _b, _c;
            private readonly MeshFilter _am, _bm, _cm;
            private float _spentAt, _spin, _press;
            private int _mark, _orbit;
            private Vector3 _toward;
            private ClashLook _demo;

            // The ghost of the Slip: eight panes of a standing figure. x in metres from its middle, y as a share of its height.
            private static readonly float[] GhostX =
            {
                -0.12f, 0.12f, 0.16f, -0.14f,   -0.34f, 0.00f, -0.04f, -0.30f,   0.00f, 0.36f, 0.30f, -0.04f,   -0.30f, 0.30f, 0.24f, -0.26f,
                -0.26f, -0.02f, -0.10f, -0.30f,   -0.02f, 0.24f, 0.32f, 0.08f,   -0.34f, -0.30f, -0.44f, -0.50f,   0.36f, 0.52f, 0.46f, 0.30f
            };
            private static readonly float[] GhostY =
            {
                1.00f, 1.00f, 0.84f, 0.86f,   0.84f, 0.86f, 0.50f, 0.54f,   0.86f, 0.83f, 0.52f, 0.50f,   0.54f, 0.52f, 0.36f, 0.38f,
                0.38f, 0.37f, 0.00f, 0.00f,   0.37f, 0.36f, 0.00f, 0.00f,   0.84f, 0.54f, 0.42f, 0.70f,   0.83f, 0.68f, 0.40f, 0.52f
            };
            private const int GhostPanes = 8;
            private const float GhostTall = 1.85f, GhostChest = 0.66f;

            /// <summary>Seconds this moment still has; the loaded arm counts as long.</summary>
            public float Left { get { return Life - Age; } }

            public MomentBody(int index)
            {
                GameObject go = new GameObject("Moment " + index);
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                _sheet = new MomentSheet(Root);
                _a = Part("Bolt", Root, null, null);
                _b = Part("Sheath", Root, null, null);
                _c = Part("Orbit", Root, null, null);
                _am = _a.GetComponent<MeshFilter>();
                _bm = _b.GetComponent<MeshFilter>();
                _cm = _c.GetComponent<MeshFilter>();
                _a.enabled = false;
                _b.enabled = false;
                _c.enabled = false;
            }

            public void Begin(int kind, WarFamily f, WarFamily other, Vector3 at, Vector3 back, float size)
            {
                Live = true;
                Kind = kind;
                Family = f;
                Other = other;
                At = at;
                if (back.sqrMagnitude < 1e-5f) back = Vector3.forward;
                Back = back.normalized;
                Size = Mathf.Clamp(size, 0.3f, 3f);
                Age = 0f;
                Hold = 0f;
                Arm = null;
                Hand = null;
                Won = false;
                OnPlayer = false;
                _spentAt = -1f;
                _spin = 0f;
                _press = 0f;
                _mark = 0;
                _orbit = 0;
                _demo = null;
                _toward = -Back;
                switch (kind)
                {
                    case MomentCatch: Life = 99f; break;
                    case MomentSlip: Life = AnswerFeel.SlipGone + 0.04f; break;
                    case MomentParry: Life = AnswerFeel.Of(BattleAnswer.Parry, false).Seconds; break;
                    case MomentClashEnd: Life = AnswerFeel.ClashEndSeconds; break;
                    case MomentClashArc: Life = 0.3f; break;
                    default: Life = 1.7f; break;
                }
                Root.gameObject.SetActive(true);
            }

            public void Free()
            {
                Live = false;
                if (_demo != null) _demo.End(Won);
                _demo = null;
                Arm = null;
                Hand = null;
                if (_caught == this) _caught = null;
                if (Root == null) return;
                _sheet.Hide();
                _a.enabled = false;
                _b.enabled = false;
                _c.enabled = false;
                Root.gameObject.SetActive(false);
            }

            /// <summary>True the first time a moment of time is passed.</summary>
            private bool Passed(int bit, float at)
            {
                if (Age < at || (_mark & bit) != 0) return false;
                _mark |= bit;
                return true;
            }

            public void Step(float dt)
            {
                if (Root == null) { Live = false; return; }
                Age += dt;
                if (Age >= Life) { Free(); return; }
                switch (Kind)
                {
                    case MomentCatch: StepCatch(dt); break;
                    case MomentSlip: StepSlip(); break;
                    case MomentParry: StepParry(); break;
                    case MomentClashEnd: StepClashEnd(); break;
                    case MomentClashArc: StepClashArc(); break;
                    default: StepClashDemo(dt); break;
                }
            }

            private static void Place(MeshRenderer r, MeshFilter mf, Mesh mesh, Material mat, Vector3 at, Quaternion turn, Vector3 scale)
            {
                if (mf.sharedMesh != mesh) mf.sharedMesh = mesh;
                if (r.sharedMaterial != mat) r.sharedMaterial = mat;
                r.transform.SetPositionAndRotation(at, turn);
                r.transform.localScale = scale;
                r.enabled = true;
            }

            // ---------------------------------------------------------------- the Catch

            private Vector3 Spiral(Vector3 start, Vector3 palm, Vector3 side, Vector3 up, float share)
            {
                float a = AnswerFeel.SpiralAngle(share), r = AnswerFeel.SpiralRadius(share) * Size;
                return Vector3.Lerp(start, palm, share) + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r;
            }

            /// <summary>The charge leaves the arm. inBlow: it goes into a hit and flies that way; otherwise it just fades.</summary>
            public void Spend(bool inBlow, Vector3 toward)
            {
                if (_spentAt >= 0f) return;
                _spentAt = Age;
                Won = inBlow;
                if (toward.sqrMagnitude > 1e-5f) _toward = toward.normalized;
                if (!inBlow) return;
                Vector3 at = Hand != null ? Hand.position : At;
                Shards(Family, at, _toward, 9f, 0.35f, 0.12f * Size, 0.5f, 6);
                Motes(Family, at, _toward, 7f, 0.5f, 0.06f * Size, 0.3f, Calm ? 4 : 8);
            }

            private void StepCatch(float dt)
            {
                if ((Hold > 0f || Arm != null) && Hand == null) { Free(); return; }
                bool arm = Arm != null && Hand != null;
                Vector3 fore = arm ? Hand.position - Arm.position : -Back;
                float len = arm ? Mathf.Max(0.12f, fore.magnitude) : 0.27f;
                fore = fore.sqrMagnitude < 1e-6f ? -Back : fore.normalized;
                Vector3 palm = Hand != null ? Hand.position + fore * (0.07f * Size) : At;
                Vector3 side = Vector3.Cross(Back, Vector3.up);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
                side.Normalize();
                Vector3 up = Vector3.Cross(side, Back).normalized;
                WarFamily f = Family;
                Color tint = BattleFx.Tint(f), hot = BattleFx.Hot(f);
                Material stone = f == WarFamily.Void ? Stone(f) : Lit(f);
                float t = Age;
                _sheet.Begin(palm);

                if (t < AnswerFeel.CatchStop)
                {
                    // The bolt stands stretched in front of the palm and shivers; thin lines already pull it in.
                    float pull = t / AnswerFeel.CatchStop, shiver = 0.012f * Mathf.Sin(t * 240f);
                    Vector3 centre = palm + Back * (AnswerFeel.CatchGap + 0.88f * Size) + side * shiver;
                    Place(_a, _am, BoltMesh(f), stone, centre, Quaternion.LookRotation(-Back, up), new Vector3(1.3f, 1.3f, 1.6f) * Size);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 1.0472f + 0.4f;
                        Vector3 rim = palm + Back * AnswerFeel.CatchGap + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * (0.6f * Size);
                        _sheet.Glow(rim, Vector3.Lerp(rim, palm, 0.3f + 0.6f * pull), 0.05f * Size, 0.008f, hot, tint, 1f, 0.9f, 0.9f);
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * 1.5708f + 0.785f;
                        _sheet.Crystal(f, palm, side * Mathf.Cos(a) + up * Mathf.Sin(a), 0.16f * Size, 0.05f * Size, 1f, 0.95f);
                    }
                }
                else if (t < AnswerFeel.CatchDrunk)
                {
                    // Three turns into the hand: the whole way shows faintly, a bright band runs along it, the bolt rides its head.
                    float u = (t - AnswerFeel.CatchStop) / (AnswerFeel.CatchDrunk - AnswerFeel.CatchStop), head = u * 1.2f, tail = head - 0.5f;
                    Vector3 start = palm + Back * (AnswerFeel.CatchGap + 0.9f * Size), was = Spiral(start, palm, side, up, 0f);
                    float wasLit = 0f;
                    const int steps = 42;
                    for (int i = 1; i <= steps; i++)
                    {
                        float q = i / (float)steps, lit = q <= head && q >= tail ? (q - tail) / 0.5f : 0f;
                        Vector3 p = Spiral(start, palm, side, up, q);
                        float a0 = q <= head ? 0.22f + 0.78f * wasLit : 0.12f, a1 = q <= head ? 0.22f + 0.78f * lit : 0.12f;
                        _sheet.Bar(f, was, p, Mathf.Lerp(0.035f, 0.13f, wasLit) * Size, Mathf.Lerp(0.035f, 0.13f, lit) * Size, 1f, a0, a1);
                        was = p;
                        wasLit = lit;
                    }
                    if (head < 1f)
                    {
                        Vector3 at = Spiral(start, palm, side, up, head), next = Spiral(start, palm, side, up, Mathf.Min(1f, head + 0.02f));
                        Vector3 way = next - at;
                        if (way.sqrMagnitude < 1e-8f) way = -Back;
                        Place(_a, _am, BoltMesh(f), stone, at, Quaternion.LookRotation(way), Vector3.one * (Mathf.Lerp(1.1f, 0.3f, u) * Size));
                    }
                    else _a.enabled = false;
                }
                else _a.enabled = false;

                if (Passed(1, AnswerFeel.CatchStop))
                {
                    Inward(f, palm, 0.6f * Size, Calm ? 4 : 9, 0.05f * Size);
                    if (OnPlayer) ScreenVignette(tint, AnswerFeel.Of(BattleAnswer.Catch, Calm).Vignette, 0.3f);
                }
                if (Passed(2, AnswerFeel.CatchDrunk))
                {
                    Glint(palm, f, 3f, 5f, 0.2f);
                    Motes(f, palm, -fore, 3f, 0.9f, 0.05f * Size, 0.35f, Calm ? 3 : 8);
                }

                if (t >= AnswerFeel.CatchDrunk && !arm)
                {
                    // No arm to wear it (a mirror, a stranger): one small crown at the point, then it is over.
                    float w = (t - AnswerFeel.CatchDrunk) / 0.15f;
                    if (w >= 1f) { Free(); return; }
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 1.0472f;
                        _sheet.Crystal(f, palm, _sheet.Right * Mathf.Cos(a) + _sheet.Up * Mathf.Sin(a), 0.3f * Size * (1f - w), 0.08f * Size, 1f, 1f - w);
                    }
                }
                else if (t >= AnswerFeel.CatchDrunk)
                {
                    if (_spentAt < 0f && t > AnswerFeel.CatchSettled)
                    {
                        float held = t - AnswerFeel.CatchDrunk;
                        if (OnPlayer)
                        {
                            PlayerController p = Game.Player;
                            if (p == null || p.Combat == null || !p.Combat.HasCaught) Spend(held < Hold - 0.35f, p != null ? p.transform.forward : -Back);
                        }
                        else if (held >= Hold) Spend(Hold > 0f && Hold < 4f, Back);
                    }
                    float gone = _spentAt < 0f ? 0f : (t - _spentAt) / (Won ? 0.14f : 0.3f);
                    if (gone >= 1f) { Free(); return; }
                    float left = Hold > 0f ? Mathf.Clamp01(1f - (t - AnswerFeel.CatchDrunk) / Hold) : 0f;
                    float grown = AnswerFeel.Swell(t) * (1f - gone) * (1f + 0.05f * Mathf.Sin(t * 7f));
                    // In its last quarter the charge flickers: use it or lose it.
                    if (left < 0.25f && _spentAt < 0f && Mathf.Sin(t * 26f) > 0.4f) grown *= 0.82f;
                    float wide = len * 0.8f * grown * Size;
                    Place(_b, _bm, SheathMesh(f), Lit(f), Arm.position, Arm.rotation, new Vector3(wide, len * 1.08f, wide));
                    int shards = AnswerFeel.ShardsLeft(Mathf.Max(left, 0.01f));
                    _spin = Mathf.Repeat(_spin + dt * 320f, 360f);
                    float ring = len * 1.5f * Size * Mathf.Min(1f, grown);
                    Place(_c, _cm, OrbitMesh(f, shards), Lit(f), Arm.position + fore * (len * 0.55f), Arm.rotation * Quaternion.AngleAxis(_spin, Vector3.up), Vector3.one * Mathf.Max(0.001f, ring));
                    if (shards < _orbit) Shards(f, Arm.position + fore * (len * 0.55f), Vector3.up, 2.5f, 1f, 0.07f * Size, 0.4f, 2);
                    _orbit = shards;

                    // The swallow: three bands run from the wrist up the arm, and a small crown opens at the wrist.
                    float gulp = (t - AnswerFeel.CatchDrunk) / (AnswerFeel.CatchSettled + 0.1f - AnswerFeel.CatchDrunk);
                    if (gulp < 1f)
                    {
                        Vector3 across = Vector3.Cross(fore, _sheet.Eye - palm);
                        across = across.sqrMagnitude < 1e-6f ? up : across.normalized;
                        for (int k = 0; k < 3; k++)
                        {
                            float along = gulp * 1.35f - k * 0.2f;
                            if (along <= 0f || along >= 1f) continue;
                            Vector3 mid = Hand.position - fore * (len * 1.1f * along), apex = mid - fore * (0.11f * Size);
                            float a = Mathf.Sin(Mathf.PI * along);
                            _sheet.Bar(f, mid + across * (0.19f * Size), apex, 0.035f * Size, 0.035f * Size, 1f, a, a);
                            _sheet.Bar(f, mid - across * (0.19f * Size), apex, 0.035f * Size, 0.035f * Size, 1f, a, a);
                        }
                        for (int k = 0; k < 8; k++)
                        {
                            float a = k * 0.7854f + 0.3f;
                            _sheet.Crystal(f, palm, _sheet.Right * Mathf.Cos(a) + _sheet.Up * Mathf.Sin(a), 0.45f * Size * (1f - gulp), 0.09f * Size, 1f, 1f - gulp);
                        }
                    }
                    // Each circling shard draws a short tail behind it, so the turning reads in one still picture.
                    Vector3 hub = Arm.position + fore * (len * 0.55f);
                    Quaternion frame = Arm.rotation;
                    float turn = -_spin * Mathf.Deg2Rad;
                    for (int k = 0; k < shards; k++)
                    {
                        float a = turn + k * Mathf.PI * 2f / AnswerFeel.CatchShards;
                        Vector3 was = hub + frame * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring;
                        for (int s = 1; s <= 5; s++)
                        {
                            float b = a + s * 0.34f;
                            Vector3 p = hub + frame * new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * ring;
                            _sheet.Bar(f, was, p, 0.055f * Size * (1f - (s - 1) / 5f), 0.055f * Size * (1f - s / 5f), 1f, 0.8f * (1f - (s - 1) / 5f) * (1f - gone), 0.8f * (1f - s / 5f) * (1f - gone));
                            was = p;
                        }
                    }
                    // Spent in a blow: three streaks leave the hand the way the blow goes.
                    if (_spentAt >= 0f && Won)
                        for (int k = 0; k < 3; k++)
                        {
                            Vector3 off = (_sheet.Up * (k - 1) * 0.12f + _sheet.Right * (Hash(k, 3) - 0.5f) * 0.1f) * Size;
                            _sheet.Bar(f, Hand.position + off + _toward * (1.6f * gone), Hand.position + off + _toward * (0.3f + 2.2f * gone), 0.05f * Size, 0.012f, 1f, 1f - gone, 1f - gone);
                        }
                }
                _sheet.End();
            }

            // ---------------------------------------------------------------- the Slip

            private void StepSlip()
            {
                float t = Age, apart = AnswerFeel.GhostApart(t), tall = GhostTall * Size;
                WarFamily glass = WarFamily.Glass;
                _sheet.Begin(At);
                // The panes stand upright and face the camera; the blow comes from where the attacker stood.
                Vector3 right = new Vector3(_sheet.Right.x, 0f, _sheet.Right.z);
                if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
                right.Normalize();
                Vector3 feet = At - Vector3.up * (tall * GhostChest), blow = -Back;
                float bx = Vector3.Dot(blow, right), by = blow.y * 0.5f, bm = Mathf.Sqrt(bx * bx + by * by);
                if (bm < 0.15f) { bx = 1f; by = 0f; } else { bx /= bm; by /= bm; }
                Color pale = BattleFx.Tint(glass);
                float fade = (1f - apart) * (1f - apart);
                // Whole, it shimmers in; broken, the pieces drift the way of the blow, tip and sink.
                float whole = t < AnswerFeel.SlipBreak ? Mathf.Clamp01(t / 0.03f) : 1f;
                for (int i = 0; i < GhostPanes; i++)
                {
                    int o = i * 4;
                    float cx = (GhostX[o] + GhostX[o + 1] + GhostX[o + 2] + GhostX[o + 3]) * 0.25f, cy = (GhostY[o] + GhostY[o + 1] + GhostY[o + 2] + GhostY[o + 3]) * 0.25f;
                    float drift = apart * (0.5f + 0.9f * Hash(i, 1)), spin = apart * (Hash(i, 2) - 0.5f) * 2.6f, shrink = 0.94f - 0.3f * apart;
                    float ox = bx * drift * 0.9f + (cx * 1.2f) * apart * 0.6f, oy = (by * drift * 0.9f + (cy - 0.5f) * apart * 0.3f - 0.55f * apart * apart) / tall;
                    float cs = Mathf.Cos(spin), sn = Mathf.Sin(spin);
                    Vector3 p0 = Vector3.zero, p1 = Vector3.zero, p2 = Vector3.zero, p3 = Vector3.zero;
                    for (int k = 0; k < 4; k++)
                    {
                        float dx = (GhostX[o + k] - cx) * shrink, dy = (GhostY[o + k] - cy) * tall * shrink;
                        float rx = dx * cs - dy * sn, ry = dx * sn + dy * cs;
                        Vector3 p = feet + right * ((cx + ox + rx) * Size) + Vector3.up * ((cy + oy) * tall + ry);
                        if (k == 0) p0 = p; else if (k == 1) p1 = p; else if (k == 2) p2 = p; else p3 = p;
                    }
                    Color32 fill = _sheet.Ink(pale, 0.75f, 0.34f * fade * whole), lit = _sheet.Ink(Color.white, 0.9f, 0.5f * fade * whole);
                    _sheet.Quad(p0, p1, p2, p3, lit, fill, fill, fill);
                    Color32 edge = _sheet.Ink(Color.white, 1f, 0.95f * fade * whole);
                    float w = 0.011f * Size;
                    _sheet.Line(p0, p1, w, w, edge, edge);
                    _sheet.Line(p1, p2, w, w, edge, edge);
                    _sheet.Line(p2, p3, w, w, edge, edge);
                    _sheet.Line(p3, p0, w, w, edge, edge);
                }
                // The blow goes through the ghost: three streaks in the colour of the attack, right at the break.
                float through = (t - (AnswerFeel.SlipBreak - 0.04f)) / 0.2f;
                if (through > 0f && through < 1f)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 o = At + Vector3.up * ((k - 1) * 0.28f * Size) + right * ((Hash(k, 5) - 0.5f) * 0.2f);
                        float a = Mathf.Sin(Mathf.PI * through);
                        _sheet.Bar(Family, o + Back * (1.5f - 3f * through), o + Back * (-0.1f - 3f * through), 0.012f, 0.055f * Size, 1f, 0f, a);
                    }
                // He himself stands in a thin white edge while time is slow, and so does nobody else.
                PlayerController player = OnPlayer ? Game.Player : null;
                if (player != null && t >= AnswerFeel.SlipBreak * 0.5f)
                {
                    Vector3 chest = player.ChestPosition, ground = chest - Vector3.up * (tall * GhostChest);
                    Color32 rim = _sheet.Ink(Color.white, 1f, 0.75f * fade);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 was = ground + right * (s * 0.34f * Size);
                        for (int i = 1; i <= 8; i++)
                        {
                            float u = i / 8f;
                            Vector3 p = ground + right * (s * (0.34f + 0.13f * Mathf.Sin(Mathf.PI * u)) * Size) + Vector3.up * (tall * u);
                            _sheet.Line(was, p, 0.012f * Size, 0.012f * Size, rim, rim);
                            was = p;
                        }
                    }
                }
                if (Passed(1, AnswerFeel.SlipBreak))
                {
                    Shards(glass, At, blow + Vector3.up * 0.2f, 4f, 0.9f, 0.09f * Size, 0.6f, 8);
                    Motes(glass, At, blow, 2.5f, 0.8f, 0.04f * Size, 0.4f, Calm ? 3 : 8);
                    Glint(At, glass, 2.5f, 5f, 0.12f);
                }
                _sheet.End();
            }

            // ---------------------------------------------------------------- the Parry

            private void StepParry()
            {
                float u = Age / Life, left = 1f - u, eased = 1f - left * left;
                _sheet.Begin(At);
                // A check mark of light: the blow comes in, and leaves bent upward and aside. Small on purpose.
                Vector3 aside = (Back * 0.25f + _sheet.Up * 0.9f + _sheet.Right * 0.4f).normalized;
                _sheet.Bar(Family, At + Back * (0.4f * Size), At, 0.012f, 0.045f * Size, 1f, 0f, left);
                _sheet.Glow(At, At + aside * (0.5f * Size * eased), 0.05f * Size, 0.006f, Color.white, BattleFx.Hot(Family), 1f, left, left);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 1.5708f + 0.785f;
                    Vector3 d = _sheet.Right * Mathf.Cos(a) + _sheet.Up * Mathf.Sin(a);
                    _sheet.Kite(At, d, 0.2f * Size * (0.5f + 0.5f * eased), 0.05f * Size, _sheet.Ink(Color.white, 1f, left), _sheet.Ink(BattleFx.Hot(Family), 1f, left));
                }
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.094f + 0.3f;
                    Vector3 d = _sheet.Right * Mathf.Cos(a) + _sheet.Up * Mathf.Sin(a);
                    _sheet.Crystal(Other, At + d * (0.1f * Size + 0.16f * Size * eased), d, 0.12f * Size, 0.04f * Size, 1f, left);
                }
                _sheet.End();
            }

            // ---------------------------------------------------------------- the Clash

            /// <summary>The first touch: each side throws a blade of an arc into the air behind it, in its own colour.</summary>
            private void StepClashArc()
            {
                float u = Age / Life, left = 1f - u, radius = Mathf.Lerp(0.5f, 1.5f, 1f - left * left) * Size;
                _sheet.Begin(At);
                float toThem = _sheet.Angle(Back);
                _sheet.Arc(Other, At, radius, toThem - 1.2f, toThem + 1.2f, 0.09f * Size * left, 1f, left, 12);
                _sheet.Arc(Family, At, radius, toThem + Mathf.PI - 1.2f, toThem + Mathf.PI + 1.2f, 0.09f * Size * left, 1f, left, 12);
                _sheet.End();
            }

            /// <summary>
            /// The end. The winner's light goes through the loser as one lance, a wide blade of an arc opens over him and
            /// flat crystals fly his way; the loser's own crystals fall, grey. Family is the winner, Back points at the loser.
            /// </summary>
            private void StepClashEnd()
            {
                float u = Age / Life, left = 1f - u, eased = 1f - left * left;
                _sheet.Begin(At);
                float reach = 2.6f * Mathf.Clamp01(Age / 0.08f) * Mathf.Min(1.4f, Size);
                _sheet.Bar(Family, At - Back * 0.3f, At + Back * reach, 0.2f * left, 0.05f * left, 1f, left, left);
                float toLoser = _sheet.Angle(Back), radius = Mathf.Lerp(0.8f, 3f, eased) * Mathf.Min(1.2f, Size);
                _sheet.Arc(Family, At, radius, toLoser - 1.4f, toLoser + 1.4f, 0.16f * left, 1f, left, 16);
                _sheet.Arc(Other, At, radius * 0.7f, toLoser - 0.95f, toLoser + 0.95f, 0.07f * left, Won ? 0.9f : 0.4f, left * 0.9f, 10);
                for (int k = 0; k < 9; k++)
                {
                    float a = toLoser + (k - 4) * 0.23f, far = radius * (0.3f + 0.6f * Hash(k, 7));
                    Vector3 d = _sheet.Right * Mathf.Cos(a) + _sheet.Up * Mathf.Sin(a);
                    _sheet.Crystal(Family, At + d * (far * eased), d, (0.42f + 0.3f * Hash(k, 8)) * (1f - 0.5f * u), 0.15f, 1f, left);
                }
                for (int k = 0; k < 6; k++)
                {
                    float a = toLoser + (k - 2.5f) * 0.5f;
                    Vector3 d = _sheet.Right * Mathf.Cos(a) + _sheet.Up * Mathf.Sin(a);
                    Vector3 at = At + Back * 0.4f + d * (0.5f + 0.8f * u) - Vector3.up * (1.3f * u * u);
                    _sheet.Crystal(Other, at, (d - Vector3.up * u).normalized, 0.3f, 0.11f, 0.35f, left * 0.9f);
                }
                if (Passed(1, 0f))
                {
                    if (Won)
                    {
                        ScreenFlash(BattleFx.Hot(Family), BattleFx.Tint(Family), AnswerFeel.ClashFlash);
                        Glint(At, Family, 5f, 9f, 0.22f);
                    }
                    else ScreenVignette(BattleFx.Tint(Family), AnswerFeel.ClashEnd(false, Calm).Vignette, 0.4f);
                }
                _sheet.End();
            }

            /// <summary>A whole clash for a picture: a second and a quarter of pushing with a press every 0.15 s, then the end.</summary>
            private void StepClashDemo(float dt)
            {
                _sheet.Hide();
                PlayerController p = Game.Player;
                Vector3 from = p != null && p.Rig != null && p.Rig.HandR != null ? p.Rig.HandR.position : At;
                Vector3 to = At + Back * 2.2f;
                if (_demo == null && Passed(1, 0f)) _demo = Clash(Family, Other);
                if (_demo == null) return;
                float share = Mathf.Clamp01(Age / 1.25f);
                _demo.Set(from, to, (Won ? 1f : -1f) * share * share + 0.15f * Mathf.Sin(Age * 9f) * (1f - share));
                _press -= dt;
                if (_press <= 0f)
                {
                    _press = 0.15f;
                    _demo.Press();
                }
                if (Age >= 1.25f)
                {
                    _demo.End(Won);
                    _demo = null;
                    Free();
                }
            }
        }
    }
}
