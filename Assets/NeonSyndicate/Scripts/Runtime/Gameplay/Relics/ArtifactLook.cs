using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The models of the twelve Artifacts. Each is a kit part made by tools/look/blender/kit_relics.py (relic_0 to relic_11,
    /// level 0 the model, level 1 the small charm) with one small moving part of its own (relic_N_m). Two worked materials
    /// carry a crystal of the Artifact's family whose light breathes slowly.
    /// </summary>
    public static class ArtifactLook
    {
        private static readonly Dictionary<string, Material> Worked = new Dictionary<string, Material>(System.StringComparer.Ordinal);
        private static readonly Material[] Crystals = new Material[4];
        private static readonly Color[] Glows = new Color[4];
        private static GameObject _row;

        /// <summary>Forgets the shared materials and the debug row. Call it from GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Worked.Clear();
            for (int i = 0; i < Crystals.Length; i++) { Crystals[i] = null; Glows[i] = Color.black; }
            _row = null;
        }

        public static string Name(int id) { return ArtifactTable.Valid(id) ? ArtifactTable.Names[id] : ""; }

        /// <summary>The crystal family of an Artifact: 0 Ember, 1 Storm, 2 Void, 3 Glass.</summary>
        public static int Family(int id) { return ArtifactTable.Valid(id) ? ArtifactTable.Rows[id].Family : 0; }

        /// <summary>Where it is said to lie, one line.</summary>
        public static string Lies(int id) { return ArtifactTable.Valid(id) ? ArtifactTable.Lies[id] : ""; }

        /// <summary>The clear, strong light of a family (0 Ember, 1 Storm, 2 Void, 3 Glass).</summary>
        public static Color Light(int family)
        {
            switch (family)
            {
                case 0: return new Color(1f, 0.30f, 0.05f);
                case 1: return new Color(0.05f, 0.80f, 0.85f);
                case 2: return new Color(0.55f, 0.15f, 1f);
                default: return new Color(0.25f, 0.60f, 1f);
            }
        }

        /// <summary>One Artifact, its largest side as long as size, its middle at the origin. It turns its small part and breathes by itself.</summary>
        public static GameObject Model(int id, float size)
        {
            GameObject root = new GameObject("Artifact " + (ArtifactTable.Valid(id) ? ArtifactTable.Names[id] : id.ToString()));
            if (!ArtifactTable.Valid(id)) return root;
            LookPart body = LookKit.Get("relic_" + id);
            if (body == null || body.Levels.Length == 0)
            {
                Shapes.Box("Body", root.transform, Vector3.zero, Vector3.one * (size * 0.6f), Mats.Emissive(Light(Family(id)), 1.2f), false);
                return root;
            }
            ArtifactRow row = ArtifactTable.Rows[id];
            float k = size / Mathf.Max(0.01f, row.Span);
            List<Material> own = new List<Material>();
            List<Color> glow = new List<Color>();
            GameObject b = Shapes.MeshObject("Body", body.Levels[0], Slots(body.Slots[0], id, own, glow), root.transform, true);
            b.transform.localScale = Vector3.one * k;
            b.transform.localPosition = -row.Mid * k;
            Transform moving = null;
            LookPart part = LookKit.Get("relic_" + id + "_m");
            if (part != null && part.Levels.Length > 0)
            {
                GameObject m = Shapes.MeshObject("Moving part", part.Levels[0], Slots(part.Slots[0], id, own, glow), b.transform, true);
                m.transform.localPosition = row.Pivot;
                moving = m.transform;
            }
            root.AddComponent<ArtifactLive>().Init(id, moving, b.GetComponent<Renderer>(), own, glow);
            return root;
        }

        /// <summary>The small worn version, 6 cm, at most 400 triangles: no moving part of its own, no light of its own.</summary>
        public static GameObject Charm(int id)
        {
            GameObject root = new GameObject("Artifact charm " + id);
            if (!ArtifactTable.Valid(id)) return root;
            LookPart body = LookKit.Get("relic_" + id);
            if (body == null || body.Levels.Length == 0) return root;
            int level = Mathf.Min(1, body.Levels.Length - 1);
            ArtifactRow row = ArtifactTable.Rows[id];
            float k = 0.06f / Mathf.Max(0.01f, row.Span);
            GameObject b = Shapes.MeshObject("Charm", body.Levels[level], Slots(body.Slots[level], id, null, null), root.transform, false);
            b.transform.localScale = Vector3.one * k;
            b.transform.localPosition = -row.Mid * k;
            return root;
        }

        /// <summary>Debug: the twelve in a row at 45 cm, starting at the given spot. A second call takes them away again.</summary>
        public static void DebugRow(Vector3 at)
        {
            if (_row != null)
            {
                Object.Destroy(_row);
                _row = null;
                return;
            }
            _row = new GameObject("Artifact debug row");
            _row.transform.position = at;
            for (int i = 0; i < ArtifactTable.Count; i++)
            {
                GameObject one = Model(i, 0.45f);
                one.transform.SetParent(_row.transform, false);
                one.transform.localPosition = new Vector3((i - 5.5f) * 0.56f, 1.2f, 0f);
            }
            Log.Info("Artifact debug row: twelve models at " + at);
        }

        // ------------------------------------------------------------------ materials

        /// <summary>
        /// The materials of the slots of a kit level. With a list given, every crystal gets a copy of its own (and its light is
        /// noted) so that one model can breathe alone; without, the shared ones are used.
        /// </summary>
        private static Material[] Slots(string[] slots, int id, List<Material> own, List<Color> glow)
        {
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                int family = SlotFamily(slots[i], id);
                if (family < 0) { mats[i] = Metal(slots[i]); continue; }
                Material shared = Crystal(family);
                if (own == null || shared == null) { mats[i] = shared; continue; }
                Material copy = new Material(shared);
                own.Add(copy);
                glow.Add(Glows[family]);
                mats[i] = copy;
            }
            return mats;
        }

        /// <summary>The family a slot glows in, or -1 for a worked material. "crystal" is the Artifact's own family.</summary>
        internal static int SlotFamily(string slot, int id)
        {
            switch (slot)
            {
                case "crystal": return Family(id);
                case "c_ember": return 0;
                case "c_storm": return 1;
                case "c_void": return 2;
                case "c_glass": return 3;
                default: return -1;
            }
        }

        /// <summary>Worked gold, dark iron, bone or carved stone. The scratches follow the model (not the world), so a turning part does not swim.</summary>
        internal static Material Metal(string slot)
        {
            Material m;
            if (Worked.TryGetValue(slot, out m) && m != null) return m;
            LookRow row = new LookRow { Map = "MetalPlate2", Tile = 0.42f, Bump = 0.45f, Desat = 1f, Smooth = 0.9f, SmoothAdd = 0.10f, Grime = 0.3f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f, Uv = true };
            Material fall;
            switch (slot)
            {
                case "gild": row.Tint = new Color(0.86f, 0.60f, 0.26f); row.Metal = 0.92f; fall = Mats.Chrome; break;
                case "iron": row.Tint = new Color(0.40f, 0.40f, 0.43f); row.Metal = 0.8f; row.SmoothAdd = 0.02f; fall = Mats.DarkMetal; break;
                case "bone": row.Map = "RockDry"; row.Desat = 0.5f; row.Tint = new Color(1.05f, 0.96f, 0.80f); row.Smooth = 0.6f; row.SmoothAdd = 0f; row.Bump = 0.7f; fall = Mats.Solid(new Color(0.78f, 0.72f, 0.60f), 0.35f); break;
                default: row.Map = "StoneTrim"; row.Desat = 0.7f; row.Tint = new Color(0.52f, 0.51f, 0.54f); row.Smooth = 0.6f; row.SmoothAdd = 0f; row.Bump = 1f; fall = Mats.Concrete; break;
            }
            m = LookMats.Make("Artifact " + slot, row);
            if (m != null)
            {
                if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            }
            else m = fall;
            Worked[slot] = m;
            return m;
        }

        /// <summary>The shared crystal of a family: a dark, saturated body (Storm and Glass are pale and need one) with light in it.</summary>
        internal static Material Crystal(int family)
        {
            family = Mathf.Clamp(family, 0, 3);
            if (Crystals[family] != null) return Crystals[family];
            Color c = Light(family);
            float dark = family == 1 || family == 3 ? 0.30f : 0.42f;
            Color body = c * dark, deep = new Color(c.r * c.r * 0.10f, c.g * c.g * 0.10f, c.b * c.b * 0.10f), glow = c.linear * 1.15f;
            body.a = 1f; deep.a = 1f; glow.a = 1f;
            Material m = LookMats.Crystal("Artifact crystal " + family, body, deep, glow, 0.08f);
            if (m != null)
            {
                if (m.HasProperty("_Scale")) m.SetFloat("_Scale", 0.075f);
                Glows[family] = glow;
            }
            else
            {
                m = Mats.Emissive(c, 1.2f);
                Glows[family] = m != null && m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : c;
            }
            Crystals[family] = m;
            return m;
        }

        /// <summary>The light the shared crystal of a family was made with (what a breath multiplies).</summary>
        internal static Color Glow(int family)
        {
            Crystal(family);
            return Glows[Mathf.Clamp(family, 0, 3)];
        }
    }

    /// <summary>Keeps one Artifact model alive: turns its small part and lets its crystal breathe, only while it is seen.</summary>
    public sealed class ArtifactLive : MonoBehaviour
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private int _id;
        private Transform _moving;
        private Renderer _body;
        private List<Material> _own;
        private List<Color> _glow;

        internal void Init(int id, Transform moving, Renderer body, List<Material> own, List<Color> glow)
        {
            _id = id;
            _moving = moving;
            _body = body;
            _own = own;
            _glow = glow;
        }

        private void Update()
        {
            if (_body != null && !_body.isVisible) return;
            if (!ArtifactTable.Valid(_id)) return;
            ArtifactRow row = ArtifactTable.Rows[_id];
            float t = Time.time, v = ArtifactTable.Motion(row, t);
            if (_moving != null)
            {
                if (row.Move == ArtifactMove.Beat) _moving.localScale = Vector3.one * v;
                else _moving.localRotation = Quaternion.AngleAxis(v, row.Axis);
            }
            if (_own == null) return;
            float breath = ArtifactTable.Breath(_id, t);
            for (int i = 0; i < _own.Count; i++) if (_own[i] != null && _own[i].HasProperty(EmissionId)) _own[i].SetColor(EmissionId, _glow[i] * breath);
        }

        private void OnDestroy()
        {
            if (_own == null) return;
            for (int i = 0; i < _own.Count; i++) if (_own[i] != null) Destroy(_own[i]);
            _own.Clear();
        }
    }
}
