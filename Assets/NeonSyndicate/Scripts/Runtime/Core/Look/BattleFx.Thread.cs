using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A thin line of light between two points: an aim line, a tether, the ray of a mechanism. It is soft at its rims, and
    /// beads of light run from the first point to the second, so one sees which way it goes. Set it whenever it changes;
    /// Off gives it back.
    /// </summary>
    public sealed class ThreadLook
    {
        internal BattleFx.ThreadBody Body;

        /// <summary>Shows the line with this width in metres, this colour and this strength (0 nothing, 1 full).</summary>
        public void Set(Vector3 from, Vector3 to, float width, Color color, float power)
        {
            if (Body == null || Body.Root == null) Body = BattleFx.TakeThread(this);
            if (Body != null) Body.Set(from, to, width, color, power);
        }

        /// <summary>Puts the line out and gives its parts back. Set lights it again.</summary>
        public void Off()
        {
            if (Body != null) Body.Free();
            Body = null;
        }
    }

    public static partial class BattleFx
    {
        private const int ThreadCap = 40;
        /// <summary>Metres between two beads, metres a bead runs in a second, and how near to the eye a line has begun to fade.</summary>
        private const float BeadGap = 2.4f, BeadSpeed = 5f, ThreadClose = 5f;

        private static readonly List<ThreadBody> _threads = new List<ThreadBody>();
        private static Material _threadSheath, _threadCore, _threadBeads;
        private static Texture2D _beadPicture;

        private static void ResetThreads()
        {
            _threads.Clear();
            _threadSheath = null;
            _threadCore = null;
            _threadBeads = null;
            _beadPicture = null;
        }

        internal static ThreadBody TakeThread(ThreadLook owner)
        {
            if (Root == null) return null;
            ThreadBody body = null;
            for (int i = 0; i < _threads.Count && body == null; i++) if (_threads[i].Owner == null && _threads[i].Root != null) body = _threads[i];
            if (body == null)
            {
                if (_threads.Count >= ThreadCap) return null;
                body = new ThreadBody();
                _threads.Add(body);
            }
            body.Owner = owner;
            return body;
        }

        /// <summary>The beads run on every line at the same pace, so one material is moved and not each line.</summary>
        private static void StepThreads()
        {
            if (_threadBeads == null) return;
            for (int i = 0; i < _threads.Count; i++)
            {
                if (_threads[i].Owner == null) continue;
                _threadBeads.mainTextureOffset = new Vector2(-Mathf.Repeat(Time.time * BeadSpeed / BeadGap, 1f), 0f);
                return;
            }
        }

        /// <summary>A line of light seen from very near is a wall: it fades before the eye.</summary>
        private static Material Fading(Material m, float metres)
        {
            if (m != null && m.HasProperty("_Close")) m.SetFloat("_Close", metres);
            return m;
        }

        /// <summary>The paint of a line of light with soft rims in one colour, for a line renderer a system keeps itself.</summary>
        internal static Material SoftLine(string name, Color color) { return Fading(LightMat(name, color, BeamSoft), ThreadClose); }

        private static Material ThreadSheath
        {
            get
            {
                if (_threadSheath == null) _threadSheath = Fading(new Material(BeamSheath) { name = "Battle thread sheath" }, ThreadClose);
                return _threadSheath;
            }
        }

        private static Material ThreadCore
        {
            get
            {
                if (_threadCore == null) _threadCore = Fading(new Material(BeamCore) { name = "Battle thread core" }, ThreadClose);
                return _threadCore;
            }
        }

        private static Material ThreadBeads
        {
            get
            {
                if (_threadBeads == null) _threadBeads = Fading(LightMat("Battle thread beads", new Color(1.5f, 1.5f, 1.5f, 1f), BeadPicture), ThreadClose);
                return _threadBeads;
            }
        }

        /// <summary>One bead: a small comet with its head towards the end of the line and a tail behind it.</summary>
        private static Texture2D BeadPicture
        {
            get
            {
                if (_beadPicture != null) return _beadPicture;
                const int along = 64, across = 16;
                _beadPicture = new Texture2D(along, across, TextureFormat.RGBA32, false) { name = "Battle thread bead", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                Color[] dots = new Color[along * across];
                for (int y = 0; y < across; y++)
                {
                    float side = Mathf.Sin((y + 0.5f) / across * Mathf.PI);
                    for (int x = 0; x < along; x++)
                    {
                        float u = (x + 0.5f) / along - 0.70f, shape = u < 0f ? Mathf.Exp(u / 0.13f) : Mathf.Exp(-u * u / 0.0016f);
                        // The tail is thinner than the head.
                        float a = shape * Mathf.Pow(side, u < 0f ? 2f - u * 9f : 2f);
                        dots[y * along + x] = new Color(1f, 1f, 1f, y == 0 || y == across - 1 ? 0f : a);
                    }
                }
                _beadPicture.SetPixels(dots);
                _beadPicture.Apply(false, false);
                return _beadPicture;
            }
        }

        internal sealed class ThreadBody
        {
            public Transform Root;
            public ThreadLook Owner;
            private readonly LineRenderer _sheath, _core, _beads;

            public ThreadBody()
            {
                GameObject go = new GameObject("Thread");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                _sheath = Line("Sheath", 0, ThreadSheath);
                _core = Line("Core", 1, ThreadCore);
                _beads = Line("Beads", 2, ThreadBeads);
                go.SetActive(false);
            }

            private LineRenderer Line(string name, int order, Material mat)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(Root, false);
                LineRenderer l = go.AddComponent<LineRenderer>();
                l.useWorldSpace = true;
                l.sharedMaterial = mat;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.sortingOrder = order;
                l.positionCount = 2;
                return l;
            }

            public void Free()
            {
                Owner = null;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void Set(Vector3 from, Vector3 to, float width, Color color, float power)
            {
                float length = Vector3.Distance(from, to);
                bool shown = length > 0.02f && power > 0.01f;
                if (Root.gameObject.activeSelf != shown) Root.gameObject.SetActive(shown);
                if (!shown) return;
                power = Mathf.Min(power, 1.4f);
                Color deep = PowerFlareRules.Deepen(new Color(color.r, color.g, color.b, 1f)), hot = Color.Lerp(deep, Color.white, 0.5f);
                deep.a = Mathf.Clamp01(0.60f * power);
                hot.a = Mathf.Clamp01(0.62f * power);
                Lay(_sheath, from, to, width * 2.2f + 0.05f, deep);
                Lay(_core, from, to, width * 0.75f + 0.012f, hot);
                bool beads = !Calm;
                if (_beads.enabled != beads) _beads.enabled = beads;
                if (!beads) return;
                hot.a = Mathf.Clamp01(power);
                Lay(_beads, from, to, width * 2.4f + 0.08f, hot);
                _beads.textureScale = new Vector2(length / BeadGap, 1f);
            }

            private static void Lay(LineRenderer l, Vector3 from, Vector3 to, float width, Color c)
            {
                l.SetPosition(0, from);
                l.SetPosition(1, to);
                l.widthMultiplier = width;
                l.startColor = l.endColor = c;
            }
        }
    }
}
