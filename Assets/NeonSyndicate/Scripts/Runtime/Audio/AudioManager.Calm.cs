using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The calm of the shared sounds: one gate for every message sound, a shortest pause between two made sounds of the same
    /// kind, and loops with a steady tone that are heard for a moment and then rest (the numbers are in SoundCalmRules).
    /// </summary>
    public sealed partial class AudioManager
    {
        private float[] _lastPlay;
        private AudioClip[] _resting;
        private float _messageAt = -99f;
        private int _held;

        /// <summary>How many sounds the calm rules held back so far (for the debug menu).</summary>
        public int HeldBack { get { return _held; } }

        /// <summary>
        /// True when a message sound may start now, and then the pause of 2.5 seconds begins again. False within that pause and
        /// while somebody speaks. Whoever plays a message sound through a source of his own asks here first.
        /// </summary>
        public bool Message()
        {
            float now = Time.unscaledTime;
            if (!SoundCalmRules.Message(now, _messageAt, VoicePlayer.MusicShare < 0.97f))
            {
                _held++;
                return false;
            }
            _messageAt = now;
            return true;
        }

        /// <summary>The soft sound of a small text at the edge of the screen, at most one in twelve seconds.</summary>
        public void Note()
        {
            if (!Ready) return;
            if (SoundCalmRules.Note(Time.unscaledTime, _messageAt, VoicePlayer.MusicShare < 0.97f)) Play2D(SfxId.Notify, 0.35f);
            else _held++;
        }

        /// <summary>False for a message sound that comes too soon, and for a made sound that would only nag.</summary>
        private bool MayPlay(SfxId id, bool screen)
        {
            if (screen && SoundCalmRules.IsMessage(id)) return Message();
            int i = (int)id;
            float now = Time.unscaledTime;
            if (now - _lastPlay[i] < SoundCalmRules.Gap(id) && !RecordedSounds.IsRecorded(_clips[i]))
            {
                _held++;
                return false;
            }
            _lastPlay[i] = now;
            return true;
        }

        /// <summary>Makes what a loop plays now, so that the first siren waits for nothing.</summary>
        internal void PrepareLoop(SfxId id) { LoopClip(id); }

        /// <summary>
        /// What a loop plays: the recording as it is, or the made sound; one with a steady tone comes in a version with rests.
        /// A single sound that is repeated (the calling stone) asks for a file of its own, "name loop": the recording of the
        /// single one would never rest.
        /// </summary>
        private AudioClip LoopClip(SfxId id)
        {
            AudioClip clip = Clip(id);
            string name = id + " loop";
            if (clip == null || !SoundCalmRules.Breathes(name)) return clip;
            if (AudioSynth.IsLoop(id) && RecordedSounds.IsRecorded(clip)) return clip;
            if (_resting == null) _resting = new AudioClip[(int)SfxId.Count];
            if (_resting[(int)id] == null) _resting[(int)id] = RecordedSounds.ClipOrMade(name, () => MakeSafe(id));
            return _resting[(int)id];
        }
    }
}
