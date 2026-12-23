using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The Crystal War's book (SiegeBook) on the shipped keep catalog: every legal transition of a siege and every
    /// refused one, the siphon that pauses outside the ring and never resets, the ward returning after ten minutes away,
    /// Claim and Shatter, the counterattack (announced two in-game hours ahead, never during a story mission or another
    /// siege, the 25 percent loss cap, the aftershock ward), tribute, Strains and sockets, a save round trip, old saves
    /// loading as a fresh war, and seeded determinism. Engine-free; Unity NOT RUN here.
    /// </summary>
    public sealed class CrystalWarSiegeBookTests
    {
        public static string CatalogPath { get { return LookKeepsWorld.CatalogFile; } }
        private const string Ember = "keep_ember_court";
        private const string Storm = "keep_static_saints";
        private const string Void = "keep_brass_union";

        public static KeepCatalog ReadCatalog()
        {
            List<string> errors = new List<string>();
            KeepCatalog c = KeepCatalog.Read(File.ReadAllText(CatalogPath), "keeps_catalog.json", errors);
            Assert.That(errors, Is.Empty, string.Join("\n", errors.ToArray()));
            return c;
        }

        private static SiegeBook Book(int seed = 61724) { return new SiegeBook(ReadCatalog(), seed); }

        /// <summary>Breaks every pylon of a keep after beginning its siege.</summary>
        private static void BreakWard(SiegeBook b, string id)
        {
            Assert.That(b.Begin(id, true, false), Is.True);
            for (int i = 0; i < b.Status(id).Pylons; i++) Assert.That(b.DestroyPylon(id, i), Is.True);
            Assert.That(b.Status(id).State, Is.EqualTo(SiegeState.WardDown));
        }

        /// <summary>Stands in the ring until the siphon fills; returns the last result.</summary>
        private static SiphonResult Fill(SiegeBook b, string id)
        {
            SiphonResult r = SiphonResult.None;
            for (int i = 0; i < 400 && !b.Status(id).SiphonFull; i++) r = b.AdvanceSiphon(id, 0.25f, true);
            return r;
        }

        private static void ClaimAt(SiegeBook b, string id, float hour)
        {
            BreakWard(b, id);
            Fill(b, id);
            Assert.That(b.Choose(id, SiegeChoice.Claim, hour), Is.True);
        }

        [Test]
        public void FreshWarIsDormantWithEmptySockets()
        {
            SiegeBook b = Book();
            Assert.That(b.Count, Is.EqualTo(8), "eight keeps since the war grew");
            foreach (string id in new[] { Ember, Storm, Void })
            {
                KeepStatus s = b.Status(id);
                Assert.That(s.State, Is.EqualTo(SiegeState.Dormant), id);
                Assert.That(s.WardUp, Is.True, id);
                Assert.That(s.PylonsDown, Is.EqualTo(0), id);
            }
            Assert.That(b.Sockets.Count, Is.EqualTo(StrainRules.SocketCount));
            foreach (string s in b.Sockets) Assert.That(s, Is.EqualTo(""));
            Assert.That(b.StrainsOwned, Is.Empty);
            Assert.That(b.PendingEchoes, Is.Empty);
            Assert.That(b.ActiveSiege, Is.Null);
        }

        [Test]
        public void ASiegeGoesScoutBreachWardSiphonChoice()
        {
            SiegeBook b = Book();
            Assert.That(b.Begin(Ember, true, false), Is.True);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Alerted));
            Assert.That(b.ActiveSiege, Is.EqualTo(Ember));
            int pylons = b.Status(Ember).Pylons;
            Assert.That(pylons, Is.EqualTo(3));
            for (int i = 0; i < pylons; i++)
            {
                Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Alerted), "ward holds until the last pylon");
                Assert.That(b.DestroyPylon(Ember, i), Is.True);
            }
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.WardDown));
            int steps = 0;
            SiphonResult r = SiphonResult.None;
            while (!b.Status(Ember).SiphonFull && steps < 1000) { r = b.AdvanceSiphon(Ember, 0.25f, true); steps++; if (!b.Status(Ember).SiphonFull) Assert.That(r, Is.EqualTo(SiphonResult.Progress)); }
            Assert.That(r, Is.EqualTo(SiphonResult.CompletedFirst));
            Assert.That(steps, Is.EqualTo(300), "75 seconds of standing in the ring");
            Assert.That(b.Status(Ember).AwaitingChoice, Is.True);
            Assert.That(b.PendingEchoes, Is.EquivalentTo(new[] { StrainRules.Chainflare }));
            Assert.That(b.ActiveSiege, Is.Null, "a full siphon is no longer a running siege");
            Assert.That(b.Choose(Ember, SiegeChoice.Claim, 100f), Is.True);
            KeepStatus s = b.Status(Ember);
            Assert.That(s.State, Is.EqualTo(SiegeState.Claimed));
            Assert.That(s.ClaimedAt, Is.EqualTo(100f));
            Assert.That(s.AttackAt, Is.InRange(100f + WarClockRules.FirstAttackMinHours, 100f + WarClockRules.FirstAttackMaxHours));
            Assert.That(s.Announced, Is.False);
        }

        [Test]
        public void TheBookRefusesWhatTheRulesDoNotAllow()
        {
            SiegeBook b = Book();
            Assert.That(b.Begin(Ember, false, false), Is.False, "war closed (before the prologue)");
            Assert.That(b.Begin(Ember, true, true), Is.False, "story mission running");
            Assert.That(b.Begin("keep_nobody", true, false), Is.False, "unknown keep");
            Assert.That(b.DestroyPylon(Ember, 0), Is.False, "no siege yet");
            Assert.That(b.AdvanceSiphon(Ember, 0.1f, true), Is.EqualTo(SiphonResult.None), "ward still up");
            Assert.That(b.Abandon(Ember), Is.False, "nothing to abandon");
            Assert.That(b.Begin(Ember, true, false), Is.True);
            Assert.That(b.Begin(Ember, true, false), Is.False, "already begun");
            Assert.That(b.DestroyPylon(Ember, -1), Is.False);
            Assert.That(b.DestroyPylon(Ember, 3), Is.False, "three pylons: index 3 does not exist");
            Assert.That(b.DestroyPylon(Ember, 1), Is.True);
            Assert.That(b.DestroyPylon(Ember, 1), Is.False, "a pylon breaks once");
            Assert.That(b.AdvanceSiphon(Ember, 0.1f, true), Is.EqualTo(SiphonResult.None), "two pylons stand");
            Assert.That(b.Choose(Ember, SiegeChoice.Claim, 1f), Is.False, "no full siphon");
            b.DestroyPylon(Ember, 0);
            b.DestroyPylon(Ember, 2);
            Assert.That(b.AdvanceSiphon(Ember, float.NaN, true), Is.EqualTo(SiphonResult.None));
            Assert.That(b.AdvanceSiphon(Ember, -1f, true), Is.EqualTo(SiphonResult.None));
            Assert.That(b.AdvanceSiphon(Ember, 1f, false), Is.EqualTo(SiphonResult.None), "outside the ring");
            Fill(b, Ember);
            Assert.That(b.AdvanceSiphon(Ember, 0.1f, true), Is.EqualTo(SiphonResult.None), "already full");
            Assert.That(b.Choose(Ember, SiegeChoice.Claim, float.NaN), Is.False);
            Assert.That(b.Choose(Ember, (SiegeChoice)7, 1f), Is.False);
            Assert.That(b.Choose(Ember, SiegeChoice.Claim, 1f), Is.True);
            Assert.That(b.Choose(Ember, SiegeChoice.Shatter, 1f), Is.False, "the choice is made once");
            Assert.That(b.Begin(Ember, true, false), Is.False, "a claimed keep is not besieged");
            Assert.That(b.InfuseEcho(StrainRules.Chainflare, false), Is.False, "the Hearthspire core is not ready");
            Assert.That(b.InfuseEcho(StrainRules.Overclock, true), Is.False, "no Overclock echo was carried");
            Assert.That(b.Socket(0, StrainRules.Chainflare), Is.False, "not infused yet");
            Assert.That(b.Socket(5, StrainRules.Chainflare), Is.False);
            Assert.That(b.Unsocket(0), Is.False, "empty socket");
            int money, material;
            Assert.That(b.CollectTribute(Storm, out money, out material), Is.False, "not claimed");
        }

        [Test]
        public void TheSiphonPausesOutsideTheRingAndNeverResets()
        {
            SiegeBook b = Book();
            BreakWard(b, Void);
            for (int i = 0; i < 120; i++) b.AdvanceSiphon(Void, 0.25f, true);
            Assert.That(b.Status(Void).Siphon, Is.EqualTo(30f).Within(1e-3f));
            for (int i = 0; i < 50; i++)
            {
                Assert.That(b.AdvanceSiphon(Void, 0.25f, false), Is.EqualTo(SiphonResult.None));
                b.Tick(0.25f, 10f, Void, false, null);
            }
            Assert.That(b.Status(Void).Siphon, Is.EqualTo(30f).Within(1e-3f), "stepping out pauses it");
            Assert.That(b.Abandon(Void), Is.True);
            Assert.That(b.Status(Void).Suspended, Is.True);
            Assert.That(b.ActiveSiege, Is.Null);
            for (int i = 0; i < 599; i++) b.Tick(1f, 10f, null, false, null);
            Assert.That(b.Status(Void).State, Is.EqualTo(SiegeState.Siphoning), "nine minutes and 59 seconds away: still open");
            Assert.That(b.Begin(Void, true, false), Is.True, "coming back resumes");
            Assert.That(b.Status(Void).Siphon, Is.EqualTo(30f).Within(1e-3f), "it never resets");
            Assert.That(b.Status(Void).AwaySeconds, Is.EqualTo(0f));
            Assert.That(Fill(b, Void), Is.EqualTo(SiphonResult.CompletedFirst));
        }

        [Test]
        public void TheWardReturnsAfterTenMinutesAwayAndCostsNothing()
        {
            SiegeBook b = Book();
            Assert.That(b.Begin(Storm, true, false), Is.True);
            Assert.That(b.DestroyPylon(Storm, 2), Is.True);
            List<WarEvent> events = new List<WarEvent>();
            for (int i = 0; i < 599; i++) b.Tick(1f, 5f, null, false, events);
            Assert.That(events, Is.Empty);
            Assert.That(b.Status(Storm).WardReturnIn, Is.EqualTo(1f).Within(1e-3f));
            b.Tick(1f, 5f, null, false, events);
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Kind, Is.EqualTo(WarEventKind.WardReturned));
            KeepStatus s = b.Status(Storm);
            Assert.That(s.State, Is.EqualTo(SiegeState.Dormant));
            Assert.That(s.PylonsDown, Is.EqualTo(0));
            Assert.That(b.PendingEchoes, Is.Empty);
            Assert.That(b.Begin(Storm, true, false), Is.True, "a fresh siege can start");
        }

        [Test]
        public void AnUntouchedAlertStandsDownQuickly()
        {
            SiegeBook b = Book();
            Assert.That(b.Begin(Ember, true, false), Is.True);
            for (int i = 0; i < 29; i++) b.Tick(1f, 1f, null, false, null);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Alerted));
            b.Tick(1f, 1f, null, false, null);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Dormant));
        }

        [Test]
        public void BeingPresentKeepsTheSiegeOpen()
        {
            SiegeBook b = Book();
            BreakWard(b, Ember);
            for (int i = 0; i < 2000; i++) b.Tick(1f, 1f, Ember, false, null);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.WardDown));
        }

        [Test]
        public void ANewSiegeElsewhereEndsTheOldOneAtNoCost()
        {
            SiegeBook b = Book();
            Assert.That(b.Begin(Ember, true, false), Is.True);
            Assert.That(b.DestroyPylon(Ember, 0), Is.True);
            Assert.That(b.Begin(Storm, true, false), Is.True);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Dormant));
            Assert.That(b.Status(Ember).PylonsDown, Is.EqualTo(0));
            Assert.That(b.ActiveSiege, Is.EqualTo(Storm));
        }

        [Test]
        public void ShatterLiesInRuinsForADayThenRebuildsOneLevelHigher()
        {
            SiegeBook b = Book();
            int level = b.Status(Ember).Level;
            BreakWard(b, Ember);
            Fill(b, Ember);
            Assert.That(b.Choose(Ember, SiegeChoice.Shatter, 10f), Is.True);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Shattered));
            Assert.That(b.Status(Ember).AttackAt, Is.EqualTo(-1f), "a shattered keep is never counterattacked");
            List<WarEvent> events = new List<WarEvent>();
            b.Tick(1f, 10f, null, false, events);
            b.Tick(1f, 33.9f, null, false, events);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Shattered));
            b.Tick(1f, 34f, null, false, events);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Rebuilding));
            Assert.That(events.Exists(e => e.Kind == WarEventKind.RebuildStarted), Is.True);
            Assert.That(b.Begin(Ember, true, false), Is.False, "no siege while rebuilding");
            b.Tick(1f, 10f + 167.9f, null, false, events);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Rebuilding));
            b.Tick(1f, 10f + 168f, null, false, events);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Dormant));
            Assert.That(b.Status(Ember).Level, Is.EqualTo(level + 1));
            Assert.That(events.Exists(e => e.Kind == WarEventKind.Rebuilt), Is.True);
            // A repeat siphon gives no second echo.
            BreakWard(b, Ember);
            Assert.That(Fill(b, Ember), Is.EqualTo(SiphonResult.Completed));
            Assert.That(b.PendingEchoes.Count, Is.EqualTo(1));
        }

        [Test]
        public void EveryCounterattackIsAnnouncedAtLeastTwoHoursAhead()
        {
            SiegeBook b = Book();
            ClaimAt(b, Storm, 100f);
            float attack = b.Status(Storm).AttackAt;
            List<WarEvent> events = new List<WarEvent>();
            b.Tick(1f, 100f, null, false, events);
            b.Tick(1f, attack - 2.01f, null, false, events);
            Assert.That(events, Is.Empty);
            // The clock jumps far past the planned hour in one step (a long sleep): it is announced first, never sprung.
            b.Tick(1f, attack + 5f, null, false, events);
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Kind, Is.EqualTo(WarEventKind.AttackAnnounced));
            KeepStatus s = b.Status(Storm);
            Assert.That(s.Announced, Is.True);
            Assert.That(s.AttackAt, Is.GreaterThanOrEqualTo(attack + 5f + WarClockRules.AnnounceLeadHours - 1e-3f));
            string next; float at;
            Assert.That(b.NextAttack(out next, out at), Is.True);
            Assert.That(next, Is.EqualTo(Storm));
        }

        private static float Announce(SiegeBook b, string id)
        {
            float attack = b.Status(id).AttackAt;
            b.Tick(0f, attack - 1.9f, null, false, null);
            Assert.That(b.Status(id).Announced, Is.True);
            return b.Status(id).AttackAt;
        }

        [Test]
        public void AnUnattendedCounterattackTakesAtMostAQuarterOfTheTribute()
        {
            SiegeBook b = Book();
            ClaimAt(b, Ember, 0f);
            for (int h = 0; h <= 6; h++) b.Tick(1f, h, null, false, null);
            float stored = b.Status(Ember).TributeDays;
            Assert.That(stored, Is.EqualTo(0.25f).Within(1e-3f), "six hours of tribute");
            float attack = Announce(b, Ember);
            stored = b.Status(Ember).TributeDays;
            List<WarEvent> events = new List<WarEvent>();
            b.Tick(1f, attack, null, false, events);
            WarEvent lost = events.Find(e => e.Kind == WarEventKind.AttackLost);
            Assert.That(lost.KeepId, Is.EqualTo(Ember));
            KeepStatus s = b.Status(Ember);
            Assert.That(lost.TributeDaysLost, Is.LessThanOrEqualTo(WarClockRules.LossCap * WarClockRules.TributeCapDays + 1e-4f));
            Assert.That(s.TributeDays + lost.TributeDaysLost, Is.GreaterThan(0f));
            Assert.That(lost.TributeDaysLost / (s.TributeDays + lost.TributeDaysLost), Is.EqualTo(WarClockRules.LossCap).Within(1e-3f));
            Assert.That(s.State, Is.EqualTo(SiegeState.Claimed), "the keep, Strains and levels are never taken");
            Assert.That(s.AftershockUntil, Is.EqualTo(attack + WarClockRules.AftershockHours).Within(1e-3f));
            Assert.That(s.AttackAt, Is.InRange(attack + WarRepeatRules.MinHours, attack + WarRepeatRules.MaxHours + WarRepeatRules.ApartHours), "CW6: the clock plans the next attack");
            Assert.That(s.Announced, Is.False);
            Assert.That(s.Attacks, Is.EqualTo(1));
        }

        [Test]
        public void AHeldDefenseAddsTributeAndFollowsWithTheAftershockWard()
        {
            SiegeBook b = Book();
            ClaimAt(b, Void, 0f);
            float attack = Announce(b, Void);
            List<WarEvent> events = new List<WarEvent>();
            b.Tick(0f, attack, Void, false, events);
            Assert.That(events.Exists(e => e.Kind == WarEventKind.AttackStarted), Is.True);
            Assert.That(b.ActiveAttack, Is.EqualTo(Void));
            float before = b.Status(Void).TributeDays;
            for (int i = 0; i < 119; i++) b.Tick(1f, attack, Void, false, events);
            Assert.That(b.Status(Void).AttackRunning, Is.True);
            b.Tick(1f, attack, Void, false, events);
            Assert.That(events.Exists(e => e.Kind == WarEventKind.AttackHeld), Is.True);
            Assert.That(b.Status(Void).TributeDays, Is.EqualTo(before + WarClockRules.DefendBonusDays).Within(1e-3f));
            Assert.That(b.Status(Void).AftershockUntil, Is.EqualTo(attack + 24f).Within(1e-3f));
            Assert.That(b.ActiveAttack, Is.Null);
        }

        [Test]
        public void AShortStepAwayFromADefenseIsForgivenALongOneLosesIt()
        {
            SiegeBook b = Book();
            ClaimAt(b, Void, 0f);
            for (int h = 0; h <= 6; h++) b.Tick(1f, h, null, false, null);
            float attack = Announce(b, Void);
            b.Tick(0f, attack, Void, false, null);
            Assert.That(b.Status(Void).AttackRunning, Is.True);
            List<WarEvent> events = new List<WarEvent>();
            for (int i = 0; i < 9; i++) b.Tick(1f, attack, null, false, events);
            Assert.That(b.Status(Void).AttackRunning, Is.True, "nine seconds away is inside the grace");
            Assert.That(b.Status(Void).AttackAway, Is.EqualTo(9f).Within(1e-3f));
            float held = b.Status(Void).AttackElapsed;
            b.Tick(1f, attack, Void, false, events);
            Assert.That(b.Status(Void).AttackAway, Is.EqualTo(0f), "coming back clears the grace");
            Assert.That(b.Status(Void).AttackElapsed, Is.GreaterThan(held), "the hold timer only runs at the keep");
            float stored = b.Status(Void).TributeDays;
            for (int i = 0; i < (int)WarClockRules.CounterattackGraceSeconds; i++) b.Tick(1f, attack, null, false, events);
            Assert.That(b.Status(Void).AttackRunning, Is.False);
            WarEvent lost = events.Find(e => e.Kind == WarEventKind.AttackLost);
            Assert.That(lost.KeepId, Is.EqualTo(Void));
            Assert.That(b.Status(Void).TributeDays, Is.EqualTo(stored * (1f - WarClockRules.LossCap)).Within(1e-3f), "at most a quarter");
        }

        [Test]
        public void LeavingOrFallingDuringADefenseLosesItWithTheCap()
        {
            SiegeBook b = Book();
            ClaimAt(b, Void, 0f);
            for (int h = 0; h <= 6; h++) b.Tick(1f, h, null, false, null);
            float attack = Announce(b, Void);
            b.Tick(0f, attack, Void, false, null);
            Assert.That(b.Status(Void).AttackRunning, Is.True);
            float stored = b.Status(Void).TributeDays;
            List<WarEvent> events = new List<WarEvent>();
            Assert.That(b.FailCounterattack(Void, attack, events), Is.True);
            Assert.That(events[0].Kind, Is.EqualTo(WarEventKind.AttackLost));
            Assert.That(b.Status(Void).TributeDays, Is.EqualTo(stored * 0.75f).Within(1e-3f));
            Assert.That(b.FailCounterattack(Void, attack, events), Is.False, "resolved once");
        }

        [Test]
        public void NoAttackStartsDuringAStoryMissionOrAnotherSiege()
        {
            SiegeBook b = Book();
            ClaimAt(b, Ember, 0f);
            float attack = Announce(b, Ember);
            List<WarEvent> events = new List<WarEvent>();
            b.Tick(0f, attack, Ember, true, events);
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Kind, Is.EqualTo(WarEventKind.AttackPostponed));
            Assert.That(b.Status(Ember).AttackRunning, Is.False);
            Assert.That(b.Status(Ember).AttackAt, Is.EqualTo(attack + WarClockRules.PostponeHours).Within(1e-3f));
            Assert.That(b.Begin(Storm, true, false), Is.True);
            b.Tick(0f, attack + 0.6f, Ember, false, events);
            Assert.That(b.Status(Ember).AttackRunning, Is.False, "another siege is running");
            Assert.That(b.Begin(Void, true, false), Is.True, "a new siege elsewhere ends the old one");
            Assert.That(b.Abandon(Void), Is.True);
            b.Tick(0f, attack + 1.2f, Ember, false, events);
            Assert.That(b.Status(Ember).AttackRunning, Is.True, "free now: fought at the keep");
            Assert.That(b.Begin(Storm, true, false), Is.False, "no siege while a defense is fought");
        }

        [Test]
        public void TributePilesUpPerDayToTheCapAndPaysOut()
        {
            SiegeBook b = Book();
            ClaimAt(b, Storm, 0f);
            List<WarEvent> events = new List<WarEvent>();
            // Stay at the keep so the counterattack is fought (and held) instead of resolved by the rules.
            for (int h = 0; h <= 24 * 5; h++) b.Tick(1f, h, Storm, false, events);
            Assert.That(b.Status(Storm).TributeDays, Is.EqualTo(WarClockRules.TributeCapDays).Within(1e-3f));
            Assert.That(events.FindAll(e => e.Kind == WarEventKind.TributeFull).Count, Is.EqualTo(1));
            KeepDefinition d = b.Definition(Storm);
            int money, material;
            if (b.Status(Storm).AttackRunning) for (int i = 0; i < 200; i++) b.Tick(1f, 24 * 5, Storm, false, events);
            Assert.That(b.CollectTribute(Storm, out money, out material), Is.True);
            Assert.That(money, Is.EqualTo(3 * d.tributeMoney));
            Assert.That(material, Is.EqualTo(3 * d.tributeMaterialCount));
            Assert.That(b.Status(Storm).TributeDays, Is.EqualTo(0f));
            Assert.That(b.CollectTribute(Storm, out money, out material), Is.False, "nothing left to pay");
        }

        [Test]
        public void EchoesBecomeStrainsAndFillTheTwoSockets()
        {
            SiegeBook b = Book();
            foreach (string id in new[] { Ember, Storm, Void }) { BreakWard(b, id); Fill(b, id); b.Choose(id, SiegeChoice.Shatter, 1f); }
            Assert.That(b.PendingEchoes, Is.EquivalentTo(new[] { StrainRules.Chainflare, StrainRules.Overclock, StrainRules.EventHorizon }));
            Assert.That(b.InfuseEcho(StrainRules.Overclock, true), Is.True);
            Assert.That(b.InfuseEcho(StrainRules.Chainflare, true), Is.True);
            Assert.That(b.InfuseEcho(StrainRules.EventHorizon, true), Is.True);
            Assert.That(b.Sockets, Is.EqualTo(new[] { StrainRules.Overclock, StrainRules.Chainflare }), "two sockets only");
            Assert.That(b.IsSocketed(StrainRules.EventHorizon), Is.False);
            Assert.That(b.Socket(1, StrainRules.EventHorizon), Is.True);
            Assert.That(b.Sockets, Is.EqualTo(new[] { StrainRules.Overclock, StrainRules.EventHorizon }));
            Assert.That(b.Socket(0, StrainRules.EventHorizon), Is.True, "moving it");
            Assert.That(b.Sockets, Is.EqualTo(new[] { StrainRules.EventHorizon, "" }));
            Assert.That(b.Unsocket(0), Is.True);
            Assert.That(b.IsSocketed(StrainRules.EventHorizon), Is.False);
            Assert.That(b.StrainsOwned.Count, Is.EqualTo(3), "nothing earned is taken");
        }

        [Test]
        public void TheWarSurvivesASaveAndLoad()
        {
            SiegeBook a = Book();
            ClaimAt(a, Ember, 0f);
            for (int h = 0; h <= 6; h++) a.Tick(1f, h, null, false, null);
            Announce(a, Ember);
            BreakWard(a, Void);
            Fill(a, Void);
            a.InfuseEcho(StrainRules.Chainflare, true);
            Assert.That(a.Begin(Storm, true, false), Is.True);
            Assert.That(a.DestroyPylon(Storm, 0), Is.True);
            CrystalWarSave save = a.Capture();
            SiegeBook b = Book();
            b.Restore(save);
            Assert.That(Describe(b.Capture()), Is.EqualTo(Describe(save)));
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Claimed));
            Assert.That(b.Status(Ember).Announced, Is.True);
            Assert.That(b.Status(Ember).TributeDays, Is.EqualTo(a.Status(Ember).TributeDays).Within(1e-4f));
            Assert.That(b.Status(Void).AwaitingChoice, Is.True, "a full siphon keeps its choice");
            Assert.That(b.Status(Storm).State, Is.EqualTo(SiegeState.Dormant), "a siege in progress comes back with the ward up");
            Assert.That(b.StrainsOwned, Is.EquivalentTo(new[] { StrainRules.Chainflare }));
            Assert.That(b.PendingEchoes, Is.EquivalentTo(new[] { StrainRules.EventHorizon }));
            Assert.That(b.Sockets[0], Is.EqualTo(StrainRules.Chainflare));
            Assert.That(b.Choose(Void, SiegeChoice.Claim, 9f), Is.True, "the waiting choice still works after a load");
        }

        [Test]
        public void ADefenseInProgressComesBackAnnouncedNotResolved()
        {
            SiegeBook a = Book();
            ClaimAt(a, Storm, 0f);
            float attack = Announce(a, Storm);
            a.Tick(0f, attack, Storm, false, null);
            Assert.That(a.Status(Storm).AttackRunning, Is.True);
            CrystalWarSave save = a.Capture();
            SiegeBook b = Book();
            b.Restore(save);
            Assert.That(b.Status(Storm).AttackRunning, Is.False);
            Assert.That(b.Status(Storm).Announced, Is.True);
            Assert.That(b.Status(Storm).AttackAt, Is.GreaterThan(attack));
            Assert.That(b.Status(Storm).Attacks, Is.EqualTo(0), "nothing was resolved by the load");
        }

        [Test]
        public void OldMissingOrBrokenBlocksLoadAsAFreshWar()
        {
            SiegeBook b = Book();
            ClaimAt(b, Ember, 0f);
            b.Restore(null);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Dormant));
            ClaimAt(b, Ember, 0f);
            b.Restore(new CrystalWarSave { Version = 99 });
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Dormant), "a future version is not guessed at");
            CrystalWarSave junk = new CrystalWarSave();
            junk.Keeps.Add(null);
            junk.Keeps.Add(new CrystalWarKeepSave { Id = "keep_unknown", State = 4 });
            junk.Keeps.Add(new CrystalWarKeepSave { Id = Ember, State = 1, Level = 99, TributeDays = 50f });
            junk.Keeps.Add(new CrystalWarKeepSave { Id = Ember, State = 4 });
            junk.Keeps.Add(new CrystalWarKeepSave { Id = Storm, State = 3, SiphonFull = false });
            junk.Keeps.Add(new CrystalWarKeepSave { Id = Void, State = 4, TributeDays = float.NaN, AttackAt = float.PositiveInfinity });
            junk.StrainsOwned.Add("not_a_strain");
            junk.StrainsOwned.Add(StrainRules.Overclock);
            junk.StrainsOwned.Add(StrainRules.Overclock);
            junk.Sockets.Add(StrainRules.Chainflare);
            junk.Sockets.Add(StrainRules.Overclock);
            junk.Sockets.Add(StrainRules.Overclock);
            junk.PendingEchoes.Add(StrainRules.Overclock);
            b.Restore(junk);
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Dormant), "an alert is never restored; the duplicate is ignored");
            Assert.That(b.Status(Ember).Level, Is.EqualTo(SiegeBook.MaxLevel));
            Assert.That(b.Status(Storm).State, Is.EqualTo(SiegeState.Dormant), "a half siphon is not kept");
            Assert.That(b.Status(Void).State, Is.EqualTo(SiegeState.Claimed));
            Assert.That(b.Status(Void).TributeDays, Is.EqualTo(0f));
            Assert.That(b.Status(Void).AttackAt, Is.EqualTo(-1f));
            Assert.That(b.StrainsOwned, Is.EquivalentTo(new[] { StrainRules.Overclock }));
            Assert.That(b.Sockets, Is.EqualTo(new[] { "", StrainRules.Overclock }));
            Assert.That(b.PendingEchoes, Is.Empty);
        }

        [Test]
        public void TheSameSeedAndRequestsGiveTheSameWar()
        {
            CrystalWarSave Run(int seed)
            {
                SiegeBook b = Book(seed);
                ClaimAt(b, Ember, 3f);
                ClaimAt(b, Storm, 4f);
                ClaimAt(b, Void, 5f);
                for (int h = 0; h < 30; h++) b.Tick(1f, 5f + h, null, false, null);
                return b.Capture();
            }
            Assert.That(Describe(Run(61724)), Is.EqualTo(Describe(Run(61724))));
            CrystalWarSave other = Run(7);
            Assert.That(Describe(other), Is.Not.EqualTo(Describe(Run(61724))), "the seed changes the attack hours");
        }

        [Test]
        public void ViewsOnlyReadCopies()
        {
            SiegeBook b = Book();
            KeepStatus s = b.Status(Ember);
            s.State = SiegeState.Claimed;
            s.PylonMask = 7;
            Assert.That(b.Status(Ember).State, Is.EqualTo(SiegeState.Dormant));
            Assert.That(b.Status(Ember).PylonsDown, Is.EqualTo(0));
            Assert.That(b.Status("keep_nobody"), Is.Null);
        }

        /// <summary>A stable text form of a save block (field by field), for equality checks without JsonUtility.</summary>
        public static string Describe(CrystalWarSave s)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append(s.Version).Append('|').Append(s.Serial).Append('|');
            foreach (CrystalWarKeepSave k in s.Keeps)
                sb.Append(k.Id).Append(',').Append(k.State).Append(',').Append(k.FirstSiphonDone).Append(',').Append(k.SiphonFull).Append(',')
                  .Append(k.Level).Append(',').Append(k.ClaimedAt.ToString("R")).Append(',').Append(k.AttackAt.ToString("R")).Append(',')
                  .Append(k.Announced).Append(',').Append(k.Attacks).Append(',').Append(k.AftershockUntil.ToString("R")).Append(',')
                  .Append(k.ShatteredAt.ToString("R")).Append(',').Append(k.TributeDays.ToString("R")).Append(';');
            sb.Append('|').Append(string.Join(",", s.StrainsOwned.ToArray())).Append('|').Append(string.Join(",", s.Sockets.ToArray()))
              .Append('|').Append(string.Join(",", s.PendingEchoes.ToArray()));
            return sb.ToString();
        }
    }
}
