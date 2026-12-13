using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The WAR pause tab (Order 36, beside STRONGHOLDS): every keep with its syndicate, family, state and level, the
    /// selected keep's details and a button that marks it on the GPS; every Strain (owned, carried home, still to find,
    /// or kept for a later sprint) and the two Resonator sockets, which a click or pad press cycles through the owned
    /// Strains. It only reads the book and sends requests (Socket, Unsocket, InfuseEcho).
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        public const int PageOrder = 36;

        private MenuPage _page;
        private string _pageKeep;

        private void InitPage()
        {
            _page = new MenuPage { Title = "WAR", Order = PageOrder, Draw = DrawPage, Visible = delegate { return Book != null; } };
            MenuPages.Register(_page);
        }

        private void DisposePage()
        {
            if (_page != null) MenuPages.Pages.Remove(_page);
            _page = null;
        }

        private static string FactionName(string id)
        {
            FactionDef f = FactionDb.Get(id);
            return f != null ? f.Name : id;
        }

        private void DrawPage(Rect body)
        {
            if (this == null || Book == null) return;
            float x = body.x + 20f, y = body.y + 12f, width = body.width - 40f;
            UIKit.Text(new Rect(x, y, width, 38f), "THE CRYSTAL WAR  |  " + Book.StrainsOwned.Count + " OF " + StrainRules.All.Length + " STRAINS OWNED", 29, UIKit.Gold,
                       TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 42f, width, 52f), "Break a keep's ward pylons, stand in its shard ring to siphon the Heartshard, then Claim or Shatter it. " +
                       "Carry each echo home to Hearthspire's core: it becomes a Strain, a lasting change to your Resonance Burst. Nothing you earn is ever taken.",
                       19, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            float left = Mathf.Min(560f, width * 0.46f), gutter = 22f, ky = y + 104f;
            for (int i = 0; i < Book.Count; i++)
            {
                string id = Book.IdAt(i);
                KeepDefinition d = Book.Definition(id);
                KeepStatus s = Book.Status(id);
                if (_pageKeep == null) _pageKeep = id;
                string line = d.title + "  (" + FactionName(d.faction) + ", " + d.family + ")\n" + KeepView.StateWords(s) + ", level " + s.Level;
                if (UIKit.Button(new Rect(x, ky, left, 68f), line, _pageKeep == id, 19)) _pageKeep = id;
                ky += 76f;
            }
            DrawKeepInfo(new Rect(x, ky + 4f, left, Mathf.Max(200f, body.yMax - ky - 18f)));
            DrawStrains(new Rect(x + left + gutter, y + 104f, width - left - gutter, Mathf.Max(300f, body.yMax - y - 122f)));
        }

        private void DrawKeepInfo(Rect r)
        {
            KeepDefinition d = Book.Definition(_pageKeep);
            KeepStatus s = Book.Status(_pageKeep);
            if (d == null || s == null) return;
            KeepView v = View(_pageKeep);
            UIKit.Rect(r, UIKit.PanelLight);
            float px = r.x + 14f, pw = r.width - 28f, py = r.y + 10f;
            UIKit.Text(new Rect(px, py, pw, 30f), d.title.ToUpperInvariant(), 24, KeepLook.Glow(d.Family), TextAnchor.MiddleLeft, FontStyle.Bold);
            string where = v == null ? KeepNote(d.id) : (Game.Player != null ? Mathf.RoundToInt(MathUtil.FlatDistance(Game.PlayerPosition, v.Origin)) + " m away. " : "") +
                           "Its gate faces the city.";
            string echo = s.FirstSiphonDone ? (Book.Owns(d.strain) ? "Its Strain, " + StrainRules.NameOf(d.strain) + ", is yours." : "You carry its echo: infuse it at Hearthspire's core.")
                                            : "Siphon it once to carry home its Strain: " + StrainRules.NameOf(d.strain) + ".";
            string state = "";
            if (s.State == SiegeState.Claimed)
            {
                state = "Yours. Tribute stored: " + Mathf.RoundToInt(s.TributeDays * 24f) + " of " + Mathf.RoundToInt(WarClockRules.TributeCapDays * 24f) + " in-game hours.";
                if (s.Announced && s.AttackAt >= 0f) state += " The syndicate attacks in " + Hours(s.AttackAt - NowHours) + ".";
                else if (s.AttackAt >= 0f) state += " The syndicate will come back once; you will be warned two hours ahead.";
            }
            else if (s.State == SiegeState.Shattered || s.State == SiegeState.Rebuilding)
                state = "Shattered. Rebuilt in " + Hours(WarClockRules.RebuildEnds(s.ShatteredAt) - NowHours) + ", a level stronger.";
            UIKit.Text(new Rect(px, py + 36f, pw, r.height - 110f), "Its Heartshard powers " + d.power + " (" + d.family + "). " + echo + "\n" + where + "\n" + state,
                       18, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            if (v != null && UIKit.Button(new Rect(px, r.yMax - 52f, pw, 40f), "MARK " + d.title.ToUpperInvariant() + " ON THE GPS", false, 20))
            {
                if (Game.Gps != null) Game.Gps.SetWaypoint(v.GateWorld);
                Note("Waypoint set to " + d.title + "'s gate. A story GPS route still takes priority.", 4f);
            }
        }

        private static string Hours(float hours)
        {
            hours = Mathf.Max(0f, hours);
            if (hours >= 24f) return (hours / 24f).ToString("0.0") + " in-game days";
            if (hours >= 1f) return Mathf.FloorToInt(hours) + " h " + Mathf.FloorToInt((hours % 1f) * 60f).ToString("00") + " m (in-game)";
            return Mathf.CeilToInt(hours * 60f) + " minutes (in-game)";
        }

        private void DrawStrains(Rect r)
        {
            UIKit.Rect(r, UIKit.PanelLight);
            float px = r.x + 14f, pw = r.width - 28f, py = r.y + 10f;
            UIKit.Text(new Rect(px, py, pw, 30f), "RESONATOR SOCKETS", 24, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            py += 38f;
            float sw = (pw - 12f) * 0.5f;
            for (int slot = 0; slot < Book.Sockets.Count; slot++)
            {
                string current = Book.Sockets[slot];
                string label = "SOCKET " + (slot + 1) + ": " + (string.IsNullOrEmpty(current) ? "empty" : StrainRules.NameOf(current));
                if (UIKit.Button(new Rect(px + slot * (sw + 12f), py, sw, 44f), label, false, 19)) CycleSocket(slot);
            }
            py += 52f;
            UIKit.Text(new Rect(px, py, pw, 26f), Book.StrainsOwned.Count == 0 ? "Click a socket to cycle through your Strains once you own some." : "Click a socket to cycle through your Strains.",
                       16, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft);
            py += 32f;
            float row = Mathf.Min(54f, (r.yMax - py - 44f) / StrainRules.All.Length);
            foreach (string id in StrainRules.All)
            {
                WarFamily f = StrainRules.FamilyOf(id);
                bool owned = Book.Owns(id), carried = Book.PendingEchoes.Contains(id), now = StrainRules.Implemented(id);
                string status = owned ? (Book.IsSocketed(id) ? "socketed" : "owned") : (carried ? "carried home: infuse at Hearthspire" : (now ? "siphon " + KeepOf(id) : "a later keep"));
                Color c = owned ? KeepLook.Glow(f) : (now ? Color.white : new Color(1f, 1f, 1f, 0.45f));
                UIKit.Text(new Rect(px, py, pw * 0.38f, row), StrainRules.NameOf(id) + " (" + f + ")", 18, c, TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Text(new Rect(px + pw * 0.38f, py, pw * 0.62f, row), status + (now ? ". " + StrainRules.Describe(id) : ""), 15,
                           now ? Color.white : new Color(1f, 1f, 1f, 0.45f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                py += row;
            }
            if (_homeMissing && Book.PendingEchoes.Count > 0 && UIKit.Button(new Rect(px, r.yMax - 50f, pw, 40f), "INFUSE CARRIED ECHOES HERE (THIS WORLD HAS NO HEARTHSPIRE)", false, 18))
                InfuseEchoes(Game.PlayerPosition);
        }

        private string KeepOf(string strain)
        {
            foreach (KeepDefinition k in Catalog.keeps) if (k.strain == strain) return k.title;
            return "its keep";
        }

        /// <summary>One click moves a socket to the next owned Strain (then empty, then round again).</summary>
        private void CycleSocket(int slot)
        {
            List<string> options = new List<string> { "" };
            foreach (string s in Book.StrainsOwned) options.Add(s);
            if (options.Count == 1) { Note("You own no Strain yet. Siphon a Heartshard and infuse its echo at Hearthspire.", 4f); return; }
            int i = options.IndexOf(Book.Sockets[slot]);
            string next = options[(i + 1) % options.Count];
            bool ok = next.Length == 0 ? Book.Unsocket(slot) : Book.Socket(slot, next);
            if (ok) Log.Info(LogPrefix + "Socket " + (slot + 1) + ": " + (next.Length == 0 ? "empty" : next) + ".");
        }
    }
}
