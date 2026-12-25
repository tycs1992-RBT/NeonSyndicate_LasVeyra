using UnityEngine;

namespace NeonSyndicate
{
    public static partial class HandFx
    {
        /// <summary>
        /// Shows the picture of one hand move in front of him, with nothing behind it (for captures): 1 to 10 are the ten moves,
        /// 11 the end of the fist chain, 13 the gathering light of the charged fist. Family 0 to 3, rarity 0 to 5, crowd as in a breach.
        /// </summary>
        public static bool DebugShow(int move, int family, int rarity, bool crowd)
        {
            HandTone tone = new HandTone((WarFamily)Mathf.Clamp(family, 0, 3), Mathf.Clamp(rarity, 0, 5), crowd);
            return DebugPalms(move, tone) || DebugFists(move, tone);
        }
    }
}
