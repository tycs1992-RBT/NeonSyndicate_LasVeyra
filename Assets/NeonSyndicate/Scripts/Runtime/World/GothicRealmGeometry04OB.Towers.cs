using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Every city tower draws its own top, middle, turn and height from its place (rules: TowerLookRules).</summary>
    public static partial class GothicRealmGeometry04OB
    {
        private static TowerLook[] _towerPlan;
        private static Dictionary<long, int> _towerIndex;
        private static CityLayout _towerLayout;
        private static bool _towerWarned;

        private static void ResetTowers() { _towerPlan = null; _towerIndex = null; _towerLayout = null; _towerWarned = false; }

        private static long TowerKey(float x, float z) { return ((long)Mathf.RoundToInt(x) << 32) ^ (long)(uint)Mathf.RoundToInt(z); }

        /// <summary>The look of the tower that stands at this foot point. All towers of the city are planned together, once.</summary>
        public static TowerLook TowerLookAt(Vector3 root)
        {
            CityLayout layout = Game.Layout;
            if (layout == null) return TowerLookRules.Single(root.x, root.z);
            if (_towerPlan == null || _towerLayout != layout)
            {
                List<float> x = new List<float>(), z = new List<float>(), h = new List<float>();
                List<int> quarter = new List<int>();
                Dictionary<long, int> index = new Dictionary<long, int>();
                foreach (Block block in layout.Blocks)
                    foreach (Lot lot in block.Lots)
                        foreach (Building b in lot.Buildings)
                        {
                            if (b.GothicFamily04OB != 9) continue;
                            Vector3 c = b.Footprint.Center(0f);
                            index[TowerKey(c.x, c.z)] = x.Count;
                            x.Add(c.x); z.Add(c.z); h.Add(b.Height); quarter.Add((int)LandmarkRules.FamilyAt(c.x, c.z));
                        }
                _towerPlan = TowerLookRules.Plan(x, z, h, quarter);
                _towerIndex = index;
                _towerLayout = layout;
            }
            int i;
            return _towerIndex.TryGetValue(TowerKey(root.x, root.z), out i) ? _towerPlan[i] : TowerLookRules.Single(root.x, root.z);
        }

        /// <summary>
        /// A tall open tower of arched storeys in the place of four bare legs. The solid block up to the old landing is
        /// unchanged; lantern storeys and the top go up from it. The street storey stays open.
        /// </summary>
        private static void TowerLook(MeshBuilder stone, int s, MeshBuilder trim, int t, MeshBuilder mineral, int c, Vector3 root, float width, float depth, float height)
        {
            if (!LookKit.Has("spire_top_step"))
            {
                if (LookKit.On && !_towerWarned) { _towerWarned = true; Log.Warn("Tower looks: part spire_top_step is missing, every tower keeps the lantern."); }
                TowerLookPlain(stone, s, trim, t, mineral, c, root, width, depth, height);
                return;
            }
            TowerLook look = TowerLookAt(root);
            int n, extra;
            float storey, crown, extraStorey, rise;
            TowerLookRules.Storeys(width, depth, height, look.Lift, out n, out storey, out crown, out extra, out extraStorey, out rise);
            bool side = (look.Turn & 1) == 1;
            float sx = side ? depth : width, sz = side ? width : depth, turn = look.Turn * 90f, k = extra > 0 ? TowerLookRules.LanternWide : 1f;
            for (int i = 0; i < n; i++)
                Part(stone, i == 0 ? s : -1, i == 0 && LookKit.Has("spire_base") ? "spire_base" : "spire_bay", null, root, 0f, new Vector3(0f, i * storey, 0f), new Vector3(sx, storey, sz), turn);
            for (int j = 0; j < extra; j++)
                Part(stone, -1, LookKit.Has(TowerLookRules.LiftPart) ? TowerLookRules.LiftPart : "spire_bay", null, root, 0f, new Vector3(0f, height + j * extraStorey, 0f), new Vector3(sx * k, extraStorey, sz * k), turn);
            string top = TowerLookRules.TopParts[(int)look.Top];
            if (!LookKit.Has(top)) top = "spire_top";
            Part(stone, -1, top, null, root, 0f, new Vector3(0f, TowerLookRules.TopFoot(height, extra, extraStorey), 0f), new Vector3(sx * k, crown * rise * (look.Landmark ? 1.35f : 1f), sz * k), turn);
            trim.StandIn(t, "drop", null, Matrix4x4.identity);
            mineral.StandIn(c, "drop", null, Matrix4x4.identity);
            // The old landing stays where it was, to stand on, when lantern storeys carry the top higher.
            if (extra > 0) Box(stone, root, 0f, new Vector3(0f, height - .02f, 0f), new Vector3(width, .04f, depth));
            int mid = TowerLookRules.MiddleStorey(n);
            if (mid < 0) return;
            string part = TowerLookRules.MiddleParts[(int)look.Middle];
            if (look.Middle == TowerMiddle.Buttress && LookKit.Has(part))
                for (int i = 0; i <= mid; i++) Part(stone, -1, part, null, root, 0f, new Vector3(0f, i * storey, 0f), new Vector3(sx, storey, sz), turn);
            else if (look.Middle == TowerMiddle.Balcony && LookKit.Has(part))
                Part(stone, -1, part, null, root, 0f, new Vector3(0f, mid * storey, 0f), new Vector3(sx, storey, sz), turn);
            else if (look.Middle == TowerMiddle.Wound) TowerWound(mineral, root, width, depth, storey, n, mid, look.Turn);
        }

        /// <summary>Crystals that broke out of one face of the tower across two storeys.</summary>
        private static void TowerWound(MeshBuilder mineral, Vector3 root, float width, float depth, float storey, int n, int mid, int turn)
        {
            float a = turn * 90f * Mathf.Deg2Rad, w = Mathf.Min(width, depth);
            Vector3 outward = new Vector3(Mathf.Round(Mathf.Sin(a)), 0f, Mathf.Round(Mathf.Cos(a))), along = new Vector3(outward.z, 0f, -outward.x);
            float half = Mathf.Abs(outward.x) > .5f ? width * .5f : depth * .5f;
            for (int q = 0; q < 4; q++)
            {
                float y = Mathf.Min((mid + .15f + q * .42f) * storey, (n - .6f) * storey), len = storey * (.75f + .2f * (q & 1)), thick = w * (.10f + .02f * q);
                Vector3 at = root + outward * (half * .80f) + along * ((q - 1.5f) * .16f * w) + Vector3.up * y;
                Vector3 up = Vector3.up * (len * .8f) + outward * (len * .55f) + along * (len * .15f * (q - 1.5f));
                mineral.StandIn(-1, "solo", null, LookStandIn.Axes(at, along * thick, up, outward * thick));
            }
        }
    }
}
