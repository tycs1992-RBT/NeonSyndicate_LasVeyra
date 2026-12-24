using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>What stands on the plinths: the found Artifacts (one skinned mesh), the grey glass outlines and the lines of the empty ones.</summary>
    public sealed partial class ReliquaryView
    {
        /// <summary>Gathers kit meshes into one skinned mesh: every added mesh hangs rigidly on one bone, triangles are sorted by material.</summary>
        private sealed class Pile
        {
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<Color32> Shades = new List<Color32>();
            public readonly List<BoneWeight> Weights = new List<BoneWeight>();
            public readonly List<Transform> Bones = new List<Transform>();
            public readonly List<string> Keys = new List<string>();
            public readonly List<List<int>> Tris = new List<List<int>>();

            public int Bone(Transform t)
            {
                Bones.Add(t);
                return Bones.Count - 1;
            }

            /// <summary>Adds a kit mesh on a bone. id says whose "crystal" slot it is (-1: none).</summary>
            public void Add(Mesh mesh, string[] slots, int id, int bone, Matrix4x4 m)
            {
                if (mesh == null || !mesh.isReadable) return;
                Vector3[] v = mesh.vertices, n = mesh.normals;
                Vector2[] uv = mesh.uv;
                Color32[] c = mesh.colors32;
                int first = Points.Count;
                BoneWeight w = new BoneWeight { boneIndex0 = bone, weight0 = 1f };
                for (int i = 0; i < v.Length; i++)
                {
                    Points.Add(m.MultiplyPoint3x4(v[i]));
                    Normals.Add(i < n.Length ? m.MultiplyVector(n[i]).normalized : Vector3.up);
                    Uvs.Add(i < uv.Length ? uv[i] : Vector2.zero);
                    Shades.Add(i < c.Length ? c[i] : new Color32(255, 128, 128, 255));
                    Weights.Add(w);
                }
                for (int s = 0; s < mesh.subMeshCount && s < slots.Length; s++)
                {
                    string slot = slots[s];
                    int family = slot.StartsWith("in_", System.StringComparison.Ordinal) ? ArtifactLook.SlotFamily("c_" + slot.Substring(3), id) : ArtifactLook.SlotFamily(slot, id);
                    string key = family >= 0 ? "f" + family : slot;
                    int at = Keys.IndexOf(key);
                    if (at < 0)
                    {
                        Keys.Add(key);
                        Tris.Add(new List<int>());
                        at = Keys.Count - 1;
                    }
                    int[] t = mesh.GetTriangles(s);
                    List<int> list = Tris[at];
                    for (int i = 0; i < t.Length; i++) list.Add(first + t[i]);
                }
            }
        }

        private Transform Bone(string name, Transform parent, Vector3 at)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go.transform;
        }

        /// <summary>The skinned mesh of everything that moves or glows, and the holders of the small meshes Show makes again.</summary>
        private void MakeShown()
        {
            Pile pile = new Pile();
            Transform bones = Bone("Shown", transform, Vector3.zero);
            LookPart inlay = LookKit.Get("relic_hall_inlay");
            if (inlay != null && inlay.Levels.Length > 0) pile.Add(inlay.Levels[0], inlay.Slots[0], -1, pile.Bone(Bone("Still", bones, Vector3.zero)), Matrix4x4.identity);
            for (int i = 0; i < ReliquaryLayout.Count; i++)
            {
                LookPart body = LookKit.Get("relic_" + i);
                if (body == null || body.Levels.Length == 0) continue;
                ArtifactRow row = ArtifactTable.Rows[i];
                float k = ReliquaryLayout.ShownSize / Mathf.Max(0.01f, row.Span);
                _body[i] = Bone("Artifact " + i, bones, ReliquaryLayout.PlinthAt(i) + Vector3.up * ReliquaryLayout.ArtifactHeight);
                pile.Add(body.Levels[0], body.Slots[0], i, pile.Bone(_body[i]), Matrix4x4.Scale(Vector3.one * k) * Matrix4x4.Translate(-row.Mid));
                LookPart part = LookKit.Get("relic_" + i + "_m");
                if (part == null || part.Levels.Length == 0) continue;
                _part[i] = Bone("Moving part", _body[i], (row.Pivot - row.Mid) * k);
                pile.Add(part.Levels[0], part.Slots[0], i, pile.Bone(_part[i]), Matrix4x4.Scale(Vector3.one * k));
            }
            LookPart leaf = LookKit.Get("relic_hall_petal");
            for (int j = 0; j < _leaf.Length && leaf != null && leaf.Levels.Length > 0; j++)
            {
                _leaf[j] = Bone("Eye leaf", bones, ReliquaryLayout.Polar(ReliquaryLayout.HingeRadius, 22.5f + 45f * j, ReliquaryLayout.HingeHeight));
                pile.Add(leaf.Levels[0], leaf.Slots[0], -1, pile.Bone(_leaf[j]), Matrix4x4.identity);
            }
            LookPart ring = LookKit.Get("relic_hall_ring");
            if (ring != null && ring.Levels.Length > 0)
            {
                _ring = Bone("Worn ring", bones, Vector3.zero);
                pile.Add(ring.Levels[0], ring.Slots[0], -1, pile.Bone(_ring), Matrix4x4.identity);
            }
            if (pile.Points.Count > 0 && pile.Keys.Count > 0)
            {
                Mesh mesh = Keep(new Mesh { name = "Reliquary shown", indexFormat = IndexFormat.UInt32 });
                mesh.SetVertices(pile.Points);
                mesh.SetNormals(pile.Normals);
                mesh.SetUVs(0, pile.Uvs);
                mesh.SetColors(pile.Shades);
                mesh.subMeshCount = pile.Keys.Count;
                Material[] mats = new Material[pile.Keys.Count];
                for (int s = 0; s < pile.Keys.Count; s++)
                {
                    mesh.SetTriangles(pile.Tris[s], s, false);
                    string key = pile.Keys[s];
                    mats[s] = key.Length == 2 && key[0] == 'f' ? Or(_glow[key[1] - '0'], ArtifactLook.Crystal(key[1] - '0')) : ArtifactLook.Metal(key);
                }
                mesh.boneWeights = pile.Weights.ToArray();
                Matrix4x4[] poses = new Matrix4x4[pile.Bones.Count];
                for (int i = 0; i < poses.Length; i++) poses[i] = Matrix4x4.identity;
                mesh.bindposes = poses;
                mesh.bounds = new Bounds(new Vector3(0f, 6f, 0f), new Vector3(22f, 14f, 22f));
                GameObject go = new GameObject("Shown mesh");
                go.transform.SetParent(transform, false);
                SkinnedMeshRenderer smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh;
                smr.bones = pile.Bones.ToArray();
                smr.rootBone = transform;
                smr.sharedMaterials = mats;
                smr.quality = SkinQuality.Bone1;
                smr.updateWhenOffscreen = false;
                smr.localBounds = mesh.bounds;
                smr.shadowCastingMode = ShadowCastingMode.On;
            }
            else Log.Warn("Reliquary: no Artifact parts could be read, the plinths stay bare.");

            // Grey glass for the outlines of the ones not found yet, pale chalk for their lines.
            Material glass = LookMats.Crystal("Reliquary grey glass", new Color(0.30f, 0.32f, 0.36f), new Color(0.05f, 0.05f, 0.06f), new Color(0.035f, 0.04f, 0.05f), 0.55f);
            if (glass != null) Keep(glass); else glass = Mats.Glass;
            _ghosts = Keep(new Mesh { name = "Reliquary outlines" });
            _ghostsR = Shapes.MeshObject("Outlines", _ghosts, new[] { glass }, transform, false).GetComponent<Renderer>();
            _lines = Keep(new Mesh { name = "Reliquary lines" });
            _linesR = Shapes.MeshObject("Lines", _lines, new[] { Mats.Solid(new Color(0.62f, 0.60f, 0.55f), 0.1f) }, transform, false).GetComponent<Renderer>();
            // The lines of the Artifacts he found stay on the wall, laid in gold.
            _told = Keep(new Mesh { name = "Reliquary told lines" });
            _toldR = Shapes.MeshObject("Told lines", _told, new[] { LookMats.GearGlow(new Color(1f, 0.72f, 0.34f), 0.55f) ?? Mats.Solid(new Color(0.85f, 0.62f, 0.30f), 0.5f) }, transform, false).GetComponent<Renderer>();
        }

        /// <summary>Makes the outlines and the lines of the empty plinths again.</summary>
        private void ShowEmpty()
        {
            try
            {
                if (_signs == null) MakeSigns();
                ShowSigns();
            }
            catch (System.Exception e) { Log.Exception("Reliquary: the great signs", e); }
            List<CombineInstance> ghosts = new List<CombineInstance>(), lines = new List<CombineInstance>(), told = new List<CombineInstance>();
            LookPart text = LookKit.Get("relic_hall_lines");
            for (int i = 0; i < ReliquaryLayout.Count; i++)
            {
                bool found = (_owned >> i & 1) != 0;
                LookPart body = found ? null : LookKit.Get("relic_" + i);
                if (body != null && body.Levels.Length > 0)
                {
                    Mesh small = body.Levels[Mathf.Min(1, body.Levels.Length - 1)];
                    ArtifactRow row = ArtifactTable.Rows[i];
                    Vector3 foot = ReliquaryLayout.PlinthAt(i), outward = new Vector3(foot.x, 0f, foot.z).normalized;
                    Matrix4x4 m = Matrix4x4.TRS(foot + Vector3.up * ReliquaryLayout.ArtifactHeight, Quaternion.LookRotation(outward, Vector3.up), Vector3.one * (ReliquaryLayout.ShownSize / Mathf.Max(0.01f, row.Span))) * Matrix4x4.Translate(-row.Mid);
                    for (int s = 0; small != null && small.isReadable && s < small.subMeshCount; s++) ghosts.Add(new CombineInstance { mesh = small, subMeshIndex = s, transform = m });
                }
                if (text == null || text.Levels.Length == 0 || !text.Levels[0].isReadable) continue;
                int slot = System.Array.IndexOf(text.Slots[0], "l" + i);
                if (slot >= 0) (found ? told : lines).Add(new CombineInstance { mesh = text.Levels[0], subMeshIndex = slot, transform = Matrix4x4.identity });
            }
            Fill(_ghosts, _ghostsR, ghosts);
            Fill(_lines, _linesR, lines);
            Fill(_told, _toldR, told);
        }

        private static void Fill(Mesh mesh, Renderer r, List<CombineInstance> parts)
        {
            if (mesh == null) return;
            // Kit meshes pack their normals: the engine's own joining drops them.
            LookJoin.Into(mesh, parts);
            if (r != null) r.enabled = parts.Count > 0;
        }
    }
}
