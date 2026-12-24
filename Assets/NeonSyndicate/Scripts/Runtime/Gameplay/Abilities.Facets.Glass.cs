using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Glass facets. Glass Sight: Glass Motes and Still Glass. Canal Mend: Healing Pool and Breaking Wave. Glass Needles:
    /// Skipping Needles and Full Circle. Shardfall Garden: Garden Ring and Standing Garden.
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>What the plain Canal Mend heals in all, and how much more the Law of Mercy makes of it.</summary>
        private const float MendWhole = 72f, MendMercy = 1.46f;
        /// <summary>How far to the side a needle of the circle may turn toward a foe, in degrees.</summary>
        private const float CircleTurn = 31f;

        private readonly FacetFx.Piece[] _motes = new FacetFx.Piece[3];
        private float _moteLeft, _moteIn, _moteTurn, _moteDamage;
        private int _moteNext;

        private FacetFx.Ring _poolRing;
        private Vector3 _poolAt;
        private float _poolLeft, _poolSplash;

        private FacetFx.Ring _wave;
        private Vector3 _waveAt;
        private float _waveTime = -1f, _waveDamage;
        private readonly List<CharacterBase> _waveFoes = new List<CharacterBase>(10);

        private bool _gardenRing, _gardenStands;
        private Vector3 _ringHeart;
        private readonly List<Vector3> _standAt = new List<Vector3>(24);
        private readonly List<CharacterBase> _standMet = new List<CharacterBase>(16);
        private readonly HashSet<IDamageable> _standThings = new HashSet<IDamageable>();
        private float _standLeft, _standTick, _standDamage;

        private void TickGlassFacets(PlayerController p, float dt)
        {
            TickMotes(p, dt);
            TickPool(p, dt);
            TickWave(dt);
            TickStanding(dt);
        }

        private void ForgetGlassFacets()
        {
            _moteLeft = _poolLeft = _standLeft = 0f;
            _waveTime = -1f;
            _waveFoes.Clear();
            _standAt.Clear();
            _standMet.Clear();
            _standThings.Clear();
            _gardenRing = _gardenStands = false;
            if (_facetFx == null) return;
            for (int i = 0; i < _motes.Length; i++) _facetFx.Drop(ref _motes[i]);
            _facetFx.Drop(ref _poolRing);
            _facetFx.Drop(ref _wave);
        }

        // ================================================================== Glass Sight: Glass Motes

        /// <summary>Three splinters of glass circle Malik as long as the sight lasts and shoot at foes who carry the glass mark.</summary>
        private void GlassMotes(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.GlassSight, 1);
            _moteLeft = d.Seconds;
            _moteIn = 0.5f;
            // A needle carries its scale and not its damage (NeedleHit), so no Worth here.
            _moteDamage = (Power ? 1.35f : 1f) * PowerScale * d.Share;
            for (int i = 0; i < _motes.Length; i++) if (_motes[i] == null) _motes[i] = Lasting.Take(FacetFx.Look.Splinter, WarFamily.Glass);
        }

        private static Vector3 MoteAt(Vector3 heart, int i, int count, float turn, float round)
        {
            return heart + FacetRules.RingWay(i, count, turn) * round + Vector3.up * (0.45f + 0.1f * Mathf.Sin(turn * 0.05f + i * 2.1f));
        }

        private void TickMotes(PlayerController p, float dt)
        {
            if (_moteLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.GlassSight, 1);
            _moteLeft -= dt;
            Vector3 heart = p.ChestPosition;
            float round = p.InVehicle ? 2.6f : 1.05f;
            if (_moteLeft <= 0f)
            {
                for (int i = 0; i < _motes.Length; i++)
                {
                    if (_motes[i] == null) continue;
                    if (Game.Fx != null) Game.Fx.GlassBurst(MoteAt(heart, i, _motes.Length, _moteTurn, round), PowerFx.LightOf(WarFamily.Glass), 3);
                    Lasting.Drop(ref _motes[i]);
                }
                return;
            }
            _moteTurn = Mathf.Repeat(_moteTurn + dt * 120f, 360f);
            _moteIn -= dt;
            CharacterBase prey = null;
            if (_moteIn <= 0f && !p.IsRagdolled)
            {
                _moteIn = 0.15f;
                List<CharacterBase> foes = Crowd(heart, d.Reach, 24);
                for (int i = 0; i < foes.Count && prey == null; i++)
                    if (ResonanceSystem.StateOf(foes[i]) == ResonanceState.Glassbound && Reaches(heart + Vector3.up * 0.4f, foes[i])) prey = foes[i];
            }
            float grow = Mathf.Clamp01((d.Seconds - _moteLeft) * 4f);
            for (int i = 0; i < _motes.Length; i++)
            {
                Vector3 at = MoteAt(heart, i, _motes.Length, _moteTurn, round), way = FacetRules.RingWay(i, _motes.Length, _moteTurn + 90f);
                if (prey != null && i == _moteNext % _motes.Length)
                {
                    way = (prey.ChestPosition - at).normalized;
                    // A number below zero: it does not count for the needles, does not skip on and never marks.
                    _shotCast++;
                    _powerShots.Fire(CrystalPowerRules.GlassNeedles, -_shotCast, false, at, way, _moteDamage, prey, false);
                    Visuals.Glow(WarFamily.Glass, at, 0.3f, 0.9f, 0.14f);
                    PowerSounds.At(PowerSounds.Clip.GlassFast, at, 0.25f, 1.5f);
                }
                Lasting.Put(_motes[i], at, Quaternion.LookRotation(way), new Vector3(1.5f, 1.5f, 0.42f) * Mathf.Max(0.01f, grow), 0.5f);
            }
            if (prey == null) return;
            _moteNext++;
            _moteIn = d.Beat;
        }

        // ================================================================== Glass Sight: Still Glass

        /// <summary>Glass grows around the feet of everyone close by and holds them for a moment.</summary>
        private void StillGlass(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.GlassSight, 2);
            List<CharacterBase> foes = Crowd(p.transform.position + Vector3.up, d.Reach, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!Reaches(p.ChestPosition, c)) continue;
                // Those ahead of Malik just got their mark from the sight itself.
                Bite(CrystalPowerRules.GlassSight, c, 0f, Vector3.up, 0f, Vector3.Dot(MathUtil.Flat(c.transform.position - p.transform.position).normalized, LookWay(p)) < 0.2f);
                if (!Movable(c)) continue;
                Vector3 floor;
                Floor(c.transform.position, 1.5f, out floor);
                float wide = WidthOf(c), turn = Random.value * 360f, high = Mathf.Clamp(wide * 2.6f, 1f, 2.6f);
                int around = PowerFx.Calm ? 1 : 2;
                for (int k = 0; k < around; k++)
                {
                    Vector3 way = FacetRules.RingWay(k, around, turn);
                    Visuals.Grow(WarFamily.Glass, k == 0, floor + way * (wide + 0.1f) - Vector3.up * 0.06f, Quaternion.LookRotation(way) * Quaternion.Euler(-16f, 0f, 0f), high, 0.07f, d.Seconds - 0.1f, 0.25f);
                }
                if (Game.Fx != null) Game.Fx.GlassBurst(c.ChestPosition, PowerFx.LightOf(WarFamily.Glass), PowerFx.Calm ? 3 : 7);
                Jolt(c, d.Seconds);
            }
            if (foes.Count == 0) return;
            PowerSounds.At(PowerSounds.Clip.Blade, p.transform.position, 0.6f, 0.75f);
        }

        // ================================================================== Canal Mend: Healing Pool

        /// <summary>The water stays where it was called and heals Malik and the pet while they stand in it.</summary>
        private bool HealingPool(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.CanalMend, 1);
            if (!Floor(p.transform.position, 5f, out _poolAt)) _poolAt = p.transform.position;
            StrainHooks.MendCast(p);
            p.Health.Burning = 0f;
            _poolLeft = d.Seconds;
            _poolSplash = 0f;
            if (_poolRing != null) Lasting.Drop(ref _poolRing);
            _poolRing = Lasting.Ground(WarFamily.Glass, _poolAt, d.Reach, 0.1f);
            int around = PowerFx.Calm ? 3 : 6;
            for (int i = 0; i < around; i++)
            {
                Vector3 way = FacetRules.RingWay(i, around, 15f), floor;
                if (Floor(_poolAt + way * d.Reach, 2f, out floor)) Visuals.Grow(WarFamily.Glass, false, floor - Vector3.up * 0.05f, Quaternion.LookRotation(way) * Quaternion.Euler(22f, 0f, 0f), Random.Range(0.45f, 0.75f), 0.15f, d.Seconds - 0.2f, 0.5f);
            }
            return true;
        }

        private void TickPool(PlayerController p, float dt)
        {
            if (_poolLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.CanalMend, 1);
            _poolLeft -= dt;
            if (_poolLeft <= 0f)
            {
                Lasting.Drop(ref _poolRing);
                return;
            }
            if (InPool(p.transform.position, d.Reach))
            {
                if (p.Health.Health < p.Health.MaxHealth - 1f) Landed(CrystalPowerRules.CanalMend);
                p.Health.Heal(MendWhole * d.Share * (Mercy ? MendMercy : 1f) * dt);
            }
            CompanionRecord pet = Game.Bonds != null ? Game.Bonds.Active : null;
            if (pet != null && pet.State != (int)CompanionState.Downed && pet.State != (int)CompanionState.Fused)
            {
                Transform body = Game.Bonds.ActiveBody;
                if (body != null && InPool(body.position, d.Reach + 0.5f)) pet.Health01 = Mathf.Min(1f, pet.Health01 + 0.04f * dt);
            }
            _poolSplash -= dt;
            if (_poolSplash > 0f || Game.Fx == null) return;
            _poolSplash = PowerFx.Calm ? 0.35f : 0.12f;
            Vector2 r = Random.insideUnitCircle * d.Reach * 0.85f;
            Game.Fx.Splash(_poolAt + new Vector3(r.x, 0.15f, r.y), 0.16f);
        }

        private bool InPool(Vector3 at, float reach)
        {
            Vector3 rel = at - _poolAt;
            return Mathf.Abs(rel.y) < 3f && MathUtil.Flat(rel).sqrMagnitude <= reach * reach;
        }

        // ================================================================== Canal Mend: Breaking Wave

        /// <summary>Heals at once instead of slowly, and the water runs out in a ring that throws foes back.</summary>
        private bool BreakingWave(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.CanalMend, 2);
            StrainHooks.MendCast(p);
            p.Health.Burning = 0f;
            p.Health.Heal(MendWhole * d.Share * (Mercy ? MendMercy : 1f));
            if (!Floor(p.transform.position, 3f, out _waveAt)) _waveAt = p.transform.position;
            _waveTime = 0f;
            _waveDamage = Strength(CrystalPowerRules.CanalMend) * d.Share;
            _waveFoes.Clear();
            _waveFoes.AddRange(Crowd(_waveAt + Vector3.up * 0.8f, d.Reach, d.Many));
            if (_wave == null) _wave = Lasting.Wave(WarFamily.Glass, 0.3f);
            Visuals.Glow(WarFamily.Glass, _waveAt + Vector3.up, 1f, 6f, 0.35f);
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.Whoosh, _waveAt, 0.7f, 0.7f, 60f);
            if (Game.Cam != null) Game.Cam.Shake(0.1f);
            return true;
        }

        private void TickWave(float dt)
        {
            if (_waveTime < 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.CanalMend, 2);
            _waveTime += dt;
            float k = Mathf.Clamp01(_waveTime / d.Seconds), reach = d.Reach * (1f - (1f - k) * (1f - k));
            Lasting.Spread(_wave, _waveAt + Vector3.up * 0.45f, Mathf.Max(0.2f, reach));
            if (Game.Fx != null && dt > 0f)
                for (int i = 0; i < (PowerFx.Calm ? 1 : 3); i++) Game.Fx.Splash(_waveAt + FacetRules.RingWay(0, 1, Random.value * 360f) * reach + Vector3.up * 0.3f, 0.3f);
            for (int i = _waveFoes.Count - 1; i >= 0; i--)
            {
                CharacterBase c = _waveFoes[i];
                if (c == null || c.IsDead) { _waveFoes.RemoveAt(i); continue; }
                Vector3 away = MathUtil.Flat(c.transform.position - _waveAt);
                if (away.magnitude - WidthOf(c) > reach && k < 1f) continue;
                _waveFoes.RemoveAt(i);
                if (!CanHurt(c) || !Reaches(_waveAt + Vector3.up, c)) continue;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                if (Game.Fx != null) Game.Fx.Splash(c.ChestPosition, 0.5f);
                Bite(CrystalPowerRules.CanalMend, c, _waveDamage, away, 4f, true);
                Throw(c, away * 7f + Vector3.up * 3f, 1.6f);
            }
            if (k < 1f) return;
            _waveTime = -1f;
            _waveFoes.Clear();
            Lasting.Drop(ref _wave);
        }

        // ================================================================== Glass Needles: Skipping Needles

        /// <summary>A needle that bit goes on once more, to the nearest other foe it can see. Called for every needle hit.</summary>
        private void SkipOn(PowerShot s, CharacterBase foe)
        {
            if (s.Cast < 0 || s.Passed > 1 || PowerFacets.Of(CrystalPowerRules.GlassNeedles) != 1) return;
            Vector3 from = foe.ChestPosition;
            CharacterBase next = SkipFoe(from, foe);
            if (next == null) return;
            Vector3 way = (next.ChestPosition - from).normalized;
            Skip(s, from + way * (WidthOf(foe) + 0.35f), way, next);
        }

        /// <summary>A needle that met a wall skips off it: to a foe it can see from there, else like light off a mirror.</summary>
        private void SkipOff(PowerShot s, Vector3 point, Vector3 normal)
        {
            if (s.Cast < 0 || s.Passed > 0 || PowerFacets.Of(CrystalPowerRules.GlassNeedles) != 1) return;
            Vector3 from = point + normal * 0.2f, way = FacetRules.Skip(s.Direction, normal);
            CharacterBase next = SkipFoe(from, null);
            if (next != null) way = (next.ChestPosition - from).normalized;
            Skip(s, from, way, next);
        }

        private CharacterBase SkipFoe(Vector3 from, CharacterBase not)
        {
            List<CharacterBase> foes = Crowd(from, FacetRules.Of(CrystalPowerRules.GlassNeedles, 1).Reach, 5);
            for (int i = 0; i < foes.Count; i++) if (foes[i] != not && Reaches(from, foes[i])) return foes[i];
            return null;
        }

        private void Skip(PowerShot s, Vector3 from, Vector3 way, CharacterBase next)
        {
            // The same number below zero for all skips of a cast: two of them in one foe leave the mark, and none skips twice.
            _powerShots.Fire(CrystalPowerRules.GlassNeedles, -s.Cast, false, from, way, s.Damage * FacetRules.Of(CrystalPowerRules.GlassNeedles, 1).Share, next, false);
            Visuals.Streak(WarFamily.Glass, from, from + way * 1.6f, 0.04f, 0.16f);
        }

        // ================================================================== Glass Needles: Full Circle

        /// <summary>A ring of needles instead of a fan. Each one turns to the foe nearest to its line.</summary>
        private bool FullCircle(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.GlassNeedles, 2);
            PowerFx fx = Visuals;
            Vector3 from = ShotStart(p);
            int count = d.Many + 2 * _ranks.FineEdge;
            float scale = (Power ? 1.35f : 1f) * PowerScale * d.Share, turn = MathUtil.YawOf(LookWay(p));
            List<CharacterBase> foes = Crowd(from, d.Reach, 12);
            for (int i = foes.Count - 1; i >= 0; i--) if (!Reaches(from, foes[i])) foes.RemoveAt(i);
            _shotCast++;
            for (int i = 0; i < count; i++)
            {
                Vector3 way = FacetRules.RingWay(i, count, turn);
                CharacterBase aim = null;
                float least = CircleTurn;
                for (int k = 0; k < foes.Count; k++)
                {
                    float off = Vector3.Angle(way, MathUtil.Flat(foes[k].ChestPosition - from));
                    if (off >= least) continue;
                    least = off;
                    aim = foes[k];
                }
                if (aim != null) way = (aim.ChestPosition - from).normalized;
                _powerShots.Fire(CrystalPowerRules.GlassNeedles, _shotCast, i == count - 1, from, way, scale, aim, _ranks.Through > 0);
            }
            fx.Glow(WarFamily.Glass, from, 0.5f, 3f, 0.2f);
            return true;
        }

        // ================================================================== Shardfall Garden: Garden Ring

        /// <summary>The blades stand in a ring around Malik and lift whoever is near him outward.</summary>
        private bool GardenRing(PlayerController p)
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
            FacetDef d = FacetRules.Of(CrystalPowerRules.ShardfallGarden, 1);
            _ringHeart = hit.point;
            Vector3 heart = _ringHeart + Vector3.up;
            float turn = MathUtil.YawOf(LookWay(p));
            _bladeAt.Clear();
            for (int i = 0; i < d.Many; i++)
            {
                Vector3 way = FacetRules.RingWay(i, d.Many, turn), floor;
                float far = d.Reach;
                // A wall close by draws the ring in at that side.
                if (Physics.Raycast(heart, way, out hit, far + 0.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) far = hit.distance - 0.4f;
                if (far < 1f || !Floor(_ringHeart + way * far + Vector3.up * 0.7f, 1.8f, out floor)) continue;
                _bladeAt.Add(floor);
            }
            if (_bladeAt.Count < 3)
            {
                _bladeAt.Clear();
                _bladeNext = 0;
                if (Game.Hud != null) Game.Hud.Notify("No room for the garden.", 1.2f);
                return false;
            }
            _cut.Clear();
            _cutThings.Clear();
            _bladeNext = 0;
            _gardenTime = 0f;
            _gardenRing = true;
            _gardenDir = FacetRules.RingWay(0, 1, turn);
            _gardenDamage = CrystalPowerRules.GardenHit(_ranks) * (Power ? 1.35f : 1f) * PowerScale * d.Share;
            Visuals.Glow(WarFamily.Glass, _ringHeart + Vector3.up * 0.3f, 1f, 6f, 0.25f);
            return true;
        }

        /// <summary>Asked before each blade breaks out: the ring turns every blade outward.</summary>
        private void AimBlade(Vector3 at)
        {
            if (!_gardenRing) return;
            Vector3 way = MathUtil.Flat(at - _ringHeart);
            if (way.sqrMagnitude > 0.01f) _gardenDir = way.normalized;
        }

        /// <summary>Whom a blade meets: in the line whoever stands on it, in the ring also those between it and Malik.</summary>
        private List<CharacterBase> OnBlade(Vector3 at)
        {
            if (!_gardenRing) return FoesIn(at + Vector3.up * 0.9f, CrystalPowerRules.GardenHalfWidth);
            return FoesIn(Vector3.Lerp(at, _ringHeart, 0.35f) + Vector3.up * 0.9f, CrystalPowerRules.GardenHalfWidth + 0.5f);
        }

        // ================================================================== Shardfall Garden: Standing Garden

        /// <summary>How long a blade stays after it broke out: a moment, or until the whole standing garden shatters.</summary>
        private float BladeHold(int i, int count)
        {
            if (!_gardenStands) return 0.55f;
            return CrystalPowerRules.BladeTime(count - 1) - CrystalPowerRules.BladeTime(i) + FacetRules.Of(CrystalPowerRules.ShardfallGarden, 2).Seconds;
        }

        /// <summary>The last blade is up. With the facet the garden now stands for a while and cuts whoever touches it.</summary>
        private void StandGarden()
        {
            if (!_gardenStands) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.ShardfallGarden, 2);
            _standAt.Clear();
            _standAt.AddRange(_bladeAt);
            _standLeft = d.Seconds;
            _standTick = d.Beat;
            _standDamage = _gardenDamage;
        }

        private void TickStanding(float dt)
        {
            if (_standLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.ShardfallGarden, 2);
            _standLeft -= dt;
            if (_standLeft <= 0f)
            {
                ShatterGarden(d);
                return;
            }
            _standTick -= dt;
            if (_standTick > 0f) return;
            _standTick = d.Beat;
            bool rang = false;
            List<CharacterBase> foes = AlongGarden(d.Reach);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 blade;
                if (!NearBlade(c, d.Reach * 0.75f, out blade)) continue;
                Vector3 at = c.ChestPosition;
                if (Game.Fx != null) Game.Fx.GlassBurst(at, PowerFx.LightOf(WarFamily.Glass), PowerFx.Calm ? 2 : 4);
                if (!rang) PowerSounds.At(PowerSounds.Clip.NeedleHit, at, 0.4f, 0.8f);
                rang = true;
                Bite(CrystalPowerRules.ShardfallGarden, c, _standDamage * d.Share, at - blade, 0f, false);
            }
            Visuals.Glow(WarFamily.Glass, _standAt[Random.Range(0, _standAt.Count)] + Vector3.up * 1.2f, 0.4f, 1.6f, 0.3f);
        }

        private void ShatterGarden(FacetDef d)
        {
            const float reach = 2.2f;
            bool calm = PowerFx.Calm;
            for (int i = 0; i < _standAt.Count; i++)
            {
                if (Game.Fx != null) Game.Fx.GlassBurst(_standAt[i] + Vector3.up * 0.9f, PowerFx.LightOf(WarFamily.Glass), calm ? 3 : 9);
                if (i % 3 != 0) continue;
                PowerSounds.At(PowerSounds.Clip.Blade, _standAt[i], 0.5f, 1.25f + 0.03f * i);
                Visuals.Glow(WarFamily.Glass, _standAt[i] + Vector3.up, 0.8f, 3.6f, 0.22f);
            }
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.GlassBreak, _standAt[_standAt.Count / 2], 0.8f, 0.8f, 60f);
            if (Game.Cam != null) Game.Cam.Shake(0.12f);
            List<CharacterBase> foes = AlongGarden(reach);
            _standMet.Clear();
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 blade;
                if (!NearBlade(c, reach, out blade) || !First(_standMet, c) || !Reaches(blade + Vector3.up * 1.1f, c)) continue;
                Vector3 away = MathUtil.Flat(c.transform.position - blade);
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                Bite(CrystalPowerRules.ShardfallGarden, c, _standDamage * d.End, away, 6f, true);
                Throw(c, away * 4f + Vector3.up * 3f, 1.4f);
            }
            _standThings.Clear();
            for (int i = 0; i < _standAt.Count; i += 2) HurtThings(_standAt[i] + Vector3.up * 0.8f, reach, _standDamage * d.End * 0.7f, _standThings);
            _standThings.Clear();
            _standMet.Clear();
            _standAt.Clear();
        }

        /// <summary>Every foe near the row of standing blades (a ball around the whole row; NearBlade looks closer).</summary>
        private List<CharacterBase> AlongGarden(float reach)
        {
            Vector3 a = _standAt[0], b = _standAt[_standAt.Count - 1];
            return Crowd((a + b) * 0.5f + Vector3.up * 0.8f, (b - a).magnitude * 0.5f + reach, 16);
        }

        private bool NearBlade(CharacterBase c, float reach, out Vector3 blade)
        {
            Vector3 feet = c.transform.position;
            float most = reach + WidthOf(c), near = most * most;
            blade = feet;
            bool found = false;
            for (int i = 0; i < _standAt.Count; i++)
            {
                Vector3 rel = feet - _standAt[i];
                if (Mathf.Abs(rel.y) > 3f) continue;
                rel.y = 0f;
                if (rel.sqrMagnitude > near) continue;
                near = rel.sqrMagnitude;
                blade = _standAt[i];
                found = true;
            }
            return found;
        }
    }
}
