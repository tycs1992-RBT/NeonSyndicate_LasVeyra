using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The three links between hand moves: which move opens which, how long, how far, how strong, the signs, the pet's one link in each family, and the words on screen.</summary>
    public class LinkRulesTests
    {
        [Test]
        public void WhoeverHangs_FloatsAndNeverComesToRest()
        {
            // A body slower than 0.2 m/s for 0.8 s stands up on the ground (Ragdoll.IsSettled). Played with the longest hang there is:
            // the use button in the very last moment before he sinks, which holds him up once more.
            const float dt = 1f / 60f;
            float last = LinkRules.HangSeconds - LinkRules.SinkSeconds, from = 0f, height = 0.95f, speed = 0f, still = 0f, longest = 0f, top = 0f;
            for (float t = 0f; t < LinkRules.HangSeconds + LinkRules.GiantHold; t += dt)
            {
                if (t >= last && from <= 0f) from = Mathf.Max(from, t - LinkRules.HangSeconds + LinkRules.GiantHold);
                float age = t - from;
                if (age > LinkRules.HangSeconds) break;
                speed += Mathf.Clamp(LinkRules.HangSpeed(height, LinkRules.HangHeight, age) - speed, -70f * dt, 70f * dt);
                height += speed * dt;
                still = Mathf.Abs(speed) < 0.2f ? still + dt : 0f;
                longest = Mathf.Max(longest, still);
                top = Mathf.Max(top, height);
                if (t > 0.45f && age < LinkRules.HangSeconds - LinkRules.SinkSeconds) Assert.Greater(height, LinkRules.HangHeight - 0.25f, "he sank at " + t);
            }
            Assert.Less(longest, 0.4f, "he would count as lying still");
            Assert.Less(top, LinkRules.HangHeight + 0.25f, "he flew too high");
        }

        [Test]
        public void ThePetHelps_AndHisOwnBlowStaysTheBigOne()
        {
            // The bolt and the hold are worth about one of its hits, what meets many is worth less.
            Assert.LessOrEqual(LinkRules.PetShare, 1.25f);
            Assert.Less(LinkRules.PetSide, LinkRules.PetShare);
            // It holds the thrown one just long enough for him to walk up, and its places are smaller than his own field of seeds.
            Assert.LessOrEqual(LinkRules.PetPin, 1.5f);
            Assert.Less(Mathf.Max(LinkRules.HoldWide, Mathf.Max(LinkRules.ShardsWide, LinkRules.BoltWide)), LinkRules.SeedFar);
            // He still hangs, and does not sink yet, when the giant hand closes round him, however late the press came.
            Assert.GreaterOrEqual(LinkRules.GiantHold - HandMoveRules.GrabCloses / LinkRules.GiantRate, LinkRules.SinkSeconds);
            // Seeds that wait for his jump outlast the longest fall of a pound (1.1 s in the air at most).
            Assert.GreaterOrEqual(LinkRules.SeedWait, 1.1f);
        }

        [Test]
        public void ThreeMovesOpenThreeOthers()
        {
            Assert.AreEqual(LinkRules.Giant, LinkRules.OpenedBy(HandMove.UpperSlam));
            Assert.AreEqual(LinkRules.Pound, LinkRules.OpenedBy(HandMove.Clap));
            Assert.AreEqual(LinkRules.Dash, LinkRules.OpenedBy(HandMove.Palm));
            Assert.AreEqual(HandMove.GiantHand, LinkRules.Second(LinkRules.Giant));
            Assert.AreEqual(HandMove.Pound, LinkRules.Second(LinkRules.Pound));
            Assert.AreEqual(HandMove.Dash, LinkRules.Second(LinkRules.Dash));
            int opens = 0;
            for (int i = 0; i < HandMoveRules.Moves; i++) if (LinkRules.OpenedBy((HandMove)i) != LinkRules.None) opens++;
            Assert.AreEqual(LinkRules.Count, opens, "no other move opens anything");
            Assert.AreEqual(HandMove.Count, LinkRules.Second(LinkRules.None));
            Assert.AreEqual(0f, LinkRules.Window(LinkRules.None));
        }

        [Test]
        public void TheWindowsAndTheReachAreTheOnesOfTheDesign()
        {
            Assert.AreEqual(1.6f, LinkRules.Window(LinkRules.Pound), 0.0001f, "the seeds lie for 1.6 seconds");
            Assert.AreEqual(1.4f, LinkRules.Window(LinkRules.Dash), 0.0001f, "the pushed one glows for 1.4 seconds");
            Assert.That(LinkRules.Window(LinkRules.Giant), Is.InRange(1f, 1.6f), "long enough in the air to press a button");
            Assert.AreEqual(2f * HandMoveRules.PoundRadius, LinkRules.PoundReach(HandMoveRules.PoundRadius), 0.0001f, "twice the reach");
            Assert.AreEqual(LinkRules.PoundMost, LinkRules.PoundReach(HandMoveRules.PoundRadius * HandMoveRules.Crowd), 0.0001f, "but there is an end to it");
            Assert.AreEqual(20f, LinkRules.PoundReach(20f), 0.0001f, "never less than without the link");
            Assert.IsTrue(LinkRules.InFlight(9f, 0f));
            Assert.IsFalse(LinkRules.InFlight(9.1f, 0f));
            Assert.IsFalse(LinkRules.InFlight(3f, 4f), "not up on to a roof");
            Assert.AreEqual(2f, LinkRules.DashPower, 0.0001f, "twice as hard");
        }

        [Test]
        public void HeIsThereInHalfASecond()
        {
            for (float gap = 0f; gap <= LinkRules.DashReach; gap += 0.5f)
            {
                Assert.That(LinkRules.FlyTime(gap), Is.InRange(0f, LinkRules.FlyMost));
                Assert.GreaterOrEqual(LinkRules.FlyTime(gap) * LinkRules.DashSpeed + 0.001f, gap, "the time is enough for " + gap + " metres");
            }
            Assert.AreEqual(0f, LinkRules.FlyTime(-2f), "somebody who stands before him needs no flight");
            Assert.Less(LinkRules.FlyMost, LinkRules.GlowSeconds);
        }

        /// <summary>What the hips of a thrown up enemy really do: started like the uppercut starts them, driven like ArmWeapons drives them.</summary>
        private static float[] Hang(float from, float speed, float top, float frame)
        {
            List<float> way = new List<float>();
            float h = from, v = speed;
            for (float age = 0f; age < LinkRules.HangSeconds; age += frame)
            {
                float want = LinkRules.HangSpeed(h, top, age), most = 70f * frame;
                v += Mathf.Clamp(want - v, -most, most);
                h += v * frame;
                way.Add(h);
            }
            return way.ToArray();
        }

        [Test]
        public void HeHangsHighEnoughAndComesDownAgain()
        {
            foreach (float frame in new[] { 1f / 30f, 1f / 60f, 1f / 144f })
            {
                float[] way = Hang(1f, 2f, LinkRules.HangHeight, frame);
                int at = Mathf.RoundToInt(0.35f / frame), late = Mathf.RoundToInt(0.95f / frame);
                Assert.That(way[at], Is.InRange(LinkRules.HangHeight - 0.25f, LinkRules.HangHeight + 0.15f), "up after a third of a second at " + frame);
                Assert.That(way[late], Is.InRange(LinkRules.HangHeight - 0.15f, LinkRules.HangHeight + 0.15f), "and still there");
                Assert.Less(way[way.Length - 1], LinkRules.HangHeight - 0.2f, "in the last moment he comes down, so the end is seen");
                foreach (float h in way) Assert.Less(h, LinkRules.HangHeight + 0.35f, "never through a ceiling that is " + LinkRules.HangRoom + " above him");
            }
        }

        [Test]
        public void TheHandFlashesTwice()
        {
            int peaks = 0;
            float last = 0f, before = 0f, most = 0f;
            for (float t = 0f; t < LinkRules.FlashSeconds + 0.1f; t += 0.005f)
            {
                float now = LinkRules.HandFlash(t);
                Assert.That(now, Is.InRange(0f, 1f));
                most = Mathf.Max(most, now);
                if (last > before && last > now && last > 0.5f) peaks++;
                before = last;
                last = now;
            }
            Assert.AreEqual(2, peaks, "two flashes");
            Assert.Greater(most, 0.95f);
            Assert.AreEqual(0f, LinkRules.HandFlash(-0.1f));
            Assert.AreEqual(0f, LinkRules.HandFlash(LinkRules.FlashSeconds));
            Assert.Less(LinkRules.FlashSeconds, LinkRules.HangSeconds, "the sign is over long before the door shuts");
        }

        [Test]
        public void TheRingRunsOutWithTheTime()
        {
            Assert.AreEqual(1f, LinkRules.RingLeft(0f, 1.4f), 0.0001f);
            Assert.AreEqual(0.5f, LinkRules.RingLeft(0.7f, 1.4f), 0.0001f);
            Assert.AreEqual(0f, LinkRules.RingLeft(2f, 1.4f), 0.0001f);
            Assert.AreEqual(0f, LinkRules.RingLeft(1f, 0f), 0.0001f);
        }

        [Test]
        public void TheSeedsLieInTheWaveOfTheClap()
        {
            foreach (bool calm in new[] { false, true })
            {
                int n = LinkRules.Seeds(calm);
                Assert.That(n, Is.InRange(3, LinkRules.SeedMost));
                List<Vector2> at = new List<Vector2>();
                for (int i = 0; i < n; i++)
                {
                    float degrees, metres;
                    LinkRules.Seed(i, calm, 55f, out degrees, out metres);
                    Assert.That(degrees, Is.InRange(-62f, 62f), "seed " + i);
                    Assert.That(metres, Is.InRange(LinkRules.SeedNear - 0.6f, LinkRules.SeedFar + 0.6f), "seed " + i);
                    at.Add(new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * metres);
                }
                for (int i = 0; i < n; i++) for (int k = i + 1; k < n; k++) Assert.Greater((at[i] - at[k]).magnitude, 1f, "seeds " + i + " and " + k + " stand apart");
            }
            Assert.LessOrEqual(LinkRules.SeedFar, LinkRules.PoundReach(HandMoveRules.PoundRadius), "a linked pound reaches every seed from where he clapped");
            Assert.Less(LinkRules.Seeds(true), LinkRules.Seeds(false), "calm effects leave fewer");
        }

        [Test]
        public void AClapUsesBothPairsSoEitherOneCallsThePet()
        {
            Assert.AreEqual(WarFamily.Ember, LinkRules.PetHands(LinkRules.Pound, WarFamily.Glass, WarFamily.Ember), "clapped with Ember, pounded with Glass");
            Assert.AreEqual(WarFamily.Ember, LinkRules.PetHands(LinkRules.Pound, WarFamily.Ember, WarFamily.Glass), "clapped with Glass, pounded with Ember");
            Assert.AreEqual(WarFamily.Glass, LinkRules.PetHands(LinkRules.Pound, WarFamily.Glass, WarFamily.Storm), "without Ember the pair that pounds stays the one that counts");
        }

        [Test]
        public void ThePetJoinsOneLinkInEachFamily()
        {
            Assert.AreEqual(LinkRules.Pound, LinkRules.PetLink(WarFamily.Ember));
            Assert.AreEqual(LinkRules.Dash, LinkRules.PetLink(WarFamily.Storm));
            Assert.AreEqual(LinkRules.Giant, LinkRules.PetLink(WarFamily.Void));
            Assert.AreEqual(LinkRules.Giant, LinkRules.PetLink(WarFamily.Glass));
            for (int f = 0; f < 4; f++)
            {
                int joins = 0;
                for (int link = 0; link < LinkRules.Count; link++)
                {
                    if (LinkRules.PetJoins(link, (WarFamily)f, 3f, 99f)) joins++;
                    Assert.IsFalse(LinkRules.PetJoins(link, (WarFamily)f, LinkRules.PetNear + 1f, 99f), "too far away");
                    Assert.IsFalse(LinkRules.PetJoins(link, (WarFamily)f, 3f, LinkRules.PetRest - 0.5f), "still out of breath");
                }
                Assert.AreEqual(1, joins, ((WarFamily)f).ToString());
            }
        }

        [Test]
        public void EveryLinkHasPlainWordsThatFit()
        {
            Regex plain = new Regex("^[\\x20-\\x7E]+$");
            int n = LinkRules.Count;
            Assert.AreEqual(n, LinkWords.Ids.Length);
            Assert.AreEqual(n, LinkWords.Names.Length);
            Assert.AreEqual(n, LinkWords.Keys.Length);
            Assert.AreEqual(n, LinkWords.Pads.Length);
            Assert.AreEqual(n, LinkWords.Says.Length);
            Assert.AreEqual(n, new HashSet<string>(LinkWords.Ids).Count);
            for (int i = 0; i < n; i++)
            {
                Assert.IsTrue(LinkWords.Ids[i].StartsWith("link."));
                foreach (string s in new[] { LinkWords.Names[i], LinkWords.Keys[i], LinkWords.Pads[i], LinkWords.Whole(i) }) Assert.IsTrue(plain.IsMatch(s), s);
                Assert.That(LinkWords.Keys[i].Length, Is.LessThanOrEqualTo(41), LinkWords.Keys[i]);
                Assert.That(LinkWords.Pads[i].Length, Is.LessThanOrEqualTo(41), LinkWords.Pads[i]);
                int pets = 0;
                for (int f = 0; f < 4; f++) if (LinkWords.Pet(i, (WarFamily)f).Length > 0) pets++;
                Assert.GreaterOrEqual(pets, 1, "the page names a pet for " + LinkWords.Names[i]);
            }
            Assert.AreEqual("", LinkWords.Whole(-1));
        }

        [Test]
        public void TheRingClosesInOnHimAsTheTimeRunsOut()
        {
            Assert.AreEqual(LinkRules.RingStarts, LinkRules.RingWide(1f), 1e-4f);
            Assert.AreEqual(1f, LinkRules.RingWide(0f), 1e-4f);
            for (int i = 1; i <= 20; i++) Assert.Less(LinkRules.RingWide((i - 1) / 20f), LinkRules.RingWide(i / 20f));
            Assert.Greater(LinkRules.RingWide(1f) - LinkRules.RingWide(0.9f), 0f);
            Assert.Greater(LinkRules.RingWide(0.1f) - LinkRules.RingWide(0f), LinkRules.RingWide(1f) - LinkRules.RingWide(0.9f), "the last moment is the quickest");
        }

        [Test]
        public void OnlyOneEnemyWearsTheSign()
        {
            Assert.AreEqual(LinkRules.None, LinkRules.Shown(new bool[] { false, false, false }, new float[] { 1f, 2f, 3f }));
            Assert.AreEqual(0, LinkRules.Shown(new bool[] { true, false, false }, new float[] { 1f, 2f, 3f }));
            Assert.AreEqual(2, LinkRules.Shown(new bool[] { true, false, true }, new float[] { 1f, 9f, 3f }), "the link that opened last");
            Assert.AreEqual(0, LinkRules.Shown(new bool[] { true, false, true }, new float[] { 4f, 9f, 3f }));
        }

        [Test]
        public void TheRibbonRunsFromTheFirstMoveIntoTheHand()
        {
            float tail, head;
            LinkRules.Ribbon(0f, -1f, out tail, out head);
            Assert.AreEqual(0f, head, 1e-4f);
            LinkRules.Ribbon(LinkRules.RibbonGrows, -1f, out tail, out head);
            Assert.AreEqual(1f, head, 1e-4f, "it is in his hand before the first flash is over");
            Assert.AreEqual(0f, tail, 1e-4f);
            Assert.Less(LinkRules.RibbonGrows, LinkRules.FlashSeconds);
            LinkRules.Ribbon(1f, LinkRules.RibbonGoes * 0.5f, out tail, out head);
            Assert.Greater(tail, 0.1f);
            Assert.Less(tail, head);
            LinkRules.Ribbon(1f, LinkRules.RibbonGoes, out tail, out head);
            Assert.AreEqual(1f, tail, 1e-4f, "all of it has gone into the hand");
        }

        [Test]
        public void TheStreakStandsThereWholeForAThirdOfASecond()
        {
            Assert.AreEqual(0.34f, LinkRules.StreakSeconds, 0.05f);
            Assert.AreEqual(0f, LinkRules.StreakBroad(0f), 1e-3f, "pointed where it begins");
            Assert.AreEqual(0f, LinkRules.StreakBroad(1f), 1e-3f, "and where it ends");
            Assert.AreEqual(LinkRules.StreakWide, LinkRules.StreakBroad(0.5f), 1e-3f);
            Assert.GreaterOrEqual(LinkRules.StreakWide, 0.35f);
            Assert.Greater(LinkRules.StreakBroad(0.2f), 0.6f * LinkRules.StreakWide, "broad for most of its length");
            for (float t = 0f; t < 0.2f; t += 0.02f)
            {
                Assert.AreEqual(0f, LinkRules.StreakTail(t), 1e-4f, "whole from the first picture on");
                Assert.AreEqual(1f, LinkRules.StreakFade(t), 1e-4f);
            }
            Assert.Greater(LinkRules.StreakTail(LinkRules.StreakSeconds), 0.5f);
            Assert.Less(LinkRules.StreakTail(LinkRules.StreakSeconds), 1f);
            Assert.AreEqual(0f, LinkRules.StreakFade(LinkRules.StreakSeconds), 1e-4f);
        }

        [Test]
        public void ThePetIsLargeForItsOneLinkOnly()
        {
            float end = LinkRules.PetGrows + LinkRules.PetStays + LinkRules.PetShrinks;
            Assert.AreEqual(0f, LinkRules.PetLight(-1f), 1e-4f);
            Assert.AreEqual(1f, LinkRules.PetLight(LinkRules.PetGrows), 1e-3f, "large after a tenth of a second");
            Assert.AreEqual(1f, LinkRules.PetLight(LinkRules.PetGrows + LinkRules.PetStays), 1e-3f);
            Assert.AreEqual(0.5f, LinkRules.PetLight(end - LinkRules.PetShrinks * 0.5f), 1e-3f);
            Assert.AreEqual(0f, LinkRules.PetLight(end), 1e-4f);
            Assert.AreEqual(1f, LinkRules.PetSize(0f, false), 1e-4f, "its own size again");
            Assert.GreaterOrEqual(LinkRules.PetSize(1f, false), 1.6f);
            Assert.LessOrEqual(LinkRules.PetSize(1f, false), 2f);
            Assert.Less(LinkRules.PetSize(1f, true), LinkRules.PetSize(1f, false), "Reduced Effects: it grows less");
            Assert.AreEqual(LinkRules.PetSize(1f, false), LinkRules.PetSize(1f, false, 1.1f), 1e-4f, "a junior nearly doubles as before");
            Assert.LessOrEqual(LinkRules.PetSize(1f, false, 2.5f), 1.1f, "a senior is seen without it");
            Assert.AreEqual(1f, LinkRules.PetSize(0f, false, 5f), 1e-4f);
            Assert.AreEqual(0f, LinkRules.PetGrown(PetStageRules.BodyHeight(BondIds.AshWarden, PetStageRules.Junior)), 1e-4f, "up to his hip it wears the light all over");
            // The jackal is the lowest of the five: from half on the body keeps its own skin and only its edge takes the light.
            Assert.Greater(LinkRules.PetGrown(PetStageRules.BodyHeight(BondIds.NeonJackal, PetStageRules.Senior)), 0.5f, "a grown one keeps its own skin");
            Assert.AreEqual(1f, LinkRules.PetGrown(PetStageRules.BodyHeight(BondIds.NeonJackal, PetStageRules.Master)), 1e-4f);
        }
    }
}
