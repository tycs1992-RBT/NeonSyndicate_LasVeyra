using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The eight Strains that answer the battle: what BattleHooks reports (a parry, a charged hit, a won clash, a swap, a
    /// caught bolt, a launcher, a mark set off, a slipped blow, the pet's tag move) calls them. A listener only notes the
    /// call; the next frame acts on it, so a Strain never works inside the hit that called it. Crystals, lightning and
    /// warning rings are the powers' own pooled shapes (PowerFx). A Strain leaves its mark only on enemies that carry none:
    /// it never wipes a mark the player is about to set off.
    /// </summary>
    public sealed partial class StrainWorks
    {
        /// <summary>One Strain the battle called for.</summary>
        private struct BattleCall
        {
            public string Strain;
            public CharacterBase Foe;
            public Vector3 At;
            public float Share;
        }

        /// <summary>Something that lands a moment later: the eruption, the stone, the bell.</summary>
        private struct Landing
        {
            public string Strain;
            public CharacterBase Foe;
            public Vector3 At;
            public float Left;
        }

        private const int MostCalls = 12;
        private readonly List<BattleCall> _calls = new List<BattleCall>();
        private readonly List<Landing> _landings = new List<Landing>();
        private readonly Dictionary<string, float> _rested = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly StrainBattleRules.Bell _bell = new StrainBattleRules.Bell();
        private PowerFx _shapes;
        private bool _listening;
        private Vector3 _ringAt;
        private float _ringLeft, _ringTick, _ringPuff;

        /// <summary>The pooled crystals, bolts and rings, made when the first battle Strain sits in a socket.</summary>
        private PowerFx ShapesOf { get { if (_shapes == null) _shapes = PowerFx.Create(transform); return _shapes; } }

        // ================================================================== listening

        private void ListenToBattle()
        {
            BattleHooks.Hit += OnGauntletHit;
            BattleHooks.Swapped += OnSwapped;
            BattleHooks.Answered += OnAnswered;
            BattleHooks.PetTagged += OnPetTagged;
            BattleHooks.BondForm += OnBondForm;
            _listening = true;
        }

        private void StopListening()
        {
            if (!_listening) return;
            _listening = false;
            BattleHooks.Hit -= OnGauntletHit;
            BattleHooks.Swapped -= OnSwapped;
            BattleHooks.Answered -= OnAnswered;
            BattleHooks.PetTagged -= OnPetTagged;
            BattleHooks.BondForm -= OnBondForm;
        }

        private void OnGauntletHit(CharacterBase target, ArmKind form, GauntletHit kind, bool killed)
        {
            if (kind == GauntletHit.Charged) Call(StrainRules.Kilnburst, target);
            else if (kind == GauntletHit.Launcher) Call(StrainRules.Fallstone, target);
        }

        private void OnSwapped(ArmKind main, ArmKind off) { Call(StrainRules.Crosscurrent, null); }

        private void OnAnswered(BattleAnswer answer, CharacterBase attacker, WarFamily family)
        {
            switch (answer)
            {
                case BattleAnswer.Parry: Call(StrainRules.CinderRing, null); break;
                case BattleAnswer.Catch: Call(StrainRules.Splitbolt, attacker); break;
                case BattleAnswer.Slip: Call(StrainRules.GlassTwin, null); break;
                case BattleAnswer.Clash: Call(StrainRules.Kilnburst, attacker); break;
            }
        }

        /// <summary>CrystalWarSystem: one more mark went off, whatever did it. The third in ten seconds rings the bell.</summary>
        public void CountSetOff()
        {
            if (!Socketed(StrainRules.ThirdToll)) _bell.Clear();
            else if (_bell.Add(Time.time)) Call(StrainRules.ThirdToll, null);
        }

        private void OnPetTagged(CharacterBase target) { Call(StrainRules.Kinlight, null); }

        private void OnBondForm(bool on) { if (on) Call(StrainRules.Kinlight, null, StrainBattleRules.KinForm); }

        /// <summary>Notes a call when the Strain sits in a socket and has rested long enough.</summary>
        private void Call(string strain, CharacterBase foe, float share = 1f)
        {
            PlayerController p = Game.Player;
            float until;
            if (!enabled || p == null || p.IsDead || _calls.Count >= MostCalls || !Socketed(strain)) return;
            if (_rested.TryGetValue(strain, out until) && Time.time < until && until - Time.time <= StrainBattleRules.Gap(strain)) return;
            _rested[strain] = Time.time + StrainBattleRules.Gap(strain);
            // Without an enemy the place counts: where the player stood (the dodge has not carried him off yet), or a step ahead.
            Vector3 at = foe != null ? foe.transform.position : p.transform.position;
            if (foe == null && (strain == StrainRules.Kilnburst || strain == StrainRules.Fallstone)) at += p.transform.forward * 1.8f;
            _calls.Add(new BattleCall { Strain = strain, Foe = foe, At = at, Share = share });
        }

        /// <summary>Makes the shapes and sounds of socketed battle Strains before a fight needs them.</summary>
        private void WarmBattle()
        {
            for (int i = StrainRules.KeepStrains; i < StrainRules.All.Length; i++)
            {
                if (!Socketed(StrainRules.All[i])) continue;
                PowerFx made = ShapesOf;
                switch (StrainRules.All[i])
                {
                    case StrainRules.CinderRing: StrainSounds.Warm(StrainSounds.Clip.RingRise); break;
                    case StrainRules.Crosscurrent: StrainSounds.Warm(StrainSounds.Clip.Current); break;
                    case StrainRules.Fallstone: StrainSounds.Warm(StrainSounds.Clip.StoneFall); break;
                    case StrainRules.GlassTwin: StrainSounds.Warm(StrainSounds.Clip.GlassBurst); break;
                    case StrainRules.Kilnburst: StrainSounds.Warm(StrainSounds.Clip.KilnBurst); break;
                    case StrainRules.Splitbolt: StrainSounds.Warm(StrainSounds.Clip.SplitThrow); StrainSounds.Warm(StrainSounds.Clip.SplitHit); WarmThirds(); break;
                    case StrainRules.ThirdToll: StrainSounds.Warm(StrainSounds.Clip.Toll); break;
                    case StrainRules.Kinlight: StrainSounds.Warm(StrainSounds.Clip.Kin); break;
                }
                if (made == null) return;
            }
        }

        // ================================================================== acting

        /// <summary>Shows one battle Strain now, without its move (the test tool and the debug page). False for any other id.</summary>
        public bool ShowBattle(string strain, CharacterBase foe)
        {
            PlayerController p = Game.Player;
            if (p == null || !StrainBattleRules.Answers(strain)) return false;
            return Begin(new BattleCall { Strain = strain, Foe = foe, At = foe != null ? foe.transform.position : p.transform.position + p.transform.forward * 3f, Share = 1f }, p);
        }

        private void TickBattle(float dt)
        {
            PlayerController p = Game.Player;
            if (p == null) { _calls.Clear(); _landings.Clear(); return; }
            int n = _calls.Count;
            // A Strain that found nobody has not been used: it does not rest.
            for (int i = 0; i < n; i++) if (!Begin(_calls[i], p)) _rested.Remove(_calls[i].Strain);
            if (n > 0) _calls.RemoveRange(0, n);
            for (int i = _landings.Count - 1; i >= 0; i--)
            {
                Landing l = _landings[i];
                l.Left -= dt;
                _landings[i] = l;
                if (l.Left > 0f) continue;
                _landings.RemoveAt(i);
                Land(l, p);
            }
            TickRing(dt, p);
            TickThirds(dt, p);
        }

        private bool Begin(BattleCall c, PlayerController p)
        {
            bool did = true;
            switch (c.Strain)
            {
                case StrainRules.CinderRing: RaiseRing(p); break;
                case StrainRules.Crosscurrent: did = ThrowCurrent(p); break;
                case StrainRules.GlassTwin: RaiseDecoy(p, c.At, WarFamily.Glass, StrainBattleRules.TwinSeconds); break;
                case StrainRules.Splitbolt: did = SplitBolt(p, c.Foe); break;
                case StrainRules.Kinlight: Kinlight(p, c.Share); break;
                case StrainRules.Kilnburst:
                    c.At = Ground(c.At);
                    ShapesOf.Warn(WarFamily.Ember, c.At, StrainBattleRules.KilnRadius, StrainBattleRules.KilnDelay);
                    if (Game.Fx != null) Game.Fx.Flash(c.At + Vector3.up * 0.3f, KeepLook.Glow(WarFamily.Ember), 3f, 6f, StrainBattleRules.KilnDelay);
                    Later(c, StrainBattleRules.KilnDelay);
                    break;
                case StrainRules.Fallstone:
                    c.At = Ground(c.At);
                    ShapesOf.Warn(WarFamily.Void, c.At, StrainBattleRules.StoneReach, StrainBattleRules.StoneFall);
                    ShapesOf.Fall(WarFamily.Void, c.At, c.At + Vector3.up * StrainBattleRules.StoneHeight - p.transform.forward * 1.6f, 2.8f, StrainBattleRules.StoneFall);
                    StrainSounds.Play(StrainSounds.Clip.StoneFall, c.At + Vector3.up, 1f, 1f, 110f);
                    Later(c, StrainBattleRules.StoneFall);
                    break;
                case StrainRules.ThirdToll:
                    StrainSounds.Play(StrainSounds.Clip.Toll, p.ChestPosition, 1f, 1f, 120f);
                    ShapesOf.Warn(WarFamily.Void, p.transform.position, StrainBattleRules.TollReach, 0.45f);
                    Later(c, 0.14f);
                    break;
                default: return false;
            }
            if (did) _war.StrainFired(c.Strain);
            return did;
        }

        private void Later(BattleCall c, float seconds)
        {
            _landings.Add(new Landing { Strain = c.Strain, Foe = c.Foe, At = c.At, Left = seconds });
        }

        private void Land(Landing l, PlayerController p)
        {
            switch (l.Strain)
            {
                case StrainRules.Kilnburst: Erupt(p, l.At); break;
                case StrainRules.Fallstone: Slam(p, l.At); break;
                case StrainRules.ThirdToll: Toll(p); break;
            }
        }

        /// <summary>The ground under a point (the point itself when there is none close by).</summary>
        private static Vector3 Ground(Vector3 at)
        {
            RaycastHit hit;
            return Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out hit, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point : at;
        }

        /// <summary>
        /// Hurts every enemy around a point, leaves the mark on those who carry none and throws the light ones: lift is up,
        /// pull is toward the point. Bosses and great beasts are not moved. Returns how many were hit.
        /// </summary>
        private int Strike(PlayerController p, Vector3 at, float reach, float damage, ResonanceState mark, float lift, float pull, DamageType type = DamageType.Power)
        {
            int hit = 0;
            _foes.Clear();
            _foes.AddRange(LootCombat.FoesAround(at, reach, p.gameObject));
            for (int i = 0; i < _foes.Count; i++)
            {
                CharacterBase c = _foes[i];
                if (c == null || c.IsDead || c.NeverHarmed || c.Health == null) continue;
                Vector3 away = MathUtil.Flat(c.ChestPosition - at);
                c.Health.TakeDamage(DamageInfo.Make(Hit(damage), c.ChestPosition, away, p.gameObject, type));
                hit++;
                if (c.IsDead) continue;
                Leave(c, mark);
                if ((lift <= 0f && pull <= 0f) || ResonanceSystem.IsBossLike(c)) continue;
                Vector3 push = Vector3.up * lift;
                if (pull > 0f && away.sqrMagnitude > 0.2f) push -= away.normalized * Mathf.Min(pull, away.magnitude * 1.6f);
                c.Knockdown(push, c.ChestPosition, 1.1f);
            }
            _foes.Clear();
            return hit;
        }

        /// <summary>A mark for an enemy that carries none.</summary>
        private static void Leave(CharacterBase c, ResonanceState mark)
        {
            if (mark != ResonanceState.None && ResonanceSystem.StateOf(c) == ResonanceState.None) ResonanceSystem.Prime(c, mark);
        }

        private static void Shake(Vector3 at, float strength)
        {
            if (Game.Cam != null && (Game.PlayerPosition - at).sqrMagnitude < 30f * 30f) Game.Cam.Shake(Calm ? strength * 0.5f : strength);
        }

        // ================================================================== Ember: Cinder Ring, Kilnburst

        /// <summary>A crown of burning crystals stands up around the player and stays where the parry happened.</summary>
        private void RaiseRing(PlayerController p)
        {
            Vector3 at = Ground(p.transform.position);
            _ringAt = at;
            _ringLeft = StrainBattleRules.RingSeconds;
            _ringTick = StrainBattleRules.RingTick;
            _ringPuff = 0f;
            int n = Calm ? 9 : 15;
            float turn = UnityEngine.Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                Quaternion q = QMath.AY(turn + i * 360f / n + UnityEngine.Random.Range(-6f, 6f));
                Vector3 spot = Ground(at + q * Vector3.forward * StrainBattleRules.RingRadius);
                if (Mathf.Abs(spot.y - at.y) > 1.6f) continue;
                ShapesOf.Grow(WarFamily.Ember, i % 4 == 0, spot - Vector3.up * 0.06f, q * QMath.AX(UnityEngine.Random.Range(10f, 28f)), UnityEngine.Random.Range(0.75f, 1.5f),
                              0.08f + 0.008f * i, StrainBattleRules.RingSeconds - 0.35f, 0.35f);
            }
            ShapesOf.Warn(WarFamily.Ember, at, StrainBattleRules.RingReach, StrainBattleRules.RingSeconds);
            ShapesOf.Glow(WarFamily.Ember, at + Vector3.up * 0.8f, 2.5f, 8.5f, 0.3f);
            if (Game.Fx != null)
            {
                Game.Fx.Flash(at + Vector3.up, KeepLook.Glow(WarFamily.Ember), Calm ? 4f : 8f, 11f, 0.35f);
                Game.Fx.CrystalBurst(at + Vector3.up * 0.5f, KeepLook.Glow(WarFamily.Ember), Calm ? 12 : 36, 2.4f);
            }
            StrainSounds.Play(StrainSounds.Clip.RingRise, at + Vector3.up, 1f, 1f, 80f);
            // No throw: a parry opens the attacker for the answer, and it must stay in reach.
            Strike(p, at + Vector3.up * 0.8f, StrainBattleRules.RingReach, StrainBattleRules.RingDamage, ResonanceState.Kindled, 0f, 0f);
        }

        private void TickRing(float dt, PlayerController p)
        {
            if (_ringLeft <= 0f) return;
            _ringLeft -= dt;
            _ringPuff -= dt;
            if (_ringPuff <= 0f && Game.Fx != null)
            {
                _ringPuff = Calm ? 0.14f : 0.045f;
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                Game.Fx.FirePuff(_ringAt + new Vector3(Mathf.Sin(a) * StrainBattleRules.RingRadius, 0.35f, Mathf.Cos(a) * StrainBattleRules.RingRadius), UnityEngine.Random.Range(0.5f, 0.95f));
            }
            _ringTick -= dt;
            if (_ringTick > 0f) return;
            _ringTick = StrainBattleRules.RingTick;
            Strike(p, _ringAt + Vector3.up * 0.8f, StrainBattleRules.RingReach, StrainBattleRules.RingBurn, ResonanceState.None, 0f, 0f, DamageType.Fire);
        }

        /// <summary>The ground breaks open: a tall cluster in the middle, a wreath of shards around it, fire over all of it.</summary>
        private void Erupt(PlayerController p, Vector3 at)
        {
            float turn = UnityEngine.Random.value * 360f;
            ShapesOf.Grow(WarFamily.Ember, true, at - Vector3.up * 0.1f, QMath.AY(turn), 2.5f, 0.07f, 0.4f, 0.4f);
            int n = Calm ? 4 : 7;
            for (int i = 0; i < n; i++)
            {
                Quaternion q = QMath.AY(turn + i * 360f / n);
                ShapesOf.Grow(WarFamily.Ember, false, at + q * Vector3.forward * (StrainBattleRules.KilnRadius * 0.42f) - Vector3.up * 0.06f, q * QMath.AX(UnityEngine.Random.Range(24f, 44f)),
                              UnityEngine.Random.Range(0.9f, 1.7f), 0.09f, 0.32f, 0.35f);
            }
            ShapesOf.Glow(WarFamily.Ember, at + Vector3.up, 2f, 7f, 0.25f);
            if (Game.Fx != null)
            {
                for (int i = 0; i < (Calm ? 4 : 10); i++) Game.Fx.FirePuff(at + UnityEngine.Random.insideUnitSphere * 1.3f + Vector3.up * 0.9f, UnityEngine.Random.Range(0.7f, 1.3f));
                Game.Fx.RockBurst(at + Vector3.up * 0.3f, KeepLook.Glow(WarFamily.Ember), Calm ? 6 : 16, 1.6f);
                Game.Fx.Flash(at + Vector3.up, KeepLook.Glow(WarFamily.Ember), Calm ? 5f : 10f, 13f, 0.3f);
            }
            StrainSounds.Play(StrainSounds.Clip.KilnBurst, at, 1f, UnityEngine.Random.Range(0.95f, 1.06f), 120f);
            Shake(at, 0.3f);
            Strike(p, at + Vector3.up * 0.6f, StrainBattleRules.KilnRadius, StrainBattleRules.KilnDamage, ResonanceState.Kindled, 4.2f, 0f);
        }

        // ================================================================== Storm: Crosscurrent (Splitbolt has its own file)

        /// <summary>Lightning leaves the hands and goes from enemy to enemy. False when nobody is near enough.</summary>
        private bool ThrowCurrent(PlayerController p)
        {
            Vector3 from = p.ChestPosition + p.transform.forward * 0.4f;
            Color storm = KeepLook.Glow(WarFamily.Storm);
            _foes.Clear();
            _foes.AddRange(LootCombat.FoesAround(from, StrainBattleRules.CurrentReach + StrainBattleRules.CurrentLeap * (StrainBattleRules.CurrentTargets - 1), p.gameObject));
            int hop = 0;
            while (hop < StrainBattleRules.CurrentTargets)
            {
                float reach = hop == 0 ? StrainBattleRules.CurrentReach : StrainBattleRules.CurrentLeap, best = reach * reach;
                int pick = -1;
                for (int i = 0; i < _foes.Count; i++)
                {
                    CharacterBase c = _foes[i];
                    if (c == null || c.IsDead || c.NeverHarmed || c.Health == null) continue;
                    float d = (c.ChestPosition - from).sqrMagnitude;
                    if (d < best && !Physics.Linecast(from, c.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { best = d; pick = i; }
                }
                if (pick < 0) break;
                CharacterBase foe = _foes[pick];
                _foes.RemoveAt(pick);
                Vector3 at = foe.ChestPosition;
                ShapesOf.Bolt(from, at, 0.24f - 0.04f * hop, 0.34f);
                ShapesOf.Bolt(from, at, 0.09f, 0.28f);
                ShapesOf.Glow(WarFamily.Storm, at, 0.8f, 2.4f, 0.2f);
                if (Game.Fx != null)
                {
                    Game.Fx.Sparks(at, Vector3.up * 3f, Calm ? 8 : 18);
                    Game.Fx.Flash(at, storm, 5f, 6f, 0.18f);
                }
                foe.Health.TakeDamage(DamageInfo.Make(Hit(StrainBattleRules.CurrentDamage) * StrainBattleRules.Leap(hop), at, at - from, p.gameObject, DamageType.Power));
                from = at;
                hop++;
            }
            _foes.Clear();
            if (hop == 0) return false;
            StrainSounds.Play(StrainSounds.Clip.Current, p.ChestPosition, 0.9f, UnityEngine.Random.Range(0.96f, 1.06f), 70f);
            return true;
        }

        // ================================================================== Void: Fallstone, Third Toll

        /// <summary>The stone hits the ground, and everything near is dragged to it.</summary>
        private void Slam(PlayerController p, Vector3 at)
        {
            Color dark = KeepLook.Glow(WarFamily.Void);
            LookPower.Burst(at, at + Vector3.up, ResonanceState.Unmoored, 1.25f);
            ShapesOf.Orb(at + Vector3.up * 1.1f, 1.1f, 0.6f);
            if (Game.Fx != null)
            {
                Game.Fx.GroundDust(at, 2.6f, Calm ? 6 : 16);
                Game.Fx.ShadowBurst(at + Vector3.up * 0.6f, dark, Calm ? 8 : 20, 1.2f);
                Game.Fx.Flash(at + Vector3.up, dark, Calm ? 5f : 10f, 14f, 0.35f);
            }
            Shake(at, 0.35f);
            Strike(p, at + Vector3.up * 0.8f, StrainBattleRules.StoneReach, StrainBattleRules.StoneDamage, ResonanceState.Unmoored, 2.2f, 7.5f);
        }

        /// <summary>The bell rings: every mark near the player shatters in its own colour. It raises no event, so it never counts itself.</summary>
        private void Toll(PlayerController p)
        {
            Vector3 heart = p.ChestPosition;
            float hurt = Hit(StrainBattleRules.TollDamage) * ResonatorRules.MarkPower(_war.CoreLevel);
            int broke = 0;
            _foes.Clear();
            _foes.AddRange(LootCombat.FoesAround(p.transform.position, StrainBattleRules.TollReach, p.gameObject));
            for (int i = 0; i < _foes.Count && broke < StrainBattleRules.TollTargets; i++)
            {
                CharacterBase c = _foes[i];
                if (c == null || c.IsDead || c.NeverHarmed || c.Health == null) continue;
                ResonanceState mark = ResonanceSystem.StateOf(c);
                WarFamily f;
                if (!CrystalWarSystem.FamilyOfMark(mark, out f)) continue;
                ResonanceSystem.ClearMark(c);
                Vector3 at = c.ChestPosition;
                ShapesOf.Streak(f, heart, at, 0.12f, 0.3f);
                if (broke < (Calm ? 2 : 4)) LookPower.Burst(c.transform.position, at, mark, 1.05f);
                if (Game.Fx != null)
                {
                    Game.Fx.CrystalBurst(at, KeepLook.Glow(f), Calm ? 8 : 22, 1.4f);
                    Game.Fx.Flash(at, KeepLook.Glow(f), 5f, 7f, 0.22f);
                }
                c.Health.TakeDamage(DamageInfo.Make(hurt, at, at - heart, p.gameObject, DamageType.Power));
                broke++;
            }
            _foes.Clear();
            ShapesOf.Glow(WarFamily.Void, heart, 2f, StrainBattleRules.TollReach * 0.9f, 0.4f);
            if (Game.Fx != null) Game.Fx.ShadowBurst(heart, KeepLook.Glow(WarFamily.Void), Calm ? 6 : 14, 1f);
            Shake(heart, 0.25f);
        }

        // ================================================================== Glass: Kinlight (Glass Twin is the decoy)

        /// <summary>Light runs between the pet and Malik, and both heal. A pet that is down or part of a vehicle gets nothing.</summary>
        private void Kinlight(PlayerController p, float share)
        {
            float strength = Mathf.Max(0f, share) * _war.StrainStrength;
            Color glass = KeepLook.Glow(WarFamily.Glass);
            Vector3 heart = p.ChestPosition;
            if (p.Health != null) p.Health.Heal(p.Health.MaxHealth * StrainBattleRules.KinHero * strength);
            CompanionRecord pet = Game.Bonds != null ? Game.Bonds.Active : null;
            Transform body = pet != null ? Game.Bonds.ActiveBody : null;
            if (pet != null && pet.State != (int)CompanionState.Downed && pet.State != (int)CompanionState.Fused)
                pet.Health01 = Mathf.Min(1f, pet.Health01 + StrainBattleRules.KinPet * strength);
            if (body != null)
            {
                Vector3 other = body.position + Vector3.up * 0.8f;
                for (int i = 0; i < (Calm ? 1 : 3); i++) _beams.Line(other, heart, glass, 0.18f - 0.05f * i, 0.55f, 0.08f + 0.12f * i);
                if (Game.Fx != null) Game.Fx.CrystalBurst(other, glass, Calm ? 8 : 20, 0.8f);
            }
            ShapesOf.Glow(WarFamily.Glass, heart, 0.6f, 2.8f, 0.5f);
            if (Game.Fx != null)
            {
                Game.Fx.CrystalBurst(heart, glass, Calm ? 8 : 20, 0.8f);
                Game.Fx.Flash(heart, glass, Calm ? 2.5f : 5f, 7f, 0.4f);
            }
            StrainSounds.Play(StrainSounds.Clip.Kin, heart, 0.85f, 1f, 50f);
        }
    }
}
