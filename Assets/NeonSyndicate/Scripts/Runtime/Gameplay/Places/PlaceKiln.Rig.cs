using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The standing Kiln: owns everything it made (and takes it away with itself), moves the five doors, works the great
    /// bellows every nine seconds, lets the fires flicker, and turns the place gold and calm when it is done. The same
    /// class carries the far shape, which only stands there.
    /// </summary>
    public sealed class PlaceKilnRig : MonoBehaviour
    {
        private const float DoorTime = 1.2f, BellowsEvery = 9f, BellowsTakes = 2.4f, NearRange = 170f;
        private static readonly Color Ember = new Color(1f, 0.40f, 0.09f), Gold = new Color(1f, 0.74f, 0.30f);
        private static readonly Color EmberVein = new Color(1f, 0.34f, 0.05f), GoldVein = new Color(1f, 0.70f, 0.24f);

        private readonly List<Object> _owned = new List<Object>();
        private readonly List<MeshRenderer> _veined = new List<MeshRenderer>();
        private readonly List<int> _veinSlot = new List<int>();
        private readonly Transform[] _doors = new Transform[5];
        private readonly float[] _doorShut = new float[5], _doorDrop = new float[5], _doorAt = new float[5];
        private readonly bool[] _doorOpen = new bool[5];
        private Light[] _lights = new Light[0];
        private float[] _lightBase = new float[0];
        private Material _rockOut, _rockIn, _slag, _iron, _hide, _veinHot, _veinGold, _glowHot, _glowGold;
        private MeshRenderer _glow;
        private Transform _bellows, _solids;
        private ParticleSystem _sparks, _flameHot, _flameGold;
        private bool _done, _far, _near = true, _moving;
        private float _clock, _look;

        /// <summary>True once the place is done: gold, calm, the short cut open.</summary>
        public bool Done { get { return _done; } }

        /// <summary>0 at rest, up to 1 while the bellows press: for whoever wants to hang a sound or a gust on the breath.</summary>
        public float Breath { get; private set; }

        /// <summary>Makes the frame, the spots, the materials and the five doors; the rest follows in Step.</summary>
        internal static PlaceKilnRig Begin(PlaceSite s, Transform root, PlaceParts p)
        {
            GameObject go = new GameObject(string.IsNullOrEmpty(s.Name) ? "Cinderthroat Kiln" : s.Name);
            if (root != null) go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(s.Origin, Quaternion.Euler(0f, s.Yaw, 0f));
            PlaceKilnRig rig = go.AddComponent<PlaceKilnRig>();
            rig._done = s.Done;
            PlaceKiln.FillSpots(s, p);
            rig.MakeMaterials();
            rig.MakeDoors(p);
            p.SetDoor = rig.SetDoor;
            p.SetDone = rig.SetDone;
            return rig;
        }

        /// <summary>One step of the build (1 to PlaceKiln.StepCount - 1): solid boxes first, then the rock, then light.</summary>
        internal void Step(int step)
        {
            int half = PlaceKilnPlan.SolidCount / 2;
            switch (step)
            {
                case 1: MakeSolids(0, half); break;
                case 2: MakeSolids(half, PlaceKilnPlan.SolidCount); break;
                case 3: Place("place_kiln_rock", Vector3.zero, false, ShadowCastingMode.On); break;
                case 4: Place("place_kiln_hall", Vector3.zero, true, ShadowCastingMode.On); break;
                case 5: Place("place_kiln_breach", Vector3.zero, true, ShadowCastingMode.On); break;
                case 6:
                    // The hearth lies under the floor: the floor must stop its light, also seen from below.
                    Place("place_kiln_guard", Vector3.zero, true, ShadowCastingMode.TwoSided);
                    GameObject bellows = Place("place_kiln_bellows", PlaceKilnPlan.BellowsAt, true, ShadowCastingMode.On);
                    if (bellows != null)
                    {
                        _bellows = bellows.transform;
                        _bellows.localRotation = Quaternion.Euler(-PlaceKilnPlan.BellowsTilt, 0f, 0f);
                    }
                    break;
                case 7: DressDoors(); MakeGlow(false); break;
                default: MakeFire(); Apply(true); break;
            }
        }

        /// <summary>The far shape: the rock, the light in the crack and over the mouth, and the sparks while the place is not done.</summary>
        internal void MakeFar(bool done)
        {
            _far = true;
            _done = done;
            enabled = false;
            MakeMaterials();
            Place("place_kiln_far", Vector3.zero, false, ShadowCastingMode.Off);
            MakeGlow(true);
            if (!done) _sparks = Sparks(true);
            Apply(true);
        }

        // ------------------------------------------------------------------ materials

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        private T Own<T>(T thing) where T : Object
        {
            if (thing != null) _owned.Add(thing);
            return thing;
        }

        private void MakeMaterials()
        {
            bool look = LookKit.On;
            _rockOut = look ? LookKit.Surface("place_kiln_rock", "rock", "red") : null;
            if (_rockOut == null) _rockOut = Mats.Solid(C(0.46f, 0.20f, 0.12f), 0.12f);
            if (look)
            {
                // Inside, the same red stone, but dark: only the fires show it.
                LookRow rock = new LookRow { Map = "RockCliff", Tile = 4.6f, Desat = 0.05f, Tint = C(0.50f, 0.34f, 0.27f), Bump = 1.5f, Smooth = 0.6f, Grime = 0.3f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f, Map2 = "RockDry", Tile2 = 2.6f, Tint2 = C(0.40f, 0.27f, 0.21f), BlendSize = 6f, BlendBias = -0.16f, Strata = 1f, Vary = true };
                _rockIn = Kit(Own(LookMats.Make("Kiln inner rock", rock)));
                // Slag: black, glassy, run and set.
                LookRow slag = new LookRow { Map = "RockDry", Tile = 1.4f, Desat = 1f, Bump = 1.1f, Smooth = 1.0f, SmoothAdd = 0.14f, Grime = 0.1f, Moss = 0f, Dust = 0.15f, Snow = 0f, Wet = 0f };
                _slag = Kit(Own(LookMats.Make("Kiln slag", slag, LookMats.TintTo(slag, C(0.040f, 0.036f, 0.040f)))));
                _iron = LookKit.Surface("place_kiln_hall", "iron", "");
            }
            if (_rockIn == null) _rockIn = Mats.Solid(C(0.22f, 0.10f, 0.06f), 0.1f);
            if (_slag == null) _slag = Mats.Solid(C(0.03f, 0.03f, 0.035f), 0.85f);
            if (_iron == null) _iron = Mats.DarkMetal;
            _hide = Mats.Solid(C(0.15f, 0.085f, 0.055f), 0.25f);
            _veinHot = Vein("Kiln vein", EmberVein, 1.5f);
            _veinGold = Vein("Kiln vein gold", GoldVein, 1.15f);
            _glowHot = Glow("Kiln glow", Ember);
            _glowGold = Glow("Kiln glow gold", Gold);
        }

        private static Material Kit(Material m)
        {
            if (m != null && m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            return m;
        }

        /// <summary>Cut crystal that carries its own light, one of a kind so the place can change it.</summary>
        private Material Vein(string name, Color c, float power)
        {
            Material from = LookMats.GearGlow(c, power);
            Material m = Own(new Material(from != null ? from : Mats.Emissive(c, power)));
            m.name = name;
            return m;
        }

        /// <summary>
        /// A soft glow laid over the picture (not added to it, so it stays orange over pale stone and bright sky), and it
        /// goes down as the eye opens at night.
        /// </summary>
        private Material Glow(string name, Color c)
        {
            Material m = Own(BattleFx.LightMat(name, new Color(c.r * 1.9f, c.g * 1.9f, c.b * 1.9f, 1f), Tex.SoftDot()));
            if (m == null) return null;
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", 0.7f);
            return m;
        }

        private Material Surface(string slot, bool inside, bool bellows)
        {
            switch (slot)
            {
                case "rock": return bellows ? _hide : inside ? _rockIn : _rockOut;
                case "slag": return _slag;
                case "iron": return _iron;
                case "vein": return _done ? _veinGold : _veinHot;
                default: return _rockOut;
            }
        }

        // ------------------------------------------------------------------ parts

        private GameObject Place(string name, Vector3 at, bool inside, ShadowCastingMode shadows)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) return null;
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            int vein = -1;
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = Surface(slots[i], inside, name == "place_kiln_bellows");
                if (slots[i] == "vein") vein = i;
            }
            GameObject go = Shapes.MeshObject(name, part.Levels[0], mats, transform, shadows != ShadowCastingMode.Off);
            go.transform.localPosition = at;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = shadows;
            if (vein >= 0)
            {
                _veined.Add(r);
                _veinSlot.Add(vein);
            }
            return go;
        }

        private void MakeSolids(int from, int to)
        {
            if (_solids == null)
            {
                _solids = new GameObject("Kiln solids").transform;
                _solids.SetParent(transform, false);
                _solids.gameObject.layer = Layers.World;
            }
            for (int i = from; i < to; i++)
            {
                KilnSolid s = PlaceKilnPlan.Solid(i);
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                go.transform.SetParent(_solids, false);
                go.transform.localPosition = s.At;
                go.transform.localRotation = Quaternion.Euler(s.Pitch, s.Yaw, 0f);
                go.AddComponent<BoxCollider>().size = s.Size;
            }
        }

        /// <summary>The five doors as bare transforms with their solid plug; they get their slag in DressDoors.</summary>
        private void MakeDoors(PlaceParts p)
        {
            float[] d = PlaceKilnPlan.DoorData;
            for (int i = 0; i < 5; i++)
            {
                int k = i * 6;
                GameObject go = new GameObject("Kiln door " + i);
                go.layer = Layers.World;
                go.transform.SetParent(transform, false);
                float high = d[k + 4];
                // The short cut plug stands across x: it is the same door turned a quarter.
                bool turned = d[k + 3] < d[k + 5];
                go.transform.localPosition = new Vector3(d[k], d[k + 1] - high * 0.5f, d[k + 2]);
                go.transform.localRotation = Quaternion.Euler(0f, turned ? 90f : 0f, 0f);
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(turned ? d[k + 5] : d[k + 3], high, turned ? d[k + 3] : d[k + 5]);
                box.center = new Vector3(0f, high * 0.5f, 0f);
                _doors[i] = go.transform;
                _doorShut[i] = go.transform.localPosition.y;
                _doorDrop[i] = high + 0.3f;
                p.Doors[i] = go.transform;
            }
        }

        private void DressDoors()
        {
            LookPart part = LookKit.Get("place_kiln_door");
            if (part == null || part.Levels == null || part.Levels.Length == 0) return;
            float[] d = PlaceKilnPlan.DoorData;
            for (int i = 0; i < 5; i++)
            {
                if (_doors[i] == null) continue;
                GameObject go = Shapes.MeshObject("Slag", part.Levels[0], new[] { _slag }, _doors[i], true);
                go.transform.localScale = new Vector3(1f, d[i * 6 + 4] / 4.5f, 1f);
            }
        }

        /// <summary>All soft glows as one mesh: one draw call, the colour in the material so the done state can change it.</summary>
        private void MakeGlow(bool far)
        {
            float[] g = PlaceKilnPlan.GlowData;
            int count = far ? 3 : g.Length / 10;
            Vector3[] v = new Vector3[count * 4];
            Vector2[] uv = new Vector2[count * 4];
            Color[] col = new Color[count * 4];
            int[] tri = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int k = i * 10;
                Vector3 c = new Vector3(g[k], g[k + 1], g[k + 2]), right = new Vector3(g[k + 3], g[k + 4], g[k + 5]), up = new Vector3(g[k + 6], g[k + 7], g[k + 8]);
                float size = far ? 1.5f : 1f;
                v[i * 4] = c - right * size - up * size;
                v[i * 4 + 1] = c + right * size - up * size;
                v[i * 4 + 2] = c + right * size + up * size;
                v[i * 4 + 3] = c - right * size + up * size;
                uv[i * 4] = new Vector2(0f, 0f);
                uv[i * 4 + 1] = new Vector2(1f, 0f);
                uv[i * 4 + 2] = new Vector2(1f, 1f);
                uv[i * 4 + 3] = new Vector2(0f, 1f);
                for (int j = 0; j < 4; j++) col[i * 4 + j] = new Color(1f, 1f, 1f, Mathf.Clamp01(g[k + 9] * 0.6f));
                tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 2; tri[i * 6 + 2] = i * 4 + 1;
                tri[i * 6 + 3] = i * 4; tri[i * 6 + 4] = i * 4 + 3; tri[i * 6 + 5] = i * 4 + 2;
            }
            Mesh mesh = Own(new Mesh { name = "Kiln glow" });
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.colors = col;
            mesh.triangles = tri;
            mesh.RecalculateBounds();
            Material m = _done ? _glowGold : _glowHot;
            if (m == null) return;
            GameObject go = Shapes.MeshObject("Kiln glow", mesh, new[] { m }, transform, false);
            _glow = go.GetComponent<MeshRenderer>();
        }

        /// <summary>The lights (six at most, the hearth alone with shadows), the fire in the hearth and the sparks over the mouth.</summary>
        private void MakeFire()
        {
            float[] d = PlaceKilnPlan.LightData;
            int count = d.Length / 6;
            bool low = Settings.Graphics == GraphicsPreset.Low;
            List<Light> lights = new List<Light>();
            List<float> strength = new List<float>();
            for (int i = 0; i < count; i++)
            {
                int k = i * 6;
                bool shadow = d[k + 5] > 0.5f;
                // On the lowest setting only the crack, the breach and the hearth keep their light.
                if (low && i != 0 && i != 3 && !shadow) continue;
                Light l = HearthLook.Lamp(transform, new Vector3(d[k], d[k + 1], d[k + 2]), Ember, d[k + 3], d[k + 4]);
                if (l == null) continue;
                l.name = "Kiln fire " + i;
                if (shadow && !low) l.shadows = LightShadows.Soft;
                lights.Add(l);
                strength.Add(d[k + 4]);
            }
            _lights = lights.ToArray();
            _lightBase = strength.ToArray();
            Vector3 pit = PlaceKilnPlan.HearthAt + new Vector3(0f, -1.7f, 0f);
            _flameHot = LookRoadStopView.Flame(transform, pit, 3.4f, Ember);
            _flameGold = LookRoadStopView.Flame(transform, pit, 2.2f, Gold);
            _sparks = Sparks(false);
        }

        /// <summary>The column of sparks over the mouth, up to 200 m: what one sees first from across the badlands.</summary>
        private ParticleSystem Sparks(bool far)
        {
            GameObject go = new GameObject("Kiln sparks");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = PlaceKilnPlan.SparksAt;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(8f, 11f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(11f, 16f);
            m.startSize = far ? new ParticleSystem.MinMaxCurve(2.2f, 4.2f) : new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
            m.startColor = Color.white;
            m.gravityModifier = 0f;
            m.maxParticles = 220;
            m.prewarm = true;
            m.loop = true;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = far ? 12f : 18f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 3.5f;
            s.radius = 2f;
            ParticleSystem.NoiseModule n = ps.noise;
            n.enabled = true;
            n.strength = 1.4f;
            n.frequency = 0.12f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            Material mat = Glow("Kiln sparks", Ember);
            if (mat != null) r.sharedMaterial = mat;
            ps.Play();
            return ps;
        }

        // ------------------------------------------------------------------ doors and the done state

        /// <summary>Opens or shuts a door (0 gate, 1 wheel hall, 2 breach, 3 guardian, 4 the short cut): it sinks into the floor in about 1.2 s.</summary>
        public void SetDoor(int door, bool open)
        {
            if (door < 0 || door >= _doors.Length || _doors[door] == null) return;
            _doorOpen[door] = open;
            _moving = true;
        }

        /// <summary>Done: the fire turns gold and calm, the sparks end, the short cut and the gate stand open.</summary>
        public void SetDone(bool done)
        {
            _done = done;
            Apply(false);
        }

        private void Apply(bool atOnce)
        {
            Material vein = _done ? _veinGold : _veinHot;
            for (int i = 0; i < _veined.Count; i++)
            {
                if (_veined[i] == null) continue;
                Material[] mats = _veined[i].sharedMaterials;
                if (_veinSlot[i] >= mats.Length) continue;
                mats[_veinSlot[i]] = vein;
                _veined[i].sharedMaterials = mats;
            }
            Material glow = _done ? _glowGold : _glowHot;
            if (_glow != null && glow != null) _glow.sharedMaterial = glow;
            for (int i = 0; i < _lights.Length; i++) if (_lights[i] != null) _lights[i].color = _done ? Gold : Ember;
            if (_sparks != null)
            {
                if (_done) _sparks.Stop(true, atOnce ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
                else if (!_sparks.isPlaying) _sparks.Play();
            }
            if (_flameHot != null) _flameHot.gameObject.SetActive(!_done);
            if (_flameGold != null) _flameGold.gameObject.SetActive(_done);
            if (_done && !_far)
            {
                SetDoor(4, true);
                SetDoor(0, true);
                if (atOnce)
                {
                    _doorAt[4] = 1f;
                    _doorAt[0] = 1f;
                    MoveDoors(0f);
                }
            }
        }

        private void MoveDoors(float dt)
        {
            bool moving = false;
            for (int i = 0; i < _doors.Length; i++)
            {
                if (_doors[i] == null) continue;
                float to = _doorOpen[i] ? 1f : 0f;
                _doorAt[i] = Mathf.MoveTowards(_doorAt[i], to, dt / DoorTime);
                if (!Mathf.Approximately(_doorAt[i], to)) moving = true;
                float t = _doorAt[i] * _doorAt[i] * (3f - 2f * _doorAt[i]);
                Vector3 at = _doors[i].localPosition;
                at.y = _doorShut[i] - _doorDrop[i] * t;
                _doors[i].localPosition = at;
            }
            _moving = moving;
        }

        private void Update()
        {
            if (_far) return;
            float dt = Time.deltaTime;
            if (_moving) MoveDoors(dt);
            _look -= dt;
            if (_look <= 0f)
            {
                _look = 0.5f;
                _near = (Game.PlayerPosition - transform.position).sqrMagnitude < NearRange * NearRange;
            }
            if (!_near) return;
            _clock += dt;
            // The bellows: a deep breath every nine seconds; done, they only stir.
            float beat = _clock % BellowsEvery, press = beat < BellowsTakes ? Mathf.Sin(beat / BellowsTakes * Mathf.PI) : 0f;
            press *= press;
            Breath = press;
            if (_bellows != null) _bellows.localScale = new Vector3(1f, 1f - (_done ? 0.12f : 0.42f) * press, 1f);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                float k = _done ? 0.85f : 0.84f + 0.16f * Mathf.PerlinNoise(_clock * 2.3f, i * 7.13f);
                if (!_done && _lights[i].shadows != LightShadows.None) k *= 1f + 0.5f * press;
                _lights[i].intensity = _lightBase[i] * k;
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _owned.Count; i++) if (_owned[i] != null) Destroy(_owned[i]);
            _owned.Clear();
        }
    }
}
