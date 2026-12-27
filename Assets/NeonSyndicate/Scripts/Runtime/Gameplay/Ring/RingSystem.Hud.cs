using UnityEngine;

namespace NeonSyndicate
{
    // What the gameplay HUD shows during a bout: a small line at the top with count, time and answers, the lesson or the task
    // of a trial with its buttons, and the warning when he leaves the floor.
    public sealed partial class RingSystem
    {
        private void DrawHud(float W, float H)
        {
            if (!_fighting || (_panel != null && _panel.IsOpen)) return;
            if (_mode == RingMode.Endless)
            {
                // The breach draws its own counter at the top (HordeSystem.Hud); here only the way out is said.
                UIKit.Text(new Rect((W - 500f) * 0.5f, 98f, 500f, 22f), (PadInUse ? "Hold View" : "Backspace") + ": end the bout", 15, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
                OffFloor(W, H);
                return;
            }
            Color tint = CrystalUi.Family(_family);
            string line;
            if (_mode == RingMode.Trial)
            {
                int have, need;
                RingTrials.Progress(_trial, _tally, _total, out have, out need);
                line = _trial.Name.ToUpperInvariant() + "    " + have + " of " + need + "    " + RingRules.Clock(Mathf.Max(0.05f, _clock));
            }
            else if (_mode == RingMode.Rival) line = RivalTitle.ToUpperInvariant() + "    " + RingRules.Clock(Mathf.Max(0.05f, _clock));
            else if (_mode == RingMode.Hands) line = "HAND MOVES    " + _handsDone + " of " + HandsAll;
            else if (_mode == RingMode.First) line = "FIRST BOUT    lesson " + (_wave + 1) + " of " + RingRules.FirstBout.Length + "    " + RingRules.Clock(Mathf.Max(0.05f, _clock));
            else line = "PROVING RING    " + RingRules.TopLine(_tally.Fallen, _total, _clock, _tally.AnswersGiven);
            float tw = Mathf.Max(520f, UIKit.Measure(line, 22, FontStyle.Bold).x + 60f);
            Rect top = new Rect((W - tw) * 0.5f, 14f, tw, 40f);
            CrystalUi.Panel(top, tint, 0.85f);
            UIKit.Text(top, line, 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(top.x, top.yMax + 2f, top.width, 22f), (PadInUse ? "Hold View" : "Backspace") + (_mode == RingMode.First ? ": skip the first bout" : ": end the bout"), 15, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);

            if (_mode == RingMode.First && _lesson != null) Lesson(W, top.yMax + 30f, _lesson.Title, _lesson.Hint, PadInUse ? _lesson.Pad : _lesson.Keys, _lessonMet, tint);
            else if (_mode == RingMode.Trial && (_clock < 14f || RingTrials.Endless(_trial))) Lesson(W, top.yMax + 30f, null, _trial.Task, PadInUse ? _trial.Pad : _trial.Keys, false, tint);

            if (_mode == RingMode.Hands) DrawHands(W, top.yMax + 30f, tint);

            OffFloor(W, H);
        }

        /// <summary>The warning while he stands outside the floor.</summary>
        private void OffFloor(float W, float H)
        {
            if (_off <= 0.15f) return;
            int left = Mathf.Max(1, Mathf.CeilToInt(RingRules.AwaySeconds - _off));
            Rect warn = new Rect((W - 560f) * 0.5f, H * 0.36f, 560f, 56f);
            CrystalUi.Panel(warn, new Color(1f, 0.35f, 0.35f), 0.9f);
            UIKit.Text(warn, "Back to the floor, or the bout ends: " + left, 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        /// <summary>The big hint: one word, one plain sentence, the buttons.</summary>
        private void Lesson(float W, float y, string title, string hint, string buttons, bool met, Color tint)
        {
            float w = Mathf.Min(980f, W - 80f), x = (W - w) * 0.5f;
            float hintHigh = UIKit.TextHeight(hint, 24, w - 40f) + 6f, h = (title != null ? 58f : 10f) + hintHigh + 36f;
            // Once the lesson is learned the box fades, so the fight is free to see.
            float a = met ? Mathf.Clamp01(1f - (Time.time - _lessonMetAt - 1.5f)) : 1f;
            if (a <= 0.02f) return;
            Rect box = new Rect(x, y, w, h);
            CrystalUi.Panel(box, tint, 0.8f * a);
            float ty = y + 6f;
            if (title != null)
            {
                UIKit.Text(new Rect(x, ty, w, 52f), met ? title + ": GOOD" : title, 42, met ? new Color(UIKit.Health.r, UIKit.Health.g, UIKit.Health.b, a) : new Color(tint.r, tint.g, tint.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
                ty += 54f;
            }
            UIKit.Text(new Rect(x + 20f, ty, w - 40f, hintHigh), hint, 24, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            UIKit.Text(new Rect(x + 20f, ty + hintHigh, w - 40f, 30f), buttons, 22, new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
        }
    }
}
