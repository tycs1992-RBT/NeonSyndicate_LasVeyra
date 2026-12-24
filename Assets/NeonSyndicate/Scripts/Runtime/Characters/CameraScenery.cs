using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Scenery that is drawn but not solid (a market stall with its cloth roof, a watch post): the camera's collision cannot feel
    /// it, so whoever builds such a thing tells the camera here. The fight camera asks for the pieces near Malik a few times a
    /// second and keeps out from behind them (PlayerCamera.Fight.cs).
    /// </summary>
    public static class CameraScenery
    {
        private static readonly List<Renderer> _all = new List<Renderer>();
        private static int _sweep;

        public static void ResetStatics()
        {
            _all.Clear();
            _sweep = 0;
        }

        /// <summary>How many pieces are known (for the debug read out).</summary>
        public static int Count { get { return _all.Count; } }

        /// <summary>This drawn thing has no collider of its own: the camera should not sit behind it.</summary>
        public static void Note(Renderer r)
        {
            if (r == null) return;
            // Things that were taken away leave a hole: fill it before the list grows.
            if (_all.Count >= 64)
            {
                for (int i = 0; i < 8; i++)
                {
                    _sweep = (_sweep + 1) % _all.Count;
                    if (_all[_sweep] == null) { _all[_sweep] = r; return; }
                }
            }
            _all.Add(r);
        }

        /// <summary>Fills the two lists with the boxes of the pieces within radius of a point. Small things are left out.</summary>
        public static void Near(Vector3 around, float radius, List<Vector3> mins, List<Vector3> maxs)
        {
            mins.Clear();
            maxs.Clear();
            float rr = radius * radius;
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                Renderer r = _all[i];
                if (r == null) { _all.RemoveAt(i); continue; }
                if ((r.transform.position - around).sqrMagnitude > rr * 4f || !r.gameObject.activeInHierarchy) continue;
                Bounds b = r.bounds;
                Vector3 size = b.size;
                if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < FightCamRules.SmallScenery) continue;
                if ((b.ClosestPoint(around) - around).sqrMagnitude > rr) continue;
                mins.Add(b.min);
                maxs.Add(b.max);
            }
        }
    }
}
