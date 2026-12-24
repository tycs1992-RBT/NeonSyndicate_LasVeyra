using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Look Revamp: every creature that walks like a person really gets its sculpted body, and no body asks for bones it does not have.</summary>
    public sealed class LookBeastTests
    {
        [Test]
        [Category("NeedsEngine")]
        public void EveryPersonShapedCreatureHasASculptedBodyThatFitsItsSkeleton()
        {
            foreach (HumanoidCreature kind in Enum.GetValues(typeof(HumanoidCreature)))
                if (kind != HumanoidCreature.None) Assert.That(LookBeast.Fits(kind), Is.True, kind + ": the old body would be shown");
        }

        [Test]
        public void FingersHangOnTheHandWhenThereAreNoFingerBones()
        {
            List<BoneWeight> from = new List<BoneWeight>
            {
                new BoneWeight { boneIndex0 = RigLayout.BoneCount - 1, weight0 = 1f },
                new BoneWeight { boneIndex0 = RigLayout.BodyBoneCount, boneIndex1 = RigLayout.Chest, weight0 = 0.5f, weight1 = 0.5f }
            };
            BoneWeight[] few = HumanoidRig.Held(from, RigLayout.BodyBoneCount), all = HumanoidRig.Held(from, RigLayout.BoneCount);
            Assert.That(few[0].boneIndex0, Is.EqualTo(RigLayout.HandR).Or.EqualTo(RigLayout.HandL));
            Assert.That(few[1].boneIndex0, Is.EqualTo(RigLayout.HandR).Or.EqualTo(RigLayout.HandL));
            Assert.That(few[1].boneIndex1, Is.EqualTo(RigLayout.Chest));
            Assert.That(all[0].boneIndex0, Is.EqualTo(RigLayout.BoneCount - 1));
        }
    }
}
