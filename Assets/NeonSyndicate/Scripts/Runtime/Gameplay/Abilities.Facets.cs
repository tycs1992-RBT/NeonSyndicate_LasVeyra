using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The facets of the crystal powers: each power may wear one of two that change how it works (FacetRules has the names and
    /// numbers, PowerFacets which one is worn). This part decides who handles a cast, counts the casts that hit or helped, and
    /// holds what all facets share: hits, throws, drags and the lasting visuals. The facets themselves are sorted by family in
    /// Abilities.Facets.Ember, .Storm, .Void and .Glass. A power without a facet runs exactly the code it always ran.
    /// Bosses, great beasts and champions take the damage and the mark but are never thrown, dragged or stopped, and nobody
    /// but foes is ever touched (CanHurt).
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>A body that is moved along the ground for a moment; walls stop it.</summary>
        private struct Slide
        {
            public CharacterBase Who;
            public Vector3 Way;
            public float Left, Speed;
        }

        private readonly Slide[] _slides = new Slide[16];
        private readonly List<CharacterBase> _crowd = new List<CharacterBase>(16);
        private readonly float[] _castAt = new float[CrystalPowerRules.Count];
        private FacetFx _facetFx;
        private Vector3 _castFrom;
        private int _facet, _notCounted, _notCountedBefore, _pressHints;
        private float _castAtBefore;
        private bool _helps;

        /// <summary>The lasting visuals of the facets, made when they are first needed.</summary>
        private FacetFx Lasting
        {
            get
            {
                if (_facetFx == null) _facetFx = FacetFx.Create(transform, Visuals);
                return _facetFx;
            }
        }

        // ================================================================== the way of a cast

        /// <summary>A second press that belongs to a facet and costs nothing: back through the Night Door, or the ward broken early.</summary>
        private bool FacetAgain(int index, PlayerController p)
        {
            if (index == CrystalPowerRules.MirageStep) return BackThroughDoor(p);
            return index == CrystalPowerRules.QuartzWard && BreakWardEarly();
        }

        /// <summary>
        /// Asked at the start of every cast. True when the facet casts the power in its own way (ok says whether it worked);
        /// false when the usual cast runs, with or without something the facet adds to it.
        /// </summary>
        private bool FacetCast(int index, PlayerController p, out bool ok)
        {
            ok = false;
            _facet = PowerFacets.Of(index);
            _helps = HelpsNow(index, p);
            _notCountedBefore = _notCounted;
            _castAtBefore = _castAt[index];
            _notCounted |= 1 << index;
            _castAt[index] = Time.time;
            _castFrom = p.transform.position;
            _dashPace = 1f;
            if (index == CrystalPowerRules.ShardfallGarden) _gardenRing = _gardenStands = false;
            if (_facet == 0) return false;
            bool first = _facet == 1;
            switch (index)
            {
                case CrystalPowerRules.EmberChain: ok = first ? RingLash(p) : SlowFuse(p); return true;
                case CrystalPowerRules.QuartzWard:
                    if (!first || p.InVehicle) return false;
                    ok = StandingShell(p);
                    return true;
                case CrystalPowerRules.MirageStep:
                    if (first && !p.InVehicle) CatchWake(p);
                    return false;
                case CrystalPowerRules.StaticLance:
                    if (first)
                    {
                        // Before the lance: the foe it throws down would not be in the way any more.
                        AimRod(p);
                        return false;
                    }
                    ok = ThroughLine(p);
                    return true;
                case CrystalPowerRules.GravityWell: ok = first ? SlowSinkhole(p) : RollingWell(p); return true;
                case CrystalPowerRules.CanalMend:
                    if (first && p.InVehicle) return false;
                    ok = first ? HealingPool(p) : BreakingWave(p);
                    return true;
                case CrystalPowerRules.RocCall: ok = first ? CirclingRoc(p) : Talons(p); return true;
                case CrystalPowerRules.GhostFrequency:
                    if (!first || p.InVehicle) return false;
                    ok = HushField(p);
                    return true;
                case CrystalPowerRules.Sunbolt:
                    if (!first) return false;
                    ok = ThreeSuns(p);
                    return true;
                case CrystalPowerRules.Cinderfall: ok = first ? CinderRain(p) : DrawingStar(p); return true;
                case CrystalPowerRules.NullDart: ok = first ? DarkMoons(p) : NullSeed(p); return true;
                case CrystalPowerRules.GlassNeedles:
                    if (first) return false;
                    ok = FullCircle(p);
                    return true;
                case CrystalPowerRules.ShardfallGarden:
                    _gardenStands = !first;
                    if (!first) return false;
                    ok = GardenRing(p);
                    return true;
                // Glass Sight, Drive Sigil, Volt Dash and the gaze keep their own cast; the facet adds to it.
                default: return false;
            }
        }

        /// <summary>Asked when a cast did not work: a late hit of the cast before it must not count for this one.</summary>
        private void FacetFailed(int index)
        {
            _facet = 0;
            _notCounted = _notCountedBefore;
            _castAt[index] = _castAtBefore;
        }

        /// <summary>Asked after a cast that worked, while its family's skill still counts.</summary>
        private void FacetAfter(int index, PlayerController p)
        {
            if (_helps) Landed(index);
            bool first = _facet == 1;
            if (_facet != 0)
            {
                switch (index)
                {
                    case CrystalPowerRules.QuartzWard: if (!first) ArmShellbreak(p); break;
                    case CrystalPowerRules.MirageStep: if (first) DragWake(p); else NightDoor(p); break;
                    case CrystalPowerRules.StaticLance: if (first) PlantRod(); break;
                    case CrystalPowerRules.GlassSight: if (first) GlassMotes(p); else StillGlass(p); break;
                    case CrystalPowerRules.GhostFrequency: if (!first) ColdPassing(p); break;
                    case CrystalPowerRules.DriveSigil: if (first) StormWake(p); else ThunderProw(p); break;
                    case CrystalPowerRules.VoltDash: if (first) StormTrail(); break;
                }
            }
            _facet = 0;
        }

        /// <summary>Everything the facets keep going, once per frame.</summary>
        private void TickFacets(PlayerController p, float dt)
        {
            if (p.IsDead)
            {
                ForgetFacets();
                return;
            }
            TickSlides(dt);
            TickEmberFacets(p, dt);
            TickStormFacets(p, dt);
            TickVoidFacets(p, dt);
            TickGlassFacets(p, dt);
        }

        /// <summary>Stops every running facet at once: Malik fell, or the title screen is back.</summary>
        private void ForgetFacets()
        {
            _facet = _notCounted = 0;
            for (int i = 0; i < _slides.Length; i++) _slides[i].Who = null;
            _crowd.Clear();
            ForgetEmberFacets();
            ForgetStormFacets();
            ForgetVoidFacets();
            ForgetGlassFacets();
        }

        // ================================================================== counting

        /// <summary>A cast of a power hit someone or helped. Only the first time counts for each cast (facets open by use).</summary>
        public void Landed(int power)
        {
            if (power < 0 || power >= CrystalPowerRules.Count || (_notCounted & (1 << power)) == 0) return;
            _notCounted &= ~(1 << power);
            PowerFacets.Used(power, true);
        }

        /// <summary>True when a power that hits nobody by itself is of use right now. The others count when they hit.</summary>
        private bool HelpsNow(int index, PlayerController p)
        {
            switch (index)
            {
                case CrystalPowerRules.EmberChain:
                case CrystalPowerRules.DriveSigil: return true;
                case CrystalPowerRules.QuartzWard:
                case CrystalPowerRules.MirageStep:
                case CrystalPowerRules.GhostFrequency: return CombatDirector.InCombat || FoesIn(p.transform.position, 30f).Count > 0;
                case CrystalPowerRules.GlassSight: return FoesIn(p.transform.position, ResonanceRules.GlassSightRange).Count > 0;
                case CrystalPowerRules.RocCall: return FoesIn(p.transform.position, 45f).Count > 0;
                case CrystalPowerRules.CanalMend: return p.Health.Health < p.Health.MaxHealth - 1f;
                default: return false;
            }
        }

        /// <summary>A short hint for a facet with a second press, only the first few times.</summary>
        private void HintAgain(string text)
        {
            if (_pressHints >= 4 || Game.Hud == null) return;
            _pressHints++;
            Game.Hud.Notify(text, 2f);
        }

        private static void Say(string text)
        {
            if (Game.Hud != null) Game.Hud.Notify(text, 1.4f);
        }

        // ================================================================== hits, throws and drags

        /// <summary>What a whole share of a power is worth now, with the law, skills and gear. Only right while the power is cast.</summary>
        private float Strength(int power)
        {
            return FacetRules.Worth(power, Power) * PowerScale;
        }

        /// <summary>One hit of a facet. A marking hit leaves (or sets off) the mark of the family and shows on the crosshair.</summary>
        private void Bite(int power, CharacterBase c, float amount, Vector3 way, float force, bool marks)
        {
            if (c == null || c.IsDead) return;
            Landed(power);
            DamageType type = CrystalPowerRules.FamilyOf(power) == WarFamily.Ember ? DamageType.Fire : DamageType.Power;
            if (amount > 0f) Hurt(c, amount, c.ChestPosition, way, type, force, -1);
            if (marks && !c.IsDead) LeaveMark(power, c);
            if (Game.Hud != null && (marks || c.IsDead)) Game.Hud.HitMarker(c.IsDead);
        }

        /// <summary>
        /// The mark of the family, or the setting off of another family's mark. What a facet does late never sets off the mark
        /// that the same cast left before.
        /// </summary>
        private void LeaveMark(int power, CharacterBase c)
        {
            string spell = Spells[FacetRules.MarksLike(power)].Id;
            if (Time.time - _castAt[power] > 1.5f && ResonanceSystem.StateOf(c) == ResonanceRules.StateForSpell(spell)) return;
            ResonanceSystem.PrimeSpell(c, spell);
        }

        /// <summary>True the first time a foe is met by one effect, so a lasting facet marks each foe only once.</summary>
        private static bool First(List<CharacterBase> met, CharacterBase c)
        {
            if (met.Contains(c)) return false;
            met.Add(c);
            return true;
        }

        /// <summary>The nearest foes around a point, nearest first, in a list of its own (they may be hurt while walking through it).</summary>
        private List<CharacterBase> Crowd(Vector3 centre, float radius, int most)
        {
            List<CharacterBase> foes = FoesIn(centre, radius);
            _crowd.Clear();
            while (_crowd.Count < most && foes.Count > 0)
            {
                int best = 0;
                float near = float.MaxValue;
                for (int i = 0; i < foes.Count; i++)
                {
                    float d = (foes[i].transform.position - centre).sqrMagnitude;
                    if (d >= near) continue;
                    near = d;
                    best = i;
                }
                _crowd.Add(foes[best]);
                foes[best] = foes[foes.Count - 1];
                foes.RemoveAt(foes.Count - 1);
            }
            return _crowd;
        }

        /// <summary>True for a normal foe on its feet, the only kind that is ever dragged.</summary>
        private static bool Movable(CharacterBase c)
        {
            return c != null && !c.IsDead && !c.InVehicle && !c.IsRagdolled && !Heavyweight(c);
        }

        /// <summary>Throws a normal foe: people fly and fall, creatures are pushed back and reel. The heavy ones stand.</summary>
        private void Throw(CharacterBase c, Vector3 push, float seconds)
        {
            if (c == null || c.IsDead || c.InVehicle || Heavyweight(c)) return;
            if (!(c is Creature))
            {
                c.Knockdown(push, c.ChestPosition, seconds);
                return;
            }
            Jolt(c, Mathf.Min(seconds, 1.1f));
            Vector3 flat = MathUtil.Flat(push);
            float far = Mathf.Min(4f, flat.magnitude * 0.45f);
            if (far > 0.3f) SlideBody(c, flat, far, 0.3f);
        }

        /// <summary>Moves a normal foe along the ground over a short time.</summary>
        private void SlideBody(CharacterBase c, Vector3 way, float metres, float seconds)
        {
            way.y = 0f;
            if (metres < 0.1f || way.sqrMagnitude < 0.0001f || !Movable(c)) return;
            int free = -1;
            for (int i = 0; i < _slides.Length; i++)
            {
                if (_slides[i].Who == c) { free = i; break; }
                if (_slides[i].Who == null && free < 0) free = i;
            }
            if (free < 0) return;
            _slides[free] = new Slide { Who = c, Way = way.normalized, Left = metres, Speed = metres / Mathf.Max(0.05f, seconds) };
        }

        private void TickSlides(float dt)
        {
            for (int i = 0; i < _slides.Length; i++)
            {
                if (_slides[i].Who == null) continue;
                float step = Mathf.Min(_slides[i].Left, _slides[i].Speed * dt);
                bool on = step <= 0f || Shift(_slides[i].Who, _slides[i].Way, step);
                _slides[i].Left -= step;
                if (!on || _slides[i].Left <= 0.01f) _slides[i].Who = null;
            }
        }

        /// <summary>Moves a normal foe a small step toward a point on the ground. Used every frame by everything that drags.</summary>
        private static void DragTo(CharacterBase c, Vector3 to, float metres)
        {
            if (metres <= 0f || !Movable(c)) return;
            Vector3 way = MathUtil.Flat(to - c.transform.position);
            float far = way.magnitude;
            if (far > 0.05f) Shift(c, way / far, Mathf.Min(metres, far));
        }

        /// <summary>One step of a body along the ground. False when a wall or its own state stops it.</summary>
        private static bool Shift(CharacterBase c, Vector3 way, float step)
        {
            if (!Movable(c)) return false;
            Vector3 feet = c.transform.position;
            RaycastHit hit;
            if (Physics.SphereCast(feet + Vector3.up, 0.3f, way, out hit, step + 0.15f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            Vector3 next = feet + way * step;
            // Whoever walks stays on the ground, also up a slope; whoever flies stays in the air.
            if (Physics.Raycast(next + Vector3.up, Vector3.down, out hit, 1.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                float rise = hit.point.y - feet.y;
                if (rise > 0.4f) return false;
                if (rise > -0.35f) next.y = hit.point.y + 0.02f;
            }
            c.transform.position = next;
            return true;
        }

        // ================================================================== places

        /// <summary>The ground under a point (from a little above it), or false when there is none within some metres.</summary>
        private static bool Floor(Vector3 at, float down, out Vector3 floor)
        {
            RaycastHit hit;
            bool found = Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out hit, down + 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            floor = found ? hit.point : at;
            return found;
        }

        /// <summary>Where Malik aims, no further away than a range.</summary>
        private static Vector3 AimWithin(PlayerController p, float range)
        {
            Vector3 way = p.AimPoint - p.transform.position;
            return p.transform.position + Vector3.ClampMagnitude(way, range);
        }

        /// <summary>The level direction Malik looks.</summary>
        private static Vector3 LookWay(PlayerController p)
        {
            Vector3 way = Game.Cam != null ? Game.Cam.FlatForward : MathUtil.Flat(p.transform.forward);
            return way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
        }

        /// <summary>A facet stone was found here: crystals of the family of the power break out of the ground for a moment.</summary>
        public void ShowStone(Vector3 at, WarFamily f)
        {
            PowerFx fx = Visuals;
            Vector3 floor;
            Floor(at, 4f, out floor);
            fx.Grow(f, true, floor - Vector3.up * 0.05f, Quaternion.Euler(0f, Random.value * 360f, 0f), 1.1f, 0.15f, 1.4f, 0.6f);
            fx.Glow(f, floor + Vector3.up * 0.8f, 0.6f, 3.4f, 0.8f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(floor + Vector3.up * 0.8f, PowerFx.LightOf(f), PowerFx.Calm ? 5 : 14, 2f);
        }
    }
}
