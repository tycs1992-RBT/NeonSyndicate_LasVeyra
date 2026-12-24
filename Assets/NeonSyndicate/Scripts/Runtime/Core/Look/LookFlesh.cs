using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: skin for the live people and hides for the creatures. People keep their painted maps and get the skin
    /// shader. Creatures keep their palette, and their meshes carry the rest pose so scales, fur, chitin or stone can lie on
    /// the body without swimming while it moves.
    /// </summary>
    public static class LookFlesh
    {
        private static readonly Dictionary<Material, Material> Skins = new Dictionary<Material, Material>();
        private static Shader _skin;
        private static Texture2D _hide;
        private static bool _tried;

        public static void ResetStatics()
        {
            Skins.Clear();
            _sweepAt = 64;
            _skin = null;
            _hide = null;
            _tried = false;
            LookBeast.ResetStatics();
            LookHair.ResetStatics();
        }

        // ------------------------------------------------------------------ people

        /// <summary>Swaps the plain skin materials of a live body for living skin. Safe to call more than once.</summary>
        public static void Dress(GameObject visual)
        {
            if (visual == null || !LookMats.On) return;
            if (!_tried)
            {
                _tried = true;
                _skin = Resources.Load<Shader>("Look/Shaders/LookSkin");
                if (_skin != null && !_skin.isSupported) _skin = null;
            }
            if (_skin == null) return;
            foreach (SkinnedMeshRenderer r in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = SkinOf(mats[i]);
                    if (m == null) continue;
                    mats[i] = m;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static int _sweepAt = 64;

        /// <summary>Gives back the living skins of people who left: their plain skin is gone, nobody asks for the pair again.</summary>
        private static void Sweep()
        {
            if (Skins.Count < _sweepAt) return;
            List<Material> gone = new List<Material>();
            foreach (KeyValuePair<Material, Material> pair in Skins) if (pair.Key == null) gone.Add(pair.Key);
            foreach (Material key in gone)
            {
                Material skin;
                if (Skins.TryGetValue(key, out skin) && skin != null) UnityEngine.Object.Destroy(skin);
                Skins.Remove(key);
            }
            _sweepAt = Mathf.Max(64, Skins.Count * 2);
        }

        private static Material SkinOf(Material from)
        {
            if (from == null || from.shader == _skin || !from.HasProperty("_BaseMap")) return null;
            Material m;
            if (Skins.TryGetValue(from, out m) && m != null) return m;
            string name = from.name.ToLowerInvariant();
            if (!name.Contains("_skin") && !name.Contains("_complexion")) return null;
            Sweep();
            m = new Material(_skin) { name = from.name + " Look" };
            m.SetTexture("_BaseMap", from.GetTexture("_BaseMap"));
            m.SetTextureScale("_BaseMap", from.GetTextureScale("_BaseMap"));
            m.SetTextureOffset("_BaseMap", from.GetTextureOffset("_BaseMap"));
            Texture bump = from.HasProperty("_BumpMap") ? from.GetTexture("_BumpMap") : null;
            if (bump != null) m.SetTexture("_BumpMap", bump);
            m.SetTexture("_PoreN", LookMats.Map("Leather", "N"));
            if (from.HasProperty("_BaseColor")) m.SetColor("_BaseColor", from.GetColor("_BaseColor"));
            Skins[from] = m;
            return m;
        }

        // ------------------------------------------------------------------ creatures

        /// <summary>What covers a species: 1 scales, 2 fur or feathers, 3 chitin plates, 4 stone and ice, 5 old iron, 6 thin skin.</summary>
        public static float CoverOf(string species)
        {
            switch (species)
            {
                case "neon_jackal":
                case "rime_griffin":
                case "sun_griffin":
                case "frost_stalker": return 2f;
                case "ash_burrower":
                case "cinder_moth":
                case "ember_scavenger":
                case "glass_mite":
                case "glasswing_ambusher":
                case "kiln_crab": return 3f;
                case "golem_foreman":
                case "sand_golem":
                case "shard_golem":
                case "glacier_titan": return 4f;
                case "repair_construct":
                case "extraction_sentinel":
                case "furnace_caster": return 5f;
                case "hollow":
                case "hollow_shade":
                case "snow_hollow":
                case "mirage_djinn":
                case "mirror_wraith":
                case "wraith_queen": return 6f;
                default: return 1f;
            }
        }

        /// <summary>Writes the rest pose and the cover into a creature mesh (uv 2 and 3) and makes sure the hide picture is there.</summary>
        public static void Hide(Mesh mesh, List<Vector3> points, List<Vector3> normals, string species)
        {
            if (!LookMats.On || points.Count == 0 || normals.Count != points.Count) return;
            float cover = CoverOf(species);
            List<Vector4> rest = new List<Vector4>(points.Count);
            for (int i = 0; i < points.Count; i++) rest.Add(new Vector4(points[i].x, points[i].y, points[i].z, cover));
            mesh.SetUVs(2, rest);
            mesh.SetUVs(3, normals);
            Hide();
        }

        /// <summary>Makes sure the hide picture is painted and bound.</summary>
        internal static void Hide()
        {
            if (_hide != null) return;
            _hide = Paint();
            Shader.SetGlobalTexture("_LookHide", _hide);
        }

        /// <summary>
        /// The hide picture, made once: red the dome of each scale, green the groove between scales, blue fine wrinkles,
        /// alpha soft blotches. It repeats without a seam.
        /// </summary>
        private static Texture2D Paint()
        {
            const int size = 512, cells = 14;
            float[] jx = new float[cells * cells], jy = new float[cells * cells], tone = new float[cells * cells];
            System.Random r = new System.Random(4121);
            for (int i = 0; i < jx.Length; i++)
            {
                jx[i] = 0.5f + ((float)r.NextDouble() - 0.5f) * 0.55f;
                jy[i] = 0.5f + ((float)r.NextDouble() - 0.5f) * 0.55f;
                tone[i] = (float)r.NextDouble();
            }
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size * cells, v = (float)y / size * cells;
                    int cx = (int)u, cy = (int)v, own = 0;
                    float d1 = 9f, d2 = 9f;
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int gx = cx + ox, gy = cy + oy, k = ((gy + cells) % cells) * cells + (gx + cells) % cells;
                            float dx = gx + jx[k] + (gy & 1) * 0.0f - u, dy = gy + jy[k] - v, d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d < d1) { d2 = d1; d1 = d; own = k; }
                            else if (d < d2) d2 = d;
                        }
                    }
                    float groove = Mathf.Clamp01(1f - (d2 - d1) * 4.2f), dome = Mathf.Clamp01(1f - d1 * d1 * 1.25f) * (1f - groove * groove * 0.85f);
                    float fine = Mathf.PerlinNoise(x * 0.125f + 7f, y * 0.125f) * 0.6f + Mathf.PerlinNoise(x * 0.3f, y * 0.3f + 31f) * 0.4f;
                    px[y * size + x] = new Color32((byte)(dome * 255f), (byte)(groove * 255f), (byte)(Mathf.Clamp01(fine) * 255f), (byte)(tone[own] * 255f));
                }
            }
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "Look hide", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
