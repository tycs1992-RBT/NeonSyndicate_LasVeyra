using System;
using System.Threading;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Plays the music of the ending and the credits. The piece is worked out on a worker thread the first time it is needed,
    /// fades in and out, and also plays while the game is paused (credits opened from the pause menu).
    /// </summary>
    public sealed class StoryTune : MonoBehaviour
    {
        private static StoryTune _live;

        private AudioSource _source;
        private readonly AudioClip[] _clips = new AudioClip[2];
        private readonly bool[] _asked = new bool[2];
        private readonly object _lock = new object();
        private readonly float[][] _ready = new float[2][];
        private int _want = -1;
        private float _fade = 2f;

        /// <summary>Starts the music of one version (true: Power), or keeps it playing.</summary>
        public static void Play(bool power)
        {
            if (_live == null)
            {
                GameObject go = new GameObject("Story music");
                DontDestroyOnLoad(go);
                _live = go.AddComponent<StoryTune>();
            }
            _live._want = power ? 1 : 0;
            _live._fade = 3f;
            _live.Ask(_live._want);
        }

        /// <summary>Lets the music fade away.</summary>
        public static void FadeOut(float seconds)
        {
            if (_live == null) return;
            _live._want = -1;
            _live._fade = Mathf.Max(0.1f, seconds);
        }

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics() { _live = null; }

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.spatialBlend = 0f;
            _source.loop = true;
            _source.playOnAwake = false;
            _source.volume = 0f;
            _source.ignoreListenerPause = true;
        }

        private void Ask(int which)
        {
            if (_asked[which]) return;
            _asked[which] = true;
            int rate = AudioSynth.Rate;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                float[] data;
                try { data = StoryEndingMusic.Render(which == 1, rate); }
                catch (Exception) { data = new float[rate]; }
                lock (_lock) { _ready[which] = data; }
            });
        }

        private void Update()
        {
            for (int i = 0; i < 2; i++)
            {
                float[] data;
                lock (_lock) { data = _ready[i]; _ready[i] = null; }
                if (data == null) continue;
                _clips[i] = AudioClip.Create(i == 1 ? "Ending Power" : "Ending Mercy", data.Length, 1, AudioSynth.Rate, false);
                _clips[i].SetData(data, 0);
            }
            AudioClip wanted = _want >= 0 ? _clips[_want] : null;
            bool other = _source.clip != wanted;
            float goal = wanted != null && !other ? Settings.MusicVolume * 0.75f * VoicePlayer.MusicShare : 0f;
            _source.volume = Mathf.MoveTowards(_source.volume, goal, Mathf.Min(Time.unscaledDeltaTime, 0.05f) / _fade);
            if (other && _source.volume <= 0.001f)
            {
                _source.Stop();
                _source.clip = wanted;
                if (wanted != null) _source.Play();
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < 2; i++) if (_clips[i] != null) Destroy(_clips[i]);
            if (_live == this) _live = null;
        }
    }
}
