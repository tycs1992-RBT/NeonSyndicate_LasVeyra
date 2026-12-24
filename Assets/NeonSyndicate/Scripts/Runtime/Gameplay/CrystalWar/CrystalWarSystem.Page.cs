using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The WAR pause tab (Order 36, beside STRONGHOLDS): its registration and the chosen keep's details with a button that
    /// marks it on the GPS. The page itself (the list of keeps, the Resonator in short) is drawn in
    /// CrystalWarSystem.WarPage.cs. The core, the sockets and the Strains stand on GAUNTLETS, sub tab CRYSTALS (GauntletsPage).
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        public const int PageOrder = 36;

        private MenuPage _page, _crystals;
        private string _pageKeep;

        private void InitPage()
        {
            _page = new MenuPage { Title = "WAR", Order = PageOrder, Draw = DrawWarPage, Visible = delegate { return Book != null; } };
            MenuPages.Register(_page);
            _crystals = GauntletsPage.Make();
            MenuPages.Register(_crystals);
        }

        private void DisposePage()
        {
            if (_page != null) MenuPages.Pages.Remove(_page);
            if (_crystals != null) MenuPages.Pages.Remove(_crystals);
            _page = _crystals = null;
        }

        private static string FactionName(string id)
        {
            FactionDef f = FactionDb.Get(id);
            return f != null ? f.Name : id;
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
                else if (s.AttackAt >= 0f) state += " The syndicate comes back every day or two; you will be warned two hours ahead.";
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
    }
}
