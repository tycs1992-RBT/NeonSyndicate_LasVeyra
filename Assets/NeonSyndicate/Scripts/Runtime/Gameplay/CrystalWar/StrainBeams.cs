using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// A small pool of glowing lines for the Strains: glass threads that pass a hit on, jagged bolts and the Roc's wings.
    /// Nothing is made in a fight; a line that is still fading is taken again when all are busy.
    /// </summary>
    public sealed class StrainBeams
    {
        private const int Count = 16, Points = 9;
        private readonly LineRenderer[] _lines = new LineRenderer[Count];
        private readonly float[] _life = new float[Count], _full = new float[Count], _width = new float[Count];
        private int _next;

        /// <summary>Makes the pool under parent.</summary>
        public StrainBeams(Transform parent)
        {
            for (int i = 0; i < Count; i++)
            {
                GameObject go = new GameObject("Strain beam " + i);
                go.transform.SetParent(parent, false);
                LineRenderer l = go.AddComponent<LineRenderer>();
                l.useWorldSpace = true;
                l.positionCount = Points;
                l.numCapVertices = 2;
                l.shadowCastingMode = ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.enabled = false;
                _lines[i] = l;
            }
        }

        private LineRenderer Take(Color c, float width, float seconds)
        {
            int i = _next;
            for (int k = 0; k < Count; k++) if (_life[(_next + k) % Count] <= 0f) { i = (_next + k) % Count; break; }
            _next = (i + 1) % Count;
            LineRenderer l = _lines[i];
            if (l == null) return null;
            _life[i] = _full[i] = Mathf.Max(0.05f, seconds);
            _width[i] = width;
            l.sharedMaterial = Mats.Glow(c);
            l.widthMultiplier = width;
            l.enabled = true;
            return l;
        }

        /// <summary>A line from a to b; jag bends it like lightning (metres, 0 is straight).</summary>
        public void Line(Vector3 a, Vector3 b, Color c, float width, float seconds, float jag)
        {
            LineRenderer l = Take(c, width, seconds);
            if (l == null) return;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);
                Vector3 p = Vector3.Lerp(a, b, t);
                if (jag > 0f && i > 0 && i < Points - 1) p += Random.insideUnitSphere * jag;
                l.SetPosition(i, p);
            }
        }

        /// <summary>One wing of the Roc over a point: it rises from the shoulder and falls to the tip (side -1 or 1).</summary>
        public void Wing(Vector3 shoulder, Vector3 outward, float span, float rise, Color c, float width, float seconds)
        {
            LineRenderer l = Take(c, width, seconds);
            if (l == null) return;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);
                l.SetPosition(i, shoulder + outward * (span * t) + Vector3.up * (Mathf.Sin(t * Mathf.PI * 0.85f) * rise - t * t * rise * 0.7f));
            }
        }

        /// <summary>Every frame: lines thin out and go.</summary>
        public void Tick(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                if (_life[i] <= 0f) continue;
                _life[i] -= dt;
                LineRenderer l = _lines[i];
                if (l == null) continue;
                if (_life[i] <= 0f) l.enabled = false;
                else l.widthMultiplier = _width[i] * (_life[i] / _full[i]);
            }
        }
    }
}
