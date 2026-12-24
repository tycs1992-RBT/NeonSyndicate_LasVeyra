using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Decides whether one more battle sound may start, so that a crowd of sixty does not drown the mix: at most 3 of one
    /// kind within 60 ms, at most 4 of one kind within 100 ms, and never more than 14 voices at once. Plain maths.
    /// </summary>
    public sealed class BattleVoiceGate
    {
        /// <summary>The limits.</summary>
        public const int PerKind = 3, PerTenth = 4, Total = 14;
        /// <summary>The two time windows in seconds.</summary>
        public const float Window = 0.06f, Tenth = 0.1f;

        private readonly float[] _times;
        private readonly int[] _next;

        /// <summary>A gate for this many kinds of sound.</summary>
        public BattleVoiceGate(int kinds)
        {
            _times = new float[Mathf.Max(1, kinds) * PerTenth];
            _next = new int[Mathf.Max(1, kinds)];
            Clear();
        }

        /// <summary>Forgets what was played.</summary>
        public void Clear()
        {
            for (int i = 0; i < _times.Length; i++) _times[i] = -1000f;
            for (int i = 0; i < _next.Length; i++) _next[i] = 0;
        }

        /// <summary>True when a sound of this kind may start now, with this many voices already sounding. A yes is remembered.</summary>
        public bool Allow(int kind, float now, int busy)
        {
            if (kind < 0 || kind >= _next.Length || busy >= Total) return false;
            int near = 0, tenth = 0, row = kind * PerTenth;
            for (int i = 0; i < PerTenth; i++)
            {
                float age = now - _times[row + i];
                if (age < 0f) continue; // the clock started again: that entry is old
                if (age < Window) near++;
                if (age < Tenth) tenth++;
            }
            if (near >= PerKind || tenth >= PerTenth) return false;
            _times[row + _next[kind]] = now;
            _next[kind] = (_next[kind] + 1) % PerTenth;
            return true;
        }
    }

    /// <summary>Playing the family sounds: the three variations, the voice limit, the making spread over frames, and a debug row.</summary>
    public static partial class BattleSounds
    {
        private static AudioClip[] _family;
        private static int[] _lastVariant;
        private static BattleVoiceGate _gate;
        private static int _familyWarm, _plays, _row = -1, _rowFamily = -1;
        private static float _rowAt;

        /// <summary>Forgets the family clips and the gate. Called from <see cref="ResetStatics"/> (which BattleFx.ResetStatics calls).</summary>
        private static void ResetFamily()
        {
            _family = null;
            _lastVariant = null;
            _gate = null;
            _familyWarm = 0;
            _plays = 0;
            _row = -1;
            _rowFamily = -1;
            _rowAt = 0f;
        }

        /// <summary>Which variation comes after the last one: never the same twice in a row. Roll is any number, even or odd.</summary>
        public static int NextVariant(int last, int roll)
        {
            if (last < 0 || last >= Variants) return ((roll % Variants) + Variants) % Variants;
            return (last + 1 + (roll & 1)) % Variants;
        }

        private static AudioClip FamilyClip(FamilySound what, WarFamily f, int variant)
        {
            if (_family == null) _family = new AudioClip[FamilyKinds * Families * Variants];
            int i = (Mathf.Clamp((int)what, 0, FamilyKinds - 1) * Families + ((int)f & 3)) * Variants + Mathf.Clamp(variant, 0, Variants - 1);
            if (_family[i] == null)
            {
                float[] data = MakeFamily(what, f, variant);
                _family[i] = AudioClip.Create("Battle " + what + " " + f + " " + variant, data.Length, 1, AudioSynth.Rate, false);
                _family[i].SetData(data, 0);
            }
            return _family[i];
        }

        /// <summary>
        /// Plays one of the six sounds of a family at a point in the world, in one of three variations and with a small
        /// change of pitch, so ten hits in a row do not sound alike. Refuses (plays nothing) when 3 of this kind started in
        /// the last 60 ms or 14 battle voices sound already.
        /// </summary>
        public static void FamilyPlay(FamilySound what, WarFamily f, Vector3 at, float volume = 1f)
        {
            if (!Ready()) return;
            if (_warm < 0 && _clips[0] == null) _warm = 0;
            int kind = Mathf.Clamp((int)what, 0, FamilyKinds - 1), fam = (int)f & 3, busy = 0;
            for (int i = 0; i < _pool.Length; i++)
                if (_pool[i] != null && _pool[i].isPlaying) busy++;
            if (_gate == null) _gate = new BattleVoiceGate(FamilyKinds);
            if (!_gate.Allow(kind, Time.unscaledTime, busy)) return;
            if (_lastVariant == null)
            {
                _lastVariant = new int[FamilyKinds * Families];
                for (int i = 0; i < _lastVariant.Length; i++) _lastVariant[i] = -1;
            }
            _plays++;
            int roll = (int)(Jit(_plays, kind * Families + fam) * 1024f);
            int variant = NextVariant(_lastVariant[kind * Families + fam], roll);
            _lastVariant[kind * Families + fam] = variant;
            float pitch = 0.96f + 0.08f * Jit(_plays + 77, fam);
            Emit(FamilyClip((FamilySound)kind, f, variant), at, volume, pitch);
        }

        /// <summary>Called once a frame: makes one more variation of a family sound until all 72 exist, and runs the debug row.</summary>
        private static void StepFamily()
        {
            if (_row >= 0) StepRow();
            int all = FamilyKinds * Families * Variants;
            // The first variations are made by the older warm-up loop (two clips a frame); wait for it.
            if (_warm >= 0 || _familyWarm >= all || _clips[0] == null) return;
            if (_family == null) _family = new AudioClip[all];
            while (_familyWarm < all && _family[_familyWarm] != null) _familyWarm++;
            if (_familyWarm >= all) return;
            FamilyClip((FamilySound)(_familyWarm / (Families * Variants)), (WarFamily)(_familyWarm / Variants % Families), _familyWarm % Variants);
            _familyWarm++;
        }

        /// <summary>
        /// Debug: plays every new sound in a row at the player, family by family (swing, light hit, heavy hit, charge,
        /// special, shatter, then crystal turning, the drink and the loaded hum of a Catch, the hush of a Slip, the ring of
        /// a Parry, the grind and the break of a Clash). The name of each is written to the log. A family from 0 to 3
        /// plays only that one; call it again to start over.
        /// </summary>
        public static void DebugRow(int family = -1)
        {
            if (!Ready()) return;
            _row = 0;
            _rowFamily = family;
            _rowAt = Time.unscaledTime;
        }

        private static readonly Clip[] RowOrder =
        {
            Clip.Swing, Clip.Hit, Clip.HitBig, Clip.Charge, Clip.Special, Clip.Break,
            Clip.Turn, Clip.Drink, Clip.Loaded, Clip.Hush, Clip.ParryRing, Clip.Grind, Clip.GrindBreak
        };

        private static void StepRow()
        {
            if (Time.unscaledTime < _rowAt) return;
            int families = _rowFamily >= 0 && _rowFamily < Families ? 1 : Families;
            if (_row >= RowOrder.Length * families)
            {
                _row = -1;
                return;
            }
            WarFamily f = (WarFamily)(families == 1 ? _rowFamily : _row / RowOrder.Length);
            Clip c = RowOrder[_row % RowOrder.Length];
            _row++;
            Vector3 at = Vector3.zero;
            if (Game.Player != null) at = Game.Player.transform.position + Vector3.up * 1.2f;
            else if (Camera.main != null) at = Camera.main.transform.position;
            AudioClip clip = Get(c, f);
            Log.Info("BattleSounds row: " + f + " " + c + " (" + clip.length.ToString("0.00") + " s)");
            Emit(clip, at, 1f, 1f);
            _rowAt = Time.unscaledTime + clip.length + 0.35f;
        }
    }
}
