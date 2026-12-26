using System;
using System.Threading;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Plays the blows: the air when he swings, what the weapon meets and the weight behind it when it lands, a trailing
    /// sound when it meets nothing, a ring for charged hits, three clangs for the guard and the long sound of a finisher.
    /// Single swings and punches of everybody else come through Take. LookBlowRules has the rules and the recipes. While
    /// the clips are being made every call answers false and the old sound plays.
    /// </summary>
    public sealed class BlowSounds : MonoBehaviour
    {
        private static readonly int Sets = Enum.GetValues(typeof(BlowSet)).Length;
        private static BlowSounds _live;

        private AudioClip[] _clips;
        private int[] _last;
        private float[][] _made;
        private volatile bool _madeAll;
        private volatile string _error;
        private int _handed;
        private bool _ready;
        private float _missAt, _charge, _guardAt = -1f;
        private bool _missHeavy;
        private CharacterHealth _own;
        // The last blow, for the debug line only: a word and what met what.
        private string _said = "no blow yet";
        private MeleeClass _saidClass;
        private BlowSet _saidBody;

        /// <summary>Clears everything (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _live = null;
        }

        /// <summary>Starts making the clips on a worker thread.</summary>
        public void Init()
        {
            _live = this;
            _clips = new AudioClip[Sets * LookBlowRules.Variations];
            _last = new int[Sets];
            for (int i = 0; i < Sets; i++) _last[i] = -1;
            ThreadPool.QueueUserWorkItem(MakeAll);
        }

        /// <summary>The name of clip number i: the set and the number of the variation.</summary>
        internal static string NameOf(int i) { return "Blow " + (BlowSet)(i / LookBlowRules.Variations) + " " + i % LookBlowRules.Variations; }

        /// <summary>The samples of clip number i.</summary>
        internal static float[] MakeOne(int i) { return LookBlowRules.Make((BlowSet)(i / LookBlowRules.Variations), i % LookBlowRules.Variations); }

        private void MakeAll(object unused)
        {
            try
            {
                float[][] all = new float[Sets * LookBlowRules.Variations][];
                for (int i = 0; i < all.Length; i++) if (!RecordedSounds.Has(NameOf(i))) all[i] = MakeOne(i);
                _made = all;
            }
            catch (Exception e) { _error = e.GetType().Name + ": " + e.Message; }
            _madeAll = true;
        }

        private void OnDestroy()
        {
            if (_clips != null) foreach (AudioClip c in _clips) RecordedSounds.Free(c);
            if (_own != null) _own.Damaged -= Struck;
            if (_live == this) _live = null;
        }

        private void Update()
        {
            if (!_ready) { Hand(); return; }
            Listen();
            // Nothing was struck while the weapon was out: the swing trails off.
            if (_missAt <= 0f || Time.time < _missAt) return;
            _missAt = 0f;
            PlayerController p = Game.Player;
            if (p == null) return;
            Play(_missHeavy ? BlowSet.MissHeavy : BlowSet.MissLight, p.ChestPosition, _missHeavy ? 0.5f : 0.36f, 1f, 20f);
            _said = "missed";
        }

        private void Hand()
        {
            if (!_madeAll) return;
            if (_error != null)
            {
                Log.Error("Blow sounds could not be made: " + _error);
                enabled = false;
                return;
            }
            for (int k = 0; k < 4 && _handed < _made.Length; k++, _handed++)
            {
                int i = _handed;
                float[] made = _made[i];
                _clips[i] = RecordedSounds.ClipOrMade(NameOf(i), () => made ?? MakeOne(i));
                _made[i] = null;
            }
            if (_handed < _made.Length) return;
            _made = null;
            _ready = true;
        }

        private static bool Ready { get { return _live != null && _live._ready && Game.Audio != null; } }

        private void Play(BlowSet set, Vector3 at, float volume, float pitch, float reach)
        {
            if (volume <= 0.01f) return;
            int i = LookStepRules.Pick(_last[(int)set], LookBlowRules.Variations, UnityEngine.Random.value);
            _last[(int)set] = i;
            float turn = 1f + UnityEngine.Random.Range(-LookBlowRules.PitchSpread, LookBlowRules.PitchSpread);
            Game.Audio.PlayClipAt(_clips[(int)set * LookBlowRules.Variations + i], at, volume, pitch * turn, Mathf.Lerp(2f, 7f, volume), reach);
        }

        // ------------------------------------------------------------------ his own blows

        /// <summary>The weapon starts to move through its hit window. charge is 0 to 1.</summary>
        public static bool Swing(PlayerController p, MeleeMove m, WeaponId weapon, float charge)
        {
            if (!Ready || p == null || m == null) return false;
            bool heavy = m.Kind == MoveKind.Heavy || m.Kind == MoveKind.Riposte;
            _live.Play(LookBlowRules.AirOf(MeleeMoves.ClassOf(weapon), m.Anim), p.ChestPosition, LookBlowRules.Air(heavy), heavy ? 0.93f : 1f, 24f);
            _live._charge = Mathf.Clamp01(charge);
            _live._missHeavy = heavy;
            // Blades are measured a moment later than fists, so the miss waits a little.
            _live._missAt = Time.time + m.Active + 0.1f;
            return true;
        }

        /// <summary>The first contact of a swing. False when the bank is not ready (then the old sound plays).</summary>
        public static bool Hit(CharacterBase target, WeaponDef weapon, MeleeAnim anim, bool heavy, bool killed, Vector3 at)
        {
            if (!Ready) return false;
            _live.Meet(target, weapon, anim, heavy, killed, at, true);
            return true;
        }

        private void Meet(CharacterBase target, WeaponDef weapon, MeleeAnim anim, bool heavy, bool killed, Vector3 at, bool thump)
        {
            _missAt = 0f;
            MeleeClass c = weapon != null && weapon.Fire == FireKind.Melee ? MeleeMoves.ClassOf(weapon.Id) : MeleeClass.Fists;
            BlowSet body = BodyOf(target);
            float reach = LookBlowRules.Reach(heavy), pitch = heavy ? 0.94f : 1.02f;
            Play(body, at, LookBlowRules.Contact(heavy), pitch, reach);
            if (thump) Play(LookBlowRules.WeightOf(c, heavy), at, LookBlowRules.Weight(heavy, killed), 1f, reach);
            if (LookBlowRules.Cuts(c, anim, body)) Play(BlowSet.Edge, at, heavy ? 0.7f : 0.55f, 1f, 28f);
            Play(BlowSet.Ring, at, LookBlowRules.Ring(_charge), 1f, 46f);
            _charge = 0f;
            _said = heavy ? "heavy blow" : "blow";
            _saidClass = c;
            _saidBody = body;
        }

        private static BlowSet BodyOf(CharacterBase target)
        {
            CharacterHealth h = target != null ? target.Health : null;
            if (h == null) return BlowSet.Stone;
            return LookBlowRules.BodyOf(h.Surface, h.LastArmorApplied > 0.5f || h.Armor > 1f, h.LastBlocked);
        }

        /// <summary>One beat of a finisher; the last one has its own long sound.</summary>
        public static bool Finish(CharacterBase target, WeaponDef weapon, MeleeAnim anim, bool last, Vector3 at)
        {
            if (!Ready) return false;
            _live._charge = 0f;
            // The long sound of the last beat brings its own low burst.
            _live.Meet(target, weapon, anim, last, last, at, !last);
            if (last)
            {
                _live.Play(BlowSet.Finish, at, 0.85f, 1f, 70f);
                _live._said = "finisher";
            }
            return true;
        }

        /// <summary>His guard met a blow: held, turned aside or broken.</summary>
        public static bool Guard(BlowGuard how, Vector3 at)
        {
            if (!Ready) return false;
            BlowSounds s = _live;
            s._guardAt = Time.time;
            switch (how)
            {
                case BlowGuard.Parry: s.Play(BlowSet.Parry, at, 1f, 1f, 50f); break;
                case BlowGuard.Break:
                    s.Play(BlowSet.Break, at, 0.95f, 1f, 44f);
                    s.Play(BlowSet.WeightHeavy, at, 0.7f, 1f, 30f);
                    break;
                default:
                    s.Play(BlowSet.Block, at, 0.72f, 1f, 32f);
                    s.Play(BlowSet.WeightLight, at, 0.45f, 1f, 24f);
                    break;
            }
            s._said = how == BlowGuard.Parry ? "parry" : (how == BlowGuard.Break ? "guard broken" : "block");
            return true;
        }

        // ------------------------------------------------------------------ blows that hit him

        // Enemy blows had no sound of their own when they landed on him.
        private void Listen()
        {
            CharacterHealth h = Game.Player != null ? Game.Player.Health : null;
            if (h == _own) return;
            if (_own != null) _own.Damaged -= Struck;
            _own = h;
            if (h != null) h.Damaged += Struck;
        }

        private void Struck(DamageInfo info)
        {
            if (info.Type != DamageType.Melee || info.Amount <= 0f || _own == null || _own.LastBlocked || Game.Player == null || Game.Audio == null) return;
            // The clang of a guard that let a little through is enough.
            if (Time.time - _guardAt < 0.05f) return;
            bool heavy = info.Amount > 26f || (info.Flags & (DamageFlags.Heavy | DamageFlags.Knockdown)) != 0;
            float hard = LookBlowRules.Struck(info.Amount, heavy);
            Vector3 at = Game.Player.ChestPosition;
            Play(_own.LastArmorApplied > 0.5f ? BlowSet.Armor : BlowSet.Flesh, at, hard, 0.92f, 26f);
            Play(heavy ? BlowSet.WeightHeavy : BlowSet.WeightMid, at, hard * 0.8f, 1f, 26f);
            _said = heavy ? "he was struck hard" : "he was struck";
        }

        // ------------------------------------------------------------------ everybody else

        /// <summary>
        /// AudioManager asks this before it plays a sound. Swings and plain hits of enemies, companions and gun stocks get
        /// the new versions here; everything else answers false.
        /// </summary>
        public static bool Take(SfxId id, Vector3 at, float volume, float pitch, float reach)
        {
            if ((id != SfxId.Swing && id != SfxId.Punch && id != SfxId.BatHit && id != SfxId.KnifeSlash) || !Ready) return false;
            BlowSounds s = _live;
            switch (id)
            {
                case SfxId.Swing: s.Play(pitch < 0.8f ? BlowSet.AirClub : (pitch > 1.2f ? BlowSet.AirBlade : BlowSet.AirFist), at, volume, 1f, reach); break;
                case SfxId.BatHit:
                    s.Play(BlowSet.Flesh, at, volume, pitch, reach);
                    s.Play(BlowSet.WeightMid, at, volume * 0.8f, 1f, reach);
                    break;
                case SfxId.KnifeSlash:
                    s.Play(BlowSet.Edge, at, volume * 0.9f, pitch, reach);
                    s.Play(BlowSet.Flesh, at, volume * 0.6f, pitch, reach);
                    break;
                default:
                    // Deep punches (played slower) are blows of something big.
                    if (pitch >= 0.75f) s.Play(BlowSet.Flesh, at, volume, pitch, reach);
                    s.Play(pitch < 0.75f ? BlowSet.WeightHeavy : BlowSet.WeightLight, at, volume * 0.7f, 1f, reach);
                    break;
            }
            return true;
        }

        // ------------------------------------------------------------------ debug

        /// <summary>Plays every version of one family in front of him ("Parry", "Finish", "Armor" ...), or of all families for "all".</summary>
        public static string DebugPlay(string family)
        {
            if (!Ready) return "The blow sounds are not ready.";
            _live.StartCoroutine(_live.Row(family ?? ""));
            return "Playing " + family;
        }

        private System.Collections.IEnumerator Row(string family)
        {
            for (int i = 0; i < _clips.Length; i++)
            {
                if (family != "all" && !string.Equals(((BlowSet)(i / LookBlowRules.Variations)).ToString(), family, StringComparison.OrdinalIgnoreCase)) continue;
                Game.Audio.PlayClipAt(_clips[i], Game.PlayerPosition + Vector3.up, 0.9f, 1f, 6f, 40f);
                yield return new WaitForSecondsRealtime(Mathf.Min(1.2f, _clips[i].length + 0.12f));
            }
        }

        /// <summary>The last blow in words.</summary>
        public static string DebugLine()
        {
            BlowSounds s = _live;
            if (s == null || !s._ready) return "Blows: " + (s == null ? "not running" : "being made");
            return "Blows: last was " + s._said + "; last contact " + s._saidClass + " on " + s._saidBody;
        }
    }
}
