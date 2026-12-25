using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Pause groups, map cross and controls table (engine-free).</summary>
    public sealed class LookMenuTests
    {
        /// <summary>Every page the game registers today, with its order (core pages have none).</summary>
        private static readonly string[] Pages =
        {
            "MAP", "BRIEF", "GEAR", "STATS", "SETTINGS", "CONTROLS", "SAVE / LOAD", "MOVES", "BUILD", "ARSENAL", "CRYSTALS", "FUSIONS", "GADGETS", "COMBAT",
            "RESONANCE", "SKILLS", "BONDS", "JOURNAL", "FACTIONS", "FIELDWORK", "BESTIARY", "DISCOVERY", "WAR", "STRONGHOLDS", "TERRITORIES",
            "PLACES", "STATUS", "ACCESS", "EXPLORE", "WORLD"
        };

        /// <summary>A stand-in for the bold menu font: capitals are about 0.68 of the size wide.</summary>
        private static float Wide(string s, int size) { return s.Length * size * 0.68f; }

        private static List<int> Groups(IList<string> titles, int order)
        {
            List<int> g = new List<int>();
            int rank;
            foreach (string t in titles) g.Add(MenuGroups.Place(t, order, out rank));
            return g;
        }

        [Test]
        public void EveryPageOfTheGameStandsInTheTableOnce()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int g = 0; g < MenuGroups.Count; g++)
                foreach (string t in MenuGroups.Known(g)) Assert.That(seen.Add(t), Is.True, t + " stands twice");
            foreach (string t in Pages) Assert.That(seen.Contains(t), Is.True, t + " has no place in the table");
        }

        [Test]
        public void GroupsHoldWhatTheirNameSays()
        {
            int rank;
            Assert.That(MenuGroups.Place("MAP", 0, out rank), Is.EqualTo(MenuGroups.Now));
            Assert.That(rank, Is.EqualTo(0), "the map is the first page");
            Assert.That(MenuGroups.Place("moves", 2, out rank), Is.EqualTo(MenuGroups.Malik));
            Assert.That(MenuGroups.Place("FUSIONS", 6, out rank), Is.EqualTo(MenuGroups.Weapons));
            Assert.That(MenuGroups.Place("WAR", 36, out rank), Is.EqualTo(MenuGroups.World));
            Assert.That(MenuGroups.Place("BONDS", 12, out rank), Is.EqualTo(MenuGroups.Bonds));
            Assert.That(MenuGroups.Place("SAVE / LOAD", 0, out rank), Is.EqualTo(MenuGroups.Machine));
            Assert.That(MenuGroups.Place("CREDITS", 109, out rank), Is.EqualTo(MenuGroups.Machine));
        }

        [Test]
        public void UnknownPagesGetAPlaceBehindTheKnownOnes()
        {
            int rank;
            Assert.That(MenuGroups.Place("FISHING", 33, out rank), Is.EqualTo(MenuGroups.World));
            Assert.That(rank, Is.EqualTo(MenuGroups.UnknownRank));
            Assert.That(MenuGroups.Place("REPORTS", 140, out rank), Is.EqualTo(MenuGroups.Machine));
            Assert.That(MenuGroups.Place("PET SHOP", 140, out rank), Is.EqualTo(MenuGroups.Bonds));
            Assert.That(MenuGroups.Place("GUN TRAITS", 5, out rank), Is.EqualTo(MenuGroups.Weapons));
            Assert.That(MenuGroups.Place(null, 5, out rank), Is.EqualTo(MenuGroups.World));
            Assert.That(MenuGroups.Place("CARPET", 5, out rank), Is.EqualTo(MenuGroups.World), "a word inside a word does not count");
        }

        [Test]
        public void PageAndGroupKeysReachEveryPage()
        {
            List<int> of = Groups(Pages, 50);
            HashSet<int> reached = new HashSet<int>();
            int group = MenuGroups.Now;
            for (int g = 0; g < MenuGroups.Count; g++)
            {
                int start = MenuGroups.First(of, group), at = start;
                Assert.That(start, Is.GreaterThanOrEqualTo(0));
                do
                {
                    Assert.That(of[at], Is.EqualTo(group), "LB and RB stay in the group");
                    reached.Add(at);
                    int next = MenuGroups.Step(of, at, 1);
                    Assert.That(MenuGroups.Step(of, next, -1), Is.EqualTo(at), "back is the way there");
                    at = next;
                }
                while (at != start);
                group = MenuGroups.StepGroup(of, group, 1);
            }
            Assert.That(group, Is.EqualTo(MenuGroups.Now), "six steps go around");
            Assert.That(reached.Count, Is.EqualTo(Pages.Length));
        }

        [Test]
        public void GroupsWithoutPagesAreSkippedAndOnePageStays()
        {
            List<int> of = new List<int> { MenuGroups.Now, MenuGroups.World };
            Assert.That(MenuGroups.StepGroup(of, MenuGroups.Now, 1), Is.EqualTo(MenuGroups.World));
            Assert.That(MenuGroups.StepGroup(of, MenuGroups.World, 1), Is.EqualTo(MenuGroups.Now));
            Assert.That(MenuGroups.StepGroup(of, MenuGroups.Now, -1), Is.EqualTo(MenuGroups.World));
            Assert.That(MenuGroups.Step(of, 0, 1), Is.EqualTo(0));
            Assert.That(MenuGroups.Step(new List<int>(), 0, 1), Is.EqualTo(0));
        }

        [Test]
        public void TabLabelsFitOneRowAtEveryScreenShape()
        {
            foreach (float w in new[] { 1920f, 1728f, 1440f, 1350f })
                for (int g = 0; g < MenuGroups.Count; g++)
                {
                    IList<string> titles = MenuGroups.Known(g);
                    TabLayout t = UiFit.Tabs(titles.Count, w + 240f, size =>
                    {
                        float m = 0f;
                        foreach (string s in titles) m = Mathf.Max(m, Wide(s, size));
                        return m;
                    });
                    Assert.That(t.Rows, Is.EqualTo(1), MenuGroups.Name(g) + " at " + w);
                    Assert.That(t.Font, Is.GreaterThanOrEqualTo(15), MenuGroups.Name(g) + " at " + w);
                    Assert.That(60f + t.PerRow * (t.Width + UiFit.TabGap), Is.LessThanOrEqualTo(w), MenuGroups.Name(g) + " at " + w);
                }
        }

        // ------------------------------------------------------------------ the map cross

        [Test]
        public void PushIsStillInTheMiddleAndFullAtTheRim()
        {
            Assert.That(MapCursorRules.Push(new Vector2(0.1f, 0.1f)), Is.EqualTo(Vector2.zero));
            Assert.That(MapCursorRules.Push(new Vector2(1f, 0f)).x, Is.EqualTo(1f).Within(0.001f));
            Assert.That(MapCursorRules.Push(new Vector2(0f, -0.5f)).y, Is.InRange(-0.3f, -0.05f), "half a push is slow");
        }

        [Test]
        public void TheCrossMovesAtOneSpeedOnScreenAndReachesEveryEdge()
        {
            Vector2 near = MapCursorRules.Pan(new Vector2(0.5f, 0.5f), Vector2.right, 1f / 8f, 0.1f);
            Vector2 far = MapCursorRules.Pan(new Vector2(0.5f, 0.5f), Vector2.right, 1f / 2f, 0.1f);
            Assert.That((far.x - 0.5f) / (near.x - 0.5f), Is.EqualTo(4f).Within(0.01f));
            Vector2 c = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 200; i++) c = MapCursorRules.Pan(c, new Vector2(1f, 1f), 0.4f, 0.05f);
            Assert.That(c, Is.EqualTo(Vector2.one));
            for (int i = 0; i < 400; i++) c = MapCursorRules.Pan(c, new Vector2(-1f, -1f), 0.4f, 0.05f);
            Assert.That(c, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void ZoomStaysInItsRange()
        {
            float z = 2.5f;
            for (int i = 0; i < 200; i++) z = MapCursorRules.Zoom(z, 1f, 0.05f);
            Assert.That(z, Is.EqualTo(MapCursorRules.MaxZoom));
            for (int i = 0; i < 400; i++) z = MapCursorRules.Zoom(z, -1f, 0.05f);
            Assert.That(z, Is.EqualTo(MapCursorRules.MinZoom));
            Assert.That(MapCursorRules.Zoom(3f, 0.1f, 1f), Is.EqualTo(3f), "a resting stick does not zoom");
        }

        [Test]
        public void OnlyTheMapItselfIsDrawn()
        {
            Rect uv, at;
            Assert.That(MapCursorRules.Sheet(new Rect(0.2f, 0.2f, 0.4f, 0.2f), new Rect(0f, 0f, 800f, 400f), out uv, out at), Is.True);
            Assert.That(at.xMin, Is.EqualTo(0f).Within(0.1f));
            Assert.That(at.xMax, Is.EqualTo(800f).Within(0.1f));
            Assert.That(at.yMin, Is.EqualTo(0f).Within(0.1f));
            Assert.That(at.yMax, Is.EqualTo(400f).Within(0.1f));
            Assert.That(MapCursorRules.Sheet(new Rect(-0.5f, 0.75f, 1f, 0.5f), new Rect(0f, 0f, 800f, 400f), out uv, out at), Is.True);
            Assert.That(at.x, Is.EqualTo(400f).Within(0.1f), "west of the map is empty");
            Assert.That(at.y, Is.EqualTo(200f).Within(0.1f), "north of the map is empty");
            Assert.That(uv.width, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(MapCursorRules.Sheet(new Rect(1.1f, 0f, 0.5f, 0.5f), new Rect(0f, 0f, 800f, 400f), out uv, out at), Is.False);
        }

        [Test]
        public void MarksAreSortedIntoTheirKinds()
        {
            Assert.That(MapCursorRules.KindOf(BlipKind.Contact, "M", "Chapter 1"), Is.EqualTo(MapCursorRules.Missions));
            Assert.That(MapCursorRules.KindOf(BlipKind.Contact, "Q", ""), Is.EqualTo(MapCursorRules.Quests));
            Assert.That(MapCursorRules.KindOf(BlipKind.Activity, "R", "Resume: Deep water"), Is.EqualTo(MapCursorRules.Quests));
            Assert.That(MapCursorRules.KindOf(BlipKind.Activity, "K", "Hearthspire"), Is.EqualTo(MapCursorRules.Keeps));
            Assert.That(MapCursorRules.KindOf(BlipKind.Activity, "K", "Sealed chest"), Is.EqualTo(-1));
            Assert.That(MapCursorRules.KindOf(BlipKind.Service, "G", "Gun shop"), Is.EqualTo(MapCursorRules.Shops));
            Assert.That(MapCursorRules.KindOf(BlipKind.Service, "I", "A house"), Is.EqualTo(-1));
            Assert.That(MapCursorRules.KindOf(BlipKind.Activity, "W", "Echo Ridge"), Is.EqualTo(MapCursorRules.Places));
            Assert.That(MapCursorRules.KindOf(BlipKind.Activity, "?", "Unexplored place"), Is.EqualTo(-1));
            Assert.That(MapCursorRules.KindOf(BlipKind.Enemy, "B", "Boss"), Is.EqualTo(-1));
        }

        [Test]
        public void TheTourVisitsEveryMarkOnceKindByKind()
        {
            List<MapMark> m = new List<MapMark>
            {
                Mark("Far shop", MapCursorRules.Shops, 900f), Mark("Near shop", MapCursorRules.Shops, 100f), Mark("Mission", MapCursorRules.Missions, 500f),
                Mark("Ruin", MapCursorRules.Places, 50f), Mark("Giver", MapCursorRules.Quests, 700f)
            };
            MapCursorRules.Sort(m, Vector3.zero);
            List<string> names = new List<string>();
            int at = -1;
            for (int i = 0; i < m.Count; i++) { at = MapCursorRules.Next(m, at, false); names.Add(m[at].Name); }
            Assert.That(names, Is.EqualTo(new[] { "Mission", "Giver", "Near shop", "Far shop", "Ruin" }));
            Assert.That(MapCursorRules.Next(m, at, false), Is.EqualTo(0), "around the end");
            Assert.That(m[MapCursorRules.Next(m, 2, true)].Name, Is.EqualTo("Ruin"), "the next kind skips the second shop");
            Assert.That(MapCursorRules.Next(new List<MapMark>(), 3, false), Is.EqualTo(-1));
            Assert.That(MapCursorRules.Find(m, "Near shop", new Vector3(130f, 0f, 0f)), Is.EqualTo(2), "a mark that moved a little is found again");
            Assert.That(MapCursorRules.Find(m, "Gone", Vector3.zero), Is.EqualTo(-1));
            Assert.That(MapCursorRules.Under(m, new Vector3(103f, 5f, 0f), 10f), Is.EqualTo(2));
            Assert.That(MapCursorRules.Under(m, new Vector3(300f, 0f, 0f), 10f), Is.EqualTo(-1));
        }

        [Test]
        public void ASecondPressAtTheWaypointClearsIt()
        {
            Assert.That(MapCursorRules.Clears(false, Vector3.zero, Vector3.zero, 20f), Is.False);
            Assert.That(MapCursorRules.Clears(true, new Vector3(5f, 0f, 5f), Vector3.zero, 20f), Is.True);
            Assert.That(MapCursorRules.Clears(true, new Vector3(50f, 0f, 0f), Vector3.zero, 20f), Is.False);
            Assert.That(MapCursorRules.Metres(344f), Is.EqualTo("340 m"));
            Assert.That(MapCursorRules.Metres(1240f), Is.EqualTo("1.2 km"));
        }

        private static MapMark Mark(string name, int kind, float x)
        {
            return new MapMark { Name = name, Kind = kind, Position = new Vector3(x, 0f, 0f) };
        }

        // ------------------------------------------------------------------ the controls table

        [Test]
        public void EveryControlHasKeysAndButtonsInShortWords()
        {
            HashSet<string> tokens = new HashSet<string> { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "L3", "R3", "Up", "Down", "Left", "Right", "Sides", "Start", "Select" };
            Regex dash = new Regex("[^\\x20-\\x7e]");
            for (int i = 0; i < ControlsBook.Count; i++)
            {
                ControlsSection s = ControlsBook.Section(i);
                Assert.That(s.Rows.Length, Is.InRange(3, 16), s.Title);
                foreach (ControlsRow r in s.Rows)
                {
                    Assert.That(r.Action.Length, Is.InRange(3, 30), r.Action);
                    Assert.That(r.Keys.Length, Is.InRange(1, 36), r.Action);
                    string pad = ControlsBook.Text(r, true, t => { Assert.That(tokens.Contains(t), Is.True, r.Action + ": " + t); return t; });
                    Assert.That(pad.Length, Is.InRange(1, 40), r.Action);
                    Assert.That(pad.IndexOfAny(new[] { '{', '}', '@' }), Is.EqualTo(-1), r.Action);
                    Assert.That(dash.IsMatch(r.Action + r.Keys + r.Buttons), Is.False, r.Action + ": plain signs only");
                }
            }
        }

        [Test]
        public void TheNewMovesAreInTheHelp()
        {
            string all = "";
            for (int i = 0; i < ControlsBook.Count; i++)
                foreach (ControlsRow r in ControlsBook.Section(i).Rows) all += r.Action + "\n";
            foreach (string need in new[] { "Combo endings", "Finisher", "Twin beam", "Shard volley", "Ground pound", "Giant hand", "Style wheel", "Power wheel", "Fusion", "Heart wheel", "Link Strike", "Blind fire", "Perfect reload", "Strike together", "Resonance burst", "Parry" })
                Assert.That(all.IndexOf(need, StringComparison.Ordinal), Is.GreaterThanOrEqualTo(0), need);
            Assert.That(ControlsBook.Section(ControlsBook.Driving).Title, Is.EqualTo("DRIVING"));
            Assert.That(ControlsBook.Section(ControlsBook.OnFoot).Title, Is.EqualTo("ON FOOT"));
        }

        [Test]
        public void ColumnsHoldEverySectionInOrder()
        {
            float[] h = new float[ControlsBook.Count];
            float sum = 0f, tallest = 0f;
            for (int i = 0; i < h.Length; i++) { h[i] = ControlsBook.Section(i).Rows.Length + 2f; sum += h[i]; tallest = Mathf.Max(tallest, h[i]); }
            for (int cols = 1; cols <= 4; cols++)
            {
                int[] col = ControlsBook.Balance(h, cols);
                float[] used = new float[cols];
                for (int i = 0; i < h.Length; i++)
                {
                    Assert.That(col[i], Is.InRange(0, cols - 1));
                    if (i > 0) Assert.That(col[i] - col[i - 1], Is.InRange(0, 1), "in order");
                    used[col[i]] += h[i];
                }
                Assert.That(Mathf.Max(used), Is.LessThanOrEqualTo(sum / cols + tallest), cols + " columns are even");
            }
            int[] paged = new int[h.Length];
            int columns = ControlsBook.Fill(h, tallest + 1f, paged);
            Assert.That(paged[h.Length - 1], Is.EqualTo(columns - 1));
            float[] room = new float[columns];
            for (int i = 0; i < h.Length; i++) room[paged[i]] += h[i];
            Assert.That(Mathf.Max(room), Is.LessThanOrEqualTo(tallest + 1f), "no column runs over the page");
        }

        [Test]
        public void DrivingComesFirstInAVehicle()
        {
            int[] car = ControlsBook.Order(true), foot = ControlsBook.Order(false);
            Assert.That(car[0], Is.EqualTo(ControlsBook.Driving));
            Assert.That(foot[0], Is.EqualTo(ControlsBook.OnFoot));
            Assert.That(new HashSet<int>(car).Count, Is.EqualTo(ControlsBook.Count));
            Assert.That(new HashSet<int>(foot).Count, Is.EqualTo(ControlsBook.Count));
        }
    }
}
