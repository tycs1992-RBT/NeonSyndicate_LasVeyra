using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The light of the Stormcage Spire: six lamps, the painted light that stands (lit edges of the ledges, the masts of
    /// the lift and the hoist, the lanes of the top ring), the light that tells the state of things (the sparking
    /// socket, the rims and the bus of the engines, the anchor rings), the hoop that turns round the crown, and the
    /// lightning with the ring of light that runs down the cages after it.
    /// </summary>
    public sealed partial class PlaceCageRig
    {
        private const int AtlasWide = 64, AtlasHigh = 32;
        private const float RingTop = 96f, RingFoot = 1.5f, RingRadius = 15.5f, HoopTurn = 7f;

        private readonly List<Vector3> _liveV = new List<Vector3>();
        private readonly List<Vector2> _liveUv = new List<Vector2>();
        private readonly List<Color> _liveC = new List<Color>();
        private readonly List<int> _liveT = new List<int>();
        private Light[] _lights = new Light[0];
        private float[] _lightBase = new float[0];
        private Material _glowMat, _hoopMat;
        private Mesh _glow, _liveMesh, _boltMesh, _bandMesh;
        private Transform _hoop, _band;
        private MeshRenderer _bolt, _bandLook;
        private bool _liveDirty = true;
        private float _liveClock, _strikeClock, _since = 100f, _hoopAngle = 35f;

        // ------------------------------------------------------------------ materials and shapes

        /// <summary>
        /// One small picture for all painted light: its left half a round light with a hard core and a thin halo, its
        /// right half a line with a bright middle. Laid over the picture (not added), so storm cyan stays cyan over
        /// pale sand and bright sky, and it goes down as the eye opens at night.
        /// </summary>
        private void MakeLightMaterials()
        {
            Texture2D atlas = Own(new Texture2D(AtlasWide, AtlasHigh, TextureFormat.RGBA32, false));
            atlas.name = "Cage light shapes";
            atlas.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[AtlasWide * AtlasHigh];
            for (int y = 0; y < AtlasHigh; y++)
                for (int x = 0; x < AtlasWide; x++)
                {
                    float v = (y + 0.5f) / AtlasHigh, a;
                    if (x < AtlasWide / 2)
                    {
                        float u = (x + 0.5f) / (AtlasWide / 2), r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
                        float halo = Mathf.Clamp01(1f - r);
                        a = r < 0.26f ? 1f : r < 0.34f ? Mathf.Lerp(1f, 0.34f, (r - 0.26f) / 0.08f) : 0.34f * halo * halo;
                    }
                    else
                    {
                        float u = (x - AtlasWide / 2 + 0.5f) / (AtlasWide / 2), d = Mathf.Abs(u - 0.5f) * 2f, side = Mathf.Clamp01(1f - d);
                        a = d < 0.3f ? 1f : d < 0.45f ? Mathf.Lerp(1f, 0.3f, (d - 0.3f) / 0.15f) : 0.3f * side * side;
                    }
                    // A clear gutter between the two halves, so neither bleeds into the other.
                    if (x == AtlasWide / 2 - 1 || x == AtlasWide / 2 || x == 0 || x == AtlasWide - 1) a = 0f;
                    px[y * AtlasWide + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            atlas.SetPixels32(px);
            atlas.Apply(false, true);
            _glowMat = Own(BattleFx.LightMat("Cage light", new Color(1.9f, 1.9f, 1.9f, 1f), atlas));
            if (_glowMat != null)
            {
                if (_glowMat.HasProperty("_DstBlend")) _glowMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (_glowMat.HasProperty("_EyeShare")) _glowMat.SetFloat("_EyeShare", 0.7f);
            }
            _hoopMat = _far ? Lit("Cage hoop", _done ? Calm : Storm, 1.6f) : _surface[3];
            MakeSkyMeshes();
        }

        /// <summary>A painted line is narrow and brightest in its middle: in the full colour of the storm it comes out white.</summary>
        private Color LineTone(int colour, float alpha)
        {
            Color c = Tone(colour, alpha);
            return colour == 1 || _done ? c : new Color(c.r * 0.24f, c.g * 0.78f, c.b * 0.74f, c.a);
        }

        private Color Tone(int colour, float alpha)
        {
            Color c = colour == 1 ? Pale : _done ? Calm : Storm;
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        /// <summary>One card of light, seen from both sides: a line (bright along its middle) or a round light.</summary>
        private static void Quad(List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> tri, Vector3 c, Vector3 right, Vector3 up, Color tone, bool line)
        {
            int n = v.Count;
            v.Add(c - right - up); v.Add(c + right - up); v.Add(c + right + up); v.Add(c - right + up);
            float u0 = line ? 0.5f : 0f, u1 = line ? 1f : 0.5f;
            uv.Add(new Vector2(u0, 0f)); uv.Add(new Vector2(u1, 0f)); uv.Add(new Vector2(u1, 1f)); uv.Add(new Vector2(u0, 1f));
            for (int j = 0; j < 4; j++) col.Add(tone);
            tri.Add(n); tri.Add(n + 2); tri.Add(n + 1); tri.Add(n); tri.Add(n + 3); tri.Add(n + 2);
            tri.Add(n); tri.Add(n + 1); tri.Add(n + 2); tri.Add(n); tri.Add(n + 2); tri.Add(n + 3);
        }

        private static void Fill(Mesh mesh, List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> tri)
        {
            if (mesh == null) return;
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>The bolt (a jagged line 200 m up from the crown, two crossed cards a piece) and the band of the ring that runs down (radius 1, to be scaled).</summary>
        private void MakeSkyMeshes()
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> col = new List<Color>();
            List<int> tri = new List<int>();
            float wide = _far ? 1.5f : 0.45f;
            Vector3 at = Vector3.zero;
            for (int i = 0; i < 9; i++)
            {
                // A fixed zigzag: the same bolt every time, turned afresh for each strike.
                Vector3 next = at + new Vector3(9f * Mathf.Sin(i * 2.4f + 0.7f), 22f, 9f * Mathf.Sin(i * 1.7f + 2.1f));
                Quad(v, uv, col, tri, (at + next) * 0.5f, new Vector3(wide, 0f, 0f), (next - at) * 0.5f, Color.white, true);
                Quad(v, uv, col, tri, (at + next) * 0.5f, new Vector3(0f, 0f, wide), (next - at) * 0.5f, Color.white, true);
                at = next;
            }
            _boltMesh = Own(new Mesh { name = "Cage bolt" });
            Fill(_boltMesh, v, uv, col, tri);
            v.Clear(); uv.Clear(); col.Clear(); tri.Clear();
            const int n = 24;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Quad(v, uv, col, tri, (p0 + p1) * 0.5f, new Vector3(0f, 1.1f, 0f), (p1 - p0) * 0.5f, Color.white, true);
            }
            _bandMesh = Own(new Mesh { name = "Cage ring of light" });
            Fill(_bandMesh, v, uv, col, tri);
        }

        // ------------------------------------------------------------------ painted light

        private void MakeGlow()
        {
            if (_glowMat == null) return;
            _glow = Own(new Mesh { name = "Cage light" });
            FillGlow();
            Shapes.MeshObject("Cage light", _glow, new[] { _glowMat }, transform, false);
            _liveMesh = Own(new Mesh { name = "Cage live light" });
            _liveMesh.MarkDynamic();
            Shapes.MeshObject("Cage live light", _liveMesh, new[] { _glowMat }, transform, false);
        }

        /// <summary>All standing light as one mesh: the lit edges that lead the eye up the tower. One draw call.</summary>
        private void FillGlow()
        {
            if (_glow == null) return;
            float[] g = PlaceCagePlan.GlowData;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> col = new List<Color>();
            List<int> tri = new List<int>();
            for (int k = 0; k + 11 < g.Length; k += 12)
            {
                Vector3 c = new Vector3(g[k], g[k + 1], g[k + 2]), across = new Vector3(g[k + 3], g[k + 4], g[k + 5]), along = new Vector3(g[k + 6], g[k + 7], g[k + 8]);
                Quad(v, uv, col, tri, c, across, along, g[k + 11] > 0.5f ? LineTone(Mathf.RoundToInt(g[k + 10]), g[k + 9]) : Tone(Mathf.RoundToInt(g[k + 10]), g[k + 9]), g[k + 11] > 0.5f);
            }
            Fill(_glow, v, uv, col, tri);
        }

        /// <summary>A line of light between two points, seen from every side.</summary>
        private void Line(Vector3 a, Vector3 b, float half, Color tone)
        {
            Vector3 along = (b - a) * 0.5f, side = Vector3.Cross(along, Vector3.up);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
            side = side.normalized * half;
            Vector3 other = Vector3.Cross(along, side).normalized * half;
            Quad(_liveV, _liveUv, _liveC, _liveT, (a + b) * 0.5f, side, along, tone, true);
            Quad(_liveV, _liveUv, _liveC, _liveT, (a + b) * 0.5f, other, along, tone, true);
        }

        private void Mote(Vector3 at, float size, Color tone)
        {
            Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(size, 0f, 0f), new Vector3(0f, size, 0f), tone, false);
            Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(0f, 0f, size), new Vector3(0f, size, 0f), tone, false);
        }

        private static Color Tint(WarFamily f, float alpha)
        {
            Color c = BattleFx.Tint(f);
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        /// <summary>
        /// The light that tells how things stand: the socket spits while the lift is dead, an anchor ring beats while it
        /// waits, each engine that runs wears a lit rim and feeds a bus line in the light of the family that was asked,
        /// the engine whose turn it is beats faintly, an armed pulse flickers on its engine in the light it shows.
        /// </summary>
        private void FillLive()
        {
            _liveV.Clear(); _liveUv.Clear(); _liveC.Clear(); _liveT.Clear();
            float beat = 0.7f + 0.3f * Mathf.Sin(_clock * 3.1f);
            if (!_doorOpen[0])
            {
                // Sparks: short lines that jump round the head of the socket.
                Vector3 head = PlaceCagePlan.SocketAt + new Vector3(0f, 0.25f, 0f);
                for (int j = 0; j < 3; j++)
                {
                    float a = Mathf.Floor(_clock * 9f + j * 1.7f) * 2.39f + j * 2.1f, r = 0.22f + 0.2f * Mathf.Abs(Mathf.Sin(a * 1.3f));
                    Line(head, head + new Vector3(Mathf.Cos(a) * r, 0.15f + 0.3f * Mathf.Sin(a * 0.7f), Mathf.Sin(a) * r), 0.035f, Tone(1, 0.95f));
                }
                Mote(head, 0.22f * beat + 0.1f, Tone(0, 0.9f));
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 ring = PlaceCagePlan.Ring(i, 4);
                Mote(ring, 0.3f * beat + 0.12f, Tone(0, 0.9f));
                if (_pull != i) continue;
                Vector3 he = PlaceCagePlan.PullAt(i, _pullFrom, _pullGone) + new Vector3(0f, 1.2f, 0f);
                Line(he, ring, 0.06f, Tone(1, 0.95f));
            }
            int next = PlaceCageRules.Next(_wheel);
            for (int i = 0; i < PlaceCageRules.Engines; i++)
            {
                bool lit = (_wheel.Lit & (1 << i)) != 0, armed = _wheel.Pulse > 0f && _wheel.PulseAt == i;
                if (!lit && !armed && i != next) continue;
                Vector3 hub = PlaceCagePlan.EngineHub(i), ahead = PlaceCagePlan.EngineOut(i), side = new Vector3(ahead.z, 0f, -ahead.x);
                float flick = armed ? (Mathf.Sin(_clock * 40f) > 0f ? 1f : 0.35f) : lit ? (_spark > 0f && i == _sparkAt - 1 ? 0.5f + 0.5f * Mathf.Sin(_clock * 30f) : 1f) : 0.22f + 0.16f * beat;
                Color tone = Tint(armed ? PlaceCagePlan.EngineShows(i) : PlaceCagePlan.EngineWants(i), flick);
                for (int j = 0; j < 12; j++)
                {
                    float a0 = j * Mathf.PI / 6f, a1 = (j + 1) * Mathf.PI / 6f;
                    Vector3 p0 = hub + side * (1.08f * Mathf.Cos(a0)) + new Vector3(0f, 1.08f * Mathf.Sin(a0), 0f), p1 = hub + side * (1.08f * Mathf.Cos(a1)) + new Vector3(0f, 1.08f * Mathf.Sin(a1), 0f);
                    Vector3 mid = (p0 + p1) * 0.5f;
                    Quad(_liveV, _liveUv, _liveC, _liveT, mid, (hub - mid).normalized * 0.07f, (p1 - p0) * 0.5f, tone, true);
                }
                if (!lit) continue;
                // The bus: from this engine across the floor, towards the bars, in the same light.
                Vector3 foot = hub + new Vector3(0f, -1.16f, 0f);
                Quad(_liveV, _liveUv, _liveC, _liveT, foot + ahead * 2.6f, side * 0.08f, ahead * 2.6f, tone, true);
            }
            for (int i = 0; i < 2; i++)
            {
                if (!_coil[i]) continue;
                Vector3 coil = (i == 0 ? PlaceCagePlan.CoilA : PlaceCagePlan.CoilB) + new Vector3(0f, 1.9f, 0f);
                Line(coil, coil + new Vector3(0f, 2.2f + 0.4f * beat, 0f), 0.06f, Tone(1, 0.9f));
            }
            Fill(_liveMesh, _liveV, _liveUv, _liveC, _liveT);
        }

        // ------------------------------------------------------------------ lamps

        /// <summary>The lamps (six at most, the one in the wheel room alone with shadows).</summary>
        private void MakeLights()
        {
            float[] d = PlaceCagePlan.LightData;
            int count = d.Length / 6;
            bool low = Settings.Graphics == GraphicsPreset.Low;
            List<Light> lights = new List<Light>();
            List<float> strength = new List<float>();
            for (int i = 0; i < count; i++)
            {
                int k = i * 6;
                bool shadow = d[k + 5] > 0.5f;
                // On the lowest setting only the foot, the wheel room and the top ring keep their lamp.
                if (low && i != 0 && i != 4 && !shadow) continue;
                Light l = HearthLook.Lamp(transform, new Vector3(d[k], d[k + 1], d[k + 2]), _done ? Calm : Color.Lerp(Storm, Pale, 0.35f), d[k + 3], d[k + 4]);
                if (l == null) continue;
                l.name = "Cage lamp " + i;
                if (shadow && !low) l.shadows = LightShadows.Soft;
                lights.Add(l);
                strength.Add(d[k + 4]);
            }
            _lights = lights.ToArray();
            _lightBase = strength.ToArray();
        }

        private void LightsOn(bool on)
        {
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].enabled = on;
            if (on) return;
            if (_bolt != null) _bolt.enabled = false;
            if (_bandLook != null) _bandLook.enabled = false;
        }

        /// <summary>The slow breath of the lamps, the flash of a strike, the swell of the moment, and the light that tells.</summary>
        private void LiveLight(float dt)
        {
            float flash = Mathf.Clamp01(1f - _since / 0.5f), swell = 1f + 0.25f * flash + 0.25f * Mathf.Clamp01(_moment / 3f);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                // Never over the 2.5 the budget allows.
                _lights[i].intensity = Mathf.Min(2.5f, _lightBase[i] * swell * (_done ? 0.92f : 0.9f + 0.1f * Mathf.Sin(_clock * 0.7f + i * 1.9f)));
            }
            _liveClock -= dt;
            if (_liveMesh == null || (_liveClock > 0f && !_liveDirty)) return;
            _liveClock = 0.08f;
            _liveDirty = false;
            FillLive();
        }

        private void ApplyLight()
        {
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].color = _done ? Calm : Color.Lerp(Storm, Pale, 0.35f);
            FillGlow();
            _liveDirty = true;
        }

        // ------------------------------------------------------------------ the hoop, the lightning, the ring that runs down

        private void MakeHoop()
        {
            LookPart part = Part("place_cage_hoop");
            if (part == null) return;
            GameObject go = Shapes.MeshObject("Cage hoop", part.Levels[0], new[] { _hoopMat }, transform, false);
            _hoop = go.transform;
            _hoop.localPosition = PlaceCagePlan.HoopAt;
            _hoop.localRotation = Quaternion.Euler(PlaceCagePlan.HoopTilt, _hoopAngle, 0f);
        }

        private void MakeSky()
        {
            if (_glowMat == null) return;
            GameObject bolt = Shapes.MeshObject("Cage bolt", _boltMesh, new[] { _glowMat }, transform, false);
            bolt.transform.localPosition = PlaceCagePlan.CrownTip;
            _bolt = bolt.GetComponent<MeshRenderer>();
            _bolt.enabled = false;
            GameObject band = Shapes.MeshObject("Cage ring of light", _bandMesh, new[] { _glowMat }, transform, false);
            _band = band.transform;
            _bandLook = band.GetComponent<MeshRenderer>();
            _bandLook.enabled = false;
        }

        /// <summary>Lightning takes the crown now, whatever the clock says.</summary>
        private void StrikeNow()
        {
            _strikeClock = 0f;
            _since = 0f;
            if (_bolt != null) _bolt.transform.localRotation = Quaternion.Euler(0f, Mathf.Repeat(_clock * 137f, 360f), 0f);
            BattleFx.Impact(transform.TransformPoint(PlaceCagePlan.CrownTip), Vector3.up, WarFamily.Storm, 3f);
        }

        /// <summary>The hoop turns, the clock of the lightning runs (it rests once the place is done), the bolt flickers, the ring runs down.</summary>
        private void Sky(float dt)
        {
            _hoopAngle = Mathf.Repeat(_hoopAngle + HoopTurn * dt, 360f);
            if (_hoop != null) _hoop.localRotation = Quaternion.Euler(PlaceCagePlan.HoopTilt, _hoopAngle, 0f);
            _since += dt;
            if (!_done)
            {
                _strikeClock += dt;
                if (_strikeClock >= PlaceCageRules.StrikeEvery) StrikeNow();
            }
            if (_bolt != null)
            {
                // Two beats of light with a dark blink between them.
                bool on = _since < PlaceCageRules.BoltSeconds && (_since < 0.16f || _since > 0.22f);
                if (_bolt.enabled != on) _bolt.enabled = on;
            }
            if (_bandLook == null) return;
            float down = PlaceCageRules.RingDown(_since);
            bool shown = down >= 0f;
            if (_bandLook.enabled != shown) _bandLook.enabled = shown;
            if (!shown) return;
            _band.localPosition = new Vector3(PlaceCagePlan.Axis.x, Mathf.Lerp(RingTop, RingFoot, down), PlaceCagePlan.Axis.z);
            _band.localScale = new Vector3(RingRadius, 1f, RingRadius);
        }

        // ------------------------------------------------------------------ the far shape: nothing here ticks in a script

        private ParticleSystem MeshSystem(string name, Vector3 at, Mesh mesh, Material mat, float life, float burstAt, Color tone)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.duration = PlaceCageRules.StrikeEvery;
            m.loop = true;
            m.prewarm = false;
            m.startLifetime = life;
            m.startSpeed = 0f;
            m.startSize = 1f;
            m.startColor = tone;
            m.gravityModifier = 0f;
            m.maxParticles = 2;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(burstAt, 1) });
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = false;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            r.alignment = ParticleSystemRenderSpace.Local;
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>
        /// The sky of the far shape: the hoop turns by itself, and unless the place is done the bolt strikes every
        /// twenty seconds and the ring runs down after it. The bolt and the ring are never seen in the same moment, so
        /// the far shape is three draw calls at most.
        /// </summary>
        private void MakeFarSky()
        {
            LookPart hoop = Part("place_cage_hoop");
            if (hoop != null && _hoopMat != null)
            {
                ParticleSystem turn = MeshSystem("Cage hoop far", PlaceCagePlan.HoopAt, hoop.Levels[0], _hoopMat, 100000f, 0f, Color.white);
                ParticleSystem.MainModule m = turn.main;
                m.duration = 100000f;
                m.maxParticles = 1;
                m.startRotation3D = true;
                m.startRotationX = PlaceCagePlan.HoopTilt * Mathf.Deg2Rad;
                m.startRotationY = _hoopAngle * Mathf.Deg2Rad;
                m.startRotationZ = 0f;
                ParticleSystem.RotationOverLifetimeModule rot = turn.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = 0f;
                rot.y = HoopTurn * Mathf.Deg2Rad;
                rot.z = 0f;
                turn.Play();
            }
            if (_done || _glowMat == null) return;
            ParticleSystem bolt = MeshSystem("Cage bolt far", PlaceCagePlan.CrownTip, _boltMesh, _glowMat, PlaceCageRules.BoltSeconds - 0.05f, 2f, new Color(0.85f, 0.97f, 1f, 1f));
            bolt.Play();
            ParticleSystem ring = MeshSystem("Cage ring far", new Vector3(PlaceCagePlan.Axis.x, RingTop, PlaceCagePlan.Axis.z), _bandMesh, _glowMat, PlaceCageRules.RingSeconds, 2f + PlaceCageRules.BoltSeconds, Tone(0, 1f));
            ParticleSystem.MainModule rm = ring.main;
            rm.startSize3D = true;
            rm.startSizeX = RingRadius;
            rm.startSizeY = 1.6f;
            rm.startSizeZ = RingRadius;
            ParticleSystem.VelocityOverLifetimeModule vel = ring.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            float speed = -(RingTop - RingFoot) / PlaceCageRules.RingSeconds;
            vel.x = 0f;
            vel.y = speed;
            vel.z = 0f;
            ring.Play();
        }
    }
}
