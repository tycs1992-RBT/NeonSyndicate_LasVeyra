using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The second dressing of the hidden places. For Rimehollow and the Veilwell it lays one more kit part over the place
    /// (place_NAME_more, made by tools/look/blender/place_two.py) and gives its solid pieces their boxes. For every place
    /// it builds the keeper's disc with two pointed windows of light behind him, and the beam the Artifact turns in.
    /// No real lights. When a part or a material is missing the place stays as it was and one warning is written.
    /// </summary>
    public static class PlaceMore
    {
        private static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();
        private static readonly List<Object> Owned = new List<Object>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        /// <summary>Forgets the materials, the meshes and the warnings (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            for (int i = 0; i < Owned.Count; i++)
            {
                if (Owned[i] == null) continue;
                if (Application.isPlaying) Object.Destroy(Owned[i]); else Object.DestroyImmediate(Owned[i]);
            }
            Owned.Clear();
            Made.Clear();
            Warned.Clear();
        }

        /// <summary>The short name of a place as the dressing knows it: kiln, choir, tide, cage, rime, well.</summary>
        public static string Key(PlaceId id) { return id.ToString().ToLowerInvariant(); }

        /// <summary>Adds the second dressing of "rime" or "well" under the root of that place. Null when it could not be made.</summary>
        public static GameObject Add(Transform parent, string place)
        {
            try { return Build(parent, place); }
            catch (System.Exception e)
            {
                WarnOnce(place, "Second dressing of " + place + " failed, the place stays as it was: " + e.Message);
                return null;
            }
        }

        private static GameObject Build(Transform parent, string place)
        {
            if (parent == null || !PlaceMoreRules.Known(place)) return null;
            string name = PlaceMoreRules.PartName(place);
            LookPart part = LookKit.On ? LookKit.Get(name) : null;
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null || part.Slots == null || part.Slots.Length == 0
                || part.Slots[0].Length > PlaceMoreRules.MostSurfaces)
            {
                WarnOnce(place, "Kit part " + name + " is missing or has too many surfaces, " + place + " stays as it was.");
                return null;
            }
            Material[] near = Materials(place, part.Slots[0]);
            if (near == null)
            {
                WarnOnce(place, "A material for the second dressing of " + place + " is missing, the place stays as it was.");
                return null;
            }
            GameObject root = new GameObject("Second dressing " + place);
            root.transform.SetParent(parent, false);
            GameObject fine = Shapes.MeshObject(name, part.Levels[0], near, root.transform, false);
            Quiet(fine);
            Solids(root.transform, place);
            bool far = part.Levels.Length > 1 && part.Levels[1] != null && part.Slots.Length > 1;
            Material[] farMats = far ? Materials(place, part.Slots[1]) : null;
            if (farMats == null) return root;
            GameObject coarse = Shapes.MeshObject(name + " far", part.Levels[1], farMats, root.transform, false);
            Quiet(coarse);
            LODGroup group = root.AddComponent<LODGroup>();
            LOD[] levels = new LOD[2];
            levels[0] = new LOD(0.3f, new Renderer[] { fine.GetComponent<MeshRenderer>() });
            levels[1] = new LOD(0.004f, new Renderer[] { coarse.GetComponent<MeshRenderer>() });
            group.SetLODs(levels);
            group.RecalculateBounds();
            return root;
        }

        /// <summary>The boxes of the pieces that look solid (pillars, the frozen fall, hearths, standing stones, the well mouth).</summary>
        private static void Solids(Transform root, string place)
        {
            float[] s = PlaceMoreRules.Solids(place);
            if (s.Length < 7) return;
            GameObject all = new GameObject("Second dressing solids");
            all.layer = Layers.World;
            all.transform.SetParent(root, false);
            for (int i = 0; i + 6 < s.Length; i += 7)
            {
                GameObject go = new GameObject("Solid " + (i / 7));
                go.layer = Layers.World;
                go.transform.SetParent(all.transform, false);
                go.transform.localPosition = new Vector3(s[i], s[i + 1], s[i + 2]);
                go.transform.localRotation = Quaternion.Euler(0f, s[i + 6], 0f);
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(s[i + 3], s[i + 4], s[i + 5]);
            }
        }

        /// <summary>
        /// The keeper's stage, once for each place: a low disc where he stands and two pointed windows of light on the wall
        /// behind him, beside the shrine door, so his shape reads from the door of the hall. Seen only, never solid.
        /// </summary>
        public static void Stage(Transform root, PlaceSite site, PlaceParts parts)
        {
            if (root == null || site == null || parts == null || root.Find("Keeper stage") != null) return;
            string place = Key(site.Id);
            try
            {
                Vector3 centre = parts.GuardianCentre, spawn = parts.GuardianSpawn;
                Vector3 d = spawn - centre; d.y = 0f;
                if (d.sqrMagnitude < 1f || parts.GuardianRadius < PlaceMoreRules.PaneAside + 2f) return;
                d.Normalize();
                Material light = PlaceDress.MaterialOf(place, "light");
                if (light == null) { WarnOnce(place + " stage", "The light of the keeper's stage of " + place + " is missing, he stands as before."); return; }
                Color tint = BattleFx.Tint(site.Family);
                Color32 full = new Color(tint.r, tint.g, tint.b, 0.8f), core = new Color(tint.r * 0.45f, tint.g * 0.45f, tint.b * 0.45f, 0.75f), none = new Color(tint.r, tint.g, tint.b, 0f);
                GameObject stage = new GameObject("Keeper stage");
                stage.transform.SetParent(root, true);
                stage.transform.position = Vector3.zero; stage.transform.rotation = Quaternion.identity; stage.transform.localScale = Vector3.one;
                Vector3 lossy = root.lossyScale;
                if (Mathf.Abs(lossy.x - 1f) > 0.001f || Mathf.Abs(lossy.y - 1f) > 0.001f) { Object.Destroy(stage); return; }

                List<Vector3> v = new List<Vector3>(); List<Color32> c = new List<Color32>(); List<int> t = new List<int>();
                float y = spawn.y + PlaceMoreRules.DiscHeight + 0.02f, r = PlaceMoreRules.DiscRadius;
                Ring(v, c, t, spawn, y, r - 0.35f, r - 0.1f, none, full);
                Ring(v, c, t, new Vector3(spawn.x, centre.y, spawn.z), centre.y + 0.03f, r, r + PlaceMoreRules.DiscGlow, new Color32(full.r, full.g, full.b, 150), none);
                float[] shape = PlaceMoreRules.Lancet(PlaceMoreRules.PaneWidth, PlaceMoreRules.PaneFoot, PlaceMoreRules.PaneSpring, PlaceMoreRules.PaneTop, 5);
                float angle = PlaceMoreRules.PaneAngle(parts.GuardianRadius);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 across = new Vector3(-d.z, 0f, d.x);
                    Vector3 dd = d * Mathf.Cos(angle * side) + across * Mathf.Sin(angle * side);
                    Vector3 tt = new Vector3(-dd.z, 0f, dd.x);
                    Vector3 foot = new Vector3(centre.x, centre.y, centre.z) + dd * (parts.GuardianRadius - 0.22f);
                    int mid = v.Count;
                    v.Add(foot + Vector3.up * 2.6f); c.Add(core);
                    int n = shape.Length / 2;
                    for (int i = 0; i < n; i++) { v.Add(foot + tt * shape[i * 2] + Vector3.up * shape[i * 2 + 1]); c.Add(full); }
                    for (int i = 0; i < n; i++) { t.Add(mid); t.Add(mid + 1 + i); t.Add(mid + 1 + (i + 1) % n); }
                }
                Shapes.MeshObject("Keeper stage light", Flat("Keeper stage light", v, c, t), new Material[] { light }, stage.transform, false);
                Quiet(stage.transform.GetChild(stage.transform.childCount - 1).gameObject);

                Material stone = Stone(place);
                if (stone == null) return;
                v.Clear(); c.Clear(); t.Clear();
                Disc(v, t, new Vector3(spawn.x, spawn.y, spawn.z), r, PlaceMoreRules.DiscHeight);
                Mesh disc = Flat("Keeper disc", v, null, t);
                disc.RecalculateNormals();
                Shapes.MeshObject("Keeper disc", disc, new Material[] { stone }, stage.transform, false);
                Quiet(stage.transform.GetChild(stage.transform.childCount - 1).gameObject);
            }
            catch (System.Exception e) { WarnOnce(place + " stage", "The keeper's stage of " + place + " failed, he stands as before: " + e.Message); }
        }

        /// <summary>The beam the Artifact turns in: a six sided shaft of the family's light that thins and fades upward. A child of the Artifact.</summary>
        public static void Beam(Transform prize, PlaceSite site)
        {
            if (prize == null || site == null || prize.Find("Artifact beam") != null) return;
            string place = Key(site.Id);
            try
            {
                Material light = PlaceDress.MaterialOf(place, "light");
                if (light == null) { WarnOnce(place + " beam", "The light of the Artifact's beam of " + place + " is missing, it stands without a beam."); return; }
                Color tint = BattleFx.Tint(site.Family);
                Color32 low = new Color(tint.r, tint.g, tint.b, 0.5f), high = new Color(tint.r, tint.g, tint.b, 0f);
                List<Vector3> v = new List<Vector3>(); List<Color32> c = new List<Color32>(); List<int> t = new List<int>();
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    v.Add(new Vector3(Mathf.Cos(a) * PlaceMoreRules.BeamFoot, -1.2f, Mathf.Sin(a) * PlaceMoreRules.BeamFoot)); c.Add(low);
                    v.Add(new Vector3(Mathf.Cos(a) * PlaceMoreRules.BeamTop, PlaceMoreRules.BeamHeight, Mathf.Sin(a) * PlaceMoreRules.BeamTop)); c.Add(high);
                }
                for (int i = 0; i < 6; i++)
                {
                    int a = i * 2, b = ((i + 1) % 6) * 2;
                    t.Add(a); t.Add(a + 1); t.Add(b); t.Add(b); t.Add(a + 1); t.Add(b + 1);
                }
                GameObject go = Shapes.MeshObject("Artifact beam", Flat("Artifact beam", v, c, t), new Material[] { light }, prize, false);
                Quiet(go);
                Vector3 s = prize.lossyScale;
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, s.x), 1f / Mathf.Max(0.01f, s.y), 1f / Mathf.Max(0.01f, s.z));
            }
            catch (System.Exception e) { WarnOnce(place + " beam", "The Artifact's beam of " + place + " failed: " + e.Message); }
        }

        // ------------------------------------------------------------------ meshes made here

        private static Mesh Flat(string name, List<Vector3> v, List<Color32> c, List<int> t)
        {
            Mesh m = new Mesh();
            m.name = name;
            m.SetVertices(v);
            if (c != null) m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            Owned.Add(m);
            return m;
        }

        private static void Ring(List<Vector3> v, List<Color32> c, List<int> t, Vector3 at, float y, float r0, float r1, Color32 inner, Color32 outer)
        {
            const int n = 24;
            int first = v.Count;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, x = Mathf.Cos(a), z = Mathf.Sin(a);
                v.Add(new Vector3(at.x + x * r0, y, at.z + z * r0)); c.Add(inner);
                v.Add(new Vector3(at.x + x * r1, y, at.z + z * r1)); c.Add(outer);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + ((i + 1) % n) * 2;
                t.Add(a); t.Add(b); t.Add(a + 1); t.Add(b); t.Add(b + 1); t.Add(a + 1);
            }
        }

        /// <summary>A low round step whose faces look up and outward.</summary>
        private static void Disc(List<Vector3> v, List<int> t, Vector3 at, float r, float h)
        {
            const int n = 24;
            int centre = v.Count;
            v.Add(at + Vector3.up * h);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                v.Add(new Vector3(at.x + Mathf.Cos(a) * (r - 0.06f), at.y + h, at.z + Mathf.Sin(a) * (r - 0.06f)));
            }
            for (int i = 0; i < n; i++) { t.Add(centre); t.Add(centre + 1 + (i + 1) % n); t.Add(centre + 1 + i); }
            int side = v.Count;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, x = Mathf.Cos(a), z = Mathf.Sin(a);
                v.Add(new Vector3(at.x + x * r, at.y - 0.05f, at.z + z * r));
                v.Add(new Vector3(at.x + x * (r - 0.06f), at.y + h, at.z + z * (r - 0.06f)));
            }
            for (int i = 0; i < n; i++)
            {
                int a = side + i * 2, b = side + ((i + 1) % n) * 2;
                t.Add(a); t.Add(a + 1); t.Add(b); t.Add(b); t.Add(a + 1); t.Add(b + 1);
            }
        }

        // ------------------------------------------------------------------ materials

        private static Material[] Materials(string place, string[] slots)
        {
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                mats[i] = MaterialOf(place, slots[i]);
                if (mats[i] == null) return null;
            }
            return mats;
        }

        private static Material MaterialOf(string place, string slot)
        {
            switch (slot)
            {
                case "ember": case "storm": case "glass": case "void": return LookMats.FamilyCrystal(slot);
                case "snow": return Snow(place);
                default: return PlaceDress.MaterialOf(place, slot);
            }
        }

        private static Material Snow(string place)
        {
            string key = place + "/snow";
            Material have;
            if (Made.TryGetValue(key, out have) && have != null) return have;
            Color tint = new Color(0.52f, 0.60f, 0.72f, 1f);
            LookRow row = new LookRow
            {
                Map = "RockDry", Tile = 2.4f, Desat = 1f, Bump = 0.5f, Smooth = 0.6f, SmoothAdd = 0f, Metal = 0f,
                Grime = 0f, Moss = 0f, Dust = 0f, Snow = 1f, Wet = 0f
            };
            Material m = LookMats.Make("Second dressing " + place + " snow", row, LookMats.TintTo(row, tint));
            if (m == null) m = Mats.Solid(new Color(0.56f, 0.64f, 0.76f), 0.1f);
            if (m == null) return null;
            if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            m.enableInstancing = true;
            Owned.Add(m);
            Made[key] = m;
            return m;
        }

        /// <summary>Plain dark stone for the disc (a mesh made here has no packed kit corners, so no kit material).</summary>
        private static Material Stone(string place)
        {
            string key = place + "/disc";
            Material have;
            if (Made.TryGetValue(key, out have) && have != null) return have;
            float[] tone = PlaceDressRules.Tint(place, "stone");
            Material m = Mats.Solid(new Color(tone[0] * 0.55f, tone[1] * 0.55f, tone[2] * 0.6f), 0.35f);
            if (m != null) Made[key] = m;
            return m;
        }

        private static void Quiet(GameObject go)
        {
            if (go == null) return;
            Collider[] solid = go.GetComponents<Collider>();
            for (int i = 0; i < solid.Length; i++) Object.Destroy(solid[i]);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r == null) return;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static void WarnOnce(string key, string text)
        {
            if (Warned.Add(key)) Log.Warn(text);
        }
    }
}
