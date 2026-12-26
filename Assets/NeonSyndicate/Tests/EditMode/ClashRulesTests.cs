using NUnit.Framework;

namespace NeonSyndicate.Tests.EditMode
{
    /// <summary>The three beats of a clash: timing wins it, mashing loses it, and it always ends.</summary>
    public class ClashRulesTests
    {
        private static readonly DifficultyLevel[] Levels = { DifficultyLevel.Story, DifficultyLevel.Balanced, DifficultyLevel.Veteran };

        /// <summary>Plays one clash in steps of a sixtieth: offsets[i] is when he presses beat i against its time (null = no press); every says he also presses every so many seconds.</summary>
        private static ClashScore Play(DifficultyLevel d, float lead, float?[] offsets, float every, out float seconds)
        {
            ClashScore s = ClashRules.Begin(lead);
            bool pressed = false;
            float t = 0f, window = ClashRules.Window(d), nextMash = ClashRules.Grace;
            const float dt = 1f / 60f;
            bool[] done = new bool[ClashRules.Beats];
            while (!ClashRules.Over(s, t) && t < 10f)
            {
                t += dt;
                bool press = false;
                if (every > 0f && t >= nextMash) { press = true; nextMash += every; }
                for (int i = 0; i < ClashRules.Beats; i++)
                {
                    if (done[i] || offsets == null || offsets[i] == null || t < ClashRules.BeatAt(i) + offsets[i].Value) continue;
                    done[i] = true;
                    press = true;
                }
                if (press && !pressed && t >= ClashRules.Grace && s.Beat < ClashRules.Beats)
                {
                    pressed = true;
                    ClashRules.Press(ref s, t, window);
                }
                ClashRules.Step(ref s, ref pressed, t, window);
            }
            seconds = t;
            return s;
        }

        [Test]
        public void TheNumbersOfThePage()
        {
            Assert.AreEqual(3, ClashRules.Beats);
            Assert.AreEqual(0.7f, ClashRules.BeatGap, 1e-5f);
            Assert.AreEqual(2.4f, ClashRules.Longest, 1e-5f);
            Assert.AreEqual(0.35f, ClashRules.GlintLead, 1e-5f);
            Assert.AreEqual(9f, ClashRules.Rest, 1e-5f);
            Assert.AreEqual(0.17f, ClashRules.Window(DifficultyLevel.Story), 1e-5f);
            Assert.AreEqual(0.13f, ClashRules.Window(DifficultyLevel.Balanced), 1e-5f);
            Assert.AreEqual(0.09f, ClashRules.Window(DifficultyLevel.Veteran), 1e-5f);
            Assert.AreEqual(0.30f, ClashRules.FistWindow(DifficultyLevel.Story), 1e-5f);
            Assert.AreEqual(0.22f, ClashRules.FistWindow(DifficultyLevel.Balanced), 1e-5f);
            Assert.AreEqual(0.15f, ClashRules.FistWindow(DifficultyLevel.Veteran), 1e-5f);
            Assert.AreEqual(8f, ClashRules.LostDamage(DifficultyLevel.Story), 1e-5f);
            Assert.AreEqual(3f, ClashRules.LostSlide, 1e-5f);
            Assert.AreEqual(30f, ClashRules.BeamAngle, 1e-5f);
            Assert.AreEqual(16f, ClashRules.BeamReach, 1e-5f);
            Assert.Less(ClashRules.BeatAt(2) + ClashRules.Window(DifficultyLevel.Story), ClashRules.Longest, "the third beat ends inside the clash");
        }

