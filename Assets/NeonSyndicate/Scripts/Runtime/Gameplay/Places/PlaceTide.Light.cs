using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The light and the air of the Tidegrave: six lamps, the painted light (shafts, wells with a hard core, the chain
    /// of motes from every knot to its slab, the cracks of the wall), the stones that fall upward, the whirl of sand
    /// over the pit and the sand that runs up out of the wheel room.
    /// </summary>
    public sealed partial class PlaceTideRig
    {
        private const int AtlasWide = 64, AtlasHigh = 32;

        private readonly List<Vector3> _liveV = new List<Vector3>();
        private readonly List<Vector2> _liveUv = new List<Vector2>();
        private readonly List<Color> _liveC = new List<Color>();
        private readonly List<int> _liveT = new List<int>();
        private Light[] _lights = new Light[0];
        private float[] _lightBase = new float[0];
        private Material _glowMat, _dustMat;
        private Mesh _glowOut, _glowIn, _liveMesh;
        private ParticleSystem _stones, _whirl, _sandIn, _plume;
        private bool _liveDirty = true;
        private float _liveClock;

        // ------------------------------------------------------------------ materials

        /// <summary>
        /// One small picture for all painted light: its left half a glint of cut rays round a six sided core, its
        /// right half a shaft with a bright middle. Laid over the picture (not added), so violet stays violet over pale
        /// sand and bright sky, and it goes down as the eye opens at night.
        /// </summary>
        private void MakeLightMaterials()
        {
            Texture2D atlas = Own(new Texture2D(AtlasWide, AtlasHigh, TextureFormat.RGBA32, false));
            atlas.name = "Tide light shapes";
            atlas.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[AtlasWide * AtlasHigh];
            for (int y = 0; y < AtlasHigh; y++)
                for (int x = 0; x < AtlasWide; x++)
                {
                    float v = (y + 0.5f) / AtlasHigh, a;
                    if (x < AtlasWide / 2)
                    {
                        // A glint with cut rays, as the powers have it: a round ball of light looks like fog.
                        a = PowerFlareRules.Flare((x + 0.5f) / (AtlasWide / 2) * 2f - 1f, v * 2f - 1f);
                    }
                    else
                    {
                        float u = (x - AtlasWide / 2 + 0.5f) / (AtlasWide / 2), d = Mathf.Abs(u - 0.5f) * 2f, side = Mathf.Clamp01(1f - d);
                        float ends = Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(v * Mathf.PI)));
                        a = (d < 0.16f ? 1f : d < 0.26f ? Mathf.Lerp(1f, 0.3f, (d - 0.16f) / 0.10f) : 0.3f * side * side) * ends;
                    }
                    // A clear gutter between the two halves, so neither bleeds into the other.
                    if (x == AtlasWide / 2 - 1 || x == AtlasWide / 2 || x == 0 || x == AtlasWide - 1) a = 0f;
                    px[y * AtlasWide + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            atlas.SetPixels32(px);
            atlas.Apply(false, true);
            _glowMat = Over(Own(BattleFx.LightMat("Tide light", new Color(1.9f, 1.9f, 1.9f, 1f), atlas)), 0.7f);
            _dustMat = Over(Own(BattleFx.LightMat("Tide dust", new Color(SandLight.r, SandLight.g, SandLight.b, 0.2f), Tex.SoftDot())), 0.45f);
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
            _glowOut = Own(new Mesh { name = "Tide light outside" });
            _glowIn = Own(new Mesh { name = "Tide light inside" });
            FillGlow(_glowOut, 0);
            FillGlow(_glowIn, 1);
            _out.Add(Shapes.MeshObject("Tide light outside", _glowOut, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>());
            _inWheel.Add(Shapes.MeshObject("Tide light inside", _glowIn, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>());
            _liveMesh = Own(new Mesh { name = "Tide chains" });
            _liveMesh.MarkDynamic();
            _out.Add(Shapes.MeshObject("Tide chains", _liveMesh, new[] { _glowMat }, transform, false).GetComponent<MeshRenderer>());
        }

        private Color Tone(int colour, float alpha)
        {
            Color c = colour == 1 ? Pale : colour == 2 ? SandLight : _done ? Calm : Violet;
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        /// <summary>All standing light of one side (0 outside, 1 inside) as one mesh: one draw call.</summary>
        private void FillGlow(Mesh mesh, int zone)
        {
            if (mesh == null) return;
            float[] g = PlaceTidePlan.GlowData;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> col = new List<Color>();
            List<int> tri = new List<int>();
            for (int k = 0; k + 11 < g.Length; k += 12)
            {
                if (Mathf.RoundToInt(g[k + 11]) != zone) continue;
                Vector3 c = new Vector3(g[k], g[k + 1], g[k + 2]), right = new Vector3(g[k + 3], g[k + 4], g[k + 5]), up = new Vector3(g[k + 6], g[k + 7], g[k + 8]);
                // A tall upright card is a shaft, everything else a round light.
                bool shaft = Mathf.Abs(up.y) > 0.9f * up.magnitude && up.magnitude > 1.6f * right.magnitude;
                int tone = Mathf.RoundToInt(g[k + 10]);
                // Sand has no light of its own: only its falling shafts stay, thin. A pale shaft would stand there as a board.
                if (tone == 2 && !shaft) continue;
                float strength = g[k + 9] * (shaft && tone != 0 ? 0.28f : 0.75f);
                Quad(v, uv, col, tri, c, right, up, Tone(shaft && tone == 1 ? 0 : tone, strength), shaft);
            }
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>One card of light, seen from both sides.</summary>
        private static void Quad(List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> tri, Vector3 c, Vector3 right, Vector3 up, Color tone, bool shaft)
        {
            int n = v.Count;
            v.Add(c - right - up); v.Add(c + right - up); v.Add(c + right + up); v.Add(c - right + up);
            float u0 = shaft ? 0.5f : 0f, u1 = shaft ? 1f : 0.5f;
            uv.Add(new Vector2(u0, 0f)); uv.Add(new Vector2(u1, 0f)); uv.Add(new Vector2(u1, 1f)); uv.Add(new Vector2(u0, 1f));
            for (int j = 0; j < 4; j++) col.Add(tone);
            tri.Add(n); tri.Add(n + 2); tri.Add(n + 1); tri.Add(n); tri.Add(n + 3); tri.Add(n + 2);
            tri.Add(n); tri.Add(n + 1); tri.Add(n + 2); tri.Add(n); tri.Add(n + 2); tri.Add(n + 3);
        }

        private void Mote(Vector3 at, float size, Color tone)
        {
            Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(size, 0f, 0f), new Vector3(0f, size, 0f), tone, false);
            Quad(_liveV, _liveUv, _liveC, _liveT, at, new Vector3(0f, 0f, size), new Vector3(0f, size, 0f), tone, false);
        }

        /// <summary>
        /// The light that tells the way over the pit: a chain of motes from every knot to its waiting slab (it shows which
        /// way the slab will come), the next knot and its slab brighter than the rest, and the cracks of the wall.
        /// </summary>
        private void FillLive()
        {
            _liveV.Clear(); _liveUv.Clear(); _liveC.Clear(); _liveT.Clear();
            float beat = 0.75f + 0.25f * Mathf.Sin(_clock * 3.1f);
            int next = -1;
            for (int i = 0; i < _slab.Length && next < 0; i++) if (!_slabPulled[i]) next = i;
            for (int i = 0; i < _slab.Length; i++)
            {
                if (_slabT[i] >= 1f) continue;
                bool lead = i == next;
                Vector3 knot = PlaceTidePlan.Knot(i), slab = PlaceTidePlan.SlabAt(i, _slabT[i]) + new Vector3(0f, 0.35f, 0f);
                Mote(knot, lead ? 0.75f * beat + 0.2f : 0.5f, Tone(0, lead ? 0.95f : 0.55f));
                float far = (slab - knot).magnitude;
                int count = Mathf.Clamp(Mathf.RoundToInt(far / 1.1f), 2, 18);
                for (int j = 1; j < count; j++)
                {
                    // The motes run from the slab to the knot: the way the slab will go.
                    float t = (j - Mathf.Repeat(_clock * (lead ? 0.7f : 0.3f), 1f)) / count;
                    if (t <= 0.02f) continue;
                    Mote(Vector3.Lerp(knot, slab, t), lead ? 0.2f : 0.13f, Tone(0, lead ? 0.9f : 0.5f));
                }
                if (!lead && !_slabPulled[i]) continue;
                // A ring of light lies on the slab that is next, or that comes.
                Quad(_liveV, _liveUv, _liveC, _liveT, slab - new Vector3(0f, 0.28f, 0f), new Vector3(1.5f, 0f, 0f), new Vector3(0f, 0f, 1.5f), Tone(0, 0.6f * beat), false);
            }
            if (_wallStands)
            {
                TideSolid wall = PlaceTidePlan.WallBox();
                float x = wall.At.x - wall.Size.x * 0.5f - 0.04f, foot = wall.At.y - wall.Size.y * 0.5f, flare = 0.55f + 0.45f * Mathf.Clamp01(_bump);
                for (int c = 0; c < 3; c++)
                {
                    float z = wall.At.z + (c - 1) * 1.6f, last = z;
                    for (int j = 0; j < 6; j++)
                    {
                        float y0 = foot + 0.3f + j * 0.75f, zz = z + 0.45f * Mathf.Sin(c * 2.1f + j * 1.7f);
                        Vector3 mid = new Vector3(x, y0 + 0.375f, (last + zz) * 0.5f);
                        Quad(_liveV, _liveUv, _liveC, _liveT, mid, new Vector3(0f, 0f, 0.09f + Mathf.Abs(zz - last) * 0.5f), new Vector3(0f, 0.42f, 0f), Tone(0, flare), true);
                        last = zz;
                    }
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

        /// <summary>The lamps (six at most, the one in the guardian's hall alone with shadows).</summary>
        private void MakeLights()
        {
            float[] d = PlaceTidePlan.LightData;
            int count = d.Length / 6;
            bool low = Settings.Graphics == GraphicsPreset.Low;
            List<Light> lights = new List<Light>();
            List<float> strength = new List<float>();
            for (int i = 0; i < count; i++)
            {
                int k = i * 6;
                bool shadow = d[k + 5] > 0.5f;
                // On the lowest setting only the gate, the wheel room and the guardian's hall keep their lamp.
                if (low && i != 0 && i != 2 && !shadow) continue;
                Light l = HearthLook.Lamp(transform, new Vector3(d[k], d[k + 1], d[k + 2]), i < 2 ? Color.Lerp(Violet, Pale, 0.4f) : Pale, d[k + 3], d[k + 4]);
                if (l == null) continue;
                l.name = "Tide lamp " + i;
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
            Active(_stones, on); Active(_whirl, on); Active(_sandIn, on); Active(_plume, on);
        }

        private static void Active(ParticleSystem ps, bool on)
        {
            if (ps != null && ps.gameObject.activeSelf != on) ps.gameObject.SetActive(on);
        }

        /// <summary>The slow breath of the lamps, the swell of the moment, and the chains while he is outside.</summary>
        private void LiveLight(float dt)
        {
            float swell = 1f + 1.2f * Mathf.Clamp01(_moment / 3f);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                _lights[i].intensity = _lightBase[i] * swell * (_done ? 0.92f : 0.9f + 0.1f * Mathf.Sin(_clock * 0.7f + i * 1.9f));
            }
            _liveClock -= dt;
            bool shown = (_zoneKey & 1) != 0;
            if (!shown || (_liveClock > 0f && !_liveDirty)) return;
            // Once every slab lies in its place and the wall is gone there is nothing left to draw.
            bool idle = SlabsIn == PlaceTidePlan.AllSlabs && !_wallStands;
            if (idle && !_liveDirty) return;
            _liveClock = 0.08f;
            _liveDirty = false;
            FillLive();
        }

        // ------------------------------------------------------------------ the air

        private void MakeAir()
        {
            _stones = Stones(false);
            _whirl = Whirl();
            _sandIn = Sand("Tide sand rising", PlaceTidePlan.WellAt, 1.6f, 6f, 0.9f, _inWheel);
            _plume = Sand("Tide sand plume", PlaceTidePlan.OculusAt, 4.5f, 5f, 1.6f, _out);
        }

        private static ParticleSystem NewSystem(Transform parent, string name, Vector3 at)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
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

        /// <summary>The stones that fall upward: they leave the sunk limb of the ring and rise through the break in its crown.</summary>
        private ParticleSystem Stones(bool far)
        {
            ParticleSystem ps = NewSystem(transform, "Tide stones", PlaceTidePlan.StonesFoot);
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(26f, 34f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            m.startSize = far ? new ParticleSystem.MinMaxCurve(2.4f, 5f) : new ParticleSystem.MinMaxCurve(0.7f, 2.4f);
            m.startRotation3D = true;
            m.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.2f);
            m.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.2f);
            m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.2f);
            m.startColor = Color.white;
            m.maxParticles = far ? 36 : 64;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = far ? 1.1f : 2f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 2.5f;
            s.radius = 3f;
            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            rot.y = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            rot.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.06f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            LookPart part = LookKit.Get("place_tide_stone");
            if (part != null && part.Levels != null && part.Levels.Length > 0 && part.Levels[0] != null)
            {
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = part.Levels[0];
                r.alignment = ParticleSystemRenderSpace.Local;
                r.sharedMaterial = _basaltOut;
            }
            else if (_dustMat != null) r.sharedMaterial = _dustMat;
            else r.sharedMaterial = _basaltOut;
            if (!far) _out.Add(r);
            ps.Play();
            return ps;
        }

        /// <summary>The slow whirl of sand over the pit: wide veils of dust that go round.</summary>
        private ParticleSystem Whirl()
        {
            if (_dustMat == null) return null;
            ParticleSystem ps = NewSystem(transform, "Tide whirl", new Vector3(0f, PlaceTidePlan.SlabTop - 5f, PlaceTidePlan.PitZ));
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(12f, 18f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
            m.startSize = new ParticleSystem.MinMaxCurve(5f, 10f);
            m.startColor = new Color(1f, 1f, 1f, 0.32f);
            m.maxParticles = 48;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 3f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Circle;
            s.radius = PlaceTidePlan.PitRadius - 4f;
            s.radiusThickness = 0.7f;
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            // The system looks up along its own z: the whirl turns about that.
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0.16f, 0.3f);
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade();
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _dustMat;
            _out.Add(r);
            ps.Play();
            return ps;
        }

        /// <summary>A thin column of sand that runs upward: over the well of the wheel room, and out of its oculus once the wheel is solved.</summary>
        private ParticleSystem Sand(string name, Vector3 at, float life, float speed, float radius, List<Renderer> zone)
        {
            if (_dustMat == null) return null;
            ParticleSystem ps = NewSystem(transform, name, at);
            ParticleSystem.MainModule m = ps.main;
            m.prewarm = false;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.8f, life);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.8f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.5f);
            m.startColor = new Color(1f, 1f, 1f, 0.9f);
            m.maxParticles = 220;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 0f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 1.5f;
            s.radius = radius;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade();
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 3f;
            r.velocityScale = 0.05f;
            r.sharedMaterial = _dustMat;
            zone.Add(r);
            ps.Play();
            return ps;
        }

        private static ParticleSystem.MinMaxGradient Fade()
        {
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return new ParticleSystem.MinMaxGradient(g);
        }

        private static void Rate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = rate;
        }

        /// <summary>The sand over the well runs faster with every stone that is awake; solved, it pours up out of the oculus.</summary>
        private void ShowSand()
        {
            int lit = 0;
            for (int i = 0; i < PlaceTideRules.Stones; i++) if ((_wheel.Lit & (1 << i)) != 0) lit++;
            Rate(_sandIn, _wheel.Solved ? (_done ? 24f : 90f) : lit * 14f);
            Rate(_plume, _wheel.Solved && !_done ? 36f : 0f);
        }

        /// <summary>The moment: the stones in the air stand almost still and no new one leaves the ring.</summary>
        private void HoldStones()
        {
            if (_stones == null) return;
            ParticleSystem.MainModule m = _stones.main;
            m.simulationSpeed = 0.08f;
            Rate(_stones, 0f);
        }

        /// <summary>Colours and air as the place stands: violet and restless, or pale and still once it is done.</summary>
        private void ApplyLight(bool atOnce)
        {
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].color = _done ? Calm : i < 2 ? Color.Lerp(Violet, Pale, 0.4f) : Pale;
            FillGlow(_glowOut, 0);
            FillGlow(_glowIn, 1);
            _liveDirty = true;
            ParticleSystemStopBehavior how = atOnce ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting;
            if (_stones != null)
            {
                if (_done) _stones.Stop(true, how);
                else if (!_stones.isPlaying) _stones.Play();
            }
            if (_whirl != null)
            {
                if (_done) _whirl.Stop(true, how);
                else if (!_whirl.isPlaying) _whirl.Play();
            }
            if (_built) ShowSand();
        }
    }
}
