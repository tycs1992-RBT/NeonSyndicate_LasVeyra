using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The twelve named pairs of gauntlets: every one has its row, its three parts and colours of its own.</summary>
    public class LookGloveNamedTests
    {
        [Test]
        public void EveryNamedPairHasItsRow()
        {
            Assert.AreEqual(LootGauntletRules.Named.Length, LookGloveNamedRules.Count);
            Assert.AreEqual(GauntletRules.Forms, LookGloveNamedRules.Count);
            for (int i = 0; i < LookGloveNamedRules.Count; i++)
            {
                NamedGloveRow r = LookGloveNamedRules.Of(i);
                Assert.IsNotNull(r, "row " + i);
                Assert.IsFalse(string.IsNullOrEmpty(r.Crest), "crest " + i);
                Assert.IsFalse(string.IsNullOrEmpty(r.MetalKind), "metal " + i);
                Assert.AreEqual((int)GauntletRules.Family((ArmKind)i), LookGloveNamedRules.Family(i), "family of " + i);
                Assert.Greater(r.Period, 0f, "period " + i);
                Assert.LessOrEqual(r.Triangles, LookGloveNamedRules.MaxTriangles, "triangles " + i);
                Assert.LessOrEqual(LookGloveNamedRules.Out(i), LookGloveNamedRules.MaxOut, "reach " + i);
            }
            Assert.IsNull(LookGloveNamedRules.Of(-1));
            Assert.IsNull(LookGloveNamedRules.Of(12));
        }

        [Test]
        public void EveryNamedPairHasColoursOfItsOwn()
        {
            for (int i = 0; i < LookGloveNamedRules.Count; i++)
            {
                NamedGloveRow a = LookGloveNamedRules.Of(i);
                Assert.Greater(LookGloveNamedRules.Distance(a.Body, a.Light), 0.15f, "the two crystals of " + i + " are one colour");
                Assert.Less(Mathf.Min(a.Dark.r + a.Dark.g + a.Dark.b, a.Metal.r + a.Metal.g + a.Metal.b), 1.2f, "no dark body beside the light of " + i);
                Assert.IsFalse(a.Light.r > 0.9f && a.Light.g > 0.9f && a.Light.b > 0.9f, "the light of " + i + " is plain white");
                for (int j = i + 1; j < LookGloveNamedRules.Count; j++)
                {
                    NamedGloveRow b = LookGloveNamedRules.Of(j);
                    float metal = LookGloveNamedRules.Distance(a.Metal, b.Metal), stone = LookGloveNamedRules.Distance(a.Body, b.Body);
                    Assert.Greater(Mathf.Max(metal, stone), LookGloveNamedRules.Apart, i + " and " + j + " look alike");
                    if (LookGloveNamedRules.Family(i) == LookGloveNamedRules.Family(j)) Assert.Greater(metal, LookGloveNamedRules.Apart, "the metals of " + i + " and " + j);
                }
            }
        }

        [Test]
        public void TheCrystalsStayInsideTheFamily()
        {
            // Ember red to yellow, Storm green to cyan, Void blue violet to magenta, Glass cyan to blue (hue in turns).
            float[] from = { 0.97f, 0.36f, 0.66f, 0.48f }, to = { 0.16f, 0.56f, 0.90f, 0.68f };
            for (int i = 0; i < LookGloveNamedRules.Count; i++)
            {
                NamedGloveRow r = LookGloveNamedRules.Of(i);
                int f = LookGloveNamedRules.Family(i);
                foreach (Color c in new[] { r.Body, r.Light })
                {
                    float h, s, v;
                    Color.RGBToHSV(c, out h, out s, out v);
                    bool inside = from[f] <= to[f] ? h >= from[f] && h <= to[f] : h >= from[f] || h <= to[f];
                    Assert.IsTrue(inside, "named " + i + " hue " + h + " leaves its family");
                }
            }
        }

        [Test]
        public void TheLivingThingStaysSmallAndCalmHalvesIt()
        {
            for (int i = 0; i < LookGloveNamedRules.Count; i++)
            {
                NamedGloveRow r = LookGloveNamedRules.Of(i);
                float most = 0f, mostCalm = 0f;
                int shown = 0, shownCalm = 0;
                for (int k = 0; k < 2000; k++)
                {
                    Vector3 step;
                    float turn, size;
                    bool on;
                    LookGloveNamedRules.LivePose(i, k * 0.037f, false, out step, out turn, out size, out on);
                    Assert.LessOrEqual(step.magnitude, 0.16f, "journey of " + i);
                    Assert.IsTrue(size >= 0f && size <= 1.5f, "size of " + i);
                    if (on) shown++;
                    most = Mathf.Max(most, r.Life == NamedGloveLife.Pulse ? Mathf.Abs(size - 1f) : Mathf.Abs(turn));
                    LookGloveNamedRules.LivePose(i, k * 0.037f, true, out step, out turn, out size, out on);
                    if (on) shownCalm++;
                    mostCalm = Mathf.Max(mostCalm, r.Life == NamedGloveLife.Pulse ? Mathf.Abs(size - 1f) : Mathf.Abs(turn));
                }
                if (r.Life == NamedGloveLife.Sway || r.Life == NamedGloveLife.Pulse) Assert.AreEqual(most * 0.5f, mostCalm, most * 0.05f, "calm of " + i);
                if (r.Life == NamedGloveLife.Blink) { Assert.Greater(shown, 0, "never shows " + i); Assert.Less(shownCalm, shown, "calm of " + i); }
            }
            Vector3 s0; float t0, z0; bool on0;
            LookGloveNamedRules.LivePose(99, 1f, false, out s0, out t0, out z0, out on0);
            Assert.IsFalse(on0);
        }

        [Test]
        public void EveryPartFileIsThereWithItsSlots()
        {
            string kit = Kit();
            if (kit == null) Assert.Ignore("the kit folder is not on this machine");
            for (int i = 0; i < LookGloveNamedRules.Count; i++)
            {
                foreach (string part in new[] { LookGloveNamedRules.Cuff(i), LookGloveNamedRules.Hand(i), LookGloveNamedRules.Live(i) })
                {
                    string path = Path.Combine(kit, part + ".bytes");
                    Assert.IsTrue(File.Exists(path), path);
                    byte[] b = File.ReadAllBytes(path);
                    Assert.Less(b.Length, 1024 * 1024, part);
                    Assert.AreEqual("LKM1", Encoding.ASCII.GetString(b, 0, 4), part);
                    Assert.AreEqual(3, System.BitConverter.ToInt32(b, 4), part + " levels");
                    int slots = System.BitConverter.ToInt32(b, 12), o = 16;
                    Assert.IsTrue(slots >= 1 && slots <= 4, part + " slots");
                    for (int s = 0; s < slots; s++)
                    {
                        int n = System.BitConverter.ToInt32(b, o);
                        string name = Encoding.ASCII.GetString(b, o + 4, n);
                        o += 4 + n + 8;
                        Assert.IsTrue(name == LookGloveNamedRules.SlotMetal || name == LookGloveNamedRules.SlotCrystal || name == LookGloveNamedRules.SlotLight || name == LookGloveNamedRules.SlotDark, part + " slot " + name);
                    }
                }
            }
        }

        private static string Kit()
        {
            string[] roots = { System.Environment.GetEnvironmentVariable("NS_STAGE"), Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory };
            foreach (string root in roots)
            {
                for (DirectoryInfo d = string.IsNullOrEmpty(root) ? null : new DirectoryInfo(root); d != null; d = d.Parent)
                {
                    string kit = Path.Combine(d.FullName, "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
                    if (File.Exists(Path.Combine(kit, "glove_named_0_cuff.bytes"))) return kit;
                }
            }
            return null;
        }
    }
}
