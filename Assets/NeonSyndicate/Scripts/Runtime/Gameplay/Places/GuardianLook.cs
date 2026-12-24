using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a guardian wears over the body of a captain: a crown on his head, shoulders and a back piece on his chest (so
    /// his arms swing free), a weapon grown over his right forearm, now and then a part of an older boss, and the crystal
    /// seal he stands in until his ward is broken. The parts are made by tools/look/blender/kit_guardians.py and read from
    /// Resources/Look/Kit/guard_*.bytes. Five materials and one light at most. Nothing is allocated after Dress, except
    /// when the Well Warden turns to a family for the first time. Without the look pack he is a captain without a dress.
    /// </summary>
    public sealed class GuardianLook
    {
        private const int Crown = 0, Torso = 1, Arm = 2, Lent = 3, LentToo = 4, Seal = 5, Parts = 6;
        private static readonly string[] Kinds = { "crown", "torso", "arm" };

        private readonly GameObject[] _part = new GameObject[Parts];
        private readonly MeshRenderer[] _rend = new MeshRenderer[Parts];
        private readonly string[][] _slots = new string[Parts][];
        private readonly string[] _name = new string[Parts];
        /// <summary>The materials of each part by family, alive and gone out, made the first time they are asked for.</summary>
        private readonly Material[][][] _lit = new Material[Parts][][];
        private readonly Material[][][] _out = new Material[Parts][][];
        private readonly bool[] _dark = new bool[Parts];
        private Light _light;
        private Transform _chest, _wisp;
        private int _place;
        private WarFamily _family;
        private float _clock;
        private bool _hidden;

        /// <summary>The look keeps nothing between plays: its materials belong to LookKit, Mats and BattleFx, which clear their own.</summary>
        public static void ResetStatics() { }

        /// <summary>True while the seal stands around him.</summary>
        public bool Sealed { get { return _part[Seal] != null && _part[Seal].activeSelf; } }

        /// <summary>Dresses a captain as the guardian of a place. seal is where the crystal seal stands. Never null.</summary>
        public static GuardianLook Dress(NpcController n, int place, WarFamily f, Vector3 seal, float yaw)
        {
            GuardianLook k = new GuardianLook();
            k._place = GuardianRules.Place(place);
            k._family = f;
            for (int i = 0; i < Parts; i++) { k._lit[i] = new Material[4][]; k._out[i] = new Material[4][]; }
            HumanoidRig rig = n != null ? n.Rig : null;
            if (rig == null) return k;
            k._chest = rig.Chest;
            int layer = n.gameObject.layer;
            string file = GuardianRules.File(k._place);
            k.Hang(Crown, "guard_" + file + "_crown", 0, rig.Head, Vector3.zero, Vector3.zero, Vector3.one, layer);
            k.Hang(Torso, "guard_" + file + "_torso", 0, rig.Chest, Vector3.zero, Vector3.zero, Vector3.one, layer);
            k.Hang(Arm, "guard_" + file + "_arm", 0, rig.ForearmR, Vector3.zero, Vector3.zero, Vector3.one, layer);
            // Parts of older bosses (the same numbers as BORROWED in the part script).
            if (k._place == (int)PlaceId.Tide)
            {
                k.Hang(Lent, "boss_castellan_mantle", 1, rig.Chest, new Vector3(0f, 0.16f, 0.02f), new Vector3(0f, 0f, 180f), new Vector3(0.55f, 0.55f, 0.55f), layer);
                k.Hang(LentToo, "boss_castellan_mantle", 1, rig.Chest, new Vector3(0f, 0.16f, 0.02f), new Vector3(0f, 0f, 180f), new Vector3(-0.55f, 0.55f, 0.55f), layer);
            }
            else if (k._place == (int)PlaceId.Cage)
                k.Hang(Lent, "boss_valve_valve", 1, rig.Chest, new Vector3(0f, 0.10f, -0.36f), new Vector3(0f, 180f, 0f), new Vector3(0.5f, 0.5f, 0.5f), layer);
            k.Hang(Seal, "guard_seal", 0, null, seal, new Vector3(0f, yaw, 0f), Vector3.one, layer);
            if (rig.Chest != null)
            {
                GameObject lamp = new GameObject("Guardian light");
                lamp.transform.SetParent(rig.Chest, false);
                lamp.transform.localPosition = new Vector3(0f, 0.15f, 0.35f);
                k._light = lamp.AddComponent<Light>();
                k._light.type = LightType.Point;
                k._light.shadows = LightShadows.None;
                k._light.range = 9f;
                k._light.color = BattleFx.Tint(f);
                k._light.intensity = 1.2f;
            }
            return k;
        }

        private void Hang(int i, string name, int level, Transform bone, Vector3 at, Vector3 turn, Vector3 size, int layer)
        {
            LookPart part = LookMats.On ? LookKit.Get(name) : null;
            if (part == null || part.Levels == null || part.Levels.Length == 0) return;
            if (bone == null && i != Seal) return;
            int l = Mathf.Min(level, part.Levels.Length - 1);
            if (part.Levels[l] == null) return;
            _name[i] = name;
            _slots[i] = part.Slots[l];
            GameObject go = Shapes.MeshObject("Guardian " + name, part.Levels[l], Skin(i, _family, false), bone, true);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(turn);
            go.transform.localScale = size;
            go.layer = layer;
            _part[i] = go;
            _rend[i] = go.GetComponent<MeshRenderer>();
        }

        /// <summary>A saturated light on a dark body, about twice a white wall, so it keeps its colour against a day sky.</summary>
        private static Material Lamp(WarFamily f)
        {
            Color c;
            switch (f)
            {
                case WarFamily.Ember: c = new Color(1f, 0.30f, 0.04f); break;
                case WarFamily.Storm: c = new Color(0.06f, 0.85f, 0.78f); break;
                case WarFamily.Void: c = new Color(0.55f, 0.14f, 1f); break;
                default: c = new Color(0.38f, 0.74f, 1f); break;
            }
            return Mats.Emissive(c, 2f);
        }

        private Material[] Skin(int part, WarFamily f, bool gone)
        {
            int fi = (int)f & 3;
            Material[][] set = gone ? _out[part] : _lit[part];
            Material[] m = set[fi];
            string[] slots = _slots[part];
            if (m != null || slots == null) return m;
            m = new Material[slots.Length];
            string style = MarkFusionRules.StyleOf(f);
            bool rime = _place == (int)PlaceId.Rime, pale = _place == (int)PlaceId.Choir || _place == (int)PlaceId.Well;
            for (int i = 0; i < m.Length; i++)
            {
                Material one;
                switch (slots[i])
                {
                    case "lamp": case "gem": case "heart": one = gone ? BattleFx.Stone(f) : Lamp(f); break;
                    case "crystal": one = gone ? BattleFx.Stone(f) : LookKit.Surface(_name[part], "crystal", rime ? "ice" : style); break;
                    case "rock": one = LookKit.Surface(_name[part], "rock", rime ? "ice" : style); break;
                    case "stone": one = LookKit.Surface(_name[part], "stone", pale ? "pale" : "dark"); break;
                    case "gild": case "brass": one = LookKit.Surface(_name[part], _place == (int)PlaceId.Tide ? "iron" : "gild", style); break;
                    default: one = LookKit.Surface(_name[part], "iron", style); break;
                }
                m[i] = one != null ? one : Mats.Emissive(BattleFx.Tint(f), 1f);
            }
            set[fi] = m;
            return m;
        }

        private void Paint()
        {
            for (int i = 0; i < Parts; i++)
                if (_rend[i] != null) _rend[i].sharedMaterials = Skin(i, _family, _dark[i]);
            if (_light != null) _light.color = BattleFx.Tint(_family);
        }

        /// <summary>The Well Warden turns: crystal and lamps of the dress take the new family.</summary>
        public void Turn(WarFamily f)
        {
            _family = f;
            Paint();
        }

        /// <summary>Raises the seal around him again (true) or takes it away without a sound.</summary>
        public void SetSeal(bool up)
        {
            if (_part[Seal] != null) _part[Seal].SetActive(up);
        }

        /// <summary>The fall: how far the crystal has gone out. 0 all lit, 1 the weapon arm, 2 the crown too, 3 everything.</summary>
        public void GoOut(int step)
        {
            _dark[Arm] = step >= 1;
            _dark[Crown] = step >= 2;
            _dark[Torso] = _dark[Lent] = _dark[LentToo] = step >= 3;
            Paint();
        }

        /// <summary>
        /// Once a frame. The light breathes, swells with a sign (0 to 1) and goes down as the eye opens at night, so it
        /// does not burn the picture out.
        /// </summary>
        public void Tick(float dt, float sign)
        {
            if (_light == null || _hidden) return;
            _clock += dt;
            float eye = Mathf.Max(1f, Shader.GetGlobalFloat("_LookEye"));
            float beat = 1f + 0.08f * Mathf.Sin(_clock * 2.4f) + 0.9f * Mathf.Clamp01(sign);
            _light.intensity = (_dark[Torso] ? 0.25f : 1.2f) * beat / Mathf.Lerp(1f, eye, 0.7f);
        }

        /// <summary>He broke: the dress goes with the body. The light stays for the wisp.</summary>
        public void Hide()
        {
            _hidden = true;
            for (int i = 0; i < Parts; i++)
                if (_part[i] != null) _part[i].SetActive(false);
        }

        /// <summary>The light that rises out of him. It carries his one lamp. Made when he breaks, moved by the brain.</summary>
        public Transform Wisp(Vector3 at)
        {
            if (_wisp == null)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Guardian wisp";
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.Destroy(c);
                go.transform.localScale = Vector3.one * 0.34f;
                MeshRenderer r = go.GetComponent<MeshRenderer>();
                if (r != null)
                {
                    r.sharedMaterial = Lamp(_family);
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                _wisp = go.transform;
                if (_light != null)
                {
                    _light.transform.SetParent(_wisp, false);
                    _light.transform.localPosition = Vector3.zero;
                    _light.intensity = 1.6f / Mathf.Lerp(1f, Mathf.Max(1f, Shader.GetGlobalFloat("_LookEye")), 0.7f);
                }
            }
            _wisp.position = at;
            return _wisp;
        }

        /// <summary>Everything of the look leaves the world.</summary>
        public void Remove()
        {
            for (int i = 0; i < Parts; i++)
            {
                if (_part[i] != null) Object.Destroy(_part[i]);
                _part[i] = null;
                _rend[i] = null;
            }
            if (_wisp != null) Object.Destroy(_wisp.gameObject);
            else if (_light != null) Object.Destroy(_light.gameObject);
            _wisp = null;
            _light = null;
        }
    }
}
