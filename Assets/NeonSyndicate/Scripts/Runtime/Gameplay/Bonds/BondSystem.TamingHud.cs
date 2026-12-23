using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The picture of taming on the HUD: a small crystal heart over a wild one that can be tamed (it fills while the
    /// animal is hurt or calmed), and while it is being fed the ring, the growing crystal inside it, the three beats and
    /// one short line. Also the fitted lines of the companion card.
    /// </summary>
    public sealed partial class BondSystem
    {
        private const float TameRing = 170f;

        private Texture2D _heartIcon;
        private string _cardLineFrom, _cardLine = "", _cardRankFrom, _cardRankName, _cardRankLine = "";
        private int _cardLineFont = 14;

        private void DrawTaming(float w, float h)
        {
            PlayerController pl = Game.Player;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (pl == null || cam == null || pl.InVehicle) return;
            if (_heartIcon == null) _heartIcon = HeartIcon(48);
            Vector2 g;
            if (!_wildHeld)
            {
                for (int i = 0; i < _tameNear.Count; i++)
                {
                    Creature c = _tameNear[i];
                    if (c == null || c.IsDead || c.Health == null || !OnHud(cam, c.HeadPosition + Vector3.up * 0.55f, w, h, false, out g)) continue;
                    float share = c.Health.Health / Mathf.Max(1f, c.Health.MaxHealth);
                    float done = Mathf.Max(Mathf.InverseLerp(1f, TamingRules.KneelAt, share), c == _calmOne ? _calm : 0f);
                    Color ink = PetHeartRules.Ink(PetHeartRules.Natural(c.Species.Id));
                    Heart(g, 24f, new Color(0f, 0f, 0f, 0.55f), 1f);
                    Heart(g, 20f, new Color(ink.r, ink.g, ink.b, 0.35f), 1f);
                    Heart(g, 20f, ink, done);
                    if (c == _calmOne && !CombatDirector.InCombat) UIKit.Text(new Rect(g.x - 140f, g.y - 40f, 280f, 22f), _calm > 0.02f ? "stay low, it calms down" : "crouch to calm it", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                return;
            }
            if (_wild == null) return;
            WarFamily family = PetHeartRules.Natural(_wild.Species.Id);
            Color accent = PetHeartRules.Ink(family);
            if (!OnHud(cam, _wild.ChestPosition + Vector3.up * 0.25f, w, h, true, out g)) return;
            if (!_taming && !_tameDone)
            {
                Heart(g - new Vector2(0f, 86f), 40f, new Color(0f, 0f, 0f, 0.55f), 1f);
                float beat = ReducedEffectsH8S ? 1f : 1f + 0.12f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 6f));
                Heart(g - new Vector2(0f, 86f), 34f * beat, accent, 1f);
                DrawTameNote(g.x, g.y - 142f);
                return;
            }
            if (!_tameDone)
            {
                bool fits = _tame.Fits;
                Color ring = fits ? new Color(0.55f, 1f, 0.7f, 1f) : new Color(1f, 1f, 1f, 0.75f);
                Circle(g, TameRing * TamingRules.BandHigh, UIKit.Ring, ring);
                Circle(g, TameRing * TamingRules.BandLow, UIKit.Ring, new Color(ring.r, ring.g, ring.b, ring.a * 0.6f));
                if (_tame.Grow > 0.01f) Circle(g, TameRing * _tame.Grow, UIKit.Circle, fits ? new Color(0.55f, 1f, 0.7f, 0.45f) : new Color(accent.r, accent.g, accent.b, 0.40f));
            }
            for (int i = 0; i < TamingRules.Beats; i++)
            {
                Vector2 p = new Vector2(g.x + (i - (TamingRules.Beats - 1) * 0.5f) * 40f, g.y + TameRing * 0.5f + 26f);
                Heart(p, 32f, new Color(0f, 0f, 0f, 0.6f), 1f);
                Heart(p, 26f, i < _tame.Fed ? accent : new Color(1f, 1f, 1f, 0.28f), 1f);
            }
            if (_tameDone) return;
            string line = _tame.Fits ? "Let go now" : (_tame.Grow > 0.01f ? "Hold until it fits the ring" : _tameHold);
            UIKit.Text(new Rect(g.x - 300f, g.y + TameRing * 0.5f + 46f, 600f, 30f), line, 21, _tame.Fits ? new Color(0.7f, 1f, 0.8f) : Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            DrawTameNote(g.x, g.y - TameRing * 0.5f - 42f);
        }

        private void DrawTameNote(float x, float y)
        {
            float left = _tameNoteUntil - Time.unscaledTime;
            if (left <= 0f) return;
            Color c = _tameNoteGood ? new Color(0.75f, 1f, 0.85f) : new Color(1f, 0.8f, 0.55f);
            c.a = Mathf.Clamp01(left * 2.5f);
            UIKit.Text(new Rect(x - 320f, y, 640f, 32f), _tameNote, 22, c, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        /// <summary>A point of the world on the scaled HUD. keep holds it inside the picture.</summary>
        private static bool OnHud(Camera cam, Vector3 at, float w, float h, bool keep, out Vector2 g)
        {
            Vector3 sp = cam.WorldToScreenPoint(at);
            float k = UIKit.Scale;
            g = new Vector2(sp.x / k, (Screen.height - sp.y) / k);
            if (sp.z <= 0.1f) return false;
            if (keep)
            {
                g.x = Mathf.Clamp(g.x, 320f, w - 320f);
                g.y = Mathf.Clamp(g.y, 190f, h - 260f);
            }
            return g.x > 0f && g.x < w && g.y > 0f && g.y < h;
        }

        private static void Circle(Vector2 at, float size, Texture2D t, Color c) { UIKit.Tex(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), t, c); }

        /// <summary>The heart icon, filled from below up to `fill`.</summary>
        private void Heart(Vector2 at, float size, Color c, float fill)
        {
            fill = Mathf.Clamp01(fill);
            if (_heartIcon == null || fill <= 0.01f) return;
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(at.x - size * 0.5f, at.y + size * 0.5f - size * fill, size, size * fill), _heartIcon, new Rect(0f, 0f, 1f, fill));
            GUI.color = was;
        }

        private static Texture2D HeartIcon(int size)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Pet heart icon", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * TamingShapes.HeartCover((x + 0.5f) / size, (y + 0.5f) / size, 1f / size)));
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        // ------------------------------------------------------------------ the companion card

        /// <summary>The full reason why a companion does not follow right now, for the BONDS page ("" when it does).</summary>
        public string WhyNotFollowing(CompanionRecord c)
        {
            return c != null && c == Active && _body != null && c.State == (int)CompanionState.Following && !string.IsNullOrEmpty(_body.BlockReason) ? _body.BlockReason : "";
        }

        private string _tameHintText;
        private int _tameHintFor = -1;

        /// <summary>Which wild ones are still out there and how they are tamed, for the BONDS page ("" when he has both).</summary>
        public string TameHint()
        {
            int have = (HasKind(BondIds.NeonJackal) ? 1 : 0) + (HasKind(BondIds.VioletWyvern) ? 2 : 0);
            if (have != _tameHintFor || _tameHintText == null)
            {
                _tameHintFor = have;
                _tameHintText = WildPets.TameHint((have & 1) != 0, (have & 2) != 0);
            }
            return _tameHintText;
        }

        /// <summary>The line behind the mode chip, short enough for its place and in the size that fits.</summary>
        private string CardLine(float room)
        {
            if (ReferenceEquals(_cardLineFrom, _cardDetailH8S)) return _cardLine;
            _cardLineFrom = _cardDetailH8S;
            _cardLine = PetCardText.Short(_cardDetailH8S, Pad.Connected && Pad.LastUsed ? "hold " + Pad.Tag(PadButton.LB) + "+Down" : "hold N");
            _cardLineFont = _cardLine.Length == 0 ? 14 : PetCardText.Fit(UIKit.Measure(_cardLine, 14).x + 2f, room, 14, 11);
            return _cardLine;
        }

        /// <summary>Kind and rank beside the name: the kind is left out when the name needs the place.</summary>
        private string CardRank(CompanionRecord r, float room)
        {
            string name = NameOf(r);
            if (ReferenceEquals(_cardRankFrom, _cardRankH8S) && _cardRankName == name) return _cardRankLine;
            _cardRankFrom = _cardRankH8S;
            _cardRankName = name;
            float left = room - UIKit.Measure(name, 20, FontStyle.Bold).x - 10f;
            _cardRankLine = UIKit.Measure(_cardRankH8S, 14, FontStyle.Bold).x <= left ? _cardRankH8S : BondRules.RankName(r.Rank);
            return _cardRankLine;
        }
    }
}
