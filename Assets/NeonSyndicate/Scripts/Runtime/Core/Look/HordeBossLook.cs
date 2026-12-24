using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the breach has grown on a horde boss: three rigid parts on the bones of its creature body (the big shape on its
    /// back, a crown, and the lit breach core in its setting), made by tools/look/blender/horde_boss_parts.py and read from
    /// Resources/Look/Kit/horde_*.bytes. Six draw calls and one light at most, nothing is allocated after Dress except the
    /// first time the Tear turns to a family. Without the look pack the boss keeps its core point and its light, so the fight
    /// still shows where its blows come from.
    /// </summary>
    public sealed class HordeBossLook
    {
        private const int Back = 0, Crown = 1, Heart = 2, Parts = 3;

        private static readonly string[] Names = { "gleaner", "brood", "maw", "matron", "tear" };
        private static readonly string[] Kinds = { "back", "crown", "core" };

        /// <summary>The bone each part hangs on (back, crown, core), by tier.</summary>
        private static readonly string[][] Bones =
        {
            new[] { "Spine", "Head", "Spine" },
            new[] { "Spine", "Head", "Chest" },
            new[] { "Chest", "Head", "Chest" },
            new[] { "Spine", "Head", "Spine" },
            new[] { "Core", "Core", "Core" }
        };

        /// <summary>The middle of the lit core, measured from the bone of the core part (the same numbers as in the part script).</summary>
        private static readonly Vector3[] CoreAt =
        {
            new Vector3(0f, 1.48f, -0.84f), new Vector3(0f, 0.03f, 0.61f), new Vector3(0f, -0.43f, 0.63f), new Vector3(0f, 1.08f, -0.17f), new Vector3(0f, 0.20f, 1.02f)
        };

        /// <summary>The middle of the lit core: blows and flares of the boss start here.</summary>
        public Transform Core;

        private readonly GameObject[] _part = new GameObject[Parts];
        private readonly MeshRenderer[] _rend = new MeshRenderer[Parts];
        private readonly string[][] _slots = new string[Parts][];
        private readonly string[] _name = new string[Parts];
        /// <summary>The materials of each part in each family, made the first time they are asked for.</summary>
        private readonly Material[][][] _mats = new Material[Parts][][];
        private Light _light;
        private int _at;
        private WarFamily _family;
        private bool _hot, _stone, _hidden;
        private float _clock, _hurt, _grown, _turn;

        /// <summary>The look keeps nothing between plays; the materials belong to LookKit and Mats, which clear their own.</summary>
        public static void ResetStatics() { }

        /// <summary>Grows the parts of a tier on a boss body. Null only for a body without a rig.</summary>
        public static HordeBossLook Dress(Creature c, int tier, WarFamily f)
        {
            if (c == null || c.CRig == null || c.CRig.Bones == null || c.CRig.Body == null || c.CRig.Body.Skeleton == null) return null;
            HordeBossLook k = new HordeBossLook();
            k._at = Mathf.Clamp(tier, 1, Names.Length) - 1;
            k._family = f;
            for (int i = 0; i < Parts; i++)
            {
                k._mats[i] = new Material[4][];
                Transform bone = Bone(c, Bones[k._at][i]);
                if (bone == null) continue;
                if (i == Heart)
                {
                    GameObject core = new GameObject("Horde boss core");
                    core.transform.SetParent(bone, false);
                    core.transform.localPosition = CoreAt[k._at];
                    k.Core = core.transform;
                    k._light = core.AddComponent<Light>();
                    k._light.type = LightType.Point;
                    k._light.shadows = LightShadows.None;
                    k._light.range = 11f;
                    k._light.color = BattleFx.Tint(f);
                    k._light.intensity = 1.2f;
                }
                string name = "horde_" + Names[k._at] + "_" + Kinds[i];
                LookPart part = LookMats.On ? LookKit.Get(name) : null;
                if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) continue;
                k._name[i] = name;
                k._slots[i] = part.Slots[0];
                GameObject go = Shapes.MeshObject("Horde boss " + Kinds[i], part.Levels[0], k.Skin(i, f), bone, i != Heart);
                go.layer = c.gameObject.layer;
                k._part[i] = go;
                k._rend[i] = go.GetComponent<MeshRenderer>();
            }
            return k;
        }

        private static Transform Bone(Creature c, string name)
        {
            int i = c.CRig.Body.Skeleton.Names.IndexOf(name);
            if (i < 0 || i >= c.CRig.Bones.Length) i = c.CRig.Body.Skeleton.Chest;
            return i >= 0 && i < c.CRig.Bones.Length ? c.CRig.Bones[i] : c.transform;
        }

        /// <summary>The saturated light of a core: about twice a white wall, so it keeps its colour against a day sky.</summary>
        private static Material CoreMat(WarFamily f, bool hot)
        {
            Color c;
            switch (f)
            {
                case WarFamily.Ember: c = new Color(1f, 0.30f, 0.04f); break;
                case WarFamily.Storm: c = new Color(0.06f, 0.85f, 0.78f); break;
                case WarFamily.Void: c = new Color(0.55f, 0.14f, 1f); break;
                default: c = new Color(0.38f, 0.74f, 1f); break;
            }
            return Mats.Emissive(c, hot ? 3f : 2f);
        }

        private Material[] Skin(int part, WarFamily f)
        {
            int fi = (int)f & 3;
            Material[] m = _mats[part][fi];
            string[] slots = _slots[part];
            if (m != null || slots == null) return m;
            m = new Material[slots.Length];
            string style = MarkFusionRules.StyleOf(f);
            for (int i = 0; i < m.Length; i++)
            {
                Material one = slots[i] == "lamp" ? CoreMat(f, _hot) : LookKit.Surface(_name[part], slots[i], style);
                m[i] = one != null ? one : Mats.Emissive(BattleFx.Tint(f), 1f);
            }
            _mats[part][fi] = m;
            return m;
        }

        /// <summary>
        /// Once a frame: the core breathes, swells while a sign shows (0 to 1) and with what the boss has eaten (load), the
        /// light follows it, the parts stand a little taller after the half way change, and the Tear's ring turns.
        /// </summary>
        public void Tick(float dt, float load, float sign, bool changed)
        {
            if (_stone || _hidden) return;
            _clock += dt;
            _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 4f);
            _grown = Mathf.MoveTowards(_grown, changed ? 1f : 0f, dt * 0.8f);
            float beat = 1f + 0.04f * Mathf.Sin(_clock * (changed ? 3.4f : 2.2f)) + 0.12f * sign + 0.10f * Mathf.Clamp01(load) + 0.16f * _hurt;
            GameObject core = _part[Heart];
            if (core != null)
            {
                // Scaled about the middle of the lit stone, not about the bone.
                core.transform.localScale = new Vector3(beat, beat, beat);
                core.transform.localPosition = CoreAt[_at] * (1f - beat);
            }
            if (_light != null) _light.intensity = 1.2f + 2.6f * sign + 1.4f * Mathf.Clamp01(load) + (changed ? 0.9f : 0f) + 1.5f * _hurt;
            GameObject back = _part[Back];
            if (back != null)
            {
                float g = 1f + 0.12f * _grown;
                // The Matron's fan opens sideways, the others grow taller.
                back.transform.localScale = _at == 3 ? new Vector3(1f + 0.22f * _grown, g, 1f) : new Vector3(1f, g, 1f);
            }
            if (_at == 4 && _part[Crown] != null)
            {
                _turn = Mathf.Repeat(_turn + dt * (changed ? 46f : 18f) * (1f + 2f * sign), 360f);
                _part[Crown].transform.localRotation = Quaternion.AngleAxis(_turn, Vector3.up);
            }
        }

        /// <summary>The Tear turns to another family: its crystal and its core change colour.</summary>
        public void Tint(WarFamily f)
        {
            _family = f;
            if (_stone) return;
            for (int i = 0; i < Parts; i++)
            {
                if (_rend[i] == null) continue;
                Material[] m = Skin(i, f);
                if (m == null) continue;
                if (_hot) Heat(i, m);
                _rend[i].sharedMaterials = m;
            }
            if (_light != null) _light.color = BattleFx.Tint(f);
        }

        /// <summary>The half way change: the core burns hotter from here on (Tick grows the parts).</summary>
        public void Half()
        {
            _hot = true;
            _hurt = 1f;
            if (_stone || _rend[Heart] == null) return;
            Material[] m = Skin(Heart, _family);
            if (m == null) return;
            Heat(Heart, m);
            _rend[Heart].sharedMaterials = m;
        }

        /// <summary>Writes the hotter core light into the lit slots of a part's own list of materials.</summary>
        private void Heat(int part, Material[] m)
        {
            string[] slots = _slots[part];
            if (slots == null) return;
            for (int i = 0; i < slots.Length && i < m.Length; i++)
                if (slots[i] == "lamp") m[i] = CoreMat(_family, true);
        }

        /// <summary>A hit that counts: the core jumps.</summary>
        public void Hurt() { _hurt = 1f; }

        /// <summary>The fall: every part turns to the lit crystal of the family, as the body does.</summary>
        public void Crystal(WarFamily f)
        {
            _stone = true;
            Material lit = BattleFx.Lit(f);
            for (int i = 0; i < Parts; i++)
            {
                if (_rend[i] == null || _slots[i] == null || lit == null) continue;
                Material[] m = new Material[_slots[i].Length];
                for (int s = 0; s < m.Length; s++) m[s] = lit;
                _rend[i].sharedMaterials = m;
            }
            if (_light != null) _light.intensity = 2.5f;
        }

        /// <summary>The body has burst: the parts are gone with it.</summary>
        public void Hide()
        {
            _hidden = true;
            for (int i = 0; i < Parts; i++) if (_part[i] != null) _part[i].SetActive(false);
            if (_light != null) _light.enabled = false;
        }

        /// <summary>Takes everything off the body again.</summary>
        public void Remove()
        {
            for (int i = 0; i < Parts; i++)
            {
                if (_part[i] != null) UnityEngine.Object.Destroy(_part[i]);
                _part[i] = null;
                _rend[i] = null;
            }
            if (Core != null) UnityEngine.Object.Destroy(Core.gameObject);
            Core = null;
            _light = null;
        }
    }
}