        [Test]
        public void ThreeGoodBeatsAreAGreatWinAndTwoWin()
        {
            foreach (DifficultyLevel d in Levels)
            {
                float t, edge = ClashRules.Window(d) - 0.03f;
                ClashScore all = Play(d, 0f, new float?[] { 0f, -edge, edge }, 0f, out t);
                Assert.AreEqual(3, all.Good, d.ToString());
                Assert.IsTrue(ClashRules.Won(all) && ClashRules.Great(all));
                Assert.LessOrEqual(t, ClashRules.Longest);
                ClashScore two = Play(d, 0f, new float?[] { 0f, null, 0f }, 0f, out t);
                Assert.AreEqual(2, two.Good);
                Assert.AreEqual(1, two.Missed);
                Assert.IsTrue(ClashRules.Won(two));
                Assert.IsFalse(ClashRules.Great(two));
                ClashScore one = Play(d, 0f, new float?[] { 0f, null, null }, 0f, out t);
                Assert.IsFalse(ClashRules.Won(one), "one good beat without a lead loses");
                Assert.LessOrEqual(t, ClashRules.Longest + 0.02f);
            }
        }

        [Test]
        public void APressOutsideTheWindowLosesTheBeat()
        {
            foreach (DifficultyLevel d in Levels)
            {
                float t, late = ClashRules.Window(d) + 0.04f;
                ClashScore s = Play(d, 0f, new float?[] { -late, -late, 0f }, 0f, out t);
                Assert.AreEqual(0, s.Good, "two wrong beats end it before the third");
                Assert.AreEqual(2, s.Wrong);
                Assert.IsFalse(ClashRules.Won(s));
                Assert.Less(s.Knot, 0f, "the knot went towards him");
            }
        }

        [Test]
        public void MashingLosesOnEveryDifficultyAtEverySpeed()
        {
            foreach (DifficultyLevel d in Levels)
                foreach (float every in new[] { 0.05f, 0.08f, 0.11f, 0.125f, 0.16f, 0.2f, 0.25f })
                    foreach (float lead in new[] { 0f, 0.4f })
                    {
                        float t;
                        ClashScore s = Play(d, lead, null, every, out t);
                        Assert.IsFalse(ClashRules.Won(s), d + " every " + every + " lead " + lead + ": good " + s.Good + " wrong " + s.Wrong);
                        Assert.LessOrEqual(t, ClashRules.Longest + 0.02f);
                    }
        }

        [Test]
        public void OnlyTheFirstPressOfABeatCounts()
        {
            ClashScore s = ClashRules.Begin(0f);
            bool pressed = false;
            float w = ClashRules.Window(DifficultyLevel.Balanced);
            Assert.AreEqual(ClashBeat.Wrong, ClashRules.Press(ref s, 0.3f, w));
            pressed = true;
            // The ring touches now, but this beat is spent: the test of the runner is "pressed", so no second press is judged.
            ClashRules.Step(ref s, ref pressed, 0.7f, w);
            Assert.IsTrue(pressed, "the beat stays closed until its own window is past");
            Assert.AreEqual(0, s.Beat);
            ClashRules.Step(ref s, ref pressed, 0.7f + w + 0.01f, w);
            Assert.IsFalse(pressed);
            Assert.AreEqual(1, s.Beat);
            Assert.AreEqual(1, s.Wrong);
            Assert.AreEqual(0, s.Missed, "a pressed beat is not also counted as missed");
        }

        [Test]
        public void ALeadForgivesOneBeatButNeverAMasher()
        {
            Assert.Greater(ClashRules.Lead(WarFamily.Void, WarFamily.Ember, 0f), 0f, "the family that beats the other leads");
            Assert.Less(ClashRules.Lead(WarFamily.Ember, WarFamily.Void, 0f), 0f);
            Assert.Greater(ClashRules.Lead(WarFamily.Ember, WarFamily.Ember, 1f), 0f, "a charged fist leads");
            float t;
            ClashScore led = Play(DifficultyLevel.Balanced, 0.2f, new float?[] { 0f, null, null }, 0f, out t);
            Assert.IsTrue(ClashRules.Won(led), "one good beat and a lead win");
            ClashScore wrong = Play(DifficultyLevel.Balanced, 0.2f, new float?[] { 0f, -0.4f, null }, 0f, out t);
            Assert.IsFalse(ClashRules.Won(wrong), "a wrong press takes the lead's gift away");
            ClashScore behind = Play(DifficultyLevel.Balanced, -0.2f, new float?[] { 0f, 0f, null }, 0f, out t);
            Assert.IsTrue(ClashRules.Won(behind), "two good beats win even against the stronger family");
            Assert.Greater(ClashRules.Begin(0.2f).Knot, 0f, "the knot starts nearer the enemy");
        }

