using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A row of cross gables on one house, varied as if several builders had worked on it: three gable shapes, ridges a fifth
    /// lower or higher, one in four with a crystal for a chimney, one in five half fallen. Plain numbers only.
    /// </summary>
    public static class LookRowRules
    {
        public static readonly string[] Shapes = { "out_roof", "out_roof_step", "out_roof_tall" };
        public static readonly float[] Ridge = { 0.8f, 0.9f, 1f, 1.1f, 1.2f };

        /// <summary>How high a roof part rises over a span of ten.</summary>
        public static float Rise(string part) { return part == "out_roof_tall" ? 6.2f : part == "out_roof_low" ? LookOutlandRules.Low * 10f : LookOutlandRules.Steep * 10f; }

        /// <summary>True when something (a chimney, a bell, a lantern) stands on this roof: such a roof keeps its shape.</summary>
        public static bool Ridden(IList<OutPiece> p, int roof)
        {
            OutPiece r = p[roof];
            float reach = Mathf.Max(r.Sx, r.Sz) * 5f;
            for (int j = 0; j < p.Count; j++)
            {
                if (j == roof || p[j].Y < r.Y + 0.5f) continue;
                if (Mathf.Abs(p[j].X - r.X) < reach && Mathf.Abs(p[j].Z - r.Z) < reach) return true;
            }
            return false;
        }

        /// <summary>
        /// Varies every row of two or more plain steep roofs among the pieces from index from on (call it once per house). step and tall say whether those two parts exist;
        /// without them the plain gable stays. Gives back how many roofs changed.
        /// </summary>
        public static int Vary(List<OutPiece> p, int from, bool step, bool tall)
        {
            List<int> roofs = new List<int>();
            for (int i = Mathf.Max(0, from); i < p.Count; i++) if (p[i].Part == "out_roof") roofs.Add(i);
            if (roofs.Count < 2) return 0;
            bool[] ridden = new bool[roofs.Count];
            for (int i = 0; i < roofs.Count; i++) ridden[i] = Ridden(p, roofs[i]);
            int lastShape = -1, lastRidge = -1, changed = 0;
            for (int i = 0; i < roofs.Count; i++)
            {
                OutPiece r = p[roofs[i]];
                if (ridden[i]) { lastShape = 0; lastRidge = 2; continue; }
                int h = TowerLookRules.Hash(Mathf.RoundToInt(r.X * 2f), Mathf.RoundToInt(r.Z * 2f));
                int shape = h % 3, ridge = (h >> 4) % 5;
                if (shape == lastShape) shape = (shape + 1) % 3;
                if (ridge == lastRidge) ridge = (ridge + 1) % 5;
                bool fallen = (h >> 8) % 5 == 0, quartz = !fallen && (h >> 12) % 4 == 0;
                r.Part = fallen ? "out_roof_broken" : shape == 1 && step ? "out_roof_step" : shape == 2 && tall ? "out_roof_tall" : "out_roof";
                r.Sy *= Ridge[ridge];
                p[roofs[i]] = r;
                lastShape = shape; lastRidge = ridge; changed++;
                if (!quartz) continue;
                // A crystal grown through the ridge where a chimney would stand: its foot sits well inside the roof.
                float rad = r.Yaw * Mathf.Deg2Rad, along = r.Sx * 2.2f * ((h >> 14 & 1) == 0 ? 1f : -1f);
                float s = 0.33f * r.Sz;
                p.Add(LookOutlandRules.Piece("out_quartz", r.X + Mathf.Cos(rad) * along, r.Y + Rise(r.Part) * r.Sy * 0.6f, r.Z - Mathf.Sin(rad) * along, h % 360, s));
            }
            return changed;
        }
    }
}
