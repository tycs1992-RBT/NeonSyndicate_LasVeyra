using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the body of one arm weapon, hung on the bones it belongs to. It only knows how to look at a given growth;
    /// LookArms decides when. Without the new look the same shapes wear plain materials, so the weapon can still be seen.
    /// </summary>
    public sealed partial class LookArmShape
    {
        private static readonly Dictionary<string, Material> Skins = new Dictionary<string, Material>(StringComparer.Ordinal);

        private readonly ArmPiece[] _pieces;
        private readonly Transform[] _parts;
        private readonly float _scale;
        private readonly bool _mirror;
        private MeshRenderer[] _cracks;
        private int _crackStep = -1;
        private float _spin;

        /// <summary>Which weapon this is.</summary>
        public readonly ArmKind Kind;

        /// <summary>Forgets every cached material.</summary>
        public static void ResetStatics() { Skins.Clear(); LookIce.ResetStatics(); }

        /// <summary>Builds the weapon on a forearm, a hand and a stand. Scale is the scale of the body.</summary>
        public LookArmShape(ArmKind kind, Transform forearm, Transform hand, Transform stand, float scale, bool mirror)
            : this(kind, LookArmRules.Pieces(kind), forearm, hand, stand, null, scale, mirror) { }

        /// <summary>
        /// Builds any list of pieces (mastery clusters, a core) on an arm, to be worn on top of a form. The upper arm may be
        /// null: its pieces are left out then.
        /// </summary>
        public LookArmShape(ArmKind kind, ArmPiece[] pieces, Transform forearm, Transform hand, Transform stand, Transform upperArm, float scale, bool mirror)
        {
            Kind = kind;
            _pieces = pieces ?? new ArmPiece[0];
            _parts = new Transform[_pieces.Length];
            _scale = scale / LookArmRules.MadeFor;
            _mirror = mirror;
            for (int i = 0; i < _pieces.Length; i++)
            {
                ArmPiece p = _pieces[i];
                Transform on = p.Bone == ArmBone.Forearm ? forearm : p.Bone == ArmBone.Hand ? hand : p.Bone == ArmBone.UpperArm ? upperArm : stand;
                if (on == null) continue;
                GameObject go = Hang(p.Part, on, (int)kind % 4 != (int)ArmKind.Glass);
                if (go == null) continue;
                go.transform.localPosition = new Vector3(mirror && p.Bone != ArmBone.Stand ? -p.At.x : p.At.x, p.At.y, p.At.z) * _scale;
                if (p.Aim != Vector3.zero) go.transform.localRotation = Aimed(p.Aim, mirror);
                if (p.Part == "arm_glass_cracks") _cracks = go.GetComponentsInChildren<MeshRenderer>(true);
                _parts[i] = go.transform;
                go.SetActive(false);
            }
        }

        /// <summary>One part with all its levels under a parent, or null when the file is missing.</summary>
        public static GameObject Hang(string part, Transform parent, bool shadows)
        {
            if (LookGear.Get(part, 0) == null) return null;
            GameObject root = new GameObject("Look " + part);
            root.layer = parent != null ? parent.gameObject.layer : 0;
            if (parent != null) root.transform.SetParent(parent, false);
            LOD[] lods = new LOD[3];
            for (int l = 0; l < lods.Length; l++)
            {
                string[] slots = LookGear.Get(part, l).Slots;
                Material[] mats = new Material[slots.Length];
                for (int s = 0; s < slots.Length; s++) mats[s] = Skin(slots[s]);
                GameObject go = Shapes.MeshObject(part + " " + l, LookGear.Solid(part, l), mats, root.transform, shadows && l < 2);
                go.layer = root.layer;
                lods[l] = new LOD(l == 0 ? 0.030f : l == 1 ? 0.010f : 0.0012f, new Renderer[] { go.GetComponent<MeshRenderer>() });
            }
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            return root;
        }

        /// <summary>Shows the weapon at a growth (0 folded, 1 out). Pane is the growth of the shield itself, turn speeds the ring up.</summary>
        public void Pose(float growth, float pane, float turn, float dt)
        {
            _spin = Mathf.Repeat(_spin + dt * turn, 7200f);
            for (int i = 0; i < _parts.Length; i++)
            {
                Transform t = _parts[i];
                if (t == null) continue;
                ArmPiece p = _pieces[i];
                Vector3 size = LookArmRules.Size(p, p.Bone == ArmBone.Stand ? pane : growth) * _scale;
                bool on = size.y > 0.001f;
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
                if (!on) continue;
                t.localScale = new Vector3(_mirror && p.Bone != ArmBone.Stand ? -size.x : size.x, size.y, size.z);
                if (p.Spin > 0f) t.localRotation = Quaternion.Euler(0f, _spin * p.Spin, 0f);
            }
        }

        /// <summary>Lets the web of cracks in the shield grow and shine: 0 whole, 1 about to break.</summary>
        public void Crack(float amount)
        {
            if (_cracks == null || _cracks.Length == 0) return;
            int step = amount > 0.66f ? 3 : amount > 0.33f ? 2 : amount > 0.02f ? 1 : 0;
            Transform web = _cracks[0].transform.parent;
            web.localScale = web.localScale * (step == 0 ? 0.001f : Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(Mathf.Clamp01(amount))));
            if (step == _crackStep) return;
            _crackStep = step;
            // Lit ice in four strengths: pale cyan with bright cut edges, never the white of a lamp.
            Material m = LookMats.On ? LookIce.Lit(step) : null;
            if (m == null) m = Mats.Emissive(new Color(0.70f, 0.93f, 1f), step == 0 ? 0.5f : 0.8f + step * 0.9f);
            for (int i = 0; i < _cracks.Length; i++) if (_cracks[i] != null) _cracks[i].sharedMaterial = m;
        }

        /// <summary>Takes the parts off the body.</summary>
        public void Remove()
        {
            for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null) UnityEngine.Object.Destroy(_parts[i].gameObject);
            RemoveTwin();
        }

        /// <summary>The surface of a slot: lit crystal with the new look, a plain glowing stone without it.</summary>
        public static Material Skin(string slot)
        {
            Material m;
            string key = slot + (LookMats.On ? "+" : "-");
            if (Skins.TryGetValue(key, out m) && m != null) return m;
            m = LookMats.On ? Lit(slot) : null;
            if (m == null) m = Plain(slot);
            Skins[key] = m;
            return m;
        }

        private static Material Lit(string slot)
        {
            switch (slot)
            {
                case "steel": return LookGear.Worn("steel", new Color(0.36f, 0.35f, 0.35f));
                case "ember": return Stone(slot, new Color(0.40f, 0.030f, 0.020f), new Color(0.075f, 0.004f, 0.005f), new Color(0.70f, 0.09f, 0.02f), 0.04f, new Color(1.9f, 0.26f, 0.025f), new Color(3.1f, 1.10f, 0.14f), new Vector4(0.22f, 0.22f, 1.05f, 1f));
                case "hot": return Stone(slot, new Color(0.62f, 0.095f, 0.020f), new Color(0.20f, 0.018f, 0.006f), new Color(1.25f, 0.30f, 0.045f), 0.05f, new Color(2.7f, 0.70f, 0.07f), new Color(4.2f, 2.1f, 0.40f), new Vector4(0.30f, 0.30f, 1.20f, 1f));
                case "storm": return Stone(slot, new Color(0.34f, 0.80f, 0.80f), new Color(0.05f, 0.30f, 0.34f), new Color(0.10f, 0.56f, 0.62f), 0.50f, new Color(0.05f, 0.55f, 0.58f), new Color(0.12f, 0.60f, 0.66f), new Vector4(0.42f, 0.36f, 0.20f, 0.6f));
                case "void": return Stone(slot, new Color(0.034f, 0.022f, 0.058f), new Color(0.006f, 0.004f, 0.012f), new Color(0.14f, 0.045f, 0.28f), 0f, new Color(0.30f, 0.05f, 0.85f), new Color(0.80f, 0.26f, 1.8f), new Vector4(0.20f, 0.12f, 0.30f, 0.7f));
                case "voidlit": return Stone(slot, new Color(0.16f, 0.05f, 0.34f), new Color(0.05f, 0.012f, 0.12f), new Color(0.72f, 0.22f, 1.65f), 0.05f, new Color(0.95f, 0.26f, 2.3f), new Color(1.6f, 0.70f, 3.2f), new Vector4(0.40f, 0.40f, 0.60f, 1f));
                // Storm light is a clear blue green; near white it burned out to a plain lamp, by night above all.
                case "spark": return LookMats.GearGlow(new Color(0.10f, 0.80f, 1f), 1.5f) ?? Mats.Emissive(new Color(0.10f, 0.80f, 1f), 1.4f);
                // The Glass family is clear ice (LookIce.shader); without that shader it keeps the older emissive and glass.
                case "crack": return LookIce.Lit(1) ?? Mats.Emissive(new Color(0.70f, 0.93f, 1f), 1.5f);
                case "glass": return LookIce.Pane ?? Clear(slot, new Color(0.62f, 0.87f, 1f, 0.36f));
                case "ice": return LookIce.Ice ?? Clear(slot, new Color(0.66f, 0.89f, 1f, 0.58f));
                default: return LitMore(slot);
            }
        }

        private static Material Plain(string slot)
        {
            switch (slot)
            {
                case "steel": return Mats.Solid(new Color(0.34f, 0.34f, 0.35f), 0.6f);
                case "ember": return Mats.Emissive(new Color(1f, 0.16f, 0.04f), 1.1f);
                case "hot": return Mats.Emissive(new Color(1f, 0.42f, 0.08f), 2f);
                case "storm": return Mats.Emissive(new Color(0.15f, 0.75f, 0.75f), 0.7f);
                case "void": return Mats.Solid(new Color(0.035f, 0.025f, 0.055f), 0.85f);
                case "voidlit": return Mats.Emissive(new Color(0.48f, 0.18f, 1f), 1.8f);
                case "glass":
                case "ice": return Mats.Glow(new Color(0.40f, 0.70f, 0.90f, 0.30f));
                default: return PlainMore(slot) ?? Mats.Emissive(new Color(0.80f, 0.93f, 1f), 2.4f);
            }
        }

        private static Material Stone(string name, Color body, Color deep, Color glow, float cloudy, Color light, Color hot, Vector4 shape)
        {
            Material m = LookMats.Crystal("Look arm " + name, body, deep, glow, cloudy);
            if (m == null) return null;
            light.a = 1f;
            m.SetFloat("_Scale", 0.075f);
            m.SetColor("_HeartColor", light);
            m.SetColor("_HotColor", hot);
            m.SetVector("_Heart", shape);
            return m;
        }

        private static Material Clear(string name, Color tint)
        {
            Shader glass = Resources.Load<Shader>("Look/Shaders/LookGlass");
            if (glass == null || !glass.isSupported) return null;
            Material m = new Material(glass) { name = "Look arm " + name };
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Cells", 0f);
            return m;
        }
    }
}
