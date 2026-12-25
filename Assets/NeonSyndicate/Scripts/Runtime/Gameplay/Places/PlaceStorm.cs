using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The shard storm round every hidden place that is not done yet. It takes flight and the super leap away; gliding,
    /// climbing, wall runs and the gauntlets stay. Whoever comes in through the air is pressed down and outwards until his feet
    /// touch the ground, so nobody glides over the way in. PlaceSystem says which places still have a storm, follows the hero
    /// and draws the ring of flying splinters; PlayerController.Travel.cs asks NoFlight and Press.
    /// </summary>
    public static class PlaceStorm
    {
        /// <summary>He glides this long without holding the button after the storm took his wings.</summary>
        public const float SoftSeconds = 4f;
        /// <summary>The ring is drawn from this far away.</summary>
        public const float DrawFrom = 720f;
        private const float Sink = 9f, Push = 17f, DieSeconds = 5f;
        private const int Shards = 144, Half = Shards / 2;

        private static readonly PlaceSite[] _sites = new PlaceSite[PlacePlanner.Count];
        private static readonly float[] _strength = new float[PlacePlanner.Count];
        private static readonly PlaceSite[] _dying = new PlaceSite[PlacePlanner.Count];
        private static readonly Matrix4x4[] _put = new Matrix4x4[Shards];
        private static bool _was, _pressed;
        private static float _time;
        private static Shape _look;

        /// <summary>The two splinters the ring is drawn with and the crystal of its family.</summary>
        private sealed class Shape
        {
            public int Family = -1;
            public Material Skin;
        }

        private static readonly Mesh[] _splinters = new Mesh[StormSplinterRules.Shapes];

        /// <summary>When the storm last took somebody's wings (game time).</summary>
        public static float TookAt { get; private set; } = -99f;
        /// <summary>True while the hero is pressed down because he came in through the air.</summary>
        public static bool Pressing { get { return _pressed; } }

        /// <summary>True where a storm lets nobody fly or leap.</summary>
        public static bool NoFlight(Vector3 p) { return At(p) != null; }

        /// <summary>The place whose storm covers a point, or null.</summary>
        public static PlaceSite At(Vector3 p)
        {
            Vector3 way;
            for (int i = 0; i < _sites.Length; i++) if (_sites[i] != null && PlacePlanner.FromAxis(_sites[i], p, out way) < PlacePlanner.StormRadius) return _sites[i];
            return null;
        }

        /// <summary>Gives a place its storm, or takes it away (then the ring dies down over a few seconds, or at once).</summary>
        internal static void Set(PlaceSite s, bool on, bool now)
        {
            if (s == null) return;
            int i = (int)s.Id;
            _dying[i] = on || now ? null : s;
            _sites[i] = on ? s : null;
            if (on || now) _strength[i] = on ? 1f : 0f;
        }

        /// <summary>No storm anywhere (title, loading, a new game).</summary>
        internal static void Clear()
        {
            Array.Clear(_sites, 0, _sites.Length);
            Array.Clear(_dying, 0, _dying.Length);
            _was = _pressed = false;
        }

        /// <summary>Called by the flight when a storm ends it.</summary>
        public static void Took() { TookAt = Time.time; }

        /// <summary>Follows the hero: he is pressed from the moment he comes in through the air until he stands.</summary>
        internal static void Follow(Vector3 p, bool grounded)
        {
            bool inside = At(p) != null;
            if (grounded || !inside) _pressed = false;
            else if (!_was) _pressed = true;
            _was = inside;
        }

        /// <summary>One frame of the wind on a hero in the air (his flat speed and his rise). Does nothing to one who stepped off a ledge inside.</summary>
        public static void Press(Vector3 at, ref Vector3 flat, ref float rise, float dt)
        {
            if (!_pressed) return;
            Vector3 way;
            PlaceSite s = At(at);
            if (s == null || PlacePlanner.FromAxis(s, at, out way) >= PlacePlanner.StormRadius) return;
            flat = Vector3.MoveTowards(flat, way * Push, 26f * dt);
            if (rise > -Sink) rise = Mathf.MoveTowards(rise, -Sink, 24f * dt);
        }

        // ------------------------------------------------------------------ the ring of shards

        /// <summary>Draws the ring of the nearest storm in sight, two splinters of its family. Once a frame, no garbage.</summary>
        internal static void Draw(Vector3 eye, float dt)
        {
            _time += dt;
            PlaceSite s = null;
            float best = DrawFrom * DrawFrom;
            for (int i = 0; i < _sites.Length; i++)
            {
                if (_dying[i] != null)
                {
                    _strength[i] -= dt / DieSeconds;
                    if (_strength[i] <= 0f) _dying[i] = null;
                }
                PlaceSite one = _sites[i] ?? _dying[i];
                if (one == null) continue;
                float d = MathUtil.FlatSqrDistance(one.Origin, eye);
                if (d < best) { best = d; s = one; }
            }
            if (s == null || !Ready(s.Family)) return;
            float strength = _strength[(int)s.Id];
            PlaceRoom room = PlacePlanner.Rooms[(int)s.Id];
            bool hangs = s.Id == PlaceId.Choir;
            float low = hangs ? -46f : -1f, high = hangs ? 40f : 62f, fall = (1f - strength) * 30f;
            for (int i = 0; i < Shards; i++)
            {
                float a = Mathf.Repeat(i * 0.61803f, 1f), b = Mathf.Repeat(i * 0.75487f + 0.31f, 1f), c = Mathf.Repeat(i * 0.56984f + 0.67f, 1f);
                float radius = PlacePlanner.StormRadius - 13f + 14f * b, speed = Mathf.Lerp(15f, 8f, c) * strength;
                float loop = a * PlacePlanner.StormLoop(room, radius) + _time * speed, sway = _time * (0.5f + b) + i;
                Vector3 at = PlacePlanner.OnStormRing(room, radius, loop), on = PlacePlanner.OnStormRing(room, radius, loop + 1.5f);
                at.y = Mathf.Lerp(low, high, c * c) + Mathf.Sin(sway) * 1.6f - fall * (0.4f + b);
                on.y = at.y + Mathf.Cos(sway) * 0.30f;
                at = PlacePlanner.ToWorld(s.Origin, s.Yaw, at);
                on = PlacePlanner.ToWorld(s.Origin, s.Yaw, on);
                float size = Mathf.Lerp(i < Half ? 1.5f : 0.9f, i < Half ? 6.4f : 3.6f, a * b) * Mathf.Clamp01(strength * 1.6f - a * 0.6f);
                Quaternion turn;
                if (i % 6 == 5 || (on - at).sqrMagnitude < 1e-4f)
                {
                    Vector3 axis = new Vector3(a - 0.5f, 0.35f + b, c - 0.5f);
                    turn = Quaternion.AngleAxis(_time * (40f + 90f * b) + i * 47f, axis.normalized);   // some tumble
                }
                else   // the others fly point first with the wind, roll about their own length and nod
                    turn = Quaternion.LookRotation(on - at, Vector3.up) * Quaternion.Euler(90f + Mathf.Sin(sway * 1.7f) * 13f, 0f, Mathf.Sin(sway * 1.1f + 2f) * 11f) * Quaternion.AngleAxis(_time * (50f + 110f * c) + i * 47f, Vector3.up);
                _put[i] = Matrix4x4.TRS(at - turn * new Vector3(0f, size * 0.5f, 0f), turn, new Vector3(size, size, size));
            }
            Bounds bounds = new Bounds(PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, (low + high) * 0.5f, (room.StormFrom + room.StormTo) * 0.5f)), new Vector3(300f, 140f, 300f));
            RenderParams rp = new RenderParams(_look.Skin)
            {
                layer = Layers.World, worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.Camera
            };
            for (int k = 0; k < 2; k++) Graphics.RenderMeshInstanced(rp, _splinters[k], 0, _put, Half, k * Half);
        }

        /// <summary>The splinters and the crystal of a family; plain light when the crystals of the look are missing.</summary>
        private static bool Ready(WarFamily family)
        {
            for (int k = 0; k < _splinters.Length; k++) if (_splinters[k] == null) _splinters[k] = Splinter(k);
            if (_look != null && _look.Family == (int)family && _look.Skin != null) return true;
            string style = family.ToString().ToLowerInvariant();
            Material sign = LookKit.On ? LookFarLights.SignSkin(style) : null;
            Shape s = new Shape { Family = (int)family };
            if (sign != null)
            {
                s.Skin = new Material(sign) { name = "Storm splinter " + style, enableInstancing = true };
                if (s.Skin.HasProperty("_Joined")) s.Skin.SetFloat("_Joined", 0f);   // each splinter is a piece of its own: its size comes from the object
            }
            else s.Skin = new Material(Mats.Emissive(LookPower.Light(style), 1.1f)) { name = "Storm splinter", enableInstancing = true };
            if (_look != null && _look.Skin != null) UnityEngine.Object.Destroy(_look.Skin);
            _look = s;
            return true;
        }

        private static Mesh Splinter(int shape)
        {
            List<Vector3> corners = new List<Vector3>(), normals = new List<Vector3>();
            List<Color32> colors = new List<Color32>();
            StormSplinterRules.Build(shape, corners, normals, colors);
            int[] order = new int[corners.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Mesh mesh = new Mesh { name = "Storm splinter " + shape };
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(order, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>Forgets everything (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            Clear();
            Array.Clear(_strength, 0, _strength.Length);
            Array.Clear(_splinters, 0, _splinters.Length);
            _look = null;
            _time = 0f;
            TookAt = -99f;
        }
    }
}
