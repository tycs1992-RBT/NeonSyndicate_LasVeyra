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
                case HandShape.Fist: return new HandGrip { Curl = 1f, IndexCurl = -1f, ThumbCurl = 1f, Spread = 0f };
                case HandShape.Palm: return new HandGrip { Curl = 0f, IndexCurl = 0f, ThumbCurl = -0.5f, Spread = 0f, Back = 0.5f };
                case HandShape.Spread: return new HandGrip { Curl = 0f, IndexCurl = 0f, ThumbCurl = -0.8f, Spread = 1.6f, Back = 1f };
                case HandShape.Claw: return new HandGrip { Curl = 0.06f, IndexCurl = 0.06f, ThumbCurl = 0.3f, Spread = 1.2f, Claw = 1f, Back = 0.6f };
                case HandShape.Knife: return new HandGrip { Curl = 0f, IndexCurl = 0f, ThumbCurl = 0.7f, Spread = 0f };
                case HandShape.Cup: return new HandGrip { Curl = 0.36f, IndexCurl = 0.32f, ThumbCurl = 0.3f, Spread = 0.6f, Claw = 0.35f };
                case HandShape.Point: return new HandGrip { Curl = 1f, IndexCurl = 0f, ThumbCurl = 0.95f, Spread = 0f };
                case HandShape.Grip: return new HandGrip { Curl = 0.8f, IndexCurl = -1f, ThumbCurl = 0.7f, Spread = 0.05f, HandleRadius = 0.02f };
                default: return HandGrip.Relaxed;
            }
        }
    }
}
