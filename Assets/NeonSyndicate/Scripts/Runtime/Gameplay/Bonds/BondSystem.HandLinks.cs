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
        private bool _showLeap;

        /// <summary>The leap that runs now only brings it into the picture of a link and hurts nobody: whatever real thing it is asked for goes first.</summary>
        private bool OnlyShows { get { return _showLeap && _body != null && _body.Leaping; } }

        /// <summary>A real leap begins: the one for the picture ends where it is.</summary>
        private void EndShowLeap()
        {
            if (OnlyShows) _body.StopLeap();
            _showLeap = false;
        }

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
            bool leaps = LeapsIn(r, pl, at, who);
            _showLeap = leaps;
            _body.SetLook(at);
            _body.Swell(hands);
            _body.Glow(2.2f);
            if (_heartLook != null) _heartLook.Flare(1f);
            PetSounds.Play(PetSounds.Clip.Together, _body.ChestPosition, 0.75f, 1.05f);
            PetXpAdd(r, PetBattleRules.XpTagHit);
            LinkSign.PetJoins(pl, _body, hands);
            switch (hands)
            {
                case WarFamily.Ember:
                    if (!leaps) _body.PlayAction(CreatureAction.Breath, 0.7f, 0.12f, 0.14f, null);
                    StartCoroutine(LightSeeds(r));
                    break;
                case WarFamily.Storm:
                    if (!leaps) _body.PlayAction(CreatureAction.Roar, 0.8f, 0.3f, 0.34f, null);
                    StartCoroutine(BoltWhereHeLands(r, who, at));
                    break;
                case WarFamily.Void:
                    if (!leaps) _body.PlayAction(CreatureAction.Roar, 0.9f, 0.3f, 0.4f, null);
                    break;
                default:
                    if (!leaps) _body.PlayAction(CreatureAction.TailSwipe, 0.6f, 0.12f, 0.16f, null);
                    LinkSign.Ride(_body.MouthPosition, who, hands);
                    break;
            }
            return true;
        }

        /// <summary>
        /// It comes into the picture where one sees it: from a free place beside the two, on the side the camera looks at, it leaps at
        /// the one the link is about and back to its own place. Only its way there: the leap itself hurts nobody. False when there is
        /// no such place; then it does its part from where it is.
        /// </summary>
        private bool LeapsIn(CompanionRecord r, PlayerController pl, Vector3 at, CharacterBase who)
        {
            Vector3 spot;
            if (!SeenSide(pl, at, out spot)) return false;
            _body.Teleport(spot, MathUtil.YawOf(MathUtil.Flat(at - spot)));
            LeapEnd end = r.State == (int)CompanionState.Waiting ? LeapEnd.WaitPoint : LeapEnd.BesidePlayer;
            // Never further than it can jump, however far the thrown one flies.
            return _body.StartLeap(() => spot + Vector3.ClampMagnitude((who != null ? who.ChestPosition : at + Vector3.up * 0.8f) - spot, LinkRules.PetLeap), 0.9f, CreatureAction.Slam, null, end);
        }

        /// <summary>A free piece of ground a little ahead of him and to one side, where the camera has both in the picture. The side away from his back comes first.</summary>
        private static bool SeenSide(PlayerController pl, Vector3 at, out Vector3 spot)
        {
            spot = Vector3.zero;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null) return false;
            Vector3 hero = pl.transform.position, right = MathUtil.Flat(cam.transform.right).normalized, on = MathUtil.Flat(cam.transform.forward).normalized;
            float ahead = Mathf.Clamp(Vector3.Dot(at - hero, on), 1f, 3.2f), first = Vector3.Dot(hero - cam.transform.position, right) > 0.25f ? -1f : 1f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = hero + on * ahead + right * (LinkRules.PetSideways * (i == 0 ? first : -first)), seen = cam.WorldToViewportPoint(p + Vector3.up * 0.5f);
                if (seen.z < 1f || seen.x < 0.12f || seen.x > 0.88f || seen.y < 0.05f) continue;
                RaycastHit hit;
                if (Physics.Linecast(hero + Vector3.up * 0.9f, p + Vector3.up * 0.9f, out hit, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out hit, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f) continue;
                spot = hit.point;
                return true;
            }
            return false;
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
                _body.Swell(hands);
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
