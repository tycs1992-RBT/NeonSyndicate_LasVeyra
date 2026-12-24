using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The surfaces of the Underheart's stone dressing, one set per region, and the counts of what was placed. Every
    /// material comes from the look banks (scanned stone, rock, wood and metal, tinted per region); when the look is off
    /// or a surface is missing the callers keep what they had.
    /// </summary>
    public static class UnderheartStone
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, int[]> Counts = new Dictionary<string, int[]>();
        private static bool _warned;

        /// <summary>Forgets the materials and counts (Enter Play Mode without a domain reload starts clean).</summary>
        public static void ResetStatics()
        {
            Cache.Clear();
            Counts.Clear();
            _warned = false;
        }

        /// <summary>True when the look is on and the kit files of both rib families are there.</summary>
        public static bool Ready()
        {
            if (!LookMats.On || !LookKit.On) return false;
            bool ok = LookKit.Get("under_g_rib") != null && LookKit.Get("under_b_rib") != null && LookKit.Get("under_g_shaft") != null && LookKit.Get("under_b_shaft") != null;
            if (!ok && !_warned)
            {
                _warned = true;
                Log.Warn("Underheart stone: kit parts under_*.bytes are missing, the rooms keep their old look.");
            }
            return ok;
        }

        /// <summary>Adds to the counts of a region: cells, pieces, triangles, renderers.</summary>
        public static void Note(string region, int cells, int pieces, int triangles, int renderers)
        {
            int[] n;
            if (!Counts.TryGetValue(region ?? "", out n)) { n = new int[4]; Counts[region ?? ""] = n; }
            n[0] += cells; n[1] += pieces; n[2] += triangles; n[3] += renderers;
        }

        /// <summary>One line per region: cells dressed, pieces, triangles of the near level and renderers.</summary>
        public static string DebugReport()
        {
            StringBuilder sb = new StringBuilder("Underheart stone (ready " + Ready() + ")\n");
            int[] sum = new int[4];
            foreach (KeyValuePair<string, int[]> kv in Counts)
            {
                sb.Append(kv.Key).Append(": cells ").Append(kv.Value[0]).Append(", pieces ").Append(kv.Value[1]).Append(", triangles ").Append(kv.Value[2]).Append(", renderers ").Append(kv.Value[3]).Append('\n');
                for (int i = 0; i < 4; i++) sum[i] += kv.Value[i];
            }
            sb.Append("all: cells ").Append(sum[0]).Append(", pieces ").Append(sum[1]).Append(", triangles ").Append(sum[2]).Append(", renderers ").Append(sum[3]);
            return sb.ToString();
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        private static LookRow Row(string map, float tile, float desat, Color tint)
        {
            return new LookRow { Map = map, Tile = tile, Desat = desat, Tint = tint, Bump = 1.25f, Smooth = 0.7f, Grime = 0.6f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0.2f, Macro = 1.1f };
        }

        private static Material Made(string key, LookRow row, bool kit)
        {
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = LookMats.Make("Underheart stone " + key, row);
            if (m != null && kit && m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            Cache[key] = m;
            return m;
        }

        /// <summary>The big faces of a region: 0 wall, 1 floor, 2 ceiling. Never white, never a plate, never a ceiling tile.</summary>
        public static Material Shell(UhStoneStyle s, int face)
        {
            if (s == null) return null;
            LookRow r;
            switch (s.Index * 3 + face)
            {
                case 0: r = Row("StoneAshlar", 2.2f, 0.45f, C(0.38f, 0.30f, 0.25f)); break;
                case 1: r = Row("CobblesLarge", 2.6f, 0.5f, C(0.34f, 0.30f, 0.27f)); break;
                case 2: r = Row("StoneAshlar", 2.8f, 0.5f, C(0.26f, 0.21f, 0.18f)); break;
                case 3: r = Row("StoneAshlar", 1.9f, 0.3f, C(0.62f, 0.52f, 0.40f)); break;
                case 4: r = Row("Cobbles", 2.0f, 0.35f, C(0.60f, 0.50f, 0.40f)); break;
                case 5: r = Row("WoodPlanks", 1.6f, 0.1f, C(0.46f, 0.32f, 0.21f)); break;
                case 6: r = Row("RockCliff", 4.2f, 0.05f, C(0.86f, 0.50f, 0.38f)); r.Strata = 1f; break;
                case 7: r = Row("RockDry", 3.0f, 0.2f, C(0.58f, 0.36f, 0.30f)); break;
                case 8: r = Row("RockCliff", 4.6f, 0.2f, C(0.52f, 0.30f, 0.25f)); break;
                case 9: r = Row("RockMossy", 3.0f, 0.1f, C(0.50f, 0.60f, 0.36f)); r.Moss = 0.9f; break;
                case 10: r = Row("ForestFloor", 2.6f, 0.1f, C(0.50f, 0.62f, 0.34f)); r.Moss = 0.6f; break;
                case 11: r = Row("RockMossy", 3.6f, 0.2f, C(0.34f, 0.40f, 0.26f)); break;
                case 12: r = Row("BrickDark", 2.4f, 0.2f, C(0.50f, 0.30f, 0.26f)); break;
                case 13: r = Row("CobblesLarge", 3.0f, 0.7f, C(0.44f, 0.42f, 0.42f)); break;
                case 14: r = Row("BrickDark", 3.0f, 0.4f, C(0.30f, 0.20f, 0.18f)); break;
                case 15: r = Row("StoneAshlar", 2.4f, 0.8f, C(0.76f, 0.74f, 0.72f)); break;
                case 16: r = Row("MarbleFloor", 2.2f, 0.7f, C(0.56f, 0.54f, 0.58f)); break;
                case 17: r = Row("RockDry", 3.2f, 0.85f, C(0.46f, 0.45f, 0.48f)); break;
                case 18: r = Row("RockCliff", 4.8f, 0.8f, C(0.34f, 0.29f, 0.31f)); break;
                case 19: r = Row("RockDry", 3.4f, 0.8f, C(0.36f, 0.31f, 0.31f)); break;
                default: r = Row("RockCliff", 5.2f, 0.85f, C(0.25f, 0.21f, 0.23f)); break;
            }
            return Made("shell " + s.Index + " " + face, r, false);
        }

        /// <summary>A plain block of a region: door frames, piers, steps and plinths.</summary>
        public static Material Block(UhStoneStyle s)
        {
            if (s == null) return null;
            LookRow r;
            switch (s.Index)
            {
                case 0: r = Row("StoneTrim", 1.7f, 0.4f, C(0.40f, 0.32f, 0.26f)); break;
                case 1: r = Row("StoneTrim", 1.6f, 0.3f, C(0.48f, 0.38f, 0.29f)); break;
                case 2: r = Row("RockDry", 1.6f, 0.9f, C(0.32f, 0.28f, 0.29f)); break;
                case 3: r = Row("StoneRough", 1.5f, 0.3f, C(0.36f, 0.38f, 0.26f)); r.Moss = 0.7f; break;
                case 4: r = Row("StoneRough", 1.5f, 0.8f, C(0.34f, 0.31f, 0.30f)); break;
                case 5: r = Row("StoneTrim", 1.7f, 0.8f, C(0.52f, 0.50f, 0.53f)); break;
                default: r = Row("RockDry", 1.9f, 0.95f, C(0.26f, 0.23f, 0.25f)); break;
            }
            return Made("block " + s.Index, r, false);
        }

        /// <summary>The light of an old glowing plate, held to the eye: its colour stays, it never burns to a white hole.</summary>
        public static Material Soft(Material lamp)
        {
            if (lamp == null || !lamp.HasProperty("_EmissionColor")) return null;
            Material m;
            if (Cache.TryGetValue("soft " + lamp.name, out m) && m != null) return m;
            Color c = lamp.GetColor("_EmissionColor");
            float top = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (top < 0.01f) return null;
            // Clear colours only: a lamp plate that is almost white reads as paper.
            Color full = new Color(c.r / top, c.g / top, c.b / top).gamma;
            float low = Mathf.Min(full.r, Mathf.Min(full.g, full.b));
            full = new Color(Mathf.Clamp01(full.r - low * 0.45f), Mathf.Clamp01(full.g - low * 0.45f), Mathf.Clamp01(full.b - low * 0.45f));
            m = LookMats.GearGlow(full, Mathf.Clamp(top * 0.55f, 0.35f, 1.1f));
            Cache["soft " + lamp.name] = m;
            return m;
        }

        /// <summary>The grown crystal of a family for meshes without corner colours.</summary>
        public static Material Grown(string family)
        {
            Material m;
            if (Cache.TryGetValue("grown " + family, out m) && m != null) return m;
            m = LookMats.NightFamily(LookMats.FamilyCrystal(family), family);
            Cache["grown " + family] = m;
            return m;
        }

        /// <summary>The crystal family of a region.</summary>
        public static string Crystal(UhStoneStyle s) { return s.Index == 0 ? "storm" : (s.Index == 5 ? "void" : "ember"); }

        /// <summary>The colour of a region's lamps.</summary>
        public static Color Light(UhStoneStyle s)
        {
            switch (s.Index)
            {
                case 0: return C(1f, 0.80f, 0.58f);
                case 1: return C(1f, 0.66f, 0.34f);
                case 2: return C(1f, 0.44f, 0.22f);
                case 3: return C(0.92f, 0.78f, 0.36f);
                case 4: return C(1f, 0.60f, 0.30f);
                case 5: return C(0.70f, 0.54f, 1f);
                default: return C(1f, 0.34f, 0.14f);
            }
        }

        /// <summary>The colour of the letters cut into a region's signs.</summary>
        public static Color Inlay(UhStoneStyle s)
        {
            switch (s.Index)
            {
                case 0: return C(0.45f, 1f, 0.90f);
                case 5: return C(0.80f, 0.66f, 1f);
                case 1: case 4: return C(1f, 0.82f, 0.50f);
                default: return C(1f, 0.62f, 0.32f);
            }
        }

        /// <summary>The material of a slot of a kit part in a region; null means this region leaves that slot out.</summary>
        public static Material Part(UhStoneStyle s, string slot)
        {
            if (s == null) return null;
            int i = s.Index;
            LookRow r;
            switch (slot)
            {
                case "stone":
                    switch (i)
                    {
                        case 0: r = Row("StoneTrim", 1.7f, 0.4f, C(0.52f, 0.41f, 0.32f)); break;
                        case 1: r = Row("WoodPlanks", 1.3f, 0.1f, C(0.64f, 0.45f, 0.28f)); break;
                        case 2: r = Row("RockDry", 1.6f, 0.9f, C(0.36f, 0.34f, 0.38f)); break;
                        case 3: r = Row("Bark", 1.0f, 0.2f, C(0.62f, 0.46f, 0.32f)); r.Bump = 1.6f; break;
                        case 4: r = Row("MetalPlate2", 1.1f, 1f, C(0.34f, 0.33f, 0.36f)); r.Metal = 0.8f; r.Smooth = 0.9f; break;
                        case 5: r = Row("StoneTrim", 1.7f, 0.8f, C(0.84f, 0.82f, 0.80f)); break;
                        default: r = Row("RockDry", 1.9f, 0.95f, C(0.15f, 0.14f, 0.17f)); break;
                    }
                    return Made("stone " + i, r, true);
                case "trim":
                    switch (i)
                    {
                        case 0: r = Row("StoneTrim", 1.4f, 0.5f, C(0.46f, 0.38f, 0.32f)); break;
                        case 1: r = Row("Linen", 0.8f, 0f, C(0.70f, 0.22f, 0.16f)); break;
                        case 2: r = Row("RockDry", 1.2f, 0.9f, C(0.24f, 0.22f, 0.24f)); break;
                        case 3: r = Row("RockMossy", 1.4f, 0f, C(0.52f, 0.66f, 0.34f)); r.Moss = 1f; break;
                        case 4: r = Row("MetalPlate2", 0.7f, 1f, C(0.86f, 0.60f, 0.26f)); r.Metal = 0.85f; r.Smooth = 0.9f; break;
                        case 5: r = Row("MarbleFloor", 1.5f, 0.6f, C(0.52f, 0.46f, 0.60f)); break;
                        default: r = Row("RockDry", 1.2f, 1f, C(0.14f, 0.13f, 0.15f)); break;
                    }
                    return Made("trim " + i, r, true);
                case "back":
                    return Made("back " + i, Row("RockDry", 1.6f, 0.8f, i == 5 ? C(0.20f, 0.17f, 0.24f) : (i == 3 ? C(0.14f, 0.17f, 0.10f) : C(0.13f, 0.11f, 0.10f))), true);
                case "iron":
                    r = Row("MetalPlate2", 1.1f, 1f, C(0.30f, 0.29f, 0.30f)); r.Metal = 0.8f; r.Smooth = 0.9f;
                    return Made("iron", r, true);
                case "grate": return i == 4 || i == 6 ? Part(s, "iron") : null;
                case "wax": return i == 0 || i == 1 || i == 5 ? Made("wax", Row("Concrete", 1.0f, 0.3f, C(0.80f, 0.72f, 0.56f)), true) : null;
                case "flame": return i == 0 || i == 1 || i == 5 ? Glow("flame", C(1f, 0.62f, 0.25f)) : null;
                case "lantern": return i == 1 ? Glow("lantern", C(1f, 0.58f, 0.22f)) : null;
                case "fire": return i == 4 || i == 6 ? Glow("fire", C(1f, 0.36f, 0.08f)) : null;
                case "seam": return i == 6 ? Glow("seam", C(1f, 0.34f, 0.06f)) : null;
                case "glow": return i == 0 ? Glow("teal", C(0.10f, 0.85f, 0.75f)) : null;
                case "edge": return i == 2 ? Glow("ember", C(1f, 0.40f, 0.10f)) : null;
                case "gem": return i == 2 || i == 3 || i == 5 ? LookKit.Surface("under_vein", "crystal", Crystal(s)) : null;
                case "crystal": return i == 1 ? null : LookKit.Surface("under_vein", "crystal", Crystal(s));
                default: return null;
            }
        }

        private static Material Glow(string key, Color c)
        {
            Material m;
            if (Cache.TryGetValue("glow " + key, out m) && m != null) return m;
            m = LookMats.GearGlow(c, 1.9f);
            Cache["glow " + key] = m;
            return m;
        }
    }
}
