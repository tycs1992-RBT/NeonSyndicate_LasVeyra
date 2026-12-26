using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sound of real rain, synthesized: the heavy hiss of a storm in the open, drumming on the roof over your head, a
    /// trickle where water runs off an edge, and three kinds of thunder by distance. The clips are computed on a worker
    /// thread after the boot, so nothing waits for them.
    /// </summary>
    public static class LookRainSounds
    {
        internal enum Clip { Storm, Roof, Trickle, ThunderNear, ThunderMid, ThunderFar, Count }

        private static Transform _parent;
        private static Task<float[][]> _work;
        private static AudioSource _storm, _roof, _trickle, _thunder, _thunder2;
        private static AudioClip[] _clips;

        public static void ResetStatics()
        {
            _parent = null;
            _work = null;
            _storm = _roof = _trickle = _thunder = _thunder2 = null;
            _clips = null;
        }

        /// <summary>Starts computing the clips; the sources live under parent.</summary>
        public static void Begin(Transform parent)
        {
            if (_work != null || parent == null) return;
            _parent = parent;
            _work = Task.Run(() =>
            {
                float[][] all = new float[(int)Clip.Count][];
                for (int i = 0; i < all.Length; i++) if (!RecordedSounds.Has("Rain " + (Clip)i)) all[i] = Make((Clip)i);
                return all;
            });
        }

        private static bool Ready()
        {
            if (_clips != null) return _storm != null;
            if (_work == null || !_work.IsCompleted || _parent == null) return false;
            if (_work.IsFaulted) { Log.Exception("Rain sounds", _work.Exception); _work = null; return false; }
            float[][] data = _work.Result;
            _work = null;
            _clips = new AudioClip[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                Clip id = (Clip)i;
                float[] made = data[i];
                _clips[i] = RecordedSounds.ClipOrMade("Rain " + id, () => made ?? Make(id));
            }
            _storm = Source("Storm", Clip.Storm, 0f, true);
            _roof = Source("Roof", Clip.Roof, 0f, true);
            _trickle = Source("Trickle", Clip.Trickle, 1f, true);
            _trickle.minDistance = 1.6f;
            _trickle.maxDistance = 16f;
            _thunder = Source("Thunder", Clip.ThunderFar, 0f, false);
            _thunder2 = Source("Thunder 2", Clip.ThunderFar, 0f, false);
            return true;
        }

        private static AudioSource Source(string name, Clip clip, float space, bool loop)
        {
            GameObject go = new GameObject("Rain sound " + name);
            go.transform.SetParent(_parent, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = _clips[(int)clip];
            s.loop = loop;
            s.spatialBlend = space;
            s.dopplerLevel = 0f;
            s.volume = 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            return s;
        }

        /// <summary>Eases every layer to what is heard now. trickle is the nearest foot of a run-off.</summary>
        public static void Tick(float rain, float storm, float roof, float runOff, Vector3 trickle, float dt)
        {
            if (!Ready()) return;
            float gain = Settings.SfxVolume * Underheart04ESounds.SurfaceGain;
            Ease(_storm, rain * storm * LookRainRules.OpenSound(roof) * 0.5f * gain, dt);
            Ease(_roof, LookRainRules.RoofSound(roof, rain, storm) * gain, dt);
            if (runOff > 0.02f && trickle.y < 900f) _trickle.transform.position = Vector3.Lerp(_trickle.transform.position, trickle, 1f - Mathf.Exp(-6f * dt));
            else runOff = 0f;
            Ease(_trickle, runOff * 0.42f * gain, dt);
        }

        private static void Ease(AudioSource s, float volume, float dt)
        {
            if (s == null) return;
            s.volume = Mathf.MoveTowards(s.volume, Mathf.Clamp01(volume * RecordedSounds.LevelOf(s.clip)), dt * 0.7f);
            if (s.volume > 0.003f) { if (!s.isPlaying) s.Play(); }
            else if (s.isPlaying && volume <= 0f) s.Stop();
        }

        /// <summary>The thunder of a strike this many metres away, softer under a roof.</summary>
        public static void Thunder(float distance, float roof)
        {
            if (!Ready()) return;
            float volume = LookRainRules.ThunderVolume(distance) * Mathf.Lerp(1f, 0.55f, roof) * Settings.SfxVolume * Underheart04ESounds.SurfaceGain;
            if (volume < 0.02f) return;
            AudioSource s = _thunder.isPlaying && !_thunder2.isPlaying ? _thunder2 : _thunder;
            s.clip = _clips[(int)Clip.ThunderNear + LookRainRules.ThunderKind(distance)];
            s.volume = volume;
            s.pitch = Random.Range(0.86f, 1.08f);
            RecordedSounds.Dress(s);
            s.Play();
        }

        // ------------------------------------------------------------------ recipes (pure maths, on a worker thread)

        internal static float[] Make(Clip c)
        {
            float[] b;
            GRand r = new GRand(4400 + (int)c * 97);
            switch (c)
            {
                case Clip.Storm:
                    b = AudioSynth.Buf(5f);
                    AudioSynth.Noise(b, 0f, 5f, 0.5f, 0f, 0f, 7200f, 300f, 811);
                    AudioSynth.Noise(b, 0f, 5f, 0.5f, 0f, 0f, 420f, 50f, 812, 0.6f);
                    for (int i = 0; i < 240; i++) AudioSynth.Noise(b, r.Range(0f, 4.9f), 0.018f, r.Range(0.15f, 0.45f), 0.001f, 0.005f, 0f, 2600f, 900 + i);
                    for (int i = 0; i < b.Length; i++) b[i] *= 0.82f + 0.18f * Mathf.Sin(i / (float)AudioSynth.Rate * 0.4f * Mathf.PI * 2f);
                    b = AudioSynth.Looped(b, 0.4f);
                    AudioSynth.Normalize(b, 0.6f);
                    return b;
                case Clip.Roof:
                    b = AudioSynth.Buf(5f);
                    AudioSynth.Noise(b, 0f, 5f, 0.34f, 0f, 0f, 900f, 110f, 821, 0.5f);
                    for (int i = 0; i < 330; i++) AudioSynth.Noise(b, r.Range(0f, 4.9f), 0.045f, r.Range(0.2f, 0.75f), 0.001f, 0.012f, r.Range(700f, 1700f), 160f, 1300 + i);
                    AudioSynth.LowPass(b, 1500f);
                    b = AudioSynth.Looped(b, 0.4f);
                    AudioSynth.Normalize(b, 0.7f);
                    return b;
                case Clip.Trickle:
                    b = AudioSynth.Buf(6f);
                    AudioSynth.Noise(b, 0f, 6f, 0.05f, 0f, 0f, 3200f, 700f, 831);
                    for (int i = 0; i < 46; i++)
                    {
                        float at = r.Range(0f, 5.8f), hz = r.Range(620f, 1900f), loud = r.Range(0.12f, 0.5f);
                        AudioSynth.Tone(b, at, 0.10f, hz, hz * 1.35f, loud, 0.002f, 0.028f, AudioSynth.Wave.Sine);
                        AudioSynth.Noise(b, at, 0.03f, loud * 0.5f, 0.001f, 0.008f, 5200f, 900f, 1700 + i);
                    }
                    b = AudioSynth.Looped(b, 0.3f);
                    AudioSynth.Normalize(b, 0.7f);
                    return b;
                case Clip.ThunderNear:
                    b = AudioSynth.Buf(5.5f);
                    AudioSynth.Noise(b, 0f, 0.06f, 1f, 0f, 0.014f, 0f, 1700f, 841);
                    AudioSynth.Noise(b, 0.02f, 0.55f, 0.95f, 0.002f, 0.12f, 5200f, 180f, 842);
                    for (int i = 0; i < 6; i++) AudioSynth.Noise(b, 0.10f + i * 0.075f, 0.16f, 0.65f - i * 0.07f, 0.001f, 0.035f, 3800f - i * 350f, 240f, 850 + i);
                    AudioSynth.Noise(b, 0.05f, 5.4f, 1f, 0.05f, 1.25f, 280f, 22f, 861, 0.9f);
                    AudioSynth.Tone(b, 0f, 2.4f, 64f, 29f, 0.5f, 0.01f, 0.75f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 1.7f);
                    AudioSynth.Echo(b, 0.33f, 0.3f, 3);
                    AudioSynth.Normalize(b, 0.95f);
                    return b;
                case Clip.ThunderMid:
                    b = AudioSynth.Buf(6f);
                    AudioSynth.Noise(b, 0f, 0.5f, 0.5f, 0.012f, 0.14f, 1500f, 90f, 871);
                    for (int i = 0; i < 4; i++) AudioSynth.Noise(b, 0.2f + i * 0.42f, 1.2f, 0.6f - i * 0.08f, 0.06f, 0.35f, 420f, 30f, 880 + i, 0.7f);
                    AudioSynth.Noise(b, 0.1f, 5.8f, 0.9f, 0.3f, 1.5f, 230f, 20f, 891, 0.9f);
                    AudioSynth.Drive(b, 1.4f);
                    AudioSynth.Echo(b, 0.41f, 0.3f, 3);
                    AudioSynth.Normalize(b, 0.9f);
                    return b;
                default:
                    b = AudioSynth.Buf(7f);
                    AudioSynth.Noise(b, 0f, 7f, 1f, 0.9f, 2.2f, 170f, 18f, 901, 0.9f);
                    for (int i = 0; i < 5; i++) AudioSynth.Noise(b, 0.5f + i * 0.9f, 1.6f, 0.5f, 0.25f, 0.5f, 210f, 24f, 910 + i, 0.8f);
                    AudioSynth.LowPass(b, 260f);
                    AudioSynth.Normalize(b, 0.85f);
                    return b;
            }
        }
    }
}
