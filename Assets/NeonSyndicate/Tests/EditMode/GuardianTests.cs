using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests.EditMode
{
    /// <summary>The six guardians of the hidden places: how long a duel lasts, when the great attack comes, its sign, its answer, its hit, and the Well Warden's families.</summary>
    public sealed class GuardianTests
    {
        private static readonly DifficultyLevel[] Levels = { DifficultyLevel.Story, DifficultyLevel.Balanced, DifficultyLevel.Veteran };
        private static readonly WarFamily[] Families = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        [Test]
        public void SixWardensWithSixNamesAndSixPatterns()
        {
            HashSet<string> names = new HashSet<string>(), files = new HashSet<string>();
            HashSet<BossMove> moves = new HashSet<BossMove>();
            for (int i = 0; i < GuardianRules.Count; i++)
            {
                Assert.IsTrue(names.Add(GuardianRules.Name(i)));
                Assert.IsTrue(files.Add(GuardianRules.File(i)));
                Assert.IsTrue(moves.Add(GuardianRules.Move(i)), GuardianRules.Name(i));
                Assert.IsFalse(string.IsNullOrEmpty(GuardianRules.GreatName(i)));
                Assert.Greater(GuardianRules.Top(i), 2.4f);
            }
            Assert.AreEqual(BossMove.Walk, GuardianRules.Move((int)PlaceId.Kiln));
            Assert.AreEqual(BossMove.Fan, GuardianRules.Move((int)PlaceId.Choir));
            Assert.AreEqual(BossMove.CloseFar, GuardianRules.Move((int)PlaceId.Tide));
            Assert.AreEqual(BossMove.Cross, GuardianRules.Move((int)PlaceId.Cage));
            Assert.AreEqual(BossMove.Rain, GuardianRules.Move((int)PlaceId.Rime));
            Assert.AreEqual(BossMove.WideFan, GuardianRules.Move((int)PlaceId.Well));
            Assert.AreEqual(GuardianRules.Name(0), GuardianRules.Name(-3));
            Assert.AreEqual(GuardianRules.Name(5), GuardianRules.Name(99));
            Assert.AreEqual(1.3f, GuardianRules.RigTall * GuardianRules.BodyScale, 0.001f);
        }

        [Test]
        public void ADuelLastsEightySecondsOnStoryAndAHundredOnBalanced()
        {
            // A captain: 110 health times 7.5, "a champion a minute".
            Assert.AreEqual(13.75f, GuardianRules.HeroPace, 0.01f);
            Assert.AreEqual(1100f, GuardianRules.Health, 0.5f);
            Assert.AreEqual(80f, GuardianRules.Lasts(DifficultyLevel.Story), 0.5f);
            Assert.AreEqual(100f, GuardianRules.Lasts(DifficultyLevel.Balanced), 0.5f);
            Assert.Greater(GuardianRules.Lasts(DifficultyLevel.Veteran), 100f);
            Assert.Less(GuardianRules.Lasts(DifficultyLevel.Veteran), 125f);
            foreach (DifficultyLevel d in Levels)
            {
                Assert.LessOrEqual(GuardianRules.Taken(d), 1f);
                Assert.Greater(GuardianRules.Taken(d), 0.6f);
            }
        }

        [Test]
        public void EachThresholdFiresOnce()
        {
            // Health sinks in small steps: exactly two great attacks, at two thirds and at one third.
            int fired = 0;
            List<float> at = new List<float>();
            for (float share = 1f; share >= 0f; share -= 0.01f)
                if (GuardianRules.Fires(share, fired)) { fired++; at.Add(share); }
            Assert.AreEqual(2, fired);
            Assert.AreEqual(GuardianRules.FirstShare, at[0], 0.011f);
            Assert.AreEqual(GuardianRules.SecondShare, at[1], 0.011f);
            // Health healed back over a threshold does not bring the same attack again.
            Assert.IsFalse(GuardianRules.Fires(0.9f, 1));
            Assert.IsFalse(GuardianRules.Fires(0.5f, 1));
            Assert.IsTrue(GuardianRules.Fires(0.3f, 1));
            Assert.IsFalse(GuardianRules.Fires(0.01f, 2));
            // One huge hit from full to almost nothing: both still come, one after the other.
            Assert.IsTrue(GuardianRules.Fires(0.05f, 0));
            Assert.IsTrue(GuardianRules.Fires(0.05f, 1));
            Assert.IsFalse(GuardianRules.Fires(1f, 0));
        }

        [Test]
        public void TheSignShowsBetweenSevenAndNineTenths()
        {
            foreach (float windup in new[] { 0f, 0.5f, 0.85f, 1f, 1.45f, 3f })
            {
                Assert.GreaterOrEqual(GuardianRules.Sign(windup), GuardianRules.SignMin, "wind-up " + windup);
                Assert.LessOrEqual(GuardianRules.Sign(windup), GuardianRules.SignMax, "wind-up " + windup);
            }
            foreach (DifficultyLevel d in Levels)
            {
                float s = GuardianRules.Sign(CombatPressureRules.WindupScale(d));
                Assert.GreaterOrEqual(s, 0.7f);
                Assert.LessOrEqual(s, 0.9f);
            }
            Assert.GreaterOrEqual(GuardianRules.Sign(CombatPressureRules.WindupScale(DifficultyLevel.Story)), GuardianRules.Sign(CombatPressureRules.WindupScale(DifficultyLevel.Veteran)));
            Assert.LessOrEqual(GuardianRules.EntranceLasts, 3.5f);
        }

        [Test]
        public void EveryGreatAttackHasOneBestAnswerAndAnOpening()
        {
            for (int i = 0; i < GuardianRules.Count; i++)
                foreach (WarFamily f in Families)
                {
                    BattleAnswer a = GuardianRules.Best(i, f);
                    Assert.AreNotEqual(BattleAnswer.None, a, GuardianRules.Name(i));
                    Assert.GreaterOrEqual(GuardianRules.Opening(a), GuardianRules.OpenMin, GuardianRules.Name(i));
                    // Only the Well Warden asks something else when his family is another.
                    if (i != (int)PlaceId.Well) Assert.AreEqual(GuardianRules.Best(i, WarFamily.Ember), a);
                }
            HashSet<BattleAnswer> well = new HashSet<BattleAnswer>();
            foreach (WarFamily f in Families) well.Add(GuardianRules.Best((int)PlaceId.Well, f));
            Assert.AreEqual(4, well.Count);
            foreach (BattleAnswer a in new[] { BattleAnswer.None, BattleAnswer.Guard, BattleAnswer.Parry, BattleAnswer.Catch, BattleAnswer.Slip, BattleAnswer.Clash })
                Assert.GreaterOrEqual(GuardianRules.Opening(a), 1.5f);
        }

        [Test]
        public void OneStrikeNeverTakesThirtyPercentOnStory()
        {
            foreach (DifficultyLevel d in Levels)
                foreach (float health in new[] { 100f, 240f, 900f })
                    foreach (float weight in new[] { 0.1f, 0.8f, 1f, 1.1f, 5f })
                    {
                        float taken = CombatPressureRules.IncomingDamage(d);
                        float arrives = GuardianRules.Hit(health, d, taken, weight) * taken;
                        Assert.Greater(arrives, health * 0.1f);
                        Assert.Less(arrives, health * (d == DifficultyLevel.Story ? 0.25f : d == DifficultyLevel.Balanced ? 0.32f : 0.41f), d + " " + weight);
                        // Never above what the beasts of the world may take with one hit.
                        Assert.LessOrEqual(GuardianRules.Hit(health, d, taken, weight), CreatureBrainLogic.CapHit(100000f, health, (int)d, taken) + 0.01f);
                    }
        }

        [Test]
        public void ThePatternsFitTheSignAndLeaveAWayOut()
        {
            List<BossStrike> strikes = new List<BossStrike>();
            for (int i = 0; i < GuardianRules.Count; i++)
            {
                BossPatterns.Build(GuardianRules.Move(i), Vector3.zero, new Vector3(0f, 0f, 7f), 0.6f, 11 + i, 1f, strikes);
                Assert.Greater(strikes.Count, 0, GuardianRules.Name(i));
                Assert.LessOrEqual(strikes.Count, 32, GuardianRules.Name(i));
                float first = float.MaxValue;
                foreach (BossStrike s in strikes) first = Mathf.Min(first, s.Delay);
                // The first marks appear at once: the sign over his head and the first hit belong together.
                Assert.AreEqual(0f, first, 0.001f, GuardianRules.Name(i));
                // Somewhere within a roll and a few steps of the hero no strike of the first wave lands.
                bool free = false;
                for (int a = 0; a < 16 && !free; a++)
                    for (float r = 0f; r <= 5f && !free; r += 0.5f)
                    {
                        Vector3 p = new Vector3(Mathf.Sin(a * Mathf.PI / 8f) * r, 0f, 7f + Mathf.Cos(a * Mathf.PI / 8f) * r);
                        bool hit = false;
                        foreach (BossStrike s in strikes) if (s.Delay < 0.01f && s.Covers(p)) hit = true;
                        free = !hit;
                    }
                Assert.IsTrue(free, GuardianRules.Name(i));
            }
        }

        [Test]
        public void TheWellWardenNeverWearsAFamilyTwice()
        {
            for (int seed = 0; seed < 40; seed++)
                foreach (WarFamily heroA in Families)
                    foreach (WarFamily heroB in Families)
                    {
                        WarFamily first = GuardianRules.WellFirst(seed);
                        int used = 1 << (int)first;
                        WarFamily second = GuardianRules.WellNext(first, used, heroA);
                        used |= 1 << (int)second;
                        WarFamily third = GuardianRules.WellNext(second, used, heroB);
                        Assert.AreNotEqual(first, second);
                        Assert.AreNotEqual(second, third);
                        Assert.AreNotEqual(first, third);
                    }
            // He turns to the family that beats what the hero struck with, when he has not worn it yet.
            foreach (WarFamily hero in Families)
            {
                WarFamily better = GuardianRules.Beater(hero);
                Assert.AreEqual(hero, GauntletRules.Beats(better));
                foreach (WarFamily now in Families)
                    if (now != better) Assert.AreEqual(better, GuardianRules.WellNext(now, 0, hero));
            }
            HashSet<WarFamily> starts = new HashSet<WarFamily>();
            for (int seed = 0; seed < 8; seed++) starts.Add(GuardianRules.WellFirst(seed));
            Assert.AreEqual(4, starts.Count);
        }

        [Test]
        public void EveryFamilyHasACrew()
        {
            HashSet<int> crews = new HashSet<int>();
            foreach (WarFamily f in Families) Assert.IsTrue(crews.Add(GuardianRules.Crew(f)));
        }

        [Test]
        public void ClothesUnderTheDressAreNearBlack()
        {
            Appearance a = GuardianRules.Iron(Appearance.Random(new System.Random(5)));
            Color[] worn = { CharacterPaletteData.Albedo(a.ShirtRow, a.Shirt), CharacterPaletteData.Albedo(a.PantsRow, a.Pants), CharacterPaletteData.Albedo(a.ShoesRow, a.Shoes), CharacterPaletteData.Albedo(a.JacketRow, a.JacketColor) };
            for (int i = 0; i < worn.Length; i++) Assert.Less(Mathf.Max(worn[i].r, Mathf.Max(worn[i].g, worn[i].b)), 0.15f, "piece " + i);
            Assert.IsTrue(a.Headwear == Headwear.None || a.Headwear == Headwear.Helmet || a.Headwear == Headwear.PoliceCap);
        }
    }
}
