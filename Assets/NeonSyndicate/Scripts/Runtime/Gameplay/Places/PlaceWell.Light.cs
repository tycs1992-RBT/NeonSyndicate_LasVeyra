using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The light and the air of the Veilwell: six lamps (three outside, three in the halls, never more than three at
    /// once), the painted light (rings with a dark heart, blades), the shadow of the tower that is not there, the
    /// spokes of the wheel, the wave that runs round the stones when they hum, and the motes that rain upward.
    /// </summary>
    public sealed partial class PlaceWellRig
    {
        private const int AtlasWide = 64, AtlasHigh = 32;

        private readonly List<Vector3> _liveV = new List<Vector3>();
        private readonly List<Vector2> _liveUv = new List<Vector2>();
        private readonly List<Color> _liveC = new List<Color>();
        private readonly List<int> _liveT = new List<int>();
        private Light[] _lights = new Light[0];
        private float[] _lightBase = new float[0];
        private bool[] _lightHall = new bool[0];
        private Material _glowMat, _moteMat, _shadowMat;
        private Mesh _glowOut, _glowDisc, _glowHalls, _liveMesh;
        private Renderer _liveLook;
        private ParticleSystem _motes;
        private bool _liveDirty = true, _lightHalls, _lightHigh;
        private float _liveClock;

        // ------------------------------------------------------------------ materials

        /// <summary>
        /// One small picture for all painted light: its left half a ring with a dark heart, its right half a blade
        /// with a bright middle. No soft ball anywhere. Laid over the picture (not added), so the colour of the well
        /// stays its colour over pale stone and bright sky, and it goes down as the eye opens at night.
        /// </summary>
        private void MakeLightMaterials()
        {
            Texture2D atlas = Own(new Texture2D(AtlasWide, AtlasHigh, TextureFormat.RGBA32, false));
            atlas.name = "Well light shapes";
            atlas.wrapMode = TextureWrapMode.Clamp;
            Texture2D blade = Own(new Texture2D(8, AtlasHigh, TextureFormat.RGBA32, false));
            blade.name = "Well mote";
            blade.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[AtlasWide * AtlasHigh], bp = new Color32[8 * AtlasHigh];
            for (int y = 0; y < AtlasHigh; y++)
            {
                float v = (y + 0.5f) / AtlasHigh, ends = Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(v * Mathf.PI)));
                for (int x = 0; x < AtlasWide; x++)
                {
                    float a;
                    if (x < AtlasWide / 2)
                    {
                        float u = (x + 0.5f) / (AtlasWide / 2), r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
                        // Dark heart, a hard bright ring, a thin skirt outside it.
                        a = r < 0.52f ? 0f : r < 0.6f ? (r - 0.52f) / 0.08f : r < 0.8f ? 1f : r < 0.96f ? Mathf.Lerp(1f, 0f, (r - 0.8f) / 0.16f) : 0f;
                    }
                    else
                    {
                        float u = (x - AtlasWide / 2 + 0.5f) / (AtlasWide / 2), d = Mathf.Abs(u - 0.5f) * 2f;
                        a = (d < 0.2f ? 1f : d < 0.5f ? Mathf.Lerp(1f, 0.25f, (d - 0.2f) / 0.3f) : 0.25f * Mathf.Clamp01((1f - d) * 2f)) * ends;
                    }
                    // A clear gutter between the two halves, so neither bleeds into the other.
                    if (x == AtlasWide / 2 - 1 || x == AtlasWide / 2 || x == 0 || x == AtlasWide - 1) a = 0f;
                    px[y * AtlasWide + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
                for (int x = 0; x < 8; x++)
                {
                    float d = Mathf.Abs((x + 0.5f) / 8f - 0.5f) * 2f;
                    bp[y * 8 + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01((1f - d) * 1.6f) * ends * (x == 0 || x == 7 ? 0f : 255f)));
                }
            }
            atlas.SetPixels32(px);
            atlas.Apply(false, true);
            blade.SetPixels32(bp);
            blade.Apply(false, true);
            _glowMat = Over(Own(BattleFx.LightMat("Well light", new Color(1.1f, 1.1f, 1.1f, 1f), atlas)), 1f);
            // On pale stone thin violet light turns pink: the painted colour is taken deeper.
            if (_glowMat != null && _glowMat.HasProperty("_Deepen")) _glowMat.SetFloat("_Deepen", 1.8f);
            _moteMat = Over(Own(BattleFx.LightMat("Well motes", new Color(1.9f * VeilLight.r, 1.9f * VeilLight.g + 0.2f, 1.9f * VeilLight.b, 0.95f), blade)), 0.7f);
            _shadowMat = Over(Own(BattleFx.LightMat("Well shadow", new Color(0.020f, 0.012f, 0.035f, 0.32f), Texture2D.whiteTexture)), 1f);
        }

        private static Material Over(Material m, float eyeShare)
        {
            if (m == null) return null;
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", eyeShare);
            return m;
        }

        // ------------------------------------------------------------------ painted light that stands

        private void MakeGlow()
        {
            if (_glowMat == null) return;
            _glowOut = Own(new Mesh { name = "Well light outside" });
            _glowDisc = Own(new Mesh { name = "Well light under the disc" });
            _glowHalls = Own(new Mesh { name = "Well light in the halls" });
            FillGlow();
            _zGround.Add(Shapes.MeshObject("Well light outside", _glowOut, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>());
            _zReal.Add(Shapes.MeshObject("Well light under the disc", _glowDisc, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>());
            _zHalls.Add(Shapes.MeshObject("Well light in the halls", _glowHalls, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>());
            _liveMesh = Own(new Mesh { name = "Well wheel light" });
            _liveMesh.MarkDynamic();
            _liveLook = Shapes.MeshObject("Well wheel light", _liveMesh, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>();
            if (_shadowMat != null) _zReal.Add(Shapes.MeshObject("Well tower shadow", Shadow(), new[] { _shadowMat }, transform, false).GetComponent<MeshRenderer>());
        }

        /// <summary>The shadow of the tower that is not there: strips on the court from the foot of the tower through the gate, with the door left light.</summary>
        private Mesh Shadow()
        {
            float[] d = PlaceWellPlan.ShadowData;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> col = new List<Color>();
            List<int> tri = new List<int>();
            for (int k = 0; k + 7 < d.Length; k += 8)
            {
                int n = v.Count;
                for (int j = 0; j < 4; j++)
                {
                    v.Add(new Vector3(d[k + j * 2], 0.1f, d[k + j * 2 + 1]));
                    uv.Add(new Vector2(0.5f, 0.5f));
                    col.Add(Color.white);
                }
                tri.Add(n); tri.Add(n + 1); tri.Add(n + 2); tri.Add(n); tri.Add(n + 2); tri.Add(n + 3);
            }
            Mesh mesh = Own(new Mesh { name = "Well tower shadow" });
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private Color Tone(int colour, float alpha)
        {
            // A solved Well is a calmer violet. The pale rose of its stone burned out to white rings on the floor as light.
            Color c = colour == 1 ? Color.Lerp(VeilLight, Day, 0.35f) : _done ? CalmLight : VeilLight;
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        /// <summary>All standing light as three meshes (the court, under the disc, the halls): one draw call each.</summary>
        private void FillGlow()
        {
            if (_glowOut == null) return;
            float[] g = PlaceWellPlan.GlowData;
            Mesh[] into = { _glowOut, _glowDisc, _glowHalls };
            for (int m = 0; m < into.Length; m++)
            {
                List<Vector3> v = new List<Vector3>();
                List<Vector2> uv = new List<Vector2>();
                List<Color> col = new List<Color>();
                List<int> tri = new List<int>();
                for (int k = 0; k + 11 < g.Length; k += 12)
                {
                    int zone = Mathf.RoundToInt(g[k + 11]);
                    int mine = zone > 0 ? 2 : g[k + 1] > 20f ? 1 : 0;
                    if (mine != m) continue;
                    Vector3 c = new Vector3(g[k], g[k + 1], g[k + 2]), right = new Vector3(g[k + 3], g[k + 4], g[k + 5]), up = new Vector3(g[k + 6], g[k + 7], g[k + 8]);
                    // A tall upright card is a blade of light, everything else a ring with a dark heart.
                    bool blade = Mathf.Abs(up.y) > 0.9f * up.magnitude && up.magnitude > 1.6f * right.magnitude;
                    // Daylight that falls into a dark hall is a breath of dust, not a solid white column.
                    int tone = Mathf.RoundToInt(g[k + 10]);
                    float share = tone == 1 ? (blade ? 0.10f : 0.26f) : blade ? 0.36f : 0.34f;
                    Quad(v, uv, col, tri, c, right, up, Tone(tone, g[k + 9] * share), blade);
                }
                into[m].Clear();
                into[m].SetVertices(v);
                into[m].SetUVs(0, uv);
                into[m].SetColors(col);
                into[m].SetTriangles(tri, 0);
                into[m].RecalculateBounds();
            }
        }

        /// <summary>One card of light, seen from both sides.</summary>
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

        /// <summary>A flat strip of full light from a to b (the heart of the blade picture, so it has hard edges).</summary>
        private void Strip(Vector3 a, Vector3 b, Vector3 half, Color tone)
        {
            int n = _liveV.Count;
            _liveV.Add(a - half); _liveV.Add(a + half); _liveV.Add(b + half); _liveV.Add(b - half);
            for (int j = 0; j < 4; j++) { _liveUv.Add(new Vector2(0.75f, 0.5f)); _liveC.Add(tone); }
            _liveT.Add(n); _liveT.Add(n + 2); _liveT.Add(n + 1); _liveT.Add(n); _liveT.Add(n + 3); _liveT.Add(n + 2);
            _liveT.Add(n); _liveT.Add(n + 1); _liveT.Add(n + 2); _liveT.Add(n); _liveT.Add(n + 2); _liveT.Add(n + 3);
        }

        /// <summary>
        /// The light that tells what is asked: a lit spoke and a lit piece of the rim for every open socket in the
        /// colour of its crystal, a breathing ring on every socket whose crystal is in the other world, a blade beside
        /// every mirror that has not grown, and the wave that runs round the standing stones when they hum.
        /// </summary>
        private void FillLive()
        {
            _liveV.Clear(); _liveUv.Clear(); _liveC.Clear(); _liveT.Clear();
            float beat = 0.7f + 0.3f * Mathf.Sin(_clock * 3.1f), floor = PlaceWellPlan.WheelFloor;
            if (_lightHigh)
            {
                for (int i = 0; i < Sockets; i++)
                {
                    float deg = PlaceWellPlan.SocketDegrees(i), t = deg * Mathf.Deg2Rad;
                    Vector3 across = new Vector3(-Mathf.Sin(t), 0f, Mathf.Cos(t));
                    Color tint = BattleFx.Tint(PlaceWellRules.SocketFamily(i));
                    if ((_lit & (1 << i)) != 0)
                    {
                        tint.a = 0.92f;
                        Strip(PlaceWellPlan.Round(deg, PlaceWellPlan.ShaftRadius + 0.5f, floor + 0.07f), PlaceWellPlan.Round(deg, PlaceWellPlan.SocketRadius - 0.95f, floor + 0.07f), across * 0.3f, tint);
                        for (int k = -3; k < 3; k++)
                            Strip(PlaceWellPlan.Round(deg + k * 7.4f, PlaceWellPlan.TowerOuter - 0.92f, floor + 0.07f), PlaceWellPlan.Round(deg + (k + 1) * 7.4f, PlaceWellPlan.TowerOuter - 0.92f, floor + 0.07f), new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * 0.22f, tint);
                        // The colour that opened it stays as a small blade at its foot: the answer, for whoever comes back.
                        Color key = BattleFx.Tint(PlaceWellRules.Wakes(i));
                        key.a = 0.9f;
                        Quad(_liveV, _liveUv, _liveC, _liveT, PlaceWellPlan.Round(deg, PlaceWellPlan.SocketRadius - 1.15f, floor + 0.5f), across * 0.14f, new Vector3(0f, 0.42f, 0f), key, true);
                    }
                    else if (!PlaceWellRules.There(i, _inner))
                    {
                        // An empty socket: its crystal stands in the other world.
                        Quad(_liveV, _liveUv, _liveC, _liveT, PlaceWellPlan.Socket(i) + new Vector3(0f, 1.3f + 0.25f * beat, 0f), new Vector3(0.55f, 0f, 0f), new Vector3(0f, 0f, 0.55f), Tone(0, 0.55f * beat), false);
                    }
                    else if (_wrong > 0f)
                    {
                        tint.a = 0.5f * _wrong;
                        Quad(_liveV, _liveUv, _liveC, _liveT, PlaceWellPlan.Socket(i) + new Vector3(0f, 1.25f, 0f), new Vector3(0.8f, 0f, 0f), new Vector3(0f, 0f, 0.8f), tint, false);
                    }
                }
                if (_lit == PlaceWellRules.AllLit && !_inner)
                    Quad(_liveV, _liveUv, _liveC, _liveT, new Vector3(PlaceWellPlan.LiftHead.x, _hubTop + 0.06f, PlaceWellPlan.LiftHead.z), new Vector3(2.6f, 0f, 0f), new Vector3(0f, 0f, 2.6f), Tone(0, 0.8f * beat), false);
            }
            if (_shown)
            {
                for (int i = 0; i < Stairs; i++)
                {
                    if ((_grown & (1 << i)) != 0) continue;
                    Color glass = BattleFx.Tint(WarFamily.Glass);
                    glass.a = 0.75f * beat;
                    Vector3 m = PlaceWellPlan.Mirror(i), inward = (new Vector3(PlaceWellPlan.TowerCentre.x, m.y, PlaceWellPlan.TowerCentre.z) - m).normalized;
                    Quad(_liveV, _liveUv, _liveC, _liveT, m + inward * 0.12f, Vector3.Cross(Vector3.up, inward) * 0.5f, new Vector3(0f, 1.5f, 0f), glass, true);
                }
            }
            if (Humming && !_lightHigh)
            {
                // A wave of light that runs round the ring: one stone after the other, twice a second.
                float[] s = PlaceWellPlan.StoneData;
                int stones = s.Length / 5;
                for (int k = 0; k < stones; k++)
                {
                    float wave = Mathf.Repeat(_clock * 0.5f - k / (float)stones, 1f), a = Mathf.Clamp01(1f - wave * 3f);
                    if (a <= 0.02f) continue;
                    float t = s[k * 5 + 4] * Mathf.Deg2Rad, high = s[k * 5 + 3];
                    Vector3 rad = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)), foot = new Vector3(s[k * 5], 0f, s[k * 5 + 2]);
                    Quad(_liveV, _liveUv, _liveC, _liveT, foot - rad * (1.02f - 0.035f * high * 0.5f) + new Vector3(0f, high * 0.5f, 0f), Vector3.Cross(Vector3.up, rad) * 0.45f, new Vector3(0f, high * 0.42f, 0f) + rad * (0.035f * high * 0.42f), Tone(0, 0.85f * a), true);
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

        /// <summary>The lamps (six, the one in the guardian's hall alone with shadows). Three stand outside, three in the halls.</summary>
        private void MakeLights()
        {
            float[] d = PlaceWellPlan.LightData;
            int count = d.Length / 6;
            bool low = Settings.Graphics == GraphicsPreset.Low;
            List<Light> lights = new List<Light>();
            List<float> strength = new List<float>();
            List<bool> hall = new List<bool>();
            for (int i = 0; i < count; i++)
            {
                int k = i * 6;
                bool shadow = d[k + 5] > 0.5f;
                // On the lowest setting only the well, the breach hall and the guardian's hall keep their lamp.
                if (low && i != 0 && i != 3 && !shadow) continue;
                Light l = HearthLook.Lamp(transform, new Vector3(d[k], d[k + 1], d[k + 2]), LampColour(i), d[k + 3], d[k + 4]);
                if (l == null) continue;
                l.name = "Well lamp " + i;
                if (shadow && !low) l.shadows = LightShadows.Soft;
                lights.Add(l);
                strength.Add(d[k + 4]);
                hall.Add(d[k + 2] > 40f);
            }
            _lights = lights.ToArray();
            _lightBase = strength.ToArray();
            _lightHall = hall.ToArray();
        }

        private Color LampColour(int i) { return _done ? Calm : i == 3 || i == 4 ? Color.Lerp(VeilLight, Day, 0.75f) : Color.Lerp(VeilLight, Day, 0.3f); }

        /// <summary>Only the lamps he can see burn: those of the halls in the halls, those of the ring outside them.</summary>
        private void ZoneLight(bool halls, bool high)
        {
            _lightHalls = halls;
            if (high != _lightHigh) { _lightHigh = high; _liveDirty = true; }
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].enabled = _near && _lightHall[i] == halls;
            Show(_liveLook, !halls);
        }

        private void LightsOn(bool on)
        {
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].enabled = on && _lightHall[i] == _lightHalls;
            if (_motes != null && _motes.gameObject.activeSelf != on) _motes.gameObject.SetActive(on);
        }

        /// <summary>The slow breath of the lamps, the swell of the moment, and the light of the wheel while it changes.</summary>
        private void LiveLight(float dt)
        {
            float swell = 1f + 1.2f * Mathf.Clamp01(_moment / 3f);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null || !_lights[i].enabled) continue;
                _lights[i].intensity = _lightBase[i] * swell * (_done ? 0.92f : 0.9f + 0.1f * Mathf.Sin(_clock * 0.7f + i * 1.9f));
            }
            if (_lightHalls) return;
            _liveClock -= dt;
            // Something breathes while a socket is empty, a mirror waits or the stones hum; otherwise the mesh stands.
            bool breathing = Humming || (_lightHigh && _lit != PlaceWellRules.AllLit) || (_shown && _grown != PlaceWellPlan.AllStairs) || (_lit == PlaceWellRules.AllLit && _lightHigh);
            if (_liveClock > 0f || (!breathing && !_liveDirty)) return;
            _liveClock = 0.08f;
            _liveDirty = false;
            FillLive();
        }

        // ------------------------------------------------------------------ the air

        /// <summary>The motes that rain upward out of the well, 70 m high: thin blades of the well's own light.</summary>
        private void MakeAir(bool far)
        {
            if (_moteMat == null) return;
            GameObject go = new GameObject("Well motes");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = PlaceWellPlan.TowerCentre + new Vector3(0f, 0.6f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.loop = true;
            m.prewarm = true;
            m.gravityModifier = 0f;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = new ParticleSystem.MinMaxCurve(12f, 16f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 5.6f);
            m.startSize = far ? new ParticleSystem.MinMaxCurve(0.5f, 0.9f) : new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            m.startColor = Color.white;
            m.maxParticles = far ? 90 : 220;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = far ? 6f : 14f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 0.8f;
            s.radius = 2.2f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.9f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 4f;
            r.velocityScale = 0f;
            r.sharedMaterial = _moteMat;
            _motes = ps;
            if (!_done) ps.Play();
        }

        /// <summary>The moment: the motes in the air stand almost still and no new one leaves the well.</summary>
        private void HoldMotes()
        {
            if (_motes == null) return;
            ParticleSystem.MainModule m = _motes.main;
            m.simulationSpeed = 0.08f;
            ParticleSystem.EmissionModule e = _motes.emission;
            e.rateOverTime = 0f;
        }

        /// <summary>Colours and air as the place stands: the colour of the Veil and restless, or pale and still once it is done.</summary>
        private void ApplyLight(bool atOnce)
        {
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].color = LampColour(i);
            FillGlow();
            _liveDirty = true;
            if (_moteMat != null)
            {
                Color c = _done ? Calm : VeilLight;
                _moteMat.color = new Color(1.9f * c.r, 1.9f * c.g + (_done ? 0f : 0.2f), 1.9f * c.b, 0.95f);
            }
            if (_motes == null) return;
            if (_done) _motes.Stop(true, atOnce ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
            else if (!_motes.isPlaying) _motes.Play();
        }
    }
}
