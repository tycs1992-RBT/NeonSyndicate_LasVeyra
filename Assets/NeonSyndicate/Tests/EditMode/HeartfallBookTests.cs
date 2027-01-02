using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The book and the numbers of a Heartfall: nothing can be skipped, nothing gets stuck, more fighters mean more of everything.</summary>
    public class HeartfallBookTests
    {
        private static int Count(HeartfallBook b, HeartNews what)
        {
            int n = 0;
            HeartWord w;
            while (b.Hear(out w)) if (w.What == what) n++;
            return n;
        }

        private static void Run(HeartfallBook b, float seconds) { for (float t = 0f; t < seconds && b.Running; t += 0.1f) b.Tick(0.1f); }

        private static HeartfallBook To(HeartAct act, int fighters = 1, int tier = 1)
        {
            HeartfallBook b = new HeartfallBook(77, tier, fighters, 0, 1f);
            b.Begin();
            if (act == HeartAct.Fall) return b;
            for (int i = 0; i < 3; i++) while (b.Act == HeartAct.Fall && b.Seals[i] > 0f) b.SealStruck(i, 200f);
            if (act == HeartAct.Storm) return b;
            for (int n = 0; n < 4000 && b.Act == HeartAct.Storm; n++) { b.Tick(0.1f); b.WaveBeaten(); }
            if (act == HeartAct.Wardens) return b;
            for (int i = 0; i < b.Pairs; i++) { b.PairDown(i, 0); b.PairDown(i, 1); b.OneFell(i); }
            return b;
        }

        [Test]
        public void TheActsFollowEachOther()
        {
            Assert.AreEqual(HeartAct.Storm, To(HeartAct.Storm).Act);
            Assert.AreEqual(HeartAct.Wardens, To(HeartAct.Wardens).Act);
            for (int n = 1; n <= 4; n++) Assert.AreEqual(HeartAct.Titan, To(HeartAct.Titan, n).Act, "fighters " + n);
        }

        [Test]
        public void NobodyIsStuckBeforeTheWard()
        {
            HeartfallBook b = To(HeartAct.Fall);
            Run(b, HeartfallRules.FallSlow + HeartfallRules.FallThins + 2f);
            Assert.AreNotEqual(HeartAct.Fall, b.Act);
        }

        [Test]
        public void TheStormEndsEvenWhenNobodyFights()
        {
            HeartfallBook b = To(HeartAct.Storm);
            Run(b, 400f);
            Assert.AreEqual(HeartAct.Wardens, b.Act);
            Assert.Less(b.Took[(int)HeartAct.Storm], 330f);
        }

        [Test]
        public void ALostAnchorMakesTheTitanStrongerAndEndsNothing()
        {
            HeartfallBook b = To(HeartAct.Storm);
            for (int i = 0; i < 3; i++) for (int n = 0; n < 60 && b.Stands(i); n++) b.AnchorStruck(i, 500f);
            Assert.AreEqual(3, b.AnchorsLost);
            Assert.AreEqual(HeartAct.Storm, b.Act);
            Run(b, 20f);
            Assert.AreEqual(0, b.WaveAims);
            Assert.Greater(HeartfallRules.Titan(1, 1, 1f, 3), HeartfallRules.Titan(1, 1, 1f, 0) * 1.25f);
        }

        [Test]
        public void AnAnchorSingsWhenItWasLeftAloneAndAKeptSongStrikesTheHeart()
        {
            HeartfallBook b = To(HeartAct.Storm);
            Assert.IsFalse(b.Sing(0, 1));
            for (float t = 0f; t < HeartfallRules.ChargeSeconds + 1f; t += 0.1f) { b.Tick(0.1f); b.AnchorStruck(0, 1f); }
            Assert.Less(b.Charge[0], 0.1f, "a bitten anchor gathers nothing");
            b.AnchorStruck(1, 60f);
            float was = b.Anchors[1];
            Assert.IsTrue(b.Sing(0, 1));
            Assert.Greater(b.Anchors[1], was);
            Assert.IsFalse(b.Sing(0, 1));
            Assert.AreEqual(1, b.SongsKept);
        }

        [Test]
        public void AWaveTurnsToAnAnchorThatWasLeftInPeace()
        {
            HeartfallBook b = To(HeartAct.Storm);
            int first = b.WaveAims;
            b.TurnWave();
            Assert.AreEqual(first, b.WaveAims, "a wave that is only called does not turn");
            Run(b, HeartfallRules.WaveCall + 0.5f);
            b.TurnWave();
            Assert.AreNotEqual(first, b.WaveAims);
            Assert.AreEqual(1, Bits(b.WaveAims));
            int second = b.WaveAims;
            b.WaveBeaten();
            Run(b, HeartfallRules.WaveBreath + 0.5f);
            Assert.AreEqual(2, b.Wave);
            Assert.AreNotEqual(second, b.WaveAims, "the next wave comes from somewhere else");
            Assert.IsFalse(HeartfallRules.Turns(1));
            Assert.IsTrue(HeartfallRules.Turns(3));
            Assert.IsFalse(HeartfallRules.Turns(HeartfallRules.Waves), "the flood comes out of all mouths at once");
        }

        [Test]
        public void OnlyOneBeingWinsTheRaceInTime()
        {
            // Seconds the heart holds out against a second's work of fists and pet side by side (95), and of one being (140).
            float life = HeartfallRules.Titan(1, 1, 1f, 0) * HeartfallRules.Floor(2), clock = HeartfallRules.RaceSeconds + HeartfallRules.RaceBack;
            Assert.Greater(life / (95f * HeartfallRules.RaceAlone), clock, "fists alone are too slow");
            Assert.Less(life / (140f * HeartfallRules.RaceOne), HeartfallRules.RaceSeconds * 0.6f, "one being has time to dodge");
        }

        [Test]
        public void TwoFightersMeanTwoAnchorsAtOnce()
        {
            Assert.AreEqual(1, Bits(To(HeartAct.Storm).WaveAims));
            Assert.AreEqual(2, Bits(To(HeartAct.Storm, 2).WaveAims));
            Assert.AreEqual(3, To(HeartAct.Storm, 3).Pairs);
            Assert.IsTrue(HeartfallRules.TwinHeart(4));
            Assert.IsFalse(HeartfallRules.TwinHeart(3));
        }

        private static int Bits(int b) { int n = 0; while (b != 0) { n += b & 1; b >>= 1; } return n; }

        [Test]
        public void MoreFightersMeanMoreOfEverything()
        {
            for (int n = 2; n <= 4; n++)
            {
                Assert.Greater(HeartfallRules.Titan(1, n, 1f, 0), HeartfallRules.Titan(1, n - 1, 1f, 0));
                Assert.Greater(HeartfallRules.Bodies(2, n), HeartfallRules.Bodies(2, n - 1));
                Assert.Greater(HeartfallRules.Crystals(1, n), HeartfallRules.Crystals(1, n - 1));
                Assert.AreEqual(n, HeartfallRules.Threat(n));
                // Each of them has less to do alone than one fighter would: company helps.
                Assert.Less(HeartfallRules.Titan(1, n, 1f, 0) / n, HeartfallRules.Titan(1, 1, 1f, 0));
            }
        }

        [Test]
        public void EveryPairFallsToItsOwnAnswerOnly()
        {
            HeartfallBook b = To(HeartAct.Wardens);
            Assert.Less(b.PairWorth(0), 0.5f);
            Assert.IsFalse(b.AnswerPair(0, WardenAnswer.CutTheLine, 0));
            Assert.IsTrue(b.AnswerPair(0, WardenAnswer.PerfectGuard, 0));
            Assert.Greater(b.PairWorth(0), 1f);
            Run(b, HeartfallRules.OpenSeconds + 0.5f);
            Assert.Less(b.PairWorth(0), 0.5f);
            Assert.AreNotEqual(HeartfallBook.AnswerOf(0), HeartfallBook.AnswerOf(1));
        }

        [Test]
        public void ThePhasesOfTheTitanCannotBeBurnedAway()
        {
            HeartfallBook b = To(HeartAct.Titan);
            Run(b, HeartfallBook.RiseSeconds + 0.5f);
            Assert.AreEqual(1, b.Phase);
            for (int i = 0; i < 50; i++) b.TitanStruck(TitanPart.Heart, 1e7f, 0, true);
            Assert.AreEqual(1, b.Phase);
            Assert.GreaterOrEqual(b.Life01, 1f - HeartfallRules.MostBurst - 0.001f);
            // Strong blows all the time: it still takes its time.
            float from = b.Clock;
            for (int i = 0; i < 6000 && b.Phase == 1; i++) { b.Tick(0.1f); b.TitanStruck((TitanPart)(i % 4), 1e7f, 0, true); }
            Assert.AreEqual(2, b.Phase);
            Assert.Greater(b.Clock - from, 25f);
        }

        [Test]
        public void TheSecondPhaseNeedsTheLink()
        {
            HeartfallBook b = InPhase(2);
            for (int i = 0; i < 6000; i++) { b.Tick(0.1f); b.TitanStruck(TitanPart.Chest, 5000f, 0, false); b.TitanStruck(TitanPart.KneeL, 5000f, 0, false); }
            Assert.AreEqual(2, b.Phase, "without cutting the strings it never ends");
            for (int round = 0; round < 12 && b.Phase == 2; round++)
            {
                for (int i = 0; i < 8; i++) b.CutString(i, 0);
                for (int i = 0; i < 160 && b.Phase == 2; i++) { b.Tick(0.1f); b.TitanStruck(TitanPart.Chest, 400f, 0, false); b.TitanStruck(TitanPart.Heart, 400f, 0, false); }
            }
            Assert.AreEqual(3, b.Phase);
        }

        private static HeartfallBook InPhase(int phase, int fighters = 1)
        {
            HeartfallBook b = To(HeartAct.Titan, fighters);
            for (int i = 0; i < 60000 && b.Phase < phase; i++)
            {
                b.Tick(0.1f);
                if (b.Phase == 1) b.TitanStruck((TitanPart)(i % 4), 3000f, 0, false);
                else { b.CutString(i % 8, 0); b.TitanStruck(i % 2 == 0 ? TitanPart.Chest : TitanPart.Heart, 3000f, 0, false); }
            }
            for (int i = 0; i < 80 && b.Shift > 0f; i++) b.Tick(0.1f);
            return b;
        }

        [Test]
        public void TheRaceCostsSecondWindsAndThenTheBattle()
        {
            HeartfallBook b = InPhase(3);
            Assert.AreEqual(3, b.Winds);
            Run(b, HeartfallRules.RaceSeconds + 1f);
            Assert.AreEqual(2, b.Winds);
            Run(b, HeartfallRules.RaceSeconds * 3f);
            Assert.AreEqual(HeartAct.Lost, b.Act);
        }

        [Test]
        public void TheRaceCanBeWon()
        {
            HeartfallBook b = InPhase(3);
            float from = b.Clock;
            for (int i = 0; i < 3000 && b.Running; i++) { b.Tick(0.1f); b.TitanStruck(TitanPart.ShoulderL, b.TitanFull * 0.0005f, 0, false); }
            Assert.AreEqual(HeartAct.Won, b.Act);
            Assert.Greater(b.Clock - from, 30f);
        }

        [Test]
        public void FourFightersMustBreakBothHalves()
        {
            HeartfallBook b = InPhase(3, 4);
            for (int i = 0; i < 400 && b.Running; i++) { b.Tick(0.1f); b.TitanStruck(TitanPart.Heart, 9000f, 0, false); }
            Assert.AreEqual(HeartAct.Titan, b.Act);
            b.TitanStruck(TitanPart.Heart, 9000f, 2, false);
            Assert.AreEqual(HeartAct.Won, b.Act);
        }

        [Test]
        public void TheLastSecondWindIsNeverSpentOnAnEcho()
        {
            HeartfallBook b = To(HeartAct.Storm, 4);
            for (int i = 1; i < 4; i++) b.Who[i].Echo = true;
            Assert.IsTrue(b.Fell(1)); b.Kill(1);
            Assert.IsTrue(b.Fell(2)); b.Kill(2);
            Assert.AreEqual(1, b.Winds);
            Assert.IsFalse(b.Fell(3), "an Echo took the last Second Wind");
            Assert.AreEqual(FighterState.Out, b.Who[3].State);
            Assert.AreEqual(1, b.Winds);
            Assert.AreEqual(HeartAct.Storm, b.Act);
            Assert.IsTrue(b.Fell(0), "the last Second Wind is for the person");
            Assert.AreEqual(0, b.Winds);
        }

        [Test]
        public void AnEchoThatIsOutComesBackByItself()
        {
            HeartfallBook b = To(HeartAct.Titan, 4);
            for (int i = 1; i < 4; i++) b.Who[i].Echo = true;
            Run(b, 15f);   // the Titan has risen: its first phase has begun and brought everybody back
            while (b.Winds > 1) { b.Fell(0); b.Kill(0); }
            Assert.IsFalse(b.Fell(2));
            Assert.AreEqual(FighterState.Out, b.Who[2].State);
            Run(b, HeartfallRules.EchoOutSeconds - 1f);
            Assert.AreEqual(FighterState.Out, b.Who[2].State);
            Run(b, 2f);
            Assert.IsTrue(b.IsUp(2), "an Echo stayed out");
            Assert.AreEqual(1, b.Winds);
            Assert.AreEqual(HeartfallRules.RiseHealth, b.Who[2].Share, 0.001f);
        }

        [Test]
        public void AnEchoFeelsThePlainBlowInEveryAct()
        {
            foreach (HeartAct act in new[] { HeartAct.Fall, HeartAct.Storm, HeartAct.Wardens })
                Assert.AreEqual(1f, HeartfallRules.ActHarm(act) * HeartfallRules.EchoHurt(act), 0.001f, act.ToString());
            Assert.Less(HeartfallRules.ActHarm(HeartAct.Titan) * HeartfallRules.EchoHurt(HeartAct.Titan), 0.7f);
        }

        [Test]
        public void ASecondWindLiftsWhoeverBeatsAnEnemy()
        {
            HeartfallBook b = To(HeartAct.Storm);
            Assert.IsTrue(b.Fell(0));
            Assert.IsTrue(b.IsDown(0));
            Assert.AreEqual(2, b.Winds);
            Run(b, 4f);
            b.Kill(0);
            Assert.IsTrue(b.IsUp(0));
            b.Fell(0); b.Kill(0); b.Fell(0); b.Kill(0);
            Assert.AreEqual(0, b.Winds);
            Assert.IsFalse(b.Fell(0));
            Assert.AreEqual(HeartAct.Lost, b.Act);
        }

        [Test]
        public void WithoutAKillTheLonelyFighterLosesButNotAParty()
        {
            HeartfallBook alone = To(HeartAct.Storm);
            alone.Fell(0);
            Run(alone, HeartfallRules.DownSeconds + 1f);
            Assert.AreEqual(HeartAct.Lost, alone.Act);
            HeartfallBook two = To(HeartAct.Storm, 2);
            two.Fell(0);
            Run(two, HeartfallRules.DownSeconds + 1f);
            Assert.AreEqual(FighterState.Out, two.Who[0].State);
            Assert.AreEqual(HeartAct.Storm, two.Act);
            Run(two, 400f);
            Assert.IsTrue(two.IsUp(0), "the next act brings everybody back");
            two.Fell(1);
            Assert.IsTrue(two.Help(1, 0));
            Assert.IsTrue(two.IsUp(1));
        }

        [Test]
        public void AnEmptyPlaceNeverHoldsTheBattleUp()
        {
            HeartfallBook b = To(HeartAct.Storm, 2);
            b.Absent(1);
            Assert.IsFalse(b.IsUp(1));
            b.DebugAct(HeartAct.Wardens);
            Assert.IsFalse(b.IsUp(1), "nobody comes back to a place that nobody took");
            for (int i = 0; i < 4 && b.Running; i++)
            {
                b.Fell(0);
                for (float t = 0f; t < HeartfallRules.DownSeconds + 1f && b.Running; t += 0.1f) b.Tick(0.1f);
                if (i == 0) Assert.AreEqual(HeartAct.Lost, b.Act, "when he alone is out the battle is lost, whoever is missing");
            }
        }

        [Test]
        public void AHigherTierHitsHarderButIsNotALongerBattle()
        {
            for (int t = 2; t <= HeartfallRules.Tiers; t++)
            {
                Assert.Greater(HeartfallRules.Titan(t, 1, 1f, 0), HeartfallRules.Titan(t - 1, 1, 1f, 0));
                Assert.Greater(HeartfallRules.HarmScale(t), HeartfallRules.HarmScale(t - 1));
            }
            Assert.LessOrEqual(HeartfallRules.HealthScale(HeartfallRules.Tiers), 1.5f);
        }

        [Test]
        public void WhoIsOutComesBackWithTheNextWavePhaseOrFallenPair()
        {
            HeartfallBook b = new HeartfallBook(5, 1, 2, 1, 1f);
            b.Begin();
            b.DebugAct(HeartAct.Storm);
            Out(b, 0);
            Assert.AreEqual(1, b.Wave);
            for (int i = 0; i < 700 && b.Wave < 2; i++) b.Tick(0.1f);
            Assert.AreEqual(2, b.Wave);
            Assert.AreEqual(FighterState.Up, b.Who[0].State, "a new wave brings him back");
            b.DebugAct(HeartAct.Wardens);
            Out(b, 1);
            b.PairDown(0, 0);
            b.OneFell(0);
            Assert.AreEqual(FighterState.Up, b.Who[1].State, "a fallen pair brings them back");
            b.DebugAct(HeartAct.Titan);
            for (int i = 0; i < 200 && (b.Shift > 0f || b.Phase < 1); i++) b.Tick(0.1f);
            while (b.Winds > 0) { b.Fell(0); b.Kill(0); }
            Out(b, 0);
            b.DebugPhase();
            for (int i = 0; i < 100; i++) b.Tick(0.1f);
            Assert.AreEqual(2, b.Phase);
            Assert.AreEqual(FighterState.Up, b.Who[0].State, "a new phase brings him back");
        }

        private static void Out(HeartfallBook b, int f)
        {
            b.Fell(f);
            for (int i = 0; i < 90 && b.Who[f].State == FighterState.Down; i++) b.Tick(0.1f);
            Assert.AreEqual(FighterState.Out, b.Who[f].State);
        }

        [Test]
        public void BlowsOnTheTitanAreCountedForWhoStruckThem()
        {
            HeartfallBook b = new HeartfallBook(5, 1, 2, 1, 1f);
            b.Begin();
            b.DebugAct(HeartAct.Titan);
            for (int i = 0; i < 200 && (b.Shift > 0f || b.Phase < 1); i++) b.Tick(0.1f);
            float took = b.TitanStruck(TitanPart.CrownL, 100f, 1, false);
            Assert.Greater(took, 0f);
            Assert.AreEqual(took, b.Who[1].Dealt, 0.01f);
            Assert.AreEqual(0f, b.Who[0].Dealt);
        }

        [Test]
        public void TheBreathComesToWhoStandsNotToWhoLies()
        {
            HeartfallBook b = To(HeartAct.Storm);
            Count(b, HeartNews.Breath);
            b.Fell(0);
            Run(b, 3f);
            Assert.AreEqual(0, Count(b, HeartNews.Breath), "the first fall alone is no reason");
            b.Kill(0);
            b.Health(0, 0.12f);
            Run(b, HeartfallRules.LowSeconds - 1f);
            Assert.AreEqual(0, Count(b, HeartNews.Breath));
            Run(b, 2f);
            Assert.AreEqual(1, Count(b, HeartNews.Breath), "seconds on the edge bring it");
        }

        [Test]
        public void WardensThatAreNotBeatenWalkIntoTheShard()
        {
            HeartfallBook won = To(HeartAct.Titan), late = To(HeartAct.Wardens);
            Run(late, HeartfallRules.WardenSeconds + 1f);
            Assert.AreEqual(HeartAct.Titan, late.Act);
            Assert.AreEqual(late.Pairs, late.WardensLeft);
            Assert.AreEqual(won.TitanFull * (1f + HeartfallRules.WardenLeftHealth * late.Pairs), late.TitanFull, 1f);
        }

        [Test]
        public void TheLastHalfNeedsNobodyWhoIsNotThere()
        {
            HeartfallBook b = new HeartfallBook(5, 1, 4, 1, 1f);
            b.Begin();
            b.DebugAct(HeartAct.Titan);
            Run(b, 12f);
            b.DebugPhase();
            Run(b, 7f);
            b.DebugPhase();
            Run(b, 7f);
            Assert.AreEqual(3, b.Phase);
            Assert.AreEqual(0, b.Strings, "the strings are gone with their phase");
            while (b.Winds > 0) { b.Fell(0); b.Kill(0); }
            b.Fell(2);
            b.Fell(3);
            for (int i = 0; i < 4000 && b.Act == HeartAct.Titan; i++)
            {
                b.TitanStruck(TitanPart.Heart, 4000f, 0, true, true);
                b.Tick(0.1f);
            }
            Assert.AreEqual(HeartAct.Won, b.Act);
        }

        /// <summary>
        /// The rule for all code of the battle: it asks for its fighters, never for "the player". Only the door where the hero becomes a
        /// fighter, the beacon at home and the glass on his own hands may know him.
        /// </summary>
        [Test]
        public void TheBattleAsksForItsFightersNotForThePlayer()
        {
            string folder = Folder();
            if (folder == null) Assert.Ignore("the source is not here");
            string[] doors = { "HeartfallSystem.cs", "HeartfallSystem.Beacon.cs", "HeartGlass.cs" };
            foreach (string file in System.IO.Directory.GetFiles(folder, "*.cs"))
            {
                string name = System.IO.Path.GetFileName(file);
                if (System.Array.IndexOf(doors, name) >= 0) continue;
                Assert.IsFalse(System.IO.File.ReadAllText(file).Contains("Game.Player"), name + " asks for the player");
            }
        }

        private static string Folder([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        {
            string at = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here) ?? ".", "..", "..", "Scripts", "Runtime", "Gameplay", "Heartfall");
            return System.IO.Directory.Exists(at) ? at : null;
        }

        [Test]
        public void OneBreathWhenItIsNearlyLost()
        {
            HeartfallBook b = To(HeartAct.Storm);
            Count(b, HeartNews.Breath);
            b.Fell(0); b.Kill(0); b.Fell(0); b.Kill(0); b.Fell(0); b.Kill(0);
            b.Health(0, 0.1f);
            Run(b, 20f);
            Assert.AreEqual(1, Count(b, HeartNews.Breath));
            Assert.Greater(b.Press, 1.1f);
            HeartfallBook good = To(HeartAct.Storm);
            good.Health(0, 1f);
            Assert.Less(good.Press, 1f);
        }

        [Test]
        public void TwoGreatAttacksJoinWithinThreeSeconds()
        {
            Assert.IsTrue(HeartfallRules.Joins(10f, 10f));
            Assert.IsTrue(HeartfallRules.Joins(10f, 12.9f));
            Assert.IsFalse(HeartfallRules.Joins(10f, 13.2f));
            Assert.IsFalse(HeartfallRules.Joins(10f, 9f));
            Assert.IsFalse(HeartfallRules.Joins(0f, 1f), "nobody has begun yet");
        }

        [Test]
        public void TheSameSeedGivesTheSameBattle()
        {
            HeartfallBook a = To(HeartAct.Storm, 2), b = To(HeartAct.Storm, 2);
            for (int i = 0; i < 2000; i++) { a.Tick(0.1f); b.Tick(0.1f); Assert.AreEqual(a.WaveAims, b.WaveAims); }
            Assert.AreEqual(a.State(), b.State());
        }

        [Test]
        public void TheChestGrowsWithTierAndCompany()
        {
            Assert.IsTrue(HeartfallRules.Open(1, 0));
            Assert.IsFalse(HeartfallRules.Open(2, 0));
            Assert.IsTrue(HeartfallRules.Open(5, 4));
            for (int t = 1; t <= 5; t++) for (int n = 2; n <= 4; n++)
            {
                Assert.GreaterOrEqual(HeartfallRules.ChestRarity(t, n, 0.5f), HeartfallRules.ChestRarity(t, n - 1, 0.5f));
                if (t > 1) Assert.GreaterOrEqual(HeartfallRules.ChestRarity(t, n, 0.5f), HeartfallRules.ChestRarity(t - 1, n, 0.5f));
            }
        }
    }
}
