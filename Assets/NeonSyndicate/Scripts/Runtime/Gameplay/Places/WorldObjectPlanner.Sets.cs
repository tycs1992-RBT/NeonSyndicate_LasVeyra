using UnityEngine;

namespace NeonSyndicate
{
    // The things that stand on the ground: rooms behind a door, arches, beams with their locks, held chests, single things.
    // Every thing looks to +z of its own frame; what it guards stands behind it.
    public static partial class WorldObjectPlanner
    {
        /// <summary>The crystal family of the land at a point: Void in Redspire, Storm in the Dune Sea, Ember in the Steppe and on the Strip, Glass everywhere else.</summary>
        private static WarFamily Local(Vector3 p)
        {
            switch (LandOf(p))
            {
                case 0: return WarFamily.Void;
                case 1: return WarFamily.Storm;
                case 3: return WarFamily.Ember;
                case City: return LandmarkRules.FamilyAt(p.x, p.z);
                default: return WarFamily.Glass;
            }
        }

        private static Vector3 Behind(Vector3 at, float yaw, float back, float side = 0f) { return PlacePlanner.ToWorld(at, yaw, new Vector3(side, 0f, -back)); }

        // ------------------------------------------------------------------ rooms

        /// <summary>
        /// The small stone rooms: 22 behind glass doors with a chest in each, 56 behind hedges, gates and cracked walls with an
        /// urn or, in every seventh, a crystal node.
        /// </summary>
        private static void Rooms(Work w)
        {
            for (int n = 0; n < 22; n++) Room(w, ObjKind.GlassDoor, n, n < 14 ? 0 : City, n < 14 ? By.Site : By.Street, 0, ObjKind.EchoChest, DoorChests + n);
            for (int n = 0; n < 16; n++) Room(w, ObjKind.ThornHedge, n, n < 9 ? 3 : City, n < 9 ? By.Land : By.Street, 0, n);
            for (int n = 0; n < 14; n++) Room(w, ObjKind.DeadGate, n, n < 8 ? 0 : Canal, n < 8 ? By.Keep : By.Bed, n, 16 + n);
            for (int n = 0; n < CrackedLands.Length; n++) Room(w, ObjKind.CrackedWall, n, Digit(CrackedLands, n), Digit(CrackedLands, n) == City ? By.Street : By.Land, 0, 30 + n);
        }

        private static void Room(Work w, ObjKind door, int n, int land, By by, int which, int number)
        {
            bool node = number % 7 == 6;
            Room(w, door, n, land, by, which, node ? ObjKind.Node : ObjKind.Breakable, node ? RoomNodes + number / 7 : RoomUrns + number - number / 7);
        }

        private static void Room(Work w, ObjKind door, int n, int land, By by, int which, ObjKind inside, int m)
        {
            Seek(w, door, n, land, by, 3f, (d, r, at, yaw) => Room(w, d, door, n, at, yaw, inside, m), which);
        }

        private static void Room(Work w, Draft d, ObjKind door, int n, Vector3 at, float yaw, ObjKind inside, int m)
        {
            // Under a roof nobody can feel for the ground later: the plan says how high it lies there.
            Vector3 deep = PlacePlanner.ToWorld(at, yaw, WorldObjectRock.Inside(0f));
            deep.y = w.Ground.High(deep, d.Bed);
            d.Thing(door, n, Local(at), at, yaw, FirstOf(inside) + m);
            d.Thing(inside, m, Local(at), deep, yaw);
            d.Rock(ObjRockKind.Room, at, yaw, 0f, FirstOf(door) + n);
            d.Foot(at, yaw, 0f, -3.5f, 5.6f, 0.45f);
            d.Foot(at, yaw, 0f, 3f, 2.2f, 0.6f);
        }

        /// <summary>The wall over the Underheart: as near to its stair as there is ground for a room.</summary>
        private static void Deep(Work w)
        {
            const int n = 26;
            Vector3 stair = w.Ask.Stair.Width > 0.5f ? w.Ask.Stair.Center(0f) : w.Ask.City.RealmCourt04OB;
            Seek(w, ObjKind.CrackedWall, n, City, By.Point, 3f, (d, r, at, yaw) => Room(w, d, ObjKind.CrackedWall, n, at, yaw, ObjKind.EchoChest, Deepcoil - FirstOf(ObjKind.EchoChest)), 0, stair, 420f);
        }

