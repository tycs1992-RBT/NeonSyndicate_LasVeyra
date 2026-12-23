using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The credits as a full page of its own. It rolls for about a minute, faster while Space, the left mouse button or RT is
    /// held, and closes with one press of Backspace, Esc or B. It opens after the ending, and from the title screen or the
    /// pause menu. There it also offers the endings the player has already seen, to watch them again.
    /// </summary>
    public sealed class CreditsRoll : MonoBehaviour
    {
        /// <summary>How much faster the page rolls while a button is held.</summary>
        public const float Fast = 6f;

        private static CreditsRoll _live;
        private static int _openUntil = -1;

        private bool _film;
        private float _time, _age;
        private string _note = "";

        /// <summary>True while the page is open, and one frame longer, so that the menu below does not take the same key.</summary>
        public static bool Open { get { return Time.frameCount <= _openUntil; } }

        /// <summary>Opens the page. film: it follows the ending, so there are no buttons and it closes by itself.</summary>
        public static void Show(bool film = false)
        {
            if (_live != null) return;
            GameObject go = new GameObject("Credits");
            _live = go.AddComponent<CreditsRoll>();
            _live._film = film;
            _openUntil = int.MaxValue;
            if (!film) StoryTune.Play(StoryEnding.HasSeen(true) && !StoryEnding.HasSeen(false));
        }

        /// <summary>Closes the page.</summary>
        public static void Close()
        {
            if (_live == null) return;
            if (!_live._film && !StoryEnding.Busy) StoryTune.FadeOut(1f);
            Destroy(_live.gameObject);
            _live = null;
            _openUntil = Time.frameCount + 1;
        }

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics()
        {
            _live = null;
            _openUntil = -1;
        }

        private void OnDestroy()
        {
            if (_live != this) return;
            _live = null;
            _openUntil = -1;
        }

        private bool Buttons { get { return !_film; } }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _age += dt;
            // A opens the button in focus on the menu page, so there only the other buttons make it faster.
            bool fast = GInput.Held(KeyCode.Space) || GInput.Mouse(0) || Pad.Held(PadButton.RT) || (!Buttons && Pad.Held(PadButton.South));
            if (_age > 0.8f) _time += dt * (fast ? Fast : 1f);
            bool leave = _age > 0.3f && (GInput.Down(KeyCode.Backspace) || GInput.Down(KeyCode.Escape) || Pad.Down(PadButton.East) || Pad.Down(PadButton.Start));
            if (leave || _time >= CreditsText.Seconds) Close();
        }

        private void OnGUI()
        {
            if (_live != this) return;
            GUI.depth = -30;
            UIKit.BeginScaledMenu();
            float w = UIKit.Width, h = UIKit.Height;
            if (Event.current.type == EventType.Repaint) DrawPage(w, h);
            if (Buttons) DrawButtons(w, h);
        }

        private void DrawPage(float w, float h)
        {
            float fade = Mathf.Clamp01(_age / 0.7f);
            UIKit.Rect(new Rect(0f, 0f, w, h), new Color(0.008f, 0.01f, 0.018f, 1f));
            CreditRow[] rows = CreditsText.Rows;
            float foot = Buttons ? 120f : 60f;
            float y = h * CreditsText.StartAt - CreditsText.Scrolled(_time, h);
            for (int i = 0; i < rows.Length && y < h; i++)
            {
                float row = CreditsText.Height(rows[i].Kind);
                float middle = y + row * 0.5f;
                // Rows fade in above the foot of the page and out at the top.
                float a = fade * Mathf.Clamp01((middle - 40f) / 110f) * Mathf.Clamp01((h - foot - middle) / 110f);
                if (a > 0.004f && rows[i].Kind != CreditKind.Gap) DrawRow(rows[i], new Rect(w * 0.05f, y, w * 0.9f, row), a);
                y += row;
            }
        }

        private static void DrawRow(CreditRow row, Rect r, float a)
        {
            switch (row.Kind)
            {
                case CreditKind.Title: UIKit.Text(r, row.Text, 72, new Color(0.35f, 0.92f, 1f, a), TextAnchor.MiddleCenter, FontStyle.Bold); break;
                case CreditKind.Big: UIKit.Text(r, row.Text, 38, new Color(1f, 1f, 1f, a), TextAnchor.MiddleCenter, FontStyle.Bold); break;
                case CreditKind.Heading: UIKit.Text(r, row.Text, 25, new Color(1f, 0.82f, 0.3f, a), TextAnchor.MiddleCenter, FontStyle.Bold); break;
                case CreditKind.Small: UIKit.Text(r, row.Text, 19, new Color(0.68f, 0.74f, 0.82f, a), TextAnchor.MiddleCenter); break;
                default: UIKit.Text(r, row.Text, 26, new Color(0.94f, 0.95f, 0.98f, a), TextAnchor.MiddleCenter); break;
            }
        }

        private void DrawButtons(float w, float h)
        {
            float y = h - 76f, x = 50f;
            bool mercy = StoryEnding.HasSeen(false), power = StoryEnding.HasSeen(true);
            if (mercy && UIKit.Button(new Rect(x, y, 330f, 46f), "Watch the ending: Mercy", false, 20)) { Watch(false); return; }
            if (mercy) x += 345f;
            if (power && UIKit.Button(new Rect(x, y, 330f, 46f), "Watch the ending: Power", false, 20)) { Watch(true); return; }
            if (UIKit.Button(new Rect(w - 250f, y, 200f, 46f), "Close", false, 20)) { Close(); return; }
            if (Event.current.type != EventType.Repaint) return;
            bool pad = Pad.Connected && Pad.LastUsed;
            string hint = pad ? "Hold " + Pad.Tag(PadButton.RT) + ": faster" : "Hold Space: faster";
            UIKit.Text(new Rect(w - 520f, y, 250f, 46f), hint, 18, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleRight);
            string words = _note.Length > 0 ? _note : (!mercy && !power ? "Once you have seen the ending of the story, you can watch it here again." : "");
            if (words.Length > 0) UIKit.Text(new Rect(50f, _note.Length > 0 ? y - 40f : y, w - 600f, 46f), words, 19, _note.Length > 0 ? UIKit.Gold : new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleLeft);
        }

        /// <summary>Plays an ending again: from the title in a borrowed Free Roam game, from the pause menu right where the player is.</summary>
        private void Watch(bool power)
        {
            bool title = Game.State == GameState.Title;
            _note = title ? StoryEnding.PlayFromTitle(power) : StoryEnding.Play(power);
            if (_note.Length > 0) return;
            Close();
            if (!title && Game.Menus != null) Game.Menus.Close();
        }
    }
}
