using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// The ring round a fighter on the ground: a faint whole circle, and over it a bright arc in the light of his family
    /// that empties as Left goes from 1 to 0, with a spark at its end. Rise(): he stands up in a burst of light. Gone(): the
    /// ring goes dark. Looks only. Made by HeartFx.Down.
    /// </summary>
    public sealed class HeartDown : MonoBehaviour
    {
        private const int Points = 41;

        /// <summary>What is left of his time on the ground (1 full, 0 none).</summary>
        public float Left = 1f;

        private LineRenderer _whole, _arc;
        private MeshRenderer _tip, _floor;
        private readonly Vector3[] _p = new Vector3[Points];
        private Transform _who;
        private WarFamily _f;
        private float _time;
        private bool _live;

        internal void Begin(Transform who, WarFamily f)
        {
            if (_whole == null)
            {
                Transform t = transform;
                _floor = BattleFx.Part("Floor", t, HeartShapes.Disc(), HeartFx.Line);
                _whole = HeartFx.NewLine(t, "Whole", Points, 0.05f);
                _arc = HeartFx.NewLine(t, "Arc", Points, 0.13f);
                _tip = BattleFx.Part("Tip", t, HeartShapes.Glow(), HeartFx.Soft);
            }
            _who = who;
            _f = f;
            Left = 1f;
            _time = 0f;
            _live = true;
            Draw();
        }

        /// <summary>He rises: a column and a ring of light in his colour, splinters fly up. The ring is freed.</summary>
        public void Rise()
        {
            if (!_live) return;
            try
            {
                K.Owner = HeartFx.Mine;
                Vector3 g = Feet();
                PetUnleashFx.Column(_f, g, 0.5f, 7f, 0f, 0.15f, 0.8f, true);
                K.At(0f, K.CueRing, _f, g + Vector3.up * 0.1f, Vector3.up, 4f, 1);
                K.At(0f, K.CueShards, _f, g + Vector3.up * 0.4f, Vector3.up * 9f, 0.14f, BattleFx.Calm ? 5 : 10);
                K.At(0f, K.CueGlint, _f, g + Vector3.up * 1.2f, Vector3.zero, 14f, 6);
                PetUnleashFx.Cracks(_f, g, 2.6f, 0f, 0.12f, 0.6f, 0.8f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: rise failed: " + e.Message); }
            Free();
        }

        /// <summary>His time ran out or he is lost: the ring closes darkly on him. The ring is freed.</summary>
        public void Gone()
        {
            if (!_live) return;
            try
            {
                K.Owner = HeartFx.Mine;
                Vector3 g = Feet();
                K.At(0f, K.CueRing, WarFamily.Void, g + Vector3.up * 0.1f, Vector3.up, R.DownRing * 1.4f, 2);
                K.At(0f, K.CueInward, _f, g + Vector3.up * 0.8f, Vector3.up, 2.5f, 8);
                K.Add(S.Teeth(), BattleFx.DarkMat, 0f, K.Stay, g + Vector3.up * 0.06f, g + Vector3.up * 0.06f, 0.4f, 0.1f, 0.4f, K.Fade, new Vector3(0.3f, 1f, 0.3f), Quaternion.identity, new Color(0.02f, 0.02f, 0.04f, 0.8f));
                K.From(new Vector3(R.DownRing, 1f, R.DownRing));
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: gone failed: " + e.Message); }
            Free();
        }

        private void Free()
        {
            _live = false;
            _who = null;
            HeartFx.Give(this);
        }

        private Vector3 Feet()
        {
            Vector3 p = _who != null ? _who.position : transform.position;
            return K.G(p);
        }

        private void LateUpdate()
        {
            if (!_live) return;
            if (_who == null) { Free(); return; }
            _time += Time.unscaledDeltaTime;
            Draw();
        }

        private void Draw()
        {
            Vector3 g = Feet() + Vector3.up * 0.08f;
            float left = Mathf.Clamp01(Left), r = R.DownRing;
            // The last quarter beats faster and turns hot, so the end is felt before it comes.
            float hurry = left < 0.25f ? 0.6f + 0.4f * Mathf.Sin(_time * 14f) : 0.9f + 0.1f * Mathf.Sin(_time * 4f);
            Color tint = BattleFx.Tint(_f), hot = Color.Lerp(BattleFx.Hot(_f), Color.white, left < 0.25f ? 0.5f : 0f);
            _whole.SetPositions(HeartShapes.Circle(_p, g, r, 1f));
            _whole.startColor = _whole.endColor = HeartFx.A(tint, 0.22f);
            _arc.SetPositions(HeartShapes.Circle(_p, g, r, Mathf.Max(0.002f, left)));
            _arc.startColor = _arc.endColor = HeartFx.A(hot, 0.95f * hurry);
            _arc.enabled = left > 0.002f;
            float a = Mathf.PI * 2f * left, size = 0.26f + 0.08f * Mathf.Sin(_time * 11f);
            _tip.transform.position = g + new Vector3(Mathf.Sin(a) * r, 0.05f, Mathf.Cos(a) * r);
            _tip.transform.localScale = new Vector3(size, size, size);
            HeartFx.Paint(_tip, HeartFx.A(Color.white, 0.95f * hurry));
            _tip.enabled = left > 0.002f;
            _floor.transform.SetPositionAndRotation(g - Vector3.up * 0.03f, Quaternion.Euler(0f, _time * 20f, 0f));
            _floor.transform.localScale = new Vector3(r * 0.96f, 1f, r * 0.96f);
            HeartFx.Paint(_floor, HeartFx.A(tint, 0.16f * hurry));
        }
    }
}
