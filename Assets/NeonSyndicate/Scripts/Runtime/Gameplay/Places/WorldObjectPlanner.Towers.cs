using UnityEngine;

namespace NeonSyndicate
{
    // Everything high up: 36 groups of one to three rock towers with a way up (a lift, a mirror stair, an anchor ring), a way
    // across (a bridge that grows, a slab that comes when it is pulled) and something worth it at the end. The roofs of the
    // city carry crowns and vaults, so the towers stand on the ground between the houses there too. And the twelve arches
    // whose keystone falls into a ramp.
    public static partial class WorldObjectPlanner
    {
        /// <summary>
        /// One row for each group, five signs: the way up (L lift, S stair, R ring), + when a ring leads up on another side too,
        /// the towers (1 one, B two with a bridge, F two with a slab, T three with both), the land, and what waits on the last
        /// tower (C cage of light, W wheel lock, N node, F cold brazier).
        /// </summary>
        private static readonly string[] Groups =
        {
            "L+T0W", "S+B0N", "L-B0C", "R-10N", "S-F0W", "L+B0F", "R-F0C", "S+10N",
            "L+B1W", "S-F1N", "L-B1C", "R-B1N", "S+11F",
            "L+T2W", "S+B2C", "L-F2N", "S+B2W", "R-12N", "L-B2F",
            "S+B3C", "L+F3W", "S-B3N", "L+13F", "R-B3N", "S+T3W",
            "L-B4W", "S-F4C", "L-F4N", "S-B4F",
            "L+T6W", "S-F6C", "L-16W", "S-16N", "L-16N", "R-16F", "L-16C"
        };

        /// <summary>From the middle of a tower to the edge of the slab on it, to the middle of that slab, to what stands on it.</summary>
        private const float Edge = WorldObjectRock.TowerFoot, Mid = WorldObjectRock.SlabOut, Stand = 2.4f;
        /// <summary>A bridge is this much longer than the gap it crosses, so it lies on the far edge.</summary>
        private const float BridgeOver = 1f;
        /// <summary>The slabs on one tower lie a hair under each other, so no two faces share a height.</summary>
        private const float Hair = 0.015f;

        /// <summary>The numbers of a group within the kinds it uses.</summary>
        private struct GroupNumbers { public int Lift, Stair, Ring, Bridge, Ferry, Cage, Wheel, Node, Fire; }

        private static void Climbs(Work w)
        {
            GroupNumbers next = new GroupNumbers();
            for (int g = 0; g < Groups.Length; g++)
            {
                string row = Groups[g];
                GroupNumbers n = next;
                // The numbers run on whether a group finds its ground or not, so an id never moves.
                if (row[0] == 'L') next.Lift++; else if (row[0] == 'S') next.Stair++; else next.Ring++;
                if (row[1] == '+') next.Ring++;
                if (row[2] == 'B' || row[2] == 'T') next.Bridge++;
                if (row[2] == 'F' || row[2] == 'T') next.Ferry++;
                if (row[4] == 'C') next.Cage++; else if (row[4] == 'W') next.Wheel++; else if (row[4] == 'N') next.Node++; else next.Fire++;
                int land = Digit(row, 3);
                ObjKind way = row[0] == 'L' ? ObjKind.DeadLift : row[0] == 'S' ? ObjKind.MirrorStair : ObjKind.AnchorRing;
                int first = way == ObjKind.DeadLift ? n.Lift : way == ObjKind.MirrorStair ? n.Stair : n.Ring;
                Seek(w, way, first, land, land == City ? By.Street : By.Land, 2.9f, (d, r, at, yaw) => Climb(w, d, r, row, n, way, first, at, yaw));
            }
        }

