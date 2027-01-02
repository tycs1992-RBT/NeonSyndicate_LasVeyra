using UnityEngine;
using S = NeonSyndicate.BigShapes;
using G = NeonSyndicate.GreatShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// The flood of light of the Titan. Warn (0..1): the ground glows from the centre outward behind a bright running edge.
    /// Level (0..1): a glowing surface up to 1.2 m over the ground with turning wave arms and a rim of foam, lit from below.
    /// Looks only. Made by HeartFx.Flood, ended by End().
    /// </summary>
    public sealed class HeartFlood : MonoBehaviour
    {
        /// <summary>How far the warning glow has run from the centre (0..1 of the radius).</summary>
        public float Warn;
        /// <summary>How high the flood stands (0..1 of 1.2 m).</summary>
        public float Level;
        /// <summary>The colour of the flood.</summary>
        public Color Tint = HeartFxRules.FloodCyan;

        private MeshRenderer _glow, _edge, _cracks, _face, _armsA, _armsB, _foam, _rim;
        private Light _light;
        private Vector3 _centre;
        private float _radius, _time, _shown, _ending;
        private bool _live;

        /// <summary>The height of the surface over the ground right now, metres.</summary>
        public float Height { get { return HeartFxRules.FloodHeight(_shown); } }

        internal void Begin(Vector3 centre, float radius)
        {
            if (_glow == null)
            {
                Transform t = transform;
                Material line = HeartFx.Line;
                _glow = BattleFx.Part("Glow", t, HeartShapes.Disc(), line);
                _edge = BattleFx.Part("Edge", t, S.Teeth(), line);
                _cracks = BattleFx.Part("Cracks", t, S.Crack(), line);
                _face = BattleFx.Part("Face", t, HeartShapes.Disc(), line);
                _armsA = BattleFx.Part("Arms A", t, G.Swirl(), line);
                _armsB = BattleFx.Part("Arms B", t, G.Swirl(), line);
                _foam = BattleFx.Part("Foam", t, S.Crest(), BigMats.Fire(true));
                _rim = BattleFx.Part("Rim", t, S.Teeth(), line);
                _light = HeartFx.NewLight(t, "Light", 60f);
            }
            _centre = BigKit.G(centre);
            _radius = radius;
            transform.SetPositionAndRotation(_centre, Quaternion.identity);
            Warn = 0f;
            Level = 0f;
            Tint = R.FloodCyan;
            _time = 0f;
            _shown = 0f;
            _ending = -1f;
            _live = true;
            _light.range = Mathf.Min(90f, radius * 1.1f);
            Draw(0f);
        }

        /// <summary>The flood sinks away in half a second and the object goes back to its pool.</summary>
        public void End()
        {
            if (!_live || _ending >= 0f) return;
            _ending = 0f;
        }

        private void LateUpdate()
        {
            if (!_live) return;
            float dt = Time.deltaTime;
            _time += dt;
            if (_ending >= 0f)
            {
                _ending += dt;
                Warn = Mathf.MoveTowards(Warn, 0f, dt * 2f);
                Level = Mathf.MoveTowards(Level, 0f, dt * 2f);
                if (_ending > 0.6f)
                {
                    _live = false;
                    if (_light != null) _light.enabled = false;
                    HeartFx.Give(this);
                    return;
                }
            }
            // The surface never jumps: it follows the level a little behind, as water does.
            _shown = Mathf.MoveTowards(_shown, Mathf.Clamp01(Level), dt * 1.6f);
            Draw(dt);
        }

        private void Draw(float dt)
        {
            float warn = Mathf.Clamp01(Warn), level = _shown, dry = 1f - level;
            float beat = 0.85f + 0.15f * Mathf.Sin(_time * 5.3f);
            Color c = Tint, hot = Color.Lerp(Tint, Color.white, 0.55f);
            // The warning on the ground.
            float wr = Mathf.Max(0.01f, _radius * warn);
            Place(_glow, 0.05f, wr, 1f, _time * 3f);
            HeartFx.Paint(_glow, HeartFx.A(c, R.FloodWarn * Mathf.Min(1f, warn * 4f) * dry * beat));
            Place(_edge, 0.07f, wr, 1f, 0f);
            HeartFx.Paint(_edge, HeartFx.A(hot, (warn > 0.01f && warn < 0.995f ? 0.9f : 0.45f) * Mathf.Min(1f, warn * 6f) * dry));
            Place(_cracks, 0.06f, wr * 0.92f, 1f, 17f);
            HeartFx.Paint(_cracks, HeartFx.A(hot, 0.55f * Mathf.Min(1f, warn * 3f) * dry));
            // The flood itself.
            float y = R.FloodHeight(level) + 0.04f * Mathf.Sin(_time * 1.7f) * level;
            Place(_face, y, _radius, 1f, _time * 4f);
            HeartFx.Paint(_face, HeartFx.A(c, R.FloodSurface * level));
            Place(_armsA, y + 0.03f, _radius * 0.97f, 1f, -_time * 13f);
            HeartFx.Paint(_armsA, HeartFx.A(hot, R.FloodWaves * level * beat));
            Place(_armsB, y + 0.05f, _radius * (0.55f + 0.05f * Mathf.Sin(_time * 0.9f)), 1f, _time * 24f);
            HeartFx.Paint(_armsB, HeartFx.A(hot, R.FloodWaves * level));
            Place(_foam, y, _radius, 0.5f + 1.1f * level, _time * 6f);
            HeartFx.Paint(_foam, HeartFx.A(hot, R.FloodFoam * level));
            Place(_rim, y + 0.02f, _radius * (1f + 0.012f * Mathf.Sin(_time * 2.4f)), 1f, 0f);
            HeartFx.Paint(_rim, HeartFx.A(hot, 0.85f * level));
            bool any = warn > 0.004f || level > 0.004f;
            _glow.enabled = _edge.enabled = _cracks.enabled = warn > 0.004f && dry > 0.01f;
            _face.enabled = _armsA.enabled = _armsB.enabled = _foam.enabled = _rim.enabled = level > 0.004f;
            if (_light != null)
            {
                float power = R.FloodLight * Mathf.Max(level, warn * 0.35f) * beat;
                _light.enabled = any && power > 0.05f;
                _light.color = c;
                _light.intensity = power;
                _light.transform.localPosition = new Vector3(0f, 6f + y, 0f);
            }
        }

        private void Place(MeshRenderer r, float y, float radius, float high, float turn)
        {
            Transform t = r.transform;
            t.localPosition = new Vector3(0f, y, 0f);
            t.localRotation = Quaternion.Euler(0f, turn, 0f);
            t.localScale = new Vector3(radius, high, radius);
        }
    }
}
