using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet joins a link of his hand moves by itself, one link for each family of hands: its fire lights the seeds of the
    /// clap (Ember), its bolt strikes where the punched one lands (Storm), it holds the thrown one down (Void), or its shards
    /// ride along with him (Glass). It has to stand near and to be rested; its own tag move is never spent and never waits
    /// longer for it. Which link, how near and how long it rests stand in LinkRules.
    /// </summary>
    public sealed partial class BondSystem
    {
        private float _handLinkAt = -99f;
        private WarFamily _handLinkForm;

        /// <summary>True while the pet could join a link: it is there, awake and not busy with something of its own.</summary>
        private bool HandLinkFree(CompanionRecord r, PlayerController pl)
        {
            if (r == null || pl == null || _body == null || _body.Hidden || _formOn || _riding || _bracing || _synergyRunning04N || _revealT >= 0f) return false;
            if (!BondRules.CanCombatAssist(r.Rank) || r.Health01 < 0.2f) return false;
            if (r.State != (int)CompanionState.Following && r.State != (int)CompanionState.Waiting && r.State != (int)CompanionState.Assisting) return false;
            return !AssistBusy || _ak == AssistKind.Own;
        }

        /// <summary>It is rested again at once (captures and checks).</summary>
        internal void RestHandLink() { _handLinkAt = -99f; }

        /// <summary>
        /// He did a link with hands of this family: does the pet join it? At is the place it is about, who the enemy it is about
        /// (null for the seeds of a clap). True when it joined; then the counter of the link goes up.
        /// </summary>
        public bool JoinHandLink(int link, WarFamily hands, Vector3 at, CharacterBase who)
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (!HandLinkFree(r, pl)) return false;
            if (!LinkRules.PetJoins(link, hands, (_body.transform.position - pl.transform.position).magnitude, Time.time - _handLinkAt)) return false;
            if (_ak == AssistKind.Own) StopOwn();
            if (_body.Leaping) _body.StopLeap();
            _body.ClearAction();
            _handLinkAt = Time.time;
            _handLinkForm = hands;
            _body.SetLook(at);
            _body.Glow(1.8f);
            if (_heartLook != null) _heartLook.Flare(1f);
            PetSounds.Play(PetSounds.Clip.Together, _body.ChestPosition, 0.75f, 1.05f);
            PetXpAdd(r, PetBattleRules.XpTagHit);
            LinkSign.PetJoins(pl, _body, hands);
            switch (hands)
            {
                case WarFamily.Ember:
                    _body.PlayAction(CreatureAction.Breath, 0.7f, 0.12f, 0.14f, null);
                    StartCoroutine(LightSeeds(r));
                    break;
                case WarFamily.Storm:
                    _body.PlayAction(CreatureAction.Roar, 0.8f, 0.3f, 0.34f, null);
                    StartCoroutine(BoltWhereHeLands(r, who, at));
                    break;
                case WarFamily.Void:
                    _body.PlayAction(CreatureAction.Roar, 0.9f, 0.3f, 0.4f, null);
                    break;
                default:
                    _body.PlayAction(CreatureAction.TailSwipe, 0.6f, 0.12f, 0.16f, null);
                    LinkSign.Ride(_body.MouthPosition, who, hands);
                    break;
            }
            return true;
        }

        /// <summary>The thrown one met somebody, or came to rest: Void holds him down there, Glass splinters.</summary>
        internal void HandLinkHit(int link, WarFamily hands, Vector3 at, Vector3 way)
        {
            CompanionRecord r = Active;
            if (r == null || _body == null || _body.Hidden || hands != _handLinkForm) return;
            Vector3 normal, ground = BattleFx.Ground(at + Vector3.up * 0.4f, out normal);
            if (hands == WarFamily.Void)
            {
                _body.SetLook(ground);
                _body.PlayAction(CreatureAction.Slam, 0.7f, 0.05f, 0.08f, null);
                LinkSign.Press(_body.ChestPosition, ground, hands, 2.2f);
                PetSounds.Play(PetSounds.Clip.Slam, ground, 0.95f, 0.85f);
                Around(r, ground, LinkRules.HoldWide, LinkRules.PetShare, LinkRules.PetPin, hands);
                return;
            }
            LinkSign.Splinter(at, way, hands);
            PetSounds.Play(PetSounds.Clip.StrikeGlass, at, 0.7f, 1.1f);
            Around(r, at, LinkRules.ShardsWide, LinkRules.PetSide, 0f, hands);
        }

        /// <summary>Its fire runs from seed to seed, and everybody who stands among them burns.</summary>
        private IEnumerator LightSeeds(CompanionRecord r)
        {
            if (ArmWeapons.Instance == null) yield break;
            Vector3[] seeds = ArmWeapons.Instance.LinkSeeds;
            int n = ArmWeapons.Instance.LinkSeedCount;
            yield return new WaitForSeconds(0.05f);
            if (_body == null || _body.Hidden) yield break;
            Vector3 from = _body.MouthPosition, middle = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                LinkSign.Fire(from, seeds[i], WarFamily.Ember, 0.03f * i);
                middle += seeds[i];
            }
            if (n == 0) yield break;
            PetSounds.Play(PetSounds.Clip.StrikeEmber, from, 0.9f, 1f);
            yield return new WaitForSeconds(0.24f);
            Around(r, middle / n, LinkRules.SeedFar, LinkRules.PetSide, 0f, WarFamily.Ember);
        }

        /// <summary>It waits until he comes down; then its bolt strikes that spot and jumps on.</summary>
        private IEnumerator BoltWhereHeLands(CompanionRecord r, CharacterBase who, Vector3 at)
        {
            float t = 0f;
            while (t < 0.62f)
            {
                yield return null;
                t += Time.deltaTime;
                if (who == null) break;
                at = who.ChestPosition;
                // He lies: no need to wait any longer.
                if (t > 0.3f && who.IsRagdolled && who.Ragdoll.HipsBody != null && who.Ragdoll.HipsBody.linearVelocity.y > -0.5f && at.y - PedManager.Ground(at).y < 0.7f) break;
            }
            if (_body == null || _body.Hidden) yield break;
            Vector3 normal, ground = BattleFx.Ground(at + Vector3.up * 0.4f, out normal);
            _body.SetLook(ground);
            LinkSign.Bolt(_body.MouthPosition, ground, WarFamily.Storm);
            PetSounds.Play(PetSounds.Clip.StrikeStorm, ground, 1f, 1f);
            Around(r, ground, LinkRules.BoltWide, LinkRules.PetShare, 0f, WarFamily.Storm);
        }

        /// <summary>The pet's part hurts everybody around a point: a share of what one of its hits is worth, and it leaves the mark of its heart.</summary>
        private void Around(CompanionRecord r, Vector3 at, float radius, float share, float pin, WarFamily hands)
        {
            PlayerController pl = Game.Player;
            if (pl == null || r == null) return;
            float dmg = OwnWorth(r) * share;
            // The list belongs to the search and is used again by whatever a hit sets off, so the ones to hit are taken first.
            _handLinkFoes.Clear();
            List<CharacterBase> near = LootCombat.FoesAround(at, radius, pl.gameObject);
            for (int i = 0; i < near.Count && _handLinkFoes.Count < 8; i++) if (IsHostileTarget(near[i])) _handLinkFoes.Add(near[i]);
            for (int i = 0; i < _handLinkFoes.Count; i++)
            {
                CharacterBase c = _handLinkFoes[i];
                if (c == null || c.IsDead || !PetBlow(r, c, dmg, 1f, at, 12f, false, BattleSource.Pet)) continue;
                if (hands == WarFamily.Ember && c.Health != null && !c.IsDead) c.Health.Burning = Mathf.Max(c.Health.Burning, PetHeartRules.BurnSeconds);
                if (pin > 0f && !c.IsDead && !ResonanceSystem.IsBossLike(c)) Pin(c, pin);
            }
            _handLinkFoes.Clear();
        }

        private readonly List<CharacterBase> _handLinkFoes = new List<CharacterBase>(8);
    }
}
