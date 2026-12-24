using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of loot gauntlets: what a seed gives, which traits fit which form, what level and rarity are worth, and that broken save records come out whole.</summary>
    public class LootGauntletTests
    {
        private const int Rarities = (int)Rarity.Mythic + 1;

        private static LootGauntletSave Shell(int uid, ArmKind form, params int[] traits)
        {
            LootGauntletSave s = new LootGauntletSave { Uid = uid, Seed = uid * 7, Form = (int)form, Rarity = (int)Rarity.Rare, Level = 5, Named = -1 };
            for (int i = 0; i < traits.Length; i++) s.Traits.Add(traits[i]);
            return s;
        }

        private static string Record(LootGauntletSave s)
        {
            return s.Seed + "/" + s.Form + "/" + s.Rarity + "/" + s.Level + "/" + s.Named + "/" + string.Join(",", s.Traits);
        }

        [Test]
        public void EveryRarityCarriesOneToThreeTraitsAndNeverFewerThanTheOneBelow()
        {
            int below = 1;
            for (int r = 0; r < Rarities; r++)
            {
                int n = LootGauntletRules.TraitsOf((Rarity)r);
                Assert.That(n, Is.InRange(1, 3), ((Rarity)r).ToString());
                Assert.GreaterOrEqual(n, below, ((Rarity)r).ToString());
                below = n;
            }
            Assert.AreEqual(1, LootGauntletRules.TraitsOf(Rarity.Common));
            Assert.AreEqual(3, LootGauntletRules.TraitsOf(Rarity.Mythic));
        }

        [Test]
        public void EveryShellHasTheRightNumberOfDifferentTraitsThatFitItsForm()
        {
            for (int form = 0; form < GauntletRules.Forms; form++)
                for (int r = 0; r < Rarities; r++)
                    for (int seed = 1; seed <= 150; seed++)
                    {
                        LootGauntletSave s = LootGauntletRules.Make(seed * 7919, (ArmKind)form, (Rarity)r, 10, false);
                        string what = GauntletRules.Names[form] + " " + (Rarity)r + " seed " + seed;
                        Assert.AreEqual(LootGauntletRules.TraitsOf((Rarity)r), s.Traits.Count, what);
                        Assert.AreEqual(s.Traits.Count, new HashSet<int>(s.Traits).Count, what + " has a trait twice");
                        for (int i = 0; i < s.Traits.Count; i++) Assert.IsTrue(LootGauntletRules.Fits(s.Traits[i], (ArmKind)form), what + " carries trait " + s.Traits[i]);
                        Assert.AreEqual(-1, s.Named, what);
                        Assert.AreEqual(form, s.Form, what);
                        Assert.AreEqual(r, s.Rarity, what);
                    }
        }

        [Test]
        public void TheSameSeedAlwaysGivesTheSameShell()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int seed = -20; seed < 80; seed++)
            {
                LootGauntletSave a = LootGauntletRules.Make(seed, ArmKind.EmberClaws, Rarity.Legendary, 12, false), b = LootGauntletRules.Make(seed, ArmKind.EmberClaws, Rarity.Legendary, 12, false);
                Assert.AreEqual(Record(a), Record(b));
                seen.Add(string.Join(",", a.Traits));
            }
            Assert.Greater(seen.Count, 60, "different seeds must give different traits");
        }

        [Test]
        public void EveryTraitAndEveryNamedOneCanBeFound()
        {
            bool[] trait = new bool[LootGauntletRules.Traits.Length];
            HashSet<string> named = new HashSet<string>();
            for (int form = 0; form < GauntletRules.Forms; form++)
            {
                for (int seed = 0; seed < 400; seed++)
                {
                    LootGauntletSave s = LootGauntletRules.Make(seed * 31 + 5, (ArmKind)form, Rarity.Rare, 1, false);
                    for (int i = 0; i < s.Traits.Count; i++) trait[s.Traits[i]] = true;
                }
                named.Add(LootGauntletRules.NameOf(LootGauntletRules.Make(form + 1, (ArmKind)form, Rarity.Common, 1, true)));
            }
            Assert.AreEqual(24, trait.Length);
            for (int i = 0; i < trait.Length; i++) Assert.IsTrue(trait[i], LootGauntletRules.Traits[i].Name + " is never found");
            Assert.AreEqual(12, LootGauntletRules.Named.Length);
            Assert.AreEqual(12, named.Count, "each form has a named one of its own");
        }

        [Test]
        public void EveryTraitHasAFormAndEveryFormHasEnoughTraitsForAMythicOne()
        {
            for (int t = 0; t < LootGauntletRules.Traits.Length; t++)
            {
                int forms = 0;
                for (int k = 0; k < GauntletRules.Forms; k++) if (LootGauntletRules.Fits(t, (ArmKind)k)) forms++;
                Assert.Greater(forms, 0, LootGauntletRules.Traits[t].Name);
            }
            for (int k = 0; k < GauntletRules.Forms; k++)
            {
                int traits = 0;
                for (int t = 0; t < LootGauntletRules.Traits.Length; t++) if (LootGauntletRules.Fits(t, (ArmKind)k)) traits++;
                Assert.GreaterOrEqual(traits, 10, GauntletRules.Names[k]);
            }
            Assert.IsFalse(LootGauntletRules.Fits(-1, ArmKind.Ember));
            Assert.IsFalse(LootGauntletRules.Fits(LootGauntletRules.Traits.Length, ArmKind.Ember));
        }

        [Test]
        public void TheTraitNumbersNeverMoveBecauseSavesKeepThem()
        {
            string[] order =
            {
                "Reaper", "Wide Arc", "Splinter", "Twin Mark", "Long Chain", "Overtone", "Quick Hands", "Drinker", "Riposte", "Slipstream", "Bulwark", "Titan Grip",
                "Pack Bond", "Tag Echo", "Molten Form", "Harvest", "Far Reach", "Hair Trigger", "Skyhook", "Juggernaut", "Wheelbreaker", "Leech", "Aftershock", "Tide Caller"
            };
            Assert.AreEqual(order.Length, LootGauntletRules.Traits.Length);
            for (int i = 0; i < order.Length; i++) Assert.AreEqual(order[i], LootGauntletRules.Traits[i].Name);
            // The numbers the fight asks for point at the names they are called after.
            Assert.AreEqual("Riposte", LootGauntletRules.Traits[LootGauntletRules.Riposte].Name);
            Assert.AreEqual("Aftershock", LootGauntletRules.Traits[LootGauntletRules.Aftershock].Name);
            Assert.AreEqual("Tide Caller", LootGauntletRules.Traits[LootGauntletRules.TideCaller].Name);
        }

        [Test]
        public void AMythicOneAlwaysCarriesATraitOfItsFamily()
        {
            int[][] own =
            {
                new[] { LootGauntletRules.Reaper, LootGauntletRules.Splinter, LootGauntletRules.MoltenForm, LootGauntletRules.Aftershock },
                new[] { LootGauntletRules.LongChain, LootGauntletRules.QuickHands, LootGauntletRules.HairTrigger, LootGauntletRules.Juggernaut },
                new[] { LootGauntletRules.TwinMark, LootGauntletRules.TitanGrip, LootGauntletRules.Leech, LootGauntletRules.TideCaller },
                new[] { LootGauntletRules.Overtone, LootGauntletRules.Drinker, LootGauntletRules.Riposte, LootGauntletRules.Slipstream }
            };
            for (int form = 0; form < GauntletRules.Forms; form++)
            {
                HashSet<int> firsts = new HashSet<int>();
                for (int seed = 0; seed < 200; seed++) firsts.Add(LootGauntletRules.Make(seed, (ArmKind)form, Rarity.Mythic, 1, false).Traits[0]);
                CollectionAssert.AreEquivalent(own[(int)GauntletRules.Family((ArmKind)form)], firsts, GauntletRules.Names[form]);
            }
        }

        [Test]
        public void ANamedOneIsLegendaryWithItsOwnNameAndTwoTraits()
        {
            for (int form = 0; form < GauntletRules.Forms; form++)
            {
                LootGauntletSave s = LootGauntletRules.Make(form * 101 + 3, (ArmKind)form, Rarity.Common, 8, true);
                Assert.AreEqual((int)Rarity.Legendary, s.Rarity, GauntletRules.Names[form]);
                Assert.AreEqual(form, s.Named, GauntletRules.Names[form]);
                Assert.AreEqual(2, s.Traits.Count, GauntletRules.Names[form]);
                Assert.AreEqual(LootGauntletRules.Named[form].Name, LootGauntletRules.NameOf(s));
            }
        }

        [Test]
        public void WorthGrowsWithLevelAndRarity()
        {
            Assert.AreEqual(1f, LootGauntletRules.Worth(null), 1e-6f, "a bare arm");
            LootGauntletSave plain = LootGauntletRules.Make(1, ArmKind.Storm, Rarity.Common, 1, false);
            Assert.AreEqual(1f, LootGauntletRules.Worth(plain), 1e-6f, "a common one of the first level");
            for (int r = 0; r < Rarities; r++)
            {
                float before = 0f;
                for (int level = 1; level <= LootGauntletRules.TopLevel; level++)
                {
                    float worth = LootGauntletRules.Worth(LootGauntletRules.Make(5, ArmKind.Storm, (Rarity)r, level, false));
                    if (level > 1) Assert.AreEqual(LootGauntletRules.PerLevel, worth - before, 1e-4f, (Rarity)r + " level " + level);
                    if (r > 0) Assert.Greater(worth, LootGauntletRules.Worth(LootGauntletRules.Make(5, ArmKind.Storm, (Rarity)(r - 1), level, false)), (Rarity)r + " level " + level);
                    before = worth;
                }
            }
            // The best shell there is must not make the rest of the fight pointless.
            Assert.Less(LootGauntletRules.Worth(LootGauntletRules.Make(5, ArmKind.Storm, Rarity.Mythic, LootGauntletRules.TopLevel, false)), 2.1f);
        }

        [Test]
        public void TheLevelOfADropStaysInItsRangeAndNeverFallsWithTheTier()
        {
            for (int player = 0; player <= 80; player += 5)
            {
                int before = 0;
                for (int tier = 0; tier <= 5; tier++)
                {
                    int level = LootGauntletRules.LevelFor(player, tier, 1);
                    Assert.That(level, Is.InRange(1, LootGauntletRules.TopLevel), "player " + player + " tier " + tier);
                    Assert.GreaterOrEqual(level, before, "player " + player + " tier " + tier);
                    before = level;
                }
            }
            Assert.AreEqual(LootGauntletRules.TopLevel, LootGauntletRules.Make(1, ArmKind.Void, Rarity.Epic, 999, false).Level);
            Assert.AreEqual(1, LootGauntletRules.Make(1, ArmKind.Void, Rarity.Epic, -4, false).Level);
        }

        [Test]
        public void ARecordThatIsNoShellIsThrownAway()
        {
            Assert.IsNull(LootGauntletRules.Fixed(null));
            Assert.IsNull(LootGauntletRules.Fixed(Shell(0, ArmKind.Ember, LootGauntletRules.Reaper)), "no number");
            Assert.IsNull(LootGauntletRules.Fixed(Shell(-3, ArmKind.Ember, LootGauntletRules.Reaper)), "a number below zero");
            LootGauntletSave wrong = Shell(4, ArmKind.Ember, LootGauntletRules.Reaper);
            wrong.Form = 12;
            Assert.IsNull(LootGauntletRules.Fixed(wrong), "a form that does not exist");
            wrong.Form = -1;
            Assert.IsNull(LootGauntletRules.Fixed(wrong), "a form that does not exist");
        }

        [Test]
        public void ABrokenRecordComesOutWhole()
        {
            // Bulwark does not fit the claws, 99 is no trait, Reaper stands there twice, and three is the most.
            LootGauntletSave s = Shell(9, ArmKind.EmberClaws, LootGauntletRules.Bulwark, 99, -5, LootGauntletRules.Reaper, LootGauntletRules.Reaper, LootGauntletRules.Skyhook, LootGauntletRules.Leech, LootGauntletRules.Harvest);
            s.Level = 900;
            s.Rarity = 77;
            s.Named = (int)ArmKind.Storm;
            s.Favorite = true;
            s.Seen = true;
            LootGauntletSave f = LootGauntletRules.Fixed(s);
            Assert.IsNotNull(f);
            Assert.AreEqual(9, f.Uid);
            Assert.AreEqual(s.Seed, f.Seed);
            Assert.AreEqual((int)ArmKind.EmberClaws, f.Form);
            Assert.AreEqual(LootGauntletRules.TopLevel, f.Level);
            Assert.AreEqual((int)Rarity.Mythic, f.Rarity);
            Assert.AreEqual(-1, f.Named, "the named one of another form");
            CollectionAssert.AreEqual(new[] { LootGauntletRules.Reaper, LootGauntletRules.Skyhook, LootGauntletRules.Leech }, f.Traits);
            Assert.IsTrue(f.Favorite);
            Assert.IsTrue(f.Seen);
            s.Level = -2;
            s.Rarity = -2;
            s.Traits = null;
            f = LootGauntletRules.Fixed(s);
            Assert.AreEqual(1, f.Level);
            Assert.AreEqual(0, f.Rarity);
            Assert.IsNotNull(f.Traits);
            Assert.AreEqual(0, f.Traits.Count);
        }

        [Test]
        public void AWholeRecordStaysAsItIs()
        {
            for (int form = 0; form < GauntletRules.Forms; form++)
                for (int n = 0; n < 40; n++)
                {
                    LootGauntletSave s = LootGauntletRules.Make(n * 17, (ArmKind)form, (Rarity)(n % Rarities), 1 + n, n % 8 == 0);
                    s.Uid = n + 1;
                    LootGauntletSave f = LootGauntletRules.Fixed(s);
                    Assert.AreEqual(Record(s), Record(f));
                    Assert.AreEqual(s.Uid, f.Uid);
                    Assert.AreNotSame(s.Traits, f.Traits, "the repaired one is a copy");
                }
        }

        [Test]
        public void TheBagNeverHoldsMoreThanItsLimitAndOldSavesHaveAnEmptyOne()
        {
            BattleSave save = new BattleSave();
            for (int i = 0; i < LootGauntletRules.MostInBag + 15; i++) save.Shells.Add(i % 10 == 3 ? null : Shell(i + 1, ArmKind.Glass, LootGauntletRules.Reaper));
            BattleSave whole = BattleSave.Fixed(save);
            Assert.AreEqual(LootGauntletRules.MostInBag, whole.Shells.Count);
            CollectionAssert.DoesNotContain(whole.Shells, null);
            Assert.AreEqual(12, whole.Worn.Length);

            BattleSave old = new BattleSave { Shells = null, Worn = null };
            whole = BattleSave.Fixed(old);
            Assert.IsNotNull(whole.Shells);
            Assert.AreEqual(0, whole.Shells.Count);
            Assert.AreEqual(12, whole.Worn.Length);
            for (int i = 0; i < 12; i++) Assert.AreEqual(0, whole.Worn[i]);
        }

        [Test]
        public void MostDropsAreForAFormHeKnows()
        {
            const int known = 1 << (int)ArmKind.Ember | 1 << (int)ArmKind.GlassBow;
            GRand r = new GRand(4711);
            int sealedOnes = 0;
            for (int i = 0; i < 4000; i++) if ((known >> (int)LootGauntletRules.FormFor(r, known) & 1) == 0) sealedOnes++;
            Assert.That(sealedOnes / 4000f, Is.InRange(LootGauntletRules.SealedShare - 0.04f, LootGauntletRules.SealedShare + 0.04f));

            bool[] met = new bool[GauntletRules.Forms];
            for (int i = 0; i < 2000; i++) met[(int)LootGauntletRules.FormFor(r, 0)] = true;
            for (int i = 0; i < met.Length; i++) Assert.IsTrue(met[i], "with no form known " + GauntletRules.Names[i] + " never drops");
            met = new bool[GauntletRules.Forms];
            for (int i = 0; i < 2000; i++) met[(int)LootGauntletRules.FormFor(r, 0xfff)] = true;
            for (int i = 0; i < met.Length; i++) Assert.IsTrue(met[i], "with all forms known " + GauntletRules.Names[i] + " never drops");
        }

        [Test]
        public void BreakingAndRaisingFollowRarityAndLevel()
        {
            int before = 0;
            for (int r = 0; r < Rarities; r++)
            {
                LootGauntletSave s = LootGauntletRules.Make(3, ArmKind.VoidHook, (Rarity)r, 1, false);
                Assert.Greater(LootGauntletRules.CrystalsFor(s), before, ((Rarity)r).ToString());
                before = LootGauntletRules.CrystalsFor(s);
                Assert.AreEqual(r >= (int)Rarity.Epic ? 1 : 0, LootGauntletRules.ChunksFor(s), ((Rarity)r).ToString());
            }
            before = 0;
            for (int level = 1; level <= LootGauntletRules.TopLevel; level++)
            {
                int cost = LootGauntletRules.RaiseCost(LootGauntletRules.Make(3, ArmKind.VoidHook, Rarity.Rare, level, false));
                Assert.Greater(cost, before, "level " + level);
                before = cost;
            }
            Assert.AreEqual(0, LootGauntletRules.CrystalsFor(null));
            Assert.AreEqual(0, LootGauntletRules.ChunksFor(null));
            Assert.AreEqual(0, LootGauntletRules.RaiseCost(null));
        }

        [Test]
        public void EveryNameAndSentenceIsPlainAndHasNoLongDash()
        {
            HashSet<string> names = new HashSet<string>(), words = new HashSet<string>();
            for (int i = 0; i < LootGauntletRules.Traits.Length; i++)
            {
                ShellTrait t = LootGauntletRules.Traits[i];
                Plain(t.Name);
                Plain(t.Word);
                Sentence(t.Line);
                Assert.IsTrue(names.Add(t.Name), t.Name + " is there twice");
                Assert.IsTrue(words.Add(t.Word), t.Word + " is there twice");
            }
            for (int i = 0; i < LootGauntletRules.Named.Length; i++)
            {
                NamedShell n = LootGauntletRules.Named[i];
                Plain(n.Name);
                Sentence(n.Rule);
                Sentence(n.Look);
                Assert.IsTrue(names.Add(n.Name), n.Name + " is there twice");
            }
            // Every shell has a name to show, with and without traits.
            for (int form = 0; form < GauntletRules.Forms; form++)
            {
                Plain(LootGauntletRules.NameOf(Shell(1, (ArmKind)form)));
                Plain(LootGauntletRules.NameOf(LootGauntletRules.Make(form, (ArmKind)form, Rarity.Epic, 1, false)));
            }
            Assert.AreEqual("Reaping Ember claws", LootGauntletRules.NameOf(Shell(1, ArmKind.EmberClaws, LootGauntletRules.Reaper)));
            Assert.AreEqual("", LootGauntletRules.NameOf(null));
        }

        /// <summary>Not empty, plain letters only (that leaves out the long dashes too), no blanks at the ends.</summary>
        private static void Plain(string s)
        {
            Assert.IsFalse(string.IsNullOrEmpty(s));
            Assert.AreEqual(s.Trim(), s);
            for (int i = 0; i < s.Length; i++) Assert.That((int)s[i], Is.InRange(32, 126), s);
        }

        private static void Sentence(string s)
        {
            Plain(s);
            StringAssert.EndsWith(".", s);
            Assert.LessOrEqual(s.Length, 120, s);
        }
    }
}