        // ------------------------------------------------------------------ beams, held chests

        /// <summary>A prism that has to be turned one to four times until its beam rests on the lock before a chest.</summary>
        private static void Beams(Work w)
        {
            for (int i = 0; i < BeamLands.Length; i++)
            {
                int n = i, land = Digit(BeamLands, n);
                Seek(w, ObjKind.BeamLock, n, land, By.Land, 3f, (d, r, at, yaw) =>
                {
                    float far = r.Range(8f, 12f), turn = yaw + r.Range(-35f, 35f);
                    Vector3 way = MathUtil.DirFromYaw(turn), prism = at + way * far;
                    prism.y = w.Ground.High(prism, false);
                    if (Mathf.Abs(prism.y - at.y) > 0.8f) d.Bad = true;
                    d.Thing(ObjKind.BeamLock, n, Local(at), at, yaw, FirstOf(ObjKind.EchoChest) + BeamChests + n, true);
                    d.Thing(ObjKind.EchoChest, BeamChests + n, Local(at), Behind(at, yaw, 1.9f), yaw, -1, true);
                    d.Thing(ObjKind.Prism, n, Local(at), prism, turn + 180f + 45f * r.Range(1, 5), FirstOf(ObjKind.BeamLock) + n, true);
                    d.Foot(at, yaw, 0f, -0.9f, 2.6f);
                    d.Foot(prism, 1.6f);
                    for (float along = 3f; along < far - 1f; along += 2f) d.Foot(at + way * along, 0.8f, 1f);
                });
            }
        }

        private static void Holds(Work w)
        {
            // Ice: twelve in the snow, six on the bed of the canal.
            for (int i = 0; i < 18; i++)
            {
                int n = i;
                bool bed = n >= 12;
                Seek(w, ObjKind.IcePlug, n, bed ? Canal : 4, bed ? By.Bed : By.Land, 2.6f, (d, r, at, yaw) => Caged(d, ObjKind.IcePlug, n, IceChests + n, at, yaw, !bed, false));
            }
            // Three posts before a chest.
            for (int i = 0; i < PostLands.Length; i++)
            {
                int n = i, land = Digit(PostLands, n);
                Seek(w, ObjKind.ChainPosts, n, land, land == City ? By.Street : By.Land, 3f, (d, r, at, yaw) => Before(d, ObjKind.ChainPosts, n, PostChests + n, at, yaw, 3.4f, true, r));
            }
            // Six wheel locks on the ground (ten stand on towers): three in the city, one on the bed of the canal, two in the lands.
            const string wheels = "666513";
            for (int i = 0; i < wheels.Length; i++)
            {
                int n = 10 + i, land = Digit(wheels, i);
                Seek(w, ObjKind.WheelLock, n, land, land == Canal ? By.Bed : land == City ? By.Street : By.Land, 2.4f, (d, r, at, yaw) => Before(d, ObjKind.WheelLock, n, WheelChests + n, at, yaw, 2.4f, land != Canal, r));
            }
            // Six cages of light that stand only in the Veil (eight are on towers).
            for (int i = 0; i < 6; i++)
            {
                int n = 8 + i;
                Seek(w, ObjKind.LightCage, n, City, By.Street, 2.4f, (d, r, at, yaw) => Caged(d, ObjKind.LightCage, n, CageChests + n, at, yaw, true, true));
            }
        }

        /// <summary>A chest inside of what holds it.</summary>
        private static void Caged(Draft d, ObjKind cage, int n, int chest, Vector3 at, float yaw, bool wild, bool veil)
        {
            d.Thing(cage, n, Local(at), at, yaw, FirstOf(ObjKind.EchoChest) + chest, wild, veil);
            d.Thing(ObjKind.EchoChest, chest, Local(at), at, yaw, -1, wild, veil);
            d.Foot(at, 2.4f);
        }

