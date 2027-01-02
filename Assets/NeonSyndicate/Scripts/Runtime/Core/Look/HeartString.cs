using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// One string that ties the Titan to the earth: a taut hard line of white gold light with a halo, burning cracks where
    /// it enters the ground, and a slow pulse that runs up it. Strain (0..1) while the Link cuts it: it shakes, turns white
    /// and throws sparks. Cut(): it whips away. Looks only. Made by HeartFx.String.
    /// </summary>
    public sealed class HeartString : MonoBehaviour
    {
        private const int Points = 14;

        /// <summary>How hard the Link presses on it (0 calm, 1 about to part).</summary>
        public float Strain;

        private LineRenderer _core, _halo;
        private MeshRenderer _foot;
        private readonly Vector3[] _p = new Vector3[Points];
        private Transform _body;
        private Vector3 _ground, _offset, _strainAt, _top;
        private float _time, _cut, _ending, _sparks, _grow;
        private bool _live, _hasStrainAt;

        /// <summary>True until it was cut or ended.</summary>
        public bool Whole { get { return _live && _cut < 0f && _ending < 0f; } }

        /// <summary>Where the string leaves the body right now.</summary>
        public Vector3 Top { get { return _top; } }

        internal void Begin(Vector3 ground, Transform body, Vector3 offset)
        {
            if (_core == null)
            {
                Transform t = transform;
                _halo = HeartFx.NewLine(t, "Halo", Points, R.StringHalo);
                _core = HeartFx.NewLine(t, "Core", Points, R.StringCore);
                _foot = BattleFx.Part("Foot", t, S.Crack(), HeartFx.Line);
            }
            _ground = K.G(ground);
            _body = body;
            _offset = offset;
            Strain = 0f;
            _time = HeartFx.Dice() * 5f;
            _cut = -1f;
            _ending = -1f;
            _grow = 0f;
            _sparks = 0f;
            _hasStrainAt = false;
            _live = true;
            _core.enabled = _halo.enabled = true;
            _foot.enabled = true;
            _foot.transform.SetPositionAndRotation(_ground + Vector3.up * 0.05f, Quaternion.Euler(0f, HeartFx.Dice() * 360f, 0f));
            // It shoots into the ground: the earth breaks where it enters.
            K.Owner = HeartFx.Mine;
            K.At(0.25f, K.CueShards, WarFamily.Glass, _ground + Vector3.up * 0.2f, Vector3.up * 7f, 0.14f, 5);
            K.At(0.25f, K.CueRing, WarFamily.Glass, _ground + Vector3.up * 0.1f, Vector3.up, 2.2f, 1);
            Draw();
        }

        /// <summary>Says where the Link touches the string, so the sparks and the shaking start there.</summary>
        public void StrainAt(Vector3 point, float strain)
        {
            _strainAt = point;
            _hasStrainAt = true;
            Strain = strain;
        }

        /// <summary>The string parts: the lower end whips up and away with sparks, the stump in the ground flares.</summary>
        public void Cut()
        {
            if (!Whole) return;
            _cut = 0f;
            try
            {
                K.Owner = HeartFx.Mine;
                Vector3 at = _hasStrainAt ? _strainAt : Vector3.Lerp(_ground, _top, 0.35f), way = (_top - _ground).normalized;
                K.Add(HeartShapes.Glow(), HeartFx.Soft, 0f, K.Stay, at, at, 0.05f, 0.03f, 0.22f, K.Swell, Vector3.one * 2.2f, Quaternion.identity, HeartFx.A(Color.white, 1f));
                K.From(Vector3.one * 0.5f);
                K.At(0f, K.CueShards, WarFamily.Glass, at, way * 9f, 0.12f, BattleFx.Calm ? 5 : 10);
                K.At(0f, K.CueShards, WarFamily.Glass, at, -way * 7f, 0.12f, BattleFx.Calm ? 4 : 8);
                K.At(0f, K.CueGlint, WarFamily.Ember, at, Vector3.zero, 18f, 7);
                K.At(0f, K.CueRing, WarFamily.Glass, at, way, 2.6f, 1);
                // The stump flares once and stays as a dying ember.
                HeartFx.Ray(0f, _ground, Vector3.up, 7f, 0.9f, 0.08f, 0.12f, 0.5f, HeartFx.A(R.HeartGold, 0.9f), HeartFx.A(Color.white, 1f), 0.3f);
                PetUnleashFx.Cracks(WarFamily.Ember, _ground, 2.4f, 0f, 0.1f, 1.5f, 0.8f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: string cut failed: " + e.Message); }
        }

        /// <summary>Takes the string away quietly in a third of a second.</summary>
        public void End()
        {
            if (!_live || _ending >= 0f) return;
            if (_cut >= 0f) return;
            _ending = 0f;
        }

        private void LateUpdate()
        {
            if (!_live) return;
            float dt = Time.deltaTime;
            _time += dt;
            _grow = Mathf.MoveTowards(_grow, 1f, dt * 4f);
            if (_body == null && _cut < 0f && _ending < 0f) _ending = 0f;
            if (_cut >= 0f)
            {
                _cut += dt;
                if (_cut >= R.StringWhip) { Free(); return; }
            }
            if (_ending >= 0f)
            {
                _ending += dt;
                if (_ending >= 0.33f) { Free(); return; }
            }
            Draw();
            float strain = Mathf.Clamp01(Strain);
            if (strain > 0.05f && Whole)
            {
                _sparks -= dt;
                if (_sparks <= 0f)
                {
                    _sparks = BattleFx.Calm ? 0.25f : 0.09f;
                    Vector3 at = _hasStrainAt ? _strainAt : Vector3.Lerp(_ground, _top, 0.35f);
                    Vector3 d = new Vector3(HeartFx.Dice() - 0.5f, 0.3f + HeartFx.Dice(), HeartFx.Dice() - 0.5f).normalized;
                    BattleFx.Shards(WarFamily.Glass, at, d, 4f + 6f * strain, 0.7f, 0.05f + 0.05f * strain, 0.5f, 2);
                }
            }
        }

        private void Free()
        {
            _live = false;
            _body = null;
            HeartFx.Give(this);
        }

        private void Draw()
        {
            if (_body != null) _top = _body.TransformPoint(_offset);
            Vector3 a = _ground, b = _top, way = b - a;
            float len = way.magnitude;
            if (len < 0.05f) return;
            Vector3 dir = way / len, side = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.95f ? Vector3.up : Vector3.right).normalized, side2 = Vector3.Cross(dir, side);
            float strain = Mathf.Clamp01(Strain), fade = _ending >= 0f ? 1f - _ending / 0.33f : 1f, width = 1f;
            float touch = _hasStrainAt ? Mathf.Clamp01(Vector3.Dot(_strainAt - a, dir) / len) : 0.35f;
            float whip = _cut >= 0f ? _cut / R.StringWhip : 0f;
            if (_cut >= 0f)
            {
                // The lower end flies up toward the body in a wide swing; the line gets thin and is gone.
                float e = whip * whip;
                Vector3 free = Vector3.Lerp(a, b, 0.15f + 0.8f * e) + side * (Mathf.Sin(whip * 9f) * len * 0.12f * (1f - whip)) + Vector3.up * (Mathf.Sin(whip * Mathf.PI) * len * 0.08f);
                a = free;
                width = 1f - whip;
            }
            for (int i = 0; i < Points; i++)
            {
                float s = i / (float)(Points - 1) * _grow;
                Vector3 p = Vector3.Lerp(a, b, s);
                // A taut string does not hang. It only shakes: a fast small shiver always, a hard one where the Link bites.
                float bell = Mathf.Sin(Mathf.PI * s), near = Mathf.Exp(-Mathf.Abs(s - touch) * 5f);
                float amp = 0.012f + R.StringShake * strain * (0.35f + 0.65f * near);
                if (_cut >= 0f) amp = len * 0.05f * (1f - whip) * (1f - s);
                p += side * (Mathf.Sin(_time * 61f + s * 23f) * amp * bell) + side2 * (Mathf.Sin(_time * 47f + s * 31f) * amp * 0.6f * bell);
                _p[i] = p;
            }
            _core.SetPositions(_p);
            _halo.SetPositions(_p);
            // A pulse of light that runs from the ground up into the body.
            float pulse = 0.78f + 0.22f * Mathf.Sin(_time * 2.6f);
            Color core = Color.Lerp(R.WhiteGold, Color.white, 0.35f + 0.65f * strain), halo = Color.Lerp(R.HeartGold, R.WhiteGold, strain);
            core.a = fade * Mathf.Clamp01(width * 1.5f);
            halo.a = fade * width * (0.42f + 0.3f * strain) * pulse;
            _core.startColor = _core.endColor = core;
            _halo.startColor = halo;
            _halo.endColor = HeartFx.A(halo, halo.a * 0.7f);
            _core.widthMultiplier = R.StringCore * width * (1f + 0.5f * strain);
            _halo.widthMultiplier = R.StringHalo * width * (1f + 0.8f * strain);
            float footGlow = _cut >= 0f ? 1f - whip : fade;
            float k = 1.7f + 0.25f * Mathf.Sin(_time * 7f) + 0.8f * strain;
            _foot.transform.localScale = new Vector3(k, 1f, k);
            HeartFx.Paint(_foot, HeartFx.A(Color.Lerp(R.HeartGold, Color.white, 0.3f + 0.5f * strain), 0.85f * footGlow * pulse));
        }
    }
}
