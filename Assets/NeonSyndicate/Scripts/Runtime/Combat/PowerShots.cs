using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One flying shard of a power, as the code that deals the damage sees it.</summary>
    public sealed class PowerShot
    {
        /// <summary>The power it belongs to (its place in Abilities.Spells).</summary>
        public int Power;
        /// <summary>A number shared by all shards of one cast.</summary>
        public int Cast;
        /// <summary>The last shard of a cast.</summary>
        public bool Last;
        public float Damage, Travelled;
        public Vector3 At, Direction;

        internal bool Live, Pierces;
        internal float Speed, Range;
        internal CharacterBase Aim;
        internal int Passed;
        internal readonly CharacterBase[] Through = new CharacterBase[8];
        internal GameObject Body;
        internal MeshFilter Filter;
        internal MeshRenderer Skin;
        internal Transform Halo;
        internal MeshRenderer HaloSkin;
        internal LineRenderer Tail;
    }

    /// <summary>
    /// The flying shards of Null Dart and Glass Needles: a fixed pool, swept every frame so nothing is skipped at speed.
    /// They hit foes, things that can break and hostile cars, stop at walls, and pass by everybody else, the pet and
    /// Malik's own shield. What a hit does is up to Abilities (ShotHit).
    /// </summary>
    public sealed class PowerShots : MonoBehaviour
    {
        private const int Most = 24;
        private const float DartWidth = 0.14f, NeedleWidth = 0.08f;

        private readonly PowerShot[] _shots = new PowerShot[Most];
        private readonly RaycastHit[] _hits = new RaycastHit[24];
        private Abilities _owner;
        private PowerFx _fx;

        /// <summary>Makes the pool under the powers.</summary>
        public static PowerShots Create(Abilities owner, PowerFx fx)
        {
            GameObject go = new GameObject("Crystal power shots");
            go.transform.SetParent(owner.transform, false);
            PowerShots s = go.AddComponent<PowerShots>();
            s._owner = owner;
            s._fx = fx;
            for (int i = 0; i < Most; i++) s._shots[i] = s.Make();
            return s;
        }

        private PowerShot Make()
        {
            PowerShot s = new PowerShot { Body = Shapes.MeshObject("Power shard", Shapes.SphereMesh, new Material[1], transform, false) };
            s.Filter = s.Body.GetComponent<MeshFilter>();
            s.Skin = s.Body.GetComponent<MeshRenderer>();
            GameObject halo = Shapes.MeshObject("Power shard glow", Shapes.QuadMesh, new Material[1], transform, false);
            s.Halo = halo.transform;
            s.HaloSkin = halo.GetComponent<MeshRenderer>();
            GameObject tail = new GameObject("Power shard tail");
            tail.transform.SetParent(transform, false);
            s.Tail = tail.AddComponent<LineRenderer>();
            s.Tail.useWorldSpace = true;
            s.Tail.positionCount = 2;
            s.Tail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.Tail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.05f));
            Show(s, false);
            return s;
        }

        private static void Show(PowerShot s, bool on)
        {
            s.Live = on;
            s.Body.SetActive(on);
            s.Halo.gameObject.SetActive(on);
            s.Tail.enabled = on;
            if (on) return;
            s.Aim = null;
            for (int i = 0; i < s.Passed; i++) s.Through[i] = null;
            s.Passed = 0;
        }

        /// <summary>Sends one shard off. Aim is the foe it turns toward, or null to fly straight.</summary>
        public void Fire(int power, int cast, bool last, Vector3 from, Vector3 dir, float damage, CharacterBase aim, bool pierces)
        {
            PowerShot s = null;
            for (int i = 0; i < Most; i++) if (!_shots[i].Live) { s = _shots[i]; break; }
            if (s == null || dir.sqrMagnitude < 0.5f) return;
            bool dart = power == CrystalPowerRules.NullDart;
            WarFamily f = CrystalPowerRules.FamilyOf(power);
            s.Power = power;
            s.Cast = cast;
            s.Last = last;
            s.At = from;
            s.Direction = dir.normalized;
            s.Damage = damage;
            s.Travelled = 0f;
            s.Aim = aim;
            s.Pierces = pierces;
            s.Passed = 0;
            s.Speed = dart ? CrystalPowerRules.DartSpeed : CrystalPowerRules.NeedleSpeed;
            s.Range = dart ? CrystalPowerRules.DartRange : CrystalPowerRules.NeedleRange;
            s.Filter.sharedMesh = dart ? Shapes.SphereMesh : _fx.Needle;
            s.Skin.sharedMaterial = dart ? _fx.Dark : _fx.Shine(f);
            s.Body.transform.localScale = dart ? new Vector3(0.17f, 0.17f, 0.30f) : new Vector3(0.75f, 0.75f, 0.72f);
            s.HaloSkin.sharedMaterial = _fx.Soft(f);
            s.Halo.localScale = Vector3.one * (dart ? 0.62f : 0.26f);
            s.Tail.sharedMaterial = _fx.Beam(f);
            s.Tail.widthMultiplier = dart ? 0.075f : 0.035f;
            Show(s, true);
            Pose(s);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            for (int i = 0; i < Most; i++)
            {
                PowerShot s = _shots[i];
                if (!s.Live) continue;
                Turn(s, dt);
                Sweep(s, Mathf.Min(s.Speed * dt, s.Range - s.Travelled));
                if (s.Live && s.Travelled >= s.Range - 0.01f) Show(s, false);
                if (s.Live) Pose(s);
            }
        }

        private static void Turn(PowerShot s, float dt)
        {
            if (s.Aim == null) return;
            if (s.Aim.IsDead)
            {
                s.Aim = null;
                return;
            }
            Vector3 want = s.Aim.ChestPosition - s.At;
            // Once it has flown past, it does not come back.
            if (Vector3.Dot(want, s.Direction) <= 0f)
            {
                s.Aim = null;
                return;
            }
            s.Direction = CrystalPowerRules.Steer(s.Direction, want, CrystalPowerRules.DartTurn * Mathf.Deg2Rad * dt);
        }

        private void Sweep(PowerShot s, float distance)
        {
            if (distance <= 0f) return;
            float width = s.Power == CrystalPowerRules.NullDart ? DartWidth : NeedleWidth;
            int n = Physics.SphereCastNonAlloc(s.At, width, s.Direction, _hits, distance, Layers.ShootMask, QueryTriggerInteraction.Ignore);
            float done = 0f;
            Vector3 start = s.At;
            for (int step = 0; step < n; step++)
            {
                // The nearest hit that is left (the buffer is not sorted).
                int best = -1;
                for (int i = 0; i < n; i++)
                    if (_hits[i].collider != null && (best < 0 || _hits[i].distance < _hits[best].distance)) best = i;
                if (best < 0) break;
                RaycastHit hit = _hits[best];
                _hits[best] = default(RaycastHit);
                CharacterBase foe;
                IDamageable thing;
                if (!Stops(s, hit.collider, out foe, out thing)) continue;
                // A body that already touches the start of the sweep reports no point.
                bool inside = hit.distance <= 0f && hit.point == Vector3.zero;
                if (inside && foe == null) continue;
                Vector3 point = inside ? s.At : hit.point;
                s.Travelled += hit.distance - done;
                done = hit.distance;
                s.At = point;
                if (foe != null)
                {
                    if (s.Passed < s.Through.Length) s.Through[s.Passed++] = foe;
                    _owner.ShotHit(s, foe, point);
                    if (s.Pierces && s.Passed < s.Through.Length) continue;
                }
                else _owner.ShotStruck(s, hit.collider, thing, point, inside ? -s.Direction : hit.normal);
                Clear(n);
                Show(s, false);
                return;
            }
            Clear(n);
            s.Travelled += distance - done;
            // A point where it bit lies beside the line of flight; the flight itself stays on its line.
            s.At = start + s.Direction * distance;
        }

        private void Clear(int n)
        {
            for (int i = 0; i < n; i++) _hits[i] = default(RaycastHit);
        }

        /// <summary>Whether a shard ends (or bites) at a collider, and on what.</summary>
        private static bool Stops(PowerShot s, Collider c, out CharacterBase foe, out IDamageable thing)
        {
            foe = null;
            thing = null;
            PlayerController p = Game.Player;
            if (p != null)
            {
                if (c.transform.IsChildOf(p.transform)) return false;
                if (p.InVehicle && p.CurrentVehicle != null && c.transform.IsChildOf(p.CurrentVehicle.transform)) return false;
            }
            CharacterBase who = c.GetComponentInParent<CharacterBase>();
            if (who != null)
            {
                if (!Abilities.CanHurt(who)) return false;
                for (int i = 0; i < s.Passed; i++) if (s.Through[i] == who) return false;
                foe = who;
                return true;
            }
            thing = c.GetComponentInParent<IDamageable>();
            return !(thing is CompanionHitReceiver) && !(thing is GadgetShieldFace);
        }

        private static void Pose(PowerShot s)
        {
            s.Body.transform.SetPositionAndRotation(s.At, Quaternion.LookRotation(s.Direction));
            s.Halo.position = s.At;
            if (Game.Cam != null) s.Halo.rotation = Game.Cam.transform.rotation;
            float tail = Mathf.Min(s.Travelled, s.Power == CrystalPowerRules.NullDart ? 2.4f : 2.0f);
            s.Tail.SetPosition(0, s.At);
            s.Tail.SetPosition(1, s.At - s.Direction * tail);
        }
    }
}
