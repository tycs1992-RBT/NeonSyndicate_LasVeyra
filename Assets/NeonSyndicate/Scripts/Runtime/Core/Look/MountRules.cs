using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Which carved mountain stands on which spot of the ridge round the map, where the far ranges behind it lie and how far
    /// the eye reaches. Pure data and maths, so a test can check it.
    /// </summary>
    public static class MountRules
    {
        /// <summary>Mountains of ridges and valleys.</summary>
        public static readonly string[] Alps = { "mount_alp_1", "mount_alp_2", "mount_alp_3", "mount_alp_4" };
        /// <summary>Tables of hard beds with walls, benches and bays.</summary>
        public static readonly string[] Tables = { "mount_mesa_1", "mount_mesa_2", "mount_mesa_3" };
        /// <summary>The names of the mountain skins start with this.</summary>
        public const string Style = "mount_";
        /// <summary>How many mountains the far ranges have.</summary>
        public const int FarCount = 40;
        /// <summary>The horizon lies this many times as far away as the end of the ordinary picture, and never nearer than Nearest.</summary>
        public const float Reach = 2.3f, Nearest = 3000f;
        /// <summary>A mountain stands this much higher than the half height its place was given.</summary>
        public const float Rise = 1.25f;

        /// <summary>Where the picture ends for mountains, when ordinary things end at the given distance.</summary>
        public static float Horizon(float view) { return Mathf.Max(view * Reach, Nearest); }

        /// <summary>The red badlands and the pale dunes end in tables, every other land in ridges.</summary>
        public static bool IsTable(string rock) { return rock == "red" || rock == "pale"; }

        /// <summary>The part for the next mountain of the ridge: neighbours in the same land never share one.</summary>
        public static string Part(string rock, int index)
        {
            string[] a = IsTable(rock) ? Tables : Alps;
            return a[(index % a.Length + a.Length) % a.Length];
        }

        /// <summary>The skin of a mountain: the rock of its land, with snow on its head in the north and the west.</summary>
        public static string Skin(string rock, float snow)
        {
            if (rock == "frost" || snow <= 0.05f) return Style + rock;
            return IsTable(rock) ? Style + "redsnow" : Style + "snow";
        }

        /// <summary>Above this height in metres a skin carries snow (0: only where the land has snow).</summary>
        public static float SnowLine(string skin)
        {
            switch (skin)
            {
                case Style + "snow": return 62f;
                case Style + "redsnow": return 118f;
                case Style + "far": return 120f;
                default: return 0f;
            }
        }

        /// <summary>
        /// The far ranges: a closed chain of high mountains behind the ridge, out of everyone's reach. Their long sides follow
        /// the border of the map, so the chain has no gaps.
        /// </summary>
        public static void FarRanges(List<MountainSpec> to, float half)
        {
            GRand r = new GRand(4271);
            for (int i = 0; i < FarCount; i++)
            {
                float a = (i + r.Range(-0.2f, 0.2f)) / FarCount * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float m = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z));
                // A square with round corners, as the map is a square.
                p *= (half + r.Range(660f, 900f)) * Mathf.Lerp(1f / m, 1.2f, 0.35f);
                float along = Mathf.Abs(p.x) > Mathf.Abs(p.z) ? 90f : 0f;
                to.Add(new MountainSpec { Position = p, Radii = new Vector3(r.Range(400f, 580f), r.Range(210f, 350f), r.Range(240f, 320f)), Yaw = along + r.Range(-14f, 14f), Snow = 1f });
            }
        }
    }
}
