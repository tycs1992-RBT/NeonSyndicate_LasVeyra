using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Draws the controls table (ControlsBook) in columns: as the CONTROLS page of the pause menu, which scrolls with the
    /// mouse wheel and the right stick, and as the F1 help over the game, which turns pages instead. Shows keys or
    /// controller buttons, whichever was used last, and follows the text size of Pause > SYSTEM > ACCESS.
    /// </summary>
    public sealed class ControlsPage
    {
        private struct Line
        {
            public bool Head;
            public float X, Y;
            public int Page;
            public string Left, Right;
            public int LeftSize, RightSize;
        }

        private readonly List<Line> _lines = new List<Line>();
        private string _key = "";
        private float _height, _scroll, _columnW, _rowH, _leftW;
        private int _pages = 1, _page;

        /// <summary>Back to the first page of the help and the top of the page.</summary>
        public void Rewind()
        {
            _page = 0;
            _scroll = 0f;
        }

        /// <summary>Turns to the next page of the F1 help; false after the last one.</summary>
        public bool TurnPage()
        {
            _page++;
            return _page < _pages;
        }

        /// <summary>The CONTROLS page inside r.</summary>
        public void Draw(Rect r)
        {
            bool pad = MenuDebug.PadShown;
            float text = Mathf.Clamp(Settings.GuideTextScaleH8S, 1f, 1.5f);
            Rect view = new Rect(r.x + 26f, r.y + 58f, r.width - 66f, r.height - 72f);
            int columns = Mathf.Clamp(Mathf.FloorToInt(view.width / (500f * text)), 1, 4);
            UIKit.Text(new Rect(r.x + 26f, r.y + 14f, r.width - 60f, 36f), pad ? "CONTROLLER" : "KEYBOARD AND MOUSE", 26, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 400f, r.y + 20f, r.width - 440f, 28f),
                pad ? "Touch the keyboard to see its keys. Right stick scrolls." : "Touch a controller to see its buttons. The mouse wheel scrolls.", 18, new Color(0.8f, 0.85f, 0.9f), TextAnchor.UpperLeft);
            Layout(view.width, 0f, columns, text, pad, false);
            float most = Mathf.Max(0f, _height - view.height);
            Event e = Event.current;
            if (e != null && e.type == EventType.Repaint)
            {
                float move = GInput.Scroll * -90f;
                if (Pad.Connected && Mathf.Abs(Pad.RightStick.y) > 0.2f) move -= Pad.RightStick.y * 900f * Mathf.Min(0.05f, Time.unscaledDeltaTime);
                _scroll = Mathf.Clamp(_scroll + move, 0f, most);
            }
            GUI.BeginGroup(view);
            DrawLines(0, -_scroll, view.height);
            GUI.EndGroup();
            if (most <= 0f) return;
            Rect track = new Rect(r.xMax - 28f, view.y, 8f, view.height);
            UIKit.Rect(track, new Color(1f, 1f, 1f, 0.15f));
            float bar = track.height * view.height / _height;
            UIKit.Rect(new Rect(track.x, track.y + (track.height - bar) * (_scroll / most), track.width, bar), UIKit.Gold);
        }

        /// <summary>The help over the running game. next is how the player turns the page, for example "F1".</summary>
        public void DrawOverlay(float W, float H, bool driving, string next)
        {
            bool pad = MenuDebug.PadShown;
            Rect p = new Rect(0f, 0f, Mathf.Min(W - 60f, 1560f), Mathf.Min(H - 60f, 940f));
            p.center = new Vector2(W * 0.5f, H * 0.5f);
            Rect view = new Rect(p.x + 24f, p.y + 58f, p.width - 48f, p.height - 72f);
            // The HUD scale has already made this drawing larger, so only what is missing of the text size is added.
            float text = Mathf.Clamp(Settings.GuideTextScaleH8S / Mathf.Max(1f, Settings.UiScale), 1f, 1.5f);
            int columns = Mathf.Clamp(Mathf.FloorToInt(view.width / (470f * text)), 1, 3);
            Layout(view.width, view.height, columns, text, pad, driving);
            _page = Mathf.Clamp(_page, 0, _pages - 1);
            UIKit.Rect(p, new Color(0.02f, 0.03f, 0.05f, 0.9f));
            UIKit.Frame(p, new Color(1f, 0.82f, 0.3f, 0.6f), 2f);
            UIKit.Text(new Rect(p.x + 24f, p.y + 14f, 500f, 36f), pad ? "CONTROLLER" : "CONTROLS", 26, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            string turn = next + (_page + 1 < _pages ? ": next page (" + (_page + 1) + " of " + _pages + ")" : ": close");
            UIKit.Text(new Rect(p.x + 300f, p.y + 18f, p.width - 324f, 28f), turn, 19, Color.white, TextAnchor.UpperRight, FontStyle.Bold);
            GUI.BeginGroup(view);
            DrawLines(_page, 0f, view.height);
            GUI.EndGroup();
        }

        private void DrawLines(int page, float dy, float room)
        {
            Color keys = new Color(0.55f, 0.92f, 1f), action = new Color(0.92f, 0.92f, 0.92f);
            for (int i = 0; i < _lines.Count; i++)
            {
                Line l = _lines[i];
                float y = l.Y + dy;
                if (l.Page != page || y < -60f || y > room) continue;
                if (l.Head)
                {
                    UIKit.Text(new Rect(l.X, y, _columnW, _rowH * 1.3f), l.Left, l.LeftSize, UIKit.Gold, TextAnchor.LowerLeft, FontStyle.Bold);
                    UIKit.Rect(new Rect(l.X, y + _rowH * 1.34f, _columnW, 2f), new Color(1f, 0.82f, 0.3f, 0.45f));
                    continue;
                }
                UIKit.Text(new Rect(l.X, y, _leftW, _rowH), l.Left, l.LeftSize, action, TextAnchor.MiddleLeft);
                UIKit.Text(new Rect(l.X + _leftW + 8f, y, _columnW - _leftW - 8f, _rowH), l.Right, l.RightSize, keys, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
        }

        /// <summary>Places every line, once for each width, text size and device. A page height of 0 is one long page with
        /// even columns; else the sections fill pages of that height.</summary>
        private void Layout(float width, float pageH, int columns, float text, bool pad, bool driving)
        {
            string key = Mathf.RoundToInt(width) + "/" + Mathf.RoundToInt(pageH) + "/" + columns + "/" + text.ToString("0.00") + "/" + (pad ? (int)Pad.Family : -1) + (driving ? "d" : "");
            if (key == _key) return;
            _key = key;
            _lines.Clear();
            const float gap = 34f;
            _columnW = (width - gap * (columns - 1)) / columns;
            _leftW = _columnW * 0.46f;
            int[] order = ControlsBook.Order(driving);
            float[] heights = new float[order.Length];
            // On the help the tallest section must fit one page, so very large text gives way there.
            for (;;)
            {
                _rowH = 26f * text;
                float tallest = 0f;
                for (int i = 0; i < order.Length; i++)
                {
                    heights[i] = (ControlsBook.Section(order[i]).Rows.Length + 1.5f) * _rowH + 14f;
                    tallest = Mathf.Max(tallest, heights[i]);
                }
                if (pageH <= 0f || tallest <= pageH || text <= 0.7f) break;
                text -= 0.05f;
            }
            int[] columnOf;
            if (pageH > 0f)
            {
                columnOf = new int[order.Length];
                _pages = Mathf.Max(1, (ControlsBook.Fill(heights, pageH, columnOf) + columns - 1) / columns);
            }
            else
            {
                columnOf = ControlsBook.Balance(heights, columns);
                _pages = 1;
            }
            Func<string, string> names = ButtonName;
            int size = Mathf.RoundToInt(18f * text);
            float y = 0f;
            _height = 0f;
            for (int i = 0; i < order.Length; i++)
            {
                if (i > 0 && columnOf[i] != columnOf[i - 1]) y = 0f;
                ControlsSection s = ControlsBook.Section(order[i]);
                float x = columnOf[i] % columns * (_columnW + gap);
                int page = columnOf[i] / columns;
                _lines.Add(new Line { Head = true, X = x, Y = y, Page = page, Left = s.Title, LeftSize = Mathf.RoundToInt(21f * text) });
                y += _rowH * 1.5f;
                for (int k = 0; k < s.Rows.Length; k++, y += _rowH)
                {
                    string left = s.Rows[k].Action, right = ControlsBook.Text(s.Rows[k], pad, names);
                    _lines.Add(new Line
                    {
                        X = x, Y = y, Page = page, Left = left, Right = right,
                        LeftSize = UiFit.LargestFont(size, 11, _leftW, f => UIKit.Measure(left, f).x),
                        RightSize = UiFit.LargestFont(size, 11, _columnW - _leftW - 8f, f => UIKit.Measure(right, f, FontStyle.Bold).x)
                    });
                }
                y += 14f;
                _height = Mathf.Max(_height, y);
            }
        }

        /// <summary>The name of a button in the table, as the pad that is plugged in calls it.</summary>
        public static string ButtonName(string token)
        {
            switch (token)
            {
                case "A": return Pad.Glyph(PadButton.South);
                case "B": return Pad.Glyph(PadButton.East);
                case "X": return Pad.Glyph(PadButton.West);
                case "Y": return Pad.Glyph(PadButton.North);
                case "LB": return Pad.Glyph(PadButton.LB);
                case "RB": return Pad.Glyph(PadButton.RB);
                case "LT": return Pad.Glyph(PadButton.LT);
                case "RT": return Pad.Glyph(PadButton.RT);
                case "L3": return "left stick click";
                case "R3": return "right stick click";
                case "Up": return "D-pad up";
                case "Down": return "D-pad down";
                case "Left": return "D-pad left";
                case "Right": return "D-pad right";
                case "Sides": return "D-pad left, right";
                case "Start": return Pad.Glyph(PadButton.Start);
                case "Select": return Pad.Glyph(PadButton.Select);
                default: return token;
            }
        }
    }
}
