using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What each drawn Blender part feels like to a body: a few boxes in the part's own space, its coarsest mesh, or nothing.
    /// Pure data, so a test can check it.
    /// </summary>
    public static class LookSolidRules
    {
        /// <summary>Natural copies lower than this (metres) stay soft, so nobody trips over pebbles.</summary>
        public const float LowestRock = 0.7f;

        private static readonly Dictionary<string, Bounds[]> Table = Make();

        private static Bounds B(float x, float y, float z, float wide, float high, float deep) { return new Bounds(new Vector3(x, y, z), new Vector3(wide, high, deep)); }

        private static Dictionary<string, Bounds[]> Make()
        {
            Dictionary<string, Bounds[]> t = new Dictionary<string, Bounds[]>(System.StringComparer.Ordinal);
            // Four legs with their feet, the slim middle posts and the closed top of the storey. The street storey is open below,
            // the storeys above it have a railing between the legs.
            List<Bounds> street = new List<Bounds>(), upper = new List<Bounds>();
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    // The leg itself, its two foot slabs, the shafts at its corners and in the middle of its faces. Some towers
                    // are 170 metres deep, so even a hand's breadth here is a step the player would feel.
                    float cx = x * 0.345f, cz = z * 0.345f;
                    street.Add(B(cx, 0.5f, cz, 0.178f, 1f, 0.178f));
                    street.Add(B(cx, 0.017f, cz, 0.244f, 0.034f, 0.244f));
                    street.Add(B(cx, 0.046f, cz, 0.208f, 0.024f, 0.208f));
                    for (int e = -1; e <= 1; e += 2)
                    {
                        for (int f = -1; f <= 1; f += 2) street.Add(B(cx + e * 0.088f, 0.45f, cz + f * 0.088f, 0.034f, 0.9f, 0.034f));
                        street.Add(B(cx + e * 0.092f, 0.27f, cz, 0.022f, 0.46f, 0.022f));
                        street.Add(B(cx, 0.27f, cz + e * 0.092f, 0.022f, 0.46f, 0.022f));
                    }
                }
            for (int s = -1; s <= 1; s += 2)
            {
                street.Add(B(0f, 0.22f, s * 0.345f, 0.036f, 0.44f, 0.036f));
                street.Add(B(s * 0.345f, 0.22f, 0f, 0.036f, 0.44f, 0.036f));
                upper.Add(B(0f, 0.109f, s * 0.345f, 0.5f, 0.102f, 0.036f));
                upper.Add(B(s * 0.345f, 0.109f, 0f, 0.036f, 0.102f, 0.5f));
            }
            street.Add(B(0f, 0.95f, 0f, 0.95f, 0.10f, 0.95f));
            upper.AddRange(street);
            t["spire_base"] = street.ToArray();
            t["spire_bay"] = upper.ToArray();
            // The landing on top of a tower; its crown uses the mesh.
            t["spire_top"] = new[] { B(0f, -0.02f, 0f, 1f, 0.04f, 1f) };
            // The other tops of a tower have the same landing; the stone on it uses the mesh.
            for (int i = 1; i < TowerLookRules.TopParts.Length; i++) t[TowerLookRules.TopParts[i]] = t["spire_top"];
            t["hall_window"] = new[] { B(0f, 2.05f, 0.45f, 2f, 4.1f, 0.35f) };
            t["arch_leg"] = new[] { B(0f, 0.5f, 0f, 0.98f, 1f, 0.98f) };
            t["hall_pier"] = new[] { B(0f, 0.5f, 0f, 1.2f, 1f, 1.5f) };
            // Trunks only: nobody bumps into leaves.
            t["tree_1"] = new[] { B(0f, 1.1f, 0f, 0.36f, 2.4f, 0.36f) };
            t["tree_2"] = new[] { B(0f, 1f, 0f, 0.36f, 2.2f, 0.36f) };
            t["tree_3"] = new[] { B(0.06f, 1.1f, 0f, 0.42f, 2.4f, 0.42f) };
            t["island"] = new[] { B(0.1f, 0.9f, -0.08f, 0.9f, 1.8f, 0.95f) };
            t["jacaranda"] = new[] { B(0.2f, 1f, -0.1f, 0.8f, 2.1f, 0.9f) };
            t["pine_1"] = new[] { B(0f, 1.6f, 0f, 0.5f, 3.4f, 0.5f) };
            t["pine_2"] = new[] { B(0f, 1.8f, 0f, 0.6f, 3.8f, 0.6f) };
            t["pine_3"] = new[] { B(0f, 1.2f, 0f, 0.36f, 2.6f, 0.36f) };
            t["pine_4"] = new[] { B(0f, 1.7f, 0f, 0.55f, 3.6f, 0.55f) };
            t["palm_1"] = new[] { B(0f, 2f, 0f, 0.42f, 4.2f, 0.42f) };
            t["palm_2"] = new[] { B(0f, 2f, 0f, 0.44f, 4.2f, 0.44f) };
            // The snow land kit (LookSnow2). The wave has its foot only, so one walks under its lip; the ribs of the sledge and the
            // gate of the pool stay open. Drifts are soft.
            t["snow2_wave"] = new[] { B(0f, 1.5f, 2.2f, 9.5f, 3f, 1.4f) };
            t["snow2_hand"] = new[] { B(0f, 2.2f, 0.6f, 3.2f, 4.4f, 1.8f) };
            t["snow2_fins"] = new[] { B(-1.2f, 1.6f, 0f, 5f, 3.2f, 2.2f) };
            t["snow2_tree"] = new[] { B(-1.3f, 1.5f, 0.1f, 0.9f, 3f, 0.8f) };
            t["snow2_belfry"] = new[] { B(-1.45f, 1.4f, -1.15f, 0.95f, 3.6f, 0.95f), B(1.45f, 1.4f, -1.15f, 0.95f, 3.6f, 0.95f), B(-1.45f, 1.4f, 1.75f, 0.95f, 3.6f, 0.95f), B(1.45f, 1.4f, 1.75f, 0.95f, 3.6f, 0.95f) };
            t["snow2_lanterns"] = new[] { B(-5.2f, 1.1f, 0.68f, 0.85f, 2.4f, 0.85f), B(-2.6f, 1.1f, 0.17f, 0.85f, 2.4f, 0.85f), B(0f, 0.9f, 0f, 0.85f, 2f, 0.85f), B(2.6f, 1.1f, 0.17f, 0.85f, 2.4f, 0.85f), B(5.3f, 0.4f, -0.9f, 0.9f, 0.8f, 2.6f) };
            t["snow2_cairn"] = new[] { B(0f, 1.3f, 0f, 2.4f, 2.8f, 2.2f), B(1.2f, 2.5f, 0.6f, 0.3f, 5f, 0.3f) };
            t["snow2_sledge"] = new[] { B(-0.4f, 0.5f, 0f, 10.4f, 1.1f, 0.5f), B(5.5f, 2.6f, 0f, 1f, 4.4f, 0.5f) };
            Bounds[] ring = new Bounds[15];
            for (int i = 1; i <= 15; i++)
            {
                float a = -Mathf.PI * 0.5f + (i + 0.5f) * 2f * Mathf.PI / 17f;
                ring[i - 1] = B(3.75f * Mathf.Cos(a), 1.5f, 3.75f * Mathf.Sin(a), 0.7f, 3f, 0.7f);
            }
            t["snow2_pool"] = ring;
            // Street life (maker streets2): what a walker cannot pass through.
            t["street_trough"] = new[] { B(0f, 0.31f, 0f, 2f, 0.62f, 0.66f) };
            t["street_stall"] = new[] { B(0f, 0.44f, -0.3f, 2.4f, 0.88f, 0.7f), B(0f, 1.2f, 0.58f, 2.4f, 2.4f, 0.12f) };
            t["street_banner"] = new[] { B(0f, 1.75f, 0f, 0.5f, 3.5f, 0.5f) };
            t["street_bench"] = new[] { B(0f, 0.24f, 0f, 1.9f, 0.48f, 1.9f), B(0f, 1.1f, 0f, 0.6f, 2.2f, 0.6f) };
            t["street_cart"] = new[] { B(0.1f, 0.46f, 0f, 1.9f, 0.92f, 1f) };
            t["street_fountain"] = new[] { B(0f, 1f, 0.33f, 1.5f, 2f, 0.3f), B(0f, 0.4f, -0.12f, 1.1f, 0.8f, 1.1f) };
            t["street_shrine"] = new[] { B(0f, 0.9f, 0.2f, 1.1f, 1.8f, 0.6f) };
            t["street_crates"] = new[] { B(-0.05f, 0.4f, 0f, 1.6f, 0.8f, 0.9f) };
            return t;
        }

        /// <summary>The boxes of a part, or null.</summary>
        public static Bounds[] Boxes(string part)
        {
            Bounds[] b;
            return Table.TryGetValue(part, out b) ? b : null;
        }

        /// <summary>True for parts whose coarsest mesh is the solid: rock, crystal and open stonework one can walk through.</summary>
        public static bool UsesMesh(string part)
        {
            if (part.StartsWith("spire_top", System.StringComparison.Ordinal) || part.StartsWith("spire_mid_", System.StringComparison.Ordinal)) return true;
            if (Natural(part) || part.StartsWith(ViaductRules.Style, System.StringComparison.Ordinal) || part.StartsWith(ManorRules.Style, System.StringComparison.Ordinal) || part == CourtRules.Font || part == CourtRules.Ring) return true;
            switch (part)
            {
                case "portal_bay": case "broken_apse": case "reliquary_door": case "tracery_wall": case "gate_wall": case "gate_roof":
                case "flying_buttress": case "cluster_column": case "bridge_face": case "arch_mid": case "arch_thick": case "arch_thin":
                    return true;
                default: return false;
            }
        }

        /// <summary>Rock and crystal of every kind.</summary>
        public static bool Natural(string part)
        {
            int cut = part.IndexOf('_');
            if (cut <= 0) return false;
            switch (part.Substring(0, cut))
            {
                case "rock": case "outcrop": case "cliff": case "hoodoo": case "butte": case "rockarch": case "cluster": case "solo": case "mount":
                    return part != "cluster_column";
                default: return false;
            }
        }

        /// <summary>Placed art pieces that stop a body like the stone they show.</summary>
        public static bool Stands(string piece)
        {
            return piece == "SanctuaryPortal" || piece == "RootSpringArch" || piece == "ProcessionalVault" || piece == "RootMineralBank" || piece == "SanctuaryStair";
        }

        /// <summary>
        /// Noted shapes whose old plain solid is left out because the drawn part brings its own. Everything else keeps the old
        /// solid and only gains what is drawn beyond it.
        /// </summary>
        public static bool Carries(string note)
        {
            switch (note)
            {
                case "spire_bay": case "spire_base": case "cluster": case "solo": case "rock": case "outcrop": case "cliff": case "hoodoo": case "tree": return true;
                default: return false;
            }
        }
    }
}
