using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Fable F4 wayside: the two calls for looking at the things in the game.</summary>
    public static partial class LookWayside
    {
        /// <summary>Stands one of each in two rows before the camera (shape a in front, shape b behind, a signal lantern at the end). Called again it takes them away.</summary>
        public static void DebugRow()
        {
            if (_row != null) { Object.Destroy(_row); _row = null; return; }
            Camera cam = Camera.main;
            if (cam == null || !On) { Log.Warn("Wayside row: no camera or the look is off."); return; }
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            Vector3 origin = cam.transform.position + forward * 7f;
            _row = new GameObject("Wayside Debug Row");
            string[] kinds = LookWaysideRules.Kinds;
            Quaternion look = Quaternion.LookRotation(-forward, Vector3.up);
            for (int i = 0; i < kinds.Length; i++)
            {
                for (int v = 0; v < LookWaysideRules.Looks; v++)
                {
                    Vector3 at = PedManager.Ground(origin + right * ((i - (kinds.Length - 1) * 0.5f) * 2.2f) + forward * (v * 3.2f));
                    GameObject spot = new GameObject(kinds[i] + " " + v);
                    spot.transform.SetParent(_row.transform, false);
                    spot.transform.SetPositionAndRotation(at, look);
                    Stand(spot.transform, LookWaysideRules.Part(kinds[i], v), (i + v) & 1, at, Layers.World);
                }
            }
            GearPart lantern = LookGear.Get("way_signal", 0);
            if (lantern == null) return;
            MeshBuilder b = new MeshBuilder(5);
            int[] subs = new int[lantern.Slots.Length];
            for (int s = 0; s < subs.Length; s++)
            {
                string slot = lantern.Slots[s];
                subs[s] = slot == "sig0" ? 0 : slot == "sig1" ? 1 : slot == "sig2" ? 2 : slot == "iron" ? 3 : 4;
            }
            b.AddPart(lantern.Points, lantern.Normals, lantern.Uv, lantern.Shade, lantern.Faces, subs, Matrix4x4.identity);
            Material[] mats = { Mats.SignalLamp(0, true), Mats.SignalLamp(1, false), Mats.SignalLamp(2, false), Mats.DarkMetal, Mats.Chrome };
            GameObject head = Shapes.MeshObject("Signal Lantern", b.ToMesh("Wayside Debug Lantern"), mats, _row.transform, true);
            head.transform.SetPositionAndRotation(PedManager.Ground(origin + right * (kinds.Length * 1.1f + 1.5f)) + Vector3.up * 2.2f, look);
        }

        /// <summary>Puts the player on the pavement that has the most of these things within about twenty metres.</summary>
        public static void DebugGo()
        {
            CityLayout layout = Game.Layout;
            if (layout == null || Game.Player == null) { Log.Warn("Wayside go: no city or no player."); return; }
            Dictionary<long, int> count = new Dictionary<long, int>();
            Dictionary<long, Vector3> sum = new Dictionary<long, Vector3>();
            foreach (PropSpot p in layout.Props) if (LookWaysideRules.Kind(p.Kind) != null) Tally(count, sum, p.Pos);
            foreach (Poi p in layout.Pois) if (LookWaysideRules.Kind(p.Type) != null) Tally(count, sum, p.Position);
            long best = 0;
            int most = 0;
            foreach (KeyValuePair<long, int> kv in count) if (kv.Value > most) { most = kv.Value; best = kv.Key; }
            if (most == 0) { Log.Warn("Wayside go: the city has none of these things."); return; }
            Vector3 middle = sum[best] / most;
            // Stand on one of the things' own spots (that is pavement), a step aside, and look at the middle of the group.
            Vector3 stand = middle;
            float nearest = float.MaxValue;
            foreach (PropSpot p in layout.Props)
            {
                if (LookWaysideRules.Kind(p.Kind) == null) continue;
                float d = (p.Pos - middle).sqrMagnitude;
                if (d < nearest) { nearest = d; stand = p.Pos + Quaternion.Euler(0f, p.Yaw, 0f) * new Vector3(1.2f, 0f, -0.9f); }
            }
            Vector3 to = middle - stand;
            Game.Player.Teleport(PedManager.Ground(stand) + Vector3.up * 0.1f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            Log.Info("Wayside go: " + most + " things around " + middle);
        }

        private static void Tally(Dictionary<long, int> count, Dictionary<long, Vector3> sum, Vector3 p)
        {
            long key = ((long)Mathf.FloorToInt(p.x / 24f) << 32) ^ (uint)Mathf.FloorToInt(p.z / 24f);
            int n;
            count.TryGetValue(key, out n);
            count[key] = n + 1;
            Vector3 s;
            sum.TryGetValue(key, out s);
            sum[key] = s + p;
        }
    }
}
