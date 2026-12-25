using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The lines of the Proving Ring on the pause page NEXT: a first line "Try the new fighting" until the first bout was
    /// finished once, and afterwards a small button "Proving Ring" further down. Both set the way marker to the ring.
    /// </summary>
    public static class RingNext
    {
        private static readonly Color Plate = new Color(0.03f, 0.04f, 0.07f, 0.88f), Words = new Color(0.9f, 0.92f, 0.96f);

        /// <summary>True when the first line has to be shown: the ring stands and the first bout is still open.</summary>
        public static bool Wanted
        {
            get
            {
                Vector3 at;
                return RingSystem.Instance != null && RingSystem.Instance.Where(out at) && !RingSystem.FirstDone;
            }
        }

        /// <summary>Draws the first line at y and returns the y below it (the same y when there is nothing to show).</summary>
        public static float Top(Rect body, float y, bool small, bool sample)
        {
            if (!Wanted) return y;
            float h = small ? 46f : 58f;
            Rect r = new Rect(body.x, y, body.width, h);
            UIKit.Rect(r, Plate);
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), UIKit.Gold);
            float bw = Mathf.Min(400f, r.width * 0.3f);
            if (UIKit.Button(new Rect(r.x + 16f, r.y + 6f, bw, h - 12f), "Try the new fighting", false, small ? 19 : 23) && !sample) Go();
            Vector3 at;
            RingSystem.Instance.Where(out at);
            string far = GuidanceRules04E.DistanceText(MathUtil.FlatDistance(Game.PlayerPosition, at), QuestWorld.Direction(Game.PlayerPosition, at));
            UIKit.Text(new Rect(r.x + bw + 34f, r.y, r.width - bw - 50f, h), "The Proving Ring in front of Veyra Lofts. One short bout shows you the two gauntlets. " + far, small ? 16 : 19, Words, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
            return y + h + 8f;
        }

        /// <summary>Draws the small button "Proving Ring" once the first bout is done (and nothing before that).</summary>
        public static void Low(Rect r, bool small, bool sample)
        {
            Vector3 at;
            if (RingSystem.Instance == null || !RingSystem.Instance.Where(out at) || !RingSystem.FirstDone) return;
            if (UIKit.Button(r, "Proving Ring", false, small ? 14 : 17) && !sample) Go();
        }

        private static void Go()
        {
            if (RingSystem.Instance == null || !RingSystem.Instance.ShowTheWay(true)) return;
            if (Game.Menus != null) Game.Menus.Close();
        }
    }
}
