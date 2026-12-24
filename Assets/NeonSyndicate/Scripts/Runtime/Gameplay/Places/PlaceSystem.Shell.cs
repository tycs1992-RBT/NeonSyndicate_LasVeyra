using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // Plain rooms for a place whose maker is not done yet (his PlaceParts.Doors[0] is null): a floor on the plinth, a ramp to
    // the gate, the wheel hall, two round rooms and the shrine in one row, boxes for doors. Every beat can be played in them,
    // with the real objects, the real breach and the real keeper. A tall crystal stands in for the landmark. As soon as a maker's
    // place gives a gate, none of this is used.
    public sealed partial class PlaceSystem
    {
        private const float DoorWide = 4f, DoorTall = 4.6f, WallTall = 6f;

        /// <summary>The plan numbers of a plain place: the hall from HallFrom to HallTo, the two round rooms, the kind of object that is its lesson.</summary>
        private struct Plain
        {
            public float HallFrom, HallTo, HallHalf, Breach, Keeper;
            public ObjKind Lesson;
            public Plain(float from, float to, float half, float breach, float keeper, ObjKind lesson)
            {
                HallFrom = from; HallTo = to; HallHalf = half; Breach = breach; Keeper = keeper; Lesson = lesson;
            }
        }

        private static readonly Plain[] Plains =
        {
            new Plain(14f, 44f, 4.5f, 13f, 15f, ObjKind.ColdBrazier), new Plain(6f, 20f, 5f, 13f, 13f, ObjKind.Prism), new Plain(8f, 30f, 6f, 13f, 16f, ObjKind.PullSlab),
            new Plain(6f, 24f, 5f, 12f, 14f, ObjKind.DeadBeacon), new Plain(8f, 36f, 5f, 14f, 15f, ObjKind.ColdBrazier), new Plain(6f, 22f, 6f, 13f, 14f, ObjKind.Prism)
        };

        /// <summary>The families the three locks of the wheel hall show, one row for each place.</summary>
        private static readonly WarFamily[] PlainLocks =
        {
            WarFamily.Glass, WarFamily.Void, WarFamily.Glass, WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Ember, WarFamily.Void, WarFamily.Glass,
            WarFamily.Void, WarFamily.Glass, WarFamily.Void, WarFamily.Glass, WarFamily.Void, WarFamily.Storm, WarFamily.Ember, WarFamily.Storm, WarFamily.Glass
        };

        /// <summary>Builds the plain rooms, one a frame.</summary>
        private static IEnumerator Shell(PlaceSite s, Transform root, PlaceParts parts)
        {
            Plain n = Plains[(int)s.Id];
            float d1 = n.HallTo, breach = d1 + 1f + n.Breach, d2 = breach + n.Breach + 1f, keeper = d2 + 1f + n.Keeper, d3 = keeper + n.Keeper + 1f, end = d3 + 9f;
            float half = Mathf.Max(n.Breach, n.Keeper) + 3f;
            Transform t = new GameObject("Plain rooms").transform;
            t.SetParent(root, false);
            t.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            bool hangs = s.Id == PlaceId.Choir;
            Material stone = Mats.Solid(new Color(0.44f, 0.43f, 0.45f), 0.12f), dark = Mats.Solid(new Color(0.25f, 0.24f, 0.28f), 0.2f);

            parts.BreachCentre = PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0f, breach));
            parts.BreachRadius = n.Breach;
            parts.GuardianCentre = PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0f, keeper));
            parts.GuardianRadius = n.Keeper;
            parts.GuardianSpawn = PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0f, keeper + n.Keeper * 0.5f));
            parts.ShrineSpot = PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0.7f, d3 + 5.5f));
            parts.ShortCutEnd = PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(9f, 0f, -4f));
            parts.Lamps = new[]
            {
                PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0f, -3f)), PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0f, d1 - 3f)),
                PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0f, d2 - 3f))
            };
            parts.Objects = PlainObjects(s, n, breach, keeper, d3);

            // The floor reaches down to the lowest ground, so nothing under the plinth can be seen.
            float deep = hangs ? 3f : 12f;
            Shapes.Box("Floor", t, new Vector3(0f, -deep * 0.5f, (end - 7f) * 0.5f), new Vector3(half * 2f, deep, end + 7f), stone, true);
            if (!hangs)
            {
                GameObject ramp = Shapes.Box("Ramp", t, new Vector3(0f, -3.55f, -17.2f), new Vector3(6f, 1f, 24f), stone, true);
                ramp.transform.localRotation = Quaternion.Euler(-17f, 0f, 0f);
            }
            yield return null;

            // The wheel hall with its fore court behind the gate.
            float middle = n.HallTo * 0.5f;
            for (int side = -1; side <= 1; side += 2)
                Shapes.Box("Hall wall", t, new Vector3(side * (n.HallHalf + 0.5f), WallTall * 0.5f, middle), new Vector3(1f, WallTall, n.HallTo), stone, true);
            Front(t, 0f, n.HallHalf, stone);
            Front(t, d1, n.HallHalf, stone);
            yield return null;
            Round(t, breach, n.Breach, stone);
            Front(t, d2, 3.4f, stone);
            yield return null;
            Round(t, keeper, n.Keeper, stone);
            Front(t, d3, 4f, stone);
            for (int side = -1; side <= 1; side += 2)
                Shapes.Box("Shrine wall", t, new Vector3(side * 4.5f, WallTall * 0.5f, d3 + 4.5f), new Vector3(1f, WallTall, side > 0 ? 3f : 9f), stone, true);
            Shapes.Box("Shrine back", t, new Vector3(0f, WallTall * 0.5f, end), new Vector3(10f, WallTall, 1f), stone, true);
            Shapes.Cyl("Pedestal", t, new Vector3(0f, 0.35f, d3 + 5.5f), new Vector3(1.5f, 0.7f, 1.5f), dark, true);
            yield return null;

            Vector3[] doors = { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, d1), new Vector3(0f, 0f, d2), new Vector3(0f, 0f, d3), new Vector3(4.5f, 0f, d3 + 7f) };
            for (int i = 0; i < doors.Length; i++)
            {
                Transform hinge = new GameObject("Door " + i).transform;
                hinge.SetParent(t, false);
                hinge.localPosition = doors[i];
                hinge.localRotation = i == 4 ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                Shapes.Box("Slab", hinge, new Vector3(0f, DoorTall * 0.5f, 0f), new Vector3(i == 4 ? 3f : DoorWide, DoorTall, 0.5f), dark, true);
                parts.Doors[i] = hinge;
            }
            parts.SetDoor = (door, open) =>
            {
                if (door < 0 || door >= parts.Doors.Length || parts.Doors[door] == null) return;
                parts.Doors[door].GetChild(0).gameObject.SetActive(!open);
            };
            Light[] lights = new Light[3];
            string style = s.Family.ToString().ToLowerInvariant();
            for (int i = 0; i < 3; i++) lights[i] = HearthLook.Lamp(t, t.InverseTransformPoint(parts.Lamps[i]) + new Vector3(1.6f, 3.2f, 0f), LookPower.Light(style), 14f, 2.2f);
            parts.SetDone = done =>
            {
                for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].color = done ? Gold : LookPower.Light(style);
            };
            GameObject mark = PlainFar(s);
            mark.transform.SetParent(t, true);
        }

        /// <summary>A wall across the row with a door way in the middle.</summary>
        private static void Front(Transform t, float z, float half, Material stone)
        {
            float wide = half - DoorWide * 0.5f + 1f;
            for (int side = -1; side <= 1; side += 2)
                Shapes.Box("Jamb", t, new Vector3(side * (DoorWide * 0.5f + wide * 0.5f), WallTall * 0.5f, z), new Vector3(wide, WallTall, 1f), stone, true);
            Shapes.Box("Lintel", t, new Vector3(0f, (WallTall + DoorTall) * 0.5f, z), new Vector3(DoorWide, WallTall - DoorTall, 1f), stone, true);
        }

        /// <summary>Sixteen walls round a room, open toward the gate and toward the shrine.</summary>
        private static void Round(Transform t, float z, float radius, Material stone)
        {
            float wide = 2f * (radius + 0.5f) * Mathf.Tan(Mathf.PI / 16f) + 0.2f;
            for (int i = 0; i < 16; i++)
            {
                if (i == 0 || i == 8) continue;
                float a = i * 22.5f;
                GameObject wall = Shapes.Box("Round wall", t, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * (radius + 0.5f), WallTall * 0.5f, z + Mathf.Cos(a * Mathf.Deg2Rad) * (radius + 0.5f)), new Vector3(wide, WallTall, 1f), stone, true);
                wall.transform.localRotation = Quaternion.Euler(0f, a, 0f);
            }
        }

        private static List<ObjSpot> PlainObjects(PlaceSite s, Plain n, float breach, float keeper, float shrine)
        {
            List<ObjSpot> all = new List<ObjSpot>();
            int first = PlaceRules.FirstId(s.Id);
            Action<ObjKind, WarFamily, Vector3, float, int> put = (kind, family, at, turn, link) =>
                all.Add(new ObjSpot { Kind = kind, Family = family, At = PlacePlanner.ToWorld(s.Origin, s.Yaw, at), Yaw = s.Yaw + turn, Id = first + all.Count + 1, Link = link });
            WarFamily lesson;
            WorldObjectLook.UsualFamily(n.Lesson, out lesson);
            put(n.Lesson, lesson, new Vector3(-4.6f, 0f, -4.5f), 180f, 0);
            for (int i = 0; i < 3; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                put(ObjKind.WheelLock, PlainLocks[(int)s.Id * 3 + i], new Vector3(side * (n.HallHalf - 0.9f), 0f, Mathf.Lerp(n.HallFrom + 1f, n.HallTo - 5f, i / 2f)), side * -90f, 0);
            }
            put(n.Lesson, lesson, new Vector3(n.Keeper * 0.62f, 0f, keeper - n.Keeper * 0.35f), 0f, 0);
            put(n.Lesson, lesson, new Vector3(-n.Keeper * 0.62f, 0f, keeper - n.Keeper * 0.35f), 0f, 0);
            put(ObjKind.Node, s.Family, new Vector3(3f, 0f, shrine + 1.6f), 0f, 0);
            put(ObjKind.Breakable, s.Family, new Vector3(-n.Breach * 0.75f, 0f, breach), 0f, 0);
            put(ObjKind.Breakable, s.Family, new Vector3(n.Breach * 0.75f, 0f, breach), 0f, 0);
            put(ObjKind.EchoChest, s.Family, new Vector3(-3f, 0f, shrine + 7.4f), 180f, 0);
            put(ObjKind.LightCage, WarFamily.Glass, new Vector3(-3f, 0f, shrine + 7.4f), 180f, first + all.Count);
            return all;
        }

        /// <summary>One tall crystal of the family, seen from far away, for a place without a maker's landmark.</summary>
        private static GameObject PlainFar(PlaceSite s)
        {
            GameObject go = new GameObject("Far " + s.Name + " (plain)");
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            string style = s.Family.ToString().ToLowerInvariant();
            HearthLook.Crystal(go.transform, style, 0, new Vector3(-24f, -4f, 46f), Quaternion.Euler(4f, 20f, 6f), 46f, true);
            HearthLook.Crystal(go.transform, style, 1, new Vector3(-20f, -3f, 58f), Quaternion.Euler(-7f, 130f, 9f), 24f, false);
            return go;
        }
    }
}
