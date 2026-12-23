using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the music on foot looks at a few times a second: the place, the enemies, other music. And its debug calls.</summary>
    public sealed partial class FootMusic
    {
        private const float FightRange = 46f, NearRange = 26f, HomeRange = 60f;
        private static string _forced = "";
        private static int _forcedLayer = -1;

        private readonly List<AudioSource> _others = new List<AudioSource>(8);
        private CharacterBase _lastFoe;
        private int _foes;
        private float _sinceFoe = 99f;
        private string _otherName = "";

        private void LookAround(float dt)
        {
            PlayerController p = Game.Player;
            bool playing = p != null && !p.IsDead && (Game.State == GameState.Playing || Game.State == GameState.Cutscene || Game.State == GameState.Paused);
            Vector3 at = Game.PlayerPosition;
            bool story, street;
            OtherMusic(at, dt, out story, out street);
            // The radio counts only while it can be heard; the Underheart has its own score.
            bool radio = Game.Radio != null && Game.Radio.PlayerInVehicle;
            bool ride = p != null && p.InVehicle;
            bool below = WorldBounds.IsUnderground(at) || Underheart04ESounds.SurfaceGain < 0.6f;
            _quiet = LookMusicRules.Quiet(playing, Settings.MusicVolume, radio || ride, below, story, street);
            if (!playing) { _foes = 0; _alertGoal = false; _fightGoal = false; return; }

            FootMood want = Place(at);
            if (want == _want) _wantFor += dt;
            else { _want = want; _wantFor = 0f; }

            bool near;
            int before = _foes;
            _foes = Foes(p, at, out near);
            _sinceFoe = _foes > 0 ? 0f : _sinceFoe + dt;
            bool boss = Game.Creatures != null && Game.Creatures.ActiveBoss != null && (Game.Creatures.ActiveBoss.transform.position - at).sqrMagnitude < 70f * 70f;
            bool fell = !ReferenceEquals(_lastFoe, null) && (_lastFoe == null || _lastFoe.IsDead);
            if (LookMusicRules.Closes(before, _foes, fell, _fight)) { Close(); _sinceFoe = LookMusicRules.FightLinger; }
            _fightGoal = (CombatDirector.InCombat && _sinceFoe < LookMusicRules.FightLinger) || boss;
            _alertGoal = near || (Game.Wanted != null && Game.Wanted.Stars > 0);
        }

        private static FootMood Place(Vector3 at)
        {
            bool veil = Game.Inner != null && Game.Inner.IsInner;
            District d = CityLayout.DistrictAt(at);
            float night = Game.Atmo != null ? Game.Atmo.NightFactor : 0f;
            return LookMusicRules.MoodFor(veil, AtHome(at), d == District.Frostline, CityLayout.IsWilderness(d), d == District.MirageStrip, night);
        }

        /// <summary>The lofts from the inside, or the ground around Hearthspire's core.</summary>
        private static bool AtHome(Vector3 at)
        {
            if (Game.Inhabited != null && Game.Inhabited.IsInsideVenue("lofts")) return true;
            Vector3 core;
            return Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core) && MathUtil.Flat(core - at).sqrMagnitude < HomeRange * HomeRange;
        }

        private int Foes(PlayerController p, Vector3 at, out bool near)
        {
            near = false;
            int n = 0;
            float best = float.MaxValue;
            CharacterBase last = null;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController c = NpcController.All[i];
                if (c == null || c.IsDead) continue;
                float d = (c.transform.position - at).sqrMagnitude;
                if (d > FightRange * FightRange) continue;
                if (c.State == NpcState.Fight && c.Target == p)
                {
                    n++;
                    if (d < best) { best = d; last = c; }
                }
                else if (d < NearRange * NearRange && c.IsHostileToPlayer) near = true;
            }
            for (int i = 0; i < Creature.All.Count; i++)
            {
                Creature c = Creature.All[i];
                if (c == null || c.IsDead) continue;
                float d = (c.transform.position - at).sqrMagnitude;
                if (d > FightRange * FightRange) continue;
                // One that only stalks or warns is a reason to listen, not yet a fight.
                if (c.IsEngaged && c.Mode == CreatureMode.Hunt)
                {
                    n++;
                    if (d < best) { best = d; last = c; }
                }
                else if (c.IsEngaged) near = true;
            }
            if (n > 0) _lastFoe = last;
            return n;
        }

        // Story music and street musicians are found by the names of their sources, so neither side has to know the other.
        private void OtherMusic(Vector3 at, float dt, out bool story, out bool street)
        {
            story = Time.unscaledTime < _yieldUntil;
            street = false;
            _otherName = story ? _yieldWho : "";
            _scanTimer -= dt;
            if (_scanTimer <= 0f && !_fightGoal)
            {
                _scanTimer = 4f;
                _others.Clear();
                foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                    if (s.name.StartsWith("Music ", System.StringComparison.Ordinal) || s.name == "Story music") _others.Add(s);
            }
            for (int i = 0; i < _others.Count; i++)
            {
                AudioSource s = _others[i];
                if (s == null || !s.isPlaying || s.volume < 0.02f) continue;
                if (s.spatialBlend < 0.5f) story = true;
                else if ((s.transform.position - at).sqrMagnitude < s.maxDistance * s.maxDistance * 0.72f) street = true;
                else continue;
                _otherName = s.name;
            }
        }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// Plays the piece of a word at once and keeps it, wherever he is: "day", "night", "strip", "wilds", "frost", "veil"
        /// or "home". An empty word gives the choice back to the place. Returns what happened.
        /// </summary>
        public static string DebugPlay(string word)
        {
            if (_instance == null) return "The music on foot is not running.";
            FootMood m;
            if (string.IsNullOrEmpty(word)) { _forced = ""; return "The place decides again."; }
            if (!LookMusicBook.TryFind(word, out m)) return "Unknown piece. Use day, night, strip, wilds, frost, veil or home.";
            _forced = word;
            if (_instance._hasMood && _instance._mood == m && !_instance._calmOn) _instance._startAt = 0f;
            return LookMusicBook.Of(m).Name + " comes in a moment.";
        }

        /// <summary>Holds a layer: "calm", "alert" or "fight". An empty word lets the enemies decide again.</summary>
        public static string DebugLayer(string word)
        {
            switch ((word ?? "").ToLowerInvariant())
            {
                case "calm": _forcedLayer = 0; break;
                case "alert": _forcedLayer = 1; break;
                case "fight": _forcedLayer = 2; break;
                default: _forcedLayer = -1; break;
            }
            return _forcedLayer < 0 ? "The enemies decide again." : "Held: " + word;
        }

        /// <summary>Plays the closing chord of the piece that is loaded.</summary>
        public static void DebugEnd() { if (_instance != null) _instance.Close(); }

        /// <summary>One line: which piece, which layers, how loud, and why it plays or keeps quiet.</summary>
        public static string DebugLine()
        {
            FootMusic m = _instance;
            if (m == null) return "Music on foot: not running.";
            if (m._broken) return "Music on foot: stopped after an error (see the log).";
            StringBuilder b = new StringBuilder("Music on foot: ", 256);
            if (!m._hasMood) b.Append("nothing loaded yet");
            else
            {
                b.Append(LookMusicBook.Of(m._mood).Name).Append(" (").Append(m._mood).Append(')');
                if (m._leaving) b.Append(", leaving for ").Append(m._want);
                else if (m._calmOn) b.Append(", plays, ").Append(Mathf.Max(0f, (float)(m._calmEnd - AudioSettings.dspTime)).ToString("0")).Append(" s left");
                else if (!m._calmReady) b.Append(", being made (").Append(m._job != null ? m._job.Part.ToString() : "waiting").Append(')');
                else b.Append(", only the world for ").Append(Mathf.Max(0f, m._startAt - m._clock).ToString("0")).Append(" s");
            }
            b.Append("; calm ").Append(m._src[0].volume.ToString("0.00")).Append(" alert ").Append(m._src[1].volume.ToString("0.00")).Append(" fight ").Append(m._src[2].volume.ToString("0.00"));
            b.Append("; foes ").Append(m._foes).Append(m._fightGoal ? ", fight" : (m._alertGoal ? ", alert" : ", calm"));
            b.Append("; ").Append(LookMusicRules.Words(m._quiet));
            if (m._otherName.Length > 0) b.Append(" [").Append(m._otherName).Append(']');
            if (Time.unscaledTime < _speechUntil) b.Append("; quiet under speech");
            if (_forced.Length > 0) b.Append("; held on ").Append(_forced);
            return b.ToString();
        }
    }
}
