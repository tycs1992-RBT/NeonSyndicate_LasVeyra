using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Ember and Void: a funnel of fire. Six burning arms sweep in over the street, wind up around a small black ball and
    /// open again toward the sky; embers and torn stones circle in them, violet rings run inward on the ground. When the
    /// pull is over the arms burst open and a ring of fire runs out over the street.
    /// </summary>
    public sealed class CinderVortexShape : MarkFusionShape
    {
        private const int Arms = 6, Bends = 26, Embers = 9, Stones = 6, Waves = 3;
        private const float High = 3.5f, Wide = 3.5f;
        private static readonly Color Fire = new Color(1f, 0.30f, 0.05f), Hot = new Color(1f, 0.78f, 0.42f), Dark = new Color(0.50f, 0.20f, 1f);

        private readonly LineRenderer[] _flame = new LineRenderer[Arms], _spine = new LineRenderer[Arms];
        private readonly MarkFusionPart[] _embers = new MarkFusionPart[Embers], _stones = new MarkFusionPart[Stones];
        private readonly Transform[] _waves = new Transform[Waves];
        private Transform _ball, _rim, _heart, _pool, _poolDark, _blast, _flash;
        private ParticleSystem _fire;

        /// <inheritdoc/>
        protected override void Make()
        {
            Gradient burn = Blend(Dark, Fire, Fire, 0.0f, 0.34f, 0.2f), thin = Blend(Fire, Hot, Dark, 0.0f, 0.9f, 0.3f);
            for (int i = 0; i < Arms; i++)
            {
                _flame[i] = Line(Color.white, 0.6f, Bends, true);
                _flame[i].colorGradient = burn;
                _flame[i].widthCurve = new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.35f, 1f), new Keyframe(0.75f, 0.9f), new Keyframe(1f, 0.3f));
                _spine[i] = Line(Color.white, 0.07f, Bends, false);
                _spine[i].colorGradient = thin;
                _spine[i].widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.4f, 1f), new Keyframe(1f, 0.1f));
            }
            for (int i = 0; i < Embers; i++) _embers[i] = Splinter("ember");
            for (int i = 0; i < Stones; i++) _stones[i] = Kit("rock_" + (1 + i), "ember") ?? Splinter("void");
            _ball = Piece("Ball", Shapes.SphereMesh, Mats.Solid(new Color(0.010f, 0.008f, 0.020f), 0.9f));
            _rim = Halo(new Color(0.50f, 0.20f, 1f, 0.45f));
            _heart = Halo(new Color(1f, 0.34f, 0.07f, 0.22f));
            _flash = Halo(new Color(1f, 0.55f, 0.22f, 0.6f));
            _pool = Pool(new Color(1f, 0.30f, 0.06f, 0.2f));
            _poolDark = Pool(new Color(0.40f, 0.14f, 0.90f, 0.2f));
            for (int i = 0; i < Waves; i++) _waves[i] = Piece("Wave", MarkFusionLook.Ring, MarkFusionLook.Lit(Dark, 1.1f));
            _blast = Piece("Blast ring", MarkFusionLook.Hoop, MarkFusionLook.Lit(Fire, 4f));
            _fire = Flames();
            LampA = Lamp(new Color(1f, 0.40f, 0.12f), 15f);
            LampB = Lamp(Dark, 9f);
        }

        private static Gradient Blend(Color a, Color b, Color c, float first, float middle, float last)
        {
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.22f), new GradientColorKey(c, 0.52f), new GradientColorKey(b, 0.8f), new GradientColorKey(a, 1f) },
                      new[] { new GradientAlphaKey(first, 0f), new GradientAlphaKey(middle, 0.3f), new GradientAlphaKey(middle, 0.65f), new GradientAlphaKey(last * 0.2f, 1f) });
            return g;
        }

        /// <summary>Rolling flames that are born on a wide ring, run inward and climb.</summary>
        private ParticleSystem Flames()
        {
            GameObject go = new GameObject("Flames");
            go.transform.SetParent(T, false);
            go.transform.localPosition = Vector3.up * 0.25f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.loop = true;
            m.playOnAwake = false;
            m.maxParticles = 110;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.0f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(1f, 0.56f, 0.24f, 0.8f);
            ParticleSystem.EmissionModule e = ps.emission;
            e.enabled = true;
            e.rateOverTime = 85f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Circle;
            s.rotation = new Vector3(90f, 0f, 0f);
            s.radius = 2.3f;
            s.radiusThickness = 0.55f;
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(0f);
            v.y = new ParticleSystem.MinMaxCurve(2.6f);
            v.z = new ParticleSystem.MinMaxCurve(0f);
            v.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            v.orbitalY = new ParticleSystem.MinMaxCurve(-6.5f);
            v.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
            v.radial = new ParticleSystem.MinMaxCurve(-2.6f);
            v.speedModifier = new ParticleSystem.MinMaxCurve(1f);
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.25f)));
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.55f, 0.55f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.8f, 0.65f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mats.Fire;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            LookMats.Burn(ps, true, Color.white, 0.55f);
            return ps;
        }

        /// <inheritdoc/>
        protected override void Place(MarkFusionCast c)
        {
            ParticleSystem.EmissionModule e = _fire.emission;
            e.rateOverTime = Calm ? 22f : 85f;
            _fire.Clear(true);
            _fire.Play(true);
            _pool.position = c.Feet + Vector3.up * 0.05f;
            _poolDark.position = c.Feet + Vector3.up * 0.06f;
            for (int i = 0; i < Embers; i++) Scatter(_embers[i], 0.14f, 0.34f);
            for (int i = 0; i < Stones; i++) Scatter(_stones[i], 0.18f, 0.42f);
        }

        private static void Scatter(MarkFusionPart p, float small, float big)
        {
            p.Height = Random.Range(small, big);
            p.Delay = Random.value;
            p.Spin = Random.Range(-220f, 220f);
            p.Turn = Random.rotation;
            p.At = new Vector3(Random.Range(0.9f, 1.5f), Random.Range(0.25f, High * 0.75f), Random.value * Mathf.PI * 2f);
        }

        /// <inheritdoc/>
        protected override void Draw(MarkFusionCast c)
        {
            float pull = MarkFusionRules.Numbers(c.Kind).Seconds, p = c.Phase > 0 ? 1f : Mathf.Clamp01(c.Age / pull);
            float k = c.Phase > 0 ? c.PhaseAge : 0f, open = Out(k / 0.35f), gone = Mathf.Clamp01(k / 0.4f);
            float up = Pop(c.Age / 0.28f), turn = 4.5f * c.Age + 3.4f * c.Age * c.Age;
            if (c.Phase > 0 && _fire.isEmitting) _fire.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            float reach = (Mathf.Lerp(1f, 0.72f, p) + 1.1f * open) * up;
            int arms = Calm ? 3 : Arms;
            for (int i = 0; i < Arms; i++)
            {
                _flame[i].enabled = _spine[i].enabled = i < arms && gone < 0.98f;
                if (!_flame[i].enabled) continue;
                float start = turn + i * Mathf.PI * 2f / arms, breath = 1f + 0.12f * Mathf.Sin(c.Age * 23f + i * 1.9f);
                for (int j = 0; j < Bends; j++)
                {
                    float s = j / (Bends - 1f);
                    // Wide on the ground, narrow around the ball, open again on top: an hourglass of fire.
                    float r = s < 0.45f ? Mathf.Lerp(Wide, 0.42f, QMath.Smooth01(s / 0.45f)) : Mathf.Lerp(0.42f, 1.55f, QMath.Smooth01((s - 0.45f) / 0.55f));
                    float a = start + s * 5.6f, y = 0.07f + High * Mathf.Pow(s, 1.45f) * up;
                    Vector3 at = c.Feet + new Vector3(Mathf.Cos(a) * r * reach, y, Mathf.Sin(a) * r * reach);
                    _flame[i].SetPosition(j, at);
                    _spine[i].SetPosition(j, at);
                }
                _flame[i].widthMultiplier = 0.85f * breath * (1f - gone) * up + 0.01f;
                _spine[i].widthMultiplier = 0.10f * breath * (1f - gone) * up + 0.004f;
            }
            for (int i = 0; i < Embers; i++) Orbit(_embers[i], c, turn, p, open, gone, !Calm || i % 3 == 0);
            for (int i = 0; i < Stones; i++) Orbit(_stones[i], c, turn * 0.8f, p, open, gone, !Calm || i % 3 == 0);
            Vector3 mid = c.Centre;
            float ball = c.Phase > 0 ? Mathf.Max(0f, 1f - k / 0.06f) : up * (0.30f + 0.32f * p);
            _ball.position = _rim.position = _heart.position = _flash.position = mid;
            _ball.localScale = Vector3.one * (ball + 0.001f);
            _rim.localScale = Vector3.one * (ball * 3.6f * (1f + 0.10f * Mathf.Sin(c.Age * 37f)) + 0.001f);
            _heart.localScale = Vector3.one * ((c.Phase > 0 ? 3.5f * (1f - gone) : up * (2.0f + 1.6f * p)) + 0.001f);
            _flash.localScale = Vector3.one * (c.Phase > 0 ? 7.5f * (1f - Mathf.Clamp01(k / 0.16f)) + 0.001f : 0.001f);
            _pool.localScale = Vector3.one * ((8f + 5f * open) * up * (1f - gone * 0.999f));
            _poolDark.localScale = Vector3.one * (4.2f * up * (1f - gone * 0.999f));
            for (int i = 0; i < Waves; i++)
            {
                float f = Mathf.Repeat(c.Age / 0.62f + i / (float)Waves, 1f), r = Mathf.Lerp(4.4f, 0.5f, f * f) * up;
                _waves[i].position = c.Feet + Vector3.up * 0.06f;
                _waves[i].localScale = c.Phase > 0 ? Vector3.one * 0.0005f : new Vector3(r, r * f, r);
            }
            _blast.position = c.Feet + Vector3.up * 0.12f;
            float blast = Mathf.Lerp(0.6f, 6.5f, Out(k / 0.45f));
            _blast.localScale = c.Phase > 0 && k < 0.45f ? new Vector3(blast, blast * 0.5f * (1f - k / 0.45f), blast) : Vector3.one * 0.0005f;
            float flicker = 1f + 0.16f * Mathf.Sin(c.Age * 41f) + 0.10f * Mathf.Sin(c.Age * 67f);
            Shine(LampA, mid + Vector3.up * 0.9f, (c.Phase > 0 ? 15f * (1f - Mathf.Clamp01(k / 0.5f)) : up * (2.0f + 1.6f * p) * flicker));
            Shine(LampB, c.Feet + Vector3.up * 0.4f, up * 1.8f * (1f - gone));
        }

        private static void Orbit(MarkFusionPart e, MarkFusionCast c, float turn, float p, float open, float gone, bool on)
        {
            e.Show(on);
            if (!on) return;
            float r = e.At.x * (Mathf.Lerp(2.1f, 0.75f, p) + 3.2f * open), a = e.At.z + turn * (0.75f + 0.35f * e.Delay);
            float y = Mathf.Lerp(0.05f, e.At.y, Out(c.Age / (0.4f + e.Delay * 0.5f))) + 1.4f * open - 1.2f * gone;
            e.T.position = c.Feet + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            e.T.rotation = e.Turn * Quaternion.Euler(e.Spin * c.Age, e.Spin * 0.7f * c.Age, 0f);
            e.Grow(Mathf.Clamp01(c.Age / 0.2f) * (1f - gone * gone));
        }
    }
}
