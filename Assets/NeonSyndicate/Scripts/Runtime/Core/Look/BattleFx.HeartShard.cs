using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The heart shards of the story: a clear violet crystal pointed at both ends, with white light at its heart.</summary>
    public static partial class BattleFx
    {
        private static Material _heartStone;

        /// <summary>
        /// One heart shard, one unit tall with its zero at the lower point: a stone with six sides and two small ones grown to
        /// it. Four of them, so no two beside each other are alike.
        /// </summary>
        internal static Mesh HeartShard(int seed)
        {
            int k = Mathf.Abs(seed) % 4;
            return Kept("heart shard " + k, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<Color> c = new List<Color>();
                List<int> t = new List<int>();
                float side = (k & 1) == 0 ? 1f : -1f;
                Spire(p, n, c, t, Vector3.zero, new Vector3(0.02f * (k - 1.5f), 1f, 0f), 1f, 0.150f, 0.125f, 6, 101 + 31 * k);
                Spire(p, n, c, t, new Vector3(0.08f * side, 0.16f, 0.02f), new Vector3(0.30f * side, 1f, 0.08f), 0.50f, 0.075f, 0.062f, 5, 137 + 31 * k);
                Spire(p, n, c, t, new Vector3(-0.07f * side, 0.26f + 0.03f * k, -0.02f), new Vector3(-0.36f * side, 1f, -0.06f), 0.36f, 0.058f, 0.048f, 5, 163 + 31 * k);
                Mesh mesh = Bake(p, n, t);
                mesh.SetColors(c);
                return mesh;
            });
        }

        /// <summary>The stone of a heart shard: clear violet by day, lit from inside, and never the dark rock the world's crystals become at night.</summary>
        internal static Material HeartStone()
        {
            if (_heartStone != null) return _heartStone;
            Material m = LookMats.On ? LookMats.Crystal("Heart shard", new Color(0.40f, 0.13f, 0.86f), new Color(0.09f, 0.02f, 0.26f), new Color(0.52f, 0.18f, 1.20f), 0.04f) : null;
            if (m == null) return Mats.Emissive(new Color(0.62f, 0.25f, 1f), 1.8f);
            if (m.HasProperty("_Hue")) m.SetFloat("_Hue", 0.8f);
            if (m.HasProperty("_HeartColor")) m.SetColor("_HeartColor", new Color(1.05f, 0.40f, 2.1f, 1f));
            if (m.HasProperty("_HotColor")) m.SetColor("_HotColor", new Color(2.8f, 2.1f, 3.2f, 1f));
            if (m.HasProperty("_Heart")) m.SetVector("_Heart", new Vector4(0.42f, 0.30f, 0.30f, 0.7f));
            if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            if (m.HasProperty("_NightLook")) m.SetVector("_NightLook", new Vector4(0f, 0f, 1f, -1f));
            _heartStone = m;
            return m;
        }

        private static void ResetHeartShard() { _heartStone = null; }
    }
}
