using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pictures of the fusions: hands out a pooled shape for a fusion and takes it back, and keeps the few meshes and
    /// materials they share. Built on the Look Revamp's crystal kit, crystal and flame shaders. Nothing is drawn when the
    /// new look is off (the system then uses the older effects), and no shape has a collider.
    /// </summary>
    public static class MarkFusionLook
    {
        private const int OvertoneSlot = 7, Slots = 11;

        private static List<MarkFusionShape>[] _spare;
        private static Mesh _shard, _ring, _hoop, _crown;
        private static readonly int EyeId = Shader.PropertyToID("_LookEye");
        private static Material _whiteLine, _softLine;
        private static readonly Dictionary<string, Material> Lines = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static int _warmed;

        /// <summary>Starts clean when Play mode begins without a domain reload.</summary>
        public static void ResetStatics()
        {
            _spare = null;
            _shard = _ring = _hoop = _crown = null;
            _whiteLine = _softLine = null;
            Lines.Clear();
            _warmed = 0;
        }

        private static int SlotOf(MarkFusionKind kind, WarFamily mark)
        {
            return kind == MarkFusionKind.Overtone ? OvertoneSlot + (int)mark : (int)kind;
        }

        /// <summary>The picture for a fusion, placed and switched on. Null when the new look is off.</summary>
        public static MarkFusionShape Rent(MarkFusionCast c, Transform parent)
        {
            if (!LookMats.On) return null;
            int slot = SlotOf(c.Kind, c.Mark);
            MarkFusionShape s = Take(slot);
            if (s == null) s = Build(slot, parent);
            if (s == null) return null;
            s.Begin(c);
            return s;
        }

        /// <summary>Puts a picture back into the pool.</summary>
        public static void Return(MarkFusionShape s)
        {
            if (s == null || s.Root == null) return;
            s.Root.SetActive(false);
            if (_spare == null) _spare = new List<MarkFusionShape>[Slots];
            if (_spare[s.Slot] == null) _spare[s.Slot] = new List<MarkFusionShape>(MarkFusionRules.MaxLive);
            _spare[s.Slot].Add(s);
        }

        /// <summary>Builds one more shape ahead of time. Call it once per frame while nothing is going on.</summary>
        public static void Warm(Transform parent)
        {
            if (_warmed >= Slots - 1 || !LookMats.On) return;
            _warmed++;
            Return(Build(_warmed, parent));
        }

        private static MarkFusionShape Take(int slot)
        {
            List<MarkFusionShape> l = _spare != null ? _spare[slot] : null;
            while (l != null && l.Count > 0)
            {
                MarkFusionShape s = l[l.Count - 1];
                l.RemoveAt(l.Count - 1);
                if (s.Root != null) return s;
            }
            return null;
        }

        private static MarkFusionShape Build(int slot, Transform parent)
        {
            MarkFusionShape s;
            switch (slot)
            {
                case (int)MarkFusionKind.PlasmaArc: s = new PlasmaArcShape(); break;
                case (int)MarkFusionKind.Shatterburst: s = new ShatterburstShape(); break;
                case (int)MarkFusionKind.CinderVortex: s = new CinderVortexShape(); break;
                case (int)MarkFusionKind.Railpull: s = new RailpullShape(); break;
                case (int)MarkFusionKind.FlashFreeze: s = new FlashFreezeShape(); break;
                case (int)MarkFusionKind.CrystalPrison: s = new CrystalPrisonShape(); break;
                default: s = new OvertoneShape((WarFamily)(slot - OvertoneSlot)); break;
            }
            s.Create(slot, parent);
            return s;
        }

        // ------------------------------------------------------------------ shared pieces

        /// <summary>One six-sided crystal, 1 m high, its foot at zero.</summary>
        public static Mesh Shard
        {
            get
            {
                if (_shard == null) _shard = Cluster("Fusion shard", 1, i => new ShardSpec(Vector3.zero, Vector3.up, 0.13f, 1f));
                return _shard;
            }
        }

        /// <summary>A thin ring of radius 1 lying flat.</summary>
        public static Mesh Ring { get { if (_ring == null) _ring = Torus(0.016f); return _ring; } }

        /// <summary>A thicker ring of radius 1 lying flat.</summary>
        public static Mesh Hoop { get { if (_hoop == null) _hoop = Torus(0.042f); return _hoop; } }

        /// <summary>
        /// The light of a fusion as a shape with a dark middle: a crown of short rays around an empty heart (size 1 like a
        /// quad), so one still sees who stands in it. It replaces the soft ball that swallowed both fighters at night.
        /// </summary>
        public static Mesh Crown
        {
            get
            {
                if (_crown != null) return _crown;
                const int Rays = 14;
                Vector3[] v = new Vector3[Rays * 2 * 3];
                Color[] c = new Color[v.Length];
                int[] t = new int[Rays * 2 * 12];
                int n = 0;
                for (int i = 0; i < Rays * 2; i++)
                {
                    float a = i * Mathf.PI / Rays, far = MarkFusionRules.CrownRadius(i);
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    v[i * 3] = d * MarkFusionRules.CrownHole; c[i * 3] = new Color(1f, 1f, 1f, 0f);
                    v[i * 3 + 1] = d * MarkFusionRules.CrownRidge; c[i * 3 + 1] = Color.white;
                    v[i * 3 + 2] = d * far; c[i * 3 + 2] = new Color(1f, 1f, 1f, 0f);
                    int j = (i + 1) % (Rays * 2) * 3, k = i * 3;
                    // Both windings: the light is drawn without culling where the shader allows it, and stands either way where not.
                    t[n++] = k; t[n++] = j; t[n++] = k + 1; t[n++] = k + 1; t[n++] = j; t[n++] = j + 1;
                    t[n++] = k + 1; t[n++] = j + 1; t[n++] = k + 2; t[n++] = k + 2; t[n++] = j + 1; t[n++] = j + 2;
                }
                _crown = new Mesh { name = "Fusion crown" };
                _crown.vertices = v;
                _crown.colors = c;
                _crown.triangles = t;
                _crown.RecalculateBounds();
                return _crown;
            }
        }

        /// <summary>The material of a crown: laid over the picture (so it stays a colour by day and at night), never above twice a white wall.</summary>
        public static Material CrownMat(Color c)
        {
            string key = "crown " + ColorUtility.ToHtmlStringRGBA(c);
            Material m;
            if (Lines.TryGetValue(key, out m) && m != null) return m;
            Color laid = MarkFusionRules.CrownColor(c);
            m = BattleFx.LightMat("Fusion " + key, laid, null);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            Lines[key] = m;
            return m;
        }

        /// <summary>How much a lamp of a fusion is turned down as the eye of the picture opens at night.</summary>
        public static float NightLamp { get { return MarkFusionRules.NightLamp(Shader.GetGlobalFloat(EyeId)); } }

        /// <summary>A bright additive line; its colour comes from the line itself.</summary>
        public static Material WhiteLine
        {
            get
            {
                if (_whiteLine == null) _whiteLine = BattleFx.LightMat("Fusion line", new Color(MarkFusionRules.LineLight, MarkFusionRules.LineLight, MarkFusionRules.LineLight, 1f), null);
                return _whiteLine;
            }
        }

        /// <summary>A soft wide additive line for flames and halos; its colour comes from the line itself.</summary>
        public static Material SoftLine
        {
            get
            {
                if (_softLine == null) _softLine = BattleFx.LightMat("Fusion soft line", new Color(2.2f, 2.2f, 2.2f, 1f), Tex.SoftDot());
                return _softLine;
            }
        }

        /// <summary>A plain additive light colour for rings (brighter than white, so the picture's bloom catches it).</summary>
        public static Material Lit(Color c, float power)
        {
            string key = ColorUtility.ToHtmlStringRGB(c) + " " + Mathf.RoundToInt(power * 10f);
            Material m;
            if (Lines.TryGetValue(key, out m) && m != null) return m;
            // Never above twice a white wall: more only burns out to white.
            power = Mathf.Min(power, MarkFusionRules.LineLight);
            Color deep = PowerFlareRules.Deepen(c);
            // Blue and teal have two strong channels: at that strength they are white to the eye. They get less.
            float seen = (0.2126f * deep.r + 0.7152f * deep.g + 0.0722f * deep.b) * power;
            if (deep.r < deep.g && seen > 0.45f) power *= 0.45f / seen;
            m = PowerFx.Laid(BattleFx.LightMat("Fusion light " + key, new Color(deep.r * power, deep.g * power, deep.b * power, 1f), null));
            Lines[key] = m;
            return m;
        }

        /// <summary>One crystal of a cluster mesh.</summary>
        public struct ShardSpec
        {
            /// <summary>Foot and direction.</summary>
            public Vector3 Foot, Up;
            /// <summary>Radius and height.</summary>
            public float Radius, Height;

            /// <summary>One crystal.</summary>
            public ShardSpec(Vector3 foot, Vector3 up, float radius, float height)
            {
                Foot = foot;
                Up = up;
                Radius = radius;
                Height = height;
            }
        }

        /// <summary>Many crystals in one mesh, so a whole flower of ice is one draw.</summary>
        public static Mesh Cluster(string name, int count, Func<int, ShardSpec> spec)
        {
            List<Vector3> p = new List<Vector3>(count * 54), n = new List<Vector3>(count * 54);
            List<int> t = new List<int>(count * 54);
            for (int i = 0; i < count; i++)
            {
                ShardSpec s = spec(i);
                LookGear.Shard(p, n, t, s.Foot, s.Up.normalized, s.Radius, s.Height, i * 1.7f);
            }
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(p);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh Torus(float tube)
        {
            const int around = 48, sides = 5;
            Vector3[] p = new Vector3[around * sides], n = new Vector3[around * sides];
            int[] t = new int[around * sides * 6];
            for (int i = 0, k = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2f / around;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int j = 0; j < sides; j++)
                {
                    float b = j * Mathf.PI * 2f / sides;
                    Vector3 m = d * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    p[i * sides + j] = d + m * tube;
                    n[i * sides + j] = m;
                    int i1 = (i + 1) % around * sides, j1 = (j + 1) % sides;
                    t[k++] = i * sides + j; t[k++] = i * sides + j1; t[k++] = i1 + j;
                    t[k++] = i1 + j; t[k++] = i * sides + j1; t[k++] = i1 + j1;
                }
            }
            Mesh mesh = new Mesh { name = "Fusion ring" };
            mesh.vertices = p;
            mesh.normals = n;
            mesh.triangles = t;
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>
    /// The picture of one fusion, pooled. A shape is built once, placed when a fusion starts and posed every frame from the
    /// fusion's own clock. The helpers here make its parts: kit crystals, lines that jitter like lightning, rings, soft halos
    /// that face the camera, and two lamps in the two colours of the families that met.
    /// </summary>
    public abstract class MarkFusionShape
    {
        /// <summary>The object everything hangs on.</summary>
        public GameObject Root;
        /// <summary>Its place in the pool.</summary>
        public int Slot;

        /// <summary>The root's transform.</summary>
        protected Transform T;
        /// <summary>The two lamps: the first in the colour of one family, the second in the other.</summary>
        protected Light LampA, LampB;
        /// <summary>Reduced effects: fewer parts, dimmer lamps, slow flicker.</summary>
        protected bool Calm;
        private readonly List<Transform> _facing = new List<Transform>();
        private static readonly Vector3[] Path = new Vector3[16];

        /// <summary>Builds the parts once.</summary>
        public void Create(int slot, Transform parent)
        {
            Slot = slot;
            Root = new GameObject("Fusion look " + slot);
            T = Root.transform;
            T.SetParent(parent, false);
            Make();
            Root.SetActive(false);
        }

        /// <summary>Places the shape for a fusion and switches it on.</summary>
        public void Begin(MarkFusionCast c)
        {
            Calm = MarkFusionSystem.Calm;
            T.position = c.Feet;
            T.rotation = Quaternion.identity;
            T.localScale = Vector3.one;
            Root.SetActive(true);
            Place(c);
            Pose(c);
        }

        /// <summary>One frame of the picture.</summary>
        public void Pose(MarkFusionCast c)
        {
            Draw(c);
            if (Game.Cam == null) return;
            Quaternion q = Game.Cam.transform.rotation;
            for (int i = 0; i < _facing.Count; i++) _facing[i].rotation = q;
        }

        /// <summary>Builds the parts.</summary>
        protected abstract void Make();
        /// <summary>Lays the parts out for one fusion.</summary>
        protected abstract void Place(MarkFusionCast c);
        /// <summary>Moves the parts to the fusion's age.</summary>
        protected abstract void Draw(MarkFusionCast c);

        // ------------------------------------------------------------------ parts

        /// <summary>A lamp without shadows.</summary>
        protected Light Lamp(Color c, float range)
        {
            GameObject go = new GameObject("Lamp");
            go.transform.SetParent(T, false);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.shadows = LightShadows.None;
            l.intensity = 0f;
            return l;
        }

        /// <summary>Moves a lamp and sets its strength.</summary>
        protected void Shine(Light l, Vector3 at, float power)
        {
            l.transform.position = at;
            l.intensity = Mathf.Max(0f, power) * (Calm ? 0.3f : 1f) * MarkFusionLook.NightLamp * MarkFusionRules.LampShare;
        }

        /// <summary>A grown crystal of a family from the Blender kit (1 m high at scale 1), or a plain shard when the kit has none.</summary>
        protected MarkFusionPart Crystal(string family, int kind)
        {
            int first = family == "ember" ? 8 : family == "storm" ? 4 : family == "glass" ? 6 : 1, kinds = family == "void" ? 3 : 2;
            return Kit("solo_" + (first + kind % kinds), family) ?? Splinter(family);
        }

        /// <summary>Any part of the kit, 1 m high at scale 1. Null when it is missing.</summary>
        protected MarkFusionPart Kit(string name, string style)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels.Length == 0) return null;
            int level = Mathf.Min(1, part.Levels.Length - 1);
            string[] slots = part.Slots[level];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = LookMats.FightSurface(name, slots[i], style);
            return new MarkFusionPart(Shapes.MeshObject(name, part.Levels[level], mats, T, false).transform, 1f / Mathf.Max(0.05f, part.Bounds.max.y));
        }

        /// <summary>A single bright shard of a family.</summary>
        protected MarkFusionPart Splinter(string family)
        {
            return new MarkFusionPart(Shapes.MeshObject("Splinter", MarkFusionLook.Shard, new[] { LookPower.Shine(family) }, T, false).transform, 1f);
        }

        /// <summary>A mesh of our own in one material.</summary>
        protected Transform Piece(string name, Mesh mesh, Material m)
        {
            return Shapes.MeshObject(name, mesh, new[] { m }, T, false).transform;
        }

        /// <summary>A crown of light with a dark middle that always faces the camera.</summary>
        protected Transform Halo(Color c)
        {
            Transform t = Piece("Halo", MarkFusionLook.Crown, MarkFusionLook.CrownMat(c));
            _facing.Add(t);
            return t;
        }

        /// <summary>A crown of light lying on the ground, its middle empty.</summary>
        protected Transform Pool(Color c)
        {
            Transform t = Piece("Pool", MarkFusionLook.Crown, MarkFusionLook.CrownMat(new Color(c.r, c.g, c.b, c.a * 0.6f)));
            t.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return t;
        }

        /// <summary>A line in world space with its own colour.</summary>
        protected LineRenderer Line(Color c, float width, int points, bool soft)
        {
            GameObject go = new GameObject("Line");
            go.transform.SetParent(T, false);
            LineRenderer l = go.AddComponent<LineRenderer>();
            l.useWorldSpace = true;
            l.positionCount = points;
            l.sharedMaterial = soft ? MarkFusionLook.SoftLine : MarkFusionLook.WhiteLine;
            l.textureMode = LineTextureMode.Stretch;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.widthMultiplier = width;
            l.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.35f));
            l.startColor = l.endColor = c;
            l.enabled = false;
            return l;
        }

        /// <summary>Draws a line as lightning: jagged, a little arched, thick at the start.</summary>
        protected static void Zap(LineRenderer l, Vector3 from, Vector3 to, float wild, float arch)
        {
            int last = Mathf.Min(l.positionCount, Path.Length) - 1;
            for (int i = 0; i <= last; i++)
            {
                float f = i / (float)last, mid = Mathf.Sin(f * Mathf.PI);
                Path[i] = Vector3.Lerp(from, to, f) + Vector3.up * (arch * mid) + UnityEngine.Random.insideUnitSphere * (wild * Mathf.Min(1f, mid * 1.6f));
                l.SetPosition(i, Path[i]);
            }
        }

        /// <summary>A point on the last line drawn (0 to 1), for branches and partner lines.</summary>
        protected static Vector3 Along(LineRenderer l, float f)
        {
            return Path[Mathf.Clamp(Mathf.RoundToInt(f * (l.positionCount - 1)), 0, Path.Length - 1)];
        }

        /// <summary>A partner line that follows the last one drawn, a little beside it.</summary>
        protected static void Follow(LineRenderer l, float wild)
        {
            int last = Mathf.Min(l.positionCount, Path.Length) - 1;
            for (int i = 0; i <= last; i++) l.SetPosition(i, Path[i] + UnityEngine.Random.insideUnitSphere * (i == 0 || i == last ? 0f : wild));
        }

        /// <summary>Fades a line through its colour.</summary>
        protected static void Fade(LineRenderer l, Color c, float alpha)
        {
            c.a = Mathf.Clamp01(alpha);
            l.startColor = l.endColor = c;
        }

        /// <summary>Fast out, slow in: 0 to 1.</summary>
        protected static float Out(float k)
        {
            k = 1f - Mathf.Clamp01(k);
            return 1f - k * k * k;
        }

        /// <summary>Grows with a small overshoot, like the plain burst does.</summary>
        protected static float Pop(float k)
        {
            k = Mathf.Clamp01(k);
            return (1f - (1f - k) * (1f - k)) * (1f + 0.16f * Mathf.Sin(k * Mathf.PI));
        }
    }

    /// <summary>One crystal, splinter or stone of a shape, with room for its own flight.</summary>
    public sealed class MarkFusionPart
    {
        /// <summary>The object.</summary>
        public readonly Transform T;
        /// <summary>The scale that makes it 1 m high.</summary>
        public readonly float Unit;
        /// <summary>Its size in metres, its foot and its way of flight (what these mean is up to the shape).</summary>
        public float Height, Delay, Spin;
        /// <summary>Foot, direction and flight.</summary>
        public Vector3 At, Way;
        /// <summary>Its turn at rest.</summary>
        public Quaternion Turn = Quaternion.identity;

        /// <summary>Wraps an object.</summary>
        public MarkFusionPart(Transform t, float unit)
        {
            T = t;
            Unit = unit;
        }

        /// <summary>Scales it to a part of its height.</summary>
        public void Grow(float k)
        {
            T.localScale = Vector3.one * Mathf.Max(0.0005f, Unit * Height * k);
        }

        /// <summary>Scales it slimmer than it is high.</summary>
        public void Grow(float k, float thick)
        {
            float s = Mathf.Max(0.0005f, Unit * Height * k);
            T.localScale = new Vector3(s * thick, s, s * thick);
        }

        /// <summary>Shows or hides it.</summary>
        public void Show(bool on)
        {
            if (T.gameObject.activeSelf != on) T.gameObject.SetActive(on);
        }
    }
}
