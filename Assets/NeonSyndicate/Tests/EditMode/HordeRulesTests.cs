using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The rules of the breaches: tiers and waves, who steps out among the swarm, what is paid, the streak, where a breach may
    /// open on the real city, the endless one, and what a damaged save turns into. Free of the engine; nothing here says how a
    /// breach looks or feels.
    /// </summary>
    public sealed class HordeRulesTests
    {
        // ================================================================== tiers and waves

        [Test]
        public void EveryTierIsBiggerAndTougherThanTheOneBefore()
        {
            for (int t = 1; t <= HordeRules.Tiers; t++)
            {
                HordeTier now = HordeRules.Tier(t);
                Assert.IsNotEmpty(now.Name);
                Assert.IsNotEmpty(now.Boss);
                Assert.That(now.Waves, Is.InRange(3, 6));
                Assert.Less(now.FirstWave, now.LastWave);
                Assert.LessOrEqual(now.AtOnce, SwarmMesh.Most);
                Assert.LessOrEqual(now.FullLeast, now.FullMost);
                Assert.LessOrEqual(now.FullMost, HordeRules.MostFull);
                if (t == 1) continue;
                HordeTier before = HordeRules.Tier(t - 1);
                Assert.GreaterOrEqual(now.Waves, before.Waves);
                Assert.Greater(now.LastWave, before.LastWave);
                Assert.Greater(now.Health, before.Health);
                Assert.Greater(now.Bite, before.Bite);
            }
            Assert.AreSame(HordeRules.Tier(1), HordeRules.Tier(-4), "a wrong number still gives a tier");
            Assert.AreSame(HordeRules.Tier(5), HordeRules.Tier(99));
        }

        [Test]
        public void WavesGrowFromTheFirstNumberToTheLast()
        {
            for (int t = 1; t <= HordeRules.Tiers; t++)
            {
                HordeTier d = HordeRules.Tier(t);
                Assert.AreEqual(d.FirstWave, HordeRules.Bodies(t, 1));
                Assert.AreEqual(d.LastWave, HordeRules.Bodies(t, d.Waves));
                for (int w = 2; w <= d.Waves; w++) Assert.Greater(HordeRules.Bodies(t, w), HordeRules.Bodies(t, w - 1));
            }
            // From the second tier on the crowd of the last wave is one of the forty to sixty the breaches are about.
            for (int t = 2; t <= HordeRules.Tiers; t++) Assert.GreaterOrEqual(HordeRules.AtOnce(t, HordeRules.Cap(0)), 40);
        }

        [Test]
        public void NoMoreSwarmersStandThanTheTierAndThePcAllow()
        {
            Assert.AreEqual(60, HordeRules.AtOnce(5, 60));
            Assert.AreEqual(40, HordeRules.AtOnce(5, 40), "a slow PC holds fewer");
            Assert.AreEqual(HordeRules.Tier(1).AtOnce, HordeRules.AtOnce(1, 60), "a small breach stays small");
            Assert.AreEqual(8, HordeRules.AtOnce(3, 0), "never an empty wave");
            Assert.LessOrEqual(HordeRules.AtOnce(5, 999), SwarmMesh.Most);
        }

        [Test]
        public void TheNextWaveDoesNotWaitForTheLastDuelButTheBossDoes()
        {
            Assert.IsFalse(HordeRules.WaveOver(0, 0f, true), "the swarm still runs");
            Assert.IsTrue(HordeRules.WaveOver(0, 0.02f, true));
            Assert.IsTrue(HordeRules.WaveOver(0, 0.02f, false));
            Assert.IsFalse(HordeRules.WaveOver(2, HordeRules.LullMost - 0.1f, true));
            Assert.IsTrue(HordeRules.WaveOver(2, HordeRules.LullMost, true), "the crowd comes over them");
            Assert.IsFalse(HordeRules.WaveOver(1, 60f, false), "the boss waits until the last one fell");
        }

        [Test]
        public void ASwarmerFallsToOneOrTwoLightHits()
        {
            for (int t = 1; t <= HordeRules.Tiers; t++)
            {
                float h = HordeRules.SwarmHealth(t, 100f, 1f);
                Assert.That(h, Is.InRange(50f, 150f), "tier " + t);
                Assert.AreEqual(h * 2f, HordeRules.SwarmHealth(t, 100f, 2f), 0.01f, "it grows with the city tier");
                Assert.AreEqual(h * HordeRules.BossWorth(t), HordeRules.BossHealth(t, 100f, 1f), 0.5f, "a boss is worth so many of them");
                Assert.That(HordeRules.BossWorth(t), Is.InRange(300f, 450f), "tier " + t + " falls too fast or never");
                if (t > 1) Assert.Greater(HordeRules.BossHealth(t, 100f, 1f), HordeRules.BossHealth(t - 1, 100f, 1f), "the next tier stands longer");
            }
            Assert.GreaterOrEqual(HordeRules.SwarmHealth(1, 0f, 0f), 1f);
        }

        [Test]
        public void TheFirstWaveBringsNoFullEnemyAndNoWaveMoreThanFour()
        {
            GRand r = new GRand(11);
            List<HordeFoe> foes = new List<HordeFoe>();
            for (int t = 1; t <= HordeRules.Tiers; t++)
            {
                HordeTier d = HordeRules.Tier(t);
                foes.Add(new HordeFoe());
                HordeRules.Foes(t, 1, r, foes);
                Assert.IsEmpty(foes, "the first wave of tier " + t + " is swarm only, and the list is cleared");
                for (int w = 2; w <= d.Waves; w++)
                    for (int k = 0; k < 40; k++)
                    {
                        HordeRules.Foes(t, w, r, foes);
                        Assert.That(foes.Count, Is.InRange(d.FullLeast, Mathf.Min(HordeRules.MostFull, d.FullMost)));
                        foreach (HordeFoe f in foes) Assert.That((int)f.Kind, Is.InRange(0, t == 1 ? 0 : t == 2 ? 1 : 3));
                    }
            }
        }

        [Test]
        public void ElitesComeFromTheThirdTierAndACaptainOnlyAtTheEndOfTheLast()
        {
            GRand r = new GRand(5);
            List<HordeFoe> foes = new List<HordeFoe>();
            for (int t = 1; t <= HordeRules.Tiers; t++)
                for (int w = 2; w <= HordeRules.Tier(t).Waves; w++)
                {
                    HordeRules.Foes(t, w, r, foes);
                    int elites = foes.FindAll(f => f.Rank == 1).Count, captains = foes.FindAll(f => f.Rank == 2).Count;
                    bool captain = t == 5 && w >= HordeRules.Tier(5).Waves - 1;
                    Assert.AreEqual(captain ? 1 : 0, captains, "tier " + t + " wave " + w);
                    Assert.AreEqual(t >= 3 && !captain ? 1 : 0, elites, "tier " + t + " wave " + w);
                }
        }

        [Test]
        public void MostSwarmersAreOfTheOwnFamilyAndTheRestOfTheOneItBeats()
        {
            GRand r = new GRand(77);
            for (int f = 0; f < 4; f++)
            {
                WarFamily own = (WarFamily)f, other = GauntletRules.Beats(own);
                int mine = 0;
                for (int i = 0; i < 2000; i++)
                {
                    int kind = HordeRules.KindFor(own, r);
                    if (kind == f) mine++;
                    else Assert.AreEqual((int)other, kind);
                }
                Assert.That(mine, Is.InRange(1300, 1500), own + " breach");
            }
        }

        [Test]
        public void TheCapGoesDownInLongFramesAndComesBackInShortOnes()
        {
            Assert.AreEqual(60, HordeRules.Cap(0));
            for (int s = 1; s < 5; s++) Assert.Less(HordeRules.Cap(s), HordeRules.Cap(s - 1));
            Assert.AreEqual(HordeRules.Cap(4), HordeRules.Cap(40));
            Assert.AreEqual(1, HordeRules.CapStep(0, 25f));
            Assert.AreEqual(2, HordeRules.CapStep(2, 18.5f), "between the two limits it stays, so it never swings");
            Assert.AreEqual(1, HordeRules.CapStep(2, 12f));
            Assert.AreEqual(0, HordeRules.CapStep(0, 8f));
            int step = 0;
            for (int i = 0; i < 20; i++) step = HordeRules.CapStep(step, 40f);
            Assert.GreaterOrEqual(HordeRules.Cap(step), 30, "even the slowest PC gets a crowd");
        }

        [Test]
        public void AWaveEndsByTimeButTheEndlessOneWantsHalfOfItBroken()
        {
            Assert.IsFalse(HordeRules.TimeEnds(false, 40, 40, HordeRules.WaveLongest - 1f));
            Assert.IsTrue(HordeRules.TimeEnds(false, 40, 40, HordeRules.WaveLongest));
            Assert.IsFalse(HordeRules.TimeEnds(true, 40, 40, HordeRules.WaveLongest), "standing still does not count waves");
            Assert.IsTrue(HordeRules.TimeEnds(true, 20, 40, HordeRules.WaveLongest));
            Assert.IsTrue(HordeRules.TimeEnds(true, 40, 40, 240f), "but it never hangs for good");
        }

        // ================================================================== what it pays

        [Test]
        public void TheStreakAddsFifteenPercentForEachBreachUpToFive()
        {
            Assert.AreEqual(1f, HordeRules.StreakCrystals(0), 1e-4f);
            Assert.AreEqual(1.45f, HordeRules.StreakCrystals(3), 1e-4f);
            Assert.AreEqual(1.75f, HordeRules.StreakCrystals(5), 1e-4f);
            Assert.AreEqual(1.75f, HordeRules.StreakCrystals(50), 1e-4f);
            Assert.AreEqual(9, HordeRules.WaveCrystals(3, true, 0));
            Assert.AreEqual(3, HordeRules.WaveCrystals(3, false, 0));
            Assert.AreEqual(50, HordeRules.BossCrystals(5, 0));
            Assert.Greater(HordeRules.BossCrystals(2, 4), HordeRules.BossCrystals(2, 0));
            Assert.AreEqual(1, HordeRules.ChestThings(2));
            Assert.AreEqual(2, HordeRules.ChestThings(3));
        }

        [Test]
        public void ChestsGetBetterWithTheTier()
        {
            Rarity[] least = { Rarity.Uncommon, Rarity.Rare, Rarity.Rare, Rarity.Epic, Rarity.Epic };
            Rarity[] most = { Rarity.Rare, Rarity.Epic, Rarity.Epic, Rarity.Legendary, Rarity.Mythic };
            GRand r = new GRand(3);
            float before = 0f;
            for (int t = 1; t <= HordeRules.Tiers; t++)
            {
                float sum = 0f;
                for (int i = 0; i < 4000; i++)
                {
                    Rarity got = HordeRules.ChestRarity(r, t, 0);
                    Assert.That(got, Is.InRange(least[t - 1], most[t - 1]), "tier " + t);
                    sum += (int)got;
                }
                Assert.Greater(sum, before, "tier " + t + " is better than the one before");
                before = sum;
            }
        }

        [Test]
        public void AStreakLiftsTheChestAndTheFifthInARowIsEpicAtLeast()
        {
            GRand a = new GRand(9), b = new GRand(9);
            float without = 0f, with = 0f;
            for (int i = 0; i < 4000; i++)
            {
                without += (int)HordeRules.ChestRarity(a, 1, 0);
                Rarity got = HordeRules.ChestRarity(b, 1, 4);
                with += (int)got;
                Assert.LessOrEqual(got, Rarity.Epic, "only one step up");
                Assert.GreaterOrEqual(HordeRules.ChestRarity(a, 1, 5), Rarity.Epic);
            }
            Assert.Greater(with, without);
        }

        [Test]
        public void ThreeGearPiecesInTenCarryATraitOnlyBreachesGive()
        {
            GRand r = new GRand(21);
            int none = 0;
            Dictionary<AffixType, int> found = new Dictionary<AffixType, int>();
            for (int i = 0; i < 6000; i++)
            {
                AffixType t = HordeRules.ChestTrait(r);
                if (t == AffixType.Count) none++;
                else
                {
                    int n;
                    found.TryGetValue(t, out n);
                    found[t] = n + 1;
                }
            }
            Assert.That(none, Is.InRange(4000, 4400));
            Assert.That(found.Keys, Is.EquivalentTo(new[] { AffixType.SwarmDamage, AffixType.CrystalFind, AffixType.ChainReach }));
            foreach (int n in found.Values) Assert.That(n, Is.InRange(450, 750));
        }

        // ================================================================== the endless breach

        [Test]
        public void TheEndlessBreachGrowsWithoutEnd()
        {
            Assert.AreEqual(44, HordeRules.EndlessBodies(1));
            Assert.AreEqual(116, HordeRules.EndlessBodies(10));
            Assert.Greater(HordeRules.EndlessBodies(40), HordeRules.EndlessBodies(39));
            Assert.AreEqual(1, HordeRules.EndlessTier(5));
            Assert.AreEqual(2, HordeRules.EndlessTier(6));
            Assert.AreEqual(HordeRules.Tiers, HordeRules.EndlessTier(500));
            int full = 0, bosses = 0;
            for (int w = 1; w <= 60; w++)
            {
                if (HordeRules.EndlessFull(w)) full++;
                if (HordeRules.EndlessBoss(w)) bosses++;
            }
            Assert.AreEqual(20, full, "every third wave");
            Assert.AreEqual(6, bosses, "every tenth wave");
            Assert.IsFalse(HordeRules.EndlessBoss(0));
            Assert.AreEqual(1, HordeRules.EndlessBossTier(10));
            Assert.AreEqual(5, HordeRules.EndlessBossTier(50));
            Assert.AreEqual(5, HordeRules.EndlessBossTier(120));
        }

        // ================================================================== which breach stands where

        [Test]
        public void EveryRegionHasANameAndTheOuterLandsAreHarder()
        {
            HashSet<string> names = new HashSet<string>();
            for (int i = 0; i < HordeRules.Regions; i++) Assert.IsTrue(names.Add(HordeRules.RegionName((HordeRegion)i)), "region " + i);
            Assert.AreEqual(1, HordeRules.TierAt(0f, 0f, 1), "around the first court a beginner can win");
            Assert.AreEqual(2, HordeRules.TierAt(0f, 0f, 4), "a strong player meets stronger ones");
            for (float x = -1500f; x <= 1500f; x += 150f)
                for (float z = -1500f; z <= 1500f; z += 150f)
                {
                    int t = HordeRules.TierAt(x, z, 1);
                    Assert.That(t, Is.InRange(1, HordeRules.Tiers));
                    Assert.That((int)HordeRules.RegionAt(x, z), Is.InRange(0, HordeRules.Regions - 1));
                    Assert.GreaterOrEqual(HordeRules.TierAt(x, z, 5), t);
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) >= HordeRules.OuterFrom) Assert.GreaterOrEqual(t, 2, x + ", " + z);
                }
        }

        [Test]
        public void OneOfTheMarksIsAlwaysWinnable()
        {
            Assert.AreEqual(1, HordeRules.MarkTier(4, 0, 99), "the first mark of a beginner");
            Assert.AreEqual(4, HordeRules.MarkTier(4, 0, 1), "one he can win stands already");
            Assert.AreEqual(3, HordeRules.MarkTier(4, 2, 5), "only too hard ones stand");
            Assert.AreEqual(2, HordeRules.MarkTier(2, 5, 99), "an easy place stays easy");
            Assert.AreEqual(5, HordeRules.MarkTier(9, 5, 1));
        }

        [Test]
        public void TheRegionThatWaitedLongestIsNext()
        {
            int[] last = new int[HordeRules.Regions];
            last[3] = 5;
            last[7] = 2;
            last[9] = 9;
            Assert.AreEqual(7, HordeRules.NextRegion(new[] { 3, 7, 9 }, last));
            Assert.AreEqual(4, HordeRules.NextRegion(new[] { 3, 4, 7 }, last), "one that never had a breach goes first");
            Assert.AreEqual(-1, HordeRules.NextRegion(new int[0], last));
            // In a row of breaches every region gets its turn before one comes back.
            HashSet<int> seen = new HashSet<int>();
            int[] turns = new int[HordeRules.Regions], all = new int[HordeRules.Regions];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            for (int n = 1; n <= HordeRules.Regions; n++)
            {
                int r = HordeRules.NextRegion(all, turns);
                Assert.IsTrue(seen.Add(r), "region " + r + " came twice");
                turns[r] = n;
            }
        }

        [Test]
        public void OnlyFlatGroundIsGoodEnough()
        {
            Assert.IsTrue(HordeRules.Flat(new[] { 2f, 2.4f, 1.2f, 2f }));
            Assert.IsFalse(HordeRules.Flat(new[] { 2f, 3.8f, 2f }));
            Assert.IsFalse(HordeRules.Flat(new[] { 2f, float.NaN }));
            Assert.IsFalse(HordeRules.Flat(new float[0]));
        }

        [Test]
        public void PlacesToLookAtLieEvenlyAroundHim()
        {
            HashSet<string> spots = new HashSet<string>();
            int[] quarter = new int[4];
            for (int n = 0; n < HordeSites.Tries; n++)
            {
                float x, z;
                HordeSites.Candidate(100f, -50f, HordeRules.MarkNear, HordeRules.MarkFar, 1234, n, out x, out z);
                float d = Mathf.Sqrt((x - 100f) * (x - 100f) + (z + 50f) * (z + 50f));
                Assert.That(d, Is.InRange(HordeRules.MarkNear - 1f, HordeRules.MarkFar + 1f));
                Assert.IsTrue(spots.Add(x.ToString("0") + "/" + z.ToString("0")), "place " + n + " comes twice");
                quarter[(x > 100f ? 1 : 0) + (z > -50f ? 2 : 0)]++;
            }
            foreach (int q in quarter) Assert.That(q, Is.InRange(45, 75));
            float ax, az, bx, bz;
            HordeSites.Candidate(0f, 0f, 250f, 900f, 1, 0, out ax, out az);
            HordeSites.Candidate(0f, 0f, 250f, 900f, 2, 0, out bx, out bz);
            Assert.Greater(Mathf.Abs(ax - bx) + Mathf.Abs(az - bz), 1f, "another search begins somewhere else");
        }

        /// <summary>The city and the wilds as the game builds them.</summary>
        private static HordeSites World(out CityLayout city)
        {
            city = new CityLayout(TestData.DefaultSeed);
            city.Generate();
            city.ApplyProfile04O(CityRevision04O.GothicCivicH5, InhabitedCityBindings04C.Select(city, InhabitedCityBindings04CTests.ReadCatalog()));
            return new HordeSites(city, WildsLayout.Plan(city, null));
        }

        [Test]
        public void EveryRegionHasRoomAndNoPlaceIsBad()
        {
            CityLayout city;
            HordeSites sites = World(out city);
            Assert.AreEqual(HordeSites.NearHome, sites.Problem(20f, 30f));
            Assert.AreEqual(HordeSites.OutsideMap, sites.Problem(CityLayout.MapHalf, 0f));
            int[] room = new int[HordeRules.Regions];
            for (float x = -1520f; x <= 1520f; x += 20f)
                for (float z = -1520f; z <= 1520f; z += 20f)
                {
                    if (sites.Problem(x, z) != null) continue;
                    room[(int)HordeRules.RegionAt(x, z)]++;
                    Vector3 at = new Vector3(x, 0f, z);
                    Assert.IsNull(city.RoadAt(at, 0f), "a road runs through " + at);
                    Assert.IsFalse(city.IsInsideBuilding(at, HordeSites.InnerClear), "a house stands at " + at);
                    Assert.GreaterOrEqual(Mathf.Sqrt(x * x + z * z), HordeRules.HomeClear);
                }
            for (int i = 0; i < room.Length; i++) Assert.Greater(room[i], 20, HordeRules.RegionName((HordeRegion)i));
        }

        [Test]
        public void WithoutAPlanNothingBreaks()
        {
            HordeSites none = new HordeSites(null, null);
            Assert.IsNull(none.Problem(400f, 400f));
            Assert.AreEqual(HordeSites.NearHome, none.Problem(0f, 0f));
        }

        // ================================================================== the save

        [Test]
        public void ADamagedSaveIsPutRight()
        {
            Assert.AreEqual(HordeRules.Tiers, HordeSave.Fixed(null).WinsByTier.Length);
            HordeSave bad = new HordeSave { WinsByTier = new[] { 3, -2 }, FirstWins = 0xfff, BestStreak = -4, Kills = 90, EndlessBest = 12, LastIn = null, Marks = null };
            HordeSave good = HordeSave.Fixed(bad);
            Assert.AreEqual(new[] { 3, 0, 0, 0, 0 }, good.WinsByTier);
            Assert.AreEqual(0x1f, good.FirstWins);
            Assert.AreEqual(0, good.BestStreak);
            Assert.AreEqual(90, good.Kills);
            Assert.AreEqual(12, good.EndlessBest);
            Assert.AreEqual(HordeRules.Regions, good.LastIn.Length);
            Assert.IsEmpty(good.Marks);
            bad.Marks = new List<HordeMarkSave>
            {
                null, new HordeMarkSave { X = float.NaN }, new HordeMarkSave { X = 5f, Family = 9, Tier = 0, Region = 99 },
                new HordeMarkSave { X = 6f }, new HordeMarkSave { X = 7f }, new HordeMarkSave { X = 8f }
            };
            good = HordeSave.Fixed(bad);
            Assert.AreEqual(HordeRules.MostMarks, good.Marks.Count);
            Assert.AreEqual(3, good.Marks[0].Family);
            Assert.AreEqual(1, good.Marks[0].Tier);
            Assert.AreEqual(HordeRules.Regions - 1, good.Marks[0].Region);
            Assert.AreNotSame(bad.Marks[2], good.Marks[0], "a copy, never the same object");
        }

        // ================================================================== who may press him

        [Test]
        public void OutsideABreachTheUsualNumberPresses()
        {
            Assert.IsFalse(HordeSystem.InBreach);
            Assert.AreEqual(1, CrewRules.MostPressing(DifficultyLevel.Story));
            Assert.AreEqual(2, CrewRules.MostPressing(DifficultyLevel.Balanced));
        }
    }
}
