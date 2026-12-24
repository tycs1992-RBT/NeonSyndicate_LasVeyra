using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Crystal plates floating around a body: a shield anyone can see. The caller keeps it to tell how much is left, where
    /// it was hit and when it breaks; after Break or Remove every call does nothing.
    /// </summary>
    public sealed class WardLook
    {
        internal BattleFx.WardBody Body;

        /// <summary>How much of the ward is left, 0 to 1: fewer plates as it falls, and the last one of them cracked.</summary>
        public void Set(float share) { if (Body != null) Body.Set(share); }

        /// <summary>The ward was hit at this point: the nearest plate flashes and is pushed in.</summary>
        public void Hit(Vector3 at) { if (Body != null) Body.Hit(at); }

        /// <summary>The ward bursts: every plate left breaks into pieces.</summary>
        public void Break() { if (Body != null) Body.Burst(); }

        /// <summary>Takes the ward away quietly.</summary>
        public void Remove() { if (Body != null) Body.Free(); }
    }

    public static partial class BattleFx
    {
        internal const int Plates = 6;
        private const int WardCap = 14;

        private static readonly List<WardBody> _wards = new List<WardBody>();

        private static void ResetWards() { _wards.Clear(); }

        /// <summary>Crystal plates of a family floating around a body. It follows the body by itself and starts whole.</summary>
        public static WardLook Ward(CharacterBase who, WarFamily f)
        {
            WardLook look = new WardLook();
            if (who == null || Root == null) return look;
            WardBody body = null;
            for (int i = 0; i < _wards.Count && body == null; i++) if (_wards[i].Owner == null && _wards[i].Root != null) body = _wards[i];
            if (body == null)
            {
                if (_wards.Count >= WardCap) return look;
                body = new WardBody();
                _wards.Add(body);
            }
            body.Begin(look, who, f);
            return look;
        }

        private static void StepWards(float dt)
        {
            for (int i = 0; i < _wards.Count; i++) if (_wards[i].Owner != null) _wards[i].Step(dt);
        }

        private static void Flat(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 m = Vector3.Cross(b - a, c - a).normalized;
            bool turned = Vector3.Dot(m, (a + b + c) / 3f - inside) < 0f;
            int o = p.Count;
            p.Add(a); p.Add(turned ? c : b); p.Add(turned ? b : c);
            for (int i = 0; i < 3; i++) { n.Add(turned ? -m : m); t.Add(o + i); }
        }

        /// <summary>
        /// One plate of a ward, one unit tall, facing along z: a cut slab whose outline is the sign of its family (a jagged
        /// flame, a forked rod, a heavy block, a smooth petal).
        /// </summary>
        internal static Mesh PlateMesh(WarFamily f)
        {
            return Kept("plate " + f, () =>
            {
                Vector2[] o;
                float thick, bulge;
                switch (f)
                {
                    case WarFamily.Ember:
                        o = new[] { new Vector2(0f, 0.50f), new Vector2(-0.11f, 0.26f), new Vector2(-0.25f, 0.42f), new Vector2(-0.29f, 0.04f), new Vector2(-0.19f, -0.30f), new Vector2(0f, -0.50f), new Vector2(0.19f, -0.30f), new Vector2(0.29f, 0.04f), new Vector2(0.25f, 0.42f), new Vector2(0.11f, 0.26f) };
                        thick = 0.05f; bulge = 0.06f;
                        break;
                    case WarFamily.Storm:
                        o = new[] { new Vector2(0f, 0.30f), new Vector2(-0.10f, 0.50f), new Vector2(-0.19f, 0.18f), new Vector2(-0.15f, -0.26f), new Vector2(-0.06f, -0.50f), new Vector2(0f, -0.34f), new Vector2(0.06f, -0.50f), new Vector2(0.15f, -0.26f), new Vector2(0.19f, 0.18f), new Vector2(0.10f, 0.50f) };
                        thick = 0.035f; bulge = 0.04f;
                        break;
                    case WarFamily.Void:
                        o = new[] { new Vector2(-0.29f, 0.38f), new Vector2(-0.36f, 0f), new Vector2(-0.27f, -0.42f), new Vector2(0.27f, -0.42f), new Vector2(0.36f, 0f), new Vector2(0.29f, 0.38f) };
                        thick = 0.13f; bulge = 0.07f;
                        break;
                    default:
                        o = new Vector2[10];
                        for (int k = 0; k < 10; k++)
                        {
                            float a = k * Mathf.PI * 2f / 10f + Mathf.PI * 0.5f, r = k == 0 || k == 5 ? 0.5f : 0.36f;
                            o[k] = new Vector2(Mathf.Cos(a) * r * 0.62f, Mathf.Sin(a) * r * (k == 0 || k == 5 ? 1f : 1.05f));
                        }
                        thick = 0.022f; bulge = 0.03f;
                        break;
                }
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                Vector3 mid = Vector3.zero, front = new Vector3(0f, 0.04f, thick * 0.5f + bulge), back = new Vector3(0f, 0f, -thick * 0.5f - bulge * 0.4f);
                for (int k = 0; k < o.Length; k++)
                {
                    Vector2 a = o[k], b = o[(k + 1) % o.Length];
                    Vector3 af = new Vector3(a.x, a.y, thick * 0.5f), bf = new Vector3(b.x, b.y, thick * 0.5f), ab = new Vector3(a.x, a.y, -thick * 0.5f), bb = new Vector3(b.x, b.y, -thick * 0.5f);
                    Flat(p, n, t, front, af, bf, mid);
                    Flat(p, n, t, back, bb, ab, mid);
                    Flat(p, n, t, af, ab, bb, mid);
                    Flat(p, n, t, af, bb, bf, mid);
                }
                return Bake(p, n, t);
            });
        }

        /// <summary>Thin bright slivers that lie on a plate: its cracks.</summary>
        private static Mesh CrackMesh()
        {
            return Kept("plate cracks", () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                Vector3 at = new Vector3(0.02f, 0.05f, 0.075f);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.31f + 0.4f;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    LookGear.Shard(p, n, t, at, d, 0.010f, 0.20f + 0.05f * (k % 3), a);
                    if ((k & 1) == 0) LookGear.Shard(p, n, t, at + d * 0.13f, new Vector3(Mathf.Cos(a + 0.8f), Mathf.Sin(a + 0.8f), 0f), 0.007f, 0.10f, a);
                }
                return Bake(p, n, t);
            });
        }

        internal sealed class WardBody
        {
            public Transform Root;
            public WardLook Owner;

            private readonly Transform[] _plate = new Transform[Plates];
            private readonly MeshRenderer[] _render = new MeshRenderer[Plates], _crack = new MeshRenderer[Plates];
            private readonly MeshFilter[] _filter = new MeshFilter[Plates];
            private readonly float[] _flash = new float[Plates];
            private CharacterBase _who;
            private WarFamily _family;
            private float _turn, _age, _scale, _radius, _height;
            private int _shown;

            public WardBody()
            {
                GameObject go = new GameObject("Ward");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                for (int i = 0; i < Plates; i++)
                {
                    _render[i] = Part("Plate", Root, null, null);
                    _filter[i] = _render[i].GetComponent<MeshFilter>();
                    _plate[i] = _render[i].transform;
                    _crack[i] = Part("Cracks", _plate[i], CrackMesh(), null);
                }
                go.SetActive(false);
            }

            public void Begin(WardLook owner, CharacterBase who, WarFamily f)
            {
                Owner = owner;
                owner.Body = this;
                _who = who;
                _family = f;
                _age = 0f;
                _turn = Random.value * 6.28f;
                _height = who.BodyHeight > 0.2f ? who.BodyHeight : 1.8f;
                _radius = Mathf.Max(0.55f, (who.BodyRadius > 0.05f ? who.BodyRadius : 0.3f) * 1.6f + 0.30f);
                _scale = Mathf.Clamp(_height / 1.8f, 0.5f, 3f) * (Calm ? 0.85f : 1f);
                Mesh mesh = PlateMesh(f);
                Material stone = Stone(f), lit = Lit(f);
                for (int i = 0; i < Plates; i++)
                {
                    _filter[i].sharedMesh = mesh;
                    _render[i].sharedMaterial = stone;
                    _crack[i].sharedMaterial = lit;
                    _crack[i].enabled = false;
                    _render[i].enabled = true;
                    _flash[i] = 0f;
                }
                _shown = Plates;
                Root.gameObject.SetActive(true);
                Step(0f);
            }

            public void Free()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                _who = null;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void Set(float share)
            {
                int shown = BattleFxMath.PlatesShown(share, Plates);
                for (int i = 0; i < Plates; i++)
                {
                    bool on = i < shown;
                    if (!on && i < _shown) Lose(i, 0.6f);
                    _render[i].enabled = on;
                    _crack[i].enabled = on && BattleFxMath.PlateCracked(i, share, Plates);
                }
                _shown = shown;
            }

            private void Lose(int i, float power)
            {
                Vector3 at = _plate[i].position, away = (at - Root.position).normalized;
                Shards(_family, at, away + Vector3.up * 0.4f, 3.5f * power + 1.5f, 0.7f, 0.10f * _scale, 0.7f, 5);
                if (_family == WarFamily.Void) Inward(_family, at, 0.5f * _scale, 4, 0.06f);
                else Motes(_family, at, away, 2.5f, 0.9f, 0.05f, 0.5f, 5);
            }

            public void Hit(Vector3 at)
            {
                int best = -1;
                float near = float.MaxValue;
                for (int i = 0; i < _shown; i++)
                {
                    float d = (_plate[i].position - at).sqrMagnitude;
                    if (d < near) { near = d; best = i; }
                }
                if (best < 0) return;
                _flash[best] = 0.16f;
                _render[best].sharedMaterial = Lit(_family);
                Vector3 spot = _plate[best].position;
                BattleFx.Ring(_family, spot, spot - Root.position - Vector3.up * (spot.y - Root.position.y), _family == WarFamily.Void ? 0.5f * _scale : 0.08f, _family == WarFamily.Void ? 0.06f : 0.5f * _scale, 0.05f, 0.2f, true);
                Motes(_family, spot, (spot - Root.position).normalized, 3f, 1f, 0.045f, 0.3f, 4);
            }

            public void Burst()
            {
                for (int i = 0; i < _shown; i++) Lose(i, 1.2f);
                Vector3 mid = Root.position + Vector3.up * (_height * 0.55f);
                BattleFx.Ring(_family, mid, Vector3.up, _family == WarFamily.Void ? _radius * 2.2f : _radius * 0.5f, _family == WarFamily.Void ? 0.15f : _radius * 2.4f, 0.10f, 0.32f, true);
                Glint(mid, _family, 3.5f, 6f, 0.16f);
                Free();
            }

            public void Step(float dt)
            {
                if (Root == null || _who == null) { Free(); return; }
                _age += dt;
                _turn = Mathf.Repeat(_turn + dt * 0.7f, Mathf.PI * 2f);
                Vector3 feet = _who.transform.position;
                Root.position = feet;
                float grown = BattleFxMath.Rise(_age, 0.22f);
                for (int i = 0; i < _shown; i++)
                {
                    Vector3 at = BattleFxMath.Plate(i, Plates, _turn, _radius, _height);
                    float push = 0f;
                    if (_flash[i] > 0f)
                    {
                        _flash[i] -= dt;
                        push = Mathf.Max(0f, _flash[i]) / 0.16f;
                        if (_flash[i] <= 0f) _render[i].sharedMaterial = Stone(_family);
                    }
                    at.y += 0.04f * _scale * Mathf.Sin(_age * 1.7f + i * 1.1f);
                    Vector3 flat = new Vector3(at.x, 0f, at.z);
                    _plate[i].localPosition = at - flat.normalized * (0.14f * push);
                    _plate[i].localRotation = Quaternion.LookRotation(flat, Vector3.up) * Quaternion.Euler(-8f, 0f, (i & 1) == 0 ? 5f : -5f);
                    _plate[i].localScale = Vector3.one * (0.62f * _scale * grown * (1f + 0.12f * push));
                }
            }
        }
    }
}
