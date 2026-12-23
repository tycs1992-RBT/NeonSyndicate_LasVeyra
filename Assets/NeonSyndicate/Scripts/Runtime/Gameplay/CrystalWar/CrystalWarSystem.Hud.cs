using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The war on the gameplay HUD: one panel in the free strip at the top, between the health bars and the money and
    /// weapon block (the strip the 04E session chip uses for its first seconds; on a large HUD scale it drops under the
    /// banners). At a keep it shows the keep, what to do now, the ward pylons left, the siphon bar (and whether the
    /// player stands in the shard ring), the wave, a claimed keep's tribute and a counterattack's timer. Away from every
    /// keep it shows only an announced counterattack. It only reads the book.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        public const string HudKey = "crystal war cw1";

        private static Rect HudRect(float W, float H, float height)
        {
            float left = 812f, right = W - 452f;
            if (right - left >= 360f)
            {
                float w = Mathf.Min(600f, right - left);
                return new Rect((left + right) * 0.5f - w * 0.5f, 16f, w, height);
            }
            float cw = Mathf.Min(560f, W - 80f);
            return new Rect(W * 0.5f - cw * 0.5f, H * 0.18f + 124f, cw, height);
        }

        private void DrawHud(float W, float H)
        {
            if (Book == null) return;
            DrawStrainFlash(W, H);
            CalmHud.Part(CalmBlock.Strains);
            DrawStrainIcons(W, H);
            CalmHud.Part(CalmBlock.World);
            string id = Book.ActiveSiege ?? Book.ActiveAttack ?? _presentAt;
            KeepStatus s = id != null ? Book.Status(id) : null;
            KeepView v = id != null ? View(id) : null;
            if (s == null || v == null || (s.State == SiegeState.Dormant && !Near(v, AlertRadius + 15f)))
            {
                DrawNextAttack(W, H);
                return;
            }
            Rect r = HudRect(W, H, 84f);
            Color glow = KeepLook.Glow(v.Family);
            UIKit.Rect(r, UIKit.Panel);
            UIKit.Frame(r, new Color(glow.r, glow.g, glow.b, 0.6f), 2f);
            UIKit.Text(new Rect(r.x + 14f, r.y + 6f, r.width - 28f, 28f), v.Definition.title.ToUpperInvariant() + "   " + KeepView.StateWords(s).ToUpperInvariant(), 20,
                       s.State == SiegeState.Claimed ? KeepLook.Malik : Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            Rect row = new Rect(r.x + 14f, r.y + 42f, r.width - 28f, 30f);
            switch (s.State)
            {
                case SiegeState.Dormant:
                    UIKit.Text(row, StoryMission ? "Ward up. Finish the current mission or quest first: the war waits." :
                                    (WarOpen ? "Ward up. Come closer and the siege begins." : "Ward up. The war opens after the prologue."), 18, Color.white, TextAnchor.MiddleLeft);
                    break;
                case SiegeState.Alerted:
                    DrawPylons(row, s, glow);
                    break;
                case SiegeState.WardDown:
                case SiegeState.Siphoning:
                    if (s.SiphonFull) UIKit.Text(row, "Use the Heartshard (" + KeyHint() + "): Claim or Shatter.", 18, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                    else DrawSiphon(row, s, v, glow);
                    break;
                case SiegeState.Claimed:
                    if (s.AttackRunning)
                    {
                        float share = Mathf.Clamp01(s.AttackElapsed / WarClockRules.CounterattackSeconds);
                        int left = Mathf.CeilToInt(WarClockRules.CounterattackSeconds - s.AttackElapsed);
                        string hold = s.AttackAway > 0f ? "COME BACK: " + Mathf.CeilToInt(WarClockRules.CounterattackGraceSeconds - s.AttackAway) + " s"
                                                        : "HOLD THE KEEP " + left / 60 + ":" + (left % 60).ToString("00");
                        UIKit.Text(new Rect(row.x, row.y, 220f, row.height), hold, 18, s.AttackAway > 0f ? UIKit.Gold : UIKit.Pink, TextAnchor.MiddleLeft, FontStyle.Bold);
                        UIKit.Bar(new Rect(row.x + 230f, row.y + 9f, row.width - 360f, 12f), share, KeepLook.Malik, new Color(0f, 0f, 0f, 0.6f));
                        DrawWave(new Rect(row.xMax - 120f, row.y, 120f, row.height));
                    }
                    else UIKit.Text(row, "Tribute stored: " + Mathf.RoundToInt(s.TributeDays * 24f) + " of " + Mathf.RoundToInt(WarClockRules.TributeCapDays * 24f) +
                                    " in-game hours. Collect it at the Heartshard.", 18, Color.white, TextAnchor.MiddleLeft);
                    break;
                default:
                    float days = s.ShatteredAt >= 0f ? Mathf.Max(0f, WarClockRules.RebuildEnds(s.ShatteredAt) - NowHours) / 24f : 0f;
                    UIKit.Text(row, "Shattered. The syndicate rebuilds it in about " + days.ToString("0.0") + " in-game days.", 18, Color.white, TextAnchor.MiddleLeft);
                    break;
            }
        }

        private static string KeyHint()
        {
            return Pad.Connected ? Pad.Glyph(PadButton.North) : UIKit.KeyName(Keys.Interact);
        }

        private static void DrawPylons(Rect row, KeepStatus s, Color glow)
        {
            int standing = s.Pylons - s.PylonsDown;
            UIKit.Text(new Rect(row.x, row.y, 300f, row.height), "WARD: " + standing + " OF " + s.Pylons + " PYLONS STAND", 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < s.Pylons; i++)
            {
                Rect pip = new Rect(row.x + 310f + i * 30f, row.y + 5f, 20f, 20f);
                UIKit.Rect(pip, s.PylonDown(i) ? new Color(0.15f, 0.15f, 0.18f, 0.9f) : glow);
                UIKit.Frame(pip, new Color(1f, 1f, 1f, 0.5f), 1f);
            }
            UIKit.Text(new Rect(row.x + 310f + s.Pylons * 30f + 10f, row.y, row.width - 330f - s.Pylons * 30f, row.height), "aim for the weak points", 16,
                       new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft);
        }

        private void DrawSiphon(Rect row, KeepStatus s, KeepView v, Color glow)
        {
            bool inRing = v.InRing(Game.PlayerPosition);
            UIKit.Text(new Rect(row.x, row.y, 230f, row.height), inRing ? "SIPHONING " + Mathf.RoundToInt(s.SiphonShare * 100f) + "%" : "STEP INTO THE SHARD RING", 18,
                       inRing ? glow : UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Bar(new Rect(row.x + 240f, row.y + 9f, row.width - 390f, 12f), s.SiphonShare, glow, new Color(0f, 0f, 0f, 0.6f));
            DrawWave(new Rect(row.xMax - 140f, row.y, 140f, row.height));
        }

        private void DrawWave(Rect r)
        {
            if (_director == null) return;
            string words;
            Color c = Color.white;
            switch (_director.Phase)
            {
                case OnslaughtPhase.BuildUp: words = "WAVE " + (_director.Cycle + 1); c = UIKit.Gold; break;
                case OnslaughtPhase.Peak: words = "WAVE " + (_director.Cycle + 1) + " PEAK"; c = UIKit.Pink; break;
                case OnslaughtPhase.Fade: words = "WAVE FADING"; break;
                default: words = "LULL " + Mathf.CeilToInt(Mathf.Max(0f, _director.RelaxLength - _director.PhaseTime)) + "s"; c = UIKit.Cyan; break;
            }
            UIKit.Text(r, words, 18, c, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        /// <summary>Away from the keeps: an announced counterattack, with the in-game time left.</summary>
        private void DrawNextAttack(float W, float H)
        {
            string id;
            float at;
            if (!Book.NextAttack(out id, out at)) return;
            float hours = Mathf.Max(0f, at - NowHours);
            Rect r = HudRect(W, H, 40f);
            UIKit.Rect(r, UIKit.Panel);
            UIKit.Frame(r, new Color(UIKit.Pink.r, UIKit.Pink.g, UIKit.Pink.b, 0.6f), 2f);
            string when = hours >= 1f ? Mathf.FloorToInt(hours) + " h " + Mathf.FloorToInt((hours % 1f) * 60f).ToString("00") + " m" : Mathf.CeilToInt(hours * 60f) + " m";
            UIKit.Text(new Rect(r.x + 12f, r.y, r.width - 24f, r.height), "COUNTERATTACK ON " + TitleOf(id).ToUpperInvariant() + " IN " + when + ". Pause > WAR shows the way.",
                       16, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        }
    }
}
