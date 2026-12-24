using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The right column of sub tab ARMS: the core (level 1 to 10, what the next level gives and costs, the button that raises
    /// it), its six sockets with the Strains that sit in them, and the seventeen powers in small with the facet each wears.
    /// A press on a socket opens sub tab CRYSTALS with that socket chosen.
    /// </summary>
    public static partial class GauntletsPage
    {
        private static int[] _order;

        /// <summary>The powers sorted by family, the way the power wheel shows them.</summary>
        private static int[] PowerOrder()
        {
            if (_order != null) return _order;
            List<int> all = new List<int>();
            for (int f = 0; f < GauntletsPageLayout.Families; f++) all.AddRange(PowerWheelRules.Quarter((WarFamily)f));
            _order = all.ToArray();
            return _order;
        }

        private static void DrawSide(Rect right, bool narrow)
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            DrawCoreBox(GauntletsPageLayout.Core(right), war, narrow);
            DrawArtifactSocket(GauntletsPageLayout.Artifact(right), narrow);
            Rect head = GauntletsPageLayout.SocketHead(right);
            UIKit.Text(head, "SOCKETS AND STRAINS", 17, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (!narrow) UIKit.Text(head, "press one to change it", 13, White(0.6f), TextAnchor.MiddleRight);
            for (int i = 0; i < ResonatorRules.MaxSockets; i++) DrawSocket(GauntletsPageLayout.Socket(right, i), war, i, narrow);
            DrawPowers(right, narrow);
        }

        private static void DrawCoreBox(Rect r, CrystalWarSystem war, bool narrow)
        {
            CrystalUi.Panel(r, CrystalUi.Pale, 1f, 0.68f);
            float x = r.x + 14f, w = r.width - 28f;
            UIKit.Text(new Rect(x, r.y + 8f, w, 24f), "THE CORE", 19, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (war == null || war.Book == null)
            {
                UIKit.Text(GauntletsPageLayout.CoreNext(r), "The core rests in this session.", 15, White(0.8f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return;
            }
            int level = war.CoreLevel;
            UIKit.Text(new Rect(x, r.y + 8f, w, 24f), "LEVEL " + level + " OF " + ResonatorRules.MaxCore, 16, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            for (int i = 0; i < ResonatorRules.MaxCore; i++) CrystalUi.Gem(GauntletsPageLayout.CoreStone(r, i), i < level ? CrystalUi.Gold : CrystalUi.Pale, i < level ? 1f : 0f);
            CoreCost cost = ResonatorRules.CostFrom(level);
            if (cost == null)
            {
                UIKit.Text(GauntletsPageLayout.CoreNext(r), "The core is complete: six sockets, and everything at full strength.", narrow ? 14 : 16, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return;
            }
            UIKit.Text(GauntletsPageLayout.CoreNext(r), "Next: " + ResonatorRules.NextGives(level), narrow ? 14 : 16, Color.white, TextAnchor.UpperLeft, FontStyle.Bold, true, true);
            int size = narrow ? 13 : 15;
            UIKit.Text(GauntletsPageLayout.CorePrice(r, 0), CrystalPage.MoneyText(cost), size, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < cost.Materials.Count && i + 1 < GauntletsPageLayout.PricePieces; i++)
            {
                Rect piece = GauntletsPageLayout.CorePrice(r, i + 1);
                WarFamily family;
                // A family crystal in the price shows its own stone before the words.
                if (FamilyCrystals.TryFamily(cost.Materials[i].Key, out family))
                {
                    LookIcons.Draw(new Rect(piece.x - 2f, piece.y + 1f, 21f, 21f), IconKind.Crystal, (int)family, family);
                    piece = new Rect(piece.x + 21f, piece.y, piece.width - 21f, piece.height);
                }
                UIKit.Text(piece, CrystalPage.PieceText(cost.Materials[i], true), size, Color.white, TextAnchor.MiddleLeft);
            }
            Rect button = GauntletsPageLayout.CoreButton(r);
            string place = war.AtCoreProblem;
            if (place != null)
            {
                if (UIKit.Button(button, "SHOW THE WAY", false, narrow ? 14 : 16)) CrystalPage.Tell(war.MarkCore() ? place + " The map shows the way." : place);
                return;
            }
            if (!UIKit.Button(button, "RAISE IT", false, narrow ? 16 : 18)) return;
            string why;
            CrystalPage.Tell(war.RaiseCore(out why) ? "The core is level " + war.CoreLevel + " now." : why);
        }

        private static void DrawSocket(Rect r, CrystalWarSystem war, int slot, bool narrow)
        {
            IList<string> sockets = war != null && war.Book != null ? war.Book.Sockets : null;
            float s = Mathf.Min(r.width - 8f, 46f);
            Rect stone = new Rect(r.center.x - s * 0.5f, r.y + 2f, s, s), words = new Rect(r.x, stone.yMax, r.width, r.yMax - stone.yMax);
            if (sockets == null || slot >= sockets.Count)
            {
                CrystalUi.Socket(stone, CrystalUi.Pale, 0.3f);
                Lock(new Vector2(stone.center.x, stone.center.y + 1f), White(0.4f));
                UIKit.Text(words, "core " + ResonatorRules.LevelForSocket(slot), 13, White(0.5f), TextAnchor.MiddleCenter);
                return;
            }
            bool hot, focused;
            bool click = ProgressionUI.Hotspot(r, out hot, out focused);
            string id = sockets[slot];
            bool empty = string.IsNullOrEmpty(id);
            Color c = empty ? CrystalUi.Pale : CrystalUi.Family(StrainRules.FamilyOf(id));
            if (hot) CrystalUi.Glow(new Rect(stone.x - 10f, stone.y - 10f, s + 20f, s + 20f), Faded(c, 0.35f));
            int strain = empty ? -1 : System.Array.IndexOf(StrainRules.All, id);
            if (strain >= 0 && IconGlyphs.Known(IconKind.Strain, strain)) LookIcons.Draw(stone, IconKind.Strain, strain, StrainRules.FamilyOf(id));
            else
            {
                CrystalUi.Socket(stone, c, empty ? 0.6f : 1f);
                if (!empty) UIKit.Text(stone, StrainMoreRules.Letters(id), 16, Color.Lerp(c, Color.white, 0.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            if (focused) UIKit.Frame(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), UIKit.Cyan, 3f);
            UIKit.Text(words, empty ? "empty" : StrainRules.NameOf(id), narrow ? 12 : 13, empty ? White(0.55f) : Color.white, TextAnchor.MiddleCenter, FontStyle.Normal, true, true);
            if (!click) return;
            _tab = 1;
            CrystalPage.ChooseSocket(slot);
            CrystalPage.Tell("Socket " + (slot + 1) + " is chosen. Press a Strain to put it there.");
        }

        private static void DrawPowers(Rect right, bool narrow)
        {
            Abilities a = Game.Abilities;
            int[] order = PowerOrder();
            int known = 0, count = Mathf.Min(order.Length, GauntletsPageLayout.Powers);
            for (int i = 0; i < count; i++) if (Knows(a, order[i])) known++;
            Rect head = GauntletsPageLayout.PowerHead(right);
            UIKit.Text(head, "POWERS AND THEIR FACETS", 17, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(head, known + " of " + count, 14, White(0.75f), TextAnchor.MiddleRight);
            for (int i = 0; i < count; i++)
            {
                int power = order[i];
                if (power < 0 || power >= Abilities.Spells.Length) continue;
                Rect r = GauntletsPageLayout.Power(right, i);
                WarFamily f = CrystalPowerRules.FamilyOf(power);
                bool mine = Knows(a, power);
                Color c = CrystalUi.Family(f);
                UIKit.Rect(r, new Color(0f, 0f, 0f, 0.28f));
                UIKit.Rect(new Rect(r.x, r.y, 4f, r.height), Faded(c, mine ? 1f : 0.35f));
                float half = r.height * 0.52f, sign = Mathf.Min(r.height - 2f, 40f), tx = r.x + 10f + sign + 6f;
                LookIcons.Draw(new Rect(r.x + 8f, r.center.y - sign * 0.5f, sign, sign), IconKind.Power, power, f, -1, mine ? 1f : 0.4f);
                UIKit.Text(new Rect(tx, r.y, r.xMax - 2f - tx, half), Abilities.Spells[power].Name, narrow ? 14 : r.height < 33f ? 15 : 16, Ink(f, mine ? 1f : 0.5f), TextAnchor.MiddleLeft, FontStyle.Bold);
                int worn = mine ? CrystalPage.FacetWorn(power) : 0;
                string facet = !mine ? "not yours yet" : worn > 0 ? FacetRules.Name(power, worn) : "plain";
                float low = r.height - half, mark = Mathf.Min(low, 18f);
                // The facet a power wears shows its own small sign before its name.
                if (worn > 0) LookIcons.Draw(new Rect(tx - 2f, r.y + half - 2f + (low - mark) * 0.5f, mark, mark), IconKind.Facet, power * 2 + worn - 1, f);
                UIKit.Text(new Rect(worn > 0 ? tx + mark + 2f : tx, r.y + half - 2f, r.xMax - 2f - tx - (worn > 0 ? mark + 2f : 0f), low), facet, narrow ? 12 : r.height < 33f ? 13 : 14, worn > 0 ? Color.white : White(0.55f), TextAnchor.MiddleLeft);
            }
            Rect foot = GauntletsPageLayout.PowerFoot(right);
            bool shrine = AtShrine;
            Rect button = new Rect(foot.xMax - 150f, foot.y + 2f, 150f, foot.height - 2f);
            UIKit.Text(new Rect(foot.x, foot.y, foot.width - 158f, foot.height), shrine ? "You stand at a shrine." : "Facets are changed at a shrine.", narrow ? 13 : 15, shrine ? CrystalUi.Gold : White(0.75f), TextAnchor.MiddleLeft);
            if (UIKit.Button(button, shrine ? "CHOOSE" : "ALL FACETS", false, 14)) _tab = 1;
        }

        private static bool Knows(Abilities a, int power)
        {
            return a != null && power >= 0 && power < a.Unlocked.Length && a.Unlocked[power];
        }
    }
}
