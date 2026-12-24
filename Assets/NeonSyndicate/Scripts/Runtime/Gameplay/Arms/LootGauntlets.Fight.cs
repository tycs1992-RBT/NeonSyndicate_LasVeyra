using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the traits of the worn loot gauntlets do while he fights. Small numbers are asked for where the fight needs them
    /// (GuardCost, ChargeSpeed, FarCost and so on), everything that happens on a kill or after an answer runs here.
    /// </summary>
    public static partial class LootGauntlets
    {
        private const int ReapMost = 10, CrowdMost = 20;
        private const float ReapEach = 0.06f, ReapKeeps = 3f, CrowdEach = 0.02f, CrowdReach = 8f, LeechEach = 0.01f, LeechMost = 0.08f;

        private static int _reaps, _crowd;
        private static float _reapUntil, _crowdAt, _leechFrom, _leeched;
        private static bool _piece;

        private static void ResetFight()
        {
            _reaps = _crowd = 0;
            _reapUntil = _crowdAt = _leechFrom = _leeched = 0f;
            _piece = false;
            Pieces.Clear();
            Fallen.Clear();
        }

        /// <summary>How many kills the Reaper counts now (the HUD may show it).</summary>
        public static int Reaps { get { return Time.time < _reapUntil ? _reaps : 0; } }

        /// <summary>What grows while he fights: the row of the Horde Crown for every form, and the traits of a shell (null for the bare crystal).</summary>
        private static float FightWorth(LootGauntletSave s)
        {
            float w = RelicMods.Worth;
            if (s == null) return w;
            if (s.Traits.Contains(LootGauntletRules.Reaper)) w += ReapEach * Reaps;
            if (s.Traits.Contains(LootGauntletRules.TideCaller)) w += CrowdEach * _crowd;
            return w;
        }

        /// <summary>What reaped kills and the crowd around him add to this form right now, 0 to 1. His arm burns brighter with it.</summary>
        public static float Fury(ArmKind k)
        {
            return Mathf.Clamp01(FightWorth(WornOf(k)) - 1f);
        }

        // ------------------------------------------------------------------ numbers the fight asks for

        /// <summary>What a guard costs of the usual (Bulwark).</summary>
        public static float GuardCost { get { return Active(LootGauntletRules.Bulwark) ? 0.7f : 1f; } }

        /// <summary>What a far move costs of the usual (Far Reach).</summary>
        public static float FarCost(ArmKind k) { return Has(k, LootGauntletRules.FarReach) ? 0.6f : 1f; }

        /// <summary>How fast a heavy hit charges (Hair Trigger).</summary>
        public static float ChargeSpeed(ArmKind k) { return Has(k, LootGauntletRules.HairTrigger) ? 1.54f : 1f; }

        /// <summary>How long the fresh hand stays fresh after a swap, and his pause between two set offs (Quick Hands).</summary>
        public static float SwapWindow { get { return Active(LootGauntletRules.QuickHands) ? 5f : MarkRules.SwapWindow; } }
        public static float SetOffGap { get { return Active(LootGauntletRules.QuickHands) ? 1.8f : MarkRules.Gap; } }

        /// <summary>How much farther light and heavy hits reach (Wide Arc).</summary>
        public static float Reach(ArmKind k, MoveKind kind)
        {
            return (kind == MoveKind.Light || kind == MoveKind.Heavy) && Has(k, LootGauntletRules.WideArc) ? 1.25f : 1f;
        }

        /// <summary>Extra seconds of slow time after a Slip (Slipstream).</summary>
        public static float SlipSeconds { get { return Active(LootGauntletRules.Slipstream) ? 0.6f : 0f; } }

        /// <summary>How many heavy hits a Catch pays for (Drinker).</summary>
        public static int CatchCharges { get { return Active(LootGauntletRules.Drinker) ? 2 : 1; } }

        /// <summary>How many times a press counts in a Clash (Titan Grip).</summary>
        public static int ClashPress { get { return Active(LootGauntletRules.TitanGrip) ? 2 : 1; } }

        /// <summary>Seconds the pet is ready sooner for its next tag move (Tag Echo).</summary>
        public static float TagSooner { get { return Active(LootGauntletRules.TagEcho) ? 3f : 0f; } }

        /// <summary>Extra seconds of the Bond Form at its start and for every kill in it (Molten Form).</summary>
        public static float FormLonger { get { return Active(LootGauntletRules.MoltenForm) ? 4f : 0f; } }
        public static float FormPerKill { get { return Active(LootGauntletRules.MoltenForm) ? 0.2f : 0f; } }

        /// <summary>How many family crystals enemies drop of the usual (Harvest and the gear of the breaches).</summary>
        public static float CrystalShare { get { return Active(LootGauntletRules.Harvest) ? 1.3f : 1f; } }

        /// <summary>An amount of crystals with the Harvest on it: the part over a whole one is a chance for one more.</summary>
        public static int Crystals(int amount)
        {
            if (amount <= 0) return amount;
            float more = amount * CrystalShare;
            int whole = Mathf.FloorToInt(more);
            return whole + (Random.value < more - whole ? 1 : 0);
        }

        /// <summary>An overtone hits this much harder than usual (Overtone).</summary>
        public static float OvertoneWorth(WarFamily by)
        {
            bool main = GauntletRules.Family(Gauntlets.Main) == by && Has(Gauntlets.Main, LootGauntletRules.Overtone);
            return main || (GauntletRules.Family(Gauntlets.Off) == by && Has(Gauntlets.Off, LootGauntletRules.Overtone)) ? 1.16f : 1f;
        }

        /// <summary>True when his crystal of this family is never the weak one (Wheelbreaker).</summary>
        public static bool NeverWeak(WarFamily mine)
        {
            return (GauntletRules.Family(Gauntlets.Main) == mine && Has(Gauntlets.Main, LootGauntletRules.Wheelbreaker))
                || (GauntletRules.Family(Gauntlets.Off) == mine && Has(Gauntlets.Off, LootGauntletRules.Wheelbreaker));
        }

        // ------------------------------------------------------------------ things that happen

        private struct Piece
        {
            public CharacterBase Who;
            public float At, Damage;
            public Vector3 Way;
            public WarFamily Family;
        }

        private const int FallenMost = 12, ThrowsAtOnce = 3;
        private static readonly List<Piece> Pieces = new List<Piece>(24);
        private static readonly List<Vector3> Fallen = new List<Vector3>(FallenMost);
        private static readonly List<CharacterBase> Near = new List<CharacterBase>(24);

        /// <summary>Once a frame while he plays (ArmWeapons).</summary>
        internal static void Tick(PlayerController p)
        {
            if (p == null) return;
            if (Time.time >= _crowdAt)
            {
                _crowdAt = Time.time + 0.25f;
                _crowd = Active(LootGauntletRules.TideCaller) ? Mathf.Min(CrowdMost, Count(p, CrowdReach)) : 0;
                HordeSwarm.ExtraHops = Active(LootGauntletRules.LongChain) ? 6 : 0;
                HordeSwarm.ExtraReach = Active(LootGauntletRules.LongChain) ? 2f : 0f;
            }
            // What fell since the last frame throws its pieces now, a few at a time: a kill may happen inside anybody's loop.
            for (int i = 0; i < ThrowsAtOnce && Fallen.Count > 0; i++)
            {
                Vector3 from = Fallen[0];
                Fallen.RemoveAt(0);
                Throw(p, from);
            }
            for (int i = Pieces.Count - 1; i >= 0; i--)
            {
                Piece s = Pieces[i];
                if (Time.time < s.At) continue;
                Pieces.RemoveAt(i);
                if (s.Who == null || s.Who.IsDead || s.Who.Health == null) continue;
                DamageInfo info = DamageInfo.Make(s.Damage * Abilities.PowerScale, s.Who.ChestPosition, s.Way, p.gameObject, DamageType.Power);
                info.HasFamily = true;
                info.Family = s.Family;
                info.Poise = 8f;
                Vector3 at = s.Who.ChestPosition;
                _piece = true;
                try { s.Who.Health.TakeDamage(info); }
                finally { _piece = false; }
                BattleFx.Impact(at, s.Way, s.Family, 0.4f);
            }
        }

        private static int Count(PlayerController p, float reach)
        {
            List<CharacterBase> foes = LootCombat.FoesAround(p.ChestPosition, reach, p.gameObject);
            int n = 0;
            for (int i = 0; i < foes.Count; i++) if (foes[i] != null && !foes[i].IsDead && !foes[i].NeverHarmed) n++;
            return n;
        }

        /// <summary>
        /// Something hostile fell to him (CharacterHealth, and the swarm for its own bodies): the traits that feed on kills. It
        /// must stay cheap, sixty may fall in two seconds.
        /// </summary>
        public static void Killed(CharacterBase who, Vector3 at) { Killed(who, at, true); }

        /// <summary>
        /// The same; throws is false for those that fell to somebody else's fall (a chain, a blast, a thrown body), so that one
        /// kill never sets off a rain of splinters.
        /// </summary>
        internal static void Killed(CharacterBase who, Vector3 at, bool throws)
        {
            PlayerController p = Game.Player;
            if (p == null || p.IsDead) return;
            bool small = Creature.InSwarm(who);
            if (Active(LootGauntletRules.Reaper))
            {
                _reaps = Mathf.Min(ReapMost, Reaps + 1);
                _reapUntil = Time.time + ReapKeeps;
            }
            if (Active(LootGauntletRules.Leech)) Drink(p);
            if (Game.Bonds != null)
            {
                if (Active(LootGauntletRules.PackBond)) Game.Bonds.KillFill(small ? 0.006f : 0.03f);
                float more = FormPerKill;
                if (more > 0f) Game.Bonds.FormMore(more);
            }
            if (ArmWeapons.Instance != null) ArmWeapons.Instance.NoteKill();
            ArtifactEffects.NoteKill(who);
            if (throws && !_piece && !RelicMods.Striking && Fallen.Count < FallenMost && Active(LootGauntletRules.Splinter)) Fallen.Add(at);
        }

        private static void Drink(PlayerController p)
        {
            if (Time.time - _leechFrom > 1f)
            {
                _leechFrom = Time.time;
                _leeched = 0f;
            }
            if (_leeched >= LeechMost || p.Health == null || p.Health.Health >= p.Health.MaxHealth) return;
            _leeched += LeechEach;
            p.Health.Heal(p.Health.MaxHealth * LeechEach);
            // One sees it: what fell feeds him, small crystals fly into his chest (eight times a second at the most).
            BattleFx.Inward(GauntletRules.Family(Has(Gauntlets.Main, LootGauntletRules.Leech) ? Gauntlets.Main : Gauntlets.Off), p.ChestPosition, 1.3f, BattleFx.Calm ? 2 : 4, 0.14f);
        }

        /// <summary>What he killed throws three pieces at the nearest others. A piece never throws again.</summary>
        private static void Throw(PlayerController p, Vector3 at)
        {
            ArmKind k = Has(Gauntlets.Main, LootGauntletRules.Splinter) ? Gauntlets.Main : Gauntlets.Off;
            WarFamily f = GauntletRules.Family(k);
            float damage = 0.4f * GauntletMoves.BaseDamage(k) * Worth(k) * PlayerCombat.CoreBonus;
            Near.Clear();
            Near.AddRange(LootCombat.FoesAround(at, 4f, p.gameObject));
            for (int n = 0; n < 3 && Pieces.Count < 24; n++)
            {
                CharacterBase best = null;
                float least = float.MaxValue;
                int at0 = -1;
                for (int i = 0; i < Near.Count; i++)
                {
                    CharacterBase c = Near[i];
                    if (c == null || c.IsDead || c.NeverHarmed || c.IsPlayer) continue;
                    float d = (c.ChestPosition - at).sqrMagnitude;
                    if (d >= least) continue;
                    least = d;
                    best = c;
                    at0 = i;
                }
                Vector3 way = best != null ? best.ChestPosition - at : Quaternion.Euler(0f, 120f * n + 40f, 0f) * Vector3.forward + Vector3.up * 0.3f;
                if (n == 0 || best != null) BattleFx.Shards(f, at, way.normalized, 14f, 0.08f, 0.12f, 0.3f, 2);
                if (best == null) return;
                Near[at0] = null;
                Pieces.Add(new Piece { Who = best, At = Time.time + Mathf.Sqrt(least) / 16f, Damage = damage, Way = way.normalized, Family = f });
            }
        }

        // ------------------------------------------------------------------ words

        /// <summary>One line of the numbers that count now, for the F2 page and the tests in Play.</summary>
        public static string DebugState()
        {
            string s = "Main " + Gauntlets.Main + " worth " + Worth(Gauntlets.Main).ToString("0.00") + ": " + Describe(WornOf(Gauntlets.Main));
            s += "\nOff " + Gauntlets.Off + " worth " + Worth(Gauntlets.Off).ToString("0.00") + ": " + Describe(WornOf(Gauntlets.Off));
            return s + "\nBag " + Bag.Count + " of " + LootGauntletRules.MostInBag + ", kills counted " + Reaps + ", crowd " + _crowd + ", hops +" + HordeSwarm.ExtraHops;
        }
    }
}
