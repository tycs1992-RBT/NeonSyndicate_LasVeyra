using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Resonance bar on the calm screen: it hangs under the weapon card, and says something only when there is news.</summary>
    public sealed partial class CrystalCombat04F
    {
        private CalmWord _wordCharge;

        /// <summary>Draws the bar and gives back the height it used.</summary>
        internal float DrawCalmCharge(float x, float y, float width)
        {
            bool low = Charge < 4f, news = Time.unscaledTime - _messageAt < 4f && !string.IsNullOrEmpty(_last);
            float tall = CalmLayout.ResonanceHeight + (news ? 20f : 0f);
            UIKit.Rect(new Rect(x, y, width, tall), new Color(0.01f, 0.015f, 0.03f, 0.5f));
            UIKit.Text(new Rect(x + 10f, y + 2f, width - 20f, 22f), low ? "Resonance empty: use your blade" : "Resonance", 14, low ? UIKit.Gold : new Color(0.86f, 0.9f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Bold);
            int whole = Mathf.CeilToInt(Charge);
            if (_wordCharge.New(whole)) _wordCharge.Text = whole.ToString();
            if (!low) UIKit.Text(new Rect(x + 10f, y + 2f, width - 20f, 22f), _wordCharge.Text, 15, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Bar(new Rect(x + 10f, y + 26f, width - 20f, 5f), Charge / MaxCharge, UIKit.Cyan, new Color(1f, 1f, 1f, 0.14f));
            if (news) UIKit.Text(new Rect(x + 10f, y + 35f, width - 20f, 20f), _last, 13, Color.white, TextAnchor.MiddleLeft);
            return tall + 6f;
        }
    }
}
