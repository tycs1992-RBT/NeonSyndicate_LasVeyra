using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal of a clash: a row of real, six sided splinters that grows out of a fist. It runs along +z from the fist
    /// (the origin): a crown of short splinters around the fist that splays outwards (the part one sees from behind him),
    /// then one splinter every 0.07 m (eight to a fist's half of the way), each leaning forward and a third of a turn on from the last so they overlap like
    /// scales and the row is round, 0.25 to 0.35 m thick, and at its head a small star of splinters that splays against
    /// the other row. One mesh for each number of splinters, made once and kept, so a row gets longer or is eaten splinter
    /// by splinter without anything being built while the clash runs. Drawn with the crystal of the family.
    /// </summary>
    public static partial class BattleFx
    {
        /// <summary>The most splinters a row has, and the metres from one to the next.</summary>
        internal const int ClashRowMax = 24;
        internal const float ClashRowStep = 0.07f;

        private static readonly Mesh[] _clashRows = new Mesh[4 * (ClashRowMax + 1)];

        private static void ResetClashRows()
        {
            for (int i = 0; i < _clashRows.Length; i++) _clashRows[i] = null;
            ResetClashLight();
        }

        internal static Mesh ClashRowMesh(WarFamily f, int count)
        {
            count = Mathf.Clamp(count, 1, ClashRowMax);
            // Asked for every frame of a clash: the kept mesh is found without making anything.
            int slot = ((int)f & 3) * (ClashRowMax + 1) + count;
            if (_clashRows[slot] == null) _clashRows[slot] = BuildClashRow(f, count);
            return _clashRows[slot];
        }

        private static Mesh BuildClashRow(WarFamily f, int count)
        {
            return Kept("clash row " + (int)f + " " + count, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                // Thin needles for Storm, wedges for Ember, heavy blocks for Void, clean blades for Glass.
                float thick = f == WarFamily.Ember ? 0.05f : f == WarFamily.Storm ? 0.034f : f == WarFamily.Void ? 0.075f : 0.044f;
                float longer = f == WarFamily.Void ? 0.8f : f == WarFamily.Storm ? 1.1f : 1f;
                int salt = 31 + (int)f * 7;
                // The crown around the fist.
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 1.0472f + 0.3f;
                    Vector3 out1 = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    Vector3 d = (out1 + Vector3.forward * (0.25f + 0.3f * Hash(k, salt))).normalized;
                    LookGear.Shard(p, n, t, out1 * 0.05f + Vector3.forward * 0.02f, d, thick * 0.9f, (0.15f + 0.1f * Hash(k, salt + 1)) * longer, a);
                }
                // The scales.
                for (int k = 0; k < count; k++)
                {
                    float a = k * 2.39996f;
                    Vector3 out1 = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    Vector3 d = (Vector3.forward + out1 * (0.38f + 0.2f * Hash(k, salt + 2))).normalized;
                    float h = Mathf.Min((0.15f + 0.3f * Hash(k, salt + 3)) * longer, 0.45f);
                    LookGear.Shard(p, n, t, out1 * 0.04f + Vector3.forward * (k * ClashRowStep), d, thick, h, a);
                }
                // The small star at its head.
                float head = count * ClashRowStep;
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.2566f + 0.9f;
                    Vector3 out1 = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    Vector3 d = (out1 + Vector3.forward * 0.3f).normalized;
                    LookGear.Shard(p, n, t, out1 * 0.03f + Vector3.forward * (head - 0.06f), d, thick * 0.8f, (0.16f + 0.12f * Hash(k, salt + 4)) * longer, a);
                }
                Mesh mesh = Bake(p, n, t);
                mesh.name = "Clash row " + f + " " + count;
                return mesh;
            });
        }
    }
}
