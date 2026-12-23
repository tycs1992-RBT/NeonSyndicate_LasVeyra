using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The made looks of pickups, quest objects, chests and stations: every kind has one, every part loads, and nothing grew or shrank.</summary>
    public class LookPropsTests
    {
        private const string Kit = "Assets/NeonSyndicate/Resources/Look/Kit/";
        private static readonly Dictionary<string, Part> Read = new Dictionary<string, Part>();

        /// <summary>One read level of a part file.</summary>
        private sealed class Part
        {
            public int Levels, Bytes, Triangles, Thin;
            public Vector3[] Points;
            public readonly List<string> Slots = new List<string>();
        }

        private static string Where(string name)
        {
            foreach (string root in new[] { "", "Builds/LookTools/stage/props/" })
                if (File.Exists(root + Kit + name + ".bytes")) return root + Kit + name + ".bytes";
            return null;
        }

        private static Part Load(string name)
        {
            Part p;
            if (Read.TryGetValue(name, out p)) return p;
            string file = Where(name);
            Assert.IsNotNull(file, "part file missing: " + name);
            byte[] d = File.ReadAllBytes(file);
            Assert.AreEqual("LKM1", Encoding.ASCII.GetString(d, 0, 4), name);
            p = new Part { Levels = BitConverter.ToInt32(d, 4), Bytes = d.Length };
            int at = 8;
            for (int level = 0; level < p.Levels; level++)
            {
                int points = BitConverter.ToInt32(d, at), slots = BitConverter.ToInt32(d, at + 4), indices = 0;
                at += 8;
                Assert.LessOrEqual(points, 65535, name + " has too many points");
                for (int s = 0; s < slots; s++)
                {
                    int len = BitConverter.ToInt32(d, at);
                    string slot = Encoding.ASCII.GetString(d, at + 4, len);
                    if (level == 0) p.Slots.Add(slot);
                    at += 4 + len;
                    indices = Math.Max(indices, BitConverter.ToInt32(d, at) + BitConverter.ToInt32(d, at + 4));
                    at += 8;
                }
                Vector3[] v = new Vector3[points];
                for (int i = 0; i < points; i++, at += 24)
                {
                    v[i] = new Vector3(BitConverter.ToSingle(d, at), BitConverter.ToSingle(d, at + 4), BitConverter.ToSingle(d, at + 8));
                    bool fine = Mathf.Abs(v[i].x) < 50f && Mathf.Abs(v[i].y) < 50f && Mathf.Abs(v[i].z) < 50f;
                    Assert.IsTrue(fine, name + " has a broken point " + i);
                }
                for (int i = 0; i < indices; i++, at += 4) Assert.Less(BitConverter.ToUInt32(d, at), (uint)points, name + " points past its end");
                if (level == 0) { p.Points = v; p.Triangles = indices / 3; }
                else p.Thin = indices / 3;
            }
            Assert.AreEqual(d.Length, at, name + " has a wrong length");
            Read[name] = p;
            return p;
        }

        private static List<string> KindsInTheFiles()
        {
            HashSet<string> kinds = new HashSet<string>();
            foreach (string folder in new[] { "Assets/NeonSyndicate/Resources/Quests", "Assets/NeonSyndicate/Resources/Events" })
                foreach (string file in Directory.GetFiles(folder, "*.json"))
                    foreach (Match m in Regex.Matches(File.ReadAllText(file), "\"Prop\"\\s*:\\s*\"([A-Za-z]+)\"")) kinds.Add(m.Groups[1].Value);
            return new List<string>(kinds);
        }

        [Test]
        public void EveryPropInTheQuestAndEventFilesHasALook()
        {
            List<string> kinds = KindsInTheFiles();
            Assert.GreaterOrEqual(kinds.Count, 20, "the files name fewer props than expected");
            foreach (string kind in kinds)
            {
                Assert.Contains(kind, QuestCatalog.Props, "unknown prop " + kind);
                Assert.IsNotEmpty(LookPropsRules.Of(kind), kind);
                if (kind != "Crate") Assert.AreNotEqual("prop_crate", LookPropsRules.Of(kind)[0].Part, kind + " fell back to the crate");
            }
            foreach (string kind in QuestCatalog.Props)
                foreach (LookPiece p in LookPropsRules.Of(kind)) Assert.IsNotNull(Where(p.Part), kind + " needs " + p.Part);
            Assert.AreEqual("prop_crate", LookPropsRules.Of("no such thing")[0].Part);
        }

        [Test]
        public void EveryPartLoadsAndHasASurfaceForEverySlot()
        {
            int bytes = 0;
            foreach (string name in LookPropsRules.AllParts())
            {
                Part p = Load(name);
                foreach (string slot in p.Slots) Assert.Contains(slot, LookPropsRules.Slots, name);
                if (!name.StartsWith("prop_")) continue;
                bytes += p.Bytes;
                Assert.AreEqual(2, p.Levels, name);
                Assert.That(p.Triangles, Is.InRange(150, 4500), name + " triangles");
                Assert.Less(p.Thin, p.Triangles, name + " gains nothing far away");
            }
            Assert.Less(bytes, 12 * 1024 * 1024, "all parts together");
        }

        [Test]
        public void TheNewThingsAreAsLargeAsTheOldOnes()
        {
            StringBuilder wrong = new StringBuilder();
            foreach (string kind in QuestCatalog.Props)
            {
                Vector3 oldLow, oldHigh, low = Vector3.one * 999f, high = Vector3.one * -999f;
                Assert.IsTrue(LookPropsRules.OldSize(kind, out oldLow, out oldHigh), "no old size for " + kind);
                foreach (LookPiece p in LookPropsRules.Of(kind))
                    foreach (Vector3 v in Load(p.Part).Points)
                    {
                        Vector3 q = LookPropsRules.Placed(p, v) + (p.Node == "Bob" ? Vector3.up * LookPropsRules.BobOf(kind) : Vector3.zero);
                        low = Vector3.Min(low, q);
                        high = Vector3.Max(high, q);
                    }
                Vector3 old = oldHigh - oldLow;
                float room = 0.15f * Mathf.Max(old.x, Mathf.Max(old.y, old.z));
                for (int axis = 0; axis < 3; axis++)
                    if (Mathf.Abs(low[axis] - oldLow[axis]) > room || Mathf.Abs(high[axis] - oldHigh[axis]) > room)
                        wrong.Append(kind + " axis " + axis + ": " + low[axis].ToString("0.00") + " to " + high[axis].ToString("0.00") + ", was " + oldLow[axis].ToString("0.00") + " to " + oldHigh[axis].ToString("0.00") + "\n");
            }
            Assert.IsEmpty(wrong.ToString());
        }

        [Test]
        public void ChestLidsTurnRoundTheirBackEdgeAndCloseOnTheirBody()
        {
            string[] body = { "prop_chest_1", "prop_chest_2", "prop_chest_3" };
            float[] deep = { 0.66f, 0.75f, 0.95f }, wide = { 1.05f, 1.2f, 1.5f };
            for (int i = 0; i < 3; i++)
            {
                Vector3 low = Vector3.one * 9f, high = Vector3.one * -9f;
                foreach (Vector3 v in Load(body[i] + "_lid").Points) { low = Vector3.Min(low, v); high = Vector3.Max(high, v); }
                Assert.AreEqual(0f, low.z, 0.05f, body[i] + ": the hinge is not at the back edge");
                Assert.AreEqual(deep[i], high.z, 0.06f, body[i] + ": the lid does not reach the front");
                Assert.AreEqual(wide[i], high.x - low.x, 0.06f, body[i] + ": lid width");
                Assert.Greater(low.y, -0.09f, body[i] + ": the lid hangs into the chest");
                Assert.That(high.y, Is.InRange(0.12f, 0.42f), body[i] + ": lid height");
            }
        }

        [Test]
        public void PickupsFloatLowTurnSlowlyAndGlintGently()
        {
            for (float t = 0f; t < 12f; t += 0.05f)
            {
                Assert.That(LookPropsRules.PickupHeight(t), Is.InRange(0.36f, 0.5f));
                Assert.That(LookPropsRules.Twinkle(t, false), Is.InRange(0f, 1f));
                Assert.AreEqual(LookPropsRules.Twinkle(0f, true), LookPropsRules.Twinkle(t, true), "a calm glint does not flash");
            }
            Assert.LessOrEqual(LookPropsRules.Turning, 45f);
            foreach (PickupKind kind in new[] { PickupKind.Cash, PickupKind.Health, PickupKind.Armor })
            {
                Vector3 low = Vector3.one * 9f, high = Vector3.one * -9f;
                foreach (Vector3 v in Load(LookPropsRules.PickupPart(kind)).Points) { low = Vector3.Min(low, v); high = Vector3.Max(high, v); }
                float foot = LookPropsRules.PickupHeight(0f) - LookPropsRules.PickupDrop(kind) + low.y;
                Assert.That(foot, Is.InRange(0.08f, 0.32f), kind + " floats just over the ground");
                Assert.AreEqual(LookPropsRules.PickupDrop(kind), (low.y + high.y) * 0.5f, 0.03f, kind + " turns round its middle");
                Assert.That(high.y - low.y, Is.InRange(0.28f, 0.56f), kind + " size");
            }
            Assert.IsNull(LookPropsRules.PickupPart(PickupKind.Weapon), "guns keep their own model");
        }

        [Test]
        public void TheSameRowCallWalksThroughAllPagesAndThenClearsTheRow()
        {
            int asked = -1, shown = -1;
            for (int call = 0; call < 7; call++)
            {
                shown = LookPropsRules.RowPage(0, asked, shown, 7);
                asked = 0;
                Assert.AreEqual(call, shown, "call " + call);
            }
            Assert.AreEqual(-1, LookPropsRules.RowPage(0, asked, shown, 7), "after the last page the row goes away");
            Assert.AreEqual(0, LookPropsRules.RowPage(0, -1, -1, 7), "and the next call starts again");
            Assert.AreEqual(4, LookPropsRules.RowPage(4, 0, 2, 7), "another page can be asked for at any time");
            Assert.AreEqual(-1, LookPropsRules.RowPage(-1, 0, 2, 7));
            Assert.AreEqual(-1, LookPropsRules.RowPage(9, -1, -1, 7));
        }

        [Test]
        public void FlamesStandInTheirBowls()
        {
            foreach (string kind in new[] { "Brazier", "Campfire", "Shrine", "Forge" })
            {
                Vector4 f;
                Vector3 low, high;
                Assert.IsTrue(LookPropsRules.FlameOf(kind, out f), kind);
                Assert.IsTrue(LookPropsRules.OldSize(kind, out low, out high));
                Assert.That(f.x, Is.InRange(low.x, high.x), kind);
                Assert.That(f.z, Is.InRange(low.z, high.z), kind);
                Assert.That(f.y, Is.InRange(0.05f, high.y + 0.1f), kind);
            }
            Vector4 none;
            Assert.IsFalse(LookPropsRules.FlameOf("Crate", out none));
        }
    }
}
