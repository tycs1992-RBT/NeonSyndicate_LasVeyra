using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The rock some things of the open world bring along: a small stone room behind a door, a rock tower, a carved slab on its top.</summary>
    public enum ObjRockKind { Room, Tower, Slab }

    /// <summary>One piece of that rock as the planner placed it.</summary>
    public struct ObjRock
    {
        public ObjRockKind Kind;
        /// <summary>Room: the sill of its door. Tower: the middle of its foot. Slab: the middle of its flat top face.</summary>
        public Vector3 At;
        public float Yaw;
        /// <summary>Tower only: how high its flat top is over its foot.</summary>
        public float High;
        public int Seed;
    }

    /// <summary>
    /// The rock of the open world's things. It stands from the start of the game to its end, like the land itself: drawn by the
    /// field that draws all rock (with its levels of detail, so nothing pops up), solid by plain boxes and the coarse shape of
    /// the tower. The sizes are pure data, so the planner keeps the ground for them.
    /// </summary>
    public static class WorldObjectRock
    {
        /// <summary>The room: inner width, depth and height, and how thick its walls are. It lies behind its door (to -z).</summary>
        public const float RoomWide = 4.6f, RoomDeep = 4.6f, RoomHigh = 4.4f, Wall = 0.6f;
        /// <summary>A tower is this wide at its foot; its foot ends here; its flat top is a disc of this radius.</summary>
        public const float TowerWide = 11f, TowerFoot = 6.25f, TowerFlat = 3.6f;
        /// <summary>Half the width of a slab. Its outer edge ends right over the foot of its tower.</summary>
        public const float SlabHalf = 2.55f, SlabOut = TowerFoot - SlabHalf;
        /// <summary>The kit has no slab of its own: this is the floor of a pull slab, flat on top.</summary>
        private const string SlabPart = "obj_pullslab_slab";

        /// <summary>Where a chest or an urn stands inside a room, in the frame of its door.</summary>
        public static Vector3 Inside(float side) { return new Vector3(side, 0f, 0.4f - RoomDeep); }

        /// <summary>The four solid boxes of a room (two walls, the back, the roof) in the frame of its door.</summary>
        public static Bounds[] RoomBoxes()
        {
            // The walls reach a little into the ground: it is not quite flat everywhere.
            const float under = 0.8f, high = RoomHigh + under, y = RoomHigh - high * 0.5f;
            float x = RoomWide * 0.5f + Wall * 0.5f, z = -RoomDeep * 0.5f - 0.3f;
            return new[]
            {
                new Bounds(new Vector3(-x, y, z), new Vector3(Wall, high, RoomDeep + 0.6f)),
                new Bounds(new Vector3(x, y, z), new Vector3(Wall, high, RoomDeep + 0.6f)),
                new Bounds(new Vector3(0f, y, -RoomDeep - 0.6f - Wall * 0.5f), new Vector3(RoomWide + Wall * 2f, high, Wall)),
                new Bounds(new Vector3(0f, RoomHigh + Wall * 0.5f, z), new Vector3(RoomWide + Wall * 2f, Wall, RoomDeep + 0.6f))
            };
        }

        // ------------------------------------------------------------------ in the world

        private static Mesh _roomFaces;
        private static Material _stone;
        private static readonly Mesh[] _towers = new Mesh[2];

        public static void ResetStatics()
        {
            _roomFaces = null;
            _stone = null;
            _towers[0] = _towers[1] = null;
        }

        /// <summary>Raises one piece. The copies of the kit belong to the root: they show as long as it is there.</summary>
        internal static void Raise(ObjRock r, Transform root)
        {
            GameObject go = new GameObject("Rock " + r.Kind);
            go.layer = Layers.World;
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(r.At, Quaternion.Euler(0f, r.Yaw, 0f));
            switch (r.Kind)
            {
                case ObjRockKind.Room: Room(r, go, root); break;
                case ObjRockKind.Tower: Tower(r, go, root); break;
                default: Slab(r, go, root); break;
            }
        }

        private static void Room(ObjRock r, GameObject go, Transform root)
        {
            Bounds[] solid = RoomBoxes();
            for (int i = 0; i < solid.Length; i++)
            {
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.center = solid[i].center;
                box.size = solid[i].size;
            }
            if (_roomFaces == null)
            {
                MeshBuilder b = new MeshBuilder(1);
                for (int i = 0; i < solid.Length; i++) b.Box(0, solid[i].center, solid[i].size, UVMode.Unit);
                _roomFaces = OwnedMeshes.Track(root.gameObject, b.ToMesh("Stone room"));
            }
            // The plain faces are the inside of the room; the rocks cover the rest. Nobody sees them from far away.
            GameObject inside = Shapes.MeshObject("Inside", _roomFaces, new[] { Stone() }, go.transform, false);
            LODGroup far = inside.AddComponent<LODGroup>();
            far.SetLODs(new[] { new LOD(0.05f, new Renderer[] { inside.GetComponent<MeshRenderer>() }) });
            far.RecalculateBounds();
            Boulder(r, r.Seed, new Vector3(-3.5f, -0.4f, -2.9f), new Vector3(2.4f, 5.6f, 7f), root);
            Boulder(r, r.Seed + 1, new Vector3(3.5f, -0.4f, -2.9f), new Vector3(2.4f, 5.2f, 7f), root);
            Boulder(r, r.Seed + 2, new Vector3(0f, -0.4f, -6.5f), new Vector3(8.4f, 5.8f, 2.6f), root);
            Boulder(r, r.Seed + 3, new Vector3(0f, 4.3f, -3f), new Vector3(8f, 2f, 7.4f), root);
        }

        /// <summary>The hewn stone of a room. As one flat dark colour its frame stood in the rock like a black board.</summary>
        private static Material Stone()
        {
            if (_stone != null) return _stone;
            _stone = LookMats.Make("Object room stone", new LookRow { Map = "StoneRough", Tile = 1.5f, Bump = 1.5f, Desat = 0.45f, Tint = new Color(0.46f, 0.40f, 0.36f), Grime = 0.9f, Moss = 0.4f });
            if (_stone == null) _stone = Mats.Solid(new Color(0.24f, 0.22f, 0.22f), 0.08f);
            return _stone;
        }

        /// <summary>One rock of the kit, fitted to a box that stands on a point of the piece's frame.</summary>
        private static void Boulder(ObjRock r, int which, Vector3 foot, Vector3 size, Transform root)
        {
            string part = "rock_" + ((which & 0x7fff) % 8 + 1);
            Quaternion turn = Quaternion.Euler(0f, r.Yaw, 0f);
            LookField.Add(part, LookBuild.Rock(r.At), Matrix4x4.TRS(r.At + turn * foot, turn, size), root);
        }

        private static void Tower(ObjRock r, GameObject go, Transform root)
        {
            int which = r.Seed & 1;
            string part = which == 0 ? "butte_1" : "butte_2";
            LookPart rock = LookKit.On ? LookKit.Get(part) : null;
            if (rock != null && LookField.Add(part, LookBuild.Rock(r.At), Matrix4x4.TRS(r.At, Quaternion.Euler(0f, r.Yaw, 0f), new Vector3(TowerWide, r.High, TowerWide)), root))
            {
                if (_towers[which] == null) _towers[which] = OwnedMeshes.Track(root.gameObject, Solid(rock));
                go.transform.localScale = new Vector3(1f, r.High / SolidHigh, 1f);
                go.AddComponent<MeshCollider>().sharedMesh = _towers[which];
                return;
            }
            float wide = TowerWide * 0.7f;
            Shapes.Box("Tower", go.transform, new Vector3(0f, r.High * 0.5f, 0f), new Vector3(wide, r.High, wide), Mats.Rock, true);
        }

        private const float SolidHigh = 10f;

        /// <summary>The coarse shape of a butte as a plain mesh of its own, as wide as a tower and ten metres high, for the physics.</summary>
        private static Mesh Solid(LookPart rock)
        {
            Mesh coarse = rock.Levels[rock.Levels.Length - 1];
            Vector3[] points = coarse.vertices;
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(points[i].x * TowerWide, points[i].y * SolidHigh, points[i].z * TowerWide);
            Mesh made = new Mesh { name = "Tower solid" };
            made.vertices = points;
            made.triangles = coarse.triangles;
            return made;
        }

        private static void Slab(ObjRock r, GameObject go, Transform root)
        {
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.3f, 0f);
            box.size = new Vector3(SlabHalf * 2f, 0.6f, SlabHalf * 2f);
            if (LookKit.On && LookField.Add(SlabPart, "dark", Matrix4x4.TRS(r.At, Quaternion.Euler(0f, r.Yaw, 0f), Vector3.one), root)) return;
            Shapes.Box("Slab", go.transform, box.center, box.size, Mats.Concrete, false);
        }
    }
}
