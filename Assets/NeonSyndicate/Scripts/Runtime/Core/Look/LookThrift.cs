using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Leaves out what of the standing world cannot be made out from where the eye is (LookThriftRules). It looks at every
    /// still part of the city once at the end of the boot, and then at a twentieth of them each frame.
    /// </summary>
    public sealed class LookThrift : MonoBehaviour
    {
        private const int Parts = 20;

        private static LookThrift _live;
        private static bool _off;

        private struct Piece
        {
            public Renderer Skin;
            public Vector3 Min, Max;
            public LookThriftRules.Kind Kind;
            public ShadowCastingMode Cast;
            public float ShadowReach;
            public bool Drawn, Casting;
        }

        private Piece[] _all = new Piece[0];
        private int _next, _hidden;
        private Vector3 _eye;

        /// <summary>How many parts it watches and how many it leaves out now (debug).</summary>
        public static string DebugRow() { return _live == null ? "no thrift" : _live._all.Length + " parts watched, " + _live._hidden + " left out" + (_off ? " (switched off)" : ""); }

        /// <summary>Everything is drawn again until it is switched on (measuring).</summary>
        public static void DebugOff(bool off)
        {
            _off = off;
            if (_live != null) _live.Sweep(0, _live._all.Length);
        }

        public static void ResetStatics()
        {
            _live = null;
            _off = false;
        }

        public void Init()
        {
            _live = this;
            GameObject world = GameObject.Find("Las Veyra (World)");
            if (world == null || !LookMats.On) return;
            List<Piece> all = new List<Piece>(8192);
            foreach (MeshRenderer r in world.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Only what stands still: anything that swings, drives or is carried keeps its own rules.
                if (r.forceRenderingOff || r.GetComponentInParent<Rigidbody>() != null || r.GetComponent<TextMesh>() != null) continue;
                Bounds b = r.bounds;
                if (b.size.sqrMagnitude < 0.0001f) continue;
                Piece p = new Piece { Skin = r, Min = b.min, Max = b.max, Kind = LookThriftRules.KindOf(b.size), Cast = r.shadowCastingMode, ShadowReach = LookThriftRules.ShadowReach(b.size), Drawn = true, Casting = true };
                bool casts = p.Cast != ShadowCastingMode.Off && p.ShadowReach < 1000f;
                if (!casts) p.ShadowReach = float.MaxValue;
                if (p.Kind == LookThriftRules.Kind.Big && !casts && b.max.y >= LookThriftRules.DeepTop) continue;
                all.Add(p);
            }
            _all = all.ToArray();
            Log.Info("Far details left out: " + _all.Length + " parts watched");
        }

        private void LateUpdate()
        {
            if (_all.Length == 0 || Game.Cam == null) return;
            Vector3 eye = Game.Cam.transform.position;
            // A jump (a fast travel, a cut to another camera) is answered at once, a walk bit by bit.
            bool jump = (eye - _eye).sqrMagnitude > 60f * 60f;
            _eye = eye;
            if (jump)
            {
                Sweep(0, _all.Length);
                return;
            }
            int from = _next, to = Mathf.Min(_all.Length, from + _all.Length / Parts + 1);
            Sweep(from, to);
            _next = to >= _all.Length ? 0 : to;
        }

        private void Sweep(int from, int to)
        {
            float share = LookThriftRules.Share(Settings.Graphics);
            for (int i = from; i < to; i++)
            {
                Piece p = _all[i];
                if (p.Skin == null) continue;
                float d = LookThriftRules.Distance(_eye, p.Min, p.Max);
                bool drawn = _off || LookThriftRules.Drawn(p.Kind, d, _eye.y - p.Max.y, p.Max.y, _eye.y, share, p.Drawn);
                bool casting = _off || d < (p.Casting ? p.ShadowReach * 1.06f : p.ShadowReach);
                if (drawn == p.Drawn && casting == p.Casting) continue;
                if (drawn != p.Drawn)
                {
                    p.Skin.forceRenderingOff = !drawn;
                    _hidden += drawn ? -1 : 1;
                }
                if (casting != p.Casting) p.Skin.shadowCastingMode = casting ? p.Cast : ShadowCastingMode.Off;
                p.Drawn = drawn;
                p.Casting = casting;
                _all[i] = p;
            }
        }
    }
}
