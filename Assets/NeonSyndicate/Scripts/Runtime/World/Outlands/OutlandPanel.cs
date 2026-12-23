using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A small pausing choice panel for the outer lands: a camp's fire and a traveller's thanks. It works like the other
    /// pausing screens (gameplay input blocked, time stopped, the cursor free): click or press A on a line, Esc or B closes
    /// it. What was chosen happens after it has closed.
    /// </summary>
    public sealed class OutlandPanel : MonoBehaviour
    {
        /// <summary>One line of the panel. With a Block text it cannot be chosen and says why.</summary>
        public sealed class Choice
        {
            public string Label = "", About = "", Block = "";
            public Action Use;

            public Choice(string label, string about, Action use, string block = "")
            {
                Label = label;
                About = about;
                Use = use;
                Block = block ?? "";
            }
        }

        private readonly List<Choice> _choices = new List<Choice>();
        private string _title = "", _text = "";
        private Color _tone = Color.white;
        private Choice _picked;
        private bool _open, _closing;

        public bool IsOpen { get { return _open; } }

        /// <summary>Opens the panel. False when a menu or the phone is open or the game is not being played.</summary>
        public bool Show(string title, string text, Color tone, List<Choice> choices)
        {
            if (_open || choices == null || choices.Count == 0 || Game.State != GameState.Playing) return false;
            if (Game.Menus != null && (Game.Menus.IsOpen || Game.Menus.TitleOpen)) return false;
            if (Game.Phone != null && Game.Phone.IsOpen) return false;
            _title = title;
            _text = text;
            _tone = tone;
            _choices.Clear();
            _choices.AddRange(choices);
            _picked = null;
            _open = true;
            _closing = false;
            GInput.GameplayBlocked = true;
            GInput.SetCursorLocked(false);
            GameTime.SetPaused(true);
            Game.State = GameState.Paused;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneOpen, 0.4f);
            return true;
        }

        /// <summary>Closes without touching input or time (new game, load, title: the session code resets those).</summary>
        public void CloseSilently()
        {
            _open = false;
            _closing = false;
            _picked = null;
            _choices.Clear();
        }

        private void Close()
        {
            Choice picked = _picked;
            CloseSilently();
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            GameTime.SetPaused(false);
            if (Game.State == GameState.Paused) Game.State = GameState.Playing;
            if (Game.State == GameState.Playing) GInput.SetCursorLocked(true);
            if (picked == null || picked.Use == null)
            {
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
                return;
            }
            try { picked.Use(); }
            catch (Exception e) { Log.Exception("Outland choice " + picked.Label, e); }
        }

        private void Update()
        {
            if (!_open) return;
            if (Game.State == GameState.Title || Game.State == GameState.Loading) { CloseSilently(); return; }
            if (!Act.Pause && !GInput.UiBack) return;
            // The release of B must not become a dodge once gameplay has the pad again.
            Pad.Consume(PadButton.East);
            _closing = true;
        }

        // Closing waits for LateUpdate, so the same Esc press cannot also open the pause menu.
        private void LateUpdate() { if (_open && _closing) Close(); }

        private void OnGUI()
        {
            if (!_open) return;
            try { Draw(); }
            catch (Exception e)
            {
                Log.Exception("Outland panel", e);
                _closing = true;
            }
        }

        private void Draw()
        {
            GUI.depth = 0;
            UIKit.BeginScaledMenu();
            float W = UIKit.Width, H = UIKit.Height;
            UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.55f));
            const float row = 82f;
            float pw = Mathf.Min(940f, W - 60f), ph = Mathf.Min(196f + row * _choices.Count, H - 40f);
            Rect p = new Rect((W - pw) * 0.5f, (H - ph) * 0.5f, pw, ph);
            UIKit.Rect(p, UIKit.Panel);
            UIKit.Frame(p, new Color(_tone.r, _tone.g, _tone.b, 0.7f), 2f);
            float x = p.x + 32f, y = p.y + 22f, w = p.width - 64f;
            UIKit.Text(new Rect(x, y, w, 42f), _title, 32, _tone, TextAnchor.UpperLeft, FontStyle.Bold);
            y += 46f;
            UIKit.Text(new Rect(x, y, w, 60f), _text, 20, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 68f;
            float step = Mathf.Min(row, (p.yMax - 44f - y) / _choices.Count);
            for (int i = 0; i < _choices.Count; i++, y += step)
            {
                Choice c = _choices[i];
                Rect left = new Rect(x, y, 330f, step - 14f), right = new Rect(x + 350f, y, w - 350f, step - 14f);
                bool can = c.Block.Length == 0;
                if (can)
                {
                    if (UIKit.Button(left, c.Label, false, 21) && !_closing)
                    {
                        _picked = c;
                        _closing = true;
                    }
                }
                else
                {
                    UIKit.Rect(left, new Color(0f, 0f, 0f, 0.35f));
                    UIKit.Text(left, c.Label, 21, new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                UIKit.Text(right, can ? c.About : c.Block, 18, can ? Color.white : new Color(1f, 0.72f, 0.5f), TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            }
            UIKit.Text(new Rect(p.x, p.yMax - 32f, p.width, 24f), "Esc or B: not now", 16, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        }
    }
}
