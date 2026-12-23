using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Traffic's side of the player's garage: a free place for a car or a bike 18 to 42 m from the player (never inside a
    /// wall, a vehicle or a person), moving a ride there, taking one away, and the blue marker on it.
    /// </summary>
    public sealed partial class TrafficManager
    {
        private static readonly Collider[] _placeHits = new Collider[16];
        private readonly List<int> _rideLanes = new List<int>();

        /// <summary>Keeps traffic from parking its own cars on a garage door's place (forgotten by ClearAll, so doors ask again now and then).</summary>
        public void ReserveParking(int index)
        {
            if (index >= 0) _usedParking.Add(index);
        }

        /// <summary>True when a vehicle of this size fits at a ground point: no wall, prop, vehicle or person in its box.</summary>
        public static bool Fits(Vector3 ground, float yaw, VehicleDef def)
        {
            Vector3 half = new Vector3(def.Width * 0.5f + 0.2f, Mathf.Max(0.4f, def.Height * 0.5f - 0.15f), def.Length * 0.5f + 0.25f);
            int mask = Layers.WorldMask | (1 << Layers.Vehicles) | (1 << Layers.VehicleShell) | (1 << Layers.Debris) | (1 << Layers.Characters) | (1 << Layers.Ragdoll);
            Vector3 mid = ground + Vector3.up * (half.y + 0.35f);
            return Physics.OverlapBoxNonAlloc(mid, half, _placeHits, Quaternion.Euler(0f, yaw, 0f), mask, QueryTriggerInteraction.Ignore) == 0;
        }

        /// <summary>Finds a place for a ride: a free curb first, then the edge of a lane, then open ground.</summary>
        public bool FindRidePlace(Vector3 p, VehicleDef def, out Vector3 spot, out float yaw)
        {
            CityLayout L = Game.Layout;
            spot = p;
            yaw = 0f;
            Vector3 door;
            float doorYaw;
            if (GarageDoors.PadNear(p, 45f, out door, out doorYaw) && MathUtil.FlatDistance(door, p) > 3.5f && Fits(door, doorYaw, def))
            {
                spot = door;
                yaw = doorYaw;
                return true;
            }
            float best = float.MaxValue;
            for (int i = 0; i < L.ParkingSpots.Count; i++)
            {
                Vector3 c = L.ParkingSpots[i];
                float d = MathUtil.FlatDistance(c, p);
                if (d < 18f || d > 42f || Mathf.Abs(c.y - p.y) > 5f || _usedParking.Contains(i)) continue;
                float score = Mathf.Abs(d - 26f);
                if (score >= best) continue;
                Vector3 ground = GroundAt(c);
                if (!Fits(ground, L.ParkingYaws[i], def)) continue;
                best = score;
                spot = ground;
                yaw = L.ParkingYaws[i];
            }
            if (best < float.MaxValue) return true;
            L.LanesNear(p, 60f, _rideLanes);
            foreach (int id in _rideLanes)
            {
                LanePath lane = L.Lanes[id];
                if (lane.IsConnector) continue;
                for (float s = 3f; s < lane.Length - 3f; s += 3f)
                {
                    Vector3 c = lane.PointAt(s);
                    float d = MathUtil.FlatDistance(c, p);
                    if (d < 18f || d > 42f || Mathf.Abs(c.y - p.y) > 5f) continue;
                    float score = Mathf.Abs(d - 26f);
                    if (score >= best) continue;
                    Vector3 dir = lane.DirectionAt(s);
                    Vector3 ground = GroundAt(c + Vector3.Cross(Vector3.up, dir).normalized * 1.1f);
                    float laneYaw = MathUtil.YawOf(dir);
                    if (!Fits(ground, laneYaw, def)) continue;
                    best = score;
                    spot = ground;
                    yaw = laneYaw;
                }
            }
            return best < float.MaxValue || OpenGround(p, def, out spot, out yaw);
        }

        private static bool OpenGround(Vector3 p, VehicleDef def, out Vector3 spot, out float yaw)
        {
            spot = p;
            yaw = 0f;
            Vector3 fwd = Game.Cam != null ? Game.Cam.FlatForward : Vector3.forward;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            for (int k = 0; k < 24; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, (k % 8) * 45f, 0f) * fwd.normalized;
                Vector3 want = p + dir * (22f + k / 8 * 6f);
                if (Game.Layout.IsInsideBuilding(want, 1.5f)) continue;
                RaycastHit hit;
                if (!Physics.Raycast(want + Vector3.up * 5f, Vector3.down, out hit, 11f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                float along = MathUtil.YawOf(dir) + 90f;
                if (hit.normal.y < 0.9f || Mathf.Abs(hit.point.y - p.y) > 5f || !Fits(hit.point, along, def)) continue;
                if (WorldBounds.IsUnderground(p) && !VehicleFitsUnderground(hit.point)) continue;
                spot = hit.point;
                yaw = along;
                return true;
            }
            return false;
        }

        /// <summary>Moves a standing ride to a new place.</summary>
        public void MoveRide(Vehicle v, Vector3 spot, float yaw)
        {
            int parking;
            if (_parkingOf.TryGetValue(v, out parking))
            {
                _usedParking.Remove(parking);
                _parkingOf.Remove(v);
            }
            Vector3 at = spot + Vector3.up * 0.05f;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            v.Body.linearVelocity = Vector3.zero;
            v.Body.angularVelocity = Vector3.zero;
            v.Body.position = at;
            v.Body.rotation = rot;
            v.transform.SetPositionAndRotation(at, rot);
            v.Body.WakeUp();
            Physics.SyncTransforms();
            if (!ParkedCars.Contains(v) && !Moving.Contains(v)) ParkedCars.Add(v);
        }

        /// <summary>Takes an empty vehicle out of the world. Never one with somebody inside.</summary>
        public void TakeAway(Vehicle v)
        {
            if (v == null || v.OccupantCount() > 0) return;
            Moving.Remove(v);
            ParkedCars.Remove(v);
            DestroyVehicle(v);
        }

        private Blip _rideBlip;
        private Vehicle _rideMarked;
        private float _rideBlipUntil;

        /// <summary>Puts a blue marker on a ride for 60 seconds, or until the player gets in.</summary>
        public void MarkRide(Vehicle v)
        {
            if (_rideBlip != null) Blip.Remove(_rideBlip);
            _rideMarked = v;
            _rideBlip = Blip.Add(BlipKind.VehicleTarget, v.transform, v.transform.position, new Color(0.3f, 0.7f, 1f), "B", "Your " + v.Def.Name, true);
            _rideBlipUntil = Time.unscaledTime + 60f;
        }

        /// <summary>Removes the blue marker when its time is over (called by GarageDoors now and then).</summary>
        public void TickRideMark()
        {
            if (_rideBlip == null || (Time.unscaledTime < _rideBlipUntil && _rideMarked != null && !_rideMarked.HasPlayer && !_rideMarked.IsDestroyed)) return;
            Blip.Remove(_rideBlip);
            _rideBlip = null;
            _rideMarked = null;
        }
    }
}
