using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Gives every line on the screen its voice. The HUD and the ending say what is shown and when it goes; the murmur is
    /// worked out on a worker thread (a few milliseconds), and plays at the head of the speaker when he stands near, else
    /// from everywhere. A line that is skipped or replaced fades within a blink. VoiceCast knows who sounds how, VoiceSynth
    /// makes the sound. Music that multiplies with MusicShare steps back a little while somebody speaks.
    /// </summary>
    public sealed partial class VoicePlayer : MonoBehaviour
    {
        /// <summary>At most this many finished voices are kept.</summary>
        public const int MostClips = 24;
        /// <summary>And at most this many bytes of them (the work room of the synthesizer, about 1.4 MB, comes on top).</summary>
        public const int MostBytes = 10500000;
        /// <summary>The music keeps this share of its loudness while somebody speaks.</summary>
        public const float SpeechShare = 0.75f;

        private const float Near = 25f, SkipFade = 0.08f, TooLate = 1.2f;
        private const string SampleLine = "This is how I sound now. Good enough?";

        private static VoicePlayer _live;
        private static float _share = 1f;

        /// <summary>A finished voice that may be wanted again.</summary>
        private sealed class Kept { public string Key; public AudioClip Clip; public int Bytes, Used; public float Seconds; }

        /// <summary>One source, and whose head it follows.</summary>
        private sealed class Mouth { public AudioSource Source; public CharacterBase Who; public Kept Voice; public float Level, Fade, Left, Shown, Gain; public bool Ending; }

        /// <summary>A line that wants a voice.</summary>
        private sealed class Wish { public string Key, Text; public VoiceProfile Voice; public float Seconds, Age; public CharacterBase Who; }

        private readonly Mouth[] _mouths = new Mouth[3];
        private readonly List<Kept> _kept = new List<Kept>(MostClips);
        private readonly Dictionary<string, VoiceBody> _met = new Dictionary<string, VoiceBody>();
        private readonly VoiceSynth _synth = new VoiceSynth();
        private Wish _wish, _making;
        private Mouth _talking;
        private volatile bool _done;
        private volatile string _error;
        private int _count, _bytes, _uses, _errors;
        private float _made, _heard = -1f, _sampleIn, _saidUntil;
        private string _said;
        private bool _broken;

        /// <summary>What the music multiplies its volume with: 1, and 0.75 while somebody speaks, with soft ramps.</summary>
        public static float MusicShare { get { return _share; } }

        /// <summary>Clears everything (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _live = null;
            _share = 1f;
        }

        /// <summary>Makes the sources. No sound is worked out before the first line.</summary>
        public void Init()
        {
            _live = this;
            for (int i = 0; i < _mouths.Length; i++)
            {
                GameObject go = new GameObject("Voice " + i);
                go.transform.SetParent(transform, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.priority = 20;
                s.dopplerLevel = 0f;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = 6f;
                s.maxDistance = 60f;
                s.spread = 50f;
                _mouths[i] = new Mouth { Source = s };
            }
        }

        private void OnDestroy()
        {
            _synth.Stop = true;
            for (int i = 0; i < _kept.Count; i++) if (_kept[i].Clip != null) Destroy(_kept[i].Clip);
            _kept.Clear();
            if (_live == this) ResetStatics();
        }

        // ------------------------------------------------------------------ what others can say

        /// <summary>A line appears on the screen for so many seconds (called by the HUD and the ending).</summary>
        public static void Line(string speaker, string line, float seconds)
        {
            VoicePlayer v = _live;
            if (v == null || v._broken) return;
            try { v.Ask(speaker, line, seconds); }
            catch (Exception e) { v.Break(e); }
        }

        /// <summary>The line is gone: whoever speaks stops within a blink.</summary>
        public static void Quiet()
        {
            if (_live != null) _live.Hush();
        }

        private void Break(Exception e)
        {
            _broken = true;
            _share = 1f;
            Log.Exception("Voices", e);
            for (int i = 0; i < _mouths.Length; i++) if (_mouths[i] != null && _mouths[i].Source != null) _mouths[i].Source.Stop();
        }

        private void Hush()
        {
            _wish = null;
            _said = null;
            if (_making != null) _synth.Stop = true;
            for (int i = 0; i < _mouths.Length; i++) if (_mouths[i].Voice != null) End(_mouths[i], SkipFade);
        }

        private static void End(Mouth m, float seconds)
        {
            if (m.Ending) return;
            m.Ending = true;
            m.Fade = 1f / Mathf.Max(0.01f, seconds);
        }

        private void Ask(string speaker, string line, float seconds)
        {
            // The self-playing test walk and the photo tools read no lines.
            if (string.IsNullOrEmpty(speaker) || string.IsNullOrEmpty(line) || Settings.VoiceVolume <= 0f || StoryWalk.Busy || LookShots.Busy || QaTools.Busy)
            {
                Hush();
                return;
            }
            VoiceWay way;
            string name = VoiceCast.Person(speaker, out way);
            NpcController who = VoiceCast.Remote(speaker) ? null : Find(name);
            VoiceBody body;
            if (who != null) _met[name] = body = Body(who);
            else _met.TryGetValue(name, out body);
            bool call = who == null && Game.Phone != null && Game.Phone.IsOpen && name != "Malik";
            VoiceProfile voice = VoiceCast.Of(speaker, body, call);
            float shown = Mathf.Floor(seconds * 10f) * 0.1f;
            string key = voice.Seed + "/" + (int)voice.Way + "/" + shown.ToString("0.0") + "/" + line;
            // The same line once more while it still stands there: it was said already.
            bool again = key == _said && Time.unscaledTime < _saidUntil;
            _saidUntil = Time.unscaledTime + shown;
            if (again) return;
            Hush();
            _said = key;
            _wish = new Wish { Key = key, Text = line, Voice = voice, Seconds = shown, Who = who };
            for (int i = 0; i < _kept.Count; i++)
            {
                if (_kept[i].Key != key) continue;
                Play(_kept[i], _wish);
                _wish = null;
                return;
            }
            Begin(_wish);
        }

        // ------------------------------------------------------------------ who speaks

        private static NpcController Find(string name)
        {
            if (Game.Player == null) return null;
            Vector3 me = Game.Player.transform.position, eye = Game.Cam != null ? Game.Cam.transform.position : me;
            NpcController best = null;
            float least = Near * Near;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.IsDead || n.DisplayName != name) continue;
                Vector3 p = n.transform.position;
                float d = Mathf.Min((p - me).sqrMagnitude, (p - eye).sqrMagnitude);
                if (d >= least) continue;
                least = d;
                best = n;
            }
            return best;
        }

        private static VoiceBody Body(NpcController n)
        {
            if (n.Rig == null) return new VoiceBody();
            Appearance a = n.Rig.Look;
            return new VoiceBody
            {
                Known = true, Female = a.Female, Child = a.Age == AgeClass.Child, Elder = a.Age == AgeClass.Elder,
                Creature = a.Creature != HumanoidCreature.None, Size = a.Height * a.Bulk,
                Seed = Mathf.RoundToInt(a.Height * 4096f) * 31 + Mathf.RoundToInt(a.Bulk * 4096f)
            };
        }

        // ------------------------------------------------------------------ making the sound

        private void Begin(Wish w)
        {
            if (_making != null) return; // It stops within a millisecond; Update starts this one then.
            _making = w;
            _done = false;
            _error = null;
            _synth.Stop = false;
            if (!ThreadPool.QueueUserWorkItem(Make, w)) Make(w);
        }

        private void Make(object state)
        {
            Wish w = (Wish)state;
            Stopwatch clock = Stopwatch.StartNew();
            try { _count = _synth.Render(w.Voice, w.Text, w.Seconds); }
            catch (Exception e) { _count = 0; _error = e.ToString(); }
            _made = (float)clock.Elapsed.TotalMilliseconds;
            _done = true;
        }

        private void Collect()
        {
            if (_making == null || !_done) return;
            Wish w = _making;
            _making = null;
            if (_error != null)
            {
                // One line without a voice is no harm; a habit of it is.
                if (++_errors > 3) throw new InvalidOperationException(_error);
                Log.Warn("Voices: no sound for a line of " + w.Text.Length + " letters. " + _error);
            }
            if (_wish != w)
            {
                if (_wish != null) Begin(_wish);
                return;
            }
            _wish = null;
            if (_count > 0 && w.Age < TooLate) Play(Keep(w.Key, _count), w);
        }

        private Kept Keep(string key, int count)
        {
            int bytes = count * sizeof(float);
            while ((_kept.Count >= MostClips || _bytes + bytes > MostBytes) && Forget()) { }
            AudioClip clip = AudioClip.Create("Voice", count, 1, VoiceSynth.Rate, false);
            clip.SetData(new ReadOnlySpan<float>(_synth.Samples, 0, count), 0);
            Kept k = new Kept { Key = key, Clip = clip, Bytes = bytes, Seconds = count / (float)VoiceSynth.Rate };
            _kept.Add(k);
            _bytes += bytes;
            return k;
        }

        // Lets go of the voice nobody wanted for the longest time. False when all are speaking.
        private bool Forget()
        {
            int old = -1;
            for (int i = 0; i < _kept.Count; i++)
            {
                bool speaks = false;
                for (int j = 0; j < _mouths.Length; j++) speaks |= _mouths[j].Voice == _kept[i];
                if (!speaks && (old < 0 || _kept[i].Used < _kept[old].Used)) old = i;
            }
            if (old < 0) return false;
            _bytes -= _kept[old].Bytes;
            if (_kept[old].Clip != null) Destroy(_kept[old].Clip);
            _kept.RemoveAt(old);
            return true;
        }

        // ------------------------------------------------------------------ playing

        private void Play(Kept k, Wish w)
        {
            Mouth m = _mouths[0];
            for (int i = 0; i < _mouths.Length; i++)
            {
                if (_mouths[i].Voice == null) { m = _mouths[i]; break; }
                if (_mouths[i].Level < m.Level) m = _mouths[i];
            }
            AudioSource s = m.Source;
            s.Stop();
            k.Used = ++_uses;
            m.Voice = k;
            m.Who = w.Who;
            m.Level = 1f;
            m.Ending = false;
            m.Left = k.Seconds;
            m.Shown = w.Seconds - w.Age;
            // Somebody standing there is a little louder: his voice loses on the way.
            m.Gain = w.Who != null ? 1f : 0.8f;
            s.clip = k.Clip;
            s.spatialBlend = w.Who != null ? 0.8f : 0f;
            // A line can be shown while a menu or a card holds the game: then the voice does not wait for it.
            s.ignoreListenerPause = GameTime.Paused;
            _talking = m;
            Follow(m);
            s.Play();
        }

        private void Follow(Mouth m)
        {
            if (m.Who != null) m.Source.transform.position = m.Who.HeadPosition;
            m.Source.volume = Settings.VoiceVolume * m.Level * m.Gain;
            m.Source.pitch = Mathf.Lerp(0.74f, 1f, GameTime.Scale);
        }

        private void Update()
        {
            if (_broken) return;
            try { Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f)); }
            catch (Exception e) { Break(e); }
        }

        private void Tick(float dt)
        {
            if (_wish != null) _wish.Age += dt;
            Collect();
            bool speech = false;
            for (int i = 0; i < _mouths.Length; i++)
            {
                Mouth m = _mouths[i];
                if (m.Voice == null) continue;
                // The line on the screen also runs out while the game is paused; the voice then waits.
                m.Shown -= dt;
                if (!GameTime.Paused || m.Source.ignoreListenerPause) m.Left -= dt * m.Source.pitch;
                if (m.Shown < VoiceRules.Spare) End(m, 0.12f);
                if (m.Ending) m.Level = Mathf.MoveTowards(m.Level, 0f, m.Fade * dt);
                if (m.Level <= 0f || m.Left <= 0f || Settings.VoiceVolume <= 0f)
                {
                    m.Source.Stop();
                    m.Source.clip = null;
                    m.Voice = null;
                    m.Who = null;
                    continue;
                }
                Follow(m);
                speech |= !m.Ending;
            }
            _share = Mathf.MoveTowards(_share, speech ? SpeechShare : 1f, dt * (speech ? 1f : 0.3f));
            Sample(dt);
            Parade();
        }

        // The slider moved: Malik says a word, so the ear can judge it.
        private void Sample(float dt)
        {
            float v = Settings.VoiceVolume;
            if (_heard < 0f) _heard = v;
            if (Mathf.Abs(v - _heard) > 0.004f)
            {
                _heard = v;
                _sampleIn = 0.35f;
            }
            else if (_sampleIn > 0f)
            {
                _sampleIn -= dt;
                if (_sampleIn > 0f || (!GameTime.Paused && Game.State != GameState.Title)) return;
                if (_talking == null || _talking.Voice == null) _said = null;
                Ask("Malik", SampleLine, 3f);
            }
        }
    }
}
