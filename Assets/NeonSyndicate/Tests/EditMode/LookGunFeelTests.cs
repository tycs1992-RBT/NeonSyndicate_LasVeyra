using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// How the guns handle: every maker has its own complete row, patterns are bounded, repeatable and return, aiming is
    /// never wider than the hip, the perfect moment is fair, a gun can always fire again within two seconds, the aim help
    /// never leaves its cone and "off" means off.
    /// </summary>
    public sealed class LookGunFeelTests
    {
        private static readonly CrystalBehavior[] Guns =
        {
            CrystalBehavior.Shardwake, CrystalBehavior.PrismThread, CrystalBehavior.GyreCrescent, CrystalBehavior.Sunderheart, CrystalBehavior.MirageChoir, CrystalBehavior.Mirrorwake
        };

        // ------------------------------------------------------------------ tables

        [Test]
        public void EveryMakerHasACompleteRowInTheOrderOfTheMakers()
        {
            string[] names = { "Saltglass", "Brassjaw", "Veyra", "Cinderline", "Dunehold", "Oddwire" };
            Assert.That(System.Enum.GetValues(typeof(LootMaker)).Length, Is.EqualTo(names.Length), "a new maker needs a row in GunFeelRules");
            Assert.That(GunFeelRules.MakerRows, Is.EqualTo(names.Length + 1));
            for (int i = 0; i < GunFeelRules.MakerRows; i++)
            {
                GunMakerFeel m = GunFeelRules.Maker(i);
                if (i < names.Length)
                {
                    Assert.That(((LootMaker)i).ToString(), Is.EqualTo(names[i]));
                    Assert.That(m.Name, Is.EqualTo(names[i]));
                }
                Assert.That(m.Line, Is.Not.Empty);
                Assert.That(m.Up, Is.InRange(0.4f, 2f), m.Name);
                Assert.That(m.Side, Is.InRange(0f, 1f), m.Name);
                Assert.That(m.Recover, Is.InRange(3f, 20f), m.Name);
                Assert.That(m.Stay, Is.InRange(0f, 0.6f), m.Name);
                Assert.That(m.StaySide, Is.InRange(0f, 0.6f), m.Name);
                Assert.That(m.Push, Is.InRange(0.01f, 0.2f), m.Name);
                Assert.That(m.First, Is.InRange(0.2f, 1f), m.Name);
                Assert.That(m.Rumble, Is.GreaterThan(0f), m.Name);
                Assert.That(m.PerfectAt + m.PerfectWide, Is.LessThan(0.95f), m.Name);
            }
            Assert.That(GunFeelRules.Maker(-1), Is.SameAs(GunFeelRules.Maker(GunFeelRules.NoMaker)));
            Assert.That(GunFeelRules.Maker(99), Is.SameAs(GunFeelRules.Maker(GunFeelRules.NoMaker)));
        }

        [Test]
        public void EveryKindOfGunHasACompleteRow()
        {
            Assert.That(System.Enum.GetValues(typeof(CrystalBehavior)).Length, Is.EqualTo(GunFeelRules.KindRows - 4), "a new kind needs a row in GunFeelRules");
            for (int i = 0; i < GunFeelRules.KindRows; i++)
            {
                GunKindFeel k = GunFeelRules.Kind((CrystalBehavior)i);
                Assert.That(k.Kick, Is.InRange(0.3f, 5f));
                Assert.That(k.Aim, Is.GreaterThan(0f).And.LessThan(k.Hip));
                Assert.That(k.Punch, Is.GreaterThan(0f));
                Assert.That(k.Low + k.High, Is.InRange(0.1f, 1.5f), "every gun rumbles");
                Assert.That(k.Seconds, Is.InRange(0.04f, 0.3f));
                Assert.That(k.Reload, Is.InRange(0.8f, GunReloadRules.LongestReload));
            }
        }

        [Test]
        public void MakersFeelDifferent()
        {
            GunMakerFeel glass = GunFeelRules.Maker((int)LootMaker.Saltglass), brass = GunFeelRules.Maker((int)LootMaker.Brassjaw), cinder = GunFeelRules.Maker((int)LootMaker.Cinderline);
            Assert.That(brass.Up, Is.GreaterThan(glass.Up * 2f), "Brassjaw pushes hard, Saltglass hardly");
            Assert.That(brass.Recover, Is.LessThan(glass.Recover * 0.5f), "Brassjaw comes back slowly");
            Assert.That(brass.Push, Is.GreaterThan(cinder.Push * 3f), "a push, not a snap");
            Assert.That(glass.Stay, Is.EqualTo(0f), "Saltglass goes straight back to zero");
            Assert.That(cinder.Stay, Is.GreaterThan(0.35f), "Cinderline climbs");
            Assert.That(cinder.Reload, Is.LessThan(glass.Reload));
            for (int a = 0; a < GunFeelRules.NoMaker; a++)
            for (int b = a + 1; b < GunFeelRules.NoMaker; b++)
            {
                float apart = 0f;
                for (int s = 0; s < 10; s++)
                {
                    float ua, sa, ub, sb;
                    GunFeelRules.Kick(CrystalBehavior.Shardwake, a, s, false, false, 1f, 1f, out ua, out sa);
                    GunFeelRules.Kick(CrystalBehavior.Shardwake, b, s, false, false, 1f, 1f, out ub, out sb);
                    apart += Mathf.Abs(ua - ub) + Mathf.Abs(sa - sb);
                }
                Assert.That(apart, Is.GreaterThan(1.2f), (LootMaker)a + " and " + (LootMaker)b + " kick alike");
            }
        }

        // ------------------------------------------------------------------ recoil

        [Test]
        public void PatternsAreBoundedAndTheSameEveryTime()
        {
            for (int m = 0; m < GunFeelRules.MakerRows; m++)
            for (int s = 0; s < 60; s++)
            {
                float up = GunFeelRules.PatternUp(m, s), side = GunFeelRules.PatternSide(m, s);
                Assert.That(up, Is.InRange(0.2f, 1.8f), m + " shot " + s);
                Assert.That(side, Is.InRange(-1f, 1f), m + " shot " + s);
                Assert.That(GunFeelRules.PatternUp(m, s), Is.EqualTo(up));
                Assert.That(GunFeelRules.PatternSide(m, s), Is.EqualTo(side));
            }
            for (int s = 0; s < 8; s++) Assert.That(GunFeelRules.PatternSide((int)LootMaker.Oddwire, s + 8), Is.EqualTo(GunFeelRules.PatternSide((int)LootMaker.Oddwire, s)), "Oddwire's loop has eight steps");
            for (int s = 0; s < 20; s++) Assert.That(GunFeelRules.PatternSide((int)LootMaker.Dunehold, s), Is.GreaterThan(0f), "Dunehold always rolls the same way");
            for (int s = 0; s < 20; s++) Assert.That(GunFeelRules.PatternSide((int)LootMaker.Cinderline, s) * GunFeelRules.PatternSide((int)LootMaker.Cinderline, s + 1), Is.LessThan(0f), "Cinderline zigzags");
        }

        /// <summary>Fires a burst and lets go; returns how far the view itself was moved and the highest point of the kick.</summary>
        private static float Burst(GunRecoil r, int maker, CrystalBehavior b, int shots, float every, float fps, float after, out float peak)
        {
            float view = 0f, clock = 0f, next = 0f, dt = 1f / fps;
            int shot = 0;
            peak = 0f;
            while (clock < shots * every + after)
            {
                if (shot < shots && clock >= next)
                {
                    float up, side;
                    GunFeelRules.Kick(b, maker, shot, false, false, 1f, 1f, out up, out side);
                    r.Kick(up, side, GunFeelRules.Maker(maker));
                    shot++;
                    next += every;
                }
                float climb, roll;
                r.Step(dt, out climb, out roll);
                view += climb;
                peak = Mathf.Max(peak, view + r.Up);
                clock += dt;
            }
            return view;
        }

        [Test]
        public void EveryKickComesBackAndTheClimbIsLimited()
        {
            for (int m = 0; m < GunFeelRules.MakerRows; m++)
            foreach (CrystalBehavior b in Guns)
            {
                GunRecoil r = new GunRecoil();
                float peak;
                float view = Burst(r, m, b, 40, 0.25f, 60f, 1.6f, out peak);
                Assert.That(Mathf.Abs(r.Up), Is.LessThan(0.02f), GunFeelRules.Maker(m).Name + " " + b + " still up");
                Assert.That(Mathf.Abs(r.Side), Is.LessThan(0.02f), GunFeelRules.Maker(m).Name + " " + b + " still sideways");
                Assert.That(view, Is.InRange(0f, GunFeelRules.MaxClimb + 0.6f), GunFeelRules.Maker(m).Name + " " + b + " climbed too far");
                Assert.That(peak, Is.GreaterThan(0.2f), "the kick can be seen");
                if (m == (int)LootMaker.Saltglass) Assert.That(view, Is.EqualTo(0f).Within(1e-4f), "Saltglass leaves nothing behind");
                if (m == (int)LootMaker.Cinderline) Assert.That(view, Is.GreaterThan(3f), "Cinderline must be pulled down");
            }
        }

        [Test]
        public void RecoilIsTheSameAtAnyFrameRate()
        {
            for (int m = 0; m < GunFeelRules.NoMaker; m++)
            {
                float peakA, peakB;
                float a = Burst(new GunRecoil(), m, CrystalBehavior.Shardwake, 8, 0.25f, 30f, 1f, out peakA);
                float b = Burst(new GunRecoil(), m, CrystalBehavior.Shardwake, 8, 0.25f, 144f, 1f, out peakB);
                Assert.That(a, Is.EqualTo(b).Within(0.05f), GunFeelRules.Maker(m).Name);
                Assert.That(peakA, Is.EqualTo(peakB).Within(0.45f), GunFeelRules.Maker(m).Name);
            }
        }

        [Test]
        public void PullingDownIsNeitherLostNorDoubled()
        {
            GunRecoil r = new GunRecoil();
            r.Kick(2f, 0f, GunFeelRules.Maker((int)LootMaker.Brassjaw));
            float climb, roll, view = 0f;
            for (int i = 0; i < 12; i++)
            {
                r.Step(1f / 60f, out climb, out roll);
                view += climb;
            }
            float before = view + r.Up;
            Assert.That(before, Is.GreaterThan(0.8f));
            // The player pulls down by half a degree: the picture moves by exactly that.
            float eaten = r.PullDown(0.5f);
            view -= 0.5f - eaten;
            Assert.That(view + r.Up, Is.EqualTo(before - 0.5f).Within(1e-4f));
            // And afterwards nothing sinks below where he would have been without the kick.
            for (int i = 0; i < 200; i++)
            {
                r.Step(1f / 60f, out climb, out roll);
                view += climb;
            }
            Assert.That(view + r.Up, Is.GreaterThan(-0.01f), "recovery took the pull a second time");
            Assert.That(r.PullDown(-1f), Is.EqualTo(0f), "looking up is never touched");
            GunRecoil s = new GunRecoil();
            s.Kick(1f, 1f, GunFeelRules.Maker((int)LootMaker.Dunehold));
            for (int i = 0; i < 8; i++) s.Step(1f / 60f, out climb, out roll);
            float right = s.Side;
            Assert.That(right, Is.GreaterThan(0.1f));
            Assert.That(s.PullSide(0.05f), Is.EqualTo(0f), "turning with the roll is untouched");
            Assert.That(s.PullSide(-0.05f), Is.EqualTo(-0.05f).Within(1e-5f));
            Assert.That(s.Side, Is.EqualTo(right - 0.05f).Within(1e-5f));
        }

        [Test]
        public void TheBeamPushesHarderTheLongerItBurns()
        {
            Assert.That(GunFeelRules.BeamGrow(0f), Is.EqualTo(0f));
            Assert.That(GunFeelRules.BeamGrow(1f), Is.InRange(0.3f, 0.7f));
            Assert.That(GunFeelRules.BeamGrow(9f), Is.EqualTo(1f));
            GunRecoil r = new GunRecoil();
            GunMakerFeel m = GunFeelRules.Maker((int)LootMaker.Veyra);
            float climb, roll, last = 0f;
            for (int i = 0; i < 120; i++)
            {
                r.Hold(1.1f * GunFeelRules.BeamGrow(i / 60f), 0f, 1f / 60f, m);
                r.Step(1f / 60f, out climb, out roll);
                Assert.That(r.Up, Is.GreaterThanOrEqualTo(last - 1e-4f));
                last = r.Up;
            }
            Assert.That(last, Is.InRange(0.7f, 1.2f));
            for (int i = 0; i < 90; i++) r.Step(1f / 60f, out climb, out roll);
            Assert.That(r.Up, Is.LessThan(0.02f), "the push ends with the beam");
        }

        // ------------------------------------------------------------------ spread

        [Test]
        public void AimedIsNeverWiderThanTheHip()
        {
            float[] speeds = { 0f, 2f, 6f, 12f }, blooms = { 0f, 1f, 3f }, rests = { 0f, 0.5f, 1f }, steady = { 0.6f, 1f, 1.5f };
            foreach (CrystalBehavior b in Guns)
            for (int m = -1; m < GunFeelRules.MakerRows; m++)
            foreach (float v in speeds) foreach (float bloom in blooms) foreach (float rest in rests) foreach (float s in steady)
            {
                float hip = GunFeelRules.Spread(b, m, false, v, false, bloom, rest, s), aim = GunFeelRules.Spread(b, m, true, v, false, bloom, rest, s);
                Assert.That(aim, Is.LessThanOrEqualTo(hip), b + " maker " + m);
                Assert.That(hip, Is.InRange(0f, GunFeelRules.MaxSpread));
                Assert.That(GunFeelRules.Spread(b, m, false, v, true, bloom, rest, s), Is.LessThanOrEqualTo(hip), "crouching never makes it worse");
                Assert.That(GunFeelRules.Spread(b, m, false, v + 1f, false, bloom, rest, s), Is.GreaterThanOrEqualTo(hip), "moving never makes it better");
                Assert.That(GunFeelRules.Spread(b, m, false, v, false, bloom, 1f, s), Is.LessThanOrEqualTo(GunFeelRules.Spread(b, m, false, v, false, bloom, 0f, s)), "the first shot is the best one");
            }
        }

        [Test]
        public void TheConeOpensWithFireAndClosesAgain()
        {
            for (int m = 0; m < GunFeelRules.MakerRows; m++)
            {
                float bloom = 0f;
                for (int i = 0; i < 12; i++)
                {
                    float before = bloom;
                    bloom = GunFeelRules.AddBloom(CrystalBehavior.Shardwake, m, bloom, false);
                    Assert.That(bloom, Is.GreaterThanOrEqualTo(before));
                    bloom = Mathf.MoveTowards(bloom, 0f, 0.25f * GunFeelRules.BloomClose(m, 0.1f));
                }
                if (m == (int)LootMaker.Saltglass) Assert.That(bloom, Is.EqualTo(0f), "Saltglass has closed again before the next shot");
                else Assert.That(bloom, Is.GreaterThan(0.05f), GunFeelRules.Maker(m).Name + " opens in a burst");
                Assert.That(bloom, Is.LessThan(4f));
                Assert.That(GunFeelRules.BloomClose(m, 1f), Is.GreaterThan(GunFeelRules.BloomClose(m, 0.1f)));
            }
            Assert.That(GunFeelRules.Rest(0f), Is.EqualTo(0f));
            Assert.That(GunFeelRules.Rest(2f), Is.EqualTo(1f));
        }

        [Test]
        public void TheCrosshairShowsTheTrueEdge()
        {
            // Half the view angle reaches exactly to the edge of the screen.
            Assert.That(GunFeelRules.ConePixels(30f, 1080f, 60f), Is.EqualTo(540f).Within(0.5f));
            Assert.That(GunFeelRules.ConePixels(0f, 1080f, 60f), Is.EqualTo(0f));
            Assert.That(GunFeelRules.ConePixels(1f, 1080f, 30f), Is.GreaterThan(GunFeelRules.ConePixels(1f, 1080f, 60f)), "zoomed in the same cone looks bigger");
        }

        // ------------------------------------------------------------------ reload

        [Test]
        public void EveryReloadIsShortEvenAfterAMiss()
        {
            foreach (CrystalBehavior b in Guns)
            for (int m = 0; m < GunFeelRules.MakerRows; m++)
            for (float heat = 0.05f; heat <= 1f; heat += 0.19f)
            {
                float s = GunReloadRules.Seconds(b, m, heat), cost = GunReloadRules.Cost(s);
                Assert.That(s, Is.InRange(0.5f, GunReloadRules.LongestReload));
                Assert.That(cost, Is.InRange(0.05f, GunReloadRules.MissCost));
                Assert.That(s + cost, Is.LessThanOrEqualTo(2f), b + " maker " + m + ": a gun fires again within two seconds");
            }
            Assert.That(GunReloadRules.Seconds(CrystalBehavior.Shardwake, 0, 0.1f), Is.LessThan(GunReloadRules.Seconds(CrystalBehavior.Shardwake, 0, 1f)), "a cool gun is quicker");
        }

        [Test]
        public void ThePerfectMomentIsFair()
        {
            foreach (CrystalBehavior b in Guns)
            for (int m = 0; m < GunFeelRules.MakerRows; m++)
            for (int n = 0; n < 9; n++)
            foreach (float heat in new[] { 0.1f, 1f })
            {
                float s = GunReloadRules.Seconds(b, m, heat), from, to;
                GunReloadRules.Zone(m, n, s, out from, out to);
                Assert.That(from * s, Is.GreaterThan(0.18f), "time to see it coming");
                Assert.That((to - from) * s, Is.InRange(GunReloadRules.ShortestPerfect - 0.001f, 0.4f), "wide enough to hit, too narrow to mash");
                Assert.That(to, Is.LessThan(0.96f));
                Assert.That(GunReloadRules.Press((from + to) * 0.5f, from, to, false), Is.EqualTo(GunReloadPress.Perfect));
                Assert.That(GunReloadRules.Press(from - 0.02f, from, to, false), Is.EqualTo(GunReloadPress.Missed));
                Assert.That(GunReloadRules.Press(to + 0.02f, from, to, false), Is.EqualTo(GunReloadPress.Missed));
                Assert.That(GunReloadRules.Press((from + to) * 0.5f, from, to, true), Is.EqualTo(GunReloadPress.Ignored), "one try per reload");
                Assert.That(GunReloadRules.Press(0.02f, from, to, false), Is.EqualTo(GunReloadPress.Ignored), "the starting press may bounce");
            }
            float a0, a1, b0, b1;
            GunReloadRules.Zone((int)LootMaker.Oddwire, 0, 1.3f, out a0, out a1);
            GunReloadRules.Zone((int)LootMaker.Oddwire, 1, 1.3f, out b0, out b1);
            Assert.That(b0, Is.Not.EqualTo(a0), "Oddwire moves its moment");
            GunReloadRules.Zone((int)LootMaker.Oddwire, 4, 1.3f, out b0, out b1);
            Assert.That(b0, Is.EqualTo(a0), "in a loop of four");
        }

        [Test]
        public void TheVentCanEndEarlyTakeLongerOrBeBrokenOff()
        {
            CrystalHeat h = new CrystalHeat();
            h.Add(7, 1.2f, 2f);
            Assert.That(h.IsVenting(7), Is.True);
            h.SetVentLength(7, 1.4f);
            Assert.That(h.VentTotalOf(7), Is.EqualTo(1.4f).Within(1e-5f));
            h.Tick(0.7f);
            Assert.That(h.HeatOf(7), Is.EqualTo(0.5f).Within(0.001f));
            h.ExtendVent(7, 0.3f);
            Assert.That(h.HeatOf(7), Is.EqualTo(0.5f).Within(0.001f), "a miss never heats the gun");
            h.Tick(0.01f);
            Assert.That(h.HeatOf(7), Is.LessThan(0.5f).And.GreaterThan(0.48f), "no jump on the next frame either");
            Assert.That(h.VentLeftOf(7), Is.EqualTo(0.99f).Within(0.001f));
            h.Tick(0.5f);
            float left = h.HeatOf(7);
            Assert.That(h.CutVent(7), Is.True);
            Assert.That(h.CanFire(7), Is.True, "broken off: it can fire");
            Assert.That(h.HeatOf(7), Is.EqualTo(left).Within(1e-5f), "and keeps what has been vented");
            Assert.That(left, Is.LessThan(0.3f));
            h.Add(7, 1f, 2f);
            Assert.That(h.FinishVent(7), Is.True);
            Assert.That(h.CanFire(7), Is.True);
            Assert.That(h.HeatOf(7), Is.EqualTo(0f));
            Assert.That(h.FinishVent(7), Is.False);
            Assert.That(h.CutVent(99), Is.False);
            Assert.That(GunReloadRules.DodgeCancels(0.5f), Is.False, "not before the fresh crystal is in");
            Assert.That(GunReloadRules.DodgeCancels(0.7f), Is.True);
        }

        [Test]
        public void AnEmptyPoolFeedsTheNextShotWithinTwoSeconds()
        {
            foreach (CrystalBehavior b in Guns)
            {
                float charge = 0f, t = 0f, need = GunReloadRules.Need(b);
                Assert.That(need, Is.GreaterThanOrEqualTo(CrystalCombatPolicy04F.ShotCost(b, false)));
                while (charge < need && t < 5f)
                {
                    float add = GunReloadRules.Trickle(charge, need, t, 1f / 60f);
                    Assert.That(add, Is.LessThan(6f), "the pool's own cap per gift");
                    charge += add;
                    t += 1f / 60f;
                }
                Assert.That(t, Is.LessThan(2f), b.ToString());
                Assert.That(charge, Is.LessThan(need + 1f), "it never fills further: melee does that");
                Assert.That(GunReloadRules.Trickle(need, need, 9f, 0.02f), Is.EqualTo(0f));
            }
        }

        // ------------------------------------------------------------------ aim help

        [Test]
        public void OffMeansOff()
        {
            foreach (CrystalBehavior b in Guns)
            foreach (bool aiming in new[] { true, false })
            for (float angle = 0f; angle < 20f; angle += 1f)
            {
                Assert.That(AimHelpRules.Slow(AimHelpLevel.Off, b, aiming, angle, 2f), Is.EqualTo(1f));
                Assert.That(AimHelpRules.Follow(AimHelpLevel.Off, b, aiming, angle, 2f), Is.EqualTo(0f));
                Assert.That(AimHelpRules.Pull(AimHelpLevel.Off, b, aiming, angle, 2f), Is.EqualTo(0f));
                Assert.That(AimHelpRules.SnapCone(AimHelpLevel.Off, b), Is.EqualTo(0f));
                Assert.That(AimHelpRules.Magnet(AimHelpLevel.Off, b, aiming), Is.EqualTo(0f));
            }
            Assert.That(AimHelpRules.FromOld(false), Is.EqualTo(AimHelpLevel.Off));
            Assert.That(AimHelpRules.FromOld(true), Is.EqualTo(AimHelpLevel.Strong));
            Assert.That(AimHelpRules.Level(-4), Is.EqualTo(AimHelpLevel.Off));
            Assert.That(AimHelpRules.Level(9), Is.EqualTo(AimHelpLevel.Strong));
            AimHelpLevel l = AimHelpLevel.Strong;
            for (int i = 0; i < 3; i++) l = AimHelpRules.Next(l);
            Assert.That(l, Is.EqualTo(AimHelpLevel.Strong), "the button runs through all three");
        }

        [Test]
        public void TheHelpNeverLeavesItsCone()
        {
            foreach (CrystalBehavior b in Guns)
            foreach (AimHelpLevel level in new[] { AimHelpLevel.Light, AimHelpLevel.Strong })
            {
                Assert.That(AimHelpRules.SnapCone(level, b), Is.InRange(3f, AimHelpRules.MaxSnap));
                Assert.That(AimHelpRules.Magnet(level, b, true), Is.InRange(0.1f, 1.2f), "at most 1.2 degrees while aiming");
                Assert.That(AimHelpRules.Magnet(level, b, false), Is.LessThan(AimHelpRules.Magnet(level, b, true)));
                float edge = AimHelpRules.SlowCone(level, true, 2f);
                Assert.That(AimHelpRules.Slow(level, b, true, edge + 0.01f, 2f), Is.EqualTo(1f));
                Assert.That(AimHelpRules.Pull(level, b, true, edge + 0.01f, 2f), Is.EqualTo(0f));
                Assert.That(AimHelpRules.Follow(level, b, true, edge + 1.01f, 2f), Is.EqualTo(0f));
                Assert.That(AimHelpRules.Slow(level, b, true, 0f, 2f), Is.InRange(0.3f, 0.9f), "slower over the target, never stuck");
                Assert.That(AimHelpRules.Slow(level, b, false, 0f, 2f), Is.GreaterThan(AimHelpRules.Slow(level, b, true, 0f, 2f)), "weaker from the hip");
                Assert.That(AimHelpRules.Follow(level, b, true, 0f, 2f), Is.InRange(0.05f, 0.8f), "the player still has to aim");
            }
            foreach (CrystalBehavior b in Guns)
                Assert.That(AimHelpRules.Slow(AimHelpLevel.Light, b, true, 0f, 2f), Is.GreaterThan(AimHelpRules.Slow(AimHelpLevel.Strong, b, true, 0f, 2f)));
        }

        [Test]
        public void AShotBendsOnlyALittleAndOnlyNearTheTarget()
        {
            Vector3 dir = Vector3.forward;
            for (float off = 0f; off < 12f; off += 0.4f)
            {
                Vector3 to = new Vector3(Mathf.Sin(off * Mathf.Deg2Rad), 0f, Mathf.Cos(off * Mathf.Deg2Rad)) * 20f;
                Vector3 got = AimHelpRules.Bend(dir, to, 1.2f, 1f);
                float turned = Mathf.Acos(Mathf.Clamp(Vector3.Dot(dir, got.normalized), -1f, 1f)) * Mathf.Rad2Deg;
                Assert.That(turned, Is.LessThanOrEqualTo(1.25f), "off by " + off);
                if (off > 2.25f) Assert.That(got, Is.EqualTo(dir), "too far away: untouched");
                else if (off > 0.3f) Assert.That(turned, Is.GreaterThan(0.2f), "off by " + off);
            }
            Assert.That(AimHelpRules.Bend(dir, Vector3.right, 0f, 90f), Is.EqualTo(dir));
            Assert.That(AimHelpRules.SmallAndFast(0.2f, 6f), Is.True);
            Assert.That(AimHelpRules.SmallAndFast(0.2f, 0.5f), Is.False, "a resting one needs no help");
            Assert.That(AimHelpRules.SmallAndFast(0.8f, 9f), Is.False);
            for (float d = 1f; d < 60f; d += 3f) Assert.That(AimHelpRules.SmallBend(d), Is.InRange(0f, AimHelpRules.SmallMaxBend));
        }

        // ------------------------------------------------------------------ cover and hit pauses

        [Test]
        public void CoverFireIsHonestAndTheRunIsProtected()
        {
            for (float hip = 0f; hip < 6f; hip += 0.5f)
            {
                Assert.That(CoverShootRules.DashSpread(hip), Is.GreaterThan(hip), "weaker aim on the run");
                Assert.That(CoverShootRules.BlindSpread(hip), Is.GreaterThan(CoverShootRules.DashSpread(hip)), "blind fire is the widest");
            }
            Assert.That(CoverShootRules.DashDamage, Is.InRange(0.3f, 0.8f));
            Assert.That(CoverShootRules.LowLean(0f, 0.5f, 0.5f, 0), Is.EqualTo(0), "without a wish he rises over the top");
            Assert.That(CoverShootRules.LowLean(-1f, 0.5f, -1f, 0), Is.EqualTo(-1));
            Assert.That(CoverShootRules.LowLean(1f, 0.5f, -1f, 0), Is.EqualTo(0), "no end on that side");
            Assert.That(CoverShootRules.LowLean(1f, -1f, 3f, 0), Is.EqualTo(0), "too far");
            Assert.That(CoverShootRules.LowLean(0f, 0.5f, -1f, -1), Is.EqualTo(-1), "once out he stays out");
            Assert.That(CoverShootRules.LowLean(1f, 0.5f, -1f, -1), Is.EqualTo(0), "the other way brings him back");
            Assert.That(CoverShootRules.HighLean(-1f, -1f, 1), Is.EqualTo(0));
            Assert.That(CoverShootRules.HighLean(0.9f, -1f, 1), Is.EqualTo(-1), "the only end there is");
            Assert.That(CoverShootRules.HighLean(0.9f, 1f, 1), Is.EqualTo(1), "the side he faces");
            Assert.That(CoverShootRules.LeanOut(0.45f), Is.InRange(0.5f, 0.8f));
            Assert.That(CoverShootRules.LeanOut(9f), Is.LessThan(2f));
        }

        [Test]
        public void GunsPauseOnlyForAHeavyShotThatKillsOrFindsAWeakPoint()
        {
            foreach (CrystalBehavior b in Guns)
            {
                bool heavy = b == CrystalBehavior.Mirrorwake || b == CrystalBehavior.Sunderheart;
                Assert.That(GunFeelRules.HitPause(b, false, false, false, false, 9f), Is.EqualTo(0f), b + ": an ordinary hit never pauses");
                Assert.That(GunFeelRules.HitPause(b, true, false, false, false, 9f), Is.EqualTo(heavy ? 0.03f : 0f).Within(1e-6f), b.ToString());
                Assert.That(GunFeelRules.HitPause(b, false, true, false, false, 9f), Is.EqualTo(heavy ? 0.03f : 0f).Within(1e-6f), b.ToString());
                Assert.That(GunFeelRules.HitPause(b, true, true, true, false, 9f), Is.EqualTo(0f), "a boss has its own death scene");
                Assert.That(GunFeelRules.HitPause(b, true, true, false, false, 0.1f), Is.EqualTo(0f), "never a stutter");
                Assert.That(GunFeelRules.HitPause(b, true, true, false, true, 9f), Is.LessThanOrEqualTo(0.015f), "reduced effects");
            }
        }

        [Test]
        public void TheSoundsAreCleanAndShort()
        {
            for (int i = 0; i < (int)GunFeelSounds.Clip.Count; i++)
            {
                float[] b = GunFeelSounds.Make((GunFeelSounds.Clip)i);
                Assert.That(b.Length, Is.InRange(1000, AudioSynth.Rate * 2));
                float peak = 0f;
                for (int n = 0; n < b.Length; n++)
                {
                    Assert.That(float.IsNaN(b[n]) || float.IsInfinity(b[n]), Is.False);
                    peak = Mathf.Max(peak, Mathf.Abs(b[n]));
                }
                Assert.That(peak, Is.InRange(0.5f, 1f), ((GunFeelSounds.Clip)i).ToString());
                Assert.That(Mathf.Abs(b[b.Length - 1]), Is.LessThan(0.1f), (GunFeelSounds.Clip)i + " ends with a click");
            }
        }
    }
}
