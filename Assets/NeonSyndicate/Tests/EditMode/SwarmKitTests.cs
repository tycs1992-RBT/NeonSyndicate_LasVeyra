using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The four baked swarm bodies keep the page both makers work from (SwarmMesh): the limits, the heights, a shard
    /// number on every corner, joints and weights of the limbs, and no broken numbers.
    /// </summary>
    public class SwarmKitTests
    {
        private static SwarmBodyData[] Baked(int kind, out int shards)
        {
            string path = Path.Combine(Application.dataPath, "NeonSyndicate/Resources/Look/Kit/" + SwarmKit.FileName(kind) + ".bytes");
            Assert.IsTrue(File.Exists(path), path + " is missing");
            byte[] raw = File.ReadAllBytes(path);
            Assert.Less(raw.Length, 200 * 1024, SwarmKit.FileName(kind) + " is larger than 200 KB");
            int fileKind;
            SwarmBodyData[] levels = SwarmKit.Read(raw, out fileKind, out shards);
            Assert.IsNotNull(levels, SwarmKit.FileName(kind) + " does not read");
            Assert.AreEqual(kind, fileKind);
            Assert.AreEqual(SwarmMesh.Levels, levels.Length);
            return levels;
        }

        private static bool Whole(Vector4 v)
        {
            return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsNaN(v.w) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z) || float.IsInfinity(v.w));
        }

        private static void CheckLevel(SwarmBodyData d, int kind, int level, int shards, string name)
        {
            int n = d.Points.Length;
            Assert.AreEqual(0, n % 3, name);
            Assert.AreEqual(n, d.Colours.Length, name);
            Assert.AreEqual(n, d.Uv0.Length, name);
            Assert.AreEqual(n, d.Uv1.Length, name);
            Assert.AreEqual(n, d.Uv2.Length, name);
            Assert.LessOrEqual(d.Triangles, level == 0 ? SwarmMesh.NearTriangles : SwarmMesh.FarTriangles, name + " has too many triangles");
            Assert.Greater(d.Triangles, 20, name);
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity, bodyLo = Vector3.positiveInfinity, bodyHi = Vector3.negativeInfinity;
            for (int i = 0; i < n; i++)
            {
                Assert.IsTrue(Whole(d.Points[i]) && Whole(d.Uv0[i]) && Whole(d.Uv1[i]) && Whole(d.Uv2[i]), name + " has a broken number at corner " + i);
                lo = Vector3.Min(lo, d.Points[i]);
                hi = Vector3.Max(hi, d.Points[i]);
                if (Mathf.RoundToInt(d.Uv2[i].y) == SwarmMesh.PartBody)
                {
                    bodyLo = Vector3.Min(bodyLo, d.Points[i]);
                    bodyHi = Vector3.Max(bodyHi, d.Points[i]);
                }
            }
            Assert.AreEqual(0f, lo.y, 0.005f, name + " does not stand on y = 0");
            Assert.AreEqual(SwarmMesh.Tall[kind], hi.y - lo.y, SwarmMesh.Tall[kind] * 0.1f, name + " has the wrong height");
            Assert.Less(Mathf.Max(hi.x, -lo.x), SwarmMesh.Radius[kind] * 1.5f, name + " is much wider than its radius");
            bodyLo -= Vector3.one * 0.02f;
            bodyHi += Vector3.one * 0.02f;
            bool[] used = new bool[shards];
            int outwards = 0;
            for (int i = 0; i < n; i++)
            {
                Color32 c = d.Colours[i];
                Assert.Less((int)c.a, shards, name + " corner " + i + " has a shard number that does not exist");
                Assert.AreEqual(d.Colours[i - i % 3].a, c.a, name + ": the corners of one face must share a shard");
                used[c.a] = true;
                Vector4 middle = d.Uv0[i], joint = d.Uv1[i], limb = d.Uv2[i];
                Assert.IsTrue(middle.x >= lo.x && middle.x <= hi.x && middle.y >= lo.y && middle.y <= hi.y && middle.z >= lo.z && middle.z <= hi.z, name + ": the middle of a shard lies outside the body");
                Assert.IsTrue(middle.w >= 0f && middle.w <= 1f && joint.w >= 0f && joint.w <= 1f, name + ": random number or moment outside 0 to 1");
                int part = Mathf.RoundToInt(limb.y);
                Assert.IsTrue(part >= SwarmMesh.PartBody && part <= (kind == (int)SwarmKind.GlassEye ? SwarmMesh.PartShade : SwarmMesh.PartLoose) && Mathf.Abs(limb.y - part) < 0.001f, name + ": unknown part");
                Assert.IsTrue(limb.z == Mathf.Round(limb.z) && Mathf.Abs(limb.z) <= 2f, name + ": side must be a whole number from -2 to 2 (2 turns about x: lids and the raised finger)");
                Assert.IsTrue(limb.x >= 0f && limb.x <= 1f && limb.w >= 0f && limb.w <= 1f, name + ": weight or share along the limb outside 0 to 1");
                if (part == SwarmMesh.PartBody) Assert.AreEqual(0f, limb.x, name + ": the body carries no limb weight");
                else
                    Assert.IsTrue(joint.x >= bodyLo.x && joint.x <= bodyHi.x && joint.y >= bodyLo.y && joint.y <= bodyHi.y && joint.z >= bodyLo.z && joint.z <= bodyHi.z,
                        name + " corner " + i + ": the joint of a limb lies outside the body");
                if (i % 3 == 0)
                {
                    Vector3 face = Vector3.Cross(d.Points[i + 1] - d.Points[i], d.Points[i + 2] - d.Points[i]);
                    Assert.Greater(face.magnitude, 1e-9f, name + " has a face without area at corner " + i);
                    Vector3 centre = (d.Points[i] + d.Points[i + 1] + d.Points[i + 2]) / 3f;
                    if (Vector3.Dot(face, centre - new Vector3(middle.x, middle.y, middle.z)) > 0f) outwards++;
                }
            }
            for (int s = 0; s < shards; s++) Assert.IsTrue(used[s] || (level > 0 && kind == (int)SwarmKind.GlassEye), name + ": shard " + s + " has no face");
            Assert.Greater(outwards, d.Triangles * 0.6f, name + ": too many faces look at the middle of their shard, the body is inside out");
        }

        [Test]
        public void EveryBakedBodyKeepsTheLimitsAndTheChannels()
        {
            for (int k = 0; k < SwarmMesh.Kinds; k++)
            {
                int shards;
                SwarmBodyData[] levels = Baked(k, out shards);
                Assert.IsTrue(shards >= 8 && shards <= 14, SwarmKit.FileName(k) + " must break into 8 to 14 shards, it has " + shards);
                for (int l = 0; l < SwarmMesh.Levels; l++) CheckLevel(levels[l], k, l, shards, SwarmKit.FileName(k) + " level " + l);
            }
        }

        [Test]
        public void LimbsOfTheWalkersSwingAtDifferentMomentsAndEveryKindHasItsParts()
        {
            int[] needs = { SwarmMesh.PartJaw, SwarmMesh.PartJaw, SwarmMesh.PartJaw, SwarmMesh.PartJaw };
            for (int k = 0; k < SwarmMesh.Kinds; k++)
            {
                int shards;
                SwarmBodyData[] levels = Baked(k, out shards);
                for (int l = 0; l < SwarmMesh.Levels; l++)
                {
                    bool early = false, late = false, own = false, tip = false;
                    SwarmBodyData d = levels[l];
                    for (int i = 0; i < d.Points.Length; i++)
                    {
                        int part = Mathf.RoundToInt(d.Uv2[i].y);
                        if (part == needs[k]) own = true;
                        if (part != SwarmMesh.PartLimb) continue;
                        if (d.Uv1[i].w < 0.25f) early = true;
                        if (d.Uv1[i].w >= 0.5f) late = true;
                        if (d.Uv2[i].x > 0.99f && d.Uv2[i].w > 0.9f && d.Points[i].y < 0.02f) tip = true;
                    }
                    string name = SwarmKit.FileName(k) + " level " + l;
                    Assert.IsTrue(own, name + " lacks its jaw, thumb or lids");
                    if (k == (int)SwarmKind.GlassEye) continue;
                    Assert.IsTrue(early && late, name + ": all legs swing at the same moment");
                    Assert.IsTrue(tip, name + ": no foot with full weight stands on the ground");
                }
            }
        }

        [Test]
        public void TheSimpleLumpOfAMissingFileKeepsTheLimitsToo()
        {
            for (int k = 0; k < SwarmMesh.Kinds; k++)
                for (int l = 0; l < SwarmMesh.Levels; l++)
                {
                    SwarmBodyData d = SwarmKit.Fallback(k, l);
                    Assert.LessOrEqual(d.Triangles, l == 0 ? SwarmMesh.NearTriangles : SwarmMesh.FarTriangles);
                    float top = 0f;
                    for (int i = 0; i < d.Points.Length; i++)
                    {
                        Assert.Less((int)d.Colours[i].a, SwarmKit.FallbackShards);
                        Assert.IsTrue(Whole(d.Points[i]) && Whole(d.Uv0[i]) && Whole(d.Uv1[i]) && Whole(d.Uv2[i]));
                        top = Mathf.Max(top, d.Points[i].y);
                    }
                    Assert.AreEqual(SwarmMesh.Tall[k], top, SwarmMesh.Tall[k] * 0.1f);
                }
        }

        [Test]
        public void BytesThatAreNoBodyAreRefused()
        {
            int kind, shards;
            Assert.IsNull(SwarmKit.Read(null, out kind, out shards));
            Assert.IsNull(SwarmKit.Read(new byte[12], out kind, out shards));
            byte[] raw = File.ReadAllBytes(Path.Combine(Application.dataPath, "NeonSyndicate/Resources/Look/Kit/" + SwarmKit.FileName(0) + ".bytes"));
            byte[] cut = new byte[raw.Length / 2];
            System.Array.Copy(raw, cut, cut.Length);
            Assert.IsNull(SwarmKit.Read(cut, out kind, out shards), "a file cut in half must not read");
            raw[0] = (byte)'X';
            Assert.IsNull(SwarmKit.Read(raw, out kind, out shards), "a file with the wrong first letters must not read");
        }
    }
}
