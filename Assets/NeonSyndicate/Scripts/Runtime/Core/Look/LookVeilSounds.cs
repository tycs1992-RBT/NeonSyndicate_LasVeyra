using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The breath of a whisper in the Veil, synthesized once on a worker thread: air through a mouth, without words.</summary>
    public static class LookVeilSounds
    {
        private static Task<float[]> _work;
        private static AudioClip _clip;
        private static AudioSource _source;

        public static void ResetStatics()
        {
            _work = null;
            _clip = null;
            _source = null;
        }

        /// <summary>Starts computing the clip.</summary>
        public static void Begin()
        {
            // Without a recording there is no whisper: a made one is a murmur, and nobody wants that.
            if (_clip == null && _work == null && !SoundCalmRules.Gone("Veil whisper")) _work = Task.Run(() => Samples());
        }

        /// <summary>Plays one whisper from the left or the right (pan -1 to 1).</summary>
        public static void Whisper(Transform parent, float pan)
        {
            if (_clip == null) _clip = RecordedSounds.Clip("Veil whisper");
            if (_clip == null)
            {
                if (_work == null || !_work.IsCompleted || _work.IsFaulted) return;
                float[] data = _work.Result;
                _work = null;
                _clip = RecordedSounds.Made("Veil whisper", data, AudioSynth.Rate);
            }
            if (_source == null)
            {
                GameObject go = new GameObject("Veil whisper");
                go.transform.SetParent(parent, false);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
                _source.clip = _clip;
            }
            _source.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f);
            _source.pitch = 0.88f + 0.2f * Mathf.PerlinNoise(Time.time * 3.7f, 0.2f);
            _source.volume = 0.34f * Settings.SfxVolume;
            _source.clip = _clip;
            RecordedSounds.Dress(_source);
            _source.Play();
        }

        /// <summary>The samples: noise through two moving formants, cut into six soft syllables, with a dark echo.</summary>
        public static float[] Samples()
        {
            int rate = AudioSynth.Rate, length = (int)(rate * 3.4f);
            float[] s = new float[length];
            uint seed = 1201;
            float lowA = 0f, bandA = 0f, lowB = 0f, bandB = 0f, high = 0f;
            float[] starts = { 0.10f, 0.42f, 0.70f, 1.12f, 1.38f, 1.78f }, lasts = { 0.26f, 0.22f, 0.34f, 0.20f, 0.32f, 0.62f };
            float[] first = { 520f, 700f, 430f, 820f, 560f, 380f }, second = { 1900f, 1350f, 2300f, 1500f, 2100f, 1150f };
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)rate, open = 0f, fa = 520f, fb = 1700f;
                for (int k = 0; k < starts.Length; k++)
                {
                    float u = (t - starts[k]) / lasts[k];
                    if (u <= 0f || u >= 1f) continue;
                    open = Mathf.Max(open, Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f)) * (k == 5 ? 0.8f : 1f));
                    fa = Mathf.Lerp(first[k], first[(k + 1) % first.Length], u * 0.6f);
                    fb = Mathf.Lerp(second[k], second[(k + 1) % second.Length], u * 0.6f);
                }
                seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                float n = (seed & 0xffffff) / 8388608f - 1f;
                float ka = 2f * Mathf.Sin(Mathf.PI * fa / rate), kb = 2f * Mathf.Sin(Mathf.PI * fb / rate);
                lowA += ka * bandA;
                bandA += ka * (n - lowA - 0.16f * bandA);
                lowB += kb * bandB;
                bandB += kb * (n - lowB - 0.13f * bandB);
                high += (n - high) * 0.5f;
                s[i] = (bandA * 0.42f + bandB * 0.38f + (n - high) * 0.10f) * open;
            }
            int[] delay = { (int)(rate * 0.137f), (int)(rate * 0.229f), (int)(rate * 0.391f) };
            for (int i = 0; i < length; i++)
                for (int d = 0; d < delay.Length; d++) if (i >= delay[d]) s[i] += s[i - delay[d]] * (0.26f - 0.06f * d);
            float top = 0.001f;
            for (int i = 0; i < length; i++) top = Mathf.Max(top, Mathf.Abs(s[i]));
            for (int i = 0; i < length; i++) s[i] = s[i] / top * 0.8f * Mathf.Clamp01((length - i) / (rate * 0.4f));
            return s;
        }
    }
}
