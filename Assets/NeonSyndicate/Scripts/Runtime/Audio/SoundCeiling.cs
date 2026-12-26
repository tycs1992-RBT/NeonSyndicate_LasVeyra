using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Sits beside the listener and keeps everything the player hears under the soft ceiling (SoundCeilingRules).</summary>
    public sealed class SoundCeiling : MonoBehaviour
    {
        private int _rate = 48000;
        private float _share = 1f, _least = 1f;
        private int _blocks, _held;

        /// <summary>For the debug menu and the tests in the game: blocks heard, blocks held back, and the lowest share so far.</summary>
        public int Blocks { get { return _blocks; } }
        public int Held { get { return _held; } }
        public float Least { get { return _least; } }

        private void Awake() { _rate = AudioSettings.outputSampleRate; }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            // The sound thread: only numbers, no Unity calls and nothing new in memory.
            _share = SoundCeilingRules.Run(data, channels, _rate, _share);
            _blocks++;
            if (_share >= 1f) return;
            _held++;
            if (_share < _least) _least = _share;
        }
    }
}
