using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// For pictures only: every kind of shot flies past the camera in the crystal's own colour and in the four elements,
    /// with the beams below them. Nothing here does damage. Started with LookShotParade.Show(seconds); ends by itself.
    /// </summary>
    public sealed class LookShotParade : MonoBehaviour
    {
        private const int Kinds = 5, Colours = 5;
        private const float Speed = 24f, Run = 2.2f;

        private readonly CrystalPooledVisual[] _bodies = new CrystalPooledVisual[Kinds * Colours];
        private readonly CrystalShotSpec[] _specs = new CrystalShotSpec[Kinds * Colours];
        private readonly CrystalBeamVisual[] _beams = new CrystalBeamVisual[Colours];
        private readonly int[] _lap = new int[Kinds * Colours];
        private float _until;
        private float _t;

        /// <summary>Lets the shots fly in front of the camera for some seconds.</summary>
        public static void Show(float seconds)
        {
            if (Game.Cam == null) return;
            Transform cam = Game.Cam.transform;
            GameObject go = new GameObject("Shot Parade");
            go.transform.SetPositionAndRotation(cam.position + cam.forward * 9f, cam.rotation);
            LookShotParade p = go.AddComponent<LookShotParade>();
            p._until = Time.unscaledTime + seconds;
            p.Build();
        }

        private void Build()
        {
            for (int k = 0; k < Kinds; k++)
                for (int c = 0; c < Colours; c++)
                {
                    int i = k * Colours + c;
                    CrystalShotKind kind = (CrystalShotKind)k;
                    GameObject body = CrystalFocusModels.CreateShot(kind, transform);
                    if (body == null) continue;
                    _bodies[i] = new CrystalPooledVisual { Kind = kind, Go = body, T = body.transform, BaseScale = body.transform.localScale };
                    _specs[i] = new CrystalShotSpec { Behavior = BehaviorOf(kind), Element = (Element)c };
                    _lap[i] = -1;
                }
            for (int c = 0; c < Colours; c++)
            {
                _beams[c] = CrystalFocusModels.CreateBeam(CrystalBehavior.PrismThread, transform);
                if (_beams[c] != null) _beams[c].Tint = (Element)c;
            }
        }

        private static CrystalBehavior BehaviorOf(CrystalShotKind kind)
        {
            switch (kind)
            {
                case CrystalShotKind.Disc: return CrystalBehavior.GyreCrescent;
                case CrystalShotKind.Orb: return CrystalBehavior.Sunderheart;
                case CrystalShotKind.ChoirShard: return CrystalBehavior.MirageChoir;
                default: return CrystalBehavior.Shardwake;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime > _until)
            {
                Destroy(gameObject);
                return;
            }
            _t += Time.deltaTime;
            for (int i = 0; i < _bodies.Length; i++)
            {
                if (_bodies[i] == null || _bodies[i].Go == null) continue;
                float way = _t * Speed / Run + i * 0.37f;
                int lap = Mathf.FloorToInt(way);
                Vector3 at = Spot(i % Colours, 2.1f - 0.72f * (i / Colours)) + transform.right * ((way - lap - 0.5f) * Run);
                _bodies[i].T.SetPositionAndRotation(at, Quaternion.LookRotation(transform.right, transform.up));
                if (lap == _lap[i]) continue;
                _lap[i] = lap;
                LookGunTint.Dress(_bodies[i], _bodies[i].Kind, _specs[i]);
            }
            for (int c = 0; c < Colours; c++)
                if (_beams[c] != null) _beams[c].Show(Spot(c, -1.6f) - transform.right * 1.1f, Spot(c, -1.6f) + transform.right * 1.1f, 0.1f, 1f);
        }

        private Vector3 Spot(int column, float height)
        {
            return transform.position + transform.right * ((column - 2) * 2.7f) + transform.up * height;
        }
    }
}
