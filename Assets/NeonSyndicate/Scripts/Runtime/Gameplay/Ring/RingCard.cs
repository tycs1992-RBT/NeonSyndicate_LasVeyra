using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The end card of the first bout in the Proving Ring: PROVEN, a stone for each of the five lessons, the time, the
    /// crystals he was paid, "Twelve trials wait." and two buttons, THE PANEL and LEAVE. It pauses the game like the panel
    /// and opens the panel by itself after a few seconds unless he touched anything. It also gives the ring system a call
    /// every frame, so the first minute can tidy up after itself when no bout runs.
    /// </summary>
    [DefaultExecutionOrder(105)]
    public sealed class RingCard : MonoBehaviour
    {
        /// <summary>The ring this card belongs to.</summary>
        public RingSystem Ring;

        private readonly int[] _marks = new int[RingRules.FirstBout.Length];
        private bool _open, _closeRequested, _toPanel, _touched;
        private float _seconds, _openedAt;
        private int _crystals;
        private Vector2 _mouseAt;

        /// <summary>True while the card is up (the game is paused).</summary>
        public bool IsOpen { get { return _open; } }

        /// <summary>
        /// Shows the card. Marks: one number for each lesson (0 not reached, 1 done, 2 passed over). Crystals: how many of
        /// each family were paid (0 when the bout had been paid before). False when something else owns the screen.
        /// </summary>
        public bool Open(int[] marks, float seconds, int crystals)
        {
            if (_open || Ring == null) return false;
            if (Game.Menus != null && (Game.Menus.IsOpen || Game.Menus.TitleOpen)) return false;
            if (Game.Phone != null && Game.Phone.IsOpen) return false;
            if (Ring.Panel != null && Ring.Panel.IsOpen) return false;
            if (Game.State != GameState.Playing) return false;
            for (int i = 0; i < _marks.Length; i++) _marks[i] = marks != null && i < marks.Length ? marks[i] : 0;
            _seconds = seconds;
            _crystals = crystals;
            _open = true;
            _closeRequested = _toPanel = _touched = false;
            _openedAt = Time.unscaledTime;
            _mouseAt = new Vector2(-1f, -1f);
            GInput.GameplayBlocked = true;
            GInput.SetCursorLocked(false);
            GameTime.SetPaused(true);
            Game.State = GameState.Paused;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.6f, 0.8f);
            return true;
        }

        /// <summary>Closes without touching input or time (new game, load, title: the session code resets those).</summary>
        public void CloseSilently()
        {
            _open = _closeRequested = _toPanel = false;
        }

        private void DoClose()
        {
            bool panel = _toPanel;
            CloseSilently();
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            GameTime.SetPaused(false);
            if (Game.State == GameState.Paused) Game.State = GameState.Playing;
            if (Game.State == GameState.Playing) GInput.SetCursorLocked(true);
            // The press that chose must not also be an attack, a jump or a dodge in the running game.
            Pad.Consume(PadButton.South);
            Pad.Consume(PadButton.East);
            if (panel && Ring != null) Ring.OpenPanel();
            else if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
        }

        private void Update()
        {
            if (Ring != null)
            {
                try { Ring.MinuteWatch(); }
                catch (Exception e) { Log.Exception(RingSystem.LogPrefix + "First minute watch", e); }
            }
            if (!_open) return;
            if (Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                CloseSilently();
                return;
            }
            float up = Time.unscaledTime - _openedAt;
            if (up > 0.3f && (GInput.AnyKeyDown || Pad.LeftStick.sqrMagnitude > 0.2f)) _touched = true;
            if (Act.Pause || GInput.UiBack)
            {
                Pad.Consume(PadButton.East);
                _closeRequested = true;
            }
            else if (!_touched && up >= RingRules.CardSeconds)
            {
                _toPanel = true;
                _closeRequested = true;
            }
        }

        // Closing waits for LateUpdate, so the same Esc press cannot also open the pause menu this frame.
        private void LateUpdate()
        {
            if (_open && _closeRequested) DoClose();
        }

        private void OnDestroy()
        {
            HudOverlays.Unregister(RingSystem.MinuteKey);
        }

        private void OnGUI()
        {
            if (!_open) return;
            try { Draw(); }
            catch (Exception e)
            {
                // A drawing bug must not leave the game stuck behind a broken card.
                Log.Exception(RingSystem.LogPrefix + "End card", e);
                _toPanel = false;
                _closeRequested = true;
            }
        }

        private static readonly Color Soft = new Color(1f, 1f, 1f, 0.72f);

        private void Draw()
        {
            GUI.depth = 0;
            UIKit.BeginScaledMenu();
            float W = UIKit.Width, H = UIKit.Height;
            Vector2 mouse = UIKit.MouseVirtual;
            if (_mouseAt.x < 0f) _mouseAt = mouse;
            else if ((mouse - _mouseAt).sqrMagnitude > 400f) _touched = true;
            float up = Time.unscaledTime - _openedAt;

            UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.62f));
            float pw = Mathf.Min(920f, W - 60f), ph = Mathf.Min(640f, H - 50f);
            Rect p = new Rect((W - pw) * 0.5f, (H - ph) * 0.5f, pw, ph);
            CrystalUi.Plate(p, UIKit.Panel, new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.75f));
            float x = p.x + 40f, w = p.width - 80f, y = p.y + 24f;

            UIKit.Text(new Rect(x, y, w, 76f), RingRules.CardTitle, 64, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            y += 78f;
            UIKit.Text(new Rect(x, y, w, 30f), "The ring knows your hands now.", 22, Soft, TextAnchor.MiddleCenter);
            y += 50f;

            // Five stones, one for each lesson. They light one after the other as the card opens.
            int n = _marks.Length;
            float cell = w / n, gem = 64f;
            for (int i = 0; i < n; i++)
            {
                float cx = x + cell * (i + 0.5f), lit = Mathf.Clamp01((up - 0.25f - 0.18f * i) / 0.2f);
                Rect g = new Rect(cx - gem * 0.5f, y, gem, gem);
                bool done = _marks[i] == 1;
                if (done)
                {
                    CrystalUi.Glow(new Rect(g.x - 18f, g.y - 18f, gem + 36f, gem + 36f), new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.35f * lit));
                    CrystalUi.Gem(g, UIKit.Gold, lit);
                }
                else CrystalUi.Gem(g, new Color(1f, 1f, 1f, 0.45f), 0f);
                string name = i < RingRules.TickNames.Length ? RingRules.TickNames[i] : "";
                UIKit.Text(new Rect(cx - cell * 0.5f, y + gem + 6f, cell, 28f), name, 22, done ? Color.white : Soft, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Text(new Rect(cx - cell * 0.5f, y + gem + 32f, cell, 22f), done ? "done" : "in the trials", 16, done ? UIKit.Gold : Soft, TextAnchor.MiddleCenter);
            }
            y += gem + 70f;
            UIKit.Text(new Rect(x, y, w, 26f), RingRules.TickLine(RingRules.Ticks(_marks), n), 19, Soft, TextAnchor.MiddleCenter);
            y += 44f;

            // The time, and the crystals of the four families.
            float half = w * 0.5f;
            UIKit.Text(new Rect(x, y, half - 20f, 30f), "Time", 20, Soft, TextAnchor.MiddleCenter);
            UIKit.Text(new Rect(x, y + 30f, half - 20f, 48f), RingRules.Clock(_seconds), 40, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(x + half + 20f, y, half - 20f, 30f), _crystals > 0 ? "You gain" : "Paid before", 20, Soft, TextAnchor.MiddleCenter);
            float slot = 86f, sx = x + half + 20f + (half - 20f - 4f * slot) * 0.5f;
            for (int f = 0; f < 4; f++)
            {
                Color c = CrystalUi.Family((WarFamily)f);
                Rect g = new Rect(sx + f * slot + 6f, y + 36f, 34f, 34f);
                PageIcons.Crystal(new Rect(g.x - 4f, g.y - 4f, 42f, 42f), (WarFamily)f, _crystals > 0 ? 1f : 0.4f);
                if (_crystals > 0) UIKit.Text(new Rect(g.xMax + 4f, g.y - 4f, 40f, 42f), _crystals.ToString(), 32, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            y += 96f;
            UIKit.Text(new Rect(x, y, w, 40f), RingRules.CardTrials, 30, CrystalUi.Family(WarFamily.Glass), TextAnchor.MiddleCenter, FontStyle.Bold);

            // THE PANEL comes first, so one press of A goes on. A short moment guards against a press meant for the fight.
            float by = p.yMax - 118f, bw = (w - 20f) * 0.5f;
            bool live = up > 0.5f;
            Rect first = new Rect(x, by, bw, 68f);
            if (UIKit.Button(first, "THE PANEL", false, 32) && live)
            {
                _toPanel = true;
                _closeRequested = true;
            }
            if (UIKit.Button(new Rect(x + bw + 20f, by, bw, 68f), "LEAVE", false, 30) && live)
            {
                _toPanel = false;
                _closeRequested = true;
            }
            if (!_touched)
            {
                // The thin line under THE PANEL runs out: then the panel opens by itself.
                float left = Mathf.Clamp01(1f - up / RingRules.CardSeconds);
                UIKit.Rect(new Rect(first.x + 10f, first.yMax + 5f, (first.width - 20f) * left, 4f), new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.85f));
            }
            UIKit.Text(new Rect(p.x, p.yMax - 32f, p.width, 24f), "Esc or B: leave", 16, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        }
    }
}
