using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A few hover cars that cruise slowly up and down the Strip. They are light display cars without a driver simulation: they
    /// follow a fixed loop, keep their distance and stop for the player, for people and for real cars in front of them.
    /// </summary>
    public sealed class LookCruisers : MonoBehaviour
    {
        private sealed class Car
        {
            public Transform Root;
            public Rigidbody Body;
            public float S, Speed, Want, Bob, Lean, Yaw, LookNext, HornNext;
            public bool Blocked;
        }

        private readonly List<Car> _cars = new List<Car>();
        private LookStreetPlan.StripPlaces _places;
        private float _ground;
        private readonly Collider[] _hits = new Collider[8];

        /// <summary>Starts with an empty road; Add puts the cars on it one by one.</summary>
        public void Init(LookStreetPlan.StripPlaces places)
        {
            _places = places;
            Vector3 g;
            _ground = LookPeople.Ground(new Vector3(places.LaneOut, 0f, places.Heart.z), 6f, out g) ? g.y : 0f;
        }

        public int Count { get { return _cars.Count; } }

        /// <summary>Puts one car on the loop at a share of its length.</summary>
        public void Add(float share, System.Random random)
        {
            VehicleDef def = VehicleDb.RandomCivilian(District.MirageStrip, random);
            for (int i = 0; i < 6 && (def == null || def.IsBike || def.Length > 5.4f); i++) def = VehicleDb.RandomCivilian(District.MirageStrip, random);
            if (def == null || def.IsBike || def.Length > 5.6f) return;
            GameObject go = new GameObject("Cruiser " + def.Name);
            go.transform.SetParent(transform, false);
            Color paint = def.Paints != null && def.Paints.Length > 0 ? def.Paints[random.Next(def.Paints.Length)] : Color.gray;
            VehicleParts parts = VehicleModels.Build(def, go.transform, paint);
            if (parts.Headlights != null) parts.Headlights.sharedMaterial = Mats.HeadlightOn;
            GameObject solid = new GameObject("Solid");
            solid.layer = Layers.World;
            solid.transform.SetParent(go.transform, false);
            BoxCollider box = solid.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, def.Clearance + (def.Height - def.Clearance) * 0.45f, 0f);
            box.size = new Vector3(def.Width * 0.94f, (def.Height - def.Clearance) * 0.9f, def.Length * 0.96f);
            Rigidbody body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            Car c = new Car { Root = go.transform, Body = body, S = share * LookStreetPlan.LoopLength(_places), Want = 4.6f + (float)random.NextDouble() * 1.6f, Bob = (float)random.NextDouble() * 6f };
            c.Speed = c.Want;
            _cars.Add(c);
            Place(c, 0.02f, true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _places == null) return;
            for (int i = 0; i < _cars.Count; i++)
            {
                Car c = _cars[i];
                if (Time.time > c.LookNext)
                {
                    c.LookNext = Time.time + 0.2f;
                    c.Blocked = Something(c) || Close(c);
                }
                float want = c.Blocked ? 0f : c.Want;
                c.Speed = Mathf.MoveTowards(c.Speed, want, dt * (c.Blocked ? 7f : 1.8f));
                c.S += c.Speed * dt;
                Place(c, dt, false);
            }
        }

        private void Place(Car c, float dt, bool snap)
        {
            float yaw;
            Vector3 at = LookStreetPlan.Lane(_places, c.S, out yaw);
            at.y = _ground + 0.02f + Mathf.Sin(Time.time * 1.6f + c.Bob) * 0.03f;
            float rate = Mathf.DeltaAngle(c.Yaw, yaw) / Mathf.Max(dt, 0.001f);
            c.Yaw = yaw;
            c.Lean = snap ? 0f : Mathf.Lerp(c.Lean, Mathf.Clamp(-rate * 0.09f, -7f, 7f), dt * 3f);
            c.Root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, c.Lean));
        }

        /// <summary>True when another cruiser is close in front.</summary>
        private bool Close(Car me)
        {
            float loop = LookStreetPlan.LoopLength(_places);
            for (int i = 0; i < _cars.Count; i++)
            {
                if (_cars[i] == me) continue;
                float ahead = Mathf.Repeat(_cars[i].S - me.S, loop);
                if (ahead < 9.5f) return true;
            }
            return false;
        }

        private bool Something(Car c)
        {
            Vector3 front = c.Root.position + c.Root.forward * 6.2f + Vector3.up * 0.9f;
            if (Game.Player != null)
            {
                Vector3 local = c.Root.InverseTransformPoint(Game.Player.transform.position);
                if (local.z > 0f && local.z < 10f && Mathf.Abs(local.x) < 1.7f && Mathf.Abs(local.y) < 2.5f)
                {
                    if (Game.Audio != null && Time.time > c.HornNext && c.Speed < 1f)
                    {
                        c.HornNext = Time.time + 9f;
                        Game.Audio.PlayAt(SfxId.Horn, front, 0.22f, 1.12f, 40f);
                    }
                    return true;
                }
            }
            int n = Physics.OverlapBoxNonAlloc(front, new Vector3(1.1f, 0.6f, 2.8f), _hits, c.Root.rotation, (1 << Layers.Characters) | (1 << Layers.Vehicles) | (1 << Layers.World), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (_hits[i] != null && !_hits[i].transform.IsChildOf(c.Root)) return true;
            return false;
        }
    }
}
