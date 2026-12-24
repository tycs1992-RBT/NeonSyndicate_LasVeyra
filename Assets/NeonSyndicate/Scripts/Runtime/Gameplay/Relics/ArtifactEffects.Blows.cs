using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Artifacts that answer his own blows: Kiln Heart (every third heavy blow bursts), Stormcage Key (the blow after a swap
    /// leaps on), Horde Crown (kills in a row), Harvest Sickle (a crystal from what a Fusion fells), Keepbreaker Sigil (energy
    /// from a far kill) and Deepcoil Scale (a light when the pet strikes).
    /// </summary>
    public sealed partial class ArtifactEffects
    {
        /// <summary>Seconds after the first hit in which a blow still counts everybody it touches, before the lightning leaps on.</summary>
        private const float LeapAfter = 0.09f;
        /// <summary>Kills a swarmer's bite takes off the row; any other hit ends it. Far kills that pay within a second.</summary>
        private const int BiteCosts = 2, FarMost = 3;
        /// <summary>Kills in a row from which on the row stands on the screen.</summary>
        private const int RowShown = 2;

        // Kiln Heart
        private long _heavySerial = -1;
        private int _heavies;
        private bool _burstAsk;
        private CharacterBase _burstWho;
        private Vector3 _burstAt, _burstFeet;
        private float _burstBlow;

        // Stormcage Key
        private float _keyUntil = -9f, _leapAt, _leapBlow;
        private bool _leapAsk;
        private Vector3 _leapFrom;
        private readonly List<CharacterBase> _met = new List<CharacterBase>(64);

        // Horde Crown
        private int _row, _hurtBy;
        private float _rowAt = -99f, _rowShow;
        private bool _rowNew;

        // Harvest Sickle
        private struct Fall
        {
            public int Id, Frame;
            public Vector3 Mid, Feet;
            public bool Pays;
        }

        private readonly Fall[] _falls = new Fall[8];
        private int _fallNext;
        private WarFamily _fusedBy;
        private readonly float[] _paid = new float[ArtifactRules.SickleAMinute];

        // Keepbreaker Sigil and Deepcoil Scale
        private int _farKills, _farPaid;
        private float _farFrom = -9f;
        private bool _tagAsk;

        private void DropBlows()
        {
            _heavySerial = -1;
            _heavies = 0;
            _burstAsk = _leapAsk = _rowNew = _tagAsk = false;
            _burstWho = null;
            _keyUntil = -9f;
            _met.Clear();
            _row = _hurtBy = 0;
            RelicMods.Worth = 1f;
            for (int i = 0; i < _falls.Length; i++) _falls[i].Pays = false;
            _farKills = _farPaid = 0;
        }

        private void StepBlows(PlayerController p)
        {
            if (_burstAsk)
            {
                _burstAsk = false;
                Erupt(p, _burstWho, _burstAt, _burstFeet, _burstBlow);
                _burstWho = null;
            }
            if (_leapAsk && Time.time >= _leapAt)
            {
                _leapAsk = false;
                Leap(p, _leapFrom, _leapBlow);
                _met.Clear();
            }
            if (_row > 0 || _hurtBy > 0) StepRow(p);
            if (_worn == ArtifactRules.HarvestSickle) PayFalls();
            if (_farKills > 0) PayFar(p);
            if (_tagAsk)
            {
                _tagAsk = false;
                Acts(ArtifactRules.DeepcoilScale, 0.8f, false);
                BattleFx.Motes(WarFamily.Storm, CharmAt(p), Vector3.up, 1.6f, 0.9f, 0.05f, 0.5f, 8);
            }
        }

        // ================================================================== Kiln Heart

        /// <summary>One blow may meet many over a few frames: it counts once.</summary>
        private void NoteHeavy(CharacterBase target, GauntletHit kind)
        {
            PlayerController p = Game.Player;
            if (!ArtifactRules.Heavy(kind) || p == null || p.Combat == null || p.Combat.ActionSerial04N == _heavySerial) return;
            _heavySerial = p.Combat.ActionSerial04N;
            _heavies++;
            if (_heavies < ArtifactRules.KilnEvery)
            {
                Pulse(0.35f + 0.25f * _heavies);
                return;
            }
            _heavies = 0;
            _burstAsk = true;
            _burstWho = target;
            _burstAt = target.ChestPosition;
            _burstFeet = target.transform.position;
            _burstBlow = GauntletMarks.Blow;
        }

        /// <summary>The next heavy blow bursts: the one at his wrist glows until then.</summary>
        private bool KilnReady { get { return _worn == ArtifactRules.KilnHeart && _heavies == ArtifactRules.KilnEvery - 1; } }

        private void Erupt(PlayerController p, CharacterBase who, Vector3 at, Vector3 feet, float blow)
        {
            Acts(ArtifactRules.KilnHeart, 1f, true);
            Vector3 way = Flat(at - p.ChestPosition);
            way = way.sqrMagnitude > 0.01f ? way.normalized : p.transform.forward;
            Vector3 ground;
            if (ArmWeapons.Floor(feet, out ground))
            {
                BattleFx.Trace(WarFamily.Ember, ground, way, 2.4f);
                Crystals(ground, WarFamily.Ember, 5, 2.4f, 1.25f, 0.8f);
            }
            BattleFx.Shards(WarFamily.Ember, at, Vector3.up, 7.5f, 0.95f, 0.15f, 0.8f, 12);
            BattleFx.Motes(WarFamily.Ember, at, Vector3.up, 3.6f, 1.1f, 0.09f, 1f, 16);
            BattleFx.Glint(at, WarFamily.Ember, 3.5f, 8f, 0.25f);
            if (Game.Fx != null) Game.Fx.FirePuff(at, BattleFx.Calm ? 1.1f : 2.1f);
            ArmSounds.Play(ArmSounds.Clip.Burn, at, 0.95f, 0.75f, 80f);
            ArmSounds.Play(ArmSounds.Clip.Slam, at, 0.55f, 0.9f, 60f);
            if (Game.Cam != null) Game.Cam.Shake(BattleFx.Calm ? 0.08f : 0.22f);
            Pad.Rumble(0.5f, 0.25f, 0.12f);
            ArmWeapons.Instance.FoesNear(p, at, ArtifactRules.KilnReach, _near);
            for (int i = 0; i < _near.Count; i++)
            {
                CharacterBase c = _near[i];
                // The one he struck stands in the fire even when something is between (a shield, a low wall).
                if (!ArmWeapons.MayHit(c) || (!ReferenceEquals(c, who) && !ArmWeapons.InSight(at, c))) continue;
                Vector3 away = Flat(c.ChestPosition - at);
                Strike(p, c, WarFamily.Ember, blow * ArtifactRules.KilnShare, away.sqrMagnitude > 0.01f ? away : way);
                GauntletMarks.PetMark(c, WarFamily.Ember, ArtifactRules.KilnPoints);
            }
            _near.Clear();
        }

        // ================================================================== Stormcage Key

        /// <summary>The first blow with the new hand. Everybody it touches in the next moment is part of it.</summary>
        private void NoteBlow(CharacterBase target, GauntletHit kind)
        {
            // The burst of the swap itself is not the blow after it.
            if (kind == GauntletHit.Swap) return;
            if (_leapAsk)
            {
                if (!_met.Contains(target)) _met.Add(target);
                return;
            }
            if (Time.time > _keyUntil) return;
            _keyUntil = -9f;
            _leapAsk = true;
            _leapAt = Time.time + LeapAfter;
            _leapFrom = target.ChestPosition;
            _leapBlow = GauntletMarks.Blow;
            _met.Clear();
            _met.Add(target);
        }

        /// <summary>From body to body: always the nearest one that was not touched, never farther from the first than the reach.</summary>
        private void Leap(PlayerController p, Vector3 from, float blow)
        {
            ArmWeapons.Instance.FoesNear(p, from, ArtifactRules.KeyReach, _near);
            Vector3 now = from;
            int leaps = 0;
            for (int n = 0; n < ArtifactRules.KeyJumps; n++)
            {
                CharacterBase next = null;
                float least = float.MaxValue;
                for (int i = 0; i < _near.Count; i++)
                {
                    CharacterBase c = _near[i];
                    if (!ArmWeapons.MayHit(c) || _met.Contains(c)) continue;
                    float far = (c.ChestPosition - now).sqrMagnitude;
                    if (far >= least || !ArmWeapons.InSight(now, c)) continue;
                    least = far;
                    next = c;
                }
                if (next == null) break;
                _met.Add(next);
                Vector3 to = next.ChestPosition, way = to - now;
                LookArmFx.Strike(now, to, BattleFx.Calm ? 0.05f : 0.09f, 0.24f);
                BattleFx.Hit(WarFamily.Storm, to, -way, 0.8f);
                Strike(p, next, WarFamily.Storm, blow * ArtifactRules.KeyShare, way);
                now = to;
                leaps++;
            }
            _near.Clear();
            if (leaps == 0) return;
            Acts(ArtifactRules.StormcageKey, 1f, true);
            BattleFx.Glint(now, WarFamily.Storm, 2.5f, 6f, 0.12f);
            ArmSounds.Play(ArmSounds.Clip.Bolt, from, 0.8f, 1.25f, 70f);
            Pad.Rumble(0.15f, 0.5f, 0.1f);
        }

        // ================================================================== Horde Crown

        private void OneMore()
        {
            _row = ArtifactRules.Row(_row, Time.time - _rowAt);
            _rowAt = Time.time;
            RelicMods.Worth = ArtifactRules.Crown(_row);
            _rowNew = true;
        }

        private void StepRow(PlayerController p)
        {
            if (_hurtBy > 0)
            {
                // A blow that reaches him ends the row; a swarmer's small bite takes only a part of it.
                int left = Mathf.Max(0, _row - _hurtBy);
                _hurtBy = 0;
                if (left < _row)
                {
                    BattleFx.Shards(WarFamily.Void, p.ChestPosition + Vector3.up * 0.4f, Vector3.up, 2.6f, 0.9f, 0.06f, 0.5f, 5);
                    ArmSounds.Play(ArmSounds.Clip.Fold, p.ChestPosition, 0.4f, 1.3f, 20f);
                    _row = left;
                }
            }
            if (Time.time - _rowAt > ArtifactRules.CrownKeeps) _row = 0;
            RelicMods.Worth = ArtifactRules.Crown(_row);
            if (!_rowNew || Time.time < _rowShow) return;
            // Dark sparks run into his arm, five times a second at the most however many fall.
            _rowNew = false;
            _rowShow = Time.time + 0.2f;
            Acts(ArtifactRules.HordeCrown, 0.4f + 0.06f * _row, false);
            BattleFx.Inward(WarFamily.Void, CharmAt(p), 0.7f, BattleFx.Calm ? 3 : 4 + _row / 2, 0.07f);
        }

        /// <summary>How many kills in a row count now, 0 when they are not worth a word.</summary>
        internal static int RowNow { get { return Instance != null && Instance._row >= RowShown ? Instance._row : 0; } }

        /// <summary>How much of its time the row has left, 1 to 0.</summary>
        internal static float RowLeft { get { return Instance != null ? Mathf.Clamp01(1f - (Time.time - Instance._rowAt) / ArtifactRules.CrownKeeps) : 0f; } }

        // ================================================================== Harvest Sickle

        /// <summary>Something fell to a Fusion. The same fall may be told twice (while it is dealt, and when the mark went off).</summary>
        private void NoteFell(CharacterBase who)
        {
            if (who == null) return;
            int id = who.GetInstanceID(), frame = Time.frameCount;
            for (int i = 0; i < _falls.Length; i++) if (_falls[i].Id == id && frame - _falls[i].Frame <= 2) return;
            _falls[_fallNext] = new Fall { Id = id, Frame = frame, Mid = who.ChestPosition, Feet = who.transform.position, Pays = true };
            _fallNext = (_fallNext + 1) % _falls.Length;
        }

        private void PayFalls()
        {
            for (int i = 0; i < _falls.Length; i++)
            {
                if (!_falls[i].Pays) continue;
                _falls[i].Pays = false;
                if (ArtifactRules.MayPay(_paid, Time.time)) Harvest(_falls[i].Mid, _falls[i].Feet, _fusedBy);
            }
        }

        private void Harvest(Vector3 mid, Vector3 feet, WarFamily f)
        {
            Acts(ArtifactRules.HarvestSickle, 1f, true);
            FamilyCrystals.Give(f, 1);
            Vector3 way = Flat(mid - Game.PlayerPosition);
            BattleFx.Gems(f, ShatterTier.Pop, mid, feet, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward);
            BattleFx.Shards(f, mid, Vector3.up, 3.4f, 0.7f, 0.10f, 0.7f, 5);
        }

        // ================================================================== Keepbreaker Sigil

        private void PayFar(PlayerController p)
        {
            if (Time.time - _farFrom > 1f)
            {
                _farFrom = Time.time;
                _farPaid = 0;
            }
            // A bolt through a whole crowd pays for three of them, else the far move would feed itself for good.
            int n = Mathf.Min(_farKills, FarMost - _farPaid);
            _farKills = 0;
            if (n <= 0 || Game.Abilities == null) return;
            _farPaid += n;
            Game.Abilities.AddEnergy(ArtifactRules.SigilEnergy * n);
            Acts(ArtifactRules.KeepbreakerSigil, 0.9f, true);
            BattleFx.Inward(WarFamily.Storm, CharmAt(p), 1.1f, BattleFx.Calm ? 5 : 10, 0.08f);
            ArmSounds.Play(ArmSounds.Clip.Catch, p.ChestPosition, 0.45f, 1.4f, 25f);
        }
    }
}
