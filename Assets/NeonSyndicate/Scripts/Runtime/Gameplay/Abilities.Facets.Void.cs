using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Void facets. Mirage Step: Drag Wake and Night Door. Brass Gravity Well: Slow Sinkhole and Rolling Well. Ghost
    /// Frequency: Hush Field and Cold Passing. Null Dart: Dark Moons and Null Seed.
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>A dark shard that circles Malik until a foe comes close.</summary>
        private struct Moon
        {
            public bool Live;
            public float Left, Damage;
            public int Cast;
            public Vector3 At;
            public FacetFx.Piece Body;
        }

        /// <summary>A shard that stuck: it follows the foe it is in, or stays where it hit.</summary>
        private struct Seed
        {
            public bool Live;
            public CharacterBase Who;
            public Vector3 At;
            public float Left, Pick, Damage;
            public FacetFx.Piece Body;
        }

        private readonly List<CharacterBase> _dragged = new List<CharacterBase>(6);

        private FacetFx.Piece _door;
        private Vector3 _doorAt, _doorWay;
        private float _doorLeft, _doorAge, _doorDamage;

        private FacetFx.Piece _sink;
        private FacetFx.Ring _sinkRing;
        private Vector3 _sinkAt;
        private float _sinkLeft, _sinkTick, _sinkPick, _sinkDamage, _sinkStreak;
        private readonly List<CharacterBase> _sinkFoes = new List<CharacterBase>(10), _sinkMet = new List<CharacterBase>(10);

        private FacetFx.Piece _roll;
        private Vector3 _rollAt, _rollWay;
        private float _rollLeft, _rollTick, _rollPick, _rollDamage;
        private readonly List<CharacterBase> _rollFoes = new List<CharacterBase>(8);

        private FacetFx.Ring _hushRing;
        private Vector3 _hushAt;
        private float _hushLeft, _hushTick, _hushLook, _hushWisp;
        private readonly List<CharacterBase> _hushMet = new List<CharacterBase>(8);

        private readonly CharacterBase[] _coldFoe = new CharacterBase[8];
        private readonly float[] _coldTill = new float[8];
        private float _coldLeft, _coldIn, _coldGhost, _coldDamage;
        private int _coldNext;
        private readonly List<CharacterBase> _coldMet = new List<CharacterBase>(8);

        private readonly Moon[] _moons = new Moon[6];
        private float _moonTurn, _moonIn;

        private readonly Seed[] _seeds = new Seed[3];
        private readonly List<CharacterBase> _seedFoes = new List<CharacterBase>(8);

        private void TickVoidFacets(PlayerController p, float dt)
        {
            TickDoor(p, dt);
            TickSink(dt);
            TickRoll(dt);
            TickHush(p, dt);
            TickCold(p, dt);
            TickMoons(p, dt);
            TickSeeds(dt);
        }

        private void ForgetVoidFacets()
        {
            _doorLeft = _sinkLeft = _rollLeft = _hushLeft = _coldLeft = 0f;
            _dragged.Clear();
            _sinkFoes.Clear();
            _sinkMet.Clear();
            _rollFoes.Clear();
            _hushMet.Clear();
            _seedFoes.Clear();
            for (int i = 0; i < _coldFoe.Length; i++) _coldFoe[i] = null;
            for (int i = 0; i < _moons.Length; i++) _moons[i].Live = false;
            for (int i = 0; i < _seeds.Length; i++) _seeds[i].Live = false;
            if (_facetFx == null) return;
            _facetFx.Drop(ref _door);
            _facetFx.Drop(ref _sink);
            _facetFx.Drop(ref _sinkRing);
            _facetFx.Drop(ref _roll);
            _facetFx.Drop(ref _hushRing);
            for (int i = 0; i < _moons.Length; i++) _facetFx.Drop(ref _moons[i].Body);
            for (int i = 0; i < _seeds.Length; i++) _facetFx.Drop(ref _seeds[i].Body);
        }

        // ================================================================== Mirage Step: Drag Wake

        /// <summary>Before the step: who stands close enough to be taken along.</summary>
        private void CatchWake(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.MirageStep, 1);
            _dragged.Clear();
            List<CharacterBase> foes = Crowd(p.transform.position, d.Reach, d.Many);
            for (int i = 0; i < foes.Count; i++) if (Reaches(p.ChestPosition, foes[i])) _dragged.Add(foes[i]);
        }

        /// <summary>After the step: they are torn along and end a pace behind him.</summary>
        private void DragWake(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.MirageStep, 1);
            Vector3 land = p.transform.position, dir = MathUtil.Flat(land - _castFrom);
            if (dir.sqrMagnitude < 0.5f) dir = LookWay(p);
            dir.Normalize();
            Vector3 behind = land - dir * 1.8f, side = MathUtil.RightOf(dir);
            float damage = Strength(CrystalPowerRules.MirageStep) * d.Share;
            Visuals.Orb(_castFrom + Vector3.up, 0.7f, 0.4f);
            for (int i = 0; i < _dragged.Count; i++)
            {
                CharacterBase c = _dragged[i];
                if (!CanHurt(c)) continue;
                Vector3 to = behind + side * ((i % 2 == 0 ? 0.75f : -0.75f) * ((i + 1) / 2)), way = MathUtil.Flat(to - c.transform.position);
                Visuals.Streak(WarFamily.Void, c.ChestPosition, to + Vector3.up * 1.1f, 0.09f, d.Seconds + 0.1f);
                Bite(CrystalPowerRules.MirageStep, c, damage, way.sqrMagnitude > 0.01f ? way : dir, 0f, true);
                if (Heavyweight(c)) continue;
                SlideBody(c, way, Mathf.Min(10f, way.magnitude), d.Seconds);
                Jolt(c, 0.9f);
            }
            if (_dragged.Count > 0) PowerSounds.At(PowerSounds.Clip.DartHit, land, 0.6f, 0.7f);
            _dragged.Clear();
        }

        // ================================================================== Mirage Step: Night Door

        private void NightDoor(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.MirageStep, 2);
            _doorAt = _castFrom;
            Vector3 way = MathUtil.Flat(p.transform.position - _castFrom);
            _doorWay = way.sqrMagnitude > 0.01f ? way.normalized : LookWay(p);
            _doorLeft = d.Seconds;
            _doorAge = 0f;
            _doorDamage = Strength(CrystalPowerRules.MirageStep) * d.End;
            if (_door == null) _door = Lasting.Take(FacetFx.Look.Dark, WarFamily.Void);
            HintAgain("Cast again to step back through the door.");
        }

        private void TickDoor(PlayerController p, float dt)
        {
            if (_doorLeft <= 0f) return;
            _doorAge += dt;
            _doorLeft -= dt;
            // It closes when the step is ready again: the next press is a new step.
            if (_cooldown[CrystalPowerRules.MirageStep] <= 0f || (p.transform.position - _doorAt).sqrMagnitude > 3600f) _doorLeft = 0f;
            if (_doorLeft <= 0f)
            {
                Visuals.Glow(WarFamily.Void, _doorAt + Vector3.up, 2f, 0.3f, 0.2f);
                Lasting.Drop(ref _door);
                return;
            }
            float open = Mathf.Clamp01(_doorAge * 6f) * Mathf.Clamp01(_doorLeft * 5f), breathe = 1f + 0.05f * Mathf.Sin(_doorAge * 7f);
            Lasting.Put(_door, _doorAt + Vector3.up * 1.05f, Quaternion.LookRotation(_doorWay), new Vector3(1.05f * open * breathe, 2.1f * Mathf.Max(0.02f, open), 0.2f), 3f * open);
        }

        /// <summary>The second press of the step: back to where it began, and the door bursts behind him. Costs nothing.</summary>
        private bool BackThroughDoor(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.MirageStep, 2);
            if (_doorLeft <= 0f || _doorAge < d.Beat || _cooldown[CrystalPowerRules.MirageStep] <= 0f || p.InVehicle || _dashing) return false;
            if (Physics.CheckCapsule(_doorAt + Vector3.up * 0.6f, _doorAt + Vector3.up * 1.5f, 0.3f, BodyMask, QueryTriggerInteraction.Ignore))
            {
                Say("Something stands in the door.");
                return false;
            }
            Vector3 left = p.transform.position;
            if (Game.Fx != null)
            {
                for (int i = 0; i < (PowerFx.Calm ? 4 : 10); i++) Game.Fx.Smoke(left + Vector3.up * Random.Range(0.2f, 1.8f), Random.insideUnitSphere, 0.8f, 0.85f);
                Game.Fx.Flash(_doorAt + Vector3.up, PowerFx.LightOf(WarFamily.Void), 3f, 8f, 0.25f);
            }
            _doorLeft = 0f;
            Lasting.Drop(ref _door);
            p.Teleport(_doorAt, p.transform.eulerAngles.y);
            if (Game.Wanted != null) Game.Wanted.SuppressSightings(2.5f);
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.Whoosh, _doorAt, 0.7f, 0.8f, 60f);
            Pad.Rumble(0.3f, 0.4f, 0.12f);
            Vector3 heart = _doorAt + Vector3.up;
            Visuals.Orb(heart, 1.4f, 0.45f);
            PowerSounds.At(PowerSounds.Clip.DartHit, heart, 0.9f, 0.65f);
            List<CharacterBase> foes = Crowd(heart, d.Reach, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!Reaches(heart, c)) continue;
                Vector3 away = MathUtil.Flat(c.transform.position - _doorAt);
                away = away.sqrMagnitude > 0.01f ? away.normalized : _doorWay;
                Bite(CrystalPowerRules.MirageStep, c, _doorDamage, away, 5f, true);
                Throw(c, away * 5f + Vector3.up * 2.5f, 1.3f);
            }
            return true;
        }

        // ================================================================== Brass Gravity Well: Slow Sinkhole

        /// <summary>The well stays: nobody is thrown, but everyone near is drawn in step by step and crushed a little.</summary>
        private bool SlowSinkhole(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.GravityWell, 1);
            Vector3 at = AimWithin(p, 45f), floor;
            if (Floor(at, 12f, out floor)) at = floor;
            _gravityPoint = _sinkAt = at;
            // Cars and wreckage are only tugged as long as by the plain well.
            _gravityTimer = 1.6f;
            _sinkLeft = d.Seconds;
            _sinkTick = 0.2f;
            _sinkPick = _sinkStreak = 0f;
            _sinkDamage = Strength(CrystalPowerRules.GravityWell) * d.Share;
            _sinkMet.Clear();
            if (_sink == null) _sink = Lasting.Take(FacetFx.Look.Dark, WarFamily.Void);
            if (_sinkRing != null) Lasting.Drop(ref _sinkRing);
            _sinkRing = Lasting.Ground(WarFamily.Void, at, d.Reach, 0.09f);
            return true;
        }

        private void TickSink(float dt)
        {
            if (_sinkLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.GravityWell, 1);
            _sinkLeft -= dt;
            Vector3 heart = _sinkAt + Vector3.up * 1.2f;
            if (_sinkLeft <= 0f)
            {
                Visuals.Orb(heart, 1.8f, 0.3f);
                Lasting.Drop(ref _sink);
                Lasting.Drop(ref _sinkRing);
                _sinkFoes.Clear();
                _sinkMet.Clear();
                return;
            }
            float size = 1.5f * Mathf.Clamp01((d.Seconds - _sinkLeft) * 4f) + 0.1f * Mathf.Sin(_sinkLeft * 9f);
            Lasting.Put(_sink, heart, Quaternion.identity, Vector3.one * Mathf.Max(0.01f, size), 5.2f);
            _sinkPick -= dt;
            if (_sinkPick <= 0f)
            {
                _sinkPick = 0.2f;
                _sinkFoes.Clear();
                _sinkFoes.AddRange(Crowd(_sinkAt + Vector3.up, d.Reach, d.Many));
            }
            for (int i = 0; i < _sinkFoes.Count; i++)
            {
                CharacterBase c = _sinkFoes[i];
                if (c != null) DragTo(c, _sinkAt, FacetRules.Drag(MathUtil.Flat(_sinkAt - c.transform.position).magnitude, d.Reach, 4f) * dt);
            }
            _sinkStreak -= dt;
            if (_sinkStreak <= 0f)
            {
                _sinkStreak = PowerFx.Calm ? 0.24f : 0.08f;
                Vector3 way = FacetRules.RingWay(0, 1, Random.value * 360f);
                Visuals.Streak(WarFamily.Void, _sinkAt + way * (d.Reach * Random.Range(0.6f, 1f)) + Vector3.up * Random.Range(0.2f, 2.2f), heart + way * 0.6f, 0.045f, 0.4f);
            }
            _sinkTick -= dt;
            if (_sinkTick > 0f) return;
            _sinkTick = d.Beat;
            for (int i = 0; i < _sinkFoes.Count; i++)
            {
                CharacterBase c = _sinkFoes[i];
                if (CanHurt(c)) Bite(CrystalPowerRules.GravityWell, c, _sinkDamage, heart - c.ChestPosition, 0f, First(_sinkMet, c));
            }
        }

        // ================================================================== Brass Gravity Well: Rolling Well

        /// <summary>The well starts before Malik's feet and rolls the way he looks. Whoever it meets goes along, and is thrown at the end.</summary>
        private bool RollingWell(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.GravityWell, 2);
            Vector3 way = MathUtil.Flat(p.AimPoint - p.transform.position);
            way = way.sqrMagnitude > 1f ? way.normalized : LookWay(p);
            float ahead = p.InVehicle ? p.CurrentVehicle.Def.Length * 0.5f + 2f : 2.2f;
            Vector3 heart = p.transform.position + Vector3.up * 1.2f, floor;
            RaycastHit hit;
            if (Physics.Raycast(heart, way, out hit, ahead + 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) ahead = Mathf.Max(0.3f, hit.distance - 0.6f);
            Vector3 at = p.transform.position + way * ahead;
            if (Floor(at + Vector3.up, 5f, out floor)) at = floor;
            _rollAt = _gravityPoint = at;
            _rollWay = way;
            _gravityTimer = 0.3f;
            _rollLeft = d.Seconds;
            _rollTick = _rollPick = 0f;
            _rollDamage = Strength(CrystalPowerRules.GravityWell);
            _rollFoes.Clear();
            if (_roll == null) _roll = Lasting.Take(FacetFx.Look.Dark, WarFamily.Void);
            return true;
        }

        private void TickRoll(float dt)
        {
            if (_rollLeft <= 0f || dt <= 0f) return;
            const float speed = 8.5f;
            FacetDef d = FacetRules.Of(CrystalPowerRules.GravityWell, 2);
            _rollLeft -= dt;
            RaycastHit hit;
            if (Physics.SphereCast(_rollAt + Vector3.up * 1.25f, 0.4f, _rollWay, out hit, speed * dt + 0.35f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) _rollLeft = 0f;
            else
            {
                Vector3 next = _rollAt + _rollWay * (speed * dt), floor;
                if (Floor(next + Vector3.up * 0.5f, 4f, out floor)) next.y = Mathf.MoveTowards(_rollAt.y, floor.y, 9f * dt);
                _rollAt = next;
            }
            // Cars, wreckage and fallen bodies follow the same point as with the usual well.
            _gravityPoint = _rollAt;
            _gravityTimer = 0.2f;
            Vector3 heart = _rollAt + Vector3.up * 1.15f;
            if (_rollLeft <= 0f)
            {
                EndRoll(heart, d);
                return;
            }
            float size = 1.7f * Mathf.Clamp01((d.Seconds - _rollLeft) * 5f);
            Lasting.Put(_roll, heart, Quaternion.identity, Vector3.one * Mathf.Max(0.01f, size), 5f);
            _rollPick -= dt;
            if (_rollPick <= 0f)
            {
                _rollPick = PowerFx.Calm ? 0.2f : 0.1f;
                List<CharacterBase> near = Crowd(heart, d.Reach, d.Many);
                for (int i = 0; i < near.Count && _rollFoes.Count < d.Many; i++)
                {
                    if (!Reaches(heart, near[i]) || !First(_rollFoes, near[i])) continue;
                    Bite(CrystalPowerRules.GravityWell, near[i], _rollDamage * d.Share, heart - near[i].ChestPosition, 0f, true);
                }
                Vector3 side = MathUtil.RightOf(_rollWay) * (Random.value < 0.5f ? -2.6f : 2.6f);
                Visuals.Streak(WarFamily.Void, heart + side + _rollWay * 2f + Random.insideUnitSphere * 0.6f, heart, 0.05f, 0.22f);
                if (Game.Fx != null) Game.Fx.GroundDust(_rollAt, 0.35f, 1);
            }
            _rollTick -= dt;
            bool beat = _rollTick <= 0f;
            if (beat) _rollTick = d.Beat;
            for (int i = 0; i < _rollFoes.Count; i++)
            {
                CharacterBase c = _rollFoes[i];
                if (!CanHurt(c)) continue;
                DragTo(c, _rollAt + _rollWay * 0.8f, (speed + 4f) * dt);
                if (!beat) continue;
                if ((c.transform.position - _rollAt).sqrMagnitude < (d.Reach + 1f) * (d.Reach + 1f)) Bite(CrystalPowerRules.GravityWell, c, _rollDamage * d.Share, _rollWay, 0f, false);
                Jolt(c, d.Beat);
            }
        }

        private void EndRoll(Vector3 heart, FacetDef d)
        {
            Lasting.Drop(ref _roll);
            _rollFoes.Clear();
            Visuals.Orb(heart, 1.9f, 0.4f);
            PowerSounds.At(PowerSounds.Clip.DartHit, heart, 0.9f, 0.6f);
            if (Game.Fx != null) Game.Fx.Flash(heart, PowerFx.LightOf(WarFamily.Void), PowerFx.Calm ? 2.5f : 5f, 11f, 0.25f);
            if (Game.Cam != null) Game.Cam.Shake(0.15f);
            List<CharacterBase> foes = Crowd(heart, d.Reach, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!Reaches(heart, c)) continue;
                Vector3 away = MathUtil.Flat(c.transform.position - _rollAt) + _rollWay * 0.8f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : _rollWay;
                Bite(CrystalPowerRules.GravityWell, c, _rollDamage * d.End, away, 6f, false);
                Throw(c, away * 6f + Vector3.up * 3.5f, 1.8f);
            }
        }

        // ================================================================== Ghost Frequency: Hush Field

        /// <summary>The silence stays as a field on the ground: Malik is a ghost while he is in it, and foes in it falter.</summary>
        private bool HushField(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.GhostFrequency, 1);
            if (!Floor(p.transform.position, 6f, out _hushAt)) _hushAt = p.transform.position;
            _hushLeft = d.Seconds;
            _hushTick = _hushLook = _hushWisp = 0f;
            _hushMet.Clear();
            _ghostTimer = Mathf.Max(_ghostTimer, 0.4f);
            if (_hushRing != null) Lasting.Drop(ref _hushRing);
            _hushRing = Lasting.Ground(WarFamily.Void, _hushAt, d.Reach, 0.1f);
            Visuals.Orb(p.ChestPosition, 0.8f, 0.5f);
            return true;
        }

        private void TickHush(PlayerController p, float dt)
        {
            if (_hushLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.GhostFrequency, 1);
            _hushLeft -= dt;
            if (_hushLeft <= 0f)
            {
                Lasting.Drop(ref _hushRing);
                _hushMet.Clear();
                return;
            }
            Vector3 rel = p.transform.position - _hushAt;
            if (Mathf.Abs(rel.y) < 4f && MathUtil.Flat(rel).sqrMagnitude <= d.Reach * d.Reach) _ghostTimer = Mathf.Max(_ghostTimer, 0.3f);
            _hushWisp -= dt;
            if (_hushWisp <= 0f && Game.Fx != null)
            {
                _hushWisp = PowerFx.Calm ? 0.5f : 0.18f;
                Vector2 r = Random.insideUnitCircle * d.Reach;
                Game.Fx.ShadowBurst(_hushAt + new Vector3(r.x, 0.5f, r.y), PowerFx.LightOf(WarFamily.Void), 1, 0.7f);
            }
            _hushTick -= dt;
            _hushLook -= dt;
            bool beat = _hushTick <= 0f;
            if (!beat && _hushLook > 0f) return;
            _hushLook = 0.25f;
            if (beat) _hushTick = d.Beat;
            List<CharacterBase> foes = Crowd(_hushAt + Vector3.up, d.Reach, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                bool first = First(_hushMet, c);
                if (!first && !beat) continue;
                if (first) Bite(CrystalPowerRules.GhostFrequency, c, 0f, Vector3.up, 0f, true);
                Visuals.Glow(WarFamily.Void, c.ChestPosition + Vector3.up * 0.5f, 1.5f, 0.4f, 0.45f);
                Creature cr = c as Creature;
                if (cr != null) cr.Frost(0.55f, d.Beat + 0.3f);
                Jolt(c, 0.5f);
            }
        }

        // ================================================================== Ghost Frequency: Cold Passing

        private void ColdPassing(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.GhostFrequency, 2);
            _ghostTimer = d.Seconds;
            _coldLeft = d.Seconds;
            _coldDamage = Strength(CrystalPowerRules.GhostFrequency) * d.Share;
            _coldIn = _coldGhost = 0f;
            for (int i = 0; i < _coldFoe.Length; i++) _coldFoe[i] = null;
            _coldMet.Clear();
        }

        private void TickCold(PlayerController p, float dt)
        {
            if (_coldLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.GhostFrequency, 2);
            _coldLeft -= dt;
            if (p.InVehicle || p.IsRagdolled) return;
            _coldGhost -= dt;
            if (_coldGhost <= 0f && Game.Fx != null && p.Rig != null && p.Velocity.sqrMagnitude > 4f)
            {
                _coldGhost = PowerFx.Calm ? 0.7f : 0.28f;
                Game.Fx.TravelAfterimage(p.Rig.Body, 0.4f);
            }
            _coldIn -= dt;
            if (_coldIn > 0f) return;
            _coldIn = 0.08f;
            List<CharacterBase> foes = Crowd(p.transform.position + Vector3.up, d.Reach - 0.4f, 4);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (c.InVehicle || !Rested(c, d.Beat) || !Reaches(p.ChestPosition, c)) continue;
                Vector3 at = c.ChestPosition;
                Visuals.Orb(at, 0.35f, 0.32f);
                PowerSounds.At(PowerSounds.Clip.DartHit, at, 0.55f, 0.85f);
                Bite(CrystalPowerRules.GhostFrequency, c, _coldDamage, at - p.ChestPosition, 0f, First(_coldMet, c));
                Jolt(c, 0.8f);
            }
        }

        /// <summary>True when the cold has not touched this foe for a while; the touch is noted.</summary>
        private bool Rested(CharacterBase c, float rest)
        {
            float now = Time.time;
            for (int i = 0; i < _coldFoe.Length; i++)
            {
                if (_coldFoe[i] != c) continue;
                if (_coldTill[i] > now) return false;
                _coldTill[i] = now + rest;
                return true;
            }
            _coldFoe[_coldNext] = c;
            _coldTill[_coldNext] = now + rest;
            _coldNext = (_coldNext + 1) % _coldFoe.Length;
            return true;
        }

        // ================================================================== Null Dart: Dark Moons

        /// <summary>The shards do not fly: they circle Malik, six at most, and each goes for the next foe who comes close.</summary>
        private bool DarkMoons(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.NullDart, 1);
            PowerFx fx = Visuals;
            int want = CrystalPowerRules.DartCount(_ranks), made = 0;
            float damage = Strength(CrystalPowerRules.NullDart) * d.Share;
            _shotCast++;
            Vector3 hand = HandPoint(p);
            for (int i = 0; i < _moons.Length && made < want; i++)
            {
                if (_moons[i].Live) continue;
                _moons[i] = new Moon { Live = true, Left = d.Seconds, Damage = damage, Cast = _shotCast, At = hand, Body = Lasting.Take(FacetFx.Look.Dark, WarFamily.Void) };
                made++;
            }
            if (made == 0)
            {
                Say("Six moons circle you. They wait for a foe.");
                return false;
            }
            fx.Orb(hand, 0.22f, 0.3f);
            _moonIn = Mathf.Max(_moonIn, 0.22f);
            return true;
        }

        private void TickMoons(PlayerController p, float dt)
        {
            int live = 0;
            for (int i = 0; i < _moons.Length; i++) if (_moons[i].Live) live++;
            if (live == 0) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.NullDart, 1);
            _moonTurn = Mathf.Repeat(_moonTurn + dt * 170f, 360f);
            Vector3 heart = p.ChestPosition;
            float round = p.InVehicle ? 2.6f : 1.25f, soft = 1f - Mathf.Exp(-14f * dt);
            int place = 0;
            for (int i = 0; i < _moons.Length; i++)
            {
                if (!_moons[i].Live) continue;
                _moons[i].Left -= dt;
                if (_moons[i].Left <= 0f)
                {
                    Visuals.Glow(WarFamily.Void, _moons[i].At, 0.6f, 0.1f, 0.2f);
                    _moons[i].Live = false;
                    Lasting.Drop(ref _moons[i].Body);
                    continue;
                }
                Vector3 want = heart + FacetRules.RingWay(place, live, _moonTurn) * round + Vector3.up * (0.12f * Mathf.Sin(_moonTurn * 0.07f + place * 2f));
                _moons[i].At = (_moons[i].At - want).sqrMagnitude > 36f ? want : Vector3.Lerp(_moons[i].At, want, soft);
                Lasting.Put(_moons[i].Body, _moons[i].At, Quaternion.identity, Vector3.one * 0.2f, 0.75f);
                place++;
            }
            _moonIn -= dt;
            if (_moonIn > 0f) return;
            _moonIn = 0.1f;
            if (p.IsRagdolled) return;
            List<CharacterBase> foes = Crowd(heart, d.Reach, 4);
            for (int n = 0; n < foes.Count; n++)
            {
                CharacterBase c = foes[n];
                int from = NearestMoon(c.ChestPosition);
                if (from < 0 || !Reaches(_moons[from].At, c)) continue;
                Moon m = _moons[from];
                _moons[from].Live = false;
                Lasting.Drop(ref _moons[from].Body);
                // The last one of a cast leaves the mark and tugs, as with the plain darts.
                bool last = true;
                for (int i = 0; i < _moons.Length; i++) if (_moons[i].Live && _moons[i].Cast == m.Cast) last = false;
                _powerShots.Fire(CrystalPowerRules.NullDart, m.Cast, last, m.At, (c.ChestPosition - m.At).normalized, m.Damage, c, false);
                PowerSounds.At(PowerSounds.Clip.VoidFast, m.At, 0.4f, 1.2f);
                _moonIn = d.Beat;
                return;
            }
        }

        private int NearestMoon(Vector3 to)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < _moons.Length; i++)
            {
                if (!_moons[i].Live) continue;
                float far = (_moons[i].At - to).sqrMagnitude;
                if (far >= near) continue;
                near = far;
                best = i;
            }
            return best;
        }

        // ================================================================== Null Dart: Null Seed

        /// <summary>One shard instead of three. It sticks where it hits, draws foes in, and bursts. Its shot has a number below zero.</summary>
        private bool NullSeed(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.NullDart, 2);
            PowerFx fx = Visuals;
            Vector3 from = ShotStart(p), way = ShotWay(p, from);
            CharacterBase aim = PickAim(p, from, way);
            _shotCast++;
            _powerShots.Fire(CrystalPowerRules.NullDart, -_shotCast, false, from, way, Strength(CrystalPowerRules.NullDart) * d.Share, aim, false);
            fx.Orb(HandPoint(p), 0.3f, 0.3f);
            return true;
        }

        /// <summary>The seed reached something: from now on it counts down.</summary>
        private void StickSeed(CharacterBase who, Vector3 at, float touch)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.NullDart, 2);
            int slot = 0;
            for (int i = 0; i < _seeds.Length; i++)
            {
                if (!_seeds[i].Live) { slot = i; break; }
                if (_seeds[i].Left < _seeds[slot].Left) slot = i;
            }
            if (_seeds[slot].Live) BurstSeed(slot);
            float whole = touch / Mathf.Max(0.01f, d.Share) * d.End * CrystalPowerRules.DartCount(_ranks) / CrystalPowerRules.Darts;
            _seeds[slot] = new Seed { Live = true, Who = who, At = at, Left = d.Seconds, Damage = whole, Body = Lasting.Take(FacetFx.Look.Dark, WarFamily.Void) };
            PowerSounds.At(PowerSounds.Clip.DartHit, at, 0.6f, 1.1f);
        }

        private void TickSeeds(float dt)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.NullDart, 2);
            for (int i = 0; i < _seeds.Length; i++)
            {
                if (!_seeds[i].Live) continue;
                CharacterBase who = _seeds[i].Who;
                if (who != null) _seeds[i].At = who.ChestPosition;
                _seeds[i].Left -= dt;
                if (_seeds[i].Left <= 0f)
                {
                    BurstSeed(i);
                    continue;
                }
                Vector3 at = _seeds[i].At;
                float k = 1f - _seeds[i].Left / d.Seconds;
                Lasting.Put(_seeds[i].Body, at, Quaternion.identity, Vector3.one * Mathf.Lerp(0.3f, 0.75f, k * k), 1.4f + 2f * k);
                _seeds[i].Pick -= dt;
                if (_seeds[i].Pick <= 0f)
                {
                    _seeds[i].Pick = PowerFx.Calm ? 0.2f : 0.1f;
                    Vector3 way = Random.onUnitSphere;
                    way.y = Mathf.Abs(way.y) * 0.5f;
                    Visuals.Streak(WarFamily.Void, at + way * d.Reach * 0.8f, at, 0.045f, 0.25f);
                }
                _seedFoes.Clear();
                _seedFoes.AddRange(FoesIn(at, d.Reach));
                for (int n = 0; n < _seedFoes.Count && n < d.Many; n++)
                {
                    CharacterBase c = _seedFoes[n];
                    if (c != who) DragTo(c, at, FacetRules.Drag(MathUtil.Flat(at - c.transform.position).magnitude, d.Reach + 1f, 7f) * dt);
                }
            }
        }

        private void BurstSeed(int which)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.NullDart, 2);
            Seed s = _seeds[which];
            _seeds[which].Live = false;
            _seeds[which].Who = null;
            Lasting.Drop(ref _seeds[which].Body);
            _seedFoes.Clear();
            Visuals.Orb(s.At, 1.3f, 0.36f);
            PowerSounds.At(PowerSounds.Clip.DartHit, s.At, 0.85f, 0.7f);
            if (Game.Fx != null) Game.Fx.Flash(s.At, PowerFx.LightOf(WarFamily.Void), PowerFx.Calm ? 2f : 4f, 9f, 0.22f);
            List<CharacterBase> foes = Crowd(s.At, 3.4f, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (c != s.Who && !Reaches(s.At, c)) continue;
                Vector3 way = s.At - c.ChestPosition;
                Bite(CrystalPowerRules.NullDart, c, s.Damage, way.sqrMagnitude > 0.01f ? way : Vector3.up, 3f, true);
                Jolt(c, 0.5f);
            }
            if (_ranks.EventEdge > 0 && foes.Count > 0) AddEnergy(CrystalPowerRules.DartRefund * Mathf.Min(foes.Count, 2));
        }
    }
}
