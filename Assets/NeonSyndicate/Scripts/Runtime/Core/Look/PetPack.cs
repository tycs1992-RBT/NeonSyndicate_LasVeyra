using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The pack of the Neon Jackal. Copies of its own leaping body, made of crystal light, gallop in from behind it, run beside
    /// it through its prey and on, and fade. The body is frozen twice, gathered and stretched, so that the copies really run.
    /// Looks only: every bite is the pet's own. Copies close to the lens fade, so that none of them ever fills the picture.
    /// </summary>
    public static class PetPack
    {
        private const int Runs = 4;
        /// <summary>Seconds one copy runs, seconds between two of them, and seconds it keeps one pose.</summary>
        private const float Each = 0.78f, Apart = 0.06f, Step1 = 0.09f;
        /// <summary>Copies in the first run by stage; the runs after it have two.</summary>
        private static readonly int[] Beasts = { 0, 3, 4, 5 };

        private struct Pack
        {
            public bool Live;
            public int Count;
            public float Age, Long;
            public Vector3 From, Way, Side, Rise;
        }

        private static readonly Pack[] _runs = new Pack[Runs];
        private static readonly Mesh[] _poses = new Mesh[2];
        private static readonly Material[] _mats = new Material[4];
        private static MaterialPropertyBlock _block;
        private static SkinnedMeshRenderer _skin;
        private static Transform _body;
        private static Vector3 _offset;
        private static Quaternion _turn = Quaternion.identity;
        private static float _size = 1f, _poseAge = 9f;
        private static int _frozen;
        private static WarFamily _family;
        private static readonly int IdFade = Shader.PropertyToID("_Fade");

        /// <summary>True while the copies of a run can be drawn. Without the paint the flat beasts of PetFx run instead.</summary>
        public static bool Ready { get { return _frozen > 0 && Paint(_family) != null; } }

        /// <summary>Destroys the frozen bodies and the paints and forgets the runs. Called by PetFx.ResetStatics.</summary>
        public static void ResetStatics()
        {
            for (int i = 0; i < _poses.Length; i++)
            {
                if (_poses[i] != null) Object.Destroy(_poses[i]);
                _poses[i] = null;
            }
            for (int i = 0; i < _mats.Length; i++)
            {
                if (_mats[i] != null) Object.Destroy(_mats[i]);
                _mats[i] = null;
            }
            for (int i = 0; i < Runs; i++) _runs[i] = default(Pack);
            _block = null;
            _skin = null;
            _body = null;
            _frozen = 0;
            _poseAge = 9f;
            _size = 1f;
            _family = WarFamily.Ember;
        }

        /// <summary>The first leap of the move: takes the shape of this body and sends the whole pack to the prey.</summary>
        public static void Begin(SkinnedMeshRenderer skin, Transform body, WarFamily f, int stage, float height, Vector3 to)
        {
            for (int i = 0; i < Runs; i++) _runs[i].Live = false;
            _frozen = 0;
            _skin = skin;
            _body = body;
            _family = f;
            _size = Mathf.Clamp(height, 0.5f, 5f);
            if (skin == null || body == null || Paint(f) == null) return;
            _poseAge = 0f;
            Go(body.position, to, BattleFx.Calm ? 2 : Beasts[Mathf.Clamp(stage, 0, Beasts.Length - 1)]);
        }

        /// <summary>A further leap of the same move: two copies run with it to the next prey.</summary>
        public static void Next(Vector3 from, Vector3 to) { if (_skin != null) Go(from, to, BattleFx.Calm ? 1 : 2); }

        private static void Go(Vector3 from, Vector3 to, int count)
        {
            Vector3 way = new Vector3(to.x - from.x, 0f, to.z - from.z);
            float far = way.magnitude;
            if (count <= 0 || far < 0.3f) return;
            way /= far;
            Vector3 normal;
            Vector3 a = BattleFx.Ground(from, out normal), b = BattleFx.Ground(to, out normal);
            int slot = 0;
            for (int i = 0; i < Runs; i++)
            {
                if (!_runs[i].Live) { slot = i; break; }
                if (_runs[i].Age > _runs[slot].Age) slot = i;
            }
            Pack p = new Pack { Live = true, Count = count, Way = way, From = a, Side = new Vector3(way.z, 0f, -way.x), Long = far + 4.5f * _size };
            p.Rise = Vector3.up * Mathf.Clamp(b.y - a.y, -2f, 2f);
            _runs[slot] = p;
        }

        /// <summary>One frame: freezes the two poses out of the leap and draws every copy that runs.</summary>
        public static void Step(float dt)
        {
            if (_poseAge < 1f)
            {
                _poseAge += dt;
                if (_frozen == 0 && _poseAge >= 0.07f) Freeze(0);
                else if (_frozen == 1 && _poseAge >= 0.24f) Freeze(1);
            }
            if (_frozen == 0) return;
            Material paint = null;
            Camera cam = null;
            for (int i = 0; i < Runs; i++)
            {
                if (!_runs[i].Live) continue;
                _runs[i].Age += dt;
                if (_runs[i].Age > Each + Apart * _runs[i].Count)
                {
                    _runs[i].Live = false;
                    continue;
                }
                if (paint == null)
                {
                    paint = Paint(_family);
                    cam = Camera.main;
                    if (paint == null) return;
                    if (_block == null) _block = new MaterialPropertyBlock();
                }
                for (int k = 0; k < _runs[i].Count; k++) Draw(_runs[i], k, paint, cam);
            }
        }

        private static void Draw(Pack p, int k, Material paint, Camera cam)
        {
            float t = (p.Age - k * Apart) / Each;
            if (t <= 0f || t >= 1f) return;
            // Beside the pet, never on it: lanes to the right and left in turn, each a little further back.
            float lane = (k / 2 * 0.85f + 0.62f) * ((k & 1) == 0 ? 1f : -1f), back = (0.5f + 0.35f * k) * _size;
            float gone = t * (1.2f - 0.2f * t);
            Vector3 at = p.From + p.Side * (lane * _size) + p.Way * (gone * (p.Long + back) - back) + p.Rise * Mathf.Clamp01(gone * 1.3f);
            float hop = Mathf.Abs(Mathf.Sin((t * 3.2f + k * 0.37f) * Mathf.PI));
            at.y += 0.2f * _size * hop;
            float fade = Mathf.Clamp01(t / 0.14f) * Mathf.Clamp01((1f - t) / 0.38f) * (BattleFx.Calm ? 0.6f : 1f);
            if (cam != null)
            {
                float near = (at + Vector3.up * (0.5f * _size) - cam.transform.position).magnitude;
                fade *= Mathf.Clamp01((near - 1.1f * _size - 0.6f) / (1.2f * _size));
            }
            if (fade <= 0.01f) return;
            Mesh mesh = _frozen > 1 && ((int)((p.Age + k * 0.05f) / Step1) & 1) == 1 ? _poses[1] : _poses[0];
            if (mesh == null) return;
            Quaternion run = Quaternion.LookRotation(p.Way, Vector3.up) * Quaternion.Euler(-9f + 18f * t, 0f, 0f);
            Matrix4x4 m = Matrix4x4.TRS(at + run * (_offset * 0.92f), run * _turn, Vector3.one * 0.92f);
            _block.SetFloat(IdFade, fade);
            for (int s = 0; s < mesh.subMeshCount; s++) Graphics.DrawMesh(mesh, m, paint, 0, null, s, _block, ShadowCastingMode.Off, false);
        }

        private static void Freeze(int pose)
        {
            if (_skin == null || _body == null || _skin.sharedMesh == null) return;
            if (_poses[pose] == null)
            {
                _poses[pose] = new Mesh { name = "Pack pose " + pose };
                _poses[pose].MarkDynamic();
            }
            try
            {
                _skin.BakeMesh(_poses[pose], true);
                if (_poses[pose].vertexCount == 0) return;
                _poses[pose].RecalculateBounds();
            }
            catch (System.Exception e)
            {
                Log.Warn("The pack of the jackal could not take its shape: " + e.Message);
                _poseAge = 9f;
                return;
            }
            Quaternion home = Quaternion.Inverse(_body.rotation);
            _offset = home * (_skin.transform.position - _body.position);
            _turn = home * _skin.transform.rotation;
            _frozen = pose + 1;
        }

        private static Material Paint(WarFamily f)
        {
            int i = (int)f & 3;
            if (_mats[i] == null) _mats[i] = PetUnleashFx.Edge("Pack " + f, BattleFx.Tint(f) * 1.05f, 0.3f, 1.7f);
            return _mats[i];
        }
    }
}
