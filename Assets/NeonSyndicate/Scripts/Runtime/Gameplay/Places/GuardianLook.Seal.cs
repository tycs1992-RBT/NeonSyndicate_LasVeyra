using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The prison of a sealed guardian: six clusters of dark crystal of his family that grow out of the floor around him
    /// at different heights (the two before him stay low, so he is read over and between them). Their light pulses slowly.
    /// When the ward breaks every cluster tips outwards, flies and shrinks on its own. And the light that leaves him.
    /// </summary>
    public sealed partial class GuardianLook
    {
        private const int Clusters = 6;
        /// <summary>How far a cluster stands from his middle (SEAL_R in the part script) and how long the burst lasts.</summary>
        private const float SealRadius = 1.42f, BurstLasts = 0.85f;

        private readonly Transform[] _cluster = new Transform[Clusters];
        private readonly MeshRenderer[] _clusterRend = new MeshRenderer[Clusters];
        private readonly string[][] _clusterSlots = new string[Clusters][];
        private GameObject _seal;
        private Material _sealMat;
        private Color _sealLight, _sealHot;
        private float _burst = -1f;

        /// <summary>True while the prison stands around him.</summary>
        public bool Sealed { get { return _seal != null && _seal.activeSelf && _burst < 0f; } }

        private static Vector3 Out(int i)
        {
            float a = (30f + 60f * i) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        private void BuildSeal(Vector3 at, float yaw, int layer)
        {
            if (!LookMats.On) return;
            _seal = new GameObject("Guardian seal");
            _seal.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            for (int i = 0; i < Clusters; i++)
            {
                string name = "guard_seal_" + i;
                LookPart part = LookKit.Get(name);
                if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) continue;
                _clusterSlots[i] = part.Slots[0];
                GameObject go = Shapes.MeshObject("Guardian " + name, part.Levels[0], SealSkin(name, part.Slots[0], _family), _seal.transform, true);
                go.layer = layer;
                _cluster[i] = go.transform;
                _clusterRend[i] = go.GetComponent<MeshRenderer>();
            }
            Stand();
        }

        private Material[] SealSkin(string name, string[] slots, WarFamily f)
        {
            Material[] m = new Material[slots.Length];
            string style = MarkFusionRules.StyleOf(f);
            for (int i = 0; i < m.Length; i++)
            {
                Material one;
                switch (slots[i])
                {
                    case "crystal":
                        one = Crystal(f, false, true);
                        if (one == null) one = LookKit.Surface(name, "crystal", style);
                        break;
                    case "lamp": one = Lamp(f); break;
                    default: one = LookKit.Surface(name, "rock", style); break;
                }
                m[i] = one != null ? one : Mats.Emissive(BattleFx.Tint(f), 1f);
            }
            return m;
        }

        /// <summary>Every cluster back where it grows.</summary>
        private void Stand()
        {
            _burst = -1f;
            for (int i = 0; i < Clusters; i++)
            {
                if (_cluster[i] == null) continue;
                _cluster[i].gameObject.SetActive(true);
                _cluster[i].localPosition = Out(i) * SealRadius;
                _cluster[i].localRotation = Quaternion.identity;
                _cluster[i].localScale = Vector3.one;
            }
        }

        /// <summary>Raises the prison around him again (true, in the family he wears now) or takes it away without a sound.</summary>
        public void SetSeal(bool up)
        {
            if (_seal == null) return;
            if (up)
            {
                for (int i = 0; i < Clusters; i++)
                    if (_clusterRend[i] != null) _clusterRend[i].sharedMaterials = SealSkin("guard_seal_" + i, _clusterSlots[i], _family);
                Stand();
            }
            _burst = -1f;
            _seal.SetActive(up);
        }

        /// <summary>The ward breaks: the clusters fly outwards in pieces.</summary>
        public void Break()
        {
            if (_seal == null || !_seal.activeSelf) return;
            _burst = 0f;
        }

        private void TickSeal(float dt)
        {
            if (_seal == null || !_seal.activeSelf) return;
            if (_burst < 0f)
            {
                // A slow pulse from the lock: the light in the shards swells and sinks every five seconds.
                if (_sealMat != null && _sealMat.HasProperty(HeartColorId))
                {
                    float k = 0.55f + 0.45f * Mathf.Sin(_clock * 1.25f);
                    _sealMat.SetColor(HeartColorId, new Color(_sealLight.r * k, _sealLight.g * k, _sealLight.b * k, 1f));
                    _sealMat.SetColor(HotColorId, new Color(_sealHot.r * k, _sealHot.g * k, _sealHot.b * k, 1f));
                }
                return;
            }
            _burst += dt;
            float t = _burst, u = Mathf.Clamp01(t / BurstLasts);
            if (u >= 1f) { _seal.SetActive(false); _burst = -1f; return; }
            for (int i = 0; i < Clusters; i++)
            {
                if (_cluster[i] == null) continue;
                Vector3 o = Out(i);
                float far = 5.5f + 1.5f * (i % 3), high = 3.4f + 0.8f * (i % 2);
                _cluster[i].localPosition = o * (SealRadius + far * t) + Vector3.up * (high * t - 7f * t * t);
                // Tips away from him about the line that lies across its way out, and turns a little as it goes.
                _cluster[i].localRotation = Quaternion.AngleAxis((150f + 40f * i) * t, new Vector3(o.z, 0f, -o.x)) * Quaternion.AngleAxis(90f * t * (i % 2 == 0 ? 1f : -1f), Vector3.up);
                _cluster[i].localScale = Vector3.one * (1f - u * u);
            }
        }

        private void RemoveSeal()
        {
            if (_seal != null) Object.Destroy(_seal);
            _seal = null;
            _sealMat = null;
            for (int i = 0; i < Clusters; i++) { _cluster[i] = null; _clusterRend[i] = null; }
        }

        /// <summary>
        /// The light that rises out of him: his own crown, small and all light, so it has his shape and is no soft ball. It
        /// carries his one lamp. Made when he breaks, moved by the brain.
        /// </summary>
        public Transform Wisp(Vector3 at)
        {
            if (_wisp == null)
            {
                GameObject go;
                MeshFilter crown = _part[Crown] != null ? _part[Crown].GetComponent<MeshFilter>() : null;
                if (crown != null && crown.sharedMesh != null && _slots[Crown] != null)
                {
                    Material[] all = new Material[_slots[Crown].Length];
                    for (int i = 0; i < all.Length; i++) all[i] = Lamp(_family);
                    go = Shapes.MeshObject("Guardian wisp", crown.sharedMesh, all, null, false);
                    go.transform.localScale = Vector3.one * 0.45f;
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "Guardian wisp";
                    Collider c = go.GetComponent<Collider>();
                    if (c != null) Object.Destroy(c);
                    go.transform.localScale = new Vector3(0.16f, 0.42f, 0.16f);
                    go.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                    MeshRenderer r = go.GetComponent<MeshRenderer>();
                    if (r != null)
                    {
                        r.sharedMaterial = Lamp(_family);
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                _wisp = go.transform;
                if (_light != null)
                {
                    _light.transform.SetParent(_wisp, false);
                    _light.transform.localPosition = Vector3.zero;
                    _light.intensity = 1.6f / Mathf.Lerp(1f, Mathf.Max(1f, Shader.GetGlobalFloat("_LookEye")), 0.7f);
                }
            }
            _wisp.position = at;
            return _wisp;
        }
    }
}
