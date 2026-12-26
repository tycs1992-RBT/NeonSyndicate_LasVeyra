using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Keeps the clips of the hidden places. A clip is made on first need: its samples are computed on a worker thread
    /// (one clip at a time), then handed to the engine in pieces of one second of sound a frame, so no frame waits. A
    /// sound asked for before it is ready is not heard that once. While a fight runs nothing is made, handed over or
    /// destroyed: all of it waits for the fight to end. Clips of a place he left are given back.
    /// </summary>
    internal static class PlaceClipBank
    {
        /// <summary>Who a clip belongs to, when it is none of the six places: the objects and guardians, the chord, a tone.</summary>
        internal const int Shared = 100, Chord = 200, Tone = 201;

        /// <summary>This many samples are handed to the engine in one frame (one second of sound).</summary>
        internal const int Piece = PlaceSynth.Rate;

        private sealed class Entry
        {
            public PlaceClip Clip;
            public int Index, Owner, Filled;
            public float[] Data;
            public AudioClip Made;
            public bool Ready, Urgent, Doomed, Working, Recorded;
            public float Used;
        }

        private static Dictionary<int, Entry> _all;
        private static List<Entry> _queue;
        private static Task<float[]> _work;
        private static Entry _working, _filling;
        private static long _bytes;

        /// <summary>The memory of every clip that exists now, at four bytes a sample.</summary>
        internal static long Bytes { get { return _bytes; } }

        /// <summary>How many clips wait to be made or are being made.</summary>
        internal static int Waiting { get { return (_queue != null ? _queue.Count : 0) + (_working != null ? 1 : 0) + (_filling != null ? 1 : 0); } }

        internal static void ResetStatics()
        {
            _all = null;
            _queue = null;
            _work = null;
            _working = null;
            _filling = null;
            _bytes = 0;
        }

        private static int Key(PlaceClip c, int index) { return (int)c * 4096 + index; }

        /// <summary>The samples as they may be played: calm while there is no recording, and nothing for a sound that is gone.</summary>
        private static float[] MakeCalm(PlaceClip c, int index)
        {
            string name = SoundCatalogue.PlaceName(c, index);
            return SoundCalmRules.Gone(name) ? new float[PlaceSynth.Rate / 10] : SoundCalmRules.Shape(name, PlaceSynth.Make(c, index), PlaceSynth.Rate);
        }

        /// <summary>Asks for a clip to be made, if it is not there yet. Urgent ones are made first.</summary>
        internal static void Want(PlaceClip c, int index, int owner, bool urgent)
        {
            if (_all == null)
            {
                _all = new Dictionary<int, Entry>(96);
                _queue = new List<Entry>(64);
            }
            Entry e;
            if (_all.TryGetValue(Key(c, index), out e))
            {
                e.Doomed = false;
                e.Urgent |= urgent;
                return;
            }
            e = new Entry { Clip = c, Index = index, Owner = owner, Urgent = urgent };
            _all[Key(c, index)] = e;
            // A recording is there at once: nothing to work out, and not ours to destroy.
            e.Made = RecordedSounds.Clip(SoundCatalogue.PlaceName(c, index));
            e.Recorded = e.Ready = e.Made != null;
            if (!e.Recorded) _queue.Add(e);
        }

        /// <summary>The clip, or null while it is not ready (then it is asked for).</summary>
        internal static AudioClip Get(PlaceClip c, int index, int owner, bool urgent)
        {
            Entry e;
            if (_all != null && _all.TryGetValue(Key(c, index), out e) && e.Ready && e.Made != null)
            {
                e.Doomed = false;
                e.Used = Time.unscaledTime;
                return e.Made;
            }
            Want(c, index, owner, urgent);
            return _all.TryGetValue(Key(c, index), out e) && e.Ready ? e.Made : null;
        }

        /// <summary>True when the clip can be played now.</summary>
        internal static bool Has(PlaceClip c, int index)
        {
            Entry e;
            return _all != null && _all.TryGetValue(Key(c, index), out e) && e.Ready && e.Made != null;
        }

        /// <summary>Gives the clips of an owner back, but for those the keep test names. They go when nothing plays them any more.</summary>
        internal static void Doom(int owner, Func<PlaceClip, int, bool> keep)
        {
            if (_all == null) return;
            foreach (KeyValuePair<int, Entry> pair in _all)
            {
                Entry e = pair.Value;
                if (e.Owner == owner && (keep == null || !keep(e.Clip, e.Index))) e.Doomed = true;
            }
        }

        /// <summary>Called once a frame: hands one piece to the engine, or takes a finished recipe, or starts the next one.</summary>
        internal static void Step(Func<AudioClip, bool> inUse)
        {
            if (_all == null || CombatDirector.InCombat) return;
            if (_filling != null)
            {
                Entry e = _filling;
                int count = Mathf.Min(Piece, e.Data.Length - e.Filled);
                if (e.Made != null && count > 0) e.Made.SetData(new ReadOnlySpan<float>(e.Data, e.Filled, count), e.Filled);
                e.Filled += count;
                if (e.Filled >= e.Data.Length || e.Made == null)
                {
                    e.Ready = e.Made != null;
                    e.Data = null;
                    _filling = null;
                }
                return;
            }
            if (_work != null)
            {
                if (!_work.IsCompleted) return;
                Entry e = _working;
                Task<float[]> done = _work;
                _work = null;
                _working = null;
                e.Working = false;
                if (done.IsFaulted || done.Result == null || done.Result.Length == 0)
                {
                    if (done.IsFaulted) Log.Exception("Place sounds, making " + e.Clip + " " + e.Index, done.Exception);
                    _all.Remove(Key(e.Clip, e.Index));
                    return;
                }
                if (e.Doomed)
                {
                    _all.Remove(Key(e.Clip, e.Index));
                    return;
                }
                e.Data = done.Result;
                e.Made = AudioClip.Create(SoundCatalogue.PlaceName(e.Clip, e.Index), e.Data.Length, 1, PlaceSynth.Rate, false);
                e.Filled = 0;
                _bytes += e.Data.Length * 4L;
                _filling = e;
                return;
            }
            Sweep(inUse);
            if (_queue.Count == 0) return;
            int pick = 0;
            for (int i = 0; i < _queue.Count; i++)
                if (_queue[i].Urgent) { pick = i; break; }
            Entry next = _queue[pick];
            _queue.RemoveAt(pick);
            if (next.Doomed)
            {
                _all.Remove(Key(next.Clip, next.Index));
                return;
            }
            PlaceClip clip = next.Clip;
            int index = next.Index;
            next.Working = true;
            _working = next;
            _work = Task.Run(() => MakeCalm(clip, index));
        }

        private static readonly List<int> Gone = new List<int>(16);

        /// <summary>Destroys the clips that were given back, once no bed plays them and they have been silent for six seconds.</summary>
        private static void Sweep(Func<AudioClip, bool> inUse)
        {
            Gone.Clear();
            float now = Time.unscaledTime;
            foreach (KeyValuePair<int, Entry> pair in _all)
            {
                Entry e = pair.Value;
                if (!e.Doomed || !e.Ready || e.Working || e == _filling) continue;
                if (now - e.Used < 6f || (inUse != null && e.Made != null && inUse(e.Made))) continue;
                Gone.Add(pair.Key);
            }
            for (int i = 0; i < Gone.Count; i++)
            {
                Entry e = _all[Gone[i]];
                if (e.Made != null && !e.Recorded)
                {
                    _bytes -= e.Made.samples * 4L;
                    UnityEngine.Object.Destroy(e.Made);
                }
                _all.Remove(Gone[i]);
            }
        }
    }
}
