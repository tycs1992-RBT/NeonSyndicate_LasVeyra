using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Void and Glass: a floating cage. Tall crystals, clear and violet in turn, close around the enemy and lift it off the
    /// street: high behind it, low in front, so the prisoner stays in sight. Icicles hang below, a ring of light turns
    /// around it, splinters orbit. The next shot blows the whole crown apart.
    /// </summary>
    public sealed class CrystalPrisonShape : MarkFusionShape
    {
        private const int Crown = 10, Icicles = 7, Orbit = 9, Chips = 18;
        private const float Close = 0.22f;
        private static readonly Color Ice = new Color(0.72f, 0.92f, 1f), Dark = new Color(0.55f, 0.26f, 1f);

        private readonly MarkFusionPart[] _crown = new MarkFusionPart[Crown], _icicles = new MarkFusionPart[Icicles], _orbit = new MarkFusionPart[Orbit], _chips = new MarkFusionPart[Chips];
        private Transform _haloDark, _haloIce, _flash, _pool, _poolDark, _ring, _hoop, _low;
        private Vector3 _back;
        private float _size;

        /// <inheritdoc/>
        protected override void Make()
        {
            for (int i = 0; i < Crown; i++) _crown[i] = Crystal(i % 2 == 0 ? "glass" : "void", i / 2);
            for (int i = 0; i < Icicles; i++) _icicles[i] = Splinter(i % 3 == 1 ? "void" : "glass");
            for (int i = 0; i < Orbit; i++) _orbit[i] = Splinter(i % 2 == 0 ? "glass" : "void");
            for (int i = 0; i < Chips; i++) _chips[i] = Splinter(i % 3 == 0 ? "void" : "glass");
            _haloDark = Halo(new Color(0.46f, 0.20f, 1f, 0.45f));
            _haloIce = Halo(new Color(0.55f, 0.85f, 1f, 0.40f));
            _flash = Halo(new Color(0.55f, 0.80f, 1f, 0.6f));
            _pool = Pool(new Color(0.45f, 0.80f, 1f, 0.5f));
            _poolDark = Pool(new Color(0.44f, 0.18f, 1f, 0.45f));
            _ring = Piece("Ring", MarkFusionLook.Ring, MarkFusionLook.Lit(Ice, 2.8f));
            _hoop = Piece("Hoop", MarkFusionLook.Ring, MarkFusionLook.Lit(Dark, 3.4f));
            _low = Piece("Ground ring", MarkFusionLook.Ring, MarkFusionLook.Lit(Dark, 2.4f));
            LampA = Lamp(Dark, 11f);
            LampB = Lamp(new Color(0.62f, 0.86f, 1f), 11f);
        }

        /// <inheritdoc/>
        protected override void Place(MarkFusionCast c)
        {
            _size = FlashFreezeShape.Size(c.Target);
            Vector3 view = Game.Cam != null ? Game.Cam.FlatForward : c.Axis;
            _back = view.sqrMagnitude > 0.01f ? view.normalized : Vector3.forward;
            T.rotation = Quaternion.LookRotation(_back);
            for (int i = 0; i < Crown; i++)
            {
                float a = (i + 0.5f) * 360f / Crown + Random.Range(-7f, 7f), far = 0.5f + 0.5f * Mathf.Cos(a * Mathf.Deg2Rad);
                Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                MarkFusionPart s = _crown[i];
                s.At = d * (0.80f * _size) + Vector3.down * (0.42f * _size);
                s.Way = (d * Random.Range(5f, 8.5f) + Vector3.up * Random.Range(1.5f, 4.5f));
                // High behind the prisoner, waist high in front.
                s.Height = Mathf.Lerp(0.95f, 2.75f, far) * Random.Range(0.90f, 1.10f) * _size;
                s.Turn = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(Mathf.Lerp(24f, 9f, far), 0f, 0f);
                s.Delay = i / (float)Crown * 0.10f;
                s.Spin = Random.Range(-420f, 420f);
            }
            for (int i = 0; i < Icicles; i++)
            {
                float a = i * 360f / Icicles + Random.Range(-9f, 9f), mid = i == 0 ? 0f : 0.45f;
                Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                MarkFusionPart s = _icicles[i];
                s.At = d * (mid * _size) + Vector3.down * (0.26f * _size);
                s.Way = d * Random.Range(2f, 5f) + Vector3.down * 2f;
                s.Height = (i == 0 ? 1.05f : Random.Range(0.45f, 0.8f)) * _size;
                s.Turn = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(180f - (i == 0 ? 0f : 16f), 0f, 0f);
                s.Spin = Random.Range(-420f, 420f);
            }
            for (int i = 0; i < Orbit; i++)
            {
                MarkFusionPart s = _orbit[i];
                s.At = new Vector3(Random.Range(1.20f, 1.65f) * _size, Random.Range(-0.1f, 2.1f) * _size, i * 360f / Orbit);
                s.Height = Random.Range(0.12f, 0.26f);
                s.Turn = Random.rotation;
                s.Spin = Random.Range(40f, 120f);
            }
            for (int i = 0; i < Chips; i++)
            {
                MarkFusionPart s = _chips[i];
                s.Way = Random.onUnitSphere * Random.Range(3f, 9.5f) + Vector3.up * 2f;
                s.Height = Random.Range(0.16f, 0.46f);
                s.Turn = Random.rotation;
                s.Spin = Random.Range(-800f, 800f);
                s.Show(false);
            }
        }

        /// <inheritdoc/>
        protected override void Draw(MarkFusionCast c)
        {
            bool broken = c.Phase == 2, dropped = c.Phase == 3;
            float t = broken || dropped ? c.PhaseAge : 0f, gone = Mathf.Clamp01((t - 0.18f) / 0.5f), turn = c.Age * 14f;
            Quaternion spin = Quaternion.Euler(0f, turn, 0f);
            Vector3 mid = c.Centre, chest = mid + Vector3.up * (1.05f * _size);
            for (int i = 0; i < Crown; i++)
            {
                MarkFusionPart s = _crown[i];
                bool on = !Calm || i % 2 == 0;
                s.Show(on);
                if (!on) continue;
                float shut = Out((c.Age - s.Delay * 0.6f) / Close), grow = Pop((c.Age - s.Delay) / 0.16f);
                Vector3 at = s.At + new Vector3(s.At.x, 0f, s.At.z) * (1.8f * (1f - shut));
                Vector3 fly = broken ? s.Way * t + Vector3.down * (4.9f * t * t) : dropped ? Vector3.down * (3.5f * t * t) + new Vector3(s.At.x, 0f, s.At.z) * t : Vector3.zero;
                s.T.position = mid + T.rotation * (spin * (at + fly));
                s.T.rotation = T.rotation * spin * Quaternion.Euler(s.Spin * (broken ? t : t * 0.15f), 0f, 0f) * s.Turn;
                s.Grow(grow * (1f - gone * gone), 0.95f);
            }
            for (int i = 0; i < Icicles; i++)
            {
                MarkFusionPart s = _icicles[i];
                bool on = !Calm || i < 3;
                s.Show(on);
                if (!on) continue;
                Vector3 fly = broken || dropped ? s.Way * t + Vector3.down * (4.9f * t * t) : Vector3.zero;
                s.T.position = mid + T.rotation * (spin * (s.At + fly));
                s.T.rotation = T.rotation * spin * Quaternion.Euler(s.Spin * t, 0f, 0f) * s.Turn;
                s.Grow(Pop((c.Age - 0.14f) / 0.24f) * (1f - gone * gone), 1.25f);
            }
            for (int i = 0; i < Orbit; i++)
            {
                MarkFusionPart s = _orbit[i];
                bool on = !Calm;
                s.Show(on);
                if (!on) continue;
                float a = (s.At.z + c.Age * s.Spin) * Mathf.Deg2Rad, r = s.At.x * (1f + 3f * (broken ? Out(t / 0.5f) : 0f));
                s.T.position = mid + new Vector3(Mathf.Cos(a) * r, s.At.y + 0.08f * Mathf.Sin(c.Age * 2.3f + i), Mathf.Sin(a) * r);
                s.T.rotation = s.Turn * Quaternion.Euler(0f, c.Age * s.Spin, 0f);
                s.Grow(Out((c.Age - 0.2f) / 0.3f) * (1f - gone), 1.4f);
            }
            for (int i = 0; i < Chips; i++)
            {
                MarkFusionPart s = _chips[i];
                bool on = broken && (!Calm || i < 5);
                s.Show(on);
                if (!on) continue;
                s.T.position = chest + s.Way * t + Vector3.down * (4.9f * t * t);
                s.T.rotation = s.Turn * Quaternion.Euler(s.Spin * t, 0f, s.Spin * 0.7f * t);
                s.Grow(1f - Mathf.Clamp01((t - 0.35f) / 0.38f), 1.3f);
            }
            float up = Out(c.Age / 0.2f), hold = up * (1f - gone * 0.999f), beat = 1f + 0.06f * Mathf.Sin(c.Age * 5f), first = 1f - Mathf.Clamp01((c.Age - 0.06f) / 0.3f);
            // The soft light stands behind the prisoner, so it never washes the body out.
            _haloDark.position = chest + _back * (0.9f * _size);
            _haloDark.localScale = Vector3.one * (4.0f * _size * hold * beat + 0.001f);
            _haloIce.position = chest + _back * (0.8f * _size) + Vector3.up * 0.3f;
            _haloIce.localScale = Vector3.one * (2.5f * _size * hold + 0.001f);
            _flash.position = chest;
            _flash.localScale = Vector3.one * ((broken ? 5.5f * (1f - Mathf.Clamp01(t / 0.18f)) : 2.6f * first * up) * _size + 0.001f);
            _pool.position = c.Feet + Vector3.up * 0.05f;
            _poolDark.position = c.Feet + Vector3.up * 0.06f;
            _pool.localScale = Vector3.one * ((broken ? 7f : 4.4f) * _size * hold + 0.001f);
            _poolDark.localScale = Vector3.one * (6.2f * _size * hold + 0.001f);
            float wide = broken ? Mathf.Lerp(1.1f, 5f, Out(t / 0.4f)) : 1.12f, thin = broken ? 1f - Mathf.Clamp01(t / 0.4f) : 1f;
            _ring.position = mid + Vector3.up * (0.02f * _size);
            _ring.rotation = Quaternion.Euler(7f * Mathf.Sin(c.Age * 1.7f), c.Age * 60f, 7f * Mathf.Cos(c.Age * 1.7f));
            _ring.localScale = Ringed(wide * _size * up, thin * (dropped ? 1f - gone : 1f));
            _hoop.position = mid + Vector3.up * (1.55f * _size);
            _hoop.rotation = Quaternion.Euler(-9f * Mathf.Cos(c.Age * 1.4f), -c.Age * 45f, 9f * Mathf.Sin(c.Age * 1.4f));
            _hoop.localScale = Ringed((wide + 0.25f) * _size * up, thin * (dropped ? 1f - gone : 1f));
            _low.position = c.Feet + Vector3.up * 0.07f;
            _low.localScale = Ringed(1.35f * _size * hold * beat, 1f);
            Shine(LampA, mid + Vector3.up * 0.15f - _back * 0.7f, (broken ? 6f * (1f - gone) : 2.2f + 4f * first) * up);
            Shine(LampB, chest + Vector3.up * 0.9f, (broken ? 12f * (1f - Mathf.Clamp01(t / 0.45f)) : (2.6f + 5f * first) * (1f - gone)) * up);
        }

        private static Vector3 Ringed(float r, float thin)
        {
            return thin <= 0.02f ? Vector3.one * 0.0005f : new Vector3(r + 0.0005f, r * thin + 0.0005f, r + 0.0005f);
        }
    }

    /// <summary>
    /// The same family twice: the burst's own echo. A second, wider ring of crystals of that family runs outward right after
    /// the plain burst, with two rings of light over the street.
    /// </summary>
    public sealed class OvertoneShape : MarkFusionShape
    {
        private const int Blades = 12;
        private readonly string _family;
        private readonly bool _ice;
        private readonly MarkFusionPart[] _blades = new MarkFusionPart[Blades];
        private Transform _first, _second, _halo, _pool;

        /// <summary>The echo of one family.</summary>
        public OvertoneShape(WarFamily family)
        {
            _family = MarkFusionRules.StyleOf(family);
            _ice = family == WarFamily.Glass;
        }

        /// <inheritdoc/>
        protected override void Make()
        {
            Color c = LookPower.Light(_family);
            for (int i = 0; i < Blades; i++) _blades[i] = Crystal(_family, i);
            if (_ice)
            {
                // Glass speaks ice: an aqua body and bright cut edges, and at most a quarter of the old white light. The
                // rings are the cut edge, the halo and the pool the aqua body, the lamps cold and weak.
                Color edge = BattleFxFamilyRules.IceEdge, body = BattleFxFamilyRules.IceBody;
                // Pale ice as a line is a white hoop on the ground: the rings take the deep blue under it.
                Color ring = new Color(0.05f, 0.35f, 0.80f);
                _first = Piece("Ring", MarkFusionLook.Hoop, MarkFusionLook.Lit(ring, 1.3f));
                _second = Piece("Echo ring", MarkFusionLook.Ring, MarkFusionLook.Lit(ring, 1.3f));
                _halo = Halo(new Color(body.r, body.g, body.b, 0.22f));
                _pool = Pool(new Color(body.r, body.g, body.b, 0.16f));
                LampA = Lamp(body, 9f);
                LampB = Lamp(edge, 6f);
                return;
            }
            _first = Piece("Ring", MarkFusionLook.Hoop, MarkFusionLook.Lit(c, 3.4f));
            _second = Piece("Echo ring", MarkFusionLook.Ring, MarkFusionLook.Lit(c, 3.4f));
            _halo = Halo(new Color(c.r, c.g, c.b, 0.7f));
            _pool = Pool(new Color(c.r, c.g, c.b, 0.5f));
            LampA = Lamp(c, 14f);
            LampB = Lamp(Color.Lerp(c, Color.white, 0.55f), 9f);
        }

        /// <inheritdoc/>
        protected override void Place(MarkFusionCast c)
        {
            float turn = Random.value * 360f;
            for (int i = 0; i < Blades; i++)
            {
                float a = turn + i * 360f / Blades + Random.Range(-8f, 8f), r = i % 2 == 0 ? 1.75f : 2.45f;
                MarkFusionPart s = _blades[i];
                s.At = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.06f, r);
                s.Turn = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(Random.Range(26f, 44f), 0f, 0f);
                s.Height = (i % 2 == 0 ? 1.05f : 0.72f) * Random.Range(0.85f, 1.15f);
                s.Delay = i % 2 == 0 ? 0.07f : 0.15f;
                s.T.localPosition = s.At;
                s.T.localRotation = s.Turn;
            }
            _first.localPosition = Vector3.up * 0.10f;
            _second.localPosition = Vector3.up * 0.12f;
            _pool.localPosition = Vector3.up * 0.05f;
            _halo.position = c.At;
        }

        /// <inheritdoc/>
        protected override void Draw(MarkFusionCast c)
        {
            float age = c.Age;
            for (int i = 0; i < Blades; i++)
            {
                MarkFusionPart s = _blades[i];
                s.Show(!Calm || i % 2 == 0);
                float gone = Mathf.Clamp01((age - 0.38f - s.Delay) / 0.24f);
                s.Grow(Pop((age - s.Delay) / 0.09f) * (1f - gone * gone));
            }
            Run(_first, age / 0.40f, 4.2f);
            Run(_second, (age - 0.14f) / 0.46f, 5.4f);
            float beat = Mathf.Max(1f - Mathf.Abs(age - 0.04f) / 0.12f, 0.8f * (1f - Mathf.Abs(age - 0.19f) / 0.16f)), glow = Mathf.Clamp01(beat);
            // The echo of Glass is a short cold glint: a smaller halo and pool, a quarter of the lamp light.
            float wide = _ice ? 0.6f : 1f, lamp = _ice ? 0.25f : 1f;
            _halo.localScale = Vector3.one * (3.6f * wide * glow + 0.001f);
            _pool.localScale = Vector3.one * (6.5f * wide * Mathf.Clamp01(age / 0.05f) * (1f - Mathf.Clamp01((age - 0.25f) / 0.4f)) + 0.001f);
            Shine(LampA, c.At + Vector3.up * 0.2f, 9f * lamp * glow);
            Shine(LampB, c.At + Vector3.up * 1.2f, 5f * lamp * glow);
        }

        private static void Run(Transform ring, float k, float wide)
        {
            float r = Mathf.Lerp(0.5f, wide, Out(k));
            ring.localScale = k > 0f && k < 1f ? new Vector3(r, r * (1f - k), r) : Vector3.one * 0.0005f;
        }
    }
}
