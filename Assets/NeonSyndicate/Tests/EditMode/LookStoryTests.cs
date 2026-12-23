using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The story comes to an end, whatever the player does: chases that always stop, fair clocks, a last part to go on from,
    /// an ending in two versions at real places, and credits that name everybody who has to be named.
    /// </summary>
    public sealed class LookStoryTests
    {
        private const float Dt = 0.1f;

        private static ChaseSight Driving(float second)
        {
            return new ChaseSight { At = new Vector3(second * 15f, 0f, 0f), Speed = 15f, ToGoal = 900f };
        }

        private static ChaseEnd Run(ChaseWatch watch, Func<float, ChaseSight> see, float seconds, out float at)
        {
            for (at = 0f; at < seconds; at += Dt)
            {
                ChaseEnd end = watch.Tick(see(at), Dt);
                if (end != ChaseEnd.None) return end;
            }
            return ChaseEnd.None;
        }

        // ------------------------------------------------------------------ chases

        [Test]
        public void AVanThatDrivesIsLeftAlone()
        {
            float at;
            Assert.That(Run(new ChaseWatch(), Driving, 600f, out at), Is.EqualTo(ChaseEnd.None));
        }

        [Test]
        public void EveryWayToStopAVanEndsTheChase()
        {
            float at;
            Assert.That(Run(new ChaseWatch(), t => { ChaseSight s = Driving(t); s.DriverDown = t > 5f; return s; }, 60f, out at), Is.EqualTo(ChaseEnd.DriverDown));
            Assert.That(at, Is.LessThan(6f));
            Assert.That(Run(new ChaseWatch(), t => { ChaseSight s = Driving(t); s.DriverOut = t > 5f; return s; }, 60f, out at), Is.EqualTo(ChaseEnd.DriverOut));
            Assert.That(Run(new ChaseWatch(), t => { ChaseSight s = Driving(t); s.PlayerInside = t > 5f; return s; }, 60f, out at), Is.EqualTo(ChaseEnd.PlayerInside));
            Assert.That(Run(new ChaseWatch(), t => { ChaseSight s = Driving(t); s.ToGoal = 900f - t * 15f; return s; }, 90f, out at), Is.EqualTo(ChaseEnd.Arrived));
        }

        [Test]
        public void AVanThatStandsStillTenSecondsHasStopped()
        {
            float at;
            Assert.That(Run(new ChaseWatch(), t => new ChaseSight { Speed = 0.4f, ToGoal = 900f }, 60f, out at), Is.EqualTo(ChaseEnd.StoodStill));
            Assert.That(at, Is.EqualTo(10f).Within(0.3f));
            // A red light is not a stop: it moves again after six seconds.
            Assert.That(Run(new ChaseWatch(), t => { ChaseSight s = Driving(t); s.Speed = t % 12f < 6f ? 0f : 15f; return s; }, 120f, out at), Is.EqualTo(ChaseEnd.None));
        }

        [Test]
        public void AFlippedOrWedgedVanHasStopped()
        {
            float at;
            Assert.That(Run(new ChaseWatch(), t => { ChaseSight s = Driving(t); s.Flipped = t > 4f; return s; }, 60f, out at), Is.EqualTo(ChaseEnd.Flipped));
            Assert.That(at, Is.LessThan(8f));
            // It pushes back and forth against a wall: never still, never away.
            Assert.That(Run(new ChaseWatch(), t => new ChaseSight { At = new Vector3(Mathf.Sin(t) * 4f, 0f, 0f), Speed = 4f, ToGoal = 900f }, 60f, out at), Is.EqualTo(ChaseEnd.Wedged));
            Assert.That(at, Is.LessThan(27f));
        }

        [Test]
        public void AnEndNeverChangesBack()
        {
            ChaseWatch w = new ChaseWatch();
            Assert.That(w.Tick(new ChaseSight { DriverDown = true, ToGoal = 900f }, Dt), Is.EqualTo(ChaseEnd.DriverDown));
            Assert.That(w.Tick(Driving(1f), Dt), Is.EqualTo(ChaseEnd.DriverDown));
        }

        [Test]
        public void TheTruckOnlyWaitsWhileThePlayerIsNear()
        {
            float at;
            ChaseWatch w = new ChaseWatch { StillFor = StoryRules.TruckStill(false) };
            Assert.That(Run(w, t => new ChaseSight { ToGoal = 900f, HoldStill = t < 30f }, 60f, out at), Is.EqualTo(ChaseEnd.StoodStill));
            Assert.That(at, Is.EqualTo(36f).Within(0.4f));
            Assert.That(StoryRules.TruckStill(true), Is.LessThan(StoryRules.TruckStill(false)));
            Assert.That(StoryRules.Crippled(2, 1f, false) && StoryRules.Crippled(0, 0.4f, false) && StoryRules.Crippled(0, 1f, true), Is.True);
            Assert.That(StoryRules.Crippled(1, 0.9f, false), Is.False);
        }

        [Test]
        public void TheCourierDoesNotFleeForEver()
        {
            Assert.That(StoryRules.CourierGivesUp(StoryRules.CourierDrives, 0, 1f, ChaseEnd.None), Is.True);
            Assert.That(StoryRules.CourierGivesUp(5f, 2, 1f, ChaseEnd.None), Is.True);
            Assert.That(StoryRules.CourierGivesUp(5f, 0, 1f, ChaseEnd.StoodStill), Is.True);
            Assert.That(StoryRules.CourierGivesUp(5f, 0, 1f, ChaseEnd.None), Is.False);
            Assert.That(StoryRules.CourierDrives, Is.InRange(30f, 90f));
        }

        // ------------------------------------------------------------------ clocks and last foes

        [Test]
        public void TheAmbulanceClockIsFair()
        {
            Assert.That(StoryRules.CanalSeconds(500f), Is.EqualTo(300f));
            Assert.That(StoryRules.CanalSeconds(6000f), Is.GreaterThan(500f));
            Assert.That(StoryRules.CanalWay(-200f, 300f, 700f), Is.EqualTo(1200f));
            Assert.That(StoryRules.ClockHolds(false, 0f, false), Is.True, "out of the ambulance");
            Assert.That(StoryRules.ClockHolds(true, 0f, true), Is.True, "pinned down");
            Assert.That(StoryRules.ClockHolds(true, 12f, true), Is.False, "driving on");
        }

        [Test]
        public void TheLastFoesAreBroughtOnlyAfterALongCalm()
        {
            Assert.That(StoryRules.BringFoes(20f, 500f), Is.False);
            Assert.That(StoryRules.BringFoes(50f, 30f), Is.False);
            Assert.That(StoryRules.BringFoes(50f, 120f), Is.True);
            Assert.That(StoryRules.BringFoes(95f, 10f), Is.True);
        }

        [Test]
        public void TheChaseLineAndTheRetryOfferReadWell()
        {
            Assert.That(StoryRules.ChaseLine("the van", 60f, 0f), Is.Empty);
            Assert.That(StoryRules.ChaseLine("the van", 204f, 0f), Is.EqualTo("Catch up: the van is 200 m away"));
            Assert.That(StoryRules.ChaseLine("the van", 340f, 3f), Does.StartWith("You are losing the van"));
            Assert.That(StoryRules.ChaseBar(50f, 0f), Is.EqualTo(1f));
            Assert.That(StoryRules.ChaseBar(340f, StoryRules.LoseSeconds), Is.EqualTo(0f));
            Assert.That(StoryRules.RetryText("Glass City Riot", 0), Is.EqualTo("Glass City Riot"));
            Assert.That(StoryRules.RetryText("Glass City Riot", 2), Does.Contain("last part").And.Contain("Glass City Riot"));
        }

        // ------------------------------------------------------------------ the ending

        private static void Readable(string text, string where)
        {
            foreach (char c in text) Assert.That((int)c, Is.InRange(32, 126), where + ": \"" + text + "\"");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheEndingTellsWhatBecameOfEverybody(bool power)
        {
            foreach (string name in StoryEndingText.People)
            {
                int shots = 0;
                foreach (EndingShot s in StoryEndingText.Shots)
                {
                    bool named = false;
                    foreach (EndingLine line in s.Lines(power)) named |= line.Text.Contains(name);
                    if (named) shots++;
                }
                Assert.That(shots, Is.EqualTo(1), name);
            }
            foreach (EndingShot s in StoryEndingText.Shots)
            {
                Assert.That(s.Lines(power), Is.Not.Empty, s.Id);
                foreach (EndingLine line in s.Lines(power))
                {
                    Readable(line.Text, s.Id);
                    Assert.That(line.Speaker, Is.EqualTo("Luma").Or.EqualTo("Malik"));
                    Assert.That(line.Text.Length, Is.InRange(10, 100), line.Text);
                    Assert.That(line.Text.Length / line.Seconds, Is.LessThan(21f), "too fast to read: " + line.Text);
                }
            }
            Readable(StoryEndingText.Title(power) + StoryEndingText.Sub(power), "card");
        }

        [Test]
        public void TheEndingIsOneToOneAndAHalfMinutesAtSevenPlacesAtSunrise()
        {
            Assert.That(StoryEndingText.Total(false), Is.InRange(60f, 95f), "mercy");
            Assert.That(StoryEndingText.Total(true), Is.InRange(60f, 95f), "power");
            Assert.That(StoryEndingText.Places(), Is.InRange(5, 7));
            Assert.That(StoryEndingText.Shots[StoryEndingText.Shots.Length - 1].View, Is.EqualTo(EndingView.Dawn));
            HashSet<string> ids = new HashSet<string>();
            foreach (EndingShot s in StoryEndingText.Shots)
            {
                Assert.That(ids.Add(s.Id), Is.True, s.Id);
                Assert.That(s.Hour, Is.InRange(6.3f, 7.3f), s.Id);
                Assert.That(s.Fov, Is.InRange(25f, 60f), s.Id);
                if (s.View == EndingView.Person) Assert.That(s.Who, Is.Not.Empty, s.Id);
            }
            Assert.That(StoryEndingText.Next.Length % 2, Is.EqualTo(0));
            Assert.That(StoryEndingText.Next.Length, Is.GreaterThanOrEqualTo(8));
            foreach (string row in StoryEndingText.Next) Readable(row, "next");
        }

        [Test]
        public void MercyAndPowerAreTwoDifferentFilms()
        {
            foreach (EndingShot s in StoryEndingText.Shots)
                for (int i = 0; i < Mathf.Min(s.Mercy.Length, s.Power.Length); i++)
                    Assert.That(s.Mercy[i].Text, Is.Not.EqualTo(s.Power[i].Text), s.Id);
            Assert.That(StoryEndingText.Title(true), Is.Not.EqualTo(StoryEndingText.Title(false)));
        }

        [Test]
        public void CamerasAndPeopleOfTheEndingStandOutsideTheHouses()
        {
            CityLayout world = new CityLayout(61724);
            world.Generate();
            List<VenueBinding04C> venues = InhabitedCityBindings04C.Select(world, InhabitedCityBindings04CTests.ReadCatalog());
            Assert.That(world.ApplyProfile04O(CityRevision04O.GothicCivicH5, venues), Is.True);
            foreach (EndingShot s in StoryEndingText.Shots)
            {
                Vector3 site = s.Site.Length > 0 ? world.Site(s.Site).Position : Vector3.zero;
                if (s.View == EndingView.Place)
                {
                    for (int k = 0; k <= 4; k++)
                        Assert.That(world.IsInsideBuilding(site + Vector3.Lerp(s.From, s.To, k / 4f), 0.5f), Is.False, s.Id + " camera " + k);
                }
                else if (s.View == EndingView.Person)
                {
                    Assert.That(world.IsInsideBuilding(s.Spot, 0.3f), Is.False, s.Id + " person");
                    Assert.That(world.IsInsideBuilding(s.Spot - MathUtil.DirFromYaw(s.Yaw) * (s.Distance + 0.4f), 0.2f), Is.False, s.Id + " camera");
                }
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheMusicIsCleanAndLoopsWithoutAClick(bool power)
        {
            const int rate = 6000;
            float[] a = StoryEndingMusic.Render(power, rate);
            Assert.That(a.Length, Is.EqualTo((int)(StoryEndingMusic.ChordSeconds * StoryEndingMusic.Chords * rate)));
            float peak = 0f, step = 0f;
            double sum = 0.0;
            for (int i = 0; i < a.Length; i++)
            {
                Assert.That(float.IsNaN(a[i]) || float.IsInfinity(a[i]), Is.False);
                peak = Mathf.Max(peak, Mathf.Abs(a[i]));
                step = Mathf.Max(step, Mathf.Abs(a[i] - a[(i + a.Length - 1) % a.Length]));
                sum += a[i] * a[i];
            }
            Assert.That(peak, Is.InRange(0.7f, 0.85f));
            Assert.That(Math.Sqrt(sum / a.Length), Is.GreaterThan(0.08), "audible");
            Assert.That(Mathf.Abs(a[0] - a[a.Length - 1]), Is.LessThanOrEqualTo(step), "the seam is no larger than any other step");
        }

        // ------------------------------------------------------------------ the credits

        private static string AllCredits()
        {
            StringBuilder all = new StringBuilder();
            foreach (CreditRow row in CreditsText.Rows) all.Append(row.Text).Append('\n');
            return all.ToString();
        }

        [Test]
        public void TheCreditsAreFullAndPlain()
        {
            Assert.That(CreditsText.Rows.Length, Is.GreaterThan(40));
            foreach (CreditRow row in CreditsText.Rows)
            {
                Readable(row.Text, "credits");
                Assert.That(row.Text.Length, Is.LessThan(100), row.Text);
                Assert.That(row.Text.Length > 0, Is.EqualTo(row.Kind != CreditKind.Gap));
            }
            Assert.That(CreditsText.Rows[0].Kind, Is.EqualTo(CreditKind.Title));
            Assert.That(AllCredits(), Does.Contain("Created and directed by Tyler").And.Contain("AI"));
        }

        [Test]
        public void EveryCreatorOfTheArtFoldersIsNamed()
        {
            string all = AllCredits(), assets = Path.Combine(Directory.GetCurrentDirectory(), "Assets/NeonSyndicate");
            Assert.That(all, Does.Contain("Hair 17, by culturalibre").And.Contain("Skintight body suit, by TioMegamanX"));
            HashSet<string> names = new HashSet<string>();
            foreach (string file in Directory.GetFiles(Path.Combine(assets, "Art/LiveCast"), "CREDITS.txt", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(file), @": (\w+) \(MakeHuman community"))
                    names.Add(m.Groups[1].Value);
            Assert.That(names, Has.Count.GreaterThanOrEqualTo(6));
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(assets, "Resources/Look/CREDITS_surfaces.txt")), @", by ([^|]+?) \|"))
                foreach (string name in m.Groups[1].Value.Split(',')) names.Add(name.Trim());
            Assert.That(names, Has.Count.GreaterThanOrEqualTo(15));
            foreach (string name in names) Assert.That(all, Does.Contain(name));
        }

        [Test]
        public void ThePageRollsAboutAMinuteAndReachesTheEnd()
        {
            const float page = 1080f;
            Assert.That(CreditsText.Seconds, Is.InRange(50f, 75f));
            Assert.That(CreditsText.Scrolled(0f, page), Is.EqualTo(0f));
            float last = 0f;
            for (float t = 1f; t <= CreditsText.Seconds; t += 1f)
            {
                float now = CreditsText.Scrolled(t, page);
                Assert.That(now, Is.GreaterThan(last));
                Assert.That(now - last, Is.LessThan(90f), "slow enough to read");
                last = now;
            }
            Assert.That(page * CreditsText.StartAt + CreditsText.Length() - last, Is.EqualTo(0f).Within(1f), "the last row has left the page");
        }
    }
}