        private static void Climb(Work w, Draft d, GRand r, string row, GroupNumbers n, ObjKind way, int first, Vector3 at, float yaw)
        {
            Vector3 front = MathUtil.DirFromYaw(yaw), right = new Vector3(front.z, 0f, -front.x), toward, tower;
            float top, turned = yaw;
            switch (way)
            {
                case ObjKind.DeadLift:
                    top = at.y + r.Range(12f, 16f);
                    tower = at - front * (Edge + 2.35f);
                    toward = front;
                    d.Foot(at, 2.9f, 0.4f);
                    d.Foot(at + front * 4.4f, 1.8f, 0.9f);
                    break;
                case ObjKind.MirrorStair:
                    top = at.y + WorldObjectTable.StairHigh;
                    tower = at + right * (11.65f + Edge) + front * 0.72f;
                    toward = -right;
                    turned = yaw - 90f;
                    d.Foot(at, yaw, 0f, 0.6f, 2.4f, 0.4f);
                    d.Foot(at, yaw, 4f, 0.7f, 1.8f, 0.8f);
                    d.Foot(at, yaw, 7.5f, 0.7f, 1.8f, 1f);
                    break;
                default:
                    top = at.y + r.Range(9f, 13f);
                    tower = at - front * Edge;
                    toward = front;
                    d.Foot(at + front * 4.6f, 2.6f, 0.9f);
                    break;
            }
            // The next tower stands more or less on the far side of the way up, a second ring at a right angle to both.
            float turn = r.Range(130f, 230f), ring = turned + (turn > 180f ? 90f : -90f);
            int slabs = 0, link = -1;
            Tower(w, d, tower, top, turned, ref slabs);
            if (row[1] == '+')
            {
                Slab(d, tower, top, ring, ref slabs);
                Ring(d, n.Ring, tower, top, ring);
                Vector3 below = tower + MathUtil.DirFromYaw(ring) * (Edge + 4.6f);
                d.Foot(below, 2.2f, 1.4f);
            }
            Vector3 last = tower, from = toward;
            if (row[2] == 'B' || row[2] == 'T')
            {
                last = Bridge(w, d, n.Bridge, tower, top, turned + turn, ref slabs);
                from = -MathUtil.DirFromYaw(turned + turn);
                link = FirstOf(ObjKind.BridgeSeed) + n.Bridge;
            }
            if (row[2] == 'F' || row[2] == 'T')
            {
                bool three = row[2] == 'T';
                if (three) slabs = 1;
                float over = turned + turn + (three ? r.Range(-50f, 50f) : 0f);
                last = Ferry(w, d, r, n.Ferry, last, top, over, ref slabs);
                from = -MathUtil.DirFromYaw(over);
                if (!three) link = FirstOf(ObjKind.Breakable) + FerryUrns + n.Ferry;
            }
            int prize = Prize(d, row[4], n, last, from, top);
            // A lift goes as high as the thing it is linked to stands.
            if (way == ObjKind.DeadLift) d.Thing(way, first, WarFamily.Storm, at, yaw, link > 0 ? link : prize, true);
            else if (way == ObjKind.MirrorStair) d.Thing(way, first, WarFamily.Glass, at, yaw);
            else Ring(d, first, tower, top, yaw);
        }

        // ------------------------------------------------------------------ the parts

        /// <summary>A rock tower whose flat top ends just under a height, with one slab on it.</summary>
        private static void Tower(Work w, Draft d, Vector3 c, float top, float yaw, ref int slabs)
        {
            c.y = w.Ground.Lowest(c, Edge) - 0.35f;
            if (w.Ground.High(c, false) > top - 5f) d.Bad = true;
            d.Rock(ObjRockKind.Tower, c, yaw + 37f * d.Rocks.Count, top - 0.04f - c.y, Mathf.RoundToInt(c.x * 3f + c.z * 5f));
            d.Foot(c, Edge + 0.4f, 1.8f);
            slabs = 0;
            Slab(d, c, top, yaw, ref slabs);
        }

        /// <summary>A carved slab that juts out of the top of a tower on one side.</summary>
        private static void Slab(Draft d, Vector3 tower, float top, float yaw, ref int slabs)
        {
            Vector3 p = tower + MathUtil.DirFromYaw(yaw) * Mid;
            p.y = top - Hair * slabs++;
            d.Rock(ObjRockKind.Slab, p, yaw, 0f, 0);
        }

        /// <summary>A ring under the edge of a slab; its bracket reaches up to the top.</summary>
        private static void Ring(Draft d, int n, Vector3 tower, float top, float yaw)
        {
            Vector3 p = tower + MathUtil.DirFromYaw(yaw) * Edge;
            p.y = top - 2f;
            d.Thing(ObjKind.AnchorRing, n, WarFamily.Void, p, yaw);
        }

        /// <summary>The bud at the edge of one tower and the tower its bridge reaches. Gives back the middle of that one.</summary>
        private static Vector3 Bridge(Work w, Draft d, int n, Vector3 from, float top, float yaw, ref int slabs)
        {
            Vector3 way = MathUtil.DirFromYaw(yaw), seed = from + way * Edge, to = from + way * (Edge * 2f + WorldObjectTable.BridgeLong - BridgeOver);
            Slab(d, from, top, yaw, ref slabs);
            seed.y = top;
            d.Thing(ObjKind.BridgeSeed, n, WarFamily.Glass, seed, yaw);
            Below(w, d, from, way, Edge + 2f, Edge + WorldObjectTable.BridgeLong - 2f, 1.9f, top);
            Tower(w, d, to, top, yaw + 180f, ref slabs);
            return to;
        }

