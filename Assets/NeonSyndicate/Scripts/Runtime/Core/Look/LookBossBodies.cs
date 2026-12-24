using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Made bodies for five bosses. The three machines of the Underheart (Valve Guardian, Vaultbreaker, Kiln Regent) keep every piece, pivot,
    /// collider and weak point: each piece only changes its shape. What shines stays alone on the piece's own renderer, because the fight
    /// lights and darkens that renderer; metal and glass hang below it. The Veilglass Castellan and the Stormroot Sovereign get a thin dark
    /// body that bends with the joints and a suit of rigid pieces, one per bone. A piece without a file keeps the old shape, and nothing here
    /// does anything while the look is off.
    /// </summary>
    public static partial class LookBossBodies
    {
        private enum Take { Solid, Clear, Lit }

        private sealed class Cut
        {
            public Mesh Mesh;
            public string[] Slots;
        }

        private static readonly Dictionary<string, Cut> Cuts = new Dictionary<string, Cut>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Material> Surfaces = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly Dictionary<string, bool> Whole = new Dictionary<string, bool>(StringComparer.Ordinal);

        /// <summary>Forgets every mesh and material (Game.ResetStatics through GameExtras).</summary>
        public static void ResetStatics()
        {
            Cuts.Clear();
            Surfaces.Clear();
            Whole.Clear();
            ResetRow();
        }

        // ------------------------------------------------------------------ machines

        /// <summary>Gives a freshly built machine its made pieces (called by the three fights right after UnderBossMachine.Build).</summary>
        public static void Dress(MachineRig rig, string boss)
        {
            if (!LookMats.On || rig == null || rig.Spec == null || rig.Parts == null || rig.Parts.Length == 0) return;
            try
            {
                List<Renderer> near = new List<Renderer>(rig.Parts.Length), far = new List<Renderer>(rig.Parts.Length);
                for (int i = 0; i < rig.Parts.Length; i++)
                {
                    string file;
                    bool mirror;
                    MeshRenderer own = rig.Renderers[i];
                    if (own == null || !LookBossBodyRules.Piece(boss, rig.Spec.Parts[i].Name, out file, out mirror) || !LookGear.Has(file)) continue;
                    MeshFilter filter = own.GetComponent<MeshFilter>();
                    Cut lit = Get(file, 0, Take.Lit);
                    if (filter == null) continue;
                    for (int level = 0; level < 2; level++)
                    {
                        MeshRenderer r = Hang(rig.Parts[i], boss, file, level, Take.Solid, mirror, own.shadowCastingMode);
                        if (r != null) (level == 0 ? near : far).Add(r);
                        r = Hang(rig.Parts[i], boss, file, level, Take.Clear, mirror, ShadowCastingMode.Off);
                        if (r != null) (level == 0 ? near : far).Add(r);
                    }
                    // The old shape goes last: whatever failed above leaves the piece as it was. The lit faces are the same on both sides.
                    filter.sharedMesh = lit.Mesh;
                    own.sharedMaterials = Paint(boss, lit.Slots);
                    own.shadowCastingMode = ShadowCastingMode.Off;
                }
                Transform root = rig.Parts[0] != null ? rig.Parts[0].parent : null;
                Levels(root, near, far, 0.10f);
            }
            catch (Exception e)
            {
                Log.Exception("Look boss body " + boss, e);
            }
        }

        // ------------------------------------------------------------------ walkers

        /// <summary>The bending body this look wears instead of its species' body, or null (HumanoidRig asks through LookBeast.For).</summary>
        public static string BodyOf(Appearance look)
        {
            if (look.Creature == HumanoidCreature.None || !LookMats.On) return null;
            string boss = LookBossBodyRules.WalkerOf(look.Creature, look.CreatureScale, look.ArmorColor);
            if (boss == null) return look.Creature == HumanoidCreature.GlacierTitan ? LookBossBodyRules.Ice : null;
            return Complete(boss) ? LookBossBodyRules.Under(boss) : null;
        }

        /// <summary>True when every piece of a walking boss has its file: half a suit is never worn.</summary>
        private static bool Complete(string boss)
        {
            bool all;
            if (Whole.TryGetValue(boss, out all)) return all;
            BossPiece[] suit = LookBossBodyRules.SuitOf(boss);
            all = suit != null;
            for (int i = 0; all && i < suit.Length; i++) all = LookGear.Has(suit[i].File);
            Whole[boss] = all;
            return all;
        }

        /// <summary>Hangs the suit on the bones of a rig that has just been built. Does nothing for everybody else.</summary>
        public static void Wear(HumanoidRig rig)
        {
            if (rig == null) return;
            string boss = LookBossBodyRules.WalkerOf(rig.Look.Creature, rig.Look.CreatureScale, rig.Look.ArmorColor);
            if (boss == null || BodyOf(rig.Look) == null) return;
            try
            {
                LookBossWalker old = rig.GetComponent<LookBossWalker>();
                if (old != null) old.Drop();
                LookBossWalker suit = old != null ? old : rig.gameObject.AddComponent<LookBossWalker>();
                BossPiece[] pieces = LookBossBodyRules.SuitOf(boss);
                List<Renderer> near = new List<Renderer>(40), far = new List<Renderer>(40);
                suit.Begin(rig, Shining(boss));
                for (int i = 0; i < pieces.Length; i++)
                {
                    BossPiece p = pieces[i];
                    if (p.Bone >= rig.Bones.Length || rig.Bones[p.Bone] == null) continue;
                    GameObject node = new GameObject("Look " + p.File);
                    node.layer = rig.gameObject.layer;
                    node.transform.SetParent(rig.Bones[p.Bone], false);
                    for (int level = 0; level < 2; level++)
                    {
                        List<Renderer> into = level == 0 ? near : far;
                        MeshRenderer solid = Hang(node.transform, boss, p.File, level, Take.Solid, p.Mirror, ShadowCastingMode.On);
                        MeshRenderer clear = Hang(node.transform, boss, p.File, level, Take.Clear, p.Mirror, ShadowCastingMode.On);
                        if (solid != null) into.Add(solid);
                        if (clear != null) into.Add(clear);
                        suit.Take(p, node.transform, solid, clear, level == 0 ? Hang(node.transform, boss, p.File, 0, Take.Lit, p.Mirror, ShadowCastingMode.Off) : null);
                    }
                }
                suit.Levels = Levels(rig.transform, near, far, 0.10f);
            }
            catch (Exception e)
            {
                Log.Exception("Look boss suit", e);
            }
        }

        /// <summary>The light of a walking boss's heart and eyes at rest.</summary>
        private static Color Light(string boss)
        {
            return boss == LookBossBodyRules.Castellan ? new Color(0.70f, 0.52f, 1f) * 2.3f : new Color(0.10f, 0.95f, 0.85f) * 2.1f;
        }

        /// <summary>The same light as the numbers the shader gets, equal to what the heart's material has at rest.</summary>
        private static Color Shining(string boss)
        {
            Color c = Light(boss);
            float top = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            return new Color(c.r / top, c.g / top, c.b / top).linear * (top * 0.85f);
        }

        // ------------------------------------------------------------------ meshes

        private static MeshRenderer Hang(Transform parent, string boss, string file, int level, Take take, bool mirror, ShadowCastingMode shadows)
        {
            Cut c = Get(file, level, take);
            if (c.Mesh == null) return null;
            GameObject go = new GameObject(file + (level == 0 ? " near " : " far ") + take);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            if (mirror) go.transform.localScale = new Vector3(-1f, 1f, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = c.Mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = Paint(boss, c.Slots);
            r.shadowCastingMode = shadows;
            return r;
        }

        /// <summary>The faces of some slots of a part as a mesh of their own, shared by every boss that wears it (Mesh is null when there are none).</summary>
        private static Cut Get(string file, int level, Take take)
        {
            string key = file + "/" + level + "/" + (int)take;
            Cut c;
            if (Cuts.TryGetValue(key, out c) && (c.Mesh != null || c.Slots.Length == 0)) return c;
            GearPart p = LookGear.Get(file, level);
            List<string> slots = new List<string>();
            List<int[]> faces = new List<int[]>();
            int[] to = new int[p.Points.Length];
            for (int i = 0; i < to.Length; i++) to[i] = -1;
            List<Vector3> at = new List<Vector3>(), up = new List<Vector3>();
            List<Color32> shade = new List<Color32>();
            for (int s = 0; s < p.Slots.Length; s++)
            {
                Take mine = LookBossBodyRules.Lit(p.Slots[s]) ? Take.Lit : p.Slots[s] == "glass" || p.Slots[s] == "crystal" ? Take.Clear : Take.Solid;
                if (mine != take || p.Faces[s].Length == 0) continue;
                int[] f = new int[p.Faces[s].Length];
                for (int i = 0; i < f.Length; i++)
                {
                    int v = p.Faces[s][i];
                    if (to[v] < 0)
                    {
                        to[v] = at.Count;
                        at.Add(p.Points[v]);
                        up.Add(p.Normals[v]);
                        // A crystal knows its foot from its tip: milky below, clear above.
                        shade.Add(p.Slots[s] == "crystal" ? new Color32(p.Shade[v].r, 128, 128, (byte)(191f + 64f * Mathf.Clamp01(p.Uv[v].y))) : p.Shade[v]);
                    }
                    f[i] = to[v];
                }
                slots.Add(p.Slots[s]);
                faces.Add(f);
            }
            c = new Cut { Slots = slots.ToArray() };
            if (faces.Count > 0)
            {
                Mesh m = new Mesh { name = "Look " + key };
                m.SetVertices(at);
                m.SetNormals(up);
                m.SetUVs(0, new Vector2[at.Count]);
                m.SetColors(shade);
                m.subMeshCount = faces.Count;
                for (int i = 0; i < faces.Count; i++) m.SetTriangles(faces[i], i, false);
                m.RecalculateBounds();
                c.Mesh = m;
            }
            Cuts[key] = c;
            return c;
        }

        /// <summary>One group for the whole boss: the full shape close by, the light one from some twenty five metres on.</summary>
        private static LODGroup Levels(Transform root, List<Renderer> near, List<Renderer> far, float change)
        {
            if (root == null || near.Count == 0 || far.Count == 0) return null;
            GameObject go = new GameObject("Look levels");
            go.transform.SetParent(root, false);
            LODGroup g = go.AddComponent<LODGroup>();
            g.SetLODs(new[] { new LOD(change, near.ToArray()), new LOD(0.004f, far.ToArray()) });
            g.RecalculateBounds();
            return g;
        }

        // ------------------------------------------------------------------ surfaces

        private static Material[] Paint(string boss, string[] slots)
        {
            Material[] m = new Material[slots.Length];
            for (int i = 0; i < m.Length; i++) m[i] = Surface(boss, slots[i]);
            return m;
        }

        private static Material Surface(string boss, string slot)
        {
            string key = boss + " " + slot;
            Material m;
            if (Surfaces.TryGetValue(key, out m) && m != null) return m;
            bool castle = boss == LookBossBodyRules.Castellan;
            switch (slot)
            {
                case "iron": m = LookGear.Worn("steel", castle ? new Color(0.47f, 0.47f, 0.55f) : new Color(0.50f, 0.51f, 0.53f)); break;
                case "brass": m = LookGear.Worn("gild", new Color(0.60f, 0.41f, 0.17f)); break;
                case "gild": m = LookGear.Worn("gild", new Color(0.82f, 0.57f, 0.22f)); break;
                case "stone": m = Natural(key, new LookRow { Map = "RockCliff", Tile = 1.5f, Desat = 0.75f, Bump = 1.3f, Smooth = 0.55f }, new Color(0.42f, 0.41f, 0.38f)); break;
                case "root": m = Natural(key, new LookRow { Map = "Bark", Tile = 0.62f, Desat = 0.35f, Bump = 1.7f, Smooth = 0.4f }, new Color(0.34f, 0.235f, 0.155f)); break;
                case "moss": m = Natural(key, new LookRow { Map = "Grass", Tile = 0.55f, Desat = 0.6f, Bump = 1.2f, Smooth = 0.2f }, new Color(0.20f, 0.27f, 0.075f)); break;
                case "crystal":
                    m = castle
                        ? LookMats.Crystal("Look veilglass", new Color(0.74f, 0.66f, 0.92f), new Color(0.25f, 0.13f, 0.46f), new Color(0.26f, 0.13f, 0.52f), 0.30f)
                        : LookMats.Crystal("Look stormroot crystal", new Color(0.26f, 0.72f, 0.70f), new Color(0.03f, 0.24f, 0.27f), new Color(0.06f, 0.46f, 0.48f), 0.38f);
                    if (m == null) break;
                    m.SetFloat("_Scale", 0.45f);
                    m.SetFloat("_Kit", 1f);
                    break;
                case "coals": m = LookMats.Coals(new Color(1f, 0.42f, 0.10f), 2.6f); break;
                case "gem": m = LookMats.GearGlow(new Color(1f, 0.66f, 0.27f), 1.9f); break;
                case "heart":
                {
                    Color c = Light(boss);
                    float top = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    m = LookMats.GearGlow(new Color(c.r / top, c.g / top, c.b / top), top);
                    break;
                }
                case "core": m = Mats.Emissive(new Color(1f, 0.68f, 0.28f), 2.2f); break;
                case "glass":
                {
                    Shader s = Resources.Load<Shader>("Look/Shaders/LookGlass");
                    if (s == null) break;
                    m = new Material(s) { name = "Look boss gauge glass" };
                    m.SetColor("_BaseColor", new Color(0.80f, 0.92f, 0.98f, 0.13f));
                    m.SetFloat("_Cells", 0f);
                    break;
                }
            }
            if (m == null) m = LookBossBodyRules.Lit(slot) ? Mats.Emissive(new Color(1f, 0.6f, 0.25f), 1.8f) : slot == "glass" || slot == "crystal" ? Mats.Glass : LookGear.Worn("steel", new Color(0.4f, 0.4f, 0.4f));
            Surfaces[key] = m;
            return m;
        }

        /// <summary>A scanned stone, bark or moss for something that moves: baked shade, and nothing that depends on the place in the world.</summary>
        private static Material Natural(string key, LookRow row, Color target)
        {
            row.Macro = row.Grime = row.Moss = row.Dust = row.Snow = row.Puddle = 0f;
            row.Wet = 0.4f;
            Material m = LookMats.Make("Look boss " + key, row, LookMats.TintTo(row, target));
            if (m != null) m.SetFloat("_VColor", 1f);
            return m;
        }
    }
}
