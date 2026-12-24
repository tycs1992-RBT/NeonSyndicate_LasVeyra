using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the chain of the storm whip. Between blows a short length of it hangs from the fist and sways as he
    /// moves; for a lash the whole chain grows out of the fist in a wave that runs to the target and comes back. It never
    /// goes below the floor. It changes nothing but the picture.
    /// </summary>
    public sealed class LookWhip
    {
        /// <summary>How many links hang from the fist between blows, and how big they are there (F1: a lash down to the floor).</summary>
        public const int RestLinks = 8;
        public const float RestSize = 1f;
        /// <summary>The growth of the arm at which the chain starts to show (F1: below the growth he walks about with).</summary>
        public const float ShowsFrom = 0.34f;
        /// <summary>How hard the part of the lash that lies on the floor is pushed around, so it curls slowly and never lies dead.</summary>
        public const float Curl = 1.6f;
        /// <summary>How far the chain may stretch past its own length to reach a target.</summary>
        public const float Stretch = 1.5f;

        /// <summary>The height the chain never goes below. Set it to the feet of the wearer; left alone, the ground is looked for.</summary>
        public float Floor = float.NegativeInfinity;

        private readonly Transform _root, _tip;
        private readonly Transform[] _links;
        private readonly Vector3[] _p, _old;
        private readonly Vector3 _start;
        private readonly float _scale, _step, _head, _restSize;
        private readonly int _restLinks;
        private bool _resting, _shown;
        private float _found = float.NegativeInfinity, _nextLook;

        /// <summary>The end of the tip, in the world (the fist while the chain is hidden).</summary>
        public Vector3 TipPoint { get; private set; }

        /// <summary>Builds the chain under a parent that does not move with the arm. Scale is the scale of the body.</summary>
        public LookWhip(Transform parent, float scale) : this(parent, scale, false) { }

        /// <summary>
        /// The same chain for the void hook when hook is true: black links and the anchor instead of the tip. At rest the
        /// anchor hangs close under the fist.
        /// </summary>
        public LookWhip(Transform parent, float scale, bool hook)
        {
            _links = new Transform[hook ? LookArmRules.HookLinks : LookArmRules.WhipLinks];
            _step = hook ? LookArmRules.HookStep : LookArmRules.WhipStep;
            _head = hook ? LookArmRules.HookHeadLength : LookArmRules.WhipTipLength;
            _start = hook ? LookArmRules.HookStart : LookArmRules.WhipStart;
            _restLinks = hook ? 2 : RestLinks;
            _restSize = hook ? 0.85f : RestSize;
            _p = new Vector3[_restLinks + 2];
            _old = new Vector3[_restLinks + 2];
            _scale = Mathf.Max(0.3f, scale) / LookArmRules.MadeFor;
            _root = new GameObject("Look whip").transform;
            if (parent != null)
            {
                _root.SetParent(parent, false);
                _root.gameObject.layer = parent.gameObject.layer;
            }
            for (int i = 0; i < _links.Length; i++)
            {
                GameObject link = LookArmShape.Hang(hook ? LookArmRules.HookLink : LookArmRules.WhipLink, _root, true);
                if (link == null) continue;
                _links[i] = link.transform;
                link.SetActive(false);
            }
            GameObject tip = LookArmShape.Hang(hook ? LookArmRules.HookHead : LookArmRules.WhipTip, _root, true);
            if (tip != null)
            {
                _tip = tip.transform;
                tip.SetActive(false);
            }
        }

        /// <summary>The chain between blows: short, hanging from the fist and swaying. Below a growth of ShowsFrom it is gone.</summary>
        public void Rest(Transform forearm, Transform hand, float growth, float floor = float.NaN)
        {
            if (!float.IsNaN(floor)) Floor = floor;
            float g = ArmRules.Piece(growth, ShowsFrom, 1f);
            if (hand == null || _root == null || g <= 0.02f)
            {
                Hide();
                return;
            }
            float size = _scale * _restSize * Mathf.Min(1f, g), step = _step * size, last = _head * size;
            Vector3 start = hand.TransformPoint(_start * _scale), along = -hand.up;
            float ground = Ground(start);
            int n = _p.Length;
            if (!_resting || (_p[0] - start).sqrMagnitude > 4f)
            {
                for (int i = 0; i < n; i++)
                {
                    _p[i] = start + (along + Vector3.down * (0.25f * i)).normalized * (step * i);
                    _old[i] = _p[i];
                }
                _resting = true;
            }
            float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.033f), time = Time.time;
            _p[0] = start;
            for (int i = 1; i < n; i++)
            {
                Vector3 v = (_p[i] - _old[i]) * 0.955f;
                _old[i] = _p[i];
                Vector3 sway = new Vector3(Mathf.PerlinNoise(time * 0.9f, i * 0.37f) - 0.5f, 0f, Mathf.PerlinNoise(i * 0.53f, time * 0.8f) - 0.5f) * 2.4f;
                // What lies on the floor curls: each point is pushed across its own link, first one way, then the other.
                if (_p[i].y < ground + 0.06f)
                {
                    Vector3 d = _p[i] - _p[i - 1];
                    sway += new Vector3(-d.z, 0f, d.x).normalized * (Curl * Mathf.Sin(time * 0.55f + i * 0.45f));
                }
                _p[i] += v + (Physics.gravity * 0.8f + sway) * (dt * dt);
            }
            // The first link leaves the fist along the arm, so the chain grows out of the cage and does not hinge on a point.
            _p[1] = Vector3.Lerp(_p[1], start + along * step, 0.55f);
            for (int pass = 0; pass < 5; pass++)
            {
                for (int i = 0; i < n - 1; i++)
                {
                    float want = i == n - 2 ? last : step;
                    Vector3 d = _p[i + 1] - _p[i];
                    float len = d.magnitude;
                    if (len < 0.0001f) continue;
                    Vector3 fix = d * ((len - want) / len);
                    if (i == 0) _p[i + 1] -= fix;
                    else
                    {
                        _p[i] += fix * 0.5f;
                        _p[i + 1] -= fix * 0.5f;
                    }
                }
                for (int i = 1; i < n; i++) if (_p[i].y < ground + 0.03f * size) _p[i].y = ground + 0.03f * size;
            }
            for (int i = 0; i < _links.Length; i++)
            {
                bool on = i < _restLinks;
                if (on) Put(_links[i], (_p[i] + _p[i + 1]) * 0.5f, _p[i + 1] - _p[i], i, new Vector3(size, size, size));
                else Show(_links[i], false);
            }
            Put(_tip, _p[n - 2], _p[n - 1] - _p[n - 2], 0, new Vector3(size, size, size));
            TipPoint = _p[n - 1];
            _shown = true;
        }

        /// <summary>
        /// A lash from the fist to a target. Share runs from 0 to 1: the chain shoots out in a wave, strikes at about 0.4,
        /// holds for a moment and runs back into the fist.
        /// </summary>
        public void Lash(Vector3 from, Vector3 to, float share, float floor = float.NaN)
        {
            if (!float.IsNaN(floor)) Floor = floor;
            if (_root == null) return;
            _resting = false;
            float size = _scale, step = _step * size, head = _head * size;
            float full = _links.Length * step + head;
            Vector3 line = to - from;
            float far = line.magnitude;
            if (far < 0.05f)
            {
                Hide();
                return;
            }
            Vector3 dir = line / far;
            float stretch = Mathf.Clamp(far / full, 1f, Stretch), reach = Mathf.Min(far, full * Stretch);
            float ext = Out(share), h = ext * reach;
            if (h < 0.06f)
            {
                Hide();
                return;
            }
            float ground = Ground(from);
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 0.001f) side = Vector3.Cross(dir, Vector3.forward);
            side.Normalize();
            Vector3 lift = Vector3.Cross(side, dir);
            float amp = (0.07f + 0.30f * (1f - ext)) * Mathf.Min(1f, h) * size, arch = 0.16f * h * (1f - 0.7f * ext), phase = share * 22f;
            float tipFrom = Mathf.Max(0f, h - head * stretch);
            Vector3 a = Point(from, dir, side, lift, tipFrom, h, amp, arch, phase, ground), b = Point(from, dir, side, lift, h, h, amp, arch, phase, ground);
            Vector3 scale = new Vector3(size, size, size * stretch);
            Put(_tip, a, b - a, 0, new Vector3(size, size, size * Mathf.Min(stretch, h / Mathf.Max(0.01f, head))));
            TipPoint = b;
            for (int i = 0; i < _links.Length; i++)
            {
                float d = tipFrom - (i + 0.5f) * step * stretch;
                if (d < step * 0.25f)
                {
                    Show(_links[i], false);
                    continue;
                }
                Vector3 back = Point(from, dir, side, lift, d - step * 0.5f * stretch, h, amp, arch, phase, ground);
                Vector3 fore = Point(from, dir, side, lift, d + step * 0.5f * stretch, h, amp, arch, phase, ground);
                Put(_links[i], (back + fore) * 0.5f, fore - back, i, scale);
            }
            _shown = true;
        }

        /// <summary>How far the chain is out at a share of the lash: out fast, a short hold, back a little slower.</summary>
        public static float Out(float share)
        {
            float t = Mathf.Clamp01(share);
            if (t < 0.38f)
            {
                float u = 1f - t / 0.38f;
                return 1f - u * u * u;
            }
            if (t < 0.55f) return 1f;
            float back = (t - 0.55f) / 0.45f;
            return 1f - back * back * (3f - 2f * back);
        }

        /// <summary>Takes the chain out of sight (it is kept for the next blow).</summary>
        public void Hide()
        {
            _resting = false;
            if (!_shown) return;
            _shown = false;
            for (int i = 0; i < _links.Length; i++) Show(_links[i], false);
            Show(_tip, false);
        }

        /// <summary>Takes the chain away for good.</summary>
        public void Remove()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
        }

        /// <summary>A point of the lashing chain at a distance d from the fist while its head is at h.</summary>
        private static Vector3 Point(Vector3 from, Vector3 dir, Vector3 side, Vector3 lift, float d, float h, float amp, float arch, float phase, float ground)
        {
            float u = Mathf.Clamp01(d / Mathf.Max(0.01f, h)), bow = Mathf.Sin(u * Mathf.PI);
            float wave = bow * amp * Mathf.Sin(u * 9.5f - phase);
            Vector3 p = from + dir * d + side * wave + lift * (bow * arch + 0.5f * bow * amp * Mathf.Cos(u * 9.5f - phase));
            if (p.y < ground + 0.03f) p.y = ground + 0.03f;
            return p;
        }

        private float Ground(Vector3 near)
        {
            if (!float.IsNegativeInfinity(Floor)) return Floor;
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + 0.25f;
                RaycastHit hit;
                _found = Physics.Raycast(near + Vector3.up * 0.3f, Vector3.down, out hit, 4f, Layers.GroundMask, QueryTriggerInteraction.Ignore) ? hit.point.y : float.NegativeInfinity;
            }
            return _found;
        }

        private static void Put(Transform t, Vector3 at, Vector3 along, int turn, Vector3 scale)
        {
            if (t == null) return;
            if (along.sqrMagnitude < 0.000001f)
            {
                Show(t, false);
                return;
            }
            Show(t, true);
            Vector3 up = Mathf.Abs(along.normalized.y) > 0.95f ? Vector3.right : Vector3.up;
            // Links are turned a quarter against each other, as in a real chain.
            t.SetPositionAndRotation(at, Quaternion.LookRotation(along, up) * Quaternion.Euler(0f, 0f, turn * 90f));
            t.localScale = scale;
        }

        private static void Show(Transform t, bool on)
        {
            if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        }
    }
}
