using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Sub tab ARMS of the GAUNTLETS page: the two arms as large crystals with a few plain words about what each does, the
    /// twelve forms in four columns (a column is a family), and everything about the chosen form with the buttons that wear
    /// it. A form he does not have shows a lock and the exact place where it is earned.
    /// </summary>
    public static partial class GauntletsPage
    {
        private static readonly string[] LineNames = { "LIGHT", "HEAVY", "FAR MOVE", "SPECIAL" };

        private static void DrawArms(Rect body, bool narrow)
        {
            Rect left = GauntletsPageLayout.Left(body), middle = GauntletsPageLayout.Middle(body), right = GauntletsPageLayout.Right(body);
            ArmKind main = Gauntlets.Main, off = Gauntlets.Off;
            if (_form < 0 || _form >= GauntletRules.Forms) _form = (int)main;
            DrawArm(GauntletsPageLayout.Arm(left, 0), 0, main, narrow);
            DrawArm(GauntletsPageLayout.Arm(left, 1), 1, off, narrow);
            if (UIKit.Button(GauntletsPageLayout.Swap(left), "CHANGE PAIRS", false, 18))
            {
                if (main == off) CrystalPage.Tell("Your second gauntlet is not awake yet.");
                else
                {
                    Gauntlets.SetMain(off);
                    CrystalPage.Tell(GauntletRules.Names[(int)off] + " attacks now, " + GauntletRules.Names[(int)main] + " guards.");
                }
            }
            UIKit.Text(new Rect(middle.x, middle.y, middle.width, 24f), "THE TWELVE STYLES", 19, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(middle.x, middle.y, middle.width, 24f), Gauntlets.Count + " of " + GauntletRules.Forms + " are yours", 16, White(0.85f), TextAnchor.MiddleRight);
            for (int f = 0; f < GauntletsPageLayout.Families; f++)
            {
                Rect head = GauntletsPageLayout.Family(middle, f);
                string family = MarkFusionRules.FamilyName((WarFamily)f).ToUpperInvariant();
                float wide = family.Length * 10f + 26f;
                LookIcons.Draw(new Rect(head.center.x - wide * 0.5f, head.y, 20f, 20f), IconKind.Family, f, (WarFamily)f);
                UIKit.Text(new Rect(head.x + 13f, head.y, head.width - 13f, head.height), family, 15, Ink((WarFamily)f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Rect(new Rect(head.x, head.yMax - 3f, head.width, 1f), Ink((WarFamily)f, 0.45f));
            }
            for (int i = 0; i < GauntletRules.Forms; i++) DrawForm(GauntletsPageLayout.Form(middle, i), (ArmKind)i, main, off, narrow);
            DrawDetail(GauntletsPageLayout.Detail(middle), (ArmKind)_form, main, off, narrow);
            DrawSide(right, narrow);
        }

        // ================================================================== the two arms

        /// <summary>One arm: a large crystal that has grown with the mastery of its form, and four short lines.</summary>
        private static void DrawArm(Rect r, int hand, ArmKind k, bool narrow)
        {
            WarFamily f = GauntletRules.Family(k);
            Color c = CrystalUi.Family(f);
            CrystalUi.Panel(r, c, 1f, 0.68f);
            Rect crystal = GauntletsPageLayout.ArmCrystal(r);
            BigCrystal(crystal, k, Gauntlets.Level(k), hand * 1.7f, 1f);
            float x = crystal.xMax + 12f, w = r.xMax - 10f - x;
            UIKit.Text(new Rect(x, r.y + 10f, w, 20f), hand == 0 ? "FIRST PAIR" : "SECOND PAIR", 14, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (!narrow) UIKit.Text(new Rect(x, r.y + 10f, w, 20f), hand == 0 ? "attacks" : "guards", 14, White(0.7f), TextAnchor.MiddleRight);
            UIKit.Text(new Rect(x, r.y + 32f, w, 34f), GauntletRules.Names[(int)k], narrow ? 21 : 26, Ink(f), TextAnchor.MiddleLeft, FontStyle.Bold);
            LootGauntletSave shell = LootGauntlets.WornOf(k);
            // An arm that wears a loot gauntlet says which one, in the colour of its rarity; the ring is around its sign.
            string under = shell != null ? LootGauntletRules.NameOf(shell) + "  " + GauntletShellLayout.Signed(GauntletShellLayout.Percent(LootGauntletRules.Worth(shell)))
                : hand == 0 ? "Leaves the mark " + Marks[(int)f] : "Sets marks off, guards";
            UIKit.Text(new Rect(x, r.y + 68f, w, 22f), under, narrow ? 13 : 15, shell != null ? Color.Lerp(ShellColor(shell), Color.white, 0.3f) : White(0.85f), TextAnchor.MiddleLeft, shell != null ? FontStyle.Bold : FontStyle.Normal);
            for (int i = 0; i < 4; i++)
            {
                Rect line = GauntletsPageLayout.ArmLine(r, i);
                bool strong = hand == 0 ? i < 3 : i == 3;
                string words = i == 0 ? FormEarnRules.Light(k) : i == 1 ? FormEarnRules.Heavy(k) : i == 2 ? FormEarnRules.Far(k) : SpecialRules.Of(k).Name;
                UIKit.Text(new Rect(line.x, line.y, line.width, 16f), LineNames[i], 12, strong ? Ink(f, 0.95f) : White(0.5f), TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(line.x, line.y + 16f, line.width, line.height - 18f), words, narrow ? 14 : 16, White(strong ? 0.95f : 0.6f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            }
        }

        /// <summary>
        /// A cluster of cut stones in the family's colour: one tall stone, and one more shard for every level of mastery.
        /// grown runs from 0 to 1 while a new form grows (the moment it is earned).
        /// </summary>
        internal static void BigCrystal(Rect r, ArmKind k, int level, float phase, float grown)
        {
            Color c = CrystalUi.Family(k);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.6f + phase), w = r.width, h = r.height * 0.80f;
            float foot = r.y + h;
            // The light stays inside the card: a little wider than the stones, never over the edge.
            CrystalUi.Glow(new Rect(r.x - 6f, r.y + h * 0.5f - w * 0.9f, w + 12f, w * 1.8f), Faded(c, (0.24f + 0.12f * pulse) * grown));
            Color dark = new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.70f, c.a);
            if (level >= 2) Shard(new Rect(r.x, foot - h * 0.52f * grown, w * 0.36f, h * 0.52f * grown), dark);
            if (level >= 3) Shard(new Rect(r.xMax - w * 0.38f, foot - h * 0.64f * grown, w * 0.38f, h * 0.64f * grown), dark);
            if (level >= 4) Shard(new Rect(r.x + w * 0.08f, foot - h * 0.30f * grown, w * 0.26f, h * 0.30f * grown), c);
            if (level >= 5) Shard(new Rect(r.xMax - w * 0.32f, foot - h * 0.34f * grown, w * 0.24f, h * 0.34f * grown), c);
            Shard(new Rect(r.x + w * 0.17f, foot - h * grown, w * 0.66f, h * grown), c);
            float s = Mathf.Min(w * 0.72f, 62f);
            Rect socket = new Rect(r.center.x - s * 0.5f, r.yMax - s, s, s);
            LootGauntletSave shell = LootGauntlets.WornOf(k);
            if (shell != null) ShellIcon(socket, shell, grown);
            else LookIcons.Draw(socket, IconKind.Form, (int)k, GauntletRules.Family(k), -1, grown);
        }

        private static void Shard(Rect r, Color c)
        {
            if (r.height > 3f) CrystalUi.Gem(r, c, 1f);
        }

        // ================================================================== the twelve forms

        /// <summary>One form: its sign, its mastery as five growing stones and a bar, or a lock and where it is earned.</summary>
        private static void DrawForm(Rect r, ArmKind k, ArmKind main, ArmKind off, bool narrow)
        {
            bool hot, focused;
            bool click = ProgressionUI.Hotspot(r, out hot, out focused);
            bool owned = Gauntlets.Owns(k), chosen = _form == (int)k, worn = owned && (k == main || k == off);
            WarFamily f = GauntletRules.Family(k);
            Color c = CrystalUi.Family(f);
            CrystalUi.Panel(r, c, owned ? (hot ? 1f : 0.85f) : (hot ? 0.7f : 0.45f), chosen ? 0.80f : 0.62f);
            if (chosen) CrystalUi.Edge(r, Color.white, 1f);
            if (focused) UIKit.Frame(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), UIKit.Cyan, 3f);
            float s = narrow ? 44f : 56f;
            Rect socket = new Rect(r.x + 8f, r.y + 8f, s, s);
            LootGauntletSave shell = owned ? LootGauntlets.WornOf(k) : null;
            if (shell != null) ShellIcon(socket, shell, 1f);
            else LookIcons.Draw(socket, IconKind.Form, (int)k, f, -1, owned ? 1f : 0.4f);
            float tx = socket.xMax + 8f;
            UIKit.Text(new Rect(tx, r.y + 6f, r.xMax - 6f - tx, s + 4f), GauntletRules.Names[(int)k], narrow ? 14 : 17, Ink(f, owned ? 1f : 0.62f), TextAnchor.MiddleLeft, FontStyle.Bold, true, true);
            if (owned)
            {
                int[] use = Gauntlets.Save.FormUse;
                int points = use != null && (int)k < use.Length ? use[(int)k] : 0, level = GauntletRules.Level(points);
                float baseLine = r.yMax - 24f;
                for (int i = 0; i < GauntletRules.MasteryLevels; i++)
                {
                    float gh = 14f + i * 4f;
                    CrystalUi.Gem(new Rect(r.x + 10f + i * (narrow ? 14f : 19f), baseLine - gh, narrow ? 11f : 15f, gh), c, i < level ? 1f : 0f);
                }
                // A narrow card has room for the hand or the bare number only.
                string word = worn ? (k == main ? "MAIN" : "OFF") : narrow ? level.ToString() : (level >= GauntletRules.MasteryLevels ? "mastered" : "level " + level);
                float wx = r.x + (narrow ? 84f : 108f);
                UIKit.Text(new Rect(wx, baseLine - 24f, r.xMax - 6f - wx, 24f), word, narrow ? 13 : worn ? 16 : 15, worn ? Color.white : White(0.8f), TextAnchor.LowerRight, worn ? FontStyle.Bold : FontStyle.Normal);
                CrystalUi.Bar(new Rect(r.x + 10f, r.yMax - 16f, r.width - 20f, 8f), GauntletRules.Progress(points), c, 0.6f);
            }
            else
            {
                Lock(new Vector2(r.x + 19f, r.yMax - 28f), CrystalUi.Gold);
                UIKit.Text(new Rect(r.x + 36f, r.yMax - 48f, r.width - 42f, 40f), FormEarnRules.Short(k), narrow ? 14 : 16, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            }
            if (!click) return;
            if (chosen && owned && k != main)
            {
                Gauntlets.SetMain(k);
                CrystalPage.Tell(GauntletRules.Names[(int)k] + " is your first pair now.");
            }
            _form = (int)k;
        }

        /// <summary>A small padlock around a point.</summary>
        private static void Lock(Vector2 c, Color ink)
        {
            UIKit.Frame(new Rect(c.x - 6f, c.y - 12f, 12f, 12f), ink, 2f);
            UIKit.Rect(new Rect(c.x - 9f, c.y - 3f, 18f, 14f), ink);
            UIKit.Rect(new Rect(c.x - 1.5f, c.y + 1f, 3f, 6f), new Color(0f, 0f, 0f, 0.8f));
        }

        // ================================================================== the chosen form

        private static void DrawDetail(Rect r, ArmKind k, ArmKind main, ArmKind off, bool narrow)
        {
            WarFamily f = GauntletRules.Family(k);
            Color c = CrystalUi.Family(f);
            bool owned = Gauntlets.Owns(k);
            CrystalUi.Panel(r, c, 1f, 0.72f);
            float x = r.x + 16f, w = r.width - 32f;
            LookIcons.Draw(new Rect(x - 4f, r.y + 6f, 36f, 36f), IconKind.Form, (int)k, f, -1, owned ? 1f : 0.5f);
            UIKit.Text(new Rect(x + 38f, r.y + 8f, w - 38f, 32f), GauntletRules.Names[(int)k], narrow ? 22 : 26, Ink(f), TextAnchor.MiddleLeft, FontStyle.Bold);
            int level = Gauntlets.Level(k);
            string state = !owned ? "NOT YOURS YET" : (k == main ? "FIRST PAIR" : k == off ? "SECOND PAIR" : "YOURS") + "   mastery " + level + " of " + GauntletRules.MasteryLevels;
            UIKit.Text(new Rect(x, r.y + 8f, w, 32f), state, narrow ? 14 : 16, owned ? White(0.85f) : CrystalUi.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            int size = narrow ? 15 : 17;
            UIKit.Text(new Rect(x, r.y + 42f, w, 44f), GauntletRules.Blurbs[(int)k], size, White(0.95f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            if (owned)
            {
                HandSpecial special = SpecialRules.Of(k);
                UIKit.Text(new Rect(x, r.y + 88f, w, 44f), "As your second pair: " + special.Name + ". " + special.Text, size, White(0.8f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            }
            else UIKit.Text(new Rect(x, r.y + 88f, w, 44f), "How to earn it: " + FormEarnRules.Where(k), size, CrystalUi.Gold, TextAnchor.UpperLeft, FontStyle.Bold, true, true);
            // Light, heavy and far move of the chosen form, three short pieces beside each other.
            float third = w / 3f;
            for (int i = 0; i < 3; i++)
            {
                string words = i == 0 ? FormEarnRules.Light(k) : i == 1 ? FormEarnRules.Heavy(k) : FormEarnRules.Far(k);
                Rect cell = new Rect(x + i * third, r.y + 136f, third - 10f, r.yMax - 86f - (r.y + 136f));
                UIKit.Text(new Rect(cell.x, cell.y, cell.width, 14f), LineNames[i], 12, Ink(f, 0.9f), TextAnchor.MiddleLeft, FontStyle.Bold);
                if (cell.height >= 30f) UIKit.Text(new Rect(cell.x, cell.y + 14f, cell.width, cell.height - 14f), words, narrow ? 13 : 15, White(0.85f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            }
            string note = CrystalPage.Note;
            string plain = owned ? "Hits make a style grow, heavy ones faster, marks you set off most." : "The lock opens the moment you earn it.";
            UIKit.Text(new Rect(x, r.yMax - 82f, w, 24f), note ?? plain, narrow ? 13 : 15, note != null ? CrystalUi.Gold : White(0.6f), TextAnchor.MiddleLeft);
            if (owned)
            {
                if (UIKit.Button(GauntletsPageLayout.DetailButton(r, 0), "FIRST PAIR", k == main, narrow ? 15 : 18) && k != main)
                {
                    Gauntlets.SetMain(k);
                    CrystalPage.Tell(GauntletRules.Names[(int)k] + " is your first pair now.");
                }
                if (UIKit.Button(GauntletsPageLayout.DetailButton(r, 1), "SECOND PAIR", k == off && k != main, narrow ? 15 : 18) && k != off)
                {
                    Gauntlets.SetOff(k);
                    CrystalPage.Tell(GauntletRules.Names[(int)k] + " is your second pair now.");
                }
            }
            if (UIKit.Button(GauntletsPageLayout.DetailButton(r, owned ? 2 : 0), "LESSONS", false, narrow ? 15 : 18) && Game.Menus != null) Game.Menus.OpenPage("MOVES");
        }
    }
}
