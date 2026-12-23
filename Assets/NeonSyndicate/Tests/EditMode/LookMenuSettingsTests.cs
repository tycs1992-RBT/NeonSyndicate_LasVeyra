using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Controller chords, the high contrast colours, hit numbers, the red screen and the aim help steps (engine-free).</summary>
    public sealed class LookMenuSettingsTests
    {
        // ------------------------------------------------------------------ chords

        [Test]
        public void NewChordsClashWithNothing()
        {
            foreach (PadChord c in PadChords.New)
            {
                int same = 0;
                foreach (PadChord other in PadChords.New) if (c.Same(other)) same++;
                Assert.That(same, Is.EqualTo(1), c.Text);
                foreach (PadChord other in PadChords.Taken) Assert.That(c.Same(other), Is.False, c.Text);
                Assert.That(c.Hold == PadButton.LB || c.Hold == PadButton.LT, Is.True, "guard and aim do nothing by themselves");
                Assert.That(c.Press == PadButton.Select || c.Press == PadButton.Start, Is.True, "no attack, jump or tonic comes with it");
                if (c.Hold == PadButton.LT) Assert.That(c.Driving, Is.False, "LT is the brake");
            }
            Assert.That(Array.Exists(PadChords.Taken, t => t.Same(PadChords.Before)), Is.True, "a tap of the power wheel button, no button of its own");
        }

        [Test]
        public void TheHelpNamesTheRealButtons()
        {
            Dictionary<string, string> got = new Dictionary<string, string>();
            for (int i = 0; i < ControlsBook.Count; i++)
                foreach (ControlsRow r in ControlsBook.Section(i).Rows) got[r.Action] = ControlsBook.Text(r, true, t => t);
            Assert.That(got["Weapon wheel"], Is.EqualTo("Hold LB + Select"));
            Assert.That(got["Gear page"], Is.EqualTo("LB + Start"));
            Assert.That(got["Build page"], Is.EqualTo("LT + Start"));
            Assert.That(got["This help"], Is.EqualTo("LT + Select"));
            Assert.That(got["Power before"], Is.EqualTo("Tap LB + Left"));
        }

        [Test]
        public void AShortTapTakesThePowerBefore()
        {
            Assert.That(PadChords.IsTap(0.05f), Is.True);
            Assert.That(PadChords.IsTap(0.5f), Is.False, "a held wheel chooses what it points at");
            bool[] open = { true, false, true, true, false };
            Assert.That(PadChords.PowerBefore(open, 3), Is.EqualTo(2));
            Assert.That(PadChords.PowerBefore(open, 2), Is.EqualTo(0), "locked ones are skipped");
            Assert.That(PadChords.PowerBefore(open, 0), Is.EqualTo(3), "round the end");
            Assert.That(PadChords.PowerBefore(new[] { false, true }, 1), Is.EqualTo(1), "the only one stays");
            Assert.That(PadChords.PowerBefore(new bool[3], 2), Is.EqualTo(2));
            Assert.That(PadChords.PowerBefore(null, 2), Is.EqualTo(2));
        }

        [Test]
        public void TheStickPointsAtASlotAndTheMiddleKeepsIt()
        {
            Vector2 p = PadChords.Point(Vector2.zero, new Vector2(0.7f, 0f), 60f);
            Assert.That(p.x, Is.EqualTo(60f).Within(0.01f));
            Assert.That(PadChords.Point(p, new Vector2(0.1f, 0.2f), 60f), Is.EqualTo(p), "letting the stick go keeps the slot");
            Assert.That(p.magnitude, Is.GreaterThan(25f), "past the line where the wheel reads a direction");
        }

        // ------------------------------------------------------------------ colours

        // How eyes with red or green weakness see a colour (linear red, green, blue).
        private static readonly float[] Healthy = { 1f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f };
        private static readonly float[] RedWeak = { 0.152286f, 1.052583f, -0.204868f, 0.114503f, 0.786281f, 0.099216f, -0.003882f, -0.048116f, 1.051998f };
        private static readonly float[] GreenWeak = { 0.367322f, 0.860646f, -0.227968f, 0.280085f, 0.672501f, 0.047413f, -0.01182f, 0.04294f, 0.968881f };

        private static float Linear(float c) { return c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f); }
        private static float Root(float t) { return t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f; }

        private static Vector3 Lab(Color c, float[] eye)
        {
            float r = Linear(c.r), g = Linear(c.g), b = Linear(c.b);
            float x = Mathf.Clamp01(eye[0] * r + eye[1] * g + eye[2] * b), y = Mathf.Clamp01(eye[3] * r + eye[4] * g + eye[5] * b), z = Mathf.Clamp01(eye[6] * r + eye[7] * g + eye[8] * b);
            float fx = Root((0.4124f * x + 0.3576f * y + 0.1805f * z) / 0.95047f), fy = Root(0.2126f * x + 0.7152f * y + 0.0722f * z), fz = Root((0.0193f * x + 0.1192f * y + 0.9505f * z) / 1.08883f);
            return new Vector3(116f * fy - 16f, 500f * (fx - fy), 200f * (fy - fz));
        }

        /// <summary>The smallest distance between two colours of a list for these eyes. About 2 is just visible.</summary>
        private static float Closest(IList<Color> list, float[] eye)
        {
            float best = 999f;
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++) best = Mathf.Min(best, (Lab(list[i], eye) - Lab(list[j], eye)).magnitude);
            return best;
        }

        [Test]
        public void HighContrastColoursStayApartForEveryEye()
        {
            Color[] who = { MarkColors.EnemyMark, MarkColors.BossMark, MarkColors.FriendMark, MarkColors.PoliceMark };
            List<Color> loot = new List<Color>(), usual = new List<Color>();
            for (int i = 0; i < 6; i++) loot.Add(MarkColors.Loot((Rarity)i));
            for (int i = 0; i < 6; i++) usual.Add(GearSystem.RarityColor((Rarity)i));
            foreach (float[] eye in new[] { Healthy, RedWeak, GreenWeak })
            {
                Assert.That(Closest(who, eye), Is.GreaterThan(24f), "enemy, boss, friend, police");
                Assert.That(Closest(loot, eye), Is.GreaterThan(24f), "loot");
                Assert.That((Lab(MarkColors.EnemyMark, eye) - Lab(MarkColors.FriendMark, eye)).magnitude, Is.GreaterThan(80f), "enemy and friend");
            }
            Assert.That(Closest(usual, GreenWeak), Is.LessThan(5f), "the reason for the set: two usual loot colours look alike");
        }

        [Test]
        public void TheStandardSetChangesNothingAndTheOtherOneReachesEveryMark()
        {
            MarkColorSet was = Settings.MarkSet;
            Color red = new Color(1f, 0.2f, 0.2f, 0.5f), other = new Color(0.3f, 0.6f, 1f);
            try
            {
                Settings.MarkSet = MarkColorSet.Standard;
                Assert.That(MarkColors.Enemy(red), Is.EqualTo(red));
                Assert.That(MarkColors.Friend(red), Is.EqualTo(red));
                Assert.That(MarkColors.Boss(red), Is.EqualTo(red));
                Assert.That(MarkColors.Dot(BlipKind.Enemy, "B", red), Is.EqualTo(red));
                Assert.That(GearSystem.RarityColor(Rarity.Rare), Is.Not.EqualTo(MarkColors.Loot(Rarity.Rare)));
                Settings.MarkSet = MarkColorSet.HighContrast;
                Assert.That(MarkColors.Enemy(red).a, Is.EqualTo(0.5f), "fading marks still fade");
                Assert.That(MarkColors.Enemy(red).r, Is.EqualTo(MarkColors.EnemyMark.r));
                Assert.That(MarkColors.Dot(BlipKind.Enemy, "", red), Is.EqualTo(MarkColors.EnemyMark));
                Assert.That(MarkColors.Dot(BlipKind.Enemy, "C", red), Is.EqualTo(MarkColors.BossMark));
                Assert.That(MarkColors.Dot(BlipKind.Ally, "", red), Is.EqualTo(MarkColors.FriendMark));
                Assert.That(MarkColors.Dot(BlipKind.Police, "", red), Is.EqualTo(MarkColors.PoliceMark));
                Assert.That(MarkColors.Dot(BlipKind.Service, "W", other), Is.EqualTo(other), "shops keep their colour");
                foreach (Rarity r in (Rarity[])Enum.GetValues(typeof(Rarity))) Assert.That(GearSystem.RarityColor(r), Is.EqualTo(MarkColors.Loot(r)));
            }
            finally { Settings.MarkSet = was; }
        }

        [Test]
        public void ChestMarksFollowTheColourSet()
        {
            MarkColorSet was = Settings.MarkSet;
            try
            {
                Settings.MarkSet = MarkColorSet.Standard;
                Color usual = LootWorld.KindColor(LootChestKind.Vault);
                Settings.MarkSet = MarkColorSet.HighContrast;
                List<Color> chests = new List<Color> { LootWorld.KindColor(LootChestKind.Common), LootWorld.KindColor(LootChestKind.Sealed), LootWorld.KindColor(LootChestKind.Vault) };
                Assert.That(chests[2], Is.Not.EqualTo(usual), "the vault mark changes with the set");
                foreach (float[] eye in new[] { Healthy, RedWeak, GreenWeak }) Assert.That(Closest(chests, eye), Is.GreaterThan(24f), "common, sealed, vault");
            }
            finally { Settings.MarkSet = was; }
        }

        // ------------------------------------------------------------------ numbers and red screen

        [Test]
        public void HitNumbersFollowTheirSizeAndBrokenValuesAreRepaired()
        {
            Assert.That(SeeingRules.NumberSize(30, 1f), Is.EqualTo(30));
            Assert.That(SeeingRules.NumberSize(30, 1.5f), Is.EqualTo(45));
            Assert.That(SeeingRules.NumberSize(30, 9f), Is.EqualTo(54));
            Assert.That(SeeingRules.NumberScale(0f), Is.EqualTo(1f));
            Assert.That(SeeingRules.NumberScale(float.NaN), Is.EqualTo(1f));
            Assert.That(SeeingRules.NumberScale(0.1f), Is.EqualTo(SeeingRules.SmallestNumber));
        }

        [Test]
        public void EveryStepIsLessRedAndFullIsAsBefore()
        {
            for (float hit = 0f; hit <= 1f; hit += 0.1f)
                for (float low = 0f; low <= 0.85f; low += 0.17f)
                {
                    float little = SeeingRules.RedAlpha(HitRedLevel.Little, hit, low), medium = SeeingRules.RedAlpha(HitRedLevel.Medium, hit, low), full = SeeingRules.RedAlpha(HitRedLevel.Full, hit, low);
                    Assert.That(full, Is.EqualTo(Mathf.Max(hit * 0.8f, low * 0.7f)).Within(0.0001f));
                    Assert.That(little, Is.LessThanOrEqualTo(medium));
                    Assert.That(medium, Is.LessThanOrEqualTo(full));
                    if (full > 0.05f) Assert.That(little, Is.GreaterThan(0.02f), "low health still shows");
                }
            Assert.That(SeeingRules.RedAlpha(HitRedLevel.Medium, 1f, 0f), Is.LessThan(0.5f), "the hardest hit leaves the picture readable");
            Assert.That(SeeingRules.RedSpread(HitRedLevel.Little), Is.GreaterThan(SeeingRules.RedSpread(HitRedLevel.Medium)));
            Assert.That(SeeingRules.RedSpread(HitRedLevel.Full), Is.EqualTo(1f));
        }

        // ------------------------------------------------------------------ aim help

        [Test]
        public void NormalAimHelpStandsBetweenLightAndStrong()
        {
            CrystalBehavior b = CrystalBehavior.Shardwake;
            AimHelpLevel[] steps = { AimHelpLevel.Off, AimHelpLevel.Light, AimHelpLevel.Normal, AimHelpLevel.Strong };
            for (int i = 1; i < steps.Length; i++)
            {
                AimHelpLevel less = steps[i - 1], more = steps[i];
                Assert.That(AimHelpRules.Slow(more, b, true, 0.5f, 2f), Is.LessThan(AimHelpRules.Slow(less, b, true, 0.5f, 2f)), more + " slows more");
                Assert.That(AimHelpRules.Magnet(more, b, true), Is.GreaterThan(AimHelpRules.Magnet(less, b, true)));
                Assert.That(AimHelpRules.SnapCone(more, b), Is.GreaterThan(AimHelpRules.SnapCone(less, b)));
                Assert.That(AimHelpRules.Follow(more, b, true, 0.5f, 2f), Is.GreaterThan(AimHelpRules.Follow(less, b, true, 0.5f, 2f)));
                Assert.That(AimHelpRules.Next(less), Is.EqualTo(more));
                Assert.That(AimHelpRules.Level((int)more), Is.EqualTo(more), "a saved step comes back");
                Assert.That(AimHelpRules.Word(more), Is.Not.EqualTo(AimHelpRules.Word(less)));
            }
            Assert.That((int)AimHelpLevel.Strong, Is.EqualTo(2), "settings saved before keep their meaning");
        }
    }
}
