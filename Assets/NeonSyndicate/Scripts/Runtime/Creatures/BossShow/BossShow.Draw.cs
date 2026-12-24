using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Everything the boss show draws: the large name of the entrance between two dark bars, the name and reward cards in
    /// the slot of the phase banner (the calm screen gives that slot its turn), and the extras of the boss bar inside its
    /// own rectangle: notches where the next phase begins, what hurts the boss most, gold when it is open, pale when it
    /// cannot be hurt. Words carry every state, never colour alone.
    /// </summary>
    public sealed partial class BossShow
    {
        private struct CardRow
        {
            public string Text;
            public Color Color;
        }

        private sealed class Card
        {
            public string Title = "", Line = "", Hint = "";
            public Color Tint;
            public float Age, Life, Idle;
            public bool Reward;
            public readonly List<CardRow> Rows = new List<CardRow>();
        }

        private static readonly Color Gold = new Color(1f, 0.84f, 0.5f), Pale = new Color(0.72f, 0.86f, 1f), Cream = new Color(1f, 0.95f, 0.88f);
        private Card _card;
        private int _cardSeen = -99;

        /// <summary>True while a card of the show wants the slot of the phase banner.</summary>
        public static bool CardShowing
        {
            get { return Instance != null && Instance._card != null && !Instance.Running && Game.State == GameState.Playing; }
        }

        private void ShowName(Fight f)
        {
            string hint = BossShowRules.Hint(f.Entry, BossShowRules.Losses(_lossIds, _lossCounts, f.Entry.Id));
            _card = new Card
            {
                Title = f.Name.ToUpperInvariant(),
                Line = f.Line,
                Hint = hint.Length > 0 ? "HINT: " + hint : "",
                Tint = MarkFusionRules.FamilyColor(f.Entry.Look),
                Life = BossShowRules.CardSeconds + (hint.Length > 0 ? 2f : 0f)
            };
            BossShowSounds.PlayFlat(BossShowSounds.Clip.Card, 0.45f, 1f);
        }

        /// <summary>A card's time runs only while it can be read; one that never gets its turn is dropped.</summary>
        private void TickCards(float real)
        {
            Card c = _card;
            if (c == null) return;
            if (Time.frameCount - _cardSeen <= 2) c.Age += real;
            else c.Idle += real;
            if (c.Age >= c.Life || c.Idle > 9f) _card = null;
        }

        // ================================================================== cards

        /// <summary>Draws the card in the slot of the phase banner (CombatBannerH8S asks). False when there is none.</summary>
        public static bool DrawCard(float w, float h)
        {
            if (!CardShowing) return false;
            Instance.Paint(Instance._card, w, h);
            return true;
        }

        private void Paint(Card c, float w, float h)
        {
            if (CalmFade.Alpha > 0.5f) _cardSeen = Time.frameCount;
            float a = BossShowRules.Fade(c.Age, c.Life, 0.2f, 0.5f);
            // The first frame has no age yet: it is drawn invisibly so its time begins to run.
            if (a <= 0f) return;
            float open = Mathf.SmoothStep(0.55f, 1f, c.Age / 0.35f);
            float half = Mathf.Min(420f, w * 0.42f), y = h * 0.27f - 10f, x = w * 0.5f - half;
            int lines = (c.Rows.Count + 1) / 2;
            float tall = 54f + (c.Line.Length > 0 ? 28f : 0f) + (c.Hint.Length > 0 ? 28f : 0f) + lines * 27f + (lines > 0 ? 6f : 0f);
            UIKit.Rect(new Rect(w * 0.5f - half * open, y, half * 2f * open, tall), new Color(0f, 0f, 0f, 0.62f * a));
            Color rule = new Color(c.Tint.r, c.Tint.g, c.Tint.b, 0.95f * a);
            UIKit.Rect(new Rect(w * 0.5f - half * 0.86f * open, y, half * 1.72f * open, 2f), rule);
            UIKit.Rect(new Rect(w * 0.5f - half * 0.86f * open, y + tall - 2f, half * 1.72f * open, 2f), rule);
            float at = y + 6f;
            UIKit.Text(new Rect(x, at, half * 2f, 42f), c.Title, c.Reward ? 30 : 34, With(c.Reward ? Gold : Cream, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            at += 44f;
            if (c.Line.Length > 0)
            {
                UIKit.Text(new Rect(x + 12f, at, half * 2f - 24f, 26f), c.Line, 18, With(Cream, 0.95f * a), TextAnchor.MiddleCenter);
                at += 28f;
            }
            if (c.Hint.Length > 0)
            {
                UIKit.Text(new Rect(x + 12f, at, half * 2f - 24f, 26f), c.Hint, 18, With(Gold, a), TextAnchor.MiddleCenter, FontStyle.Bold);
                at += 28f;
            }
            if (lines == 0) return;
            at += 4f;
            for (int i = 0; i < c.Rows.Count; i++)
            {
                // One by one, left and right; a single last row stands in the middle.
                float shown = a * Mathf.Clamp01((c.Age - 0.25f - i * 0.09f) / 0.2f);
                bool alone = i == c.Rows.Count - 1 && i % 2 == 0;
                Rect r = new Rect(alone ? x : x + (i % 2) * half, at + (i / 2) * 27f, alone ? half * 2f : half, 26f);
                UIKit.Text(r, c.Rows[i].Text, 19, With(c.Rows[i].Color, shown), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        private static Color With(Color c, float a)
        {
            return new Color(c.r, c.g, c.b, a);
        }

        // ================================================================== the entrance

        private void OnGUI()
        {
            if (!Running || _star == null || GameTime.Paused || Event.current.type != EventType.Repaint) return;
            // Behind the HUD (10): of that only a spoken line and the goal are left now, and they stand on the lower bar.
            GUI.depth = 20;
            UIKit.BeginScaledMenu();
            float w = UIKit.Width, h = UIKit.Height, total = BossShowRules.EntranceSeconds;
            float bars = h * 0.115f * BossShowRules.Fade(_age + 0.02f, total + 0.02f, 0.2f, 0.22f);
            Color black = new Color(0f, 0f, 0f, 0.96f);
            UIKit.Rect(new Rect(0f, 0f, w, bars), black);
            UIKit.Rect(new Rect(0f, h - bars, w, bars), black);
            float a = BossShowRules.Fade(_age - RoarAt, total - RoarAt, 0.16f, 0.22f);
            if (a <= 0f) return;
            Fight f = _star;
            float slide = 1f - Mathf.Clamp01((_age - RoarAt) / 0.3f);
            slide *= slide;
            float x = w * 0.06f - 46f * slide, y = h * 0.6f, wide = Mathf.Min(1120f, w * 0.8f);
            string title = f.Name.ToUpperInvariant();
            Color tint = MarkFusionRules.FamilyColor(f.Entry.Look);
            int size = 78;
            float need = UIKit.Measure(title, size, FontStyle.Bold).x;
            if (need > wide) size = Mathf.Max(40, Mathf.FloorToInt(size * wide / need));
            UIKit.Text(new Rect(x, y, wide, 92f), title, size, With(Cream, a), TextAnchor.LowerLeft, FontStyle.Bold);
            float grow = Mathf.SmoothStep(0f, 1f, (_age - RoarAt - 0.08f) / 0.45f);
            UIKit.Rect(new Rect(x + 3f, y + 98f, Mathf.Min(wide, need) * grow, 4f), With(tint, a));
            UIKit.Text(new Rect(x + 3f, y + 108f, wide, 40f), f.Line, 28, With(Color.Lerp(tint, Color.white, 0.65f), a * Mathf.Clamp01((_age - RoarAt - 0.25f) / 0.25f)), TextAnchor.UpperLeft);
            if (_age > BossShowRules.SkipAfter) UIKit.Text(new Rect(w - 460f, h - h * 0.115f, 420f, h * 0.115f), "Any button: skip", 20, new Color(1f, 1f, 1f, 0.6f * a), TextAnchor.MiddleRight);
        }

        // ================================================================== the boss bar

        /// <summary>The words at the right of a boss bar: while nothing hurts the boss they only name the phase.</summary>
        public static string Words(CharacterBase boss, string label)
        {
            Fight f = Instance != null ? Instance._fight : null;
            if (f == null || boss == null || f.Body != boss || !f.Shield) return label;
            return f.Phase <= 0 ? "PHASE 1 / 3" : f.Phase == 1 ? "PHASE 2 / 3" : "PHASE 3 / 3";
        }

        /// <summary>
        /// Adds the show's marks to a boss bar that is already drawn: bar is the filled strip, row the line with the name and
        /// label over it (no width when there is none), label the words at its right. False when this is not the boss
        /// being fought: the caller then draws its own marks.
        /// </summary>
        public static bool DrawBar(Rect bar, Rect row, CharacterBase boss, string label)
        {
            BossShow b = Instance;
            Fight f = b != null ? b._fight : null;
            if (f == null || boss == null || f.Body != boss || f.Health == null) return false;
            b.PaintBar(f, bar, row, label);
            return true;
        }

        private void PaintBar(Fight f, Rect bar, Rect row, string label)
        {
            float share = Mathf.Clamp01(f.Health.Health / Mathf.Max(1f, f.Health.MaxHealth)), beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
            string state = f.Shield ? "CANNOT BE HURT" : f.Stagger ? "STAGGERED" : f.Open ? "OPEN" : "";
            if (f.Shield) UIKit.Rect(new Rect(bar.x, bar.y, bar.width * share, bar.height), With(Pale, 0.8f));
            else if (f.Open)
            {
                UIKit.Rect(new Rect(bar.x, bar.y, bar.width * share, bar.height), Color.Lerp(new Color(1f, 0.7f, 0.15f), new Color(1f, 0.88f, 0.45f), beat));
                UIKit.Frame(new Rect(bar.x - 3f, bar.y - 3f, bar.width + 6f, bar.height + 6f), With(Gold, 0.55f + 0.45f * beat), 2f);
            }
            Notch(bar, f.Entry.Second, f.Phase == 0, f.Phase > 0);
            Notch(bar, f.Entry.Third, f.Phase == 1, f.Phase > 1);
            // On a bar without a name row the state stands in the bar itself.
            if (row.width < 1f)
            {
                if (state.Length > 0) UIKit.Text(new Rect(bar.x, bar.y - 3f, bar.width, bar.height + 6f), state, 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                return;
            }
            if (string.IsNullOrEmpty(label))
            {
                label = f.Phase <= 0 ? "PHASE 1 / 3" : f.Phase == 1 ? "PHASE 2 / 3" : "PHASE 3 / 3";
                UIKit.Text(row, label, 18, new Color(1f, 0.75f, 0.45f), TextAnchor.LowerRight, FontStyle.Bold);
            }
            WarFamily family;
            bool hasFamily = MarkFusionRules.FamilyOf(f.Entry.Weak, out family);
            string word = state.Length > 0 ? state : f.Weak;
            int size = state.Length > 0 ? 20 : 17;
            Color color = f.Shield ? Pale : state.Length > 0 ? Color.Lerp(Gold, Color.white, 0.5f * beat) : hasFamily ? Color.Lerp(MarkFusionRules.FamilyColor(family), Color.white, 0.35f) : new Color(1f, 0.86f, 0.6f);
            string shown = f.Under != null || string.IsNullOrEmpty(f.Body.DisplayName) ? f.Name : f.Body.DisplayName;
            float left = row.x + UIKit.Measure(shown, 24, FontStyle.Bold).x + 22f, right = row.xMax - UIKit.Measure(label, 18, FontStyle.Bold).x - 16f;
            float need = UIKit.Measure(word, size, FontStyle.Bold).x, gem = state.Length == 0 && hasFamily ? 20f : 0f;
            if (right - left >= need + gem)
            {
                float x = Mathf.Clamp(row.center.x - (need + gem) * 0.5f, left, right - need - gem);
                if (gem > 0f) Gem(new Vector2(x + 7f, row.yMax - 12f), 9f, MarkFusionRules.FamilyColor(family));
                UIKit.Text(new Rect(x + gem, row.y, need + 6f, row.height), word, size, color, TextAnchor.LowerLeft, FontStyle.Bold);
                return;
            }
            // No room between name and label: the state goes into the bar, the weak family stays as a gem behind the name.
            if (state.Length > 0) UIKit.Text(new Rect(bar.x, bar.y - 3f, bar.width, bar.height + 6f), state, 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            else if (hasFamily && right - left > 14f) Gem(new Vector2(left, row.yMax - 12f), 9f, MarkFusionRules.FamilyColor(family));
        }

        private static void Notch(Rect bar, float share, bool next, bool passed)
        {
            float x = bar.x + bar.width * share;
            if (next)
            {
                UIKit.Rect(new Rect(x - 2.5f, bar.y - 3f, 5f, bar.height + 6f), new Color(0f, 0f, 0f, 0.8f));
                UIKit.Rect(new Rect(x - 1.5f, bar.y - 3f, 3f, bar.height + 6f), Gold);
            }
            else UIKit.Rect(new Rect(x - 1f, bar.y, 2f, bar.height), new Color(1f, 1f, 1f, passed ? 0.22f : 0.55f));
        }

        private static void Gem(Vector2 at, float size, Color c)
        {
            Matrix4x4 m = GUI.matrix;
            UIKit.RotateAround(at, 45f);
            UIKit.Rect(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), c);
            UIKit.Rect(new Rect(at.x - size * 0.2f, at.y - size * 0.2f, size * 0.4f, size * 0.4f), new Color(1f, 1f, 1f, 0.8f));
            GUI.matrix = m;
        }
    }
}
