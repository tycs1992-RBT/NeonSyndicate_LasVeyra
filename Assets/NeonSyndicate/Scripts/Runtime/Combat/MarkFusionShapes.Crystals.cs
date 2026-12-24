using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Ember and Glass: a star of splinters. Long crystals break out of the target in all directions, one half burning, the
    /// other half ice-white glass; then they fly apart. The street carries the same two halves: coals on one side, frost on
    /// the other. The halves always stand left and right as seen from the camera.
    /// </summary>
    public sealed class ShatterburstShape : MarkFusionShape
    {
        private const int Spikes = 16, Chips = 20, Streaks = 12;
        private const float Leave = 0.20f;
        private static readonly Color Fire = new Color(1f, 0.42f, 0.12f), Ice = new Color(0.78f, 0.94f, 1f);

        private readonly MarkFusionPart[] _spikes = new MarkFusionPart[Spikes], _chips = new MarkFusionPart[Chips];
        private readonly LineRenderer[] _streaks = new LineRenderer[Streaks];
        private readonly Vector3[] _ways = new Vector3[Streaks];
        private readonly float[] _far = new float[Streaks];
        private Transform _coals, _frost, _poolFire, _poolIce, _haloFire, _haloIce, _ring;

        /// <inheritdoc/>
        protected override void Make()
        {
            for (int i = 0; i < Spikes; i++) _spikes[i] = Crystal(i % 2 == 0 ? "ember" : "glass", i / 2);
            for (int i = 0; i < Chips; i++) _chips[i] = Splinter(i % 2 == 0 ? "ember" : "glass");
            for (int i = 0; i < Streaks; i++)
            {
                _streaks[i] = Line(i % 2 == 0 ? Fire : Ice, 0.12f, 2, i % 4 == 0);
                _streaks[i].widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0.05f));
            }
            _coals = Piece("Coals", Half("Fusion coals"), LookPower.Shine("ember"));
            _frost = Piece("Frost", Half("Fusion frost"), LookPower.Shine("glass"));
            _poolFire = Pool(new Color(1f, 0.32f, 0.07f, 0.6f));
            _poolIce = Pool(new Color(0.55f, 0.82f, 1f, 0.5f));
            _haloFire = Halo(new Color(1f, 0.45f, 0.14f, 0.9f));
            _haloIce = Halo(new Color(0.70f, 0.90f, 1f, 0.8f));
            _ring = Piece("Ring", MarkFusionLook.Ring, MarkFusionLook.Lit(Ice, 3f));
            LampA = Lamp(new Color(1f, 0.38f, 0.10f), 12f);
            LampB = Lamp(new Color(0.70f, 0.88f, 1f), 12f);
        }

        /// <summary>Half a ring of crystals that lean out of the ground, on the side of +X.</summary>
        private static Mesh Half(string name)
        {
            return MarkFusionLook.Cluster(name, 13, i =>
            {
                float a = Mathf.Deg2Rad * (-82f + 164f * i / 12f), r = i % 2 == 0 ? 1.25f : 0.75f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                return new MarkFusionLook.ShardSpec(d * r - Vector3.up * 0.06f, d * (i % 2 == 0 ? 1.5f : 0.8f) + Vector3.up, i % 2 == 0 ? 0.075f : 0.095f, 0.50f + 0.24f * Mathf.Sin(i * 2.4f));
            });
        }

        /// <inheritdoc/>
        protected override void Place(MarkFusionCast c)
        {
            Vector3 look = Game.Cam != null ? Game.Cam.FlatForward : c.Axis;
            T.rotation = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward);
            Vector3 heart = c.At - c.Feet;
            for (int i = 0; i < Spikes; i++)
            {
                // Eight on each side, fanned from low to high, every second one leaning toward or away from the camera.
                float side = i % 2 == 0 ? 1f : -1f, f = (i / 2 + 0.5f) / (Spikes / 2), a = Mathf.Deg2Rad * (Mathf.Lerp(-24f, 86f, f) + Random.Range(-5f, 5f));
                float deep = (i / 2 % 3 - 1) * 0.35f;
                Vector3 d = new Vector3(Mathf.Cos(a) * side, Mathf.Sin(a), deep).normalized;
                MarkFusionPart s = _spikes[i];
                s.At = heart + d * 0.18f;
                s.Way = d;
                s.Turn = Quaternion.FromToRotation(Vector3.up, d) * Quaternion.Euler(0f, Random.value * 360f, 0f);
                // Large enough to be the event, small enough that the enemy and the next sign stay in view.
                s.Height = Random.Range(0.74f, 1.0f) * (i / 2 % 2 == 0 ? 1.3f : 0.85f);
                s.Delay = Random.Range(5f, 9f);
                s.Spin = Random.Range(-160f, 160f);
            }
            for (int i = 0; i < Chips; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                MarkFusionPart s = _chips[i];
                s.At = heart;
                s.Way = new Vector3(side * Random.Range(1.5f, 8f), Random.Range(0.5f, 6.5f), Random.Range(-4f, 4f));
                s.Turn = Random.rotation;
                s.Height = Random.Range(0.14f, 0.38f);
                s.Spin = Random.Range(-700f, 700f);
            }
            for (int i = 0; i < Streaks; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, a = Mathf.Deg2Rad * (Mathf.Lerp(-18f, 78f, (i / 2 + 0.5f) / (Streaks / 2)) + Random.Range(-7f, 7f));
                _ways[i] = T.rotation * new Vector3(Mathf.Cos(a) * side, Mathf.Sin(a), Random.Range(-0.5f, 0.5f)).normalized;
                _far[i] = Random.Range(2.6f, 4.4f);
            }
            _coals.localPosition = _frost.localPosition = Vector3.zero;
            _coals.localRotation = Quaternion.identity;
            _frost.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _poolFire.localPosition = new Vector3(1.3f, 0.05f, 0f);
            _poolIce.localPosition = new Vector3(-1.3f, 0.05f, 0f);
            _haloFire.localPosition = heart + Vector3.right * 0.35f;
            _haloIce.localPosition = heart - Vector3.right * 0.35f;
            _ring.localPosition = Vector3.up * 0.08f;
        }

        /// <inheritdoc/>
        protected override void Draw(MarkFusionCast c)
        {
            float age = c.Age, grow = Pop(age / 0.08f), fly = Mathf.Max(0f, age - Leave), gone = Mathf.Clamp01((age - 0.28f) / 0.34f);
            for (int i = 0; i < Spikes; i++)
            {
                MarkFusionPart s = _spikes[i];
                bool on = !Calm || i % 4 < 2;
                s.Show(on);
                if (!on) continue;
                s.T.localPosition = s.At + s.Way * (s.Delay * fly) + Vector3.down * (4.5f * fly * fly);
                s.T.localRotation = Quaternion.AngleAxis(s.Spin * fly, Vector3.forward) * s.Turn;
                s.Grow(grow * (1f - gone * gone), 0.85f);
            }
            for (int i = 0; i < Chips; i++)
            {
                MarkFusionPart s = _chips[i];
                bool on = age > 0.03f && (!Calm || i < 6);
                s.Show(on);
                if (!on) continue;
                float t = age - 0.03f;
                s.T.localPosition = s.At + s.Way * t + Vector3.down * (4.9f * t * t);
                s.T.localRotation = s.Turn * Quaternion.Euler(s.Spin * t, 0f, s.Spin * 0.6f * t);
                s.Grow(1f - Mathf.Clamp01((t - 0.45f) / 0.4f), 1.3f);
            }
            Vector3 heart = c.At;
            for (int i = 0; i < Streaks; i++)
            {
                LineRenderer l = _streaks[i];
                float k = Mathf.Clamp01(age / 0.36f);
                l.enabled = k < 1f && (!Calm || i < 4);
                if (!l.enabled) continue;
                l.SetPosition(0, heart + _ways[i] * (_far[i] * Mathf.Clamp01(k * 1.5f - 0.35f)));
                l.SetPosition(1, heart + _ways[i] * (0.4f + _far[i] * Out(k)));
                l.widthMultiplier = (i % 4 == 0 ? 0.55f : 0.09f) * (1f - k * k);
                Fade(l, i % 2 == 0 ? Fire : Ice, 1.2f * (1f - k * k));
            }
            float ground = Pop((age - 0.02f) / 0.12f) * (1f - Mathf.Clamp01((age - 0.6f) / 0.3f));
            _coals.localScale = _frost.localScale = Vector3.one * (ground + 0.0005f);
            float glow = Out(age / 0.05f) * (1f - Mathf.Clamp01((age - 0.12f) / 0.5f));
            _poolFire.localScale = _poolIce.localScale = Vector3.one * (4.6f * glow + 0.001f);
            _haloFire.localScale = Vector3.one * (3.2f * glow + 0.001f);
            _haloIce.localScale = Vector3.one * (2.9f * glow + 0.001f);
            float wide = Mathf.Lerp(0.4f, 5.5f, Out(age / 0.45f));
            _ring.localScale = age < 0.45f ? new Vector3(wide, wide * (1f - age / 0.45f), wide) : Vector3.one * 0.0005f;
            Vector3 right = T.right;
            Shine(LampA, c.At + right * 1.1f + Vector3.up * 0.3f, 9f * glow);
            Shine(LampB, c.At - right * 1.1f + Vector3.up * 0.3f, 8f * glow);
        }
    }

    /// <summary>
    /// Storm and Glass: a chain of frost flowers. A crown of leaning ice blades snaps up around every enemy it reaches, one
    /// after the other, tied together by cyan arcs. When the statue phase ends the flower breaks, and a small crown of ice
    /// circles the enemy's chest for as long as critical hits are stronger on it.
    /// </summary>
    public sealed class FlashFreezeShape : MarkFusionShape
    {
        private const int Most = 4;
        // Ice is blue here: a pale ring this wide was a white circle painted over the ground.
        private static readonly Color Ice = new Color(0.30f, 0.66f, 1f), Cold = new Color(0.16f, 0.80f, 0.92f), Rim = new Color(0.08f, 0.34f, 0.85f);

        private readonly Transform[] _flower = new Transform[Most], _inner = new Transform[Most], _crown = new Transform[Most], _pool = new Transform[Most], _ring = new Transform[Most];
        private readonly LineRenderer[] _arc = new LineRenderer[Most], _pale = new LineRenderer[Most], _spark = new LineRenderer[Most * 2];
        private readonly Vector3[] _feet = new Vector3[Most];
        private readonly float[] _since = new float[Most];
        private Transform _halo;
        private float _next;

        /// <inheritdoc/>
        protected override void Make()
        {
            Material ice = LookPower.Shine("glass");
            Mesh flower = MarkFusionLook.Cluster("Frost flower", 11, i =>
            {
                float a = i * Mathf.PI * 2f / 11f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                return new MarkFusionLook.ShardSpec(d * 0.62f - Vector3.up * 0.08f, d * 1.25f + Vector3.up, 0.085f, 0.95f + 0.22f * Mathf.Sin(i * 2.7f));
            });
            Mesh inner = MarkFusionLook.Cluster("Frost flower heart", 9, i =>
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / 9f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                return new MarkFusionLook.ShardSpec(d * 0.44f - Vector3.up * 0.08f, d * 0.45f + Vector3.up, 0.075f, 0.80f + 0.30f * Mathf.Sin(i * 1.9f));
            });
            Mesh crown = MarkFusionLook.Cluster("Frost crown", 7, i =>
            {
                float a = i * Mathf.PI * 2f / 7f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                return new MarkFusionLook.ShardSpec(d * 0.50f, d * 0.5f + Vector3.up, 0.030f, 0.24f);
            });
            for (int i = 0; i < Most; i++)
            {
                _flower[i] = Piece("Flower", flower, ice);
                _inner[i] = Piece("Flower heart", inner, ice);
                _crown[i] = Piece("Crown", crown, ice);
                _pool[i] = Pool(new Color(0.14f, 0.44f, 0.80f, 0.42f));
                _ring[i] = Piece("Ring", MarkFusionLook.Ring, MarkFusionLook.Lit(Rim, 1.1f));
                _arc[i] = Line(Cold, 0.06f, 12, false);
                _pale[i] = Line(Ice, 0.42f, 10, true);
                _spark[i * 2] = Line(Cold, 0.03f, 7, false);
                _spark[i * 2 + 1] = Line(Ice, 0.03f, 7, false);
            }
            _halo = Halo(new Color(0.22f, 0.60f, 1f, 0.6f));
            LampA = Lamp(new Color(0.40f, 0.72f, 1f), 11f);
            LampB = Lamp(Cold, 11f);
        }

        /// <inheritdoc/>
        protected override void Place(MarkFusionCast c)
        {
            _next = 0f;
            for (int i = 0; i < Most; i++)
            {
                _since[i] = -1f;
                _flower[i].localScale = _inner[i].localScale = _crown[i].localScale = _pool[i].localScale = _ring[i].localScale = Vector3.one * 0.0005f;
            }
        }

        /// <inheritdoc/>
        protected override void Draw(MarkFusionCast c)
        {
            float age = c.Age, all = MarkFusionRules.Numbers(c.Kind).Seconds, still = MarkFusionRules.StatueSeconds;
            Vector3 lit = c.At;
            for (int i = 0; i < Most; i++)
            {
                bool there = i == 0 ? c.Phase > 0 : i - 1 < c.Reached && i - 1 < c.Others.Count;
                if (!there) continue;
                CharacterBase who = i == 0 ? c.Target : c.Others[i - 1];
                if (_since[i] < 0f)
                {
                    // The flower stays where it grew, even if the enemy is thrown away.
                    _since[i] = age;
                    _feet[i] = who != null ? who.transform.position : i == 0 ? c.Feet : c.Spots[i - 1] + Vector3.down;
                    _flower[i].position = _inner[i].position = _feet[i];
                    _flower[i].rotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
                    _inner[i].rotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
                    _pool[i].position = _feet[i] + Vector3.up * 0.05f;
                    _ring[i].position = _feet[i] + Vector3.up * 0.08f;
                }
                float t = age - _since[i], size = Size(who), grow = Pop(t / 0.11f), melt = Mathf.Clamp01((t - still) / 0.35f);
                float full = (grow - melt * melt) * size + 0.0005f;
                _flower[i].localScale = new Vector3(full * (1f + 0.35f * melt), full, full * (1f + 0.35f * melt));
                _inner[i].localScale = new Vector3(full, Pop((t - 0.04f) / 0.13f) * (1f - melt) * size + 0.0005f, full);
                _pool[i].localScale = Vector3.one * (3.6f * size * Out(t / 0.1f) * (1f - 0.999f * Mathf.Clamp01((t - still) / 0.8f)));
                float ring = Mathf.Lerp(0.4f, 2.6f * size, Out(t / 0.35f));
                _ring[i].localScale = t < 0.35f ? new Vector3(ring, ring * (1f - t / 0.35f), ring) : Vector3.one * 0.0005f;
                bool brittle = who != null && !who.IsDead && MarkFusionSystem.IsFrozen(who) && age < all;
                if (who != null) _crown[i].position = who.ChestPosition + Vector3.up * (0.05f + 0.03f * Mathf.Sin(age * 3f + i));
                _crown[i].rotation = Quaternion.Euler(0f, age * 90f + i * 40f, 0f);
                _crown[i].localScale = Vector3.one * (brittle ? size * Out((t - 0.2f) / 0.3f) + 0.0005f : 0.0005f);
                if (i > 0) lit = _feet[i] + Vector3.up;
            }
            float flash = 1f - Mathf.Clamp01((age - 0.15f) / 0.6f);
            _halo.position = c.At;
            _halo.localScale = Vector3.one * (3.4f * flash * Out(age / 0.05f) + 0.001f);
            Shine(LampA, c.At + Vector3.up * 0.5f, 7f * flash + 1.4f * (1f - Mathf.Clamp01((age - still) / 0.5f)));
            Shine(LampB, Vector3.Lerp(c.At, lit, 0.8f) + Vector3.up * 0.4f, 6f * flash);
            if (age < _next) return;
            _next = age + (Calm ? 0.13f : 0.05f);
            Vector3 from = c.Target != null ? c.Target.ChestPosition : c.At;
            for (int i = 0; i < Most; i++)
            {
                float t = _since[i] < 0f ? -1f : age - _since[i], a = t < 0f ? 0f : 1f - Mathf.Clamp01((t - 0.18f) / 0.35f);
                bool chain = i > 0 && a > 0.03f;
                _arc[i].enabled = _pale[i].enabled = chain;
                if (chain)
                {
                    Zap(_arc[i], from, c.Spots[i - 1], 0.26f, 0.5f);
                    Fade(_arc[i], Cold, a);
                    _pale[i].widthMultiplier = 0.42f * a + 0.01f;
                    Zap(_pale[i], from, c.Spots[i - 1], 0.05f, 0.5f);
                    Fade(_pale[i], Cold, 0.6f * a);
                }
                for (int k = 0; k < 2; k++)
                {
                    // Small sparks jump between the blades as long as the flower stands.
                    LineRenderer s = _spark[i * 2 + k];
                    s.enabled = !Calm && t > 0f && t < still && Random.value > 0.62f;
                    if (!s.enabled) continue;
                    float w = Random.value * Mathf.PI * 2f, v = w + Random.Range(0.6f, 1.4f);
                    Zap(s, _feet[i] + new Vector3(Mathf.Cos(w), 0.55f, Mathf.Sin(w)), _feet[i] + new Vector3(Mathf.Cos(v), 0.75f, Mathf.Sin(v)), 0.12f, 0.12f);
                    Fade(s, k == 0 ? Cold : Ice, 1f);
                }
            }
        }

        /// <summary>Bigger flowers for bigger bodies.</summary>
        internal static float Size(CharacterBase who)
        {
            return who == null ? 1f : Mathf.Clamp(0.75f + who.BodyRadius, 1f, 2.4f);
        }
    }
}
