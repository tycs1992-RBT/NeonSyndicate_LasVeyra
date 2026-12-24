using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the six hidden places: the bed of each (a pull that is heard from 500 m, a room tone inside, a
    /// quieter bed of rest once its Artifact is taken), the beats of a visit, the moments of a guardian, two moments of
    /// a breach, and the chord of the Reliquary. The recipes are plain maths in PlaceSynth; this class only plays them,
    /// through the game's pooled voices and its volume setting, and through two looping voices of its own for the beds.
    /// </summary>
    public static partial class PlaceSounds
    {
        /// <summary>The beats of a visit, for <see cref="Beat"/>. 0 to 5 are the six of the first contract.</summary>
        public const int StormTakes = 0, DoorOpens = 1, WheelSolved = 2, GuardianWakes = 3, GuardianFell = 4, ArtifactRises = 5,
            WheelRight = 6, WheelWrong = 7, BreachRoom = 8, ShrineOpens = 9, PlaceDone = 10, StormWarns = 11;

        /// <summary>The moments of a guardian, for <see cref="Guardian"/>.</summary>
        public const int Casket = 0, WindUp = 1, Stagger = 2, FallDims = 3, FallKneels = 4, FallLight = 5;

        /// <summary>The moments of a breach that had no sound, for <see cref="Gap"/>: a wave is beaten, the breach ends kindly because he left.</summary>
        public const int WaveDown = 0, KindEnd = 1;

        private static readonly int[] _rightInARow = new int[PlaceSynth.Places];
        private static readonly float[] _warnedAt = new float[PlaceSynth.Places];
        /// <summary>When a place last played each beat: the system of the places and the place itself both tell some of them.</summary>
        private static readonly float[,] _beatAt = new float[PlaceSynth.Places, StormWarns + 1];
        private const float SameBeat = 0.35f;

        /// <summary>Forgets everything (clips and voices went with the scene). Call from the hub in GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            PlaceClipBank.ResetStatics();
            ResetBeds();
            ResetRow();
            for (int i = 0; i < PlaceSynth.Places; i++)
            {
                _rightInARow[i] = 0;
                _warnedAt[i] = -100f;
                for (int k = 0; k <= StormWarns; k++) _beatAt[i, k] = -100f;
            }
        }

        private static int Fam(WarFamily f) { return (int)f & 3; }

        private static int Place(PlaceId id) { return Mathf.Clamp((int)id, 0, PlaceSynth.Places - 1); }

        /// <summary>
        /// Plays a short clip: flat (not in the world, as loud everywhere) or at a point. False when it was not ready
        /// yet; then it is being made and will be there the next time.
        /// </summary>
        internal static bool Shot(PlaceClip c, int index, int owner, Vector3 at, float volume, float pitch, bool flat, float full, float gone)
        {
            AudioClip clip = PlaceClipBank.Get(c, index, owner, false);
            EnsureDriver();
            if (clip == null || Game.Audio == null) return false;
            if (flat) Game.Audio.PlayClip2D(clip, volume, pitch);
            else Game.Audio.PlayClipAt(clip, at, volume, pitch, full, gone);
            return true;
        }

        /// <summary>
        /// One beat of a visit, heard at a point of the place. 0 the storm takes his wings, 1 a door opens (the gate),
        /// 2 the wheel is solved, 3 the guardian wakes, 4 he has fallen, 5 the Artifact rises (three seconds; the bloom
        /// falls on the third), 6 a lock of the wheel was answered right (each one in a row sounds a step higher),
        /// 7 answered wrong (soft, never a punishment), 8 the breach room shuts, 9 the shrine opens, 10 the place is
        /// done, 11 the storm warns him while he flies near (at most once in 3.5 seconds, so it may be called every frame).
        /// </summary>
        public static void Beat(PlaceId id, int beat, Vector3 at)
        {
            int p = Place(id);
            if (beat < 0 || beat > StormWarns) return;
            if (beat != StormWarns)
            {
                float since = Time.unscaledTime - _beatAt[p, beat];
                if (since >= 0f && since < SameBeat) return;
                _beatAt[p, beat] = Time.unscaledTime;
            }
            PlaceClip c = PlaceClip.StormTakes + beat;
            switch (beat)
            {
                case StormWarns:
                    if (Time.unscaledTime - _warnedAt[p] < 3.5f) return;
                    _warnedAt[p] = Time.unscaledTime;
                    Shot(c, p, p, at, 0.7f, 1f, true, 0f, 0f);
                    break;
                case StormTakes:
                    Shot(c, p, p, at, 0.8f, 1f, true, 0f, 0f);
                    break;
                case WheelRight:
                    Shot(c, p, p, at, 0.9f, PlaceSynth.WheelPitch(_rightInARow[p]), false, 6f, 60f);
                    _rightInARow[p] = Mathf.Min(5, _rightInARow[p] + 1);
                    break;
                case WheelWrong:
                    _rightInARow[p] = 0;
                    Shot(c, p, p, at, 0.8f, 1f, false, 6f, 50f);
                    break;
                case WheelSolved:
                    _rightInARow[p] = 0;
                    Shot(c, p, p, at, 1f, 1f, false, 10f, 90f);
                    break;
                case ArtifactRises:
                    Shot(c, p, p, at, 1f, 1f, true, 0f, 0f);
                    break;
                case PlaceDone:
                    Shot(c, p, p, at, 0.9f, 1f, true, 0f, 0f);
                    break;
                default:
                    Shot(c, p, p, at, 1f, 1f, false, 8f, 80f);
                    break;
            }
        }

        /// <summary>
        /// A moment of a guardian in the voice of his family: 0 his casket bursts, 1 the great attack winds up (seconds is
        /// how long until the strike, 0.7 to 0.9: the sound ends on it), 2 he staggers and stands open, 3 his crystal
        /// goes out, 4 he kneels, 5 he breaks and the light leaves him (it arrives after 1.5 seconds).
        /// </summary>
        public static void Guardian(int moment, WarFamily f, Vector3 at, float seconds = 0f)
        {
            if (moment < Casket || moment > FallLight) return;
            float pitch = moment == WindUp && seconds > 0.05f ? PlaceSynth.WindUpSeconds / Mathf.Clamp(seconds, 0.45f, 1.8f) : 1f;
            Shot(PlaceClip.Casket + moment, Fam(f), PlaceClipBank.Shared, at, 0.85f, pitch, false, 8f, 70f);
        }

        /// <summary>A moment of a breach that had no sound: 0 a wave is beaten, 1 the breach ends kindly because he left the place.</summary>
        public static void Gap(int which, WarFamily f, Vector3 at)
        {
            if (which != WaveDown && which != KindEnd) return;
            Shot(which == WaveDown ? PlaceClip.WaveDown : PlaceClip.KindEnd, Fam(f), PlaceClipBank.Shared, at, 0.9f, 1f, false, 8f, 70f);
        }

        /// <summary>The tone of one Artifact, struck once: when it is put on at its plinth or in the menu.</summary>
        public static void RelicTone(int id, Vector3 at)
        {
            if (id < 0 || id >= PlaceSynth.Relics) return;
            Shot(PlaceClip.RelicTone, id, PlaceClipBank.Tone, at, 0.9f, 1f, false, 5f, 40f);
        }

        /// <summary>
        /// Asks for every sound a place will need (its bed first), for the sounds of its guardian and for the object
        /// sounds, so that all of it is made long before he is in a fight there. Bed does this by itself when he comes
        /// within 250 m; call it earlier (when a place is built, at a loading screen) to be sure.
        /// </summary>
        public static void Warm(PlaceId id, bool done)
        {
            int p = Place(id);
            EnsureDriver();
            if (done)
            {
                PlaceClipBank.Want(PlaceClip.Rest, p, p, true);
                return;
            }
            PlaceClipBank.Want(PlaceClip.Pull, p, p, true);
            PlaceClipBank.Want(PlaceClip.Room, p, p, false);
            for (PlaceClip c = PlaceClip.StormTakes; c < PlaceClip.ObjOpen; c++) PlaceClipBank.Want(c, p, p, false);
            for (int f = 0; f < PlaceSynth.Families; f++)
            {
                // The Well Warden turns through all four families; every other guardian keeps his own.
                if (p != (int)PlaceId.Well && f != PlaceSynth.PlaceFamily(p)) continue;
                for (PlaceClip c = PlaceClip.Casket; c < PlaceClip.Matter; c++) PlaceClipBank.Want(c, f, PlaceClipBank.Shared, false);
            }
            ObjectSounds.Warm();
        }

        /// <summary>The memory of all place and object clips that exist now, in megabytes at four bytes a sample (for a debug page).</summary>
        public static float Megabytes { get { return PlaceClipBank.Bytes / 1048576f; } }
    }
}
