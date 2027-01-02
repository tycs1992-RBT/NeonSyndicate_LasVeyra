using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the recorded music: which piece belongs where, what a real fight is, how loud and how fast.</summary>
    public class TuneRulesTests
    {
        private static readonly TuneBook Full = TuneBook.Read(
            "d1|day\nd2|day\nn1|night\nn2|night,strip\ns1|strip\nw1|wilds\nw2|wilds,frost\nf1|frost\nv1|veil\nh1|home\nu1|underheart\n" +
            "a1|fight\na2|fight\na3|fight\nb1|fight_big\nc1|boss\nc2|boss\ne1|breach\nt1|title\nz1|victory\nz2|defeat\nr0|radio_0\nr3|radio_3\nq1|street_1");

        // ------------------------------------------------------------------ which piece

        [Test]
        public void EveryPlaceAndHourHasItsRole()
        {
            Assert.AreEqual("day", TuneRules.PlaceRole(false, false, false, false, false, false, 0f));
            Assert.AreEqual("day", TuneRules.PlaceRole(false, false, false, false, false, true, 0f), "the Strip by day is the city");
            Assert.AreEqual("night", TuneRules.PlaceRole(false, false, false, false, false, false, 1f));
            Assert.AreEqual("strip", TuneRules.PlaceRole(false, false, false, false, false, true, 1f));
            Assert.AreEqual("wilds", TuneRules.PlaceRole(false, false, false, false, true, false, 1f));
            Assert.AreEqual("frost", TuneRules.PlaceRole(false, false, false, true, true, false, 0f));
            Assert.AreEqual("home", TuneRules.PlaceRole(false, false, true, false, true, false, 0f));
            Assert.AreEqual("underheart", TuneRules.PlaceRole(false, true, true, false, false, false, 0f));
            Assert.AreEqual("veil", TuneRules.PlaceRole(true, true, true, true, true, true, 1f));
        }

        [Test]
        public void EveryRoleFindsAPieceOrSilence()
        {
            foreach (string role in TuneRole.All())
            {
                TuneTrack t = TuneRules.Pick(Full, role, "", null, 5, true);
                bool own = Full.Of(role).Count > 0;
                if (own) Assert.That(t != null && t.Is(role), Is.True, role + " plays its own piece");
                // The two acts of a Heartfall borrow the piece of a boss.
                else if (role == TuneRole.Pair || role == TuneRole.Titan) Assert.That(t != null && t.Is(TuneRole.Boss), Is.True, role + " borrows a boss piece");
                else Assert.That(t, Is.Null, role + " is silent");
            }
            // With only one calm and one fight piece in the table every place and every fight still finds something.
            TuneBook small = TuneBook.Read("a|day\nb|fight");
            foreach (string role in new[] { "day", "night", "strip", "wilds", "frost", "home" }) Assert.That(TuneRules.Pick(small, role, "", null, 5, false).File, Is.EqualTo("a"), role);
            foreach (string role in new[] { "fight", "fight_big", "boss", "breach", "pair", "titan" }) Assert.That(TuneRules.Pick(small, role, "", null, 5, true).File, Is.EqualTo("b"), role);
            foreach (string role in new[] { "title", "victory", "defeat", "end_mercy", "end_power", "radio_0", "street_0" }) Assert.That(TuneRules.Pick(small, role, "", null, 5, true), Is.Null, role);
            // A calm piece never stands in for a fight, nor the other way round.
            foreach (string role in new[] { "day", "night", "strip", "wilds", "frost", "veil", "home", "underheart" })
                foreach (string help in TuneRules.Chain(role)) Assert.That(help.StartsWith("fight") || help == "boss" || help == "breach", Is.False, role);
        }

        [Test]
        public void NoCalmPieceTwiceInARowAndEveryPieceComes()
        {
            foreach (string role in new[] { "day", "night", "strip", "wilds", "frost", "veil", "home", "underheart" })
            {
                string last = "";
                HashSet<string> heard = new HashSet<string>();
                for (int i = 0; i < 300; i++)
                {
                    TuneTrack t = TuneRules.Pick(Full, role, last, null, i, false);
                    if (t == null) { last = ""; continue; }
                    Assert.That(t.File, Is.Not.EqualTo(last), role);
                    last = t.File;
                    heard.Add(last);
                }
                foreach (TuneTrack t in Full.Of(role)) Assert.That(heard, Does.Contain(t.File), role);
            }
            TuneBook one = TuneBook.Read("a|veil");
            Assert.That(TuneRules.Pick(one, "veil", "a", null, 1, false), Is.Null, "the only piece has just been heard: silence");
            Assert.That(TuneRules.Pick(one, "veil", "", null, 1, false), Is.Not.Null);
        }

        [Test]
        public void AFightTakesAnotherPieceWhenThereIsOneAndNeverAMissingFile()
        {
            string last = "";
            for (int i = 0; i < 200; i++)
            {
                TuneTrack t = TuneRules.Pick(Full, "fight", last, null, i, true);
                Assert.That(t.File, Is.Not.EqualTo(last));
                Assert.That(t.Is("fight"), Is.True);
                last = t.File;
            }
            Assert.That(TuneRules.Pick(Full, "breach", "e1", null, 1, true).File, Is.EqualTo("e1"), "a breach keeps its own piece");
            HashSet<string> gone = new HashSet<string> { "a1", "a3" };
            for (int i = 0; i < 50; i++) Assert.That(TuneRules.Pick(Full, "fight", "", gone, i, true).File, Is.EqualTo("a2"));
            gone.Add("a2");
            Assert.That(TuneRules.Pick(Full, "fight", "", gone, 1, true).File, Is.EqualTo("b1"), "a big one helps out");
            foreach (TuneTrack t in Full.Tracks) gone.Add(t.File);
            foreach (string role in TuneRole.All()) Assert.That(TuneRules.Pick(Full, role, "", gone, 1, true), Is.Null, "without files: silence");
        }

        [Test]
        public void ABossComesBeforeABreachBeforeABigBattle()
        {
            Assert.AreEqual("boss", TuneRules.FightRole(true, true, true));
            Assert.AreEqual("breach", TuneRules.FightRole(false, true, true));
            Assert.AreEqual("fight_big", TuneRules.FightRole(false, false, true));
            Assert.AreEqual("fight", TuneRules.FightRole(false, false, false));
            TuneScene s = new TuneScene { Place = "day" };
            Assert.AreEqual("", TuneRules.LoudRole(s));
            Assert.AreEqual("fight", TuneRules.ReadyRole(s), "the fight piece stands ready while all is calm");
            s.BossNear = true;
            Assert.AreEqual("boss", TuneRules.ReadyRole(s));
            s.Fight = s.Boss = true;
            Assert.AreEqual("boss", TuneRules.LoudRole(s));
            Assert.AreEqual("victory", TuneRules.ReadyRole(s), "and the closing of a boss while he fights");
            s.Quiet = FootQuiet.Vehicle;
            Assert.AreEqual("", TuneRules.LoudRole(s));
            Assert.AreEqual("", TuneRules.ReadyRole(s));
            Assert.AreEqual("title", TuneRules.LoudRole(new TuneScene { Title = true, Quiet = FootQuiet.NotPlaying }));
        }

        // ------------------------------------------------------------------ when

        [Test]
        public void ItLeavesTheWordToEveryOtherMusic()
        {
            Assert.AreEqual(FootQuiet.None, TuneRules.Quiet(true, 0.5f, false, false, false, false));
            Assert.AreEqual(FootQuiet.NotPlaying, TuneRules.Quiet(false, 0.5f, false, false, false, false));
            Assert.AreEqual(FootQuiet.MusicOff, TuneRules.Quiet(true, 0f, false, false, false, true));
            Assert.AreEqual(FootQuiet.Vehicle, TuneRules.Quiet(true, 0.5f, true, false, false, true));
            Assert.AreEqual(FootQuiet.OtherMusic, TuneRules.Quiet(true, 0.5f, false, true, false, true));
            Assert.AreEqual(FootQuiet.StreetMusic, TuneRules.Quiet(true, 0.5f, false, false, true, false));
            Assert.AreEqual(FootQuiet.None, TuneRules.Quiet(true, 0.5f, false, false, true, true), "a fight in front of a club has its music");
            foreach (FootQuiet q in Enum.GetValues(typeof(FootQuiet))) Assert.IsNotEmpty(TuneRules.Words(q));
        }

        private static float SecondsUntilOn(int foes, bool strong, float most)
        {
            TuneFight f = new TuneFight();
            for (float t = 0f; t < most; t += 0.2f)
            {
                f.Step(foes, strong, 0.2f);
                if (f.On) return t + 0.2f;
            }
            return -1f;
        }

        [Test]
        public void AFightNeedsARealFight()
        {
            Assert.That(SecondsUntilOn(0, false, 60f), Is.EqualTo(-1f));
            Assert.That(SecondsUntilOn(2, false, 60f), Is.LessThanOrEqualTo(0.21f), "two enemies");
            Assert.That(SecondsUntilOn(1, true, 60f), Is.LessThanOrEqualTo(0.21f), "a strong one");
            Assert.That(SecondsUntilOn(1, false, 60f), Is.InRange(TuneRules.FightLasts, TuneRules.FightLasts + 0.6f), "one plain enemy only when it lasts");
            // Scuffles of three seconds with pauses never bring the fight music, however many there are.
            TuneFight f = new TuneFight();
            for (int k = 0; k < 20; k++)
            {
                for (float t = 0f; t < 3f; t += 0.2f) { f.Step(1, false, 0.2f); Assert.That(f.On, Is.False); }
                for (float t = 0f; t < 6f; t += 0.2f) { f.Step(0, false, 0.2f); Assert.That(f.On, Is.False); }
            }
        }

        [Test]
        public void TheFightStaysAWhileAfterTheLastEnemyAndNotLonger()
        {
            TuneFight f = new TuneFight();
            f.Step(3, false, 0.2f);
            float t = 0f;
            while (f.On && t < 60f) { f.Step(0, false, 0.2f); t += 0.2f; }
            Assert.That(t, Is.InRange(TuneRules.FightLinger - 0.1f, TuneRules.FightLinger + 0.5f));
            // One plain enemy who comes within that time holds it; it does not start the count again.
            f.Step(3, false, 0.2f);
            for (int k = 0; k < 40; k++)
            {
                for (float s = 0f; s < 4f; s += 0.2f) f.Step(0, false, 0.2f);
                Assert.That(f.On, Is.True);
                f.Step(1, false, 0.2f);
            }
            f.Reset();
            Assert.That(f.On, Is.False);
        }

        [Test]
        public void AClosingNeedsABossABreachOrAMission()
        {
            Assert.IsFalse(TuneRules.Closes(false, false, false, false), "a common fight just ends");
            Assert.IsTrue(TuneRules.Closes(true, false, false, true));
            Assert.IsTrue(TuneRules.Closes(false, true, false, false));
            Assert.IsTrue(TuneRules.Closes(false, false, true, false));
            Assert.IsFalse(TuneRules.Closes(false, false, true, true), "not into a fight that goes on");
        }

        [Test]
        public void OnlyWhatWasReallyWonHasAClosing()
        {
            TuneWins w = new TuneWins();
            Assert.IsFalse(w.Step(false, false, 3, true, 5, false), "the first look only learns how things stand");
            Assert.IsFalse(w.Step(true, false, 3, true, 5, true));
            Assert.IsTrue(w.Step(false, true, 3, true, 5, true), "the boss lies there dead");
            Assert.IsFalse(w.Step(false, true, 3, true, 5, false), "and that counts once");
            // He runs away, and the boss is taken out of the world.
            Assert.IsFalse(w.Step(true, false, 3, true, 5, true));
            Assert.IsFalse(w.Step(false, false, 3, true, 5, true));
            Assert.IsFalse(w.Step(false, true, 3, true, 5, false), "a body he only finds later is not his victory");
            // He goes down in the fight; meanwhile everything may change.
            Assert.IsFalse(w.Step(true, false, 3, false, 5, true));
            w.Forget();
            Assert.IsFalse(w.Step(false, true, 4, true, 6, false));
            Assert.IsTrue(w.Step(false, false, 5, true, 6, true), "a breach closes");
            Assert.IsFalse(w.Step(false, false, 5, false, 7, true), "a mission inside a fight that goes on");
            Assert.IsTrue(w.Step(false, false, 5, false, 8, false), "a mission");
            Assert.IsTrue(w.Step(false, false, 5, true, 8, false), "the arena is won");
            // Another save, loaded without the title between: more missions and more breaches, no victory.
            w.Forget();
            Assert.IsFalse(w.Step(false, false, 40, true, 12, false));
        }

        [Test]
        public void TheLoudestMusicianAtHisEarsHasTheWord()
        {
            // The places of the Strip: a player at 0.62 heard up to 30 m, a club at 0.55 (shut) or 0.9 (open) up to 38 m, 15 m apart.
            System.Func<float, float> player = d => TuneRules.AtEar(0.62f, d, 2.5f, 30f, false);
            System.Func<float, float> shut = d => TuneRules.AtEar(0.55f, d, 3f, 38f, true), open = d => TuneRules.AtEar(0.9f, d, 3f, 38f, true);
            Assert.IsTrue(TuneRules.TakesWord(player(4f), shut(15f)), "in front of the player he is heard, not the club");
            Assert.IsFalse(TuneRules.TakesWord(shut(15f), player(4f)));
            Assert.IsTrue(TuneRules.TakesWord(open(2f), player(15f)), "the club when its door opens");
            Assert.IsFalse(TuneRules.TakesWord(player(15f), shut(2f)), "and nobody takes it back while he stands there");
            Assert.IsFalse(TuneRules.TakesWord(0f, 0f));
            Assert.AreEqual(0f, player(31f));
            for (float d = 0f; d < 45f; d += 0.5f)
                Assert.IsFalse(TuneRules.TakesWord(player(d), shut(d)) && TuneRules.TakesWord(shut(d), player(d)), "never both at once");
        }

        [Test]
        public void TheWorldHasTheWordBetweenTwoPieces()
        {
            float low = 999f, high = 0f;
            for (int i = 0; i < 60; i++)
            {
                float b = TuneRules.Breath(TuneEnd.Played, i);
                Assert.That(b, Is.InRange(90f, 200f));
                low = Mathf.Min(low, b);
                high = Mathf.Max(high, b);
                Assert.That(TuneRules.Breath(TuneEnd.Fight, i), Is.GreaterThanOrEqualTo(60f), "after a fight it does not start again at once");
                Assert.That(TuneRules.Breath(TuneEnd.First, i), Is.LessThan(10f));
            }
            Assert.Less(low, 110f);
            Assert.Greater(high, 180f);
        }

        [Test]
        public void TheHourCutsNothingShortButAnotherLandDoes()
        {
            Assert.IsFalse(TuneRules.MustLeave("day", "night"));
            Assert.IsFalse(TuneRules.MustLeave("strip", "day"));
            Assert.IsTrue(TuneRules.MustLeave("day", "wilds"));
            Assert.IsTrue(TuneRules.MustLeave("wilds", "frost"));
            Assert.IsTrue(TuneRules.MustLeave("night", "veil"));
            Assert.IsFalse(TuneRules.MustLeave("home", "home"));
        }

        // ------------------------------------------------------------------ how loud, how fast

        [Test]
        public void TheOrderOfLoudnessHolds()
        {
            Assert.AreEqual(0.45f, TuneRules.Level("day"), 0.001f);
            foreach (string calm in new[] { "day", "night", "strip", "wilds", "frost", "veil", "home", "underheart" }) Assert.AreEqual(TuneRules.CalmLevel, TuneRules.Level(calm), 0.001f, calm);
            Assert.Greater(TuneRules.Level("fight"), TuneRules.Level("day") * 1.4f);
            foreach (string big in new[] { "fight_big", "boss", "breach" }) Assert.Greater(TuneRules.Level(big), TuneRules.Level("fight"), big);
            foreach (string role in TuneRole.All()) Assert.LessOrEqual(TuneRules.Level(role), 0.85f, "blows and words stay above the music");
        }

        [Test]
        public void AFightIsInWithinAMomentAndOutSlowly()
        {
            // The enemies are counted five times a second, so the count, the fade and one frame together stay under 0.8 s.
            Assert.LessOrEqual(TuneRules.FightIn + 0.2f, 0.8f);
            Assert.AreEqual(5f, TuneRules.FightLinger);
            Assert.AreEqual(4f, TuneRules.FightOut);
            Assert.AreEqual(90f, TuneRules.ResumeSeconds);
            Assert.AreEqual(2, TuneRules.MostOpen);
        }

        [Test]
        public void CrossingKeepsTheSamePower()
        {
            for (int i = 0; i <= 20; i++)
            {
                float a = TuneRules.Curve(1f - i / 20f), b = TuneRules.Curve(i / 20f);
                Assert.AreEqual(1f, a * a + b * b, 0.0005f, "no hole and no bump at " + i);
            }
            Assert.AreEqual(0f, TuneRules.Curve(-1f), 0.0001f);
            Assert.AreEqual(1f, TuneRules.Curve(2f), 0.0001f);
        }

        [Test]
        public void WhereAPieceEndsCrossesAndCloses()
        {
            TuneTrack t = new TuneTrack { Start = 2f, End = 10f };
            Assert.AreEqual(110f, TuneRules.StopAt(t, 120f), 0.001f);
            Assert.AreEqual(2.5f, TuneRules.CrossOf(t, 120f), 0.001f);
            Assert.AreEqual(104f, TuneRules.CloseFrom(t, 120f), 0.001f, "the last six seconds");
            TuneTrack sting = new TuneTrack();
            Assert.AreEqual(0f, TuneRules.CloseFrom(sting, 4f), 0.001f, "a short one is heard whole");
            Assert.AreEqual(1f, TuneRules.CrossOf(sting, 4f), 0.001f);
            // A line that skips more than there is never asks for a second outside the file.
            TuneTrack wrong = new TuneTrack { Start = 50f, End = 100f };
            Assert.That(TuneRules.StopAt(wrong, 30f), Is.InRange(0f, 30f));
            Assert.That(TuneRules.CloseFrom(wrong, 30f), Is.InRange(0f, 30f));
        }

        [Test]
        public void SpeechPushesTheMusicDownBeforeTheFirstWordIsOut()
        {
            float d = 1f;
            for (int i = 0; i < 15; i++) d = TuneRules.Duck(d, TuneRules.SpeechShare, 0.02f);
            Assert.AreEqual(TuneRules.SpeechShare, d, 0.001f);
            for (int i = 0; i < 20; i++) d = TuneRules.Duck(d, 1f, 0.02f);
            Assert.Less(d, 0.8f, "and it comes back slowly");
        }

        [Test]
        public void AFightPieceIsRememberedForAWhile()
        {
            TuneMemory m = new TuneMemory();
            m.Leave("a", 47f, 100f);
            Assert.AreEqual(47f, m.From("a", 0f, 150f));
            Assert.IsTrue(m.Fresh("a", 189f));
            Assert.IsFalse(m.Fresh("a", 191f));
            Assert.AreEqual(3f, m.From("a", 3f, 191f), "too long ago: from its beginning");
            Assert.AreEqual(0f, m.From("b", 0f, 150f));
            Assert.IsFalse(m.Fresh("", 0f));
        }
    }
}
