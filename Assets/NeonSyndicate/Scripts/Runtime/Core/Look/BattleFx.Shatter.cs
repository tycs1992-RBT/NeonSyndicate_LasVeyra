using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Sits on a body that was turned to crystal and broke: it keeps the drawn body hidden while the corpse itself stays as
    /// it is, and puts the body back when the object is switched off (a pooled body going home), when its owner lives
    /// again, or when BattleFx.Unshatter is called.
    /// </summary>
    public sealed class BattleShatterMark : MonoBehaviour
    {
        internal readonly List<Renderer> Hidden = new List<Renderer>(8);
        internal CharacterBase Who;
        private bool _sawDead;

        /// <summary>True while the drawn body is hidden.</summary>
        public bool Shattered { get { return Hidden.Count > 0; } }

        internal void Hide(Renderer r)
        {
            if (r == null) return;
            r.enabled = false;
            r.forceRenderingOff = true;
            Hidden.Add(r);
        }

        /// <summary>Shows the body again.</summary>
        public void Restore()
        {
            for (int i = 0; i < Hidden.Count; i++)
            {
                Renderer r = Hidden[i];
                if (r == null) continue;
                r.forceRenderingOff = false;
                r.enabled = true;
            }
            Hidden.Clear();
            _sawDead = false;
        }

        private void LateUpdate()
        {
            if (Hidden.Count == 0) return;
            if (Who != null)
            {
                if (Who.IsDead) _sawDead = true;
                else if (_sawDead) { Restore(); return; }
            }
            // Other looks switch their renderers on again every frame; the hidden body stays hidden.
            for (int i = 0; i < Hidden.Count; i++)
            {
                Renderer r = Hidden[i];
                if (r != null && (r.enabled || !r.forceRenderingOff)) { r.enabled = false; r.forceRenderingOff = true; }
            }
        }

        private void OnDisable() { Restore(); }
    }

    public static partial class BattleFx
    {
        private const int ShatterCap = 6, StatueCap = 3, Bands = 24, SubCap = 8;

        private static readonly List<ShatterBody> _shatters = new List<ShatterBody>();
        private static readonly List<Renderer> _found = new List<Renderer>(32);
        private static readonly List<Vector3> _sv = new List<Vector3>(4096);
        private static readonly List<int> _si = new List<int>(16384);
        private static readonly int[] _bandCount = new int[Bands + 1];
        private static int[] _sorted = new int[0];
        private static MaterialPropertyBlock _block;

        private static void ResetShatter()
        {
            _shatters.Clear();
            _found.Clear();
            _sv.Clear();
            _si.Clear();
            _block = null;
        }

        /// <summary>
        /// A beaten enemy turns to crystal of the family, from its chest outward, within about a third of a second, holds
        /// for a blink and breaks into shards that fall and fade. The drawn body is hidden; the corpse object, its ragdoll
        /// and its loot stay as they are. Works for people (also with a live cast body) and for creatures.
        /// </summary>
        public static void Shatter(CharacterBase who, WarFamily f, float size)
        {
            if (who == null) return;
            Shatter(who, f, size, who.ChestPosition);
        }

        /// <summary>The same, with the crystal spreading from the point where the last hit landed.</summary>
        public static void Shatter(CharacterBase who, WarFamily f, float size, Vector3 hitAt)
        {
            if (who == null || Root == null) return;
            BattleShatterMark mark = who.GetComponent<BattleShatterMark>();
            if (mark != null && mark.Shattered) return;
            ShatterBody body = null;
            for (int i = 0; i < _shatters.Count && body == null; i++) if (!_shatters[i].Busy && _shatters[i].Root != null) body = _shatters[i];
            if (body == null && _shatters.Count < ShatterCap)
            {
                body = new ShatterBody();
                _shatters.Add(body);
            }
            if (mark == null) mark = who.gameObject.AddComponent<BattleShatterMark>();
            mark.Who = who;
            if (body == null)
            {
                // Too many at once: this one breaks without turning first.
                who.GetComponentsInChildren<Renderer>(false, _found);
                for (int i = 0; i < _found.Count; i++) if (Drawn(_found[i])) mark.Hide(_found[i]);
                _found.Clear();
                Break(who.ChestPosition, f, Mathf.Clamp(size, 0.4f, 3f));
                return;
            }
            body.Begin(who, mark, f, Mathf.Clamp(size, 0.4f, 3f), hitAt);
        }

        /// <summary>Shows a body again that Shatter has hidden (for a body that is used again without being switched off).</summary>
        public static void Unshatter(CharacterBase who)
        {
            BattleShatterMark mark = who != null ? who.GetComponent<BattleShatterMark>() : null;
            if (mark != null) mark.Restore();
        }

        private static bool Drawn(Renderer r)
        {
            return r != null && r.enabled && !r.forceRenderingOff && (r is SkinnedMeshRenderer || r is MeshRenderer);
        }

        private static void Break(Vector3 mid, WarFamily f, float size)
        {
            float s = Calm ? size * 0.7f : size;
            Motes(f, mid, Vector3.up, 4f, 1.2f, 0.07f * s, 0.8f, 16);
            if (f == WarFamily.Void) Inward(f, mid, 1.3f * s, 12, 0.07f * s);
            Ring(f, mid, Vector3.up, f == WarFamily.Void ? 1.8f * s : 0.3f * s, f == WarFamily.Void ? 0.2f * s : 1.9f * s, 0.10f * s, 0.35f, true);
            Glint(mid, f, 4.5f, 6f + 2f * s, 0.2f);
        }

        private static void StepShatter(float dt)
        {
            for (int i = 0; i < _shatters.Count; i++) if (_shatters[i].Busy) _shatters[i].Step(dt);
        }

        /// <summary>One body turning to crystal: frozen copies of its skinned meshes, and its loose parts repainted one by one.</summary>
        internal sealed class ShatterBody
        {
            public Transform Root;
            public bool Busy;

            private readonly MeshRenderer[] _statue = new MeshRenderer[StatueCap];
            private readonly MeshFilter[] _filter = new MeshFilter[StatueCap];
            private readonly Mesh[] _mesh = new Mesh[StatueCap];
            private readonly int[] _subs = new int[StatueCap];
            private readonly int[][] _start = new int[StatueCap][], _count = new int[StatueCap][];
            private readonly int[][][] _cum = new int[StatueCap][][];
            private readonly List<Renderer> _loose = new List<Renderer>(16);
            private readonly List<float> _looseAt = new List<float>(16);
            private readonly List<bool> _looseDone = new List<bool>(16);
            private readonly List<Material[]> _looseOwn = new List<Material[]>(16);
            private BattleShatterMark _mark;
            private WarFamily _family;
            private Material _crystal;
            private Vector3 _mid;
            private float _age, _size, _spark;
            private int _statues;

            public ShatterBody()
            {
                GameObject go = new GameObject("Shatter");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                for (int i = 0; i < StatueCap; i++)
                {
                    _statue[i] = Part("Statue", Root, null, null);
                    _filter[i] = _statue[i].GetComponent<MeshFilter>();
                    _mesh[i] = new Mesh { name = "Battle statue" };
                    _mesh[i].MarkDynamic();
                    _filter[i].sharedMesh = _mesh[i];
                    _statue[i].enabled = false;
                    _start[i] = new int[SubCap];
                    _count[i] = new int[SubCap];
                    _cum[i] = new int[SubCap][];
                    for (int s = 0; s < SubCap; s++) _cum[i][s] = new int[Bands + 1];
                }
            }

            public void Begin(CharacterBase who, BattleShatterMark mark, WarFamily f, float size, Vector3 hitAt)
            {
                Busy = true;
                _mark = mark;
                _family = f;
                _size = size;
                _age = 0f;
                _spark = 0f;
                _statues = 0;
                _mid = who.ChestPosition;
                _crystal = Stone(f);
                _loose.Clear();
                _looseAt.Clear();
                _looseDone.Clear();
                _looseOwn.Clear();
                float reach = Mathf.Max(0.8f, who.BodyHeight > 0.2f ? who.BodyHeight : 1.8f);
                who.GetComponentsInChildren<Renderer>(false, _found);
                for (int i = 0; i < _found.Count; i++)
                {
                    Renderer r = _found[i];
                    if (!Drawn(r)) continue;
                    SkinnedMeshRenderer skin = r as SkinnedMeshRenderer;
                    bool frozen = false;
                    if (skin != null && skin.sharedMesh != null && _statues < StatueCap)
                    {
                        try { frozen = Freeze(skin, hitAt); }
                        catch (System.Exception e) { Log.Warn("Battle effects: a body could not be frozen (" + e.Message + ")."); frozen = false; }
                    }
                    if (frozen) mark.Hide(r);
                    else
                    {
                        _loose.Add(r);
                        _looseAt.Add(Mathf.Clamp01(Vector3.Distance(r.bounds.center, hitAt) / reach));
                        _looseDone.Add(false);
                        _looseOwn.Add(null);
                    }
                }
                _found.Clear();
                Root.gameObject.SetActive(true);
                Step(0f);
            }

            /// <summary>Bakes a skinned body into a still mesh whose triangles are sorted by their distance from the hit.</summary>
            private bool Freeze(SkinnedMeshRenderer skin, Vector3 hitAt)
            {
                int k = _statues;
                Mesh mesh = _mesh[k];
                mesh.Clear();
                skin.BakeMesh(mesh, true);
                int subs = Mathf.Min(mesh.subMeshCount, SubCap);
                if (subs == 0 || mesh.vertexCount == 0) return false;
                Transform st = _statue[k].transform;
                st.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                Vector3 hit = st.InverseTransformPoint(hitAt);
                mesh.GetVertices(_sv);
                float far = 0.01f;
                for (int i = 0; i < _sv.Count; i++) far = Mathf.Max(far, (_sv[i] - hit).sqrMagnitude);
                far = Mathf.Sqrt(far);
                int total = 0;
                for (int s = 0; s < subs; s++) total += (int)mesh.GetIndexCount(s);
                if (_sorted.Length < total) _sorted = new int[Mathf.NextPowerOfTwo(total)];
                int at = 0;
                for (int s = 0; s < subs; s++)
                {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) { _start[k][s] = at; _count[k][s] = 0; continue; }
                    mesh.GetIndices(_si, s);
                    int n = _si.Count - _si.Count % 3;
                    for (int b = 0; b <= Bands; b++) _bandCount[b] = 0;
                    for (int i = 0; i < n; i += 3) _bandCount[Band(_sv[_si[i]], hit, far) + 1] += 3;
                    int[] cum = _cum[k][s];
                    cum[0] = 0;
                    for (int b = 1; b <= Bands; b++) { _bandCount[b] += _bandCount[b - 1]; cum[b] = _bandCount[b]; }
                    // _bandCount[b] is now where band b ends; walk backwards so each band fills from its own start.
                    for (int b = Bands; b >= 1; b--) _bandCount[b] = _bandCount[b - 1];
                    for (int i = 0; i < n; i += 3)
                    {
                        int band = Band(_sv[_si[i]], hit, far) + 1, to = at + _bandCount[band];
                        _sorted[to] = _si[i]; _sorted[to + 1] = _si[i + 1]; _sorted[to + 2] = _si[i + 2];
                        _bandCount[band] += 3;
                    }
                    _start[k][s] = at;
                    _count[k][s] = n;
                    at += n;
                }
                Material[] own = skin.sharedMaterials, mats = new Material[subs * 2];
                for (int s = 0; s < subs; s++)
                {
                    mats[s * 2] = _crystal;
                    mats[s * 2 + 1] = own.Length > 0 ? own[Mathf.Min(s, own.Length - 1)] : _crystal;
                }
                // The surfaces first: a tint can only be put on a slot that exists.
                _statue[k].sharedMaterials = mats;
                mesh.SetIndexBufferParams(at, IndexFormat.UInt32);
                mesh.SetIndexBufferData(_sorted, 0, 0, at, MeshUpdateFlags.DontRecalculateBounds);
                mesh.subMeshCount = subs * 2;
                if (_block == null) _block = new MaterialPropertyBlock();
                for (int s = 0; s < subs; s++)
                {
                    mesh.SetSubMesh(s * 2, new SubMeshDescriptor(_start[k][s], 0), MeshUpdateFlags.DontRecalculateBounds);
                    mesh.SetSubMesh(s * 2 + 1, new SubMeshDescriptor(_start[k][s], _count[k][s]), MeshUpdateFlags.DontRecalculateBounds);
                    // A body tinted through a property block keeps its tint on the part that is not crystal yet.
                    if (s < own.Length) skin.GetPropertyBlock(_block, s);
                    else _block.Clear();
                    _statue[k].SetPropertyBlock(_block.isEmpty ? null : _block, s * 2 + 1);
                    _statue[k].SetPropertyBlock(null, s * 2);
                }
                mesh.RecalculateBounds();
                _statue[k].gameObject.layer = skin.gameObject.layer;
                _statue[k].enabled = true;
                _subs[k] = subs;
                _statues++;
                return true;
            }

            private static int Band(Vector3 v, Vector3 hit, float far)
            {
                return Mathf.Min(Bands - 1, (int)((v - hit).magnitude / far * Bands));
            }

            private void Cover(float front)
            {
                float f = Mathf.Clamp01(front) * Bands;
                int b = Mathf.Min(Bands - 1, (int)f);
                float part = f - b;
                for (int k = 0; k < _statues; k++)
                    for (int s = 0; s < _subs[k]; s++)
                    {
                        int[] cum = _cum[k][s];
                        int done = front >= 1f ? _count[k][s] : (int)Mathf.Lerp(cum[b], cum[b + 1], part);
                        done -= done % 3;
                        _mesh[k].SetSubMesh(s * 2, new SubMeshDescriptor(_start[k][s], done), MeshUpdateFlags.DontRecalculateBounds);
                        _mesh[k].SetSubMesh(s * 2 + 1, new SubMeshDescriptor(_start[k][s] + done, _count[k][s] - done), MeshUpdateFlags.DontRecalculateBounds);
                    }
                for (int i = 0; i < _loose.Count; i++)
                {
                    Renderer r = _loose[i];
                    if (r == null || _looseDone[i] || front < _looseAt[i]) continue;
                    _looseDone[i] = true;
                    Material[] own = r.sharedMaterials;
                    _looseOwn[i] = own;
                    Material[] all = new Material[Mathf.Max(1, own.Length)];
                    for (int m = 0; m < all.Length; m++) all[m] = _crystal;
                    r.sharedMaterials = all;
                }
            }

            private void Burst()
            {
                float s = Calm ? _size * 0.7f : _size;
                int budget = Calm ? 22 : 46;
                for (int k = 0; k < _statues; k++)
                {
                    _mesh[k].GetVertices(_sv);
                    Transform st = _statue[k].transform;
                    int step = Mathf.Max(1, _sv.Count / Mathf.Max(1, budget / _statues));
                    for (int i = step / 2; i < _sv.Count; i += step)
                    {
                        Vector3 at = st.TransformPoint(_sv[i]), away = at - _mid;
                        Shards(_family, at, away.normalized + Vector3.up * 0.55f, 2.2f + 1.6f * s, 0.5f, 0.10f * s, BattleFxMath.ShardSeconds, 1);
                    }
                    _statue[k].enabled = false;
                }
                for (int i = 0; i < _loose.Count; i++)
                {
                    Renderer r = _loose[i];
                    if (r == null) continue;
                    Vector3 at = r.bounds.center;
                    Shards(_family, at, (at - _mid).normalized + Vector3.up * 0.55f, 2.2f + 1.6f * s, 0.6f, 0.11f * s, BattleFxMath.ShardSeconds, _statues == 0 ? 3 : 1);
                    // It goes back into its own materials before it is hidden, so a body that is used again looks as it did.
                    if (_looseOwn[i] != null) r.sharedMaterials = _looseOwn[i];
                    if (_mark != null) _mark.Hide(r);
                }
                Break(_mid, _family, _size);
                _sv.Clear();
            }

            public void Step(float dt)
            {
                if (Root == null) { Busy = false; return; }
                _age += dt;
                if (_age < BattleFxMath.SpreadSeconds + BattleFxMath.HoldSeconds)
                {
                    float front = BattleFxMath.Spread(_age);
                    Cover(front);
                    _spark -= dt;
                    if (_spark <= 0f && front < 1f)
                    {
                        _spark = 0.05f;
                        Motes(_family, _mid + Random.onUnitSphere * (front * 0.8f * _size), Vector3.up, 0.8f, 0.8f, 0.04f, 0.35f, 2);
                    }
                    return;
                }
                Cover(1f);
                Burst();
                _loose.Clear();
                _looseAt.Clear();
                _looseDone.Clear();
                _looseOwn.Clear();
                _mark = null;
                Busy = false;
                Root.gameObject.SetActive(false);
            }
        }
    }
}
