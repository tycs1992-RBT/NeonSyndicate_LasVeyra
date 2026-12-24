using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A sign that an attack is coming. It fills up, and full means the attack lands now. The caller keeps it only to aim
    /// or cancel it; when it has ended every call does nothing.
    /// </summary>
    public sealed class TellMark
    {
        internal BattleFx.TellBody Body;

        /// <summary>True while the sign is still filling or flashing.</summary>
        public bool Live { get { return Body != null; } }

        /// <summary>Moves the sign while it fills: a line from one point to another, a cone from a point towards another, a ring to a new centre (the second point is ignored).</summary>
        public void Aim(Vector3 from, Vector3 to) { if (Body != null) Body.Aim(from, to); }

        /// <summary>Takes the sign away at once, without its flash.</summary>
        public void Cancel() { if (Body != null) Body.End(); }
    }

    public static partial class BattleFx
    {
        private const int TellCap = 24, FlareCap = 14;
        private const float Lift = 0.06f;

        private static readonly List<TellBody> _tells = new List<TellBody>();
        private static readonly Mesh[] _flareMesh = new Mesh[Families];
        private static readonly Material[] _flareLight = new Material[Families];
        private static Material _signMat;
        private static int _signCount;

        private static void ResetTells()
        {
            _tells.Clear();
            _signMat = null;
            _signCount = 0;
            for (int i = 0; i < Families; i++)
            {
                _flareMesh[i] = null;
                _flareLight[i] = null;
            }
            ResetTellBuild();
        }

        /// <summary>
        /// The paint of a sign: the tell shader in its sign mode, where the drawing is worked out for every pixel from
        /// metres on the ground. Without that shader the plain paint is kept and a sign is only a dark bed with an edge.
        /// </summary>
        internal static Material SignMat
        {
            get
            {
                if (_signMat == null)
                {
                    Material plain = TellMat;
                    _signMat = _tellPlain || plain == null ? plain : new Material(plain) { name = "Battle sign" };
                }
                return _signMat;
            }
        }

        /// <summary>A line on the ground that fills from its start to its end; full means it lands now.</summary>
        public static TellMark Line(Vector3 from, Vector3 to, float width, WarFamily f, float seconds)
        {
            // A line's length comes from its two points; its width is the second measure (BattleFxMath.Point).
            return Sign(BattleFxMath.Line, from, to, 1f, Mathf.Max(0.2f, width), f, seconds);
        }

        /// <summary>A ring on the ground that fills from its centre to its rim.</summary>
        public static TellMark Ring(Vector3 centre, float radius, WarFamily f, float seconds)
        {
            return Sign(BattleFxMath.Ring, centre, centre + Vector3.forward, Mathf.Max(0.3f, radius), 0f, f, seconds);
        }

        /// <summary>A cone on the ground that fills from its point outwards. The half angle is in degrees.</summary>
        public static TellMark Cone(Vector3 from, Vector3 ahead, float reach, float halfAngle, WarFamily f, float seconds)
        {
            Vector3 flat = new Vector3(ahead.x, 0f, ahead.z);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.forward;
            return Sign(BattleFxMath.Cone, from, from + flat.normalized, Mathf.Max(0.5f, reach), Mathf.Clamp(halfAngle, 4f, 170f), f, seconds);
        }

        /// <summary>Crystal that swells and lights up on a fist or a muzzle; at its full size the attack leaves.</summary>
        public static TellMark Flare(Transform hand, WarFamily f, float size, float seconds)
        {
            TellMark mark = new TellMark();
            if (hand == null || Root == null) return mark;
            TellBody b = FreeTell(true);
            if (b == null) return mark;
            b.Begin(mark, 3, f, seconds);
            b.Hand = hand;
            b.Size = Mathf.Max(0.05f, size) * (Calm ? 0.7f : 1f);
            b.ShowFlare();
            return mark;
        }

        private static TellMark Sign(int shape, Vector3 from, Vector3 to, float a, float b, WarFamily f, float seconds)
        {
            TellMark mark = new TellMark();
            if (Root == null) return mark;
            TellBody body = FreeTell(false);
            if (body == null) return mark;
            body.Begin(mark, shape, f, seconds);
            body.A = a;
            body.B = b;
            body.ShowSign(from, to);
            return mark;
        }

        private static TellBody FreeTell(bool flare)
        {
            int count = 0;
            for (int i = 0; i < _tells.Count; i++)
            {
                TellBody b = _tells[i];
                if (b.IsFlare != flare) continue;
                count++;
                if (b.Owner == null && b.Root != null) return b;
            }
            if (count >= (flare ? FlareCap : TellCap)) return null;
            TellBody made = new TellBody(flare);
            _tells.Add(made);
            return made;
        }

        private static void StepTells(float dt)
        {
            for (int i = 0; i < _tells.Count; i++) if (_tells[i].Owner != null) _tells[i].Step(dt);
        }

        /// <summary>The light around the crystal in a hand: cut rays in the deep colour of the family, laid over the picture.</summary>
        private static Material FlareLight(WarFamily f)
        {
            int i = (int)f & 3;
            if (_flareLight[i] == null)
            {
                Color c = PowerFlareRules.Deepen(Tint(f));
                _flareLight[i] = PowerFx.Laid(LightMat("Battle hand light " + f, new Color(c.r * 1.7f, c.g * 1.7f, c.b * 1.7f, 0.8f), Tex.PowerFlare(f)));
            }
            return _flareLight[i];
        }

        internal static Mesh FlareMesh(WarFamily f)
        {
            int i = (int)f & 3;
            if (_flareMesh[i] != null) return _flareMesh[i];
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            // A hand may point any way, so the crystal grows to all sides: many thin spikes for Ember and Storm, a few
            // heavy blocks for Void, six clean blades for Glass.
            int count = f == WarFamily.Ember ? 11 : f == WarFamily.Storm ? 16 : f == WarFamily.Void ? 6 : 8;
            float thick = f == WarFamily.Ember ? 0.085f : f == WarFamily.Storm ? 0.042f : f == WarFamily.Void ? 0.23f : 0.065f;
            for (int k = 0; k < count; k++)
            {
                float y = 1f - 2f * (k + 0.5f) / count, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), turn = k * 2.39996f;
                Vector3 d = new Vector3(Mathf.Cos(turn) * r, y, Mathf.Sin(turn) * r);
                float h = f == WarFamily.Void ? 0.55f + 0.12f * (k % 2) : f == WarFamily.Glass ? 0.85f + 0.15f * (k % 2) : 0.55f + 0.15f * (k % 4);
                LookGear.Shard(p, n, t, d * -0.06f, d, thick, h, turn);
            }
            Mesh mesh = Bake(p, n, t);
            mesh.name = "Battle flare " + f;
            _flareMesh[i] = mesh;
            return mesh;
        }

        // ------------------------------------------------------------------ one pooled sign

        internal sealed class TellBody
        {
            public readonly bool IsFlare;
            public Transform Root;
            public TellMark Owner;
            public Transform Hand;
            public float A, B, Size;

            private readonly MeshRenderer _render, _halo;
            private readonly MeshFilter _filter;
            private readonly Mesh _mesh;
            private readonly MaterialPropertyBlock _block;
            private readonly float[] _grid = new float[TellGridCap];
            private int _shape, _gu, _gv;
            private WarFamily _family;
            private float _age, _seconds, _full, _seed;
            private bool _laid;
            private Vector3 _from, _right, _ahead;

            public TellBody(bool flare)
            {
                IsFlare = flare;
                GameObject go = new GameObject(flare ? "Flare" : "Sign");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                if (flare)
                {
                    _render = Part("Crystal", Root, null, null);
                    _filter = _render.GetComponent<MeshFilter>();
                    _halo = Part("Halo", Root, Square(), null);
                }
                else
                {
                    _mesh = new Mesh { name = "Battle sign" };
                    _mesh.MarkDynamic();
                    _filter = go.AddComponent<MeshFilter>();
                    _filter.sharedMesh = _mesh;
                    _render = go.AddComponent<MeshRenderer>();
                    _render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _render.receiveShadows = false;
                    _block = new MaterialPropertyBlock();
                }
                go.SetActive(false);
            }

            public void Begin(TellMark owner, int shape, WarFamily f, float seconds)
            {
                Owner = owner;
                owner.Body = this;
                _shape = shape;
                _family = f;
                _seconds = Mathf.Max(0.02f, seconds);
                _age = 0f;
                _full = -1f;
                _laid = false;
                // Every sign gets its own beat, so two signs side by side never flicker as one.
                _signCount++;
                _seed = (_signCount * 0.618f) % 1f;
            }

            public void End()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                Hand = null;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void ShowFlare()
            {
                _filter.sharedMesh = FlareMesh(_family);
                _render.sharedMaterial = Lit(_family);
                _halo.sharedMaterial = FlareLight(_family);
                Root.gameObject.SetActive(true);
                Step(0f);
            }

            public void ShowSign(Vector3 from, Vector3 to)
            {
                _render.sharedMaterial = SignMat;
                Place(from, to);
                Lay();
                Paint();
                Root.gameObject.SetActive(true);
            }

            public void Aim(Vector3 from, Vector3 to)
            {
                if (IsFlare || !_laid || _full >= 0f) return;
                Place(from, to);
                Lay();
            }

            private void Place(Vector3 from, Vector3 to)
            {
                Vector3 normal;
                _from = Ground(from, out normal);
                Vector3 flat = new Vector3(to.x - from.x, 0f, to.z - from.z);
                if (_shape == BattleFxMath.Line) A = Mathf.Max(0.3f, flat.magnitude);
                _ahead = flat.sqrMagnitude < 1e-6f ? Vector3.forward : flat.normalized;
                _right = new Vector3(_ahead.z, 0f, -_ahead.x);
                Root.SetPositionAndRotation(_from, Quaternion.identity);
                bool ring = _shape == BattleFxMath.Ring, line = _shape == BattleFxMath.Line;
                // The ground is felt on a grid: every 1.4 m along a sign, finer across a wide one and around a big ring.
                _gu = Mathf.Clamp(Mathf.CeilToInt(A / 1.4f) + 1, line ? 2 : 4, line ? 16 : 8);
                _gv = ring ? (A > 6f ? 16 : 10) : line ? (B > 3f ? 4 : 2) : 4;
                RaycastHit hit;
                for (int i = 0; i < _gu; i++)
                    for (int j = 0; j < _gv; j++)
                    {
                        float h = 0f;
                        if (i > 0 || line)
                        {
                            float x, z;
                            BattleFxMath.Point(_shape, i / (float)(_gu - 1), ring ? j / (float)_gv : j / (float)(_gv - 1), A, B, out x, out z);
                            Vector3 at = _from + _right * x + _ahead * z;
                            if (Physics.Raycast(at + Vector3.up * 1.3f, Vector3.down, out hit, 3.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) h = hit.point.y - _from.y;
                        }
                        _grid[i * _gv + j] = h;
                    }
            }

            /// <summary>Builds the mesh on the ground: the bed that carries the drawing and the raised pieces of the family.</summary>
            private void Lay()
            {
                BuildSign(_mesh, _shape, _family, A, B, _grid, _gu, _gv, _right, _ahead, _tellPlain);
                float reach = (_shape == BattleFxMath.Line ? Mathf.Max(A, B) : A) + 1f;
                _mesh.bounds = new Bounds(_shape == BattleFxMath.Ring ? Vector3.zero : _ahead * (A * 0.5f), new Vector3(reach * 2f, 6f, reach * 2f));
                _laid = true;
            }

            /// <summary>Hands the shader the numbers of this sign for this frame. Nothing of the mesh is touched.</summary>
            private void Paint()
            {
                if (_block == null) return;
                float fill = BattleFxMath.Fill(_age, _seconds);
                float snap = _full >= 0f ? 1f : TellShape.Snap(_seconds - _age);
                float gone = _full >= 0f ? Mathf.Clamp01(_full / BattleFxMath.FlashSeconds) : 0f;
                float appear = Mathf.Clamp01(_age / Mathf.Min(0.08f, _seconds * 0.25f));
                float inner = TellShape.Inner(_shape, A, B);
                bool calm = Calm;
                _block.SetVector(SignAId, new Vector4(_shape, A, _shape == BattleFxMath.Cone ? B * Mathf.Deg2Rad : B, 0f));
                _block.SetVector(SignBId, new Vector4(TellShape.Band(inner), appear, inner, calm ? 1f : 0f));
                _block.SetVector(SignTId, new Vector4(fill, calm ? snap * 0.6f : snap, gone, _age + _seed * 10f));
                _block.SetVector(SignFId, new Vector4((int)_family & 3, _seed, _ahead.x, _ahead.z));
                _block.SetColor(SignTintId, BattleFxFamilyRules.SignLight(_family));
                _block.SetColor(SignHotId, BattleFxFamilyRules.SignHot(_family));
                _render.SetPropertyBlock(_block);
            }

            public void Step(float dt)
            {
                if (Root == null) { End(); return; }
                _age += dt;
                float fill = BattleFxMath.Fill(_age, _seconds);
                if (fill >= 1f && _full < 0f) _full = 0f;
                else if (_full >= 0f) _full += dt;
                if (_full >= BattleFxMath.FlashSeconds) { End(); return; }
                if (IsFlare)
                {
                    if (Hand == null) { End(); return; }
                    // The crystal swells out of the hand, slowly at first and fast at the end; the halo tells how close it is.
                    float grown = _full >= 0f ? 1.25f * (1f - _full / BattleFxMath.FlashSeconds) : 0.25f + 0.75f * fill * fill;
                    Root.SetPositionAndRotation(Hand.position, Hand.rotation);
                    _render.transform.localScale = Vector3.one * (Size * grown);
                    Camera cam = Camera.main;
                    if (cam != null) _halo.transform.rotation = cam.transform.rotation;
                    _halo.transform.localScale = Vector3.one * (Size * (_full >= 0f ? 3.4f * (1f - _full / BattleFxMath.FlashSeconds) : 0.6f + 1.5f * fill));
                    return;
                }
                Paint();
            }
        }

        private static readonly int SignAId = Shader.PropertyToID("_SignA"), SignBId = Shader.PropertyToID("_SignB"), SignTId = Shader.PropertyToID("_SignT");
        private static readonly int SignFId = Shader.PropertyToID("_SignF"), SignTintId = Shader.PropertyToID("_SignTint"), SignHotId = Shader.PropertyToID("_SignHot");

        /// <summary>
        /// Puts signs before the player, for pictures: what 0 a line 1.2 m wide and 9 m long, 1 a ring of 2.5 m, 2 a cone
        /// of 60 degrees and 5 m, 3 a boss ring of 14 m, 4 a boss lane 6 m wide and 20 m long. Family 0 Ember, 1 Storm,
        /// 2 Void, 3 Glass; anything else shows all four side by side from left to right. They fill in this many seconds.
        /// </summary>
        public static void DebugSigns(int what, int family, float seconds)
        {
            PlayerController player = Game.Player;
            if (player == null || Root == null) return;
            Transform t = player.transform;
            Vector3 ahead = new Vector3(t.forward.x, 0f, t.forward.z);
            if (ahead.sqrMagnitude < 1e-6f) ahead = Vector3.forward;
            ahead.Normalize();
            Vector3 right = new Vector3(ahead.z, 0f, -ahead.x), feet = t.position;
            bool all = family < 0 || family >= Families;
            float gap = what == 3 ? 30f : what == 4 ? 8f : what == 0 ? 2.6f : 6f;
            seconds = Mathf.Max(0.3f, seconds);
            for (int i = 0; i < Families; i++)
            {
                if (!all && i != family) continue;
                WarFamily f = (WarFamily)i;
                Vector3 lane = feet + right * (all ? (i - 1.5f) * gap : 0f);
                switch (what)
                {
                    case 0: Line(lane + ahead * 1.5f, lane + ahead * 10.5f, 1.2f, f, seconds); break;
                    case 1: Ring(lane + ahead * 4f, 2.5f, f, seconds); break;
                    case 2: Cone(lane + ahead * 7f, -ahead, 5f, 30f, f, seconds); break;
                    case 3: Ring(lane + ahead * 16f, 14f, f, seconds); break;
                    default: Line(lane + ahead * 2f, lane + ahead * 22f, 6f, f, seconds); break;
                }
            }
        }
    }
}
