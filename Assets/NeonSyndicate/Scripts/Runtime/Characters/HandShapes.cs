using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The clear shapes his hands make. Count means: no wish, the pose solver chooses.</summary>
    public enum HandShape
    {
        /// <summary>Loose, at rest.</summary>
        Relaxed,
        /// <summary>A closed fist.</summary>
        Fist,
        /// <summary>Open, the fingers together, bent back at the wrist: a push or a blast.</summary>
        Palm,
        /// <summary>All five fingers splayed as wide as they go.</summary>
        Spread,
        /// <summary>The palm open, the last two joints of every finger bent: about to grab.</summary>
        Claw,
        /// <summary>Flat like a blade, the edge of the hand first.</summary>
        Knife,
        /// <summary>Round a ball, usually both hands together.</summary>
        Cup,
        /// <summary>One finger out.</summary>
        Point,
        /// <summary>Closed on something that is held.</summary>
        Grip,
        Count
    }

    /// <summary>The finger curls of every hand shape, free of the engine.</summary>
    public static class HandShapes
    {
        /// <summary>The grip of a shape.</summary>
        public static HandGrip Of(HandShape s)
        {
            switch (s)
            {
                case HandShape.Fist: return HandGrip.Fist;
                case HandShape.Palm: return new HandGrip { Curl = 0.02f, IndexCurl = 0f, ThumbCurl = 0.15f, Spread = 0.12f };
                case HandShape.Spread: return new HandGrip { Curl = 0f, IndexCurl = 0f, ThumbCurl = 0f, Spread = 1f };
                case HandShape.Claw: return new HandGrip { Curl = 0.12f, IndexCurl = 0.1f, ThumbCurl = 0.2f, Spread = 0.9f, Claw = 0.75f };
                case HandShape.Knife: return new HandGrip { Curl = 0f, IndexCurl = 0f, ThumbCurl = 0.45f, Spread = 0f };
                case HandShape.Cup: return new HandGrip { Curl = 0.3f, IndexCurl = 0.26f, ThumbCurl = 0.2f, Spread = 0.5f, Claw = 0.25f };
                case HandShape.Point: return new HandGrip { Curl = 0.95f, IndexCurl = 0f, ThumbCurl = 0.75f, Spread = 0f };
                case HandShape.Grip: return new HandGrip { Curl = 0.8f, IndexCurl = -1f, ThumbCurl = 0.7f, Spread = 0.05f, HandleRadius = 0.02f };
                default: return HandGrip.Relaxed;
            }
        }
    }
}
