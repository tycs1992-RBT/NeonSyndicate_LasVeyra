using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The Echoes: who they are, how hard they hit, what each of them picks, and the small rules of the team.</summary>
    public sealed class EchoRulesTests
    {
        private const int All = (1 << 9) - 1;

        [Test]
        public void ThreeEchoesWithTheirOwnFamilyBodyPetAndLines()
        {
            Assert.AreEqual("Ashka", EchoRules.Name(0));
            Assert.AreEqual(WarFamily.Ember, EchoRules.Family(0));
            Assert.AreEqual(WarFamily.Storm, EchoRules.Family(1));
            Assert.AreEqual(WarFamily.Void, EchoRules.Family(2));
            Assert.AreEqual("echo_virel", EchoRules.File(1));
            Assert.AreEqual(BondIds.AshWarden, EchoRules.Form(0));
            Assert.AreEqual(BondIds.NeonJackal, EchoRules.Form(2));
            Assert.AreEqual(BondIds.StormSkimmer, EchoRules.Pet(1));
            Assert.AreEqual(BondIds.VioletWyvern, EchoRules.Pet(2));
            for (int i = 0; i < EchoRules.Count; i++)
                for (int n = 0; n < 2; n++)
                    Assert.IsFalse(string.IsNullOrEmpty(EchoRules.Line(i, n)), "line " + n + " of " + EchoRules.Name(i));
            Assert.AreNotEqual(EchoRules.Line(0, 0), EchoRules.Line(0, 1));
            Assert.AreEqual(EchoRules.Name(2), EchoRules.Name(7), "a number past the last one is the last Echo, never a crash");
        }

        [Test]
        public void HealthIsABitMoreThanTheHerosAndHealsOnlyAfterSixQuietSeconds()
        {
            Assert.AreEqual(520f, EchoRules.Health(400f), 0.01f);
            Assert.AreEqual(300f, EchoRules.Heal(300f, 520f, 5.9f, 1f), 0.001f, "not yet");
            Assert.AreEqual(305.2f, EchoRules.Heal(300f, 520f, 6f, 1f), 0.001f, "one hundredth of the full health a second");
            Assert.AreEqual(520f, EchoRules.Heal(519f, 520f, 20f, 1f), 0.001f, "never over full");
            Assert.AreEqual(0f, EchoRules.Heal(0f, 520f, 20f, 1f), 0.001f, "nobody heals from nothing");
        }

        [Test]
        public void ABlowThatComesNearIsDodgedSixTimesOfTen()
        {
            GRand r = new GRand(61724);
            int n = 0;
            for (int i = 0; i < 2000; i++) if (EchoRules.Dodges(r)) n++;
            Assert.That(n, Is.InRange(1100, 1300));
            GRand a = new GRand(5), b = new GRand(5);
            for (int i = 0; i < 50; i++) Assert.AreEqual(EchoRules.Dodges(a), EchoRules.Dodges(b), "the same seed rolls the same");
            Assert.IsFalse(EchoRules.Dodges(null));
        }

        [Test]
        public void AnEchoDoesAboutFourTenthsOfTheHero()
        {
            // Own hands on one enemy, over the wait of the move, and the pet's blow every three and a half seconds on top.
            float pet = EchoRules.PetDamage / 3.5f;
            float ashka = EchoRules.Damage(EchoMove.Slam) / EchoRules.Wait(EchoMove.Slam) + pet;
            float virel = 3f * EchoRules.Damage(EchoMove.Volley) / EchoRules.Wait(EchoMove.Volley) + pet;
            float onn = EchoRules.Damage(EchoMove.Palm) / EchoRules.Wait(EchoMove.Palm) + pet;
            Assert.That(ashka, Is.InRange(20f, 30f));
            Assert.That(virel, Is.InRange(20f, 30f));
            Assert.That(onn, Is.InRange(20f, 30f));
            for (EchoMove m = EchoMove.Slam; m <= EchoMove.Dodge; m++)
            {
                Assert.Greater(EchoRules.Seconds(m), 0f, m + " takes time");
                Assert.GreaterOrEqual(EchoRules.Wait(m), EchoRules.Seconds(m), m + " never runs twice at once");
                Assert.That(EchoRules.LandsAt(m), Is.InRange(0.2f, 1f));
            }
        }

        [Test]
        public void AgainstTheGreatOnesAnEchoIsWorthMostOfAFighter()
        {
            // The Titan grows by about three quarters with every fighter, so an Echo has to bring that.
            float more = HeartfallRules.Titan(1, 2, 1f, 0) / HeartfallRules.Titan(1, 1, 1f, 0) - 1f;
            float hero = 90f, echo = 24f * 0.8f * EchoRules.Worth(HeartAct.Titan);
            Assert.Greater(echo, hero * more * 0.8f, "with an Echo the Titan does not take much longer");
            Assert.Less(echo, hero, "but he himself stays the one who breaks it");
            Assert.AreEqual(1f, EchoRules.Worth(HeartAct.Storm), 0.001f, "the crowd is beaten with plain blows");
        }

        [Test]
        public void AshkaSlamsWhatIsNearAndPoundsACrowd()
        {
            Assert.AreEqual(EchoMove.Slam, EchoRules.Choose(0, 2f, false, 1, false, All));
            Assert.AreEqual(EchoMove.Pound, EchoRules.Choose(0, 2f, false, 5, false, All));
            Assert.AreEqual(EchoMove.Slam, EchoRules.Choose(0, 2f, false, 5, false, All & ~EchoRules.Bit(EchoMove.Pound)), "the pound rests: she slams");
            Assert.AreEqual(EchoMove.None, EchoRules.Choose(0, 9f, false, 0, false, All), "she walks there first");
            Assert.AreEqual(EchoMove.Palm, EchoRules.Choose(0, 9f, true, 0, false, All), "a seal that hangs high gets her palm");
            Assert.AreEqual(EchoMove.None, EchoRules.Choose(0, 2f, false, 1, false, 0), "nothing is ready");
        }

        [Test]
        public void VirelShootsFromFarAndOnnSetsMarksOffAndPullsCrowds()
        {
            Assert.AreEqual(EchoMove.Lance, EchoRules.Choose(1, 18f, false, 0, false, All));
            Assert.AreEqual(EchoMove.Volley, EchoRules.Choose(1, 18f, false, 0, false, All & ~EchoRules.Bit(EchoMove.Lance)));
            Assert.AreEqual(EchoMove.Volley, EchoRules.Choose(1, 6f, false, 0, false, All), "near and low: the quick bolts");
            Assert.AreEqual(EchoMove.None, EchoRules.Choose(1, 40f, true, 0, false, All), "out of reach");
            Assert.AreEqual(EchoMove.SetOff, EchoRules.Choose(2, 10f, false, 6, true, All), "a mark of somebody else comes first");
            Assert.AreEqual(EchoMove.Pull, EchoRules.Choose(2, 10f, false, 4, false, All));
            Assert.AreEqual(EchoMove.Palm, EchoRules.Choose(2, 10f, false, 3, false, All));
            Assert.AreEqual(EchoMove.Palm, EchoRules.Choose(2, 20f, false, 9, false, All), "too far to pull");
        }

        [Test]
        public void EachWantsItsOwnKindOfEnemyAndTheNamedOneAlwaysWins()
        {
            Assert.Less(EchoRules.Score(0, 3f, 0f, false, false), EchoRules.Score(0, 6f, 0f, false, false), "Ashka: the nearest");
            Assert.Less(EchoRules.Score(0, 6f, 0f, false, false), EchoRules.Score(0, 3f, 12f, false, false), "Ashka: not the one in the air");
            Assert.Less(EchoRules.Score(1, 20f, 10f, false, false), EchoRules.Score(1, 4f, 0f, false, false), "Virel: the flyer");
            Assert.Less(EchoRules.Score(1, 18f, 0f, false, false), EchoRules.Score(1, 3f, 0f, false, false), "Virel: the far one");
            Assert.Less(EchoRules.Score(2, 15f, 0f, true, false), EchoRules.Score(2, 3f, 0f, false, false), "Onn: the marked one");
            for (int i = 0; i < EchoRules.Count; i++)
                Assert.Less(EchoRules.Score(i, 50f, 20f, false, true), EchoRules.Score(i, 1f, 0f, true, false), "the one the act names");
            Assert.Greater(EchoRules.Range(1, false), EchoRules.VolleyNear);
            Assert.Less(EchoRules.Range(1, false), EchoRules.VolleyFar);
            Assert.Less(EchoRules.Range(0, false), EchoRules.SlamReach);
        }

        [Test]
        public void FightersKeepTwoMetresApart()
        {
            Assert.AreEqual(Vector3.zero, EchoRules.Spread(new Vector3(3f, 0f, 0f), Vector3.zero));
            Vector3 step = EchoRules.Spread(new Vector3(0.5f, 4f, 0f), Vector3.zero);
            Assert.AreEqual(1.5f, step.x, 0.001f);
            Assert.AreEqual(0f, step.y, 0.001f, "height does not count");
            Assert.Greater(EchoRules.Spread(Vector3.zero, Vector3.zero).magnitude, 1f, "on the same spot one of them still steps away");
        }

        [Test]
        public void TheNearestWhoStandsHelpsTheFallen()
        {
            Vector3[] at = { new Vector3(2f, 0f, 0f), Vector3.zero, new Vector3(9f, 0f, 0f), new Vector3(5f, 0f, 0f) };
            bool[] may = { true, false, true, true };
            Assert.AreEqual(0, EchoRules.Helper(Vector3.zero, at, may, 4, 1));
            may[0] = false;
            Assert.AreEqual(3, EchoRules.Helper(Vector3.zero, at, may, 4, 1), "the hero fights elsewhere: the next one goes");
            may[2] = may[3] = false;
            Assert.AreEqual(-1, EchoRules.Helper(Vector3.zero, at, may, 4, 1));
            Assert.AreEqual(2f, EchoRules.HelpSeconds, 0.001f);
        }

        [Test]
        public void TheLinkHoldsFourSecondsOfFourteenAndCutsEachEnemyOnceInAWhile()
        {
            Assert.IsTrue(EchoRules.LinkDue(true, 0, 999f, true, false), "the act asks for a cut");
            Assert.IsTrue(EchoRules.LinkDue(false, 6, 999f, true, false), "a crowd stands between the two");
            Assert.IsFalse(EchoRules.LinkDue(false, 5, 999f, true, false));
            Assert.IsFalse(EchoRules.LinkDue(true, 9, 9.9f, true, false), "it rests ten seconds after its four");
            Assert.IsTrue(EchoRules.LinkDue(true, 0, 10f, true, false));
            Assert.IsFalse(EchoRules.LinkDue(true, 9, 999f, false, false), "no pet, no line");
            Assert.IsFalse(EchoRules.LinkDue(true, 9, 999f, true, true), "one line of the Echoes at a time");
            Assert.IsFalse(EchoRules.MayCut(1f, 1.79f));
            Assert.IsTrue(EchoRules.MayCut(1f, 1.8f));
            float along;
            Assert.AreEqual(1f, EchoRules.OffLine(Vector3.zero, new Vector3(10f, 0f, 0f), new Vector3(4f, 1f, 0f), out along), 0.001f);
            Assert.AreEqual(0.4f, along, 0.001f);
            Assert.AreEqual(5f, EchoRules.OffLine(Vector3.zero, new Vector3(10f, 0f, 0f), new Vector3(15f, 0f, 0f), out along), 0.001f, "past the end the end counts");
            // She stands so that the spot lies between her and her pet.
            Vector3 spot = new Vector3(0f, 0f, 10f), pet = new Vector3(0f, 0f, 4f), stand = EchoRules.CutStand(spot, pet, 5f);
            Assert.AreEqual(15f, stand.z, 0.001f);
            Assert.Less(EchoRules.OffLine(stand, pet, spot, out along), 0.01f);
        }

        [Test]
        public void OneVoiceInFortySecondsAndARingForTheOneWhoNeverStands()
        {
            Assert.IsFalse(EchoRules.MaySpeak(100f, 139f));
            Assert.IsTrue(EchoRules.MaySpeak(100f, 140f));
            Assert.IsTrue(EchoRules.MaySpeak(-999f, 0f));
            Vector3 c = new Vector3(3f, 1f, -2f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = EchoRules.Orbit(c, i * 0.8f, 18f);
                Assert.AreEqual(18f, (p - c).magnitude, 0.001f);
                Assert.AreEqual(c.y, p.y, 0.001f);
            }
            GRand r = new GRand(3);
            for (int i = 0; i < 40; i++) Assert.That(EchoRules.PetGap(r), Is.InRange(3f, 4f));
            Assert.LessOrEqual(EchoRules.ThinkGap, 1f / 6f + 1e-5f, "six thoughts a second at most means a gap of a sixth or more");
            Assert.GreaterOrEqual(EchoRules.ThinkGap, 1f / 6f - 1e-5f);
        }
    }
}
