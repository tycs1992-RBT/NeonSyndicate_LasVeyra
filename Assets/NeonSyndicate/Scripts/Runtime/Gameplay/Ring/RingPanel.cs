using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The screen of the Proving Ring. Three pages: Choose (opponents, Malik, pet, in three columns), Trials (the twelve
    /// trials with medals and best times) and Result (the card after a bout). It pauses the game like the desk at home.
    /// Mouse, keyboard and pad all work: click or press A on a button, Esc or B goes back. The first button of every page is
    /// the one that starts fighting, so a bout begins with one press. The panel only asks; RingSystem decides.
    /// </summary>
    public sealed partial class RingPanel : MonoBehaviour
    {
        public enum Page { Choose, Trials, Result, Hands, Rival }
        private enum Then { Nothing, Begin, First, Trial, Again, Endless, Hands, Rival }

        /// <summary>The ring this screen belongs to.</summary>
        public RingSystem Ring;

        private bool _open, _closeRequested;
        private Page _page;
        private Then _then;
        private int _trial = -1;
        private string _note = "";

        /// <summary>True while the screen is up (the game is paused).</summary>
        public bool IsOpen { get { return _open; } }
        /// <summary>The page that is shown.</summary>
        public Page Shown { get { return _page; } }

        /// <summary>Opens the screen on a page. False when a menu, the phone or anything else owns the screen.</summary>
        public bool Open(Page page)
        {
            if (_open || Ring == null) return false;
            if (Game.Menus != null && (Game.Menus.IsOpen || Game.Menus.TitleOpen)) return false;
            if (Game.Phone != null && Game.Phone.IsOpen) return false;
            if (Game.State != GameState.Playing) return false;
            if (page == Page.Result && Ring.Result == null) page = Page.Choose;
            _page = page;
            _open = true;
            _closeRequested = false;
            _then = Then.Nothing;
            _note = "";
            if (_trial < 0) _trial = Suggested();
            GInput.GameplayBlocked = true;
            GInput.SetCursorLocked(false);
            GameTime.SetPaused(true);
            Game.State = GameState.Paused;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneOpen, 0.5f);
            return true;
        }

        /// <summary>Closes without touching input or time (new game, load, title: the session code resets those).</summary>
        public void CloseSilently()
        {
            _open = _closeRequested = false;
            _then = Then.Nothing;
        }

        private void DoClose()
        {
            Then then = _then;
            int trial = _trial, rival = _rival;
            CloseSilently();
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            GameTime.SetPaused(false);
            if (Game.State == GameState.Paused) Game.State = GameState.Playing;
            if (Game.State == GameState.Playing) GInput.SetCursorLocked(true);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
            // The press that chose must not also be an attack or a jump in the running game.
            Pad.Consume(PadButton.South);
            if (then == Then.Nothing || Ring == null) return;
            string why;
            bool ok = then == Then.Begin ? Ring.BeginChosen(out why)
                : then == Then.First ? Ring.Begin(RingMode.First, null, out why)
                : then == Then.Again ? Ring.Again(out why)
                : then == Then.Endless ? Ring.Begin(RingMode.Endless, null, out why)
                : then == Then.Hands ? Ring.Begin(RingMode.Hands, null, out why)
                : then == Then.Rival ? Ring.BeginRival(rival, out why)
                : Ring.Begin(RingMode.Trial, RingTrials.Get(trial), out why);
            if (!ok && Game.Hud != null && !string.IsNullOrEmpty(why)) Game.Hud.Notify(why, 4f);
        }

        private void Update()
        {
            if (!_open) return;
            if (Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                CloseSilently();
                return;
            }
            if (Act.Pause || GInput.UiBack)
            {
                // The release of B must not become a dodge roll once gameplay has the pad again.
                Pad.Consume(PadButton.East);
                if (_page == Page.Trials || _page == Page.Hands || _page == Page.Rival)
                {
                    _page = Page.Choose;
                    _note = "";
                }
                else _closeRequested = true;
            }
        }

        // Closing waits for LateUpdate, so the same Esc press cannot also open the pause menu this frame.
        private void LateUpdate()
        {
            if (_open && _closeRequested) DoClose();
        }

        private void OnGUI()
        {
            if (!_open) return;
            try { Draw(); }
            catch (Exception e)
            {
                // A drawing bug must not leave the game stuck behind a broken screen.
                Log.Exception(RingSystem.LogPrefix + "Panel", e);
                _then = Then.Nothing;
                _closeRequested = true;
            }
        }

        private void Start(Then then)
        {
            _then = then;
            _closeRequested = true;
        }

        /// <summary>The first trial he has not won yet.</summary>
        private static int Suggested()
        {
            int bits = Gauntlets.Save.Trials;
            for (int i = 0; i < RingTrials.Count; i++) if (!RingTrials.IsWon(bits, i)) return i;
            return 0;
        }

        // ================================================================== drawing

        private static readonly Color Soft = new Color(1f, 1f, 1f, 0.72f), LentTint = new Color(0.62f, 0.86f, 1f);

        private void Draw()
        {
            GUI.depth = 0;
            UIKit.BeginScaledMenu();
            float W = UIKit.Width, H = UIKit.Height;
            UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.62f));
            float pw = Mathf.Min(_page == Page.Result ? 980f : 1560f, W - 60f), ph = Mathf.Min(_page == Page.Result ? 640f : 880f, H - 50f);
            Rect p = new Rect((W - pw) * 0.5f, (H - ph) * 0.5f, pw, ph);
            Color glow = CrystalUi.Family(WarFamily.Glass);
            CrystalUi.Plate(p, UIKit.Panel, new Color(glow.r, glow.g, glow.b, 0.7f));
            if (_page == Page.Choose) DrawChoose(p);
            else if (_page == Page.Trials) DrawTrials(p);
            else if (_page == Page.Hands) DrawHands(p);
            else if (_page == Page.Rival) DrawRival(p);
            else DrawResult(p);
            UIKit.Text(new Rect(p.x, p.yMax - 30f, p.width, 24f), _page == Page.Trials || _page == Page.Hands || _page == Page.Rival ? "Esc or B: back to the choices" : "Esc or B: leave", 16, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        }

        private void Head(Rect p, string title, string sub, out float x, out float w, out float y)
        {
            x = p.x + 30f;
            w = p.width - 60f;
            y = p.y + 18f;
            UIKit.Text(new Rect(x, y, w, 42f), title, 34, CrystalUi.Family(WarFamily.Glass), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 6f, w, 30f), _note.Length > 0 ? _note : sub, 19, _note.Length > 0 ? UIKit.Gold : Soft, TextAnchor.UpperRight);
            y += 52f;
        }

        // ------------------------------------------------------------------ the choices

        private void DrawChoose(Rect p)
        {
            RingSetup s = Ring.Setup;
            s.Fix(BondSystem.LoanNames.Length);
            float x, w, y;
            Head(p, "THE PROVING RING", RingRules.KeeperName + ": \"" + (RingSystem.FirstDone ? RingRules.KeeperAgain : "Take the first bout. It is short.") + "\"", out x, out w, out y);

            // The row that starts things comes first: the pad begins on BEGIN, so a bout is one press away.
            float bw = (w - 6f * 12f) / 7f;
            if (UIKit.Button(new Rect(x, y, bw, 64f), "BEGIN", false, 30)) Start(Then.Begin);
            if (UIKit.Button(new Rect(x + (bw + 12f), y, bw, 64f), "HAND MOVES", false, 23))
            {
                _page = Page.Hands;
                _note = "";
            }
            if (UIKit.Button(new Rect(x + 2f * (bw + 12f), y, bw, 64f), RingSystem.FirstDone ? "FIRST BOUT AGAIN" : "FIRST BOUT", false, 18)) Start(Then.First);
            if (UIKit.Button(new Rect(x + 3f * (bw + 12f), y, bw, 64f), "TRIALS", false, 26))
            {
                _page = Page.Trials;
                _note = "";
            }
            if (UIKit.Button(new Rect(x + 4f * (bw + 12f), y, bw, 64f), "ENDLESS BREACH", false, 19)) Start(Then.Endless);
            if (UIKit.Button(new Rect(x + 5f * (bw + 12f), y, bw, 64f), "RIVAL", false, 26)) OpenRival();
            if (UIKit.Button(new Rect(x + 6f * (bw + 12f), y, bw, 64f), "LEAVE", false, 26)) _closeRequested = true;
            y += 78f;
            UIKit.Text(new Rect(x + w * 0.66f, y, w * 0.34f, 26f), HordeSystem.EndlessBest > 0 ? "Endless breach: best wave " + HordeSystem.EndlessBest : "Endless breach: waves until it catches you", 18, UIKit.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Text(new Rect(x, y, w * 0.66f, 26f), "Now: " + RingRules.Describe(s) + ". " + GauntletRules.Names[s.Main] + " and " + GauntletRules.Names[s.Off] + ".", 20, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 36f;

            float gap = 22f, cw = (w - 2f * gap) / 3f, top = y;
            Rect c0 = new Rect(x, top, cw, p.yMax - 44f - top), c1 = new Rect(x + cw + gap, top, cw, c0.height), c2 = new Rect(x + 2f * (cw + gap), top, cw, c0.height);
            Column(c0, "OPPONENTS", CrystalUi.Family(WarFamily.Ember));
            Column(c1, "MALIK", CrystalUi.Family(WarFamily.Storm));
            Column(c2, "PET AND BOND", CrystalUi.Family(WarFamily.Void));

            // ---- opponents
            float rx = c0.x + 14f, rw = c0.width - 28f, ry = c0.y + 50f;
            s.Kind = Turn(s.Kind, Row(rx, ref ry, rw, "Kind", RingRules.KindNames[s.Kind], false, Color.white), 5);
            s.Family = Turn(s.Family, Row(rx, ref ry, rw, "Crystal", RingRules.FamilyNames[s.Family], false, s.Family < 4 ? CrystalUi.Family((WarFamily)s.Family) : Color.white), 5);
            s.Number = 1 + Turn(s.Number - 1, Row(rx, ref ry, rw, "How many", s.Number.ToString(), false, Color.white), RingRules.MaxFoes);
            s.Rank = Turn(s.Rank, Row(rx, ref ry, rw, "Rank", RingRules.RankNames[s.Rank], false, Color.white), 3);
            if (Row(rx, ref ry, rw, "Signs", s.SlowSigns ? "Slower" : "As in the game", false, Color.white) != 0) s.SlowSigns = !s.SlowSigns;
            UIKit.Text(new Rect(rx, ry + 4f, rw, c0.yMax - ry - 10f),
                "Echoes of crystal step out one after the other. They fight like the real crews and break when they fall. Nothing here costs you anything, and nothing follows you home.", 17, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);

            // ---- Malik
            rx = c1.x + 14f;
            rw = c1.width - 28f;
            ry = c1.y + 50f;
            int main = Turn(s.Main, Row(rx, ref ry, rw, "First pair", GauntletRules.Names[s.Main], RingSystem.LentForm(s.Main), CrystalUi.Family((ArmKind)s.Main)), 12);
            if (main != s.Main)
            {
                if (main == s.Off) s.Off = s.Main;
                s.Main = main;
            }
            int off = Turn(s.Off, Row(rx, ref ry, rw, "Second pair", GauntletRules.Names[s.Off], RingSystem.LentForm(s.Off), CrystalUi.Family((ArmKind)s.Off)), 12);
            if (off != s.Off)
            {
                if (off == s.Main) s.Main = s.Off;
                s.Off = off;
            }
            for (int i = 0; i < 4; i++)
            {
                int power = s.Quick[i];
                int next = Turn(power, Row(rx, ref ry, rw, "Power " + (i + 1), Abilities.Spells[power].Name, RingSystem.LentPower(power), CrystalUi.Family(CrystalPowerRules.FamilyOf(power))), RingRules.Powers);
                if (next == power) continue;
                // The same power never sits on two buttons: the other button takes what this one had.
                for (int k = 0; k < 4; k++) if (k != i && s.Quick[k] == next) s.Quick[k] = power;
                s.Quick[i] = next;
            }
            UIKit.Text(new Rect(rx, ry + 2f, rw, c1.yMax - ry - 8f), GauntletRules.Blurbs[s.Main], 17, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);

            // ---- pet and bond
            rx = c2.x + 14f;
            rw = c2.width - 28f;
            ry = c2.y + 50f;
            int pets = BondSystem.LoanNames.Length;
            s.Pet = Turn(s.Pet + 1, Row(rx, ref ry, rw, "Pet", s.Pet < 0 ? "Your own" : BondSystem.LoanNames[s.Pet], s.Pet >= 0, Color.white), pets + 1) - 1;
            if (s.Pet >= 0) s.Heart = Turn(s.Heart, Row(rx, ref ry, rw, "Its heart", RingRules.FamilyNames[s.Heart], true, CrystalUi.Family((WarFamily)s.Heart)), 4);
            if (Row(rx, ref ry, rw, "Bond bar", s.BondFull ? "Full" : "Empty", false, Color.white) != 0) s.BondFull = !s.BondFull;
            ry += 8f;
            CrystalUi.Gem(new Rect(rx, ry + 3f, 18f, 18f), LentTint, 1f);
            UIKit.Text(new Rect(rx + 26f, ry, rw - 26f, 24f), "lent: the ring lends it for the bout", 17, LentTint, TextAnchor.MiddleLeft);
            ry += 32f;
            UIKit.Text(new Rect(rx, ry, rw, c2.yMax - ry - 8f),
                "After the bout your own hands, powers and pet come back exactly as they were.\n\nTap the pet button for a Link Strike. With a full Bond bar hold it for the Bond Form (C, or Y on a controller).", 17, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        private static void Column(Rect r, string title, Color c)
        {
            UIKit.Rect(r, UIKit.PanelLight);
            UIKit.Frame(r, new Color(c.r, c.g, c.b, 0.5f), 2f);
            UIKit.Text(new Rect(r.x + 14f, r.y + 8f, r.width - 28f, 34f), title, 24, c, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        /// <summary>One choice: a small button back and a wide one forward. Returns -1, 0 or 1. Lent things carry a small crystal.</summary>
        private static int Row(float x, ref float y, float w, string label, string value, bool lent, Color tint)
        {
            int step = 0;
            const float h = 50f, back = 50f;
            if (UIKit.Button(new Rect(x, y, back, h), "<", false, 26)) step = -1;
            Rect main = new Rect(x + back + 6f, y, w - back - 6f, h);
            if (UIKit.Button(main, "", false, 22)) step = 1;
            UIKit.Text(new Rect(main.x + 14f, main.y, main.width * 0.36f, h), label, 18, Soft, TextAnchor.MiddleLeft);
            UIKit.Text(new Rect(main.x + main.width * 0.34f, main.y, main.width * 0.66f - (lent ? 74f : 12f), h), value, 21, tint, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (lent)
            {
                CrystalUi.Gem(new Rect(main.xMax - 70f, main.y + 17f, 16f, 16f), LentTint, 1f);
                UIKit.Text(new Rect(main.xMax - 50f, main.y, 46f, h), "lent", 16, LentTint, TextAnchor.MiddleLeft);
            }
            y += h + 8f;
            return step;
        }

        private static int Turn(int value, int step, int count)
        {
            if (step == 0 || count <= 0) return value;
            return ((value + step) % count + count) % count;
        }

        // ------------------------------------------------------------------ the trials

        private void DrawTrials(Rect p)
        {
            BattleSave save = Gauntlets.Save;
            float x, w, y;
            Head(p, "THE TWELVE TRIALS", "Each medal pays once. Best times are kept.", out x, out w, out y);
            _trial = Mathf.Clamp(_trial, 0, RingTrials.Count - 1);
            TrialDef chosen = RingTrials.Get(_trial);

            // First on the page, so the pad starts here: one press begins the chosen trial.
            float bw = Mathf.Min(520f, w * 0.4f);
            if (UIKit.Button(new Rect(x, y, bw, 64f), "BEGIN: " + chosen.Name.ToUpperInvariant(), false, 24)) Start(Then.Trial);
            if (UIKit.Button(new Rect(x + bw + 14f, y, 260f, 64f), "BACK", false, 24))
            {
                _page = Page.Choose;
                _note = "";
            }
            UIKit.Text(new Rect(x + bw + 300f, y, w - bw - 300f, 64f), RingTrials.Times(chosen) + "\n" + RingTrials.Gives(chosen), 17, Soft, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            y += 76f;
            Rect say = new Rect(x, y, w, 76f);
            UIKit.Rect(say, UIKit.PanelLight);
            UIKit.Text(new Rect(say.x + 16f, say.y + 6f, say.width - 32f, 34f), chosen.Task, 23, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(say.x + 16f, say.y + 40f, say.width - 32f, 30f), "Keyboard: " + chosen.Keys + "      Controller: " + chosen.Pad, 19, UIKit.Gold, TextAnchor.MiddleLeft);
            y += 88f;

            float gap = 12f, cw = (w - gap * 2f) / 3f, ch = Mathf.Min(118f, (p.yMax - 44f - y - gap * 3f) / 4f);
            for (int i = 0; i < RingTrials.Count; i++)
            {
                TrialDef d = RingTrials.All[i];
                Rect r = new Rect(x + (i % 3) * (cw + gap), y + (i / 3) * (ch + gap), cw, ch);
                if (UIKit.Button(r, "", i == _trial, 20))
                {
                    if (_trial == i) Start(Then.Trial);
                    _trial = i;
                }
                bool won = RingTrials.IsWon(save.Trials, i);
                int medal = save.TrialMedal != null && i < save.TrialMedal.Length ? save.TrialMedal[i] : 0;
                Color ink = i == _trial ? Color.black : Color.white;
                UIKit.Text(new Rect(r.x + 14f, r.y + 6f, r.width - 28f, 32f), d.Name, 23, ink, TextAnchor.MiddleLeft, FontStyle.Bold, i != _trial);
                string state = !won ? "Not won yet" : RingTrials.MedalNames[medal] + "   best " + RingRules.Clock(save.TrialBest[i]);
                Color sc = i == _trial ? Color.black : !won ? Soft : medal >= 3 ? UIKit.Gold : medal == 2 ? new Color(0.82f, 0.86f, 0.92f) : medal == 1 ? new Color(0.86f, 0.58f, 0.36f) : UIKit.Health;
                UIKit.Text(new Rect(r.x + 14f, r.y + 38f, r.width - 28f, 26f), state, 18, sc, TextAnchor.MiddleLeft, FontStyle.Bold, i != _trial);
                if (ch > 96f) UIKit.Text(new Rect(r.x + 14f, r.y + 64f, r.width - 28f, ch - 68f), d.Grant >= 0 && !won ? "Gives the " + GauntletRules.Names[d.Grant] : RingTrials.Times(d), 15, i == _trial ? Color.black : Soft, TextAnchor.UpperLeft, FontStyle.Normal, i != _trial, true);
            }
        }

        // ------------------------------------------------------------------ the result card

        private void DrawResult(Rect p)
        {
            RingResult r = Ring.Result;
            if (r == null)
            {
                _page = Page.Choose;
                return;
            }
            bool won = r.End == RingEnd.Won, endless = r.Mode == RingMode.Endless && r.Waves > 0;
            float x = p.x + 36f, w = p.width - 72f, y = p.y + 22f;
            Color c = won || endless ? UIKit.Gold : new Color(1f, 0.45f, 0.45f);
            UIKit.Text(new Rect(x, y, w, 60f), endless ? "WAVE " + r.Waves : won ? "WON" : "THE RING CAUGHT YOU", 50, c, TextAnchor.MiddleCenter, FontStyle.Bold);
            y += 62f;
            UIKit.Text(new Rect(x, y, w, 30f), r.Title, 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            y += 44f;
            if (r.Mode == RingMode.Endless)
            {
                Line(x, ref y, w, "Best wave", r.BestWave + (r.NewBest ? "   NEW BEST" : ""), r.NewBest ? UIKit.Gold : Color.white);
                Line(x, ref y, w, "Swarmers broken", r.Fallen.ToString(), Color.white);
                Line(x, ref y, w, "Time", RingRules.Clock(r.Seconds), Color.white);
            }
            else
            {
                Line(x, ref y, w, "Time", RingRules.Clock(r.Seconds) + (r.NewBest ? "   NEW BEST" : ""), r.NewBest ? UIKit.Gold : Color.white);
                Line(x, ref y, w, "Best time", RingRules.Clock(r.Best), Color.white);
            }
            Line(x, ref y, w, "Answers used", r.Answers.ToString(), Color.white);
            Line(x, ref y, w, "Damage taken", Mathf.RoundToInt(r.Damage).ToString(), r.Damage < 1f && won ? UIKit.Health : Color.white);
            if (r.Mode == RingMode.Trial && won) Line(x, ref y, w, "Medal", RingTrials.MedalNames[Mathf.Clamp(r.Medal, 0, 3)], r.Medal >= 3 ? UIKit.Gold : Color.white);
            for (int i = 0; i < r.Gains.Count && i < 4; i++) Line(x, ref y, w, i == 0 ? "You gain" : "", r.Gains[i], UIKit.Gold);
            UIKit.Text(new Rect(x, y + 4f, w, 54f), RingRules.KeeperName + ": \"" + r.Says + "\"" + (won ? "" : "  No harm was done and nothing was lost."), 19, Soft, TextAnchor.UpperCenter, FontStyle.Normal, true, true);

            float by = p.yMax - 116f, bw = (w - 28f) / 3f;
            if (UIKit.Button(new Rect(x, by, bw, 64f), "AGAIN", false, 30)) Start(Then.Again);
            if (UIKit.Button(new Rect(x + bw + 14f, by, bw, 64f), "CHANGE", false, 28))
            {
                _page = r.Mode == RingMode.Trial ? Page.Trials : r.Mode == RingMode.Rival ? Page.Rival : Page.Choose;
                _note = "";
            }
            if (UIKit.Button(new Rect(x + 2f * (bw + 14f), by, bw, 64f), "LEAVE", false, 28)) _closeRequested = true;
        }

        private static void Line(float x, ref float y, float w, string label, string value, Color c)
        {
            UIKit.Text(new Rect(x, y, w * 0.46f, 34f), label, 22, Soft, TextAnchor.MiddleRight);
            UIKit.Text(new Rect(x + w * 0.5f, y, w * 0.5f, 34f), value, 24, c, TextAnchor.MiddleLeft, FontStyle.Bold);
            y += 36f;
        }
    }
}
