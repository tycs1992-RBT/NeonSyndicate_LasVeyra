using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// How far a sound carries, without the engine. The engine lets a sound fall with the distance only up to its end and keeps
    /// it at that loudness for ever after: a street battle more than a kilometre away was louder than everything around him.
    /// Here every sound fades out over the last part of its way and is gone at its end.
    /// </summary>
    public static class SoundReachRules
    {
        /// <summary>From this share of its way on a sound fades out.</summary>
        public const float FadeFrom = 0.7f;

        /// <summary>1 near him, 0 from the end of its way on, soft between.</summary>
        public static float End(float distance, float near, float end)
        {
            if (end <= 0f) return 1f;
            float from = Math.Max(FadeFrom * end, near);
            if (distance <= from) return 1f;
            if (distance >= end) return 0f;
            float t = (distance - from) / (end - from);
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>What is left of its loudness at a distance: all of it up to near, half at twice that, and the soft end.</summary>
        public static float Share(float distance, float near, float end)
        {
            return distance <= near ? 1f : near / distance * End(distance, near, end);
        }

        /// <summary>
        /// The same as points of a curve for a loop, which moves while it sounds: pairs of a share of the way (0 to 1) and the
        /// loudness there. Close enough together that a straight line between two of them cannot be told from the rule.
        /// </summary>
        public static float[] Curve(float near, float end)
        {
            float start = Math.Min(0.98f, Math.Max(0.001f, near / Math.Max(0.01f, end)));
            List<float> points = new List<float> { 0f, 1f, start, 1f };
            const float step = 1.25f;
            for (float x = start * step; x < FadeFrom * 0.97f; x *= step) Add(points, x, near, end);
            float from = Math.Max(FadeFrom, start);
            for (int i = 0; i <= 8; i++)
            {
                float x = from + (1f - from) * i / 8f;
                if (x > points[points.Count - 2] + 0.001f) Add(points, x, near, end);
            }
            points[points.Count - 1] = 0f;
            return points.ToArray();
        }

        private static void Add(List<float> points, float x, float near, float end)
        {
            points.Add(x);
            points.Add(Share(x * end, near, end));
        }
    }

    /// <summary>
    /// Many sounds at once do not add up to noise. What was just heard leaves less room for the next sound, so ten times as many
    /// blows are only about twice as loud, and a voice can be understood in a fight. What comes from his own hands, and the
    /// warning before an enemy strikes, step back least. Without the engine.
    /// </summary>
    public sealed class SoundCrowd
    {
        /// <summary>As much as this can be heard at once before the next sounds step back (the sum of the squares of their loudness).</summary>
        public const float Room = 0.5f;
        /// <summary>After this many seconds about a third of what was heard still counts.</summary>
        public const float Fade = 0.5f;
        /// <summary>No sound goes below this share, and one that matters not below the second.</summary>
        public const float Least = 0.35f, LeastThatMatters = 0.7f;
        /// <summary>The same sound again within this many seconds is one sound for the ear: it keeps only this share.</summary>
        public const float SameWithin = 0.12f, SameShare = 0.6f;

        private readonly Dictionary<string, float> _last = new Dictionary<string, float>(StringComparer.Ordinal);
        private float _heard, _at;

        /// <summary>How much was heard in the last moment.</summary>
        public float Heard { get { return _heard; } }

        /// <summary>His own hands, and what warns him.</summary>
        public static bool Matters(string name)
        {
            return name != null && (name.StartsWith("hand_", StringComparison.Ordinal) || name.StartsWith("battle_tell", StringComparison.Ordinal)
                || name.StartsWith("combat_", StringComparison.Ordinal));
        }

        /// <summary>The share of its loudness a new sound keeps. Loud is what of it reaches his ears (0 to 1), now a clock in seconds.</summary>
        public float Take(string name, float loud, float now)
        {
            if (!(loud > 0f)) return 1f;
            if (now < _at) Clear();
            _heard *= (float)Math.Exp(-(now - _at) / Fade);
            _at = now;
            float share = _heard <= Room ? 1f : Room / _heard, last;
            if (name != null)
            {
                if (_last.TryGetValue(name, out last) && now - last < SameWithin) share *= SameShare;
                _last[name] = now;
            }
            share = Math.Max(share, Matters(name) ? LeastThatMatters : Least);
            _heard += loud * loud * share * share;
            return share;
        }

        /// <summary>Nothing was heard yet.</summary>
        public void Clear()
        {
            _heard = 0f;
            _at = 0f;
            _last.Clear();
        }
    }
}
