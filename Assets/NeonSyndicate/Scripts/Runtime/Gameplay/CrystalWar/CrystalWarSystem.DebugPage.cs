using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The F2 debug page "War" (Order 60): one row per keep with its state, resolved coordinates (or why it was skipped)
    /// and garrison count, and buttons to travel there, drop the ward, start the siphon, finish the siege, and start a
    /// counterattack; below, grant a Strain, test-fire a socketed one, and reset the war. Every Console line of the war
    /// starts with [CW1].
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        public const int DebugOrder = 60;

        private MenuPage _debugPage;

        private void InitDebugPage()
        {
            _debugPage = new MenuPage { Title = "War", Order = DebugOrder, Draw = DrawDebugPage };
            DebugPages.Register(_debugPage);
        }

        private void DisposeDebugPage()
        {
            if (_debugPage != null) DebugPages.Pages.Remove(_debugPage);
            _debugPage = null;
        }

        private void DrawDebugPage(Rect r)
        {
            if (this == null) return;
            // Eight keeps have to fit: rows get lower when the page is short.
            float x = r.x, y = r.y, bw = 214f, gap = 10f, line = Mathf.Clamp((r.height - 230f) / Mathf.Max(1, Book != null ? Book.Count : 1), 64f, 102f), bh = Mathf.Min(40f, line - 42f);
            UIKit.Text(new Rect(x, y, r.width, 28f), "CRYSTAL WAR CW1 (Console prefix [CW1])", 22, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            y += 30f;
            if (Book == null)
            {
                UIKit.Text(new Rect(x, y, r.width, 60f), "The war is off this session: " + (Problem ?? "not started") + ".", 18, UIKit.Pink, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return;
            }
            string fight = Book.ActiveSiege ?? Book.ActiveAttack;
            string live = "Open: " + (WarOpen ? "yes" : "no (after the prologue)") + "   story mission: " + (StoryMission ? "yes" : "no") + "   in-game hour " + NowHours.ToString("0.0") +
                          "   fight: " + (fight != null ? TitleOf(fight) : "none") + (_director != null ? "   wave " + (_director.Cycle + 1) + " " + _director.Phase + ", intensity " +
                          _director.Intensity.ToString("0.00") + ", spawned " + _director.SpawnedTotal : "") + "   quiet lease: " + (_quietOwner != null ? "held" : "none");
            UIKit.Text(new Rect(x, y, r.width, 46f), live, 16, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 50f;
            for (int i = 0; i < Book.Count; i++)
            {
                string id = Book.IdAt(i);
                KeepDefinition d = Book.Definition(id);
                KeepStatus s = Book.Status(id);
                KeepView v = View(id);
                string where = v != null ? "at " + Mathf.RoundToInt(v.Origin.x) + ", " + Mathf.RoundToInt(v.Origin.z) + " (height " + v.Origin.y.ToString("0.0") + "), " +
                                           v.Triangles + " triangles, " + v.Colliders + " colliders" : KeepNote(id);
                string crew = _garrison != null && _garrison.View == v ? "   garrison " + _garrison.AlivePeople + " alive of " + _garrison.Spawned + " spawned, " + _garrison.Kills + " fell" : "";
                UIKit.Text(new Rect(x, y, r.width, 22f), d.title + " (" + d.id + ", " + d.faction + ", " + d.family + ", level " + s.Level + "): " + s.State +
                           (s.Suspended ? " paused" : "") + ", pylons down " + s.PylonsDown + " of " + s.Pylons + ", siphon " + Mathf.RoundToInt(s.SiphonShare * 100f) + "%" + crew,
                           17, KeepLook.Glow(d.Family), TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Text(new Rect(x, y + 20f, r.width, 20f), where + (s.State == SiegeState.Claimed ? "   tribute " + (s.TributeDays * 24f).ToString("0") + " h, attack " +
                           (s.AttackAt >= 0f ? "at hour " + s.AttackAt.ToString("0.0") + (s.Announced ? " (announced)" : "") : "none") : ""), 15, Color.white, TextAnchor.UpperLeft);
                float by = y + 40f, bx = x;
                if (UIKit.Button(new Rect(bx, by, bw, bh), "Travel there", false, 16)) DebugTravel(id, true);
                bx += bw + gap;
                if (UIKit.Button(new Rect(bx, by, bw, bh), "Drop the ward", false, 16)) DebugDropWard(id);
                bx += bw + gap;
                if (UIKit.Button(new Rect(bx, by, bw, bh), "Start the siphon", false, 16)) DebugStartSiphon(id);
                bx += bw + gap;
                if (UIKit.Button(new Rect(bx, by, bw, bh), "Finish the siege", false, 16)) DebugFinishSiege(id, true);
                bx += bw + gap;
                if (UIKit.Button(new Rect(bx, by, bw, bh), s.State == SiegeState.Claimed ? "Start counterattack" : "Counterattack (claim first)", false, 16))
                {
                    if (!DebugStartCounterattack(id)) Note("Only a claimed keep, with no other fight running, can be attacked.", 3f);
                }
                y += line;
            }
            float gx = x;
            bh = 32f;
            y += 4f;
            foreach (string strain in StrainRules.All)
            {
                if (gx + bw + 40f > r.xMax) { gx = x; y += bh + 6f; }
                string label = (Book.Owns(strain) ? "Owned: " : "Grant ") + StrainRules.NameOf(strain) + " (fired " + StrainFiredCount(strain) + ")";
                if (UIKit.Button(new Rect(gx, y, bw + 40f, bh), label, Book.IsSocketed(strain), 16)) DebugGrantStrain(strain);
                gx += bw + 40f + gap;
            }
            if (gx + bw * 3f + gap * 2f > r.xMax) { gx = x; y += bh + 6f; }
            if (UIKit.Button(new Rect(gx, y, bw, bh), "Core level " + CoreLevel + " (press: next)", false, 16)) Book.DebugSetCore(CoreLevel % ResonatorRules.MaxCore + 1);
            gx += bw + gap;
            if (UIKit.Button(new Rect(gx, y, bw, bh), "Own all Strains", false, 16)) foreach (string strain in StrainRules.All) DebugGrantStrain(strain);
            gx += bw + gap;
            if (UIKit.Button(new Rect(gx, y, bw, bh), "Reset the war", false, 16)) DebugResetWar();
            y += bh + gap;
            UIKit.Text(new Rect(x, y, r.width, 40f), "Sockets: " + SocketLine() + ". Pending echoes: " + Book.PendingEchoes.Count + ". Hearthspire: " +
                       (HomeMissing ? "not in this world (Pause > WAR infuses)" : (HomeSearched ? "core found" : "searching")) + ". " + Summary(),
                       15, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        private string SocketLine()
        {
            string line = "";
            for (int i = 0; i < Book.Sockets.Count; i++)
                line += (i > 0 ? ", " : "") + (i + 1) + " " + (string.IsNullOrEmpty(Book.Sockets[i]) ? "empty" : StrainRules.NameOf(Book.Sockets[i]));
            return line;
        }
    }
}
