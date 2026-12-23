using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Settings of the page "Colours and hits": the size of the hit numbers, the colours of enemies, friends and loot, and
    /// how red the screen gets when Malik is hit. Kept in PlayerPrefs with the other settings, never in a save.
    /// </summary>
    public static partial class Settings
    {
        /// <summary>Times the size of the floating hit numbers (0.7 to 1.8).</summary>
        public static float HitNumberSize = 1f;
        /// <summary>The colours of enemies, friends and loot marks.</summary>
        public static MarkColorSet MarkSet = MarkColorSet.Standard;
        /// <summary>How red the screen gets when Malik is hit. Full is the picture the game had before.</summary>
        public static HitRedLevel HitRed = HitRedLevel.Medium;

        /// <summary>Sets the strength of the aim help for the controller.</summary>
        public static void SetAimHelp(AimHelpLevel level)
        {
            AimHelp = level;
            AimAssist = level != AimHelpLevel.Off;
        }

        /// <summary>Sets the colours of enemies, friends and loot marks. Chests that already stand on the maps change at once.</summary>
        public static void SetMarkColors(MarkColorSet set)
        {
            MarkSet = set;
            if (Game.LootWorld != null) Game.LootWorld.RepaintMarks();
        }

        private static void LoadSeeing()
        {
            HitNumberSize = SeeingRules.NumberScale(PlayerPrefs.GetFloat(Prefix + "hit_number_size", 1f));
            MarkSet = PlayerPrefs.GetInt(Prefix + "mark_colors", 0) == 1 ? MarkColorSet.HighContrast : MarkColorSet.Standard;
            HitRed = (HitRedLevel)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "hit_red", (int)HitRedLevel.Medium), 0, 2);
        }

        private static void SaveSeeing()
        {
            HitNumberSize = SeeingRules.NumberScale(HitNumberSize);
            PlayerPrefs.SetFloat(Prefix + "hit_number_size", HitNumberSize);
            PlayerPrefs.SetInt(Prefix + "mark_colors", (int)MarkSet);
            PlayerPrefs.SetInt(Prefix + "hit_red", (int)HitRed);
        }
    }
}
