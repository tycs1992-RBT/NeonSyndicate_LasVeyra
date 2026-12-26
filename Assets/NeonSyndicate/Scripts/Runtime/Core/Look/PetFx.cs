using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the pet shows in a fight: its own blow, its far attack, the tag move, the baby's spark, the four signs over its
    /// head, folding into a lantern and back, the lantern and the master's ring. Looks only: nothing here deals damage.
    /// Every call takes a few pooled pieces (one mesh and one shared material each), moves them by their transforms and
    /// lets them end by themselves. The layout follows the pet, the crystal form follows the heart it wears.
    /// </summary>
    public static partial class PetFx
    {
        private const int Cap = 160;
        /// <summary>How a piece comes and goes: grows and shrinks as a whole, rises out of the floor, or only fades.</summary>
        private const int Pop = 0, Rise = 1, Fade = 2;

        private sealed class Piece
        {
            public GameObject Go;
            public Transform T;
            public MeshFilter Filter;
            public MeshRenderer Rend;
            public Piece Twin;
            public Mesh Alt;
            public bool Live, Shown, Face, Along, Painted, Hurry;
            public int Env;
            public WarFamily Family;
            public float Age, Life, Arc, Spin, Break, In, Out, Pulse, Flip;
            public Vector3 From, To, Scale, ScaleTo;
            public Quaternion Turn;
            public Color Tint;
        }

        private static readonly Piece[] _pieces = new Piece[Cap];
        private static Transform _root;
        private static Material _lightMat, _backMat;
        private static readonly Material[] _big = new Material[8], _bigFrom = new Material[8];
        private static MaterialPropertyBlock _block;
        private static int _live, _dropped;
        private static readonly int IdBase = Shader.PropertyToID("_BaseColor"), IdTint = Shader.PropertyToID("_TintColor"), IdColor = Shader.PropertyToID("_Color");

        /// <summary>Pieces alive right now, for the debug page.</summary>
        public static int LivePieces { get { return _live; } }

        /// <summary>Pieces that found no free place in the pool since the last reset.</summary>
        public static int Dropped { get { return _dropped; } }

        /// <summary>Destroys and forgets everything. Call it from BattleFx.ResetStatics.</summary>
        public static void ResetStatics()
        {
            PetPack.ResetStatics();
            if (_root != null) Kill(_root.gameObject);
            _root = null;
            for (int i = 0; i < Cap; i++) _pieces[i] = null;
            Kill(_lightMat);
            Kill(_backMat);
            _lightMat = null;
            for (int i = 0; i < _big.Length; i++) { Kill(_big[i]); _big[i] = null; _bigFrom[i] = null; }
            _backMat = null;
            _block = null;
            _live = 0;
            _dropped = 0;
            ResetShapes();
            ResetFold();
            ResetDebug();
        }

        private static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        /// <summary>The object every piece hangs under. When the scene took it away the pools are forgotten and made again.</summary>
        private static Transform Root
        {
            get
            {
                if (_root == null)
                {
                    for (int i = 0; i < Cap; i++) _pieces[i] = null;
                    _live = 0;
                    ResetFold();
                    GameObject go = new GameObject("Pet effects");
                    _root = go.transform;
                }
                return _root;
            }
        }

        /// <summary>One white light material for every painted shape; the colour comes from the piece.</summary>
        private static Material LightMat
        {
            get
            {
                if (_lightMat == null) _lightMat = BattleFx.LightMat("Pet light", new Color(1f, 1f, 1f, 1f), null);
                return _lightMat;
            }
        }

        /// <summary>A covering paint for the dark plate behind a sign, so the sign reads against a bright sky.</summary>
        private static Material BackMat
        {
            get
            {
                if (_backMat == null) _backMat = Mats.SpriteMat("Pet sign back", Color.white, null);
                return _backMat;
            }
        }

        /// <summary>
        /// The crystal of a family for pieces over 0.4 m: an own copy of the gauntlet stone (lit = its glowing kind) with a
        /// grain made for big faces, less frost and a stronger heart light. It is made again when the game changes its stone.
        /// </summary>
        private static Material BigCrystal(WarFamily f, bool lit)
        {
            Material from = lit ? BattleFx.Lit(f) : BattleFx.Stone(f);
            if (from == null) return null;
            int i = ((int)f & 3) * 2 + (lit ? 1 : 0);
            if (_big[i] != null && _bigFrom[i] == from) return _big[i];
            Kill(_big[i]);
            Material m = new Material(from) { name = "Pet crystal " + f + (lit ? " lit" : "") };
            if (m.HasProperty("_Scale")) m.SetFloat("_Scale", lit ? 0.6f : 0.8f);
            if (m.HasProperty("_Joined")) m.SetFloat("_Joined", 1f);
            if (m.HasProperty("_Frost")) m.SetFloat("_Frost", m.GetFloat("_Frost") * 0.4f);
            if (m.HasProperty("_HeartColor")) { Color c = m.GetColor("_HeartColor"); m.SetColor("_HeartColor", new Color(c.r * 1.6f, c.g * 1.6f, c.b * 1.6f, c.a)); }
            if (m.HasProperty("_HotColor")) { Color c = m.GetColor("_HotColor"); m.SetColor("_HotColor", new Color(c.r * 1.35f, c.g * 1.35f, c.b * 1.35f, c.a)); }
            if (m.HasProperty("_Heart")) { Vector4 v = m.GetVector("_Heart"); m.SetVector("_Heart", new Vector4(Mathf.Min(0.6f, v.x * 1.4f), Mathf.Min(0.6f, v.y * 1.4f), v.z * 1.3f, v.w)); }
            _big[i] = m;
            _bigFrom[i] = from;
            return m;
        }

        // ------------------------------------------------------------------ taking pieces

        private static Piece Take(Mesh mesh, Material mat, Vector3 at, Quaternion turn, Vector3 scale, float wait, float life)
        {
            if (mesh == null || mat == null) return null;
            Transform root = Root;
            if (root == null) return null;
            Piece p = null;
            for (int i = 0; i < Cap; i++)
            {
                if (_pieces[i] == null)
                {
                    GameObject go = new GameObject("Piece");
                    go.transform.SetParent(root, false);
                    Piece made = new Piece { Go = go, T = go.transform, Filter = go.AddComponent<MeshFilter>(), Rend = go.AddComponent<MeshRenderer>() };
                    made.Rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    made.Rend.receiveShadows = false;
                    go.SetActive(false);
                    _pieces[i] = made;
                    p = made;
                    break;
                }
                if (!_pieces[i].Live) { p = _pieces[i]; break; }
            }
            if (p == null || p.Go == null) { _dropped++; return null; }
            p.Filter.sharedMesh = mesh;
            p.Rend.sharedMaterial = mat;
            p.Rend.SetPropertyBlock(null);
            p.Rend.sortingOrder = 0;
            p.Twin = null;
            p.Alt = null;
            p.Flip = 0f;
            p.Live = true;
            p.Shown = false;
            p.Face = p.Along = p.Painted = p.Hurry = false;
            p.Env = Pop;
            p.Age = -Mathf.Max(0f, wait);
            p.Life = Mathf.Max(0.04f, life);
            p.Arc = p.Spin = p.Break = p.Pulse = 0f;
            p.In = 0.15f;
            p.Out = 0.25f;
            p.From = p.To = at;
            p.Scale = p.ScaleTo = scale;
            p.Turn = turn;
            p.Tint = Color.white;
            p.Go.SetActive(false);
            _live++;
            return p;
        }

        /// <summary>A solid crystal of a layout: the stone and, as its twin, the lit core that shows through it.</summary>
        private static Piece Crystal(int layout, WarFamily f, Vector3 at, Quaternion turn, Vector3 scale, float wait, float life, int env)
        {
            bool big = Mathf.Max(scale.x, scale.y) >= 0.42f;
            Piece a = Take(Stone(layout, f), big ? BigCrystal(f, false) : BattleFx.Stone(f), at, turn, scale, wait, life);
            if (a == null) return null;
            a.Env = env;
            a.Family = f;
            Piece b = Take(Core(layout, f), big ? BigCrystal(f, true) : BattleFx.Lit(f), at, turn, scale, wait, life);
            if (b != null) { b.Env = env; b.Family = f; }
            a.Twin = b;
            return a;
        }

        /// <summary>A painted shape of light in the colour of a family (hot is its brightest light).</summary>
        private static Piece Light(Mesh mesh, WarFamily f, bool hot, float bright, Vector3 at, Quaternion turn, Vector3 scale, float wait, float life)
        {
            Piece p = Take(mesh, LightMat, at, turn, scale, wait, life);
            if (p == null) return null;
            Color c = hot ? BattleFx.Hot(f) : BattleFx.Tint(f);
            if (BattleFx.Calm) bright *= 0.7f;
            p.Tint = new Color(c.r * bright, c.g * bright, c.b * bright, 1f);
            p.Painted = true;
            p.Env = Fade;
            p.Family = f;
            return p;
        }

        /// <summary>A soft round glow that looks at the camera.</summary>
        private static Piece Halo(WarFamily f, Vector3 at, float wide, float wait, float life)
        {
            Piece p = Take(BattleFx.Square(), BattleFx.Glow(f), at, Quaternion.identity, Vector3.one * wide, wait, life);
            if (p == null) return null;
            Color c = BattleFx.Tint(f);
            p.Tint = new Color(c.r * 1.3f, c.g * 1.3f, c.b * 1.3f, 1f);
            p.Painted = true;
            p.Face = true;
            p.Env = Fade;
            p.In = 0.2f;
            p.Out = 0.6f;
            return p;
        }

        /// <summary>Lets a piece and its twin fly from one place to another, over an arc, turning, or with the nose along the way.</summary>
        private static void Move(Piece p, Vector3 from, Vector3 to, float arc, float spin, bool along)
        {
            for (int k = 0; k < 2 && p != null; k++)
            {
                p.From = from;
                p.To = to;
                p.Arc = arc;
                p.Spin = spin;
                p.Along = along;
                p = p.Twin;
            }
        }

        /// <summary>Sets how a piece and its twin come and go (shares of its life) and what size it ends at.</summary>
        private static void Shape(Piece p, float inShare, float outShare, Vector3 scaleTo)
        {
            for (int k = 0; k < 2 && p != null; k++)
            {
                p.In = inShare;
                p.Out = outShare;
                p.ScaleTo = scaleTo;
                p = p.Twin;
            }
        }

        // ------------------------------------------------------------------ one frame

        /// <summary>One frame of everything the pet shows. The builder calls it once per frame from BattleFx.Step.</summary>
        public static void Step(float dt)
        {
            PetPack.Step(dt);
            if (_root != null && _live > 0)
            {
                Camera cam = null;
                Quaternion look = Quaternion.identity;
                bool asked = false;
                for (int i = 0; i < Cap; i++)
                {
                    Piece p = _pieces[i];
                    if (p == null || !p.Live) continue;
                    if (p.Go == null) { p.Live = false; _live--; continue; }
                    if (p.Face && !asked)
                    {
                        asked = true;
                        cam = Camera.main;
                        if (cam != null) look = cam.transform.rotation;
                    }
                    StepPiece(p, dt, look);
                }
                if (_live < 0) _live = 0;
            }
            StepFold(dt);
            StepDebug(dt);
        }

        private static void StepPiece(Piece p, float dt, Quaternion look)
        {
            p.Age += dt;
            if (p.Age < 0f) return;
            if (p.Age >= p.Life)
            {
                p.Live = false;
                p.Shown = false;
                p.Go.SetActive(false);
                _live--;
                if (p.Break > 0f) Burst(p.Family, p.T.position, p.Break);
                return;
            }
            float t = p.Age / p.Life, move = p.Hurry ? t * t : t;
            Vector3 at = Vector3.LerpUnclamped(p.From, p.To, move);
            if (p.Arc != 0f) at.y += p.Arc * 4f * t * (1f - t);
            // Coming: a fast swell a little over the full size. Going: it thins away.
            float come = p.In <= 0f ? 1f : Mathf.Clamp01(t / p.In), go = p.Out <= 0f ? 1f : Mathf.Clamp01((1f - t) / p.Out);
            float swell = come < 1f ? Mathf.Sin(come * 1.9f) * 1.057f : 1f;
            bool shrinks = p.ScaleTo.sqrMagnitude < p.Scale.sqrMagnitude;
            float grow = shrinks ? t * t : 1f - (1f - t) * (1f - t);
            Vector3 s = Vector3.LerpUnclamped(p.Scale, p.ScaleTo, grow);
            float alpha = 1f;
            if (p.Env == Pop) s *= swell * (0.25f + 0.75f * go);
            else if (p.Env == Rise) { s.y *= swell * go; float w = (0.55f + 0.45f * come) * (0.7f + 0.3f * go); s.x *= w; s.z *= w; }
            else alpha = Mathf.Min(come, go);
            if (p.Pulse > 0f)
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(p.Age * p.Pulse * Mathf.PI * 2f);
                alpha *= 0.45f + 0.55f * beat;
                s *= 1f + 0.03f * beat;
            }
            Quaternion turn;
            if (p.Face) turn = look * Quaternion.Euler(0f, 0f, p.Spin * p.Age);
            else if (p.Along)
            {
                Vector3 way = p.To - p.From;
                if (p.Arc != 0f) way.y += p.Arc * 4f * (1f - 2f * t);
                turn = way.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(way) : p.Turn;
                if (p.Spin != 0f) turn *= Quaternion.Euler(0f, 0f, p.Spin * p.Age);
            }
            else turn = p.Spin != 0f ? p.Turn * Quaternion.Euler(0f, p.Spin * p.Age, 0f) : p.Turn;
            p.T.SetPositionAndRotation(at, turn);
            p.T.localScale = s;
            if (p.Alt != null && p.Flip > 0f)
            {
                // Two positions of the legs in turn: the beast runs.
                bool second = ((int)(p.Age * p.Flip) & 1) == 1;
                if (second != (p.Filter.sharedMesh == p.Alt)) p.Filter.sharedMesh = second ? p.Alt : _lightMeshes[MBeast];
            }
            if (p.Painted)
            {
                if (_block == null) _block = new MaterialPropertyBlock();
                Color c = new Color(p.Tint.r * alpha, p.Tint.g * alpha, p.Tint.b * alpha, alpha);
                _block.SetColor(IdBase, c);
                _block.SetColor(IdTint, c);
                _block.SetColor(IdColor, c);
                p.Rend.SetPropertyBlock(_block);
            }
            if (!p.Shown) { p.Shown = true; p.Go.SetActive(true); }
        }

        // ------------------------------------------------------------------ what each heart adds

        /// <summary>
        /// A crystal breaks apart in the way of its heart: Ember throws burning shards, Storm forks to the ground, Void pulls
        /// stones and light inward, Glass bursts into splinters. Size 1 is a piece one metre across.
        /// </summary>
        private static void Burst(WarFamily f, Vector3 at, float size)
        {
            float s = Mathf.Clamp(size, 0.15f, 5f);
            float root = Mathf.Sqrt(s);
            switch (f)
            {
                case WarFamily.Ember:
                    BattleFx.Shards(f, at, Vector3.up, 6.5f * root, 0.85f, 0.13f * s, 0.8f, 6);
                    BattleFx.Motes(f, at, Vector3.up, 2.8f, 0.9f, 0.08f * root, 1.1f, 12);
                    BattleFx.Ring(f, at, Vector3.up, 0.2f * s, 1.1f * s, 0.10f * root, 0.28f, false);
                    break;
                case WarFamily.Storm:
                    BattleFx.Shards(f, at, Vector3.up, 6f * root, 0.9f, 0.10f * s, 0.5f, 5);
                    BattleFx.Motes(f, at, Vector3.up, 8f, 1f, 0.06f * root, 0.25f, 14);
                    Forks(at + Vector3.up * (0.5f * s), 1.3f * s, BattleFx.Calm ? 1 : 3, 0.22f);
                    break;
                case WarFamily.Void:
                    BattleFx.Shards(f, at, Vector3.up, 3.2f * root, 0.5f, 0.14f * s, 0.9f, 7);
                    BattleFx.Inward(f, at + Vector3.up * (0.3f * s), 1.2f * s, BattleFx.Calm ? 6 : 12, 0.09f * root);
                    BattleFx.Ring(f, at + Vector3.up * (0.3f * s), Vector3.up, 1.4f * s, 0.12f * s, 0.12f * root, 0.30f, false);
                    break;
                default:
                    BattleFx.Shards(f, at, Vector3.up, 5.5f * root, 1f, 0.11f * s, 0.75f, 10);
                    BattleFx.Motes(f, at, Vector3.up, 1.6f, 1f, 0.05f * root, 0.8f, 8);
                    BattleFx.Ring(f, at, Vector3.up, 0.15f * s, 1.0f * s, 0.04f * root, 0.30f, true);
                    break;
            }
        }

        /// <summary>Forked bolts from a point to the ground around it.</summary>
        private static void Forks(Vector3 from, float reach, int count, float seconds)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value * 0.6f) * Mathf.PI * 2f / Mathf.Max(1, count);
                Vector3 normal;
                Vector3 to = BattleFx.Ground(from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach, out normal);
                LookPetArcs.Play(from, to, seconds);
            }
        }

        /// <summary>
        /// The start of something heavy on the floor: a toothed flash, cracks that stay a moment, the heart's own pieces and
        /// one short light. Radius in metres.
        /// </summary>
        private static void Slam(WarFamily f, Vector3 ground, float radius, float cracksStay, bool light)
        {
            Vector3 lift = ground + Vector3.up * 0.04f;
            Quaternion turn = Quaternion.Euler(0f, Random.value * 360f, 0f);
            Piece star = Light(FloorStar(), f, true, 1.5f, lift, turn, Vector3.one * (radius * 0.6f), 0f, 0.16f);
            if (star != null) { star.ScaleTo = Vector3.one * (radius * 1.15f); star.In = 0.05f; star.Out = 0.7f; }
            Piece cracks = Light(Cracks(), f, false, f == WarFamily.Glass ? 1.5f : 1.1f, lift, turn, new Vector3(radius * 0.5f, 1f, radius * 0.5f), 0.03f, Mathf.Max(0.3f, cracksStay));
            if (cracks != null) { cracks.ScaleTo = new Vector3(radius * 1.2f, 1f, radius * 1.2f); cracks.In = 0.04f; cracks.Out = 0.55f; }
            if (f == WarFamily.Void) BattleFx.Shards(f, lift, Vector3.up, 2.6f, 0.35f, 0.16f * Mathf.Sqrt(radius), 1.0f, 6);
            else if (f == WarFamily.Ember) BattleFx.Motes(f, lift, Vector3.up, 3f, 0.8f, 0.08f, 1.0f, 10);
            else if (f == WarFamily.Storm) Forks(lift + Vector3.up * (0.6f * radius), radius, BattleFx.Calm ? 1 : 2, 0.2f);
            else BattleFx.Motes(f, lift, Vector3.up, 1.2f, 1f, 0.05f, 0.8f, 8);
            if (light) BattleFx.Glint(lift + Vector3.up * 0.5f, f, 3.4f, 5f + 2f * radius, 0.16f);
        }

        /// <summary>A line of light stretched between two points, head at the far end. Width in metres.</summary>
        private static Piece Streak(WarFamily f, Vector3 from, Vector3 to, float width, float wait, float life, bool hot)
        {
            Vector3 way = to - from;
            float far = way.magnitude;
            if (far < 0.01f) return null;
            Piece p = Light(StreakMesh(), f, hot, 1.4f, to, Quaternion.LookRotation(way / far), new Vector3(width, width, far), wait, life);
            if (p != null) { p.In = 0.08f; p.Out = 0.6f; p.ScaleTo = new Vector3(width * 0.35f, width * 0.35f, far); }
            return p;
        }

        private static Vector3 Flat(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return Vector3.forward;
            return dir.normalized;
        }
    }
}
