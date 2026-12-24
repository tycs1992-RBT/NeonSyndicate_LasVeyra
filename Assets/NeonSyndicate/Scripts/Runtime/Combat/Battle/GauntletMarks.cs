using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The marks the gauntlets leave and set off. Every hit of the main hand fills its family's mark on an enemy; the off hand
    /// special, the first hit after a swap, a power or the pet sets it off (ResonanceSystem.SetOff makes the Fusion).
    /// </summary>
    public static class GauntletMarks
    {
        private struct Fill
        {
            public CharacterBase Who;
            public WarFamily Family;
            public float Points, At;
        }

        private static readonly Dictionary<int, Fill> Fills = new Dictionary<int, Fill>(64);
        private static readonly Dictionary<int, float> SpentUntil = new Dictionary<int, float>(64);
        private static int _swarmBlows;
        private static readonly List<int> Old = new List<int>(32);
        private static float _heroNext, _cleanAt;

        /// <summary>What the blow that BattleHooks.Hit tells of was worth, for the Artifacts that go on from it.</summary>
        public static float Blow { get; private set; }

        public static void ResetStatics()
        {
            Fills.Clear();
            SpentUntil.Clear();
            Working.Clear();
            _heroNext = 0f;
            _cleanAt = 0f;
            _swarmBlows = 0;
            Blow = 0f;
        }

        /// <summary>Everything about a body that is used again for another enemy (HordeSwarm).</summary>
        public static void Forget(CharacterBase c)
        {
            if (c == null) return;
            int id = c.GetInstanceID();
            Fills.Remove(id);
            SpentUntil.Remove(id);
        }

        /// <summary>How full the next mark on this enemy is, 0 to 1, and its family (the sign over the enemy draws it).</summary>
        public static float Filled(CharacterBase c, out WarFamily family)
        {
            Fill f;
            family = WarFamily.Ember;
            if (c == null || !Fills.TryGetValue(c.GetInstanceID(), out f) || Time.time - f.At > MarkRules.Keep) return 0f;
            family = f.Family;
            return Mathf.Clamp01(f.Points / MarkRules.Need);
        }

        private static readonly List<CharacterBase> Working = new List<CharacterBase>(16);

        /// <summary>The enemies with a mark under way (the same list at every call, for the signs over their heads).</summary>
        public static List<CharacterBase> UnderWay()
        {
            Working.Clear();
            foreach (KeyValuePair<int, Fill> f in Fills) if (f.Value.Who != null && Time.time - f.Value.At <= MarkRules.Keep && !Creature.InSwarm(f.Value.Who)) Working.Add(f.Value.Who);
            return Working;
        }

        /// <summary>True when the player himself may set a mark off on this enemy now.</summary>
        public static bool MaySetOff(CharacterBase c)
        {
            float until;
            return c != null && Time.time >= _heroNext && !(SpentUntil.TryGetValue(c.GetInstanceID(), out until) && Time.time < until);
        }

        /// <summary>True while an enemy whose mark just went off takes no new one.</summary>
        public static bool Spent(CharacterBase c)
        {
            float until;
            return c != null && SpentUntil.TryGetValue(c.GetInstanceID(), out until) && Time.time < until;
        }

        /// <summary>
        /// A hit of the pet fills the mark of its heart. It never wipes what the player has begun with another family, and a mark
        /// it completes is there for him to set off.
        /// </summary>
        public static void PetMark(CharacterBase c, WarFamily family, float points)
        {
            if (c == null || c.IsDead || c.IsPlayer || c.Health == null || Spent(c)) return;
            int id = c.GetInstanceID();
            ResonanceState now = ResonanceSystem.StateOf(c), mine = MarkFusionRules.MarkOf(family);
            if (now != ResonanceState.None)
            {
                if (now == mine) ResonanceSystem.Prime(c, mine);
                return;
            }
            Fill f;
            bool had = Fills.TryGetValue(id, out f) && Time.time - f.At <= MarkRules.Keep;
            if (had && f.Family != family) return;
            float sum = (had ? f.Points : 0f) + points;
            if (sum >= MarkRules.Need - 0.001f)
            {
                Fills.Remove(id);
                ResonanceSystem.Prime(c, mine);
                return;
            }
            Fills[id] = new Fill { Who = c, Family = family, Points = sum, At = Time.time };
            Clean();
        }

        /// <summary>A mark went off: this enemy is spent, and the player's next one has to wait a moment. The pet does not use up his pause.</summary>
        public static void Used(CharacterBase c, BattleSource how)
        {
            if (c != null)
            {
                SpentUntil[c.GetInstanceID()] = Time.time + MarkRules.Spent;
                Fills.Remove(c.GetInstanceID());
            }
            if (how != BattleSource.Pet && how != BattleSource.Gun) _heroNext = Time.time + LootGauntlets.SetOffGap;
        }

        /// <summary>
        /// One landed hit of a gauntlet. setsOff is true for the off hand special and the first hit after a swap. Returns true
        /// when it set a mark off. damage is what the hit was worth.
        /// </summary>
        public static bool Landed(CharacterBase c, ArmKind form, GauntletHit hit, bool setsOff, BattleSource how, float damage)
        {
            if (c == null || c.IsPlayer || c.Health == null) return false;
            WarFamily family = GauntletRules.Family(form);
            bool dead = c.IsDead;
            Blow = damage;
            BattleHooks.RaiseHit(c, form, hit, dead);
            // Every third blow on a swarmer counts as practice: a breach has hundreds of them and would teach a form in one go.
            if (!Creature.InSwarm(c) || ++_swarmBlows % 3 == 0) Gauntlets.Practise(form, MarkRules.Practice(hit));
            if (dead) return false;
            if (setsOff && ResonanceSystem.StateOf(c) != ResonanceState.None && MaySetOff(c))
            {
                if (ResonanceSystem.SetOff(c, family, damage, Game.Player != null ? Game.Player.gameObject : null, how))
                {
                    Gauntlets.Practise(form, 3);
                    return true;
                }
            }
            Add(c, form, family, hit);
            return false;
        }

        private static void Add(CharacterBase c, ArmKind form, WarFamily family, GauntletHit hit)
        {
            int id = c.GetInstanceID();
            float until;
            if (SpentUntil.TryGetValue(id, out until) && Time.time < until) return;
            ResonanceState now = ResonanceSystem.StateOf(c), mine = MarkFusionRules.MarkOf(family);
            // Another family's mark waits for something that sets it off; hits do not wipe it away.
            if (now != ResonanceState.None && now != mine) return;
            if (now == mine)
            {
                ResonanceSystem.Prime(c, mine);
                return;
            }
            Fill f;
            bool had = Fills.TryGetValue(id, out f);
            float points = MarkRules.Add(had ? f.Points : 0f, had && f.Family == family, had ? Time.time - f.At : 99f, hit);
            // Twin Mark: one heavy hit up close is enough for a whole mark.
            if ((hit == GauntletHit.Heavy || hit == GauntletHit.Charged || hit == GauntletHit.Launcher) && LootGauntlets.Has(form, LootGauntletRules.TwinMark)) points = MarkRules.Need;
            if (points >= MarkRules.Need - 0.001f)
            {
                Fills.Remove(id);
                ResonanceSystem.Prime(c, mine);
                ResonanceSystem.NotePlayerMark(c, mine);
                MoveBook.Teach("battle.mark");
                return;
            }
            Fills[id] = new Fill { Who = c, Family = family, Points = points, At = Time.time };
            Clean();
        }

        /// <summary>Forgets enemies nobody has hit for a while.</summary>
        private static void Clean()
        {
            if (Time.time < _cleanAt) return;
            _cleanAt = Time.time + 10f;
            Old.Clear();
            foreach (KeyValuePair<int, Fill> f in Fills) if (Time.time - f.Value.At > MarkRules.Keep) Old.Add(f.Key);
            for (int i = 0; i < Old.Count; i++) Fills.Remove(Old[i]);
            Old.Clear();
            foreach (KeyValuePair<int, float> s in SpentUntil) if (Time.time > s.Value) Old.Add(s.Key);
            for (int i = 0; i < Old.Count; i++) SpentUntil.Remove(Old[i]);
        }
    }
}
