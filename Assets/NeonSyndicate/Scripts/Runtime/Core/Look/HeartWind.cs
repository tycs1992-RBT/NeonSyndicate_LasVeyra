using UnityEngine;
using G = NeonSyndicate.GreatShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// A column of rising wind and light over an anchor: three walls of streaks that turn at different speeds, arms of
    /// light on the floor and dust that is carried up. Power (0..1) is how strong it blows. Looks only.
    /// Made by HeartFx.Wind, ended by End().
    /// </summary>
    public sealed class HeartWind : MonoBehaviour
    {
        /// <summary>How strong it blows (0 unseen, 1 full).</summary>
        public float Power = 1f;
        /// <summary>The colour of its light.</summary>
        public Color Tint = HeartFxRules.PaleGold;

        private readonly MeshRenderer[] _walls = new MeshRenderer[3];
        private MeshRenderer _floor;
        private Vector3 _at;
        private float _radius, _height, _time, _shown, _next, _ending;
        private bool _live;

        internal void Begin(Vector3 at, float radius, float height)
        {
            if (_floor == null)
            {
                Transform t = transform;
                for (int i = 0; i < 3; i++) _walls[i] = BattleFx.Part("Wall " + i, t, G.Gale(), HeartFx.Line);
                _floor = BattleFx.Part("Floor", t, G.Swirl(), HeartFx.Line);
            }
            _at = BigKit.G(at);
            _radius = radius;
            _height = height;
            transform.SetPositionAndRotation(_at, Quaternion.identity);
            Power = 1f;
            Tint = R.PaleGold;
            _time = 0f;
            _shown = 0f;
            _next = 0f;
            _ending = -1f;
            _live = true;
            Draw();
        }

        /// <summary>The wind dies down in half a second and the object goes back to its pool.</summary>
        public void End()
        {
            if (!_live || _ending >= 0f) return;
            _ending = 0f;
        }

        private void LateUpdate()
        {
            if (!_live) return;
            float dt = Time.deltaTime;
            float want = Mathf.Clamp01(Power);
            if (_ending >= 0f)
            {
                _ending += dt;
                want = 0f;
                if (_ending > 0.6f)
                {
                    _live = false;
                    HeartFx.Give(this);
                    return;
                }
            }
            _shown = Mathf.MoveTowards(_shown, want, dt * 2f);
            _time += dt * (0.4f + 0.6f * _shown);
            Draw();
            // Dust and sparks that the wind carries up.
            _next -= dt;
            if (_next <= 0f && _shown > 0.1f)
            {
                _next = BattleFx.Calm ? 0.5f : 0.22f;
                float a = HeartFx.Dice() * Mathf.PI * 2f, r = _radius * (0.3f + 0.6f * HeartFx.Dice());
                Vector3 p = _at + HeartFx.Ring(a) * r + Vector3.up * (0.3f + _height * 0.5f * HeartFx.Dice());
                BattleFx.Motes(WarFamily.Glass, p, Vector3.up, 6f + 6f * _shown, 0.25f, 0.13f, 1.5f, 3);
            }
        }

        private void Draw()
        {
            float p = _shown, breath = 0.85f + 0.15f * Mathf.Sin(_time * 3.1f);
            Color hot = Color.Lerp(Tint, Color.white, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float r = _radius * (i == 0 ? 1f : i == 1 ? 0.66f : 0.34f), h = _height * (i == 0 ? 1f : i == 1 ? 0.85f : 1.1f), rate = i == 0 ? 85f : i == 1 ? 140f : 220f;
                Transform t = _walls[i].transform;
                // Each wall also climbs and starts again, so the streaks rise and do not only turn.
                float climb = Mathf.Repeat(_time * (0.22f + 0.07f * i) + i * 0.33f, 1f);
                t.localPosition = new Vector3(0f, h * 0.18f * climb, 0f);
                t.localRotation = Quaternion.Euler(0f, _time * rate + i * 77f, 0f);
                t.localScale = new Vector3(r, h * (0.9f + 0.1f * climb), r);
                HeartFx.Paint(_walls[i], HeartFx.A(i == 2 ? hot : Tint, R.WindGlow * p * breath * (i == 2 ? 1f : 0.8f) * (1f - 0.5f * Mathf.Abs(climb - 0.5f))));
                _walls[i].enabled = p > 0.01f;
            }
            _floor.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            _floor.transform.localRotation = Quaternion.Euler(0f, _time * 120f, 0f);
            _floor.transform.localScale = new Vector3(_radius * 1.35f, 1f, _radius * 1.35f);
            HeartFx.Paint(_floor, HeartFx.A(hot, 0.7f * p));
            _floor.enabled = p > 0.01f;
        }
    }
}
