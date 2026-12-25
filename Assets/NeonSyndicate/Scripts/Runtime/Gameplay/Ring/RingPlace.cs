using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How the Proving Ring is lit: at rest, waiting for a bout, in a bout, after a win, after a loss.</summary>
    public enum RingMood { Quiet, Ready, Bout, Won, Lost }

    /// <summary>
    /// The Proving Ring in the home court, in front of Veyra Lofts: a round floor of dark stone with crystal inlay in the four families, four
    /// crystal gates, a low rim, standing stones, braziers, banners, the stand of the twelve forms, the keeper's lectern
    /// and one tall landmark crystal. This class is only the place and its light; bouts and the keeper live elsewhere.
    /// Meshes come from the Blender kit (tools/look/blender/ring_place.py), places from RingLayout.
    /// </summary>
    public sealed partial class RingPlace : MonoBehaviour
    {
        /// <summary>The radius of the fighting floor.</summary>
        public const float Radius = RingLayout.Radius;

        private static RingPlace _instance;

        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();

        /// <summary>The ring, or null while it does not stand.</summary>
        public static RingPlace Instance { get { return _instance; } }

        /// <summary>Forgets the ring (it went with the scene). Call from GameExtras.ResetStatics.</summary>
        public static void ResetStatics() { _instance = null; }

        /// <summary>
        /// Builds the ring once at home and returns it; later calls return the same ring. Returns null, and builds
        /// nothing, when the ground is not there or a part of it could not be made.
        /// </summary>
        public static RingPlace Build()
        {
            if (_instance != null) return _instance;
            Vector3 c = RingLayout.HomeCentre;
            float ground;
            if (!GroundAt(c, out ground)) return null;
            // The floor sits on the highest of five points, so its kerb meets the ground everywhere on a slight slope.
            for (int i = 0; i < 4; i++)
            {
                float g;
                if (GroundAt(c + RingLayout.Polar(Radius, i * 90f), out g) && g > ground && g - ground < 0.4f) ground = g;
            }
            GameObject go = new GameObject("Proving Ring");
            go.transform.position = new Vector3(c.x, ground, c.z);
            RingPlace ring = go.AddComponent<RingPlace>();
            try
            {
                if (!ring.Make()) { Destroy(go); return null; }
            }
            catch (Exception e)
            {
                Log.Exception("Proving Ring", e);
                Destroy(go);
                return null;
            }
            _instance = ring;
            LookGround.Regrow();
            ring.SetMood(RingMood.Quiet, WarFamily.Ember);
            return ring;
        }

        /// <summary>True where the ring's floor and rim lie: nothing grows there.</summary>
        internal static bool Covers(float x, float z)
        {
            if (_instance == null) return false;
            Vector3 c = _instance.transform.position;
            float dx = x - c.x, dz = z - c.z, r = RingLayout.RimOuter + 0.3f;
            return dx * dx + dz * dz < r * r;
        }

        /// <summary>Turns the way of somebody who has no business in the ring so that he walks around it, or out of it.</summary>
        internal static Vector3 Around(Vector3 at, Vector3 dir)
        {
            if (_instance == null) return dir;
            Vector3 away = MathUtil.Flat(at - _instance.transform.position);
            float d = away.magnitude, clear = Radius + 4f;
            if (d >= clear || Mathf.Abs(at.y - _instance.transform.position.y) > 4f) return dir;
            away = d > 0.1f ? away / d : Vector3.right;
            float inward = -Vector3.Dot(dir, away);
            // Near the rim only the part of his way that leads in is taken away; well inside he walks straight out.
            float push = Mathf.Clamp01((clear - d) / 3f);
            Vector3 turned = dir + away * (Mathf.Max(0f, inward) + push);
            turned = MathUtil.Flat(turned);
            if (turned.sqrMagnitude < 0.01f) turned = Vector3.Cross(Vector3.up, away);
            return turned.normalized;
        }

        private static bool GroundAt(Vector3 p, out float height)
        {
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(p.x, p.y + 6f, p.z), Vector3.down, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                height = hit.point.y;
                return true;
            }
            height = p.y;
            return false;
        }

        /// <summary>The middle of the fighting floor, on the floor.</summary>
        public Vector3 Centre { get { return World(new Vector3(0f, RingLayout.Top, 0f)); } }

        /// <summary>Where the ring keeper stands: outside the rim on the side of the home court, behind the lectern.</summary>
        public Vector3 KeeperSpot { get { return World(RingLayout.Keeper); } }

        /// <summary>The keeper looks over the lectern towards the south way.</summary>
        public float KeeperYaw { get { return RingLayout.KeeperYaw; } }

        /// <summary>Where Malik stands when a bout begins: south on the floor, the two northern gates ahead of him.</summary>
        public Vector3 StartSpot { get { return World(RingLayout.Start); } }

        /// <summary>Malik looks north at the start of a bout.</summary>
        public float StartYaw { get { return RingLayout.StartYaw; } }

        /// <summary>Where opponent i of count stands, at the crystal gates first, always well inside the floor.</summary>
        public Vector3 FoeSpot(int i, int count) { return World(RingLayout.FoeSpot(i, count)); }

        /// <summary>The turn of opponent i so that it looks at the middle of the floor.</summary>
        public float FoeYaw(int i, int count) { return RingLayout.FoeYaw(i, count); }

        /// <summary>The middle of a crystal gate on the ground (0 north east Ember, 1 north west Storm, 2 south west Void, 3 south east Glass).</summary>
        public Vector3 GateSpot(int gate) { return World(RingLayout.Gate(gate)); }

        private Vector3 World(Vector3 local) { return transform.position + local; }

        private T Own<T>(T thing) where T : UnityEngine.Object
        {
            if (thing != null) _owned.Add(thing);
            return thing;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            for (int i = 0; i < _owned.Count; i++) if (_owned[i] != null) Destroy(_owned[i]);
            _owned.Clear();
        }
    }
}
