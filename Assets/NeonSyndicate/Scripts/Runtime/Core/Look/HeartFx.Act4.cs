using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using G = NeonSyndicate.GreatShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>Act 4, the Titan: flood, wind, strings, the heart beam, lances, shard rain, stomp, grasp and recall.</summary>
    public static partial class HeartFx
    {
        private const int Grasps = 4;
        private static readonly Transform[] _graspPalm = new Transform[Grasps];
        private static readonly MeshRenderer[] _graspHoop = new MeshRenderer[Grasps], _graspInner = new MeshRenderer[Grasps];
        private static readonly float[] _graspT = new float[Grasps], _graspWarn = new float[Grasps], _graspRadius = new float[Grasps];
        private static readonly bool[] _graspOn = new bool[Grasps];

        private static void ResetAct4()
        {
            for (int i = 0; i < Grasps; i++)
            {
                _graspPalm[i] = null;
                _graspHoop[i] = null;
                _graspInner[i] = null;
                _graspOn[i] = false;
                _graspT[i] = 0f;
            }
        }

        /// <summary>
        /// The flood of light. Set Warn (0..1) and the ground glows from the centre outward; set Level (0..1) and the glowing
        /// flood stands up to 1.2 m deep with wave arms and foam of light. Tint is its colour. End() lets it sink and frees it.
        /// </summary>
        public static HeartFlood Flood(Vector3 centre, float radius)
        {
            HeartFlood x = null;
            try
            {
                x = Take(_floods, "Heart flood");
                if (x != null) x.Begin(centre, Mathf.Max(2f, radius));
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: flood failed: " + e.Message); }
            return x;
        }

        /// <summary>A column of rising wind and light that lifts people. Power (0..1) is how strong it blows. End() frees it.</summary>
        public static HeartWind Wind(Vector3 at, float radius, float height)
        {
            HeartWind x = null;
            try
            {
                x = Take(_winds, "Heart wind");
                if (x != null) x.Begin(at, Mathf.Max(0.5f, radius), Mathf.Max(2f, height));
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: wind failed: " + e.Message); }
            return x;
        }

        /// <summary>
        /// A taut hard line of white gold light from a point in the ground to a place on a body (offset in the body's own
        /// space). Strain (0..1) while the Link cuts it, Cut() and it whips away with sparks, End() takes it away quietly.
        /// </summary>
        public static HeartString String(Vector3 ground, Transform body, Vector3 offset)
        {
            HeartString x = null;
            try
            {
                x = Take(_strings, "Heart string");
                if (x != null) x.Begin(ground, body, offset);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: string failed: " + e.Message); }
            return x;
        }

        /// <summary>
        /// The heart beam. Aim(from, dir) every frame, Warn (0..1) is the thin line and the light that builds, Fire = true the
        /// whole beam with a burnt track on the ground, End() frees it.
        /// </summary>
        public static HeartBeam Beam(float length, float width)
        {
            HeartBeam x = null;
            try
            {
                x = Take(_beams, "Heart beam");
                if (x != null) x.Begin(Mathf.Max(2f, length), Mathf.Max(0.2f, width));
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: beam failed: " + e.Message); }
            return x;
        }

        /// <summary>A thin line for warn seconds, then a lance of light strikes along it and breaks the ground where it ends.</summary>
        public static void Lance(Vector3 from, Vector3 to, float warn, float width)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                Vector3 way = to - from;
                float len = way.magnitude;
                if (len < 0.2f) return;
                warn = Mathf.Max(0.05f, warn);
                width = Mathf.Max(0.3f, width);
                Vector3 dir = way / len;
                WarnRay(from, to, warn, A(R.WhiteGold, 0.75f));
                // A small sign where it will land, so the place reads from above too.
                K.Add(S.Teeth(), Line, 0f, K.Stay, to + Vector3.up * 0.06f, to + Vector3.up * 0.06f, warn, 0f, 0.05f, K.Hide, new Vector3(width * 0.5f, 1f, width * 0.5f), Quaternion.identity, A(R.WhiteGold, 0.8f));
                K.From(new Vector3(width * 1.6f, 1f, width * 1.6f));
                // The lance: it shoots down the line, stands a blink and thins away.
                Ray(warn, from, dir, len, width, 0.05f, R.LanceStand, 0.28f, A(R.HeartGold, 0.95f), A(Color.white, 1f), 0.2f);
                K.Add(S.Lance(), BigMats.Lit(WarFamily.Glass), warn, K.Fly, from, to - dir * (width * 1.2f), 0.06f, 0.10f, 0.3f, K.Scatter, new Vector3(width * 0.8f, width * 3.2f, width * 0.8f), K.Along(dir), Color.white);
                K.Via(Vector3.up * 5f - dir * 3f);
                PetUnleashFx.Cracks(WarFamily.Ember, to, width * 1.8f, warn + 0.04f, 0.1f, 0.7f, 0.9f);
                K.At(warn + 0.04f, K.CueRing, WarFamily.Glass, to + Vector3.up * 0.1f, Vector3.up, width * 1.6f, 1);
                K.At(warn + 0.04f, K.CueShards, WarFamily.Glass, to + Vector3.up * 0.2f, (Vector3.up * 1.4f - dir).normalized * 9f, 0.16f, BattleFx.Calm ? 4 : 8);
                K.At(warn + 0.04f, K.CueGlint, WarFamily.Ember, to + Vector3.up * 1.2f, Vector3.zero, 14f, 6);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: lance failed: " + e.Message); }
        }

        /// <summary>A circle on the ground that fills for warn seconds, then a shard from above strikes in it.</summary>
        public static void RainCircle(Vector3 at, float radius, float warn)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                radius = Mathf.Max(0.5f, radius);
                warn = Mathf.Max(0.1f, warn);
                Vector3 g = K.G(at), lift = g + Vector3.up * 0.06f;
                // The rim stands the whole time, the inside fills: when it is full, it lands.
                K.Add(S.Teeth(), Line, 0f, K.Stay, lift, lift, 0.12f, warn - 0.12f, 0.1f, K.Fade, new Vector3(radius, 1f, radius), Quaternion.identity, A(R.HeartGold, 0.95f));
                K.From(new Vector3(radius * 1.25f, 1f, radius * 1.25f));
                K.Add(HeartShapes.Disc(), Line, 0f, K.Stay, lift, lift, warn, 0f, 0.1f, K.Fade, new Vector3(radius, 1f, radius), Quaternion.identity, A(R.HeartViolet, 0.40f));
                K.From(new Vector3(radius * 0.05f, 1f, radius * 0.05f));
                K.Add(S.Crack(), Line, warn * 0.5f, K.Stay, lift, lift, warn * 0.5f, 0f, 0.3f, K.Fade, new Vector3(radius * 0.9f, 1f, radius * 0.9f), Quaternion.Euler(0f, Dice() * 360f, 0f), A(R.HeartGold, 0.7f));
                K.From(new Vector3(radius * 0.1f, 1f, radius * 0.1f));
                // The shard: it is seen only in its last quarter second, with a streak of light behind it.
                float fall = Mathf.Min(0.28f, warn * 0.5f), size = R.RainShard * Mathf.Clamp(radius / 2f, 0.6f, 1.6f);
                Vector3 lean = new Vector3((Dice() - 0.5f) * 0.3f, 1f, (Dice() - 0.5f) * 0.3f).normalized, top = g + lean * R.RainFrom;
                K.Add(BattleFx.HeartShard((int)(Dice() * 4f)), BattleFx.HeartStone(), warn - fall, K.Fly, top, g - lean * (size * 0.25f), fall, 0.04f, 0.02f, K.Hide, Vector3.one * size, K.Along(-lean) * Quaternion.Euler(0f, Dice() * 360f, 0f), Color.white);
                K.Add(S.Column(), BigMats.Fire(true), warn - fall, K.Fly, top, g, fall, 0.05f, 0.25f, K.Thin, new Vector3(radius * 0.12f, 20f, radius * 0.12f), K.Along(lean), A(R.HeartGold, 0.9f));
                // It lands.
                K.Add(S.Column(), BigMats.Fire(false), warn, K.Stay, g, g, 0.08f, 0.12f, 0.4f, K.Thin, new Vector3(radius * 0.32f, 9f, radius * 0.32f), Quaternion.identity, A(R.HeartViolet, 0.85f));
                K.From(new Vector3(radius * 0.1f, 3f, radius * 0.1f));
                PetUnleashFx.Cracks(WarFamily.Void, g, radius * 1.3f, warn, 0.12f, 1.2f, 0.9f);
                DustRing(g, radius * 0.3f, radius * 1.25f, 1.6f, warn, 0.3f, A(R.HeartGold, 0.8f), 0.6f);
                K.At(warn, K.CueShards, WarFamily.Void, g + Vector3.up * 0.4f, Vector3.up * 11f, 0.26f, BattleFx.Calm ? 5 : 10);
                K.At(warn, K.CueGlint, WarFamily.Void, g + Vector3.up * 1.5f, Vector3.zero, 16f, 6);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: rain circle failed: " + e.Message); }
        }

        /// <summary>The ring of a foot or a fist: the earth breaks, stones fly, dust stands up and runs outward.</summary>
        public static void Stomp(Vector3 at, float radius)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                radius = Mathf.Max(1f, radius);
                Vector3 g = K.G(at);
                DustRing(g, radius * 0.18f, radius, Mathf.Min(4.5f, 1.2f + radius * 0.3f), 0f, R.StompRun, A(R.PaleGold, 0.55f), 0.85f);
                PetUnleashFx.Cracks(WarFamily.Ember, g, radius * 0.9f, 0f, 0.15f, 1.6f, 0.55f);
                // Slabs of earth that tip up round the foot and stones that are thrown.
                int slabs = BattleFx.Calm ? 5 : 9;
                Material earth = Earth;
                for (int i = 0; i < slabs; i++)
                {
                    float a = (i + Dice() * 0.5f) * Mathf.PI * 2f / slabs, r = radius * (0.22f + 0.2f * Dice()), size = Mathf.Clamp(radius * 0.16f, 0.5f, 2.4f) * (0.7f + 0.6f * Dice());
                    Vector3 d = Ring(a), p = K.G(g + d * r), tip = (Vector3.up + d * 0.9f).normalized;
                    K.Add(S.Block(), earth, 0.02f * i, K.Rise, p - tip * size, p - tip * (size * 0.35f), 0.12f, 0.5f + 0.3f * Dice(), 0.7f, K.Sink, new Vector3(size * 1.5f, size, size * 1.1f), K.Along(tip) * Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f), Color.white);
                    if (i % 2 == 0)
                    {
                        float st = size * 0.45f;
                        K.Add(S.Block(), earth, 0.03f, K.Rise, p, p + Vector3.up * 0.3f, 0.05f, 0f, 1.1f, K.Scatter, Vector3.one * st, Quaternion.Euler(i * 40f, i * 70f, 20f), Color.white);
                        K.Via(d * (4f + 5f * Dice()) + Vector3.up * (7f + 5f * Dice()));
                        K.Spin(new Vector3(0.5f, 0.3f, 0.8f), 260f);
                    }
                }
                K.At(0f, K.CueMotes, WarFamily.Ember, g + Vector3.up * 0.5f, Vector3.up * 5f, 0.2f, BattleFx.Calm ? 6 : 14);
                Shake(Mathf.Clamp(radius * 0.06f, 0.2f, 0.8f));
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: stomp failed: " + e.Message); }
        }

        /// <summary>A closing ring of light round an open hand for warn seconds; it follows the hand and snaps shut at the end.</summary>
        public static void Grasp(Transform palm, float radius, float warn)
        {
            if (palm == null || Root == null) return;
            try
            {
                int slot = 0;
                for (int i = 0; i < Grasps; i++)
                {
                    if (!_graspOn[i]) { slot = i; break; }
                    if (_graspT[i] / Mathf.Max(0.01f, _graspWarn[i]) > _graspT[slot] / Mathf.Max(0.01f, _graspWarn[slot])) slot = i;
                }
                if (_graspHoop[slot] == null)
                {
                    _graspHoop[slot] = BattleFx.Part("Heart grasp " + slot, Root, BondFxShapes.Hoop(), Line);
                    _graspInner[slot] = BattleFx.Part("Heart grasp inner " + slot, Root, S.Teeth(), Line);
                }
                _graspPalm[slot] = palm;
                _graspOn[slot] = true;
                _graspT[slot] = 0f;
                _graspWarn[slot] = Mathf.Max(0.1f, warn);
                _graspRadius[slot] = Mathf.Max(0.5f, radius);
                _graspHoop[slot].gameObject.SetActive(true);
                _graspInner[slot].gameObject.SetActive(true);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: grasp failed: " + e.Message); }
        }

        private static void StepGrasp(float dt)
        {
            for (int i = 0; i < Grasps; i++)
            {
                if (!_graspOn[i]) continue;
                MeshRenderer hoop = _graspHoop[i], inner = _graspInner[i];
                Transform palm = _graspPalm[i];
                _graspT[i] += dt;
                float u = _graspT[i] / _graspWarn[i];
                if (palm == null || hoop == null || inner == null || u >= 1f)
                {
                    if (palm != null && u >= 1f)
                    {
                        K.Owner = Mine;
                        Vector3 p = palm.position;
                        K.Add(HeartShapes.Glow(), Soft, 0f, K.Stay, p, p, 0.06f, 0.04f, 0.25f, K.Swell, Vector3.one * (_graspRadius[i] * 1.1f), Quaternion.identity, A(R.WhiteGold, 0.9f));
                        K.From(Vector3.one * (_graspRadius[i] * 0.3f));
                        K.At(0f, K.CueShards, WarFamily.Glass, p, Vector3.up * 6f, 0.14f, 6);
                    }
                    _graspOn[i] = false;
                    _graspPalm[i] = null;
                    if (hoop != null) hoop.gameObject.SetActive(false);
                    if (inner != null) inner.gameObject.SetActive(false);
                    continue;
                }
                Vector3 at = palm.position, eye = Camera.main != null ? Camera.main.transform.position : at + Vector3.up * 10f;
                Quaternion face = K.Along(eye - at) * Quaternion.Euler(0f, _graspT[i] * 90f, 0f);
                float r = Mathf.Lerp(_graspRadius[i] * 1.9f, _graspRadius[i] * 0.55f, u), beat = 0.75f + 0.25f * Mathf.Sin(_graspT[i] * (10f + 16f * u));
                hoop.transform.SetPositionAndRotation(at, face);
                hoop.transform.localScale = new Vector3(r, r, r);
                Paint(hoop, A(Color.Lerp(R.WhiteGold, Color.white, u), (0.55f + 0.45f * u) * beat));
                // The ball that will be crushed: its edge stands still, so the closing ring is read against it.
                inner.transform.SetPositionAndRotation(at, face);
                inner.transform.localScale = new Vector3(_graspRadius[i], 1f, _graspRadius[i]);
                Paint(inner, A(R.HeartGold, 0.35f + 0.4f * u));
            }
        }

        /// <summary>
        /// A dark ring at the radius closes on the centre for warn seconds, light and dust are drawn in, then a slam.
        /// Ask HeartFxRules.RingRadius(radius, 1, age / warn) for where the ring stands.
        /// </summary>
        public static void Recall(Vector3 centre, float radius, float warn)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                radius = Mathf.Max(4f, radius);
                warn = Mathf.Max(0.3f, warn);
                Vector3 g = K.G(centre), lift = g + Vector3.up * 0.08f;
                // The dark band with a thin violet edge, and a second fainter one behind it.
                K.Add(S.Teeth(), BattleFx.DarkMat, 0f, K.Stay, lift, lift, warn, 0f, 0.1f, K.Fade, new Vector3(1f, 1f, 1f), Quaternion.identity, new Color(0.04f, 0.01f, 0.09f, 0.9f));
                K.From(new Vector3(radius, 1f, radius));
                K.Add(S.Teeth(), Line, 0f, K.Stay, lift + Vector3.up * 0.03f, lift + Vector3.up * 0.03f, warn, 0f, 0.1f, K.Fade, new Vector3(1.03f, 1f, 1.03f), Quaternion.identity, A(R.HeartViolet, 0.85f));
                K.From(new Vector3(radius * 1.03f, 1f, radius * 1.03f));
                K.Add(S.Crest(), BigMats.Fire(false), 0f, K.Stay, lift, lift, warn, 0f, 0.1f, K.Fade, new Vector3(1f, 2.4f, 1f), Quaternion.identity, new Color(0.10f, 0.04f, 0.20f, 0.75f));
                K.From(new Vector3(radius, 2.4f, radius));
                // The floor between the ring and the heart turns toward the centre.
                K.Add(G.Swirl(), Line, 0f, K.Stay, lift, lift, warn, 0f, 0.2f, K.Fade, new Vector3(radius * 0.25f, 1f, radius * 0.25f), Quaternion.identity, A(R.HeartViolet, 0.45f));
                K.From(new Vector3(radius, 1f, radius));
                K.Spin(Vector3.up, -70f);
                // Light and dust are drawn in, faster toward the end.
                int pulls = BattleFx.Calm ? 3 : 6;
                for (int i = 0; i < pulls; i++)
                {
                    float u = (i + 0.5f) / pulls, t = warn * (1f - (1f - u) * (1f - u));
                    K.At(t, K.CueInward, WarFamily.Void, g + Vector3.up * 1.5f, Vector3.up, Mathf.Max(6f, R.RingRadius(radius, 4f, t / warn) * 0.8f), 14);
                }
                // The slam.
                float slam = R.RecallSlam;
                PetUnleashFx.Peak(WarFamily.Void, g, slam, 16f, warn);
                DustRing(g, slam * 0.15f, slam, 3.5f, warn, 0.4f, A(R.HeartViolet, 0.8f), 0.8f);
                K.At(warn, K.CueGlint, WarFamily.Void, g + Vector3.up * 3f, Vector3.zero, 34f, 9);
                K.Call(warn, _slamShake);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: recall failed: " + e.Message); }
        }

        private static readonly System.Action _slamShake = SlamShake;

        private static void SlamShake() { Shake(0.8f); }
    }
}
