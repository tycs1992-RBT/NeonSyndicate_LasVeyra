using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Turns the notes shapes leave behind (LookStandIn) into drawn Blender parts, in the stone, rock or crystal of the
    /// place they stand in, and hands back the geometry that no part replaced (Solid does the same for collision).
    /// </summary>
    public static partial class LookBuild
    {
        private static readonly string[] Rocks = { "rock_1", "rock_2", "rock_3", "rock_4", "rock_5", "rock_6", "rock_7", "rock_8" };
        private static readonly string[] Big = { "outcrop_1", "rock_3", "outcrop_1", "rock_6", "rock_2" };
        private static readonly string[] Cliffs = { "cliff_1", "cliff_2" }, Hoodoos = { "hoodoo_1", "hoodoo_2", "hoodoo_3" }, Buttes = { "butte_1", "butte_2" };
        private static readonly string[] Arches = { "rockarch_1", "rockarch_2" }, Solos = { "solo_1", "solo_2", "solo_3", "solo_4", "solo_5", "solo_6", "solo_7", "solo_8", "solo_9" }, Clusters = { "cluster_1", "cluster_2", "cluster_3", "cluster_4", "cluster_5", "cluster_6", "cluster_7", "cluster_8", "cluster_9" };
        private static readonly string[] Trees = { "tree_1", "tree_2", "tree_3" }, Dead = { "dead_1", "dead_2" }, Bushes = { "bush_1", "bush_2" }, Tufts = { "tuft_1", "tuft_2" };
        private static readonly string[] Ferns = { "fern_1", "fern_2" }, Pines = { "pine_1", "pine_2", "pine_3", "pine_4" }, Palms = { "palm_1", "palm_2" };

        /// <summary>Draws the parts of a batch and returns what is left of it (the batch itself when the kit is off).</summary>
        public static MeshBuilder Draw(MeshBuilder b, Material mat, Transform space = null, Transform owner = null)
        {
            return Swap(b, Tone(mat), space, owner, true);
        }

        /// <summary>The same leftover geometry without drawing anything (the far version of a batch).</summary>
        public static MeshBuilder Rest(MeshBuilder b) { return Swap(b, "", null, null, false); }

        /// <summary>What still has to stop the player from a batch: everything except the shapes whose drawn part brings its own solid (LookSolid).</summary>
        public static MeshBuilder Solid(MeshBuilder b)
        {
            if (b == null || b.StandIns == null || b.StandIns.Count == 0 || !LookKit.On || !Application.isPlaying) return b;
            bool[] gone = new bool[b.VertexCount];
            for (int i = 0; i < b.StandIns.Count; i++)
            {
                LookStandIn s = b.StandIns[i];
                if (!LookSolidRules.Carries(s.Part) || !Exists(s.Part)) continue;
                for (int v = s.V0; v < s.V1; v++) gone[v] = true;
            }
            return b.Without(gone);
        }

        private static MeshBuilder Swap(MeshBuilder b, string tone, Transform space, Transform owner, bool draw)
        {
            if (b == null || b.StandIns == null || b.StandIns.Count == 0 || !LookKit.On) return b;
            Matrix4x4 w = space != null ? space.localToWorldMatrix : Matrix4x4.identity;
            bool[] gone = new bool[b.VertexCount];
            for (int i = 0; i < b.StandIns.Count; i++)
            {
                LookStandIn s = b.StandIns[i];
                if (!(draw ? Place(s.Part, s.Style, space != null ? w * s.M : s.M, tone, owner) : Exists(s.Part))) continue;
                for (int v = s.V0; v < s.V1; v++) gone[v] = true;
            }
            return b.Without(gone);
        }

        /// <summary>What a material means for a crystal or rock drawn in it.</summary>
        private static string Tone(Material m)
        {
            if (m == null) return "";
            if (m == Mats.SnowPeak) return "snow";
            if (m == GothicRealmMaterials04OB.For("teal")) return "teal";
            if (m == GothicRealmMaterials04OB.For("crystal")) return "violet";
            return "stone";
        }

        private static int Hash(Vector3 p)
        {
            int h = Mathf.RoundToInt(p.x * 7.3f) * 73856093 ^ Mathf.RoundToInt(p.z * 6.1f) * 19349663 ^ Mathf.RoundToInt(p.y * 3.7f) * 83492791;
            return (h ^ (h >> 13)) & 0x7fffffff;
        }

        private static string Pick(string[] a, int h) { return a[h % a.Length]; }

        private static bool InCity(Vector3 p) { return Mathf.Abs(p.x) < CityLayout.CoreHalf + 30f && Mathf.Abs(p.z) < CityLayout.CoreHalf + 30f; }

        /// <summary>The building stone of a place, so districts differ.</summary>
        public static string Stone(Vector3 p)
        {
            if (p.y > 700f || p.y < -30f) return "room";
            if (!InCity(p))
            {
                WildBiome b = WildsLayout.BiomeAt(p.x, p.z);
                return b == WildBiome.HoodooBadlands ? "rose" : b == WildBiome.DuneSea ? "pale" : b == WildBiome.FrostTaiga ? "dark" : "grey";
            }
            switch (CityLayout.DistrictAt(p.x, p.z))
            {
                case District.OldSilver: case District.GlassHeights: return "pale";
                case District.GraveFrequency: case District.AshUnderpass: case District.SkyrailOrbit: return "dark";
                case District.MirageStrip: case District.BrassProjects: case District.QuartzBadlands: return "rose";
                default: return "grey";
            }
        }

        /// <summary>The living rock of a place.</summary>
        public static string Rock(Vector3 p)
        {
            if (CityLayout.IsSnowGround(p.x, p.z)) return "frost";
            if (InCity(p)) return CityLayout.DistrictAt(p.x, p.z) == District.QuartzBadlands ? "pale" : "grey";
            switch (WildsLayout.BiomeAt(p.x, p.z))
            {
                case WildBiome.HoodooBadlands: return "red";
                case WildBiome.DuneSea: return "pale";
                case WildBiome.CrystalBarrens: return "dark";
                case WildBiome.FrostTaiga: return "frost";
                default: return "grey";
            }
        }

        private static bool Exists(string part)
        {
            switch (part)
            {
                case "drop": return LookKit.Has("spire_bay");
                case "cluster": return LookKit.Has("cluster_1");
                case "ivywall": case "ivyhang": return LookKit.HasLeaves && LookKit.Has("ivywall_1");
                case "-": case "tree": case "bush": case "juniper": case "pine": return LookKit.HasLeaves && LookKit.Has("tree_1");
                case "rock": case "outcrop": case "cliff": case "hoodoo": case "butte": case "rockarch": return LookKit.Has("rock_1");
                case "solo": case "mineral_pier": case "crystal_seam": return LookKit.Has("solo_1");
                case "basalt_strata": return LookKit.Has("cliff_1");
                case "fern_colony": return LookKit.Has("fern_1");
                case "palm": case "dead": case "tuft": case "reeds": return LookKit.Has("palm_1");
                case "cavern_shell": case "root_causeway": case "castellan_mantle": case "record_lens": return false;
                default: return LookKit.Has(part);
            }
        }

        /// <summary>
        /// A rock face in place of a plain block of rock, as wide, high and deep as the wall that stops the player
        /// (false: the parts are not here, draw the block).
        /// </summary>
        public static bool Face(Vector3 foot, Quaternion turn, Vector3 size, int seed)
        {
            if (!LookKit.On) return false;
            string part = Pick(Cliffs, seed & 0xff);
            LookPart p = LookKit.Get(part);
            if (p == null) return false;
            Bounds b = p.Bounds;
            Vector3 k = new Vector3(size.x * 1.08f / Mathf.Max(0.05f, b.size.x), size.y * 1.1f / Mathf.Max(0.05f, b.size.y), size.z * 1.12f / Mathf.Max(0.05f, b.size.z));
            Matrix4x4 m = Matrix4x4.TRS(foot - Vector3.up * (size.y * 0.05f), turn, k) * Matrix4x4.Translate(new Vector3(-b.center.x, -b.min.y, -b.center.z));
            return LookField.Add(part, Rock(foot), m, null);
        }

        private static Matrix4x4 Local(Vector3 at, Vector3 scale) { return LookStandIn.Frame(at, 0f, scale); }

        /// <summary>Plants are noted with the height they should have; this turns it into a scale.</summary>
        private static bool Grow(string part, string style, Matrix4x4 m, Transform owner)
        {
            LookPart p = LookKit.Get(part);
            if (p == null) return false;
            return LookField.Add(part, style, m * Local(Vector3.zero, Vector3.one / Mathf.Max(0.05f, p.Bounds.max.y)), owner);
        }

        /// <summary>One crystal as tall as asked, growing out of the ground at a place (false: the parts are not here, build the old shape).</summary>
        public static bool Crystal(string part, string style, Vector3 at, float height, float yaw)
        {
            return Grow(part, style, LookStandIn.Frame(at - Vector3.up * (height * 0.04f), yaw, Vector3.one * height), null);
        }

        /// <summary>Which family grows wild in a place: Ember in the red badlands, Storm where the old art was teal, Void elsewhere.</summary>
        private static string Vein(Vector3 at, string tone)
        {
            if (tone == "teal") return "teal";
            return at.y < 700f && at.y > -30f && !InCity(at) && WildsLayout.BiomeAt(at.x, at.z) == WildBiome.HoodooBadlands ? "ember" : "violet";
        }

        /// <summary>A grown crystal in the shape of its family (parts 1 to 3 Void, 4 and 5 Storm, 6 and 7 Glass, 8 and 9 Ember).</summary>
        private static bool Grown(string[] parts, int h, string style, Matrix4x4 m, Transform owner)
        {
            string family = LookMats.Family(style);
            int first = family == "storm" ? 3 : family == "glass" ? 5 : family == "ember" ? 7 : 0;
            return LookField.Add(parts[first + h % (first == 0 ? 3 : 2)], style, m, owner);
        }

        private static bool Place(string part, string style, Matrix4x4 m, string tone, Transform owner)
        {
            Vector3 at = m.GetColumn(3);
            int h = Hash(at);
            switch (part)
            {
                case "-": case "drop": return Exists(part);
                case "ivywall": case "ivyhang":
                    if (!LookKit.HasLeaves || at.y > 700f || at.y < -30f || CityLayout.IsSnowGround(at.x, at.z) || (!InCity(at) && WildsLayout.BiomeAt(at.x, at.z) != WildBiome.ScrubSteppe)) return false;
                    return LookField.Add(part + ((h & 1) == 0 ? "_1" : "_2"), "", m, owner);
                case "cluster":
                    if (style == null && tone == "stone") return LookField.Add(Pick(Hoodoos, h), Rock(at), m, owner);
                    return Grown(Clusters, h, style ?? Vein(at, tone), m, owner);
                case "rock":
                    if (style == "snow" || (style == null && tone == "snow")) return true;
                    return LookField.Add(((Vector3)m.GetColumn(0)).magnitude > 9f ? Pick(Big, h) : Pick(Rocks, h), style ?? Rock(at), m, owner);
                case "outcrop": return LookField.Add(Pick(Big, h), style ?? Rock(at), m, owner);
                case "cliff": return LookField.Add(Pick(Cliffs, h), style ?? Rock(at), m, owner);
                case "hoodoo": return LookField.Add(Pick(Hoodoos, h), style ?? Rock(at), m, owner);
                case "butte": return LookField.Add(Pick(Buttes, h), style ?? Rock(at), m, owner);
                case "rockarch": return LookField.Add(Pick(Arches, h), style ?? Rock(at), m, owner);
                case "solo":
                    if (style == null && tone == "stone") return LookField.Add("hoodoo_3", Rock(at), m * Local(Vector3.zero, new Vector3(0.9f, 1.19f, 0.9f)), owner);
                    return Grown(Solos, h, style ?? Vein(at, tone), m, owner);
                case "mineral_pier": return LookField.Add(Clusters[h % 3], "violet", m * Local(new Vector3(0.13f, -0.1f, -0.03f), new Vector3(2.3f, 4.95f, 1.9f)), owner);
                case "crystal_seam": return Grown(Clusters, h, "teal", m * Local(new Vector3(0f, -0.12f, 1.5f), new Vector3(2.3f, 1.95f, 3.5f)), owner);
                case "basalt_strata": return LookField.Add(Pick(Cliffs, h), "dark", m * Local(new Vector3(0f, -0.8f, 0f), new Vector3(2.6f, 4.25f, 1.95f)), owner);
                case "fern_colony":
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 2.4f + (h % 7), r = i == 0 ? 0f : 0.55f + 0.11f * i;
                        if (!LookField.Add(Pick(Ferns, h + i), "", m * LookStandIn.Frame(new Vector3(Mathf.Cos(a) * r, 0.1f, Mathf.Sin(a) * r), i * 77f, Vector3.one * (1.15f + (i * 5 % 4) * 0.16f)), owner)) return false;
                    }
                    return true;
                case "tree":
                    if (!LookKit.HasLeaves) return false;
                    if (style != "wild") return Grow(Pick(Trees, h), "", m, owner);
                    if (CityLayout.IsSnowGround(at.x, at.z)) return Grow(Pick(Pines, h), "", m, owner);
                    return Grow(h % 5 == 0 ? "jacaranda" : h % 5 == 1 ? "island" : Pick(Trees, h / 5), "", m, owner);
                case "pine": return LookKit.HasLeaves && Grow(Pick(Pines, h), "", m, owner);
                case "juniper": return LookKit.HasLeaves && Grow(h % 3 == 0 ? "tree_2" : "island", "", m, owner);
                case "bush": return LookKit.HasLeaves && Grow(Pick(Bushes, h), "", m, owner);
                case "dead": return Grow(Pick(Dead, h), "", m, owner);
                case "palm": return Grow(Pick(Palms, h), "", m, owner);
                case "tuft": return Grow(Pick(Tufts, h), "", m, owner);
                case "reeds": return Grow("reeds_1", "", m, owner);
                case "cavern_shell": case "root_causeway": case "castellan_mantle": case "record_lens": return false;
                default: return LookField.Add(part, style ?? Stone(at), m, owner);
            }
        }

        // ------------------------------------------------------------------ Ascension modules

        private static bool Is(Vector3 a, float x, float y, float z) { return Mathf.Abs(a.x - x) < 0.012f && Mathf.Abs(a.y - y) < 0.012f && Mathf.Abs(a.z - z) < 0.012f; }

        /// <summary>
        /// Notes one Ascension module. Open arches that carry a roof become gatehouses: masonry fills the corners between the
        /// arch and the slates, the roof rests on it instead of on hanging posts, and ivy hangs from some of the arches.
        /// </summary>
        public static void Module(MeshBuilder target, int from, string name, Vector3 at, float yaw, Vector3 scale)
        {
            Quaternion q = QMath.AY(yaw);
            string part = name;
            Vector3 p = at, s = scale;
            if (name == "slate_roof")
            {
                if (Is(scale, 0.75f, 0.55f, 0.8f)) { part = "gate_roof"; p.x -= Mathf.Sign(at.x) * 2.8f; p.y -= 0.45f; }
                else if (Is(scale, 0.74f, 0.55f, 1.05f)) { part = "open_roof"; p.y -= 0.9f; }
                else if (Is(scale, 0.68f, 0.38f, 0.82f)) { part = "open_roof"; p += q * new Vector3(0f, 0f, -Mathf.Sign(at.x) * 0.7f); s.z *= 0.756f; }
                else if (Is(scale, 0.59f, 0.42f, 1.18f)) { part = "open_roof"; p.y -= 0.8f; }
                else if (Is(scale, 0.59f, 0.52f, 1.18f)) { part = "open_roof"; p.y -= 1.2f; }
                else if (Is(scale, 0.61f, 0.8f, 0.94f)) { part = "gate_roof"; p.y -= 1.9f; }
            }
            target.StandIn(from, part, null, LookStandIn.Frame(p, yaw, s));
            if (name != "portal_bay") return;
            if (Is(scale, 0.64f, 0.8f, 1.5f) || Is(scale, 0.7f, 0.72f, 1f) || Is(scale, 0.6f, 0.68f, 0.78f) || Is(scale, 0.54f, 0.54f, 1.3f) || Is(scale, 0.54f, 0.83f, 0.8f))
                target.StandIn(-1, "gate_wall", null, LookStandIn.Frame(at, yaw, scale));
            int h = Hash(at);
            for (int k = 0; k < 4; k++)
            {
                if ((h >> (k * 3)) % 5 > 1) continue;
                float x = ((h >> (k * 2 + 1)) % 9 - 4) * 0.95f, reach = Mathf.Abs(x) + 1.12f, y = 6.87f + Mathf.Sqrt(Mathf.Max(0f, 43f - reach * reach)) - 0.25f;
                float side = (k & 1) == 0 ? -1f : 1f;
                target.StandIn(-1, "ivyhang", null, LookStandIn.Frame(at + q * Vector3.Scale(new Vector3(x, y, side * 0.74f), scale), yaw + (side > 0f ? 180f : 0f), Vector3.one * (0.95f + (h >> k) % 5 * 0.14f)));
            }
            for (int side = -1; side <= 1; side += 2)
                if ((h >> (side + 5)) % 3 == 0)
                    target.StandIn(-1, "ivywall", null, LookStandIn.Frame(at + q * Vector3.Scale(new Vector3(side * 5.05f, 0.35f, -0.66f), scale), yaw, Vector3.one * (0.8f + h % 4 * 0.12f)));
        }

        // ------------------------------------------------------------------ street plants

        /// <summary>A real tree in the place of a street tree (its trunk collision stays where it was).</summary>
        public static bool StreetTree(Vector3 p, int seed, float s)
        {
            if (!LookKit.On || !LookKit.HasLeaves) return false;
            int h = Hash(p);
            string part = CityLayout.IsSnowGround(p.x, p.z) ? Pick(Pines, h) : Pick(Trees, h);
            float size = part[0] == 'p' ? 0.6f * s : s * (0.92f + (h % 9) * 0.02f);
            return LookField.Add(part, "", LookStandIn.Frame(p - Vector3.up * 0.04f, seed * 53 % 360, Vector3.one * size));
        }

        public static bool Palm(Vector3 p, int seed, float height)
        {
            if (!LookKit.On || !LookKit.Has("palm_1")) return false;
            return Grow(height > 10f ? "palm_2" : "palm_1", "", LookStandIn.Frame(p - Vector3.up * 0.05f, seed * 53 % 360, Vector3.one * height * 1.08f), null);
        }

        /// <summary>A fern and a small bush in a street planter.</summary>
        public static bool Planter(Vector3 p)
        {
            if (!LookKit.On || !LookKit.HasLeaves) return false;
            int h = Hash(p);
            bool ok = LookField.Add(Pick(Ferns, h), "", LookStandIn.Frame(p + new Vector3(0.12f, 0.76f, -0.1f), h % 360, Vector3.one * 1.15f));
            return LookField.Add(h % 3 == 0 ? "shrub_2" : "bush_2", "", LookStandIn.Frame(p + new Vector3(-0.1f, 0.74f, 0.08f), h % 251, Vector3.one * 0.95f)) && ok;
        }

        // ------------------------------------------------------------------ kerbs

        /// <summary>Kerb stones along one straight edge, left out where another walk or yard carries on.</summary>
        public static void Kerb(CityLayout layout, Vector3 a, Vector3 b, float top)
        {
            if (!LookKit.On) return;
            Vector3 d = b - a;
            d.y = 0f;
            float length = d.magnitude;
            if (length < 0.6f) return;
            d /= length;
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
            float k = length / n;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = a + d * ((i + 0.5f) * k);
                if (Paved(layout, c)) continue;
                c.y = top;
                LookField.Add("kerb", Stone(c), LookStandIn.Axes(c, d * (k * 0.5f), Vector3.up, new Vector3(-d.z, 0f, d.x)));
            }
        }

        /// <summary>True when a point of an edge lies well inside another paved strip, yard, road or pavement.</summary>
        private static bool Paved(CityLayout layout, Vector3 p)
        {
            foreach (RealmRoute04OB route in layout.RealmRoutes04OB)
            {
                if (route.Id.StartsWith("04oe/", System.StringComparison.Ordinal) || route.Id.StartsWith("04oh/h3/", System.StringComparison.Ordinal)) continue;
                for (int i = 1; i < route.Points.Count; i++)
                    if (CityLayout.SegmentDistance04OC(p, route.Points[i - 1], route.Points[i]) < route.Width * 0.5f - 0.2f) return true;
            }
            Block block = layout.BlockAt(p);
            if (block != null)
                foreach (Lot lot in block.Lots)
                    foreach (Building building in lot.Buildings)
                        if (building.Footprint.Inset(-0.3f).Contains(p)) return true;
            return layout.IsOnRoadOrIntersection(p) || SkyGround.Classify(layout, p.x, p.z) == GroundKind.Water;
        }
    }
}
