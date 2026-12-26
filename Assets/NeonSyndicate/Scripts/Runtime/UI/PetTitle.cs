using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The great words when a pet has grown up and when it is unleashed: a title in large letters, a line of light in the
    /// colour of its heart and a smaller line under it. It always stands on the left: in the rite low between two dark bars, as
    /// in the entrance of a boss, in a fight beside him, so it covers neither him nor the head of the great beast. The object
    /// sleeps while nothing is shown.
    /// </summary>
    public sealed class PetTitle : MonoBehaviour
    {
        private const float BarShare = 0.10f;

        private static PetTitle _me;

        private string _title = "", _line = "";
        private Color _ink = Color.white;
        private float _from, _for, _barFrom, _barTo;
        private bool _scene, _bars;

        public static void ResetStatics() { _me = null; }

        /// <summary>Shows the title for some seconds, on the left: low in a scene, half way up in a fight.</summary>
        public static void Show(string title, string line, Color ink, float seconds, bool scene)
        {
            PetTitle m = Me;
            m._title = (title ?? "").ToUpperInvariant();
            m._line = line ?? "";
            m._ink = ink;
            m._from = Time.time;
            m._for = Mathf.Max(0.5f, seconds);
            m._scene = scene;
            m.enabled = true;
        }

        /// <summary>The two dark bars of a scene come in or go out.</summary>
        public static void Bars(bool on)
        {
            if (!on && _me == null) return;
            PetTitle m = Me;
            if (m._bars == on) return;
            m._bars = on;
            if (on) m._barFrom = Time.time;
            else m._barTo = Time.time;
            m.enabled = true;
        }

        /// <summary>True while the great words stand on the screen: the small banner of the HUD waits for them.</summary>
        public static bool Up { get { return _me != null && _me.enabled && Time.time < _me._from + _me._for; } }

        /// <summary>Takes title and bars away at once.</summary>
        public static void Hide()
        {
            if (_me == null) return;
            _me._for = 0f;
            _me._bars = false;
            _me._barTo = -9f;
            _me.enabled = false;
        }

        private static PetTitle Me
        {
            get
            {
                if (_me != null) return _me;
                _me = new GameObject("Pet title").AddComponent<PetTitle>();
                _me.useGUILayout = false;
                _me._barTo = -9f;
                return _me;
            }
        }

        private float BarNow
        {
            get { return _bars ? Mathf.Clamp01((Time.time - _barFrom) / 0.35f) : 1f - Mathf.Clamp01((Time.time - _barTo) / 0.35f); }
        }

        private void Update()
        {
            if (!_bars && Time.time > _from + _for && Time.time > _barTo + 0.4f) enabled = false;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || GameTime.Paused || (Game.State != GameState.Playing && Game.State != GameState.Paused)) return;
            GUI.depth = 20;
            UIKit.BeginScaledMenu();
            float w = UIKit.Width, h = UIKit.Height, bar = h * BarShare * BarNow;
            if (bar > 0.5f)
            {
                Color black = new Color(0f, 0f, 0f, 0.96f);
                UIKit.Rect(new Rect(0f, 0f, w, bar), black);
                UIKit.Rect(new Rect(0f, h - bar, w, bar), black);
            }
            float age = Time.time - _from, a = BossShowRules.Fade(age, _for, 0.16f, 0.35f);
            if (a <= 0f || _title.Length == 0) return;
            float wide = _scene ? Mathf.Min(1180f, w * 0.8f) : w * 0.36f, slide = 1f - Mathf.Clamp01(age / 0.3f);
            slide *= slide;
            int size = _scene ? 76 : 84;
            float need = UIKit.Measure(_title, size, FontStyle.Bold).x;
            if (need > wide)
            {
                size = Mathf.Max(34, Mathf.FloorToInt(size * wide / need));
                need = wide;
            }
            float x = w * 0.06f - 46f * slide, y = _scene ? h * 0.742f : h * 0.45f;
            float grow = Mathf.SmoothStep(0f, 1f, (age - 0.08f) / 0.45f), line = need * grow;
            Color pale = Color.Lerp(_ink, Color.white, 0.62f);
            UIKit.Text(new Rect(x, y, wide, 92f), _title, size, new Color(1f, 0.97f, 0.90f, a), TextAnchor.LowerLeft, FontStyle.Bold);
            UIKit.Rect(new Rect(x + 3f, y + 98f, _scene ? line : Mathf.Max(line, 380f * grow), 4f), new Color(_ink.r, _ink.g, _ink.b, a));
            UIKit.Text(new Rect(x + 3f, y + 108f, wide, 40f), _line, 28, new Color(pale.r, pale.g, pale.b, a * Mathf.Clamp01((age - 0.25f) / 0.25f)), TextAnchor.UpperLeft, FontStyle.Bold);
        }
    }
}
