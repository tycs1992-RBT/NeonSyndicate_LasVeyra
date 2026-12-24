using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the carved shapes of the three fused bikes. Each moving part of a form (wing, plate, spine, fin) keeps its
    /// own transform, so everything that flaps, slides or flares now still does; only the plain shape under it is hidden and
    /// carved pieces are hung in its place, one level for near and a thin one for far. Without the part files, or with the
    /// look off, nothing is touched. No colliders.
    /// </summary>
    public static class LookFused
    {
        /// <summary>A joined mesh and the surface of each of its submeshes.</summary>
        private sealed class Carved
        {
            public Mesh Mesh;
            public string[] Slots;
        }

        private const string Prefix = "Look Fused ";
        private static readonly Dictionary<string, Carved> Meshes = new Dictionary<string, Carved>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Material> Surfaces = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly List<GameObject> Shown = new List<GameObject>();
        private static int _step;

        public static void ResetStatics()
        {
            Meshes.Clear();
            Surfaces.Clear();
            Shown.Clear();
            _step = 0;
        }

        /// <summary>True when the look is on and every part file of this form is there.</summary>
        public static bool Has(string form)
        {
            if (!LookMats.On) return false;
            List<string> files = LookFusedRules.FilesOf(form);
            foreach (string f in files) if (!LookGear.Has(f)) return false;
            return files.Count > 0;
        }

        /// <summary>Hangs the carved pieces under the moving parts of a form and hides the plain shapes.</summary>
        public static void Dress(Transform root, FormBlueprint bp, Transform[] parts, MeshRenderer[] plain, bool low)
        {
            if (root == null || bp == null || !Has(bp.Form)) return;
            List<Renderer> near = new List<Renderer>(), far = new List<Renderer>();
            try
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    List<FusedPiece> pieces = LookFusedRules.Pieces(bp, i);
                    if (pieces.Count == 0) continue;
                    bool shadows = bp.Parts[i].CastShadows && !low && Settings.Graphics >= GraphicsPreset.Medium;
                    if (!low) near.Add(Hang(bp, i, 0, pieces, parts[i], shadows));
                    far.Add(Hang(bp, i, 1, pieces, parts[i], shadows));
                }
            }
            catch (Exception e)
            {
                // The plain form still stands, so nobody loses the fusion over its looks.
                Log.Exception("Look fused " + bp.Form, e);
                foreach (Renderer r in near) if (r != null) UnityEngine.Object.Destroy(r.gameObject);
                foreach (Renderer r in far) if (r != null) UnityEngine.Object.Destroy(r.gameObject);
                return;
            }
            foreach (MeshRenderer r in plain) if (r != null) r.enabled = false;
            if (low) return;
            LODGroup group = root.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.13f, near.ToArray()), new LOD(0.006f, far.ToArray()) });
            // A fixed size, so opening wings never change the level.
            group.localReferencePoint = new Vector3(0f, 0.7f, 0f);
            group.size = 2.6f;
        }

        /// <summary>The cracks of the Kilnback flare while it braces, and calm down after.</summary>
        public static void Hot(Transform root, bool hot)
        {
            if (root == null || !LookMats.On) return;
            Material calm = Surface(FusionIds.Kilnback, "glow"), bright = Surface(FusionIds.Kilnback, "hot");
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                Material[] m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++) if (m[i] == calm || m[i] == bright) m[i] = hot ? bright : calm;
                r.sharedMaterials = m;
            }
        }

        private static MeshRenderer Hang(FormBlueprint bp, int index, int level, List<FusedPiece> pieces, Transform parent, bool shadows)
        {
            Carved c = Join(bp, index, level, pieces);
            Material[] mats = new Material[c.Slots.Length];
            for (int s = 0; s < mats.Length; s++) mats[s] = Surface(bp.Form, c.Slots[s]);
            GameObject go = Shapes.MeshObject(Prefix + bp.Parts[index].Name + " " + level, c.Mesh, mats, parent, shadows);
            go.layer = Layers.Vehicles;
            return go.GetComponent<MeshRenderer>();
        }

        /// <summary>The pieces of one moving part as one mesh, made once per form, bike and level.</summary>
        private static Carved Join(FormBlueprint bp, int index, int level, List<FusedPiece> pieces)
        {
            string key = bp.Form + "|" + bp.ChassisClass + "|" + bp.Parts.Count + "|" + index + "|" + level;
            Carved c;
            if (Meshes.TryGetValue(key, out c) && c.Mesh != null) return c;
            List<string> slots = new List<string>();
            foreach (FusedPiece piece in pieces)
                foreach (string s in LookGear.Get(piece.Part, level).Slots) if (!slots.Contains(s)) slots.Add(s);
            MeshBuilder b = new MeshBuilder(slots.Count);
            foreach (FusedPiece piece in pieces)
            {
                GearPart part = LookGear.Get(piece.Part, level);
                int[] subs = new int[part.Slots.Length];
                for (int s = 0; s < subs.Length; s++) subs[s] = slots.IndexOf(part.Slots[s]);
                b.AddPart(part.Points, part.Normals, part.Uv, Facets(part), part.Faces, subs, Matrix4x4.TRS(piece.At, Quaternion.Euler(piece.Pitch, 0f, 0f), piece.Scale));
            }
            c = new Carved { Mesh = b.ToMesh(Prefix + bp.Form + " " + bp.Parts[index].Name + " " + level), Slots = slots.ToArray() };
            Meshes[key] = c;
            return c;
        }

        /// <summary>The baked shade, with a tone of its own for every facet of the quartz and crystal.</summary>
        private static Color32[] Facets(GearPart part)
        {
            Color32[] c = (Color32[])part.Shade.Clone();
            for (int s = 0; s < part.Slots.Length; s++)
            {
                if (!LookFusedRules.IsCut(part.Slots[s])) continue;
                foreach (int v in part.Faces[s]) c[v] = LookFusedRules.Facet(part.Normals[v], part.Shade[v].r, part.Slots[s]);
            }
            return c;
        }

        // ------------------------------------------------------------------ surfaces

        private static Material Surface(string form, string slot)
        {
            string key = form + " " + slot;
            Material m;
            if (Surfaces.TryGetValue(key, out m) && m != null) return m;
            bool storm = form == FusionIds.Coilrunner;
            switch (slot)
            {
                case "scale": m = Cut(key, new Color(0.66f, 0.64f, 0.78f), new Color(0.20f, 0.18f, 0.32f), new Color(0.030f, 0.030f, 0.055f), 0.72f); break;
                case "crystal":
                    m = storm
                        ? Cut(key, new Color(0.22f, 0.50f, 0.80f), new Color(0.03f, 0.11f, 0.34f), new Color(0.055f, 0.20f, 0.52f), 0.34f)
                        : Cut(key, new Color(0.26f, 0.74f, 0.74f), new Color(0.03f, 0.25f, 0.29f), new Color(0.06f, 0.42f, 0.46f), 0.36f);
                    break;
                case "membrane":
                    m = storm
                        ? Cut(key, new Color(0.26f, 0.36f, 0.66f), new Color(0.05f, 0.09f, 0.27f), new Color(0.030f, 0.075f, 0.22f), 0.50f)
                        : Cut(key, new Color(0.24f, 0.55f, 0.60f), new Color(0.04f, 0.18f, 0.22f), new Color(0.020f, 0.13f, 0.15f), 0.55f);
                    break;
                case "glow": m = LookMats.GearGlow(form == FusionIds.Kilnback ? new Color(1f, 0.42f, 0.10f) : storm ? new Color(0.66f, 0.66f, 1f) : new Color(0.52f, 0.93f, 1f), 2.3f); break;
                case "hot": m = LookMats.GearGlow(new Color(1f, 0.56f, 0.18f), 5f); break;
                case "stone": m = Rock(key); break;
                case "copper": m = LookGear.Worn("brass", new Color(0.62f, 0.33f, 0.18f)); break;
                case "bone": m = LookGear.Worn("paint", new Color(0.66f, 0.61f, 0.51f)); break;
                case "steel": m = LookGear.Worn("steel", new Color(0.30f, 0.31f, 0.34f)); break;
                default: m = LookGear.Worn(slot, LookGear.Usual(slot)); break;
            }
            if (m == null)
            {
                Material[] plain = FusionArt.Palette(form);
                m = plain[slot == "hot" || slot == "glow" ? FormSlots.Glow : slot == "crystal" ? FormSlots.Crystal : slot == "membrane" ? FormSlots.Membrane : slot == "stone" || slot == "scale" ? FormSlots.Shell : FormSlots.Metal];
            }
            Surfaces[key] = m;
            return m;
        }

        private static Material Cut(string key, Color body, Color deep, Color glow, float cloudy)
        {
            Material m = LookMats.Crystal("Look fused " + key, body, deep, glow, cloudy);
            if (m == null) return null;
            m.SetFloat("_Scale", 0.35f);
            m.SetFloat("_Kit", 1f);
            return m;
        }

        /// <summary>Grey-brown rock from the scanned cliff, with nothing that depends on the place in the world.</summary>
        private static Material Rock(string key)
        {
            LookRow row = new LookRow { Map = "RockCliff", Tile = 1.1f, Desat = 0.65f, Bump = 1.2f, Smooth = 0.5f, Macro = 0f, Grime = 0f, Moss = 0f, Dust = 0f, Snow = 0f, Puddle = 0f, Wet = 0.4f };
            Material m = LookMats.Make("Look fused " + key, row, LookMats.TintTo(row, new Color(0.40f, 0.365f, 0.325f)));
            if (m != null) m.SetFloat("_VColor", 1f);
            return m;
        }

        // ------------------------------------------------------------------ looking at them

        /// <summary>
        /// Debug: puts the three fused bikes in front of the player, wings open. The second call folds the wings, braces and
        /// lights the cracks, the third call removes them.
        /// </summary>
        public static string Row()
        {
            _step = (_step + 1) % 3;
            if (_step == 0)
            {
                foreach (GameObject go in Shown) if (go != null) UnityEngine.Object.Destroy(go);
                Shown.Clear();
                return "The fused bikes are gone again.";
            }
            if (_step == 2)
            {
                foreach (GameObject go in Shown)
                {
                    FusionFormView v = go != null ? go.GetComponentInChildren<FusionFormView>(true) : null;
                    if (v == null) continue;
                    v.Pose.Spread = FormPose.IdleSpread;
                    v.Pose.Brace = v.Pose.Flare = 1f;
                    v.SetHot(true);
                }
                return "Wings folded, prow out, cracks hot, spines up. Call it again to remove them.";
            }
            if (Game.Player == null)
            {
                _step = 0;
                return "No player yet.";
            }
            Vector3 ahead = Game.Cam != null ? Game.Cam.FlatForward : Game.Player.transform.forward, right = new Vector3(ahead.z, 0f, -ahead.x);
            string[] classes = { FusionIds.Sport, FusionIds.Cruiser, FusionIds.Skiff };
            string text = "";
            for (int i = 0; i < FusionIds.Forms.Length; i++)
            {
                VehicleDef def = null;
                foreach (VehicleDef d in VehicleDb.All) if (d.IsBike && FusionRules.ChassisClassOf(d.Name) == classes[i % classes.Length]) { def = d; break; }
                if (def == null) continue;
                Vector3 at = Game.Player.transform.position + ahead * 7f + right * ((i - 1) * 3.6f);
                Vehicle bike = Vehicle.Spawn(def, TrafficManager.GroundAt(at), MathUtil.YawOf(-ahead) + 32f, def.Paints[0], true);
                Shown.Add(bike.gameObject);
                FusionFormView view = FusionFormView.Build(bike, FusionIds.Forms[i], FusionArt.UseLow);
                view.Show(1f);
                view.Pose.Spread = 1f;
                text += FusionIds.Title(FusionIds.Forms[i]) + (Has(FusionIds.Forms[i]) ? " (carved) " : " (plain) ") + "on " + def.Name + ". ";
            }
            return text + "Call it again to fold and flare, once more to remove them.";
        }
    }
}
