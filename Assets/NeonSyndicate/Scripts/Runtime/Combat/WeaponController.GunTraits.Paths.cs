using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Traits that change where a shot goes: through a body, through thin cover, off a wall or into it. One part each for the
    /// flying shards, the instant pulse of hand cannons and snipers, and the beam.
    /// </summary>
    public sealed partial class WeaponController
    {
        private readonly CharacterBase[] _gtBehind = new CharacterBase[GunTraitRules.PierceBodies];
        private int _gtBehindCount;
        private Vector3 _gtBehindEnd;

        /// <summary>
        /// The far side of thin cover: looks back from just behind the thickest cover a shot can break. Nothing is found when
        /// the wall is thicker than that.
        /// </summary>
        private static bool GtThin(Vector3 point, Vector3 dir, out Vector3 exit)
        {
            Vector3 far = point + dir * (GunTraitRules.CoverThick + 0.05f);
            RaycastHit hit;
            bool thin = Physics.Raycast(far, -dir, out hit, GunTraitRules.CoverThick + 0.04f, CrystalShots.BlockerMask, QueryTriggerInteraction.Ignore);
            // Clear of the far side by more than the shard is wide, or the next step would count as stuck in the wall.
            exit = thin ? hit.point + hit.normal * 0.1f + dir * 0.02f : point;
            return thin;
        }

        private void GtBreakFx(Vector3 exit, Vector3 dir)
        {
            if (Game.Fx != null) Game.Fx.Sparks(exit, dir * 5f, PowerFx.Calm ? 2 : 6);
            GtGlow(exit, 0.1f, 0.7f, 0.14f);
        }

        /// <summary>A shot of the gun ended on a wall: it may bounce, and a bursting shard stays in the wall for a moment.</summary>
        private void GtWallMiss(Vector3 point, Vector3 normal, Vector3 dir, float bounce, float stick)
        {
            Vector3 off = point + normal * 0.12f;
            if (Gt(LootTrait.Ricochet)) GtQueue(GtJob.Bounce, 0.02f, off, Vector3.Reflect(dir, normal), null, bounce * GunTraitRules.BounceShare, 0f, _gtUnique == GunUniqueRules.AlleySaint);
            if (!Gt(LootTrait.ExplosiveRounds)) return;
            if (!GtQueue(GtJob.Stick, GunTraitRules.StickSeconds, off, normal, null, stick * GunTraitRules.StickShare, GunTraitRules.SplashRadius, false)) return;
            PowerFx fx = GunTraitSystem.Visuals;
            if (fx != null) fx.Grow(GunTraitSystem.FamilyOf(Current), false, point - normal * 0.03f, Quaternion.FromToRotation(Vector3.up, (normal - dir * 0.35f).normalized), 0.42f, 0.05f, GunTraitRules.StickSeconds - 0.08f, 0.06f);
            GunTraitSounds.Play(GunTraitSounds.Clip.Stick, point, 0.35f, 1f);
        }

        // ------------------------------------------------------------------ flying shards (called by CrystalShots)

        /// <summary>A shard met a wall. True: it broke through thin cover and flies on, weaker.</summary>
        internal bool GunTraitWall(CrystalShot s, CrystalCastHit c, Vector3 dir)
        {
            if (!GtOwns(s.Spec) || !GtHolds(Current)) return false;
            Vector3 exit;
            if (Gt(LootTrait.Penetrator) && !s.Walled && GtThin(c.Point, dir, out exit))
            {
                s.Walled = true;
                s.Share *= GunTraitRules.CoverKeep;
                s.Pos = exit;
                GtBreakFx(exit, dir);
                return true;
            }
            // A cloud of shards sends only a few of them on; the crystals that stay in the wall share the damage of the whole cloud.
            if (s.Spec.ActionSerial04N != _gtWallSerial)
            {
                _gtWallSerial = s.Spec.ActionSerial04N;
                _gtWalls = 0;
            }
            int most = GunTraitRules.BouncesPerShot(_gtAction);
            if (_gtWalls++ < most) GtWallMiss(c.Point, c.Normal, dir, s.Spec.Damage, s.Spec.Damage * Mathf.Max(1, Current.Pellets) / most);
            return false;
        }

        /// <summary>
        /// A shard struck a body. True: it goes on behind it with a weaker charge that belongs to the trait (no weapon id).
        /// </summary>
        internal bool GunTraitThrough(CrystalShot s, CrystalCastHit c, float amount)
        {
            if (!Gt(LootTrait.Piercing) || s.Through >= GunTraitRules.PierceBodies || !(c.Target is CharacterHealth)) return false;
            if (s.Through == 0 && !GtOwns(s.Spec)) return false;
            WeaponDef d = Current;
            if (!GtHolds(d)) return false;
            CrystalShotSpec next = GtSpec(d, amount * GunTraitRules.PierceKeep, false);
            if (next == null) return false;
            CrystalShots.Rearm(s, next);
            s.Through++;
            s.Share = 1f;
            GtGlow(c.Point, 0.15f, 0.8f, 0.12f);
            return true;
        }

        // ------------------------------------------------------------------ the instant pulse

        /// <summary>A pulse met a wall. True: it broke through thin cover and struck somebody behind it (end moves there).</summary>
        private bool GunTraitPulseWall(CrystalShotSpec spec, CrystalCastHit wall, Vector3 muzzle, Vector3 dir, float reach, ref Vector3 end)
        {
            if (!GtOwns(spec)) return false;
            Vector3 exit;
            if (Gt(LootTrait.Penetrator) && GtThin(wall.Point, dir, out exit))
            {
                float left = reach - (exit - muzzle).magnitude;
                int n = left > 0.5f ? CrystalShots.Query(exit, PulseRadius, dir, left, transform, CrystalOwnVehicleBody, IsPlayer) : 0;
                CrystalCastHit c = n > 0 ? CrystalShots.CastAt(0) : new CrystalCastHit();
                if (n > 0 && !c.Blocker)
                {
                    end = c.Point;
                    GtBreakFx(exit, dir);
                    bool killed;
                    CrystalStrike(spec, c.Target, c.Collider, c.Point, c.Normal, dir, spec.Damage * GunTraitRules.CoverKeep, DamageType.Bullet, 4f, spec.TakeProc(), true, out killed);
                    return true;
                }
            }
            GtWallMiss(wall.Point, wall.Normal, dir, spec.Damage, spec.Damage);
            return false;
        }

        /// <summary>Remembers who stands behind the first body of the last query (before the hit changes anything).</summary>
        private void GunTraitRemember(int hits, Vector3 far)
        {
            _gtBehindCount = 0;
            _gtBehindEnd = far;
            if (_gtUid == int.MinValue || !Gt(LootTrait.Piercing)) return;
            for (int i = 1; i < hits; i++)
            {
                CrystalCastHit c = CrystalShots.CastAt(i);
                if (c.Blocker)
                {
                    _gtBehindEnd = c.Point;
                    return;
                }
                CharacterHealth ch = c.Target as CharacterHealth;
                if (ch == null || ch.Owner == null) continue;
                _gtBehind[_gtBehindCount++] = ch.Owner;
                if (_gtBehindCount < GunTraitRules.PierceBodies) continue;
                _gtBehindEnd = c.Point;
                return;
            }
        }

        /// <summary>The pulse goes on through the first body and strikes the remembered ones.</summary>
        private void GunTraitPulseThrough(CrystalShotSpec spec, Vector3 muzzle, ref Vector3 end)
        {
            if (!GtOwns(spec) || !Gt(LootTrait.Piercing)) return;
            float damage = spec.Damage;
            for (int i = 0; i < _gtBehindCount; i++)
            {
                damage *= GunTraitRules.PierceKeep;
                if (GtDeal(_gtBehind[i], damage, muzzle, 3f)) GtGlow(GtChest(_gtBehind[i]), 0.15f, 0.9f, 0.14f);
                _gtBehind[i] = null;
            }
            _gtBehindCount = 0;
            end = _gtBehindEnd;
        }

        // ------------------------------------------------------------------ the beam

        /// <summary>The beam starts: a rested gun burns stronger for its first ticks.</summary>
        private void GunTraitBeamStart()
        {
            _gtBeamFresh = 0;
            _gtBeamCrit = false;
            if (_gtUid == int.MinValue || !Gt(LootTrait.ChargeShot) || Time.time - _gfShotAt < GunTraitRules.ChargeWait) return;
            _gtBeamFresh = GunTraitRules.ChargeTicks;
            _gtReady = false;
            GtRestedFx();
        }

        /// <summary>
        /// Where the beam really ends: through the first body (Piercing) or through thin cover onto the one behind it
        /// (Cover Breaker). hit is where the damage lands, end is where the light stops.
        /// </summary>
        private void GunTraitBeamPath(WeaponDef d, int n, Vector3 muzzle, float radius, float reach, ref IDamageable tgt, ref Collider tgtCol, ref Vector3 tgtNormal,
            ref Vector3 hit, ref Vector3 end, ref bool blocked)
        {
            _gtBeamShare = 1f;
            _gtBehindCount = 0;
            if (n <= 0 || !GtHolds(d)) return;
            Vector3 exit;
            if (blocked)
            {
                if (!Gt(LootTrait.Penetrator) || !GtThin(hit, _crBeamDir, out exit)) return;
                float left = reach - (exit - muzzle).magnitude;
                int m = left > 0.5f ? CrystalShots.Query(exit, radius * 0.6f, _crBeamDir, left, transform, CrystalOwnVehicleBody, IsPlayer) : 0;
                if (m <= 0) return;
                CrystalCastHit c = CrystalShots.CastAt(0);
                if (c.Blocker) return;
                tgt = c.Target;
                tgtCol = c.Collider;
                tgtNormal = c.Normal;
                hit = end = c.Point;
                blocked = false;
                _gtBeamShare = GunTraitRules.CoverKeep;
                return;
            }
            GunTraitRemember(n, muzzle + _crBeamDir * reach);
            if (Gt(LootTrait.Piercing)) end = _gtBehindEnd;
        }

        /// <summary>Times the damage of this tick (ramp is what the beam has grown to by itself).</summary>
        private float GunTraitBeam(WeaponDef d, float ramp, bool contact)
        {
            _gtBeamBoost = 1f;
            if (!GtHolds(d)) return ramp;
            if (_gtUnique == GunUniqueRules.VeilWhisper) ramp = Mathf.Max(ramp, GunUniqueRules.WhisperStart);
            if (_gtBeamFresh > 0)
            {
                if (contact) _gtBeamFresh--;
                _gtBeamBoost *= GunTraitRules.ChargeBoost(GunAction.Beam);
            }
            if (Gt(LootTrait.SpinUp)) _gtBeamBoost *= 1f + GunTraitRules.SpinMax * _gtSpin;
            return ramp * _gtBeamBoost * _gtBeamShare;
        }

        /// <summary>Before a tick strikes: the critical of this half second (rolled once per window, like the element) and the boost.</summary>
        private void GunTraitBeamSpec(CrystalShotSpec spec, WeaponDef d, bool window)
        {
            if (GunActionRules.Of(d) != GunAction.Beam) return;
            if (window) _gtBeamCrit = CrystalCritRoll(d);
            spec.Crit = _gtBeamCrit;
            spec.Boost = _gtBeamBoost;
        }

        /// <summary>One tick of the beam on a foe: the traits that act every few ticks.</summary>
        private void GtBeamHit(CrystalShotSpec spec, CharacterBase body, Vector3 point, Vector3 dir, WeaponDef d)
        {
            _gtTicks++;
            float tick = d.ShotDamage;
            _gtBudget.Rate(tick * DamageScale / CrystalFocusDb.BeamTick);
            if (Gt(LootTrait.ExplosiveRounds) && _gtTicks % GunTraitRules.SplashTicks == 0)
                GtQueue(GtJob.Splash, 0f, point - dir * 0.1f, dir, body, tick * GunTraitRules.SplashTicks * GunTraitRules.SplashShare, GunTraitRules.SplashRadius, false);
            if (Gt(LootTrait.ChainLightning) && _gtTicks % GunTraitRules.Every(LootTrait.ChainLightning, GunAction.Beam) == 0)
                GtQueue(GtJob.Chain, 0f, point, dir, body, tick * GunTraitRules.ChainShots(GunAction.Beam), 0f, false);
            if (Gt(LootTrait.HomingRockets) && _gtTicks % GunTraitRules.Every(LootTrait.HomingRockets, GunAction.Beam) == 0)
                GtQueue(GtJob.Seek, 0f, MuzzlePosition, dir, null, tick * GunTraitRules.SeekShots(GunAction.Beam), 0f, false);
            if ((_gtTicks & 1) != 0) return;
            // Every second tick: two ticks' worth on everybody the light reaches besides the first.
            float two = tick * 2f;
            for (int i = 0; i < _gtBehindCount; i++)
            {
                two *= GunTraitRules.PierceKeep;
                GtDeal(_gtBehind[i], two, point, 0.3f);
            }
            if (Gt(LootTrait.SplitShot)) GtSplitBeam(body, point, tick * 2f * GunTraitRules.SplitBeam, _gtUnique == GunUniqueRules.PrismRiot ? GunUniqueRules.RiotBeams : 2);
            if (_gtUnique == GunUniqueRules.QueensReflection) GtSplitBeam(body, point, tick * 2f * GunUniqueRules.ReflectShare, 1);
        }

        /// <summary>Thin beams from the struck body to the nearest others.</summary>
        private void GtSplitBeam(CharacterBase body, Vector3 point, float damage, int most)
        {
            PowerFx fx = GunTraitSystem.Visuals;
            WarFamily f = GunTraitSystem.FamilyOf(Current);
            _gtFoes.Clear();
            _gtFoes.AddRange(LootCombat.FoesAround(point, GunTraitRules.SplitRange, gameObject));
            Vector3 from = GtChest(body);
            GtNearestFirst(from);
            int done = 0;
            for (int i = 0; i < _gtFoes.Count && done < most; i++)
            {
                CharacterBase c = _gtFoes[i];
                if (c == body || !GtMayHurt(c)) continue;
                Vector3 at = GtChest(c);
                if (!GtSees(from, at)) continue;
                done++;
                if (fx != null) fx.Streak(f, from, at, 0.05f, 0.24f);
                GtDeal(c, damage, from, 0.3f);
            }
            _gtFoes.Clear();
        }

        /// <summary>Sorts the short work list by distance (no garbage: a plain insertion sort).</summary>
        private void GtNearestFirst(Vector3 from)
        {
            for (int i = 1; i < _gtFoes.Count; i++)
            {
                CharacterBase c = _gtFoes[i];
                float d = (c.ChestPosition - from).sqrMagnitude;
                int k = i - 1;
                for (; k >= 0 && (_gtFoes[k].ChestPosition - from).sqrMagnitude > d; k--) _gtFoes[k + 1] = _gtFoes[k];
                _gtFoes[k + 1] = c;
            }
        }

        /// <summary>One tick of the beam on a wall: bounces and shards that stay in it.</summary>
        private void GunTraitBeamWall(WeaponDef d, Vector3 point, Vector3 normal)
        {
            if (!GtHolds(d)) return;
            _gtWallTicks++;
            float tick = d.ShotDamage;
            Vector3 off = point + normal * 0.12f;
            if (Gt(LootTrait.Ricochet) && _gtWallTicks % GunTraitRules.BounceTicks == 0)
                GtQueue(GtJob.Bounce, 0f, off, Vector3.Reflect(_crBeamDir, normal), null, tick * GunTraitRules.BounceTicks * GunTraitRules.BounceShare, 0f, false);
            if (!Gt(LootTrait.ExplosiveRounds) || _gtWallTicks % GunTraitRules.SplashTicks != 0) return;
            if (!GtQueue(GtJob.Stick, GunTraitRules.StickSeconds, off, normal, null, tick * GunTraitRules.SplashTicks * GunTraitRules.StickShare, GunTraitRules.SplashRadius, false)) return;
            PowerFx fx = GunTraitSystem.Visuals;
            if (fx != null) fx.Grow(GunTraitSystem.FamilyOf(d), false, point - normal * 0.03f, Quaternion.FromToRotation(Vector3.up, normal), 0.42f, 0.05f, GunTraitRules.StickSeconds - 0.08f, 0.06f);
        }
    }
}
