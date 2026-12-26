using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How loud a sound really gets. It ends where its way ends (SoundReachRules), many at once make room for each other
    /// (SoundCrowd), and all of them step back while somebody speaks to him (VoicePlayer.EffectShare).
    /// </summary>
    public static partial class RecordedSounds
    {
        private static SoundCrowd _crowd;

        private static void ForgetRoom() { _crowd = null; }

        /// <summary>False when a sound at this place, which carries this far, does not reach him: then it need not start at all.</summary>
        public static bool InReach(Vector3 at, float end) { return Game.Cam == null || Away(at) < end; }

        private static float Away(Vector3 at) { return (at - Game.Cam.transform.position).magnitude; }

        /// <summary>
        /// For a loop with a place in the world, after its two distances are set: it falls with the distance as before, but is
        /// gone at its end.
        /// </summary>
        public static void Fit(AudioSource s)
        {
            if (s == null) return;
            float[] points = SoundReachRules.Curve(s.minDistance, s.maxDistance);
            Keyframe[] keys = new Keyframe[points.Length / 2];
            for (int i = 0; i < keys.Length; i++)
            {
                float x = points[i * 2], y = points[i * 2 + 1];
                float before = i > 0 ? (y - points[i * 2 - 1]) / (x - points[i * 2 - 2]) : 0f;
                float after = i + 1 < keys.Length ? (points[i * 2 + 3] - y) / (points[i * 2 + 2] - x) : 0f;
                keys[i] = new Keyframe(x, y, before, after);
            }
            s.rolloffMode = AudioRolloffMode.Custom;
            s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(keys));
        }

        // What the soft end leaves of a single sound that starts now. A sound that is half in his head still belongs to its place.
        private static float Ending(AudioSource s)
        {
            if (s.spatialBlend < 0.01f || s.rolloffMode != AudioRolloffMode.Logarithmic || Game.Cam == null) return 1f;
            float end = SoundReachRules.End(Away(s.transform.position), s.minDistance, s.maxDistance);
            return Mathf.Lerp(1f, end, s.spatialBlend * 2f);
        }

        /// <summary>How loud a source is at his ears, by its volume and the way there.</summary>
        private static float Reaches(AudioSource s)
        {
            float volume = s.volume;
            if (volume <= 0f || s.spatialBlend < 0.01f || Game.Cam == null) return volume;
            float far = Away(s.transform.position), near = Mathf.Max(0.01f, s.minDistance), end = Mathf.Max(near + 0.01f, s.maxDistance);
            float share = far <= near ? 1f : s.rolloffMode == AudioRolloffMode.Linear ? 1f - Mathf.InverseLerp(near, end, far)
                : s.rolloffMode == AudioRolloffMode.Custom ? SoundReachRules.Share(far, near, end) : near / Mathf.Min(far, end);
            return volume * Mathf.Lerp(1f, share, s.spatialBlend);
        }

        // The last share of a single sound: the crowd it starts in, and the voice it would cover.
        private static float Beside(AudioSource s, string name, float loud)
        {
            float now = _files.Real;
            if (now < 0f) return 1f;
            if (_crowd == null) _crowd = new SoundCrowd();
            return _crowd.Take(name, loud, now) * VoicePlayer.EffectShare;
        }
    }
}
