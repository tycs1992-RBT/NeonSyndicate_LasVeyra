using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>What to do next: the story first, three different areas, nothing impossible, and never the same three for long.</summary>
    public sealed class LookNextStepTests
    {
        private static readonly string[] Samples = { "start", "mid", "end" };

        private static List<string> Ids(List<NextStep> steps)
        {
            List<string> ids = new List<string>();
            foreach (NextStep s in steps) ids.Add(s.Id);
            return ids;
        }

        /// <summary>A playthrough in which everything is open at once.</summary>
        private static NextFacts Full()
        {
            NextFacts f = NextSamples.Make("mid");
            Vector3 at = new Vector3(300f, 0f, 0f);
            f.Home = NextThing.There("Hearthspire", at);
            f.Night = NextThing.There("Hearthspire", at);
            f.NightChest = NextThing.There("Rare", at);
            f.Echo = NextThing.There("Chainflare", at);
            f.Core = NextThing.There("Core", at, "", "Two sockets", 3);
            f.Choice = NextThing.There("Cinderhall", at);
            f.Tribute = NextThing.There("Thunderroost", at, "", "1,800 vey and 6 Emberglass");
            f.Attack = NextThing.There("Staticfane", at, "Static Saints");
            f.Heart = NextThing.Of("Glint", "", "Storm heart");
            f.LevelUp = NextThing.There("Market Shrine", at, "", "", 8);
            f.WildTask = NextThing.There("The Temple Chimes", at, "The Sunken Temple", "800 vey, 200 Lumen");
            f.Light = NextThing.There("Cinderthroat Kiln", at);
            f.Ground = NextThing.There("The First Memory", at);
            f.Payphone = NextThing.There("Calling stone", at);
            f.Rampage = NextThing.There("Ember Court Rout", at, "", "6,000 vey");
            f.Event = NextThing.There("Rift over the canal road tonight at last", at);
            f.GunsWaiting = 1;
            f.RewardsWaiting = 2;
            f.PackFull = true;
            f.Gift = true;
            return f;
        }

        // ------------------------------------------------------------------ choosing

        [TestCase("start")]
        [TestCase("mid")]
        public void TheStoryComesFirstWhileItIsNotFinished(string when)
        {
            NextFacts f = NextSamples.Make(when);
            NextMemory memory = new NextMemory();
            for (int minute = 0; minute < 200; minute += 5)
            {
                List<NextStep> steps = NextStepRules.Refresh(f, memory, minute * 60f);
                Assert.AreEqual(3, steps.Count, when + " minute " + minute);
                Assert.AreEqual(NextArea.Story, steps[0].Area);
                Assert.AreEqual(f.Story.Name, steps[0].Title);
            }
        }

        [Test]
        public void TheThreeComeFromDifferentAreas()
        {
            foreach (string when in Samples)
            {
                NextFacts f = NextSamples.Make(when);
                NextMemory memory = new NextMemory();
                for (int minute = 0; minute < 300; minute += 7)
                {
                    HashSet<NextArea> areas = new HashSet<NextArea>();
                    foreach (NextStep s in NextStepRules.Refresh(f, memory, minute * 60f)) Assert.IsTrue(areas.Add(s.Area), when + ": two of " + s.Area);
                }
            }
        }

        [Test]
        public void ThePrologueKnowsOnlyTheStory()
        {
            NextFacts f = Full();
            f.Done[(int)NextArea.Story] = 0;
            List<NextStep> steps = NextStepRules.Refresh(f, new NextMemory(), 0f);
            Assert.AreEqual(1, steps.Count);
            Assert.AreEqual("story", steps[0].Id);
            f.FreeRoam = true;
            Assert.AreEqual(3, NextStepRules.Refresh(f, new NextMemory(), 0f).Count, "Free Roam has no prologue");
        }

        [Test]
        public void AfterTheEndingThereAreStillThree()
        {
            NextFacts f = NextSamples.Make("end");
            Assert.IsFalse(f.StoryLeft);
            NextMemory memory = new NextMemory();
            for (int minute = 0; minute < 600; minute += 10)
            {
                List<NextStep> steps = NextStepRules.Refresh(f, memory, minute * 60f);
                Assert.AreEqual(3, steps.Count);
                Assert.IsFalse(steps.Exists(s => s.Area == NextArea.Story));
            }
        }

        [Test]
        public void FreeRoamHasNoStoryCard()
        {
            NextFacts f = NextSamples.Make("mid");
            f.FreeRoam = true;
            Assert.IsFalse(NextStepRules.Options(f).Exists(s => s.Area == NextArea.Story));
        }

        [Test]
        public void TheSameThreeDoNotStayLongerThanTwentyMinutes()
        {
            // Right after the prologue only two things besides the story are open, so there is nothing to change to.
            foreach (string when in new[] { "mid", "end" })
            {
                NextFacts f = NextSamples.Make(when);
                NextMemory memory = new NextMemory();
                string before = "";
                float since = 0f;
                for (float now = 0f; now < 6f * 3600f; now += 30f)
                {
                    string three = string.Join(",", Ids(NextStepRules.Refresh(f, memory, now)));
                    if (three != before) { before = three; since = now; }
                    Assert.LessOrEqual(now - since, NextStepRules.RestAfter + 30f, when + " kept " + three);
                }
            }
        }

        [Test]
        public void ManyThingsGetTheirTurn()
        {
            NextFacts f = Full();
            NextMemory memory = new NextMemory();
            HashSet<string> seen = new HashSet<string>();
            for (float now = 0f; now < 4f * 3600f; now += 60f) foreach (NextStep s in NextStepRules.Refresh(f, memory, now)) seen.Add(s.Id);
            Assert.GreaterOrEqual(seen.Count, 14, string.Join(",", seen));
        }

        [Test]
        public void WhatIsOverComesBackFreshTheNextTime()
        {
            NextFacts f = NextSamples.Make("end");
            f.NightChest = new NextThing();
            NextThing night = NextThing.There("Hearthspire", new Vector3(100f, 0f, 0f));
            NextMemory memory = new NextMemory();
            f.Night = night;
            Assert.IsTrue(NextStepRules.Refresh(f, memory, 0f).Exists(s => s.Id == "night"));
            Assert.IsFalse(NextStepRules.Refresh(f, memory, NextStepRules.RestAfter + 1f).Exists(s => s.Id == "night"), "it had its twenty minutes");
            f.Night = new NextThing();
            NextStepRules.Refresh(f, memory, NextStepRules.RestAfter + 60f);
            f.Night = night;
            Assert.IsTrue(NextStepRules.Refresh(f, memory, NextStepRules.RestAfter + 120f).Exists(s => s.Id == "night"), "the next night is a new one");
        }

        [Test]
        public void ALoadedClockThatRunsBehindIsHarmless()
        {
            NextFacts f = NextSamples.Make("mid");
            NextMemory memory = new NextMemory();
            NextStepRules.Refresh(f, memory, 9000f);
            memory.ShownAt.Clear();
            Assert.AreEqual(3, NextStepRules.Refresh(f, memory, 100f).Count);
            Assert.AreEqual(memory.Shown.Count, memory.ShownAt.Count);
            foreach (float at in memory.ShownAt) Assert.LessOrEqual(at, 100f);
        }

        [Test]
        public void WhenNothingElseIsOpenTheStepsStay()
        {
            NextFacts f = new NextFacts { FreeRoam = true };
            f.Chest = NextThing.There("Chest", Vector3.zero);
            NextMemory memory = new NextMemory();
            for (float now = 0f; now < 9000f; now += 100f) Assert.AreEqual("chest", NextStepRules.Refresh(f, memory, now)[0].Id);
        }

        [Test]
        public void NearThingsComeFirst()
        {
            Assert.AreEqual(14f, NextStepRules.Near(0f), 0.01f);
            Assert.AreEqual(0f, NextStepRules.Near(600f), 0.01f);
            Assert.AreEqual(-12f, NextStepRules.Near(2400f), 0.01f);
            Assert.AreEqual(-12f, NextStepRules.Near(9000f), 0.01f);
            NextFacts f = new NextFacts { FreeRoam = true };
            f.Chest = NextThing.There("Chest", new Vector3(20f, 0f, 0f));
            f.Relay = NextThing.There("Relay", new Vector3(3000f, 0f, 0f));
            Assert.AreEqual("chest", NextStepRules.Pick(NextStepRules.Options(f))[0].Id);
            f.Here = new Vector3(2990f, 0f, 0f);
            Assert.AreEqual("relay", NextStepRules.Pick(NextStepRules.Options(f))[0].Id);
        }

        [Test]
        public void OnlyOneCardForThingsThatWaitUnlessNothingElseIsOpen()
        {
            NextFacts f = Full();
            List<NextStep> open = NextStepRules.Options(f), best = NextStepRules.Pick(open);
            Assert.AreEqual(1, best.FindAll(s => s.Ready).Count);
            Assert.Greater(NextStepRules.AlsoReady(open, best).Count, 5);
            NextFacts few = new NextFacts { FreeRoam = true, SkillPoints = 2, GunsWaiting = 1, StreetMoney = 900 };
            Assert.AreEqual(3, NextStepRules.Pick(NextStepRules.Options(few)).FindAll(s => s.Ready).Count);
        }

        // ------------------------------------------------------------------ nothing impossible

        [Test]
        public void NothingIsSuggestedThatIsNotOpen()
        {
            NextFacts f = new NextFacts { FreeRoam = true };
            Assert.AreEqual(0, NextStepRules.Options(f).Count);
            Assert.AreEqual(0, NextStepRules.Refresh(f, new NextMemory(), 0f).Count);
            Assert.AreEqual(0, NextStepRules.Options(null).Count);
        }

        [Test]
        public void AnAreaWithoutItsCardIsNotSuggested()
        {
            NextFacts f = Full();
            foreach (NextArea a in Enum.GetValues(typeof(NextArea)))
            {
                for (int i = 0; i < NextAreas.Count; i++) f.Allowed[i] = i != (int)a;
                List<NextStep> open = NextStepRules.Options(f);
                if (a == NextArea.Story) continue;
                Assert.IsFalse(open.Exists(s => s.Area == a), a + " is closed");
            }
        }

        [Test]
        public void WhileAQuestRunsNoSecondOneIsSuggested()
        {
            NextFacts f = Full();
            f.Busy = true;
            f.Running = "Smoke over Rimewood";
            List<NextStep> open = NextStepRules.Options(f);
            foreach (string id in new[] { "quest", "under", "contract", "keep", "home", "land", "relay", "race", "payphone", "rampage", "defend", "night", "choice", "event", "tame", "wildtask", "ground" })
                Assert.IsFalse(open.Exists(s => s.Id == id), id);
            Assert.IsTrue(open.Exists(s => s.Id == "skills"));
            Assert.IsTrue(open.Exists(s => s.Id == "chest"));
            StringAssert.Contains("First finish", open.Find(s => s.Id == "story").Why);
            f.Running = "";
            f.StoryRuns = true;
            StringAssert.Contains("yellow marker", NextStepRules.Options(f).Find(s => s.Id == "story").Why);
        }

        [Test]
        public void AKeepWaitsUntilThePlayerIsStrongEnough()
        {
            Assert.IsTrue(NextStepRules.KeepFits(1, 1));
            Assert.IsTrue(NextStepRules.KeepFits(2, 1));
            Assert.IsFalse(NextStepRules.KeepFits(3, 4));
            Assert.IsTrue(NextStepRules.KeepFits(3, 5));
            Assert.IsFalse(NextStepRules.KeepFits(5, 14));
            Assert.IsTrue(NextStepRules.KeepFits(5, 15));
            NextFacts f = NextSamples.Make("mid");
            f.PlayerLevel = 2;
            Assert.IsFalse(NextStepRules.Options(f).Exists(s => s.Id == "keep"));
        }

        [Test]
        public void LittleMoneyIsNotWorthACall()
        {
            NextFacts f = new NextFacts { FreeRoam = true, StreetMoney = NextStepRules.MinStreetMoney - 1 };
            Assert.AreEqual(0, NextStepRules.Options(f).Count);
            f.StreetMoney = NextStepRules.MinStreetMoney;
            NextStep step = NextStepRules.Options(f)[0];
            Assert.AreEqual(NextDo.Collector, step.Do);
            Assert.IsTrue(step.Ready);
        }

        // ------------------------------------------------------------------ words

        [Test]
        public void EveryStepReadsWell()
        {
            List<NextStep> all = NextStepRules.Options(Full());
            Assert.GreaterOrEqual(all.Count, 34);
            HashSet<string> ids = new HashSet<string>();
            foreach (NextStep s in all)
            {
                Assert.IsTrue(ids.Add(s.Id), "twice: " + s.Id);
                Assert.LessOrEqual(NextStepRules.Words(s.Title), NextStepRules.MaxTitleWords, s.Title);
                Assert.Greater(s.Title.Length, 3, s.Id);
                Assert.LessOrEqual(s.Title.Length, NextStepRules.MaxTitleLength, s.Title);
                Assert.Greater(s.Why.Length, 20, s.Id);
                Assert.Less(s.Why.Length, 125, s.Why);
                Assert.IsTrue(s.Why.EndsWith(".", StringComparison.Ordinal), s.Why);
                Assert.AreEqual(1, s.Why.Split(new[] { ". " }, StringSplitOptions.None).Length, "one sentence: " + s.Why);
                Assert.Greater(s.Reward.Length, 3, s.Id);
                Assert.LessOrEqual(s.Reward.Length, NextStepRules.MaxRewardLength, s.Reward);
                foreach (char c in s.Title + s.Why + s.Reward) Assert.Less((int)c, 127, s.Id);
                Assert.IsFalse(PlainWords.HasCode(s.Title + " " + s.Why + " " + s.Reward), s.Id);
                Assert.IsTrue(s.Do == NextDo.Collector || (s.Do == NextDo.Page ? s.Page.Length > 0 : s.Placed), s.Id + " has nowhere to go");
            }
        }

        [Test]
        public void LongTitlesGetAShortOne()
        {
            Assert.AreEqual("A Knock Beneath Home", NextStepRules.Short("A Knock Beneath Home", "x"));
            Assert.AreEqual("x", NextStepRules.Short("The Long Way Down To Us", "x"));
            Assert.AreEqual("x", NextStepRules.Short("Extraordinarily Uncomfortable Circumstances", "x"));
            Assert.AreEqual("x", NextStepRules.Short(null, "x"));
            NextFacts f = new NextFacts { FreeRoam = true };
            f.Quest = NextThing.There("What the Frost Takes From All", Vector3.zero, "Warden Halla");
            Assert.AreEqual("Work for Warden", NextStepRules.Options(f)[0].Title);
        }

        [Test]
        public void RewardsAreCutToAFewWords()
        {
            Assert.AreEqual("1,500 vey, 200 Lumen", NextStepRules.Cut("1,500 vey, 200 Lumen, 1 skill point, 3 Emberglass."));
            Assert.AreEqual("1,500 vey", NextStepRules.Cut("1,500 vey"));
            Assert.AreEqual("", NextStepRules.Cut(null));
        }

        [Test]
        public void TheQuietLineDoesNotRepeatItself()
        {
            List<NextStep> steps = NextStepRules.Pick(NextStepRules.Options(NextSamples.Make("mid")));
            Assert.AreEqual("story", NextStepRules.ForLine(steps, "").Id);
            Assert.AreEqual(steps[1].Id, NextStepRules.ForLine(steps, "story").Id);
            Assert.AreEqual("story", NextStepRules.ForLine(steps, steps[1].Id).Id);
            Assert.IsNull(NextStepRules.ForLine(new List<NextStep>(), ""));
        }

        // ------------------------------------------------------------------ the whole game

        [Test]
        public void EveryAreaHasANameAndAFairPart()
        {
            Assert.AreEqual(NextAreas.Count, Enum.GetValues(typeof(NextArea)).Length);
            HashSet<string> names = new HashSet<string>();
            int sum = 0;
            foreach (NextArea a in Enum.GetValues(typeof(NextArea)))
            {
                Assert.IsTrue(names.Add(NextAreas.Name(a)), NextAreas.Name(a));
                Assert.Greater(NextAreas.Weight(a), 0);
                sum += NextAreas.Weight(a);
                Assert.IsTrue(NextAreas.Gate(a).Length == 0 || NewPlayerGateRules.Known(NextAreas.Gate(a)), a.ToString());
            }
            Assert.AreEqual(100, sum);
        }

        [Test]
        public void ThePercentGoesFromNothingToAll()
        {
            NextFacts f = NextSamples.Make("mid");
            int start = NextAreas.Percent(NextSamples.Make("start")), mid = NextAreas.Percent(f), end = NextAreas.Percent(NextSamples.Make("end"));
            Assert.Less(start, mid);
            Assert.Less(mid, end);
            Assert.Less(end, 100);
            for (int i = 0; i < NextAreas.Count; i++) f.Done[i] = 0;
            Assert.AreEqual(0, NextAreas.Percent(f));
            f.Done[(int)NextArea.Rooms] = 1;
            Assert.AreEqual(1, NextAreas.Percent(f), "the first step already counts");
            for (int i = 0; i < NextAreas.Count; i++) f.Done[i] = f.Total[i];
            Assert.AreEqual(100, NextAreas.Percent(f));
            f.Done[(int)NextArea.Rooms]--;
            Assert.AreEqual(99, NextAreas.Percent(f));
            f.Total[(int)NextArea.Rooms] = 0;
            Assert.AreEqual(100, NextAreas.Percent(f), "an area that is not there is not missed");
            Assert.AreEqual(0, NextAreas.Percent(null));
            Assert.AreEqual("3 of 8", NextAreas.Count01(3, 8));
            Assert.AreEqual("all 8", NextAreas.Count01(8, 8));
            Assert.AreEqual("", NextAreas.Count01(0, 0));
        }

        // ------------------------------------------------------------------ the first hour

        [Test]
        public void NothingIsToldBeforeTheFirstMissionIsPassed()
        {
            List<string> told = new List<string>();
            foreach (string area in new[] { "quests", "contracts", "forts", "home", "keeps", "relays", "factions", "lands", "streets", "companions", "wilds", "underheart", "events" })
            {
                Assert.IsFalse(NewPlayerGateRules.Allows(area, false, told), area);
                Assert.IsTrue(NewPlayerGateRules.Allows(area, true, told), "Free Roam: " + area);
                Assert.IsTrue(NewPlayerGateRules.Known(area), area);
            }
            Assert.IsFalse(NewPlayerGateRules.Due(0, 9999f, -1f), "the prologue");
            Assert.IsFalse(NewPlayerGateRules.Due(1, 5f, -1f), "the prologue has only just ended");
            Assert.IsTrue(NewPlayerGateRules.Due(1, NewPlayerGateRules.PetAfter, -1f), "the pet joins right after the prologue");
            Assert.AreEqual("companions", NewPlayerGateRules.Next(new List<string>(), null));
            Assert.IsFalse(NewPlayerGateRules.Due(1, 60f, 9999f), "everything else waits for the first mission");
            Assert.IsTrue(NewPlayerGateRules.Due(1, NewPlayerGateRules.Roaming, 9999f), "a player who only roams");
            Assert.IsTrue(NewPlayerGateRules.Due(2, 0f, -1f));
        }

        [Test]
        public void AWordNobodyKnowsIsNeverHeldBack()
        {
            Assert.IsTrue(NewPlayerGateRules.Allows("weather", false, new List<string>()));
            Assert.IsTrue(NewPlayerGateRules.Allows(null, false, new List<string>()));
            Assert.IsTrue(NewPlayerGateRules.Allows("quests", false, null));
        }

        [Test]
        public void OneAreaEveryFewMinutes()
        {
            List<string> told = new List<string>();
            List<float> at = new List<float>();
            float last = -1f;
            for (float now = 0f; now < 3600f; now += 1f)
            {
                if (!NewPlayerGateRules.Due(2, 0f, last < 0f ? -1f : now - last)) continue;
                string next = NewPlayerGateRules.Next(told, k => k != "keeps" || now > 2000f);
                if (next == null) continue;
                told.Add(next);
                at.Add(now);
                last = now;
            }
            Assert.AreEqual(NewPlayerGateRules.Cards.Length, told.Count);
            CollectionAssert.AllItemsAreUnique(told);
            for (int i = 1; i < at.Count; i++) Assert.GreaterOrEqual(at[i] - at[i - 1], 180f);
            Assert.Greater(at[told.IndexOf("keeps")], 2000f, "nothing to do there yet, so it waits");
            Assert.IsNull(NewPlayerGateRules.Next(told, null));
        }

        [Test]
        public void OldSavesAreNotHeldBack()
        {
            Assert.AreEqual(NewPlayerGateRules.Cards.Length, NewPlayerGateRules.ForOldSave(2, null).Count);
            Assert.AreEqual(0, NewPlayerGateRules.ForOldSave(0, null).Count);
            CollectionAssert.AreEqual(new[] { "quests" }, NewPlayerGateRules.ForOldSave(1, k => k == "quests"));
        }

        [Test]
        public void EveryCardSaysWhatWhyAndWhere()
        {
            HashSet<string> keys = new HashSet<string>();
            foreach (AreaCard c in NewPlayerGateRules.Cards)
            {
                Assert.IsTrue(keys.Add(c.Key));
                Assert.AreEqual(c.Key, NewPlayerGateRules.Key(c.Key));
                Assert.AreSame(c, NewPlayerGateRules.Card(c.Key));
                Assert.LessOrEqual(NextStepRules.Words(c.Title), 5, c.Title);
                Assert.That(c.Text.Length, Is.InRange(50, 110), c.Text);
                Assert.That(c.Where.Length, Is.InRange(20, 60), c.Where);
                foreach (char ch in c.Head + c.Title + c.Text + c.Where) Assert.Less((int)ch, 127, c.Key);
            }
        }

        [Test]
        public void EveryPageAStepOpensIsInTheMenu()
        {
            HashSet<string> known = new HashSet<string>();
            for (int g = 0; g < MenuGroups.Count; g++) known.UnionWith(MenuGroups.Known(g));
            int rank;
            Assert.AreEqual(MenuGroups.Now, MenuGroups.Place(NextStepSystem.PageTitle, 1, out rank));
            Assert.Less(rank, MenuGroups.UnknownRank, "NEXT has its own place in the table");
            for (int i = 0; i < NextAreas.Count; i++)
                if (NextAreas.Page((NextArea)i).Length > 0) Assert.IsTrue(known.Contains(NextAreas.Page((NextArea)i)), NextAreas.Page((NextArea)i));
            foreach (string when in new[] { "start", "mid", "end" })
            {
                NextFacts f = NextSamples.Make(when);
                f.GunsWaiting = f.RewardsWaiting = f.SkillPoints = 1;
                f.PackFull = true;
                f.Heart = NextThing.Of("Glint");
                foreach (NextStep s in NextStepRules.Options(f)) if (s.Do == NextDo.Page) Assert.IsTrue(known.Contains(s.Page), s.Title + " opens " + s.Page);
            }
        }

        [Test]
        public void CardsOfTheMoveBookWaitForTheirArea()
        {
            Assert.AreEqual("companions", NewPlayerGateRules.AreaOfMove("pet.tame"));
            Assert.AreEqual("streets", NewPlayerGateRules.AreaOfMove("turf.take"));
            Assert.AreEqual("home", NewPlayerGateRules.AreaOfMove("home.night"));
            Assert.AreEqual("", NewPlayerGateRules.AreaOfMove("fight.combo"));
            Assert.AreEqual("", NewPlayerGateRules.AreaOfMove(null));
        }

        [Test]
        public void TheSaveBlockIsCopiedAndOldSavesGiveEmptyLists()
        {
            GuidanceSave a = new GuidanceSave { NextVersion = 1, NextPlayed = 1234f, NextCardAt = 900f, NextCityCard = true };
            a.NextAreas.Add("quests");
            a.NextShown.Add("home");
            a.NextShownAt.Add(12f);
            a.NextRested.Add("room");
            GuidanceSave b = new GuidanceSave();
            Assert.AreEqual(-1f, b.NextCardAt, "no card yet");
            NextStepSave.Copy(a, b);
            a.NextAreas.Add("home");
            CollectionAssert.AreEqual(new[] { "quests" }, b.NextAreas, "a list of its own");
            CollectionAssert.AreEqual(new[] { "home" }, b.NextShown);
            CollectionAssert.AreEqual(new[] { 12f }, b.NextShownAt);
            CollectionAssert.AreEqual(new[] { "room" }, b.NextRested);
            Assert.AreEqual(1, b.NextVersion);
            Assert.AreEqual(1234f, b.NextPlayed);
            Assert.AreEqual(900f, b.NextCardAt);
            Assert.IsTrue(b.NextCityCard);
            NextStepSave.Copy(new GuidanceSave { NextAreas = null, NextShown = null, NextShownAt = null, NextRested = null }, b);
            Assert.AreEqual(0, b.NextAreas.Count + b.NextShown.Count + b.NextShownAt.Count + b.NextRested.Count);
        }
    }
}
