using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Pets and crystal hearts grow by fighting: every hit, tag move, set off and beaten enemy counts for the pet that is out
    /// and for the heart it carries. Both have five levels, kept in BattleSave.PetXp and HeartXp. A fallen pet stays where it
    /// lies and gets up after a while, or at once when Malik stands by it for a moment.
    /// </summary>
    public sealed partial class BondSystem
    {
        private readonly List<CharacterBase> _watched = new List<CharacterBase>(16);
        private float _watchAt, _standBy;

        /// <summary>0 to 1: how far standing by a fallen pet has come.</summary>
        public float StandBy01 { get { return Mathf.Clamp01(_standBy / PetBattleRules.StandBySeconds); } }

        /// <summary>The experience of this pet. A lent one (Proving Ring) is a pet of level 3.</summary>
        public int PetXp(CompanionRecord r)
        {
            if (r == null) return 0;
            if (r == _loan) return 260;
            int i = PetBattleRules.Index(r.Archetype);
            int[] xp = Gauntlets.Save.PetXp;
            return i >= 0 && xp != null && i < xp.Length ? xp[i] : 0;
        }

        public int PetLevelOf(CompanionRecord r) { return PetBattleRules.PetLevel(PetXp(r)); }

        public static int HeartXp(WarFamily f)
        {
            int[] xp = Gauntlets.Save.HeartXp;
            return xp != null && (int)f < xp.Length ? xp[(int)f] : 0;
        }

        public static int HeartLevelOf(WarFamily f) { return PetBattleRules.HeartLevel(HeartXp(f)); }

        private void PetXpAdd(CompanionRecord r, int add)
        {
            if (r == null || add <= 0 || r == _loan) return;
            int i = PetBattleRules.Index(r.Archetype), h = (int)HeartOf(r);
            int[] pets = Gauntlets.Save.PetXp, hearts = Gauntlets.Save.HeartXp;
            if (pets != null && i >= 0 && i < pets.Length)
            {
                int was = PetBattleRules.PetLevel(pets[i]);
                pets[i] = Mathf.Min(999999, pets[i] + add);
                int now = PetBattleRules.PetLevel(pets[i]);
                if (now > was) Grew(NameOf(r) + " reaches level " + now + ". It hits harder and rests less.", HeartOf(r));
            }
            if (hearts != null && h < hearts.Length)
            {
                int was = PetBattleRules.HeartLevel(hearts[h]);
                hearts[h] = Mathf.Min(999999, hearts[h] + add);
                int now = PetBattleRules.HeartLevel(hearts[h]);
                if (now > was) Grew(PetHeartRules.Title((WarFamily)h) + " reaches level " + now + ". " + PetBattleRules.HeartNext((WarFamily)h, now), (WarFamily)h);
            }
        }

        private void Grew(string text, WarFamily f)
        {
            if (Game.Hud != null) Game.Hud.Notify(text, 5f);
            PetSounds.Play2D(PetSounds.Clip.LinkFull, 0.7f, 1.3f);
            if (_heartLook != null) _heartLook.Flare(1f);
            if (_body == null || _body.Hidden) return;
            _body.Glow(2f);
            BattleFx.Impact(_body.ChestPosition, Vector3.up, f, 1.2f);
        }

        /// <summary>Whoever falls near him while the pet fights at his side counts for the pet, no matter who struck last.</summary>
        private void TickGrowth(CompanionRecord r, PlayerController pl, float dt)
        {
            if (r == null || pl == null || (_body == null && !_formOn) || Time.time < _watchAt) return;
            _watchAt = Time.time + 0.4f;
            for (int i = _watched.Count - 1; i >= 0; i--)
            {
                CharacterBase c = _watched[i];
                if (c != null && !c.IsDead && (c.transform.position - pl.transform.position).sqrMagnitude < 45f * 45f) continue;
                if (c != null && c.IsDead && CombatDirector.InCombat && r.State != (int)CompanionState.Downed) PetXpAdd(r, PetBattleRules.XpForWin(TierOf(c)));
                _watched.RemoveAt(i);
            }
            if (!CombatDirector.InCombat) return;
            List<CharacterBase> foes = LootCombat.FoesAround(pl.ChestPosition, 24f, pl.gameObject);
            for (int i = 0; i < foes.Count && _watched.Count < 16; i++)
                if (IsHostileTarget(foes[i]) && !_watched.Contains(foes[i])) _watched.Add(foes[i]);
        }

        private static int TierOf(CharacterBase c)
        {
            if (ResonanceSystem.IsBossLike(c)) return 3;
            NpcController n = c as NpcController;
            if (n != null) return n.IsChampion ? 2 : n.Elite ? 1 : 0;
            Creature cr = c as Creature;
            return cr != null && cr.Elite ? 1 : 0;
        }

        // ------------------------------------------------------------------ getting up

        /// <summary>Malik stands by his fallen pet: after a moment it is up again.</summary>
        private void TickGetUp(CompanionRecord r, PlayerController pl, float dt)
        {
            if (r == null || pl == null || _body == null || r.State != (int)CompanionState.Downed)
            {
                _standBy = 0f;
                return;
            }
            bool near = !pl.IsDead && !pl.InVehicle && (_body.transform.position - pl.transform.position).magnitude <= PetBattleRules.StandByReach && _downedT > 1.2f;
            if (near && _standBy <= 0f)
            {
                BattleFx.Ring(_body.transform.position, 1.6f, HeartOf(r), PetBattleRules.StandBySeconds);
                MoveBook.Used("pet.up");
            }
            _standBy = near ? _standBy + dt : Mathf.Max(0f, _standBy - dt * 2f);
            _body.SetLook(pl.HeadPosition);
            if (_standBy < PetBattleRules.StandBySeconds) return;
            _standBy = 0f;
            r.RecoverIn = 0.001f;
        }

        /// <summary>It is back on its feet, where it lay.</summary>
        private void StandUp(CompanionRecord r)
        {
            _standBy = 0f;
            _ownAt = Time.time + 1f;
            if (_body == null)
            {
                _revealT = 0f;
                return;
            }
            _body.Mode = CompanionMode.Follow;
            _body.ClearAction();
            _body.SetDissolve(0f);
            _body.PlayAction(CreatureAction.Howl, 0.9f, 0.3f, 0.6f, null);
            _body.Glow(1.8f);
            WarFamily f = HeartOf(r);
            BattleFx.Impact(_body.ChestPosition, Vector3.up, f, 1.3f);
            BattleSounds.Play(BattleSounds.Clip.WardUp, f, _body.ChestPosition, 0.7f, 1.2f);
            _cardRefreshH8S = 0f;
        }

        private void ClearGrowth()
        {
            _watched.Clear();
            _watchAt = 0f;
            _standBy = 0f;
        }
    }
}
