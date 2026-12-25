using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Every special move of the game in one list. The first time a move can be used, a small card shows its name and its
    /// button (keyboard or controller, whichever was used last); the pause tab MOVES lists them all, so nothing has to be
    /// remembered. Which moves were taught is a player setting, never part of a save.
    /// </summary>
    public static class MoveBook
    {
        public sealed class Move
        {
            public string Id, Group, Title, Keys, Pad, Text;
        }

        private const string Pref = "NSLV_moves_taught";
        private const float CardSeconds = 9f, Pause = 2.5f;
        private static readonly List<Move> _all = new List<Move>();
        private static readonly Dictionary<string, Move> _byId = new Dictionary<string, Move>(StringComparer.Ordinal);
        private static readonly HashSet<string> _known = new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<Move> _queue = new List<Move>();
        private static Move _card;
        private static float _cardAt, _nextAt, _scroll;
        private static bool _loaded;

        public static IList<Move> All { get { return _all; } }

        /// <summary>True while a card is open or waiting.</summary>
        public static bool Busy { get { return _card != null || _queue.Count > 0; } }

        public static void ResetStatics()
        {
            _all.Clear();
            _byId.Clear();
            _known.Clear();
            _queue.Clear();
            _card = null;
            _cardAt = 0f;
            _nextAt = 0f;
            _scroll = 0f;
            _loaded = false;
        }

        public static void Init()
        {
            Load();
            HudOverlays.Register("move book", DrawCard);
            MenuPages.Register(new MenuPage { Title = "MOVES", Order = 2, Draw = DrawPage });
        }

        /// <summary>Lists a move. Keys and pad are plain button names ("Hold left mouse", "RT"); text says what it does in one or two short sentences.</summary>
        public static void Add(string id, string group, string title, string keys, string pad, string text)
        {
            if (string.IsNullOrEmpty(id) || _byId.ContainsKey(id)) return;
            Move m = new Move { Id = id, Group = group ?? "", Title = title ?? id, Keys = keys ?? "", Pad = pad ?? "", Text = text ?? "" };
            _byId[id] = m;
            int at = _all.FindLastIndex(o => o.Group == m.Group);
            // His hands come first on the page, then everything in the order it was told.
            if (at < 0 && m.Group == HandMoveWords.Group) _all.Insert(0, m);
            else if (at < 0 && m.Group == HandMoveWords.FamilyGroup) _all.Insert(_all.FindLastIndex(o => o.Group == HandMoveWords.Group) + 1, m);
            else if (at < 0) _all.Add(m);
            else _all.Insert(at + 1, m);
        }

        public static bool Known(string id)
        {
            Load();
            return _known.Contains(id);
        }

        /// <summary>Shows a move's card once per player. Call it whenever the move could be used; later calls do nothing.</summary>
        public static void Teach(string id)
        {
            Move m;
            if (!_byId.TryGetValue(id, out m) || Known(id) || _card == m || _queue.Contains(m) || !NewPlayerGate.AllowsCard(id)) return;
            if (_queue.Count < 6) _queue.Add(m);
        }

        /// <summary>The player did the move: its card goes away and never comes back.</summary>
        public static void Used(string id)
        {
            Move m;
            if (!_byId.TryGetValue(id, out m)) return;
            _queue.Remove(m);
            if (_card == m && Time.unscaledTime - _cardAt > 1.2f) _cardAt = Mathf.Min(_cardAt, Time.unscaledTime - CardSeconds + 0.35f);
            Remember(id);
        }

        /// <summary>Teaches everything again.</summary>
        public static void Forget()
        {
            _known.Clear();
            Save();
        }

        private static void Remember(string id)
        {
            if (_known.Add(id)) Save();
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            foreach (string id in PlayerPrefs.GetString(Pref, "").Split('|')) if (id.Length > 0) _known.Add(id);
        }

        private static void Save()
        {
            string[] ids = new string[_known.Count];
            _known.CopyTo(ids);
            PlayerPrefs.SetString(Pref, string.Join("|", ids));
        }

        /// <summary>The button text for the device used last.</summary>
        public static string Buttons(Move m)
        {
            return Pad.Connected && Pad.LastUsed && m.Pad.Length > 0 ? PadNames(m.Pad) : m.Keys;
        }

        private static readonly string[] Plain = { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "L3", "R3" };
        private static readonly PadButton[] Real =
        {
            PadButton.South, PadButton.East, PadButton.West, PadButton.North, PadButton.LB, PadButton.RB, PadButton.LT, PadButton.RT, PadButton.L3, PadButton.R3
        };

        /// <summary>The pad text with every button named the way the connected pad names it.</summary>
        public static string PadNames(string text)
        {
            string[] words = text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i], tail = "";
                while (w.Length > 1 && ",.:;".IndexOf(w[w.Length - 1]) >= 0) { tail = w[w.Length - 1] + tail; w = w.Substring(0, w.Length - 1); }
                int k = Array.IndexOf(Plain, w);
                if (k >= 0) words[i] = Pad.Tag(Real[k]) + tail;
            }
            return string.Join(" ", words);
        }

        private static void DrawCard(float w, float h)
        {
            float now = Time.unscaledTime;
            if (_card != null && now - _cardAt > CardSeconds)
            {
                Remember(_card.Id);
                _card = null;
                _nextAt = now + Pause;
            }
            if (_card == null)
            {
                if (_queue.Count == 0 || now < _nextAt || Game.State != GameState.Playing || !CalmHud.CardMay()) return;
                _card = _queue[0];
                _queue.RemoveAt(0);
                _cardAt = now;
            }
            CalmFade.Set(CalmHud.CardAlpha(ref _cardAt));
            float t = now - _cardAt, a = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((CardSeconds - t) / 0.35f);
            Rect r = new Rect(w - 40f - 430f + (1f - Mathf.Clamp01(t / 0.25f)) * 40f, CalmHud.CardTop(h), 430f, 132f);
            // Three lines of text make the card a little taller.
            r.height = Mathf.Max(r.height, 90f + UIKit.TextHeight(_card.Text, 16, r.width - 28f));
            CrystalUi.Plate(r, new Color(0.02f, 0.03f, 0.05f, 0.82f * a), new Color(0.62f, 0.36f, 1f, a));
            UIKit.Text(new Rect(r.x + 18f, r.y + 8f, r.width - 28f, 20f), "NEW MOVE", 15, new Color(0.75f, 0.62f, 1f, a), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 18f, r.y + 26f, r.width - 28f, 30f), _card.Title, 23, new Color(1f, 1f, 1f, a), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 18f, r.y + 56f, r.width - 28f, 24f), Buttons(_card), 18, new Color(1f, 0.86f, 0.42f, a), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 18f, r.y + 80f, r.width - 28f, r.height - 84f), _card.Text, 16, new Color(0.86f, 0.89f, 0.94f, a), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        private static void DrawPage(Rect body)
        {
            UIKit.Rect(new Rect(body.x - 14f, body.y - 10f, body.width + 28f, body.height + 20f), UIKit.Panel);
            const float rowHeight = 62f, head = 42f;
            float x = body.x, width = Mathf.Min(body.width, 1500f), y = body.y - _scroll, total = 0f;
            string group = null;
            if (UIKit.Button(new Rect(body.xMax - 300f, body.y, 290f, 40f), "Teach me again", false, 18)) Forget();
            GUI.BeginGroup(body);
            y = -_scroll;
            for (int i = 0; i < _all.Count; i++)
            {
                Move m = _all[i];
                if (m.Group != group)
                {
                    group = m.Group;
                    if (y > -head && y < body.height) UIKit.Text(new Rect(0f, y + 8f, width - 320f, 30f), group.ToUpperInvariant(), 22, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
                    y += head;
                    total += head;
                }
                if (y > -rowHeight && y < body.height)
                {
                    UIKit.Rect(new Rect(0f, y, width, rowHeight - 6f), new Color(1f, 1f, 1f, 0.045f));
                    UIKit.Text(new Rect(14f, y + 4f, 330f, 24f), m.Title, 19, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
                    UIKit.Text(new Rect(14f, y + 28f, 330f, 24f), Known(m.Id) ? "learned" : "not used yet", 14, new Color(0.62f, 0.68f, 0.76f), TextAnchor.UpperLeft);
                    UIKit.Text(new Rect(350f, y + 4f, 330f, 24f), m.Keys, 16, UIKit.Gold, TextAnchor.UpperLeft);
                    UIKit.Text(new Rect(350f, y + 28f, 330f, 24f), Pad.Connected ? PadNames(m.Pad) : m.Pad, 16, new Color(0.6f, 0.9f, 1f), TextAnchor.UpperLeft);
                    UIKit.Text(new Rect(700f, y + 4f, width - 714f, rowHeight - 10f), m.Text, 16, new Color(0.86f, 0.89f, 0.94f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                }
                y += rowHeight;
                total += rowHeight;
            }
            GUI.EndGroup();
            float most = Mathf.Max(0f, total - body.height + 20f);
            float move = GInput.Scroll * -90f + Pad.RightStick.y * -900f * Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (Event.current.type == EventType.Repaint) _scroll = Mathf.Clamp(_scroll + move, 0f, most);
        }
    }
}
