using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Ember facets. Ember Chain: Ring Lash and Slow Fuse. Quartz Ward: Standing Shell and Shellbreak. Sunbolt: Three Suns
    /// and Hanging Sun. Shard Gaze: Split Gaze and Ember Script. Cinderfall: Cinder Rain and Drawing Star.
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>A foe that glows and will burst. It goes off where the foe is, or where it fell.</summary>
        private struct Fuse
        {
            public bool Live;
            public CharacterBase Who;
            public Vector3 At;
            public float Left, Full, Damage;
            public int Cast;
            public FacetFx.Piece Light;
        }

        private struct Sun
        {
            public bool Live;
            public Vector3 At;
            public float Left, Tick, Damage, Radius;
            public FacetFx.Piece Body;
        }

        /// <summary>A spot the gaze wrote on the ground.</summary>
        private struct Script
        {
            public bool Live;
            public Vector3 At;
            public float Left, Damage;
        }

        private const int LashPoints = 12;

        private readonly List<CharacterBase> _lashFoes = new List<CharacterBase>(8);
        private readonly Vector3[] _lash = new Vector3[LashPoints];
        private FacetFx.Rope _lashRope;
        private float _lashTime = -1f, _lashFrom, _lashDamage;
        private int _lashGrown;

        private readonly Fuse[] _fuses = new Fuse[8];
        private readonly List<CharacterBase> _fuseBurnt = new List<CharacterBase>(12);
        private int _fuseCast;

        private FacetFx.Piece _shellDome;
        private FacetFx.Ring _shellRing;
        private Vector3 _shellAt;
        private float _shellLeft, _shellFull, _shellTick, _shellHeat;
        private bool _shellInside;

        private bool _breakArmed;
        private float _breakHeld, _breakDamage;

        private readonly Sun[] _suns = new Sun[3];

        private readonly Script[] _scripts = new Script[12];
        private readonly CharacterBase[] _forkFoe = new CharacterBase[2];
        private readonly FacetFx.Rope[] _forkRope = new FacetFx.Rope[2];
        private readonly List<CharacterBase> _forkMet = new List<CharacterBase>(8), _scriptMet = new List<CharacterBase>(8);
        private Vector3 _scriptLast;
        private float _gazeIdle, _forkPick, _forkTick, _scriptIn, _scriptSound;

        private Vector3 _starAt;
        private float _starLeft, _starPick, _starStreak;
        private FacetFx.Ring _starRing;
        private readonly List<CharacterBase> _starFoes = new List<CharacterBase>(10);

        private void TickEmberFacets(PlayerController p, float dt)
        {
            TickLash(p, dt);
            TickFuses(dt);
            TickShell(p, dt);
            TickBreak(p, dt);
            TickSuns(dt);
            TickGaze(dt);
            TickStar(dt);
        }

        private void ForgetEmberFacets()
        {
            _lashTime = -1f;
            _lashFoes.Clear();
            _fuseBurnt.Clear();
            _breakArmed = false;
            for (int i = 0; i < _fuses.Length; i++)
            {
                _fuses[i].Live = false;
                _fuses[i].Who = null;
            }
            _forkMet.Clear();
            _scriptMet.Clear();
            for (int i = 0; i < _suns.Length; i++) _suns[i].Live = false;
            for (int i = 0; i < _scripts.Length; i++) _scripts[i].Live = false;
            _starLeft = 0f;
            _starFoes.Clear();
            if (_shellLeft > 0f) EndShell(Game.Player);
            if (_facetFx == null) return;
            _facetFx.Drop(ref _lashRope);
            _facetFx.Drop(ref _starRing);
            for (int i = 0; i < _fuses.Length; i++) _facetFx.Drop(ref _fuses[i].Light);
            for (int i = 0; i < _suns.Length; i++) _facetFx.Drop(ref _suns[i].Body);
            for (int i = 0; i < _forkRope.Length; i++) _facetFx.Drop(ref _forkRope[i]);
        }

        // ================================================================== Ember Chain: Ring Lash

        /// <summary>A whip of fire that goes once all the way around Malik and throws everyone it meets outward.</summary>
        private bool RingLash(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.EmberChain, 1);
            Vector3 heart = ShotStart(p);
            List<CharacterBase> foes = Crowd(heart, d.Reach, d.Many);
            for (int i = foes.Count - 1; i >= 0; i--) if (!Reaches(heart, foes[i])) foes.RemoveAt(i);
            if (foes.Count == 0)
            {
                Say("No hostiles within reach of the lash.");
                return false;
            }
            _lashFoes.Clear();
            _lashFoes.AddRange(foes);
            _lashFrom = MathUtil.YawOf(LookWay(p)) - 25f;
            _lashDamage = Strength(CrystalPowerRules.EmberChain) * d.Share;
            _lashTime = 0f;
            _lashGrown = 0;
            if (_lashRope == null) _lashRope = Lasting.Take(WarFamily.Ember, 0.2f, 0.07f);
            return true;
        }

        private void TickLash(PlayerController p, float dt)
        {
            if (_lashTime < 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.EmberChain, 1);
            _lashTime += dt;
            float k = Mathf.Clamp01(_lashTime / d.Seconds), turned = k * 400f;
            Vector3 heart = ShotStart(p) - Vector3.up * 0.1f;
            for (int i = 0; i < LashPoints; i++)
            {
                // The tip leads, the rest of the whip bends behind it.
                float t = i / (LashPoints - 1f);
                float reach = d.Reach * t * Mathf.Min(1f, k * 5f);
                _lash[i] = heart + FacetRules.RingWay(0, 1, _lashFrom + turned - 55f * (1f - t)) * reach + Vector3.up * (0.35f * Mathf.Sin(t * Mathf.PI) - 0.35f * t);
            }
            Lasting.Lay(_lashRope, _lash, LashPoints, 0f);
            Vector3 tip = _lash[LashPoints - 1];
            if (Game.Fx != null && dt > 0f)
            {
                Game.Fx.FirePuff(tip, 1f);
                if (!PowerFx.Calm) Game.Fx.FirePuff(_lash[LashPoints * 2 / 3], 0.8f);
            }
            int every = PowerFx.Calm ? 90 : 45;
            while (_lashGrown * every < 360 && turned >= _lashGrown * every)
            {
                Vector3 way = FacetRules.RingWay(0, 1, _lashFrom + _lashGrown * every), floor;
                if (Floor(heart + way * 4.6f, 3f, out floor))
                    Visuals.Grow(WarFamily.Ember, false, floor - Vector3.up * 0.06f, Quaternion.LookRotation(way) * Quaternion.Euler(28f, 0f, 0f), Random.Range(0.8f, 1.3f), 0.07f, 0.3f, 0.35f);
                _lashGrown++;
            }
            for (int i = _lashFoes.Count - 1; i >= 0; i--)
            {
                CharacterBase c = _lashFoes[i];
                if (c == null || c.IsDead) { _lashFoes.RemoveAt(i); continue; }
                Vector3 away = MathUtil.Flat(c.transform.position - heart);
                float at = Mathf.Repeat(MathUtil.YawOf(away) - _lashFrom, 360f);
                if (turned < at) continue;
                _lashFoes.RemoveAt(i);
                if (!CanHurt(c)) continue;
                away = away.sqrMagnitude > 0.01f ? away.normalized : LookWay(p);
                if (Game.Fx != null) for (int n = 0; n < 3; n++) Game.Fx.FirePuff(c.ChestPosition + Random.insideUnitSphere * 0.4f, 0.7f);
                Bite(CrystalPowerRules.EmberChain, c, _lashDamage, away, 6f, true);
                Throw(c, away * 7f + Vector3.up * 3.2f, 1.6f);
            }
            if (k < 1f) return;
            _lashTime = -1f;
            _lashFoes.Clear();
            Lasting.Drop(ref _lashRope);
        }

        // ================================================================== Ember Chain: Slow Fuse

        /// <summary>The chain touches the same foes as always, but lightly: each keeps an ember that bursts a moment later.</summary>
        private bool SlowFuse(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.EmberChain, 2);
            List<CharacterBase> targets = FindHostiles(p.transform.position, 28f, d.Many, true);
            if (targets.Count == 0)
            {
                if (Game.Hud != null) Game.Hud.Notify("No hostiles in range.", 1.2f);
                return false;
            }
            float whole = Strength(CrystalPowerRules.EmberChain);
            Vector3 from = p.ChestPosition;
            _fuseCast++;
            _fuseBurnt.Clear();
            for (int i = 0; i < targets.Count; i++)
            {
                CharacterBase t = targets[i];
                Vector3 at = t.ChestPosition;
                Beam(from, at, Spells[CrystalPowerRules.EmberChain].Color);
                LightFuse(t, at, d.Seconds + i * d.Beat, whole);
                Bite(CrystalPowerRules.EmberChain, t, whole * d.Share, at - from, 2f, true);
                if (Game.Fx != null) Game.Fx.FirePuff(at, 0.6f);
                from = at;
            }
            return true;
        }

        private void LightFuse(CharacterBase who, Vector3 at, float wait, float damage)
        {
            for (int i = 0; i < _fuses.Length; i++)
            {
                if (_fuses[i].Live) continue;
                _fuses[i] = new Fuse { Live = true, Who = who, At = at, Left = wait, Full = wait, Damage = damage, Cast = _fuseCast, Light = Lasting.Take(FacetFx.Look.Glow, WarFamily.Ember) };
                return;
            }
        }

        private void TickFuses(float dt)
        {
            for (int i = 0; i < _fuses.Length; i++)
            {
                if (!_fuses[i].Live) continue;
                CharacterBase who = _fuses[i].Who;
                if (who != null) _fuses[i].At = who.ChestPosition;
                _fuses[i].Left -= dt;
                if (_fuses[i].Left > 0f)
                {
                    // It beats faster and brighter until it goes off.
                    float k = 1f - _fuses[i].Left / _fuses[i].Full;
                    float beat = 0.5f + 0.5f * Mathf.Sin(k * k * 42f);
                    Lasting.Put(_fuses[i].Light, _fuses[i].At, Quaternion.identity, Vector3.one, 0.7f + 1.1f * k + (PowerFx.Calm ? 0.1f : 0.5f) * beat);
                    continue;
                }
                _fuses[i].Live = false;
                Lasting.Drop(ref _fuses[i].Light);
                BurstFuse(i);
            }
        }

        private void BurstFuse(int which)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.EmberChain, 2);
            Fuse f = _fuses[which];
            FlameBurst(f.At, d.Reach, 0.55f, 1.35f);
            List<CharacterBase> foes = Crowd(f.At, d.Reach, 10);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                bool own = c == f.Who;
                if (!own && (Carries(c, f.Cast) || _fuseBurnt.Contains(c) || !Reaches(f.At, c))) continue;
                if (!own) _fuseBurnt.Add(c);
                Vector3 away = c.ChestPosition - f.At;
                Bite(CrystalPowerRules.EmberChain, c, f.Damage * (own ? d.End : 0.6f), away.sqrMagnitude > 0.01f ? away : Vector3.up, 5f, !own);
            }
        }

        /// <summary>True for a foe that had an ember of its own from the same cast: its neighbours' bursts leave it alone.</summary>
        private bool Carries(CharacterBase c, int cast)
        {
            for (int i = 0; i < _fuses.Length; i++) if (_fuses[i].Who == c && _fuses[i].Cast == cast) return true;
            return false;
        }

        /// <summary>A small burst of fire and glowing splinters. Looks and sound only.</summary>
        private void FlameBurst(Vector3 at, float reach, float volume, float pitch)
        {
            bool calm = PowerFx.Calm;
            Visuals.Glow(WarFamily.Ember, at, reach * 0.4f, reach * 1.5f, 0.24f);
            PowerSounds.At(PowerSounds.Clip.CinderHit, at, volume, pitch);
            if (Game.Fx == null) return;
            Game.Fx.RockBurst(at, PowerFx.LightOf(WarFamily.Ember), calm ? 4 : 9, 1.6f);
            for (int i = 0; i < (calm ? 2 : 6); i++) Game.Fx.FirePuff(at + Random.insideUnitSphere * (reach * 0.35f), 1.1f);
            Game.Fx.Flash(at, PowerFx.LightOf(WarFamily.Ember), calm ? 2.5f : 5f, reach * 2.6f, 0.22f);
        }

        // ================================================================== Quartz Ward: Standing Shell

        /// <summary>The ward stays where it was cast. Malik is safe while he stands in it; foes are pushed off its wall and burnt.</summary>
        private bool StandingShell(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.QuartzWard, 1);
            if (_shellLeft > 0f) EndShell(p);
            if (!Floor(p.transform.position, 4f, out _shellAt)) _shellAt = p.transform.position;
            _shellFull = _shellLeft = d.Seconds * (Mercy ? 1.4f : 1f);
            _shellTick = 0f;
            _shellHeat = Strength(CrystalPowerRules.QuartzWard) * d.Share;
            if (_ranks.HotQuartz > 0) _shellHeat += CrystalPowerRules.WardHeatDamage * PowerScale;
            _shellDome = Lasting.Take(FacetFx.Look.Dome, WarFamily.Ember);
            _shellRing = Lasting.Ground(WarFamily.Ember, _shellAt, d.Reach, 0.12f);
            _shellInside = true;
            p.Health.Invulnerable = true;
            StrainHooks.WardRaised(p, _shellLeft);
            return true;
        }

        private void TickShell(PlayerController p, float dt)
        {
            if (_shellLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.QuartzWard, 1);
            _shellLeft -= dt;
            if (_shellLeft <= 0f)
            {
                EndShell(p);
                return;
            }
            Vector3 rel = p.transform.position - _shellAt;
            bool inside = !p.InVehicle && MathUtil.Flat(rel).magnitude <= d.Reach && Mathf.Abs(rel.y) < d.Reach;
            if (inside) p.Health.Invulnerable = true;
            else if (_shellInside) Unguard(p);
            _shellInside = inside;
            float age = _shellFull - _shellLeft, grow = Mathf.Clamp01(age * 5f) * Mathf.Clamp01(_shellLeft * 5f);
            // It flickers in its last two seconds, so its end is no surprise.
            float thin = _shellLeft < 2f && !PowerFx.Calm ? 1f - 0.03f * Mathf.PingPong(_shellLeft * 9f, 1f) : 1f;
            Lasting.Put(_shellDome, _shellAt, Quaternion.identity, Vector3.one * Mathf.Max(0.01f, d.Reach * 2f * grow * thin), 0f);
            _shellTick -= dt;
            if (_shellTick > 0f) return;
            _shellTick = d.Beat;
            List<CharacterBase> foes = Crowd(_shellAt, d.Reach + 0.3f, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 away = MathUtil.Flat(c.transform.position - _shellAt);
                if (away.sqrMagnitude < 0.01f) away = LookWay(p);
                Vector3 wall = _shellAt + away.normalized * d.Reach + Vector3.up * 1.1f;
                Bite(CrystalPowerRules.QuartzWard, c, _shellHeat, away, 0f, false);
                if (Game.Fx != null) Game.Fx.FirePuff(wall, 0.8f);
                Visuals.Glow(WarFamily.Ember, wall, 0.4f, 1.5f, 0.25f);
                float out_ = d.Reach + 0.7f + WidthOf(c) - away.magnitude;
                if (out_ > 0.2f) SlideBody(c, away, out_, 0.25f);
            }
        }

        private void EndShell(PlayerController p)
        {
            _shellLeft = 0f;
            if (_shellInside && p != null) Unguard(p);
            _shellInside = false;
            if (_facetFx == null) return;
            if (Game.Fx != null && _shellDome != null) Game.Fx.GlassBurst(_shellAt + Vector3.up * 1.6f, PowerFx.LightOf(WarFamily.Ember), PowerFx.Calm ? 4 : 14);
            _facetFx.Drop(ref _shellDome);
            _facetFx.Drop(ref _shellRing);
        }

        /// <summary>Malik left the shell: he can be hurt again, unless something else keeps him safe.</summary>
        private void Unguard(PlayerController p)
        {
            p.Health.Invulnerable = Game.Root != null && Game.Root.GodMode || _wardTimer > 0f;
        }

        // ================================================================== Quartz Ward: Shellbreak

        /// <summary>The usual ward, but it will break outward: at its end, or as soon as the player asks for it.</summary>
        private void ArmShellbreak(PlayerController p)
        {
            _breakArmed = true;
            _breakHeld = 0f;
            _breakDamage = Strength(CrystalPowerRules.QuartzWard);
            HintAgain("Cast the ward again to break it outward.");
        }

        /// <summary>The second press: the ward ends now, the usual way, and that sets the break off.</summary>
        private bool BreakWardEarly()
        {
            if (!_breakArmed || _wardTimer <= 0f || _breakHeld < FacetRules.Of(CrystalPowerRules.QuartzWard, 2).Beat) return false;
            _wardTimer = 0.0001f;
            return true;
        }

        private void TickBreak(PlayerController p, float dt)
        {
            if (!_breakArmed) return;
            _breakHeld += dt;
            if (_wardTimer > 0f) return;
            _breakArmed = false;
            FacetDef d = FacetRules.Of(CrystalPowerRules.QuartzWard, 2);
            float charge = FacetRules.Charge(_breakHeld, d.Seconds, d.Share);
            Vector3 heart = p.InVehicle ? p.transform.position + Vector3.up : p.ChestPosition;
            bool calm = PowerFx.Calm;
            PowerFx fx = Visuals;
            int shards = calm ? 5 : 10;
            for (int i = 0; i < shards; i++)
            {
                Vector3 way = FacetRules.RingWay(i, shards, 11f), floor;
                fx.Streak(WarFamily.Ember, heart + way * 1.1f, heart + way * d.Reach + Vector3.up * 0.3f, 0.09f, 0.26f);
                if (i % 2 == 0 && Floor(heart + way * 2.6f, 3f, out floor))
                    fx.Grow(WarFamily.Ember, false, floor - Vector3.up * 0.06f, Quaternion.LookRotation(way) * Quaternion.Euler(48f, 0f, 0f), 1f + 0.8f * charge, 0.05f, 0.22f, 0.3f);
            }
            fx.Glow(WarFamily.Ember, heart, 1.2f, d.Reach * 1.6f, 0.26f);
            PowerSounds.At(PowerSounds.Clip.CinderHit, heart, 0.75f, 1.25f);
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.GlassBreak, heart, 0.7f, 0.85f, 60f);
            if (Game.Fx != null)
            {
                Game.Fx.GlassBurst(heart, PowerFx.LightOf(WarFamily.Ember), calm ? 6 : 20);
                Game.Fx.Flash(heart, PowerFx.LightOf(WarFamily.Ember), calm ? 3f : 6f, d.Reach * 2f, 0.28f);
            }
            if (Game.Cam != null) Game.Cam.Shake(0.12f + 0.14f * charge);
            Pad.Rumble(0.6f, 0.6f, 0.18f);
            List<CharacterBase> foes = Crowd(heart, d.Reach, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!Reaches(heart, c)) continue;
                Vector3 away = MathUtil.Flat(c.transform.position - heart);
                away = away.sqrMagnitude > 0.01f ? away.normalized : LookWay(p);
                Bite(CrystalPowerRules.QuartzWard, c, _breakDamage * charge * d.End, away, 6f, true);
                Throw(c, away * (5f + 4f * charge) + Vector3.up * 3f, 1.4f);
            }
        }

        // ================================================================== Sunbolt: Three Suns

        private bool ThreeSuns(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.Sunbolt, 1);
            Vector3 from = p.InVehicle ? p.CurrentVehicle.transform.position + Vector3.up * (p.CurrentVehicle.Def.Height + 0.5f) : p.ChestPosition + p.transform.forward * 0.6f + Vector3.up * 0.2f;
            Vector3 way = (p.AimPoint - from).normalized;
            float damage = Strength(CrystalPowerRules.Sunbolt) * d.Share, radius = (Power ? 6f : 4.5f) * 0.75f;
            for (int i = 0; i < d.Many; i++)
            {
                Vector3 dir = CrystalPowerRules.Fan(way, i, d.Many, d.Reach);
                Projectile.Sunbolt(from + dir * 0.6f, dir, damage, radius, p.gameObject);
            }
            return true;
        }

        // ================================================================== Sunbolt: Hanging Sun

        /// <summary>
        /// Asked by the bolt when it lands. With the facet it does not blow up: it hangs there as a small sun that burns foes
        /// around it and bursts at the end. False lets the bolt go off as usual.
        /// </summary>
        public bool SunboltLands(Vector3 at, Vector3 normal, float damage, float radius)
        {
            if (PowerFacets.Of(CrystalPowerRules.Sunbolt) != 2) return false;
            FacetDef d = FacetRules.Of(CrystalPowerRules.Sunbolt, 2);
            int slot = 0;
            for (int i = 0; i < _suns.Length; i++)
            {
                if (!_suns[i].Live) { slot = i; break; }
                if (_suns[i].Left < _suns[slot].Left) slot = i;
            }
            if (_suns[slot].Live) BurstSun(slot);
            Vector3 hang = at + (normal.sqrMagnitude > 0.1f ? normal.normalized : Vector3.up) * 0.9f, floor;
            if (Floor(hang, 2f, out floor)) hang.y = Mathf.Max(hang.y, floor.y + 1.5f);
            _suns[slot] = new Sun { Live = true, At = hang, Left = d.Seconds, Damage = damage, Radius = radius, Body = Lasting.Take(FacetFx.Look.Sun, WarFamily.Ember) };
            Visuals.Warn(WarFamily.Ember, hang - Vector3.up * 1.4f, d.Reach, d.Seconds);
            PowerSounds.At(PowerSounds.Clip.EmberFast, hang, 0.7f, 0.8f);
            return true;
        }

        private void TickSuns(float dt)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.Sunbolt, 2);
            for (int i = 0; i < _suns.Length; i++)
            {
                if (!_suns[i].Live) continue;
                _suns[i].Left -= dt;
                if (_suns[i].Left <= 0f)
                {
                    BurstSun(i);
                    continue;
                }
                float k = 1f - _suns[i].Left / d.Seconds, size = Mathf.Lerp(0.55f, 1.25f, k) + 0.06f * Mathf.Sin(_suns[i].Left * 21f);
                Lasting.Put(_suns[i].Body, _suns[i].At, Quaternion.identity, Vector3.one * size, 2.4f + 2.6f * k);
                _suns[i].Tick -= dt;
                if (_suns[i].Tick > 0f) continue;
                _suns[i].Tick = d.Beat;
                if (Game.Fx != null)
                {
                    Game.Fx.Flash(_suns[i].At, PowerFx.LightOf(WarFamily.Ember), 3f, d.Reach * 2f, d.Beat);
                    Game.Fx.FirePuff(_suns[i].At + Random.insideUnitSphere * 0.5f, 0.9f);
                }
                List<CharacterBase> foes = Crowd(_suns[i].At, d.Reach, d.Many);
                for (int n = 0; n < foes.Count; n++)
                {
                    CharacterBase c = foes[n];
                    if (!Reaches(_suns[i].At, c)) continue;
                    if (n < 3) Visuals.Streak(WarFamily.Ember, _suns[i].At, c.ChestPosition, 0.05f, 0.2f);
                    Bite(CrystalPowerRules.Sunbolt, c, _suns[i].Damage * d.Share, c.ChestPosition - _suns[i].At, 0f, false);
                }
            }
        }

        private void BurstSun(int which)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.Sunbolt, 2);
            Sun s = _suns[which];
            _suns[which].Live = false;
            Lasting.Drop(ref _suns[which].Body);
            float reach = s.Radius + 0.5f;
            if (Game.Fx != null) Game.Fx.ExplosionFx(s.At, reach * (PowerFx.Calm ? 0.5f : 0.8f));
            FlameBurst(s.At, reach, 0.9f, 1.05f);
            if (Game.Cam != null) Game.Cam.Shake(0.25f * (1f - Mathf.Clamp01(Vector3.Distance(Game.PlayerPosition, s.At) / 35f)));
            List<CharacterBase> foes = Crowd(s.At, reach, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!Reaches(s.At, c)) continue;
                Vector3 away = MathUtil.Flat(c.transform.position - s.At);
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                Bite(CrystalPowerRules.Sunbolt, c, s.Damage * d.End, away + Vector3.up * 0.4f, 8f, true);
                Throw(c, away * 6f + Vector3.up * 3.5f, 1.6f);
            }
            _struck.Clear();
            HurtThings(s.At, reach, s.Damage * d.End, _struck);
            _struck.Clear();
        }

        // ================================================================== Shard Gaze: Split Gaze and Ember Script

        /// <summary>Told every frame while the gaze burns: where it starts and ends, and the foe it is on (or null).</summary>
        public void GazeOn(Vector3 from, Vector3 end, CharacterBase target, float dt)
        {
            if (target != null && CanHurt(target)) Landed(CrystalPowerRules.ShardGaze);
            int facet = PowerFacets.Of(CrystalPowerRules.ShardGaze);
            if (facet == 0) return;
            if (_gazeIdle <= 0f)
            {
                _forkMet.Clear();
                _scriptMet.Clear();
            }
            _gazeIdle = 0.12f;
            if (facet == 1) SplitGaze(end, target, dt);
            else WriteScript(from, end, dt);
        }

        private void SplitGaze(Vector3 end, CharacterBase target, float dt)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.ShardGaze, 1);
            _forkPick -= dt;
            if (_forkPick <= 0f)
            {
                _forkPick = 0.2f;
                _forkFoe[0] = _forkFoe[1] = null;
                if (target != null && CanHurt(target))
                {
                    List<CharacterBase> foes = Crowd(target.ChestPosition, d.Reach, 6);
                    int n = 0;
                    for (int i = 0; i < foes.Count && n < _forkFoe.Length; i++)
                        if (foes[i] != target && Reaches(target.ChestPosition, foes[i])) _forkFoe[n++] = foes[i];
                }
            }
            _forkTick -= dt;
            bool hit = _forkTick <= 0f;
            if (hit) _forkTick = d.Beat;
            float damage = Strength(CrystalPowerRules.ShardGaze) * d.Share * d.Beat;
            for (int i = 0; i < _forkFoe.Length; i++)
            {
                CharacterBase c = _forkFoe[i];
                if (!CanHurt(c))
                {
                    if (_forkRope[i] != null) Lasting.Drop(ref _forkRope[i]);
                    continue;
                }
                if (_forkRope[i] == null) _forkRope[i] = Lasting.Take(WarFamily.Ember, 0.07f, 0f);
                Lasting.Lay(_forkRope[i], end, c.ChestPosition);
                if (!hit) continue;
                Bite(CrystalPowerRules.ShardGaze, c, damage, c.ChestPosition - end, 0f, First(_forkMet, c));
                if (Game.Fx != null) Game.Fx.Sparks(c.ChestPosition, (end - c.ChestPosition).normalized, 2);
            }
        }

        private void WriteScript(Vector3 from, Vector3 end, float dt)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.ShardGaze, 2);
            _scriptIn -= dt;
            Vector3 floor;
            if (!Floor(end, 2.6f, out floor)) return;
            if (_scriptIn > 0f && (floor - _scriptLast).sqrMagnitude < 1.44f) return;
            int free = -1;
            for (int i = 0; i < _scripts.Length; i++) if (!_scripts[i].Live) { free = i; break; }
            if (free < 0) return;
            _scriptIn = d.Beat;
            _scriptLast = floor;
            _scripts[free] = new Script { Live = true, At = floor, Left = d.Seconds, Damage = Strength(CrystalPowerRules.ShardGaze) * d.Share };
            Vector3 way = MathUtil.Flat(end - from);
            Quaternion lean = way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : Quaternion.identity;
            Visuals.Grow(WarFamily.Ember, false, floor - Vector3.up * 0.05f, lean * Quaternion.Euler(Random.Range(-20f, 20f), Random.value * 360f, 0f), Random.Range(0.4f, 0.65f), d.Seconds * 0.6f, d.Seconds * 0.4f, 0.12f);
        }

        /// <summary>Runs what the gaze wrote, also after it ended, and takes the forks away when it does.</summary>
        private void TickGaze(float dt)
        {
            if (_gazeIdle > 0f)
            {
                _gazeIdle -= dt;
                if (_gazeIdle <= 0f)
                {
                    _forkPick = 0f;
                    for (int i = 0; i < _forkRope.Length; i++)
                    {
                        _forkFoe[i] = null;
                        if (_forkRope[i] != null) Lasting.Drop(ref _forkRope[i]);
                    }
                }
            }
            if (_scriptSound > 0f) _scriptSound -= dt;
            FacetDef d = FacetRules.Of(CrystalPowerRules.ShardGaze, 2);
            for (int i = 0; i < _scripts.Length; i++)
            {
                if (!_scripts[i].Live) continue;
                _scripts[i].Left -= dt;
                if (_scripts[i].Left > 0f) continue;
                _scripts[i].Live = false;
                Vector3 at = _scripts[i].At + Vector3.up * 0.7f;
                Visuals.Glow(WarFamily.Ember, at, 0.5f, 3f, 0.2f);
                if (Game.Fx != null)
                {
                    Game.Fx.FirePuff(at, 1.2f);
                    if (!PowerFx.Calm) Game.Fx.RockBurst(at, PowerFx.LightOf(WarFamily.Ember), 4, 1.2f);
                }
                if (_scriptSound <= 0f)
                {
                    _scriptSound = 0.15f;
                    PowerSounds.At(PowerSounds.Clip.CinderHit, at, 0.35f, 1.6f);
                }
                List<CharacterBase> foes = Crowd(at, d.Reach, 6);
                for (int n = 0; n < foes.Count; n++) Bite(CrystalPowerRules.ShardGaze, foes[n], _scripts[i].Damage, foes[n].ChestPosition - at, 2f, First(_scriptMet, foes[n]));
            }
        }

        // ================================================================== Cinderfall: Cinder Rain

        /// <summary>Five small crystals: one on the spot, four around it, one after another. Each burns for a moment.</summary>
        private bool CinderRain(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.Cinderfall, 1);
            Vector3 at;
            if (!GroundAim(p, CrystalPowerRules.CinderRange, out at))
            {
                if (Game.Hud != null) Game.Hud.Notify("Aim at the ground.", 1.2f);
                return false;
            }
            float whole = Strength(CrystalPowerRules.Cinderfall), heat = CrystalPowerRules.FireDamage * (Power ? 1.35f : 1f) * PowerScale, turn = Random.value * 90f;
            int down = 0;
            for (int i = 0; i < d.Many; i++)
            {
                Vector3 spot = at + FacetRules.RainPlace(i, d.Many, d.Reach, turn);
                if (i > 0 && (!Floor(spot + Vector3.up * 1.6f, 7f, out spot) || Physics.Linecast(at + Vector3.up * 1.4f, spot + Vector3.up * 1.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore))) continue;
                if (!DropCinder(p, spot, CrystalPowerRules.CinderWarn + i * d.Beat, whole * d.Share, 3f, heat, d.Seconds)) break;
                down++;
                // A small crystal leaves a small fire.
                for (int k = 0; k < _cinders.Length; k++) if (_cinders[k].Live && !_cinders[k].Down && _cinders[k].At == spot) _cinders[k].FireReach = 2.4f;
            }
            if (down > 0 && _ranks.SecondSky > 0)
                DropCinder(p, at, CrystalPowerRules.CinderWarn + CrystalPowerRules.SecondDelay, whole * CrystalPowerRules.SecondShare, CrystalPowerRules.SecondRadius, 0f, 0f);
            return down > 0;
        }

        // ================================================================== Cinderfall: Drawing Star

        /// <summary>The crystal takes longer to fall, and until it lands everyone near is drawn to the middle. It leaves no fire.</summary>
        private bool DrawingStar(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.Cinderfall, 2);
            Vector3 at;
            if (!GroundAim(p, CrystalPowerRules.CinderRange, out at))
            {
                if (Game.Hud != null) Game.Hud.Notify("Aim at the ground.", 1.2f);
                return false;
            }
            float whole = Strength(CrystalPowerRules.Cinderfall) * d.Share;
            if (!DropCinder(p, at, d.Seconds, whole, CrystalPowerRules.CinderRadius, 0f, 0f)) return false;
            if (_ranks.SecondSky > 0)
                DropCinder(p, at, d.Seconds + CrystalPowerRules.SecondDelay, whole * CrystalPowerRules.SecondShare, CrystalPowerRules.SecondRadius, 0f, 0f);
            _starAt = at;
            _starLeft = d.Seconds;
            _starPick = _starStreak = 0f;
            if (_starRing != null) Lasting.Drop(ref _starRing);
            _starRing = Lasting.Ground(WarFamily.Ember, at, d.Reach, 0.06f);
            return true;
        }

        private void TickStar(float dt)
        {
            if (_starLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.Cinderfall, 2);
            _starLeft -= dt;
            if (_starLeft <= 0f)
            {
                _starFoes.Clear();
                Lasting.Drop(ref _starRing);
                return;
            }
            _starPick -= dt;
            if (_starPick <= 0f)
            {
                _starPick = 0.2f;
                _starFoes.Clear();
                _starFoes.AddRange(Crowd(_starAt, d.Reach, d.Many));
            }
            // The closer it is to landing, the harder it draws.
            float speed = Mathf.Lerp(7.5f, 4f, _starLeft / d.Seconds);
            for (int i = 0; i < _starFoes.Count; i++)
            {
                CharacterBase c = _starFoes[i];
                if (c == null || c.IsDead) continue;
                DragTo(c, _starAt, FacetRules.Drag(MathUtil.Flat(_starAt - c.transform.position).magnitude, d.Reach, speed) * dt);
            }
            _starStreak -= dt;
            if (_starStreak > 0f) return;
            _starStreak = PowerFx.Calm ? 0.25f : 0.09f;
            Vector3 way = FacetRules.RingWay(0, 1, Random.value * 360f);
            Visuals.Streak(WarFamily.Ember, _starAt + way * (d.Reach * Random.Range(0.7f, 1f)) + Vector3.up * Random.Range(0.3f, 1.6f), _starAt + Vector3.up * 0.7f, 0.05f, 0.3f);
            if (_starFoes.Count > 0 && Game.Fx != null)
            {
                CharacterBase c = _starFoes[Random.Range(0, _starFoes.Count)];
                if (c != null) Game.Fx.GroundDust(c.transform.position, 0.3f, 1);
            }
        }
    }
}
