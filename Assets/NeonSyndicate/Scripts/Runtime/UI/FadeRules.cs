using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How the picture comes out of the black after the loading. In the first seconds of a session the world still sets out
    /// keeps, people and the pet, one piece in one frame, and every piece is a short stop. The black stays until that is
    /// over, then the picture comes evenly. A door, a bed or a scene of the story fades as it always did.
    /// </summary>
    public static class FadeRules
    {
        /// <summary>A frame longer than this (seconds) is a stop that the eye sees.</summary>
        public const float Stop = 0.05f;

        /// <summary>For so long no stop may have come before the picture brightens.</summary>
        public const float Calm = 0.5f;

        /// <summary>The black never waits longer than this after play began, also on a slow PC.</summary>
        public const float Longest = 3.4f;

        /// <summary>In these first seconds a stop in the middle of the brightening does not tear the picture open.</summary>
        public const float Watched = 6f;

        /// <summary>The most one frame moves the picture in those first seconds.</summary>
        public const float LargestStep = 1f / 30f;

        /// <summary>The time since the last stop, after a frame of dt seconds.</summary>
        public static float CalmAfter(float calm, float dt)
        {
            return dt > Stop ? 0f : calm + dt;
        }

        /// <summary>True while the black waits: only a full black that is to brighten, only after a loading, never in a scene.</summary>
        public static bool Waits(float fade, float target, float sincePlay, float calm, bool scene)
        {
            return !scene && target < fade && fade > 0.98f && sincePlay < Longest && calm < Calm;
        }

        /// <summary>True while a quiet line on the black says that the world wakes: after a loading, never in a scene, gone when the picture comes.</summary>
        public static bool Speaks(float fade, float target, float sincePlay, bool scene)
        {
            return !scene && target < fade && fade > 0.9f && sincePlay > 0.3f && sincePlay < Watched;
        }

        /// <summary>The seconds that count for the fade in this frame.</summary>
        public static float Step(float fade, float target, float sincePlay, float dt, bool scene)
        {
            return !scene && target < fade && sincePlay < Watched ? Mathf.Min(dt, LargestStep) : dt;
        }
    }
}
