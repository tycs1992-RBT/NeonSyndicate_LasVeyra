using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the home base shows on the HUD: during a night one panel at the top with the wave, the ward, the gate and the
    /// turrets, the boss, and one line that says what to do; in the evening before, a slim line that calls him home; and
    /// at dawn the short report card. Drawn in the shared scaled space, like the war's own strip.
    /// </summary>
    public sealed partial class HearthSystem
    {
        private static readonly Color Dark = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color WardBlue = new Color(0.45f, 0.78f, 1f), WardRed = new Color(1f, 0.33f, 0.36f);

        /// <summary>The same strip the war uses: beside the minimap and left of the objective, or centred on narrow screens.</summary>
        internal static Rect Strip(float W, float H, float height)
        {
            float left = 812f, right = W - 452f, width = Mathf.Min(600f, right - left), down = WarStripShown ? 62f : 0f;
            if (width >= 380f) return new Rect(left + (right - left - width) * 0.5f, 16f + down, width, height);
            width = Mathf.Min(560f, W - 80f);
            return new Rect((W - width) * 0.5f, H * 0.18f + 124f + down, width, height);
        }

        private static bool WarStripShown
        {
            get
            {
                SiegeBook war = War;
                string id;
                float at;
                return war != null && (war.ActiveSiege != null || war.ActiveAttack != null || war.NextAttack(out id, out at));
            }
        }

        private void DrawHud(float W, float H)
        {
            if (_panel != null && _panel.IsOpen) return;
            DrawReport(W, H);
            DrawWorldLines(W, H);
            if (!_mine) return;
            if (_book.Stage == NightStage.Running && _fight != null) DrawNight(W, H);
            else if (_book.Stage == NightStage.Calling) DrawCall(W, H);
        }

        private void DrawCall(float W, float H)
        {
            Rect r = Strip(W, H, 42f);
            UIKit.Rect(r, UIKit.Panel);
            UIKit.Frame(r, new Color(Violet.r, Violet.g, Violet.b, 0.6f), 2f);
            string line = AtHome ? (Hour < ShatterNightRules.StartHour ? "The ward is tested at 21:00. Be ready." : "The night begins.")
                                 : "SHATTER NIGHT: be at Hearthspire before 23:30  (" + Mathf.RoundToInt(Distance) + " m)";
            UIKit.Text(new Rect(r.x + 12f, r.y, r.width - 24f, r.height), line, 19, AtHome ? Color.white : UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void DrawNight(float W, float H)
        {
            bool boss = _part == Part.Boss && _bossFoe != null && !_bossFoe.Gone;
            bool extras = _fight.GateMax > 0f || _fight.TurretMax > 0f;
            float h = 84f + (extras ? 24f : 0f) + (boss ? 30f : 0f) + 28f;
            Rect r = Strip(W, H, h);
            UIKit.Rect(r, UIKit.Panel);
            UIKit.Frame(r, new Color(Violet.r, Violet.g, Violet.b, 0.65f), 2f);
            float x = r.x + 14f, w = r.width - 28f, y = r.y + 6f;
            UIKit.Text(new Rect(x, y, w, 28f), "SHATTER NIGHT", 20, Violet, TextAnchor.MiddleLeft, FontStyle.Bold);
            string right = boss ? "BOSS" : _part == Part.Break ? (_wave < _fight.Waves ? "WAVE " + (_wave + 1) + " OF " + _fight.Waves + " IN " : _boss.Name.ToUpperInvariant() + " IN ") +
                                  Mathf.CeilToInt(Mathf.Max(0f, (_wave == 0 ? FirstBreak : ShatterNightRules.BreakSeconds) - _partTime))
                                : "WAVE " + (_wave + 1) + " OF " + _fight.Waves;
            UIKit.Text(new Rect(x, y, w, 28f), right, 19, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            y += 34f;
            float ward = _fight.WardShare;
            UIKit.Text(new Rect(x, y, 70f, 22f), "WARD", 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Bar(new Rect(x + 72f, y + 3f, w - 134f, 16f), ward, Color.Lerp(WardRed, WardBlue, Mathf.Clamp01((ward - 0.2f) / 0.5f)), Dark);
            UIKit.Text(new Rect(x, y, w, 22f), Mathf.CeilToInt(ward * 100f) + "%", 17, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            y += 28f;
            if (extras)
            {
                float bx = x;
                if (_fight.GateMax > 0f) bx = Small(bx, y, "GATE", _fight.GateShare, LookPower.Light("glass"));
                for (int i = 0; i < _turretPosts.Length; i++) if (_turretPosts[i] != null) bx = Small(bx, y, "TURRET", _fight.TurretShare(i), LookPower.Light("storm"));
                y += 24f;
            }
            if (boss)
            {
                CharacterHealth hp = _bossFoe.Body.Health;
                UIKit.Text(new Rect(x, y, w, 26f), _boss.Name.ToUpperInvariant(), 18, UIKit.Pink, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Bar(new Rect(x + 170f, y + 6f, w - 170f, 14f), hp.MaxHealth > 0f ? hp.Health / hp.MaxHealth : 0f, UIKit.Pink, Dark);
                BossShow.DrawBar(new Rect(x + 170f, y + 6f, w - 170f, 14f), new Rect(x, y, 0f, 0f), _bossFoe.Body, "");
                y += 30f;
            }
            string line;
            Color c = Color.white;
            if (_away > 1f)
            {
                line = "GO BACK TO THE YARD: " + Mathf.CeilToInt(ShatterNightRules.AwaySeconds - _away) + " s";
                c = UIKit.Gold;
            }
            else if (Time.time < _hintUntil) line = _hint;
            else if (_part == Part.Break) line = "A short breath. The ward mends.";
            else
            {
                int left = 0;
                for (int i = 0; i < _foes.Count; i++) if (!_foes[i].Gone) left++;
                line = left > 0 ? left + (left == 1 ? " attacker" : " attackers") + " in sight" : "More are coming";
                c = new Color(1f, 1f, 1f, 0.8f);
            }
            UIKit.Text(new Rect(x, y, w, 26f), line, 17, c, TextAnchor.MiddleLeft);
        }

        private static float Small(float x, float y, string label, float share, Color c)
        {
            bool up = share > 0f;
            UIKit.Text(new Rect(x, y, 74f, 20f), label, 14, up ? Color.white : new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (up) UIKit.Bar(new Rect(x + 66f, y + 5f, 92f, 10f), share, c, Dark);
            else UIKit.Text(new Rect(x + 66f, y, 92f, 20f), "down", 14, WardRed, TextAnchor.MiddleLeft, FontStyle.Bold);
            return x + 178f;
        }
    }
}
