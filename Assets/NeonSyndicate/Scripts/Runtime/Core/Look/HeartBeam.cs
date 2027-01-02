using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// The heart beam of the Titan. Aim(from, dir) each frame. Warn (0..1): a thin line along the whole length and a light
    /// that builds at its mouth. Fire = true: the whole beam, a wide burning body round a white core, with a light that rides
    /// on it and a burnt track where it crosses the ground. Looks only. Made by HeartFx.Beam, ended by End().
    /// </summary>
    public sealed class HeartBeam : MonoBehaviour
    {
        /// <summary>How far the warning has built (0 nothing, 1 about to fire).</summary>
        public float Warn;

        private LineRenderer _line;
        private MeshRenderer _body, _core, _mouth, _far;
        private Light _light;
        private readonly Vector3[] _two = new Vector3[2];
        private Vector3 _from, _dir = Vector3.forward;
        private float _length, _width, _time, _fire, _track, _ending;
        private bool _live, _firing;

        /// <summary>True while the whole beam is out.</summary>
        public bool Firing { get { return _firing; } }

        internal void Begin(float length, float width)
        {
            if (_line == null)
            {
                Transform t = transform;
                _line = HeartFx.NewLine(t, "Warn", 2, R.WarnLine);
                _body = BattleFx.Part("Body", t, S.Column(), BigMats.Fire(false));
                _core = BattleFx.Part("Core", t, S.Column(), BigMats.Fire(true));
                _mouth = BattleFx.Part("Mouth", t, HeartShapes.Glow(), HeartFx.Soft);
                _far = BattleFx.Part("Far", t, HeartShapes.Glow(), HeartFx.Soft);
                _light = HeartFx.NewLight(t, "Light", 30f);
            }
            _length = length;
            _width = width;
            Warn = 0f;
            _time = 0f;
            _fire = 0f;
            _track = 0f;
            _ending = -1f;
            _firing = false;
            _live = true;
            _light.range = Mathf.Max(18f, width * 7f);
            Draw();
        }

        /// <summary>Where the beam starts and where it points. Call it every frame while the beam sweeps.</summary>
        public void Aim(Vector3 from, Vector3 dir)
        {
            _from = from;
            if (dir.sqrMagnitude > 1e-6f) _dir = dir.normalized;
        }

        /// <summary>True: the whole beam shoots out. False: it thins away.</summary>
        public bool Fire
        {
            get { return _firing; }
            set { SetFire(value); }
        }

        private void SetFire(bool on)
        {
            if (!_live || on == _firing) return;
            _firing = on;
            if (!on) return;
            try
            {
                K.Owner = HeartFx.Mine;
                K.At(0f, K.CueRing, WarFamily.Glass, _from + _dir * 0.5f, _dir, _width * 1.6f, 1);
                K.At(0f, K.CueGlint, WarFamily.Ember, _from + _dir * 2f, Vector3.zero, 26f, 8);
                K.At(0f, K.CueShards, WarFamily.Glass, _from, _dir * 12f, 0.15f, BattleFx.Calm ? 4 : 9);
                HeartFx.Shake(0.45f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: beam start failed: " + e.Message); }
        }

        /// <summary>The beam goes out and the object goes back to its pool.</summary>
        public void End()
        {
            if (!_live || _ending >= 0f) return;
            _firing = false;
            _ending = 0f;
        }

        private void LateUpdate()
        {
            if (!_live) return;
            float dt = Time.deltaTime;
            _time += dt;
            _fire = Mathf.MoveTowards(_fire, _firing ? 1f : 0f, dt * (_firing ? 12f : 5f));
            if (_ending >= 0f)
            {
                _ending += dt;
                Warn = Mathf.MoveTowards(Warn, 0f, dt * 4f);
                if (_ending > 0.35f)
                {
                    _live = false;
                    if (_light != null) _light.enabled = false;
                    HeartFx.Give(this);
                    return;
                }
            }
            Draw();
            if (_fire > 0.6f)
            {
                _track -= dt;
                if (_track <= 0f)
                {
                    _track = BattleFx.Calm ? 0.24f : 0.11f;
                    Burn(0.30f + 0.25f * HeartFx.Dice());
                    Burn(0.68f + 0.27f * HeartFx.Dice());
                }
            }
        }

        /// <summary>Leaves a glowing burnt crack where this share of the beam is near the ground.</summary>
        private void Burn(float share)
        {
            Vector3 p = _from + _dir * (_length * share), hit;
            if (!HeartFx.GroundFar(p, 1f, _width * 0.5f + 2.5f, out hit)) return;
            K.Owner = HeartFx.Mine;
            float size = _width * (0.75f + 0.5f * HeartFx.Dice());
            Vector3 at = hit + Vector3.up * 0.05f;
            Quaternion turn = Quaternion.Euler(0f, HeartFx.Dice() * 360f, 0f);
            K.Add(S.Crack(), HeartFx.Line, 0f, K.Stay, at, at, 0.08f, R.BeamTrack * 0.45f, R.BeamTrack * 0.55f, K.Fade, new Vector3(size, 1f, size), turn, HeartFx.A(R.HeartGold, 0.9f));
            K.From(new Vector3(size * 0.3f, 1f, size * 0.3f));
            K.Add(S.Crack(), BattleFx.DarkMat, 0f, K.Stay, at - Vector3.up * 0.02f, at - Vector3.up * 0.02f, 0.08f, R.BeamTrack, 1.5f, K.Fade, new Vector3(size * 1.2f, 1f, size * 1.2f), turn, new Color(0.03f, 0.02f, 0.02f, 0.8f));
            if (HeartFx.Dice() > 0.5f) BattleFx.Shards(WarFamily.Ember, at, Vector3.up, 6f, 0.7f, 0.10f, 0.6f, 2);
        }

        private void Draw()
        {
            float warn = Mathf.Clamp01(Warn), fire = _fire;
            Vector3 end = _from + _dir * _length;
            // The thin line that warns; it stays inside the beam as its hottest thread.
            _two[0] = _from;
            _two[1] = end;
            _line.SetPositions(_two);
            float shiver = 0.75f + 0.25f * Mathf.Sin(_time * (14f + 30f * warn));
            Color lc = Color.Lerp(R.HeartGold, Color.white, warn);
            lc.a = Mathf.Max(warn * shiver, fire) * (0.35f + 0.65f * warn);
            _line.startColor = lc;
            _line.endColor = HeartFx.A(lc, lc.a * 0.5f);
            _line.widthMultiplier = R.WarnLine * (0.6f + 1.6f * warn + 2f * fire);
            _line.enabled = warn > 0.01f || fire > 0.01f;
            // The light that builds in the slit.
            float m = _width * (0.12f + 0.38f * warn + 0.5f * fire) * (0.9f + 0.1f * Mathf.Sin(_time * 31f));
            _mouth.transform.position = _from;
            _mouth.transform.localScale = new Vector3(m, m, m);
            HeartFx.Paint(_mouth, HeartFx.A(Color.Lerp(R.HeartGold, Color.white, 0.6f), Mathf.Max(warn, fire)));
            _mouth.enabled = warn > 0.01f || fire > 0.01f;
            // The beam.
            float flick = 1f + 0.08f * Mathf.Sin(_time * 53f) + 0.05f * Mathf.Sin(_time * 87f);
            Quaternion rot = K.Along(_dir) * Quaternion.Euler(0f, _time * 140f, 0f);
            float w = _width / 2.4f * fire * flick;
            _body.transform.SetPositionAndRotation(_from, rot);
            _body.transform.localScale = new Vector3(w, _length, w);
            HeartFx.Paint(_body, HeartFx.A(R.HeartGold, 0.95f * fire));
            _core.transform.SetPositionAndRotation(_from, K.Along(_dir) * Quaternion.Euler(0f, -_time * 220f, 0f));
            _core.transform.localScale = new Vector3(w * 0.42f, _length * 0.99f, w * 0.42f);
            HeartFx.Paint(_core, HeartFx.A(Color.white, fire));
            _body.enabled = _core.enabled = fire > 0.01f;
            float f = _width * 1.1f * fire * flick;
            _far.transform.position = end;
            _far.transform.localScale = new Vector3(f, f, f);
            HeartFx.Paint(_far, HeartFx.A(R.WhiteGold, 0.8f * fire));
            _far.enabled = fire > 0.01f;
            if (_light != null)
            {
                _light.enabled = fire > 0.05f || warn > 0.3f;
                _light.color = R.HeartGold;
                _light.intensity = R.BeamLight * Mathf.Max(fire, warn * 0.3f) * flick;
                _light.transform.position = _from + _dir * (_length * (fire > 0.05f ? 0.4f : 0.02f)) + Vector3.up * 1.5f;
            }
        }
    }
}
