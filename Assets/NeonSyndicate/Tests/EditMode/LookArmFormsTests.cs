using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The twelve forms of the gauntlets, the mastery clusters, the core and the Bond Form: every part file the tables name is there, has three levels and only slots that have a surface.</summary>
    public class LookArmFormsTests
    {
        private const string Kit = "Assets/NeonSyndicate/Resources/Look/Kit/";
        private static readonly string[] Known = { "steel", "ember", "hot", "storm", "void", "voidlit", "spark", "crack", "glass", "ice", "quartz", "core", "gold", "brass", "copper", "brick", "coal", "iron" };

        /// <summary>Levels of a part file, its slots and the triangles of each level.</summary>
        private static int Levels(string name, List<string> slots, List<int> triangles)
        {
            string file = Kit + name + ".bytes";
            Assert.IsTrue(File.Exists(file), "part file missing: " + name);
            byte[] d = File.ReadAllBytes(file);
            Assert.AreEqual("LKM1", Encoding.ASCII.GetString(d, 0, 4), name);
            int levels = BitConverter.ToInt32(d, 4), at = 8;
            for (int level = 0; level < levels; level++)
            {
                int points = BitConverter.ToInt32(d, at), count = BitConverter.ToInt32(d, at + 4), indices = 0;
                at += 8;
                Assert.LessOrEqual(points, 65535, name + " has too many points");
                for (int s = 0; s < count; s++)
                {
                    int len = BitConverter.ToInt32(d, at);
                    if (level == 0 && slots != null) slots.Add(Encoding.ASCII.GetString(d, at + 4, len));
                    at += 4 + len;
                    indices += BitConverter.ToInt32(d, at + 4);
                    at += 8;
                }
                if (triangles != null) triangles.Add(indices / 3);
                at += points * 24 + indices * 4;
            }
            Assert.AreEqual(d.Length, at, name + " ends where its levels end");
            return levels;
        }

        private static void Whole(string name)
        {
            List<string> slots = new List<string>();
            List<int> triangles = new List<int>();
            Assert.AreEqual(3, Levels(name, slots, triangles), name + " has three levels");
            Assert.Greater(triangles[2], 0, name + " far level is not empty");
            Assert.GreaterOrEqual(triangles[0], triangles[1], name);
            Assert.GreaterOrEqual(triangles[1], triangles[2], name);
            Assert.LessOrEqual(triangles[0], 5000, name + " near level");
            foreach (string slot in slots) Assert.Contains(slot, Known, name + " uses a slot without a surface");
        }

        [Test]
        public void EveryPartTheTablesNameIsThereWithThreeLevels()
        {
            string[] all = LookArmRules.AllParts();
            Assert.Greater(all.Length, 50);
            foreach (string part in all) Whole(part);
        }

        [Test]
        public void EveryFormHasPiecesThatGrowInOrderAndFinish()
        {
            for (int k = 0; k < GauntletRules.Forms; k++)
            {
                ArmPiece[] list = LookArmRules.Pieces((ArmKind)k);
                Assert.IsNotNull(list, GauntletRules.Names[k]);
                Assert.GreaterOrEqual(list.Length, 3, GauntletRules.Names[k]);
                bool roots = false, full = false;
                foreach (ArmPiece p in list)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(p.Part));
                    Assert.Less(p.From, p.To, p.Part);
                    Assert.GreaterOrEqual(p.From, 0f, p.Part);
                    Assert.LessOrEqual(p.To, 1f, p.Part);
                    // The head of the maul sits at the end of its haft, everything else on the arm itself.
                    Assert.Less(p.At.magnitude, p.Part.StartsWith("arm_maul") ? 0.75f : 0.6f, p.Part + " hangs near its bone");
                    if (p.From <= 0f) roots = true;
                    if (p.To >= 0.99f) full = true;
                    Assert.AreEqual(Vector3.zero, LookArmRules.Size(p, p.From), p.Part + " is gone before its start");
                    Assert.AreEqual(1f, LookArmRules.Size(p, 1f).y, 0.001f, p.Part + " is whole at the end");
                }
                Assert.IsTrue(roots, GauntletRules.Names[k] + " shows something from the start");
                Assert.IsTrue(full, GauntletRules.Names[k] + " grows until the end");
                Assert.Greater(LookArmRules.Tip((ArmKind)k), LookArmRules.ArmLength, GauntletRules.Names[k] + " reaches past the wrist");
            }
        }

        [Test]
        public void AFormWithoutPartsWearsTheFirstOfItsFamilyAndTheFirstFourAreUntouched()
        {
            for (int k = 0; k < GauntletRules.Forms; k++)
            {
                ArmKind kind = (ArmKind)k;
                if (k < 4) Assert.IsTrue(LookArmRules.Own(kind));
                if (!LookArmRules.Own(kind)) Assert.AreSame(LookArmRules.Pieces((ArmKind)(k % 4)), LookArmRules.Pieces(kind));
                else if (k >= 4) Assert.AreNotSame(LookArmRules.Pieces((ArmKind)(k % 4)), LookArmRules.Pieces(kind));
            }
            Assert.AreEqual("arm_ember_roots", LookArmRules.Pieces(ArmKind.Ember)[0].Part);
            Assert.AreEqual("arm_glass_cracks", LookArmRules.Pieces(ArmKind.Glass)[9].Part, "behind the kite pane on the forearm");
            Assert.AreEqual(LookArmRules.BladeTip, LookArmRules.Tip(ArmKind.Ember));
            Assert.AreEqual((int)ArmBone.Stand + 1, (int)ArmBone.UpperArm, "the upper arm was added at the end");
            for (int k = 4; k < GauntletRules.Forms; k++) Assert.IsTrue(LookArmRules.Own((ArmKind)k), GauntletRules.Names[k] + " has parts of its own");
        }

        [Test]
        public void RanksGrowWithTheLevelAndShowAtRest()
        {
            for (int f = 0; f < 4; f++)
            {
                WarFamily family = (WarFamily)f;
                Assert.AreEqual(0, LookArmRules.Ranks(family, 1).Length, "nothing at level 1");
                Assert.AreEqual(0, LookArmRules.Ranks(family, 0).Length);
                for (int level = 2; level <= GauntletRules.MasteryLevels; level++)
                {
                    ArmPiece[] list = LookArmRules.Ranks(family, level), below = LookArmRules.Ranks(family, level - 1);
                    Assert.AreEqual(level - 1, list.Length);
                    for (int i = 0; i < below.Length; i++) Assert.AreEqual(below[i].Part, list[i].Part, "a level keeps what the one below had");
                    ArmPiece top = list[list.Length - 1];
                    Assert.AreEqual("arm_" + LookArmRules.FamilyName(family) + "_rank_" + level, top.Part);
                    Assert.AreEqual(level >= 4 ? ArmBone.UpperArm : ArmBone.Forearm, top.Bone);
                    Assert.Greater(LookArmRules.Size(top, 0.30f).y, 0.6f, top.Part + " shows while a tool is in his hands");
                    Assert.AreEqual(1f, LookArmRules.Size(top, 0.55f).y, 0.001f, top.Part + " is whole at rest");
                }
                Assert.AreSame(LookArmRules.Ranks(family, 5), LookArmRules.Ranks(family, 9), "levels past the top are the top");
            }
        }

        [Test]
        public void ACoreIsAGemWithOneShardForEveryLevel()
        {
            Assert.AreEqual(0, LookArmRules.Core(0).Length);
            for (int level = 1; level <= LookArmRules.CoreLevels; level++)
            {
                ArmPiece[] list = LookArmRules.Core(level);
                Assert.AreEqual(level + 1, list.Length);
                Assert.AreEqual(LookArmRules.CoreGem, list[0].Part);
                for (int i = 1; i < list.Length; i++)
                {
                    Assert.AreEqual(LookArmRules.CoreShard, list[i].Part);
                    Assert.AreEqual(0.0262f, Vector3.Distance(list[i].At, LookArmRules.CoreAt + new Vector3(0.002f, 0f, 0f)), 0.0005f, "on the ring around the gem");
                    Assert.Greater(list[i].Aim.x, 0.3f, "a shard leans away from the arm");
                    Assert.Greater(Vector3.Dot(list[i].Aim, list[i].At - LookArmRules.CoreAt), 0f, "and away from the gem");
                    for (int j = 1; j < i; j++) Assert.Greater(Vector3.Distance(list[i].At, list[j].At), 0.01f, "no two shards in one place");
                    Assert.AreEqual(1f, LookArmRules.Size(list[i], 0.30f).y, 0.001f, "whole even at the roots");
                }
            }
        }

        [Test]
        public void TheBondFormOfEveryCompanionHasItsPartsAndStaysInItsBudget()
        {
            for (int pet = 0; pet < LookBondRules.Pets; pet++)
            {
                BondPiece[] list = LookBondRules.Pieces(pet);
                Assert.GreaterOrEqual(list.Length, 3);
                int near = 0;
                bool alive = false;
                foreach (BondPiece p in list)
                {
                    Assert.IsTrue(p.Part.StartsWith("bond_" + LookBondRules.Names[pet] + "_"), p.Part);
                    Whole(p.Part);
                    List<int> triangles = new List<int>();
                    Levels(p.Part, null, triangles);
                    near += triangles[0] * (p.Pair ? 2 : 1);
                    Assert.Less(p.From, p.To, p.Part);
                    if (p.Pair) Assert.Greater(p.At.x, 0f, p.Part + " is given for the right side");
                    if (p.Life != LookBondRules.Still) alive = true;
                }
                Assert.IsTrue(alive, LookBondRules.Names[pet] + " has a piece that lives");
                // Only Malik wears one, and only for 15 seconds. Hob's kiln has a back piece, because the camera sees his back.
                Assert.LessOrEqual(near, 11500, LookBondRules.Names[pet] + " triangles near");
            }
            Assert.AreEqual(0f, LookBondRules.Ease(0f));
            Assert.AreEqual(1f, LookBondRules.Ease(LookBondRules.GrowSeconds));
            Assert.Greater(LookBondRules.Ease(0.25f), 0.7f, "most of it is out after half the time");
            Assert.Greater(LookBondRules.Sweep(0f), LookBondRules.Sweep(1f) + 30f, "folded wings are swept far back");
        }

        [Test]
        public void CrewGauntletsAreCheap()
        {
            for (int f = 0; f < 4; f++)
            {
                ArmPiece[] list = LookArmRules.Crew((WarFamily)f);
                Assert.AreEqual(2, list.Length);
                Assert.AreEqual(ArmBone.Forearm, list[0].Bone);
                Assert.AreEqual(ArmBone.UpperArm, list[1].Bone);
                foreach (ArmPiece p in list)
                {
                    Whole(p.Part);
                    List<int> triangles = new List<int>();
                    Levels(p.Part, null, triangles);
                    Assert.Less(triangles[0], 900, p.Part + " near");
                    Assert.LessOrEqual(triangles[2], 300, p.Part + " far");
                    Assert.AreEqual(1f, LookArmRules.Size(p, 1f).y, 0.001f);
                }
            }
        }

        [Test]
        public void TheWhipRunsOutHoldsAndComesBack()
        {
            Assert.AreEqual(0f, LookWhip.Out(0f), 0.001f);
            Assert.AreEqual(1f, LookWhip.Out(0.45f), 0.001f);
            Assert.AreEqual(0f, LookWhip.Out(1f), 0.001f);
            float last = 0f;
            for (int i = 1; i <= 38; i++)
            {
                float now = LookWhip.Out(i / 100f);
                Assert.GreaterOrEqual(now, last);
                last = now;
            }
            for (int i = 56; i <= 100; i++)
            {
                float now = LookWhip.Out(i / 100f);
                Assert.LessOrEqual(now, last);
                last = now;
            }
            float chain = LookArmRules.WhipLinks * LookArmRules.WhipStep + LookArmRules.WhipTipLength;
            Assert.AreEqual(LookArmRules.Tip(ArmKind.StormWhip), LookArmRules.ArmLength - LookArmRules.WhipStart.y + chain, 0.05f, "the tip of the whip is the end of its chain");
        }
    }
}
