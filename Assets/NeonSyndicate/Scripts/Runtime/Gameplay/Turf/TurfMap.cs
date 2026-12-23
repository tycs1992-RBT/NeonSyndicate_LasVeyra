using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One neighbourhood that a syndicate or Malik can hold. The id is stable: saves remember it.</summary>
    public sealed class TurfLand
    {
        /// <summary>Its place in TurfMap.All.</summary>
        public int Index;
        /// <summary>The stable id saves use.</summary>
        public readonly string Id;
        /// <summary>The name the player reads.</summary>
        public readonly string Name;
        /// <summary>The syndicate (Gangs id) that starts here, or TurfRules.Nobody.</summary>
        public readonly int Home;
        /// <summary>What it pays its owner on a full game day, at full strength.</summary>
        public readonly int Income;
        /// <summary>Its edges in the world.</summary>
        public readonly float X0, Z0, X1, Z1;
        /// <summary>The lands that share a border with it.</summary>
        public readonly List<int> Neighbours = new List<int>();

        /// <summary>A land from its corner to its opposite corner.</summary>
        public TurfLand(string id, string name, int home, int income, float x0, float z0, float x1, float z1)
        {
            Id = id;
            Name = name;
            Home = home;
            Income = income;
            X0 = x0;
            Z0 = z0;
            X1 = x1;
            Z1 = z1;
        }

        /// <summary>The middle, at street height.</summary>
        public Vector3 Middle { get { return new Vector3((X0 + X1) * 0.5f, 0f, (Z0 + Z1) * 0.5f); } }

        /// <summary>True for a point inside its edges.</summary>
        public bool Contains(float x, float z)
        {
            return x >= X0 && x < X1 && z >= Z0 && z < Z1;
        }

        /// <summary>True when two lands share a border of more than a street's width.</summary>
        public bool Touches(TurfLand o)
        {
            float x = Mathf.Min(X1, o.X1) - Mathf.Max(X0, o.X0);
            float z = Mathf.Min(Z1, o.Z1) - Mathf.Max(Z0, o.Z0);
            return (Mathf.Abs(x) < 1f && z > 25f) || (Mathf.Abs(z) < 1f && x > 25f);
        }
    }

    /// <summary>
    /// The neighbourhoods that can change hands: every city district cut into two or three pieces, and the badlands around
    /// them. Las Veyra Core with the home court is neutral ground and never fought over; the Frostline belongs to nobody.
    /// Engine-free, tested offline.
    /// </summary>
    public static class TurfMap
    {
        private const int Ember = 0, Kings = 1, Lotus = 2, Brass = 3, Saints = 4, Choir = 5, Jury = 6, Oni = 7;

        /// <summary>The first land outside the city: from here on there are roads but no sidewalks.</summary>
        public const int FirstBadlands = 19;

        /// <summary>Every land. Only append: saves match them by id.</summary>
        public static readonly TurfLand[] All = Build();

        private static TurfLand[] Build()
        {
            TurfLand[] all =
            {
                new TurfLand("ash_west", "West Ash", Ember, 450, -825f, -825f, -540f, -300f),
                new TurfLand("ash_east", "Battery Yard", Ember, 500, -540f, -825f, -250f, -300f),
                new TurfLand("silver_west", "Rook's Corner", TurfRules.Nobody, 550, -825f, -300f, -540f, 350f),
                new TurfLand("silver_south", "Old Mile", TurfRules.Nobody, 600, -540f, -300f, -250f, 25f),
                new TurfLand("silver_north", "Silver Steps", TurfRules.Nobody, 600, -540f, 25f, -250f, 350f),
                new TurfLand("grave_west", "Dead Air", Saints, 400, -825f, 350f, -540f, 825f),
                new TurfLand("grave_east", "Signal Hill", Saints, 500, -540f, 350f, -250f, 825f),
                new TurfLand("sunken_west", "Rust Canal", Choir, 500, -250f, -825f, 0f, -300f),
                new TurfLand("sunken_east", "Lower Row", Choir, 550, 0f, -825f, 250f, -300f),
                new TurfLand("glass_west", "Glass Pier", Jury, 700, -250f, 150f, 0f, 480f),
                new TurfLand("glass_east", "Theory Street", Jury, 700, 0f, 150f, 250f, 480f),
                new TurfLand("glass_north", "Verdict Heights", Jury, 750, -250f, 480f, 250f, 825f),
                new TurfLand("strip_south", "South Strip", Lotus, 800, 250f, -825f, 520f, -300f),
                new TurfLand("strip_middle", "Lotus Mile", Lotus, 900, 250f, -300f, 520f, 250f),
                new TurfLand("strip_north", "North Strip", Lotus, 800, 250f, 250f, 520f, 825f),
                new TurfLand("brass_south", "Brass Towers", Brass, 450, 520f, -825f, 825f, -360f),
                new TurfLand("brass_north", "Union Yard", Brass, 500, 520f, -360f, 825f, 100f),
                new TurfLand("sky_south", "Skyrail Gate", Oni, 600, 520f, 100f, 825f, 460f),
                new TurfLand("sky_north", "Orbit Roofs", Oni, 550, 520f, 460f, 825f, 825f),
                new TurfLand("desert_east", "East Beltway", Kings, 300, 825f, -825f, 2600f, 825f),
                new TurfLand("desert_west", "West Beltway", Kings, 300, -2600f, -825f, -825f, 825f),
                new TurfLand("desert_south", "South Flats", Kings, 300, -2600f, -2600f, 2600f, -825f),
                new TurfLand("desert_north", "North Road", TurfRules.Nobody, 300, -2600f, 825f, 2600f, 2600f)
            };
            for (int i = 0; i < all.Length; i++)
            {
                all[i].Index = i;
                for (int k = 0; k < all.Length; k++) if (k != i && all[i].Touches(all[k])) all[i].Neighbours.Add(k);
            }
            return all;
        }

        /// <summary>The land at a point, or -1 on neutral ground (the Core, the Frostline, outside the world).</summary>
        public static int LandAt(float x, float z)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Contains(x, z)) return CityLayout.DistrictAt(x, z) == District.Frostline ? -1 : i;
            return -1;
        }

        /// <summary>The land at a point, or -1 on neutral ground.</summary>
        public static int LandAt(Vector3 p)
        {
            return LandAt(p.x, p.z);
        }

        private static readonly RectF[][] Cut = new RectF[All.Length][];

        /// <summary>
        /// The rectangles that show a land on a map: one for a city land; the badlands are cut into columns that stop where
        /// the Frostline begins.
        /// </summary>
        public static RectF[] Pieces(int land)
        {
            if (Cut[land] != null) return Cut[land];
            TurfLand l = All[land];
            float x1 = Mathf.Min(l.X1, CityLayout.MapHalf), z1 = Mathf.Min(l.Z1, CityLayout.MapHalf);
            float x0 = Mathf.Max(l.X0, -CityLayout.MapHalf), z0 = Mathf.Max(l.Z0, -CityLayout.MapHalf);
            if (x1 - x0 < 600f && z1 - z0 < 600f) return Cut[land] = new[] { new RectF(x0, z0, x1, z1) };
            List<RectF> all = new List<RectF>();
            for (float x = x0; x < x1 - 1f; x += 80f)
            {
                float right = Mathf.Min(x1, x + 80f), top = z0;
                while (top < z1 && CityLayout.DistrictAt((x + right) * 0.5f, top + 10f) != District.Frostline) top += 20f;
                if (top > z0 + 1f) all.Add(new RectF(x, z0, right, Mathf.Min(top, z1)));
            }
            return Cut[land] = all.ToArray();
        }

        /// <summary>The land with this id, or -1.</summary>
        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
            return -1;
        }

        /// <summary>The land, or null for -1.</summary>
        public static TurfLand Get(int index)
        {
            return index >= 0 && index < All.Length ? All[index] : null;
        }
    }
}
