using UnityEngine;

namespace NeonSyndicate
{
    public partial class TrafficManager
    {
        /// <summary>
        /// Frees the spot where a mission puts a car of its own. Two cars in one place are thrown apart and burn, and the
        /// mission would fail in its first second, on every new try. Traffic and wrecks are taken away; a car the player has
        /// used and a parked one are only pushed back down the road.
        /// </summary>
        public void MakeRoom(Vector3 at, float yaw, float radius)
        {
            for (int i = Moving.Count - 1; i >= 0; i--)
            {
                Vehicle v = Moving[i];
                if (v == null || v.HasPlayer || v.MissionCritical || v.StolenByPlayer) continue;
                if (MathUtil.FlatDistance(v.transform.position, at) >= radius) continue;
                Moving.RemoveAt(i);
                DestroyVehicle(v);
            }
            float back = 14f;
            foreach (Vehicle v in Vehicle.All)
            {
                if (v == null || v.HasPlayer || v.MissionCritical || v.Body == null) continue;
                if (MathUtil.FlatDistance(v.transform.position, at) >= Mathf.Min(radius, 6f)) continue;
                float a = yaw * Mathf.Deg2Rad;
                Vector3 to = GroundAt(at - new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * back) + Vector3.up * 0.4f;
                v.Body.position = to;
                v.transform.position = to;
                v.Body.linearVelocity = Vector3.zero;
                v.Body.angularVelocity = Vector3.zero;
                back += 9f;
            }
        }
    }
}
