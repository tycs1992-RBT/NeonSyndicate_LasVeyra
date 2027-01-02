using System.Collections.Generic;
using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using G = NeonSyndicate.GreatShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// The light and effects of the great battle Heartfall: the sky that tears, the falling shard, the ward, the wave lines,
    /// the song of an anchor, the threads of the Wardens, the flood, the wind, the strings, the beam and the end. Looks only:
    /// nothing here deals damage or decides anything. Short things are pooled pieces of BigKit (owner 5) and end by themselves;
    /// things that live long (dome, thread, flood, wind, string, beam, the ring of a fallen fighter) are pooled objects that
    /// the caller steers and ends. Every number of the look sits in HeartFxRules.
    /// </summary>
    public static partial class HeartFx
    {
        internal const int Mine = 5;
        private static readonly int BaseId = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color"), TintId = Shader.PropertyToID("_TintColor");

        private static Transform _root;
        private static MaterialPropertyBlock _block;
        private static int _seed, _warm;
        private static readonly Stack<HeartDome> _domes = new Stack<HeartDome>();
        private static readonly Stack<HeartThread> _threads = new Stack<HeartThread>();
        private static readonly Stack<HeartFlood> _floods = new Stack<HeartFlood>();
        private static readonly Stack<HeartWind> _winds = new Stack<HeartWind>();
        private static readonly Stack<HeartString> _strings = new Stack<HeartString>();
        private static readonly Stack<HeartBeam> _beams = new Stack<HeartBeam>();
        private static readonly Stack<HeartDown> _downs = new Stack<HeartDown>();

        /// <summary>Takes every piece away and forgets every pool (they went with the scene). Call it from Game.ResetStatics.</summary>
        public static void ResetStatics()
        {
            try { K.Clear(Mine); } catch (System.Exception) { }
            _root = null;
            _farLine = null;
            _soft = null;
            _block = null;
            _seed = 0;
            _warm = 0;
            _domes.Clear();
            _threads.Clear();
            _floods.Clear();
            _winds.Clear();
            _strings.Clear();
            _beams.Clear();
            _downs.Clear();
            ResetAct4();
            ResetClose();
            ResetEnd();
            ResetDebug();
        }

        /// <summary>Makes the meshes and materials ahead, a few each frame, so the first effect of the battle does not hitch.</summary>
        public static void Warm()
        {
            if (Root == null) return;
            if (_warm == 0) _warm = 1;
        }

        /// <summary>One step of warming: two or three meshes or materials a frame.</summary>
        private static void StepWarm()
        {
            if (_warm <= 0 || _warm > 9) return;
            try
            {
                Mesh m;
                Material mat;
                switch (_warm)
                {
                    case 1: m = HeartShapes.Disc(); m = HeartShapes.Tear(); mat = BattleFx.LineMat; break;
                    case 2: m = HeartShapes.Petal(); m = HeartShapes.Wall(); mat = BigMats.Fire(false); break;
                    case 3: m = S.Column(); m = S.Teeth(); m = S.Crest(); mat = BigMats.Fire(true); break;
                    case 4: m = S.Crack(); m = S.Ball(); m = HeartShapes.Glow(); mat = Soft; m = G.Swirl(); m = G.Gale(); break;
                    case 5: m = BattleFx.HeartShard(0); mat = BattleFx.HeartStone(); break;
                    case 6: m = S.Block(); m = S.Pane(); mat = Bronze; mat = Earth; break;
                    case 7: mat = BattleFx.DarkMat; mat = BattleFx.DotMat; m = S.Crown(); break;
                    case 8: m = S.Bolt(); m = BondFxShapes.Hoop(); mat = BigMats.Lit(WarFamily.Glass); break;
                    default: mat = BigMats.Stone(WarFamily.Void); break;
                }
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: warming failed: " + e.Message); }
            _warm++;
        }

        /// <summary>The object every Heartfall thing hangs under. It is made again when the scene took it away.</summary>
        internal static Transform Root
        {
            get
            {
                if (_root == null)
                {
                    Transform battle = BattleFx.Root;
                    if (battle == null) return null;
                    GameObject go = new GameObject("Heartfall effects");
                    go.transform.SetParent(battle, false);
                    go.AddComponent<HeartFxRunner>();
                    _root = go.transform;
                    _domes.Clear(); _threads.Clear(); _floods.Clear(); _winds.Clear(); _strings.Clear(); _beams.Clear(); _downs.Clear();
                }
                return _root;
            }
        }

        /// <summary>One frame of everything that is not a pooled piece or an object of its own. Called by the runner.</summary>
        internal static void Step(float dt)
        {
            StepWarm();
            try { StepGrasp(dt); } catch (System.Exception e) { Log.Warn("Heartfall effects: grasp failed: " + e.Message); }
            try { StepDebug(dt); } catch (System.Exception e) { Log.Warn("Heartfall effects: debug failed: " + e.Message); }
            try { HeartSky.Step(dt); } catch (System.Exception e) { Log.Warn("Heartfall sky failed: " + e.Message); }
        }

        // ------------------------------------------------------------------ small tools

        internal static Material Line { get { return BattleFx.LineMat; } }

        /// <summary>The same light for long lines that may pass right before the eye: nearer than five metres it fades away.</summary>
        internal static Material FarLine
        {
            get
            {
                if (_farLine != null) return _farLine;
                Material from = Line;
                if (from == null || !from.HasProperty("_Close")) return from;
                _farLine = new Material(from) { name = "Heart far line" };
                _farLine.SetFloat("_Close", 5f);
                return _farLine;
            }
        }

        /// <summary>The same light for round things: a face seen from its edge fades, so a ball of light has a soft rim.</summary>
        internal static Material Soft
        {
            get
            {
                if (_soft != null) return _soft;
                Material from = Line;
                if (from == null || !from.HasProperty("_Sheet")) return from;
                _soft = new Material(from) { name = "Heart soft light" };
                _soft.SetFloat("_Sheet", -1f);
                return _soft;
            }
        }

        private static Material _farLine, _soft;

        /// <summary>Old bronze for plates that fly off.</summary>
        internal static Material Bronze { get { Material m = Mats.UhCopper; return m != null ? m : BigMats.Stone(WarFamily.Ember); } }

        /// <summary>Earth and stone thrown up by a foot or a fist.</summary>
        internal static Material Earth { get { Material m = Mats.UhRock(0); return m != null ? m : BigMats.Stone(WarFamily.Glass); } }

        internal static Color A(Color c, float alpha) { return new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha)); }

        /// <summary>A number from 0 to 1, new each call, without the engine's dice (so pictures repeat).</summary>
        internal static float Dice() { return K.Rnd(++_seed * 7 + 3); }

        internal static Vector3 Flat(Vector3 d)
        {
            d.y = 0f;
            return d.sqrMagnitude < 1e-6f ? Vector3.forward : d.normalized;
        }

        internal static Vector3 Ring(float radians) { return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians)); }

        /// <summary>The ground under a point, looked for from far above to far below. False when there is none.</summary>
        internal static bool GroundFar(Vector3 p, float up, float down, out Vector3 hit)
        {
            RaycastHit h;
            if (Physics.Raycast(p + Vector3.up * up, Vector3.down, out h, up + down, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                hit = h.point;
                return true;
            }
            hit = p;
            return false;
        }

        /// <summary>Gives one renderer a colour of its own without a material of its own.</summary>
        internal static void Paint(Renderer r, Color c)
        {
            if (r == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            // The shared light materials carry a gain of 1.5 in their own colour; a block replaces it, so it is put back here.
            Color lit = new Color(c.r * 1.5f, c.g * 1.5f, c.b * 1.5f, c.a);
            _block.SetColor(BaseId, lit);
            _block.SetColor(ColorId, lit);
            _block.SetColor(TintId, lit);
            r.SetPropertyBlock(_block);
        }

        /// <summary>A line of light in world space with the shared line material.</summary>
        internal static LineRenderer NewLine(Transform parent, string name, int points, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = Line;
            l.useWorldSpace = true;
            l.positionCount = points;
            l.widthMultiplier = width;
            l.numCapVertices = 2;
            l.numCornerVertices = 0;
            l.alignment = LineAlignment.View;
            l.textureMode = LineTextureMode.Stretch;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            return l;
        }

        /// <summary>A light without shadows that belongs to one effect.</summary>
        internal static Light NewLight(Transform parent, string name, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            l.range = range;
            l.intensity = 0f;
            l.enabled = false;
            return l;
        }

        private static T Take<T>(Stack<T> free, string name) where T : MonoBehaviour
        {
            Transform root = Root;
            if (root == null) return null;
            while (free.Count > 0)
            {
                T old = free.Pop();
                if (old != null) { old.gameObject.SetActive(true); return old; }
            }
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            return go.AddComponent<T>();
        }

        internal static void Give(HeartDome x) { if (x != null) { x.gameObject.SetActive(false); _domes.Push(x); } }
        internal static void Give(HeartThread x) { if (x != null) { x.gameObject.SetActive(false); _threads.Push(x); } }
        internal static void Give(HeartFlood x) { if (x != null) { x.gameObject.SetActive(false); _floods.Push(x); } }
        internal static void Give(HeartWind x) { if (x != null) { x.gameObject.SetActive(false); _winds.Push(x); } }
        internal static void Give(HeartString x) { if (x != null) { x.gameObject.SetActive(false); _strings.Push(x); } }
        internal static void Give(HeartBeam x) { if (x != null) { x.gameObject.SetActive(false); _beams.Push(x); } }
        internal static void Give(HeartDown x) { if (x != null) { x.gameObject.SetActive(false); _downs.Push(x); } }

        /// <summary>One flash of the whole screen (never more than three in ten seconds, a soft edge with reduced effects).</summary>
        internal static void Flash(Color a, Color b, float seconds)
        {
            try { BattleFx.ScreenFlash(a, b, seconds); } catch (System.Exception) { }
        }

        /// <summary>Shakes the camera; half as much with reduced effects (the camera itself takes off more).</summary>
        internal static void Shake(float amount)
        {
            if (Game.Cam == null) return;
            Game.Cam.Shake(BattleFx.Calm ? amount * 0.5f : amount);
        }

        /// <summary>A beam of light from a point along a way: a wide body with a torn rim and a hot core.</summary>
        internal static void Ray(float delay, Vector3 from, Vector3 way, float length, float width, float move, float hold, float outT, Color body, Color core, float flick)
        {
            Quaternion rot = K.Along(way);
            float w = width / 2.4f;
            K.Add(S.Column(), BigMats.Fire(false), delay, K.Stay, from, from, move, hold, outT, K.Thin, new Vector3(w, length, w), rot, body);
            K.From(new Vector3(w * 0.3f, length, w * 0.3f));
            if (flick > 0f) K.Flicker(flick);
            K.Add(S.Column(), BigMats.Fire(true), delay, K.Stay, from, from, move, hold, outT * 0.8f, K.Thin, new Vector3(w * 0.4f, length, w * 0.4f), rot, core);
            K.From(new Vector3(w * 0.1f, length, w * 0.1f));
            if (flick > 0f) K.Flicker(flick * 1.4f);
        }

        /// <summary>A thin line that warns: it flickers for its time and is gone when the blow comes.</summary>
        internal static void WarnRay(Vector3 from, Vector3 to, float seconds, Color c)
        {
            Vector3 way = to - from;
            float len = way.magnitude;
            if (len < 0.1f) return;
            float w = R.WarnLine / 2.4f;
            K.Add(S.Column(), Line, 0f, K.Stay, from, from, Mathf.Min(0.2f, seconds * 0.3f), Mathf.Max(0.02f, seconds * 0.7f - 0.02f), 0.02f, K.Hide, new Vector3(w * 2.5f, len, w * 2.5f), K.Along(way), c);
            K.From(new Vector3(w, len * 0.1f, w));
            K.Flicker(0.35f);
        }

        /// <summary>Dust that stands up in a ring and is carried on: the crest of fire in the colour of earth, with light under it.</summary>
        internal static void DustRing(Vector3 at, float from, float to, float height, float delay, float seconds, Color light, float dust)
        {
            K.Add(S.Crest(), BigMats.Fire(false), delay, K.Stay, at, at, seconds, 0f, 0.35f, K.Fade, new Vector3(to, height, to), Quaternion.identity, A(R.Dust, dust));
            K.From(new Vector3(from, height * 0.5f, from));
            K.Add(S.Crest(), BigMats.Fire(false), delay + 0.04f, K.Stay, at, at, seconds, 0f, 0.45f, K.Fade, new Vector3(to * 0.96f, height * 0.55f, to * 0.96f), Quaternion.Euler(0f, 37f, 0f), A(R.Dust * 0.8f, dust * 0.8f));
            K.From(new Vector3(from * 0.96f, height * 0.2f, from * 0.96f));
            K.Add(S.Teeth(), Line, delay, K.Stay, at, at, seconds, 0f, 0.25f, K.Fade, new Vector3(to, 1f, to), Quaternion.identity, light);
            K.From(new Vector3(from, 1f, from));
        }
    }
}
