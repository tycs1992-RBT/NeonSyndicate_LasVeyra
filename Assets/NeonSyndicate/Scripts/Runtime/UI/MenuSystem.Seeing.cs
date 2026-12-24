using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Settings: the page "Colours and hits" (colours of enemies, friends and loot, hit numbers, red screen when hit), each
    /// with a sample beside it, and the row for the strength of the aim help.
    /// </summary>
    public sealed partial class MenuSystem
    {
        /// <summary>The number of the page "Colours and hits" in the settings.</summary>
        internal const int SeeingPage = 3;

        private static readonly AimHelpLevel[] AimSteps = { AimHelpLevel.Off, AimHelpLevel.Light, AimHelpLevel.Normal, AimHelpLevel.Strong };

        /// <summary>Opens the pause menu on a page of the settings, 0 to 3.</summary>
        internal bool OpenSettings(int page)
        {
            _settingsPage = Mathf.Clamp(page, 0, SeeingPage);
            return OpenPage("SETTINGS");
        }

        private static void DrawAimHelpRow(float x, float y, float lw)
        {
            UIKit.Text(new Rect(x, y + 6f, lw, 30f), "Aim help (controller)", 22, Color.white, TextAnchor.UpperLeft);
            for (int i = 0; i < AimSteps.Length; i++)
                if (UIKit.Button(new Rect(x + lw + i * 150f, y, 140f, 40f), AimHelpRules.Word(AimSteps[i]), Settings.AimHelp == AimSteps[i], 20)) Settings.SetAimHelp(AimSteps[i]);
        }

        private void DrawSeeing(Rect r, float x, float y)
        {
            const float lw = 300f;
            float sw = Mathf.Min(420f, r.width - lw - 260f);
            UIKit.Text(new Rect(x, y + 6f, lw, 30f), "Colours of marks", 22, Color.white, TextAnchor.UpperLeft);
            if (UIKit.Button(new Rect(x + lw, y, 180f, 40f), "Standard", !MarkColors.On, 20)) Settings.SetMarkColors(MarkColorSet.Standard);
            if (UIKit.Button(new Rect(x + lw + 190f, y, 220f, 40f), "High contrast", MarkColors.On, 20)) Settings.SetMarkColors(MarkColorSet.HighContrast);
            y += 50f;
            float step = Mathf.Min(120f, (r.width - 80f) / 10f);
            Sample(x, y, step, "Enemy", MarkColors.Dot(BlipKind.Enemy, "", new Color(1f, 0.2f, 0.2f)));
            Sample(x + step, y, step, "Boss", MarkColors.Dot(BlipKind.Enemy, "B", new Color(1f, 0.5f, 0.1f)));
            Sample(x + step * 2f, y, step, "Friend", MarkColors.Dot(BlipKind.Ally, "", new Color(0.35f, 0.75f, 1f)));
            Sample(x + step * 3f, y, step, "Wardens", MarkColors.Dot(BlipKind.Police, "", new Color(0.3f, 0.5f, 1f)));
            for (int i = 0; i < 6; i++) Sample(x + step * (4f + i), y, step, GearSystem.RarityName((Rarity)i), GearSystem.RarityColor((Rarity)i));
            y += 48f;
            UIKit.Text(new Rect(x, y, r.width - 80f, 26f), "High contrast: orange enemies, yellow bosses, blue friends. Made for eyes that mix up red and green.", 18, new Color(0.8f, 0.85f, 0.9f), TextAnchor.UpperLeft);
            y += 42f;
            UIKit.Text(new Rect(x, y + 6f, lw, 30f), "Hit numbers", 22, Color.white, TextAnchor.UpperLeft);
            Settings.DamageNumbers = Toggle(new Rect(x + lw, y, 180f, 40f), "Numbers", Settings.DamageNumbers);
            if (Settings.DamageNumbers)
                UIKit.Text(new Rect(x + lw + sw + 90f, y, 130f, 90f), "248", SeeingRules.NumberSize(35, Settings.HitNumberSize), DamageNumbers.CritColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            y += 50f;
            Settings.HitNumberSize = SettingSlider(ref y, x, lw, sw, "Hit number size", Settings.HitNumberSize, SeeingRules.SmallestNumber, SeeingRules.LargestNumber, Mathf.RoundToInt(Settings.HitNumberSize * 100f) + "%");
            y += 12f;
            UIKit.Text(new Rect(x, y + 6f, lw, 30f), "Red screen when hit", 22, Color.white, TextAnchor.UpperLeft);
            for (int i = 0; i < 3; i++)
            {
                HitRedLevel level = (HitRedLevel)i;
                if (UIKit.Button(new Rect(x + lw + i * 150f, y, 140f, 40f), SeeingRules.RedName(level), Settings.HitRed == level, 20)) Settings.HitRed = level;
            }
            Rect small = new Rect(x + lw + 470f, y, 160f, 90f);
            GUI.BeginGroup(small);
            UIKit.Rect(new Rect(0f, 0f, small.width, small.height), new Color(0.35f, 0.4f, 0.5f));
            Hud.DrawRed(new Rect(0f, 0f, small.width, small.height), SeeingRules.RedAlpha(Settings.HitRed, 1f, 0f));
            GUI.EndGroup();
            UIKit.Text(new Rect(x, y + 52f, lw + 440f, 26f), "The small picture shows the hardest hit.", 18, new Color(0.8f, 0.85f, 0.9f), TextAnchor.UpperLeft);
        }

        private static void Sample(float x, float y, float step, string label, Color c)
        {
            UIKit.Rect(new Rect(x, y, step - 8f, 16f), c);
            UIKit.Text(new Rect(x, y + 18f, step - 8f, 22f), label, 16, Color.white, TextAnchor.UpperLeft);
        }
    }
}
