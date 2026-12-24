using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a battle moment does to the whole picture: one flash in two colours (counted by ScreenFlashes, never more than
    /// three in ten seconds), a light of a family on the edge of the screen, and the cold dim edge of a Slip. All of it is
    /// drawn by the HUD overlay "battle flash" and runs on real time, so a pause of the fight does not hold it.
    /// </summary>
    public static partial class BattleFx
    {
        private const string FlashKey = "battle flash";

        private static Texture2D _ramp;
        private static bool _flashHooked;
        private static Color _flashA, _flashB, _edge;
        private static float _flashAt = -9f, _flashFor, _edgeAt = -9f, _edgeFor, _edgeShare, _dimAt = -9f, _dimFor, _dimShare;

        private static void ResetFlash()
        {
            if (_ramp != null) Object.Destroy(_ramp);
            _ramp = null;
            _flashHooked = false;
            _flashAt = -9f;
            _edgeAt = -9f;
            _dimAt = -9f;
            _flashFor = 0f;
            _edgeFor = 0f;
            _dimFor = 0f;
        }

        private static void HookFlash()
        {
            if (_flashHooked) return;
            _flashHooked = true;
            HudOverlays.Register(FlashKey, DrawFlash);
        }

        /// <summary>
        /// Asks for one flash of the whole screen that runs from colour a on the left to colour b on the right. True when it
        /// is shown in full. With reduced effects, or when three flashes already came in the last ten seconds, it is only a
        /// light on the edge of the screen and the answer is false.
        /// </summary>
        public static bool ScreenFlash(Color a, Color b, float seconds)
        {
            if (seconds <= 0f) return false;
            HookFlash();
            bool calm = Calm;
            bool full = FlashRules.Full(calm, !calm && ScreenFlashes.Ask());
            if (!full)
            {
                ScreenVignette(Color.Lerp(a, b, 0.5f), FlashRules.Vignette(calm), Mathf.Max(0.25f, seconds * 2.5f));
                return false;
            }
            _flashA = a;
            _flashB = b;
            _flashAt = Time.unscaledTime;
            _flashFor = seconds;
            return true;
        }

        /// <summary>A light of this colour on the edge of the screen; the middle stays clear. Share 0.2 is the light of a Catch.</summary>
        public static void ScreenVignette(Color c, float share, float seconds)
        {
            if (seconds <= 0f || share <= 0f) return;
            HookFlash();
            _edge = c;
            _edgeShare = share;
            _edgeAt = Time.unscaledTime;
            _edgeFor = seconds;
        }

        /// <summary>The cold of a Slip: the edge of the picture loses this share of its colour for these seconds.</summary>
        public static void ScreenDim(float share, float seconds)
        {
            if (seconds <= 0f || share <= 0f) return;
            HookFlash();
            _dimShare = Mathf.Clamp01(share);
            _dimAt = Time.unscaledTime;
            _dimFor = seconds;
        }

        /// <summary>The counter of a Slip landed: the colour of the world snaps back at once, with one thin white blink on the edge.</summary>
        public static void SlipEnd()
        {
            SlipGreyEnd();
            if (Time.unscaledTime - _dimAt >= _dimFor) return;
            _dimFor = 0f;
            ScreenVignette(Color.white, 0.12f, 0.1f);
        }

        /// <summary>A strip that is clear on the left and full on the right, to lay one colour over the other.</summary>
        private static Texture2D Ramp
        {
            get
            {
                if (_ramp == null)
                {
                    const int n = 64;
                    _ramp = new Texture2D(n, 1, TextureFormat.RGBA32, false, true) { name = "Battle flash ramp", wrapMode = TextureWrapMode.Clamp };
                    Color32[] px = new Color32[n];
                    for (int i = 0; i < n; i++)
                    {
                        float u = i / (float)(n - 1), s = u * u * (3f - 2f * u);
                        px[i] = new Color32(255, 255, 255, (byte)(s * 255f));
                    }
                    _ramp.SetPixels32(px);
                    _ramp.Apply(false, true);
                }
                return _ramp;
            }
        }

        /// <summary>Rises in the first tenth, holds, and leaves in the last four tenths.</summary>
        private static float EdgeFade(float age, float seconds)
        {
            if (seconds <= 0f || age < 0f || age >= seconds) return 0f;
            float u = age / seconds;
            return u < 0.1f ? u / 0.1f : u > 0.6f ? (1f - u) / 0.4f : 1f;
        }

        private static void DrawFlash(float w, float h)
        {
            float now = Time.unscaledTime;
            float dim = EdgeFade(now - _dimAt, _dimFor) * _dimShare;
            float edge = EdgeFade(now - _edgeAt, _edgeFor) * FlashRules.VignetteAlpha(_edgeShare);
            float flash = FlashRules.Alpha(now - _flashAt, _flashFor) * FlashRules.FullShare;
            if (dim <= 0.004f && edge <= 0.004f && flash <= 0.004f) return;
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            Rect all = new Rect(0f, 0f, w, h);
            Color old = GUI.color;
            if (dim > 0.004f)
            {
                GUI.color = new Color(0.03f, 0.06f, 0.11f, dim);
                GUI.DrawTexture(all, UIKit.Vignette);
                GUI.color = new Color(0.62f, 0.76f, 0.90f, dim * 0.14f);
                GUI.DrawTexture(all, UIKit.White);
            }
            if (edge > 0.004f)
            {
                GUI.color = new Color(_edge.r, _edge.g, _edge.b, edge);
                GUI.DrawTexture(all, UIKit.Vignette);
            }
            if (flash > 0.004f)
            {
                GUI.color = new Color(_flashA.r, _flashA.g, _flashA.b, flash);
                GUI.DrawTextureWithTexCoords(all, Ramp, new Rect(1f, 0f, -1f, 1f));
                GUI.color = new Color(_flashB.r, _flashB.g, _flashB.b, flash);
                GUI.DrawTexture(all, Ramp);
            }
            GUI.color = old;
        }
    }
}
