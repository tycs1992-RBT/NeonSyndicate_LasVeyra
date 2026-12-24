using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The debug rows: every sound of a place, or of the objects, one after another, each named in the Console.</summary>
    public static partial class PlaceSounds
    {
        private struct RowStep
        {
            public string Label;
            public PlaceClip Clip;
            public int Index, Owner;
            public float Pitch;
        }

        private static List<RowStep> _row;
        private static float _rowWait;
        private static bool _rowBed;
        private static PlaceClip _rowBedClip;
        private static int _rowBedIndex;

        private static void ResetRow()
        {
            _row = null;
            _rowWait = 0f;
            _rowBed = false;
        }

        /// <summary>Adds one sound to the row that is being played (for ObjectSounds.DebugRow too).</summary>
        internal static void RowAdd(string label, PlaceClip clip, int index, int owner, float pitch)
        {
            if (_row == null) _row = new List<RowStep>(64);
            _row.Add(new RowStep { Label = label, Clip = clip, Index = index, Owner = owner, Pitch = pitch });
            PlaceClipBank.Want(clip, index, owner, true);
            EnsureDriver();
        }

        /// <summary>
        /// Debug: plays everything of one place (0 Kiln, 1 Choir, 2 Tide, 3 Cage, 4 Rime, 5 Well) one after another: the
        /// pull, the room tone and the bed of rest for six seconds each, the twelve beats, the six moments of its
        /// guardian and the two of a breach. Each is named in the Console as it starts. Not during a fight (nothing is made then).
        /// </summary>
        public static void DebugRow(int place)
        {
            int p = Mathf.Clamp(place, 0, PlaceSynth.Places - 1), f = PlaceSynth.PlaceFamily(p);
            string name = ((PlaceId)p).ToString();
            ResetRow();
            RowAdd(name + " bed: the pull", PlaceClip.Pull, p, p, 1f);
            RowAdd(name + " bed: the room tone", PlaceClip.Room, p, p, 1f);
            RowAdd(name + " bed: at rest", PlaceClip.Rest, p, p, 1f);
            for (PlaceClip c = PlaceClip.StormTakes; c < PlaceClip.ObjOpen; c++) RowAdd(name + " beat " + (c - PlaceClip.StormTakes) + ": " + c, c, p, p, 1f);
            for (PlaceClip c = PlaceClip.Casket; c < PlaceClip.Matter; c++) RowAdd(name + " guardian (" + (WarFamily)f + "): " + c, c, f, PlaceClipBank.Shared, 1f);
            Log.Info("Place sounds: row of " + name + ", " + _row.Count + " sounds, " + Megabytes.ToString("0.0") + " MB of clips now");
        }

        /// <summary>Debug: the chord of the Reliquary for these owned Artifacts (a bit each) for eight seconds, then each of their tones.</summary>
        public static void DebugChord(int owned)
        {
            int mask = owned & 0xFFF;
            ResetRow();
            if (mask != 0) RowAdd("Reliquary chord, mask " + mask, PlaceClip.RelicChord, mask, PlaceClipBank.Chord, 1f);
            for (int i = 0; i < PlaceSynth.Relics; i++)
                if ((mask & (1 << i)) != 0) RowAdd("Artifact tone " + i + ", " + PlaceSynth.RelicHz(i).ToString("0") + " Hz", PlaceClip.RelicTone, i, PlaceClipBank.Tone, 1f);
        }

        /// <summary>True while a row wants the far voice for a bed; then it says which.</summary>
        private static bool RowBed(ref PlaceClip clip, ref int index)
        {
            if (!_rowBed) return false;
            clip = _rowBedClip;
            index = _rowBedIndex;
            return true;
        }

        private static void TickRow(float dt)
        {
            if (_row == null) return;
            _rowWait -= dt;
            if (_rowWait > 0f) return;
            _rowBed = false;
            if (_row.Count == 0) { _row = null; return; }
            RowStep s = _row[0];
            if (!PlaceClipBank.Has(s.Clip, s.Index))
            {
                PlaceClipBank.Want(s.Clip, s.Index, s.Owner, true);
                return;
            }
            _row.RemoveAt(0);
            float seconds = PlaceSynth.Seconds(s.Clip, s.Index);
            Log.Info("Place sounds: " + s.Label + " (" + seconds.ToString("0.00") + " s)");
            if (PlaceSynth.IsLoop(s.Clip))
            {
                _rowBed = true;
                _rowBedClip = s.Clip;
                _rowBedIndex = s.Index;
                _rowWait = s.Clip == PlaceClip.RelicChord ? 8f : 6f;
                return;
            }
            AudioClip clip = PlaceClipBank.Get(s.Clip, s.Index, s.Owner, true);
            if (clip != null && Game.Audio != null) Game.Audio.PlayClip2D(clip, 1f, s.Pitch);
            _rowWait = seconds / Mathf.Max(0.3f, s.Pitch) + 0.5f;
        }
    }
}
