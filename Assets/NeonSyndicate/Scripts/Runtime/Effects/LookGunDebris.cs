using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A fixed pool of small bodies that fly, spin, bounce on the ground and shrink away: burnt out chips and chunks of
    /// broken plates. No physics bodies: the ground below is looked up once per throw, the rest is a few sums per frame.
    /// </summary>
    public sealed class LookGunDebris
    {
        private struct Bit
        {
            public GameObject Go;
            public Transform T;
            public MeshRenderer R;
            public MeshFilter F;
            public Vector3 V;
            public Vector3 Axis;
            public float Spin;
            public float Floor;
            public float Size;
            public float Age;
            public float Life;
            public int Bounces;
            public bool Live;
        }

        private readonly Bit[] _bits;
        private readonly Mesh[] _meshes;
        private readonly bool _heavy;
        private int _next;

        /// <summary>Bodies on their way or on the ground right now.</summary>
        public int Live { get; private set; }

        /// <summary>Builds the whole pool, hidden. Heavy bodies clank and throw a shadow, light ones tick.</summary>
        public LookGunDebris(Transform parent, string name, int count, Mesh[] meshes, bool heavy)
        {
            _meshes = meshes;
            _heavy = heavy;
            _bits = new Bit[count];
            Material[] none = { Mats.Solid(new Color(0.3f, 0.3f, 0.32f), 0.5f) };
            for (int i = 0; i < count; i++)
            {
                GameObject go = Shapes.MeshObject(name + " " + i, meshes[i % meshes.Length], none, parent, heavy);
                go.SetActive(false);
                _bits[i] = new Bit { Go = go, T = go.transform, R = go.GetComponent<MeshRenderer>(), F = go.GetComponent<MeshFilter>() };
            }
        }

        /// <summary>Throws one body; the oldest gives way when the pool is full.</summary>
        public void Throw(Vector3 at, Vector3 velocity, float size, float life, int bounces, Material mat)
        {
            int i = _next;
            _next = (_next + 1) % _bits.Length;
            if (_bits[i].Go == null || mat == null) return;
            RaycastHit hit;
            bool ground = Physics.Raycast(at + Vector3.up * 0.05f, Vector3.down, out hit, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            _bits[i].V = velocity;
            _bits[i].Axis = Random.onUnitSphere;
            _bits[i].Spin = Random.Range(420f, 900f);
            _bits[i].Floor = (ground ? hit.point.y : at.y - 9f) + size * (_heavy ? 0.14f : 0.18f);
            _bits[i].Size = size;
            _bits[i].Age = 0f;
            _bits[i].Life = life;
            _bits[i].Bounces = bounces;
            _bits[i].Live = true;
            _bits[i].F.sharedMesh = _meshes[Random.Range(0, _meshes.Length)];
            _bits[i].R.sharedMaterial = mat;
            _bits[i].T.SetPositionAndRotation(at, Random.rotationUniform);
            _bits[i].T.localScale = new Vector3(size, size, size);
            _bits[i].Go.SetActive(true);
        }

        /// <summary>Moves every live body.</summary>
        public void Tick(float dt)
        {
            Live = 0;
            if (dt <= 0f) return;
            for (int i = 0; i < _bits.Length; i++)
            {
                if (!_bits[i].Live) continue;
                if (_bits[i].Go == null)
                {
                    _bits[i].Live = false;
                    continue;
                }
                _bits[i].Age += dt;
                float left = _bits[i].Life - _bits[i].Age;
                if (left <= 0f)
                {
                    _bits[i].Live = false;
                    _bits[i].Go.SetActive(false);
                    continue;
                }
                Live++;
                Move(i, dt);
                if (left < 0.45f)
                {
                    float s = _bits[i].Size * left / 0.45f;
                    _bits[i].T.localScale = new Vector3(s, s, s);
                }
            }
        }

        private void Move(int i, float dt)
        {
            if (_bits[i].Spin <= 0f) return;
            Vector3 v = _bits[i].V;
            v.y -= 12.5f * dt;
            Vector3 p = _bits[i].T.position + v * dt;
            if (p.y <= _bits[i].Floor && v.y < 0f)
            {
                p.y = _bits[i].Floor;
                float hard = -v.y;
                if (_bits[i].Bounces > 0 && hard > 0.7f)
                {
                    _bits[i].Bounces--;
                    v = new Vector3(v.x * 0.55f, hard * (_heavy ? 0.34f : 0.42f), v.z * 0.55f);
                    _bits[i].Spin *= 0.6f;
                    if (_heavy) LookGunSounds.Play(LookGunSounds.Clip.PlateClank, p, 0.34f, Random.Range(0.85f, 1.2f), 1f, 32f, 0.05f);
                    else LookGunSounds.Play(LookGunSounds.Clip.ChipTick, p, 0.16f, Random.Range(0.9f, 1.18f), 1f, 16f, 0.04f);
                }
                else
                {
                    // It lies still: flat for a chunk, as it fell for a chip.
                    _bits[i].Spin = 0f;
                    if (_heavy) _bits[i].T.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
                    v = Vector3.zero;
                }
            }
            _bits[i].V = v;
            _bits[i].T.position = p;
            if (_bits[i].Spin > 0f) _bits[i].T.Rotate(_bits[i].Axis, _bits[i].Spin * dt, Space.World);
        }
    }
}
