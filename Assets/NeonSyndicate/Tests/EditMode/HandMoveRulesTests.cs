using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The ten hand moves: which blow is a fist and which flashes the weapon of his style, what each family adds, who stands in a wave, and the words on screen.</summary>
    public class HandMoveRulesTests
    {
        [Test]
        public void MostBlowsAreHandsAndTheStyleHasItsMoments()
        {
            const int chain = 4;
            for (int i = 0; i < chain; i++)
                Assert.AreEqual(i == chain - 1, HandMoveRules.StyleBlow(FormSlot.Light1 + i, i, chain), "light hit " + (i + 1));
            foreach (FormSlot s in new[] { FormSlot.Finish, FormSlot.Counter, FormSlot.Far, FormSlot.Special }) Assert.IsTrue(HandMoveRules.StyleBlow(s, -1, chain), s.ToString());
            foreach (FormSlot s in new[] { FormSlot.Heavy, FormSlot.Launch, FormSlot.Dash, FormSlot.Roll, FormSlot.Plunge, FormSlot.Clap, FormSlot.Slam }) Assert.IsFalse(HandMoveRules.StyleBlow(s, -1, chain), s.ToString());
            Assert.IsFalse(HandMoveRules.StyleBlow(FormSlot.Light1, 0, 1), "a chain of one hit stays a fist");
        }

        [Test]
        public void TheBeamRunsLevelThroughASwarm()
        {
            // From palms 1.25 m up at the feet of something two metres away: it would end in the floor behind it.
            Vector3 steep = new Vector3(0.6f, -1f, 1.9f).normalized, level = HandMoveRules.LevelBeam(steep);
            Assert.AreEqual(1f, level.magnitude, 0.001f);
            Assert.AreEqual(-HandMoveRules.BeamDip, level.y, 0.0001f);
            Assert.Greater(1.25f / -level.y, 10f, "it meets the floor more than ten metres on");
            Assert.AreEqual(Mathf.Atan2(steep.x, steep.z), Mathf.Atan2(level.x, level.z), 0.001f, "it keeps its heading");
            foreach (Vector3 way in new[] { Vector3.forward, new Vector3(0f, 0.5f, 1f).normalized, new Vector3(0f, -0.05f, 1f).normalized, Vector3.down })
                Assert.Less((HandMoveRules.LevelBeam(way) - way).magnitude, 0.0001f, way.ToString());
        }

        [Test]
        public void APressEarlyInADodgeIsKeptForTheDashPunch()
        {
            // Before, a hit pressed in the first 40 percent of a dodge was forgotten.
            Assert.That(HandMoveRules.DashEarly, Is.InRange(0.05f, 0.2f));
        }

        [Test]
        public void EveryCloseBlowOfEveryStyleFindsARowOfTheHands()
        {
            for (int i = 0; i < 6; i++)
            {
                FormSlot row = HandMoveRules.HandSlot(FormSlot.Light1, i, -1);
                Assert.That((int)row, Is.InRange((int)FormSlot.Light1, (int)FormSlot.Light4));
                Assert.AreEqual(HandMove.Fists, HandMoveRules.MoveOf(row));
            }
            Assert.AreEqual(FormSlot.Light4, HandMoveRules.HandSlot(FormSlot.Count, -1, 0));
            Assert.AreEqual(FormSlot.Slam, HandMoveRules.HandSlot(FormSlot.Count, -1, 3));
            Assert.AreEqual(HandMove.UpperSlam, HandMoveRules.MoveOf(FormSlot.Launch));
            Assert.AreEqual(HandMove.Pound, HandMoveRules.MoveOf(FormSlot.Plunge));
            Assert.AreEqual(HandMove.Dash, HandMoveRules.MoveOf(FormSlot.Roll));
            Assert.IsTrue(HandMoveRules.LeftLeads(FormSlot.PalmLeft));
            Assert.IsFalse(HandMoveRules.LeftLeads(FormSlot.Palm));
        }

        [Test]
        public void AnOpenHandPullsAndAFistPushes()
        {
            foreach (HandMove m in new[] { HandMove.Palm, HandMove.Volley, HandMove.Pound, HandMove.Clap }) Assert.Greater(HandMoveRules.Pull(m), 0f, m.ToString());
            foreach (HandMove m in new[] { HandMove.Fists, HandMove.Charged, HandMove.Dash }) Assert.Less(HandMoveRules.Pull(m), 0f, m.ToString());
            for (int i = 0; i < HandMoveRules.Moves; i++) Assert.That(HandMoveRules.Jumps((HandMove)i), Is.InRange(1, 4));
            Assert.Greater(HandMoveRules.BurnSeconds(1f), HandMoveRules.BurnSeconds(0f));
        }

        [Test]
        public void TheBeamGrowsAndIsWiderInABreach()
        {
            Assert.AreEqual(0.35f, HandMoveRules.BeamPower(0f), 0.001f);
            Assert.AreEqual(1f, HandMoveRules.BeamPower(HandMoveRules.BeamGrow + 1f), 0.001f);
            Assert.Greater(HandMoveRules.BeamHalf(WarFamily.Ember, 1f, 1f, false), 2f * HandMoveRules.BeamHalf(WarFamily.Ember, 0f, 1f, false), "the stream of fire gets wider");
            for (int f = 0; f < 4; f++)
            {
                float calm = HandMoveRules.BeamHalf((WarFamily)f, 0.5f, 1f, false), crowd = HandMoveRules.BeamHalf((WarFamily)f, 0.5f, 1f, true);
                Assert.AreEqual(calm * HandMoveRules.Crowd, crowd, 0.001f);
            }
            // A full bar of 100 lasts long enough to be a beam and not a flash.
            Assert.That(100f / HandMoveRules.BeamCost, Is.InRange(3f, 8f));
        }

        [Test]
        public void AWaveFindsThoseInFrontAndNobodyBehind()
        {
            float r = HandMoveRules.ClapGreat, h = HandMoveRules.ClapHalf;
            Assert.IsTrue(HandMoveRules.InWave(0f, r - 0.5f, r, h, 0.4f));
            Assert.IsTrue(HandMoveRules.InWave(3f, 3f, r, h, 0.4f));
            Assert.IsFalse(HandMoveRules.InWave(0f, r + 1f, r, h, 0.4f), "too far");
            Assert.IsFalse(HandMoveRules.InWave(0f, -4f, r, h, 0.4f), "behind him");
            Assert.IsTrue(HandMoveRules.InWave(0.3f, -0.4f, r, h, 0.4f), "who touches him is always in it");
            Assert.IsTrue(HandMoveRules.InLane(1f, 4f, HandMoveRules.ShockReach, HandMoveRules.ShockHalf, 0.4f));
            Assert.IsFalse(HandMoveRules.InLane(3f, 4f, HandMoveRules.ShockReach, HandMoveRules.ShockHalf, 0.4f));
            Assert.IsFalse(HandMoveRules.InLane(0f, -2f, HandMoveRules.ShockReach, HandMoveRules.ShockHalf, 0.4f));
        }

        [Test]
        public void EveryFingerFindsItsEnemy()
        {
            Assert.AreEqual(-1, HandMoveRules.TargetOfFinger(2, 0, false));
            HashSet<int> met = new HashSet<int>();
            for (int i = 0; i < HandMoveRules.Fingers; i++)
            {
                Assert.AreEqual(0, HandMoveRules.TargetOfFinger(i, 1, false));
                Assert.AreEqual(0, HandMoveRules.TargetOfFinger(i, 4, true), "all five into the locked one");
                met.Add(HandMoveRules.TargetOfFinger(i, 5, false));
            }
            Assert.AreEqual(5, met.Count, "five enemies, one finger each");
        }

        [Test]
        public void TheWordsAreWholePlainAndNeverAskForThreeButtons()
        {
            Regex plain = new Regex("^[\\x20-\\x7e]+$");
            int n = HandMoveRules.Moves;
            Assert.AreEqual(10, n);
            Assert.AreEqual(n, HandMoveWords.Ids.Length);
            Assert.AreEqual(n, HandMoveWords.Names.Length);
            Assert.AreEqual(n, HandMoveWords.Keys.Length);
            Assert.AreEqual(n, HandMoveWords.Pads.Length);
            Assert.AreEqual(n, HandMoveWords.Says.Length);
            Assert.AreEqual(n, new HashSet<string>(HandMoveWords.Ids).Count);
            Assert.AreEqual(n, new HashSet<string>(HandMoveWords.Names).Count);
            for (int i = 0; i < n; i++)
            {
                Assert.IsTrue(HandMoveWords.Ids[i].StartsWith("hands."));
                foreach (string s in new[] { HandMoveWords.Names[i], HandMoveWords.Keys[i], HandMoveWords.Pads[i], HandMoveWords.Says[i] }) Assert.IsTrue(plain.IsMatch(s), s);
                Assert.That(HandMoveWords.Keys[i].Length, Is.LessThanOrEqualTo(41), HandMoveWords.Keys[i]);
                Assert.That(HandMoveWords.Pads[i].Length, Is.LessThanOrEqualTo(41), HandMoveWords.Pads[i]);
                HashSet<string> four = new HashSet<string>();
                for (int f = 0; f < 4; f++)
                {
                    string s = HandMoveWords.Family((HandMove)i, (WarFamily)f);
                    Assert.IsTrue(s.Length > 5 && plain.IsMatch(s), HandMoveWords.Names[i] + " " + f);
                    four.Add(s);
                }
                Assert.AreEqual(4, four.Count, HandMoveWords.Names[i] + ": four families, four ways");
            }
            Assert.AreEqual(4, HandMoveWords.FamilySays.Length);
            Assert.AreEqual("", HandMoveWords.Family(HandMove.Count, WarFamily.Ember));
        }

        [Test]
        public void AFightTeachesEveryMoveOnceAndTheSimpleOnesFirst()
        {
            HashSet<HandMove> known = new HashSet<HandMove>();
            List<HandMove> told = new List<HandMove>();
            for (int i = 0; i < 20; i++)
            {
                HandMove m = HandMoveRules.NextLesson(known.Contains);
                if (m == HandMove.Count) break;
                Assert.IsTrue(known.Add(m), m.ToString());
                told.Add(m);
            }
            Assert.AreEqual(HandMoveRules.Moves - 1, told.Count);
            Assert.AreEqual(HandMove.Fists, told[0]);
            Assert.AreEqual(HandMove.Palm, told[1]);
            Assert.IsFalse(told.Contains(HandMove.GiantHand), "the giant hand waits for a swaying enemy");
        }
    }
}
