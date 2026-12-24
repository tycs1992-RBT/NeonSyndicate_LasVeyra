using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The shard storm round every hidden place that is not done yet. It takes flight and the super leap away; gliding,
    /// climbing, wall runs and the gauntlets stay. Whoever comes in through the air is pressed down and outwards until his feet
    /// touch the ground, so nobody glides over the way in. PlaceSystem says which places still have a storm, follows the hero
    /// and draws the ring of turning shards; PlayerController.Travel.cs asks NoFlight and Press.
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

        /// <summary>The two crystal shapes of a family that the ring is drawn with.</summary>
        private sealed class Shape
        {
            public int Family = -1;
            public readonly Mesh[] Mesh = new Mesh[2];
            public readonly Material[][] Skins = new Material[2][];
            public readonly float[] Tall = { 1f, 1f };
            public Material Own;
        }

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

        /// <summary>Draws the ring of the nearest storm in sight, two shapes of its family. Once a frame, no garbage.</summary>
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
                Vector3 at = PlacePlanner.OnStormRing(room, radius, a * PlacePlanner.StormLoop(room, radius) + _time * speed);
                at.y = Mathf.Lerp(low, high, c * c) + Mathf.Sin(_time * (0.5f + b) + i) * 1.6f - fall * (0.4f + b);
                at = PlacePlanner.ToWorld(s.Origin, s.Yaw, at);
                int shape = i < Half ? 0 : 1;
                float size = Mathf.Lerp(0.9f, 3.4f, a * b) * Mathf.Clamp01(strength * 1.6f - a * 0.6f) / _look.Tall[shape];
                Vector3 axis = new Vector3(a - 0.5f, 0.35f + b, c - 0.5f);
                _put[i] = Matrix4x4.TRS(at, Quaternion.AngleAxis(_time * (40f + 90f * b) + i * 47f, axis.normalized), new Vector3(size, size, size));
            }
            Bounds bounds = new Bounds(PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, (low + high) * 0.5f, (room.StormFrom + room.StormTo) * 0.5f)), new Vector3(300f, 140f, 300f));
            for (int k = 0; k < 2; k++)
                for (int m = 0; m < _look.Skins[k].Length; m++)
                {
                    if (_look.Skins[k][m] == null) continue;
                    RenderParams rp = new RenderParams(_look.Skins[k][m])
                    {
                        layer = Layers.World, worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
                        lightProbeUsage = LightProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.Camera
                    };
                    Graphics.RenderMeshInstanced(rp, _look.Mesh[k], m, _put, Half, k * Half);
                }
        }

        /// <summary>The shapes of a family, from the kit; two plain shards when the kit is off.</summary>
        private static bool Ready(WarFamily family)
        {
            if (_look != null && _look.Family == (int)family && _look.Mesh[0] != null) return true;
            Shape s = new Shape { Family = (int)family };
            string style = family.ToString().ToLowerInvariant();
            int first = family == WarFamily.Ember ? 8 : family == WarFamily.Storm ? 4 : family == WarFamily.Glass ? 6 : 1;
            for (int k = 0; k < 2; k++)
            {
                string name = "solo_" + (first + k);
                LookPart part = LookKit.On ? LookKit.Get(name) : null;
                if (part != null && part.Levels != null && part.Levels.Length > 0)
                {
                    int level = part.Levels.Length - 1;
                    s.Mesh[k] = part.Levels[level];
                    s.Skins[k] = new Material[part.Slots[level].Length];
                    for (int m = 0; m < s.Skins[k].Length; m++)
                    {
                        Material skin = LookKit.Surface(name, part.Slots[level][m], style);
                        s.Skins[k][m] = skin != null && skin.enableInstancing ? skin : Plain(s, style);
                    }
                    s.Tall[k] = Mathf.Max(0.05f, part.Bounds.size.y);
                    continue;
                }
                s.Mesh[k] = Shapes.CubeMesh;
                s.Skins[k] = new[] { Plain(s, style) };
                s.Tall[k] = 2f;
            }
            if (_look != null && _look.Own != null) UnityEngine.Object.Destroy(_look.Own);
            _look = s;
            return _look.Mesh[0] != null && _look.Mesh[1] != null;
        }

        private static Material Plain(Shape s, string style)
        {
            if (s.Own == null) s.Own = new Material(Mats.Emissive(LookPower.Light(style), 1.1f)) { name = "Storm shard", enableInstancing = true };
            return s.Own;
        }

        /// <summary>Forgets everything (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            Clear();
            Array.Clear(_strength, 0, _strength.Length);
            _look = null;
            _time = 0f;
            TookAt = -99f;
        }
    }
}
