using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What only the two tamed kinds do: the jackal's bite runs on through a pack and its nose finds the nearest closed
    /// chest (or, with none near, the nearest enemy); the wyvern's dive pulls the light enemies around its target
    /// together. Bosses, elites and champions never move, and nobody who must not be harmed is touched.
    /// </summary>
    public sealed partial class BondSystem
    {
        private const float SmellSeconds = 45f;

        private Blip _smellBlip;
        private Vector3 _smellAt;
        private float _smellLeft;

        // ------------------------------------------------------------------ the attack

        /// <summary>After the heart's effect: the part of the hit that belongs to the animal itself.</summary>
        private void WildHit(CompanionRecord r, CharacterBase target, float damage, Vector3 at)
        {
            PlayerController pl = Game.Player;
            if (r == null || pl == null || !BondIds.IsWild(r.Archetype)) return;
            if (r.Archetype == BondIds.NeonJackal) ChainBite(r, target, damage, at, pl);
            else GatherLight(r, target, at, pl);
        }

        /// <summary>The bite jumps from one enemy to the next, weaker with every hop.</summary>
        private void ChainBite(CompanionRecord r, CharacterBase first, float damage, Vector3 at, PlayerController pl)
        {
            WarFamily f = HeartOf(r);
            int hops = WildPets.ChainHops(r.Specialization);
            CharacterBase last = first;
            Vector3 from = at;
            _heartSkip.Clear();
            _heartSkip.Add(first);
            for (int i = 0; i < hops; i++)
            {
                CharacterBase next = LootCombat.NearestFoe(from, PetHeartRules.JumpRadius, pl.gameObject, last, _heartSkip);
                if (next == null || !IsHostileTarget(next) || !LineClear(from, next.ChestPosition)) break;
                _heartSkip.Add(next);
                Vector3 to = next.ChestPosition;
                damage *= WildPets.ChainShare;
                // The Storm heart has already sent its own lightning to the first one.
                if (i > 0 || f != WarFamily.Storm)
                {
                    Arc(from, to, PetHeartRules.Crystal(f));
                    if (LinkFusion.Hit(next, from, Mathf.Max(5f, damage), pl.gameObject, 12f) && !next.IsDead) ResonanceSystem.Prime(next, PetHeartRules.MarkOf(f));
                }
                last = next;
                from = to;
            }
            _heartSkip.Clear();
        }

        /// <summary>The dive pulls the light enemies around the target to it.</summary>
        private void GatherLight(CompanionRecord r, CharacterBase target, Vector3 at, PlayerController pl)
        {
            float radius = WildPets.Gather(r.Specialization);
            Vector3 middle = target.transform.position;
            _heartFoes.Clear();
            _heartFoes.AddRange(LootCombat.FoesAround(at, radius, pl.gameObject));
            int moved = 0;
            for (int i = 0; i < _heartFoes.Count && moved < 6; i++)
            {
                CharacterBase c = _heartFoes[i];
                if (c == target || !Light(c) || !IsHostileTarget(c) || !LineClear(at, c.ChestPosition)) continue;
                Vector3 to = MathUtil.Flat(middle - c.transform.position);
                float metres = WildPets.GatherMetres(to.magnitude, radius);
                if (metres < 0.2f) continue;
                for (int k = _drags.Count - 1; k >= 0; k--) if (_drags[k].Who == c) _drags.RemoveAt(k);
                _drags.Add(new Drag { Who = c, Velocity = to.normalized * (metres / DragSeconds), Left = DragSeconds });
                if (Game.Fx != null) Game.Fx.Tracer(c.ChestPosition, at);
                moved++;
            }
            _heartFoes.Clear();
            if (Game.Fx != null && !ReducedEffectsH8S) Game.Fx.ShadowBurst(at, PetHeartRules.Crystal(HeartOf(r)), 12, 0.7f);
        }

        /// <summary>Light enough to be pulled: no boss, no elite, no champion, nothing big.</summary>
        private static bool Light(CharacterBase c)
        {
            if (c == null || c.IsDead || c.NeverHarmed || c.IsRagdolled || c.InVehicle || ResonanceSystem.IsBossLike(c)) return false;
            Creature cr = c as Creature;
            if (cr != null) return !cr.Elite && !cr.Kneeling && cr.Radius < 1.1f;
            NpcController n = c as NpcController;
            return n != null && !n.Elite && !n.IsChampion;
        }

        /// <summary>The numbers of a tamed kind's attack for the BONDS page.</summary>
        public static string WildNumbers(CompanionRecord c)
        {
            int dmg = Mathf.RoundToInt(BondRules.AssistDamage(c.Archetype, c.Rank, c.Tuning, c.Specialization));
            string mark = HeartMark(c);
            if (c.Archetype == BondIds.NeonJackal)
                return dmg + " damage, then it runs on to " + WildPets.ChainHops(c.Specialization) + " more enemies. It leaves " + mark + ": set it off with a clap, your second pair or a power.";
            return dmg + " damage, a " + BondRules.DisruptSeconds(false, false, c.Rank, c.Specialization).ToString("0.0") + " s stagger, and light enemies within " + Mathf.RoundToInt(WildPets.Gather(c.Specialization)) + " m are pulled together. It leaves " + mark + ".";
        }

        // ------------------------------------------------------------------ the nose

        /// <summary>The jackal lifts its nose; what it smells is shown a moment later.</summary>
        private void StartSniff()
        {
            _body.PlayAction(CreatureAction.Howl, 0.9f, 0.35f, 0.7f, OnSniff);
            _body.Glow(1.2f);
        }

        private void OnSniff()
        {
            if (_ak == AssistKind.None) return;
            CompanionRecord r = Find(_assistUid);
            PlayerController pl = Game.Player;
            if (r == null || _body == null || pl == null) return;
            if (Game.Missions != null && Game.Missions.Active != null)
            {
                // In a mission the goal comes first, as with the others.
                OnTrailReveal();
                return;
            }
            Vector3 from = pl.transform.position, at = from;
            float reach = WildPets.Keen(r.Specialization) ? 1.5f : 1f, metres = 0f;
            LootChestKind kind;
            bool chest = Game.LootWorld != null && Game.LootWorld.NearestUnopened(from, out at, out kind, out metres) && metres <= WildPets.SmellChest * reach;
            if (!chest)
            {
                CharacterBase foe = LootCombat.NearestFoe(pl.ChestPosition, WildPets.SmellFoe * reach, pl.gameObject, null, null);
                if (foe == null)
                {
                    // Nothing to eat and nothing to bite: it leads the way to the goal like the others.
                    OnTrailReveal();
                    return;
                }
                at = foe.transform.position;
                metres = MathUtil.FlatDistance(from, at);
            }
            Smell(r, from, at, metres, chest);
        }

        private void Smell(CompanionRecord r, Vector3 from, Vector3 at, float metres, bool chest)
        {
            CompanionProfile prof = ProfileOf(r);
            Underheart04ESounds.Play(UhSfx.AssistReveal, _body.ChestPosition, 0.9f, 1.1f);
            RaiseExplore(_body.transform.position);
            StraightRoute(from, at);
            if (_route.Count < 5) HighRoute(from, at);
            CompanionTrailFx.Show(_route, prof.Accent, 15f, true);
            ClearSmell();
            _smellAt = at;
            _smellLeft = SmellSeconds;
            _smellBlip = Blip.Add(BlipKind.Activity, null, at, prof.Accent, chest ? "X" : "!", chest ? "A chest " + NameOf(r) + " smells" : "An enemy " + NameOf(r) + " smells", true);
            Say(NameOf(r) + (chest ? " smells a chest, " : " smells an enemy, ") + Mathf.RoundToInt(metres) + " m away. It is on your map.", 4f, false);
            Bark(CompanionBarkH8S.Found);
            // A few steps ahead of the player in the right direction, then back to following.
            Vector3 dir = MathUtil.Flat(at - from);
            if (dir.sqrMagnitude < 9f) return;
            _stage = 1;
            _at = 0f;
            _body.SetGoal(_route.Count > 4 && _route[4].y < from.y + 1.5f ? _route[4] : from + dir.normalized * 3f, prof.RunSpeed, false);
        }

        /// <summary>When a wall stands in the way the trail rises over it: it shows the direction, not the path.</summary>
        private void HighRoute(Vector3 from, Vector3 at)
        {
            _route.Clear();
            Vector3 flat = MathUtil.Flat(at - from);
            float len = Mathf.Min(flat.magnitude, 34f);
            if (len < 1f) return;
            Vector3 dir = flat.normalized;
            for (float s = 0f; s <= len; s += 1.7f)
                _route.Add(from + dir * s + Vector3.up * (0.3f + 6f * Mathf.Sin(Mathf.Clamp01(s / 24f) * Mathf.PI * 0.5f)));
        }

        /// <summary>The mark on the map goes when he is there, or after a while.</summary>
        private void TickSmell(float dt)
        {
            if (_smellBlip == null) return;
            _smellLeft -= dt;
            if (_smellLeft > 0f && MathUtil.FlatDistance(Game.PlayerPosition, _smellAt) > 3.5f) return;
            ClearSmell();
        }

        private void ClearSmell()
        {
            if (_smellBlip != null) Blip.Remove(_smellBlip);
            _smellBlip = null;
        }
    }
}
