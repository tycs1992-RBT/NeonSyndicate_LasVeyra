using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pause menu in six groups: a row of groups, below it only the pages of the chosen group (table: MenuGroups).
    /// LB and RB or Q and E change the page, LT and RT or 1 to 6 change the group. The menu opens on the page the player
    /// chose last, the first time on the map; the keys for map, gear and build open their page without changing that.
    /// </summary>
    public sealed partial class MenuSystem
    {
        private const float GroupRowY = 88f, GroupRowH = 44f, PageRowH = 40f, StripGap = 6f;

        /// <summary>The group of every entry of _tabs, in the same order.</summary>
        private readonly List<int> _groupOf = new List<int>();
        /// <summary>The page the player used last in each group, so coming back to a group opens it again.</summary>
        private readonly string[] _lastInGroup = new string[MenuGroups.Count];
        private Tab _homeTab = Tab.Map;
        private MenuPage _homePage;
        private int _pauseOpenedFrame = -1;
        /// <summary>A text field of the page has the keyboard (a pet gets a name), so letters must not change the page.</summary>
        private bool _typing;
        private int _groupFont = 20;
        private readonly ControlsPage _controlsPage = new ControlsPage();
        private static readonly Comparison<TabEntry> TabOrder = (a, b) => a.Group != b.Group ? a.Group.CompareTo(b.Group) : a.Rank.CompareTo(b.Rank);

        /// <summary>The group shown now (MenuGroups.Now and so on).</summary>
        public int ShownGroup
        {
            get
            {
                BuildTabs();
                return GroupAt(CurrentTab());
            }
        }

        private int GroupAt(int tab)
        {
            return tab >= 0 && tab < _groupOf.Count ? _groupOf[tab] : MenuGroups.Now;
        }

        /// <summary>Gives every page its group and puts the pages in the order of the table (end of BuildTabs).</summary>
        private void ArrangeTabs()
        {
            for (int i = 0; i < _tabs.Count; i++)
            {
                TabEntry t = _tabs[i];
                int rank;
                t.Group = MenuGroups.Place(t.Name, t.Page != null ? t.Page.Order : 0, out rank);
                t.Rank = rank * 256 + i;
                _tabs[i] = t;
            }
            _tabs.Sort(TabOrder);
            _groupOf.Clear();
            for (int i = 0; i < _tabs.Count; i++) _groupOf.Add(_tabs[i].Group);
        }

        /// <summary>Which page the pause menu opens on: the map for the map key, else the page the player chose last.</summary>
        private void RestoreTab(bool mapOnly)
        {
            _pauseOpenedFrame = Time.frameCount;
            _tabsFrame = -1;
            _page = mapOnly ? null : _homePage;
            _tab = mapOnly || _homePage != null ? Tab.Map : _homeTab;
            BeginMapVisit();
        }

        /// <summary>The player chose a page (a click, a key or a button): remember it.</summary>
        private void RememberTab(int i)
        {
            _homePage = _tabs[i].Page;
            _homeTab = _tabs[i].Core;
            _lastInGroup[_tabs[i].Group] = _tabs[i].Name;
            _typing = false;
            GUIUtility.keyboardControl = 0;
        }

        /// <summary>Opens the pause menu on a page by its name on the tab ("MAP", "WAR", "SETTINGS"). False when there is no
        /// such page now, or no game is running.</summary>
        public bool OpenPage(string title)
        {
            if (Game.State != GameState.Playing && Game.State != GameState.Paused) return false;
            if (_screen != MenuScreen.Pause) OpenPause(false);
            BuildTabs();
            for (int i = 0; i < _tabs.Count; i++)
                if (string.Equals(_tabs[i].Name, title, StringComparison.OrdinalIgnoreCase)) { SelectTab(i); return true; }
            return false;
        }

        /// <summary>Opens the pause menu on a group (0 to 5).</summary>
        public bool OpenGroup(int group)
        {
            if (Game.State != GameState.Playing && Game.State != GameState.Paused) return false;
            if (_screen != MenuScreen.Pause) OpenPause(false);
            return ShowGroup(group);
        }

        /// <summary>All groups with the pages they show now, one line each (for checking that no page is missing).</summary>
        public string ListPages()
        {
            _tabsFrame = -1;
            BuildTabs();
            string s = "";
            for (int g = 0; g < MenuGroups.Count; g++)
            {
                s += (g > 0 ? "\n" : "") + MenuGroups.Name(g) + ":";
                for (int i = 0; i < _tabs.Count; i++) if (_groupOf[i] == g) s += " " + _tabs[i].Name + ",";
            }
            return s;
        }

        /// <summary>Opens a group on the page used last in it, or on its first page. False when it has no page now.</summary>
        private bool ShowGroup(int group)
        {
            BuildTabs();
            int pick = MenuGroups.First(_groupOf, group);
            if (pick < 0) return false;
            for (int i = pick; i < _tabs.Count; i++)
                if (_groupOf[i] == group && _tabs[i].Name == _lastInGroup[group]) { pick = i; break; }
            SelectTab(pick);
            return true;
        }

        /// <summary>Keys and buttons that change page and group. Not on the frame the menu opened: E also opens terminals.</summary>
        private void TickPauseInput()
        {
            if (Time.frameCount == _pauseOpenedFrame) return;
            BuildTabs();
            int current = CurrentTab(), page = 0, group = 0;
            if (Pad.Connected)
            {
                if (Pad.Down(PadButton.LB)) page--;
                if (Pad.Down(PadButton.RB)) page++;
                if (Pad.Down(PadButton.LT)) group--;
                if (Pad.Down(PadButton.RT)) group++;
            }
            if (!_typing && GInput.Down(KeyCode.Q)) page--;
            if (!_typing && GInput.Down(KeyCode.E)) page++;
            int was = current;
            if (page != 0) SelectTab(MenuGroups.Step(_groupOf, current, page));
            if (group != 0) ShowGroup(MenuGroups.StepGroup(_groupOf, GroupAt(current), group));
            for (int i = 0; i < MenuGroups.Count && !_typing; i++)
                if (GInput.Down(KeyCode.Alpha1 + i) || GInput.Down(KeyCode.Keypad1 + i)) ShowGroup(i);
            if (CurrentTab() != was && Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.4f);
        }

        /// <summary>Draws the group row and the pages of the group. Returns where the page body starts.</summary>
        private float DrawTabStrip(float W, int current)
        {
            int group = GroupAt(current);
            LayoutTabs(W, group);
            Event e = Event.current;
            if (e.type == EventType.MouseDown) GUIUtility.keyboardControl = 0; // A click beside a text field ends typing.
            if (e.type == EventType.Repaint) _typing = GUIUtility.keyboardControl != 0;
            bool pad = MenuDebug.PadShown;
            Color hint = new Color(1f, 1f, 1f, 0.6f);
            float gw = GroupWidth(W), x = 60f;
            UIKit.Text(new Rect(6f, GroupRowY, 50f, GroupRowH), pad ? Pad.Glyph(PadButton.LT) : "1", 17, hint, TextAnchor.MiddleRight, FontStyle.Bold);
            for (int g = 0; g < MenuGroups.Count; g++, x += gw + UiFit.TabGap)
            {
                Rect r = new Rect(x, GroupRowY, gw, GroupRowH);
                if (MenuGroups.First(_groupOf, g) < 0)
                {
                    UIKit.Rect(r, new Color(0f, 0f, 0f, 0.35f));
                    UIKit.Text(r, MenuGroups.Name(g), _groupFont, new Color(1f, 1f, 1f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                else if (UIKit.Button(r, MenuGroups.Name(g), g == group, _groupFont) && g != group) ShowGroup(g);
            }
            UIKit.Text(new Rect(x - 4f, GroupRowY, 60f, GroupRowH), pad ? Pad.Glyph(PadButton.RT) : "6", 17, hint, TextAnchor.MiddleLeft, FontStyle.Bold);
            float y = GroupRowY + GroupRowH + StripGap;
            UIKit.Text(new Rect(6f, y, 50f, PageRowH), pad ? Pad.Glyph(PadButton.LB) : "Q", 17, hint, TextAnchor.MiddleRight, FontStyle.Bold);
            TabLayout tl = _tabLayout;
            int shown = 0;
            for (int i = 0; i < _tabs.Count; i++)
            {
                if (_groupOf[i] != group) continue;
                Rect r = new Rect(60f + shown % tl.PerRow * (tl.Width + UiFit.TabGap), y + shown / tl.PerRow * (PageRowH + StripGap), tl.Width, PageRowH);
                shown++;
                if (UIKit.Button(r, _tabs[i].Name, current == i, tl.Font)) SelectTab(i);
            }
            float end = 60f + Mathf.Min(shown, tl.PerRow) * (tl.Width + UiFit.TabGap);
            UIKit.Text(new Rect(end - 4f, y, 60f, PageRowH), pad ? Pad.Glyph(PadButton.RB) : "E", 17, hint, TextAnchor.MiddleLeft, FontStyle.Bold);
            return y + tl.Rows * (PageRowH + StripGap) + 4f;
        }

        /// <summary>Width of a group button: six and the RESUME button share the row.</summary>
        private static float GroupWidth(float W)
        {
            return Mathf.Clamp((W - 370f) / MenuGroups.Count - UiFit.TabGap, 60f, 230f);
        }

        /// <summary>Works out rows, width and font of the page row (UiFit.Tabs, measuring the labels) and the font of the
        /// group row, again only when the screen width, the group or its pages changed.</summary>
        private void LayoutTabs(float W, int group)
        {
            int key = group, count = 0;
            for (int i = 0; i < _tabs.Count; i++)
            {
                if (_groupOf[i] != group) continue;
                count++;
                key = key * 31 + (_tabs[i].Name != null ? _tabs[i].Name.GetHashCode() : 0);
            }
            if (Mathf.Abs(W - _tabLayoutW) < 0.5f && key == _tabLayoutKey && _tabLayout.PerRow > 0) return;
            _tabLayoutW = W;
            _tabLayoutKey = key;
            _tabLayout = UiFit.Tabs(count, W + 240f, size =>
            {
                float w = 0f;
                for (int i = 0; i < _tabs.Count; i++)
                    if (_groupOf[i] == group) w = Mathf.Max(w, UIKit.Measure(_tabs[i].Name, size, FontStyle.Bold).x);
                return w;
            });
            _groupFont = UiFit.LargestFont(22, UiFit.TabMinFont, GroupWidth(W) - UiFit.TabPadding, size =>
            {
                float w = 0f;
                for (int g = 0; g < MenuGroups.Count; g++) w = Mathf.Max(w, UIKit.Measure(MenuGroups.Name(g), size, FontStyle.Bold).x);
                return w;
            });
        }

        /// <summary>The line of buttons at the bottom left of the pause menu, for what the player holds. A status text
        /// (for example "Settings saved.") takes its place for a moment.</summary>
        private void DrawPauseHints(float W, float H)
        {
            if (_statusTime > 0f && !string.IsNullOrEmpty(_status)) return;
            string text;
            bool pad = MenuDebug.PadShown;
            if (_page == null && _tab == Tab.Map) text = MapHintLine();
            else if (pad)
                text = Pad.Tag(PadButton.LB) + " " + Pad.Tag(PadButton.RB) + " page     " + Pad.Tag(PadButton.LT) + " " + Pad.Tag(PadButton.RT) + " group     " +
                       "[D-pad] choose     " + Pad.Tag(PadButton.South) + " press     " + Pad.Tag(PadButton.East) + " close";
            else text = "Q E page     1 to 6 group     arrows choose     Enter press     Esc close";
            float room = W - 560f;
            int largest = Mathf.RoundToInt(19f * Mathf.Clamp(Settings.GuideTextScaleH8S, 1f, 1.5f));
            int size = UiFit.LargestFont(largest, 13, room, s => UIKit.Measure(text, s).x);
            UIKit.Text(new Rect(60f, H - 60f, room, 44f), text, size, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleLeft);
        }
    }
}
