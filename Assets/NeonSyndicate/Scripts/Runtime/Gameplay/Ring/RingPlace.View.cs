using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// A free view in the Proving Ring: a crystal gate or the landmark that stands between the camera and Malik is not drawn
    /// while it stands there (its shadow stays), so a fight at the rim is never hidden. And the echoes stay on the floor.
    /// </summary>
    public sealed partial class RingPlace
    {
        private readonly List<Renderer> _tall = new List<Renderer>();
        private readonly List<float> _shut = new List<float>();
        private bool _anyShut;
        private Transform _posts;

        /// <summary>The camera is not pushed by the posts, gates and stones of the ring: a fight at the rim keeps its distance.</summary>
        internal static bool LooksThrough(Collider c)
        {
            return _instance != null && _instance._posts != null && c.transform.parent == _instance._posts;
        }

        private void NoteTall(Renderer r)
        {
            if (r == null) return;
            _tall.Add(r);
            _shut.Add(0f);
        }

        private void LateUpdate()
        {
            PlayerController p = Game.Player;
            if (p == null || Game.Cam == null || _tall.Count == 0) return;
            Vector3 him = p.ChestPosition, eye = Game.Cam.transform.position, way = him - eye;
            float far = way.magnitude;
            bool near = MathUtil.FlatDistance(him, Centre) < 30f && far > 0.1f;
            if (!near && !_anyShut) return;
            Ray ray = new Ray(eye, near ? way / far : Vector3.forward);
            _anyShut = false;
            for (int i = 0; i < _tall.Count; i++)
            {
                Renderer r = _tall[i];
                if (r == null) continue;
                Bounds b = r.bounds;
                float at;
                bool blocks = near && (b.Contains(eye) || (b.IntersectRay(ray, out at) && at < far - 0.6f));
                float was = _shut[i];
                float now = Mathf.MoveTowards(was, blocks ? 1f : 0f, Time.unscaledDeltaTime * (blocks ? 12f : 3f));
                _shut[i] = now;
                if (now > 0f) _anyShut = true;
                if (now >= 1f && was < 1f) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                else if (now <= 0f && was > 0f) r.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        /// <summary>An echo that a blow throws towards the rim is stopped there and drawn back in, so a bout never leaves its floor.</summary>
        internal static Vector3 Hold(Vector3 at, ref Vector3 speed, float dt)
        {
            if (_instance == null) return at;
            Vector3 away = MathUtil.Flat(at - _instance.transform.position);
            float d = away.magnitude, rim = Radius - 1f;
            if (d <= rim || d < 0.1f) return at;
            away /= d;
            float outward = Vector3.Dot(speed, away);
            if (outward > 0f) speed -= away * outward;
            return at - away * Mathf.Min(d - rim, 5f * dt);
        }

        /// <summary>
        /// Keeps an echo on the fighting floor: near the rim the part of its way that leads out is taken away, and one that
        /// was thrown out walks back in.
        /// </summary>
        internal static Vector3 Within(Vector3 at, Vector3 dir)
        {
            if (_instance == null) return dir;
            Vector3 away = MathUtil.Flat(at - _instance.transform.position);
            float d = away.magnitude, rim = Radius - 1f;
            if (d < rim - 1.5f || d < 0.1f) return dir;
            away /= d;
            float hold = Mathf.Clamp01((d - (rim - 1.5f)) / 1.5f), outward = Mathf.Max(0f, Vector3.Dot(dir, away));
            Vector3 turned = MathUtil.Flat(dir - away * (outward * hold + Mathf.Clamp01(d - rim)));
            if (turned.sqrMagnitude < 0.01f) turned = Vector3.Cross(Vector3.up, away);
            return turned.normalized;
        }
    }
}
