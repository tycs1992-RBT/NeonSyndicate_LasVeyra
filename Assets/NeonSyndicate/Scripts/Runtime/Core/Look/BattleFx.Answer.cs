using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Two forces pressing against each other. Set it every frame; End decides it.</summary>
    public sealed class ClashLook
    {
        internal BattleFx.ClashBody Body;

        /// <summary>Where both sides stand and who is winning: -1 they, 0 even, 1 me. The meeting point moves towards the loser.</summary>
        public void Set(Vector3 mineAt, Vector3 theirsAt, float balance) { if (Body != null) Body.Set(mineAt, theirsAt, balance); }

        /// <summary>The clash is decided: the loser's force breaks and the winner's ring runs over it.</summary>
        public void End(bool iWon) { if (Body != null) Body.Decide(iWon); }
    }

    public static partial class BattleFx
    {
        private const int PropCap = 16, ClashCap = 3;
        private const int PropPane = 0, PropStar = 1, PropSpiral = 2, PropGlow = 3, PropStreak = 4;

        /// <summary>The family of the player's main hand, for looks that show both sides. It follows BattleHooks.Swapped by itself; set it once at the start of a fight.</summary>
        public static WarFamily Mine = WarFamily.Glass;

        private static readonly Prop[] _props = new Prop[PropCap];
        private static readonly List<ClashBody> _clashes = new List<ClashBody>();
        private static int _nextProp;

        private struct Prop
        {
            public Transform T;
            public MeshFilter Filter;
            public MeshRenderer Render;
            public int Kind;
            public WarFamily Family;
            public float Age, Life, Size;
            public Vector3 From, To;
        }

        private static void ResetAnswers()
        {
            for (int i = 0; i < PropCap; i++) _props[i] = default(Prop);
            _nextProp = 0;
            Mine = WarFamily.Glass;
        }

        private static void ResetClashes() { _clashes.Clear(); }

        private static void OnSwapped(ArmKind main, ArmKind off) { Mine = GauntletRules.Family(main); }

        private static int PutProp(int kind, WarFamily f, Mesh mesh, Material mat, Vector3 from, Vector3 to, float size, float life)
        {
            int i = _nextProp;
            _nextProp = (i + 1) % PropCap;
            Prop p = _props[i];
            if (p.T == null)
            {
                p.Render = Part("Answer", Root, null, null);
                p.Filter = p.Render.GetComponent<MeshFilter>();
                p.T = p.Render.transform;
            }
            p.Filter.sharedMesh = mesh;
            p.Render.sharedMaterial = mat;
            p.Render.enabled = true;
            p.Kind = kind;
            p.Family = f;
            p.Age = 0f;
            p.Life = life;
            p.Size = size;
            p.From = from;
            p.To = to;
            _props[i] = p;
            StepProp(i, 0f);
            return i;
        }

        /// <summary>A star of four long and four short rays, flat, facing along z.</summary>
        private static Mesh StarMesh()
        {
            return Kept("star", () =>
            {
                List<Vector3> p = new List<Vector3>();
                List<int> t = new List<int>();
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f, len = (k & 1) == 0 ? 1f : 0.42f, w = (k & 1) == 0 ? 0.075f : 0.05f;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), s = new Vector3(-d.y, d.x, 0f) * w;
                    int o = p.Count;
                    p.Add(s); p.Add(-s); p.Add(d * len);
                    t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 1);
                }
                Mesh m = new Mesh();
                m.SetVertices(p);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            });
        }

        /// <summary>
        /// The look of one of the five answers. At is where it happens (the pane, the hand, the body), from is where the
        /// attack came from, f the family of the attack. Guard: shards spray off a pane. Parry: a short bright star with a
        /// ring. Catch: the bolt spirals into the hand and glows there. Slip: cold streaks and one ghost of the body.
        /// Clash: a burst of both families.
        /// </summary>
        public static void Answer(BattleAnswer a, Vector3 at, Vector3 from, WarFamily f, float size)
        {
            if (a == BattleAnswer.None || Root == null) return;
            float s = Mathf.Clamp(size, 0.3f, 3f) * (Calm ? 0.75f : 1f);
            Vector3 back = from - at;
            if (back.sqrMagnitude < 1e-4f) back = Vector3.forward;
            back.Normalize();
            switch (a)
            {
                case BattleAnswer.Guard:
                    PutProp(PropPane, f, PlateMesh(Mine), Lit(Mine), back, at, 0.9f * s, 0.20f);
                    Shards(f, at + back * 0.1f, back + Vector3.up * 0.3f, 5f, 0.9f, 0.09f * s, 0.6f, 8);
                    Motes(f, at + back * 0.1f, back, 3f, 1f, 0.05f * s, 0.4f, 6);
                    Ring(Mine, at, back, 0.1f * s, 0.7f * s, 0.05f * s, 0.2f, true);
                    break;
                case BattleAnswer.Parry:
                    PutProp(PropStar, f, StarMesh(), LineMat, back, at, 1.5f * s, 0.17f);
                    Ring(f, at, back, 0.15f * s, 1.5f * s, 0.07f * s, 0.26f, true);
                    Ring(Mine, at, back, 0.10f * s, 0.9f * s, 0.05f * s, 0.34f, false);
                    Motes(f, at, back, 6f, 1f, 0.05f * s, 0.25f, 8);
                    Glint(at, f, 4.5f, 7f, 0.13f);
                    break;
                case BattleAnswer.Catch:
                    Vector3 start = at + back * Mathf.Min(2.4f, Vector3.Distance(from, at));
                    PutProp(PropSpiral, f, BoltMesh(f), f == WarFamily.Void ? Stone(f) : Lit(f), start, at, 0.5f * s, 0.24f);
                    PutProp(PropGlow, f, Square(), Glow(f), at, at, 0.85f * s, 0.70f);
                    Inward(f, at, 0.7f * s, Calm ? 5 : 10, 0.05f * s);
                    break;
                case BattleAnswer.Slip:
                    for (int k = 0; k < (Calm ? 2 : 4); k++)
                    {
                        Vector3 o = at + Vector3.up * (0.25f * k - 0.3f) + Random.insideUnitSphere * 0.25f;
                        PutProp(PropStreak, WarFamily.Glass, Square(), Glow(WarFamily.Glass), o + back * 0.4f, o - back * 1.3f, (0.9f + 0.3f * k) * s, 0.22f);
                    }
                    Motes(WarFamily.Glass, at, -back, 2.5f, 0.6f, 0.04f * s, 0.4f, 6);
                    PlayerController player = Game.Player;
                    if (Game.Fx != null && player != null && player.Rig != null && player.Rig.Body != null && (player.transform.position - at).sqrMagnitude < 16f)
                        Game.Fx.TravelAfterimage(player.Rig.Body, 0.38f);
                    break;
                default:
                    Shards(f, at, back, 5f, 0.8f, 0.10f * s, 0.6f, 7);
                    Shards(Mine, at, -back, 5f, 0.8f, 0.10f * s, 0.6f, 7);
                    Ring(f, at, back, f == WarFamily.Void ? 1.4f * s : 0.15f * s, f == WarFamily.Void ? 0.15f * s : 1.4f * s, 0.08f * s, 0.28f, false);
                    Ring(Mine, at, back, Mine == WarFamily.Void ? 1.0f * s : 0.10f * s, Mine == WarFamily.Void ? 0.1f * s : 1.0f * s, 0.06f * s, 0.34f, true);
                    PutProp(PropStar, f, StarMesh(), LineMat, back, at, 1.1f * s, 0.14f);
                    Glint(at, f, 4f, 7f, 0.14f);
                    break;
            }
        }

        private static void StepProp(int i, float dt)
        {
            Prop p = _props[i];
            p.Age += dt;
            float t = p.Age / p.Life;
            if (t >= 1f || p.T == null)
            {
                if (p.Render != null) p.Render.enabled = false;
                _props[i] = p;
                return;
            }
            Camera cam = Camera.main;
            Quaternion face = cam != null ? cam.transform.rotation : Quaternion.identity;
            switch (p.Kind)
            {
                case PropPane:
                    // From holds the direction the pane faces.
                    p.T.SetPositionAndRotation(p.To, Quaternion.LookRotation(p.From, Mathf.Abs(p.From.y) > 0.9f ? Vector3.forward : Vector3.up));
                    p.T.localScale = Vector3.one * (p.Size * (t < 0.25f ? Mathf.Lerp(0.5f, 1.12f, t / 0.25f) : Mathf.Lerp(1.12f, 0.9f, t)));
                    break;
                case PropStar:
                    p.T.SetPositionAndRotation(p.To, face * Quaternion.Euler(0f, 0f, 22f));
                    float open = t < 0.3f ? t / 0.3f : 1f;
                    p.T.localScale = new Vector3(p.Size * open, p.Size * open, 1f) * (1f - 0.6f * t);
                    break;
                case PropSpiral:
                    Vector3 way = p.To - p.From, side = Vector3.Cross(way, Vector3.up);
                    if (side.sqrMagnitude < 1e-5f) side = Vector3.right;
                    side.Normalize();
                    Vector3 up = Vector3.Cross(side, way).normalized;
                    float turn = t * 12.6f, wide = 0.45f * (1f - t) * (1f - t);
                    Vector3 at = Vector3.Lerp(p.From, p.To, t * t) + (side * Mathf.Cos(turn) + up * Mathf.Sin(turn)) * wide;
                    Vector3 was = p.T.position;
                    p.T.position = at;
                    if (p.Age > dt && (at - was).sqrMagnitude > 1e-6f) p.T.rotation = Quaternion.LookRotation(at - was);
                    p.T.localScale = Vector3.one * (p.Size * (1f - 0.5f * t));
                    break;
                case PropGlow:
                    p.T.SetPositionAndRotation(p.To, face);
                    // Nothing in the hand until the bolt has arrived, then a glow that fades.
                    float lit = t < 0.30f ? 0f : t < 0.42f ? (t - 0.30f) / 0.12f : 1f - (t - 0.42f) / 0.58f;
                    p.T.localScale = Vector3.one * Mathf.Max(0.001f, p.Size * lit);
                    break;
                default:
                    Vector3 mid = Vector3.Lerp(p.From, p.To, t), dir = (p.To - p.From).normalized, look = cam != null ? cam.transform.forward : Vector3.forward;
                    Vector3 across = Vector3.Cross(look, dir);
                    if (across.sqrMagnitude < 1e-5f) across = Vector3.up;
                    p.T.SetPositionAndRotation(mid, Quaternion.LookRotation(look, across));
                    p.T.localScale = new Vector3(p.Size * 1.5f * (1f - t * 0.5f), 0.06f * (1f - t), 1f);
                    break;
            }
            _props[i] = p;
        }

        private static void StepAnswers(float dt)
        {
            for (int i = 0; i < PropCap; i++)
                if (_props[i].Render != null && _props[i].Render.enabled) StepProp(i, dt);
        }

        // ------------------------------------------------------------------ the clash

        /// <summary>
        /// Two forces pressing against each other: a beam of each family from its side to the point where they meet, two
        /// crystals grinding there, sparks of both flying off sideways. Call Set every frame and End when it is decided.
        /// </summary>
        public static ClashLook Clash(WarFamily mine, WarFamily theirs)
        {
            ClashLook look = new ClashLook();
            if (Root == null) return look;
            ClashBody body = null;
            for (int i = 0; i < _clashes.Count && body == null; i++) if (_clashes[i].Owner == null && _clashes[i].Root != null) body = _clashes[i];
            if (body == null)
            {
                if (_clashes.Count >= ClashCap) return look;
                body = new ClashBody();
                _clashes.Add(body);
            }
            body.Begin(look, mine, theirs);
            return look;
        }

        private static void StepClashes(float dt)
        {
            for (int i = 0; i < _clashes.Count; i++) if (_clashes[i].Owner != null) _clashes[i].Step(dt);
        }

        internal sealed class ClashBody
        {
            public Transform Root;
            public ClashLook Owner;

            private readonly MeshRenderer _a, _b, _halo;
            private readonly MeshFilter _am, _bm;
            private BeamBody _mineBeam, _theirBeam;
            private WarFamily _mine, _theirs;
            private Vector3 _from, _to, _meet;
            private float _balance, _age, _idle, _tick, _turn;
            private bool _set;

            public ClashBody()
            {
                GameObject go = new GameObject("Clash");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                _a = Part("Mine", Root, null, null);
                _b = Part("Theirs", Root, null, null);
                _am = _a.GetComponent<MeshFilter>();
                _bm = _b.GetComponent<MeshFilter>();
                _halo = Part("Halo", Root, Square(), null);
                go.SetActive(false);
            }

            public void Begin(ClashLook owner, WarFamily mine, WarFamily theirs)
            {
                Owner = owner;
                owner.Body = this;
                _mine = mine;
                _theirs = theirs;
                _age = 0f;
                _idle = 0f;
                _tick = 0f;
                _set = false;
                _am.sharedMesh = FlareMesh(mine);
                _bm.sharedMesh = FlareMesh(theirs);
                _a.sharedMaterial = Lit(mine);
                _b.sharedMaterial = theirs == WarFamily.Void ? Stone(theirs) : Lit(theirs);
                _halo.sharedMaterial = Glow(theirs);
                _mineBeam = TakeBeam(mine);
                _theirBeam = TakeBeam(theirs);
            }

            public void Set(Vector3 mineAt, Vector3 theirsAt, float balance)
            {
                _from = mineAt;
                _to = theirsAt;
                _balance = Mathf.Clamp(balance, -1f, 1f);
                _idle = 0f;
                _meet = Vector3.Lerp(mineAt, theirsAt, BattleFxMath.Meet(_balance));
                if (!_set)
                {
                    _set = true;
                    Root.gameObject.SetActive(true);
                    Vector3 way = (theirsAt - mineAt).normalized;
                    BattleFx.Ring(_mine, _meet, way, 0.2f, 1.6f, 0.08f, 0.3f, true);
                    BattleFx.Ring(_theirs, _meet, way, _theirs == WarFamily.Void ? 1.8f : 0.2f, _theirs == WarFamily.Void ? 0.2f : 1.3f, 0.08f, 0.36f, false);
                    Glint(_meet, _theirs, 4f, 8f, 0.2f);
                }
                Pose(0f);
            }

            private void Pose(float dt)
            {
                Vector3 way = _to - _from;
                if (way.sqrMagnitude < 1e-5f) way = Vector3.forward;
                way.Normalize();
                _turn = Mathf.Repeat(_turn + dt * 300f, 360f);
                // The two crystals grind: the winner's is bigger and the pair shudders, more the closer the fight is.
                float shake = 0.03f * (1f - Mathf.Abs(_balance) * 0.5f);
                Vector3 jolt = Random.insideUnitSphere * shake;
                Root.position = _meet + jolt;
                Quaternion along = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up);
                _a.transform.localPosition = along * new Vector3(0f, 0f, -0.16f);
                _b.transform.localPosition = along * new Vector3(0f, 0f, 0.16f);
                _a.transform.localRotation = along * Quaternion.Euler(0f, 0f, _turn);
                _b.transform.localRotation = along * Quaternion.Euler(0f, 0f, -_turn);
                float scale = Calm ? 0.34f : 0.46f;
                _a.transform.localScale = Vector3.one * (scale * (1f + 0.35f * _balance));
                _b.transform.localScale = Vector3.one * (scale * (1f - 0.35f * _balance));
                Camera cam = Camera.main;
                if (cam != null) _halo.transform.rotation = cam.transform.rotation;
                _halo.transform.localScale = Vector3.one * (1.3f + 0.25f * Mathf.Sin(_age * 9f));
                if (_mineBeam != null) _mineBeam.Set(_from, _meet, 0.20f + 0.08f * _balance);
                if (_theirBeam != null) _theirBeam.Set(_to, _meet, 0.20f - 0.08f * _balance);
            }

            public void Decide(bool iWon)
            {
                WarFamily winner = iWon ? _mine : _theirs, loser = iWon ? _theirs : _mine;
                Vector3 toLoser = ((iWon ? _to : _from) - _meet).normalized;
                if (_set)
                {
                    Shards(loser, _meet, toLoser + Vector3.up * 0.3f, 7f, 0.7f, 0.12f, 0.8f, 12);
                    Shards(winner, _meet, toLoser, 4f, 1f, 0.09f, 0.6f, 5);
                    Motes(winner, _meet, toLoser, 6f, 1f, 0.06f, 0.5f, 12);
                    BattleFx.Ring(winner, _meet, toLoser, winner == WarFamily.Void ? 2.6f : 0.2f, winner == WarFamily.Void ? 0.2f : 2.6f, 0.12f, 0.4f, true);
                    BattleFx.Ring(winner, _meet + toLoser * 0.6f, toLoser, winner == WarFamily.Void ? 1.6f : 0.1f, winner == WarFamily.Void ? 0.1f : 1.6f, 0.07f, 0.5f, false);
                    Glint(_meet, winner, 5f, 9f, 0.22f);
                }
                Free();
            }

            private void Free()
            {
                if (_mineBeam != null) _mineBeam.Free();
                if (_theirBeam != null) _theirBeam.Free();
                _mineBeam = null;
                _theirBeam = null;
                if (Owner != null) Owner.Body = null;
                Owner = null;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void Step(float dt)
            {
                if (Root == null) { Free(); return; }
                _age += dt;
                _idle += dt;
                if (_idle > (_set ? 0.6f : 5f)) { Free(); return; }
                if (!_set) return;
                Pose(dt);
                _tick -= dt;
                if (_tick > 0f) return;
                _tick = Calm ? 0.2f : 0.09f;
                Vector3 way = (_to - _from).normalized, side = Vector3.Cross(way, Random.onUnitSphere).normalized;
                WarFamily f = Random.value < 0.5f + 0.3f * _balance ? _mine : _theirs;
                if (f == WarFamily.Void) Inward(f, _meet, 0.8f, 3, 0.06f);
                else Motes(f, _meet, side, 6f, 0.5f, 0.055f, 0.35f, 3);
                if (Random.value < 0.3f) Shards(f == _mine ? _theirs : _mine, _meet, side + Vector3.up * 0.4f, 4f, 0.6f, 0.07f, 0.6f, 1);
            }
        }
    }
}
