using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Storm facets. Static Lance: Planted Rod and Through Line. Roc Call: Circling Roc and Talons. Drive Sigil: Storm Wake
    /// and Thunder Prow. Volt Dash: Storm Trail and Leaping Bolt.
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>A way that stays charged after a dash.</summary>
        private sealed class ChargedWay
        {
            public bool Live;
            public int Count;
            public float Left, Tick, Damage;
            public FacetFx.Rope Rope;
            public readonly Vector3[] Points = new Vector3[TrailPoints];
            public readonly List<CharacterBase> Met = new List<CharacterBase>(8);
        }

        private const int TrailPoints = 12, WakeNodes = 12;

        private FacetFx.Piece _rod;
        private Vector3 _rodFoot, _rodTip, _rodAim, _rodWay;
        private bool _rodAimed;
        private float _rodLeft, _rodTick, _rodDamage;
        private readonly List<CharacterBase> _rodMet = new List<CharacterBase>(8);

        private readonly List<CharacterBase> _lined = new List<CharacterBase>(8);
        private readonly RaycastHit[] _lineHits = new RaycastHit[16];

        private float _rocLeft, _rocAngle, _rocDive = -1f, _rocIn, _rocDamage;
        private bool _rocStruck;
        private Vector3 _rocAt, _rocFrom, _rocTo, _rocEnd;
        private CharacterBase _rocPrey, _rocLast;
        private readonly List<CharacterBase> _rocMet = new List<CharacterBase>(8);

        private float _talonTime = -1f, _talonDamage, _talonHigh;
        private bool _talonGripped, _talonLifts, _talonDown;
        private Vector3 _talonFrom, _talonAt, _talonBird;
        private CharacterBase _talonPrey;

        private readonly Vector3[] _wakeAt = new Vector3[WakeNodes], _wakeLine = new Vector3[WakeNodes + 1];
        private readonly float[] _wakeTill = new float[WakeNodes];
        private readonly List<CharacterBase> _wakeMet = new List<CharacterBase>(8);
        private Vehicle _wakeCar;
        private FacetFx.Rope _wakeRope;
        private int _wakeCount;
        private float _wakeTick, _wakeDamage;

        private Vehicle _prowCar;
        private float _prowIn, _prowDamage;
        private readonly HashSet<Rigidbody> _prowPushed = new HashSet<Rigidbody>();

        private readonly ChargedWay[] _charged = { new ChargedWay(), new ChargedWay() };

        private readonly List<Vector3> _leapWay = new List<Vector3>(80), _leapLeg = new List<Vector3>(32);
        private readonly List<CharacterBase> _leapFoes = new List<CharacterBase>(4), _leapBarred = new List<CharacterBase>(8);
        private readonly List<float> _leapAt = new List<float>(4);
        /// <summary>How fast a dash runs: 1 for the usual one, slower when it leaps from foe to foe.</summary>
        private float _dashPace = 1f;

        private void TickStormFacets(PlayerController p, float dt)
        {
            TickRod(dt);
            TickRoc(p, dt);
            TickTalons(dt);
            TickWake(p, dt);
            TickProw(p, dt);
            for (int i = 0; i < _charged.Length; i++) TickCharged(_charged[i], dt);
        }

        private void ForgetStormFacets()
        {
            _rodLeft = _rocLeft = 0f;
            _rocDive = _talonTime = -1f;
            _rocPrey = _rocLast = _talonPrey = null;
            _wakeCar = _prowCar = null;
            _wakeCount = 0;
            _rodMet.Clear();
            _rocMet.Clear();
            _wakeMet.Clear();
            _prowPushed.Clear();
            for (int i = 0; i < _charged.Length; i++) _charged[i].Live = false;
            if (_facetFx == null) return;
            _facetFx.Drop(ref _rod);
            _facetFx.Drop(ref _wakeRope);
            for (int i = 0; i < _charged.Length; i++) _facetFx.Drop(ref _charged[i].Rope);
            _facetFx.HideBird();
        }

        private static void Stall(Vehicle v, float seconds)
        {
            v.EngineRunning = false;
            StalledEngine st = v.gameObject.GetComponent<StalledEngine>();
            if (st == null) st = v.gameObject.AddComponent<StalledEngine>();
            st.Remaining = seconds;
        }

        // ================================================================== Static Lance: Planted Rod

        /// <summary>Asked before the lance flies: the ground under the place where it will end.</summary>
        private void AimRod(PlayerController p)
        {
            Vector3 from = ShotStart(p);
            _rodWay = ShotWay(p, from);
            RaycastHit hit;
            _rodAimed = Physics.Raycast(from + _rodWay * 0.4f, _rodWay, out hit, 120f, Layers.ShootMask, QueryTriggerInteraction.Ignore) && Floor(hit.point - _rodWay * 0.4f, 12f, out _rodAim);
        }

        /// <summary>Where the lance ended it stays in the ground as a rod of storm crystal and strikes whoever is near.</summary>
        private void PlantRod()
        {
            if (!_rodAimed) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.StaticLance, 1);
            Vector3 floor = _rodAim;
            _rodFoot = floor;
            Vector3 lean = (Vector3.up * 3f - MathUtil.Flat(_rodWay)).normalized;
            _rodTip = floor + lean * 2.4f;
            _rodLeft = d.Seconds;
            _rodTick = 0.35f;
            _rodDamage = Strength(CrystalPowerRules.StaticLance) * d.Share;
            _rodMet.Clear();
            if (_rod == null) _rod = Lasting.Take(FacetFx.Look.Splinter, WarFamily.Storm);
            Visuals.Grow(WarFamily.Storm, true, floor - Vector3.up * 0.05f, Quaternion.Euler(0f, Random.value * 360f, 0f), 0.7f, 0.1f, d.Seconds - 0.2f, 0.4f);
        }

        private void TickRod(float dt)
        {
            if (_rodLeft <= 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.StaticLance, 1);
            _rodLeft -= dt;
            if (_rodLeft <= 0f)
            {
                if (Game.Fx != null) Game.Fx.CrystalBurst(_rodFoot + Vector3.up * 1.2f, PowerFx.LightOf(WarFamily.Storm), PowerFx.Calm ? 4 : 10, 2f);
                Lasting.Drop(ref _rod);
                return;
            }
            float grow = Mathf.Clamp01((d.Seconds - _rodLeft) * 9f) * Mathf.Clamp01(_rodLeft * 6f);
            Lasting.Put(_rod, _rodFoot - Vector3.up * 0.1f, Quaternion.LookRotation(_rodTip - _rodFoot), new Vector3(2.4f, 2.4f, 2.6f) * Mathf.Max(0.01f, grow), 0f);
            _rodTick -= dt;
            if (_rodTick > 0f) return;
            _rodTick = d.Beat;
            Visuals.Glow(WarFamily.Storm, _rodTip, 0.4f, 1.4f, 0.25f);
            List<CharacterBase> foes = Crowd(_rodFoot, d.Reach, 6);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!Reaches(_rodTip, c)) continue;
                Vector3 at = c.ChestPosition;
                Visuals.Bolt(_rodTip, at, 0.08f, 0.24f);
                if (Game.Fx != null) Game.Fx.Sparks(at, (at - _rodTip).normalized * 2f, 6);
                PowerSounds.At(PowerSounds.Clip.DashRing, _rodTip, 0.3f, 1.5f);
                Bite(CrystalPowerRules.StaticLance, c, _rodDamage, at - _rodTip, 2f, First(_rodMet, c));
                Jolt(c, 0.25f);
                return;
            }
        }

        // ================================================================== Static Lance: Through Line

        /// <summary>The spear stops only at a wall: every foe on its line is struck, and up to four of their cars stall.</summary>
        private bool ThroughLine(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.StaticLance, 2);
            Vector3 from = ShotStart(p), way = ShotWay(p, from);
            float length = d.Reach;
            RaycastHit wall;
            bool stopped = Physics.Raycast(from, way, out wall, length, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (stopped) length = wall.distance;
            Vector3 to = from + way * length;
            float damage = Strength(CrystalPowerRules.StaticLance) * d.Share;
            PowerFx fx = Visuals;
            _lined.Clear();
            List<CharacterBase> foes = Crowd((from + to) * 0.5f, length * 0.5f + 1f, 40);
            for (int i = 0; i < foes.Count && _lined.Count < d.Many; i++)
            {
                CharacterBase c = foes[i];
                if (c.InVehicle) continue;
                float body = WidthOf(c) + 0.45f;
                if (FacetRules.FromLine(c.ChestPosition, from, to) <= body || FacetRules.FromLine(c.transform.position + Vector3.up * 0.5f, from, to) <= body) _lined.Add(c);
            }
            CharacterBase nearest = null;
            float near = float.MaxValue;
            for (int i = 0; i < _lined.Count; i++)
            {
                CharacterBase c = _lined[i];
                float far = (c.transform.position - from).sqrMagnitude;
                if (far < near) { near = far; nearest = c; }
                Vector3 at = c.ChestPosition;
                fx.Glow(WarFamily.Storm, at, 0.5f, 2.2f, 0.25f);
                if (Game.Fx != null) Game.Fx.CrystalBurst(at, PowerFx.LightOf(WarFamily.Storm), PowerFx.Calm ? 3 : 8, 2.2f);
                Bite(CrystalPowerRules.StaticLance, c, damage, way, 6f, true);
                if (c is Creature) Jolt(c, 0.8f);
                else if (!Heavyweight(c)) c.Knockdown(way * 4f + Vector3.up * 2f, at, 2.5f);
            }
            if (nearest != null) ForkLance(nearest);
            LineThings(p, from, way, length + 0.3f, damage * 1.2f);
            if (stopped && Game.Fx != null) Game.Fx.Sparks(wall.point, wall.normal * 4f, 30);
            Beam(from, to, Spells[CrystalPowerRules.StaticLance].Color);
            fx.Bolt(from, to, 0.2f, 0.3f);
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.Thunder, from + way * Mathf.Min(length, 20f), 0.5f, 1.8f, 120f);
            _lined.Clear();
            return true;
        }

        /// <summary>
        /// Things on the line break. Cars of foes are stalled, and so is the first car when nobody stood on the line: then it
        /// is what the player aimed at, as with the plain lance.
        /// </summary>
        private void LineThings(PlayerController p, Vector3 from, Vector3 way, float length, float damage)
        {
            int n = Physics.SphereCastNonAlloc(from, 0.2f, way, _lineHits, length, Layers.ShootMask, QueryTriggerInteraction.Ignore);
            float first = float.MaxValue;
            Vehicle aimed = null;
            for (int i = 0; i < n && _lined.Count == 0; i++)
            {
                Vehicle v = CarOf(_lineHits[i].collider);
                if (v == null || v == p.CurrentVehicle || _lineHits[i].distance >= first) continue;
                first = _lineHits[i].distance;
                aimed = v;
            }
            _struck.Clear();
            int cars = 0;
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = _lineHits[i];
                _lineHits[i] = default(RaycastHit);
                Vehicle v = CarOf(hit.collider);
                if (v != null)
                {
                    if (v == p.CurrentVehicle || v.IsDestroyed || cars >= 4 || v != aimed && !CanHurt(v.Driver) || !_struck.Add(v)) continue;
                    cars++;
                    v.ApplyDamage(140f, p.gameObject);
                    Stall(v, 8f);
                    Landed(CrystalPowerRules.StaticLance);
                    continue;
                }
                if (hit.collider == null || hit.collider.GetComponentInParent<CharacterBase>() != null) continue;
                IDamageable thing = hit.collider.GetComponentInParent<IDamageable>();
                if (thing == null || thing is Vehicle || thing is CompanionHitReceiver || thing is GadgetShieldFace || !_struck.Add(thing)) continue;
                thing.TakeDamage(DamageInfo.Make(damage, hit.distance > 0f ? hit.point : hit.collider.bounds.center, way, p.gameObject, DamageType.Power));
            }
            _struck.Clear();
        }

        private static Vehicle CarOf(Collider c)
        {
            return c != null && c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Vehicle>() : null;
        }

        // ================================================================== Roc Call: Circling Roc

        /// <summary>The Roc stays for ten seconds: it circles over Malik and dives at one foe after another.</summary>
        private bool CirclingRoc(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.RocCall, 1);
            _rocLeft = d.Seconds;
            _rocDive = -1f;
            _rocIn = 0.45f;
            _rocPrey = _rocLast = null;
            _rocMet.Clear();
            _rocDamage = Strength(CrystalPowerRules.RocCall) * d.Share;
            Vector3 look = LookWay(p);
            _rocAngle = MathUtil.YawOf(-look) * Mathf.Deg2Rad;
            _rocAt = p.transform.position - look * 14f + Vector3.up * (RocHigh(p) + 5f);
            RocComes(p);
            if (Game.Hud != null) Game.Hud.Notify("The Roc circles above you.", 2f);
            return true;
        }

        /// <summary>What every call of the Roc does: it sees for Malik, its wind is heard, and its twin comes along.</summary>
        private void RocComes(PlayerController p)
        {
            RevealTimer = 12f;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.WindLoop, 0.8f, 1.4f);
            StrainHooks.RocCalled(p);
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
        }

        /// <summary>How high the Roc can circle here: eight metres, less under a roof.</summary>
        private static float RocHigh(PlayerController p)
        {
            RaycastHit hit;
            return Physics.Raycast(p.transform.position + Vector3.up * 1.6f, Vector3.up, out hit, 7.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(2.4f, hit.distance + 0.8f) : 8f;
        }

        private void TickRoc(PlayerController p, float dt)
        {
            if (_rocLeft <= 0f) return;
            const float diveSeconds = 0.75f;
            FacetDef d = FacetRules.Of(CrystalPowerRules.RocCall, 1);
            _rocLeft -= dt;
            Vector3 heart = p.transform.position;
            if (_rocDive < 0f)
            {
                if (_rocLeft <= 0f)
                {
                    LeaveRoc(_rocAt);
                    return;
                }
                _rocAngle += dt * 1.8f;
                Vector3 round = new Vector3(Mathf.Sin(_rocAngle), 0f, Mathf.Cos(_rocAngle)), ahead = new Vector3(round.z, 0f, -round.x);
                _rocAt = Vector3.Lerp(_rocAt, heart + round * 5.5f + Vector3.up * RocHigh(p), 1f - Mathf.Exp(-4.5f * dt));
                Lasting.Fly(_rocAt, ahead, 0.4f, 1f);
                _rocIn -= dt;
                if (_rocIn > 0f) return;
                _rocIn = 0.25f;
                CharacterBase prey = RocPrey(heart, d.Reach);
                if (prey == null) return;
                _rocPrey = _rocLast = prey;
                _rocDive = 0f;
                _rocStruck = false;
                _rocFrom = _rocAt;
                _rocTo = prey.ChestPosition + Vector3.up * 0.3f;
                Vector3 past = MathUtil.Flat(_rocTo - _rocFrom);
                _rocEnd = _rocTo + (past.sqrMagnitude > 0.1f ? past.normalized : ahead) * 5f + Vector3.up * RocHigh(p) * 0.8f;
                PowerSounds.At(PowerSounds.Clip.StormFast, _rocAt, 0.5f, 0.8f);
                return;
            }
            // The dive is finished even when its time is up.
            _rocLeft = Mathf.Max(_rocLeft, 0.01f);
            _rocDive += dt / diveSeconds;
            if (!_rocStruck && _rocPrey != null) _rocTo = _rocPrey.ChestPosition + Vector3.up * 0.3f;
            Vector3 next = FacetRules.Dive(_rocFrom, _rocTo, _rocEnd, _rocDive);
            Lasting.Fly(next, next - _rocAt, _rocDive < 0.5f ? 0f : 1f, 1f);
            _rocAt = next;
            if (!_rocStruck && _rocDive >= 0.5f)
            {
                _rocStruck = true;
                Vector3 way = MathUtil.Flat(_rocTo - _rocFrom);
                way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
                Visuals.Glow(WarFamily.Storm, _rocTo, 0.6f, 2.8f, 0.22f);
                if (Game.Fx != null) Game.Fx.CrystalBurst(_rocTo, PowerFx.LightOf(WarFamily.Storm), PowerFx.Calm ? 4 : 12, 2.5f);
                PowerSounds.At(PowerSounds.Clip.DashRing, _rocTo, 0.6f, 1.15f);
                CharacterBase c = _rocPrey;
                if (CanHurt(c))
                {
                    Bite(CrystalPowerRules.RocCall, c, _rocDamage, way + Vector3.down * 0.5f, 5f, First(_rocMet, c));
                    Throw(c, way * 4f + Vector3.up * 2.5f, 1.2f);
                }
            }
            if (_rocDive < 1f) return;
            _rocDive = -1f;
            _rocPrey = null;
            _rocIn = Mathf.Max(0.1f, d.Beat - diveSeconds);
            Vector3 rel = MathUtil.Flat(_rocAt - heart);
            if (rel.sqrMagnitude > 0.1f) _rocAngle = MathUtil.YawOf(rel) * Mathf.Deg2Rad;
        }

        /// <summary>The nearest foe the Roc can see, another one than last time when there is one.</summary>
        private CharacterBase RocPrey(Vector3 heart, float reach)
        {
            List<CharacterBase> foes = Crowd(heart, reach, 8);
            CharacterBase again = null;
            for (int i = 0; i < foes.Count; i++)
            {
                if (foes[i].InVehicle || !Reaches(_rocAt, foes[i])) continue;
                if (foes[i] != _rocLast) return foes[i];
                again = foes[i];
            }
            return again;
        }

        private void LeaveRoc(Vector3 at)
        {
            Lasting.HideBird();
            Visuals.Glow(WarFamily.Storm, at, 3f, 0.5f, 0.35f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(at, PowerFx.LightOf(WarFamily.Storm), PowerFx.Calm ? 5 : 14, 2f);
        }

        // ================================================================== Roc Call: Talons

        /// <summary>The Roc takes the foe under the crosshair (or the nearest one), carries it up and slams it down among the others.</summary>
        private bool Talons(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.RocCall, 2);
            if (_talonTime >= 0f) return false;
            CharacterBase prey = CanHurt(p.AimTarget) && !p.AimTarget.InVehicle ? p.AimTarget : null;
            if (prey == null)
            {
                Vector3 eye = ShotStart(p), way = ShotWay(p, eye);
                float most = -2f;
                List<CharacterBase> foes = FoesIn(p.transform.position, 45f);
                for (int i = 0; i < foes.Count; i++)
                {
                    Vector3 to = foes[i].ChestPosition - eye;
                    // In front of the eye counts more than close by.
                    float score = Vector3.Dot(to.normalized, way) - to.magnitude * 0.012f;
                    if (score <= most || foes[i].InVehicle || !Reaches(eye, foes[i])) continue;
                    most = score;
                    prey = foes[i];
                }
            }
            if (prey == null)
            {
                Say("No hostiles for the Roc to take.");
                return false;
            }
            _talonPrey = prey;
            _talonAt = prey.ChestPosition;
            Vector3 back = MathUtil.Flat(p.transform.position - _talonAt);
            _talonFrom = _talonBird = _talonAt + (back.sqrMagnitude > 0.1f ? back.normalized : -LookWay(p)) * 9f + Vector3.up * 9f;
            _talonTime = 0f;
            _talonGripped = _talonDown = false;
            _talonDamage = Strength(CrystalPowerRules.RocCall);
            RaycastHit roof;
            _talonHigh = Physics.Raycast(_talonAt, Vector3.up, out roof, 7f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0f, roof.distance - 1.6f) : 5.5f;
            _talonLifts = !(prey is Creature) && prey.Rig != null && _talonHigh > 1.5f && Movable(prey);
            RocComes(p);
            return true;
        }

        private void TickTalons(float dt)
        {
            if (_talonTime < 0f) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.RocCall, 2);
            _talonTime += dt;
            if (_talonPrey != null) _talonAt = _talonPrey.ChestPosition;
            float grip = d.Beat, lifted = grip + (_talonLifts ? d.Seconds : 0f);
            Vector3 over = _talonAt + Vector3.up * 0.9f;
            if (_talonTime < grip)
            {
                float k = _talonTime / grip;
                Vector3 next = Vector3.Lerp(_talonFrom, over, k * k);
                Lasting.Fly(next, next - _talonBird, 0f, 1.25f);
                _talonBird = next;
                return;
            }
            if (!_talonGripped)
            {
                _talonGripped = true;
                PowerSounds.At(PowerSounds.Clip.DashRing, over, 0.6f, 1.1f);
                Visuals.Glow(WarFamily.Storm, over, 0.6f, 2.6f, 0.2f);
                if (!CanHurt(_talonPrey)) _talonLifts = false;
                if (_talonLifts)
                {
                    _talonPrey.Knockdown(Vector3.up * 7f, _talonAt, 3f);
                    _talonFrom = _talonAt;
                }
            }
            if (!_talonDown)
            {
                Vector3 floor;
                bool ground = Floor(_talonAt, 9f, out floor);
                bool carried = _talonLifts && _talonPrey != null && _talonPrey.IsRagdolled && _talonPrey.Ragdoll.HipsBody != null;
                if (_talonTime < lifted && carried)
                {
                    // The Roc holds the body by the middle; the rest of it hangs.
                    Vector3 want = _talonFrom + Vector3.up * (_talonHigh * Mathf.Clamp01((_talonTime - grip) / (d.Seconds * 0.8f)));
                    _talonPrey.Ragdoll.HipsBody.linearVelocity = Vector3.ClampMagnitude((want - _talonPrey.Ragdoll.HipsBody.position) * 9f, 13f);
                    Lasting.Fly(over, Vector3.up * 0.4f + MathUtil.Flat(over - _talonBird) * 4f + Vector3.forward * 0.01f, 1.3f, 1.25f);
                    _talonBird = over;
                    return;
                }
                if (carried && _talonTime < lifted + 0.45f && ground && _talonAt.y - floor.y > 1.1f)
                {
                    _talonPrey.Ragdoll.HipsBody.linearVelocity = Vector3.down * 19f;
                    Lasting.Fly(over, Vector3.down, 0f, 1.25f);
                    _talonBird = over;
                    return;
                }
                _talonDown = true;
                // A flyer or a giant is struck where it is, not on the ground far below it.
                Slam(ground && _talonAt.y - floor.y < 3f ? floor : _talonAt - Vector3.up);
                _talonFrom = _talonBird;
                _talonTime = lifted + 1f;
            }
            // It climbs away over the place where it struck.
            float leave = _talonTime - lifted - 1f;
            Vector3 up = _talonFrom + Vector3.up * (13f * leave) + Vector3.forward * (3f * leave);
            Lasting.Fly(up, Vector3.up * 0.6f + Vector3.forward, 1.3f, 1.25f * Mathf.Clamp01(1.6f - leave * 2f));
            _talonBird = up;
            if (leave < 0.75f) return;
            _talonTime = -1f;
            _talonPrey = null;
            Lasting.HideBird();
        }

        private void Slam(Vector3 floor)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.RocCall, 2);
            bool calm = PowerFx.Calm;
            Vector3 heart = floor + Vector3.up;
            int around = calm ? 4 : 7;
            for (int i = 0; i < around; i++)
            {
                Vector3 way = FacetRules.RingWay(i, around, 20f), at;
                if (Floor(heart + way * 1.7f, 2.5f, out at)) Visuals.Grow(WarFamily.Storm, false, at - Vector3.up * 0.06f, Quaternion.LookRotation(way) * Quaternion.Euler(30f, 0f, 0f), Random.Range(1f, 1.7f), 0.05f, 0.3f, 0.35f);
                Visuals.Bolt(heart, floor + way * (d.Reach * Random.Range(0.6f, 1f)) + Vector3.up * 0.1f, 0.08f, 0.3f);
            }
            Visuals.Glow(WarFamily.Storm, heart, 1f, d.Reach * 1.5f, 0.28f);
            PowerSounds.At(PowerSounds.Clip.CinderHit, floor, 0.8f, 1.2f);
            if (Game.Fx != null)
            {
                Game.Fx.TravelLanding(floor, calm ? 0.4f : 0.8f);
                Game.Fx.Flash(heart, PowerFx.LightOf(WarFamily.Storm), calm ? 3f : 7f, d.Reach * 2.4f, 0.28f);
            }
            if (Game.Cam != null) Game.Cam.Shake(0.4f * (1f - Mathf.Clamp01(Vector3.Distance(Game.PlayerPosition, floor) / 40f)));
            Pad.Rumble(0.6f, 0.4f, 0.2f);
            CharacterBase prey = CanHurt(_talonPrey) ? _talonPrey : null;
            if (prey != null)
            {
                Bite(CrystalPowerRules.RocCall, prey, _talonDamage * d.End, Vector3.down, 6f, true);
                if (prey is Creature) Jolt(prey, 1.2f);
            }
            List<CharacterBase> foes = Crowd(heart, d.Reach, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (c == prey || !Reaches(heart, c)) continue;
                Vector3 away = MathUtil.Flat(c.transform.position - floor);
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                Bite(CrystalPowerRules.RocCall, c, _talonDamage * d.Share, away, 6f, true);
                Throw(c, away * 6f + Vector3.up * 3f, 1.5f);
            }
        }

        // ================================================================== Drive Sigil: Storm Wake

        private void StormWake(PlayerController p)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.DriveSigil, 1);
            _wakeCar = p.CurrentVehicle;
            _wakeDamage = Strength(CrystalPowerRules.DriveSigil) * d.Share;
            _wakeMet.Clear();
            if (_wakeRope == null) _wakeRope = Lasting.Take(WarFamily.Storm, 0.22f, 0.4f);
        }

        /// <summary>Lays lightning on the road behind the car while the sigil works; what was laid stays a little longer.</summary>
        private void TickWake(PlayerController p, float dt)
        {
            if (_wakeCar == null && _wakeCount == 0)
            {
                if (_wakeRope != null) Lasting.Drop(ref _wakeRope);
                return;
            }
            FacetDef d = FacetRules.Of(CrystalPowerRules.DriveSigil, 1);
            if (_wakeCar != null && (p.CurrentVehicle != _wakeCar || _wakeCar.BoostTimer <= 0f || _wakeCar.IsDestroyed)) _wakeCar = null;
            float now = Time.time;
            int old = 0;
            while (old < _wakeCount && _wakeTill[old] <= now) old++;
            if (old > 0) DropWake(old);
            Vector3 rear = Vector3.zero;
            bool laid = false;
            if (_wakeCar != null)
            {
                rear = _wakeCar.transform.position - _wakeCar.transform.forward * (_wakeCar.Def.Length * 0.5f);
                laid = Floor(rear + Vector3.up * 0.5f, 6f, out rear);
                // The faster the car, the further apart, so twelve pieces always last for the whole time.
                float gap = Mathf.Max(2.5f, _wakeCar.Speed * d.Seconds / (WakeNodes - 1));
                if (laid && (_wakeCount == 0 || (rear - _wakeAt[_wakeCount - 1]).sqrMagnitude >= gap * gap))
                {
                    if (_wakeCount == WakeNodes) DropWake(1);
                    _wakeAt[_wakeCount] = rear;
                    _wakeTill[_wakeCount++] = now + d.Seconds;
                    if (Game.Fx != null && !PowerFx.Calm) Game.Fx.Sparks(rear + Vector3.up * 0.2f, Vector3.up * 2f, 4);
                }
            }
            int n = 0;
            for (; n < _wakeCount; n++) _wakeLine[n] = _wakeAt[n];
            if (laid) _wakeLine[n++] = rear;
            // With fewer than two points (the car is in the air) the rope is not seen.
            Lasting.Lay(_wakeRope, _wakeLine, n, 0.25f);
            _wakeTick -= dt;
            if (_wakeTick > 0f) return;
            _wakeTick = d.Beat;
            StrikeLine(_wakeLine, n, d.Reach, _wakeDamage, CrystalPowerRules.DriveSigil, _wakeMet, 0.4f);
        }

        private void DropWake(int count)
        {
            _wakeCount -= count;
            for (int i = 0; i < _wakeCount; i++)
            {
                _wakeAt[i] = _wakeAt[i + count];
                _wakeTill[i] = _wakeTill[i + count];
            }
        }

        /// <summary>Strikes every foe that stands on a charged way. Foes at the wheel take it through their car, which stalls once.</summary>
        private void StrikeLine(Vector3[] line, int count, float halfWidth, float damage, int power, List<CharacterBase> met, float jolt)
        {
            if (count < 2) return;
            Vector3 low = line[0], high = line[0];
            for (int i = 1; i < count; i++)
            {
                low = Vector3.Min(low, line[i]);
                high = Vector3.Max(high, line[i]);
            }
            List<CharacterBase> foes = Crowd((low + high) * 0.5f, (high - low).magnitude * 0.5f + halfWidth, 12);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 feet = c.transform.position, at = feet;
                float near = float.MaxValue;
                for (int k = 0; k + 1 < count; k++)
                {
                    float d = FacetRules.FromLine(feet, line[k], line[k + 1]);
                    if (d >= near) continue;
                    near = d;
                    at = line[k];
                }
                if (near > halfWidth + WidthOf(c)) continue;
                bool first = First(met, c);
                Visuals.Bolt(at + Vector3.up * 0.2f, c.ChestPosition, 0.07f, 0.22f);
                if (c.InVehicle)
                {
                    Landed(power);
                    if (Game.Player != null) c.CurrentVehicle.ApplyDamage(damage * 2f, Game.Player.gameObject);
                    if (first) Stall(c.CurrentVehicle, 2f);
                    continue;
                }
                Bite(power, c, damage, Vector3.up, 2f, first);
                if (first || jolt > 0.35f) Jolt(c, jolt);
            }
        }

        // ================================================================== Drive Sigil: Thunder Prow

        private void ThunderProw(PlayerController p)
        {
            _prowCar = p.CurrentVehicle;
            _prowDamage = Strength(CrystalPowerRules.DriveSigil) * FacetRules.Of(CrystalPowerRules.DriveSigil, 2).Share;
            _prowIn = 0.15f;
        }

        /// <summary>While the sigil works, thunder goes out ahead of the car again and again and clears the way.</summary>
        private void TickProw(PlayerController p, float dt)
        {
            if (_prowCar == null) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.DriveSigil, 2);
            if (p.CurrentVehicle != _prowCar || _prowCar.BoostTimer <= 0f || _prowCar.IsDestroyed)
            {
                _prowCar = null;
                _prowPushed.Clear();
                return;
            }
            _prowIn -= dt;
            if (_prowIn > 0f) return;
            _prowIn = d.Beat;
            Transform car = _prowCar.transform;
            Vector3 way = MathUtil.Flat(car.forward);
            if (way.sqrMagnitude < 0.01f) return;
            way.Normalize();
            Vector3 side = MathUtil.RightOf(way), nose = car.position + way * (_prowCar.Def.Length * 0.5f + 0.2f) + Vector3.up * 0.7f;
            // The faster the car, the further ahead it clears.
            float reach = Mathf.Max(d.Reach, _prowCar.Speed * 0.6f);
            int bolts = PowerFx.Calm ? 3 : 6;
            for (int i = 0; i < bolts; i++)
            {
                Vector3 to = nose + CrystalPowerRules.Fan(way, i, bolts, 34f) * (reach * Random.Range(0.75f, 1f));
                Visuals.Bolt(nose, to, 0.1f, 0.26f);
            }
            Visuals.Glow(WarFamily.Storm, nose + way * 1.5f, 0.8f, 5f, 0.25f);
            if (Game.Fx != null) Game.Fx.Flash(nose + way * 2f, PowerFx.LightOf(WarFamily.Storm), PowerFx.Calm ? 2f : 4.5f, reach, 0.2f);
            PowerSounds.At(PowerSounds.Clip.DashRing, nose, 0.7f, 0.75f);
            Pad.Rumble(0.4f, 0.3f, 0.1f);
            Vector3 middle = nose + way * (reach * 0.5f);
            List<CharacterBase> foes = Crowd(middle, reach * 0.5f + d.Seconds, d.Many);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 rel = c.transform.position - nose;
                if (!CrystalPowerRules.InLane(rel, way, reach, d.Seconds, WidthOf(c), 4f, 4f) || !Reaches(nose, c)) continue;
                float left = Vector3.Dot(rel, side) < 0f ? -1f : 1f;
                if (c.InVehicle)
                {
                    Landed(CrystalPowerRules.DriveSigil);
                    c.CurrentVehicle.ApplyDamage(_prowDamage * 2f, p.gameObject);
                    continue;
                }
                Bite(CrystalPowerRules.DriveSigil, c, _prowDamage, way, 6f, true);
                Throw(c, side * (left * 6f) + way * 3f + Vector3.up * 4f, 1.6f);
            }
            PushAside(middle, way, side, nose, reach, d.Seconds);
        }

        /// <summary>Loose things, empty cars and the cars of foes are pushed out of the way. A car with anyone else in it is left alone.</summary>
        private void PushAside(Vector3 middle, Vector3 way, Vector3 side, Vector3 nose, float reach, float halfWidth)
        {
            _prowPushed.Clear();
            int n = Physics.OverlapSphereNonAlloc(middle, reach * 0.5f + 2f, _around, (1 << Layers.Vehicles) | (1 << Layers.VehicleShell) | (1 << Layers.Debris), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Rigidbody rb = _around[i] != null ? _around[i].attachedRigidbody : null;
                _around[i] = null;
                if (rb == null || rb.isKinematic || rb == _prowCar.Body || !_prowPushed.Add(rb)) continue;
                Vehicle v = rb.GetComponent<Vehicle>();
                if (v != null && Carries(v)) continue;
                Vector3 rel = rb.worldCenterOfMass - nose;
                if (!CrystalPowerRules.InLane(rel, way, reach, halfWidth, 1f, 4f, 4f)) continue;
                float left = Vector3.Dot(rel, side) < 0f ? -1f : 1f;
                rb.AddForce(side * (left * 5f) + way * 3f + Vector3.up * 1.6f, ForceMode.VelocityChange);
            }
            _prowPushed.Clear();
        }

        /// <summary>True when somebody who is no foe sits in a car.</summary>
        private static bool Carries(Vehicle v)
        {
            for (int i = 0; v.Occupants != null && i < v.Occupants.Length; i++) if (v.Occupants[i] != null && !CanHurt(v.Occupants[i])) return true;
            return false;
        }

        // ================================================================== Volt Dash: Storm Trail

        /// <summary>The way of the dash that just began stays charged. Two of them at most, for the double step.</summary>
        private void StormTrail()
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.VoltDash, 1);
            ChargedWay w = _charged[0].Live && !_charged[1].Live || _charged[0].Live && _charged[1].Left < _charged[0].Left ? _charged[1] : _charged[0];
            w.Count = Mathf.Clamp(Mathf.CeilToInt(_dashLength / 1.2f) + 1, 2, TrailPoints);
            for (int i = 0; i < w.Count; i++) w.Points[i] = AlongPath(_dashPath, _dashLength * i / (w.Count - 1f));
            w.Live = true;
            w.Left = d.Seconds;
            w.Tick = 0.3f;
            w.Damage = Strength(CrystalPowerRules.VoltDash) * d.Share;
            w.Met.Clear();
            if (w.Rope == null) w.Rope = Lasting.Take(WarFamily.Storm, 0.15f, 0.3f);
            Lasting.Lay(w.Rope, w.Points, w.Count, 0.35f);
        }

        private void TickCharged(ChargedWay w, float dt)
        {
            if (!w.Live) return;
            FacetDef d = FacetRules.Of(CrystalPowerRules.VoltDash, 1);
            w.Left -= dt;
            if (w.Left <= 0f)
            {
                w.Live = false;
                Lasting.Drop(ref w.Rope);
                return;
            }
            w.Tick -= dt;
            if (w.Tick > 0f) return;
            w.Tick = d.Beat;
            if (Game.Fx != null) Game.Fx.Sparks(w.Points[Random.Range(0, w.Count)] + Vector3.up * 0.3f, Vector3.up * 2f, PowerFx.Calm ? 2 : 5);
            StrikeLine(w.Points, w.Count, d.Reach, w.Damage, CrystalPowerRules.VoltDash, w.Met, 0.3f);
        }

        // ================================================================== Volt Dash: Leaping Bolt

        /// <summary>
        /// Asked by the dash once its way is measured: instead of a straight line it leaps to the nearest foe ahead and from
        /// there on to others, and ends just past the last. With nobody to leap to, the straight dash stays as it is.
        /// </summary>
        private void LeapPath(PlayerController p, Vector3 dir)
        {
            FacetDef d = FacetRules.Of(CrystalPowerRules.VoltDash, 2);
            bool ground = p.IsGroundedPublic;
            Vector3 at = p.transform.position, last = dir;
            _leapWay.Clear();
            _leapWay.Add(at);
            _leapFoes.Clear();
            _leapBarred.Clear();
            _leapAt.Clear();
            for (int tries = 0; tries < 8 && _leapFoes.Count < d.Many; tries++)
            {
                CharacterBase next = NextLeap(at, dir, _leapFoes.Count == 0 ? d.Reach : 9f, _leapFoes.Count == 0);
                if (next == null) break;
                Vector3 way = MathUtil.Flat(next.transform.position - at);
                float far = way.magnitude;
                if (far > 0.4f)
                {
                    float got = TracePath(_leapLeg, at, way / far, far, ground, false);
                    if (got < far - 1f - WidthOf(next))
                    {
                        // Something stands in the way of this one.
                        _leapBarred.Add(next);
                        continue;
                    }
                    for (int i = 1; i < _leapLeg.Count; i++) _leapWay.Add(_leapLeg[i]);
                    last = way / far;
                }
                Vector3 there = _leapWay[_leapWay.Count - 1];
                Visuals.Bolt(at + Vector3.up * 1.1f, there + Vector3.up * 1.1f, 0.14f, 0.32f);
                at = there;
                _leapFoes.Add(next);
                _leapAt.Add((_leapWay.Count - 1) * PathStep);
            }
            if (_leapFoes.Count == 0) return;
            // A step past the last one, so he does not end up inside it.
            TracePath(_leapLeg, at, last, WidthOf(_leapFoes[_leapFoes.Count - 1]) + 1.1f, ground, false);
            for (int i = 1; i < _leapLeg.Count; i++) _leapWay.Add(_leapLeg[i]);
            if (_leapWay.Count < 2) return;
            _dashPath.Clear();
            _dashPath.AddRange(_leapWay);
            _dashLength = (_dashPath.Count - 1) * PathStep;
            _dashDir = last;
            _dashFoes.Clear();
            _dashFoes.AddRange(_leapFoes);
            _dashAt.Clear();
            _dashAt.AddRange(_leapAt);
            _dashPace = CrystalPowerRules.DashSeconds / Mathf.Lerp(CrystalPowerRules.DashSeconds, d.Seconds, _leapFoes.Count / (float)d.Many);
            _leapFoes.Clear();
            _leapBarred.Clear();
        }

        /// <summary>The next foe to leap to: near, on about the same height, the first one roughly ahead.</summary>
        private CharacterBase NextLeap(Vector3 at, Vector3 dir, float reach, bool ahead)
        {
            CharacterBase best = null;
            float least = float.MaxValue;
            List<CharacterBase> foes = FoesIn(at, reach);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (c.InVehicle || _leapFoes.Contains(c) || _leapBarred.Contains(c)) continue;
                Vector3 to = c.transform.position - at;
                if (Mathf.Abs(to.y) > 3f) continue;
                to.y = 0f;
                float score = to.magnitude;
                if (ahead)
                {
                    float dot = score > 0.1f ? Vector3.Dot(to / score, dir) : 1f;
                    if (dot < 0.25f) continue;
                    score *= 2f - dot;
                }
                if (score >= least) continue;
                least = score;
                best = c;
            }
            return best;
        }
    }
}
