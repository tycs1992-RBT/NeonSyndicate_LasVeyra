using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the ending draws over the picture: the black, the bars of the film, the spoken lines, the skip bar, the
    /// title card and, back in the game, the card that says what there is to do next.</summary>
    public sealed partial class StoryEnding
    {
        /// <summary>How long the "what next" card stays.</summary>
        public const float NextSeconds = 22f;

        private void OnGUI()
        {
            // Menus draw on top of nothing: while the game is paused the ending stays silent.
            if (GameTime.Paused || Event.current.type != EventType.Repaint || (_black <= 0.001f && _bars <= 0.001f && _nextAge < 0f)) return;
            GUI.depth = -20;
            UIKit.BeginScaledMenu();
            float w = UIKit.Width, h = UIKit.Height, bar = h * 0.122f * Smooth(_bars);
            if (_black > 0.001f) UIKit.Rect(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, _black));
            if (bar > 0.5f)
            {
                UIKit.Rect(new Rect(0f, 0f, w, bar), Color.black);
                UIKit.Rect(new Rect(0f, h - bar, w, bar + 1f), Color.black);
            }
            if (_stage == 1) DrawFilm(w, h);
            if (_nextAge >= 0f && !NextStepSystem.TellsEnding) DrawNext(w, h);
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private void DrawFilm(float w, float h)
        {
            if (_cardAge >= 0f)
            {
                float a = Smooth(_cardAge / 0.8f) * Smooth((StoryEndingText.Card - _cardAge) / 0.7f);
                Color tint = _power ? new Color(1f, 0.75f, 0.25f, a) : new Color(0.5f, 0.85f, 1f, a);
                UIKit.Text(new Rect(0f, h * 0.40f, w, 80f), StoryEndingText.Title(_power), 60, tint, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Text(new Rect(0f, h * 0.40f + 84f, w, 50f), StoryEndingText.Sub(_power), 28, new Color(1f, 1f, 1f, a), TextAnchor.MiddleCenter);
            }
            // The lines are the only voice of the film, so they also show when subtitles are switched off.
            if (_line.Length > 0 && _lineAge < _lineFor)
            {
                float a = Smooth(_lineAge / 0.25f) * Smooth((_lineFor - _lineAge) / 0.25f) * (1f - Smooth(_black * 1.4f));
                int size = Mathf.RoundToInt(27f * Settings.SubtitleScale04L);
                float top = h - h * 0.122f + 12f;
                UIKit.Text(new Rect(w * 0.1f, top, w * 0.8f, 24f), _speaker, 18, new Color(1f, 0.82f, 0.3f, a), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Text(new Rect(w * 0.08f, top + 24f, w * 0.84f, h * 0.122f - 42f), _line, size, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            }
            if (_cardAge < 0f)
            {
                bool pad = Pad.Connected && Pad.LastUsed;
                float seen = _held > 0.01f ? 1f : 0.45f;
                Rect r = new Rect(w - 330f, 24f, 300f, 26f);
                UIKit.Text(r, "Hold " + (pad ? Pad.Tag(PadButton.East) : "Backspace") + " to skip", 18, new Color(1f, 1f, 1f, seen), TextAnchor.MiddleRight);
                if (_held > 0.01f) UIKit.Bar(new Rect(r.xMax - 200f, r.yMax + 4f, 200f, 5f), _held / SkipHold, UIKit.Gold, new Color(1f, 1f, 1f, 0.2f));
            }
        }

        private void DrawNext(float w, float h)
        {
            if (Game.State != GameState.Playing || (Game.Menus != null && Game.Menus.IsOpen) || (Game.Hud != null && Game.Hud.Hidden)) return;
            float a = Smooth(_nextAge / 0.6f) * Smooth((NextSeconds - _nextAge) / 0.8f);
            string[] rows = StoryEndingText.Next;
            Rect r = new Rect(60f - (1f - a) * 40f, h * 0.24f, 640f, 96f + rows.Length / 2 * 66f);
            UIKit.Rect(r, new Color(0.02f, 0.03f, 0.05f, 0.86f * a));
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), new Color(1f, 0.82f, 0.3f, a));
            UIKit.Text(new Rect(r.x + 26f, r.y + 14f, r.width - 40f, 36f), "THE STORY IS TOLD. LAS VEYRA GOES ON.", 24, new Color(1f, 0.82f, 0.3f, a), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 26f, r.y + 46f, r.width - 40f, 28f), "What you can do now:", 18, new Color(1f, 1f, 1f, 0.7f * a), TextAnchor.UpperLeft);
            for (int i = 0; i + 1 < rows.Length; i += 2)
            {
                float y = r.y + 82f + i / 2 * 66f;
                UIKit.Text(new Rect(r.x + 26f, y, r.width - 40f, 28f), rows[i], 21, new Color(0.3f, 0.95f, 1f, a), TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Text(new Rect(r.x + 26f, y + 27f, r.width - 40f, 34f), rows[i + 1], 18, new Color(0.92f, 0.94f, 0.97f, a), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            }
        }
    }
}