        /// <summary>A chest right behind what holds it. A wheel lock shows a family by its number.</summary>
        private static void Before(Draft d, ObjKind hold, int n, int chest, Vector3 at, float yaw, float room, bool wild, GRand r)
        {
            WarFamily shown = hold == ObjKind.WheelLock ? (WarFamily)(n & 3) : Local(at);
            d.Thing(hold, n, shown, at, yaw, FirstOf(ObjKind.EchoChest) + chest, wild);
            d.Thing(ObjKind.EchoChest, chest, Local(at), Behind(at, yaw, 1.9f), yaw, -1, wild);
            d.Foot(at, yaw, 0f, -0.8f, room);
        }

        // ------------------------------------------------------------------ single things

        private static void Singles(Work w)
        {
            Vector3[] steles = new Vector3[SteleText.Count];
            for (int i = 0; i < SteleText.Count; i++)
            {
                int n = i, land = Digit(SteleLands, n);
                // The text about Hearthspire stands near home, the others anywhere in their land.
                bool home = n == 11;
                if (Seek(w, ObjKind.Stele, n, land, home ? By.Point : land == City ? By.Street : By.Land, 2f, (d, r, at, yaw) =>
                {
                    d.Thing(ObjKind.Stele, n, Local(at), at, yaw, -1, true);
                    d.Foot(at, yaw, 0f, 0.8f, 1.9f);
                }, 0, w.Ask.City.RealmCourt04OB, 260f)) steles[n] = w.Of[(int)ObjKind.Stele][w.Of[(int)ObjKind.Stele].Count - 1];
            }
            // The first six fires burn on towers. Eight at the keeps, six beside steles, four at wild places, six in the city.
            for (int i = 6; i < 30; i++)
            {
                int n = i;
                By by = n < 14 ? By.Keep : n < 20 ? By.Point : n < 24 ? By.Site : By.Street;
                if (by == By.Point && steles[n - 14] == Vector3.zero) continue;
                One(w, ObjKind.ColdBrazier, n, by == By.Street ? City : 0, by, 1.4f, n - 6, by == By.Point ? steles[n - 14] : Vector3.zero, 9f);
            }
            for (int n = 0; n < 14; n++) One(w, ObjKind.WaxSeal, n, n < 7 ? 0 : City, n < 7 ? By.Site : By.Street, 1.5f);
            for (int n = 0; n < BeaconLands.Length; n++)
            {
                int land = Digit(BeaconLands, n);
                // The one of the canal stands over it, where a bridge of the realm is near.
                if (land == Canal) One(w, ObjKind.DeadBeacon, n, City, By.Point, 1.8f, 0, new Vector3(-360f, 0f, CityLayout.CanalZ + 46f), 240f);
                else One(w, ObjKind.DeadBeacon, n, land, land == City ? By.Street : By.Land, 1.8f);
            }
            for (int i = 0; i < BoulderLands.Length; i++)
            {
                int n = i;
                Seek(w, ObjKind.HollowBoulder, n, Digit(BoulderLands, n), By.Land, 2.4f, (d, r, at, yaw) =>
                {
                    d.Thing(ObjKind.HollowBoulder, n, Local(at), at, yaw, FirstOf(ObjKind.Node) + BoulderNodes + n, true);
                    d.Thing(ObjKind.Node, BoulderNodes + n, Local(at), at, yaw, -1, true);
                    d.Foot(at, 2.3f, 0.7f);
                });
            }
        }

        private static void Nodes(Work w)
        {
            for (int n = 0; n < NodeLands.Length; n++) One(w, ObjKind.Node, FreeNodes + n, Digit(NodeLands, n), Digit(NodeLands, n) == City ? By.Street : By.Land, 1.2f);
        }

        private static void One(Work w, ObjKind k, int n, int land, By by, float room, int which = 0, Vector3 round = default(Vector3), float far = 0f)
        {
            Seek(w, k, n, land, by, room, (d, r, at, yaw) =>
            {
                d.Thing(k, n, Local(at), at, yaw, -1, true);
                d.Foot(at, room, 0.6f);
            }, which, round, far);
        }
    }
}
