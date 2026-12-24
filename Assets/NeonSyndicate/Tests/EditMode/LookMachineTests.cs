using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the machine bodies and plated beasts: the table, the numbers in a corner, the paint and the thin level.</summary>
    public sealed class LookMachineTests
    {
        [Test]
        public void EveryBodyHasItsOwnFileAndBones()
        {
            HashSet<string> files = new HashSet<string>();
            Assert.AreEqual(5, LookMachineRules.Count);
            for (int i = 0; i < LookMachineRules.Count; i++)
            {
                MachineBody b = LookMachineRules.At(i);
                Assert.IsTrue(files.Add(b.File), b.File);
                Assert.AreSame(b, LookMachineRules.Of(b.Species));
                Assert.LessOrEqual(b.Bones.Length, 32, "the bone number has five bits");
                Assert.GreaterOrEqual(System.Array.IndexOf(b.Bones, b.From), 0, b.File);
                Assert.GreaterOrEqual(System.Array.IndexOf(b.Bones, b.To), 0, b.File);
                Assert.Greater(b.Span, 0.1f);
                Assert.AreEqual(b.File.StartsWith("machine_"), b.Whole, "only the machines replace their body");
                Assert.AreEqual(b.Bones.Length, new HashSet<string>(b.Bones).Count, "no bone twice");
            }
            Assert.IsNull(LookMachineRules.Of("neon_jackal"));
            Assert.IsNull(LookMachineRules.Of(null));
            Assert.IsNull(LookMachineRules.At(-1));
        }

        [Test]
        public void TheSentinelUsesTheBonesOfAPersonInOrder()
        {
            MachineBody b = LookMachineRules.Of("extraction_sentinel");
            Assert.AreEqual(17, b.Bones.Length);
            Assert.AreEqual("Hips", b.Bones[0]);
            Assert.AreEqual("Head", b.Bones[4]);
            Assert.AreEqual("Hand.R", b.Bones[10]);
            Assert.AreEqual("Foot.R", b.Bones[16]);
        }

        [Test]
        public void ACornerNumberSplitsIntoBoneAndGroup()
        {
            for (int bone = 0; bone < 32; bone++)
                for (int group = 0; group < 8; group++)
                {
                    int blue = bone * 8 + group;
                    Assert.AreEqual(bone, LookMachineRules.Bone(blue));
                    Assert.AreEqual(group, LookMachineRules.Group(blue));
                }
        }

        [Test]
        public void PiecesFallOnlyWithTheirOwnPart()
        {
            Assert.IsFalse(LookMachineRules.Gone(0, 255), "group 0 stays for ever");
            Assert.IsFalse(LookMachineRules.Gone(1, 0));
            Assert.IsTrue(LookMachineRules.Gone(1, 1));
            Assert.IsFalse(LookMachineRules.Gone(2, 1));
            Assert.IsTrue(LookMachineRules.Gone(2, 2));
            Assert.IsTrue(LookMachineRules.Gone(2, 3));
        }

        [Test]
        public void GrowFollowsTheBodyWithinLimits()
        {
            Assert.AreEqual(1f, LookMachineRules.Grow(0.88f, 0.88f), 1e-5f);
            Assert.AreEqual(1.5f, LookMachineRules.Grow(1.5f, 1f), 1e-5f);
            Assert.AreEqual(2.5f, LookMachineRules.Grow(90f, 1f), 1e-5f);
            Assert.AreEqual(0.5f, LookMachineRules.Grow(0.01f, 1f), 1e-5f);
            Assert.AreEqual(1f, LookMachineRules.Grow(0f, 1f), 1e-5f);
            Assert.AreEqual(1f, LookMachineRules.Grow(1f, 0f), 1e-5f);
        }

        [Test]
        public void TheThinLevelDoesNotFlicker()
        {
            Assert.IsFalse(LookMachineRules.Far(false, 10f));
            Assert.IsFalse(LookMachineRules.Far(false, 26f), "near stays near until 27 m");
            Assert.IsTrue(LookMachineRules.Far(false, 28f));
            Assert.IsTrue(LookMachineRules.Far(true, 24f), "far stays far down to 23 m");
            Assert.IsFalse(LookMachineRules.Far(true, 22f));
        }

        [Test]
        public void SlotsSortIntoThreeSurfaces()
        {
            Assert.AreEqual(0, LookMachineRules.Kind("iron"));
            Assert.AreEqual(0, LookMachineRules.Kind("enamel"));
            Assert.AreEqual(0, LookMachineRules.Kind("moss"));
            Assert.AreEqual(1, LookMachineRules.Kind("coals"));
            Assert.AreEqual(1, LookMachineRules.Kind("lamp"));
            Assert.AreEqual(2, LookMachineRules.Kind("crystal"));
            Assert.AreEqual(2, LookMachineRules.Kind("glass"));
        }

        [Test]
        public void PaintIsYellowOnEnamelAndDarkInTheCreases()
        {
            Color open = LookMachineRules.Paint("enamel", 1f, 0.5f, 0f), crease = LookMachineRules.Paint("enamel", 0.05f, 0.5f, 0f);
            Assert.Greater(open.r, open.b * 4f, "worn yellow");
            Assert.Greater(open.r, crease.r * 4f, "soot in the creases");
            Color flat = LookMachineRules.Paint("iron", 1f, 0.5f, 0f), edge = LookMachineRules.Paint("iron", 1f, 1f, 0f);
            Assert.Greater(edge.r, flat.r, "bare metal on the edges");
            Color chipped = LookMachineRules.Paint("enamel", 1f, 1f, 0f);
            Assert.Less(chipped.r, open.r, "enamel chips down to the primer");
            Color up = LookMachineRules.Paint("brass", 0.1f, 0.5f, 1f), side = LookMachineRules.Paint("brass", 0.1f, 0.5f, 0f);
            Assert.Greater(up.g / Mathf.Max(0.0001f, up.r), side.g / Mathf.Max(0.0001f, side.r), "moss where a crease looks up");
            foreach (string slot in new[] { "iron", "brass", "enamel", "leather", "soot", "moss", "slag", "ash", "horn", "chitin", "unknown" })
            {
                Color c = LookMachineRules.Paint(slot, 1f, 1f, 1f);
                Assert.IsTrue(c.r >= 0f && c.r <= 1f && c.g >= 0f && c.g <= 1f && c.b >= 0f && c.b <= 1f, slot);
            }
        }
    }
}
