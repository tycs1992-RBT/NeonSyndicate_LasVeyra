using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The two heavy powers that leave something in the street. Cinderfall: a warning ring, a burning crystal from the sky,
    /// a blast that throws normal foes outward, and crystals that burn whoever stands between them. Shardfall Garden: blades of
    /// glass that break out of the ground one after another in a line. Bosses take the damage and the mark, nothing else.
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>One falling crystal and the fire it leaves.</summary>
        private sealed class Cinder
        {
            public bool Live, Down;
            public Vector3 At;
            public float Wait, Damage, Heat, Radius, FireLeft, FireTick, FireReach, Puff;
        }

        private readonly Cinder[] _cinders = { new Cinder(), new Cinder(), new Cinder(), new Cinder(), new Cinder(), new Cinder() };
        private readonly List<Vector3> _bladeAt = new List<Vector3>(24);
        private readonly List<Vector3> _gardenPath = new List<Vector3>(48);
        private readonly List<CharacterBase> _cut = new List<CharacterBase>(24);
        private readonly HashSet<IDamageable> _cutThings = new HashSet<IDamageable>();
        private int _bladeNext;
        private float _gardenTime, _gardenDamage;
        private Vector3 _gardenDir;

        // ================================================================== Cinderfall

        private bool Cinderfall(PlayerController p)
        {
            Vector3 at;
            if (!GroundAim(p, CrystalPowerRules.CinderRange, out at))
            {
                if (Game.Hud != null) Game.Hud.Notify("Aim at the ground.", 1.2f);
                return false;
            }
            float scale = (Power ? 1.35f : 1f) * PowerScale;
            if (!DropCinder(p, at, CrystalPowerRules.CinderWarn, CrystalPowerRules.CinderDamage * scale, CrystalPowerRules.CinderRadius, CrystalPowerRules.FireDamage * scale, CrystalPowerRules.FireTime(_ranks))) return false;
            if (_ranks.SecondSky > 0)
                DropCinder(p, at, CrystalPowerRules.CinderWarn + CrystalPowerRules.SecondDelay, CrystalPowerRules.CinderDamage * CrystalPowerRules.SecondShare * scale, CrystalPowerRules.SecondRadius, 0f, 0f);
            return true;
        }

        /// <summary>The street under the crosshair, no further than a range from Malik, or the street at the end of that range.</summary>
        private static bool GroundAim(PlayerController p, float range, out Vector3 at)
        {
            Vector3 from = p.transform.position, to = p.AimPoint, flat = MathUtil.Flat(to - from);
            if (flat.magnitude > range)
            {
                to = from + flat.normalized * range;
                to.y = from.y;
            }
            // A step back from the point, so aiming at a house front finds the street before it.
            else if (flat.sqrMagnitude > 1f) to -= flat.normalized * 0.35f;
            at = to;
            RaycastHit hit;
            // From just above the point first (so a roof or a room above it does not catch it), then from higher up.
            if (Physics.Raycast(to + Vector3.up * 0.6f, Vector3.down, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ||
                Physics.Raycast(to + Vector3.up * 6f, Vector3.down, out hit, 30f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                at = hit.point;
                return true;
            }
            return false;
        }

        private bool DropCinder(PlayerController p, Vector3 at, float wait, float damage, float radius, float heat, float fire)
        {
            Cinder c = null;
            for (int i = 0; i < _cinders.Length; i++) if (!_cinders[i].Live) { c = _cinders[i]; break; }
            if (c == null) return false;
            c.Live = true;
            HandAims(at, wait);
            c.Down = false;
            c.At = at;
            c.Wait = wait;
            c.Damage = damage;
            c.Radius = radius;
            c.Heat = heat;
            c.FireLeft = fire;
            c.FireTick = 0f;
            c.FireReach = CrystalPowerRules.FireReach(_ranks);
            c.Puff = 0f;
            PowerFx fx = Visuals;
            fx.Warn(WarFamily.Ember, at, radius, wait);
            // It comes in from behind Malik, so he sees it fall. Under a roof it only drops as far as there is room.
            Vector3 back = MathUtil.Flat(p.transform.position - at);
            Vector3 way = (Vector3.up * 2.4f + (back.sqrMagnitude > 0.1f ? back.normalized : Vector3.zero)).normalized;
            float high = 34f;
            RaycastHit hit;
            if (Physics.Raycast(at + Vector3.up * 0.4f, way, out hit, high, Layers.WorldMask, QueryTriggerInteraction.Ignore)) high = Mathf.Max(2.5f, hit.distance);
            fx.Fall(WarFamily.Ember, at, at + way * high, radius * 0.5f, wait);
            return true;
        }

        private void Impact(PlayerController p, Cinder c)
        {
            PowerFx fx = Visuals;
            Vector3 heart = c.At + Vector3.up * 1.2f;
            bool calm = PowerFx.Calm;
            if (Game.Fx != null)
            {
                Game.Fx.ExplosionFx(c.At + Vector3.up * 0.4f, c.Radius * (calm ? 0.55f : 0.8f));
                Game.Fx.RockBurst(c.At + Vector3.up * 0.3f, PowerFx.LightOf(WarFamily.Ember), calm ? 8 : 22, 2f);
                Game.Fx.Flash(heart, PowerFx.LightOf(WarFamily.Ember), 10f, c.Radius * 3.5f, 0.4f);
            }
            fx.Glow(WarFamily.Ember, heart, c.Radius * 0.7f, c.Radius * 1.9f, 0.25f);
            PowerSounds.At(PowerSounds.Clip.CinderHit, c.At, 1f, c.FireLeft > 0f ? 1f : 1.18f);
            float near = (c.Radius < 3.5f ? 0.4f : 1f) * (1f - Mathf.Clamp01(Vector3.Distance(p.transform.position, c.At) / 45f));
            if (Game.Cam != null) Game.Cam.Shake(0.5f * near);
            Pad.Rumble(0.9f * near, 0.5f * near, 0.3f);
            Threats.Report(c.At, 45f, p.gameObject, ThreatKind.Power);
            // The standing crystals: one in the middle, the others around it, leaning out.
            float stand = c.FireLeft > 0f ? c.FireLeft : 0.35f, turn = Random.value * 360f;
            fx.Grow(WarFamily.Ember, true, c.At - Vector3.up * 0.08f, Quaternion.Euler(0f, turn, 0f), c.Radius * 0.34f, 0.08f, stand, 0.5f);
            int around = c.Radius < 3.5f ? (calm ? 2 : 3) : calm ? 5 : 8;
            for (int i = 0; i < around; i++)
            {
                float a = turn + i * 360f / around + Random.Range(-12f, 12f);
                Vector3 spot = c.At + Quaternion.Euler(0f, a, 0f) * Vector3.forward * (c.FireReach * (i % 2 == 0 ? 0.85f : 0.5f));
                RaycastHit g;
                if (!Physics.Raycast(spot + Vector3.up * 1.4f, Vector3.down, out g, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                fx.Grow(WarFamily.Ember, false, g.point - Vector3.up * 0.06f, Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(Random.Range(10f, 34f), 0f, 0f), Random.Range(0.8f, 1.7f), 0.1f, stand * Random.Range(0.85f, 1f), 0.5f);
            }
            List<CharacterBase> foes = FoesIn(c.At, c.Radius);
            int kills = 0;
            for (int i = foes.Count - 1; i >= 0; i--)
            {
                CharacterBase f = foes[i];
                float far = Mathf.Max(0f, Mathf.Min(Vector3.Distance(f.transform.position, c.At), Vector3.Distance(f.ChestPosition, c.At)) - WidthOf(f));
                float amount = CrystalPowerRules.CinderImpact(far, c.Radius, c.Damage);
                if (amount <= 0f || !Reaches(heart, f)) continue;
                Vector3 away = f.transform.position - c.At;
                Vector3 at = f.ChestPosition;
                Hurt(f, amount, at, away + Vector3.up * 0.5f, DamageType.Fire, 9f, CrystalPowerRules.Cinderfall);
                if (f.IsDead) kills++;
                if (!Heavyweight(f)) f.Knockdown(CrystalPowerRules.CinderPush(away, c.Radius), at, 1.8f);
            }
            if (kills > 0 && Game.Hud != null) Game.Hud.HitMarker(true);
            _struck.Clear();
            HurtThings(c.At + Vector3.up * 0.8f, c.Radius, c.Damage * 0.7f, _struck);
            _struck.Clear();
        }

        private void TickZones(PlayerController p, float dt)
        {
            for (int i = 0; i < _cinders.Length; i++)
            {
                Cinder c = _cinders[i];
                if (!c.Live) continue;
                if (!c.Down)
                {
                    c.Wait -= dt;
                    if (c.Wait > 0f) continue;
                    c.Down = true;
                    Impact(p, c);
                    if (c.FireLeft <= 0f) c.Live = false;
                    continue;
                }
                c.FireLeft -= dt;
                if (c.FireLeft <= 0f)
                {
                    c.Live = false;
                    continue;
                }
                c.Puff -= dt;
                if (c.Puff <= 0f && Game.Fx != null)
                {
                    c.Puff = PowerFx.Calm ? 0.2f : 0.05f;
                    Vector2 r = Random.insideUnitCircle * c.FireReach;
                    Game.Fx.FirePuff(c.At + new Vector3(r.x, 0.2f, r.y), Random.Range(0.5f, 1.1f));
                }
                c.FireTick -= dt;
                if (c.FireTick > 0f) continue;
                c.FireTick = CrystalPowerRules.FireTick;
                List<CharacterBase> foes = FoesIn(c.At + Vector3.up * 0.5f, c.FireReach);
                for (int k = foes.Count - 1; k >= 0; k--)
                {
                    CharacterBase f = foes[k];
                    if (f.transform.position.y - c.At.y > 2.5f) continue;
                    Hurt(f, c.Heat, f.ChestPosition, f.transform.position - c.At, DamageType.Fire, 0f, -1);
                }
            }
            TickGarden(p, dt);
        }

        // ================================================================== Shardfall Garden

        private bool ShardfallGarden(PlayerController p)
        {
            if (p.InVehicle)
            {
                if (Game.Hud != null) Game.Hud.Notify("Shardfall Garden works on foot.", 1.5f);
                return false;
            }
            if (_bladeNext < _bladeAt.Count) return false;
            RaycastHit hit;
            if (!Physics.Raycast(p.transform.position + Vector3.up * 0.5f, Vector3.down, out hit, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                if (Game.Hud != null) Game.Hud.Notify("The garden needs ground under you.", 1.5f);
                return false;
            }
            Vector3 way = MathUtil.Flat(p.AimPoint - p.transform.position);
            if (way.sqrMagnitude < 1f) way = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            way.Normalize();
            float reach = TracePath(_gardenPath, hit.point + Vector3.up * 0.03f, way, CrystalPowerRules.GardenReach(_ranks), true, true);
            int blades = reach < CrystalPowerRules.GardenStart ? 0 : CrystalPowerRules.Blades(reach);
            if (blades < 2)
            {
                if (Game.Hud != null) Game.Hud.Notify("No room for the garden.", 1.2f);
                return false;
            }
            _bladeAt.Clear();
            for (int i = 0; i < blades; i++) _bladeAt.Add(AlongPath(_gardenPath, CrystalPowerRules.BladeAt(i)));
            _cut.Clear();
            _cutThings.Clear();
            _bladeNext = 0;
            _gardenTime = 0f;
            _gardenDir = way;
            _gardenDamage = CrystalPowerRules.GardenHit(_ranks) * (Power ? 1.35f : 1f) * PowerScale;
            // The pools are there before the first blade needs them.
            Visuals.Glow(WarFamily.Glass, p.transform.position + way * 1.2f + Vector3.up * 0.3f, 0.4f, 1.8f, 0.2f);
            return true;
        }

        private void TickGarden(PlayerController p, float dt)
        {
            if (_bladeNext >= _bladeAt.Count) return;
            _gardenTime += dt;
            while (_bladeNext < _bladeAt.Count && _gardenTime >= CrystalPowerRules.BladeTime(_bladeNext))
            {
                AimBlade(_bladeAt[_bladeNext]);
                Blade(p, _bladeAt[_bladeNext], _bladeNext, _bladeAt.Count);
                _bladeNext++;
            }
            if (_bladeNext < _bladeAt.Count) return;
            _cut.Clear();
            _cutThings.Clear();
            StandGarden();
        }

        private void Blade(PlayerController p, Vector3 at, int i, int count)
        {
            PowerFx fx = Visuals;
            bool calm = PowerFx.Calm;
            float yaw = MathUtil.YawOf(_gardenDir), high = 1.7f + 0.9f * Mathf.Sin((i + 1f) / count * Mathf.PI) + Random.Range(-0.15f, 0.25f);
            Vector3 side = MathUtil.RightOf(_gardenDir);
            fx.Grow(WarFamily.Glass, false, at - Vector3.up * 0.08f, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(14f, 0f, (i % 2 == 0 ? -1f : 1f) * 7f), high, 0.07f, BladeHold(i, count), 0.3f);
            if (!calm && !_gardenStands)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                fx.Grow(WarFamily.Glass, false, at + side * (0.55f * s) - Vector3.up * 0.08f, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(18f, 0f, -32f * s), high * 0.62f, 0.09f, 0.5f, 0.3f);
            }
            if (Game.Fx != null)
            {
                Game.Fx.GlassBurst(at + Vector3.up * 0.6f, PowerFx.LightOf(WarFamily.Glass), calm ? 3 : 7);
                Game.Fx.GroundDust(at, 0.4f, 2);
                if (i % 3 == 0) Game.Fx.Flash(at + Vector3.up, PowerFx.LightOf(WarFamily.Glass), 3.5f, 8f, 0.18f);
            }
            PowerSounds.At(PowerSounds.Clip.Blade, at, 0.6f, 0.9f + 0.035f * i);
            if (Game.Cam != null && i % 3 == 0) Game.Cam.Shake(0.07f);
            List<CharacterBase> foes = OnBlade(at);
            for (int k = foes.Count - 1; k >= 0; k--)
            {
                CharacterBase f = foes[k];
                if (_cut.Contains(f) || f.transform.position.y - at.y > 3f) continue;
                _cut.Add(f);
                Vector3 chest = f.ChestPosition;
                Hurt(f, _gardenDamage, chest, Vector3.up * 1.5f + _gardenDir, DamageType.Power, 7f, CrystalPowerRules.ShardfallGarden);
                if (Game.Hud != null) Game.Hud.HitMarker(f.IsDead);
                if (Heavyweight(f)) continue;
                if (f is Creature) Jolt(f, 1.1f);
                f.Knockdown(Vector3.up * 5.5f + _gardenDir * 1.5f, chest, 1.6f);
            }
            HurtThings(at + Vector3.up * 0.8f, CrystalPowerRules.GardenHalfWidth, _gardenDamage * 0.7f, _cutThings);
        }
    }
}
