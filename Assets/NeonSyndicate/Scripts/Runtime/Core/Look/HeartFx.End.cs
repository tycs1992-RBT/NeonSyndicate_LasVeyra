using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>The end of the battle (the heart breaks) and the close calls: the ring of the fallen, the Rally edge, the joined line.</summary>
    public static partial class HeartFx
    {
        private const string RallyKey = "heart rally";

        private static Vector3 _endHeart, _endGround;
        private static bool _rallyOn, _rallyHooked;
        private static float _rallyShown;
        private static WarFamily _rallyFamily;

        private static void ResetEnd()
        {
            _endHeart = _endGround = _shardTo = _shardDir = Vector3.zero;
        }

        private static void ResetClose()
        {
            _rallyOn = false;
            _rallyHooked = false;
            _rallyShown = 0f;
            _rallyFamily = WarFamily.Ember;
        }

        /// <summary>One limb of the fallen giant goes up in light: a gold puff, sparks that rise.</summary>
        internal static void LimbToLight(Vector3 at, float big)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                // A round ball and never a big one: a wide one is a flat disc of colour across the picture.
                float wide = Mathf.Min(2.4f, 1.3f * big);
                K.Add(HeartShapes.Glow(), Soft, 0f, K.Stay, at, at + Vector3.up * 1.5f, 0.1f, 0.05f, 0.4f, K.Swell, Vector3.one * wide, Quaternion.identity, A(R.HeartGold, 0.3f));
                K.From(Vector3.one * (0.35f * wide));
                K.At(0f, K.CueMotes, WarFamily.Ember, at, Vector3.up * 6f, 0.2f, BattleFx.Calm ? 5 : 11);
                K.At(0.1f, K.CueGlint, WarFamily.Ember, at + Vector3.up, Vector3.zero, 22f * big, 3);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: a limb to light failed: " + e.Message); }
        }

        /// <summary>
        /// The end, about ten seconds: 0.0 s a white frame. 0.6 s the heart cracks and gold light shoots out of it in every
        /// direction. 1.5 s the crown sheds its light, the body goes dark from the head down. 3.8, 4.5 and 5.2 s three heavy
        /// impacts on the ground. 6.0 s the tear in the sky closes like an eye and one piece of the heart drifts down.
        /// </summary>
        public static void HeartBreaks(Vector3 heart, Vector3 crown)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                _endHeart = heart;
                Vector3 g;
                if (!GroundFar(heart, 2f, 60f, out g)) g = heart + Vector3.down * 7f;
                _endGround = g;
                Color gold = A(R.HeartGold, 0.95f), white = A(Color.white, 1f);
                Flash(Color.white, Color.white, 0.6f);
                // 0.6 s: the crack. A white heart, a ring, and rays of gold in every direction, long and short.
                float t = 0.6f;
                K.Add(HeartShapes.Glow(), Soft, t, K.Stay, heart, heart, 0.08f, 0.1f, 0.55f, K.Swell, Vector3.one * 3.2f, Quaternion.identity, white);
                K.From(Vector3.one * 0.8f);
                K.At(t, K.CueRing, WarFamily.Glass, heart, Vector3.up, 12f, 1);
                K.At(t, K.CueRing, WarFamily.Ember, heart, Vector3.forward, 9f, 1);
                K.At(t, K.CueGlint, WarFamily.Ember, heart, Vector3.zero, 120f, 12);
                int rays = BattleFx.Calm ? 7 : 13;
                for (int i = 0; i < rays; i++)
                {
                    // Spread over the whole ball, a little more upward than downward.
                    float y = 1f - 2f * (i + 0.5f) / rays, a = i * 2.39996f, flat = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                    Vector3 d = new Vector3(Mathf.Cos(a) * flat, y * 0.8f + 0.25f, Mathf.Sin(a) * flat).normalized;
                    float len = 22f + 30f * K.Rnd(i * 5 + 11), wide = 0.9f + 1.4f * K.Rnd(i * 3 + 4);
                    Ray(t + 0.03f * i, heart, d, len, wide, 0.12f, 0.5f + 0.5f * K.Rnd(i + 2), 0.9f, gold, white, 0.3f);
                    if (i % 3 == 0) K.At(t + 0.03f * i, K.CueShards, WarFamily.Ember, heart + d * 2f, d * 16f, 0.3f, 5);
                }
                K.At(t, K.CueMotes, WarFamily.Ember, heart, Vector3.up * 9f, 0.3f, 24);
                // 1.5 s: the crown lets go; what light was in the head runs down into the heart and is gone.
                Vector3 down = heart - crown;
                K.At(1.5f, K.CueShards, WarFamily.Void, crown, Vector3.down * 4f, 0.6f, 8);
                K.At(1.7f, K.CueShards, WarFamily.Void, crown, new Vector3(3f, -2f, 1f), 0.5f, 6);
                K.At(1.5f, K.CueInward, WarFamily.Void, crown, Vector3.up, 6f, 12);
                if (down.sqrMagnitude > 1f)
                {
                    K.Add(S.Column(), BigMats.Fire(false), 1.5f, K.Stay, crown, crown, 1.2f, 0.1f, 0.8f, K.Thin, new Vector3(0.8f, down.magnitude, 0.8f), K.Along(down), A(R.HeartViolet, 0.7f));
                    K.From(new Vector3(0.8f, 0.5f, 0.8f));
                    K.Flicker(0.5f);
                }
                // 3.8, 4.5, 5.2 s: it breaks on the ground in three heavy impacts, each a little farther out.
                Vector3 fwd = Flat(heart - crown);
                for (int i = 0; i < 3; i++)
                {
                    float ti = 3.8f + 0.7f * i;
                    Vector3 p = K.G(g + fwd * (4f + 7f * i) + Vector3.Cross(Vector3.up, fwd) * ((i - 1) * 6f));
                    DustRing(p, 3f, 24f - 3f * i, 5f, ti, 0.7f, A(R.HeartGold, 0.5f), 0.9f);
                    PetUnleashFx.Cracks(WarFamily.Ember, p, 14f, ti, 0.3f, 3f, 0.6f);
                    K.At(ti, K.CueShards, WarFamily.Void, p + Vector3.up, Vector3.up * 14f, 0.6f, BattleFx.Calm ? 5 : 10);
                    K.At(ti, K.CueGlint, WarFamily.Ember, p + Vector3.up * 3f, Vector3.zero, 40f, 6);
                    K.Call(ti, _endImpact);
                }
                // 6.0 s: the sky closes, and one piece of the heart drifts down to where the chest will stand.
                K.Call(6.0f, _endSky);
                Vector3 rest = g + Vector3.up * 1.1f, start = heart + Vector3.up * 2f;
                K.Add(BattleFx.HeartShard(3), BattleFx.HeartStone(), 6.0f, K.Fly, start, rest, 3.4f, 0.5f, 0.3f, K.Shrink, Vector3.one * 1.5f, Quaternion.Euler(12f, 0f, 8f), Color.white);
                K.Spin(Vector3.up, 80f);
                K.Add(HeartShapes.Glow(), Soft, 6.0f, K.Fly, start, rest, 3.4f, 0.5f, 0.6f, K.Swell, Vector3.one * 1.5f, Quaternion.identity, A(R.HeartGold, 0.6f));
                K.Flicker(0.2f);
                K.Add(S.Column(), BigMats.Fire(true), 6.0f, K.Fly, start, rest, 3.4f, 0.5f, 0.8f, K.Thin, new Vector3(0.22f, 30f, 0.22f), Quaternion.identity, A(R.WhiteGold, 0.5f));
                for (int i = 0; i < 5; i++) K.At(6.2f + 0.6f * i, K.CueMotes, WarFamily.Ember, Vector3.Lerp(start, rest, i / 5f), Vector3.down * 2f, 0.16f, 6);
                K.At(9.4f, K.CueRing, WarFamily.Ember, g + Vector3.up * 0.1f, Vector3.up, 5f, 1);
                PetUnleashFx.Cracks(WarFamily.Ember, g, 5f, 9.4f, 0.4f, 2f, 0.7f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: the end failed: " + e.Message); }
        }

        private static readonly System.Action _endImpact = EndImpact, _endSky = EndSky;

        private static void EndImpact() { Shake(0.9f); }

        private static void EndSky() { HeartSky.CloseWound(2.5f); }

        // ------------------------------------------------------------------ close calls

        /// <summary>A ring round a fighter on the ground that empties: set Left (1..0), then Rise() or Gone().</summary>
        public static HeartDown Down(Transform who, WarFamily f)
        {
            HeartDown x = null;
            if (who == null) return null;
            try
            {
                x = Take(_downs, "Heart down");
                if (x != null) x.Begin(who, f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: down ring failed: " + e.Message); }
            return x;
        }

        /// <summary>A thin gold edge of broken light round the screen while it is on (drawn on the HUD, a few rectangles).</summary>
        public static void Rally(bool on, WarFamily f)
        {
            _rallyOn = on;
            _rallyFamily = f;
            if (on && !_rallyHooked)
            {
                _rallyHooked = true;
                try { HudOverlays.Register(RallyKey, DrawRally); } catch (System.Exception e) { Log.Warn("Heartfall effects: rally edge failed: " + e.Message); }
            }
        }

        private static void DrawRally(float w, float h)
        {
            _rallyShown = Mathf.MoveTowards(_rallyShown, _rallyOn ? 1f : 0f, Time.unscaledDeltaTime * (_rallyOn ? 3f : 2f));
            if (_rallyShown <= 0.004f) return;
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime, pulse = 0.78f + 0.22f * Mathf.Sin(now * 6.5f);
            Color gold = Color.Lerp(R.HeartGold, BattleFx.Hot(_rallyFamily), 0.25f), old = GUI.color;
            GUI.color = new Color(gold.r, gold.g, gold.b, R.RallyEdge * _rallyShown * pulse);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), UIKit.Vignette);
            // Broken light: short bright strokes along the four edges that come and go, never a whole frame.
            int strokes = BattleFx.Calm ? 0 : 18;
            for (int i = 0; i < strokes; i++)
            {
                float life = Mathf.Sin(now * (1.3f + 2.2f * K.Rnd(i * 3 + 1)) + i * 1.7f);
                if (life <= 0f) continue;
                float a = life * life * _rallyShown * 0.8f, along = K.Rnd(i * 5 + 2), len = 60f + 200f * K.Rnd(i * 7 + 3), inset = 5f + 12f * K.Rnd(i * 11 + 4), thick = 1.5f + 2f * K.Rnd(i * 13 + 5);
                int edge = i & 3;
                Rect r;
                if (edge == 0) r = new Rect(along * (w - len), inset, len, thick);
                else if (edge == 1) r = new Rect(along * (w - len), h - inset - thick, len, thick);
                else if (edge == 2) r = new Rect(inset, along * (h - len), thick, len);
                else r = new Rect(w - inset - thick, along * (h - len), thick, len);
                GUI.color = new Color(1f, 0.93f, 0.72f, a);
                GUI.DrawTexture(r, UIKit.White);
            }
            GUI.color = old;
        }

        /// <summary>A thin line flashes between two fighters when one sets off the other's mark: each half in its own light, a spark where they meet.</summary>
        public static void Joined(Vector3 a, Vector3 b, WarFamily fa, WarFamily fb)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                Vector3 way = b - a;
                float len = way.magnitude;
                if (len < 0.3f) return;
                Vector3 mid = (a + b) * 0.5f;
                float w = 0.06f;
                K.Add(S.Column(), Line, 0f, K.Stay, a, a, 0.07f, 0.10f, 0.28f, K.Thin, new Vector3(w, len * 0.5f, w), K.Along(way), K.Light(fa, 1f, true));
                K.From(new Vector3(w, 0.1f, w));
                K.Add(S.Column(), Line, 0f, K.Stay, b, b, 0.07f, 0.10f, 0.28f, K.Thin, new Vector3(w, len * 0.5f, w), K.Along(-way), K.Light(fb, 1f, true));
                K.From(new Vector3(w, 0.1f, w));
                K.Add(HeartShapes.Glow(), Soft, 0.06f, K.Stay, mid, mid, 0.05f, 0.04f, 0.25f, K.Swell, Vector3.one * 0.9f, Quaternion.identity, A(Color.white, 1f));
                K.From(Vector3.one * 0.2f);
                K.At(0.06f, K.CueShards, fa, mid, (Vector3.up + way.normalized).normalized * 5f, 0.06f, 3);
                K.At(0.06f, K.CueShards, fb, mid, (Vector3.up - way.normalized).normalized * 5f, 0.06f, 3);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: joined line failed: " + e.Message); }
        }
    }
}
