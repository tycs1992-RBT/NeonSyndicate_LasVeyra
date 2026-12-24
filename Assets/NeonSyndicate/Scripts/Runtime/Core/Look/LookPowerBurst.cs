using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One power burst: crystals of its family shoot up out of the ground, hold for a blink and shrink away. Storm throws
    /// lightning to the ground around it, Void opens a dark ball with rings, Glass stands in a clear shell. No colliders.
    /// </summary>
    public sealed class LookPowerBurst : MonoBehaviour
    {
        private const float Rise = 0.09f, Hold = 0.36f, End = 0.66f, Flicker = 0.045f;

        private readonly List<Transform> _crystals = new List<Transform>();
        private readonly List<float> _full = new List<float>();
        private readonly List<LineRenderer> _bolts = new List<LineRenderer>();
        private readonly List<Vector3> _ends = new List<Vector3>();
        private Transform _shell, _core;
        private float _age, _size, _next;
        private bool _counted;

        private static Material _boltMat;

        /// <summary>One material for the lightning of every burst: a new one for each burst was never given back.</summary>
        private static Material BoltMat(Color light)
        {
            if (_boltMat == null) _boltMat = BattleFx.LightMat("Look bolt", new Color(light.r * 3.6f, light.g * 3.6f, light.b * 3.6f, 1f), null);
            return _boltMat;
        }

        /// <summary>Clears the shared lightning material (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            _boltMat = null;
            for (int i = 0; i < Light.Length; i++) Light[i] = null;
        }

        private static readonly Material[] Light = new Material[4];

        /// <summary>
        /// The light behind the crystals of a family: cut rays in its deep colour, laid over the picture. A plain added glow grew
        /// into a white ball at night, when the eye of the picture stands open, and hid the enemy.
        /// </summary>
        private static Material LightOf(string family)
        {
            int i = family == "ember" ? 0 : family == "storm" ? 1 : family == "glass" ? 3 : 2;
            if (Light[i] == null)
            {
                Color c = PowerFlareRules.Deepen(LookPower.Light(family));
                Light[i] = PowerFx.Laid(BattleFx.LightMat("Look burst " + family, new Color(c.r * 1.5f, c.g * 1.5f, c.b * 1.5f, 0.62f), Tex.PowerFlare((WarFamily)i)));
            }
            return Light[i];
        }

        public void Play(string family, float size, bool calm)
        {
            LookPower.Live++;
            _counted = true;
            _size = size;
            int first = family == "ember" ? 8 : family == "storm" ? 4 : family == "glass" ? 6 : 1, kinds = family == "void" ? 3 : 2;
            float turn = Random.value * 360f;
            Put("cluster_" + (first + Random.Range(0, kinds)), family, Vector3.zero, Quaternion.Euler(0f, turn, 0f), (family == "glass" ? 1.0f : 1.45f) * size);
            int around = calm ? 5 : 8;
            for (int i = 0; i < around; i++)
            {
                float a = turn + i * 360f / around + Random.Range(-14f, 14f), away = family == "glass" ? 1.45f : 0.55f;
                Quaternion q = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(family == "glass" ? 16f : Random.Range(34f, 58f), 0f, 0f);
                Put("solo_" + (first + i % kinds), family, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.06f, away * size), q, Random.Range(0.62f, 1.05f) * size);
            }
            Color light = LookPower.Light(family);
            if (family == "storm" && !calm)
            {
                Material m = BoltMat(light);
                for (int i = 0; i < 7; i++)
                {
                    GameObject go = new GameObject("Bolt");
                    go.transform.SetParent(transform, false);
                    LineRenderer lr = go.AddComponent<LineRenderer>();
                    lr.useWorldSpace = false;
                    lr.positionCount = 9;
                    lr.sharedMaterial = m;
                    lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    lr.widthMultiplier = (i < 3 ? 0.055f : 0.030f) * size;
                    lr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f));
                    _bolts.Add(lr);
                    _ends.Add(Quaternion.Euler(0f, turn + i * 51f, 0f) * new Vector3(0f, i == 0 ? 3.4f : 0.04f, i == 0 ? 0.8f : Random.Range(1.9f, 3.3f)) * size);
                }
            }
            if (family == "void" || family == "glass")
            {
                bool dark = family == "void";
                if (dark) _core = Ball(Mats.Solid(new Color(0.010f, 0.008f, 0.020f), 0.9f));
                _shell = Halo(LightOf(family));
            }
            Pose(0f);
        }

        /// <summary>A light with cut rays that always faces the camera (a plain ball of glow looks like a balloon).</summary>
        private Transform Halo(Material light)
        {
            GameObject go = Shapes.MeshObject("Halo", Shapes.QuadMesh, new[] { light }, transform, false);
            go.transform.localPosition = Vector3.up * (0.95f * _size);
            return go.transform;
        }

        private Transform Ball(Material m)
        {
            GameObject go = Shapes.MeshObject("Ball", Shapes.SphereMesh, new[] { m }, transform, false);
            go.transform.localPosition = Vector3.up * (0.95f * _size);
            return go.transform;
        }

        private void Put(string name, string family, Vector3 at, Quaternion turn, float height)
        {
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels.Length == 0) return;
            int level = Mathf.Min(1, part.Levels.Length - 1);
            string[] slots = part.Slots[level];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = LookMats.FightSurface(name, slots[i], family);
            GameObject go = Shapes.MeshObject(name, part.Levels[level], mats, transform, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            _crystals.Add(go.transform);
            _full.Add(height / Mathf.Max(0.05f, part.Bounds.max.y));
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= End)
            {
                Destroy(gameObject);
                return;
            }
            Pose(_age);
        }

        private void Pose(float age)
        {
            float up = Mathf.Clamp01(age / Rise), gone = Mathf.Clamp01((age - Hold) / (End - Hold));
            float grow = (1f - (1f - up) * (1f - up)) * (1f + 0.16f * Mathf.Sin(up * Mathf.PI)) * (1f - gone * gone);
            for (int i = 0; i < _crystals.Count; i++) _crystals[i].localScale = Vector3.one * Mathf.Max(0.001f, _full[i] * grow);
            if (_core != null) _core.localScale = Vector3.one * Mathf.Max(0.001f, 0.62f * _size * grow);
            if (_shell != null)
            {
                float halo = _core != null ? (2.0f + 0.2f * Mathf.Sin(age * 40f)) * grow : (2.6f + 1.8f * gone) * Mathf.Min(1f, up) * (1f - gone);
                _shell.localScale = Vector3.one * Mathf.Max(0.001f, halo * _size);
                if (Game.Cam != null) _shell.rotation = Game.Cam.transform.rotation;
            }
            if (_bolts.Count == 0 || age < _next) return;
            _next = age + Flicker;
            for (int b = 0; b < _bolts.Count; b++)
            {
                LineRenderer lr = _bolts[b];
                lr.enabled = gone < 0.75f && Random.value > 0.18f;
                Vector3 from = Vector3.up * (1.05f * _size), to = _ends[b];
                for (int i = 0; i < 9; i++)
                {
                    float f = i / 8f;
                    lr.SetPosition(i, Vector3.Lerp(from, to, f) + Vector3.up * (Mathf.Sin(f * Mathf.PI) * 0.45f * _size) + Random.insideUnitSphere * (0.24f * _size * Mathf.Sin(f * Mathf.PI)));
                }
            }
        }

        private void OnDestroy()
        {
            if (_counted) LookPower.Live = Mathf.Max(0, LookPower.Live - 1);
        }
    }
}
