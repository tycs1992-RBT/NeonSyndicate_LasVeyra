using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// The ward round the shard: a dome of three thin petals of pale glass light, nearly clear, with bright seams where they
    /// meet and a knot of gold light on each seal. A broken seal leaves its petal dim and flickering. Open(): the three
    /// petals fall outward like a flower and break on the ground. Looks only. Made by HeartFx.Dome, ended by End().
    /// </summary>
    public sealed class HeartDome : MonoBehaviour
    {
        private static readonly Color Glass = new Color(0.78f, 0.93f, 1f), Knot = new Color(1f, 0.78f, 0.43f);

        private readonly Transform[] _hinge = new Transform[3];
        private readonly MeshRenderer[] _petal = new MeshRenderer[3], _seal = new MeshRenderer[3], _sealRing = new MeshRenderer[3];
        private readonly bool[] _whole = new bool[3];
        private readonly float[] _hurt = new float[3];
        private Vector3 _centre;
        private float _radius, _facing, _time, _struck, _open, _ending;
        private bool _live, _landed;

        /// <summary>True once Open was called.</summary>
        public bool Opened { get { return _open >= 0f; } }

        /// <summary>The direction of seal i in the world: the battle puts its seals by the same rule, turned with the field.</summary>
        private float Angle(int i) { return _facing + HeartfallRules.SealAngle(i); }

        /// <summary>Where seal i (0 to 2) sits on the skin of the dome.</summary>
        public Vector3 SealPoint(int i)
        {
            i = Mathf.Clamp(i, 0, 2);
            float h = Mathf.Min(HeartfallRules.SealHeight(i) * _radius / 30f, _radius * 0.95f), flat = Mathf.Sqrt(Mathf.Max(0f, _radius * _radius - h * h));
            return _centre + HeartFx.Ring(Angle(i) * Mathf.Deg2Rad) * flat + Vector3.up * h;
        }

        internal void Begin(Vector3 centre, float radius, float facing)
        {
            if (_hinge[0] == null)
            {
                for (int i = 0; i < 3; i++)
                {
                    GameObject go = new GameObject("Hinge " + i);
                    go.transform.SetParent(transform, false);
                    _hinge[i] = go.transform;
                    _petal[i] = BattleFx.Part("Petal", _hinge[i], HeartShapes.Petal(), HeartFx.Line);
                    _seal[i] = BattleFx.Part("Seal " + i, transform, HeartShapes.Glow(), HeartFx.Soft);
                    _sealRing[i] = BattleFx.Part("Seal ring " + i, transform, BondFxShapes.Hoop(), HeartFx.Line);
                }
            }
            _centre = centre;
            _radius = radius;
            _facing = facing;
            transform.SetPositionAndRotation(centre, Quaternion.identity);
            _time = 0f;
            _struck = 0f;
            _open = -1f;
            _ending = -1f;
            _landed = false;
            _live = true;
            for (int i = 0; i < 3; i++)
            {
                _whole[i] = true;
                _hurt[i] = 0f;
                Vector3 dir = HeartFx.Ring(Angle(i) * Mathf.Deg2Rad);
                // The hinge of a petal lies on the ground at the middle of its foot; the petal hangs back from it.
                _hinge[i].localPosition = dir * radius;
                _hinge[i].localRotation = Quaternion.Euler(0f, Angle(i), 0f);
                _petal[i].transform.localPosition = new Vector3(0f, 0f, -radius);
                _petal[i].transform.localRotation = Quaternion.identity;
                _petal[i].transform.localScale = new Vector3(radius, radius, radius);
                _petal[i].enabled = true;
                // A faint glow round the real seal, which stands a little before the skin.
                Vector3 at = SealPoint(i);
                at += (at - _centre).normalized * 1.2f;
                _seal[i].transform.position = at;
                _sealRing[i].transform.SetPositionAndRotation(at, K.Along(at - _centre));
                _seal[i].enabled = _sealRing[i].enabled = true;
            }
            // It closes: a hem of light runs round its foot.
            try
            {
                K.Owner = HeartFx.Mine;
                K.Add(S.Teeth(), HeartFx.Line, 0f, K.Stay, centre + Vector3.up * 0.1f, centre + Vector3.up * 0.1f, 0.5f, 0.2f, 0.6f, K.Fade, new Vector3(radius, 1f, radius), Quaternion.identity, HeartFx.A(Glass, 0.9f));
                K.From(new Vector3(radius * 0.8f, 1f, radius * 0.8f));
            }
            catch (System.Exception) { }
            Draw();
        }

        /// <summary>Seal i (0 to 2) is whole or broken. Breaking it bursts its knot and leaves its petal dim and flickering.</summary>
        public void Seam(int i, bool whole)
        {
            if (!_live || i < 0 || i > 2 || _whole[i] == whole) return;
            _whole[i] = whole;
            if (whole) return;
            _hurt[i] = 1f;
            try
            {
                K.Owner = HeartFx.Mine;
                Vector3 at = SealPoint(i), outward = (at - _centre).normalized;
                K.Add(HeartShapes.Glow(), HeartFx.Soft, 0f, K.Stay, at, at, 0.05f, 0.05f, 0.3f, K.Swell, Vector3.one * (R.SealSize * 1.5f), Quaternion.identity, HeartFx.A(Color.white, 1f));
                K.From(Vector3.one * R.SealSize);
                K.At(0f, K.CueRing, WarFamily.Glass, at, outward, 5f, 1);
                K.At(0f, K.CueShards, WarFamily.Ember, at, outward * 10f, 0.22f, BattleFx.Calm ? 6 : 12);
                K.At(0.03f, K.CueShards, WarFamily.Glass, at, (outward + Vector3.up).normalized * 7f, 0.16f, 8);
                K.At(0f, K.CueGlint, WarFamily.Ember, at + outward, Vector3.zero, 24f, 8);
                // Cracks of light run from the broken seal down the seam to the ground.
                Vector3 foot = _centre + HeartFx.Flat(outward) * _radius;
                HeartFx.Ray(0.05f, at, foot - at, (foot - at).magnitude, 0.5f, 0.25f, 0.2f, 0.6f, HeartFx.A(Knot, 0.8f), HeartFx.A(Color.white, 0.9f), 0.5f);
                HeartFx.Shake(0.3f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: seal failed: " + e.Message); }
        }

        /// <summary>Something hit the skin here: a ring runs over it, a few splinters of light, the whole dome brightens a moment.</summary>
        public void Struck(Vector3 point)
        {
            if (!_live) return;
            _struck = 1f;
            try
            {
                K.Owner = HeartFx.Mine;
                Vector3 outward = point - _centre;
                outward = outward.sqrMagnitude < 0.01f ? Vector3.up : outward.normalized;
                Vector3 at = _centre + outward * _radius;
                K.At(0f, K.CueRing, WarFamily.Glass, at, outward, 3.2f, 0);
                K.At(0.08f, K.CueRing, WarFamily.Glass, at, outward, 5.5f, 0);
                K.At(0f, K.CueShards, WarFamily.Glass, at, outward * 6f, 0.10f, 4);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: dome hit failed: " + e.Message); }
        }

        /// <summary>The dome throws a lance: a thin line for warn seconds, then the lance of light.</summary>
        public void Lance(Vector3 from, Vector3 to, float warn)
        {
            if (!_live) return;
            _struck = Mathf.Max(_struck, 0.6f);
            HeartFx.Lance(from, to, warn, 1.2f);
        }

        /// <summary>The ward splits: the three petals fall outward (about 1.6 s) and break on the ground.</summary>
        public void Open()
        {
            if (!_live || _open >= 0f) return;
            _open = 0f;
            try
            {
                K.Owner = HeartFx.Mine;
                Vector3 top = _centre + Vector3.up * _radius;
                K.Add(HeartShapes.Glow(), HeartFx.Soft, 0f, K.Stay, top, top, 0.08f, 0.05f, 0.4f, K.Swell, Vector3.one * (_radius * 0.16f), Quaternion.identity, HeartFx.A(Color.white, 0.9f));
                K.From(Vector3.one * 1f);
                K.At(0f, K.CueShards, WarFamily.Glass, top, Vector3.down * 5f, 0.3f, 10);
                K.At(0f, K.CueGlint, WarFamily.Glass, top, Vector3.zero, 60f, 9);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: dome open failed: " + e.Message); }
        }

        /// <summary>The ward fades in half a second and the object goes back to its pool.</summary>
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
            _struck = Mathf.MoveTowards(_struck, 0f, dt * 2.5f);
            for (int i = 0; i < 3; i++) _hurt[i] = Mathf.MoveTowards(_hurt[i], 0f, dt * 1.2f);
            if (_open >= 0f)
            {
                _open += dt;
                if (!_landed && _open >= R.PetalFall) Land();
                if (_open >= R.PetalFall + 0.6f && _ending < 0f) _ending = 0.5f;
            }
            if (_ending >= 0f)
            {
                _ending += dt;
                if (_ending >= 0.5f)
                {
                    _live = false;
                    HeartFx.Give(this);
                    return;
                }
            }
            Draw();
        }

        /// <summary>The petals hit the ground: each breaks along its length into dust and splinters.</summary>
        private void Land()
        {
            _landed = true;
            try
            {
                K.Owner = HeartFx.Mine;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 dir = HeartFx.Ring(Angle(i) * Mathf.Deg2Rad), side = Vector3.Cross(Vector3.up, dir);
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 p = K.G(_centre + dir * (_radius * (1.5f + 0.45f * k)) + side * ((k - 1) * _radius * 0.35f));
                        K.At(0.04f * k, K.CueShards, WarFamily.Glass, p + Vector3.up * 0.4f, (Vector3.up + dir * 0.5f).normalized * 9f, 0.28f, BattleFx.Calm ? 4 : 8);
                        PetUnleashFx.Cracks(WarFamily.Glass, p, _radius * 0.25f, 0.04f * k, 0.15f, 1.0f, 0.7f);
                    }
                    Vector3 mid = K.G(_centre + dir * (_radius * 1.9f));
                    HeartFx.DustRing(mid, _radius * 0.1f, _radius * 0.55f, 2.5f, 0f, 0.5f, HeartFx.A(Glass, 0.6f), 0.6f);
                }
                K.At(0f, K.CueGlint, WarFamily.Glass, _centre + Vector3.up * 3f, Vector3.zero, _radius * 2.5f, 8);
                HeartFx.Shake(0.6f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: petals failed: " + e.Message); }
        }

        private void Draw()
        {
            float fade = _ending >= 0f ? Mathf.Clamp01(1f - _ending / 0.5f) : 1f;
            float fall = _open >= 0f ? Mathf.Clamp01(_open / R.PetalFall) : 0f;
            for (int i = 0; i < 3; i++)
            {
                // The petals do not fall together: each starts a little later than the one before.
                float u = _open >= 0f ? Mathf.Clamp01((_open - 0.12f * i) / (R.PetalFall - 0.24f)) : 0f;
                _hinge[i].localRotation = Quaternion.Euler(0f, Angle(i), 0f) * Quaternion.Euler(R.PetalAngle(u), 0f, 0f);
                float breath = 0.88f + 0.12f * Mathf.Sin(_time * 0.9f + i * 2.1f);
                float broken = _whole[i] ? 1f : 0.45f + 0.25f * Mathf.Sin(_time * 23f + i) * Mathf.Sin(_time * 7.3f);
                float alpha = R.DomeAlpha * breath * broken * fade * (_landed ? 0f : 1f) + (0.5f * _struck + 0.6f * _hurt[i]) * (1f - fall);
                HeartFx.Paint(_petal[i], HeartFx.A(Color.Lerp(Glass, Color.white, _struck + _hurt[i]), alpha * (1f - 0.78f * Mathf.Sqrt(fall))));
                _petal[i].enabled = !_landed && fade > 0.01f;
                bool show = _whole[i] && _open < 0f && fade > 0.01f;
                _seal[i].enabled = _sealRing[i].enabled = show;
                if (!show) continue;
                float s = R.SealSize * (0.85f + 0.15f * Mathf.Sin(_time * 3.3f + i));
                _seal[i].transform.localScale = new Vector3(s, s, s);
                HeartFx.Paint(_seal[i], HeartFx.A(Color.Lerp(Knot, Color.white, 0.35f), 0.16f * fade));
                Vector3 at = _seal[i].transform.position;
                _sealRing[i].transform.rotation = K.Along(at - _centre) * Quaternion.Euler(0f, _time * 50f, 0f);
                float r = R.SealSize * 1.25f;
                _sealRing[i].transform.localScale = new Vector3(r, r, r);
                HeartFx.Paint(_sealRing[i], HeartFx.A(Knot, 0.8f * fade));
            }
        }
    }
}
