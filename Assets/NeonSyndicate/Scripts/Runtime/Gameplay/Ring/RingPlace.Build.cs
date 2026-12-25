using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>Building the ring: kit parts, their surfaces, the simple colliders, the twelve forms on the stand, the lights.</summary>
    public sealed partial class RingPlace
    {
        private static readonly string[] FamilyName = { "ember", "storm", "void", "glass" };
        // Where the light sits in a gate and in the landmark, in the part's own size: height, radius, glowing cracks, breathing.
        private static readonly Vector4[] GateHeart = { new Vector4(0.62f, 0.50f, 1.05f, 1f), new Vector4(0.66f, 0.52f, 0.30f, 0.5f), new Vector4(0.58f, 0.46f, 0.60f, 0.7f), new Vector4(0.62f, 0.50f, 0.45f, 0.2f) };

        private readonly Material[] _inlay = new Material[5];      // four quarters and the seal
        private readonly Material[] _gate = new Material[4];
        private readonly Color[] _gateHeart = new Color[4], _gateHot = new Color[4];
        private readonly Light[] _lamp = new Light[4];
        private Material _mark, _curtainMat;
        private Color _markHeart, _markHot;
        private Transform _curtain;

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>Makes everything. False when the kit parts are missing, so nothing half built is left standing.</summary>
        private bool Make()
        {
            LookPart works = LookKit.Get("ring_works"), light = LookKit.Get("ring_light");
            if (works == null || light == null) return false;
            for (int i = 0; i < 4; i++) _inlay[i] = Glowing("Ring inlay " + FamilyName[i], BattleFx.Tint((WarFamily)i));
            _inlay[4] = Glowing("Ring seal", SealLight);
            Place(works, "Ring stone", Vector3.zero, Quaternion.identity, 1f, true, Surface);
            Place(light, "Ring light", Vector3.zero, Quaternion.identity, 1f, false, Surface);
            for (int g = 0; g < RingLayout.Gates; g++)
            {
                int f = RingLayout.GateFamily(g);
                LookPart part = LookKit.Get("ring_gate_" + FamilyName[f]);
                if (part == null) return false;
                _gate[g] = Crystal(FamilyName[f], GateHeart[f], out _gateHeart[g], out _gateHot[g]);
                Material m = _gate[g];
                Place(part, "Ring gate " + FamilyName[f], RingLayout.Gate(g), Quaternion.Euler(0f, 90f - RingLayout.GateAngle(g), 0f), RingLayout.GateScale, true, delegate { return m; });
            }
            LookPart mark = LookKit.Get("ring_mark");
            if (mark == null) return false;
            _mark = Crystal("glass", new Vector4(0.26f, 0.17f, 1.5f, 0.4f), out _markHeart, out _markHot);
            // The landmark is deep red amber with gold in its cracks: the heart of the ring, not one of the four, and never the
            // pale beige that a warm white light makes of it at night.
            _markHeart = new Color(0.17f, 0.075f, 0.008f);
            _markHot = new Color(0.72f, 0.36f, 0.035f);
            if (_mark.HasProperty("_BaseColor")) _mark.SetColor("_BaseColor", new Color(0.34f, 0.115f, 0.010f));
            if (_mark.HasProperty("_Hue")) _mark.SetFloat("_Hue", 0.85f);
            if (_mark.HasProperty("_Deep")) _mark.SetFloat("_Deep", 0.9f);
            Place(mark, "Ring landmark", RingLayout.Mark, Quaternion.Euler(0f, 25f, 0f), RingLayout.MarkTall, true, delegate { return _mark; });
            MakeSolids();
            MakeCurtain();
            MakeLamps();
            try { MakeForms(); }
            catch (Exception e) { Log.Exception("Proving Ring forms", e); }
            return true;
        }

        private void Place(LookPart part, string name, Vector3 at, Quaternion turn, float scale, bool shadows, Func<string, Material> surface)
        {
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = surface(slots[i]);
            Mesh mesh = part.Levels[0];
            if (name == "Ring stone" || name == "Ring light") mesh = CutBanners(mesh, mats, name, shadows);
            GameObject go = Shapes.MeshObject(name, mesh, mats, transform, shadows);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = Vector3.one * scale;
            go.isStatic = false;
            if (name.StartsWith("Ring gate", StringComparison.Ordinal) || name == "Ring landmark") NoteTall(go.GetComponent<Renderer>());
        }

        /// <summary>The surface of a slot of the stone and light parts, with a plain stand-in where the new look is off.</summary>
        private Material Surface(string slot)
        {
            bool look = LookKit.On;
            Material m = null;
            switch (slot)
            {
                case "floor":
                    // Dark polished stone: it mirrors the sky a little and lets the inlay carry the colour.
                    m = look ? Own(LookMats.Make("Ring floor", new LookRow { Map = "MarbleFloor", Tile = 2.4f, Desat = 0.9f, Tint = C(0.17f, 0.18f, 0.21f), Bump = 0.5f, Smooth = 0.7f, SmoothAdd = 0.06f, Grime = 0.3f, Moss = 0f, Dust = 0.25f, Snow = 0.6f, Wet = 0.6f })) : null;
                    if (m != null && m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
                    return m != null ? m : Mats.Solid(C(0.07f, 0.075f, 0.09f), 0.85f);
                case "stone": m = look ? LookKit.Surface("ring_works", "stone", "pale") : null; return m != null ? m : Mats.Concrete;
                case "rock": m = look ? LookKit.Surface("ring_works", "rock", "void") : null; return m != null ? m : Mats.Solid(C(0.16f, 0.15f, 0.15f), 0.3f);
                case "gild": m = look ? LookKit.Surface("ring_works", "gild", "") : null; return m != null ? m : Mats.Chrome;
                case "iron": m = look ? LookKit.Surface("ring_works", "iron", "") : null; return m != null ? m : Mats.DarkMetal;
                case "cloth": return Mats.Solid(C(0.10f, 0.09f, 0.14f), 0.2f);
                case "in_ember": return _inlay[0];
                case "in_storm": return _inlay[1];
                case "in_void": return _inlay[2];
                case "in_glass": return _inlay[3];
                case "seal": return _inlay[4];
                default: return Mats.Concrete;
            }
        }

        /// <summary>Cut crystal that carries its own light, one of a kind so the mood can change it.</summary>
        private Material Glowing(string name, Color c)
        {
            Material from = LookMats.GearGlow(c, 1f);
            Material m = Own(new Material(from != null ? from : Mats.Emissive(c, 1f)));
            m.name = name;
            return m;
        }

        /// <summary>The grown crystal of a family with the light set where a gate holds it. Gives back its two heart colours.</summary>
        private Material Crystal(string family, Vector4 heart, out Color light, out Color hot)
        {
            Material from = LookMats.FamilyCrystal(family);
            Color tint = LookPower.Light(family);
            Material m = Own(new Material(from != null ? from : Mats.Emissive(tint, 1.1f)));
            m.name = "Ring crystal " + family;
            light = tint;
            hot = tint;
            if (from != null)
            {
                if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
                m.SetVector("_Heart", heart);
                light = m.GetColor("_HeartColor");
                hot = m.GetColor("_HotColor");
                // Storm and Glass are pale by nature: at the ring their gates hold a clear light of their own.
                if (family == "storm") { light = new Color(0.02f, 0.34f, 0.38f); hot = new Color(0.06f, 0.70f, 0.78f); }
                // Ember is dark red glass with a fire inside, never a white lamp.
                if (family == "ember")
                {
                    light = new Color(0.30f, 0.045f, 0.004f);
                    hot = new Color(0.95f, 0.25f, 0.03f);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.15f, 0.022f, 0.005f));
                    m.SetFloat("_Hue", 0.9f);
                }
                // Void is black stone with violet in its cracks, never a lilac lamp.
                if (family == "void")
                {
                    light = new Color(0.07f, 0.012f, 0.24f);
                    hot = new Color(0.42f, 0.10f, 0.95f);
                    m.SetFloat("_NightDark", 1f);
                }
                // Glass stays a dark clear blue with light only in its heart: pale it burned out white against the sky.
                if (family == "glass")
                {
                    light = new Color(0.05f, 0.32f, 0.50f);
                    hot = new Color(0.16f, 0.62f, 0.80f);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.10f, 0.27f, 0.38f));
                }
            }
            return m;
        }

        private void MakeSolids()
        {
            GameObject root = new GameObject("Ring solids");
            root.transform.SetParent(transform, false);
            root.layer = Layers.World;
            GameObject posts = new GameObject("Ring posts");
            posts.transform.SetParent(root.transform, false);
            posts.layer = Layers.World;
            _posts = posts.transform;
            RingSolid[] solids = RingLayout.Solids();
            for (int i = 0; i < solids.Length; i++)
            {
                GameObject go = new GameObject("Solid");
                go.layer = Layers.World;
                go.transform.SetParent(i < solids.Length - RingLayout.FloorBoxes ? _posts : root.transform, false);
                go.transform.localPosition = solids[i].At;
                go.transform.localRotation = Quaternion.Euler(0f, solids[i].Yaw, 0f);
                go.AddComponent<BoxCollider>().size = solids[i].Size;
            }
        }

        /// <summary>The low curtain of light around the floor: one thin band, look only, hidden until a bout.</summary>
        private void MakeCurtain()
        {
            const int n = 72;
            List<Vector3> p = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                Vector3 at = RingLayout.Polar(Radius + 0.04f, i * 360f / n);
                p.Add(at);
                p.Add(at + Vector3.up);
                uv.Add(new Vector2(i * 0.5f, 0.02f));
                uv.Add(new Vector2(i * 0.5f, 0.98f));
                if (i == n) break;
                int k = i * 2;
                t.Add(k); t.Add(k + 1); t.Add(k + 3); t.Add(k); t.Add(k + 3); t.Add(k + 2);
                t.Add(k); t.Add(k + 3); t.Add(k + 1); t.Add(k); t.Add(k + 2); t.Add(k + 3);
            }
            Mesh mesh = Own(new Mesh { name = "Ring curtain" });
            mesh.SetVertices(p);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            // Bright at the foot, gone at the top.
            Texture2D fade = Own(new Texture2D(2, 32, TextureFormat.RGBA32, false) { name = "Ring curtain fade", wrapMode = TextureWrapMode.Clamp });
            for (int y = 0; y < 32; y++)
            {
                float v = 1f - y / 31f, a = v * v * (0.55f + 0.45f * v);
                if (y == 0) a *= 0.6f;
                fade.SetPixel(0, y, new Color(a, a, a, a));
                fade.SetPixel(1, y, new Color(a, a, a, a));
            }
            fade.Apply(false, true);
            _curtainMat = Own(Mats.Additive("Ring curtain", Color.white, fade));
            GameObject go = Shapes.MeshObject("Ring curtain", mesh, new[] { _curtainMat }, transform, false);
            go.GetComponent<MeshRenderer>().receiveShadows = false;
            _curtain = go.transform;
            _curtain.localPosition = new Vector3(0f, RingLayout.Top, 0f);
            _curtain.localScale = new Vector3(1f, 0.01f, 1f);
            go.SetActive(false);
        }

        /// <summary>One small light without shadows in each gate: none on Low, the two northern ones on Medium.</summary>
        private void MakeLamps()
        {
            int count = Settings.Graphics == GraphicsPreset.Low ? 0 : Settings.Graphics == GraphicsPreset.Medium ? 2 : 4;
            for (int g = 0; g < count; g++)
            {
                Vector3 at = RingLayout.Polar(RingLayout.GateRadius - 1.1f, RingLayout.GateAngle(g));
                at.y = 2.3f;
                _lamp[g] = HearthLook.Lamp(transform, at, BattleFx.Tint((WarFamily)RingLayout.GateFamily(g)), 7.5f, 1.2f);
            }
        }

        /// <summary>
        /// Hangs the twelve gauntlet forms under the beam of the stand, then joins them into one mesh for each surface, so
        /// twelve weapons cost a handful of draw calls. If joining fails the forms stay as they were hung.
        /// </summary>
        private void MakeForms()
        {
            Transform temp = new GameObject("Ring forms").transform;
            temp.SetParent(transform, false);
            for (int i = 0; i < RingLayout.Forms; i++)
            {
                Transform arm = new GameObject("Form " + i).transform;
                arm.SetParent(temp, false);
                arm.localPosition = RingLayout.FormSpot(i);
                // The arm points down, so a form hangs by its elbow end with the back of the hand turned away from the ring.
                arm.localRotation = Quaternion.Euler(0f, -RingLayout.FormAngle(i), 0f);
                arm.localScale = Vector3.one * 0.9f;
                Transform hand = new GameObject("Hand").transform;
                hand.SetParent(arm, false);
                hand.localPosition = new Vector3(0f, -LookArmRules.ArmLength, 0f);
                Transform stand = new GameObject("Stand").transform;
                stand.SetParent(arm, false);
                stand.localPosition = new Vector3(0f, -0.12f, 0f);
                LookArmShape shape = new LookArmShape((ArmKind)i, arm, hand, stand, LookArmRules.MadeFor, false);
                shape.Pose(1f, 1f, 0f, 0f);
            }
            LODGroup[] groups = temp.GetComponentsInChildren<LODGroup>(false);
            if (groups.Length == 0) { Destroy(temp.gameObject); return; }
            for (int level = 1; level <= 2; level++)
            {
                Dictionary<Material, List<CombineInstance>> by = new Dictionary<Material, List<CombineInstance>>();
                long triangles = 0;
                for (int i = 0; i < groups.Length; i++)
                {
                    LOD[] lods = groups[i].GetLODs();
                    if (lods.Length == 0) continue;
                    Renderer[] rs = lods[Mathf.Min(level, lods.Length - 1)].renderers;
                    if (rs == null || rs.Length == 0 || rs[0] == null) continue;
                    MeshFilter f = rs[0].GetComponent<MeshFilter>();
                    if (f == null || f.sharedMesh == null) continue;
                    Material[] mats = rs[0].sharedMaterials;
                    Matrix4x4 m = transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                    for (int s = 0; s < f.sharedMesh.subMeshCount && s < mats.Length; s++)
                    {
                        if (mats[s] == null) continue;
                        List<CombineInstance> list;
                        if (!by.TryGetValue(mats[s], out list)) by[mats[s]] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = m });
                        triangles += f.sharedMesh.GetIndexCount(s) / 3;
                    }
                }
                // The finer shape when it is cheap enough, else the thin one.
                if (level == 1 && triangles > 16000) continue;
                GameObject joined = new GameObject("Ring forms joined");
                joined.transform.SetParent(transform, false);
                foreach (KeyValuePair<Material, List<CombineInstance>> pair in by)
                {
                    Mesh mesh = Own(new Mesh { name = "Ring forms " + pair.Key.name, indexFormat = IndexFormat.UInt32 });
                    mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                    Shapes.MeshObject("Forms " + pair.Key.name, mesh, new[] { pair.Key }, joined.transform, false);
                }
                Log.Info("Proving Ring: twelve forms, " + triangles + " triangles in " + by.Count + " meshes.");
                Destroy(temp.gameObject);
                return;
            }
        }
    }
}
