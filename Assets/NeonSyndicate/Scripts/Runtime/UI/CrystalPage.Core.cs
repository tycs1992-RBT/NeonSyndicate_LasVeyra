using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The middle of the CRYSTALS page: the core with its next level and price, six sockets, the sixteen Strains and
    /// everything about the one pressed last, with the one button that fits it (put it in, take it out, grow it, or show the
    /// way). It sends the same requests to the war's book that the WAR page always sent.
    /// </summary>
    public static partial class CrystalPage
    {
        private static void DrawCore(Rect r, bool narrow)
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            if (war == null || war.Book == null)
            {
                UIKit.Text(new Rect(r.x, r.y, r.width, 26f), "THE CORE", 20, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(r.x, r.y + 32f, r.width, 60f), "The core and the Strains rest in this session.", 16, White(0.8f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return;
            }
            int level = war.CoreLevel;
            UIKit.Text(new Rect(r.x, r.y, r.width, 26f), "THE CORE   LEVEL " + level + " OF " + ResonatorRules.MaxCore, 20, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            float pip = narrow ? 18f : 24f;
            for (int i = 0; i < ResonatorRules.MaxCore; i++)
            {
                Rect stone = new Rect(r.xMax - (ResonatorRules.MaxCore - i) * (pip + 4f) + 4f, r.y + 6f, pip, 14f);
                UIKit.Rect(stone, i < level ? UIKit.Cyan : new Color(0f, 0f, 0f, 0.5f));
                UIKit.Frame(stone, White(0.5f), 1f);
            }
            DrawNextLevel(r, war, narrow);
            IList<string> sockets = war.Book.Sockets;
            if (_socket >= sockets.Count) _socket = -1;
            for (int i = 0; i < ResonatorRules.MaxSockets; i++) DrawSocket(CrystalPageLayout.Socket(r, i), war, i, narrow);
            for (int i = 0; i < StrainRules.All.Length; i++) DrawStrain(CrystalPageLayout.Strain(r, i), war, StrainRules.All[i], narrow);
            DrawDetails(CrystalPageLayout.Details(r), war, narrow);
        }

        // ================================================================== the core

        private static void DrawNextLevel(Rect middle, CrystalWarSystem war, bool narrow)
        {
            CoreCost cost = ResonatorRules.CostFrom(war.CoreLevel);
            Rect r = CrystalPageLayout.Core(middle), button = CrystalPageLayout.CoreButton(middle);
            if (cost == null)
            {
                UIKit.Text(r, "The core is complete: " + ResonatorRules.MaxSockets + " sockets, and everything at full strength.", 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
                return;
            }
            UIKit.Text(new Rect(r.x, r.y, button.x - 8f - r.x, 24f), "Next: " + ResonatorRules.NextGives(war.CoreLevel), narrow ? 13 : 16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            int size = narrow ? 12 : 14;
            // Each piece of the price has its picture in front: the coin, or the crystal of the family.
            Rect coin = CrystalPageLayout.Price(middle, 0);
            CrystalUi.Coin(new Rect(coin.x, coin.y + 2f, 18f, 18f), 1f);
            UIKit.Text(new Rect(coin.x + 22f, coin.y, coin.width - 22f, coin.height), Money(cost), size, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < cost.Materials.Count; i++)
            {
                Rect piece = CrystalPageLayout.Price(middle, i + 1);
                float lead = PageIcons.Material(new Rect(piece.x - 1f, piece.y, 22f, 22f), cost.Materials[i].Key) ? 22f : 0f;
                UIKit.Text(new Rect(piece.x + lead, piece.y, piece.width - lead, piece.height), Piece(cost.Materials[i], narrow), size, Color.white, TextAnchor.MiddleLeft);
            }
            string place = war.AtCoreProblem;
            if (place != null)
            {
                if (UIKit.Button(button, "SHOW THE WAY", false, narrow ? 15 : 17)) Say(war.MarkCore() ? place + " The map shows the way." : place);
                return;
            }
            if (!UIKit.Button(button, "RAISE THE CORE", false, narrow ? 15 : 17)) return;
            string why;
            Say(war.RaiseCore(out why) ? "The core is level " + war.CoreLevel + " now." : why);
        }

        /// <summary>The money of a price, green when it is in hand.</summary>
        private static string Money(CoreCost cost)
        {
            return Paint(MathUtil.Money(cost.Money), Game.Economy != null && Game.Economy.CanAfford(cost.Money));
        }

        /// <summary>One material of a price: what he has and what it takes. Short names on a narrow screen.</summary>
        private static string Piece(KeyValuePair<string, int> m, bool narrow)
        {
            WarFamily f;
            int have = Game.Materials != null ? Game.Materials.Count(m.Key) : 0;
            string name = narrow && FamilyCrystals.TryFamily(m.Key, out f) ? MarkFusionRules.FamilyName(f) : MaterialDb.NameOf(m.Key);
            return Paint(name + " " + have + "/" + m.Value, have >= m.Value);
        }

        // ================================================================== sockets

        private static void DrawSocket(Rect r, CrystalWarSystem war, int slot, bool narrow)
        {
            IList<string> sockets = war.Book.Sockets;
            if (slot >= sockets.Count)
            {
                PagePanel.Row(r, false, false, false, CrystalUi.Pale, 0f, false);
                UIKit.Text(r, "Socket " + (slot + 1) + "\nat core level " + ResonatorRules.LevelForSocket(slot), narrow ? 11 : 14, White(0.5f), TextAnchor.MiddleCenter);
                return;
            }
            string id = sockets[slot];
            bool empty = string.IsNullOrEmpty(id), chosen = _socket == slot;
            if (UIKit.Button(r, "", chosen, 14))
            {
                _socket = chosen ? -1 : slot;
                if (!empty) _strain = id;
                Say(chosen ? "No socket chosen: a Strain takes the next free one." : "Socket " + (slot + 1) + " is chosen. Press a Strain to put it there.");
            }
            Color ink = chosen ? Color.black : (empty ? White(0.6f) : Ink(StrainRules.FamilyOf(id)));
            // The setting stands at the left: empty, or with the gem of the Strain that sits in it.
            // The setting stands beside the number: empty, or with the gem of the Strain that sits in it. The name keeps the whole width.
            float sign = narrow ? 18f : 24f, tx = r.x + sign + 11f, tw = r.xMax - tx - 3f;
            Rect set = new Rect(r.x + 7f, r.y + 3f, sign, sign);
            if (empty) CrystalUi.Socket(set, chosen ? Color.black : Color.white, chosen ? 0.55f : 0.35f);
            else PageIcons.Strain(set, id);
            UIKit.Text(new Rect(tx, r.y + 4f, tw, 18f), "SOCKET " + (slot + 1), 12, chosen ? ink : White(0.7f), TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
            UIKit.Text(new Rect(r.x + 3f, r.y + 22f, r.width - 6f, r.height - 26f), empty ? "empty" : StrainRules.NameOf(id), narrow ? 13 : 15, ink, TextAnchor.MiddleCenter, FontStyle.Bold, !chosen, true);
            if (!empty) UIKit.Rect(new Rect(r.x, r.yMax - 4f, r.width, 4f), MarkFusionRules.FamilyColor(StrainRules.FamilyOf(id)));
        }

        // ================================================================== Strains

        private static void DrawStrain(Rect r, CrystalWarSystem war, string id, bool narrow)
        {
            WarFamily f = StrainRules.FamilyOf(id);
            bool owned = war.Book.Owns(id), carried = war.Book.PendingEchoes.Contains(id), chosen = _strain == id;
            int slot = war.Book.Sockets.IndexOf(id);
            float lit = owned || chosen ? 1f : (carried ? 0.85f : 0.5f);
            if (Cell(r, chosen, f, lit)) PressStrain(war, id);
            float size = narrow ? 26f : 40f;
            Rect icon = new Rect(r.x + 8f, r.y + (r.height - size) * 0.5f, size, size);
            // One that sits in a socket stands in a white setting (a shape, not only a colour).
            if (slot >= 0) CrystalUi.Socket(new Rect(icon.x - 3f, icon.y - 3f, size + 6f, size + 6f), chosen ? Color.black : Color.white, 0.95f);
            PageIcons.Strain(icon, id, Mathf.Max(0.45f, lit));
            float tx = icon.xMax + 8f, tw = r.xMax - tx - 2f;
            Color ink = chosen ? Color.black : Ink(f, Mathf.Max(0.65f, lit));
            if (narrow)
            {
                UIKit.Text(new Rect(tx, r.y + 2f, tw, r.height - 4f), StrainRules.NameOf(id), 12, ink, TextAnchor.MiddleLeft, FontStyle.Bold, !chosen, true);
                return;
            }
            string state = slot >= 0 ? "in socket " + (slot + 1) : (owned ? "yours" : (carried ? "an echo you carry" : StrainMoreRules.PowerOf(id)));
            UIKit.Text(new Rect(tx, r.y + 9f, tw, 22f), StrainRules.NameOf(id), 16, ink, TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
            UIKit.Text(new Rect(tx, r.y + 31f, tw, 18f), state, 13, chosen ? ink : (slot >= 0 ? Color.white : (carried ? UIKit.Gold : White(owned ? 0.85f : 0.55f))), TextAnchor.MiddleLeft, FontStyle.Normal, !chosen);
        }

        /// <summary>A press shows the Strain. One he owns goes straight into the chosen socket, when a socket is chosen.</summary>
        private static void PressStrain(CrystalWarSystem war, string id)
        {
            bool again = _strain == id;
            _strain = id;
            if (!war.Book.Owns(id) || (_socket < 0 && !again)) return;
            PutIn(war, id);
        }

        private static void PutIn(CrystalWarSystem war, string id)
        {
            IList<string> sockets = war.Book.Sockets;
            int sits = sockets.IndexOf(id), to = _socket >= 0 ? _socket : sockets.IndexOf("");
            if (sits >= 0 && (_socket < 0 || sits == _socket))
            {
                war.Book.Unsocket(sits);
                Say(StrainRules.NameOf(id) + " rests. Socket " + (sits + 1) + " is empty.");
                return;
            }
            if (to < 0) { Say("Every socket is full. Choose a socket first, then the Strain takes its place."); return; }
            if (war.Book.Socket(to, id)) Say(StrainRules.NameOf(id) + " sits in socket " + (to + 1) + ". " + StrainMoreRules.Hint(id));
            _socket = -1;
        }

        // ================================================================== the one pressed last

        private static void DrawDetails(Rect r, CrystalWarSystem war, bool narrow)
        {
            UIKit.Rect(r, UIKit.PanelLight);
            string id = _strain;
            if (id == null)
            {
                foreach (string s in war.Book.Sockets) if (id == null && !string.IsNullOrEmpty(s)) id = s;
                if (id == null) id = war.Book.StrainsOwned.Count > 0 ? war.Book.StrainsOwned[0] : StrainRules.All[0];
                _strain = id;
            }
            WarFamily f = StrainRules.FamilyOf(id);
            bool owned = war.Book.Owns(id), carried = war.Book.PendingEchoes.Contains(id);
            int slot = war.Book.Sockets.IndexOf(id);
            float x = r.x + 14f, w = r.width - 28f, y = r.y + 8f;
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), MarkFusionRules.FamilyColor(f));
            // Its gem stands large beside the name and the words.
            float big = narrow ? 48f : PageIcons.Card, hx = x + big + 10f, hw = w - big - 10f;
            PageIcons.Strain(new Rect(x - 2f, y + 2f, big, big), id, owned || carried ? 1f : 0.6f);
            UIKit.Text(new Rect(hx, y, hw, 26f), StrainRules.NameOf(id), 21, Ink(f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(hx, y, hw, 26f), MarkFusionRules.FamilyName(f) + ", " + StrainMoreRules.PowerOf(id), 15, White(0.85f), TextAnchor.MiddleRight);
            int size = narrow ? 14 : 16;
            UIKit.Text(new Rect(hx, y + 32f, hw, 44f), StrainRules.Describe(id), narrow ? 14 : 18, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            float foot = r.yMax - 48f, bw = narrow ? 180f : 250f;
            Rect button = new Rect(r.xMax - bw - 10f, foot, bw, 40f);
            Rect line = new Rect(x, y + 84f, w, Mathf.Max(20f, foot - y - 88f)), last = new Rect(x, foot - 2f, w - bw - 12f, 44f);
            if (owned)
            {
                UIKit.Text(line, "How: " + StrainMoreRules.Hint(id), size, White(0.85f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                UIKit.Text(last, slot >= 0 ? "It sits in socket " + (slot + 1) + "." : "It is yours and rests.", size, White(0.85f), TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
                if (UIKit.Button(button, slot >= 0 && (_socket < 0 || _socket == slot) ? "TAKE IT OUT" : (_socket >= 0 ? "PUT IT IN SOCKET " + (_socket + 1) : "PUT IT IN A SOCKET"), false, 16)) PutIn(war, id);
                return;
            }
            if (carried)
            {
                UIKit.Text(line, "How: " + StrainMoreRules.Hint(id), size, White(0.85f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                UIKit.Text(last, war.HomeMissing ? "You carry its echo." : "You carry its echo. Infuse it at Hearthspire's core.", size, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
                if (war.HomeMissing) { if (UIKit.Button(button, "INFUSE IT HERE", false, 16)) war.InfuseEchoes(Game.PlayerPosition); }
                else if (UIKit.Button(button, "SHOW THE WAY", false, 16)) Say(war.MarkCore() ? "The map shows the way to Hearthspire." : "Hearthspire is not ready.");
                return;
            }
            CoreCost cost = StrainBattleRules.Price(id);
            if (cost == null)
            {
                KeepDefinition k = war.KeepOf(id);
                KeepView v = k != null ? war.View(k.id) : null;
                string where = k == null ? "a keep" : k.title + (v != null ? ", " + KeepPlacementWords.Side(v.Origin) + " of the city" : "");
                UIKit.Text(line, "Its echo lies in " + where + ". Siphon the Heartshard there once and carry the echo home.", size, White(0.85f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                if (UIKit.Button(button, "SHOW THE WAY", false, 16)) Say(war.MarkKeep(id) ? "The map shows the way to " + k.title + "." : "That keep is not in this world.");
                return;
            }
            UIKit.Text(line, "Grow it at Hearthspire's core: " + Money(cost) + "   " + Piece(cost.Materials[0], false) + "\nOr win a Shatter Night, or siphon " + (f == WarFamily.Ember ? "an " : "a ") + MarkFusionRules.FamilyName(f) + " keep again: each brings one new echo for free.",
                       size, White(0.85f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            string place = war.AtCoreProblem;
            if (place == null)
            {
                string why;
                if (UIKit.Button(button, "GROW IT", false, 17)) Say(war.GrowStrain(id, out why) ? StrainRules.NameOf(id) + " is yours. " + StrainMoreRules.Hint(id) : why);
            }
            else if (UIKit.Button(button, "SHOW THE WAY", false, 16)) Say(war.MarkCore() ? place + " The map shows the way." : place);
        }
    }
}
