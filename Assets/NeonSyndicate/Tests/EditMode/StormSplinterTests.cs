using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The splinters of the storm round a hidden place: closed, sharp, looking outwards, with colours the crystal shader can read.</summary>
    public sealed class StormSplinterTests
    {
        [Test]
        public void EverySplinterIsClosedAndLooksOutwards([Values(0, 1)] int shape)
        {
            List<Vector3> corners = new List<Vector3>(), normals = new List<Vector3>();
            List<Color32> colors = new List<Color32>();
            StormSplinterRules.Build(shape, corners, normals, colors);
            Assert.AreEqual(0, corners.Count % 3);
            Assert.AreEqual(corners.Count, normals.Count);
            Assert.AreEqual(corners.Count, colors.Count);
            Assert.LessOrEqual(corners.Count / 3, 40, "144 of them fly at once");
            Dictionary<string, int> edges = new Dictionary<string, int>();
            for (int i = 0; i < corners.Count; i += 3)
            {
                Vector3 a = corners[i], b = corners[i + 1], c = corners[i + 2], n = Vector3.Cross(b - a, c - a);
                Assert.Greater(n.magnitude, 1e-5f, "a face without a surface");
                Assert.Greater(Vector3.Dot(n.normalized, normals[i]), 0.99f);
                Vector3 middle = (a + b + c) / 3f;
                Assert.Greater(n.x * middle.x + n.z * middle.z, 0f, "a face that looks inwards");
                for (int k = 0; k < 3; k++)
                {
                    string way = Name(corners[i + k]) + ">" + Name(corners[i + (k + 1) % 3]);
                    int used;
                    edges.TryGetValue(way, out used);
                    edges[way] = used + 1;
                }
            }
            foreach (KeyValuePair<string, int> edge in edges)
            {
                string[] ends = edge.Key.Split('>');
                Assert.AreEqual(1, edge.Value, "an edge used twice in the same way");
                Assert.IsTrue(edges.ContainsKey(ends[1] + ">" + ends[0]), "an open edge: a hole");
            }
        }

        [Test]
        public void ASplinterIsOneLongAndSlim([Values(0, 1)] int shape)
        {
            List<Vector3> corners = new List<Vector3>(), normals = new List<Vector3>();
            List<Color32> colors = new List<Color32>();
            StormSplinterRules.Build(shape, corners, normals, colors);
            float low = 1f, high = 0f, wide = 0f;
            for (int i = 0; i < corners.Count; i++)
            {
                low = Mathf.Min(low, corners[i].y);
                high = Mathf.Max(high, corners[i].y);
                wide = Mathf.Max(wide, new Vector2(corners[i].x, corners[i].z).magnitude);
                Assert.GreaterOrEqual(colors[i].a, 190, "under 0.7 the crystal shader draws plain lightning");
            }
            Assert.AreEqual(0f, low, 1e-4f);
            Assert.AreEqual(1f, high, 1e-4f);
            Assert.LessOrEqual(wide, StormSplinterRules.Reach(shape) + 1e-4f);
            Assert.Less(wide, 0.2f, "a splinter, not a lump");
        }

        private static string Name(Vector3 p) { return Mathf.RoundToInt(p.x * 1e4f) + "," + Mathf.RoundToInt(p.y * 1e4f) + "," + Mathf.RoundToInt(p.z * 1e4f); }
    }
}
