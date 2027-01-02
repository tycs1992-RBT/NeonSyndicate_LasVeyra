using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// The thread of light between a Warden and his beast: a living line in the light of their family with a slow wave in
    /// it, and a bright knot in the middle that is the place to cut. Power (0..1) is how strong it holds. While Healing is
    /// true, green beads run along it from b to a. Cut(at) parts it with sparks, Mend() joins it again. Looks only.
    /// Made by HeartFx.Thread, ended by End().
    /// </summary>
    public sealed class HeartThread : MonoBehaviour
    {
        private const int Points = 22, Beads = 4;

        /// <summary>How strong the thread holds (0 a faint line, 1 full).</summary>
        public float Power = 1f;
        /// <summary>True while hits heal back: beads of light run along the thread.</summary>
        public bool Healing;
        /// <summary>True while the thread sweeps as an attack: it turns white and wide.</summary>
        public bool Sweeping;
        /// <summary>How high over each transform the thread is tied, metres (0 when a hand or a tail bone is given).</summary>
        public float LiftA = 1.2f, LiftB = 0.9f;

        private LineRenderer _core, _halo;
        private MeshRenderer _knot, _knotGlow;
        private readonly MeshRenderer[] _beads = new MeshRenderer[Beads];
        private readonly Vector3[] _p = new Vector3[Points];
        private Transform _a, _b;
        private WarFamily _f;
        private Vector3 _cutAt;
        private float _time, _cut, _mend, _ending, _white;
        private bool _live, _isCut;

        /// <summary>True while the thread is parted.</summary>
        public bool IsCut { get { return _isCut; } }

        /// <summary>Where the knot is right now (the place to cut).</summary>
        public Vector3 Knot { get; private set; }

        internal void Begin(Transform a, Transform b, WarFamily f)
        {
            if (_core == null)
            {
                Transform t = transform;
                _halo = HeartFx.NewLine(t, "Halo", Points, R.ThreadWide);
                _core = HeartFx.NewLine(t, "Core", Points, R.ThreadThin);
                _knotGlow = BattleFx.Part("Knot glow", t, HeartShapes.Glow(), HeartFx.Soft);
                _knot = BattleFx.Part("Knot", t, S.Crown(), BigMats.Lit(f));
                for (int i = 0; i < Beads; i++) _beads[i] = BattleFx.Part("Bead " + i, t, S.Globe(), HeartFx.FarLine);
                _core.sharedMaterial = _halo.sharedMaterial = _knotGlow.sharedMaterial = HeartFx.FarLine;
            }
            _a = a;
            _b = b;
            _f = f;
            _knot.sharedMaterial = BigMats.Lit(f);
            Power = 1f;
            Healing = false;
            Sweeping = false;
            LiftA = 1.2f;
            LiftB = 0.9f;
            _time = 0f;
            _cut = -1f;
            _mend = 0f;
            _ending = -1f;
            _white = 0f;
            _isCut = false;
            _live = true;
            Draw();
        }

        /// <summary>The thread parts at this point: a white flash, sparks both ways, both halves fly back to their ends.</summary>
        public void Cut(Vector3 at)
        {
            if (!_live || _isCut) return;
            _isCut = true;
            _cut = 0f;
            _cutAt = at;
            try
            {
                K.Owner = HeartFx.Mine;
                Vector3 way = _a != null && _b != null ? (_b.position - _a.position).normalized : Vector3.right;
                K.Add(HeartShapes.Glow(), HeartFx.Soft, 0f, K.Stay, at, at, 0.05f, 0.04f, 0.25f, K.Swell, Vector3.one * 2.4f, Quaternion.identity, HeartFx.A(Color.white, 1f));
                K.From(Vector3.one * 0.5f);
                K.At(0f, K.CueRing, _f, at, way, 3f, 1);
                K.At(0f, K.CueShards, _f, at, way * 9f, 0.13f, BattleFx.Calm ? 5 : 10);
                K.At(0f, K.CueShards, _f, at, -way * 9f, 0.13f, BattleFx.Calm ? 5 : 10);
                K.At(0f, K.CueShards, WarFamily.Glass, at, Vector3.up * 7f, 0.08f, 6);
                K.At(0f, K.CueGlint, _f, at, Vector3.zero, 20f, 8);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: thread cut failed: " + e.Message); }
        }

        /// <summary>The thread grows together again from both ends in 0.4 s.</summary>
        public void Mend()
        {
            if (!_live || !_isCut) return;
            _isCut = false;
            _cut = -1f;
            _mend = 0.4f;
        }

        /// <summary>Takes the thread away in a third of a second and frees it.</summary>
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
            if (_cut >= 0f) _cut += dt;
            if (_mend > 0f) _mend = Mathf.Max(0f, _mend - dt);
            _white = Mathf.MoveTowards(_white, Sweeping ? 1f : 0f, dt * 6f);
            if ((_a == null || _b == null) && _ending < 0f) _ending = 0f;
            if (_ending >= 0f)
            {
                _ending += dt;
                if (_ending >= 0.33f)
                {
                    _live = false;
                    _a = null;
                    _b = null;
                    HeartFx.Give(this);
                    return;
                }
            }
            Draw();
        }

        private void Draw()
        {
            if (_a == null || _b == null) return;
            Vector3 a = _a.position + Vector3.up * LiftA, b = _b.position + Vector3.up * LiftB, way = b - a;
            float len = way.magnitude;
            if (len < 0.05f) len = 0.05f;
            Vector3 dir = way / len, side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            side.Normalize();
            float power = Mathf.Clamp01(Power), fade = _ending >= 0f ? 1f - _ending / 0.33f : 1f;
            // How much of each half is there: all, or what is left while it flies back, or what has grown again.
            float have = 1f;
            if (_isCut) have = Mathf.Clamp01(1f - _cut / 0.35f);
            else if (_mend > 0f) have = 1f - _mend / 0.4f;
            float cutS = _isCut || _mend > 0f ? Mathf.Clamp(Vector3.Dot(_cutAt - a, dir) / len, 0.1f, 0.9f) : 0.5f;
            float sag = Mathf.Min(0.6f, len * 0.03f) * (1f - 0.8f * _white), wave = 0.05f + 0.10f * power;
            int half = Points / 2;
            for (int i = 0; i < Points; i++)
            {
                // The first half of the points runs from a toward the cut, the second from the cut toward b.
                float s;
                if (i < half) s = cutS * have * (i / (float)(half - 1));
                else s = 1f - (1f - cutS) * have * ((Points - 1 - i) / (float)(half - 1));
                if (have >= 0.999f) s = i / (float)(Points - 1);
                float bell = Mathf.Sin(Mathf.PI * s);
                Vector3 p = a + way * s - Vector3.up * (sag * bell);
                p += side * (Mathf.Sin(_time * 3.1f + s * 9f) * wave * bell) + Vector3.up * (Mathf.Sin(_time * 4.3f + s * 13f) * wave * 0.6f * bell);
                _p[i] = p;
            }
            _core.SetPositions(_p);
            _halo.SetPositions(_p);
            Color tint = Color.Lerp(BattleFx.Tint(_f), Color.white, _white * 0.8f), hot = Color.Lerp(BattleFx.Hot(_f), Color.white, _white);
            float glow = (0.35f + 0.65f * power) * fade * (have > 0.02f ? 1f : 0f);
            float breath = 0.8f + 0.2f * Mathf.Sin(_time * 5f);
            _core.startColor = _core.endColor = HeartFx.A(hot, glow);
            _halo.startColor = _halo.endColor = HeartFx.A(tint, glow * 0.5f * breath);
            _core.widthMultiplier = Mathf.Lerp(R.ThreadThin, R.ThreadThin * 2.2f, power) * (1f + _white);
            _halo.widthMultiplier = Mathf.Lerp(R.ThreadThin * 2f, R.ThreadWide, power) * (1f + 1.5f * _white);
            // The knot: a small crown of crystal in a ball of light, turning, brighter the stronger the thread holds.
            Vector3 mid = a + way * 0.5f - Vector3.up * sag;
            Knot = mid;
            bool whole = have >= 0.999f && fade > 0.01f;
            float k = R.KnotSize * (0.8f + 0.25f * power) * (1f + 0.12f * Mathf.Sin(_time * 8f));
            _knot.enabled = _knotGlow.enabled = whole;
            _knot.transform.SetPositionAndRotation(mid, Quaternion.Euler(_time * 70f, _time * 160f, 0f));
            _knot.transform.localScale = new Vector3(k, k, k);
            _knotGlow.transform.position = mid;
            _knotGlow.transform.localScale = new Vector3(k * 1.5f, k * 1.5f, k * 1.5f);
            HeartFx.Paint(_knotGlow, HeartFx.A(hot, 0.22f * fade * breath));
            // Beads that carry the healing back.
            for (int i = 0; i < Beads; i++)
            {
                bool on = Healing && whole;
                _beads[i].enabled = on;
                if (!on) continue;
                float s = 1f - Mathf.Repeat(_time * 0.7f + i / (float)Beads, 1f), bell = Mathf.Sin(Mathf.PI * s);
                Vector3 p = a + way * s - Vector3.up * (sag * bell);
                float size = 0.09f + 0.06f * bell;
                _beads[i].transform.position = p;
                _beads[i].transform.localScale = new Vector3(size, size, size);
                HeartFx.Paint(_beads[i], HeartFx.A(R.HealGreen, 0.95f * fade * Mathf.Clamp01(bell * 4f)));
            }
        }
    }
}
