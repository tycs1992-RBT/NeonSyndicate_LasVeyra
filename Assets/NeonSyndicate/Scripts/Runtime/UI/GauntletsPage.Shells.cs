using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Sub tab SHELLS of the GAUNTLETS page: the bag of loot gauntlets. Left the bag as a grid of large form icons on plates
    /// in the colour of their rarity (new ones marked, favourites first, worn ones with their hand), under a row that
    /// filters by form. Right two cards: what that form wears now, and the picked shell with its worth as one big number,
    /// the difference in green or red, its traits in plain words and, for a named one, its rule in gold. A shell of a form
    /// he has not earned says where that form is earned and cannot be worn. Below: wear, favourite, break down (held).
    /// The page owns nothing: the bag is LootGauntlets, the words are LootGauntletRules.
    /// </summary>
    public static partial class GauntletsPage
    {
        private static readonly string[] SortNames = { "NEW FIRST", "BY WORTH", "BY RARITY", "BY STYLE" };
        private static readonly List<LootGauntletSave> View = new List<LootGauntletSave>(LootGauntletRules.MostInBag);
        private static readonly int[] PerForm = new int[GauntletRules.Forms];
        private static readonly Comparison<LootGauntletSave> ByOrder = Order;
        private static readonly Color Good = new Color(0.45f, 1f, 0.55f), Bad = new Color(1f, 0.45f, 0.40f);

        private static int _shellPick, _shellFilter, _shellSort, _shellScroll, _shellSeenCount = -1, _shellFrame = -9, _shellKeysFrame = -1, _warmFrame = -1;
        private static bool _shellDirty = true, _breakSpent;
        private static float _breakHeld, _scrollWait;

        /// <summary>The shell picked on the page (0: none). The Forge starts with it.</summary>
        public static int PickedShell { get { return _shellPick; } }

        private static void ResetShells()
        {
            View.Clear();
            Array.Clear(PerForm, 0, PerForm.Length);
            _shellPick = _shellFilter = _shellSort = _shellScroll = 0;
            _shellSeenCount = -1;
            _shellFrame = -9;
            _shellKeysFrame = _warmFrame = -1;
            _shellDirty = true;
            _breakSpent = false;
            _breakHeld = _scrollWait = 0f;
        }

        /// <summary>Opens the pause menu on the bag of shells; shell is the uid to pick (0: the first one).</summary>
        public static void OpenShells(int shell = 0)
        {
            _tab = 2;
            if (shell > 0) { _shellPick = shell; _shellFilter = 0; }
            _shellDirty = true;
            if (Game.Menus != null) Game.Menus.OpenPage(Title);
        }

        /// <summary>
        /// Debug: opens the bag. When it is empty ten sample shells of all rarities go in first: two named ones, one of a
        /// form he has not earned (when there is such a form), the rest on forms he has.
        /// </summary>
        public static void DebugOpenShells()
        {
            if (LootGauntlets.Bag.Count == 0)
            {
                List<int> mine = new List<int>();
                int closed = -1;
                for (int i = 0; i < GauntletRules.Forms; i++)
                {
                    if (Gauntlets.Earned((ArmKind)i)) mine.Add(i);
                    else if (closed < 0) closed = i;
                }
                if (mine.Count == 0) mine.Add(0);
                bool quiet = LootGauntletCard.Quiet;
                LootGauntletCard.Quiet = true;
                for (int i = 0; i < 10; i++)
                {
                    int rarity = i % 6, form = i == 5 && closed >= 0 ? closed : mine[i % mine.Count];
                    LootGauntlets.Add(LootGauntletRules.Make(7001 + i * 977, (ArmKind)form, (Rarity)rarity, 6 + i * 5, i == 4 || i == 9));
                }
                LootGauntletCard.Quiet = quiet;
                if (LootGauntlets.Bag.Count > 0) LootGauntlets.Wear(LootGauntlets.Bag[0].Uid);
            }
            OpenShells();
        }

        /// <summary>Makes the next missing icons, once a frame while the page is open.</summary>
        private static void WarmIcons()
        {
            if (_warmFrame == Time.frameCount) return;
            _warmFrame = Time.frameCount;
            LookIcons.Warm();
        }

        // ================================================================== pieces others use too

        /// <summary>The colour of a shell's rarity.</summary>
        internal static Color ShellColor(LootGauntletSave s) { return GearSystem.RarityColor((Rarity)Mathf.Clamp(s != null ? s.Rarity : 0, 0, 5)); }

        /// <summary>The icon of a shell with the ring of its rarity: its form, or its own picture when it is a named one.</summary>
        internal static void ShellIcon(Rect r, LootGauntletSave s, float alpha)
        {
            if (s == null) return;
            WarFamily f = GauntletRules.Family((ArmKind)s.Form);
            if (s.Named >= 0) LookIcons.Draw(r, IconKind.Named, s.Named, f, s.Rarity, alpha);
            else LookIcons.Draw(r, IconKind.Form, s.Form, f, s.Rarity, alpha);
        }

        /// <summary>"Epic, level 40".</summary>
        internal static string ShellUnder(LootGauntletSave s) { return GearSystem.RarityName((Rarity)Mathf.Clamp(s.Rarity, 0, 5)) + ", level " + s.Level; }

        /// <summary>What breaking a shell down gives, in words: "25 Void Crystal and 1 Shard Chunk".</summary>
        internal static string BreakGain(LootGauntletSave s)
        {
            int chunks = LootGauntletRules.ChunksFor(s);
            int crystals = LootGauntletRules.CrystalsFor(s);
            return crystals + " " + FamilyCrystals.Name(GauntletRules.Family((ArmKind)s.Form)) + (crystals == 1 ? "" : "s") + (chunks > 0 ? " and " + chunks + " Shard Chunk" + (chunks == 1 ? "" : "s") : "");
        }

        private static bool PadInUse { get { return Pad.Connected && Pad.LastUsed; } }

        // ================================================================== the order of the bag

        private static int Order(LootGauntletSave a, LootGauntletSave b)
        {
            if (a.Favorite != b.Favorite) return a.Favorite ? -1 : 1;
            int d = 0;
            if (_shellSort == 0) d = (a.Seen ? 1 : 0) - (b.Seen ? 1 : 0);
            else if (_shellSort == 2) d = b.Rarity - a.Rarity;
            else if (_shellSort == 3) d = a.Form - b.Form;
            if (d != 0) return d;
            if (_shellSort != 0)
            {
                float w = LootGauntletRules.Worth(b) - LootGauntletRules.Worth(a);
                if (w > 0.0001f) return 1;
                if (w < -0.0001f) return -1;
            }
            return b.Uid - a.Uid;
        }

        /// <summary>Sorts a copy of the bag. It is made again only when something changed, so nothing jumps while he reads.</summary>
        private static void Rebuild(IList<LootGauntletSave> bag)
        {
            View.Clear();
            Array.Clear(PerForm, 0, PerForm.Length);
            for (int i = 0; i < bag.Count; i++)
            {
                LootGauntletSave s = bag[i];
                if (s == null || s.Form < 0 || s.Form >= GauntletRules.Forms) continue;
                PerForm[s.Form]++;
                if (_shellFilter == 0 || s.Form == _shellFilter - 1) View.Add(s);
            }
            View.Sort(ByOrder);
            _shellSeenCount = bag.Count;
            _shellDirty = false;
        }

        private static LootGauntletSave PickedOf()
        {
            for (int i = 0; i < View.Count; i++) if (View[i].Uid == _shellPick) return View[i];
            return null;
        }

        // ================================================================== the tab

        private static void DrawShells(Rect body, bool narrow)
        {
            IList<LootGauntletSave> bag = LootGauntlets.Bag;
            if (bag == null || bag.Count == 0)
            {
                DrawEmptyBag(GauntletShellLayout.Empty(body), narrow);
                return;
            }
            // A page that was closed for a while starts sorted again, at the top.
            if (Time.frameCount - _shellFrame > 2) { _shellDirty = true; _shellScroll = 0; _breakHeld = 0f; }
            _shellFrame = Time.frameCount;
            if (_shellDirty || bag.Count != _shellSeenCount) Rebuild(bag);
            LootGauntletSave picked = PickedOf();
            if (picked == null && View.Count > 0) { picked = View[0]; _shellPick = picked.Uid; }
            Rect bagRect = GauntletShellLayout.Bag(body), compare = GauntletShellLayout.Compare(body);
            DrawBag(bagRect, bag.Count, narrow);
            picked = PickedOf();
            if (picked == null)
            {
                UIKit.Text(GauntletShellLayout.Card(compare, 0), "No shell of this style in the bag.", narrow ? 17 : 19, White(0.75f), TextAnchor.MiddleCenter);
                return;
            }
            picked.Seen = true;
            ArmKind form = (ArmKind)picked.Form;
            LootGauntletSave worn = LootGauntlets.WornOf(form);
            DrawShellCard(GauntletShellLayout.Card(compare, 0), worn, form, false, picked, narrow);
            DrawShellCard(GauntletShellLayout.Card(compare, 1), picked, form, true, worn, narrow);
            DrawShellButtons(compare, picked, narrow);
        }

        private static void DrawEmptyBag(Rect r, bool narrow)
        {
            CrystalUi.Panel(r, CrystalUi.Pale, 0.8f, 0.55f);
            float s = 92f;
            for (int i = 0; i < FamilyCrystals.Families; i++)
                LookIcons.Draw(new Rect(r.center.x - 2f * (s + 10f) + 5f + i * (s + 10f), r.y + 22f, s, s), IconKind.Form, i, (WarFamily)i, i + 1, 0.55f);
            UIKit.Text(new Rect(r.x + 20f, r.y + 126f, r.width - 40f, 34f), "Your bag of shells is empty.", narrow ? 22 : 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 20f, r.y + 160f, r.width - 40f, 48f), "Shells come out of breaches: close one, open its chest, and the gauntlet inside lands here.", narrow ? 16 : 18, White(0.85f), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
        }

        // ================================================================== the bag

        private static void DrawBag(Rect bag, int owned, bool narrow)
        {
            Rect head = GauntletShellLayout.BagHead(bag);
            UIKit.Text(head, "YOUR SHELLS", 19, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            bool full = owned >= LootGauntletRules.MostInBag;
            UIKit.Text(new Rect(head.x + 150f, head.y, head.width - 150f, head.height), owned + " of " + LootGauntletRules.MostInBag + (full ? "  full" : ""), 17, full ? CrystalUi.Gold : White(0.85f), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (UIKit.Button(GauntletShellLayout.Sort(bag), SortNames[_shellSort], false, 15))
            {
                _shellSort = (_shellSort + 1) % SortNames.Length;
                _shellDirty = true;
                _shellScroll = 0;
            }
            for (int i = 0; i < GauntletShellLayout.Chips; i++) DrawChip(GauntletShellLayout.Chip(bag, i), i);

            int cols = GauntletShellLayout.Columns(bag), rows = GauntletShellLayout.Rows(bag), most = GauntletShellLayout.MostScroll(bag, View.Count);
            Scroll(GauntletShellLayout.Grid(bag), most);
            int first = _shellScroll * cols;
            for (int place = 0; place < cols * rows && first + place < View.Count; place++)
                DrawCell(GauntletShellLayout.Cell(bag, place), View[first + place], narrow);
            if (most > 0)
            {
                Rect bar = GauntletShellLayout.ScrollBar(bag);
                UIKit.Rect(bar, new Color(0f, 0f, 0f, 0.35f));
                float part = rows / (float)(rows + most), knob = bar.height * part;
                UIKit.Rect(new Rect(bar.x, bar.y + (bar.height - knob) * (_shellScroll / (float)most), bar.width, knob), White(0.55f));
            }
            string keys = PadInUse
                ? Pad.Tag(PadButton.South) + " wear   " + Pad.Tag(PadButton.West) + " favourite   hold " + Pad.Tag(PadButton.North) + " break down" + (most > 0 ? "   right stick: more" : "")
                : "Click picks, twice wears.   [Enter] wear   [F] favourite   hold [X] break down" + (most > 0 ? "   wheel: more" : "");
            UIKit.Text(GauntletShellLayout.BagFoot(bag), keys, narrow ? 13 : 15, White(0.6f), TextAnchor.MiddleLeft);
        }

        /// <summary>The wheel and the right stick move a long bag by rows.</summary>
        private static void Scroll(Rect grid, int most)
        {
            Event e = Event.current;
            if (e != null && e.type == EventType.ScrollWheel && grid.Contains(e.mousePosition))
            {
                _shellScroll += e.delta.y > 0f ? 1 : -1;
                e.Use();
            }
            if (e != null && e.type == EventType.Repaint)
            {
                float stick = Pad.Connected ? Pad.RightStick.y : 0f;
                _scrollWait -= Time.unscaledDeltaTime;
                if (Mathf.Abs(stick) > 0.5f && _scrollWait <= 0f)
                {
                    _shellScroll += stick < 0f ? 1 : -1;
                    _scrollWait = 0.18f;
                }
            }
            _shellScroll = Mathf.Clamp(_shellScroll, 0, most);
        }

        /// <summary>One filter: ALL, or the icon of a form (dim while the bag holds none of it).</summary>
        private static void DrawChip(Rect r, int chip)
        {
            bool hot, focused;
            bool click = ProgressionUI.Hotspot(r, out hot, out focused);
            bool chosen = _shellFilter == chip;
            int have = chip == 0 ? 1 : PerForm[chip - 1];
            if (chip == 0)
            {
                CrystalUi.Panel(r, chosen ? Color.white : CrystalUi.Pale, hot || chosen ? 1f : 0.7f, chosen ? 0.80f : 0.60f);
                UIKit.Text(r, "ALL", r.width < 46f ? 13 : 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            else
            {
                LookIcons.Draw(r, IconKind.Form, chip - 1, GauntletRules.Family((ArmKind)(chip - 1)), -1, have > 0 ? (hot || chosen ? 1f : 0.85f) : 0.28f);
                if (have > 1) UIKit.Text(new Rect(r.x, r.yMax - 16f, r.width - 1f, 16f), have.ToString(), 12, Color.white, TextAnchor.LowerRight, FontStyle.Bold);
            }
            if (chosen) UIKit.Frame(r, Color.white, 2f);
            if (focused) UIKit.Frame(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), UIKit.Cyan, 3f);
            if (!click) return;
            _shellFilter = chosen ? 0 : chip;
            _shellDirty = true;
            _shellScroll = 0;
        }

        /// <summary>One shell of the bag: a plate in the colour of its rarity, the large icon, its worth and level, and its marks.</summary>
        private static void DrawCell(Rect r, LootGauntletSave s, bool narrow)
        {
            Event e = Event.current;
            bool twice = e != null && e.type == EventType.MouseDown && e.clickCount >= 2;
            bool hot, focused;
            bool click = ProgressionUI.Hotspot(r, out hot, out focused);
            bool chosen = s.Uid == _shellPick, open = LootGauntlets.Open(s), worn = LootGauntlets.IsWorn(s);
            Color c = ShellColor(s);
            CrystalUi.Panel(r, c, hot || chosen ? 1f : 0.85f, chosen ? 0.84f : 0.66f);
            if (chosen) CrystalUi.Edge(r, Color.white, 1f);
            if (focused) UIKit.Frame(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), UIKit.Cyan, 3f);
            float size = Mathf.Min(r.width - 18f, r.height - 34f);
            Rect icon = new Rect(r.center.x - size * 0.5f, r.y + 6f, size, size);
            ShellIcon(icon, s, open ? 1f : 0.45f);
            if (!open) Lock(new Vector2(icon.center.x, icon.center.y), CrystalUi.Gold);
            UIKit.Text(new Rect(r.x + 7f, r.yMax - 26f, r.width - 14f, 22f), GauntletShellLayout.Signed(GauntletShellLayout.Percent(LootGauntletRules.Worth(s))), 16, Color.Lerp(c, Color.white, 0.55f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 7f, r.yMax - 26f, r.width - 14f, 22f), "L" + s.Level, 14, White(0.8f), TextAnchor.MiddleRight);
            if (worn)
            {
                ArmKind k = (ArmKind)s.Form;
                string hand = k == Gauntlets.Main ? "MAIN" : k == Gauntlets.Off ? "OFF" : "WORN";
                UIKit.Rect(new Rect(r.x + 4f, r.y + 4f, 46f, 18f), new Color(1f, 1f, 1f, 0.92f));
                UIKit.Text(new Rect(r.x + 4f, r.y + 4f, 46f, 18f), hand, 12, Color.black, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            }
            else if (!s.Seen)
            {
                UIKit.Rect(new Rect(r.x + 4f, r.y + 4f, 40f, 18f), CrystalUi.Gold);
                UIKit.Text(new Rect(r.x + 4f, r.y + 4f, 40f, 18f), "NEW", 12, Color.black, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            }
            if (s.Favorite) UIKit.Tex(new Rect(r.xMax - 26f, r.y + 3f, 22f, 22f), UIKit.Star, CrystalUi.Gold);
            // The pad looks at a shell by standing on it; its confirm button wears it.
            if (focused && !chosen) { _shellPick = s.Uid; _breakHeld = 0f; }
            if (!click) return;
            if ((chosen && focused) || twice) WearOrTell(s);
            _shellPick = s.Uid;
            _breakHeld = 0f;
        }

        // ================================================================== the two cards

        /// <summary>
        /// One card. s is the shell it shows (null: the bare crystal of the form), other the shell of the card beside it.
        /// The picked side carries the difference and the one answer.
        /// </summary>
        private static void DrawShellCard(Rect r, LootGauntletSave s, ArmKind form, bool pickedSide, LootGauntletSave other, bool narrow)
        {
            WarFamily f = GauntletRules.Family(form);
            Color c = s != null ? ShellColor(s) : Faded(CrystalUi.Family(f), 0.8f);
            bool same = s != null && ReferenceEquals(s, other), open = Gauntlets.Earned(form);
            CrystalUi.Panel(r, c, 1f, 0.74f);
            Rect head = GauntletShellLayout.CardHead(r);
            UIKit.Text(head, pickedSide ? "PICKED" : "YOU WEAR", 14, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            string hand = pickedSide ? (same ? "on your hands" : s.Favorite ? "favourite" : "") : form == Gauntlets.Main ? "first pair" : form == Gauntlets.Off ? "second pair" : "not worn now";
            UIKit.Text(head, hand, 13, White(0.7f), TextAnchor.MiddleRight);
            Rect icon = GauntletShellLayout.CardIcon(r);
            if (s != null) ShellIcon(icon, s, 1f);
            else LookIcons.Draw(icon, IconKind.Form, (int)form, f, -1, 0.7f);
            string name = s != null ? LootGauntletRules.NameOf(s) : "Bare crystal";
            UIKit.Text(GauntletShellLayout.CardName(r), name, narrow ? 20 : 25, s != null && s.Named >= 0 ? CrystalUi.Gold : Color.Lerp(c, Color.white, 0.35f), TextAnchor.MiddleLeft, FontStyle.Bold, true, true);
            UIKit.Text(GauntletShellLayout.CardUnder(r, 0), s != null ? ShellUnder(s) : "No shell on this style", narrow ? 15 : 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(GauntletShellLayout.CardUnder(r, 1), GauntletRules.Names[(int)form], narrow ? 13 : 15, Ink(f, 0.9f), TextAnchor.MiddleLeft);

            float worth = LootGauntletRules.Worth(s), against = LootGauntletRules.Worth(other);
            Rect big = GauntletShellLayout.CardWorth(r);
            UIKit.Text(new Rect(big.x, big.y, big.width, 14f), "WORTH", 12, White(0.6f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(big.x, big.y + 12f, big.width, big.height - 12f), GauntletShellLayout.Signed(GauntletShellLayout.Percent(worth)), narrow ? 48 : 58, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            Rect d0 = GauntletShellLayout.CardDiff(r, 0), d1 = GauntletShellLayout.CardDiff(r, 1);
            if (!pickedSide) UIKit.Text(new Rect(d0.x, d0.y, d0.width, d1.yMax - d0.y), "how much harder this style hits", narrow ? 13 : 15, White(0.6f), TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            else if (same) Badge(d0, "YOU WEAR THIS", Color.white, narrow);
            else
            {
                int verdict = GauntletShellLayout.Verdict(worth, against), diff = GauntletShellLayout.Percent(worth) - GauntletShellLayout.Percent(against);
                Color ink = verdict > 0 ? Good : verdict < 0 ? Bad : Color.white;
                if (verdict != 0) Arrow(new Vector2(d0.x + 9f, d0.center.y), 9f, verdict > 0, ink);
                UIKit.Text(new Rect(d0.x + (verdict != 0 ? 24f : 0f), d0.y, d0.width - 24f, d0.height), verdict == 0 ? "same worth" : GauntletShellLayout.Signed(diff), narrow ? 20 : 23, ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                Badge(d1, !open ? "SEALED" : verdict > 0 ? "BETTER" : "NOT BETTER", !open ? CrystalUi.Gold : verdict > 0 ? Good : verdict < 0 ? Bad : White(0.85f), narrow);
            }
            if (s == null)
            {
                UIKit.Text(GauntletShellLayout.Trait(r, 0), "A bare crystal hits as hard as the style itself. Any shell is more.", narrow ? 14 : 16, White(0.75f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return;
            }
            int row = 0;
            if (s.Named >= 0 && s.Named < LootGauntletRules.Named.Length)
            {
                Rect t = GauntletShellLayout.Trait(r, row++);
                LookIcons.Draw(GauntletShellLayout.TraitIcon(t), IconKind.Named, s.Named, f, s.Rarity);
                UIKit.Text(GauntletShellLayout.TraitWords(t, 0), "ITS OWN RULE", narrow ? 14 : 15, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(GauntletShellLayout.TraitWords(t, 1), LootGauntletRules.Named[s.Named].Rule, narrow ? 14 : 16, CrystalUi.Gold, TextAnchor.UpperLeft, FontStyle.Bold, true, true);
            }
            for (int i = 0; i < s.Traits.Count && row < GauntletShellLayout.TraitRows; i++)
            {
                int id = s.Traits[i];
                if (id < 0 || id >= LootGauntletRules.Traits.Length) continue;
                Rect t = GauntletShellLayout.Trait(r, row++);
                // A trait the other shell has too changes nothing: it is shown quieter.
                bool shared = other != null && !same && other.Traits.Contains(id);
                LookIcons.Draw(GauntletShellLayout.TraitIcon(t), IconKind.Trait, id, f, s.Rarity, shared ? 0.6f : 1f);
                UIKit.Text(GauntletShellLayout.TraitWords(t, 0), LootGauntletRules.Traits[id].Name + (shared ? "  (both)" : ""), narrow ? 16 : 17, shared ? White(0.7f) : Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(GauntletShellLayout.TraitWords(t, 1), LootGauntletRules.Traits[id].Line, narrow ? 14 : 15, White(shared ? 0.6f : 0.88f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            }
            if (pickedSide && !open)
            {
                Rect seal = GauntletShellLayout.Seal(r);
                UIKit.Rect(seal, new Color(0f, 0f, 0f, 0.35f));
                Lock(new Vector2(seal.x + 16f, seal.center.y), CrystalUi.Gold);
                UIKit.Text(new Rect(seal.x + 34f, seal.y + 2f, seal.width - 38f, seal.height - 4f), "Sealed until the style is yours. " + FormEarnRules.Where(form), narrow ? 13 : 14, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, true, true);
            }
        }

        /// <summary>The one answer of a comparison as a filled tag, so it is read before anything else.</summary>
        private static void Badge(Rect line, string word, Color ink, bool narrow)
        {
            Rect tag = new Rect(line.x, line.y + 1f, Mathf.Min(line.width, word.Length * (narrow ? 10.5f : 11.5f) + 22f), line.height - 2f);
            UIKit.Rect(tag, ink);
            UIKit.Text(tag, word, narrow ? 15 : 17, Color.black, TextAnchor.MiddleCenter, FontStyle.Bold, false);
        }

        /// <summary>A small arrow that points up or down.</summary>
        internal static void Arrow(Vector2 c, float size, bool up, Color k)
        {
            const int rows = 6;
            for (int i = 0; i < rows; i++)
            {
                float t = i / (float)(rows - 1), wide = size * (0.15f + 0.85f * (up ? t : 1f - t));
                UIKit.Rect(new Rect(c.x - wide, c.y - size * 0.7f + t * size * 1.4f, wide * 2f, size * 1.4f / rows + 0.5f), k);
            }
        }

        // ================================================================== wear, favourite, break down

        private static void WearOrTell(LootGauntletSave s)
        {
            if (s == null) return;
            ArmKind form = (ArmKind)s.Form;
            if (!LootGauntlets.Open(s)) { CrystalPage.Tell("Sealed. " + FormEarnRules.Where(form)); return; }
            if (LootGauntlets.IsWorn(s)) { CrystalPage.Tell(LootGauntletRules.NameOf(s) + " is on your " + GauntletRules.Names[s.Form] + " already."); return; }
            if (LootGauntlets.Wear(s.Uid)) CrystalPage.Tell(LootGauntletRules.NameOf(s) + " is on your " + GauntletRules.Names[s.Form] + " now.");
        }

        private static void Favour(LootGauntletSave s)
        {
            if (s == null) return;
            s.Favorite = !s.Favorite;
            _shellDirty = true;
            CrystalPage.Tell(s.Favorite ? LootGauntletRules.NameOf(s) + " is a favourite: it stays first and is never broken down." : LootGauntletRules.NameOf(s) + " is no favourite any more.");
        }

        private static string BreakProblem(LootGauntletSave s)
        {
            return s.Favorite ? "A favourite is never broken down. Unpin it first." : LootGauntlets.IsWorn(s) ? "You wear it. Take it off first." : null;
        }

        private static void DrawShellButtons(Rect compare, LootGauntletSave s, bool narrow)
        {
            bool pad = PadInUse, open = LootGauntlets.Open(s), worn = LootGauntlets.IsWorn(s);
            int size = narrow ? 15 : 17;
            string wearKey = pad ? Pad.Tag(PadButton.South) : "[Enter]", favKey = pad ? Pad.Tag(PadButton.West) : "[F]", breakKey = pad ? Pad.Tag(PadButton.North) : "[X]";
            if (ProgressionUI.Button(GauntletShellLayout.Button(compare, 0), worn ? "TAKE OFF" : "WEAR  " + wearKey, false, size, open))
            {
                if (worn) { LootGauntlets.TakeOff((ArmKind)s.Form); CrystalPage.Tell("Your " + GauntletRules.Names[s.Form] + " is bare again."); }
                else WearOrTell(s);
            }
            if (UIKit.Button(GauntletShellLayout.Button(compare, 1), (s.Favorite ? "UNPIN  " : "FAVOURITE  ") + favKey, false, size)) Favour(s);

            string problem = BreakProblem(s);
            Rect b = GauntletShellLayout.Button(compare, 2);
            bool clicked = ProgressionUI.Button(b, "BREAK DOWN  hold " + breakKey, false, size, problem == null);
            Event e = Event.current;
            bool mouse = e != null && GInput.Mouse(0) && b.Contains(e.mousePosition);
            bool held = mouse || GInput.Held(KeyCode.X) || (Pad.Connected && Pad.Held(PadButton.North));
            if (clicked && problem != null) CrystalPage.Tell(problem);
            if (_breakHeld > 0f) UIKit.Rect(new Rect(b.x, b.yMax - 6f, b.width * Mathf.Clamp01(_breakHeld / GauntletShellLayout.BreakHold), 6f), Bad);
            UIKit.Text(GauntletShellLayout.Note(compare, 0), problem ?? "Breaking it down gives " + BreakGain(s) + ".", narrow ? 14 : 16, White(0.8f), TextAnchor.MiddleLeft);
            string note = CrystalPage.Note;
            if (note != null) UIKit.Text(GauntletShellLayout.Note(compare, 1), note, narrow ? 14 : 16, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);

            // Keys and held buttons are read once a frame, not once for every event of the frame.
            if (e == null || e.type != EventType.Repaint || _shellKeysFrame == Time.frameCount) return;
            _shellKeysFrame = Time.frameCount;
            if (GInput.Down(KeyCode.F) || (Pad.Connected && Pad.Down(PadButton.West))) { Favour(s); return; }
            if (!held) { _breakHeld = 0f; _breakSpent = false; return; }
            if (_breakSpent) return;
            if (problem != null)
            {
                if (_breakHeld <= 0f && !mouse) CrystalPage.Tell(problem);
                _breakHeld = 0.0001f;
                return;
            }
            _breakHeld += Time.unscaledDeltaTime;
            if (_breakHeld < GauntletShellLayout.BreakHold) return;
            _breakHeld = 0f;
            _breakSpent = true;
            string gain = BreakGain(s), name = LootGauntletRules.NameOf(s);
            int at = View.IndexOf(s);
            if (!LootGauntlets.Break(s.Uid)) return;
            CrystalPage.Tell(name + " became " + gain + ".");
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.5f);
            // The next shell in the row is picked, so a row of them can be broken down one after the other.
            View.Remove(s);
            _shellPick = View.Count > 0 ? View[Mathf.Clamp(at, 0, View.Count - 1)].Uid : 0;
            _shellDirty = true;
        }
    }
}
