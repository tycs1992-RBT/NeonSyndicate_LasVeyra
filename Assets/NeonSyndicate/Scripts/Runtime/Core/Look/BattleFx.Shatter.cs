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
        private static readonly List<Vector3> _sn = new List<Vector3>(4096);
        private static readonly int[] _bandCount = new int[Bands + 1];
        private static int[] _sorted = new int[0];
        private static MaterialPropertyBlock _block;

        private static void ResetShatter()
        {
            _shatters.Clear();
            _found.Clear();
            _sv.Clear();
            _si.Clear();
            _sn.Clear();
            _block = null;
            ResetShatterQuick();
            ResetStumps();
        }

        /// <summary>
        /// A beaten enemy turns to crystal of the family, from its chest outward, within about a third of a second, holds
        /// for a blink and breaks the way its family breaks. The drawn body is hidden; the corpse object, its ragdoll
        /// and its loot stay as they are. Works for people (also with a live cast body) and for creatures. The rules
        /// choose how much show it gets (ShatterRules.Tier). This older call makes no sound: its callers play their own.
        /// </summary>
        public static void Shatter(CharacterBase who, WarFamily f, float size)
        {
            if (who == null) return;
            ShatterCore(who, f, size, who.ChestPosition, Vector3.zero, ShatterTier.Auto, false);
        }

        /// <summary>The same, with the crystal spreading from the point where the last hit landed.</summary>
        public static void Shatter(CharacterBase who, WarFamily f, float size, Vector3 hitAt)
        {
            ShatterCore(who, f, size, hitAt, Vector3.zero, ShatterTier.Auto, false);
        }

        /// <summary>
        /// The whole of it: the crystal spreads from the hit point, the body breaks away from the blow (hitDir is the way
        /// the last hit travelled), a stump stays for twenty seconds and one to three crystals fly to the main gauntlet.
        /// Ember breaks upward, Storm outward and flat, Void shrinks and drops as blocks, Glass falls apart in panes that
        /// tip and slide. Tier Auto lets the rules choose between the full show, the quick one and a pop. This call
        /// also plays the sounds (at most four shatter sounds in a tenth of a second), so the caller plays none.
        /// A ring echo leaves no stump and no crystals.
        /// </summary>
        public static void Shatter(CharacterBase who, WarFamily f, float size, Vector3 hitAt, Vector3 hitDir, ShatterTier tier)
        {
            ShatterCore(who, f, size, hitAt, hitDir, tier, true);
        }

        private static void ShatterCore(CharacterBase who, WarFamily f, float size, Vector3 hitAt, Vector3 hitDir, ShatterTier tier, bool sound)
        {
            if (who == null || Root == null) return;
            BattleShatterMark mark;
            if (!who.TryGetComponent(out mark)) mark = null;
            if (mark != null && mark.Shattered) return;
            for (int i = 0; i < QuickCap; i++) if (_sqQuick[i] != null && _sqQuick[i].Busy && _sqQuick[i].Who == who) return;
            if (mark != null) for (int i = 0; i < _shatters.Count; i++) if (_shatters[i].Holds(mark)) return;
            size = Mathf.Clamp(size, 0.4f, 3f);
            Vector3 mid = who.ChestPosition, normal, feet = Ground(mid + Vector3.down, out normal);
            float height = Mathf.Clamp(who.BodyHeight > 0.2f ? who.BodyHeight : (mid.y - feet.y) * 1.45f, 0.6f, 5f);
            int crowd = BrokenLastSecond();
            if (tier == ShatterTier.Auto)
                tier = ShatterRules.Tier(ShatterRules.RankOf(size), MathUtil.FlatDistance(mid, Game.PlayerPosition), FullBusy(), crowd, Calm);
            NoteBreak();
            NpcController npc = who as NpcController;
            bool leaves = npc == null || !npc.RingRetired;
            Vector3 blow = BlowOr(hitDir, mid);
            if (mark == null) mark = who.gameObject.AddComponent<BattleShatterMark>();
            mark.Who = who;
            if (tier == ShatterTier.Full)
            {
                ShatterBody body = null;
                for (int i = 0; i < _shatters.Count && body == null; i++) if (!_shatters[i].Busy && _shatters[i].Root != null) body = _shatters[i];
                if (body == null && _shatters.Count < ShatterCap)
                {
                    body = new ShatterBody();
                    _shatters.Add(body);
                }
                if (body != null)
                {
                    body.Begin(who, mark, f, size, hitAt, blow, feet, leaves, sound);
                    return;
                }
                tier = ShatterTier.Quick;
            }
            if (tier == ShatterTier.Quick)
            {
                int index;
                if (_sqFalls < FallCap && QuickBegin(who, mark, f, out index))
                {
                    StartFall(f, ShatterTier.Quick, feet, mid, blow, height, size, index, leaves, leaves, sound);
                    return;
                }
            }
            // Too far, too many at once, or no place left: this one breaks without turning first.
            who.GetComponentsInChildren<Renderer>(false, _found);
            for (int i = 0; i < _found.Count; i++) if (Drawn(_found[i])) mark.Hide(_found[i]);
            _found.Clear();
            StartFall(f, ShatterTier.Pop, feet, mid, blow, height, size, -1, leaves, leaves, sound);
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

        private static void StepShatter(float dt)
        {
            for (int i = 0; i < _shatters.Count; i++) if (_shatters[i].Busy) _shatters[i].Step(dt);
            StepShatterQuick(dt);
            StepStumps(dt);
            DrawShatter();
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
            private readonly List<int> _looseFrom = new List<int>(16), _looseSlots = new List<int>(16);
            private readonly List<Material> _looseOwn = new List<Material>(32);
            private BattleShatterMark _mark;
            private WarFamily _family;
            private Material _crystal;
            private Vector3 _mid;
            private readonly Vector3[] _home = new Vector3[StatueCap];
            private Vector3 _blow, _feet;
            private float _age, _size, _spark;
            private int _statues;
            private bool _leaves, _sound, _turned;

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

            /// <summary>True while this copy is turning the body with this mark to crystal.</summary>
            public bool Holds(BattleShatterMark mark) { return Busy && _mark == mark; }

            public void Begin(CharacterBase who, BattleShatterMark mark, WarFamily f, float size, Vector3 hitAt, Vector3 blow, Vector3 feet, bool leaves, bool sound)
            {
                Busy = true;
                _mark = mark;
                _family = f;
                _size = size;
                _blow = blow;
                _feet = feet;
                _leaves = leaves;
                _sound = sound;
                _turned = false;
                _age = 0f;
                _spark = 0f;
                _statues = 0;
                _mid = who.ChestPosition;
                _crystal = ShatterStone(f);
                _loose.Clear();
                _looseAt.Clear();
                _looseDone.Clear();
                _looseOwn.Clear();
                _looseFrom.Clear();
                _looseSlots.Clear();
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
                        // Its own surfaces are remembered, so a body that is used again looks as it did.
                        r.GetSharedMaterials(_sqMats);
                        _looseFrom.Add(_looseOwn.Count);
                        _looseSlots.Add(_sqMats.Count);
                        for (int m = 0; m < _sqMats.Count; m++) _looseOwn.Add(_sqMats[m]);
                        _sqMats.Clear();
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
                st.localScale = Vector3.one;
                _home[k] = st.position;
                Vector3 hit = st.InverseTransformPoint(hitAt);
                mesh.GetVertices(_sv);
                float far = 0.01f;
                for (int i = 0; i < _sv.Count; i++) far = Mathf.Max(far, (_sv[i] - hit).sqrMagnitude);
                far = Mathf.Sqrt(far);
                Sprout(mesh, st, hit, far, k == 0 ? (Calm ? 5 : 10) : 3);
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
                skin.GetSharedMaterials(_sqMats);
                int owned = _sqMats.Count;
                _sqFill.Clear();
                for (int s = 0; s < subs; s++)
                {
                    _sqFill.Add(_crystal);
                    _sqFill.Add(owned > 0 ? _sqMats[Mathf.Min(s, owned - 1)] : _crystal);
                }
                // The surfaces first: a tint can only be put on a slot that exists.
                _statue[k].SetSharedMaterials(_sqFill);
                _sqFill.Clear();
                _sqMats.Clear();
                mesh.SetIndexBufferParams(at, IndexFormat.UInt32);
                mesh.SetIndexBufferData(_sorted, 0, 0, at, MeshUpdateFlags.DontRecalculateBounds);
                mesh.subMeshCount = subs * 2;
                if (_block == null) _block = new MaterialPropertyBlock();
                for (int s = 0; s < subs; s++)
                {
                    mesh.SetSubMesh(s * 2, new SubMeshDescriptor(_start[k][s], 0), MeshUpdateFlags.DontRecalculateBounds);
                    mesh.SetSubMesh(s * 2 + 1, new SubMeshDescriptor(_start[k][s], _count[k][s]), MeshUpdateFlags.DontRecalculateBounds);
                    // A body tinted through a property block keeps its tint on the part that is not crystal yet.
                    if (s < owned) skin.GetPropertyBlock(_block, s);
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

            /// <summary>
            /// Crystals of the family break out of the frozen body as the stone reaches them, so the outline itself
            /// turns to crystal and not only the colour of the skin: wedges that point up for Ember, needles for Storm,
            /// blocks for Void, prisms for Glass.
            /// </summary>
            private void Sprout(Mesh mesh, Transform st, Vector3 hit, float far, int count)
            {
                mesh.GetNormals(_sn);
                int all = _sv.Count;
                if (all < 8 || count <= 0) return;
                bool normals = _sn.Count == all;
                float end = BattleFxMath.SpreadSeconds + BattleFxMath.HoldSeconds, s = Mathf.Lerp(1f, _size, 0.7f);
                int step = Mathf.Max(1, all / count);
                for (int i = step / 2, made = 0; i < all && made < count; i += step, made++)
                {
                    Vector3 at = st.TransformPoint(_sv[i]);
                    Vector3 outward = normals ? st.TransformDirection(_sn[i]) : (at - _mid).normalized;
                    float share = Mathf.Clamp01((_sv[i] - hit).magnitude / far), wait = BattleFxMath.SpreadSeconds * (1f - Mathf.Sqrt(1f - share));
                    float r = Random.value;
                    Vector3 dir;
                    float length;
                    switch (_family)
                    {
                        case WarFamily.Ember: dir = outward * 0.7f + Vector3.up; length = (0.22f + 0.14f * r) * s; break;
                        case WarFamily.Storm: dir = outward + Vector3.up * 0.15f; length = (0.30f + 0.18f * r) * s; break;
                        case WarFamily.Void: dir = outward; length = (0.13f + 0.07f * r) * s; break;
                        default: dir = outward + Vector3.up * 0.5f; length = (0.24f + 0.14f * r) * s; break;
                    }
                    Grow(_family, at - outward * 0.03f, dir, length, Mathf.Min(wait, end - 0.14f), end);
                }
                _sn.Clear();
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
                    _sqFill.Clear();
                    for (int m = 0; m < Mathf.Max(1, _looseSlots[i]); m++) _sqFill.Add(_crystal);
                    r.SetSharedMaterials(_sqFill);
                    _sqFill.Clear();
                }
            }

            private void Burst()
            {
                int budget = ShatterRules.Shards(ShatterTier.Full, Calm), made = 0;
                for (int k = 0; k < _statues; k++)
                {
                    _mesh[k].GetVertices(_sv);
                    Transform st = _statue[k].transform;
                    int step = Mathf.Max(1, _sv.Count / Mathf.Max(1, budget / _statues));
                    for (int i = step / 2; i < _sv.Count && made < budget; i += step, made++)
                        Piece(_family, st.TransformPoint(_sv[i]), _mid, _blow, _size, _feet.y);
                    _statue[k].enabled = false;
                    st.localScale = Vector3.one;
                }
                for (int i = 0; i < _loose.Count; i++)
                {
                    Renderer r = _loose[i];
                    if (r == null) continue;
                    if (made < budget + 8)
                    {
                        Piece(_family, r.bounds.center, _mid, _blow, _size, _feet.y);
                        made++;
                    }
                    // It goes back into its own materials before it is hidden, so a body that is used again looks as it did.
                    if (_looseDone[i])
                    {
                        _sqFill.Clear();
                        for (int m = 0; m < _looseSlots[i]; m++) _sqFill.Add(_looseOwn[_looseFrom[i] + m]);
                        r.SetSharedMaterials(_sqFill);
                        _sqFill.Clear();
                    }
                    if (_mark != null) _mark.Hide(r);
                }
                if (made < budget) PiecesFromSpace(_family, _feet, _mid, _blow, Mathf.Max(0.6f, (_mid.y - _feet.y) * 1.45f), _size, budget - made);
                Aftermath(_family, ShatterTier.Full, _feet, _mid, _blow, _size, _leaves, _leaves, _sound);
                _sv.Clear();
            }

            public void Step(float dt)
            {
                if (Root == null) { Busy = false; return; }
                _age += dt;
                float breakAt = BattleFxMath.SpreadSeconds + BattleFxMath.HoldSeconds;
                if (_age < breakAt)
                {
                    float front = BattleFxMath.Spread(_age);
                    Cover(front);
                    if (!_turned && _age >= BattleFxMath.SpreadSeconds)
                    {
                        // The whole body is stone: one glint, and the sound of it.
                        _turned = true;
                        Glint(_mid, _family, 3.5f, 5f, 0.12f);
                        if (!Calm) Motes(_family, _mid + Vector3.up * (0.25f * _size), Vector3.zero, 0f, 0f, 0.34f * _size, 0.11f, 1);
                        if (_sound) BattleSounds.Play(ShatterTurnClip, _family, _mid, 0.5f, 1f);
                    }
                    if (_family == WarFamily.Void && _age > breakAt - ShatterRules.VoidShrinkSeconds)
                    {
                        // Void pulls itself together for a moment before it drops.
                        float k = Mathf.Lerp(1f, ShatterRules.VoidShrink, (_age - (breakAt - ShatterRules.VoidShrinkSeconds)) / ShatterRules.VoidShrinkSeconds);
                        for (int i = 0; i < _statues; i++)
                        {
                            Transform st = _statue[i].transform;
                            st.localScale = new Vector3(k, k, k);
                            st.position = _mid + (_home[i] - _mid) * k;
                        }
                    }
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
                _looseFrom.Clear();
                _looseSlots.Clear();
                _mark = null;
                Busy = false;
                Root.gameObject.SetActive(false);
            }
        }
    }
}
