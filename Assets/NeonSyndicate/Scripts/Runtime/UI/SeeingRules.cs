using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The colours of enemies, friends and loot marks.</summary>
    public enum MarkColorSet { Standard = 0, HighContrast = 1 }

    /// <summary>How red the screen gets when Malik is hit.</summary>
    public enum HitRedLevel { Little = 0, Medium = 1, Full = 2 }

    /// <summary>
    /// The colours of the high contrast set. They differ in lightness and between orange and blue, never only between red
    /// and green, so they stay apart with red or green weakness (a test looks at them through both). With the standard set
    /// every colour stays the one the caller had.
    /// </summary>
    public static class MarkColors
    {
        public static readonly Color EnemyMark = new Color(1f, 0.36f, 0f);
        public static readonly Color BossMark = new Color(1f, 0.95f, 0.4f);
        public static readonly Color FriendMark = new Color(0.35f, 0.8f, 1f);
        public static readonly Color PoliceMark = new Color(0.2f, 0.35f, 1f);

        private static readonly Color[] LootMarks =
        {
            new Color(0.56f, 0.56f, 0.6f), new Color(1f, 1f, 1f), new Color(0.35f, 0.82f, 1f),
            new Color(0.47f, 0.43f, 1f), new Color(1f, 0.48f, 0f), new Color(1f, 0.95f, 0.35f)
        };

        /// <summary>True while the high contrast set is chosen.</summary>
        public static bool On { get { return Settings.MarkSet == MarkColorSet.HighContrast; } }

        /// <summary>An enemy: its bar, the crosshair on it, the arrow of a hit.</summary>
        public static Color Enemy(Color usual) { return On ? Seen(EnemyMark, usual) : usual; }

        /// <summary>A boss, a champion or a captain.</summary>
        public static Color Boss(Color usual) { return On ? Seen(BossMark, usual) : usual; }

        /// <summary>A friend, or somebody who is no enemy.</summary>
        public static Color Friend(Color usual) { return On ? Seen(FriendMark, usual) : usual; }

        /// <summary>The loot colour of a rarity in the high contrast set.</summary>
        public static Color Loot(Rarity r) { return LootMarks[Mathf.Clamp((int)r, 0, LootMarks.Length - 1)]; }

        /// <summary>The mark of a chest in the high contrast set: white, orange when it is locked, yellow for a vault.</summary>
        public static Color Chest(LootChestKind k)
        {
            return Loot(k == LootChestKind.Vault ? Rarity.Mythic : k == LootChestKind.Sealed ? Rarity.Legendary : Rarity.Uncommon);
        }

        /// <summary>The colour of a dot on the small map. Enemies with a letter are bosses, champions and captains.</summary>
        public static Color Dot(BlipKind kind, string letter, Color usual)
        {
            if (!On) return usual;
            switch (kind)
            {
                case BlipKind.Enemy: return string.IsNullOrEmpty(letter) ? EnemyMark : BossMark;
                case BlipKind.Ally: return FriendMark;
                case BlipKind.Police: return PoliceMark;
                default: return usual;
            }
        }

        private static Color Seen(Color c, Color usual) { return new Color(c.r, c.g, c.b, usual.a); }
    }

    /// <summary>The numbers behind the page "Colours and hits" (engine-free, tested offline).</summary>
    public static class SeeingRules
    {
        public const float SmallestNumber = 0.7f, LargestNumber = 1.8f;

        /// <summary>A saved or broken number as a size of the hit numbers.</summary>
        public static float NumberScale(float saved)
        {
            return saved > 0f ? Mathf.Clamp(saved, SmallestNumber, LargestNumber) : 1f;
        }

        /// <summary>The letter size of a hit number.</summary>
        public static int NumberSize(int usual, float scale) { return Mathf.Max(8, Mathf.RoundToInt(usual * NumberScale(scale))); }

        /// <summary>At most three full red pictures in so many seconds; every hit after that only gets this share of it.</summary>
        public const float RedWindow = 10f, SmallRed = 0.22f;

        /// <summary>How strong the red picture is. hit is the fresh hit and low the missing health, both 0 to 1.</summary>
        public static float RedAlpha(HitRedLevel level, float hit, float low)
        {
            float full = Mathf.Max(Mathf.Clamp01(hit) * 0.8f, Mathf.Max(0f, low) * 0.7f);
            switch (level)
            {
                case HitRedLevel.Little: return Mathf.Min(full * 0.35f, 0.20f);
                case HitRedLevel.Medium: return Mathf.Min(full * 0.6f, 0.36f);
                default: return full;
            }
        }

        /// <summary>Times the size of the red picture: a larger one leaves the middle of the screen free, only the rim is red.</summary>
        public static float RedSpread(HitRedLevel level) { return level == HitRedLevel.Little ? 1.5f : level == HitRedLevel.Medium ? 1.35f : 1f; }

        /// <summary>The word on the button.</summary>
        public static string RedName(HitRedLevel level) { return level == HitRedLevel.Little ? "A little" : level == HitRedLevel.Medium ? "Medium" : "Full"; }
    }
}
