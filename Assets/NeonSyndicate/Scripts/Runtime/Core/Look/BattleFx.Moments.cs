using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The three moments of a fight nobody may miss, and the small ones beside them. Catch: the bolt stops in front of the
    /// off hand, winds into it in three turns, and the arm wears a crystal of the caught colour with three shards circling
    /// it until the charge is spent. Slip: a ghost of glass panes stays where he stood, the blow goes through it and breaks
    /// it, three more hang along the way of his dodge and the world loses its colour. Clash: the picture of its end, the bar
    /// that shoots into the loser. Parry: a hard white line on the enemy's weapon, a sharp star, his shards falling. Every
    /// moment is one painted sheet (one draw call) plus at most three pooled crystals, runs on real time and is gone within
    /// its seconds. The bodies of the answers are in BattleFx.Moments.Poses.cs, the pane of the guard in BattleFx.Moments.Guard.cs.
    /// </summary>
    public static partial class BattleFx
    {
        private const int MomentCap = 6, SheetQuads = 420;
        private const int MomentCatch = 0, MomentSlip = 1, MomentParry = 2, MomentClashEnd = 3, MomentClashArc = 4, MomentClashDemo = 5;

        private static readonly MomentBody[] _moments = new MomentBody[MomentCap];
        private static int[] _sheetTris;
        private static MomentBody _caught, _lastParry;
        private static int _debugTurn;
        private static float _clashEndedAt = -9f;

        /// <summary>Forgets every moment and the flash. BattleFx.ResetStatics calls it (through ResetAnswers).</summary>
        internal static void ResetMoments()
        {
            for (int i = 0; i < MomentCap; i++) _moments[i] = null;
            _sheetTris = null;
            _caught = null;
            _lastParry = null;
            _debugTurn = 0;
            _clashEndedAt = -9f;
            ResetFlash();
            ResetAnswerPoses();
            ResetGuard();
            ResetGhosts();
            ResetClashRows();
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
            // The body: the off arm reaches for the bolt, then holds its load away from him.
            if (m.OnPlayer)
            {
                m.Who = player;
                PoseBegin(player, AnswerPose.Catch);
            }
        }

        /// <summary>The caught bolt goes into a blow: the crystal on the arm bursts and its shards fly that way.</summary>
        public static void CatchSpent(Vector3 toward)
        {
            if (_caught != null && _caught.Live && _caught.Kind == MomentCatch) _caught.Spend(true, toward);
        }

        /// <summary>
        /// Plays one moment at the player for a picture: 0 Catch with hold, 1 Slip, 2 Clash won, 3 Clash lost, 4 Parry,
        /// 5 Guard. Each call takes the next family, Ember, Storm, Void, Glass. Malik takes the pose of the answer, and so does
        /// an enemy who stands within four metres in front of him.
        /// </summary>
        public static void DebugMoment(int what)
        {
            PlayerController player = Game.Player;
            DebugMomentOn(player != null ? FoeInFront(player, 4f) : null, what);
        }

        /// <summary>The same with the enemy named (null: nobody, the answer is shown on Malik alone).</summary>
        public static void DebugMomentOn(NpcController foe, int what)
        {
            PlayerController player = Game.Player;
            if (player == null || Root == null) return;
            WarFamily f = (WarFamily)(_debugTurn & 3);
            _debugTurn++;
            Vector3 ahead = new Vector3(player.transform.forward.x, 0f, player.transform.forward.z).normalized, chest = player.ChestPosition;
            Vector3 side = new Vector3(-ahead.z, 0f, ahead.x);
            Vector3 them = foe != null ? foe.ChestPosition : chest + ahead * 2f;
            Transform arm = player.Rig != null ? player.Rig.ForearmL : null, hand = player.Rig != null ? player.Rig.HandL : null;
            switch (what)
            {
                case 0:
                    if (hand != null)
                    {
                        Catch(arm, hand, foe != null ? them : hand.position + ahead * 4f, f, 3f, 1f);
                        if (_caught != null)
                        {
                            _caught.OnPlayer = false;
                            _caught.Who = player;
                            PoseBegin(player, AnswerPose.Catch);
                        }
                        ScreenVignette(Tint(f), AnswerFeel.Of(BattleAnswer.Catch, Calm).Vignette, 0.3f);
                    }
                    else Answer(BattleAnswer.Catch, chest + ahead * 0.5f, chest + ahead * 4f, f, 1f);
                    break;
                case 1:
                    // He stands still for the picture, so the ghosts are laid out to his left as if he had come from there.
                    MomentBody ghost = PutMoment(MomentSlip, f, Mine, chest + side * (AnswerFeel.SlipGhostGap * AnswerFeel.SlipGhosts), them - chest, 1f);
                    if (ghost != null)
                    {
                        ghost.OnPlayer = true;
                        ghost.Lay = -side * AnswerFeel.SlipGhostGap;
                    }
                    AnswerFeelRow slip = AnswerFeel.Of(BattleAnswer.Slip, Calm);
                    ScreenDim(slip.Dim, slip.SlowSeconds + 0.1f);
                    SlipGrey(slip.SlowSeconds);
                    break;
                case 2:
                case 3:
                    MomentBody m = PutMoment(MomentClashDemo, Mine, foe != null && foe.CrewFamily != Mine ? foe.CrewFamily : f == Mine ? (WarFamily)(((int)f + 1) & 3) : f, chest + ahead * 0.5f, ahead, 1f);
                    if (m != null)
                    {
                        m.Won = what == 2;
                        m.Who = player;
                        m.Foe = foe;
                    }
                    break;
                case 4:
                    Answer(BattleAnswer.Parry, chest + ahead * 0.6f, them, f, 1f);
                    PoseBegin(player, AnswerPose.Parry);
                    OnAnswered(BattleAnswer.Parry, foe, f);
                    break;
                default:
                    GuardDemo(f, 1.6f, 0.5f);
                    break;
            }
        }

        /// <summary>The nearest living fighter in front of the player within reach metres, or null.</summary>
        private static NpcController FoeInFront(PlayerController player, float reach)
        {
            NpcController best = null;
            float bestD = reach * reach;
            Vector3 at = player.transform.position, ahead = player.transform.forward;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.IsDead) continue;
                Vector3 to = n.transform.position - at;
                to.y = 0f;
                float d = to.sqrMagnitude;
                if (d >= bestD || d < 0.04f || Vector3.Dot(to.normalized, ahead) < 0.3f) continue;
                best = n;
                bestD = d;
            }
            return best;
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
            HookAnswered();
            for (int i = 0; i < MomentCap; i++)
            {
                MomentBody m = _moments[i];
                if (m != null && m.Live) m.Step(dt);
            }
            StepGuard(dt);
            StepSlipGrey();
            StepPoses(dt);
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

        /// <summary>
        /// One to three shards on a circle of radius one around the y axis, a third of a turn apart, tips towards the hand.
        /// The circle is drawn at AnswerFeel.CatchOrbit metres, so a shard is CatchShardLong long there.
        /// </summary>
        private static Mesh OrbitMesh(WarFamily f, int shards)
        {
            shards = Mathf.Clamp(shards, 1, AnswerFeel.CatchShards);
            return Kept("orbit2 " + f + shards, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                float thick = f == WarFamily.Ember ? 0.26f : f == WarFamily.Storm ? 0.18f : f == WarFamily.Void ? 0.32f : 0.22f;
                float tall = AnswerFeel.CatchShardLong / AnswerFeel.CatchOrbit;
                for (int k = 0; k < shards; k++)
                {
                    float a = k * Mathf.PI * 2f / AnswerFeel.CatchShards;
                    LookGear.Shard(p, n, t, new Vector3(Mathf.Cos(a), tall * 0.5f, Mathf.Sin(a)), Vector3.down, thick, tall, a);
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

            /// <summary>
            /// The brightest a painted colour may be, the brightness of pure white, and the most a colour's weakest channel
            /// may keep, all before the paint's strength of 2.2: a colour 0.8 by day and still a colour when the night eye
            /// multiplies it by 1.45, white 1.1.
            /// </summary>
            private const float InkTop = 0.36f, InkWhite = 0.5f, InkFloor = 0.1f;

            /// <summary>
            /// A colour for a corner. bright 1 is as bright as paint may be, alpha is how much it covers what lies behind.
            /// Every colour is brought to full saturation and kept under white (after the strength of the paint no channel is
            /// over 1 and the weakest is under 0.12), or at night, when the eye of the picture opens, it burns out to white.
            /// Pure white stays white: use it only for cores thinner than 3 cm.
            /// </summary>
            public Color32 Ink(Color c, float bright, float alpha)
            {
                float k = Mathf.Clamp01(bright) * _light;
                if (_plain) return new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha * Mathf.Min(1f, k)));
                float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                if (max <= 0.0001f) return new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
                float r = c.r / max, g = c.g / max, b = c.b / max, min = Mathf.Min(r, Mathf.Min(g, b));
                if (min > InkFloor && min < 0.98f)
                {
                    float s = (1f - InkFloor) / (1f - min);
                    r = InkFloor + (r - min) * s;
                    g = InkFloor + (g - min) * s;
                    b = InkFloor + (b - min) * s;
                }
                k *= min >= 0.98f ? InkWhite : InkTop;
                return new Color(r * k, g * k, b * k, Mathf.Clamp01(alpha));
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
                // A dark body under the light, and a heart that keeps its colour: by day a bare hot bar is only cream.
                Line(a, b, wa * 0.6f, wb * 0.6f, Dark(0.5f * alphaA), Dark(0.5f * alphaB));
                Glow(a, b, wa, wb, Color.Lerp(BattleFx.Tint(f), BattleFx.Hot(f), 0.35f), BattleFx.Tint(f), bright, alphaA, alphaB);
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

            /// <summary>A hard line with a dark body under it, so it reads against a bright sky as well as at night.</summary>
            public void Hard(Vector3 a, Vector3 b, float w, Color c, float bright, float alpha)
            {
                Color32 under = Dark(0.8f * alpha), ink = Ink(c, bright, alpha);
                Line(a, b, w * 2.4f, w * 2.4f, under, under);
                Line(a, b, w, w, ink, ink);
            }

            /// <summary>A flat crystal with a dark body under it: a splinter that reads by day too.</summary>
            public void Splinter(WarFamily f, Vector3 at, Vector3 dir, float length, float width, float bright, float alpha)
            {
                if (f != WarFamily.Void)
                {
                    Color32 under = Dark(0.75f * alpha);
                    Kite(at - dir * (length * 0.08f), dir, length * 1.16f, width * 1.9f, under, under);
                }
                Crystal(f, at, dir, length, width, bright, alpha);
            }

            /// <summary>A band that lies flat on the ground (it does not turn to the camera).</summary>
            public void Flat(Vector3 a, Vector3 b, float wa, float wb, Color32 ca, Color32 cb)
            {
                Vector3 s = new Vector3(b.z - a.z, 0f, a.x - b.x);
                float m = s.magnitude;
                if (m < 1e-6f) return;
                s /= m;
                Quad(a - s * wa, a + s * wa, b + s * wb, b - s * wb, ca, ca, cb, cb);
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
            /// <summary>Catch: the forearm and the hand that drink. Parry: the forearm and the hand of the enemy's weapon arm.</summary>
            public Transform Arm, Hand;
            /// <summary>The end of a clash: the winner's fist and the loser's chest.</summary>
            public Vector3 From, To;
            /// <summary>Slip: the step from one ghost to the next when they are laid out for a picture (zero: they follow his dodge).</summary>
            public Vector3 Lay;
            /// <summary>Whose body takes the pose of this moment, and the enemy of a clash shown for a picture.</summary>
            public CharacterBase Who, Foe;

            private readonly MomentSheet _sheet;
            private readonly MeshRenderer _a, _b, _c;
            private readonly MeshFilter _am, _bm, _cm;
            private float _spentAt, _spin, _press;
            private int _mark, _orbit, _frames, _ghosts;
            private Vector3 _toward, _w0, _w1;
            private readonly Vector3[] _ghostAt = new Vector3[AnswerFeel.SlipGhosts];
            private readonly float[] _ghostBorn = new float[AnswerFeel.SlipGhosts];
            private ClashLook _demo;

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
                From = at;
                To = at + Back;
                Lay = Vector3.zero;
                Who = null;
                Foe = null;
                _frames = 0;
                _w0 = at;
                _w1 = at + Back;
                _ghosts = 1;
                _ghostAt[0] = at;
                _ghostBorn[0] = 0f;
                switch (kind)
                {
                    case MomentCatch: Life = 99f; break;
                    case MomentSlip: Life = AnswerFeel.SlipGone + 0.55f; break;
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
                if (Kind == MomentCatch && Who != null) PoseRelease(Who, AnswerPose.Catch);
                if (Kind == MomentSlip && OnPlayer) GhostsHide();
                Who = null;
                Foe = null;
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
                    // Two turns into the hand, narrowing: the whole way shows faintly, a bright band runs along it, the bolt
                    // rides its head. The half of each turn that is nearer to the camera is wide and bright, the far half thin
                    // and dim, so it reads as a spiral in depth and not as a wave.
                    float u = (t - AnswerFeel.CatchStop) / (AnswerFeel.CatchDrunk - AnswerFeel.CatchStop), head = u * 1.2f, tail = head - 0.5f;
                    Vector3 start = palm + Back * (AnswerFeel.CatchGap + 0.9f * Size), was = Spiral(start, palm, side, up, 0f);
                    const int steps = 42;
                    // Painted twice along the way: first the halves of the turns that lie behind the line into the palm,
                    // then the halves before it, so the near side crosses over the far side as a real spiral does.
                    for (int pass = 0; pass < 2; pass++)
                    {
                        float wasLit = 0f, wasThick = 1f, wasSeen = 1f, wasDepth = 0.5f;
                        was = Spiral(start, palm, side, up, 0f);
                        for (int i = 1; i <= steps; i++)
                        {
                            float q = i / (float)steps, lit = q <= head && q >= tail ? (q - tail) / 0.5f : 0f;
                            Vector3 p = Spiral(start, palm, side, up, q);
                            float a0 = q <= head ? 0.55f + 0.45f * wasLit : 0.4f, a1 = q <= head ? 0.55f + 0.45f * lit : 0.4f;
                            Vector3 off = p - Vector3.Lerp(start, palm, q);
                            float near = off.sqrMagnitude > 1e-8f ? Vector3.Dot(off.normalized, (_sheet.Eye - p).normalized) : 0f;
                            float depth = 0.5f + 0.5f * near, thick = Mathf.Lerp(0.3f, 1.3f, depth) * Mathf.Lerp(1f, 0.5f, q), seen = Mathf.Lerp(0.3f, 1f, depth);
                            if ((wasDepth + depth >= 1f) == (pass == 1))
                                _sheet.Bar(f, was, p, Mathf.Lerp(0.04f, 0.1f, wasLit) * wasThick * Size, Mathf.Lerp(0.04f, 0.1f, lit) * thick * Size, 1f, a0 * wasSeen, a1 * seen);
                            was = p;
                            wasLit = lit;
                            wasThick = thick;
                            wasSeen = seen;
                            wasDepth = depth;
                        }
                    }
                    if (head < 1f)
                    {
                        Vector3 at = Spiral(start, palm, side, up, head), next = Spiral(start, palm, side, up, Mathf.Min(1f, head + 0.02f));
                        Vector3 way = next - at;
                        if (way.sqrMagnitude < 1e-8f) way = -Back;
                        Place(_a, _am, BoltMesh(f), stone, at, Quaternion.LookRotation(way), new Vector3(Mathf.Lerp(1f, 0.18f, u), Mathf.Lerp(1f, 0.18f, u), Mathf.Lerp(1.1f, 1.9f, u)) * Size);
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
                    // The reach is over: the arm is loaded and he holds it clear of his body.
                    if (Who != null) PoseTurn(Who, AnswerPose.Catch, 1f, 0.22f, 0f);
                }
                else if (Who != null && t > AnswerFeel.CatchSettled && _spentAt < 0f) PoseHold(Who, AnswerPose.Catch, 1f);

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
                    float ring = AnswerFeel.CatchOrbit * Size * Mathf.Min(1f, grown);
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
                            Vector3 head = Hand.position + off + _toward * (0.3f + 2.2f * gone);
                            _sheet.Bar(f, Hand.position + off + _toward * (1.6f * gone), head, 0.05f * Size, 0.012f, 1f, 1f - gone, 1f - gone);
                            // The three shards themselves fly with the blow.
                            _sheet.Splinter(f, head, _toward, AnswerFeel.CatchShardLong * 1.6f * Size, 0.06f * Size, 1f, 1f - gone * gone);
                        }
                }
                _sheet.End();
            }

            // ---------------------------------------------------------------- the Slip

            /// <summary>
            /// The Slip: up to four ghosts of his own body stay where he was, each frozen in the pose of its moment, 0.7 m
            /// apart along his way, an edge of light in the colour of his crystal around a body that is all but clear, gone
            /// in half a second (BattleFx.Moments.Ghost.cs). The blow goes through the first of them.
            /// </summary>
            private void StepSlip()
            {
                float t = Age;
                PlayerController player = OnPlayer ? Game.Player : null;
                bool laid = Lay.sqrMagnitude > 1e-6f;
                if (player != null)
                {
                    if (_frames == 0)
                    {
                        GhostTake(player, 0, laid ? At - player.ChestPosition : Vector3.zero, Other);
                        _ghostAt[0] = player.transform.position;
                        _ghostBorn[0] = t;
                        _ghosts = 1;
                    }
                    else if (_ghosts < AnswerFeel.SlipGhosts)
                    {
                        bool next;
                        if (laid) next = t >= _ghosts * 0.05f;
                        else
                        {
                            Vector3 gone = player.transform.position - _ghostAt[_ghosts - 1];
                            gone.y = 0f;
                            next = t < 0.6f && gone.sqrMagnitude >= AnswerFeel.SlipGhostGap * AnswerFeel.SlipGhostGap;
                        }
                        if (next)
                        {
                            GhostTake(player, _ghosts, laid ? At + Lay * _ghosts - player.ChestPosition : Vector3.zero, Other);
                            _ghostAt[_ghosts] = player.transform.position;
                            _ghostBorn[_ghosts] = t;
                            _ghosts++;
                        }
                    }
                    for (int g = 0; g < _ghosts; g++) GhostFade(g, 1f - (t - _ghostBorn[g]) / AnswerFeel.SlipGhostFade);
                }
                _frames++;
                _sheet.Begin(At);
                Vector3 right = new Vector3(_sheet.Right.x, 0f, _sheet.Right.z);
                if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
                right.Normalize();
                Vector3 blow = -Back;
                // The blow goes through the first ghost: three streaks in the colour of the attack, right at the break.
                float through = (t - (AnswerFeel.SlipBreak - 0.04f)) / 0.2f;
                if (through > 0f && through < 1f)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 o = At + Vector3.up * ((k - 1) * 0.28f * Size) + right * ((Hash(k, 5) - 0.5f) * 0.2f);
                        float a = Mathf.Sin(Mathf.PI * through);
                        _sheet.Bar(Family, o + Back * (1.5f - 3f * through), o + Back * (-0.1f - 3f * through), 0.012f, 0.05f * Size, 1f, 0f, a);
                    }
                if (Passed(1, AnswerFeel.SlipBreak))
                {
                    Shards(Other, At, blow + Vector3.up * 0.2f, 4f, 0.9f, 0.09f * Size, 0.6f, 8);
                    Motes(Other, At, blow, 2.5f, 0.8f, 0.04f * Size, 0.4f, Calm ? 3 : 8);
                    Glint(At, Other, 2.5f, 5f, 0.12f);
                }
                _sheet.End();
            }

            // ---------------------------------------------------------------- the Parry

            /// <summary>
            /// Short, hard, sharp: one white line along the enemy's weapon for two frames, a thin four pointed star in the
            /// colour of his crystal with a white heart, and then his shards fall off the weapon.
            /// </summary>
            private void StepParry()
            {
                float t = Age;
                _frames++;
                _sheet.Begin(At);
                // Where his weapon is: it rides his forearm. Without him the line lies where the blow came from.
                if (_frames <= 3 || t < AnswerFeel.ParryLine)
                {
                    Vector3 fore = Arm != null && Hand != null ? Hand.position - Arm.position : Vector3.zero;
                    if (fore.sqrMagnitude > 1e-6f)
                    {
                        _w0 = Hand.position;
                        _w1 = _w0 + fore.normalized * (0.85f * Size);
                    }
                    else
                    {
                        _w0 = At + Back * (0.08f * Size);
                        _w1 = At + Back * (0.93f * Size);
                    }
                }
                if (_frames <= 2 || t < AnswerFeel.ParryLine) _sheet.Hard(_w0, _w1, 0.013f * Size, Color.white, 1f, 1f);
                float su = t / AnswerFeel.ParryStarSeconds;
                if (su < 1f)
                {
                    float grow = 0.55f + 0.45f * (1f - (1f - su) * (1f - su)), a = 1f - su * su, reach = AnswerFeel.ParryStar * Size * grow;
                    Color tint = BattleFx.Tint(Family), hot = BattleFx.Hot(Family);
                    Color32 body = Family == WarFamily.Void ? _sheet.Dark(a) : _sheet.Ink(tint, 0.9f, a), dark = _sheet.Dark(0.7f * a);
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * 1.5708f + 0.785f;
                        Vector3 d = _sheet.Right * Mathf.Cos(ang) + _sheet.Up * Mathf.Sin(ang);
                        _sheet.Kite(At - d * 0.03f, d, reach * 1.1f, 0.17f * Size, dark, dark);
                        _sheet.Kite(At - d * 0.02f, d, reach * 1.04f, 0.12f * Size, body, body);
                        _sheet.Kite(At, d, reach * 0.9f, 0.028f * Size, _sheet.Ink(Color.white, 1f, a), _sheet.Ink(hot, 1f, a));
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * 1.5708f;
                        Vector3 d = _sheet.Right * Mathf.Cos(ang) + _sheet.Up * Mathf.Sin(ang);
                        _sheet.Kite(At, d, reach * 0.42f, 0.07f * Size, body, body);
                    }
                }
                // The hard ring that opens once around the meeting point, turned to the camera: thin, with a dark line under it.
                float ru = t / BattleFxHitRules.ParryRingSeconds;
                if (ru < 1f)
                {
                    float radius = BattleFxHitRules.ParryRing(ru) * Size, half = Mathf.Lerp(0.022f, 0.006f, ru) * Size, ra = 1f - ru * ru * ru;
                    Color32 ink = _sheet.Ink(BattleFx.Hot(Family), 1f, ra), under = _sheet.Dark(0.75f * ra);
                    Vector3 last = At + _sheet.Right * radius;
                    for (int k = 1; k <= 20; k++)
                    {
                        float ang = k * 0.314159f;
                        Vector3 to = At + (_sheet.Right * Mathf.Cos(ang) + _sheet.Up * Mathf.Sin(ang)) * radius;
                        _sheet.Line(last, to, half * 2.4f, half * 2.4f, under, under);
                        _sheet.Line(last, to, half, half, ink, ink);
                        last = to;
                    }
                }
                float fu = (t - AnswerFeel.ParryLine) / AnswerFeel.ParryFall;
                if (fu > 0f && fu < 1f)
                {
                    float fell = fu * AnswerFeel.ParryFall;
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 o = Vector3.Lerp(_w0, _w1, (k + 0.5f) / 8f);
                        Vector3 drift = _sheet.Right * ((Hash(k, 11) - 0.5f) * 1.6f) + Back * 0.5f + Vector3.up * (0.9f * Hash(k, 13));
                        Vector3 p = o + drift * fell + Vector3.down * (4.5f * fell * fell);
                        Vector3 dir = (Vector3.down * (0.3f + fu) + drift * (1f - fu)).normalized;
                        _sheet.Splinter(Family, p, dir, (0.22f + 0.12f * Hash(k, 12)) * Size, 0.09f * Size, 1f, 1f - fu * fu);
                    }
                }
                if (Passed(1, AnswerFeel.ParryLine)) Shards(Family, (_w0 + _w1) * 0.5f, Vector3.down + Back * 0.4f, 2.5f, 0.8f, 0.07f * Size, 0.5f, Calm ? 3 : 6);
                _sheet.End();
            }

            // ---------------------------------------------------------------- the Clash

            /// <summary>The first touch: each side throws one short blade of an arc behind it, in its own colour. Small on purpose.</summary>
            private void StepClashArc()
            {
                float u = Age / Life, left = 1f - u, radius = Mathf.Lerp(0.25f, 0.6f, 1f - left * left) * Size;
                _sheet.Begin(At);
                float toThem = _sheet.Angle(Back);
                _sheet.Arc(Other, At, radius, toThem - 0.9f, toThem + 0.9f, 0.05f * Size * left, 1f, left, 8);
                _sheet.Arc(Family, At, radius, toThem + Mathf.PI - 0.9f, toThem + Mathf.PI + 0.9f, 0.05f * Size * left, 1f, left, 8);
                _sheet.End();
            }

            /// <summary>
            /// The end. The winner's row of crystal runs from his fist through the loser (From to To) and bursts out behind
            /// him in a crown of splinters; then it thins away. The loser's own crystals fall, dull. Lost: the same the other
            /// way round, smaller and without the flash.
            /// </summary>
            private void StepClashEnd()
            {
                float t = Age, rush = Mathf.Clamp01(t / 0.08f), left = 1f - Mathf.Clamp01((t - 0.2f) / (Life - 0.2f));
                Vector3 way = To - From;
                float span = way.magnitude;
                if (span < 0.05f) { way = Back; span = 0.05f; } else way /= span;
                float reach = Mathf.Lerp(Mathf.Max(0.2f, Vector3.Dot(At - From, way)), span + 0.55f, rush);
                Quaternion along = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up);
                Place(_a, _am, ClashRowMesh(Family, ClashRowMax), Stone(Family), From, along, new Vector3(left, left, reach / (ClashRowMax * ClashRowStep)));
                Vector3 behind = From + way * (span + 0.45f);
                float burst = (t - 0.06f) / 0.3f;
                _sheet.Begin(behind);
                if (burst > 0f && burst < 1f)
                {
                    float eased = 1f - (1f - burst) * (1f - burst), wide = Won ? 1f : 0.6f;
                    Place(_b, _bm, FlareMesh(Family), Family == WarFamily.Void ? Stone(Family) : Lit(Family), behind, along * Quaternion.AngleAxis(t * 200f, Vector3.forward), Vector3.one * (0.7f * wide * eased * (1f - 0.5f * burst)));
                    // A thin hot seam where the row breaks through, for the first frames only.
                    if (burst < 0.25f)
                    {
                        Vector3 across = Vector3.Cross(way, _sheet.Eye - behind);
                        across = across.sqrMagnitude < 1e-6f ? Vector3.up : across.normalized;
                        _sheet.Hard(behind - across * (0.3f * wide), behind + across * (0.3f * wide), 0.011f, Color.white, 1f, 1f);
                    }
                }
                else _b.enabled = false;
                // The loser's own crystals drop, dull.
                float u = t / Life;
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.2566f + 0.7f;
                    Vector3 d = _sheet.Right * Mathf.Cos(a) + _sheet.Up * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(a)));
                    Vector3 at = To + d * (0.2f + 0.5f * u) - Vector3.up * (1.5f * u * u);
                    _sheet.Splinter(Other, at, (d - Vector3.up * (2f * u)).normalized, 0.2f, 0.08f, 0.4f, (1f - u) * 0.9f);
                }
                if (Passed(1, 0f))
                {
                    if (Won)
                    {
                        ScreenFlash(BattleFx.Hot(Family), BattleFx.Tint(Family), AnswerFeel.ClashFlash);
                        Glint(To, Family, 5f, 9f, 0.22f);
                    }
                    else ScreenVignette(BattleFx.Tint(Family), AnswerFeel.ClashEnd(false, Calm).Vignette, 0.4f);
                }
                if (Passed(2, 0.07f)) Shards(Family, behind, way + Vector3.up * 0.3f, 6f, 0.8f, 0.1f, 0.7f, Won ? 10 : 5);
                _sheet.End();
            }

            /// <summary>A whole clash for a picture: a second and a quarter of pushing with a press every 0.15 s, then the end.</summary>
            private void StepClashDemo(float dt)
            {
                _sheet.Hide();
                PlayerController p = Game.Player;
                Vector3 from = p != null && p.Rig != null && p.Rig.HandR != null ? p.Rig.HandR.position + p.transform.forward * 0.25f : At;
                Vector3 to = At + Back * 2.2f;
                if (Foe != null) to = Foe.Rig != null && Foe.Rig.HandR != null ? Foe.Rig.HandR.position + Foe.transform.forward * 0.25f : Foe.ChestPosition;
                if (_demo == null && Passed(1, 0f))
                {
                    _demo = Clash(Family, Other);
                    _demo.Fighters(Who, Foe);
                }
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
