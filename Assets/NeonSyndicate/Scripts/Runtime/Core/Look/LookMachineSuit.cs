using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The suit of one machine or plated beast: ONE skinned mesh on the bones of the body below (every piece stiff on one bone), with at
    /// most three surfaces: painted metal and stone, light, and crystal or glass. It follows the body: hidden with it, brighter while a
    /// blow is wound up, pale for a moment when struck, dark after death. Pieces fall off with the breakable parts of the species, and from
    /// 25 m on the thin level is drawn.
    /// </summary>
    public sealed class LookMachineSuit : MonoBehaviour
    {
        /// <summary>The vertex of a kit file, exactly as LookKit lays it out.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Packed
        {
            public Vector3 At;
            public uint Normal, Shade, Uv;
        }

        private sealed class Level
        {
            public Mesh Mesh;
            public readonly List<int>[] Triangles = { new List<int>(), new List<int>(), new List<int>() };
            public readonly List<int>[] Groups = { new List<int>(), new List<int>(), new List<int>() };
        }

        private static readonly int Pulse = Shader.PropertyToID("_Glow"), Flash = Shader.PropertyToID("_HitFlash"), Emission = Shader.PropertyToID("_EmissionColor");

        private MachineBody _spec;
        private CharacterBase _owner;
        private Creature _creature;
        private SkinnedMeshRenderer _body, _suit;
        private Mesh _from;
        private Level[] _levels;
        private int[] _kinds;
        private MaterialPropertyBlock _read, _write;
        private Color _light;
        private bool _far, _shown = true, _failed;
        private int _broken;
        private float _sentLight = -1f, _sentFlash, _gone, _look;

        /// <summary>For pictures: a pulse of its own instead of the body's (below 0: the body's).</summary>
        public float Show = -1f;
        /// <summary>Triangles of the level drawn now (for the debug row).</summary>
        public int Triangles { get; private set; }

        /// <summary>Starts the suit; it builds itself as soon as the body below has its mesh.</summary>
        public void Begin(MachineBody spec, CharacterBase owner)
        {
            _spec = spec;
            _owner = owner;
            _creature = owner as Creature;
            Color c = spec.Light.linear * (spec.Power * 0.85f);
            _light = c;
        }

        private SkinnedMeshRenderer Body()
        {
            if (_creature != null) return _creature.CRig != null ? _creature.CRig.Renderer : null;
            return _owner != null && _owner.Rig != null ? _owner.Rig.Body : null;
        }

        private void LateUpdate()
        {
            if (_spec == null || _failed) return;
            SkinnedMeshRenderer body = Body();
            if (body == null || body.sharedMesh == null) return;
            if (body != _body || body.sharedMesh != _from)
            {
                // A new body below (first build, or the game built it anew): the suit is hung again.
                try { Bind(body); }
                catch (System.Exception e)
                {
                    _failed = true;
                    Log.Exception("Look machine " + _spec.File, e);
                    Drop();
                    return;
                }
                if (_failed) return;
            }
            if (_suit == null) return;
            Breaks();
            Near();
            bool show = body.enabled && body.gameObject.activeInHierarchy;
            if (show != _shown)
            {
                _shown = show;
                _suit.enabled = show;
            }
            if (!show) return;
            if (_read == null)
            {
                _read = new MaterialPropertyBlock();
                _write = new MaterialPropertyBlock();
            }
            body.GetPropertyBlock(_read);
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            float pulse = Show >= 0f ? Show : _read.HasFloat(Pulse) ? _read.GetFloat(Pulse) : 1f, flash = _read.HasFloat(Flash) ? HitTint.Strength(_read.GetFloat(Flash)) : 0f;
            if (_owner != null && _owner.IsDead) _gone = Mathf.MoveTowards(_gone, 1f, Time.deltaTime / 1.6f);
            float light = LookBossBodyRules.Shine(pulse, _gone, calm);
            if (calm) flash *= 0.35f;
            if (Mathf.Abs(light - _sentLight) < 0.02f && Mathf.Abs(flash - _sentFlash) < 0.02f && !(flash <= 0f && _sentFlash > 0f)) return;
            _sentLight = light;
            _sentFlash = flash;
            for (int s = 0; s < _kinds.Length; s++)
            {
                _write.Clear();
                if (_kinds[s] == 1) _write.SetVector(Emission, _light * light);       // SetVector: the numbers are linear already
                else if (_kinds[s] == 0 && flash > 0f) _write.SetVector(Emission, new Color(1f, 0.92f, 0.80f) * (flash * 0.40f));
                else { _suit.SetPropertyBlock(null, s); continue; }
                _suit.SetPropertyBlock(_write, s);
            }
        }

        /// <summary>Hangs the suit on the bones of a body.</summary>
        private void Bind(SkinnedMeshRenderer body)
        {
            Drop();
            _body = body;
            _from = body.sharedMesh;
            LookPart part = LookKit.Get(_spec.File);
            Transform[] bones = body.bones;
            Matrix4x4[] binds = _from.bindposes;
            if (part == null || part.Levels == null || part.Levels.Length == 0 || bones == null || binds == null || binds.Length < bones.Length) { Fail("no part or no bones"); return; }
            int[] map = new int[_spec.Bones.Length];
            Vector3[] rest = new Vector3[_spec.Bones.Length];
            for (int i = 0; i < map.Length; i++)
            {
                map[i] = _creature == null ? (i < bones.Length ? i : -1) : Find(bones, _spec.Bones[i]);
                if (map[i] < 0) { Fail("bone " + _spec.Bones[i] + " is missing"); return; }
                rest[i] = binds[map[i]].inverse.MultiplyPoint3x4(Vector3.zero);
            }
            int a = System.Array.IndexOf(_spec.Bones, _spec.From), b = System.Array.IndexOf(_spec.Bones, _spec.To);
            float grow = a >= 0 && b >= 0 ? LookMachineRules.Grow((rest[a] - rest[b]).magnitude, _spec.Span) : 1f;
            _levels = new Level[Mathf.Min(2, part.Levels.Length)];
            bool[] used = new bool[3];
            for (int l = 0; l < _levels.Length; l++) _levels[l] = Build(part, l, map, rest, grow, binds, used);
            List<int> kinds = new List<int>();
            List<Material> mats = new List<Material>();
            for (int k = 0; k < 3; k++)
            {
                if (!used[k]) continue;
                Material m = LookMachines.Surface(_spec, k);
                if (m == null) { Fail("no surface " + k); return; }
                kinds.Add(k);
                mats.Add(m);
            }
            _kinds = kinds.ToArray();
            GameObject go = new GameObject("Look machine suit");
            go.layer = body.gameObject.layer;
            go.transform.SetParent(body.transform.parent, false);
            go.transform.localPosition = body.transform.localPosition;
            go.transform.localRotation = body.transform.localRotation;
            go.transform.localScale = body.transform.localScale;
            _suit = go.AddComponent<SkinnedMeshRenderer>();
            _suit.bones = bones;
            _suit.rootBone = body.rootBone;
            _suit.quality = SkinQuality.Bone1;
            _suit.updateWhenOffscreen = false;
            _suit.sharedMaterials = mats.ToArray();
            _suit.shadowCastingMode = body.shadowCastingMode;
            Bounds box = body.localBounds;
            box.Expand(box.size.magnitude * 0.5f + 0.6f * grow);
            _suit.localBounds = box;
            _far = false;
            _broken = 0;
            _shown = true;
            _sentLight = -1f;
            Wear();
            if (_spec.Whole) body.forceRenderingOff = true;
        }

        private void Fail(string why)
        {
            _failed = true;
            Log.Warn("Look machine " + _spec.File + ": " + why + "; the old body stays.");
            Drop();
        }

        private static int Find(Transform[] bones, string name)
        {
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null && bones[i].name == name) return i;
            return -1;
        }

        /// <summary>One level as a skinned mesh: every corner goes from its bone's rest place, painted by the rules.</summary>
        private Level Build(LookPart part, int l, int[] map, Vector3[] rest, float grow, Matrix4x4[] binds, bool[] used)
        {
            Mesh from = part.Levels[l];
            string[] slots = part.Slots[l];
            Level level = new Level();
            using (Mesh.MeshDataArray all = Mesh.AcquireReadOnlyMeshData(from))
            {
                Mesh.MeshData data = all[0];
                NativeArray<Packed> source = data.GetVertexData<Packed>(0);
                NativeArray<uint> index = data.GetIndexData<uint>();
                int n = source.Length;
                Vector3[] at = new Vector3[n], normal = new Vector3[n];
                Color[] paint = new Color[n];
                Vector2[] uv = new Vector2[n];
                BoneWeight[] weight = new BoneWeight[n];
                int[] group = new int[n];
                bool[] done = new bool[n];
                for (int s = 0; s < slots.Length && s < data.subMeshCount; s++)
                {
                    int kind = LookMachineRules.Kind(slots[s]);
                    used[kind] = true;
                    UnityEngine.Rendering.SubMeshDescriptor range = data.GetSubMesh(s);
                    for (int k = 0; k < range.indexCount; k++)
                    {
                        int v = (int)index[range.indexStart + k];
                        level.Triangles[kind].Add(v);
                        if (done[v]) continue;
                        done[v] = true;
                        Packed p = source[v];
                        int blue = (int)((p.Shade >> 16) & 255), bone = Mathf.Min(LookMachineRules.Bone(blue), map.Length - 1);
                        group[v] = LookMachineRules.Group(blue);
                        at[v] = rest[bone] + p.At * grow;
                        normal[v] = new Vector3((sbyte)(p.Normal & 255), (sbyte)((p.Normal >> 8) & 255), (sbyte)((p.Normal >> 16) & 255)) / 127f;
                        uv[v] = new Vector2(Mathf.HalfToFloat((ushort)(p.Uv & 65535)), Mathf.HalfToFloat((ushort)(p.Uv >> 16)));
                        float shade = (p.Shade & 255) / 255f, wear = ((p.Shade >> 8) & 255) / 255f, free = (p.Shade >> 24) / 255f;
                        // Solid: the paint. Light: its own shade. Clear: alpha is 0.75 at the root of a crystal and 1 at its tip, as the crystal shader reads it.
                        paint[v] = kind == 0 ? LookMachineRules.Paint(slots[s], shade, wear, normal[v].y) : new Color(shade, wear, 0.5f, free);
                        weight[v] = new BoneWeight { boneIndex0 = map[bone], weight0 = 1f };
                    }
                }
                for (int kind = 0; kind < 3; kind++)
                    for (int t = 0; t + 2 < level.Triangles[kind].Count; t += 3) level.Groups[kind].Add(group[level.Triangles[kind][t]]);
                Mesh mesh = new Mesh { name = "Look " + _spec.File + " " + l };
                if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = at;
                mesh.normals = normal;
                mesh.colors = paint;
                mesh.uv = uv;
                mesh.boneWeights = weight;
                mesh.bindposes = binds;
                level.Mesh = mesh;
            }
            return level;
        }

        /// <summary>Puts the level of the moment on, without the pieces that broke off.</summary>
        private void Wear()
        {
            if (_suit == null || _levels == null) return;
            Level level = _levels[_far && _levels.Length > 1 ? 1 : 0];
            Mesh mesh = level.Mesh;
            mesh.subMeshCount = _kinds.Length;
            int total = 0;
            List<int> kept = new List<int>();
            for (int s = 0; s < _kinds.Length; s++)
            {
                List<int> all = level.Triangles[_kinds[s]], groups = level.Groups[_kinds[s]];
                kept.Clear();
                for (int t = 0; t < groups.Count; t++)
                {
                    if (LookMachineRules.Gone(groups[t], _broken)) continue;
                    kept.Add(all[t * 3]);
                    kept.Add(all[t * 3 + 1]);
                    kept.Add(all[t * 3 + 2]);
                }
                mesh.SetTriangles(kept, s, false);
                total += kept.Count / 3;
            }
            Triangles = total;
            _suit.sharedMesh = mesh;
        }

        /// <summary>Lets the pieces of a broken part fall: the lens with the scanner, the hatch with the tank plate, the weld arm.</summary>
        private void Breaks()
        {
            if (_owner == null || _owner.Health == null || _owner.Health.Parts == null || _owner.Health.Parts.Book == null) return;
            CreaturePartBook book = _owner.Health.Parts.Book;
            int broken = 0;
            for (int i = 0; i < book.Count && i < 7; i++) if (book.Broken(i)) broken |= 1 << i;
            if (broken == _broken) return;
            _broken = broken;
            Wear();
        }

        /// <summary>Chooses the level by the distance to the camera, four times a second.</summary>
        private void Near()
        {
            if (_levels.Length < 2 || Time.unscaledTime < _look) return;
            _look = Time.unscaledTime + 0.25f;
            Camera cam = Camera.main;
            if (cam == null) return;
            bool far = LookMachineRules.Far(_far, Vector3.Distance(cam.transform.position, transform.position));
            if (far == _far) return;
            _far = far;
            Wear();
        }

        /// <summary>Takes the suit off and shows the body below again.</summary>
        public void Drop()
        {
            if (_suit != null) Destroy(_suit.gameObject);
            _suit = null;
            for (int i = 0; _levels != null && i < _levels.Length; i++) if (_levels[i] != null && _levels[i].Mesh != null) Destroy(_levels[i].Mesh);
            _levels = null;
            if (_body != null && _spec != null && _spec.Whole) _body.forceRenderingOff = false;
            _body = null;
            _from = null;
        }

        private void OnDestroy() { Drop(); }
    }
}
