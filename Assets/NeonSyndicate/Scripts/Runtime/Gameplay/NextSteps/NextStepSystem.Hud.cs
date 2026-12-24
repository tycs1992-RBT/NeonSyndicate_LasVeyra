using UnityEngine;

namespace NeonSyndicate
{
    // What NEXT draws while the game runs: the quiet line, the card of a new area and the card after the story.
    public sealed partial class NextStepSystem
    {
        private const float CardWide = 430f, CardTall = 138f, CityRow = 68f;
        private static readonly Color Soft = new Color(0.86f, 0.89f, 0.94f), Warm = new Color(1f, 0.86f, 0.42f), Pale = new Color(0.75f, 0.62f, 1f), Night = new Color(0.02f, 0.03f, 0.05f);

        private AreaCard _card;
        private float _cardAge = -1f, _cardWaits, _cityAge = -1f, _lineAge, _lineWaits;
        private bool _cityShown, _lineForced, _cardForced;
        private string _line = "";

        /// <summary>Puts the card of an area up as soon as its place at the right is free.</summary>
        internal void OpenCard(AreaCard card)
        {
            _card = card;
            _cardAge = -1f;
            _cardWaits = 0f;
        }

        private void CloseCards()
        {
            _card = null;
            _cityAge = -1f;
            _line = "";
            _lineForced = _cardForced = false;
        }

        private static bool Painting { get { return Event.current != null && Event.current.type == EventType.Repaint; } }
        private static float Frame { get { return Mathf.Min(Time.unscaledDeltaTime, 0.1f); } }

        private static Color See(Color c, float a) { return new Color(c.r, c.g, c.b, c.a * a); }

        /// <summary>How visible a card at the right is. runs: it has the place now and this is a painting pass, so its time goes on.</summary>
        private static float Seen(out bool runs)
        {
            float moved = 0f;
            float a = CalmHud.CardAlpha(ref moved);
            runs = Painting && moved <= 0f;
            return a;
        }

        private static float Ease(float age, float all) { return Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01((all - age) / 0.35f); }

        // ------------------------------------------------------------------ the quiet line

        private void DrawLine(float w, float h)
        {
            if (_line.Length == 0) return;
            if (Painting)
            {
                // It begins when nothing else is said at the top, and it goes at once when something happens.
                bool free = _lineForced || (Quiet() && CalmHud.LandMay);
                if (_lineAge <= 0f && !free)
                {
                    _lineWaits += Frame;
                    if (_lineWaits > 20f) _line = "";
                    return;
                }
                _lineAge += Frame;
                if (!free) _lineAge = Mathf.Max(_lineAge, LineSeconds - 0.35f);
            }
            if (_lineAge <= 0f) return;
            if (_lineAge >= LineSeconds)
            {
                _line = "";
                _lineForced = false;
                return;
            }
            UIKit.Text(new Rect(w * 0.5f - 260f, 160f, 520f, 30f), _line, 21, See(Color.white, 0.92f * Ease(_lineAge, LineSeconds)), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // ------------------------------------------------------------------ the cards

        private void DrawCards(float w, float h)
        {
            if (_cityAge >= 0f) { DrawCity(w, h); return; }
            if (_card == null) return;
            bool runs;
            float seen = Seen(out runs);
            if (_cardAge < 0f)
            {
                if (!runs || (!_cardForced && !Quiet())) return;
                _cardAge = 0f;
                if (!_cardForced) Tell(_card.Key);
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.Notify, 0.3f);
            }
            else if (runs) _cardAge += Frame;
            if (_cardAge >= NewPlayerGateRules.CardSeconds)
            {
                _card = null;
                _cardForced = false;
                return;
            }
            float a = Ease(_cardAge, NewPlayerGateRules.CardSeconds) * seen;
            Rect r = new Rect(w - 40f - CardWide + (1f - Mathf.Clamp01(_cardAge / 0.25f)) * 40f, CalmHud.CardTop(h), CardWide, CardTall);
            float x = r.x + 18f, wide = r.width - 28f;
            UIKit.Rect(r, See(Night, 0.84f * a));
            UIKit.Rect(new Rect(r.x, r.y, 4f, r.height), See(Violet, a));
            UIKit.Text(new Rect(x, r.y + 8f, wide, 20f), _card.Head, 15, See(Pale, a), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, r.y + 26f, wide, 30f), _card.Title, 23, See(Color.white, a), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, r.y + 58f, wide, 40f), _card.Text, 16, See(Soft, a), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            UIKit.Text(new Rect(x, r.y + 106f, wide, 22f), _card.Where, 16, See(Warm, a), TextAnchor.UpperLeft, FontStyle.Bold);
        }

        /// <summary>After the story: the three best things that are left, and where the rest is.</summary>
        private void DrawCity(float w, float h)
        {
            bool runs;
            float seen = Seen(out runs);
            if (runs) _cityAge += Frame;
            if (_cityAge >= CitySeconds)
            {
                _cityAge = -1f;
                return;
            }
            int rows = Mathf.Min(_steps.Count, NextStepRules.Cards);
            float a = Ease(_cityAge, CitySeconds) * seen;
            Rect r = new Rect(w - 40f - CardWide + (1f - Mathf.Clamp01(_cityAge / 0.25f)) * 40f, h * 0.29f, CardWide, 106f + Mathf.Max(1, rows) * CityRow);
            float x = r.x + 20f, wide = r.width - 32f, y = r.y + 72f;
            UIKit.Rect(r, See(Night, 0.86f * a));
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), See(UIKit.Gold, a));
            UIKit.Text(new Rect(x, r.y + 10f, wide, 32f), "THE CITY IS YOURS", 25, See(UIKit.Gold, a), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, r.y + 42f, wide, 24f), "The story is told, and all of it stays open:", 16, See(Soft, 0.85f * a), TextAnchor.UpperLeft);
            for (int i = 0; i < rows; i++, y += CityRow)
            {
                UIKit.Text(new Rect(x, y, wide, 24f), _steps[i].Title, 19, See(UIKit.Cyan, a), TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Text(new Rect(x, y + 23f, wide, 42f), _steps[i].Why, 15, See(Soft, a), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            }
            if (rows == 0) UIKit.Text(new Rect(x, y, wide, 60f), "You have seen everything there is. Thank you for playing.", 17, See(Soft, a), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            UIKit.Text(new Rect(x, r.yMax - 30f, wide, 24f), "Pause, NEXT shows the way (" + NextAreas.Percent(_facts) + " percent done).", 15, See(Warm, a), TextAnchor.UpperLeft, FontStyle.Bold);
        }
    }
}
