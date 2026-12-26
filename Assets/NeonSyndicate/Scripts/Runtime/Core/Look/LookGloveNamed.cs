using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp, run 5: dresses the rest gauntlet of an arm as one of the twelve named pairs (LookGloveNamedRules). It
    /// hangs the crest of the cuff, the crest of the hand and the one living thing on the bones, gives the plates of the
    /// family gauntlet under them the pair's own metal and first crystal, and moves the living thing. Call Wear once a
    /// frame for each arm; a number below 0 takes everything off again and gives the family gauntlet its own surfaces back.
    /// A missing part is left out, a missing surface falls back to a plain one. Nothing is allocated while it runs.
    /// </summary>
    public static class LookGloveNamed
    {
        /// <summary>What hangs on one arm.</summary>
        private sealed class Worn
        {
            public HumanoidRig Rig;
            public bool Left;
            public int Named = -1;
            public float Scale = 1f, Next;
            public GameObject Cuff, Hand, Live;
            public Transform Witness, Crest;
            public readonly List<Renderer> Changed = new List<Renderer>();
            public readonly List<Material[]> Before = new List<Material[]>();
        }

        private static readonly List<Worn> All = new List<Worn>();
        private static readonly Material[][] Skins = new Material[LookGloveNamedRules.Count][];
        private static readonly string[] FamilyCrystal = { "ember", "storm", "void", "glass" };
        // The two crystals of each pair as they shine at rest, and the pair whose light was set last.
        private static readonly Color[] Rest = new Color[LookGloveNamedRules.Count * 2];
        private static readonly bool[] Rests = new bool[LookGloveNamedRules.Count * 2];
        private static readonly int GlowId = Shader.PropertyToID("_EmissionColor");
        private static bool _warned;

        /// <summary>For a look in Unity: 0 to 11 shows that named pair on every arm that is dressed, whatever he wears; -1 is the game's own choice.</summary>
        public static int Force = -1;

        /// <summary>Forgets everything (the objects went with the scene).</summary>
        public static void ResetStatics()
        {
            All.Clear();
            for (int i = 0; i < Skins.Length; i++) Skins[i] = null;
            for (int i = 0; i < Rests.Length; i++) Rests[i] = false;
            _warned = false;
            Force = -1;
        }

        /// <summary>
        /// Shows the named pair (0 to 11, anything else none) on one arm of a body. Kick 0 to 1 (a charge or a hit) lets
        /// the living thing swell a little. Call it every frame after LookGlove.Show. The family's own crest is hidden while
        /// the pair is worn (the big crest of the pair stands in its place): pass LookGlove.CrestRoot, or nothing and the
        /// crest is looked up by its name on the forearm.
        /// </summary>
        public static void Wear(HumanoidRig rig, bool left, int named, float kick, Transform crest = null)
        {
            if (rig == null || rig.Bones == null) return;
            if (LookGloveNamedRules.Valid(Force)) named = Force;
            Worn w = null;
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (All[i].Rig == null) { All.RemoveAt(i); continue; }
                if (All[i].Rig == rig && All[i].Left == left) w = All[i];
            }
            if (!LookGloveNamedRules.Valid(named))
            {
                if (w != null) { Strip(w); All.Remove(w); }
                return;
            }
            if (w == null)
            {
                w = new Worn { Rig = rig, Left = left };
                All.Add(w);
            }
            if (w.Named != named || (w.Cuff == null && w.Hand == null && Time.time >= w.Next)) Build(w, named);
            if (Time.time >= w.Next)
            {
                // The family gauntlet is built again when its family or rarity changes: its new plates get the metal too.
                w.Next = Time.time + 0.5f;
                if (w.Witness == null) Reskin(w);
                if (crest == null) crest = FamilyCrest(w);
            }
            if (crest != null) w.Crest = crest;
            if (w.Crest != null && w.Crest.gameObject.activeSelf && (w.Cuff != null || w.Hand != null)) w.Crest.gameObject.SetActive(false);
            if (w.Live == null) return;
            Vector3 step;
            float turn, size;
            bool shown;
            LookGloveNamedRules.LivePose(named, Time.time, BattleFx.Calm, out step, out turn, out size, out shown);
            if (w.Live.activeSelf != shown) w.Live.SetActive(shown);
            if (!shown) return;
            NamedGloveRow row = LookGloveNamedRules.Of(named);
            Transform t = w.Live.transform;
            Vector3 at = row.Pivot + step, axis = row.Life == NamedGloveLife.Rise ? Vector3.forward : row.Axis;
            float s = w.Scale * size * (1f + 0.12f * Mathf.Clamp01(kick));
            t.localPosition = new Vector3(left ? -at.x : at.x, at.y, at.z) * w.Scale;
            // The left arm is the mirror picture: the same turn round the mirrored axis.
            t.localRotation = Quaternion.AngleAxis(turn, left ? new Vector3(axis.x, -axis.y, -axis.z) : axis);
            t.localScale = new Vector3(left ? -s : s, s, s);
        }

        /// <summary>
        /// The crystals of the pair on this arm live like those of the family gauntlets: they shine this many times as bright
        /// as at rest (LookGlove.Shine asks once a frame; both arms share the crystals, so the right one leads).
        /// </summary>
        public static void Shine(HumanoidRig rig, bool left, float shine)
        {
            if (left) return;
            for (int i = 0; i < All.Count; i++)
            {
                Worn w = All[i];
                if (w.Rig != rig || w.Left || !LookGloveNamedRules.Valid(w.Named)) continue;
                Material[] skins = Skins[w.Named];
                if (skins == null) return;
                for (int k = 0; k < 2; k++)
                {
                    Material m = skins[1 + k];
                    if (m == null || !m.HasProperty(GlowId)) continue;
                    int at = w.Named * 2 + k;
                    if (!Rests[at])
                    {
                        // The second crystal may be shared with other gear (LookMats keeps it): the pair gets its own copy.
                        if (k == 1) { Material own = new Material(m) { name = m.name + " glove" }; Swap(w.Named, m, own); m = own; }
                        Rest[at] = m.GetColor(GlowId);
                        Rests[at] = true;
                    }
                    m.SetColor(GlowId, Rest[at] * shine);
                }
                return;
            }
        }

        /// <summary>Everything of this pair that wears one surface wears the other from now on.</summary>
        private static void Swap(int named, Material was, Material now)
        {
            Skins[named][2] = now;
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Named != named) continue;
                Swap(All[i].Cuff, was, now);
                Swap(All[i].Hand, was, now);
                Swap(All[i].Live, was, now);
            }
        }

        private static void Swap(GameObject go, Material was, Material now)
        {
            if (go == null) return;
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < mats.Length; i++) if (mats[i] == was) { mats[i] = now; any = true; }
                if (any) r.sharedMaterials = mats;
            }
        }

        /// <summary>Takes the named look off one arm of a body (call it where the glove is removed).</summary>
        public static void Remove(HumanoidRig rig, bool left)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (All[i].Rig != rig || All[i].Left != left) continue;
                Strip(All[i]);
                All.RemoveAt(i);
            }
        }

        /// <summary>The four surfaces of a named pair: own metal, first crystal, second crystal (light), dark body.</summary>
        public static Material[] SkinsOf(int named)
        {
            NamedGloveRow r = LookGloveNamedRules.Of(named);
            if (r == null) return null;
            Material[] m = Skins[named];
            if (m != null && m[0] != null && m[1] != null && m[2] != null && m[3] != null) return m;
            m = new Material[4];
            Color steel = LookGloveNamedRules.DarkSteel(named, r.Metal);
            m[0] = LookGear.Worn("forged", steel) ?? Mats.Solid(steel, 0.6f);
            Material stone = LookMats.Crystal("Look named glove " + named, r.Body, r.Deep, r.Glow, r.Cloudy);
            if (stone != null) stone.SetFloat("_Scale", 0.075f);
            m[1] = stone ?? Mats.Emissive(r.Body, 0.8f);
            m[2] = LookMats.GearGlow(r.Light, 1.5f) ?? Mats.Emissive(r.Light, 1.4f);
            m[3] = LookGear.Worn("forged", r.Dark) ?? LookGear.Worn("dark", r.Dark) ?? Mats.Solid(r.Dark, 0.35f);
            Skins[named] = m;
            return m;
        }

        private static void Build(Worn w, int named)
        {
            Strip(w);
            w.Named = named;
            w.Next = Time.time + 0.5f;
            Transform forearm = w.Left ? w.Rig.ForearmL : w.Rig.ForearmR, hand = w.Left ? w.Rig.HandL : w.Rig.HandR;
            if (forearm == null || hand == null) return;
            w.Scale = Mathf.Max(0.3f, w.Rig.Scale) / LookGloveRules.MadeFor;
            Material[] skins = SkinsOf(named);
            w.Cuff = Hang(LookGloveNamedRules.Cuff(named), forearm, w, skins);
            w.Hand = Hang(LookGloveNamedRules.Hand(named), hand, w, skins);
            if (w.Hand != null)
            {
                // The crest of the hand lies on the back plate: the same step, roll and size as LookGlove gives that plate.
                int side = w.Left ? 0 : 1;
                GlovePiece back = LookGloveRules.Pieces(LookGloveNamedRules.Family(named), w.Rig.Scale, w.Rig.Scale * (w.Rig.Layout != null && w.Rig.Layout.Female ? 0.9f : 1f))[1];
                w.Hand.transform.localPosition = LookGloveRules.Mirror(back.At, side);
                w.Hand.transform.localRotation = LookGlove.Turned(back, side);
                w.Hand.transform.localScale = new Vector3(w.Left ? -back.Scale.x : back.Scale.x, back.Scale.y, back.Scale.z);
            }
            w.Live = Hang(LookGloveNamedRules.Live(named), forearm, w, skins);
            Reskin(w);
            if (w.Cuff != null || w.Hand != null || _warned) return;
            _warned = true;
            Log.Warn("Named gloves: " + LookGloveNamedRules.Cuff(named) + " and " + LookGloveNamedRules.Hand(named) + " are missing, the family gauntlet stays as it is.");
        }

        private static GameObject Hang(string part, Transform bone, Worn w, Material[] skins)
        {
            GameObject go = LookArmShape.Hang(part, bone, true);
            if (go == null) return null;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(w.Left ? -w.Scale : w.Scale, w.Scale, w.Scale);
            for (int l = 0; l < go.transform.childCount; l++)
            {
                MeshRenderer r = go.transform.GetChild(l).GetComponent<MeshRenderer>();
                GearPart g = LookGear.Get(part, l);
                if (r == null || g == null) continue;
                Material[] mats = r.sharedMaterials;
                for (int s = 0; s < g.Slots.Length && s < mats.Length; s++)
                {
                    int k = Slot(g.Slots[s]);
                    if (k >= 0 && skins != null && skins[k] != null) mats[s] = skins[k];
                }
                r.sharedMaterials = mats;
            }
            return go;
        }

        private static int Slot(string slot)
        {
            switch (slot)
            {
                case LookGloveNamedRules.SlotMetal: return 0;
                case LookGloveNamedRules.SlotCrystal: return 1;
                case LookGloveNamedRules.SlotLight: return 2;
                case LookGloveNamedRules.SlotDark: return 3;
                default: return -1;
            }
        }

        /// <summary>Gives the plates of the family gauntlet on this arm the pair's own metal and first crystal, and remembers what they had.</summary>
        private static void Reskin(Worn w)
        {
            Restore(w);
            Material[] skins = SkinsOf(w.Named);
            if (skins == null) return;
            int side = w.Left ? 0 : 1;
            Plates(w, w.Left ? w.Rig.ForearmL : w.Rig.ForearmR, skins);
            Plates(w, w.Left ? w.Rig.HandL : w.Rig.HandR, skins);
            for (int finger = 0; finger < RigLayout.FingerCount; finger++)
            {
                for (int joint = 0; joint < RigLayout.FingerJoints; joint++)
                {
                    int bone = RigLayout.Finger(side, finger, joint);
                    if (bone >= 0 && bone < w.Rig.Bones.Length) Plates(w, w.Rig.Bones[bone], skins);
                }
            }
        }

        private static void Plates(Worn w, Transform bone, Material[] skins)
        {
            if (bone == null) return;
            string crystal = FamilyCrystal[LookGloveNamedRules.Family(w.Named)];
            for (int c = 0; c < bone.childCount; c++)
            {
                Transform root = bone.GetChild(c);
                string name = root.name;
                // The heart crystal and the mastery studs keep the family's light: they show his core and his mastery, not the pair.
                if (!name.StartsWith("Look glove_") || name.StartsWith("Look glove_named_") || name.StartsWith("Look glove_gems_") || name.StartsWith("Look glove_stud") || name.EndsWith("_heart")) continue;
                string part = name.Substring(5);
                for (int l = 0; l < root.childCount; l++)
                {
                    MeshRenderer r = root.GetChild(l).GetComponent<MeshRenderer>();
                    GearPart g = LookGear.Get(part, l);
                    if (r == null || g == null) continue;
                    Material[] before = r.sharedMaterials, mats = r.sharedMaterials;
                    bool any = false;
                    for (int s = 0; s < g.Slots.Length && s < mats.Length; s++)
                    {
                        if (g.Slots[s] == "steel") { mats[s] = skins[0]; any = true; }
                        else if (g.Slots[s] == crystal) { mats[s] = skins[1]; any = true; }
                    }
                    if (!any) continue;
                    r.sharedMaterials = mats;
                    w.Changed.Add(r);
                    w.Before.Add(before);
                    if (w.Witness == null) w.Witness = root;
                }
            }
        }

        private static void Restore(Worn w)
        {
            for (int i = 0; i < w.Changed.Count; i++) if (w.Changed[i] != null) w.Changed[i].sharedMaterials = w.Before[i];
            w.Changed.Clear();
            w.Before.Clear();
            w.Witness = null;
        }

        /// <summary>The hung crest of the family gauntlet on this arm (coals, prongs, crescent, fan), null when there is none.</summary>
        private static Transform FamilyCrest(Worn w)
        {
            Transform forearm = w.Left ? w.Rig.ForearmL : w.Rig.ForearmR;
            return forearm != null ? forearm.Find("Look glove_" + FamilyCrystal[LookGloveNamedRules.Family(w.Named)] + "_crest") : null;
        }

        private static void Strip(Worn w)
        {
            Restore(w);
            // The family's crest comes back with the family's look.
            if (w.Crest != null) w.Crest.gameObject.SetActive(true);
            w.Crest = null;
            if (w.Cuff != null) Object.Destroy(w.Cuff);
            if (w.Hand != null) Object.Destroy(w.Hand);
            if (w.Live != null) Object.Destroy(w.Live);
            w.Cuff = null; w.Hand = null; w.Live = null;
            w.Named = -1;
        }
    }
}
