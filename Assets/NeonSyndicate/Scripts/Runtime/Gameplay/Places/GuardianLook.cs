using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a guardian wears over the body of a captain. Above the belt: a crown on his head, shoulders and a back piece on
    /// his chest, a weapon grown over his right forearm and a heavy vambrace on the left. Below it: a belt with hanging
    /// plates on his hips, a greave with a knee piece on each shin and a heavy boot on each foot. Now and then a part of an
    /// older boss. And the prison of crystal he stands in until his ward is broken (GuardianLook.Seal.cs). The parts are
    /// made by tools/look/blender/kit_guardians.py and read from Resources/Look/Kit/guard_*.bytes. One light at most.
    /// Nothing is allocated after Dress, except when the Well Warden turns to a family for the first time. Without the
    /// look pack he is a captain without a dress.
    /// </summary>
    public sealed partial class GuardianLook
    {
        private const int Crown = 0, Torso = 1, Arm = 2, Lent = 3, LentToo = 4, Bracer = 5, Skirt = 6, GreaveL = 7, GreaveR = 8, BootL = 9, BootR = 10, Parts = 11;
        /// <summary>The boots are worn this much larger than they are written (BOOT in the part script).</summary>
        private const float BootSize = 1.3f;

        private readonly GameObject[] _part = new GameObject[Parts];
        private readonly MeshRenderer[] _rend = new MeshRenderer[Parts];
        private readonly string[][] _slots = new string[Parts][];
        private readonly string[] _name = new string[Parts];
        /// <summary>The materials of each part by family, alive and gone out, made the first time they are asked for.</summary>
        private readonly Material[][][] _lit = new Material[Parts][][];
        private readonly Material[][][] _out = new Material[Parts][][];
        private readonly bool[] _dark = new bool[Parts];
        /// <summary>The loose crystal the crew look hangs on his arms: kept switched off, his own dress covers both arms.</summary>
        private readonly List<Renderer> _loose = new List<Renderer>(16);
        private HumanoidRig _rig;
        private Light _light;
        private Transform _wisp;
        private int _place, _tidy;
        private WarFamily _family;
        private float _clock, _tidyIn;
        private bool _hidden;

        /// <summary>The look keeps nothing between plays: its own crystal materials die with it (Remove), the others belong to LookKit, Mats and BattleFx.</summary>
        public static void ResetStatics() { }

        /// <summary>Dresses a captain as the guardian of a place. seal is where the crystal prison stands. Never null.</summary>
        public static GuardianLook Dress(NpcController n, int place, WarFamily f, Vector3 seal, float yaw)
        {
            GuardianLook k = new GuardianLook();
            k._place = GuardianRules.Place(place);
            k._family = f;
            for (int i = 0; i < Parts; i++) { k._lit[i] = new Material[4][]; k._out[i] = new Material[4][]; }
            HumanoidRig rig = n != null ? n.Rig : null;
            if (rig == null) return k;
            k._rig = rig;
            int layer = n.gameObject.layer;
            string file = "guard_" + GuardianRules.File(k._place);
            Vector3 one = Vector3.one, mirror = new Vector3(-1f, 1f, 1f);
            k.Hang(Crown, file + "_crown", 0, rig.Head, Vector3.zero, Vector3.zero, one, layer);
            k.Hang(Torso, file + "_torso", 0, rig.Chest, Vector3.zero, Vector3.zero, one, layer);
            k.Hang(Arm, file + "_arm", 0, rig.ForearmR, Vector3.zero, Vector3.zero, one, layer);
            k.Hang(Bracer, file + "_bracer", 0, rig.ForearmL, Vector3.zero, Vector3.zero, one, layer);
            k.Hang(Skirt, file + "_skirt", 0, rig.Hips, Vector3.zero, Vector3.zero, one, layer);
            k.Hang(GreaveR, file + "_greave", 0, rig.ShinR, Vector3.zero, Vector3.zero, one, layer);
            k.Hang(GreaveL, file + "_greave", 0, rig.ShinL, Vector3.zero, Vector3.zero, mirror, layer);
            k.Hang(BootR, file + "_boot", 0, rig.FootR, Vector3.zero, Vector3.zero, one * BootSize, layer);
            k.Hang(BootL, file + "_boot", 0, rig.FootL, Vector3.zero, Vector3.zero, mirror * BootSize, layer);
            if (k._part[Skirt] == null || k._part[BootR] == null) Log.Warn("Guardian look: no lower dress for " + file + " (parts missing), he keeps the captain's legs");
            // Parts of older bosses (the same numbers as BORROWED in the part script).
            if (k._place == (int)PlaceId.Tide)
            {
                k.Hang(Lent, "boss_castellan_mantle", 1, rig.Chest, new Vector3(0f, 0.16f, 0.02f), new Vector3(0f, 0f, 180f), new Vector3(0.55f, 0.55f, 0.55f), layer);
                k.Hang(LentToo, "boss_castellan_mantle", 1, rig.Chest, new Vector3(0f, 0.16f, 0.02f), new Vector3(0f, 0f, 180f), new Vector3(-0.55f, 0.55f, 0.55f), layer);
            }
            else if (k._place == (int)PlaceId.Cage)
                k.Hang(Lent, "boss_valve_valve", 1, rig.Chest, new Vector3(0f, 0.10f, -0.36f), new Vector3(0f, 180f, 0f), new Vector3(0.5f, 0.5f, 0.5f), layer);
            k.BuildSeal(seal, yaw, layer);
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
            k._tidy = 4;
            return k;
        }

        private void Hang(int i, string name, int level, Transform bone, Vector3 at, Vector3 turn, Vector3 size, int layer)
        {
            LookPart part = LookMats.On ? LookKit.Get(name) : null;
            if (part == null || part.Levels == null || part.Levels.Length == 0 || bone == null) return;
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

        private void Paint()
        {
            for (int i = 0; i < Parts; i++)
                if (_rend[i] != null) _rend[i].sharedMaterials = Skin(i, _family, _dark[i]);
            if (_light != null) _light.color = BattleFx.Tint(_family);
        }

        /// <summary>The Well Warden turns: crystal and lamps of the dress take the new family, and the stone of that family lights in his halo.</summary>
        public void Turn(WarFamily f)
        {
            _family = f;
            Paint();
            _tidy = 4;
        }

        /// <summary>The fall: how far the crystal has gone out. 0 all lit, 1 both arms, 2 the crown too, 3 everything.</summary>
        public void GoOut(int step)
        {
            _dark[Arm] = _dark[Bracer] = step >= 1;
            _dark[Crown] = step >= 2;
            _dark[Torso] = _dark[Lent] = _dark[LentToo] = _dark[Skirt] = _dark[GreaveL] = _dark[GreaveR] = _dark[BootL] = _dark[BootR] = step >= 3;
            Paint();
        }

        /// <summary>
        /// Once a frame. The light breathes, swells with a sign (0 to 1) and goes down as the eye opens at night, so it
        /// does not burn the picture out. The prison pulses or flies apart, and the crew's loose arm crystal stays off.
        /// </summary>
        public void Tick(float dt, float sign)
        {
            _clock += dt;
            TickSeal(dt);
            _tidyIn -= dt;
            if (_tidy > 0) { _tidy--; Tidy(); }
            else if (_tidyIn <= 0f) { _tidyIn = 1f; KeepOff(); }
            if (_light == null || _hidden) return;
            float eye = Mathf.Max(1f, Shader.GetGlobalFloat("_LookEye"));
            float beat = 1f + 0.08f * Mathf.Sin(_clock * 2.4f) + 0.9f * Mathf.Clamp01(sign);
            _light.intensity = (_dark[Torso] ? 0.25f : 1.2f) * beat / Mathf.Lerp(1f, eye, 0.7f);
        }

        /// <summary>
        /// The crew look (BattleFx.Crew) hangs large loose crystal on both forearms and hands, which reads as paddles at his
        /// hips. A guardian wears his own weapon and vambrace there, so those pieces are found here and switched off.
        /// </summary>
        private void Tidy()
        {
            _loose.Clear();
            if (_rig == null) return;
            Collect(_rig.UpperArmL); Collect(_rig.ForearmL); Collect(_rig.HandL);
            Collect(_rig.UpperArmR); Collect(_rig.ForearmR); Collect(_rig.HandR);
            KeepOff();
        }

        private void Collect(Transform bone)
        {
            if (bone == null) return;
            for (int i = 0; i < bone.childCount; i++)
            {
                Transform c = bone.GetChild(i);
                string n = c.name;
                if (n != "Battle crew" && !n.StartsWith("Look ", System.StringComparison.Ordinal)) continue;
                _loose.AddRange(c.GetComponentsInChildren<Renderer>(true));
            }
        }

        private void KeepOff()
        {
            for (int i = 0; i < _loose.Count; i++)
                if (_loose[i] != null && _loose[i].enabled) _loose[i].enabled = false;
        }

        /// <summary>He broke: the dress goes with the body. The light stays for the wisp.</summary>
        public void Hide()
        {
            _hidden = true;
            for (int i = 0; i < Parts; i++)
                if (_part[i] != null) _part[i].SetActive(false);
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
            RemoveSeal();
            for (int i = 0; i < _loose.Count; i++)
                if (_loose[i] != null) _loose[i].enabled = true;
            _loose.Clear();
            if (_wisp != null) Object.Destroy(_wisp.gameObject);
            else if (_light != null) Object.Destroy(_light.gameObject);
            _wisp = null;
            _light = null;
            for (int i = 0; i < _crystal.Length; i++)
            {
                if (_crystal[i] != null) Object.Destroy(_crystal[i]);
                _crystal[i] = null;
            }
        }
    }
}
