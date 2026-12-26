using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The beds: at most two looping voices at once. The far voice carries the pull of the nearest place (or its bed of
    /// rest, or the chord of the Reliquary when he stands in the hall), the near voice the room tone of the place he is
    /// in. Both follow the effects volume of the settings, fade instead of cutting, and are silent while the game is paused.
    /// </summary>
    public static partial class PlaceSounds
    {
        private sealed class BedVoice
        {
            public AudioSource Source;
            public PlaceClip Clip;
            public int Index = -1;
            public float Level;
        }

        private static readonly Transform[] _site = new Transform[PlaceSynth.Places];
        private static readonly bool[] _known = new bool[PlaceSynth.Places];
        private static readonly bool[] _done = new bool[PlaceSynth.Places];
        private static readonly bool[] _warm = new bool[PlaceSynth.Places];
        private static BedVoice _far, _near;
        private static GameObject _root;
        private static Transform _hall;
        private static int _mask, _newest = -1, _heardNewest = -1;

        private static void ResetBeds()
        {
            for (int i = 0; i < PlaceSynth.Places; i++)
            {
                _site[i] = null;
                _known[i] = _done[i] = _warm[i] = false;
            }
            _far = null;
            _near = null;
            _root = null;
            _hall = null;
            _mask = 0;
            _newest = _heardNewest = -1;
        }

        /// <summary>
        /// Tells where a place stands and whether its Artifact was taken. Call it once when the place is built and again
        /// when it is done (calling it every frame is harmless). From then on the place is heard by itself: its pull
        /// from 500 m, its room tone inside, or its quiet bed of rest. A null transform takes the place away.
        /// </summary>
        public static void Bed(PlaceId id, Transform at, bool done)
        {
            int p = Place(id);
            if (_done[p] != done) _warm[p] = false;
            _site[p] = at;
            _known[p] = at != null;
            _done[p] = done;
            if (at != null) EnsureDriver();
        }

        /// <summary>
        /// Tells where the Reliquary stands and what it holds: owned has a bit for each Artifact, newest is the one just
        /// brought home (-1 for none). In the hall the tones of the owned ones sound as one slow chord; the newest is
        /// struck once as he walks in.
        /// </summary>
        public static void Reliquary(Transform hall, int owned, int newest)
        {
            _hall = hall;
            _mask = owned & 0xFFF;
            _newest = newest;
            if (newest < 0) _heardNewest = -1;
            if (hall != null) EnsureDriver();
        }

        private static void EnsureDriver()
        {
            if (_root != null) return;
            _root = new GameObject("Place Sounds");
            _root.AddComponent<PlaceSoundsDriver>();
            _far = NewVoice("Far bed", 1f);
            _near = NewVoice("Room tone", 0.35f);
        }

        private static BedVoice NewVoice(string name, float inWorld)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(_root.transform, false);
            AudioSource s = g.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = inWorld;
            s.dopplerLevel = 0f;
            // The loudness over distance is ours (PlaceSynth.PullGain and friends); the engine only says where it comes from.
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 20000f;
            s.maxDistance = 20001f;
            s.volume = 0f;
            s.priority = 40;
            return new BedVoice { Source = s };
        }

        private static bool BedPlays(AudioClip clip)
        {
            return (_far != null && _far.Source != null && _far.Source.clip == clip) || (_near != null && _near.Source != null && _near.Source.clip == clip);
        }

        /// <summary>Called by the driver each frame, in real time.</summary>
        internal static void Tick(float dt)
        {
            PlaceClipBank.Step(BedPlays);
            TickRow(dt);
            if (_far == null || _far.Source == null || _near == null || _near.Source == null) return;
            Transform ear = Game.Cam != null ? Game.Cam.transform : null;
            bool quiet = ear == null || Time.timeScale <= 0f || Game.State != GameState.Playing;
            Vector3 here = ear != null ? ear.position : Vector3.zero;

            int best = -1;
            float bestMetres = float.MaxValue;
            for (int p = 0; p < PlaceSynth.Places; p++)
            {
                if (!_known[p]) continue;
                if (_site[p] == null) { _known[p] = false; continue; }
                float metres = Vector3.Distance(here, _site[p].position);
                if (metres < bestMetres) { bestMetres = metres; best = p; }
                if (ear == null) continue;
                // A place he left gives its clips back; one he nears gets them long before he is there.
                if (metres > PlaceSynth.PullReach + 240f && _warm[p]) { _warm[p] = false; PlaceClipBank.Doom(p, null); }
                else if (metres < 250f && !_warm[p]) { _warm[p] = true; Warm((PlaceId)p, _done[p]); }
            }

            float hall = 0f;
            if (_hall != null && _mask != 0 && ear != null) hall = PlaceSynth.HallGain(Vector3.Distance(here, _hall.position));

            PlaceClip farClip = PlaceClip.Pull;
            int farIndex = -1, nearIndex = -1;
            float farGain = 0f, nearGain = 0f;
            Vector3 farAt = here, nearAt = here;
            if (hall > 0f)
            {
                farClip = PlaceClip.RelicChord;
                farIndex = _mask;
                farGain = hall;
                farAt = _hall.position + Vector3.up * 2f;
                if (_newest >= 0 && _newest != _heardNewest && hall > 0.5f && PlaceClipBank.Has(PlaceClip.RelicTone, _newest))
                {
                    _heardNewest = _newest;
                    RelicTone(_newest, farAt);
                }
                else if (_newest >= 0 && _newest != _heardNewest) PlaceClipBank.Want(PlaceClip.RelicTone, _newest, PlaceClipBank.Tone, true);
            }
            else if (best >= 0 && ear != null)
            {
                farAt = nearAt = _site[best].position + Vector3.up * 3f;
                if (_done[best])
                {
                    farClip = PlaceClip.Rest;
                    farGain = PlaceSynth.RestGain(bestMetres);
                    if (bestMetres < PlaceSynth.RestReach + 60f) farIndex = best;
                }
                else
                {
                    farGain = PlaceSynth.PullGain(bestMetres) * PlaceSynth.Gust(Time.unscaledTime);
                    // The Well waits: its call steps back while he looks straight at it.
                    if (best == (int)PlaceId.Well && bestMetres > 60f && Vector3.Dot(ear.forward, (farAt - here).normalized) > 0.9f) farGain *= 0.6f;
                    if (bestMetres < PlaceSynth.PullReach + 80f) farIndex = best;
                    nearGain = PlaceSynth.RoomGain(bestMetres);
                    if (bestMetres < PlaceSynth.RoomStarts + 60f) nearIndex = best;
                }
            }
            if (quiet) farGain = nearGain = 0f;
            if (RowBed(ref farClip, ref farIndex)) { farGain = quiet ? 0f : 1f; nearGain = 0f; farAt = here; }
            Drive(_far, farClip, farIndex, farClip == PlaceClip.RelicChord ? PlaceClipBank.Chord : farIndex, farGain, farAt, dt);
            Drive(_near, PlaceClip.Room, nearIndex, nearIndex, nearGain, nearAt, dt);
        }

        /// <summary>Moves one voice towards the clip and loudness wanted: down to silence first when the clip changes, then up again.</summary>
        private static void Drive(BedVoice v, PlaceClip clip, int index, int owner, float gain, Vector3 at, float dt)
        {
            bool same = index >= 0 && v.Index == index && v.Clip == clip && v.Source.clip != null;
            float goal = same ? Mathf.Clamp01(gain) : 0f;
            v.Level = Mathf.MoveTowards(v.Level, goal, dt * (goal > v.Level ? 0.5f : 0.9f));
            if (!same && v.Level <= 0.0005f)
            {
                if (v.Source.isPlaying) v.Source.Stop();
                v.Source.clip = null;
                v.Index = -1;
                if (index >= 0)
                {
                    if (clip == PlaceClip.RelicChord) PlaceClipBank.Doom(PlaceClipBank.Chord, null);
                    AudioClip made = PlaceClipBank.Get(clip, index, owner, true);
                    if (made != null)
                    {
                        v.Source.clip = made;
                        v.Clip = clip;
                        v.Index = index;
                        v.Source.Play();
                    }
                }
            }
            if (v.Source.clip != null) v.Source.transform.position = at;
            v.Source.volume = v.Level * 0.9f * Settings.SfxVolume * RecordedSounds.LevelOf(v.Source.clip);
        }
    }

    /// <summary>Ticks the place sounds every frame in real time. Lives on the "Place Sounds" object PlaceSounds creates on first need.</summary>
    public sealed class PlaceSoundsDriver : MonoBehaviour
    {
        private void Update()
        {
            PlaceSounds.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        }
    }
}
