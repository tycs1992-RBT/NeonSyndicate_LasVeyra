using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The light of the ring: the mood of the inlay and the gates, the curtain during a bout and the burst an opponent
    /// steps out of. Update only runs while something is changing, and then it only sets a few colours.
    /// </summary>
    public sealed partial class RingPlace
    {
        private static readonly Color SealLight = new Color(1f, 0.84f, 0.52f), LostLight = new Color(0.62f, 0.05f, 0.03f), WonLight = new Color(1f, 0.90f, 0.62f);
        private const float WaveTime = 2.6f;

        private readonly Color[] _inlayNow = new Color[5], _inlayTo = new Color[5];
        private float _floorShare = 1f;
        private readonly float[] _gateNow = new float[4], _gateTo = new float[4], _flare = new float[4];
        private RingMood _mood = RingMood.Quiet;
        private WarFamily _family;
        private float _markNow = 1f, _markTo = 1f, _wave = -1f, _curtainNow, _curtainTo;
        private bool _lit, _resting;
        private float _sweep = -1f, _paleShown = 1f, _paleCheck;
        private const float SweepSpread = 1.4f, SweepRise = 0.7f;

        /// <summary>The mood the ring is in.</summary>
        public RingMood Mood { get { return _mood; } }

        /// <summary>
        /// Sets the light of the floor and the gates. Quiet: a low glow in all four families. Ready: brighter. Bout: the
        /// quarter and the gate of the opponents' family shine, the others dim. Won: a wave of gold runs round the floor.
        /// Lost: everything sinks to a dim red.
        /// </summary>
        public void SetMood(RingMood mood, WarFamily family)
        {
            _mood = mood;
            _family = family;
            int f = (int)family & 3;
            for (int i = 0; i < 4; i++)
            {
                Color c = BattleFx.Tint((WarFamily)i);
                int gate = RingLayout.GateOfFamily(i);
                float power, heart;
                switch (mood)
                {
                    case RingMood.Ready: power = 1.0f; heart = 1.3f; break;
                    case RingMood.Bout: power = i == f ? 1.2f : 0.12f; heart = i == f ? 1.9f : 0.7f; break;
                    case RingMood.Won: power = 1.35f; heart = 1.6f; break;
                    case RingMood.Lost: c = LostLight; power = 0.35f; heart = 0.45f; break;
                    default: power = 0.55f; heart = 1f; break;
                }
                _inlayTo[i] = c.linear * power;
                _gateTo[gate] = heart;
            }
            _inlayTo[4] = mood == RingMood.Lost ? LostLight.linear * 0.3f
                : mood == RingMood.Bout ? Color.Lerp(SealLight, BattleFx.Tint(family), 0.6f).linear * 0.45f
                : mood == RingMood.Won ? WonLight.linear * 2.4f
                : SealLight.linear * (mood == RingMood.Ready ? 1.2f : 0.55f);
            _markTo = mood == RingMood.Won ? 2.2f : mood == RingMood.Lost ? 0.4f : mood == RingMood.Quiet ? 1f : 1.3f;
            _wave = mood == RingMood.Won ? 0f : -1f;
            if (!_lit)
            {
                // The first time there is nothing to fade from.
                _lit = true;
                for (int i = 0; i < 5; i++) _inlayNow[i] = _inlayTo[i];
                for (int i = 0; i < 4; i++) _gateNow[i] = _gateTo[i];
                _markNow = _markTo;
                Show();
            }
            enabled = true;
            _resting = false;
        }

        /// <summary>Raises or lowers the low curtain of light around the floor (1.2 m, look only, never solid).</summary>
        public void Curtain(bool up, WarFamily family)
        {
            if (_curtain == null) return;
            if (up)
            {
                Color c = BattleFx.Tint(family);
                float k = BattleFx.Calm ? 0.28f : 0.5f;
                Tint(_curtainMat, new Color(c.r * k, c.g * k, c.b * k, 1f));
                if (!_curtain.gameObject.activeSelf) _curtain.gameObject.SetActive(true);
            }
            _curtainTo = up ? 1f : 0f;
            enabled = true;
            _resting = false;
        }

        /// <summary>
        /// An opponent steps out of crystal light at a point: a ring and a burst of shards and sparks in the family's
        /// colour, the nearest gate flares for a good half second, and the family's sound plays.
        /// </summary>
        public void StepOut(Vector3 at, WarFamily family)
        {
            try
            {
                bool calm = BattleFx.Calm;
                Vector3 normal;
                Vector3 g = BattleFx.Ground(at, out normal);
                BattleFx.Ring(family, g + Vector3.up * 0.06f, Vector3.up, family == WarFamily.Void ? 1.9f : 0.25f, family == WarFamily.Void ? 0.25f : calm ? 1.3f : 1.9f, 0.22f, 0.6f, true);
                BattleFx.Shards(family, g + Vector3.up * 0.9f, Vector3.up, 4.2f, 0.75f, 0.11f, 0.7f, calm ? 6 : 14);
                BattleFx.Motes(family, g + Vector3.up * 1.0f, Vector3.up, 2.2f, 0.9f, 0.05f, 0.8f, calm ? 8 : 20);
                BattleFx.Glint(g + Vector3.up * 1.2f, family, 2.6f, 6f, 0.6f);
                BattleSounds.Play(BattleSounds.Clip.WardUp, family, g, 0.8f, 1.08f);
                _flare[RingLayout.NearestGate(at - transform.position)] = calm ? 0.4f : 1f;
                enabled = true;
            _resting = false;
            }
            catch (Exception e) { Log.Exception("Proving Ring step out", e); }
        }

        /// <summary>
        /// The floor lights up from the keeper's side: the inlay and the gates come on one after the other, the nearest
        /// first, over about two seconds. For the arrival at the first bout. Look only.
        /// </summary>
        public void LightFromKeeper()
        {
            _sweep = 0f;
            enabled = true;
            _resting = false;
        }

        /// <summary>How far the light of the arrival has come for a thing at this place of the ring (1 when no arrival runs).</summary>
        private float Swept(Vector3 local)
        {
            if (_sweep < 0f) return 1f;
            Vector3 k = RingLayout.Keeper;
            float far = Mathf.Clamp01(new Vector2(local.x - k.x, local.z - k.z).magnitude / (RingLayout.GateRadius * 2.2f));
            return Mathf.SmoothStep(0f, 1f, (_sweep - far * SweepSpread) / SweepRise);
        }

        /// <summary>The share of light pale crystal keeps right now (all by day, half at night).</summary>
        private static float Pale()
        {
            return RingRules.PaleLight(Game.Atmo != null ? Game.Atmo.NightFactor : 0f);
        }

        private static void Tint(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        private static float Near(float now, float to, float step) { return Mathf.MoveTowards(now, to, step); }

        private void Update()
        {
            if (_resting)
            {
                // Nothing moves: only the night is watched, so the pale crystal dims with the dusk.
                _paleCheck -= Time.deltaTime;
                if (_paleCheck > 0f) return;
                _paleCheck = 2f;
                if (Mathf.Abs(Pale() - _paleShown) > 0.02f) Show();
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f), step = dt * 2.2f;
            bool busy = false;
            if (_sweep >= 0f)
            {
                _sweep += dt;
                if (_sweep > SweepSpread + SweepRise) _sweep = -1f;
                busy = true;
            }
            for (int i = 0; i < 5; i++)
            {
                Color to = _inlayTo[i], now = _inlayNow[i];
                now = new Color(Near(now.r, to.r, step * 2f), Near(now.g, to.g, step * 2f), Near(now.b, to.b, step * 2f), 1f);
                if (now.r != to.r || now.g != to.g || now.b != to.b) busy = true;
                _inlayNow[i] = now;
            }
            for (int i = 0; i < 4; i++)
            {
                _gateNow[i] = Near(_gateNow[i], _gateTo[i], step);
                _flare[i] = Mathf.Max(0f, _flare[i] - dt / 0.6f);
                if (_gateNow[i] != _gateTo[i] || _flare[i] > 0f) busy = true;
            }
            _markNow = Near(_markNow, _markTo, step);
            if (_markNow != _markTo) busy = true;
            if (_wave >= 0f)
            {
                _wave += dt;
                if (_wave > WaveTime) _wave = -1f;
                busy = true;
            }
            if (_curtain != null && _curtainNow != _curtainTo)
            {
                _curtainNow = Near(_curtainNow, _curtainTo, dt / 0.4f);
                _curtain.localScale = new Vector3(1f, Mathf.Max(0.01f, 1.2f * _curtainNow), 1f);
                if (_curtainNow <= 0f && _curtainTo <= 0f) _curtain.gameObject.SetActive(false);
                busy = true;
            }
            Show();
            _resting = !busy;
        }

        /// <summary>Writes the colours of the moment into the few materials and lights of the ring.</summary>
        private void Show()
        {
            bool calm = BattleFx.Calm;
            // Pale crystal (the landmark and the glass gate) burns out to white in the dark: it keeps its colour and
            // about half its light at night. The hot core is what bleaches it, so that sinks faster.
            float pale = Pale(), core = pale * pale;
            _paleShown = pale;
            int glassGate = RingLayout.GateOfFamily((int)WarFamily.Glass);
            // While a bout runs the inlaid lines step back: the fighters are the brightest thing on the floor.
            _floorShare = Mathf.MoveTowards(_floorShare, RingSystem.BoutRunning ? 0.45f : 1f, Time.deltaTime * 0.8f);
            for (int i = 0; i < 5; i++)
            {
                Color c = _inlayNow[i] * (i < 4 ? Swept(RingLayout.Gate(RingLayout.GateOfFamily(i)) * 0.5f) : Swept(Vector3.zero)) * _floorShare;
                if (_wave >= 0f)
                {
                    // The wave runs once round the four quarters and ends in the seal.
                    float t = _wave - (i < 4 ? RingLayout.GateOfFamily(i) * 0.3f : 1.2f), p = t > 0f && t < 1.2f ? Mathf.Sin(t / 1.2f * Mathf.PI) : 0f;
                    c = Color.Lerp(c, WonLight.linear * (calm ? 1.8f : 3.2f), p * p);
                }
                if (_inlay[i] != null && _inlay[i].HasProperty("_EmissionColor")) _inlay[i].SetColor("_EmissionColor", c);
            }
            for (int g = 0; g < 4; g++)
            {
                float k = (_gateNow[g] + _flare[g] * 1.8f) * Swept(RingLayout.Gate(g));
                float dim = g == glassGate ? pale : 1f, dimCore = g == glassGate ? core : 1f;
                Material m = _gate[g];
                if (m != null)
                {
                    if (m.HasProperty("_HeartColor"))
                    {
                        Color heart = _gateHeart[g] * (k * dim), hot = _gateHot[g] * (k * dimCore);
                        heart.a = 1f;
                        m.SetColor("_HeartColor", heart);
                        m.SetColor("_HotColor", hot);
                    }
                    else if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", _gateHeart[g].linear * (0.7f * k * dim));
                }
                if (_lamp[g] != null) _lamp[g].intensity = 1.2f * k * dim;
            }
            if (_mark != null && _mark.HasProperty("_HeartColor"))
            {
                // The landmark never goes over its Ready light in the core, so a win makes it glow, not bleach.
                float night = Game.Atmo != null ? Game.Atmo.NightFactor : 0f;
                float glow = _markNow * RingRules.MarkHeart(night), hotGlow = Mathf.Min(_markNow, 1.3f) * RingRules.MarkHot(night);
                Color heart = _markHeart * glow;
                heart.a = 1f;
                _mark.SetColor("_HeartColor", heart);
                _mark.SetColor("_HotColor", _markHot * hotGlow);
            }
        }
    }
}
