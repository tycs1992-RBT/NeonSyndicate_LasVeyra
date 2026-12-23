using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// Taming the Neon Jackal and the Violet Wyvern: who may be tamed, the three beats, the calming, the two new
    /// companions beside the three rescued ones (profiles, numbers, body, hearts, roster, saves) and the short card lines.
    /// </summary>
    public sealed class LookTamingTests
    {
        private static TameEvent Offer(TamingRules t, float seconds)
        {
            TameEvent e = TameEvent.None;
            for (float s = 0f; s < seconds; s += 0.02f)
            {
                e = t.Tick(true, 0.02f, 2f);
                if (e != TameEvent.None) return e;
            }
            return t.Tick(false, 0.02f, 2f);
        }

        private static float Middle(TamingRules t) { return TamingRules.GrowSeconds(t.Fed) * (TamingRules.BandLow + TamingRules.BandHigh) * 0.5f; }

        [Test]
        public void ThreeGoodOffersTameIt()
        {
            TamingRules t = new TamingRules();
            t.Begin();
            Assert.AreEqual(0f, t.Calm);
            Assert.AreEqual(TameEvent.Fed, Offer(t, Middle(t)));
            Assert.AreEqual(TameEvent.Fed, Offer(t, Middle(t)));
            Assert.Greater(t.Calm, 0.5f);
            Assert.AreEqual(TameEvent.Tamed, Offer(t, Middle(t)));
            Assert.AreEqual(TamingRules.Beats, t.Fed);
            Assert.AreEqual(0, t.Missed);
        }

        [Test]
        public void MissesAreForgivenTwiceAndBeatsAreKept()
        {
            TamingRules t = new TamingRules();
            t.Begin();
            Assert.AreEqual(TameEvent.Fed, Offer(t, Middle(t)));
            Assert.AreEqual(TameEvent.Missed, Offer(t, 0.4f), "let go too early");
            Assert.AreEqual(TameEvent.Missed, Offer(t, 9f), "held too long");
            Assert.AreEqual(TameEvent.None, t.Tick(true, 0.5f, 2f), "after a full crystal the button has to come up first");
            Assert.AreEqual(TameEvent.None, t.Tick(false, 0.02f, 2f));
            Assert.AreEqual(1, t.Fed, "a miss takes no beat away");
            Assert.AreEqual(TameEvent.Fed, Offer(t, Middle(t)));
            Assert.AreEqual(TameEvent.Lost, Offer(t, 0.4f), "the third miss");
        }

        [Test]
        public void ASlipCostsNothingAndWalkingAwayEndsIt()
        {
            TamingRules t = new TamingRules();
            t.Begin();
            Assert.AreEqual(TameEvent.None, Offer(t, 0.08f), "a short tap is no offer");
            Assert.AreEqual(0, t.Missed);
            Assert.AreEqual(TameEvent.Lost, t.Tick(false, 0.02f, TamingRules.LeaveAt + 0.1f));
            t.Begin();
            Assert.AreEqual(0, t.Fed + t.Missed);
        }

        [Test]
        public void TheRingIsFairAtEveryBeat()
        {
            for (int beat = 0; beat < TamingRules.Beats; beat++)
            {
                float open = TamingRules.GrowSeconds(beat) * (TamingRules.BandHigh - TamingRules.BandLow);
                Assert.Greater(open, 0.33f, "at least a third of a second to let go");
                Assert.Greater(TamingRules.GrowSeconds(beat) * TamingRules.BandLow, 0.5f, "time to see it coming");
                if (beat > 0) Assert.LessOrEqual(TamingRules.GrowSeconds(beat), TamingRules.GrowSeconds(beat - 1));
            }
        }

        [Test]
        public void OnlyFreeOrdinaryAnimalsCanBeTamed()
        {
            Assert.IsTrue(TamingRules.Free("neon_jackal", false, false, false, true, null));
            Assert.IsTrue(TamingRules.Free("violet_wyvern", false, false, false, true, ""));
            Assert.IsTrue(TamingRules.Free("violet_wyvern", false, false, false, false, "04b/habitat/roof_garden"), "a calm resident of a habitat");
            Assert.IsTrue(TamingRules.Free("neon_jackal", false, false, false, false, TamingRules.DebugTag));
            Assert.IsFalse(TamingRules.Free("neon_jackal", true, false, false, true, null), "elite");
            Assert.IsFalse(TamingRules.Free("neon_jackal", false, true, false, true, null), "boss");
            Assert.IsFalse(TamingRules.Free("neon_jackal", false, false, true, true, null), "one of each kind");
            Assert.IsFalse(TamingRules.Free("neon_jackal", false, false, false, false, null), "placed by a script");
            Assert.IsFalse(TamingRules.Free("neon_jackal", false, false, false, true, "quest_pack"), "a quest animal");
            Assert.IsTrue(TamingRules.Free("neon_jackal", false, false, false, false, TamingRules.SanctuaryTag), "the calm one near the start");
            Assert.IsFalse(TamingRules.Free("neon_jackal", false, false, false, false, "starter01c_training"), "the sparring partner");
            Assert.IsFalse(TamingRules.Free("dune_wyrm", false, false, false, true, null));
        }

        [Test]
        public void CrouchingCloseCalmsAndStandingUpDoesNot()
        {
            float c = 0f;
            for (int i = 0; i < 20; i++) c = TamingRules.CalmStep(c, 0.2f, true, false, 4f);
            Assert.AreEqual(1f, c);
            Assert.Less(TamingRules.CalmStep(0.5f, 0.2f, false, false, 4f), 0.5f);
            Assert.Less(TamingRules.CalmStep(0.5f, 0.2f, true, true, 4f), 0.5f, "not one that was shot at");
            Assert.Less(TamingRules.CalmStep(0.5f, 0.2f, true, false, 12f), 0.5f);
        }

        [Test]
        public void WildCrystalsFlickerAndTameOnesGlowSteadily()
        {
            float wild = 0f, tame = 0f;
            for (int i = 0; i < 400; i++)
            {
                wild = Mathf.Max(wild, Mathf.Abs(TamingRules.Flicker(i * 0.013f, 0f) - 1f));
                tame = Mathf.Max(tame, Mathf.Abs(TamingRules.Flicker(i * 0.013f, 1f) - 1f));
            }
            Assert.Greater(wild, 0.45f);
            Assert.Less(tame, 0.1f);
        }

        [Test]
        public void BothKindsAreFullCompanions()
        {
            Assert.AreEqual(3, BondIds.Archetypes.Length, "the rescued ones stay three");
            Assert.AreEqual(5, CompanionArchetypes.Every.Length);
            HashSet<string> titles = new HashSet<string>(), names = new HashSet<string>();
            foreach (CompanionProfile p in CompanionArchetypes.Every)
            {
                Assert.AreSame(p, CompanionArchetypes.Get(p.Archetype));
                Assert.IsTrue(BondIds.Has(p.Archetype));
                Assert.AreEqual(p.Title, BondIds.Title(p.Archetype));
                Assert.IsTrue(titles.Add(p.Title) && names.Add(BondIds.DefaultName(p.Archetype)));
                Assert.IsNotEmpty(p.Role);
                Assert.IsNotEmpty(p.ExploreText);
                Assert.IsNotEmpty(p.CombatText);
                Assert.LessOrEqual(p.BodyRadius, 0.6f, "it fits through a door");
                Assert.LessOrEqual(p.BodyHeight, 0.8f);
                Assert.AreEqual(2, BondRules.Specializations(p.Archetype).Length);
                foreach (string s in BondRules.Specializations(p.Archetype))
                {
                    Assert.IsTrue(BondRules.IsSpecOf(p.Archetype, s));
                    Assert.AreNotEqual("None", BondRules.SpecTitle(s));
                    Assert.IsNotEmpty(BondRules.SpecText(s));
                }
                for (int level = 1; level <= BondRules.MaxTuning; level++) Assert.IsNotEmpty(BondRules.TuningCost(p.Archetype, level));
            }
            Assert.IsFalse(BondIds.IsWild(BondIds.QuartzGuide));
            Assert.IsNull(CompanionArchetypes.Get("dune_wyrm"));
            Assert.AreEqual(1f, WildPets.SizeChange(BondIds.QuartzGuide, 3));
            Assert.AreEqual("neon_jackal", BondIds.NeonJackal, "saves and the wild species share the id");
            Assert.AreEqual("violet_wyvern", BondIds.VioletWyvern);
        }

        [Test]
        public void TuningUsesRealMaterials()
        {
            foreach (string id in BondIds.Wild)
                for (int level = 1; level <= BondRules.MaxTuning; level++)
                    foreach (BondCost c in BondRules.TuningCost(id, level))
                    {
                        Assert.IsNotNull(MaterialDb.Get(c.Material), c.Material);
                        Assert.Greater(c.Count, 0);
                    }
            Assert.IsEmpty(WildPets.TuningCost(BondIds.NeonJackal, 4));
        }

        [Test]
        public void StormAndVoidAreTheirNaturalHearts()
        {
            Assert.AreEqual(WarFamily.Storm, PetHeartRules.Natural(BondIds.NeonJackal));
            Assert.AreEqual(WarFamily.Void, PetHeartRules.Natural(BondIds.VioletWyvern));
            for (int f = 0; f < PetHeartRules.Families; f++)
            {
                CompanionProfile j = PetHeartProfile.For(WildPets.Jackal, (WarFamily)f), w = PetHeartProfile.For(WildPets.Wyvern, (WarFamily)f);
                Assert.That(j.CombatTitle, Does.EndWith("Bite"));
                Assert.That(w.CombatTitle, Does.EndWith("Dive"));
                Assert.That(j.CombatText, Does.Contain(PetHeartRules.MarkName((WarFamily)f)));
                Assert.That(PetHeartProfile.For(CompanionArchetypes.QuartzGuide, (WarFamily)f).CombatTitle, Does.EndWith("Lance"));
            }
        }

        [Test]
        public void TheirNumbersSitBesideTheRescuedOnes()
        {
            foreach (string id in BondIds.Wild)
            {
                Assert.That(BondRules.MaxHealth(id, BondIds.RankBonded, 0), Is.InRange(50f, 140f));
                Assert.That(BondRules.AssistDamage(id, BondIds.RankBonded, 0, ""), Is.InRange(9f, 20f));
                Assert.That(BondRules.CombatCooldown(id, BondIds.RankBonded, ""), Is.InRange(10f, 18f));
            }
            Assert.Less(BondRules.ExploreCooldown(BondIds.NeonJackal, WildPets.SpecKeenNose), BondRules.ExploreCooldown(BondIds.NeonJackal, ""));
            Assert.Greater(BondRules.RevealLength(BondIds.VioletWyvern, WildPets.SpecHighEye), BondRules.RevealLength(BondIds.VioletWyvern, ""));
            Assert.AreEqual(3, WildPets.ChainHops(WildPets.SpecLongChain));
            Assert.AreEqual(2, WildPets.ChainHops(""));
            Assert.AreEqual(0f, WildPets.GatherMetres(1f, 6f), "already there");
            Assert.AreEqual(0f, WildPets.GatherMetres(7f, 6f), "out of reach");
            Assert.That(WildPets.GatherMetres(5f, 6f), Is.InRange(3f, 4f));
        }

        [Test]
        public void TheirBodiesKeepTheWildBuildAtPetSize()
        {
            for (int seed = 1; seed < 40; seed += 7)
            {
                CreatureLook wild = CreatureLooks.For("neon_jackal", seed), pet = CompanionLooks.For(BondIds.NeonJackal, seed, 0);
                Assert.AreEqual("neon_jackal", pet.Species, "the sculpted body is found by this name");
                Assert.AreEqual(wild.TailSegments, pet.TailSegments);
                Assert.AreEqual(0, pet.Crystal.x, "turquoise");
                Assert.That(pet.ShoulderHeight * pet.Scale, Is.InRange(0.6f, 0.85f), "about hip high");
                Assert.That(WildPets.SizeChange(BondIds.NeonJackal, seed), Is.InRange(0.8f, 1.5f), "hardly a change");
                Assert.That(WildPets.SizeChange(BondIds.VioletWyvern, seed), Is.InRange(0.3f, 0.7f), "a young one");
                CreatureLook wyvern = CompanionLooks.For(BondIds.VioletWyvern, seed, 0);
                Assert.AreEqual("violet_wyvern", wyvern.Species);
                Assert.That(wyvern.WingSpan * wyvern.Scale, Is.InRange(1.8f, 2.6f), "young wings");
                Assert.Greater(CompanionLooks.For(BondIds.VioletWyvern, seed, 2).Scale, wyvern.Scale);
            }
            foreach (string id in BondIds.Wild)
            {
                CreatureBody b = CompanionBodyFactory.BuildNow(id, 11, 0, "", 0);
                CreatureBody w = CreatureBuilder.Build(CreatureLooks.For(id, 11), 0);
                Assert.AreEqual(id, b.Look.Species);
                Assert.AreEqual(w.Skeleton.Names, b.Skeleton.Names, "the sculpted body needs the same bones");
            }
        }

        private static float[] Heights(string species, float kneel, float lie)
        {
            return Heights(species, CreatureBuilder.Build(CreatureLooks.For(species, 11), 0), kneel, lie);
        }

        private static float[] Heights(string species, CreatureBody body, float kneel, float lie)
        {
            CreaturePose pose = new CreaturePose(body);
            CreaturePoseInput p = CreaturePoseInput.Idle(Vector3.zero, 0f);
            pose.Reset(Vector3.zero, 0f);
            for (int i = 0; i < 150; i++)
            {
                p.Grounded = true;
                p.Time = i / 60f;
                p.Kneel = kneel;
                p.Lie = lie;
                pose.Solve(ref p, 1f / 60f);
            }
            List<float> y = new List<float>();
            for (int i = 0; i < body.Skeleton.Count; i++)
            {
                Vector3 v = pose.ModelPosition(i);
                Assert.IsFalse(float.IsNaN(v.x + v.y + v.z), species + " " + body.Skeleton.Names[i]);
                y.Add(v.y);
            }
            return y.ToArray();
        }

        [Test]
        public void ItReallyKneelsAndReallyLiesDown()
        {
            foreach (string id in BondIds.Wild)
            {
                List<string> names = CreatureBuilder.Build(CreatureLooks.For(id, 11), 0).Skeleton.Names;
                float[] stand = Heights(id, 0f, 0f), kneel = Heights(id, 1f, 0f), lie = Heights(id, 0f, 1f);
                int chest = names.IndexOf("Chest"), hips = names.IndexOf("Pelvis"), head = names.IndexOf("Head"), toe = names.IndexOf("HindToe.L"), tail = names.IndexOf("Tail5");
                Assert.Less(kneel[chest], stand[chest] * 0.72f, id + ": the front goes down");
                Assert.Less(kneel[head], stand[head] * 0.70f, id + ": the head sinks");
                Assert.Greater(kneel[hips], stand[hips] * 0.88f, id + ": the hips stay up");
                Assert.Less(kneel[tail], stand[hips], id + ": the tail does not stand up");
                Assert.Less(lie[chest], stand[chest] * 0.70f, id + ": it lies low");
                Assert.Less(lie[hips], stand[hips] * 0.65f, id + ": it lies low");
                Assert.AreEqual(stand[toe], kneel[toe], 0.02f, id + ": the feet stay");
                Assert.AreEqual(stand[toe], lie[toe], 0.02f, id + ": the feet stay");
                for (int i = 0; i < names.Count; i++)
                {
                    Assert.Greater(kneel[i], -0.03f, id + ": nothing sinks into the ground, " + names[i]);
                    Assert.Greater(lie[i], -0.03f, id + ": nothing sinks into the ground, " + names[i]);
                }
            }
        }

        [Test]
        public void EveryCompanionWithLegsCanLieAtTheDen()
        {
            foreach (string id in new[] { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.NeonJackal, BondIds.VioletWyvern })
                for (int evo = 0; evo < 3; evo++)
                {
                    CreatureBody body = CompanionBodyFactory.BuildNow(id, 7, evo, "", 0);
                    float[] stand = Heights(id, body, 0f, 0f), lie = Heights(id, CompanionBodyFactory.BuildNow(id, 7, evo, "", 0), 0f, 1f);
                    int chest = body.Skeleton.Names.IndexOf("Chest");
                    Assert.Less(lie[chest], stand[chest] * 0.85f, id + ": it lies lower than it stands");
                    for (int i = 0; i < lie.Length; i++) Assert.Greater(lie[i], -0.05f, id + ": " + body.Skeleton.Names[i] + " stays above the ground");
                }
        }

        [Test]
        public void TheRosterTakesAllFiveAndSavesThem()
        {
            BondSave d = new BondSave();
            foreach (CompanionProfile p in CompanionArchetypes.Every)
            {
                bool created;
                CompanionRecord r = BondRoster.Grant(d, p.Archetype, BondIds.DefaultName(p.Archetype), "tamed", BondIds.RankBonded, out created);
                Assert.IsTrue(created);
                Assert.AreEqual(BondIds.RankBonded, r.Rank);
                bool again;
                Assert.AreSame(r, BondRoster.Grant(d, p.Archetype, "Other", "tamed", BondIds.RankBonded, out again));
                Assert.IsFalse(again, "never two of one kind");
            }
            Assert.AreEqual(5, d.Companions.Count);
            Assert.AreEqual("Crackle", d.Companions[3].Name);
            Assert.AreEqual("Dusk", d.Companions[4].Name);
            Assert.IsTrue(PetHeartRules.SetHeart(d.Companions[3].Aspects, WarFamily.Ember));
            Assert.AreEqual(WarFamily.Ember, PetHeartRules.HeartOf(BondIds.NeonJackal, d.Companions[3].Aspects));
        }

        [Test]
        public void TheyDoNotJoinTheBikeAndSayWhy()
        {
            foreach (string id in BondIds.Wild)
            {
                Assert.IsEmpty(FusionIds.FormFor(id));
                string why;
                Assert.IsFalse(FusionRules.Compatible(id, "", true, false, out why));
                Assert.That(why, Does.Contain("does not join the bike"));
                Assert.That(WildPets.NoFusion("Crackle"), Does.StartWith("Crackle "));
            }
        }

        [Test]
        public void ThePageSaysWhereTheWildOnesAre()
        {
            Assert.That(WildPets.TameHint(false, false), Does.Contain("Neon Jackal").And.Contain("Violet Wyvern"));
            Assert.That(WildPets.TameHint(true, false), Does.Contain("Violet Wyvern").And.Not.Contain("Neon Jackal"));
            Assert.That(WildPets.TameHint(false, true), Does.Contain("Neon Jackal").And.Not.Contain("Violet Wyvern"));
            Assert.IsEmpty(WildPets.TameHint(true, true));
            // Both places are true: the ecology brings the wyvern out in the Badlands at night, and never by day.
            List<SpawnCandidate> found = new List<SpawnCandidate>();
            CreatureEcology.Candidates(new HabitatContext { Badlands = true, Night = 1f }, found);
            Assert.IsTrue(found.Exists(c => c.Species == "violet_wyvern") && found.Exists(c => c.Species == "neon_jackal"));
            CreatureEcology.Candidates(new HabitatContext { Badlands = true, Night = 0f }, found);
            Assert.IsFalse(found.Exists(c => c.Species == "violet_wyvern"));
            CreatureEcology.Candidates(new HabitatContext { City = true, Park = true, Night = 1f }, found);
            Assert.IsTrue(found.Exists(c => c.Species == "neon_jackal"));
        }

        [Test]
        public void EveryCardLineIsShort()
        {
            string[] long1 =
            {
                "Glint fell behind. It catches up out of sight, or hold N to call it.", "Glint lost your trail. Hold N to call it.", "Glint is stuck. Hold N to call it.",
                "Glint will not cross the heat.", "Glint cannot jump that heat.", "Hob cannot climb up there.", "Hob slipped down a drop. Hold N to call it.",
                "Hob cannot clear that obstacle.", "Skein cannot reach you here.", "back in 1:30, or at a care station", "hurt: it keeps you between it and the fight",
                "it appears beside you on safe ground", "summon it from the BONDS page", "A very long name says something nobody has thought of yet and it goes on"
            };
            foreach (string s in long1)
            {
                string t = PetCardText.Short(s, "hold N");
                Assert.IsNotEmpty(t);
                Assert.LessOrEqual(t.Length, PetCardText.MaxLetters, t);
            }
            Assert.AreEqual("back in 1:30", PetCardText.Short(long1[9], "hold N"));
            Assert.AreEqual("close by, alert", PetCardText.Short("close by, alert", "hold N"));
            Assert.AreEqual("", PetCardText.Short("", "hold N"));
            Assert.AreEqual(14, PetCardText.Fit(120f, 160f, 14, 11));
            Assert.AreEqual(12, PetCardText.Fit(180f, 160f, 14, 11));
            Assert.AreEqual(11, PetCardText.Fit(900f, 160f, 14, 11));
        }

        [Test]
        public void ShapesAndPlacesAreSound()
        {
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            TamingShapes.Cut(TamingShapes.Heart(16), 0.34f, p, n);
            Assert.AreEqual(16 * 2 * 9, p.Count);
            Assert.AreEqual(p.Count, n.Count);
            for (int i = 0; i < p.Count; i += 3)
            {
                Vector3 face = Vector3.Cross(p[i + 1] - p[i], p[i + 2] - p[i]);
                if (face.sqrMagnitude > 1e-10f) Assert.Greater(Vector3.Dot(face, n[i]), 0f, "every face looks out");
                Assert.Less(p[i].magnitude, 0.8f);
            }
            Assert.AreEqual(1f, TamingShapes.HeartCover(0.5f, 0.5f, 0.02f));
            Assert.AreEqual(0f, TamingShapes.HeartCover(0.02f, 0.02f, 0.02f));
            for (int i = 0; i < 14; i++)
                for (int k = 0; k < i; k++) Assert.Greater((TamingShapes.DenOffset(i) - TamingShapes.DenOffset(k)).magnitude, 1.4f);
        }

        [Test]
        public void EverySoundAndLineIsThere()
        {
            for (int i = 0; i < (int)TamingSounds.Clip.Count; i++)
            {
                float[] b = TamingSounds.Make((TamingSounds.Clip)i);
                float peak = 0f;
                for (int k = 0; k < b.Length; k++)
                {
                    Assert.IsFalse(float.IsNaN(b[k]));
                    peak = Mathf.Max(peak, Mathf.Abs(b[k]));
                }
                Assert.That(peak, Is.InRange(0.5f, 1f), ((TamingSounds.Clip)i).ToString());
            }
            foreach (string id in BondIds.Wild)
            {
                Assert.AreEqual((int)CompanionBarkH8S.Found * CompanionBarkGateH8S.VariantCount, WildPets.Barks(id).Length);
                Assert.AreEqual(WildPets.Barks(id)[0], CompanionBarkLinesH8S.Line(id, CompanionBarkH8S.AbilityUsed, 0));
                Assert.AreEqual(WildPets.Barks(id)[20], CompanionBarkLinesH8S.Line(id, CompanionBarkH8S.Found, 2));
            }
        }
    }
}
