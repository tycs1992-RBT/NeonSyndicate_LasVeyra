using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where a great battle is fought. The place is a setting of the battle, never built into it: a point, the way the battle
    /// looks (the fighters arrive from behind it) and a name. Everything on the field is measured from here by an angle
    /// (clockwise, 0 is ahead) and a distance.
    /// </summary>
    public sealed class BattleSite
    {
        public readonly Vector3 Centre;
        public readonly float Facing;
        public readonly string Name;

        /// <summary>What is wider than this belongs to the land and stays.</summary>
        private const float MostWide = 46f;

        private readonly List<GameObject> _hidden = new List<GameObject>();

        public BattleSite(Vector3 centre, float facing, string name)
        {
            Facing = facing;
            Name = name;
            Centre = Ground(centre, centre.y);
        }

        /// <summary>The open plain under the red cliffs, south of home: the field of the beacon in the home court.</summary>
        public static BattleSite NearHome() { return new BattleSite(new Vector3(-180f, 0f, -1370f), 255f, "the plain under the red cliffs"); }

        /// <summary>A battle anywhere else (a town in Run 10).</summary>
        public static BattleSite Around(Vector3 centre, float facing, string name) { return new BattleSite(centre, facing, name); }

        public Vector3 Way(float angle) { return MathUtil.DirFromYaw(Facing + angle); }

        /// <summary>A point of the field on the ground.</summary>
        public Vector3 At(float angle, float distance) { return Ground(Centre + Way(angle) * distance, Centre.y); }

        /// <summary>The ground under a point, near the height of the field (so a roof or a wing over it does not count).</summary>
        public Vector3 Floor(Vector3 p) { return Ground(p, Centre.y); }

        private static Vector3 Ground(Vector3 p, float near)
        {
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(p.x, near + 9f, p.z), Vector3.down, out hit, 40f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return new Vector3(p.x, near, p.z);
        }

        /// <summary>
        /// The fall sweeps the field: whatever stands loose inside the circle (gardens, stalls, rocks) is out of the picture
        /// until Restore. The ground and everything wider than the circle stays.
        /// </summary>
        public int Sweep(float radius)
        {
            Collider[] near = Physics.OverlapSphere(Centre + Vector3.up * 2f, radius, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < near.Length; i++)
            {
                Collider c = near[i];
                if (c == null || c.gameObject.layer == Layers.Characters || c.attachedRigidbody != null) continue;
                Bounds b = c.bounds;
                if (b.max.y < Centre.y + 0.35f || b.size.x > radius || b.size.z > radius) continue;
                if (MathUtil.FlatDistance(b.center, Centre) > radius) continue;
                Hide(Thing(c.transform));
            }
            SweepLook(radius);
            return _hidden.Count;
        }

        /// <summary>Much of a camp is only picture, without a collider: that goes too, or its floors and towers stand on in the field.</summary>
        private void SweepLook(float radius)
        {
            Renderer[] all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                Bounds b = r.bounds;
                if (MathUtil.FlatSqrDistance(b.center, Centre) > radius * radius || b.size.x > MostWide || b.size.z > MostWide || b.max.y < Centre.y + 0.05f || b.min.y > Centre.y + 60f) continue;
                if (r.GetComponentInParent<CharacterBase>() != null || r.GetComponentInParent<Camera>() != null || r.GetComponentInParent<PlayerCamera>() != null) continue;
                Hide(Thing(r.transform));
            }
        }

        /// <summary>The whole thing a collider belongs to: the highest parent that is still smaller than a house.</summary>
        private static GameObject Thing(Transform t)
        {
            Transform best = t;
            for (Transform up = t.parent; up != null && up.childCount < 60; up = up.parent)
            {
                if (up.GetComponent<MonoBehaviour>() != null && up.parent == null) break;
                Renderer[] all = up.GetComponentsInChildren<Renderer>(false);
                if (all.Length == 0 || all.Length > 160) break;
                Bounds b = all[0].bounds;
                for (int i = 1; i < all.Length; i++) b.Encapsulate(all[i].bounds);
                if (b.size.x > MostWide || b.size.z > MostWide) break;
                best = up;
            }
            return best.gameObject;
        }

        private void Hide(GameObject go)
        {
            if (go == null || !go.activeSelf || _hidden.Contains(go)) return;
            go.SetActive(false);
            _hidden.Add(go);
        }

        public void Restore()
        {
            for (int i = 0; i < _hidden.Count; i++) if (_hidden[i] != null) _hidden[i].SetActive(true);
            _hidden.Clear();
        }

        /// <summary>What was swept aside, for tests.</summary>
        public string Swept { get { string s = ""; for (int i = 0; i < _hidden.Count && i < 40; i++) s += (i > 0 ? ", " : "") + (_hidden[i] != null ? _hidden[i].name : "-"); return s; } }
    }
}
