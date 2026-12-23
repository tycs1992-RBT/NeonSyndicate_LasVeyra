using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the gun traits do in the world: lightning, bursts, crystals that stand in a wall and go off, seeking and bouncing
    /// shards, the second barrel, the nova. A hit only writes the work down; it is done once a frame here, so no hit ever
    /// searches for enemies in the middle of another hit. Everything uses pooled shards and the pooled effects of the powers.
    /// </summary>
    public sealed partial class WeaponController
    {
        private enum GtJob { None, Bounce, Splash, Stick, Chain, Seek, Second, Nova, Again }

        private struct GtWork
        {
            public GtJob Job;
            public float At, Damage, Radius;
            public Vector3 Pos, Dir;
            public CharacterBase Who;
            public bool Crit;
        }

        private const int GtMost = 24, GtMostSticks = 10;
        private readonly GtWork[] _gtWork = new GtWork[GtMost];
        private readonly List<CharacterBase> _gtFoes = new List<CharacterBase>(16);
        private float _gtSplashFxAt, _gtZapAt, _gtHealFxAt;
        private int _gtSeeks;

        // ------------------------------------------------------------------ the list

        private bool GtQueue(GtJob job, float delay, Vector3 pos, Vector3 dir, CharacterBase who, float damage, float radius, bool crit)
        {
            int free = -1, sticks = 0;
            for (int i = 0; i < GtMost; i++)
            {
                if (_gtWork[i].Job == GtJob.None) free = free < 0 ? i : free;
                else if (_gtWork[i].Job == GtJob.Stick) sticks++;
            }
            if (free < 0 || (job == GtJob.Stick && sticks >= GtMostSticks)) return false;
            _gtWork[free] = new GtWork { Job = job, At = Time.time + delay, Pos = pos, Dir = dir, Who = who, Damage = damage, Radius = radius, Crit = crit };
            return true;
        }

        /// <summary>Forgets everything that still waits (new game, load, title).</summary>
        private void GunTraitForget()
        {
            for (int i = 0; i < GtMost; i++) _gtWork[i] = new GtWork();
            _gtPull = _gtKills = 0;
            _gtHeal = 0f;
            _gtRushUntil = _gtFullUntil = _gtStreakUntil = -99f;
            _gtBudget.Clear();
            GunTraitSystem.MoveFactor = 1f;
        }

        private void GtRun(float now, WeaponDef d)
        {
            for (int i = 0; i < GtMost; i++)
            {
                GtWork w = _gtWork[i];
                if (w.Job == GtJob.None || now < w.At) continue;
                _gtWork[i] = new GtWork();
                if (!MathUtil.IsFinite(w.Pos)) continue;
                switch (w.Job)
                {
                    case GtJob.Bounce: GtBounce(d, w); break;
                    case GtJob.Splash: GtBurst(w.Pos, w.Radius, w.Damage, w.Who, 1f); break;
                    case GtJob.Stick: GtBurst(w.Pos, w.Radius, w.Damage, null, 1.5f); break;
                    case GtJob.Chain: GtChain(w); break;
                    case GtJob.Seek: GtSeek(d, w); break;
                    case GtJob.Second: GtSecond(d, w); break;
                    case GtJob.Nova: GtNova(w); break;
                    case GtJob.Again: GtBurst(w.Pos, w.Radius, w.Damage, null, 3f); break;
                }
            }
        }

        // ------------------------------------------------------------------ who and how hard

        /// <summary>The foe behind a hit: the body, or the stand-in of an Underheart boss (its health knows no owner).</summary>
        private static CharacterBase GtFoe(CharacterBase body, CharacterHealth ch)
        {
            if (body != null || ch == null) return body;
            UBossLockProxy04E boss = UBossLockProxy04E.Active;
            return boss != null && boss.Health == ch ? boss : null;
        }

        /// <summary>Only foes: never the player, children, people who are not fighting, allies or the companion.</summary>
        private static bool GtMayHurt(CharacterBase c)
        {
            return c != null && c.Health != null && Abilities.CanHurt(c) && (ResonanceSystem.IsUnderBoss(c) || !CrystalProtected(c));
        }

        /// <summary>The chest, but never the head zone of a boss (a trait never counts as a head hit).</summary>
        private static Vector3 GtChest(CharacterBase c)
        {
            Vector3 at = c.ChestPosition;
            CharacterHealth h = c.Health;
            if (h != null) at.y = Mathf.Min(at.y, h.transform.position.y + h.HeadHeight - 0.05f);
            return at;
        }

        /// <summary>For shards that carry a trait: what this body may take of the damage (0: it is not a foe or the share is used up).</summary>
        private float GunTraitShare(CharacterBase body, IDamageable target, float amount, ref Vector3 point)
        {
            if (!GtMayHurt(body)) return 0f;
            point.y = Mathf.Min(point.y, body.Health.transform.position.y + body.Health.HeadHeight - 0.05f);
            return _gtBudget.Allow(CrystalShots.ActorId(target), amount, Time.time);
        }

        /// <summary>Trait damage on one foe, inside the budget. Bosses take plain damage without any push or stagger.</summary>
        private bool GtDeal(CharacterBase c, float amount, Vector3 from, float force)
        {
            if (!GtMayHurt(c)) return false;
            WeaponDef d = Current;
            bool boss = ResonanceSystem.IsBossLike(c);
            float a = amount * DamageScale * GunDamageFeel * LootCombat.ElementVsTarget(c, d != null ? d.Element : Element.None) * (boss ? GunActionRules.BossShare : 1f);
            a = _gtBudget.Allow(CrystalShots.ActorId(c.Health), a, Time.time);
            if (a < 1f) return false;
            Vector3 at = GtChest(c);
            DamageInfo info = DamageInfo.Make(a, at, at - from, gameObject, boss ? DamageType.Bullet : DamageType.Power);
            info.Force = boss ? 0f : force;
            info.Element = d != null ? d.Element : Element.None;
            bool alive = c.Health.IsAlive;
            c.Health.TakeDamage(info);
            if (alive) HitMarks.OnStrike(c.Health, !c.Health.IsAlive);
            if (alive && !c.Health.IsAlive && GtHolds(d)) GtKill(at);
            return true;
        }

        private static bool GtSees(Vector3 from, Vector3 to) { return !Physics.Linecast(from, to, Layers.WorldMask, QueryTriggerInteraction.Ignore); }

        /// <summary>The nearest foe a point can see, further away than "outside" and not one of two that are skipped.</summary>
        private CharacterBase GtNearest(Vector3 from, float range, float outside, CharacterBase skip, CharacterBase skipToo)
        {
            List<CharacterBase> near = LootCombat.FoesAround(from, range, gameObject);
            CharacterBase best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < near.Count; i++)
            {
                CharacterBase c = near[i];
                if (c == skip || c == skipToo || !GtMayHurt(c)) continue;
                Vector3 chest = c.ChestPosition;
                float dist = (chest - from).sqrMagnitude;
                if (dist >= bestD || dist < outside * outside || !GtSees(from, chest)) continue;
                best = c;
                bestD = dist;
            }
            return best;
        }

        // ------------------------------------------------------------------ shards that carry a trait

        /// <summary>One small shard of a trait: no weapon id, no element roll, no further trait. With a target it seeks.</summary>
        private bool GtShard(WeaponDef d, Vector3 from, Vector3 dir, float speed, float reach, CharacterBase target, float damage, bool crit)
        {
            if (d == null || !CrystalShots.CanAdmit(8) || !(damage > 0f)) return false;
            CrystalShotSpec s = GtSpec(d, damage, crit);
            if (s == null) return false;
            if (CrystalShots.Launch(s, target != null ? CrystalShotKind.ChoirShard : CrystalShotKind.FanShard, from, dir * speed, ShardRadius, 0f, reach, reach / speed + 0.3f, target)) return true;
            CrystalShots.DiscardSpec(s);
            return false;
        }

        internal CrystalShotSpec GtSpec(WeaponDef d, float damage, bool crit)
        {
            CrystalShotSpec s = CrystalShots.NewSpec(this, CrystalBehavior.Shardwake, d);
            if (s == null) return null;
            s.WeaponId = -1;
            s.Uid = 0;
            s.ActionSerial04N = 0;
            s.FocusUid04N = 0;
            s.ElementChance = 0f;
            s.SkillMul = 1f;
            s.Damage = s.Secondary = damage;
            s.Crit = crit;
            return s;
        }

        private void GtSideShards(WeaponDef d, Vector3 muzzle, Vector3 dir)
        {
            CrystalProfile p = CrystalFocusDb.Get(CrystalBehavior.Shardwake);
            if (p == null) return;
            float damage = d.ShotDamage * GunTraitRules.SplitShots(_gtAction), reach = GunReach(d, p);
            GtShard(d, muzzle, CrystalShotRules.RotateAboutUp(dir, GunTraitRules.SplitAngle).normalized, p.Speed, reach, null, damage, false);
            GtShard(d, muzzle, CrystalShotRules.RotateAboutUp(dir, -GunTraitRules.SplitAngle).normalized, p.Speed, reach, null, damage, false);
        }

        private void GtSeek(WeaponDef d, GtWork w)
        {
            if (!GtHolds(d)) return;
            Vector3 from = MuzzlePosition;
            CharacterBase t = Game.Player != null && GtMayHurt(Game.Player.AimTarget) ? Game.Player.AimTarget : null;
            if (t == null) t = GtNearest(from + w.Dir * 12f, 14f, 0f, null, null);
            // It leaves sideways and curves in, so one can see it fly; without an enemy it goes straight on.
            Vector3 side = Vector3.Cross(Vector3.up, w.Dir) * ((_gtSeeks++ & 1) == 0 ? 0.35f : -0.35f) + Vector3.up * 0.25f;
            GtShard(d, from, t != null ? (w.Dir + side).normalized : w.Dir, 48f, 45f, t, w.Damage, false);
        }

        private void GtBounce(WeaponDef d, GtWork w)
        {
            if (!GtHolds(d)) return;
            CharacterBase t = GtNearest(w.Pos, GunTraitRules.BounceRange, 0f, null, null);
            Vector3 to = t != null ? t.ChestPosition - w.Pos : w.Dir;
            GtShard(d, w.Pos, to.normalized, 70f, t != null ? to.magnitude + 3f : 9f, t, w.Damage, w.Crit);
            GunTraitSounds.Play(GunTraitSounds.Clip.Stick, w.Pos, 0.4f, 1.25f);
        }

        /// <summary>The second barrel: a lighter copy of the shot a moment later.</summary>
        private void GtSecond(WeaponDef d, GtWork w)
        {
            if (!GtHolds(d) || CrystalBlockReason() != null) return;
            Vector3 muzzle = MuzzlePosition;
            if (!CrystalLegalOrigin(muzzle, ShardRadius)) return;
            if (_gtAction == GunAction.Scatter)
            {
                CrystalProfile p = CrystalFocusDb.Get(CrystalBehavior.Shardwake);
                if (p == null) return;
                float reach = GunReach(d, p);
                int n = GunTraitRules.DoubleShards;
                for (int i = 0; i < n; i++)
                    GtShard(d, muzzle, CrystalShotRules.RotateAboutUp(w.Dir, (i - (n - 1) * 0.5f) * GunTraitRules.DoubleFan).normalized, p.Speed, reach, null, w.Damage / n, false);
            }
            else
            {
                // A second instant pulse along the same line.
                float reach = d.Range;
                Vector3 end = muzzle + w.Dir * reach;
                int n = CrystalShots.Query(muzzle, PulseRadius, w.Dir, reach, transform, CrystalOwnVehicleBody, IsPlayer);
                if (n < 0) return;
                if (n > 0)
                {
                    CrystalCastHit c = CrystalShots.CastAt(0);
                    end = c.Point;
                    CharacterHealth ch = c.Target as CharacterHealth;
                    if (c.Blocker) CrystalBlockerImpact(c.Collider, c.Point, c.Normal);
                    else if (ch != null && GtDeal(ch.Owner, w.Damage, muzzle, 2f) && Game.Fx != null) Game.Fx.Sparks(c.Point, -w.Dir * 2f, 6);
                }
                CrystalBeamVisual v = CrystalBeamFor(CrystalBehavior.Mirrorwake);
                if (v != null)
                {
                    v.Show(muzzle, end, 0.045f, 0.8f);
                    _crPulseHideAt = Time.time + PulseVisualSeconds;
                }
            }
            CrystalSounds.PlayShot(BehaviorOf(d), muzzle);
            if (Game.Cam != null) Game.Cam.Shake(0.03f);
        }

        // ------------------------------------------------------------------ bursts, lightning, nova

        /// <summary>A small burst of crystal: every foe it can see takes damage, less at the edge. size is for the eye and the ear.</summary>
        private void GtBurst(Vector3 at, float radius, float damage, CharacterBase skip, float size)
        {
            if (Time.time - _gtSplashFxAt > 0.07f || size > 2f)
            {
                _gtSplashFxAt = Time.time;
                bool calm = PowerFx.Calm;
                Color col = LookGunRules.ShotColor(Current != null ? Current.Element : Element.None, _crBehavior);
                if (Game.Fx != null)
                {
                    if (!calm) Game.Fx.Flash(at, col, 1.8f + 0.6f * size, radius * 1.8f, 0.14f);
                    Game.Fx.CrystalBurst(at, col, calm ? 3 : Mathf.RoundToInt(5f * size), radius * 0.35f);
                }
                GtGlow(at, 0.2f, radius * 0.9f, 0.16f);
                GunTraitSounds.Play(GunTraitSounds.Clip.Burst, at, Mathf.Clamp01(0.28f + 0.16f * size), size > 2f ? 0.7f : 1f);
            }
            _gtFoes.Clear();
            _gtFoes.AddRange(LootCombat.FoesAround(at, radius, gameObject));
            for (int i = 0; i < _gtFoes.Count; i++)
            {
                CharacterBase c = _gtFoes[i];
                if (c == null || c == skip || !GtMayHurt(c)) continue;
                Vector3 chest = c.ChestPosition;
                if (!GtSees(at, chest)) continue;
                float near = Mathf.Clamp01(1f - (chest - at).magnitude / (radius + 0.6f));
                GtDeal(c, damage * Mathf.Lerp(0.6f, 1f, near), at, 2.5f);
            }
            _gtFoes.Clear();
        }

        private void GtChain(GtWork w)
        {
            // The body may have fallen since: the lightning then starts where it was hit.
            Vector3 from = w.Who != null ? w.Who.ChestPosition : w.Pos;
            CharacterBase a = GtNearest(from, GunTraitRules.ChainRange + w.Radius, w.Radius, w.Who, null);
            CharacterBase b = a != null ? GtNearest(from, GunTraitRules.ChainRange + w.Radius, w.Radius, w.Who, a) : null;
            if (a != null) GtArc(from, a, w.Damage);
            if (b != null) GtArc(from, b, w.Damage);
            if (a == null && w.Who != null && !w.Who.IsDead) GtArc(from + Vector3.up * 1.9f, w.Who, w.Damage * GunTraitRules.ChainAlone);
        }

        private void GtArc(Vector3 from, CharacterBase to, float damage)
        {
            Vector3 at = GtChest(to);
            PowerFx fx = GunTraitSystem.Visuals;
            if (fx != null) fx.Bolt(from, at, 0.09f, 0.24f);
            else if (Game.Fx != null) Game.Fx.Tracer(from, at);
            if (Game.Fx != null) Game.Fx.Sparks(at, Vector3.up * 2f, PowerFx.Calm ? 2 : 6);
            if (Time.time - _gtZapAt > 0.06f)
            {
                _gtZapAt = Time.time;
                GunTraitSounds.Play(GunTraitSounds.Clip.Zap, at, 0.55f, Random.Range(0.92f, 1.12f));
            }
            GtDeal(to, damage, from, 1f);
        }

        /// <summary>The nova of an overheating gun: a ring of crystals springs up around the player.</summary>
        private void GtNova(GtWork w)
        {
            Vector3 centre = transform.position;
            PowerFx fx = GunTraitSystem.Visuals;
            WarFamily f = GunTraitSystem.FamilyOf(Current);
            if (fx != null)
            {
                int n = PowerFx.Calm ? 6 : 12;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f;
                    Vector3 out_ = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Vector3 at = centre + out_ * (w.Radius * 0.62f);
                    RaycastHit hit;
                    if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at.y = hit.point.y;
                    fx.Grow(f, (i & 1) == 0, at, Quaternion.FromToRotation(Vector3.up, (Vector3.up + out_ * 0.8f).normalized), 1.5f, 0.09f, 0.35f, 0.3f);
                }
                fx.Glow(f, centre + Vector3.up, 0.6f, w.Radius * 1.6f, 0.3f);
            }
            if (Game.Fx != null)
            {
                Game.Fx.GroundDust(centre, w.Radius * 0.5f, PowerFx.Calm ? 6 : 16);
                if (!PowerFx.Calm) Game.Fx.Flash(centre + Vector3.up, PowerFx.LightOf(f), 4f, w.Radius * 2f, 0.25f);
            }
            GunTraitSounds.Play(GunTraitSounds.Clip.Nova, centre + Vector3.up, 0.95f, 1f);
            if (Game.Cam != null) Game.Cam.Shake(0.22f);
            _gtFoes.Clear();
            _gtFoes.AddRange(LootCombat.FoesAround(centre + Vector3.up, w.Radius, gameObject));
            for (int i = 0; i < _gtFoes.Count; i++)
            {
                CharacterBase c = _gtFoes[i];
                if (c == null || !GtMayHurt(c) || !GtSees(centre + Vector3.up * 1.2f, c.ChestPosition)) continue;
                bool strong = GtStrong(c);
                Vector3 at = GtChest(c);
                // An explosion throws ordinary enemies down by their own rules; strong ones only take the damage.
                DamageInfo info = DamageInfo.Make(w.Damage * (ResonanceSystem.IsBossLike(c) ? GunActionRules.BossShare : 1f), at, at - centre, gameObject, strong ? DamageType.Bullet : DamageType.Explosion);
                info.Force = strong ? 0f : 6f;
                bool alive = c.Health.IsAlive;
                c.Health.TakeDamage(info);
                if (alive) HitMarks.OnStrike(c.Health, !c.Health.IsAlive);
            }
            _gtFoes.Clear();
        }

        // ------------------------------------------------------------------ small lights

        private void GtGlow(Vector3 at, float from, float to, float seconds)
        {
            PowerFx fx = GunTraitSystem.Visuals;
            if (fx != null) fx.Glow(GunTraitSystem.FamilyOf(Current), at, from, to, seconds);
        }

        private void GtHandGlow(float size, float seconds)
        {
            PowerFx fx = GunTraitSystem.Visuals;
            if (fx != null && Rig != null && Rig.HandR != null) fx.Hand(GunTraitSystem.FamilyOf(Current), Rig.HandR, size, seconds);
        }

        private void GtRestedFx()
        {
            GtGlow(MuzzlePosition, 0.2f, 1.3f, 0.16f);
            GunTraitSounds.Play(GunTraitSounds.Clip.Burst, MuzzlePosition, 0.45f, 0.75f);
        }

        private void GtCoolFx()
        {
            if (Game.Fx != null) Game.Fx.SnowBurst(GunHeart, 0.35f, PowerFx.Calm ? 3 : 8);
            GunTraitSounds.Play(GunTraitSounds.Clip.Cool, MuzzlePosition, 0.6f, 1f);
            CrystalFlash("Cooled 35%", new Color(0.6f, 0.92f, 1f));
        }

        private void GtHealFx()
        {
            if (Time.time - _gtHealFxAt < 0.35f || Game.Fx == null) return;
            _gtHealFxAt = Time.time;
            Game.Fx.CrystalBurst(transform.position + Vector3.up * 1.2f, new Color(0.35f, 1f, 0.5f), PowerFx.Calm ? 1 : 3, 0.35f);
        }
    }
}
