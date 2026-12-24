using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The light and the air of Rimehollow: six lamps (one warm, by the great fire), the painted light of the gallery
    /// (a ring over the bowl that is next, the blades that count the fire's twelve seconds down, the streaks of the
    /// wind), the shaft of day in the guardian's hall, the ribbon of light that drifts over the fall, the sparks that
    /// rise in the ice and the glints that show the line of the glide. Every painted light has a shape and is laid
    /// over the picture, never added, so orange stays orange over snow and sky.
    /// </summary>
    public sealed partial class PlaceRimeRig
    {
        private const int AtlasWide = 64, AtlasHigh = 32;

        private readonly List<Vector3> _liveV = new List<Vector3>();
        private readonly List<Vector2> _liveUv = new List<Vector2>();
        private readonly List<Color> _liveC = new List<Color>();
        private readonly List<int> _liveT = new List<int>();
        private Light[] _lights = new Light[0];
        private float[] _lightBase = new float[0];
        private bool[] _lightWarm = new bool[0];
        private Material _glowMat, _dustMat;
        private Mesh _glowIn, _liveMesh;
        private MeshRenderer _firesPlain, _liveLook;
        private ParticleSystem _ribbon, _sparks, _glints;
        private bool _liveDirty = true;
        private float _liveClock;

        // ------------------------------------------------------------------ materials

        /// <summary>
        /// One small picture for all painted light: its left half a ring with a dark heart, its right half a blade,
        /// wide low down and pointed at the top. No soft ball anywhere.
        /// </summary>
        private void MakeLightMaterials()
        {
            Texture2D atlas = Own(new Texture2D(AtlasWide, AtlasHigh, TextureFormat.RGBA32, false));
            atlas.name = "Rime light shapes";
            atlas.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[AtlasWide * AtlasHigh];
            int half = AtlasWide / 2;
            for (int y = 0; y < AtlasHigh; y++)
                for (int x = 0; x < AtlasWide; x++)
                {
                    float v = (y + 0.5f) / AtlasHigh, a;
                    if (x < half)
                    {
                        float u = (x + 0.5f) / half, r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
                        a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.74f) / 0.13f);
                        a = a * a * (3f - 2f * a);
                    }
                    else
                    {
                        float u = (x - half + 0.5f) / half, d = Mathf.Abs(u - 0.5f) * 2f;
                        float wide = v < 0.22f ? Mathf.Lerp(0.3f, 0.9f, v / 0.22f) : 0.9f * Mathf.Pow(Mathf.Clamp01(1f - (v - 0.22f) / 0.78f), 0.8f);
                        a = wide <= 0.02f ? 0f : d < wide * 0.5f ? 1f : Mathf.Clamp01(1f - (d - wide * 0.5f) / (wide * 0.5f));
                        a *= Mathf.Clamp01(v / 0.06f);
                    }
                    // A clear gutter between the two halves and at the rim, so nothing bleeds.
                    if (x == half - 1 || x == half || x == 0 || x == AtlasWide - 1 || y == 0 || y == AtlasHigh - 1) a = 0f;
                    px[y * AtlasWide + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            atlas.SetPixels32(px);
            atlas.Apply(false, true);
            _glowMat = Over(Own(BattleFx.LightMat("Rime light", new Color(1.8f, 1.8f, 1.8f, 1f), atlas)), 0.7f);
            _dustMat = Over(Own(BattleFx.LightMat("Rime glint", new Color(0.85f, 0.93f, 1f, 0.8f), Tex.SoftDot())), 0.45f);
        }

        private static Material Over(Material m, float eyeShare)
        {
            if (m == null) return null;
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", eyeShare);
            return m;
        }

        // ------------------------------------------------------------------ painted light

        private void MakeGlow()
        {
            if (_glowMat == null) return;
            _glowIn = Own(new Mesh { name = "Rime shaft" });
            FillGlow();
            _inGuard.Add(Shapes.MeshObject("Rime shaft", _glowIn, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>());
            _liveMesh = Own(new Mesh { name = "Rime line" });
            _liveMesh.MarkDynamic();
            _liveLook = Shapes.MeshObject("Rime line", _liveMesh, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>();
        }

        private static Color Tone(Color c, float alpha)
        {
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        /// <summary>The light that stands: the shaft of day under the oculus of the guardian's hall, as blades.</summary>
        private void FillGlow()
        {
            if (_glowIn == null) return;
            float[] g = PlaceRimePlan.GlowData;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> col = new List<Color>();
            List<int> tri = new List<int>();
            for (int k = 0; k + 11 < g.Length; k += 12)
            {
                Vector3 c = new Vector3(g[k], g[k + 1], g[k + 2]), right = new Vector3(g[k + 3], g[k + 4], g[k + 5]), up = new Vector3(g[k + 6], g[k + 7], g[k + 8]);
                // The blade is wide low down: the light of the oculus spreads as it falls.
                Quad(v, uv, col, tri, c, right, up, Tone(_done ? Calm : Color.Lerp(Calm, IceLight, 0.35f), g[k + 9] * 0.6f), true);
            }
            _glowIn.Clear();
            _glowIn.SetVertices(v);
            _glowIn.SetUVs(0, uv);
            _glowIn.SetColors(col);
            _glowIn.SetTriangles(tri, 0);
            _glowIn.RecalculateBounds();
        }

        /// <summary>One card of light, seen from both sides: a ring, or a blade whose point looks along up.</summary>
        private static void Quad(List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> tri, Vector3 c, Vector3 right, Vector3 up, Color tone, bool blade)
        {
            int n = v.Count;
            v.Add(c - right - up); v.Add(c + right - up); v.Add(c + right + up); v.Add(c - right + up);
            float u0 = blade ? 0.5f : 0f, u1 = blade ? 1f : 0.5f;
            uv.Add(new Vector2(u0, 0f)); uv.Add(new Vector2(u1, 0f)); uv.Add(new Vector2(u1, 1f)); uv.Add(new Vector2(u0, 1f));
            for (int j = 0; j < 4; j++) col.Add(tone);
            tri.Add(n); tri.Add(n + 2); tri.Add(n + 1); tri.Add(n); tri.Add(n + 3); tri.Add(n + 2);
            tri.Add(n); tri.Add(n + 1); tri.Add(n + 2); tri.Add(n); tri.Add(n + 2); tri.Add(n + 3);
        }

        private void Blade(Vector3 at, float wide, float tall, Color tone)
        {
            Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(wide, 0f, 0f), new Vector3(0f, tall, 0f), tone, true);
            Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(0f, 0f, wide), new Vector3(0f, tall, 0f), tone, true);
        }

        /// <summary>
        /// What one look must tell in the gallery: a ring over the bowl that is next, a crown of small blades round the
        /// last bowl that burns, one for every second the fire still has, and the streaks of the wind across the third
        /// bowl (violet and running while it blows, pale and hanging while Storm holds it).
        /// </summary>
        private void FillLive()
        {
            _liveV.Clear(); _liveUv.Clear(); _liveC.Clear(); _liveT.Clear();
            if (!_line.Solved)
            {
                int next = PlaceRimeRules.Wanted(_line);
                if (next >= 0)
                {
                    bool flare = _hint > 0f && _hintBowl == next;
                    float beat = 0.8f + 0.2f * Mathf.Sin(_clock * 3.4f), size = flare ? 0.48f : 0.34f * beat + 0.06f;
                    Vector3 at = PlaceRimePlan.BowlFire(next) + new Vector3(0f, 0.75f, 0f);
                    Color tone = Tone(Fire, flare ? 1f : 0.85f);
                    Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(size, 0f, 0f), new Vector3(0f, 0f, size), tone, false);
                    Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(size, 0f, 0f), new Vector3(0f, size, 0f), tone, false);
                }
                if (_line.Lit > 0)
                {
                    int left = Mathf.Clamp(Mathf.CeilToInt(_line.Clock), 0, 12);
                    Vector3 mid = PlaceRimePlan.BowlFire(_line.Lit - 1) + new Vector3(0f, 1.25f, 0f);
                    bool late = _line.Clock < 4f;
                    float shake = late ? 0.75f + 0.25f * Mathf.Sin(_clock * 11f) : 1f;
                    for (int j = 0; j < left; j++)
                    {
                        float a = j / 12f * Mathf.PI * 2f + _clock * 0.25f;
                        Blade(mid + new Vector3(Mathf.Cos(a) * 0.95f, 0f, Mathf.Sin(a) * 0.95f), 0.07f, 0.17f, Tone(late ? new Color(1f, 0.20f, 0.05f) : Fire, 0.95f * shake));
                    }
                }
                bool blows = PlaceRimeRules.WindBlows(_line);
                Vector3 from = PlaceRimePlan.WindAt, to = PlaceRimePlan.WindTo, along = (to - from).normalized;
                int count = blows ? 12 : Mathf.Clamp(Mathf.CeilToInt(12f * _line.WindStill / PlaceRimeRules.WindSeconds), 0, 12);
                for (int j = 0; j < count; j++)
                {
                    float seed = j * 0.618f, t = blows ? Mathf.Repeat(_clock * (0.7f + 0.3f * Mathf.Sin(j * 2.3f)) + seed, 1f) : Mathf.Repeat(seed * 3f, 1f);
                    Vector3 at = Vector3.Lerp(from, to, t) + new Vector3(0f, 0.9f * Mathf.Sin(j * 1.7f), 0.55f * Mathf.Sin(j * 2.9f + 1f));
                    float fade = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 5f);
                    // A long thin blade whose point looks the way the wind goes.
                    Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(0f, 0.05f, 0f), along * (blows ? 0.75f : 0.4f), Tone(blows ? Violet : Calm, (blows ? 0.9f : 0.45f) * fade), true);
                    Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(0f, 0f, 0.05f), along * (blows ? 0.75f : 0.4f), Tone(blows ? Violet : Calm, (blows ? 0.9f : 0.45f) * fade), true);
                }
            }
            if (_liveMesh == null) return;
            _liveMesh.Clear();
            _liveMesh.SetVertices(_liveV);
            _liveMesh.SetUVs(0, _liveUv);
            _liveMesh.SetColors(_liveC);
            _liveMesh.SetTriangles(_liveT, 0);
            _liveMesh.RecalculateBounds();
        }

        // ------------------------------------------------------------------ lamps

        /// <summary>The lamps (six at most, the one in the guardian's hall alone with shadows; the first is the warm one by the great fire).</summary>
        private void MakeLights()
        {
            float[] d = PlaceRimePlan.LightData;
            int count = d.Length / 6;
            bool low = Settings.Graphics == GraphicsPreset.Low;
            List<Light> lights = new List<Light>();
            List<float> strength = new List<float>();
            List<bool> warm = new List<bool>();
            for (int i = 0; i < count; i++)
            {
                int k = i * 6;
                bool shadow = d[k + 5] > 0.5f;
                // On the lowest setting only the great fire, the hollow and the guardian's hall keep their lamp.
                if (low && i != 0 && i != 2 && !shadow) continue;
                Light l = HearthLook.Lamp(transform, new Vector3(d[k], d[k + 1], d[k + 2]), i == 0 ? WarmLight : IceLight, d[k + 3], d[k + 4]);
                if (l == null) continue;
                l.name = "Rime lamp " + i;
                if (shadow && !low) l.shadows = LightShadows.Soft;
                lights.Add(l);
                strength.Add(d[k + 4]);
                warm.Add(i == 0);
            }
            _lights = lights.ToArray();
            _lightBase = strength.ToArray();
            _lightWarm = warm.ToArray();
        }

        private static readonly Color WarmLight = new Color(1f, 0.60f, 0.30f);

        private void LightsOn(bool on)
        {
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].enabled = on;
            Active(_ribbon, on); Active(_sparks, on); Active(_glints, on);
        }

        private static void Active(ParticleSystem ps, bool on)
        {
            if (ps != null && ps.gameObject.activeSelf != on) ps.gameObject.SetActive(on);
        }

        /// <summary>The breath of the lamps (the warm one flickers like a fire), the swell of the moment, and the painted light of the gallery while he can see it.</summary>
        private void LiveLight(float dt)
        {
            float swell = 1f + 1.2f * Mathf.Clamp01(_moment / 3f);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                float breath = _lightWarm[i] ? 0.86f + 0.09f * Mathf.Sin(_clock * 5.3f) + 0.05f * Mathf.Sin(_clock * 12.7f) : _done ? 0.94f : 0.9f + 0.1f * Mathf.Sin(_clock * 0.7f + i * 1.9f);
                // Never over the 2.5 the look allows, the moment aside.
                _lights[i].intensity = Mathf.Min(_lightBase[i] * breath, 2.5f) * swell;
            }
            _liveClock -= dt;
            bool shown = (_zoneKey & 64) != 0;
            if (!shown || (_liveClock > 0f && !_liveDirty)) return;
            if (_line.Solved && !_liveDirty) return;
            _liveClock = 0.08f;
            _liveDirty = false;
            FillLive();
        }

        // ------------------------------------------------------------------ the air

        private void MakeAir(bool far)
        {
            _ribbon = MakeRibbon(far);
            if (far) return;
            _sparks = MakeSparks();
            _glints = MakeGlints();
        }

        private static ParticleSystem NewSystem(Transform parent, string name, Vector3 at, Quaternion turn)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.loop = true;
            m.prewarm = true;
            m.gravityModifier = 0f;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            go.GetComponent<ParticleSystemRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>Shows only the blade half of the light picture on a system's particles.</summary>
        private static void BladeOnly(ParticleSystem ps)
        {
            ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 2;
            sheet.numTilesY = 1;
            sheet.cycleCount = 1;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0.5f);
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        }

        /// <summary>
        /// The ribbon of light over the fall, the one slow movement seen from far: tall thin rays that stand in a band
        /// above the horn, drift along it and come and go over ten seconds.
        /// </summary>
        private ParticleSystem MakeRibbon(bool far)
        {
            if (_glowMat == null) return null;
            ParticleSystem ps = NewSystem(transform, "Rime ribbon", PlaceRimePlan.RibbonAt, Quaternion.identity);
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(9f, 15f);
            m.startSpeed = 0f;
            m.startSize3D = true;
            m.startSizeX = far ? new ParticleSystem.MinMaxCurve(2.4f, 4.2f) : new ParticleSystem.MinMaxCurve(1.5f, 3f);
            m.startSizeY = new ParticleSystem.MinMaxCurve(8f, 15f);
            m.startSizeZ = 1f;
            m.maxParticles = far ? 48 : 72;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = far ? 3.4f : 5f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(46f, 3f, 9f);
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade();
            BladeOnly(ps);
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            r.sharedMaterial = _glowMat;
            if (!far) _air.Add(r);
            RibbonTone(ps, _done ? Color.Lerp(Gold, Calm, 0.4f) : Ribbon);
            ps.Play();
            return ps;
        }

        private static void RibbonTone(ParticleSystem ps, Color c)
        {
            if (ps == null) return;
            ParticleSystem.MainModule m = ps.main;
            Color pale = Color.Lerp(c, IceLight, 0.45f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(c.r, c.g, c.b, 0.6f), new Color(pale.r, pale.g, pale.b, 0.4f));
        }

        private void RibbonTone(Color c) { RibbonTone(_ribbon, c); }

        /// <summary>Sparks of the fire that rise inside the ice of the fall: small shards, never a ball.</summary>
        private ParticleSystem MakeSparks()
        {
            if (_glowMat == null) return null;
            Vector3 at = new Vector3(0f, PlaceRimePlan.HoleTop + 1f, PlaceRimePlan.FallFront - 0.6f);
            ParticleSystem ps = NewSystem(transform, "Rime sparks", at, Quaternion.Euler(-90f, 0f, 0f));
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5.5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.42f, 0.08f, 0.95f), new Color(1f, 0.62f, 0.18f, 0.9f));
            m.maxParticles = 40;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 7f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(4.4f, 0.6f, 0.2f);
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade();
            BladeOnly(ps);
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            r.sharedMaterial = _glowMat;
            _air.Add(r);
            ps.Play();
            return ps;
        }

        /// <summary>Glints of blown snow that run from the top of the butte to the hole in the fall: they draw the line of the glide.</summary>
        private ParticleSystem MakeGlints()
        {
            if (_dustMat == null) return null;
            Vector3 from = PlaceRimePlan.TakeOff + new Vector3(0f, 1.2f, 0f), way = PlaceRimePlan.HoleMiddle - from;
            float far = way.magnitude, speed = 6f;
            ParticleSystem ps = NewSystem(transform, "Rime glints", from, Quaternion.LookRotation(way.normalized, Vector3.up));
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = far / speed;
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.92f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            m.startColor = new Color(1f, 1f, 1f, 0.9f);
            m.maxParticles = 60;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 6f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 0.4f;
            s.radius = 0.8f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade();
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 4f;
            r.velocityScale = 0.04f;
            r.sharedMaterial = _dustMat;
            _out.Add(r);
            ps.Play();
            return ps;
        }

        private static ParticleSystem.MinMaxGradient Fade()
        {
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return new ParticleSystem.MinMaxGradient(g);
        }

        /// <summary>Colours and air as the place stands: ice blue and a green ribbon, or pale and a ribbon of gold once it is done.</summary>
        private void ApplyLight(bool atOnce)
        {
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].color = _lightWarm[i] ? WarmLight : _done ? Calm : IceLight;
            FillGlow();
            RibbonTone(_done ? Color.Lerp(Gold, Calm, 0.4f) : Ribbon);
            if (atOnce && _ribbon != null && _ribbon.gameObject.activeInHierarchy)
            {
                _ribbon.Clear(true);
                _ribbon.Simulate(12f, true, true);
                _ribbon.Play();
            }
            _liveDirty = true;
        }
    }
}
