using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The base of a lively place in the city (the Strip, the home court): one root, its people, its lamps that follow the
    /// night, and helpers to put things up. It is built in small steps and leaves without a trace.
    /// </summary>
    public abstract class LookPlace
    {
        public bool Gone { get; private set; }
        protected Transform Root;
        protected readonly List<LookActor> People = new List<LookActor>();
        private readonly List<Light> _lamps = new List<Light>();
        private readonly List<float> _power = new List<float>();
        private readonly List<bool> _always = new List<bool>();
        protected readonly System.Random Rand = new System.Random(System.Environment.TickCount & 0xffff);
        private float _lampNext;
        protected static readonly Color Warm = new Color(1f, 0.66f, 0.34f);

        private float _doneAt = -1f;
        /// <summary>Seconds since the place was finished (0 while it is being built).</summary>
        protected float Fresh { get { return _doneAt < 0f ? 0f : Time.time - _doneAt; } }

        /// <summary>Called when the last step of Build is done.</summary>
        public void Done() { _doneAt = Time.time; }

        /// <summary>Builds the place, one small step per frame.</summary>
        public abstract IEnumerator<int> Build();

        /// <summary>Things that happen while the place stands.</summary>
        protected virtual void Live(float dt, Vector3 player) { }

        public void Tick(float dt, Vector3 player)
        {
            if (Gone || Root == null) return;
            if (Time.time > _lampNext)
            {
                _lampNext = Time.time + 0.4f;
                float night = Game.Atmo != null ? Mathf.Clamp01(Game.Atmo.NightFactor * 1.4f + 0.05f) : 1f;
                for (int i = 0; i < _lamps.Count; i++) if (_lamps[i] != null) _lamps[i].intensity = _power[i] * (_always[i] ? 1f : night);
            }
            Live(dt, player);
        }

        public virtual void Remove()
        {
            if (Gone) return;
            Gone = true;
            for (int i = 0; i < People.Count; i++) LookPeople.Remove(People[i]);
            People.Clear();
            if (Root != null) Object.Destroy(Root.gameObject);
        }

        protected void Begin(string name, Vector3 at, float yaw)
        {
            Root = new GameObject(name).transform;
            Root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        }

        protected Light Lamp(Vector3 world, Color c, float range, float power, bool always = false)
        {
            Light l = LookLifeProps.Lamp(Root, Root.InverseTransformPoint(world), c, range, power);
            _lamps.Add(l);
            _power.Add(power);
            _always.Add(always);
            return l;
        }

        /// <summary>A person at a world position, on the real ground there; null when the budget is full or the place is taken.</summary>
        protected LookActor Person(LookJob job, Vector3 at, float yaw, string who, string[] lines, LookTool tool = LookTool.None, Appearance? look = null, float seat = 0.45f)
        {
            Vector3 g;
            if (LookPeople.Ground(at, at.y + 2.2f, out g) && Mathf.Abs(g.y - at.y) < 0.7f) at = g;
            LookActor a = LookPeople.Spawn(job, at, yaw, look ?? BodyFactory.CivilianLook(Rand), who, lines, tool, seat);
            if (a != null) People.Add(a);
            return a;
        }

        /// <summary>Turns toward a point (degrees).</summary>
        protected static float Toward(Vector3 from, Vector3 to)
        {
            return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        }

        /// <summary>Words on a sign; the face looks along yaw.</summary>
        protected TextMesh Words(Vector3 world, float yaw, float width, string words, float size, Color c)
        {
            Font font = Mats.UIFont;
            if (font == null) return null;
            GameObject go = new GameObject("Words");
            go.transform.SetParent(Root, false);
            go.transform.SetPositionAndRotation(world, Quaternion.Euler(0f, yaw + 180f, 0f));
            TextMesh t = go.AddComponent<TextMesh>();
            t.font = font;
            t.text = words;
            t.fontSize = 64;
            t.characterSize = size;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = c;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = LookMats.Text(font);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LookMats.Fit(t, width);
            return t;
        }

        /// <summary>Glowing tubes in one colour: every pair of points is one tube (in the space of the parent).</summary>
        protected static GameObject Neon(Transform parent, string name, Color c, float power, float radius, params Vector3[] pairs)
        {
            Material m = LookMats.GearGlow(c, power);
            if (m == null) return null;
            MeshBuilder b = new MeshBuilder(1);
            for (int i = 0; i + 1 < pairs.Length; i += 2) b.Limb(0, pairs[i], pairs[i + 1], radius, 6);
            Mesh mesh = b.ToMesh(name);
            GameObject go = Shapes.MeshObject(name, mesh, new[] { m }, parent, false);
            OwnedMeshes.Track(go, mesh);
            return go;
        }

        /// <summary>A soft pool of coloured light painted on the ground.</summary>
        protected GameObject Pool(Vector3 world, float size, Color c)
        {
            GameObject go = Shapes.MeshObject("Light pool", Shapes.QuadMesh, new[] { VehicleModels.UnderglowMaterial(c) }, Root, false);
            Vector3 g;
            if (LookPeople.Ground(world, world.y + 1.5f, out g)) world = g;
            go.transform.SetPositionAndRotation(world + Vector3.up * 0.03f, Quaternion.Euler(90f, 0f, 0f));
            go.transform.localScale = new Vector3(size, size, 1f);
            go.GetComponent<MeshRenderer>().receiveShadows = false;
            return go;
        }

        /// <summary>True when a ball of this radius at a point is inside the camera's view (walls are not counted).</summary>
        public static bool Visible(Vector3 at, float radius)
        {
            Camera cam = Camera.main;
            if (cam == null) return true;
            Transform t = cam.transform;
            Vector3 to = at + Vector3.up - t.position;
            float ahead = Vector3.Dot(to, t.forward);
            if (ahead < -radius) return false;
            float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), side = Mathf.Abs(Vector3.Dot(to, t.right)), up = Mathf.Abs(Vector3.Dot(to, t.up));
            return side < Mathf.Max(0f, ahead) * half * cam.aspect + radius * 1.4f && up < Mathf.Max(0f, ahead) * half + radius * 1.4f;
        }

        /// <summary>True when nothing solid and no other person's post is at a place.</summary>
        protected static bool Empty(Vector3 at, float room, float height)
        {
            if (Physics.CheckBox(at + Vector3.up * (height * 0.5f + 0.35f), new Vector3(room, height * 0.5f, room), Quaternion.identity, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            for (int i = 0; i < Interactable.All.Count; i++)
            {
                Interactable it = Interactable.All[i];
                if (it != null && MathUtil.FlatSqrDistance(it.transform.position, at) < (room + 2f) * (room + 2f)) return false;
            }
            return true;
        }
    }
}