        [Test]
        public void TheRingClosesOnTheBeatAndBeatInCountsDown()
        {
            ClashScore s = ClashRules.Begin(0f);
            Assert.AreEqual(0.7f, ClashRules.BeatIn(s, 0f), 1e-5f);
            Assert.AreEqual(-0.1f, ClashRules.BeatIn(s, 0.8f), 1e-5f);
            Assert.AreEqual(ClashRules.RingFar, ClashRules.Ring(0.7f), 1e-5f);
            Assert.AreEqual(ClashRules.RingNear, ClashRules.Ring(0f), 1e-5f);
            Assert.AreEqual(ClashRules.RingNear, ClashRules.Ring(-0.1f), 1e-5f, "it holds on the knot, it does not grow again");
            Assert.Greater(ClashRules.Ring(0.5f), ClashRules.Ring(0.2f));
            Assert.GreaterOrEqual(ClashRules.RingFar, 0.6f, "big enough to read from four metres");
            Assert.LessOrEqual(ClashRules.RingFar, 0.9f, "and never taller than the screen at that distance");
            s.Beat = ClashRules.Beats;
            Assert.AreEqual(99f, ClashRules.BeatIn(s, 1f), 1e-5f);
        }

        [Test]
        public void AFistMeetsABlowRoundItsGlint()
        {
            foreach (DifficultyLevel d in Levels)
            {
                float w = ClashRules.FistWindow(d);
                Assert.IsTrue(ClashRules.FistMeets(ClashRules.GlintLead, d), "at the glint");
                Assert.IsTrue(ClashRules.FistMeets(ClashRules.GlintLead + w - 0.01f, d), "just inside, before the glint");
                Assert.IsFalse(ClashRules.FistMeets(ClashRules.GlintLead + w + 0.01f, d), "too early");
                Assert.IsFalse(ClashRules.FistMeets(0f, d), "the blow has landed");
                Assert.IsFalse(ClashRules.FistMeets(-0.1f, d));
                float lands = ClashRules.GlintLead + w + 0.5f, middle = ClashRules.FistMiddle(lands, d);
                Assert.IsTrue(ClashRules.FistMeets(lands - middle, d), "the middle the test player aims at lies inside the window");
                Assert.AreEqual(99f, ClashRules.FistMiddle(0.01f, d), 1e-5f, "over");
            }
            Assert.Greater(ClashRules.FistWindow(DifficultyLevel.Story), ClashRules.FistWindow(DifficultyLevel.Veteran));
        }

        [Test]
        public void RestAndBeams()
        {
            Assert.IsFalse(ClashRules.Rested(8.9f, false));
            Assert.IsTrue(ClashRules.Rested(9f, false));
            Assert.IsTrue(ClashRules.Rested(0f, true), "bosses and captains may always");
            Assert.IsTrue(ClashRules.BeamsMeet(29f, 10f, 15.9f));
            Assert.IsFalse(ClashRules.BeamsMeet(31f, 10f, 10f));
            Assert.IsFalse(ClashRules.BeamsMeet(10f, 31f, 10f));
            Assert.IsFalse(ClashRules.BeamsMeet(10f, 10f, 16.5f));
            Assert.Greater(ClashRules.BeamAnswer(DifficultyLevel.Story), 0.8f, "on Story a caster answers often");
        }
    }
}
