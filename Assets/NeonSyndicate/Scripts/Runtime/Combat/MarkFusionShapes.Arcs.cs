using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Ember and Storm: a net of white-hot lightning. Three thick arms jump from the marked enemy to the others (or into the
    /// street when nobody else is near), every arm throws twigs, the hit points link up, and short arcs crawl on the ground.
    /// A cold cyan strand runs beside every burning one, so both families can be seen.
    /// </summary>
    public sealed class PlasmaArcShape : MarkFusionShape
    {
        private const int Arms = 3, Twigs = 9, Crawl = 6;
        private static readonly Color White = new Color(1f, 0.84f, 0.60f), Fire = new Color(1f, 0.38f, 0.09f), Cold = new Color(0.22f, 0.92f, 0.95f);

        private readonly LineRenderer[] _core = new LineRenderer[Arms], _glow = new LineRenderer[Arms], _cold = new LineRenderer[Arms], _link = new LineRenderer[Arms];
        private readonly LineRenderer[] _twig = new LineRenderer[Twigs], _crawl = new LineRenderer[Crawl];
        private readonly Vector3[] _to = new Vector3[Arms], _twigWay = new Vector3[Twigs], _crawlTo = new Vector3[Crawl];
        private readonly Vector3[] _starts = new Vector3[3];
        private readonly Transform[] _hit = new Transform[Arms];
        private Transform _knot, _ring, _pool;
        private float _next;

        /// <inheritdoc/>
        protected override void Make()
        {
            for (int i = 0; i < Arms; i++)
            {
                _glow[i] = Line(Fire, 0.55f, 10, true);
                _core[i] = Line(White, 0.085f, 12, false);
                _cold[i] = Line(Cold, 0.045f, 12, false);
                _link[i] = Line(White, 0.045f, 10, false);
                _hit[i] = Halo(new Color(1f, 0.44f, 0.13f, 0.75f));
            }
            for (int i = 0; i < Twigs; i++) _twig[i] = Line(i % 3 == 2 ? Cold : White, 0.034f, 7, false);
            for (int i = 0; i < Crawl; i++) _crawl[i] = Line(i % 2 == 0 ? Fire : Cold, 0.045f, 8, false);
            _knot = Halo(new Color(1f, 0.52f, 0.20f, 0.95f));
            _ring = Halo(new Color(0.18f, 0.80f, 0.90f, 0.42f));
            _pool = Pool(new Color(1f, 0.34f, 0.08f, 0.42f));
            LampA = Lamp(new Color(1f, 0.42f, 0.14f), 13f);
            LampB = Lamp(Cold, 10f);
        }

        /// <inheritdoc/>
        protected override void Place(MarkFusionCast c)
        {
            _next = 0f;
            float turn = Random.value * 360f;
            for (int i = 0; i < Arms; i++)
                _to[i] = i < c.Others.Count ? c.Spots[i] : c.Feet + Quaternion.Euler(0f, turn + 120f * i + Random.Range(-20f, 20f), 0f) * Vector3.forward * Random.Range(2.4f, 3.6f) + Vector3.up * 0.05f;
            for (int i = 0; i < Twigs; i++) _twigWay[i] = (Random.onUnitSphere + Vector3.down * 0.25f) * Random.Range(0.7f, 1.5f);
            for (int i = 0; i < Crawl; i++) _crawlTo[i] = c.Feet + Quaternion.Euler(0f, turn + 60f * i + 25f, 0f) * Vector3.forward * Random.Range(1.1f, 2.5f) + Vector3.up * 0.04f;
            _pool.position = c.Feet + Vector3.up * 0.05f;
        }

        /// <inheritdoc/>
        protected override void Draw(MarkFusionCast c)
        {
            float age = c.Age, fade = 1f - Mathf.Clamp01((age - 0.46f) / 0.34f), up = Out(age / 0.06f);
            Vector3 from = c.Target != null ? c.Target.ChestPosition : c.At;
            for (int i = 0; i < c.Others.Count && i < Arms; i++) _to[i] = c.Spots[i];
            _knot.position = from;
            _ring.position = from;
            float beat = 1f + 0.18f * Mathf.Sin(age * 47f);
            _knot.localScale = Vector3.one * (1.9f * up * beat * fade + 0.001f);
            _ring.localScale = Vector3.one * ((2.4f + 2.2f * Out(age / 0.3f)) * fade * up + 0.001f);
            _pool.localScale = Vector3.one * (5.5f * up * fade + 0.001f);
            Vector3 middle = Vector3.zero;
            for (int i = 0; i < Arms; i++)
            {
                bool lit = Lit(c, i);
                _hit[i].position = _to[i];
                _hit[i].localScale = Vector3.one * (lit ? 1.25f * fade * beat + 0.001f : 0.001f);
                middle += _to[i] / Arms;
            }
            Shine(LampA, from + Vector3.up * 0.4f, 7.5f * up * fade * beat);
            Shine(LampB, Vector3.Lerp(from, middle, 0.8f) + Vector3.up * 0.9f, 5f * up * fade);
            if (age < _next) return;
            _next = age + (Calm ? 0.13f : 0.045f);
            for (int i = 0; i < Arms; i++)
            {
                bool lit = Lit(c, i) && fade > 0.03f;
                float far = Mathf.Min(1.2f, (from - _to[i]).magnitude * 0.12f);
                _core[i].enabled = _glow[i].enabled = lit;
                _cold[i].enabled = lit && Random.value > 0.2f;
                if (!lit)
                {
                    for (int k = 0; k < 3; k++) _twig[i * 3 + k].enabled = false;
                    continue;
                }
                Zap(_core[i], from, _to[i], 0.30f + far * 0.2f, far);
                Fade(_core[i], White, fade);
                for (int k = 0; k < 3; k++)
                {
                    LineRenderer t = _twig[i * 3 + k];
                    t.enabled = !Calm && Random.value > 0.15f;
                    if (!t.enabled) continue;
                    _starts[k] = Along(_core[i], 0.25f + 0.25f * k);
                }
                Follow(_cold[i], 0.16f);
                Fade(_cold[i], Cold, fade);
                _glow[i].widthMultiplier = 0.55f * fade + 0.02f;
                Zap(_glow[i], from, _to[i], 0.06f, far);
                Fade(_glow[i], Fire, 0.8f * fade);
                for (int k = 0; k < 3; k++)
                {
                    LineRenderer t = _twig[i * 3 + k];
                    if (!t.enabled) continue;
                    Zap(t, _starts[k], _starts[k] + _twigWay[i * 3 + k], 0.13f, 0f);
                    Fade(t, k == 2 ? Cold : White, 0.9f * fade);
                }
            }
            for (int i = 0; i < Arms; i++)
            {
                int o = (i + 1) % Arms;
                _link[i].enabled = Lit(c, i) && Lit(c, o) && fade > 0.05f && !Calm && Random.value > 0.25f;
                if (!_link[i].enabled) continue;
                Zap(_link[i], _to[i], _to[o], 0.32f, 0.35f);
                Fade(_link[i], White, 0.8f * fade);
            }
            for (int i = 0; i < Crawl; i++)
            {
                _crawl[i].enabled = fade > 0.05f && Random.value > 0.3f && (!Calm || i < 2);
                if (!_crawl[i].enabled) continue;
                Zap(_crawl[i], Vector3.Lerp(from, c.Feet, 0.55f), _crawlTo[i], 0.17f, 0.2f);
                Fade(_crawl[i], i % 2 == 0 ? Fire : Cold, 0.85f * fade);
            }
        }

        /// <summary>An arm burns once its jump arrived; arms without an enemy go into the ground right away.</summary>
        private static bool Lit(MarkFusionCast c, int i)
        {
            return i < c.Others.Count ? i < c.Reached : c.Age > 0.02f + 0.05f * i;
        }
    }

    /// <summary>
    /// Storm and Void: one straight rail over the street. While it pulls, violet rings close along it and stones rise under
    /// it; then a white-cyan bolt runs down the whole line, the rings snap open one after the other, and the stones fall.
    /// </summary>
    public sealed class RailpullShape : MarkFusionShape
    {
        private const int Rings = 7, Stones = 10, Marks = 5;
        private static readonly Color White = new Color(0.86f, 0.98f, 1f), Cold = new Color(0.22f, 0.92f, 0.95f), Dark = new Color(0.52f, 0.22f, 1f);

        private LineRenderer _core, _halo, _wide, _strandA, _strandB;
        private readonly Transform[] _rings = new Transform[Rings], _flares = new Transform[Marks];
        private readonly MarkFusionPart[] _stones = new MarkFusionPart[Stones], _thorns = new MarkFusionPart[Rings];
        private Transform _poolDark, _poolCold, _heart;
        private Vector3 _from, _to;
        private Quaternion _across;
        private float _next;

        /// <inheritdoc/>
        protected override void Make()
        {
            AnimationCurve even = AnimationCurve.Constant(0f, 1f, 1f);
            _wide = Line(Dark, 1.5f, 2, true);
            _halo = Line(Cold, 0.8f, 2, true);
            _core = Line(White, 0.12f, 2, false);
            _strandA = Line(Cold, 0.045f, 16, false);
            _strandB = Line(Dark, 0.045f, 16, false);
            foreach (LineRenderer l in new[] { _wide, _halo, _core, _strandA, _strandB }) l.widthCurve = even;
            Material ring = MarkFusionLook.Lit(Dark, 3.4f);
            for (int i = 0; i < Rings; i++)
            {
                _rings[i] = Piece("Ring", i % 2 == 0 ? MarkFusionLook.Hoop : MarkFusionLook.Ring, ring);
                _thorns[i] = Splinter("void");
            }
            for (int i = 0; i < Stones; i++) _stones[i] = Kit("rock_" + (1 + i % 8), "void") ?? Splinter("void");
            for (int i = 0; i < Marks; i++) _flares[i] = Halo(new Color(0.45f, 0.90f, 1f, 0.8f));
            _heart = Halo(new Color(0.50f, 0.22f, 1f, 0.6f));
            _poolDark = Pool(new Color(0.42f, 0.16f, 0.95f, 0.45f));
            _poolCold = Pool(new Color(0.25f, 0.85f, 1f, 0.55f));
            LampA = Lamp(Dark, 12f);
            LampB = Lamp(Cold, 16f);
        }

        /// <inheritdoc/>
        protected override void Place(MarkFusionCast c)
        {
            _next = 0f;
            _from = c.At - c.Axis * c.Near;
            _to = c.At + c.Axis * c.Far;
            _across = Quaternion.FromToRotation(Vector3.up, c.Axis);
            Vector3 side = Vector3.Cross(Vector3.up, c.Axis);
            float length = c.Near + c.Far;
            Quaternion along = Quaternion.LookRotation(Vector3.down, c.Axis);
            _poolDark.position = _poolCold.position = c.Feet + c.Axis * ((c.Far - c.Near) * 0.5f) + Vector3.up * 0.05f;
            _poolDark.rotation = _poolCold.rotation = along;
            for (int i = 0; i < Rings; i++)
            {
                _rings[i].rotation = _across;
                _thorns[i].Height = Random.Range(0.35f, 0.7f);
                _thorns[i].Way = Quaternion.AngleAxis(Random.value * 360f, c.Axis) * side;
                _thorns[i].T.rotation = Quaternion.FromToRotation(Vector3.up, (c.Axis + _thorns[i].Way * 0.35f).normalized);
            }
            for (int i = 0; i < Stones; i++)
            {
                MarkFusionPart s = _stones[i];
                s.Height = Random.Range(0.16f, 0.46f);
                s.At = c.Feet + c.Axis * (-c.Near + length * (i + Random.value) / Stones) + side * (Random.Range(0.25f, 1.1f) * (i % 2 == 0 ? 1f : -1f));
                s.Turn = Random.rotation;
                s.Spin = Random.Range(-70f, 70f);
                s.Delay = Random.Range(0.5f, 1.15f);
            }
        }

        /// <inheritdoc/>
        protected override void Draw(MarkFusionCast c)
        {
            bool shot = c.Phase > 0;
            float pull = MarkFusionRules.Numbers(c.Kind).Seconds, p = shot ? 1f : Mathf.Clamp01(c.Age / pull), k = shot ? c.PhaseAge : 0f;
            float flash = shot ? 1f - Mathf.Clamp01(k / 0.42f) : 0f, gone = shot ? Mathf.Clamp01((k - 0.12f) / 0.5f) : 0f, up = Out(c.Age / 0.12f);
            float length = c.Near + c.Far, front = shot ? Mathf.Min(length, k * 95f) : length;
            Vector3 tip = _from + c.Axis * front;
            Straight(_core, _from, tip, shot ? 0.03f + 0.26f * flash * flash : 0.012f + 0.03f * p, White, shot ? flash * 1.6f : 0.6f * up);
            Straight(_halo, _from - c.Axis * 0.6f, tip + c.Axis * 0.6f, shot ? 0.25f + 1.1f * flash : 0.25f * p, Cold, shot ? flash : 0.35f * p);
            Straight(_wide, _from - c.Axis, _to + c.Axis, (shot ? 1.6f - gone : 0.5f + 0.9f * p), Dark, shot ? 0.8f * (1f - gone) : 0.65f * up);
            for (int i = 0; i < Rings; i++)
            {
                float f = (i + 0.5f) / Rings, along = f * length, passed = shot ? Mathf.Clamp01((k - along / 95f) / 0.4f) : 0f;
                // The rings ride toward the marked enemy while they close, then jump open as the bolt passes.
                float at = shot ? along : Mathf.Lerp(along, Mathf.Lerp(along, c.Near, 0.18f), p);
                float r = shot ? Mathf.Lerp(0.55f, 1.75f, Out(passed)) : Mathf.Lerp(2.1f, 0.55f, Out(p)) * (0.92f + 0.08f * Mathf.Sin(c.Age * 30f + i * 2f));
                float thin = shot ? 1f - passed : 1f;
                _rings[i].position = _from + c.Axis * at;
                _rings[i].localScale = new Vector3(r, r * thin + 0.001f, r) * (up * Mathf.Min(1f, thin * 3f) + 0.0005f);
                _thorns[i].T.position = _from + c.Axis * at + _thorns[i].Way * (r * 0.95f);
                _thorns[i].Grow(up * (1f - Mathf.Clamp01(passed * 1.6f)), 0.8f);
            }
            for (int i = 0; i < Stones; i++)
            {
                MarkFusionPart s = _stones[i];
                bool on = !Calm || i % 3 == 0;
                s.Show(on);
                if (!on) continue;
                float lift = shot ? s.Delay + 1.6f * k - 6.5f * k * k : s.Delay * Out(p) + 0.05f * Mathf.Sin(c.Age * 9f + i);
                s.T.position = s.At + Vector3.up * Mathf.Max(-0.2f, lift) + (shot ? c.Axis * (2.2f * k) : Vector3.zero);
                s.T.rotation = s.Turn * Quaternion.Euler(s.Spin * c.Age * 1.7f, s.Spin * c.Age, 0f);
                s.Grow(Mathf.Clamp01(c.Age / 0.15f) * (1f - gone * gone));
            }
            Vector3 mid = c.Target != null ? c.Target.ChestPosition : c.At;
            _heart.position = mid;
            _heart.localScale = Vector3.one * ((shot ? 1.4f * flash : 1.1f + 1.3f * p) * up + 0.001f);
            for (int i = 0; i < Marks; i++)
            {
                bool any = shot && (i == 0 || i - 1 < c.Others.Count);
                _flares[i].position = i == 0 ? mid : i - 1 < c.Others.Count ? c.Spots[i - 1] : mid;
                _flares[i].localScale = Vector3.one * (any ? 2.0f * flash + 0.001f : 0.001f);
            }
            _poolDark.localScale = new Vector3(3.2f * up, (length + 3f) * up, 1f) * (1f - gone * 0.999f);
            _poolCold.localScale = new Vector3(3.8f, length + 4f, 1f) * (shot ? flash + 0.001f : 0.001f);
            Shine(LampA, mid + Vector3.up * 0.5f, (shot ? 3f * (1f - gone) : 2.5f + 3f * p) * up);
            Shine(LampB, _from + c.Axis * Mathf.Min(front, length * 0.6f) + Vector3.up * 0.8f, 11f * flash);
            if (c.Age < _next) return;
            _next = c.Age + (Calm ? 0.12f : 0.04f);
            bool sparks = shot ? flash > 0.05f : !Calm && p > 0.3f;
            _strandA.enabled = sparks;
            _strandB.enabled = sparks && (shot || Random.value > 0.4f);
            if (_strandA.enabled) Zap(_strandA, _from, tip, shot ? 0.34f : 0.16f, 0f);
            if (_strandA.enabled) Fade(_strandA, Cold, shot ? flash * 1.5f : 0.5f * p);
            if (_strandB.enabled) Zap(_strandB, _from, tip, shot ? 0.42f : 0.2f, 0f);
            if (_strandB.enabled) Fade(_strandB, Dark, shot ? flash * 1.5f : 0.6f * p);
        }

        private static void Straight(LineRenderer l, Vector3 a, Vector3 b, float width, Color c, float alpha)
        {
            l.enabled = alpha > 0.02f && width > 0.003f;
            if (!l.enabled) return;
            l.widthMultiplier = width;
            l.SetPosition(0, a);
            l.SetPosition(1, b);
            Fade(l, c, alpha);
        }
    }
}