        /// <summary>
        /// Two towers with a floating slab between them. It waits at the far one; a pull of Void brings it over. The urn on the
        /// near tower marks how far it comes: five metres before it.
        /// </summary>
        private static Vector3 Ferry(Work w, Draft d, GRand r, int n, Vector3 from, float top, float yaw, ref int slabs)
        {
            const float half = WorldObjectRock.SlabHalf + 0.05f, inside = 5f - half;
            float travel = r.Range(12f, 18f), far = Edge * 2f + half * 2f + travel;
            Vector3 way = MathUtil.DirFromYaw(yaw), to = from + way * far, slab = to - way * (Edge + half), urn = from + way * (Edge - inside);
            Slab(d, from, top, yaw, ref slabs);
            slab.y = top;
            urn.y = top;
            d.Thing(ObjKind.Breakable, FerryUrns + n, Local(urn), urn, yaw + 180f);
            d.Thing(ObjKind.PullSlab, n, WarFamily.Void, slab, yaw + 180f, FirstOf(ObjKind.Breakable) + FerryUrns + n);
            Below(w, d, from, way, Edge + 3f, far - Edge - 3f, 3f, top);
            Tower(w, d, to, top, yaw + 180f, ref slabs);
            return to;
        }

        /// <summary>The way over a gap: nothing may stand up into it. The land under it stays as it is.</summary>
        private static void Below(Work w, Draft d, Vector3 from, Vector3 way, float a, float b, float room, float top)
        {
            for (float along = a; along <= b; along += room * 1.6f)
            {
                Vector3 p = from + way * along;
                if (w.Ground.High(p, false) > top - 4f) d.Bad = true;
                d.Foot(p, room, 99f);
            }
        }

        /// <summary>What waits on the last tower, looking at him as he comes. Gives back an id that stands exactly on the top.</summary>
        private static int Prize(Draft d, char what, GroupNumbers n, Vector3 tower, Vector3 from, float top)
        {
            Vector3 p = tower + from * Stand;
            float yaw = MathUtil.YawOf(from);
            p.y = top;
            switch (what)
            {
                case 'C':
                    d.Thing(ObjKind.LightCage, n.Cage, Local(p), p, yaw, FirstOf(ObjKind.EchoChest) + CageChests + n.Cage);
                    d.Thing(ObjKind.EchoChest, CageChests + n.Cage, Local(p), p, yaw);
                    return FirstOf(ObjKind.EchoChest) + CageChests + n.Cage;
                case 'W':
                    d.Thing(ObjKind.WheelLock, n.Wheel, (WarFamily)(n.Wheel & 3), p + from * 0.9f, yaw, FirstOf(ObjKind.EchoChest) + WheelChests + n.Wheel);
                    d.Thing(ObjKind.EchoChest, WheelChests + n.Wheel, Local(p), p - from * 0.85f, yaw);
                    return FirstOf(ObjKind.EchoChest) + WheelChests + n.Wheel;
                case 'N':
                    d.Thing(ObjKind.Node, TopNodes + n.Node, Local(p), p, yaw);
                    return FirstOf(ObjKind.Node) + TopNodes + n.Node;
                default:
                    d.Thing(ObjKind.ColdBrazier, n.Fire, WarFamily.Ember, p, yaw);
                    return FirstOf(ObjKind.ColdBrazier) + n.Fire;
            }
        }

        // ------------------------------------------------------------------ arches

        /// <summary>An arch whose keystone falls into a ramp up to a ledge with a crystal node.</summary>
        private static void Arches(Work w)
        {
            for (int i = 0; i < KeystoneLands.Length; i++)
            {
                int n = i;
                Seek(w, ObjKind.Keystone, n, Digit(KeystoneLands, n), By.Land, 3.4f, (d, r, at, yaw) =>
                {
                    const float ledge = 4.95f;
                    Vector3 front = MathUtil.DirFromYaw(yaw), tower = at - front * (ledge + Edge);
                    int slabs = 0;
                    float top = at.y + WorldObjectTable.RampHigh;
                    d.Thing(ObjKind.Keystone, n, WarFamily.Void, at, yaw, FirstOf(ObjKind.Node) + ArchNodes + n);
                    d.Foot(at, yaw, 0f, 2.6f, 3.4f, 0.5f);
                    d.Foot(at, yaw, 0f, -1.6f, 3.4f, 0.5f);
                    d.Foot(at, yaw, 0f, 7f, 2f, 0.9f);
                    Tower(w, d, tower, top, yaw, ref slabs);
                    Vector3 p = tower + front * Stand;
                    p.y = top;
                    d.Thing(ObjKind.Node, ArchNodes + n, Local(p), p, yaw);
                });
            }
        }
    }
}
