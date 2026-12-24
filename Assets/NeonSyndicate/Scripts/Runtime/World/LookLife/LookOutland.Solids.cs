using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What one can touch of the outland houses, and the debug call that shows them.</summary>
    public static partial class LookOutland
    {
        /// <summary>The simple solids of one piece: boxes, a capsule for the tower, a wedge for a roof or a stair.</summary>
        private static void Solid(Transform parent, OutPiece p, Vector3 at, Quaternion turn, Vector3 scale, int layer)
        {
            OutSolid[] solids = LookOutlandRules.Solids(p.Part);
            if (solids.Length == 0) return;
            GameObject go = new GameObject("Solid " + p.Part);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = scale;
            foreach (OutSolid s in solids)
            {
                if (s.Shape == 0)
                {
                    BoxCollider box = go.AddComponent<BoxCollider>();
                    box.center = new Vector3(s.X, s.Y, s.Z);
                    box.size = new Vector3(s.Sx, s.Sy, s.Sz);
                }
                else if (s.Shape == 2)
                {
                    CapsuleCollider capsule = go.AddComponent<CapsuleCollider>();
                    capsule.direction = 1;
                    capsule.center = new Vector3(s.X, s.Y, s.Z);
                    capsule.radius = s.Sx;
                    capsule.height = s.Sy;
                }
                else
                {
                    MeshCollider wedge = go.AddComponent<MeshCollider>();
                    wedge.sharedMesh = s.Shape == 1 ? RoofSolid(s.Sy) : Ramp(s);
                    wedge.convex = true;
                }
            }
            go.isStatic = true;
        }

        /// <summary>A plain roof shape over ten by ten: two slopes that meet in a ridge along x.</summary>
        private static Mesh RoofSolid(float rise)
        {
            int key = Mathf.RoundToInt(rise * 100f);
            Mesh mesh;
            if (RoofSolids.TryGetValue(key, out mesh) && mesh != null) return mesh;
            mesh = new Mesh { name = "Outland roof solid " + key };
            mesh.vertices = new[] { new Vector3(-5f, 0f, -5f), new Vector3(-5f, 0f, 5f), new Vector3(-5f, rise, 0f), new Vector3(5f, 0f, -5f), new Vector3(5f, 0f, 5f), new Vector3(5f, rise, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 3, 5, 4, 0, 2, 5, 0, 5, 3, 1, 4, 5, 1, 5, 2, 0, 3, 4, 0, 4, 1 };
            mesh.RecalculateBounds();
            RoofSolids[key] = mesh;
            return mesh;
        }

        private static Mesh Ramp(OutSolid s)
        {
            if (_ramp != null) return _ramp;
            float w = s.Sx * 0.5f;
            _ramp = new Mesh { name = "Outland stair solid" };
            _ramp.vertices = new[] { new Vector3(-w, 0f, 0f), new Vector3(w, 0f, 0f), new Vector3(-w, 0f, s.Sz), new Vector3(w, 0f, s.Sz), new Vector3(-w, s.Sy, s.Sz), new Vector3(w, s.Sy, s.Sz) };
            _ramp.triangles = new[] { 0, 4, 5, 0, 5, 1, 0, 2, 4, 1, 5, 3, 2, 3, 5, 2, 5, 4, 0, 1, 3, 0, 3, 2 };
            _ramp.RecalculateBounds();
            return _ramp;
        }

        /// <summary>How many places the debug call knows: the wayhouse, the manor, then every crowned box.</summary>
        public static int DebugCount { get { return Stands.Count; } }

        /// <summary>Puts the player 40 m before a place, looking at it: 0 the wayhouse, 1 the manor, 2 and up a crowned box.</summary>
        public static void DebugGo(int which)
        {
            if (Game.Player == null || Stands.Count == 0) { Log.Warn("Outland go: no player or nothing built yet."); return; }
            int i = ((which % Stands.Count) + Stands.Count) % Stands.Count;
            Vector3 to = Targets[i] - Stands[i];
            Game.Player.Teleport(PedManager.Ground(Stands[i]) + Vector3.up * 0.1f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            Log.Info("Outland go " + i + " of " + Stands.Count + ": " + Targets[i]);
        }
    }
}
