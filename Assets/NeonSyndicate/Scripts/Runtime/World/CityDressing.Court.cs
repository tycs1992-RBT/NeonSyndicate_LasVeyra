using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class CityBuilder
    {
        /// <summary>
        /// The carved benches, tables, planters, fountains and rings in place of the old plain shapes, on the same spots. The
        /// boards that hung in the air over the roofs are left out. False: build the old shape.
        /// </summary>
        private bool CourtProp(PropSpot p, Quaternion rot)
        {
            if (!LookKit.On) return false;
            switch (p.Kind)
            {
                case PropKind.Bench:
                    if (!LookCourt.Bench(p.Pos, p.Yaw)) return false;
                    AddBoxCollider(p.Pos + Vector3.up * 0.5f, new Vector3(1.85f, 1f, 0.62f), rot);
                    return true;
                case PropKind.PicnicTable:
                    if (!LookCourt.Table(p.Pos, p.Yaw)) return false;
                    AddBoxCollider(p.Pos + Vector3.up * 0.4f, new Vector3(1.8f, 0.8f, 1.6f), rot);
                    return true;
                case PropKind.Planter:
                    if (!LookCourt.Planter(p.Pos, p.Yaw)) return false;
                    LookBuild.Planter(p.Pos);
                    AddBoxCollider(p.Pos + Vector3.up * 0.4f, new Vector3(1.24f, 0.8f, 1.24f), rot);
                    return true;
                case PropKind.Hoop:
                    if (!LookCourt.Ring(p.Pos, p.Yaw)) return false;
                    AddCapsule(p.Pos, 0.16f, 2.6f);
                    return true;
                case PropKind.Fountain:
                    {
                        float size;
                        if (!LookCourt.Fountain(p.Pos, p.Variant == 1 ? 2.8f : 4.5f, ColliderParent(p.Pos), out size)) return false;
                        // Its basin, bowls and pillar are as solid as they look (LookSolid). The water: eight sides below, two round bowls above.
                        Pool(p.Pos + Vector3.up * (CourtRules.Pool * size), CourtRules.PoolReach * size / Mathf.Cos(Mathf.PI / 8f), 8);
                        foreach (Vector2 bowl in CourtRules.Bowls) Pool(p.Pos + Vector3.up * (bowl.x * size), bowl.y * size, 20);
                        return true;
                    }
                case PropKind.Billboard:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>One flat round of water; with eight sides its corners lie between the axes, like those of the basin.</summary>
        private void Pool(Vector3 at, float radius, int sides)
        {
            MeshBuilder b = Get(at, Mats.Water, 4f);
            for (int i = 0; i < sides; i++)
            {
                Vector3 p = Rim(at, radius, i, sides), q = Rim(at, radius, i + 1, sides);
                b.Triangle(0, at, q, p, Vector3.up, new Vector2(at.x, at.z), new Vector2(q.x, q.z), new Vector2(p.x, p.z));
            }
        }

        private static Vector3 Rim(Vector3 at, float radius, int i, int sides)
        {
            float a = (i + 0.5f) * 2f * Mathf.PI / sides;
            return at + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
        }

        /// <summary>A grown cactus of the same height and collision. False: build the old one.</summary>
        private bool CourtCactus(Vector3 p, int seed)
        {
            if (!LookCourt.Cactus(p, seed)) return false;
            AddCapsule(p, 0.4f, CourtRules.CactusHeight(seed));
            return true;
        }
    }
}
