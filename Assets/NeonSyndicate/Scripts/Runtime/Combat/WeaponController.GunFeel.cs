using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How the player's crystal guns handle: one honest spread for the shots and the crosshair, the kick, punch and rumble
    /// of every shot by maker, the growing push of the beam, the small bend toward a target on the controller, and the
    /// charge that comes back by itself when the pool is too empty for a single shot. The tables are in GunFeelRules.
    /// </summary>
    public sealed partial class WeaponController
    {
        private int _gfShot;
        private int _gfUid = int.MinValue;
        private float _gfShotAt = -99f;
        private float _gfBeamFor;
        private float _gfRumbleAt;
        private float _gfAsked;
        private float _gfPowerUntil = -99f;
        private bool _gfRefilling;

        /// <summary>Seconds left of the reward of a perfect reload (0 when it does not run).</summary>
        public float PerfectLeft { get { return IsPlayer ? Mathf.Max(0f, _gfPowerUntil - Time.time) : 0f; } }

        /// <summary>True while the pool refills itself because it was too empty for the next shot.</summary>
        public bool ChargeRefilling { get { return _gfRefilling; } }

        /// <summary>Times the damage of a gun hit (a perfect reload adds 15 percent for a few seconds).</summary>
        private float GunDamageFeel { get { return PerfectLeft > 0f ? GunReloadRules.PerfectDamage : 1f; } }

        /// <summary>Times the heat of a shot (the fresh crystal of a perfect reload stays cooler).</summary>
        private float GunHeatFeel { get { return (PerfectLeft > 0f ? GunReloadRules.PerfectHeat : 1f) * GunTraitHeat; } }

        private static float Steady(WeaponDef d) { return d != null && d.IsLoot ? d.Handling : 1f; }

        // ------------------------------------------------------------------ spread

        /// <summary>The spread of the player's crystal gun in degrees: what the next shot uses and what the crosshair shows.</summary>
        private float GunSpread(WeaponDef d, bool aiming, float speed, bool crouched)
        {
            return GunFeelRules.Spread(GunActionRules.Feel(d), GunFeelRules.MakerOf(d), aiming, speed, crouched, Bloom,
                GunFeelRules.Rest(Time.time - _gfShotAt), Steady(d)) * GunPartRules.Spread(d, aiming) * Mathf.Clamp(AccuracyScale, 0f, 2f);
        }

        /// <summary>Degrees of spread that close per second.</summary>
        private float GunBloomClose(WeaponDef d)
        {
            if (!IsPlayer || BehaviorOf(d) == CrystalBehavior.None) return 4f * Steady(d);
            return GunFeelRules.BloomClose(GunFeelRules.MakerOf(d), Time.time - _gfShotAt) * Steady(d);
        }

        /// <summary>
        /// The direction of one shot: toward the aim point, bent a touch toward the target the aim help holds (controller
        /// only) or onto a very small fast creature, then spread by exactly what the crosshair shows.
        /// </summary>
        private Vector3 GunShotDir(CrystalBehavior b, Vector3 muzzle, Vector3 target)
        {
            Vector3 dir = CrystalAimDir(muzzle, target);
            // Driving by keeps its old true spread (the player controller already adds a bumpy ride to the number).
            return IsPlayer ? Spread(GunBend(b, muzzle, dir), InVehicle ? _gfAsked * 0.6f : _gfAsked) : dir;
        }

        /// <summary>The beam does not jump about: it sways slowly inside the same cone.</summary>
        private Vector3 GunBeamDir(Vector3 muzzle, Vector3 target)
        {
            Vector3 dir = CrystalAimDir(muzzle, target);
            if (!IsPlayer) return dir;
            dir = GunBend(CrystalBehavior.PrismThread, muzzle, dir);
            float t = Time.time * 1.7f;
            Vector2 sway = new Vector2(Mathf.PerlinNoise(t, 3.7f) - 0.5f, Mathf.PerlinNoise(9.1f, t) - 0.5f) * 2f;
            sway = Vector2.ClampMagnitude(sway, 1f) * Mathf.Tan(Mathf.Min(_gfAsked, 9f) * Mathf.Deg2Rad);
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            if (right.sqrMagnitude < 1e-4f) return dir;
            right.Normalize();
            return (dir + right * sway.x + Vector3.Cross(dir, right) * sway.y).normalized;
        }

        private Vector3 GunBend(CrystalBehavior b, Vector3 muzzle, Vector3 dir)
        {
            PlayerCamera cam = Game.Cam;
            if (cam == null || InVehicle) return dir;
            Vector3 point;
            float radius;
            if (Settings.AimHelp != AimHelpLevel.Off && Pad.Connected && Pad.LastUsed && cam.AimHelpTarget(out point, out radius))
            {
                bool aiming = Game.Player != null && Game.Player.AimingDownSights;
                Vector3 to = point - muzzle;
                Vector3 bent = AimHelpRules.Bend(dir, to, AimHelpRules.Magnet(Settings.AimHelp, b, aiming), AimHelpRules.LookSize(radius, to.magnitude));
                if (bent != dir && !Physics.Linecast(muzzle, point, Layers.SightMask, QueryTriggerInteraction.Ignore)) return bent;
            }
            // Everyone: a slightly larger hit area on very small fast creatures.
            List<Creature> all = Creature.All;
            Creature best = null;
            float near = 99f;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                if (c == null || !c.Targetable || !c.IsHostileToPlayer || !AimHelpRules.SmallAndFast(c.Radius, c.Velocity.magnitude)) continue;
                Vector3 to = c.ChestPosition - muzzle;
                float distance = to.magnitude;
                if (distance < 1.5f || distance > 45f) continue;
                float angle = Vector3.Angle(dir, to);
                if (angle >= near || angle > AimHelpRules.SmallBend(distance) + AimHelpRules.LookSize(c.Radius, distance)) continue;
                near = angle;
                best = c;
            }
            if (best == null || Physics.Linecast(muzzle, best.ChestPosition, Layers.SightMask, QueryTriggerInteraction.Ignore)) return dir;
            Vector3 toBest = best.ChestPosition - muzzle;
            return AimHelpRules.Bend(dir, toBest, AimHelpRules.SmallBend(toBest.magnitude), AimHelpRules.LookSize(best.Radius, toBest.magnitude));
        }

        // ------------------------------------------------------------------ one shot

        /// <summary>After one shot: the spread opens, the arms and the view kick by maker, the camera punches, the pad rumbles.</summary>
        private void GunFeelShot(WeaponDef d, CrystalBehavior b, bool charged)
        {
            int maker = GunFeelRules.MakerOf(d);
            GunKindFeel k = GunFeelRules.Kind(b);
            GunMakerFeel m = GunFeelRules.Maker(maker);
            // A slow gun has longer pauses between the shots of the same burst.
            if (Time.time - _gfShotAt > Mathf.Max(GunFeelRules.BurstPause, d.Interval * 1.6f + 0.2f)) _gfShot = 0;
            _gfShotAt = Time.time;
            Bloom = GunFeelRules.AddBloom(b, maker, Bloom, charged);
            if (Anim != null) Anim.Recoil = Mathf.Min(Anim.Recoil + k.Kick * m.Up * 3.4f * GunFeelRules.PatternUp(maker, _gfShot), 24f);
            if (IsPlayer && Game.Cam != null) Game.Cam.GunKick(b, maker, _gfShot, charged, Steady(d), GunPartRules.Kick(d));
            if (IsPlayer && Pad.LastUsed)
            {
                float r = m.Rumble * (charged ? 1.3f : 1f);
                Pad.Rumble(Mathf.Clamp01(k.Low * r), Mathf.Clamp01(k.High * r), k.Seconds * (m.Push > 0.1f ? 1.5f : 1f));
            }
            GunFeelSounds.Shot(maker, MuzzlePosition, k.Kick, _gfShot);
            _gfShot++;
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>Every frame with a crystal gun in the player's hands (from CrystalUpdate).</summary>
        private void GunFeelUpdate(WeaponDef d, CrystalBehavior b, float dt)
        {
            if (_gfUid != _crUid)
            {
                _gfUid = _crUid;
                _gfShot = 0;
                _gfBeamFor = 0f;
                _gfPowerUntil = -99f;
                Bloom = 0f;
            }
            GunBeamFeel(b, GunFeelRules.MakerOf(d), dt);
            GunRefill(b, dt);
            GunReloadUpdate(d, b, dt);
            GunTraitTick(dt);
        }

        private void GunBeamFeel(CrystalBehavior b, int maker, float dt)
        {
            if (!_crBeamOn)
            {
                _gfBeamFor = Mathf.MoveTowards(_gfBeamFor, 0f, dt * 3f);
                return;
            }
            _gfBeamFor = Mathf.Min(_gfBeamFor + dt, 4f);
            _gfShotAt = Time.time;
            float grow = GunFeelRules.BeamGrow(_gfBeamFor);
            GunKindFeel k = GunFeelRules.Kind(b);
            GunMakerFeel m = GunFeelRules.Maker(maker);
            Bloom = Mathf.Max(Bloom, k.BloomMax * 0.5f * grow * m.Bloom);
            if (Anim != null) Anim.Recoil = Mathf.Max(Anim.Recoil, (2f + 4f * grow) * m.Up);
            if (Game.Cam != null) Game.Cam.GunHold(b, maker, grow * GunPartRules.Kick(Current), dt);
            if (!Pad.LastUsed || Time.unscaledTime < _gfRumbleAt) return;
            _gfRumbleAt = Time.unscaledTime + 0.09f;
            Pad.Rumble(k.Low * (0.6f + 1.6f * grow) * m.Rumble, k.High * (0.7f + 1.3f * grow) * m.Rumble, k.Seconds);
        }

        /// <summary>A pool too empty for the next shot fills itself up to that shot (never further: melee does the rest).</summary>
        private void GunRefill(CrystalBehavior b, float dt)
        {
            CrystalCombat04F pool = Game.CrystalCombat;
            if (pool == null) return;
            float need = b == CrystalBehavior.PrismThread ? GunReloadRules.Need(b) : Mathf.Max(GunReloadRules.OneBurst, CrystalCombatPolicy04F.ShotCost(Current, b, false));
            if (pool.Charge >= need)
            {
                _gfRefilling = false;
                return;
            }
            // The beam may burn its last charge to the end; only a dry pool counts as empty for it.
            if (b == CrystalBehavior.PrismThread && !_gfRefilling && pool.Charge >= CrystalCombatPolicy04F.ShotCost(Current, b, false)) return;
            float add = GunReloadRules.Trickle(pool.Charge, need, Time.time - _gfShotAt, dt);
            _gfRefilling = true;
            if (add > 0f) pool.EarnChain04N(add);
        }

        /// <summary>The gun in hand in one line, for the F2 page.</summary>
        internal string GunFeelLine()
        {
            WeaponDef d = Current;
            CrystalBehavior b = BehaviorOf(d);
            if (d == null || b == CrystalBehavior.None) return "In hand: no crystal gun";
            return "In hand: " + d.Name + ", " + b + ", maker " + GunFeelRules.Maker(GunFeelRules.MakerOf(d)).Name + ". Spread hip " + GunSpread(d, false, 0f, false).ToString("0.00")
                + ", aimed " + GunSpread(d, true, 0f, false).ToString("0.00") + " degrees. Shot " + _gfShot + " of the burst. Heat " + (Heat * 100f).ToString("0") + "%."
                + (PerfectLeft > 0f ? " Perfect reload: " + PerfectLeft.ToString("0.0") + " s left." : "") + (_gfRefilling ? " The pool refills itself." : "");
        }
    }
}
