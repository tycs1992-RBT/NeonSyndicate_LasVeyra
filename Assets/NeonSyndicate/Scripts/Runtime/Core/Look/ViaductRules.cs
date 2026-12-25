using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The pieces of the old viaduct: a whole pier with half an arch to each side, a worn one, the last pier before a
    /// gap, a stump in the gap, and pieces of the deck that hang in the air there.</summary>
    public enum ViaductKind { Pier, Worn, End, Stump, Drift }

    /// <summary>One placed piece.</summary>
    public struct ViaductPiece
    {
        public ViaductKind Kind;
        /// <summary>Where its middle stands along the line (world z).</summary>
        public float Z;
        /// <summary>False: the part's own right side looks north. An End keeps its whole arch on that side.</summary>
        public bool Turned;
    }

    /// <summary>
    /// Where the piers of the old crystal viaduct stand along the Strip and where it is broken. Pure maths: the same city always
    /// gives the same ruin. The sizes are those of tools/look/blender/kit_viaduct.py; change both together.
    /// </summary>
    public static class ViaductRules
    {
        /// <summary>From pier to pier, the highest point under an arch, the floor on top and half the width of a foot.</summary>
        public const float Bay = 12f, Crown = 10.5f, Deck = 12f, Foot = 1.7f, Eye = 8.95f;
        /// <summary>The first and the last pier: both road ends stay clear. Palms of the old median stand in the middle of a bay.</summary>
        public const float South = -450f, North = 666f;
        /// <summary>Style names begin with this ("via_storm"): the stone of the Strip with crystal of that family.</summary>
        public const string Style = "via_";
        /// <summary>At least this many whole piers stand between two breaks that nothing forced.</summary>
        public const int Whole = 6;

        private static readonly string[] Parts = { "via_pier", "via_worn", "via_end", "via_stump", "via_drift" };

        public static string Part(ViaductKind kind) { return Parts[(int)kind]; }

        public static int Count { get { return Mathf.RoundToInt((North - South) / Bay) + 1; } }

        public static float At(int pier) { return South + pier * Bay; }

        /// <summary>True under or beside the arches (x across the line, z along it).</summary>
        public static bool Under(float across, float z) { return Mathf.Abs(across) < Foot + 1f && z > South - Bay && z < North + Bay; }

        /// <summary>
        /// Which piers are gone: those whose place is taken, and now and then one or two more. A pier that lost both neighbours
        /// falls as well, so every arch that still stands has two feet.
        /// </summary>
        public static bool[] Gone(int seed, Func<float, bool> taken)
        {
            int n = Count;
            bool[] gone = new bool[n];
            for (int i = 0; i < n; i++) gone[i] = taken != null && taken(At(i));
            GRand r = new GRand(seed ^ 0x51A7);
            int since = 0, want = r.Range(Whole + 1, Whole + 7);
            for (int i = 1; i < n - 1; i++)
            {
                if (gone[i]) { since = 0; want = r.Range(Whole + 1, Whole + 7); continue; }
                since++;
                if (since < want || n - i <= Whole || Near(gone, i, Whole)) continue;
                gone[i] = true;
                if (r.Chance(0.4f)) gone[++i] = true;
                since = 0;
                want = r.Range(Whole + 1, Whole + 7);
            }
            for (int i = 0; i < n; i++)
                if (!gone[i] && (i == 0 || gone[i - 1]) && (i == n - 1 || gone[i + 1])) gone[i] = true;
            return gone;
        }

        private static bool Near(bool[] gone, int i, int reach)
        {
            for (int k = i + 1; k <= i + reach && k < gone.Length; k++) if (gone[k]) return true;
            return false;
        }

        /// <summary>The whole viaduct, from south to north.</summary>
        public static List<ViaductPiece> Plan(int seed, Func<float, bool> taken)
        {
            List<ViaductPiece> plan = new List<ViaductPiece>();
            bool[] gone = Gone(seed, taken);
            GRand r = new GRand(seed ^ 0x2C61);
            for (int i = 0; i < gone.Length; i++)
            {
                float z = At(i);
                bool south = i > 0 && !gone[i - 1], north = i < gone.Length - 1 && !gone[i + 1], turned = r.Chance(0.5f), worn = r.Chance(0.32f);
                if (gone[i])
                {
                    plan.Add(new ViaductPiece { Kind = ViaductKind.Drift, Z = z, Turned = turned });
                    if (taken == null || !taken(z)) plan.Add(new ViaductPiece { Kind = ViaductKind.Stump, Z = z, Turned = worn });
                }
                else if (south && north) plan.Add(new ViaductPiece { Kind = worn ? ViaductKind.Worn : ViaductKind.Pier, Z = z, Turned = turned });
                else plan.Add(new ViaductPiece { Kind = ViaductKind.End, Z = z, Turned = south });
            }
            return plan;
        }
    }
}
