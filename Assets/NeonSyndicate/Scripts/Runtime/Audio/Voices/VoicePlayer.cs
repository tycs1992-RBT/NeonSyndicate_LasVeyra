using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Gives every line on the screen its voice: recorded English from Resources/Sound/Voices, loaded in the background. The
    /// HUD and the ending say what is shown; SpeechCast knows who speaks and SpokenLines which recording it is. The voice
    /// comes from the head of the speaker when he stands near, else from everywhere. A line that is skipped or replaced fades
    /// within a blink. A line without a recording is only text. While somebody speaks, music that multiplies with MusicShare
    /// and effects that multiply with EffectShare step back, and in a fight a voice calls louder.
    /// </summary>
    public sealed partial class VoicePlayer : MonoBehaviour
    {
        /// <summary>At most this many recordings are kept in memory (a sentence is about 40 KB).</summary>
        public const int MostClips = 24;
        /// <summary>The music keeps this share of its loudness while somebody speaks.</summary>
        public const float SpeechShare = 0.75f;
        /// <summary>The effects keep this share of their loudness while somebody speaks to him.</summary>
        public const float EffectSpeechShare = 0.38f;
        /// <summary>In a fight a voice is this much louder.</summary>
        public const float FightLift = 1.6f;

        private const float Near = 25f, SkipFade = 0.08f, TooLate = 1.5f;
        private const string SampleLine = "This is how I sound now. Good enough?";

        private static VoicePlayer _live;
        private static float _share = 1f, _effects = 1f;

        /// <summary>A recording, on its way or ready.</summary>
        private sealed class Kept { public string Key; public ResourceRequest Request; public AudioClip Clip; public int Used; public bool Lost; }

        /// <summary>One source, and whose head it follows.</summary>
        private sealed class Mouth { public AudioSource Source; public CharacterBase Who; public Kept Voice; public string Line; public float Level, Fade, Left, Gain; public bool Ending, Street; }

        /// <summary>A line that waits for its recording.</summary>
        private sealed class Wish { public Kept Voice; public string Line; public float Age, Gain; public CharacterBase Who; public bool Street; }

        private readonly Mouth[] _mouths = new Mouth[3];
        private readonly List<Kept> _kept = new List<Kept>(MostClips);
        private readonly Dictionary<string, VoiceBody> _met = new Dictionary<string, VoiceBody>();
        private Wish _wish;
        private Mouth _talking;
        private int _uses, _lost, _played;
        private float _heard = -1f, _sampleIn, _saidUntil, _lift = 1f;
        private string _said;
        private bool _broken;

        /// <summary>What the music multiplies its volume with: 1, and 0.75 while somebody speaks, with soft ramps.</summary>
        public static float MusicShare { get { return _share; } }

        /// <summary>What the effects multiply their volume with: 1, and EffectSpeechShare while somebody speaks to him, with quick ramps.</summary>
        public static float EffectShare { get { return _effects; } }

        /// <summary>True while a line is spoken or its recording is on the way (callers in the street do not count).</summary>
        public static bool Speaking
        {
            get
            {
                if (_live == null || _live._broken) return false;
                if (_live._wish != null && !_live._wish.Street) return true;
                for (int i = 0; i < _live._mouths.Length; i++)
                {
                    Mouth m = _live._mouths[i];
                    if (m != null && m.Voice != null && !m.Ending && !m.Street) return true;
                }
                return false;
            }
        }

        /// <summary>True while the pause holds a voice in the middle of its line: the text on the screen waits with it.</summary>
        public static bool Waits
        {
            get
            {
                if (_live == null || _live._broken || !GameTime.Paused) return false;
                Mouth m = _live._talking;
                return m != null && m.Voice != null && !m.Ending && !m.Source.ignoreListenerPause;
            }
        }

        // The self-playing test walk and the photo tools read no lines, and a voice at zero says nothing.
        private static bool Off { get { return Settings.VoiceVolume <= 0f || StoryWalk.Busy || LookShots.Busy || QaTools.Busy; } }

        /// <summary>Clears everything (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _live = null;
            _share = 1f;
            _effects = 1f;
            SpokenLines.ResetStatics();
        }

        /// <summary>Makes the sources and reads the list of recordings. No recording is loaded before the first line.</summary>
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
            TextAsset list = Resources.Load<TextAsset>(SpokenLines.Index);
            int count = SpokenLines.Read(list != null ? list.text : null);
            if (list != null) Resources.UnloadAsset(list);
            Log.Info(count > 0 ? "Voices: " + count + " recorded lines." : "Voices: no recordings on this computer, spoken lines are text only.");
        }

        private void OnDestroy()
        {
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

        /// <summary>
        /// How long a line must stand on the screen: as long as was asked, but at least its recording and a breath. Everything
        /// that waits for a spoken line asks here first.
        /// </summary>
        public static float Stay(string speaker, string line, float seconds)
        {
            VoicePlayer v = _live;
            if (v == null || v._broken || SpokenLines.Count == 0 || Off) return seconds;
            NpcController who;
            float length;
            SpokenLines.Find(speaker, v.BodyOf(speaker, out who), line, out length);
            return SpokenLines.Stay(seconds, length);
        }

        /// <summary>This line comes next: its recording is loaded now, so it starts without a gap.</summary>
        public static void Soon(string speaker, string line)
        {
            VoicePlayer v = _live;
            if (v == null || v._broken || SpokenLines.Count == 0 || Off) return;
            NpcController who;
            float length;
            string id = SpokenLines.Find(speaker, v.BodyOf(speaker, out who), line, out length);
            if (id.Length > 0) v.Take(SpokenLines.Key(id, line));
        }

        /// <summary>The line is gone: whoever speaks stops within a blink.</summary>
        public static void Quiet()
        {
            if (_live == null) return;
            _live.Hush(true);
            _live._said = null;
        }

        private void Break(Exception e)
        {
            _broken = true;
            _share = 1f;
            _effects = 1f;
            Log.Exception("Voices", e);
            for (int i = 0; i < _mouths.Length; i++) if (_mouths[i] != null && _mouths[i].Source != null) _mouths[i].Source.Stop();
        }

        // Ends the voices of a conversation, and on request also the caller in the street whose words stand on the screen.
        private void Hush(bool all)
        {
            if (_wish != null && (all || !_wish.Street)) _wish = null;
            for (int i = 0; i < _mouths.Length; i++)
            {
                Mouth m = _mouths[i];
                if (m.Voice != null && (!m.Street || all && m.Line == _said)) End(m, SkipFade);
            }
        }

        private static void End(Mouth m, float seconds)
        {
            if (m.Ending) return;
            m.Ending = true;
            m.Fade = 1f / Mathf.Max(0.01f, seconds);
        }

        private void Ask(string speaker, string line, float seconds)
        {
            if (string.IsNullOrEmpty(speaker) || string.IsNullOrEmpty(line) || Off)
            {
                Hush(true);
                return;
            }
            // The same line once more while it still stands there: it was said already.
            string said = speaker + ": " + line;
            bool again = said == _said && Time.unscaledTime < _saidUntil;
            _saidUntil = Time.unscaledTime + seconds;
            if (again) return;
            NpcController who;
            VoiceBody body = BodyOf(speaker, out who);
            SpeechVoice voice = SpeechCast.Of(speaker, body);
            // Two people of a conversation never talk at the same time; somebody who calls in the street may.
            bool street = who != null && !voice.Named;
            if (!street) Hush(false);
            _said = said;
            float length;
            string id = SpokenLines.Find(speaker, body, line, out length);
            if (id.Length == 0)
            {
                if (SpokenLines.Count > 0) Miss(said);
                return;
            }
            // Somebody standing there is a little louder: his voice loses on the way. Papers are read quietly.
            float gain = (who != null ? 1f : 0.8f) * (voice.Quiet ? 0.72f : 1f);
            if (street && _wish != null && !_wish.Street) return;
            _wish = new Wish { Voice = Take(SpokenLines.Key(id, line)), Line = said, Who = who, Gain = gain, Street = street };
            Begin();
        }

        // ------------------------------------------------------------------ who speaks

        // The person who stands near under this name, and what is known about the body (also from an earlier meeting).
        private VoiceBody BodyOf(string speaker, out NpcController who)
        {
            VoiceWay way;
            string name = SpeechCast.Person(speaker, out way);
            who = SpeechCast.Remote(speaker) ? null : Find(name);
            VoiceBody body;
            if (who != null) _met[name] = body = Body(who);
            else _met.TryGetValue(name, out body);
            return body;
        }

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
                Creature = a.Creature != HumanoidCreature.None,
                Seed = Mathf.RoundToInt(a.Height * 4096f) * 31 + Mathf.RoundToInt(a.Bulk * 4096f)
            };
        }

        // ------------------------------------------------------------------ recordings

        // The recording with this key: one that is kept, or one that is sent for now.
        private Kept Take(string key)
        {
            for (int i = 0; i < _kept.Count; i++)
            {
                if (_kept[i].Key != key) continue;
                _kept[i].Used = ++_uses;
                return _kept[i];
            }
            while (_kept.Count >= MostClips && Forget()) { }
            Kept k = new Kept { Key = key, Used = ++_uses, Request = Resources.LoadAsync<AudioClip>(SpokenLines.Folder + key) };
            _kept.Add(k);
            return k;
        }

        // Asks how far a recording is. True when it can sound now.
        private bool Ready(Kept k)
        {
            if (k.Lost) return false;
            if (k.Request != null)
            {
                if (!k.Request.isDone) return false;
                k.Clip = k.Request.asset as AudioClip;
                k.Request = null;
                if (k.Clip == null) { Lose(k); return false; }
                if (k.Clip.loadState == AudioDataLoadState.Unloaded) k.Clip.LoadAudioData();
            }
            if (k.Clip == null || k.Clip.loadState == AudioDataLoadState.Failed) { Lose(k); return false; }
            return k.Clip.loadState == AudioDataLoadState.Loaded;
        }

        // The list names a recording that is not there. A copy of the game without the sound files says so once and stays calm.
        private void Lose(Kept k)
        {
            k.Lost = true;
            SpokenLines.Drop(k.Key);
            if (++_lost == 1) Log.Info("Voices: the list names recordings that are not on this computer. Their lines are text only.");
            if (_lost >= 3 && _played == 0) SpokenLines.ResetStatics();
        }

        // Lets go of the recording nobody wanted for the longest time. False when all are in use.
        private bool Forget()
        {
            int old = -1;
            for (int i = 0; i < _kept.Count; i++)
            {
                bool used = _wish != null && _wish.Voice == _kept[i] || _kept[i].Request != null;
                for (int j = 0; j < _mouths.Length; j++) used |= _mouths[j].Voice == _kept[i];
                if (!used && (old < 0 || _kept[i].Used < _kept[old].Used)) old = i;
            }
            if (old < 0) return false;
            if (_kept[old].Clip != null) Resources.UnloadAsset(_kept[old].Clip);
            _kept.RemoveAt(old);
            return true;
        }

        // ------------------------------------------------------------------ playing

        // Starts the line that waits as soon as its recording is there.
        private void Begin()
        {
            Wish w = _wish;
            if (w == null) return;
            if (Ready(w.Voice)) { _wish = null; Play(w); }
            else if (w.Voice.Lost || w.Age > TooLate) _wish = null;
        }

        private void Play(Wish w)
        {
            Mouth m = _mouths[0];
            for (int i = 0; i < _mouths.Length; i++)
            {
                if (_mouths[i].Voice == null) { m = _mouths[i]; break; }
                if (_mouths[i].Level < m.Level) m = _mouths[i];
            }
            AudioSource s = m.Source;
            s.Stop();
            m.Voice = w.Voice;
            m.Line = w.Line;
            m.Who = w.Who;
            m.Level = 1f;
            m.Ending = false;
            m.Left = w.Voice.Clip.length;
            m.Gain = w.Gain;
            m.Street = w.Street;
            s.clip = w.Voice.Clip;
            s.spatialBlend = w.Who != null ? 0.8f : 0f;
            // A line can be shown while a menu or a card holds the game: then the voice does not wait for it.
            s.ignoreListenerPause = GameTime.Paused;
            _talking = m;
            _played++;
            Follow(m);
            s.Play();
        }

        private void Follow(Mouth m)
        {
            if (m.Who != null) m.Source.transform.position = m.Who.HeadPosition;
            m.Source.volume = Settings.VoiceVolume * m.Level * m.Gain * _lift;
            // Slow motion only colours a voice a little: the words must stay words, and no longer than their line.
            m.Source.pitch = Mathf.Lerp(0.95f, 1f, GameTime.Scale);
        }

        private void Update()
        {
            if (_broken) return;
            try { Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f)); }
            catch (Exception e) { Break(e); }
        }

        private void Tick(float dt)
        {
            if (_wish != null)
            {
                _wish.Age += dt;
                Begin();
            }
            _lift = Mathf.MoveTowards(_lift, CombatDirector.InCombat ? FightLift : 1f, dt * 0.8f);
            bool speech = false, toHim = _wish != null && !_wish.Street;
            for (int i = 0; i < _mouths.Length; i++)
            {
                Mouth m = _mouths[i];
                if (m.Voice == null) continue;
                if (!GameTime.Paused || m.Source.ignoreListenerPause) m.Left -= dt * m.Source.pitch;
                if (m.Ending) m.Level = Mathf.MoveTowards(m.Level, 0f, m.Fade * dt);
                if (m.Level <= 0f || m.Left <= -0.05f || Settings.VoiceVolume <= 0f)
                {
                    m.Source.Stop();
                    m.Source.clip = null;
                    m.Voice = null;
                    m.Who = null;
                    continue;
                }
                Follow(m);
                speech |= !m.Ending;
                // A voice that a pause holds in the middle of its line covers nothing.
                toHim |= !m.Ending && !m.Street && (!GameTime.Paused || m.Source.ignoreListenerPause);
            }
            _effects = Mathf.MoveTowards(_effects, toHim ? EffectSpeechShare : 1f, dt * (toHim ? 5f : 1.2f));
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
