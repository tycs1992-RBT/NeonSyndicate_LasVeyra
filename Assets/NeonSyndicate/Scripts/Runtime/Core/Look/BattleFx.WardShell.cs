using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The shell of an enemy ward: six to nine curved plates of the family in rows round the body, with gaps between them.
    /// Each plate is a dark see-through face with a thin bright rim (WardShellRules.Build), painted with the paint of the
    /// battle, which is laid over the picture and goes down with the night eye. A hit lights the plate on that side and leaves
    /// it cracked; a lost plate flies outwards; at the break every plate left does. One draw a plate, no light, no texture.
    /// </summary>
    public static partial class BattleFx
    {
        private static readonly Mesh[] _shellMesh = new Mesh[12];
        private static bool _shellWarned;

        private static void ResetShells()
        {
            for (int i = 0; i < _shellMesh.Length; i++) _shellMesh[i] = null;
            _shellWarned = false;
        }

        /// <summary>The plate of a family: state 0 at rest, 1 struck, 2 cracked. Made once and kept.</summary>
        internal static Mesh ShellPlate(WarFamily f, int state)
        {
            int slot = ((int)f & 3) * 3 + Mathf.Clamp(state, 0, 2);
            if (_shellMesh[slot] == null)
            {
                _shellMesh[slot] = Kept("shell plate " + (int)f + " " + state, () =>
                {
                    List<Vector3> p = new List<Vector3>();
                    List<Color> c = new List<Color>();
                    List<int> t = new List<int>();
                    WardShellRules.Build(f, Mathf.Clamp(state, 0, 2), p, c, t);
                    Mesh mesh = new Mesh();
                    mesh.SetVertices(p);
                    mesh.SetColors(c);
                    mesh.SetTriangles(t, 0);
                    mesh.RecalculateBounds();
                    return mesh;
                });
            }
            return _shellMesh[slot];
        }

        /// <summary>The shell round one body. It follows the body by itself and starts whole; after the break it flies apart and frees itself.</summary>
        internal sealed class ShellBody
        {
            public Transform Root;
            public WardLook Owner;
            /// <summary>True from Begin until the shell is taken away or has flown apart.</summary>
            public bool Busy;

            private const int Cap = WardShellRules.MaxPlates;
            private readonly Transform[] _plate = new Transform[Cap];
            private readonly MeshRenderer[] _render = new MeshRenderer[Cap];
            private readonly MeshFilter[] _filter = new MeshFilter[Cap];
            private readonly float[] _flash = new float[Cap], _fly = new float[Cap];
            private readonly int[] _hits = new int[Cap], _order = new int[Cap];
            private readonly bool[] _gone = new bool[Cap];
            private CharacterBase _who;
            private WarFamily _family;
            private float _turn, _age, _radius, _height, _wide, _high;
            private int _count, _rows, _lost;
            private bool _bursting;

            public ShellBody()
            {
                GameObject go = new GameObject("Ward shell");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                Material paint = TellMat;
                if (_tellPlain && !_shellWarned)
                {
                    _shellWarned = true;
                    Log.Warn("Ward shell: the paint shader of the battle is missing, the plates are drawn with the plain paint.");
                }
                for (int i = 0; i < Cap; i++)
                {
                    _render[i] = Part("Plate", Root, null, paint);
                    _filter[i] = _render[i].GetComponent<MeshFilter>();
                    _plate[i] = _render[i].transform;
                }
                go.SetActive(false);
            }

            public void Begin(WardLook owner, CharacterBase who, WarFamily f)
            {
                Owner = owner;
                owner.Body = this;
                Busy = true;
                _bursting = false;
                _who = who;
                _family = f;
                _age = 0f;
                _lost = 0;
                _turn = Random.value * 6.28f;
                _height = who.BodyHeight > 0.2f ? who.BodyHeight : 1.8f;
                _radius = Mathf.Max(0.62f, (who.BodyRadius > 0.05f ? who.BodyRadius : 0.3f) * 1.6f + 0.34f);
                _wide = _radius / WardShellRules.BentFor;
                // Beside a giant the plates stay smaller than he is: big ones read as boards.
                _high = Mathf.Clamp(_height / WardShellRules.BuiltFor, 0.5f, 1.7f);
                _count = WardShellRules.Count(f);
                _rows = WardShellRules.Rows(f);
                Mesh calm = ShellPlate(f, 0);
                for (int i = 0; i < Cap; i++)
                {
                    bool on = i < _count;
                    _gone[i] = !on;
                    _fly[i] = 0f;
                    _flash[i] = 0f;
                    _hits[i] = 0;
                    _render[i].enabled = on;
                    if (on) _filter[i].sharedMesh = calm;
                }
                Root.gameObject.SetActive(true);
                Step(0f);
            }

            /// <summary>Takes the shell away at once.</summary>
            public void Free()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                _who = null;
                Busy = false;
                _bursting = false;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            /// <summary>The plate that goes next: the one struck most often, else the next of the fixed order.</summary>
            private int Next()
            {
                int pick = -1, most = -1;
                for (int k = 0; k < _count; k++)
                {
                    int i = WardShellRules.Order(k, _count);
                    if (_gone[i] || _hits[i] <= most) continue;
                    most = _hits[i];
                    pick = i;
                }
                return pick;
            }

            public void Set(float share)
            {
                if (!Busy || _bursting) return;
                int want = WardShellRules.Gone(share, _count);
                while (_lost < want)
                {
                    int i = Next();
                    if (i < 0) break;
                    Lose(i, 0.6f);
                }
                // A ward that grows again gets its plates back, the last lost first.
                while (_lost > want)
                {
                    int i = _order[--_lost];
                    _gone[i] = false;
                    _fly[i] = 0f;
                    _flash[i] = 0f;
                    _hits[i] = 0;
                    _filter[i].sharedMesh = ShellPlate(_family, 0);
                    _render[i].enabled = true;
                }
                if (!WardShellRules.Worn(share)) return;
                int next = Next();
                if (next < 0 || _hits[next] > 0) return;
                _hits[next] = 1;
                if (_flash[next] <= 0f) _filter[next].sharedMesh = ShellPlate(_family, 2);
            }

            private void Lose(int i, float power)
            {
                _gone[i] = true;
                _order[_lost++] = i;
                _fly[i] = WardShellRules.FlySeconds;
                _flash[i] = 0f;
                _filter[i].sharedMesh = ShellPlate(_family, 1);
                Vector3 at = _plate[i].position, away = at - Root.position;
                away.y = 0f;
                away = away.sqrMagnitude < 1e-5f ? Vector3.forward : away.normalized;
                Shards(_family, at, away + Vector3.up * 0.4f, 3.5f * power + 1.5f, 0.7f, 0.10f * _high, 0.7f, Calm ? 3 : 5);
                if (_family == WarFamily.Void) Inward(_family, at, 0.5f * _high, 4, 0.06f);
                else Motes(_family, at, away, 2.5f, 0.9f, 0.05f, 0.5f, Calm ? 3 : 5);
            }

            public void Hit(Vector3 at)
            {
                if (!Busy || _bursting) return;
                Vector3 d = at - Root.position;
                int gone = 0;
                for (int i = 0; i < _count; i++) if (_gone[i]) gone |= 1 << i;
                int best = WardShellRules.Nearest(Mathf.Atan2(d.x, d.z), d.y / Mathf.Max(0.2f, _height), _turn, _family, gone);
                if (best < 0) return;
                _flash[best] = WardShellRules.FlashSeconds;
                _hits[best]++;
                _filter[best].sharedMesh = ShellPlate(_family, 1);
                Vector3 spot = _plate[best].position, outward = spot - Root.position;
                outward.y = 0f;
                outward = outward.sqrMagnitude < 1e-5f ? Vector3.forward : outward.normalized;
                BattleFx.Ring(_family, spot + outward * 0.03f, outward, _family == WarFamily.Void ? 0.5f * _high : 0.08f, _family == WarFamily.Void ? 0.06f : 0.5f * _high, 0.05f, 0.2f, true);
                Motes(_family, spot, outward, 3f, 1f, 0.045f, 0.3f, 4);
            }

            /// <summary>The break: every plate left flies outwards, then the shell frees itself.</summary>
            public void Burst()
            {
                if (!Busy || _bursting) return;
                for (int i = 0; i < _count; i++) if (!_gone[i]) Lose(i, 1.2f);
                Vector3 mid = Root.position + Vector3.up * (_height * 0.55f);
                BattleFx.Ring(_family, mid, Vector3.up, _family == WarFamily.Void ? _radius * 2.2f : _radius * 0.5f, _family == WarFamily.Void ? 0.15f : _radius * 2.4f, 0.10f, 0.32f, true);
                Glint(mid, _family, 3.5f, 6f, 0.16f);
                if (Owner != null) Owner.Body = null;
                Owner = null;
                _bursting = true;
            }

            public void Step(float dt)
            {
                if (Root == null || (_who == null && !_bursting)) { Free(); return; }
                _age += dt;
                _turn = Mathf.Repeat(_turn + dt * 0.5f, Mathf.PI * 2f);
                if (_who != null) Root.position = _who.transform.position;
                float grown = BattleFxMath.Rise(_age, 0.22f);
                bool any = false;
                for (int i = 0; i < _count; i++)
                {
                    if (_gone[i] && _fly[i] <= 0f)
                    {
                        if (_render[i].enabled) _render[i].enabled = false;
                        continue;
                    }
                    float a = WardShellRules.Angle(i, _count, _turn), radius = _radius, size = grown, tumble = 0f;
                    float lift = WardShellRules.Lift(i, _rows) * _height + 0.03f * _high * Mathf.Sin(_age * 1.7f + i * 1.1f);
                    Vector3 outward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    if (_fly[i] > 0f)
                    {
                        _fly[i] -= dt;
                        if (_fly[i] <= 0f) { _render[i].enabled = false; continue; }
                        float u = 1f - _fly[i] / WardShellRules.FlySeconds;
                        radius += WardShellRules.FlyOut(u) * WardShellRules.FlyReach * _high;
                        lift += 0.35f * u * _high;
                        size *= WardShellRules.FlySize(u);
                        tumble = u * ((i & 1) == 0 ? 150f : -150f);
                    }
                    else if (_flash[i] > 0f)
                    {
                        _flash[i] -= dt;
                        radius -= 0.12f * Mathf.Max(0f, _flash[i]) / WardShellRules.FlashSeconds;
                        // The light of the hit goes, the cracks stay.
                        if (_flash[i] <= 0f) _filter[i].sharedMesh = ShellPlate(_family, 2);
                    }
                    any = true;
                    _plate[i].localPosition = outward * radius + Vector3.up * lift;
                    _plate[i].localRotation = Quaternion.LookRotation(outward, Vector3.up) * Quaternion.Euler(tumble * 0.5f, 0f, tumble);
                    _plate[i].localScale = new Vector3(_wide * size, _high * size, _wide * size) + Vector3.one * 0.0001f;
                }
                if (_bursting && !any) Free();
            }
        }
    }
}
