using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The little a fight needs on screen: how many hits in a row and how long the count lasts, a thin mark on the enemy
    /// the next blow goes to, and the word with the button when an enemy can be finished or countered.
    /// </summary>
    public static class MeleeHud
    {
        private static float _shown;
        private static int _last;
        private static float _bump;
        private static string _word = "";
        private static Color _wordColor;
        private static float _wordAt = -10f;

        /// <summary>Shows the name of a special blow beside the hit counter for a moment, clear of the fighters.</summary>
        public static void Say(string word, Color c)
        {
            _word = word ?? "";
            _wordColor = c;
            _wordAt = Time.unscaledTime;
        }

        /// <summary>Called by GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            _shown = 0f;
            _last = 0;
            _bump = 0f;
            _word = "";
            _wordAt = -10f;
        }

        /// <summary>Adds the overlay to the HUD.</summary>
        public static void Register() { HudOverlays.Register("melee", Draw); }

        private static void Draw(float W, float H)
        {
            PlayerController p = Game.Player;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (p == null || cam == null || p.IsDead || p.InVehicle || p.Combat == null || Event.current.type != EventType.Repaint) return;
            Count(p.Combat, W, H);
            float age = Time.unscaledTime - _wordAt;
            if (age < 1.5f && _word.Length > 0)
            {
                float a = Mathf.Clamp01((1.5f - age) / 0.4f), pop = 1f + 0.35f * Mathf.Clamp01(1f - age / 0.12f);
                UIKit.Text(new Rect(W * 0.5f + 230f, H * 0.5f - 6f, 360f, 34f), _word, Mathf.RoundToInt(25f * pop), new Color(_wordColor.r, _wordColor.g, _wordColor.b, a), TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (p.Combat.Finishing) return;
            CharacterBase finish = p.Combat.FinishTarget;
            CharacterBase counter = finish == null ? p.Combat.CounterTarget : null;
            Vector2 g;
            if (finish != null && ToGui(cam, finish.ChestPosition, W, H, out g))
            {
                bool heavy = p.Weapons.Current.Fire == FireKind.Melee, hands = p.Combat.GauntletsOn;
                string key = Pad.LastUsed && Pad.Connected ? Pad.Tag(PadButton.North) + (heavy ? " or " + Pad.Tag(PadButton.RT) : "") : (heavy ? "E or hold click" : "E");
                // With the gauntlets the use button is the giant hand; a heavy hit still finishes.
                if (hands) Word(g, "GIANT HAND", Pad.LastUsed && Pad.Connected ? Pad.Tag(PadButton.North) : "E", UIKit.Gold);
                else Word(g, "FINISH", key, UIKit.Gold);
            }
            else if (counter != null && ToGui(cam, counter.ChestPosition, W, H, out g))
            {
                Word(g, "COUNTER", Pad.LastUsed && Pad.Connected ? Pad.Tag(PadButton.RB) : "Click", new Color(0.55f, 0.95f, 1f));
            }
            CharacterBase soft = p.Combat.SoftTarget;
            if (soft != null && soft != finish && soft != counter && ToGui(cam, soft.ChestPosition, W, H, out g)) Mark(g);
        }

        private static void Count(PlayerCombat c, float W, float H)
        {
            int n = c.Streak;
            _shown = Mathf.MoveTowards(_shown, n >= 3 ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (n > _last) _bump = 1f;
            _bump = Mathf.MoveTowards(_bump, 0f, Time.unscaledDeltaTime * 5f);
            if (n >= 3) _last = n;
            if (_shown <= 0.01f) { _last = 0; return; }
            float x = W * 0.5f + 230f, y = H * 0.5f - 70f;
            int size = 44 + Mathf.RoundToInt(_bump * 14f);
            Color col = Color.Lerp(new Color(1f, 1f, 1f), UIKit.Gold, Mathf.InverseLerp(3f, 20f, _last));
            col.a = _shown;
            UIKit.Text(new Rect(x, y - 10f, 170f, 60f), _last.ToString(), size, col, TextAnchor.MiddleLeft, FontStyle.Bold);
            float w = 26f * _last.ToString().Length + 18f;
            UIKit.Text(new Rect(x + w, y + 8f, 120f, 26f), "HITS", 18, new Color(col.r, col.g, col.b, 0.85f * _shown), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Bar(new Rect(x, y + 48f, 120f, 4f), c.StreakLeft, col, new Color(0f, 0f, 0f, 0.45f * _shown));
        }

        private static void Word(Vector2 g, string word, string key, Color c)
        {
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 9f);
            Rect r = new Rect(g.x - 96f, g.y + 18f, 192f, 46f);
            CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.6f), new Color(c.r, c.g, c.b, pulse));
            UIKit.Text(new Rect(r.x, r.y + 3f, r.width, 24f), word, 20, new Color(c.r, c.g, c.b, pulse), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(r.x, r.y + 24f, r.width, 20f), key, 15, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter);
        }

        /// <summary>Four short corners around the chest of the enemy the next blow goes to.</summary>
        private static void Mark(Vector2 g)
        {
            Color c = new Color(1f, 1f, 1f, 0.55f);
            const float s = 17f, l = 7f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f;
                float x = g.x + sx * s, y = g.y + sy * s;
                UIKit.Rect(new Rect(sx < 0f ? x : x - l, y - 1f, l, 2f), c);
                UIKit.Rect(new Rect(x - 1f, sy < 0f ? y : y - l, 2f, l), c);
            }
        }

        private static bool ToGui(Camera cam, Vector3 world, float W, float H, out Vector2 gui)
        {
            gui = Vector2.zero;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0.1f) return false;
            float s = UIKit.Scale;
            gui = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
            return gui.x > 0f && gui.x < W && gui.y > 0f && gui.y < H;
        }
    }
}
