using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The effects slider reaches the sounds that already run: a siren, a rotor, a horn or a fire used to keep the loudness it
    /// started with until it ended.
    /// </summary>
    public sealed partial class AudioManager
    {
        private struct RunningLoop
        {
            public AudioSource Source;
            /// <summary>The loudness its owner gave it, without the slider.</summary>
            public float Own;
        }

        /// <summary>More running loops than this and those that are gone are thrown out of the list.</summary>
        private const int LoopsBeforeCleaning = 64;

        private readonly List<RunningLoop> _running = new List<RunningLoop>();
        private float _runningAt = -1f;

        private void KeepLoop(AudioSource s, float own)
        {
            if (_running.Count >= LoopsBeforeCleaning) _running.RemoveAll(r => r.Source == null);
            _running.Add(new RunningLoop { Source = s, Own = own });
        }

        /// <summary>Asked every frame; does something only when the slider has moved.</summary>
        private void TickLoops()
        {
            float now = Settings.SfxVolume, was = _runningAt;
            if (Mathf.Approximately(now, was)) return;
            _runningAt = now;
            if (was < 0f) return;
            for (int i = _running.Count - 1; i >= 0; i--)
            {
                RunningLoop r = _running[i];
                if (r.Source == null)
                {
                    _running.RemoveAt(i);
                    continue;
                }
                r.Own = SoundCalmRules.OwnLoudness(r.Source.volume, was, r.Own);
                r.Source.volume = r.Own * now;
                _running[i] = r;
            }
        }
    }
}
