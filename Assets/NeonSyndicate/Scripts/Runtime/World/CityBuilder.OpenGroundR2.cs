using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class CityBuilder
    {
        private static readonly string[] GardenTreesR2 = { "tree_1", "tree_2", "tree_3", "jacaranda", "tree_1", "tree_3", "island" };
        private static readonly string[] GardenLowR2 = { "bush_1", "bush_2", "shrub_1", "fern_1", "periwinkle_1", "celandine_1", "fern_1", "bush_2" };

        /// <summary>
        /// Plants the garden on the giant's old ground: trees in loose groves with the views along the paths kept free,
        /// low plants, mossy rocks, a round square with a crystal spring stone, benches, lamps and the slot machines.
        /// </summary>
        private void BuildOpenGardenR2()
        {
            RectF g = L.OpenGardenR2;
            if (!g.Valid) return;
            GRand r = new GRand(L.Seed * 31 + 2312);
            Vector3 heart = L.GardenHeartR2;
            Material paving = GothicRealmMaterials04OB.For("paving");
            float top = CityLayout.CurbHeight + 0.016f, radius = L.GardenHeartRadiusR2;
            // The round square: one flush disc of paving with its own collision.
            Get(heart, paving, 3f).Cylinder(0, new Vector3(heart.x, 0f, heart.z), radius, radius, top, 28, Quaternion.identity, true, UVMode.World);
            AddBoxCollider(new Vector3(heart.x, top - 0.15f, heart.z), new Vector3(radius * 1.42f, 0.3f, radius * 1.42f), Quaternion.identity);
            AddBoxCollider(new Vector3(heart.x, top - 0.15f, heart.z), new Vector3(radius * 1.42f, 0.3f, radius * 1.42f), Quaternion.Euler(0f, 45f, 0f));
            // The spring stone in the middle: low enough to look over, bright enough to walk to.
            LookField.Add("outcrop_1", LookBuild.Rock(heart), LookStandIn.Frame(heart + Vector3.up * 0.02f, 24f, new Vector3(3.6f, 1.1f, 3.4f)));
            LookField.Add("cluster_2", "violet", LookStandIn.Frame(heart + new Vector3(0.15f, 0.55f, -0.1f), 40f, new Vector3(2.1f, 2.6f, 2.1f)));
            LookField.Add("cluster_4", "teal", LookStandIn.Frame(heart + new Vector3(-1.1f, 0.35f, 0.8f), 160f, new Vector3(1.1f, 1.3f, 1.1f)));
            AddCapsule(heart, 1.35f, 2.7f);
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                Vector3 seat = heart + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (radius - 1.6f);
                if (OnGardenWay(seat, 0.4f)) continue;
                BuildProp(new PropSpot { Kind = i % 3 == 2 ? PropKind.Planter : PropKind.Bench, Pos = new Vector3(seat.x, top, seat.z), Yaw = i * 60f + 210f, Variant = i });
            }
            // Lamps along the walks, alternating sides.
            int lamp = 0;
            foreach (RealmRoute04OB route in L.RealmRoutes04OB)
            {
                if (!route.Id.StartsWith(OpenGroundR2.PathId, System.StringComparison.Ordinal)) continue;
                for (int i = 1; i < route.Points.Count; i++)
                {
                    Vector3 a = route.Points[i - 1], d = MathUtil.Flat(route.Points[i] - a);
                    float length = d.magnitude;
                    if (length < 1f) continue;
                    d /= length;
                    Vector3 side = MathUtil.RightOf(d);
                    for (float at = i == 1 ? 14f : 6f; at < length - 3f; at += 19f)
                    {
                        float s = (lamp++ & 1) == 0 ? 1f : -1f;
                        Vector3 p = a + d * at + side * (s * (route.Width * 0.5f + 0.7f));
                        p.y = 0f;
                        if (!GardenFree(p, g, 0.9f, 0f)) continue;
                        LanternR2(p);
                        if (lamp % 2 == 0) BuildProp(new PropSpot { Kind = PropKind.Bench, Pos = p + d * 2.4f + side * (s * 0.2f), Yaw = Mathf.Atan2(-side.x * s, -side.z * s) * Mathf.Rad2Deg, Variant = lamp });
                    }
                }
            }
            // Groves: more trees toward the long sides, open lawn near the paths.
            List<Vector3> trees = new List<Vector3>();
            for (int tries = 0; tries < 900 && trees.Count < 46; tries++)
            {
                Vector3 p = new Vector3(r.Range(g.X0 + 2f, g.X1 - 2f), 0f, r.Range(g.Z0 + 2f, g.Z1 - 2f));
                float edge = Mathf.Min(Mathf.Min(p.x - g.X0, g.X1 - p.x), Mathf.Min(p.z - g.Z0, g.Z1 - p.z));
                if (r.Range(0f, 1f) < Mathf.Clamp01(edge / 60f) * 0.75f) continue;
                if (!GardenFree(p, g, 2.6f, 3.4f)) continue;
                bool crowded = false;
                foreach (Vector3 t in trees) if (MathUtil.FlatDistance(t, p) < 7.2f) { crowded = true; break; }
                if (crowded) continue;
                trees.Add(p);
                string part = GardenTreesR2[trees.Count % GardenTreesR2.Length];
                float size = part == "jacaranda" ? r.Range(0.62f, 0.8f) : r.Range(0.95f, 1.35f);
                if (!LookField.Add(part, "", LookStandIn.Frame(p - Vector3.up * 0.05f, r.Range(0f, 360f), Vector3.one * size))) { Tree(p, trees.Count * 37); continue; }
                AddCapsule(p, 0.28f * size, 3.2f * size);
            }
            // Low plants gather at the feet of the trees and along the walks.
            int low = 0;
            for (int tries = 0; tries < 1500 && low < 210; tries++)
            {
                Vector3 p;
                if (tries % 3 != 0 && trees.Count > 0)
                {
                    float a = r.Range(0f, Mathf.PI * 2f), away = r.Range(0.9f, 3.6f);
                    p = trees[tries % trees.Count] + new Vector3(Mathf.Cos(a) * away, 0f, Mathf.Sin(a) * away);
                }
                else p = new Vector3(r.Range(g.X0, g.X1), 0f, r.Range(g.Z0, g.Z1));
                if (!GardenFree(p, g, 0.45f, 1.2f)) continue;
                low++;
                string part = GardenLowR2[(low * 5 + tries) % GardenLowR2.Length];
                float size = part[0] == 'b' ? r.Range(0.6f, 1.05f) : r.Range(0.85f, 1.5f);
                LookField.Add(part, "", LookStandIn.Frame(p - Vector3.up * 0.03f, r.Range(0f, 360f), Vector3.one * size));
            }
            // Mossy rocks, and a few small crystals that grew out of the old foundations.
            int stones = 0;
            for (int tries = 0; tries < 400 && stones < 20; tries++)
            {
                Vector3 p = new Vector3(r.Range(g.X0 + 3f, g.X1 - 3f), 0f, r.Range(g.Z0 + 3f, g.Z1 - 3f));
                if (!GardenFree(p, g, 1.6f, 2.6f)) continue;
                bool crowded = false;
                foreach (Vector3 t in trees) if (MathUtil.FlatDistance(t, p) < 2.6f) { crowded = true; break; }
                if (crowded) continue;
                stones++;
                bool crystal = stones % 4 == 0;
                float w = crystal ? r.Range(1.0f, 1.7f) : r.Range(1.2f, 3.2f), h = crystal ? r.Range(1.2f, 2.4f) : r.Range(0.6f, 1.5f);
                string part = crystal ? (stones % 8 == 0 ? "cluster_4" : "cluster_1") : "rock_" + (1 + stones % 8);
                LookField.Add(part, crystal ? (stones % 8 == 0 ? "teal" : "violet") : LookBuild.Rock(p), LookStandIn.Frame(p - Vector3.up * 0.06f, r.Range(0f, 360f), new Vector3(w, h, w * r.Range(0.8f, 1.15f))));
                AddCapsule(p, w * 0.36f, Mathf.Max(h, w * 0.75f));
            }
            SlotRowR2();
        }

        private bool OnGardenWay(Vector3 p, float room)
        {
            foreach (RealmRoute04OB route in L.RealmRoutes04OB)
            {
                if (!route.Id.StartsWith(OpenGroundR2.PathId, System.StringComparison.Ordinal)) continue;
                for (int i = 1; i < route.Points.Count; i++)
                    if (CityLayout.SegmentDistance04OC(p, route.Points[i - 1], route.Points[i]) < route.Width * 0.5f + room) return true;
            }
            return false;
        }

        /// <summary>True when something may stand here: inside the garden, off the walks, clear of the hall, services and finds.</summary>
        private bool GardenFree(Vector3 p, RectF garden, float radius, float room)
        {
            if (!garden.Inset(-3f).Contains(p.x, p.z) || OpenGroundR2.OnPath(L, p, Mathf.Max(0.3f, room))) return false;
            if (L.IsInsideBuilding(p, radius + 1.2f)) return false;
            foreach (Poi poi in L.Pois) if (MathUtil.FlatDistance(poi.Position, p) < 4f + radius) return false;
            foreach (Vector3 chip in L.DataChipSpots) if (MathUtil.FlatDistance(chip, p) < 2.5f + radius) return false;
            foreach (Vector3 bay in L.ParkingSpots) if (MathUtil.FlatDistance(bay, p) < 3.4f + radius) return false;
            return true;
        }

        /// <summary>A knee-high stone lantern with a warm light in it.</summary>
        private void LanternR2(Vector3 p)
        {
            Material stone = GothicRealmMaterials04OB.For("stone");
            Get(p, stone, 1f).Cylinder(0, p, 0.2f, 0.13f, 1.05f, 8, Quaternion.identity, true, UVMode.World);
            Get(p, Mats.Emissive(new Color(1f, 0.74f, 0.42f), 2.2f), 1f).Box(0, p + Vector3.up * 1.2f, new Vector3(0.2f, 0.26f, 0.2f), Quaternion.identity, UVMode.Unit);
            Get(p, stone, 1f).Box(0, p + Vector3.up * 1.38f, new Vector3(0.4f, 0.09f, 0.4f), Quaternion.identity, UVMode.World);
            AddCapsule(p, 0.2f, 1.4f);
        }

        /// <summary>Four slot machines under the hall's street wall, right behind the slots mark on the map.</summary>
        private void SlotRowR2()
        {
            foreach (Poi poi in L.Pois)
            {
                if (poi.Type != PoiType.Slots || poi.Name != OpenGroundR2.GiantName + " Slots") continue;
                Vector3 back = -poi.Facing.normalized, right = MathUtil.RightOf(poi.Facing);
                Quaternion rot = Quaternion.LookRotation(poi.Facing, Vector3.up);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = poi.Position + back * 5.4f + right * (i * 1.15f - 0.6f);
                    p.y = CityLayout.CurbHeight;
                    Get(p, Mats.DarkMetal, 1f).Box(0, p + Vector3.up * 0.95f, new Vector3(0.82f, 1.9f, 0.7f), rot, UVMode.Unit);
                    Get(p, Mats.Emissive(new Color(1f, 0.72f, 0.2f), 1.8f), 1f).Box(0, p + Vector3.up * 1.32f + poi.Facing * 0.36f, new Vector3(0.6f, 0.42f, 0.03f), rot, UVMode.Unit);
                    Get(p, Mats.Neon(i * 2), 1f).Box(0, p + Vector3.up * 1.98f + poi.Facing * 0.1f, new Vector3(0.82f, 0.14f, 0.4f), rot, UVMode.Unit);
                    Get(p, Mats.Metal, 1f).Box(0, p + Vector3.up * 1.05f + right * 0.47f, new Vector3(0.06f, 0.5f, 0.06f), rot, UVMode.Unit);
                    AddBoxCollider(p + Vector3.up * 0.95f, new Vector3(0.82f, 1.9f, 0.7f), rot);
                }
            }
        }
    }
}
