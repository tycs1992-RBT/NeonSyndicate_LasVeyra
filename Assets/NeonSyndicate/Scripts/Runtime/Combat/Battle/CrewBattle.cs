using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What crystal fighters have in the air, and the clash. One component beside the arm weapons runs all of it, so a
    /// fighter who falls leaves nothing behind that still hurts.
    /// </summary>
    public sealed partial class CrewBattle : MonoBehaviour
    {
        private const int MostBolts = 30;

        private sealed class Bolt
        {
            public GameObject Body;
            public NpcController Owner;
            public WarFamily Family;
            public Vector3 At, Way;
            public float Speed, Damage, Radius, Left;
            public BattleAnswer Best;
        }

        public static CrewBattle Instance { get; private set; }

        private readonly List<Bolt> _bolts = new List<Bolt>(MostBolts);
        private readonly Stack<Bolt> _spare = new Stack<Bolt>(MostBolts);
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        /// <summary>How many bolts are in the air (tests and the debug page).</summary>
        public int Flying { get { return _bolts.Count; } }

        /// <summary>Clears everything static (called with the gauntlets).</summary>
        public static void ResetStatics() { Instance = null; ResetRead(); ResetStand(); }

        private void Awake() { Instance = this; }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnDisable() { Clear(); }

        /// <summary>Takes every bolt out of the air.</summary>
        public void Clear()
        {
            for (int i = _bolts.Count - 1; i >= 0; i--) Drop(i);
            CancelClash();
        }

        /// <summary>Sends one bolt on its way. False when the air is full.</summary>
        public static bool Fire(NpcController owner, WarFamily family, Vector3 from, Vector3 way, float speed, float damage, float radius, float reach, BattleAnswer best)
        {
            CrewBattle b = Instance;
            if (b == null || owner == null || b._bolts.Count >= MostBolts || way.sqrMagnitude < 0.001f) return false;
            Bolt s = b._spare.Count > 0 ? b._spare.Pop() : new Bolt();
            s.Owner = owner;
            s.Family = family;
            s.At = from;
            s.Way = way.normalized;
            s.Speed = speed;
            s.Damage = damage;
            s.Radius = radius;
            s.Left = reach;
            s.Best = best;
            s.Body = BattleFx.Bolt(family, Mathf.Clamp(radius * 3f, 0.55f, 1.7f));
            if (s.Body != null) s.Body.transform.SetPositionAndRotation(from, Quaternion.LookRotation(s.Way));
            b._bolts.Add(s);
            return true;
        }

        private void Drop(int i)
        {
            Bolt s = _bolts[i];
            _bolts.RemoveAt(i);
            if (s.Body != null) BattleFx.Return(s.Body);
            s.Body = null;
            s.Owner = null;
            _spare.Push(s);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!Game.IsPlaying)
            {
                if (_bolts.Count > 0 || _with != null) Clear();
                if (Game.State == GameState.Loading || Game.State == GameState.Title) ClearRead();
                // A last blow can lead straight into a scene: it plays at its own speed.
                EndSlow();
                return;
            }
            TickClash();
            TickRead(dt);
            if (dt <= 0f) return;
            for (int i = _bolts.Count - 1; i >= 0; i--) if (!Move(_bolts[i], dt)) Drop(i);
        }

        /// <summary>One step of a bolt. False when it is over.</summary>
        private bool Move(Bolt s, float dt)
        {
            if (s.Owner == null) return false;
            float step = Mathf.Min(s.Speed * dt, s.Left);
            // An open palm takes it out of the air (ArmWeapons.CatchThrow).
            if (ArmWeapons.Catches(s.Owner, s.Family, s.At, s.Way, step, s.Radius, s.Damage)) return false;
            int n = Physics.SphereCastNonAlloc(s.At, s.Radius, s.Way, _hits, step, Layers.ShootMask, QueryTriggerInteraction.Ignore);
            CharacterBase who = null;
            IDamageable thing = null;
            float near = float.MaxValue;
            bool wall = false;
            Vector3 point = Vector3.zero, normal = -s.Way;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = _hits[i];
                if (h.collider == null || h.distance >= near) continue;
                CharacterBase c = h.collider.GetComponentInParent<CharacterBase>();
                if (c != null && (c == s.Owner || !NpcCrystal04F.CanDamage(s.Owner, c))) continue;
                near = h.distance;
                who = c;
                Vehicle v = c == null ? h.collider.GetComponentInParent<Vehicle>() : null;
                thing = v != null ? v.GetComponentInParent<IDamageable>() : null;
                wall = c == null;
                point = h.distance > 0f ? h.point : s.At;
                normal = h.distance > 0f ? h.normal : -s.Way;
            }
            PetStandIn pet = s.Owner.Target as PetStandIn;
            float along;
            if (pet != null && NpcController.PetInLine(pet, s.At, s.Way, step + 0.2f, s.Radius, out along) && along < near)
            {
                near = along;
                who = pet;
                wall = false;
                thing = null;
                point = s.At + s.Way * along;
                normal = -s.Way;
            }
            if (near < float.MaxValue)
            {
                if (who != null) s.Owner.CrewHurt(who, s.Damage, point, s.Way, s.Best, true, false);
                else if (wall && thing != null) thing.TakeDamage(DamageInfo.Make(s.Damage * 0.5f, point, s.Way, s.Owner.gameObject, DamageType.Bullet));
                BattleFx.Impact(point, normal, s.Family, s.Radius * 2.4f);
                return false;
            }
            s.At += s.Way * step;
            s.Left -= step;
            if (s.Body != null) s.Body.transform.position = s.At;
            if (s.Left > 0.01f) return true;
            BattleFx.Impact(s.At, -s.Way, s.Family, s.Radius * 1.4f);
            return false;
        }
    }
}
