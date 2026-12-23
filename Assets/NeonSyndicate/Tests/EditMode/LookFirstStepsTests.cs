using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The first lessons: every one has its moment, they never crowd, and nothing is taught that cannot be used.</summary>
    public sealed class LookFirstStepsTests
    {
        private static FirstStepsSight Walk()
        {
            return new FirstStepsSight { OnFoot = true, Melee = true, Several = true, Foe = 9999f, Unaware = 9999f, Health = 1f, Tonics = 3, Calm = 100f, Played = 100f };
        }

        private static FirstStepsSight Fight(float meters)
        {
            FirstStepsSight s = Walk();
            s.Foe = meters;
            s.Calm = 0f;
            s.Mission = true;
            return s;
        }

        private static string Pick(FirstStepsSight s, params string[] known)
        {
            HashSet<string> set = new HashSet<string>(known);
            int i = FirstStepsRules.Pick(s, set.Contains);
            return i < 0 ? "" : FirstStepsRules.Lessons[i].Id;
        }

        [Test]
        public void EveryCardIsShortPlainAndHasBothButtons()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (FirstLesson l in FirstStepsRules.Lessons)
            {
                Assert.That(ids.Add(l.Id), Is.True, l.Id);
                Assert.That(l.Id, Does.StartWith("first."));
                Assert.That(l.Title.Length, Is.InRange(3, 26), l.Id);
                Assert.That(l.Keys.Length, Is.InRange(1, 40), l.Id);
                Assert.That(l.Pad.Length, Is.InRange(1, 40), l.Id);
                Assert.That(l.Text.Length, Is.InRange(20, 90), l.Id);
                foreach (char c in l.Title + l.Keys + l.Pad + l.Text) Assert.That((int)c, Is.InRange(32, 126), l.Id);
            }
            Assert.That(ids, Is.SupersetOf(new[]
            {
                "first.light", "first.heavy", "first.guard", "first.dodge", "first.lock", "first.aim", "first.vent", "first.cast",
                "first.tonic", "first.eye", "first.takedown", "first.cover", "first.bike", "first.map", "first.journal"
            }));
        }

        [Test]
        public void AFoeAtArmsLengthTeachesTheStrikeFirst()
        {
            Assert.That(Pick(Fight(3f)), Is.EqualTo("first.light"));
            Assert.That(Pick(Fight(3f), "first.light"), Is.EqualTo("first.guard"));
            Assert.That(Pick(Fight(3f), "first.light", "first.guard"), Is.EqualTo("first.dodge"));
            Assert.That(Pick(Fight(3f), "first.light", "first.guard", "first.dodge"), Is.EqualTo("first.heavy"));
        }

        [Test]
        public void SavingTheSkinComesBeforeEverything()
        {
            FirstStepsSight s = Fight(3f);
            s.Health = 0.4f;
            Assert.That(Pick(s), Is.EqualTo("first.tonic"));
            s.Tonics = 0;
            Assert.That(Pick(s), Is.EqualTo("first.light"));
        }

        [Test]
        public void AGunTeachesAimingCoolingAndCover()
        {
            FirstStepsSight s = Fight(25f);
            s.Melee = false;
            s.Gun = true;
            Assert.That(Pick(s), Is.EqualTo("first.aim"));
            s.Heat = 0.7f;
            Assert.That(Pick(s), Is.EqualTo("first.vent"));
            s.Heat = 0f;
            s.Cover = s.Shooter = true;
            Assert.That(Pick(s, "first.aim"), Is.EqualTo("first.cover"));
            // With a gun in the hand the left mouse button shoots: a keyboard player is not told to strike with it.
            s.Foe = 3f;
            Assert.That(Pick(s), Is.Not.EqualTo("first.light"));
            s.Pad = true;
            Assert.That(Pick(s), Is.EqualTo("first.light"), "RB strikes with any weapon");
        }

        [Test]
        public void PowersOnlyWhenTheyAreReady()
        {
            string[] fists = { "first.light", "first.guard", "first.dodge", "first.heavy", "first.lock", "first.swap" };
            FirstStepsSight s = Fight(10f);
            Assert.That(Pick(s, fists), Is.Empty);
            s.Power = true;
            Assert.That(Pick(s, fists), Is.EqualTo("first.cast"));
            s.Power = false;
            s.Eye = true;
            Assert.That(Pick(s, fists), Is.EqualTo("first.eye"));
        }

        [Test]
        public void TheCalmLessonsWaitForACalmMomentWithoutAMission()
        {
            FirstStepsSight s = Walk();
            Assert.That(Pick(s), Is.EqualTo("first.journal"));
            Assert.That(Pick(s, "first.journal"), Is.EqualTo("first.map"));
            Assert.That(Pick(s, "first.journal", "first.map"), Is.EqualTo("first.bike"));
            s.Mission = true;
            Assert.That(Pick(s), Is.Empty);
            s.Mission = false;
            s.Calm = 2f;
            Assert.That(Pick(s), Is.Empty);
        }

        [Test]
        public void ATakedownIsTaughtNearSomebodyWhoSuspectsNothing()
        {
            FirstStepsSight s = Walk();
            s.Mission = true;
            s.Unaware = 10f;
            Assert.That(Pick(s), Is.EqualTo("first.takedown"));
            s.Foe = 8f;
            Assert.That(Pick(s, "first.light", "first.guard", "first.dodge", "first.heavy", "first.lock"), Is.Not.EqualTo("first.takedown"), "not in the middle of a fight");
        }

        [Test]
        public void NothingIsTaughtInACarExceptTheCalmThings()
        {
            FirstStepsSight s = Fight(4f);
            s.OnFoot = false;
            s.Power = s.Eye = s.Cover = s.Shooter = true;
            s.Health = 0.3f;
            Assert.That(Pick(s), Is.Empty);
        }

        [Test]
        public void AFirstSessionTeachesEverythingWithRoomBetweenTheCards()
        {
            HashSet<string> known = new HashSet<string>();
            List<float> times = new List<float>();
            float last = -99f;
            // Twenty minutes: a fight of a minute, then two quiet ones, with every kind of foe and every trouble in turn. In a
            // gunfight one foe charges now and then and stands right in front of the gun.
            for (float t = 0f; t < 1200f; t += 0.25f)
            {
                int round = (int)(t / 180f);
                float inRound = t % 180f;
                bool fight = inRound > 20f && inRound < 100f;
                FirstStepsSight s = fight ? Fight(round % 2 == 0 ? 3f + inRound % 9f : inRound % 30f > 22f ? 3f : 22f) : Walk();
                s.Played = t;
                s.Mission = fight;
                s.Calm = fight ? 0f : inRound <= 20f ? 80f + inRound : inRound - 100f;
                s.Melee = round % 2 == 0;
                s.Gun = !s.Melee;
                s.Heat = s.Gun && inRound > 60f ? 0.8f : 0f;
                s.Health = inRound > 80f && fight ? 0.4f : 1f;
                s.Power = round > 1;
                s.Eye = round > 2;
                s.Cover = s.Shooter = s.Gun && fight;
                if (!fight && round > 0 && inRound > 150f) { s.Unaware = 9f; s.Mission = true; }
                if (!FirstStepsRules.Time(t - last, 99f, t)) continue;
                int pick = FirstStepsRules.Pick(s, known.Contains);
                if (pick < 0) continue;
                known.Add(FirstStepsRules.Lessons[pick].Id);
                times.Add(t);
                last = t;
            }
            for (int i = 1; i < times.Count; i++) Assert.That(times[i] - times[i - 1], Is.GreaterThanOrEqualTo(12f));
            Assert.That(times[0], Is.GreaterThanOrEqualTo(FirstStepsRules.Settle));
            List<string> missing = new List<string>();
            foreach (FirstLesson l in FirstStepsRules.Lessons) if (!known.Contains(l.Id)) missing.Add(l.Id);
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void SomebodyElsesCardGetsItsOwnQuiet()
        {
            Assert.That(FirstStepsRules.Time(20f, 1f, 60f), Is.False);
            Assert.That(FirstStepsRules.Time(20f, 4f, 60f), Is.True);
            Assert.That(FirstStepsRules.Time(11f, 99f, 60f), Is.False);
            Assert.That(FirstStepsRules.Time(99f, 99f, 2f), Is.False);
        }
    }
}
