using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The rooms behind the city's street doors as built places: panelled or arched walls with posts, a beamed or vaulted
    /// ceiling, a real door with iron straps and a lit fan window, and hanging lamps. The plan's plain boxes stay for
    /// collision and against sunlight, only their picture is switched off. Nothing here moves or costs time per frame.
    /// </summary>
    public static partial class InteriorShell
    {
        private const int Timber = InteriorPalette.Timber, Wall = InteriorPalette.Wall, Stone = InteriorPalette.Stone, Iron = InteriorPalette.Iron, Brass = InteriorPalette.Brass, Lamp = InteriorPalette.Lamp, Accent = InteriorPalette.Accent;
        private const int X = InteriorMesh.GrainX, Y = InteriorMesh.GrainY, Z = InteriorMesh.GrainZ, OnWall = InteriorMesh.OnWall;

        /// <summary>The height of the panelling and how far posts and frames may stand out of a wall where people walk.</summary>
        public const float Dado = 1.05f, Deepest = 0.20f;

        /// <summary>The boxes that close a room: invisible now, but they still keep the sun out.</summary>
        private static readonly HashSet<string> Closing = new HashSet<string>(StringComparer.Ordinal) { "Floor", "Ceiling", "Back wall", "Left wall", "Right wall", "Front wall left", "Front wall right", "Front wall over door", "Door" };
        private static readonly HashSet<string> Trim = new HashSet<string>(StringComparer.Ordinal) { "Door frame top", "Door frame left", "Door frame right", "Skirting back", "Skirting left", "Skirting right", "Accent band", "Ceiling lamp" };
        /// <summary>Pieces of the plan that hang flat on a wall: posts and pictures leave them free.</summary>
        private static readonly HashSet<string> Flat = new HashSet<string>(StringComparer.Ordinal) { "Mirror", "Mirror wall", "Paper screen", "Window" };

        /// <summary>One wall seen from inside: where it starts at the left, its right, the way into the room and what is in front of it.</summary>
        internal sealed class Side
        {
            /// <summary>The left foot of the wall, the way along it and the way into the room.</summary>
            public Vector3 O, R, Out;
            /// <summary>The length of the wall.</summary>
            public float L;
            /// <summary>True for the wall with the street door.</summary>
            public bool Door;
            /// <summary>Left, right, bottom and top of the things that hang on it or stand before it.</summary>
            public readonly List<Vector4> Hung = new List<Vector4>(), Before = new List<Vector4>();
            /// <summary>The middle of every full post, from left to right, and the free stretches between them.</summary>
            public readonly List<float> Posts = new List<float>();
            /// <summary>The free stretches between two posts, from left to right.</summary>
            public readonly List<Vector2> Bays = new List<Vector2>();

            /// <summary>Turns the mesh frame so that x runs along this wall and z into the room.</summary>
            public void Use(InteriorMesh m) { m.Frame(O, R, Vector3.up, Out); }

            /// <summary>True when one of the boxes touches this stretch of wall.</summary>
            public static bool Hits(List<Vector4> list, float x0, float x1, float y0, float y1)
            {
                foreach (Vector4 v in list) if (v.x < x1 && v.y > x0 && v.z < y1 && v.w > y0) return true;
                return false;
            }
        }

        /// <summary>True for a piece of the plan whose picture the new meshes draw instead.</summary>
        public static bool Redraws(InteriorPiece piece) { return Closing.Contains(piece.Name) || Trim.Contains(piece.Name) || InteriorFurnish.Redraws(piece); }

        /// <summary>True when the old box of this piece must not be seen.</summary>
        public static bool Hides(InteriorPiece piece) { return LookMats.On && Redraws(piece); }

        /// <summary>Switches off the picture of an old box; its collider stays, and walls still keep the sun out.</summary>
        public static void Hide(GameObject box, InteriorPiece piece)
        {
            if (box == null || !Hides(piece)) return;
            MeshRenderer r = box.GetComponent<MeshRenderer>();
            if (r == null) return;
            if (Closing.Contains(piece.Name)) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            else r.enabled = false;
        }

        /// <summary>Builds the room's walls, ceiling, door, lamps and furniture under its object. False when the old boxes must stay.</summary>
        public static bool Dress(Transform room, InteriorPlan plan, InteriorKind kind, int seed, Color wall)
        {
            if (room == null || plan == null || !LookMats.On) return false;
            try
            {
                Material[] materials = InteriorPalette.For(kind, AccentOf(plan));
                if (materials == null) return false;
                InteriorMesh shell = Build(plan, kind, seed, wall), lamps = Lamps(plan, kind), things = InteriorFurnish.Build(plan, kind, seed);
                Put(room, "Room walls", shell, materials, false);
                Put(room, "Room lamps", lamps, materials, false);
                Put(room, "Room furniture", things, materials, true);
                foreach (Vector3 at in InteriorFurnish.WallLamps(plan, kind)) Glimmer(room, at);
                return true;
            }
            catch (Exception e)
            {
                Log.Exception("Interior room look " + kind, e);
                return false;
            }
        }

        /// <summary>The small warm light of a wall lamp (two in a room at most, without shadows).</summary>
        private static void Glimmer(Transform room, Vector3 at)
        {
            Light light = new GameObject("Wall lamp light").AddComponent<Light>();
            light.transform.SetParent(room, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.70f, 0.40f);
            light.range = 5.5f;
            light.intensity = 1.5f;
            light.shadows = LightShadows.None;
        }

        private static void Put(Transform room, string name, InteriorMesh m, Material[] materials, bool shadows)
        {
            if (m.Count == 0) return;
            List<Material> used = new List<Material>();
            Mesh mesh = new Mesh { name = name };
            if (m.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(m.Mesh.Vertices);
            mesh.SetNormals(m.Mesh.Normals);
            mesh.SetUVs(0, m.Mesh.UVs);
            mesh.SetColors(m.Tones);
            for (int i = 0; i < m.Mesh.SubmeshCount; i++) if (m.Mesh.HasGeometry(i)) used.Add(materials[i]);
            mesh.subMeshCount = used.Count;
            for (int i = 0, s = 0; i < m.Mesh.SubmeshCount; i++) if (m.Mesh.HasGeometry(i)) mesh.SetTriangles(m.Mesh.Triangles(i), s++, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            GameObject go = Shapes.MeshObject(name, mesh, used.ToArray(), room, shadows);
            go.layer = Layers.World;
            OwnedMeshes.Track(go, mesh);
        }

        /// <summary>The coloured light of the room, as the plan gives it to the door frame.</summary>
        public static Color AccentOf(InteriorPlan plan)
        {
            foreach (InteriorPiece p in plan.Pieces) if (p.Name == "Door frame top") return p.Tint;
            return new Color(0.6f, 0.5f, 0.9f);
        }

        /// <summary>How high the hanging lamps of a room are.</summary>
        public static float LampHeight(InteriorPlan plan) { return plan.Size.y > 6f ? plan.Size.y - 2.5f : Mathf.Max(2.95f, plan.Size.y - 1.05f); }

        /// <summary>The place of one of the plan's lights: a ceiling light moves down into the glass of its lamp.</summary>
        public static Vector3 LampPoint(InteriorLight light, InteriorPlan plan)
        {
            return LookMats.On && light.Position.y > plan.Size.y - 0.6f ? new Vector3(light.Position.x, LampHeight(plan), light.Position.z) : light.Position;
        }

        /// <summary>Lamplight instead of white light.</summary>
        public static Color LampColor(Color c) { return LookMats.On ? Color.Lerp(c, new Color(1f, 0.76f, 0.50f), 0.40f) : c; }

        // ------------------------------------------------------------------ the pure part

        /// <summary>Walls, floor, ceiling and door of a room as one mesh, without touching the engine.</summary>
        public static InteriorMesh Build(InteriorPlan plan, InteriorKind kind, int seed, Color wall)
        {
            InteriorMesh m = new InteriorMesh(InteriorPalette.Count);
            Color plaster = InteriorPalette.Plaster(kind, wall), stain = InteriorPalette.Stain(kind);
            List<Side> sides = Sides(plan, kind);
            Vector3 size = plan.Size;

            m.Tone(1f);
            m.Frame(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
            m.Field(InteriorPalette.Floor, -size.x * 0.5f, size.x * 0.5f, 0f, size.z, 0f, 1f, X);
            foreach (Side s in sides)
            {
                s.Use(m);
                m.Tone(plaster);
                if (s.Door)
                {
                    float c = s.L * 0.5f, half = InteriorRooms.DoorWidth * 0.5f;
                    m.Field(Wall, 0f, c - half, 0f, size.y, 0f, 0.8f, X);
                    m.Field(Wall, c + half, s.L, 0f, size.y, 0f, 0.8f, X);
                    m.Field(Wall, c - half, c + half, InteriorRooms.DoorHeight, size.y, 0f, 0.8f, X);
                }
                else m.Field(Wall, 0f, s.L, 0f, size.y, 0f, 0.8f, X);
                if (kind == InteriorKind.Chapel) ChapelWall(m, s, size.y, seed);
                else
                {
                    foreach (Vector2 bay in s.Bays) Panels(m, s, bay.x, bay.y, kind, stain, plaster);
                    foreach (float x in s.Posts) Post(m, x, size.y, 0f, kind, stain);
                    Crown(m, s, size.y, kind, stain);
                }
                if (s.Door) Door(m, s.L * 0.5f, kind, stain);
            }
            if (kind == InteriorKind.Chapel) Vault(m, size, plaster);
            else Beams(m, plan, kind, stain, plaster);
            Soften(m, size);
            return m;
        }

        /// <summary>The four walls with their posts and what stands before them.</summary>
        internal static List<Side> Sides(InteriorPlan plan, InteriorKind kind)
        {
            float w = plan.Size.x, h = plan.Size.y, d = plan.Size.z;
            List<Side> sides = new List<Side>
            {
                new Side { O = new Vector3(-w * 0.5f, 0f, d), R = Vector3.right, Out = Vector3.back, L = w },
                new Side { O = new Vector3(-w * 0.5f, 0f, 0f), R = Vector3.forward, Out = Vector3.right, L = d },
                new Side { O = new Vector3(w * 0.5f, 0f, d), R = Vector3.back, Out = Vector3.left, L = d },
                new Side { O = new Vector3(w * 0.5f, 0f, 0f), R = Vector3.left, Out = Vector3.forward, L = w, Door = true }
            };
            float[] beams = BeamLines(plan);
            for (int n = 0; n < sides.Count; n++)
            {
                Side s = sides[n];
                foreach (InteriorPiece p in plan.Pieces)
                {
                    if (Closing.Contains(p.Name) || Trim.Contains(p.Name) || p.Name == "Shelf item" || p.Name == "Runner" || p.Name == "Floor strip") continue;
                    Vector3 at = p.Center - s.O;
                    float half = p.Cylinder ? p.Size.x * 0.5f : Mathf.Abs(s.R.x) * p.Size.x * 0.5f + Mathf.Abs(s.R.z) * p.Size.z * 0.5f, deep = p.Cylinder ? p.Size.x * 0.5f : Mathf.Abs(s.Out.x) * p.Size.x * 0.5f + Mathf.Abs(s.Out.z) * p.Size.z * 0.5f;
                    float x = Vector3.Dot(at, s.R), z = Vector3.Dot(at, s.Out), tall = p.Cylinder ? p.Size.y : p.Size.y * 0.5f;
                    if (z - deep > 0.8f) continue;
                    Vector4 box = new Vector4(x - half, x + half, p.Center.y - tall, p.Center.y + tall);
                    s.Before.Add(box);
                    if (Flat.Contains(p.Name)) s.Hung.Add(box);
                }
                List<float> wanted = new List<float>();
                bool along = n == 1 || n == 2;
                if (kind == InteriorKind.Chapel || !along)
                {
                    int parts = Mathf.Max(1, Mathf.RoundToInt(s.L / 3f));
                    for (int i = 1; i < parts; i++) wanted.Add(s.L * i / parts);
                }
                else foreach (float z in beams) wanted.Add(n == 1 ? z : d - z);
                wanted.Sort();
                float corner = 0.13f, wide = 0.17f;
                s.Posts.Add(corner);
                foreach (float x in wanted)
                {
                    if (x < 0.7f || x > s.L - 0.7f) continue;
                    if (s.Door && Mathf.Abs(x - s.L * 0.5f) < InteriorRooms.DoorWidth * 0.5f + 0.42f) continue;
                    if (Side.Hits(s.Hung, x - wide, x + wide, 0f, 2.4f)) continue;
                    s.Posts.Add(x);
                }
                s.Posts.Add(s.L - corner);
                for (int i = 0; i + 1 < s.Posts.Count; i++)
                {
                    float a = s.Posts[i] + 0.13f, b = s.Posts[i + 1] - 0.13f, c = s.L * 0.5f, gap = InteriorRooms.DoorWidth * 0.5f + 0.20f;
                    if (!s.Door || b < c || a > c) { s.Bays.Add(new Vector2(a, b)); continue; }
                    if (c - gap - a > 0.1f) s.Bays.Add(new Vector2(a, c - gap));
                    if (b - c - gap > 0.1f) s.Bays.Add(new Vector2(c + gap, b));
                }
            }
            return sides;
        }

        /// <summary>Where the ceiling beams run (room z): three to every row of lamps, so that each lamp hangs from one.</summary>
        internal static float[] BeamLines(InteriorPlan plan)
        {
            int rows = Mathf.Max(1, Mathf.RoundToInt(plan.Size.z / 6f)), n = rows * 3;
            float[] z = new float[n];
            for (int i = 0; i < n; i++) z[i] = plan.Size.z * (i + 0.5f) / n;
            return z;
        }

        /// <summary>
        /// Darkens corners the way real rooms do: the closer a point is to a second wall, the floor or the ceiling, the less
        /// light reaches it.
        /// </summary>
        internal static void Soften(InteriorMesh m, Vector3 size)
        {
            for (int i = 0; i < m.Count; i++)
            {
                Vector3 p = m.Mesh.Vertices[i];
                float a = Mathf.Abs(size.x * 0.5f - Mathf.Abs(p.x)), b = Mathf.Abs(Mathf.Min(p.z, size.z - p.z)), c = Mathf.Abs(Mathf.Min(p.y, size.y - p.y));
                float lo = Mathf.Min(a, Mathf.Min(b, c)), hi = Mathf.Max(a, Mathf.Max(b, c)), mid = a + b + c - lo - hi;
                float shade = Mathf.Lerp(0.42f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(mid / 0.75f + 0.05f)));
                Color32 t = m.Tones[i];
                m.Tones[i] = new Color32((byte)(t.r * shade), (byte)(t.g * shade), (byte)(t.b * shade), 255);
            }
        }
    }
}
