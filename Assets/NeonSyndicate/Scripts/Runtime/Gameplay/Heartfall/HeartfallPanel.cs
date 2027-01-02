using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The screen of the Heartfall. Call: the tier and how many Echoes come along. Result: what he did, and what the next tier asks. It
    /// pauses the game like the page of the Proving Ring; mouse, keyboard and controller all work.
    /// </summary>
    public sealed class HeartfallPanel : MonoBehaviour
    {
        public enum Page { Call, Result }
        public enum Then { Nothing, Begin, Again, Next, Home }

        public HeartfallSystem Owner;
        private bool _open, _closeRequested;
        private Page _page;
        private Then _then;
        private int _tier = 1, _echoes;
        private bool _chosen;
        private HeartResult _result;

        public bool IsOpen { get { return _open; } }

        public bool Open(Page page, HeartResult result)
        {
            if (_open || Owner == null) return false;
            if (Game.Menus != null && (Game.Menus.IsOpen || Game.Menus.TitleOpen)) return false;
            if (Game.Phone != null && Game.Phone.IsOpen) return false;
            if (Game.State != GameState.Playing) return false;
            _page = page;
            _result = result;
            _open = true;
            _closeRequested = false;
            _then = Then.Nothing;
            if (page == Page.Call)
            {
                _tier = HeartfallSystem.OpenTier;
                if (!_chosen) _echoes = HeartfallSystem.Save.Begun > 0 ? HeartfallSystem.Save.Echoes : 1;
                _chosen = true;
            }
            GInput.GameplayBlocked = true;
            GInput.SetCursorLocked(false);
            GameTime.SetPaused(true);
            Game.State = GameState.Paused;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneOpen, 0.5f);
            return true;
        }

        public void CloseSilently()
        {
            _open = _closeRequested = false;
            _then = Then.Nothing;
        }

        /// <summary>Closes the page as if he had pressed this choice (for the test player).</summary>
        internal void Choose(Then then)
        {
            if (!_open) return;
            _then = then;
            DoClose();
        }

        private void DoClose()
        {
            Then then = _then;
            Page page = _page;
            CloseSilently();
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            GameTime.SetPaused(false);
            if (Game.State == GameState.Paused) Game.State = GameState.Playing;
            if (Game.State == GameState.Playing) GInput.SetCursorLocked(true);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
            Pad.Consume(PadButton.South);
            if (page == Page.Result) Owner.PageClosed(then);
            else if (then == Then.Begin) Owner.Call(_tier, _echoes);
        }

        private void Update()
        {
            if (!_open) return;
            if (Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                CloseSilently();
                return;
            }
            if (!Act.Pause && !GInput.UiBack) return;
            Pad.Consume(PadButton.East);
            _closeRequested = true;
        }

        private void LateUpdate() { if (_open && _closeRequested) DoClose(); }

        private void OnGUI()
        {
            if (!_open) return;
            try { Draw(); }
            catch (Exception e)
            {
                Log.Exception(HeartfallSystem.LogPrefix + "Panel", e);
                _then = Then.Nothing;
                _closeRequested = true;
            }
        }

        private void Go(Then then)
        {
            _then = then;
            _closeRequested = true;
        }

        private static readonly Color Soft = new Color(1f, 1f, 1f, 0.74f);

        private void Draw()
        {
            GUI.depth = 0;
            UIKit.BeginScaledMenu();
            float W = UIKit.Width, H = UIKit.Height;
            UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.6f));
            float pw = Mathf.Min(1240f, W - 60f), ph = Mathf.Min(_page == Page.Call ? 720f : 800f, H - 50f);
            Rect p = new Rect((W - pw) * 0.5f, (H - ph) * 0.5f, pw, ph);
            CrystalUi.Plate(p, UIKit.Panel, new Color(HeartParts.Gold.r, HeartParts.Gold.g, HeartParts.Gold.b, 0.8f));
            if (_page == Page.Call) DrawCall(p);
            else DrawResult(p);
            UIKit.Text(new Rect(p.x, p.yMax - 32f, p.width, 24f), (PadWords.Active ? MoveBook.PadNames("B:") : "Esc:") + (_page == Page.Call ? " leave" : " stay here"), 16, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------ the call

        private void DrawCall(Rect p)
        {
            float x = p.x + 34f, w = p.width - 68f, y = p.y + 22f;
            HeartfallSave s = HeartfallSystem.Save;
            int open = HeartfallSystem.OpenTier;
            UIKit.Text(new Rect(x, y, w, 46f), "HEARTFALL", 40, HeartParts.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 10f, w, 30f), "A shard of the old Heart falls from the Veil. About twenty minutes, four acts.", 19, Soft, TextAnchor.UpperRight);
            y += 62f;
            // First on the page: one press begins.
            if (UIKit.Button(new Rect(x, y, w * 0.5f, 78f), "CALL IT DOWN", false, 34)) Go(Then.Begin);
            UIKit.Text(new Rect(x + w * 0.5f + 22f, y, w * 0.5f - 22f, 78f), "The beacon carries you to " + BattleSite.NearHome().Name + ".\nA younger pet is grown for this battle and comes back as it was.", 18, Soft, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            y += 96f;

            UIKit.Text(new Rect(x, y, w, 28f), "TIER", 22, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 34f;
            float cw = (w - 4f * 12f) / 5f;
            for (int t = 1; t <= HeartfallRules.Tiers; t++)
            {
                Rect r = new Rect(x + (t - 1) * (cw + 12f), y, cw, 118f);
                bool may = t <= open;
                if (UIKit.Button(r, "", t == _tier, 20) && may) _tier = t;
                UIKit.Text(new Rect(r.x, r.y + 8f, r.width, 48f), t.ToString(), 42, may ? t == _tier ? HeartParts.Gold : Color.white : new Color(1f, 1f, 1f, 0.25f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Text(new Rect(r.x, r.y + 60f, r.width, 22f), !may ? "closed" : s.Wins[t - 1] > 0 ? "best " + HeartTally.Time(s.Best[t - 1]) : "not won yet", 16, may ? Soft : new Color(1f, 1f, 1f, 0.3f), TextAnchor.MiddleCenter);
                CrystalUi.Gem(new Rect(r.center.x - 10f, r.y + 88f, 20f, 20f), s.Has(t - 1) ? HeartParts.Gold : new Color(1f, 1f, 1f, 0.2f), s.Has(t - 1) ? 1f : 0f);
            }
            y += 132f;
            UIKit.Text(new Rect(x, y, w, 26f), HeartfallSystem.TierAsks(_tier), 19, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 42f;

            UIKit.Text(new Rect(x, y, w, 28f), "WHO FIGHTS BESIDE YOU", 22, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 34f;
            float ew = (w - 3f * 12f) / 4f;
            for (int e = 0; e < HeartfallRules.MostFighters; e++)
            {
                Rect r = new Rect(x + e * (ew + 12f), y, ew, 92f);
                if (UIKit.Button(r, "", e == _echoes, 20)) _echoes = e;
                UIKit.Text(new Rect(r.x, r.y + 10f, r.width, 34f), e == 0 ? "Alone" : e == 1 ? "One Echo" : e == 2 ? "Two Echoes" : "Three Echoes", 25, e == _echoes ? HeartParts.Gold : Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                HeartfallSystem.DrawThreat(new Rect(r.center.x - 48f, r.y + 54f, 96f, 21f), HeartfallRules.Threat(e + 1), HeartParts.Gold);
            }
            y += 104f;
            UIKit.Text(new Rect(x, y, w, 54f), HeartfallSystem.EchoesBring(_echoes), 18, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        // ------------------------------------------------------------------ the end

        private void DrawResult(Rect p)
        {
            HeartResult r = _result;
            if (r == null) { _closeRequested = true; return; }
            float x = p.x + 34f, w = p.width - 68f, y = p.y + 22f;
            Color head = r.Won ? HeartParts.Gold : CrystalUi.Family(WarFamily.Void);
            UIKit.Text(new Rect(x, y, w, 46f), r.Won ? "THE HEART IS HELD" : "THE HEART WENT HOME", 40, head, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 10f, w, 30f), "Tier " + r.Tier + (r.Won ? r.FirstWin ? ", won for the first time" : "" : ", you came as far as " + HeartfallSystem.ActNames[(int)r.Reached]), 20, Soft, TextAnchor.UpperRight);
            y += 62f;
            bool next = r.Won && r.Tier < HeartfallRules.Tiers;
            float bw = (w - 36f) / 4f;
            int k = 0;
            if (next && UIKit.Button(new Rect(x + k++ * (bw + 12f), y, bw, 64f), "TIER " + (r.Tier + 1), false, 26)) Go(Then.Next);
            if (UIKit.Button(new Rect(x + k++ * (bw + 12f), y, bw, 64f), "AGAIN", false, 26)) Go(Then.Again);
            if (r.Won && UIKit.Button(new Rect(x + k++ * (bw + 12f), y, bw, 64f), "HOME", false, 26)) Go(Then.Home);
            if (UIKit.Button(new Rect(x + k * (bw + 12f), y, bw, 64f), "STAY", false, 26)) Go(Then.Nothing);
            y += 82f;

            float left = w * 0.47f, rx = x + left + 26f, rw = w - left - 26f, y0 = y;
            Row(x, ref y, left, "Time", HeartTally.Time(r.Time) + (r.BestTime > 0f ? "   best " + HeartTally.Time(r.BestTime) : ""), Color.white);
            Row(x, ref y, left, "Second Winds left", r.Winds + " of " + HeartfallRules.SecondWinds, r.Winds > 0 ? HeartParts.Gold : Color.white);
            Row(x, ref y, left, "Anchors standing", r.Anchors + " of " + HeartfallRules.Anchors, Color.white);
            Row(x, ref y, left, "Enemies beaten", r.Kills.ToString(), Color.white);
            y += 6f;
            UIKit.Text(new Rect(x, y, left, 24f), "YOUR BEST MOMENT", 17, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 24f, left, 52f), r.Moment.Length > 0 ? char.ToUpperInvariant(r.Moment[0]) + r.Moment.Substring(1) + "." : "It is still to come.", 21, Color.white, TextAnchor.UpperLeft, FontStyle.Bold, true, true);
            y += 80f;
            UIKit.Text(new Rect(x, y, left, 24f), "CLOSEST CALL", 17, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 24f, left, 30f), r.Closest.Length > 0 ? r.Closest : "never in danger", 20, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);

            y = y0;
            if (r.Won)
            {
                UIKit.Text(new Rect(rx, y, rw, 26f), "FROM THE HEARTSHARD", 19, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
                y += 32f;
                for (int i = 0; i < r.Things.Count; i++)
                {
                    CrystalUi.Gem(new Rect(rx, y + 4f, 18f, 18f), r.Inks[i], 1f);
                    UIKit.Text(new Rect(rx + 28f, y, rw - 28f, 26f), r.Things[i], 20, r.Inks[i], TextAnchor.MiddleLeft, FontStyle.Bold);
                    y += 30f;
                }
                UIKit.Text(new Rect(rx, y, rw, 26f), r.Crystals + " crystals of every family", 19, Color.white, TextAnchor.MiddleLeft);
                y += 32f;
                if (r.Facet >= 0)
                {
                    UIKit.Text(new Rect(rx, y, rw, 26f), "Heartglass: " + HeartfallSystem.GlassNames[r.Facet] + " (" + HeartfallSystem.Save.Facets + " of 5)", 20, HeartParts.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIKit.Text(new Rect(rx, y + 26f, rw, 24f), HeartfallSystem.GlassDoes[r.Facet] + ".", 17, Soft, TextAnchor.MiddleLeft);
                    y += 58f;
                }
            }
            if (r.Names.Length > 1)
            {
                y += 8f;
                UIKit.Text(new Rect(rx, y, rw, 24f), "THE FIGHTERS", 17, CrystalUi.Pale, TextAnchor.MiddleLeft, FontStyle.Bold);
                y += 28f;
                for (int i = 0; i < r.Names.Length; i++)
                {
                    UIKit.Text(new Rect(rx, y, rw * 0.3f, 24f), r.Names[i], 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIKit.Text(new Rect(rx + rw * 0.3f, y, rw * 0.7f, 24f), r.KillsOf[i] + " beaten" + (r.MomentOf[i].Length > 0 ? ", " + r.MomentOf[i] : ""), 16, Soft, TextAnchor.MiddleLeft);
                    y += 27f;
                }
            }
            string asks = !r.Won ? "Try again at the beacon. " + HeartfallSystem.LostAdvice(r.Reached) : next ? "Tier " + (r.Tier + 1) + " is open. " + HeartfallSystem.TierAsks(r.Tier + 1) : "There is no higher tier yet.";
            UIKit.Text(new Rect(x, p.yMax - 78f, w, 32f), asks, 19, CrystalUi.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static void Row(float x, ref float y, float w, string label, string value, Color c)
        {
            UIKit.Rect(new Rect(x, y, w, 36f), new Color(1f, 1f, 1f, 0.05f));
            UIKit.Text(new Rect(x + 12f, y, w * 0.5f, 36f), label, 18, Soft, TextAnchor.MiddleLeft);
            UIKit.Text(new Rect(x + w * 0.45f, y, w * 0.55f - 12f, 36f), value, 20, c, TextAnchor.MiddleRight, FontStyle.Bold);
            y += 42f;
        }
    }
}
