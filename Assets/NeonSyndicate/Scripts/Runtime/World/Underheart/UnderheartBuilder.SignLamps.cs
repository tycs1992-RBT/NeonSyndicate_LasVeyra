using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Keeps the lamps of the Underheart clear of its signs: a lamp a hand's breadth before a board turns it plain white.</summary>
    public sealed partial class UnderheartBuilder
    {
        /// <summary>How far out from a sign a lamp hangs at least, in metres.</summary>
        private const float SignLampClear = 1.3f;

        private struct SignSpot
        {
            public Vector3 At, Out, Along;
            public float Half;
        }

        private readonly List<SignSpot> _signSpots = new List<SignSpot>();

        private void NoteSign(Vector3 at, float yaw, float width)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            _signSpots.Add(new SignSpot { At = at, Out = q * Vector3.forward, Along = q * Vector3.right, Half = width * 0.5f });
        }

        /// <summary>How far a point of the world is from the nearest sign board, in metres (large when there is none near).</summary>
        public float SignDistance(Vector3 world)
        {
            if (Root == null) return 99f;
            Vector3 p = Root.InverseTransformPoint(world);
            float best = 99f * 99f;
            for (int i = 0; i < _signSpots.Count; i++)
            {
                SignSpot s = _signSpots[i];
                Vector3 d = p - s.At;
                d -= s.Along * Mathf.Clamp(Vector3.Dot(d, s.Along), -s.Half, s.Half);
                if (d.sqrMagnitude < best) best = d.sqrMagnitude;
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Moves every lamp that hangs right before a sign out into the passage and a little lower.</summary>
        private void ClearSignLamps()
        {
            if (!LookMats.On) return;
            foreach (LightRef l in Lights)
            {
                if (l.Light == null) continue;
                Vector3 p = l.Light.transform.localPosition;
                bool moved = false;
                foreach (SignSpot s in _signSpots)
                {
                    Vector3 d = p - s.At;
                    float before = Vector3.Dot(d, s.Out);
                    if (before < -0.25f || before > SignLampClear || Mathf.Abs(d.y) > 1.2f || Mathf.Abs(Vector3.Dot(d, s.Along)) > s.Half + 0.8f) continue;
                    p += s.Out * (SignLampClear - before) + Vector3.down * 0.5f;
                    moved = true;
                }
                if (!moved) continue;
                l.Light.transform.localPosition = p;
                l.World = Root.TransformPoint(p);
            }
        }
    }
}
