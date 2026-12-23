using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The calm screen: what shows in which situation, and that nothing flickers.</summary>
    public sealed class LookCalmRulesTests
    {
        private static CalmFacts Quiet()
        {
            return new CalmFacts { Slim = true, HasPet = true, HasGadget = true };
        }

        private static float Want(CalmBlock b, CalmFacts f) { return CalmRules.Want(b, f); }

        [Test]
        public void ExploringShowsOnlyAFewQuietThings()
        {
            CalmFacts f = Quiet();
            Assert.AreEqual(CalmRules.Quiet, Want(CalmBlock.Health, f), "full health is small and quiet, never gone");
            Assert.AreEqual(0f, Want(CalmBlock.HealthBig, f));
            Assert.AreEqual(CalmRules.Quiet, Want(CalmBlock.WeaponLine, f), "the weapon is one quiet line");
            Assert.Greater(Want(CalmBlock.Compass, f), 0.5f);
            Assert.Greater(Want(CalmBlock.Pet, f), 0.5f);
            CalmBlock[] gone =
            {
                CalmBlock.Stamina, CalmBlock.Energy, CalmBlock.Tonics, CalmBlock.PowerLine, CalmBlock.Strains, CalmBlock.Wanted, CalmBlock.Money, CalmBlock.Weapon,
                CalmBlock.Resonance, CalmBlock.Map, CalmBlock.RouteHint, CalmBlock.PetDetail, CalmBlock.Ward, CalmBlock.Gadgets, CalmBlock.ArmIcon, CalmBlock.Score,
                CalmBlock.Lead, CalmBlock.Tracker, CalmBlock.Lumen, CalmBlock.Rewards, CalmBlock.SiteHint
            };
            foreach (CalmBlock b in gone) Assert.AreEqual(0f, Want(b, f), b + " has nothing to say while exploring");
        }

        [Test]
        public void AFightShowsWhatHelpsInOne()
        {
            foreach (bool siege in new[] { false, true })
            {
                CalmFacts f = Quiet();
                f.Fight = !siege;
                f.Siege = siege;
                CalmBlock[] on = { CalmBlock.Health, CalmBlock.HealthBig, CalmBlock.Stamina, CalmBlock.Energy, CalmBlock.Tonics, CalmBlock.Weapon, CalmBlock.PetDetail, CalmBlock.Ward, CalmBlock.Gadgets, CalmBlock.ArmIcon, CalmBlock.PowerLine, CalmBlock.Strains };
                foreach (CalmBlock b in on) Assert.AreEqual(1f, Want(b, f), b + " in a fight");
                CalmBlock[] off = { CalmBlock.WeaponLine, CalmBlock.Pet, CalmBlock.Money, CalmBlock.Lumen, CalmBlock.Rewards, CalmBlock.SiteHint, CalmBlock.Score, CalmBlock.Lead };
                foreach (CalmBlock b in off) Assert.AreEqual(0f, Want(b, f), b + " can wait until after the fight");
                Assert.Less(Want(CalmBlock.Compass, f), 0.5f, "the compass steps back");
            }
        }

        [Test]
        public void HurtShowsHealthTonicsAndAHurtPet()
        {
            CalmFacts f = Quiet();
            f.Health = 0.4f;
            Assert.AreEqual(1f, Want(CalmBlock.Health, f));
            Assert.AreEqual(1f, Want(CalmBlock.HealthBig, f));
            Assert.AreEqual(1f, Want(CalmBlock.Tonics, f));
            Assert.AreEqual(0f, Want(CalmBlock.Weapon, f), "being hurt does not bring the weapon card");
            f = Quiet();
            f.PetHealth = 0.3f;
            Assert.AreEqual(1f, Want(CalmBlock.PetDetail, f));
            Assert.AreEqual(0f, Want(CalmBlock.Pet, f), "the small card and the open one never show together");
            f.PetHealth = 1f;
            f.PetDown = true;
            Assert.AreEqual(1f, Want(CalmBlock.PetDetail, f));
        }

        [Test]
        public void DrivingShowsTheMapAndNoGadgets()
        {
            CalmFacts f = Quiet();
            f.Vehicle = true;
            f.Slim = false;
            f.Fight = true;
            Assert.AreEqual(1f, Want(CalmBlock.Map, f));
            Assert.AreEqual(0f, Want(CalmBlock.Compass, f), "map and compass share one place");
            Assert.AreEqual(0f, Want(CalmBlock.Gadgets, f));
            Assert.AreEqual(0f, Want(CalmBlock.Stamina, f));
            Assert.AreEqual(0f, Want(CalmBlock.Weapon, f), "a weapon only when it is aimed or fired from the car");
            f.Aiming = true;
            Assert.AreEqual(1f, Want(CalmBlock.Weapon, f));
        }

        [Test]
        public void FlyingShowsTheEnergyItUses()
        {
            CalmFacts f = Quiet();
            f.Flying = true;
            f.Energy = 0.7f;
            Assert.AreEqual(1f, Want(CalmBlock.Energy, f));
            Assert.AreEqual(0f, Want(CalmBlock.Weapon, f));
        }

        [Test]
        public void ASceneShowsNothingOfTheHud()
        {
            CalmFacts f = Quiet();
            f.Scene = true;
            f.Fight = true;
            f.Held = true;
            for (int i = 1; i < (int)CalmBlock.Count; i++)
                if ((CalmBlock)i != CalmBlock.Objective) Assert.AreEqual(0f, Want((CalmBlock)i, f), ((CalmBlock)i).ToString());
        }

        [Test]
        public void TheKeyBringsEverythingBack()
        {
            CalmFacts f = Quiet();
            f.Held = true;
            for (int i = 0; i < (int)CalmBlock.Count; i++)
            {
                CalmBlock b = (CalmBlock)i;
                // These share a place with the one that shows instead.
                if (b == CalmBlock.Map || b == CalmBlock.RouteHint || b == CalmBlock.WeaponLine || b == CalmBlock.Pet) continue;
                if (b == CalmBlock.Score) continue;
                Assert.AreEqual(1f, Want(b, f), b.ToString());
            }
            CalmFader fade = default(CalmFader);
            fade.Step(1f, 0.001f, true);
            Assert.AreEqual(1f, fade.Alpha, "at once, without a fade");
        }

        [Test]
        public void AChangeShowsForItsTimeAndThenGoes()
        {
            CalmFacts f = Quiet();
            foreach (CalmBlock b in new[] { CalmBlock.Money, CalmBlock.Lumen, CalmBlock.Lead, CalmBlock.Weapon, CalmBlock.Wanted, CalmBlock.PetDetail, CalmBlock.SiteHint })
            {
                f.Forget();
                f.Note(b);
                f.Tick(CalmRules.Keep(b) - 0.1f);
                Assert.AreEqual(1f, Want(b, f), b + " stays");
                f.Tick(0.2f);
                Assert.AreEqual(0f, Want(b, f), b + " goes");
            }
            Assert.AreEqual(4f, CalmRules.Keep(CalmBlock.Money));
            Assert.AreEqual(4f, CalmRules.Keep(CalmBlock.Lumen));
            Assert.AreEqual(8f, CalmRules.Keep(CalmBlock.Lead));
            Assert.AreEqual(6f, CalmRules.Keep(CalmBlock.Weapon));
        }

        [Test]
        public void TheFightForAFortKeepsItsLine()
        {
            CalmFacts f = Quiet();
            f.Fight = true;
            f.SiteBusy = true;
            Assert.AreEqual(1f, Want(CalmBlock.SiteHint, f));
        }

        [Test]
        public void GadgetsShowOnlyWhenThereIsOne()
        {
            CalmFacts f = Quiet();
            f.GadgetBusy = true;
            Assert.AreEqual(1f, Want(CalmBlock.Gadgets, f), "recharging");
            f.HasGadget = false;
            f.Fight = true;
            f.Held = true;
            Assert.AreEqual(0f, Want(CalmBlock.Gadgets, f), "empty circles help nobody");
        }

        [Test]
        public void EveryWishIsAShareAndTheWorldNeverFades()
        {
            for (int mask = 0; mask < 1 << 10; mask++)
            {
                CalmFacts f = new CalmFacts
                {
                    Held = (mask & 1) != 0, Scene = (mask & 2) != 0, Fight = (mask & 4) != 0, Vehicle = (mask & 8) != 0, Aiming = (mask & 16) != 0,
                    Slim = (mask & 32) != 0, HasPet = (mask & 64) != 0, HasGadget = (mask & 128) != 0, Siege = (mask & 256) != 0, Wanted = (mask & 512) != 0
                };
                for (int i = 0; i < (int)CalmBlock.Count; i++)
                {
                    float a = Want((CalmBlock)i, f);
                    Assert.IsTrue(a >= 0f && a <= 1f, (CalmBlock)i + " " + mask);
                }
                Assert.AreEqual(1f, Want(CalmBlock.World, f));
                Assert.IsTrue(Want(CalmBlock.Map, f) == 0f || Want(CalmBlock.Compass, f) == 0f, "map and compass share one place");
                Assert.IsTrue(Want(CalmBlock.Weapon, f) == 0f || Want(CalmBlock.WeaponLine, f) == 0f, "card and line share one place");
                Assert.IsTrue(Want(CalmBlock.Pet, f) == 0f || Want(CalmBlock.PetDetail, f) == 0f, "small and open card share one place");
            }
        }

        [Test]
        public void AFadeTakesAQuarterSecondAndNeverFlickers()
        {
            const float dt = 1f / 60f;
            CalmFader f = default(CalmFader);
            float t = 0f;
            while (f.Alpha < 1f && t < 2f) { f.Step(1f, dt, false); t += dt; }
            Assert.AreEqual(CalmRules.FadeSeconds, t, 0.03f);
            // The wish goes on and off every few frames: the block stays.
            for (int i = 0; i < 240; i++)
            {
                f.Step((i / 6) % 2 == 0 ? 0f : 1f, dt, false);
                Assert.AreEqual(1f, f.Alpha, "frame " + i);
            }
            t = 0f;
            while (f.Alpha > 0f && t < 3f) { f.Step(0f, dt, false); t += dt; }
            Assert.AreEqual(CalmRules.HoldSeconds + CalmRules.FadeSeconds, t, 0.05f);
        }

        [Test]
        public void ATapHidesAndAHoldShows()
        {
            CalmKey k = default(CalmKey);
            for (int i = 0; i < 6; i++) Assert.IsFalse(k.Step(true, 0.016f));
            Assert.IsFalse(k.Holding, "a tap does not flash the whole screen");
            Assert.IsTrue(k.Step(false, 0.016f), "let go early: a tap");
            Assert.IsFalse(k.Step(false, 0.016f), "only once");
            for (int i = 0; i < 40; i++) k.Step(true, 0.016f);
            Assert.IsTrue(k.Holding);
            Assert.IsFalse(k.Step(false, 0.016f), "let go late: no tap");
            Assert.IsFalse(k.Holding);
        }

        [Test]
        public void ATextIsBuiltAgainOnlyWhenItsNumberChanges()
        {
            CalmWord w = default(CalmWord);
            int built = 0;
            int[] numbers = { 0, 0, 0, 7, 7, 0, -3, -3 };
            foreach (int n in numbers)
            {
                if (w.New(n)) { built++; w.Text = n.ToString(); }
                Assert.AreEqual(n.ToString(), w.Text);
            }
            Assert.AreEqual(4, built, "0, 7, 0 and -3");
            Assert.AreNotEqual(CalmWord.Pair(3, 8), CalmWord.Pair(8, 3));
            Assert.AreNotEqual(CalmWord.Pair(0, -1), CalmWord.Pair(-1, 0));
        }

        [Test]
        public void QuietForgetsWhatGoesOnAndKeepsWhatThePlayerHas()
        {
            CalmFacts f = new CalmFacts { Slim = true, HasPet = true, HasGadget = true, Fight = true, Siege = true, Held = true, Scene = true, Pickup = true, Health = 0.2f, PetHealth = 0.1f };
            f.Note(CalmBlock.Money);
            f.Quiet();
            Assert.IsTrue(f.HasPet && f.HasGadget && f.Slim);
            Assert.IsFalse(f.Busy || f.Held || f.Scene || f.Pickup);
            Assert.AreEqual(0f, CalmRules.Want(CalmBlock.Money, f));
            Assert.AreEqual(CalmRules.Quiet, CalmRules.Want(CalmBlock.Health, f));
            Assert.AreEqual(0f, CalmRules.Want(CalmBlock.PetDetail, f));
        }
    }
}
