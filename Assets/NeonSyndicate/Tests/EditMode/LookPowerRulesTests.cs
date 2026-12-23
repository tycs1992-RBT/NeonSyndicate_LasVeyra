using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The crystal powers without the engine: families, damage tables, shapes, unlocks, the Crystal tree, the wheel and the sounds.</summary>
    public class LookPowerRulesTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        // ------------------------------------------------------------------ families

        [Test]
        public void EveryFamilyHasAFastAHeavyAndAMoveOrDefence()
        {
            Assert.That(CrystalPowerRules.Count, Is.EqualTo(Abilities.Spells.Length));
            foreach (WarFamily f in All)
            {
                int fast = 0, heavy = 0, other = 0, total = 0;
                for (int i = 0; i < CrystalPowerRules.Count; i++)
                {
                    if (CrystalPowerRules.FamilyOf(i) != f) continue;
                    total++;
                    PowerKind k = CrystalPowerRules.KindOf(i);
                    if (k == PowerKind.Fast) fast++;
                    else if (k == PowerKind.Heavy) heavy++;
                    else if (k == PowerKind.Move || k == PowerKind.Guard) other++;
                }
                Assert.That(total, Is.GreaterThanOrEqualTo(3), f + " powers");
                Assert.That(fast, Is.GreaterThanOrEqualTo(1), f + " fast");
                Assert.That(heavy, Is.GreaterThanOrEqualTo(1), f + " heavy");
                Assert.That(other, Is.GreaterThanOrEqualTo(1), f + " movement or defence");
            }
        }

        [Test]
        public void ThePlacesFitTheSpellTable()
        {
            Assert.That(Abilities.Spells[CrystalPowerRules.Cinderfall].Id, Is.EqualTo("CINDERFALL"));
            Assert.That(Abilities.Spells[CrystalPowerRules.VoltDash].Id, Is.EqualTo("VOLT_DASH"));
            Assert.That(Abilities.Spells[CrystalPowerRules.NullDart].Id, Is.EqualTo("NULL_DART"));
            Assert.That(Abilities.Spells[CrystalPowerRules.GlassNeedles].Id, Is.EqualTo("GLASS_NEEDLES"));
            Assert.That(Abilities.Spells[CrystalPowerRules.ShardfallGarden].Id, Is.EqualTo("SHARDFALL_GARDEN"));
            Assert.That(Abilities.Spells[CrystalPowerRules.Sunbolt].Id, Is.EqualTo("SUNBOLT"));
            Assert.That(Abilities.Spells[CrystalPowerRules.StaticLance].Id, Is.EqualTo("STATIC_LANCE"));
            Assert.That(Abilities.Spells[CrystalPowerRules.GravityWell].Id, Is.EqualTo("BRASS_GRAVITY"));
            Assert.That(CrystalPowerRules.Sunbolt, Is.EqualTo(Abilities.SunboltIndex));
            Assert.That(CrystalPowerRules.ShardGaze, Is.EqualTo(Abilities.ShardGazeIndex));
        }

        [Test]
        public void MarksFollowTheFamily()
        {
            // A power that leaves a mark leaves the one of its family.
            for (int i = CrystalPowerRules.First; i < CrystalPowerRules.Count; i++)
                Assert.That(LookPower.FamilyOf(ResonanceRules.StateForSpell(Abilities.Spells[i].Id)), Is.EqualTo(CrystalPowerRules.Key(CrystalPowerRules.FamilyOf(i))), Abilities.Spells[i].Id);
        }

        [Test]
        public void FastPowersAreCheapAndHeavyOnesHitHarder()
        {
            Spell dart = Abilities.Spells[CrystalPowerRules.NullDart], needles = Abilities.Spells[CrystalPowerRules.GlassNeedles];
            Spell cinder = Abilities.Spells[CrystalPowerRules.Cinderfall], garden = Abilities.Spells[CrystalPowerRules.ShardfallGarden];
            Assert.That(dart.Cost, Is.LessThanOrEqualTo(12f));
            Assert.That(needles.Cost, Is.LessThanOrEqualTo(12f));
            Assert.That(dart.Cooldown, Is.LessThan(1.2f));
            Assert.That(cinder.Cost, Is.GreaterThanOrEqualTo(30f));
            Assert.That(garden.Cost, Is.GreaterThanOrEqualTo(30f));
            // Beside the older table: Sunbolt 130 for 18 energy, Static Lance 65 for 25.
            float darts = CrystalPowerRules.Darts * CrystalPowerRules.DartDamage, close = CrystalPowerRules.Needles * CrystalPowerRules.NeedleHit(1f), far = CrystalPowerRules.NeedleHit(24f);
            Assert.That(darts, Is.InRange(50f, 90f));
            Assert.That(close, Is.InRange(90f, 130f), "all five up close");
            Assert.That(far, Is.LessThan(CrystalPowerRules.NeedleHit(1f) * 0.5f));
            Assert.That(CrystalPowerRules.CinderDamage, Is.InRange(150f, 260f));
            Assert.That(CrystalPowerRules.GardenDamage, Is.InRange(80f, 150f));
        }

        // ------------------------------------------------------------------ shapes and tables

        [Test]
        public void CinderfallIsStrongestInTheMiddle()
        {
            float full = CrystalPowerRules.CinderImpact(0f, CrystalPowerRules.CinderRadius, 200f);
            Assert.That(full, Is.EqualTo(200f));
            float last = full;
            for (float d = 0.5f; d <= CrystalPowerRules.CinderRadius; d += 0.5f)
            {
                float now = CrystalPowerRules.CinderImpact(d, CrystalPowerRules.CinderRadius, 200f);
                Assert.That(now, Is.LessThanOrEqualTo(last + 0.001f));
                last = now;
            }
            Assert.That(last, Is.GreaterThanOrEqualTo(200f * CrystalPowerRules.CinderRim - 0.01f));
            Assert.That(CrystalPowerRules.CinderImpact(CrystalPowerRules.CinderRadius + 0.1f, CrystalPowerRules.CinderRadius, 200f), Is.EqualTo(0f));
        }

        [Test]
        public void TheBlastThrowsOutward()
        {
            Vector3 v = CrystalPowerRules.CinderPush(new Vector3(3f, -1f, 0f), 6.5f);
            Assert.That(v.x, Is.GreaterThan(2f));
            Assert.That(v.y, Is.GreaterThan(1f));
            Assert.That(Mathf.Abs(v.z), Is.LessThan(0.001f));
            Vector3 middle = CrystalPowerRules.CinderPush(Vector3.zero, 6.5f);
            Assert.That(TestData.Finite(middle), Is.True);
            Assert.That(CrystalPowerRules.CinderPush(new Vector3(6f, 0f, 0f), 6.5f).magnitude, Is.LessThan(middle.magnitude), "weaker at the edge");
        }

        [Test]
        public void TheLaneOnlyHoldsWhatStandsOnIt()
        {
            Vector3 d = Vector3.forward;
            Assert.That(CrystalPowerRules.InLane(new Vector3(0f, 0f, 6f), d, 12f, 1.1f, 0.4f, 2f, 2f), Is.True);
            Assert.That(CrystalPowerRules.InLane(new Vector3(1.4f, 0f, 6f), d, 12f, 1.1f, 0.4f, 2f, 2f), Is.True, "a shoulder reaches in");
            Assert.That(CrystalPowerRules.InLane(new Vector3(1.7f, 0f, 6f), d, 12f, 1.1f, 0.4f, 2f, 2f), Is.False);
            Assert.That(CrystalPowerRules.InLane(new Vector3(0f, 0f, 13f), d, 12f, 1.1f, 0.4f, 2f, 2f), Is.False, "past the end");
            Assert.That(CrystalPowerRules.InLane(new Vector3(0f, 0f, -1f), d, 12f, 1.1f, 0.4f, 2f, 2f), Is.False, "behind");
            Assert.That(CrystalPowerRules.InLane(new Vector3(0f, 4f, 6f), d, 12f, 1.1f, 0.4f, 2f, 2f), Is.False, "on the floor above");
            Assert.That(CrystalPowerRules.InLane(new Vector3(0f, -3f, 6f), d, 12f, 1.1f, 0.4f, 2f, 2f), Is.False, "on the floor below");
            Vector3 slant = new Vector3(1f, 0f, 1f).normalized;
            Assert.That(CrystalPowerRules.InLane(new Vector3(4f, 0f, 4f), slant, 12f, 1.1f, 0.4f, 2f, 2f), Is.True);
        }

        [Test]
        public void TheDashStartsFastAndEndsExactly()
        {
            Assert.That(CrystalPowerRules.DashEase(0f), Is.EqualTo(0f));
            Assert.That(CrystalPowerRules.DashEase(1f), Is.EqualTo(1f));
            Assert.That(CrystalPowerRules.DashEase(5f), Is.EqualTo(1f));
            Assert.That(CrystalPowerRules.DashEase(0.5f), Is.GreaterThan(0.6f));
        }

        [Test]
        public void TheDartNeverTurnsMoreThanItMay()
        {
            Vector3 dir = Vector3.forward;
            Vector3 want = new Vector3(1f, 0.3f, 0.2f);
            for (int i = 0; i < 200; i++)
            {
                Vector3 next = CrystalPowerRules.Steer(dir, want, 0.05f);
                Assert.That(next.magnitude, Is.EqualTo(1f).Within(0.001f));
                float turned = Mathf.Acos(Mathf.Clamp(Vector3.Dot(dir, next), -1f, 1f));
                Assert.That(turned, Is.LessThanOrEqualTo(0.052f));
                dir = next;
            }
            Assert.That(Vector3.Dot(dir, want.normalized), Is.GreaterThan(0.9999f), "it gets there");
            Assert.That(TestData.Finite(CrystalPowerRules.Steer(Vector3.forward, Vector3.back, 0.1f)), Is.True, "straight back is no trap");
            Assert.That(CrystalPowerRules.Steer(Vector3.forward, Vector3.zero, 0.1f), Is.EqualTo(Vector3.forward));
        }

        [Test]
        public void TheTugStopsInFrontOfMalik()
        {
            CrystalRanks none = new CrystalRanks(), edge = new CrystalRanks { EventEdge = 1 };
            Assert.That(CrystalPowerRules.TugDistance(none, 10f), Is.EqualTo(CrystalPowerRules.DartTug).Within(0.001f));
            Assert.That(CrystalPowerRules.TugDistance(edge, 10f), Is.GreaterThan(CrystalPowerRules.DartTug * 2f));
            Assert.That(CrystalPowerRules.TugDistance(edge, 2f), Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(CrystalPowerRules.TugDistance(none, 1f), Is.EqualTo(0f));
        }

        [Test]
        public void TheFanIsEvenAndCentred()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < 5; i++) sum += CrystalPowerRules.Fan(Vector3.forward, i, 5, CrystalPowerRules.NeedleFan);
            Assert.That(Mathf.Abs(sum.x), Is.LessThan(0.001f));
            Assert.That(CrystalPowerRules.Fan(Vector3.forward, 2, 5, 16f), Is.EqualTo(Vector3.forward));
            Vector3 a = CrystalPowerRules.Fan(Vector3.forward, 0, 5, 16f), b = CrystalPowerRules.Fan(Vector3.forward, 4, 5, 16f);
            Assert.That(Mathf.Acos(Vector3.Dot(a, b)) * Mathf.Rad2Deg, Is.EqualTo(16f).Within(0.05f));
            // Up close two neighbours must fit into one body: the mark needs two needles.
            float gap = Mathf.Tan(CrystalPowerRules.NeedleFan / 4f * Mathf.Deg2Rad) * 8f;
            Assert.That(gap, Is.LessThan(0.6f), "two needles in one body at 8 m");
        }

        [Test]
        public void TheGardenFillsItsLine()
        {
            CrystalRanks none = new CrystalRanks(), tall = new CrystalRanks { TallGarden = 2 };
            int blades = CrystalPowerRules.Blades(CrystalPowerRules.GardenReach(none));
            Assert.That(blades, Is.InRange(10, 13));
            Assert.That(CrystalPowerRules.BladeAt(blades - 1), Is.LessThanOrEqualTo(CrystalPowerRules.GardenLength + 0.01f));
            Assert.That(CrystalPowerRules.GardenGap, Is.LessThan(CrystalPowerRules.GardenHalfWidth * 2f), "nobody slips between two blades");
            Assert.That(CrystalPowerRules.BladeTime(blades - 1), Is.LessThan(1f));
            Assert.That(CrystalPowerRules.GardenReach(tall), Is.EqualTo(20f));
            Assert.That(CrystalPowerRules.GardenHit(tall), Is.EqualTo(CrystalPowerRules.GardenDamage * 1.3f).Within(0.01f));
            Assert.That(CrystalPowerRules.Blades(0.5f), Is.EqualTo(1));
        }

        // ------------------------------------------------------------------ unlocks

        [Test]
        public void EveryNewPowerOpensInTheStory()
        {
            PowerUnlockFacts start = new PowerUnlockFacts();
            for (int i = CrystalPowerRules.First; i < CrystalPowerRules.Count; i++) Assert.That(CrystalPowerRules.Open(i, start), Is.False, "a new game starts with none: " + i);
            int before = 0;
            for (int story = 1; story <= 12; story++)
            {
                int open = 0;
                PowerUnlockFacts f = new PowerUnlockFacts { Story = story };
                for (int i = CrystalPowerRules.First; i < CrystalPowerRules.Count; i++) if (CrystalPowerRules.Open(i, f)) open++;
                Assert.That(open - before, Is.InRange(0, 1), "never two at once from one mission");
                before = open;
            }
            Assert.That(before, Is.EqualTo(5), "all open by the end of the story");
        }

        [Test]
        public void FreeRoamHasAllAndStonesOpenTheHeavyOnes()
        {
            PowerUnlockFacts roam = new PowerUnlockFacts { FreeRoam = true };
            for (int i = CrystalPowerRules.First; i < CrystalPowerRules.Count; i++) Assert.That(CrystalPowerRules.Open(i, roam), Is.True);
            Assert.That(CrystalPowerRules.Open(CrystalPowerRules.EmberChain, roam), Is.False, "the older powers keep their own rules");
            Assert.That(CrystalPowerRules.Open(CrystalPowerRules.Cinderfall, new PowerUnlockFacts { Stones = 1 }), Is.False);
            Assert.That(CrystalPowerRules.Open(CrystalPowerRules.Cinderfall, new PowerUnlockFacts { Stones = 2 }), Is.True);
            Assert.That(CrystalPowerRules.Open(CrystalPowerRules.ShardfallGarden, new PowerUnlockFacts { Stones = 3 }), Is.True);
            Assert.That(CrystalPowerRules.Open(CrystalPowerRules.VoltDash, new PowerUnlockFacts { KnowsStorm = true }), Is.True);
            Assert.That(CrystalPowerRules.Open(CrystalPowerRules.NullDart, new PowerUnlockFacts { KnowsVoid = true }), Is.True);
            Assert.That(CrystalPowerRules.Open(CrystalPowerRules.GlassNeedles, new PowerUnlockFacts { KnowsGlass = true }), Is.True);
            for (int i = 0; i < CrystalPowerRules.Count; i++) Assert.That(CrystalPowerRules.HowToGet(i).Length, Is.InRange(10, 70));
        }

        // ------------------------------------------------------------------ the Crystal tree

        [Test]
        public void EachFamilyBranchCanBeFinishedAlone()
        {
            for (int lane = 0; lane < CrystalTree.Lanes; lane++)
            {
                SkillBook b = new SkillBook { Level = 60 };
                int points = 0;
                for (int tier = 0; tier < CrystalTree.Tiers; tier++)
                {
                    SkillNode n = SkillDb.At(SkillTreeId.Crystal, tier, lane);
                    Assert.That(n, Is.Not.Null, "tier " + tier + " lane " + lane);
                    Assert.That(n.Effects.Length, Is.EqualTo(0), "the power code reads the rank itself");
                    for (int r = 0; r < n.MaxRank; r++)
                    {
                        LearnCheck c = b.Check(n.Id);
                        Assert.That(c.Ok, Is.True, n.Id + ": " + c.Detail);
                        Assert.That(b.Learn(n.Id), Is.True);
                        points += n.Cost;
                    }
                }
                Assert.That(points, Is.InRange(12, 16), "one branch costs about the same as another");
                SkillSave save = new SkillSave();
                b.Capture(save);
                SkillBook back = new SkillBook();
                Assert.That(back.Restore(save, 60), Is.True);
                Assert.That(back.SpentIn(SkillTreeId.Crystal), Is.EqualTo(points), "a save keeps the branch");
            }
        }

        [Test]
        public void EveryNodeIsReadByThePowers()
        {
            SkillBook b = new SkillBook { Level = 200 };
            foreach (SkillNode n in SkillDb.All)
            {
                if (n.Tree != SkillTreeId.Crystal) continue;
                CrystalRanks before = CrystalTree.Read(b);
                Assert.That(b.Learn(n.Id), Is.True, n.Id);
                Assert.That(CrystalTree.Read(b), Is.Not.EqualTo(before), n.Id + " changes something");
                while (b.Learn(n.Id)) { }
            }
            CrystalRanks all = CrystalTree.Read(b);
            foreach (WarFamily f in All) Assert.That(CrystalPowerRules.FamilyDamage(f, all), Is.EqualTo(1.18f).Within(0.001f));
            Assert.That(CrystalTree.Read(null), Is.EqualTo(new CrystalRanks()));
        }

        [Test]
        public void TheTreeMakesPowersCheaperAndNeverFree()
        {
            CrystalRanks none = new CrystalRanks();
            CrystalRanks all = new CrystalRanks { TwinSuns = 2, ShortNight = 1, ClearWater = 1, LongCall = 2, DeepWell = 2, LongFire = 2, LiveWire = 1, FourthShard = 2, FineEdge = 2 };
            for (int i = 0; i < CrystalPowerRules.Count; i++)
            {
                Spell s = Abilities.Spells[i];
                Assert.That(CrystalPowerRules.Cost(i, s.Cost, none), Is.EqualTo(s.Cost), s.Id);
                Assert.That(CrystalPowerRules.Cooldown(i, s.Cooldown, none), Is.EqualTo(s.Cooldown), s.Id);
                Assert.That(CrystalPowerRules.Cost(i, s.Cost, all), Is.InRange(s.Cost * 0.6f, s.Cost), s.Id);
                Assert.That(CrystalPowerRules.Cooldown(i, s.Cooldown, all), Is.InRange(s.Cooldown * 0.5f, s.Cooldown), s.Id);
            }
            Assert.That(CrystalPowerRules.DashReach(all), Is.EqualTo(16f));
            Assert.That(CrystalPowerRules.DashRefund(all, 9), Is.LessThanOrEqualTo(Abilities.Spells[CrystalPowerRules.VoltDash].Cost), "a dash never earns energy");
            Assert.That(CrystalPowerRules.DashRefund(none, 9), Is.EqualTo(0f));
            Assert.That(CrystalPowerRules.DartCount(all) * CrystalPowerRules.DartRefund, Is.LessThanOrEqualTo(Abilities.Spells[CrystalPowerRules.NullDart].Cost));
            Assert.That(CrystalPowerRules.FireTime(all), Is.EqualTo(8f));
            Assert.That(CrystalPowerRules.NeedleCount(all), Is.EqualTo(7));
        }

        // ------------------------------------------------------------------ the wheel

        [Test]
        public void TheWheelShowsEveryPowerOnceInItsQuarter()
        {
            HashSet<int> seen = new HashSet<int>();
            foreach (WarFamily f in All)
            {
                Vector2 name = PowerWheelRules.NamePlace(f);
                foreach (int p in PowerWheelRules.Quarter(f))
                {
                    Assert.That(seen.Add(p), Is.True, "twice: " + p);
                    Assert.That(CrystalPowerRules.FamilyOf(p), Is.EqualTo(f));
                    Vector2 at = PowerWheelRules.Place(p);
                    Assert.That(at.x * name.x, Is.GreaterThan(0f), "same side as the family name: " + p);
                    Assert.That(at.y * name.y, Is.GreaterThan(0f), "same half as the family name: " + p);
                }
            }
            Assert.That(seen.Count, Is.EqualTo(CrystalPowerRules.Count));
        }

        [Test]
        public void NoTwoCardsTouchAndAllFitOnTheScreen()
        {
            for (int a = 0; a < CrystalPowerRules.Count; a++)
            {
                Vector2 p = PowerWheelRules.Place(a);
                Assert.That(Mathf.Abs(p.y) + PowerWheelRules.CardH * 0.5f, Is.LessThan(470f), "on a screen 1080 high");
                Assert.That(Mathf.Abs(p.x) + PowerWheelRules.CardW * 0.5f, Is.LessThan(620f));
                for (int b = a + 1; b < CrystalPowerRules.Count; b++)
                {
                    Vector2 q = PowerWheelRules.Place(b);
                    bool apart = Mathf.Abs(p.x - q.x) >= PowerWheelRules.CardW + 4f || Mathf.Abs(p.y - q.y) >= PowerWheelRules.CardH + 4f;
                    Assert.That(apart, Is.True, Abilities.Spells[a].Name + " and " + Abilities.Spells[b].Name);
                }
            }
        }

        [Test]
        public void PointingAtACardPicksIt()
        {
            for (int p = 0; p < CrystalPowerRules.Count; p++)
            {
                Vector2 at = PowerWheelRules.Place(p);
                Vector2 push = new Vector2(at.x, -at.y).normalized;
                Assert.That(PowerWheelRules.Pick(push, 0), Is.EqualTo(p), Abilities.Spells[p].Name);
                Assert.That(PowerWheelRules.Pick(push * 0.2f, 3), Is.EqualTo(3), "a small push changes nothing");
            }
        }

        // ------------------------------------------------------------------ sounds

        [Test]
        public void EveryPowerSoundIsHeardAndEndsSilent()
        {
            for (int i = 0; i < (int)PowerSounds.Clip.Count; i++)
            {
                float[] b = PowerSounds.Make((PowerSounds.Clip)i);
                float peak = 0f;
                double sum = 0;
                for (int k = 0; k < b.Length; k++)
                {
                    Assert.That(float.IsNaN(b[k]) || float.IsInfinity(b[k]), Is.False, (PowerSounds.Clip)i + " at " + k);
                    peak = Mathf.Max(peak, Mathf.Abs(b[k]));
                    sum += b[k] * b[k];
                }
                Assert.That(peak, Is.InRange(0.5f, 1f), (PowerSounds.Clip)i + " peak");
                Assert.That(System.Math.Sqrt(sum / b.Length), Is.GreaterThan(0.01), (PowerSounds.Clip)i + " loudness");
                Assert.That(Mathf.Abs(b[b.Length - 1]), Is.LessThan(0.01f), (PowerSounds.Clip)i + " ends silent");
            }
            foreach (WarFamily f in All) Assert.That(PowerSounds.CastClip(f, true), Is.Not.EqualTo(PowerSounds.CastClip(f, false)));
        }
    }
}
