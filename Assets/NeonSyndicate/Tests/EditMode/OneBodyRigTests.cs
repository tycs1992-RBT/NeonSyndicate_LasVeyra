using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The skeleton of the body he has while he and a grown pet are one (Characters/OneBodyRig).</summary>
    public sealed class OneBodyRigTests
    {
        private static readonly string[] Pets = { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern };

        private static RigLayout His() { return RigLayout.From(Appearance.Malik()); }

        [Test]
        public void HisOwnBonesComeFirstAndEveryBoneHangsOnAnEarlierOne()
        {
            Assert.AreEqual(62, OneBodyRig.Count);
            Assert.AreEqual(OneBodyRig.Count, OneBodyRig.Names.Length);
            Assert.AreEqual(OneBodyRig.Count, OneBodyRig.Parent.Length);
            for (int i = 0; i < RigLayout.BoneCount; i++)
            {
                Assert.AreEqual(RigLayout.Names[i], OneBodyRig.Names[i]);
                Assert.AreEqual(RigLayout.Parent[i], OneBodyRig.Parent[i]);
            }
            for (int i = 1; i < OneBodyRig.Count; i++) Assert.Less(OneBodyRig.Parent[i], i, OneBodyRig.Names[i]);
            Assert.AreEqual(RigLayout.Head, OneBodyRig.Parent[OneBodyRig.Jaw]);
            Assert.AreEqual(RigLayout.Chest, OneBodyRig.Parent[OneBodyRig.WingL]);
            Assert.AreEqual(RigLayout.Chest, OneBodyRig.Parent[OneBodyRig.WingR]);
            Assert.AreEqual(RigLayout.Hips, OneBodyRig.Parent[OneBodyRig.Tail]);
        }

        [Test]
        public void ASeniorKeepsHisOwnFrameAndAMasterMakesItWider()
        {
            RigLayout his = His();
            Vector3[] plain = OneBodyRig.Local("", his);
            for (int i = 0; i < RigLayout.BoneCount; i++) Assert.Less((plain[i] - his.Local[i]).magnitude, 1e-5f, OneBodyRig.Names[i]);
            for (int k = 0; k < Pets.Length; k++)
            {
                Vector3[] l = OneBodyRig.Local(Pets[k], his), at = OneBodyRig.Rest(Pets[k], his);
                Assert.Greater(l[RigLayout.UpperArmR].x, his.Local[RigLayout.UpperArmR].x, Pets[k]);
                // The legs stay as long as his own: the feet he plants stay on the ground.
                Assert.AreEqual(his.Local[RigLayout.ShinR].y, l[RigLayout.ShinR].y, 1e-5f, Pets[k]);
                Assert.AreEqual(his.Local[RigLayout.FootR].y, l[RigLayout.FootR].y, 1e-5f, Pets[k]);
                Assert.AreEqual(at[RigLayout.HandL].x, -at[RigLayout.HandR].x, 1e-4f, Pets[k]);
                Assert.Greater(at[RigLayout.Head].y, at[RigLayout.Chest].y, Pets[k]);
                Assert.Less(at[OneBodyRig.Tail].z, at[RigLayout.Hips].z, Pets[k]);
                Assert.Less(at[OneBodyRig.WingR].z, at[RigLayout.Chest].z, Pets[k]);
            }
        }

        /// <summary>Where a point of a wing ends up after its turns, seen from the chest (parents first, sizes with them).</summary>
        private static Vector3 Tip(OneBodyMove m, int first)
        {
            Quaternion[] turn = new Quaternion[OneBodyRig.Count];
            Vector3[] size = new Vector3[OneBodyRig.Count], l = OneBodyRig.Local(BondIds.VioletWyvern, His());
            OneBodyRig.Pose(in m, turn, size);
            Vector3 p = Vector3.zero;
            for (int i = first + OneBodyRig.WingBones - 1; i >= first; i--) p = l[i] + turn[i] * Vector3.Scale(size[i], p);
            return p;
        }

        [Test]
        public void WingsSpreadWideFoldCloseAndMatchOnBothSides()
        {
            OneBodyMove wide = new OneBodyMove { Open = 1f }, shut = new OneBodyMove();
            Vector3 r = Tip(wide, OneBodyRig.WingR), l = Tip(wide, OneBodyRig.WingL), f = Tip(shut, OneBodyRig.WingR);
            Assert.AreEqual(r.x, -l.x, 1e-3f);
            Assert.AreEqual(r.y, l.y, 1e-3f);
            Assert.AreEqual(r.z, l.z, 1e-3f);
            Assert.Greater(r.x, 1.1f);
            Assert.Less(f.x, 0.75f);
        }

        [Test]
        public void ABeatLiftsAndPressesTheWing()
        {
            float low = 99f, high = -99f;
            for (int i = 0; i < 24; i++)
            {
                float y = Tip(new OneBodyMove { Open = 1f, BeatSize = 1f, Beat = i * Mathf.PI / 12f }, OneBodyRig.WingR).y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
            Assert.Greater(high - low, 0.9f);
        }

        [Test]
        public void NothingItWritesIsBrokenAndHisOwnBonesStayUntouched()
        {
            Quaternion[] turn = new Quaternion[OneBodyRig.Count];
            Vector3[] size = new Vector3[OneBodyRig.Count];
            for (int i = 0; i < 40; i++)
            {
                OneBodyMove m = new OneBodyMove
                {
                    Open = i % 5 * 0.25f, Beat = i * 0.7f, BeatSize = i % 3 * 0.5f, Prone = i % 4 / 3f, Wave = i * 11f, WaveSize = i % 2, Bend = i % 7 * 18f - 54f, Lift = i % 6 * 12f - 30f, Jaw = i % 3 * 0.5f
                };
                OneBodyRig.Pose(in m, turn, size);
                for (int b = 0; b < OneBodyRig.Count; b++)
                {
                    float len = turn[b].x * turn[b].x + turn[b].y * turn[b].y + turn[b].z * turn[b].z + turn[b].w * turn[b].w;
                    if (b < RigLayout.BoneCount) Assert.AreEqual(0f, len, 0f, OneBodyRig.Names[b]);
                    else Assert.AreEqual(1f, len, 0.01f, OneBodyRig.Names[b]);
                }
            }
        }

        [Test]
        public void ASeniorGivesHimArmsWingsAndCrestButNotItsChestOrLegs()
        {
            Assert.IsTrue(OneBodyRig.Given(RigLayout.ForearmL, 0));
            Assert.IsTrue(OneBodyRig.Given(RigLayout.HandR, 4));
            Assert.IsTrue(OneBodyRig.Given(OneBodyRig.WingL + 2, 6));
            Assert.IsTrue(OneBodyRig.Given(OneBodyRig.Tail, 0));
            Assert.IsTrue(OneBodyRig.Given(RigLayout.Chest, 2));
            Assert.IsFalse(OneBodyRig.Given(RigLayout.Chest, 0));
            Assert.IsFalse(OneBodyRig.Given(RigLayout.Head, 0));
            Assert.IsFalse(OneBodyRig.Given(OneBodyRig.Jaw, 7));
            Assert.IsFalse(OneBodyRig.Given(RigLayout.ThighL, 2));
        }
    }
}
