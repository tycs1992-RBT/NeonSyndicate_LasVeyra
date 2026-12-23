using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The traits and the named guns on the live shot (numbers and sentences in GunTraitRules and GunUniqueRules). The gun's
    /// own code calls the hooks in this file: a new gun in hand, a shot being made, after the shot, a hit, a wall. What a
    /// trait then does (lightning, seekers, bursts) waits in a small fixed list and happens in GunTraitTick, once a frame
    /// (WeaponController.GunTraits.Work). Trait damage carries no weapon id, so it never starts another trait or a Resonance
    /// Burst, and it only touches foes.
    /// </summary>
    public sealed partial class WeaponController
    {
        private readonly GunTraitBudget _gtBudget = new GunTraitBudget();
        private int _gtUid = int.MinValue, _gtMask, _gtUnique = -1, _gtFrame = -1;
        private GunAction _gtAction;
        private int _gtShots, _gtBurst, _gtPull, _gtEvents, _gtStreak, _gtKills, _gtTicks, _gtWallTicks, _gtBeamFresh, _gtWalls;
        private long _gtSerial = -1, _gtWallSerial = -1;
        private float _gtSpin, _gtFullUntil = -99f, _gtStreakUntil = -99f, _gtRushUntil = -99f, _gtHeal, _gtCritAt = -99f, _gtBeamBoost = 1f, _gtBeamShare = 1f;
        private bool _gtReady, _gtBeamCrit, _gtStruck;

        private bool Gt(LootTrait t) { return (_gtMask & (1 << (int)t)) != 0; }

        private static int GtMask(LootGun g)
        {
            int m = 0;
            if (g != null) for (int i = 0; i < g.Traits.Count; i++) m |= 1 << (int)g.Traits[i];
            return m;
        }

        /// <summary>True when a shot was fired by the ordinary loot gun that is in the player's hand now (never for trait shots).</summary>
        private bool GtOwns(CrystalShotSpec s)
        {
            return IsPlayer && s != null && s.WeaponId >= 0 && _gtUid != int.MinValue && (s.Uid > 0 ? s.Uid : -1 - s.WeaponId) == _gtUid;
        }

        private bool GtHolds(WeaponDef d) { return _gtUid != int.MinValue && d != null && d.Loot != null && CrystalKey(d) == _gtUid; }

        // ------------------------------------------------------------------ the gun

        /// <summary>Another gun is in hand: its traits are read and every counter starts afresh.</summary>
        private void GunTraitSync(WeaponDef d)
        {
            LootGun g = d != null && GunActionRules.Of(d) != GunAction.None ? d.Loot : null;
            _gtUid = g != null ? CrystalKey(d) : int.MinValue;
            _gtMask = GtMask(g);
            _gtUnique = g != null && g.Unique < GunUniqueRules.Count ? g.Unique : -1;
            _gtAction = GunActionRules.Of(d);
            _gtShots = _gtBurst = _gtPull = _gtEvents = _gtStreak = _gtTicks = _gtWallTicks = _gtBeamFresh = 0;
            _gtSpin = 0f;
            _gtFullUntil = -99f;
            _gtReady = false;
            _gtBeamBoost = _gtBeamShare = 1f;
            _gtBudget.Clear();
        }

        /// <summary>The one critical roll of a shot, with the steps of Critical Cascade.</summary>
        private bool CrystalCritRoll(WeaponDef d)
        {
            if (d == null || !(d.CritChance > 0f)) return false;
            float chance = d.CritChance;
            if (Gt(LootTrait.CritCascade) && GtHolds(d)) chance += CritStacks * GunTraitRules.CascadeStep;
            return Random.value < chance;
        }

        /// <summary>Times the heat of a shot (one named gun runs cooler at night).</summary>
        private float GunTraitHeat { get { return _gtUnique < 0 || Game.Atmo == null ? 1f : GunUniqueRules.Heat(_gtUnique, Game.Atmo.Hours); } }

        /// <summary>True for the one gun nobody hears.</summary>
        private bool GunTraitSilent { get { return _gtUnique == GunUniqueRules.QuietLantern; } }

        // ------------------------------------------------------------------ one shot

        /// <summary>A shot is being made: its critical roll and everything that makes this very shot stronger.</summary>
        private void GunTraitPrime(CrystalShotSpec spec, WeaponDef d)
        {
            spec.Crit = CrystalCritRoll(d);
            if (!GtOwns(spec)) return;
            float boost = GunUniqueRules.Streak(_gtUnique, Time.time < _gtStreakUntil ? _gtStreak : 0);
            if (Gt(LootTrait.ChargeShot) && Time.time - _gfShotAt >= GunTraitRules.ChargeWait)
            {
                boost *= GunTraitRules.ChargeBoost(_gtAction);
                GtRestedFx();
            }
            if (Gt(LootTrait.BurstFire) && _gtBurst == GunTraitRules.BurstShots - 1) boost *= GunTraitRules.BurstThird;
            if (_gtUnique == GunUniqueRules.LuckyStatic && (_gtShots + 1) % GunUniqueRules.LuckyEvery == 0) spec.Crit = true;
            spec.Boost = boost;
            spec.Damage *= boost;
            spec.Secondary *= boost;
        }

        /// <summary>Seconds to the next shot of a stream: Burst Fire and Spin Up change it, every other gun keeps its own.</summary>
        private float GunTraitPace(WeaponDef d)
        {
            if (!GtHolds(d)) return d.Interval;
            if (Gt(LootTrait.BurstFire)) return GunTraitRules.BurstPace(d.Interval, _gtBurst);
            return Gt(LootTrait.SpinUp) ? GunTraitRules.SpinPace(d.Interval, _gtSpin) : d.Interval;
        }

        /// <summary>One press of a pistol with Burst Fire: two more shots follow by themselves.</summary>
        private void GunTraitPress()
        {
            if (Gt(LootTrait.BurstFire) && _gtAction == GunAction.Shard) _gtPull = GunTraitRules.BurstShots - 1;
        }

        /// <summary>After one shot of the gun: seekers, side shards, the second barrel and the nova of an overheat.</summary>
        private void GunTraitShot(WeaponDef d, CrystalBehavior b, Vector3 muzzle, Vector3 dir, bool charged, bool overheated)
        {
            if (!IsPlayer || !GtHolds(d)) return;
            _gtShots++;
            _gtReady = false;
            // An instant shot that struck nobody ends the row of hits.
            if (!_gtStruck) _gtStreak = 0;
            _gtStruck = false;
            if (Gt(LootTrait.BurstFire)) _gtBurst = (_gtBurst + 1) % GunTraitRules.BurstShots;
            float shot = GtShotDamage(d);
            _gtBudget.Rate(shot * DamageScale / Mathf.Max(0.05f, d.Interval));
            if (Gt(LootTrait.HomingRockets) && _gtShots % GtSeekEvery() == 0) GtQueue(GtJob.Seek, 0.04f, muzzle, dir, null, shot * GtSeekShots(), 0f, false);
            if (Gt(LootTrait.SplitShot) && !charged && _gtShots % GunTraitRules.Every(LootTrait.SplitShot, _gtAction) == 0) GtSideShards(d, muzzle, dir);
            if (Gt(LootTrait.DoubleBarrel)) GtQueue(GtJob.Second, GunTraitRules.DoubleGap, muzzle, dir, null, shot * GunTraitRules.DoubleShare(_gtAction), 0f, false);
            if (overheated) GunTraitOverheat(d);
        }

        /// <summary>The gun overheated: Burst Fire stops and Overheat Nova goes off.</summary>
        private void GunTraitOverheat(WeaponDef d)
        {
            _gtPull = 0;
            if (!GtHolds(d) || !Gt(LootTrait.EmptyNova)) return;
            float perSecond = GtShotDamage(d) * DamageScale / Mathf.Max(0.05f, d.Interval);
            GtQueue(GtJob.Nova, 0.05f, transform.position, Vector3.up, null, GunTraitRules.NovaDamage(perSecond), GunTraitRules.NovaRadius, false);
        }

        /// <summary>Damage of one shot of the gun with all its shards.</summary>
        private static float GtShotDamage(WeaponDef d) { return d.ShotDamage * Mathf.Max(1, d.Pellets); }

        private int GtSeekEvery()
        {
            int n = GunTraitRules.Every(LootTrait.HomingRockets, _gtAction);
            return _gtUnique == GunUniqueRules.MothSwarm ? Mathf.Max(1, n / 2) : n;
        }

        /// <summary>One seeker in shots of the gun (twice as many are a little lighter each, so the sum stays fair).</summary>
        private float GtSeekShots()
        {
            return GunTraitRules.SeekShots(_gtAction) * (_gtUnique == GunUniqueRules.MothSwarm ? 0.7f : 1f);
        }

        // ------------------------------------------------------------------ one hit

        /// <summary>
        /// A shot of the gun in hand struck a foe. plain is its damage without the critical and without trait boosts; the beam
        /// calls this once per tick, a cloud of shards once per shard (only the first one counts as the hit of the shot).
        /// </summary>
        private void GunTraitHit(CrystalShotSpec spec, IDamageable target, CharacterBase body, Vector3 point, Vector3 dir, float plain, float dealt, bool killed)
        {
            if (body == null) return;
            WeaponDef d = Current;
            if (!GtHolds(d)) return;
            if (spec.WeaponId < 0)
            {
                // A shard of a trait only counts when it brought the enemy down.
                if (killed) GtKill(point);
                return;
            }
            if (!GtOwns(spec)) return;
            _gtStruck = true;
            float now = Time.time;
            _gtBudget.Direct(CrystalShots.ActorId(target), plain, plain * (spec.Boost - 1f), now);
            bool beam = _gtAction == GunAction.Beam;
            bool fresh = beam || spec.ActionSerial04N != _gtSerial;
            _gtSerial = spec.ActionSerial04N;
            if (Gt(LootTrait.LifeSteal)) _gtHeal = Mathf.Min(GunTraitRules.LifePerSecond, _gtHeal + dealt * GunTraitRules.LifeShare);
            if (spec.Crit && now - _gtCritAt > (beam ? 0.45f : 0.05f)) GtCrit(body, now);
            if (fresh && _gtUnique == GunUniqueRules.Hoarfrost)
            {
                _gtStreak = now < _gtStreakUntil ? Mathf.Min(GunUniqueRules.FrostMost, _gtStreak + 1) : 1;
                _gtStreakUntil = now + GunUniqueRules.FrostSeconds;
            }
            float shot = GtShotDamage(d);
            if (beam) GtBeamHit(spec, body, point, dir, d);
            else if (fresh)
            {
                _gtEvents++;
                if (Gt(LootTrait.ExplosiveRounds)) GtQueue(GtJob.Splash, 0f, point - dir * 0.1f, dir, body, shot * GunTraitRules.SplashShare, GunTraitRules.SplashRadius, false);
                if (Gt(LootTrait.ChainLightning) && _gtEvents % GunTraitRules.Every(LootTrait.ChainLightning, _gtAction) == 0)
                    GtQueue(GtJob.Chain, 0.02f, point, dir, body, shot * GunTraitRules.ChainShots(_gtAction), _gtAction == GunAction.Orb ? spec.Radius : 0f, false);
            }
            if (_gtUnique == GunUniqueRules.BrassMagistrate && !killed && GtVerdict(body)) killed = true;
            if (killed) GtKill(point);
        }

        /// <summary>A launcher's orb burst (whether it hit somebody or not): one named gun strikes the same place again.</summary>
        internal void GunTraitBlast(CrystalShotSpec spec, Vector3 centre)
        {
            WeaponDef d = Current;
            if (_gtUnique != GunUniqueRules.ForemansOrder || !GtOwns(spec) || !GtHolds(d)) return;
            GtQueue(GtJob.Again, GunUniqueRules.OrderWait, centre, Vector3.up, null, GtShotDamage(d) * GunUniqueRules.OrderShare, spec.Radius, false);
        }

        private void GtCrit(CharacterBase body, float now)
        {
            _gtCritAt = now;
            if (Gt(LootTrait.CritCascade))
            {
                CritStacks = Mathf.Min(GunTraitRules.CascadeMax, CritStacks + 1);
                _critStackUntil = now + GunTraitRules.CascadeSeconds;
                GunTraitSounds.Play(GunTraitSounds.Clip.Ready, MuzzlePosition, 0.22f, 0.9f + 0.12f * CritStacks);
            }
            if (_gtUnique == GunUniqueRules.CanalOath && !body.IsDead) LootCombat.ApplyElement(body, Element.Frost, 1f, 0f, gameObject);
        }

        /// <summary>Brass Magistrate: an ordinary enemy that is nearly down falls at once.</summary>
        private bool GtVerdict(CharacterBase body)
        {
            CharacterHealth h = body.Health;
            if (h == null || body.IsDead || h.Health > h.MaxHealth * GunUniqueRules.VerdictBelow || GtStrong(body) || !GtMayHurt(body)) return false;
            Vector3 at = GtChest(body);
            DamageInfo info = DamageInfo.Make(h.Health + h.Armor + 50f, at, at - MuzzlePosition, gameObject, DamageType.Power);
            info.Force = 4f;
            h.TakeDamage(info);
            HitMarks.OnStrike(h, body.IsDead);
            GtGlow(at, 0.3f, 2f, 0.3f);
            GunTraitSounds.Play(GunTraitSounds.Clip.Verdict, at, 0.8f, 1f);
            if (Game.Hud != null) Game.Hud.CombatText("Verdict", UIKit.Gold);
            return body.IsDead;
        }

        /// <summary>Elites, champions, great beasts and bosses: no trait finishes or throws them.</summary>
        private static bool GtStrong(CharacterBase c)
        {
            if (ResonanceSystem.IsBossLike(c)) return true;
            NpcController n = c as NpcController;
            if (n != null) return n.Elite || n.IsChampion;
            Creature cr = c as Creature;
            return cr != null && (cr.Elite || cr.Size > 2.5f);
        }

        /// <summary>A foe fell to the gun or to one of its traits: the kill traits. None of them deals damage, so nothing can go round in circles.</summary>
        private void GtKill(Vector3 point)
        {
            float now = Time.time;
            _gtKills++;
            if (Gt(LootTrait.RefillOnKill) && _crHeat != null && _crHeat.Cool(_gtUid, GunTraitRules.CoolKill) > 0.02f) GtCoolFx();
            if (_gtUnique == GunUniqueRules.DoorPrize && (point - transform.position).magnitude <= GunUniqueRules.RushNear)
            {
                _gtRushUntil = now + GunUniqueRules.RushSeconds;
                GunTraitSounds.Play(GunTraitSounds.Clip.Boon, transform.position + Vector3.up, 0.6f, 1.2f);
                if (Game.Fx != null) Game.Fx.GroundDust(transform.position, 1.2f, 8);
            }
            if (_gtUnique == GunUniqueRules.ThousandWishes && _gtKills % GunUniqueRules.WishKills == 0)
            {
                if (Game.Player != null && Game.Player.Health != null) Game.Player.Health.Heal(GunUniqueRules.WishHealth);
                if (_crHeat != null) _crHeat.Cool(_gtUid, 1f);
                GtGlow(transform.position + Vector3.up * 1.2f, 0.4f, 2.6f, 0.5f);
                GunTraitSounds.Play(GunTraitSounds.Clip.Boon, transform.position + Vector3.up, 0.8f, 0.85f);
                if (Game.Hud != null) Game.Hud.CombatText("A wish: 40 health and a cold gun", UIKit.Gold);
            }
            if (_gtUnique == GunUniqueRules.SkylineRequiem)
            {
                _gtFullUntil = now + GunUniqueRules.RequiemSeconds;
                GunTraitSounds.Play(GunTraitSounds.Clip.Boon, MuzzlePosition, 0.5f, 1.5f);
            }
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>Once a frame, whatever is in hand: the spin, the rest, the burst of a pistol, healing and the waiting effects.</summary>
        internal void GunTraitTick(float dt)
        {
            if (!IsPlayer || _gtFrame == Time.frameCount) return;
            _gtFrame = Time.frameCount;
            float now = Time.time;
            WeaponDef d = Current;
            bool holds = GtHolds(d);
            if (holds) _gtMask = GtMask(d.Loot);
            bool firing = holds && now - _gfShotAt < Mathf.Max(0.2f, d.Interval * 1.5f) && _crHeat != null && !_crHeat.IsVenting(_gtUid);
            if (now < _gtFullUntil) _gtSpin = 1f;
            else _gtSpin = GunTraitRules.Spin(_gtSpin, firing && Gt(LootTrait.SpinUp), dt);
            if (!firing) _gtBurst = 0;
            if (CritStacks > 0 && now > _critStackUntil) CritStacks = 0;
            if (holds && Gt(LootTrait.ChargeShot) && !_gtReady && now - _gfShotAt >= GunTraitRules.ChargeWait && _crHeat != null && !_crHeat.IsVenting(_gtUid))
            {
                _gtReady = true;
                if (now - _gfShotAt < 60f)
                {
                    GunTraitSounds.Play(GunTraitSounds.Clip.Ready, MuzzlePosition, 0.5f, 1f);
                    GtHandGlow(0.45f, 0.4f);
                }
            }
            GtHealTick(dt);
            GtPullTick(d, holds);
            GtRun(now, d);
            GunTraitSystem.MoveFactor = now < _gtRushUntil ? GunUniqueRules.RushSpeed : 1f;
        }

        private void GtHealTick(float dt)
        {
            if (_gtHeal <= 0f || !(dt > 0f)) return;
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || p.Health == null || p.Health.Health >= p.Health.MaxHealth)
            {
                _gtHeal = 0f;
                return;
            }
            float give = Mathf.Min(_gtHeal, GunTraitRules.LifePerSecond * dt);
            _gtHeal -= give;
            p.Health.Heal(give);
            GtHealFx();
        }

        /// <summary>The two shots that follow one press of a burst pistol.</summary>
        private void GtPullTick(WeaponDef d, bool holds)
        {
            if (_gtPull <= 0) return;
            CrystalProfile p = CrystalFocusDb.Get(CrystalBehavior.Shardwake);
            string block = CrystalBlockReason();
            if (!holds || p == null || _crHeat == null || !_crHeat.CanFire(_gtUid) || (block != null && block != "vehicle") || Game.Player == null)
            {
                _gtPull = 0;
                return;
            }
            if (!CanAct) return;
            _gtPull--;
            if (!ShardwakeShot(d, p, Game.Player.AimPoint, _gfAsked)) _gtPull = 0;
        }

        /// <summary>What runs right now, for the line under the crosshair: 0 nothing, 1 rested, 2 spin, 3 running faster, 4 hits in a row, 5 seconds of full spin.</summary>
        internal int GunTraitState(out float fill)
        {
            fill = 0f;
            float now = Time.time;
            if (now < _gtRushUntil)
            {
                fill = (_gtRushUntil - now) / GunUniqueRules.RushSeconds;
                return 3;
            }
            if (!GtHolds(Current)) return 0;
            if (now < _gtFullUntil)
            {
                fill = (_gtFullUntil - now) / GunUniqueRules.RequiemSeconds;
                return 5;
            }
            // Only around a fight, not on every walk through the city.
            if (Gt(LootTrait.ChargeShot) && _gtReady && (now - _gfShotAt < 8f || (Game.Player != null && Game.Player.AimingDownSights)))
            {
                fill = 1f;
                return 1;
            }
            if (Gt(LootTrait.SpinUp) && _gtSpin > 0.05f)
            {
                fill = _gtSpin;
                return 2;
            }
            if (_gtUnique == GunUniqueRules.Hoarfrost && _gtStreak > 0 && now < _gtStreakUntil)
            {
                fill = _gtStreak / (float)GunUniqueRules.FrostMost;
                return 4;
            }
            return 0;
        }

        /// <summary>Heats the gun in hand almost to the limit (debug). False when it carries no loot gun.</summary>
        internal bool DebugAlmostHot()
        {
            if (!IsPlayer || !GtHolds(Current)) return false;
            EnsureCrystal();
            _crHeat.Add(_gtUid, Mathf.Max(0f, 0.985f - _crHeat.HeatOf(_gtUid)), 1.5f);
            return true;
        }

        /// <summary>One line about the gun in hand for the F2 page.</summary>
        internal string GunTraitLine()
        {
            WeaponDef d = Current;
            if (!GtHolds(d)) return "In hand: no loot gun with traits";
            return "In hand: " + d.Name + ". Shots " + _gtShots + ", hits " + _gtEvents + ", kills " + _gtKills + ", spin " + Mathf.RoundToInt(_gtSpin * 100f) + "%, shots until it overheats "
                + Mathf.RoundToInt(1f / Mathf.Max(0.001f, d.HeatPerShot)) + ", reach " + Mathf.RoundToInt(d.Range) + " m.";
        }
    }
}
