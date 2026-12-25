using UnityEngine;

namespace NeonSyndicate
{
    public static partial class BattleFx
    {
        private static Texture2D _beamSoft;
        private static Material _beamSheath, _beamCore, _beamDark;

        private static void ResetBeamLight()
        {
            _beamSoft = null;
            _beamSheath = null;
            _beamCore = null;
            _beamDark = null;
            ResetThreads();
        }

        /// <summary>The cross cut of a beam: full in the middle, nothing at its rims, so it never looks like a flat bar.</summary>
        private static Texture2D BeamSoft
        {
            get
            {
                if (_beamSoft != null) return _beamSoft;
                const int across = 32;
                _beamSoft = new Texture2D(2, across, TextureFormat.RGBA32, false) { name = "Battle beam soft", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int y = 0; y < across; y++)
                {
                    float a = Mathf.Pow(Mathf.Sin((y + 0.5f) / across * Mathf.PI), 1.6f);
                    Color c = new Color(1f, 1f, 1f, y == 0 || y == across - 1 ? 0f : a);
                    _beamSoft.SetPixel(0, y, c);
                    _beamSoft.SetPixel(1, y, c);
                }
                _beamSoft.Apply(false, false);
                return _beamSoft;
            }
        }

        /// <summary>The deep coloured light round a beam. It is laid over the picture, so it keeps its colour before a bright sky.</summary>
        private static Material BeamSheath
        {
            get
            {
                if (_beamSheath == null) _beamSheath = PowerFx.Laid(LightMat("Battle beam sheath", new Color(1.3f, 1.3f, 1.3f, 1f), BeamSoft));
                return _beamSheath;
            }
        }

        private static Material BeamCore
        {
            get
            {
                if (_beamCore == null) _beamCore = LightMat("Battle beam core", new Color(1.2f, 1.2f, 1.2f, 1f), BeamSoft);
                return _beamCore;
            }
        }

        private static Material BeamDark
        {
            get
            {
                if (_beamDark == null) _beamDark = Mats.SpriteMat("Battle beam dark", Color.white, BeamSoft);
                return _beamDark;
            }
        }

        private static AnimationCurve BeamShape
        {
            get { return new AnimationCurve(new Keyframe(0f, 0.22f), new Keyframe(0.05f, 0.80f), new Keyframe(0.16f, 1f), new Keyframe(0.90f, 1f), new Keyframe(1f, 0.55f)); }
        }

        /// <summary>The crystal of a beam: shards that fly along it, petals where it leaves the hand, splinters where it bites.</summary>
        internal sealed partial class BeamBody
        {
            private const int Flying = 10, Petals = 3, Bite = 5;
            private const float FlySpeed = 24f, PullSpeed = 9f;

            private Transform[] _shards;
            private MeshFilter[] _shardMesh;
            private MeshRenderer[] _shardView;
            private float _run;

            private void GrowShards()
            {
                int n = Flying + Petals + Bite;
                _shards = new Transform[n];
                _shardMesh = new MeshFilter[n];
                _shardView = new MeshRenderer[n];
                for (int i = 0; i < n; i++)
                {
                    GameObject go = new GameObject("Beam shard");
                    go.transform.SetParent(Root, false);
                    _shards[i] = go.transform;
                    _shardMesh[i] = go.AddComponent<MeshFilter>();
                    _shardView[i] = go.AddComponent<MeshRenderer>();
                    _shardView[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _shardView[i].receiveShadows = false;
                }
            }

            private void DressShards(WarFamily f)
            {
                Mesh mesh = WardShard(f);
                Material stone = Lit(f) ?? Stone(f);
                for (int i = 0; i < _shards.Length; i++)
                {
                    _shardMesh[i].sharedMesh = mesh;
                    _shardView[i].sharedMaterial = stone;
                    _shardView[i].enabled = mesh != null && stone != null;
                    _shards[i].localScale = Vector3.zero;
                }
                _run = Random.value;
            }

            /// <summary>Moves the crystal of the beam. Void pulls its shards in, every other family throws them out.</summary>
            private void Fly(float dt)
            {
                Vector3 way = _to - _from;
                float l = way.magnitude;
                if (l < 0.05f) return;
                way /= l;
                bool pull = _family == WarFamily.Void;
                float thick = Mathf.Clamp(Mathf.Sqrt(_width / 0.25f), 0.6f, 2.2f), now = Time.time;
                _run = Mathf.Repeat(_run + dt * (pull ? PullSpeed : FlySpeed) / l, 1f);
                Quaternion face = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.95f ? Vector3.forward : Vector3.up);
                Vector3 right = face * Vector3.right;
                int n = Mathf.Clamp(Mathf.RoundToInt(l / 1.2f), 2, Calm ? Flying / 2 : Flying);
                for (int i = 0; i < Flying; i++)
                {
                    if (i >= n) { _shards[i].localScale = Vector3.zero; continue; }
                    float s = Mathf.Repeat(i / (float)n + _run, 1f);
                    if (pull) s = 1f - s;
                    float a = MathUtil.Hash01(i, 71), b = MathUtil.Hash01(i, 73);
                    Vector3 side = Quaternion.AngleAxis(i * 137.5f + now * (pull ? -260f : 200f), way) * right;
                    float size = (0.40f + 0.32f * b) * thick * Mathf.Clamp01(s * l / 0.9f) * Mathf.Clamp01((1f - s) * l / 0.7f);
                    Vector3 up = ((pull ? -way : way) + side * 0.20f).normalized;
                    Vector3 at = _from + way * (s * l) + side * (_width * (0.45f + 0.55f * a)) - up * (size * 0.5f);
                    _shards[i].SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, i * 77f, 0f));
                    _shards[i].localScale = Vector3.one * size;
                }
                for (int i = 0; i < Petals; i++)
                {
                    Vector3 up = Quaternion.AngleAxis(i * 120f + now * 150f, way) * (Quaternion.AngleAxis(26f, right) * way);
                    Transform t = _shards[Flying + i];
                    t.SetPositionAndRotation(_from - way * 0.06f, Quaternion.FromToRotation(Vector3.up, up));
                    t.localScale = Vector3.one * (0.34f * thick * (Calm ? 1f : 1f + 0.12f * Mathf.Sin(now * 31f + i * 2.1f)));
                }
                for (int i = 0; i < Bite; i++)
                {
                    float lean = 34f + 34f * MathUtil.Hash01(i, 79);
                    Vector3 up = Quaternion.AngleAxis(i * 72f + now * 40f, way) * (Quaternion.AngleAxis(lean, right) * -way);
                    Transform t = _shards[Flying + Petals + i];
                    t.SetPositionAndRotation(_to + way * 0.05f, Quaternion.FromToRotation(Vector3.up, up));
                    t.localScale = Vector3.one * (0.42f * thick * (Calm ? 1f : 0.85f + 0.35f * Mathf.Abs(Mathf.Sin(now * 19f + i * 1.7f))));
                }
            }
        }
    }
}
