using System;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What every Look Revamp shader shares: a small 3D noise, the region map (where moss, snow, dust and city soot belong),
    /// the moss scan and the weather numbers. Everything is set once as shader globals, then Tick keeps the weather current.
    /// </summary>
    public static class LookWorld
    {
        /// <summary>Half the width of the square the region map covers, in metres.</summary>
        public const float RegionHalf = 1800f;
        public const int RegionSize = 256, NoiseSize = 64;

        private static Texture3D _noise;
        private static Color32[] _pixels;
        private static Texture2D _region;
        private static bool _ready;
        private static float _wet;
        private static readonly int WeatherId = Shader.PropertyToID("_LookWeather");

        /// <summary>How wet the ground is, 0 to 1: it soaks quickly in rain and dries over a few minutes.</summary>
        public static float Wetness { get { return _wet; } }

        public static void ResetStatics()
        {
            _noise = null;
            _pixels = null;
            _region = null;
            _ready = false;
            _wet = 0f;
            _airNight = -1f;
            LookLamps.ResetStatics();
            LookClouds.ResetStatics();
        }

        /// <summary>Builds and binds the shared textures the first time any look material is made.</summary>
        public static void Ensure()
        {
            if (_ready && _noise != null && _region != null) return;
            _ready = true;
            _noise = MakeNoise();
            _region = MakeRegion();
            Shader.SetGlobalTexture("_LookNoise", _noise);
            Shader.SetGlobalTexture("_LookRegion", _region);
            float s = 1f / (RegionHalf * 2f);
            Shader.SetGlobalVector("_LookRegionST", new Vector4(s, s, 0.5f, 0.5f));
            Texture2D mossC = Resources.Load<Texture2D>("Look/Surfaces/Moss_C"), mossN = Resources.Load<Texture2D>("Look/Surfaces/Moss_N");
            if (mossC != null) Shader.SetGlobalTexture("_LookMossC", mossC);
            if (mossN != null) Shader.SetGlobalTexture("_LookMossN", mossN);
            Shader.SetGlobalVector(WeatherId, Vector4.zero);
            LookLamps.Begin();
        }

        /// <summary>Smoke, dust and spray carry no light of their own, so they darken with the hour instead of glowing at night.</summary>
        private static void Air(float night)
        {
            if (!LookMats.On || Mathf.Abs(night - _airNight) < 0.01f) return;
            Material[] air = { Mats.Smoke, Mats.Dust, Mats.WaterSpray, Mats.Rain, Mats.Snowflake, Mats.BloodPuff, Mats.Haze };
            for (int i = 0; i < air.Length; i++)
            {
                if (_airNight < 0f) AirDay[i] = air[i].color;
                Color c = AirDay[i];
                air[i].color = new Color(c.r * Mathf.Lerp(1f, 0.34f, night), c.g * Mathf.Lerp(1f, 0.38f, night), c.b * Mathf.Lerp(1f, 0.47f, night), c.a);
            }
            _airNight = night;
        }

        private static readonly Color[] AirDay = new Color[7];
        private static float _airNight = -1f;

        /// <summary>Called by the atmosphere every frame with the rain falling now (0 to 1) and the night factor.</summary>
        public static void Tick(float rain, float night, float dt)
        {
            if (!_ready) return;
            LookGround.Ensure();
            _wet = rain > _wet ? Mathf.MoveTowards(_wet, rain, dt * 0.12f) : Mathf.MoveTowards(_wet, rain, dt * 0.006f);
            LookRain.Feed(rain, dt);
            Shader.SetGlobalVector(WeatherId, new Vector4(_wet, night, rain, Time.time % 1000f));
            VehicleModels.GlowByHour(night);
            Air(night);
            Hero();
        }

        private static readonly int HeroId = Shader.PropertyToID("_LookHero");

        /// <summary>Tells the leaves where he stands, so that no branch hides him. Off in cutscenes, on the title and in first person.</summary>
        private static void Hero()
        {
            PlayerController p = Game.Player;
            PlayerCamera cam = Game.Cam;
            bool on = p != null && cam != null && Game.State == GameState.Playing && !cam.DepthOfFieldView && !cam.IsFirstPerson;
            Vector3 at = on ? p.ChestPosition : Vector3.zero;
            Shader.SetGlobalVector(HeroId, new Vector4(at.x, at.y, at.z, on ? 1f : 0f));
        }

        /// <summary>1 while the camera is under a roof: moss and rain leave the room around it.</summary>
        public static void SetInside(float shelter) { Shader.SetGlobalFloat("_LookInside", Mathf.Clamp01(shelter)); }

        /// <summary>Sets the wetness at once (the picture runs and an instant weather change use it).</summary>
        public static void SnapWetness(float wet) { _wet = Mathf.Clamp01(wet); LookRain.Snap(_wet); }

        // ------------------------------------------------------------------ region map

        /// <summary>Moss and green growth, snow, dust and city soot at a point of the map (pure).</summary>
        public static Color RegionAt(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - (CityLayout.CoreHalf + 25f);
            float city = 1f - Mathf.Clamp01(edge / 60f + 0.5f);
            float snow = Mathf.Clamp01(CityLayout.SnowCover(x, z) / 14f);
            float green, dust;
            if (city > 0.5f)
            {
                switch (CityLayout.DistrictAt(Mathf.Clamp(x, -CityLayout.CoreHalf, CityLayout.CoreHalf), Mathf.Clamp(z, -CityLayout.CoreHalf, CityLayout.CoreHalf)))
                {
                    case District.LasVeyraCore: green = 1f; dust = 0f; break;
                    case District.GraveFrequency: green = 0.95f; dust = 0f; break;
                    case District.SunkenRow: green = 0.9f; dust = 0f; break;
                    case District.OldSilver: green = 0.75f; dust = 0.05f; break;
                    case District.GlassHeights: green = 0.65f; dust = 0f; break;
                    case District.SkyrailOrbit: green = 0.45f; dust = 0.1f; break;
                    case District.MirageStrip: green = 0.4f; dust = 0.15f; break;
                    default: green = 0.35f; dust = 0.2f; break;
                }
            }
            else
            {
                switch (WildsLayout.BiomeAt(x, z))
                {
                    case WildBiome.HoodooBadlands: green = 0.08f; dust = 1f; break;
                    case WildBiome.DuneSea: green = 0.05f; dust = 1f; break;
                    case WildBiome.CrystalBarrens: green = 0.15f; dust = 0.6f; break;
                    case WildBiome.FrostTaiga: green = 0.35f; dust = 0f; break;
                    default: green = 0.5f; dust = 0.4f; break;
                }
            }
            return new Color(green * (1f - snow * 0.6f), snow, dust * (1f - snow), city);
        }

        private static Texture2D MakeRegion()
        {
            Color[] a = new Color[RegionSize * RegionSize], b = new Color[RegionSize * RegionSize];
            for (int y = 0; y < RegionSize; y++)
                for (int x = 0; x < RegionSize; x++)
                    a[y * RegionSize + x] = RegionAt(((x + 0.5f) / RegionSize - 0.5f) * RegionHalf * 2f, ((y + 0.5f) / RegionSize - 0.5f) * RegionHalf * 2f);
            // One soft blur so districts melt into each other.
            for (int y = 0; y < RegionSize; y++)
                for (int x = 0; x < RegionSize; x++)
                {
                    Color sum = Color.clear;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                            sum += a[Mathf.Clamp(y + j, 0, RegionSize - 1) * RegionSize + Mathf.Clamp(x + i, 0, RegionSize - 1)];
                    b[y * RegionSize + x] = sum / 9f;
                }
            Texture2D t = new Texture2D(RegionSize, RegionSize, TextureFormat.RGBA32, false, true);
            t.name = "Look region map";
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.SetPixels(b);
            t.Apply(false, true);
            return t;
        }

        // ------------------------------------------------------------------ noise

        private static float Lattice(int x, int y, int z, int cells, int seed)
        {
            x = ((x % cells) + cells) % cells;
            y = ((y % cells) + cells) % cells;
            z = ((z % cells) + cells) % cells;
            uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffff) / 65535f;
        }

        private static float Value(float u, float v, float w, int cells, int seed)
        {
            float x = u * cells, y = v * cells, z = w * cells;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y), zi = Mathf.FloorToInt(z);
            float fx = x - xi, fy = y - yi, fz = z - zi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            fz = fz * fz * (3f - 2f * fz);
            float a = Mathf.Lerp(Mathf.Lerp(Lattice(xi, yi, zi, cells, seed), Lattice(xi + 1, yi, zi, cells, seed), fx),
                Mathf.Lerp(Lattice(xi, yi + 1, zi, cells, seed), Lattice(xi + 1, yi + 1, zi, cells, seed), fx), fy);
            float b = Mathf.Lerp(Mathf.Lerp(Lattice(xi, yi, zi + 1, cells, seed), Lattice(xi + 1, yi, zi + 1, cells, seed), fx),
                Mathf.Lerp(Lattice(xi, yi + 1, zi + 1, cells, seed), Lattice(xi + 1, yi + 1, zi + 1, cells, seed), fx), fy);
            return Mathf.Lerp(a, b, fz);
        }

        private static byte Octaves(float u, float v, float w, int cells, int octaves, int seed)
        {
            float sum = 0f, weight = 0f, k = 1f;
            for (int o = 0; o < octaves; o++)
            {
                sum += Value(u, v, w, cells << o, seed + o * 31) * k;
                weight += k;
                k *= 0.5f;
            }
            float n = (sum / weight - 0.5f) * 1.7f + 0.5f;
            return (byte)Mathf.Clamp(Mathf.RoundToInt(n * 255f), 0, 255);
        }

        /// <summary>The shared noise on the processor, 0 to 1 per channel, so grass grows exactly where the shader shows it.</summary>
        public static Color NoiseAt(Vector3 p)
        {
            if (_pixels == null) return new Color(0.5f, 0.5f, 0.5f, 0.5f);
            const int n = NoiseSize;
            float x = (p.x - Mathf.Floor(p.x)) * n - 0.5f, y = (p.y - Mathf.Floor(p.y)) * n - 0.5f, z = (p.z - Mathf.Floor(p.z)) * n - 0.5f;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y), z0 = Mathf.FloorToInt(z);
            float fx = x - x0, fy = y - y0, fz = z - z0;
            x0 &= n - 1; y0 &= n - 1; z0 &= n - 1;
            int x1 = (x0 + 1) & (n - 1), y1 = (y0 + 1) & (n - 1), z1 = (z0 + 1) & (n - 1);
            Color a = Color.Lerp(Color.Lerp(_pixels[(z0 * n + y0) * n + x0], _pixels[(z0 * n + y0) * n + x1], fx), Color.Lerp(_pixels[(z0 * n + y1) * n + x0], _pixels[(z0 * n + y1) * n + x1], fx), fy);
            Color b = Color.Lerp(Color.Lerp(_pixels[(z1 * n + y0) * n + x0], _pixels[(z1 * n + y0) * n + x1], fx), Color.Lerp(_pixels[(z1 * n + y1) * n + x0], _pixels[(z1 * n + y1) * n + x1], fx), fy);
            return Color.Lerp(a, b, fz);
        }

        /// <summary>A tileable 64 cubed noise with four independent channels (4, 8, 4 and 16 cells per side).</summary>
        private static Texture3D MakeNoise()
        {
            const int n = NoiseSize;
            Color32[] px = new Color32[n * n * n];
            Parallel.For(0, n, z =>
            {
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n, v = (y + 0.5f) / n, w = (z + 0.5f) / n;
                        px[(z * n + y) * n + x] = new Color32(Octaves(u, v, w, 4, 3, 11), Octaves(u, v, w, 8, 3, 211), Octaves(u, v, w, 4, 3, 503), Octaves(u, v, w, 16, 2, 907));
                    }
            });
            Texture3D t = new Texture3D(n, n, n, TextureFormat.RGBA32, true);
            t.name = "Look noise";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            _pixels = px;
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
