using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The 0.6 seconds in which a world object opens, in the manner of its family: Ember runs and melts, Storm snaps in
    /// jumps, Void folds inward and is gone, Glass grows. The rules are plain maths (tested); the same rules are in
    /// tools/look/blender/kit_objects.py, which draws the proof pictures.
    /// </summary>
    public static partial class WorldObjectLook
    {
        private static bool _fxBroken;

        // ------------------------------------------------------------------ the rules (pure)

        /// <summary>How far an opening has come at a share of its time (0 to 1), by family.</summary>
        public static float Ease(WarFamily f, float u)
        {
            u = Mathf.Clamp01(u);
            switch (f)
            {
                case WarFamily.Ember: return u * u * (3f - 2f * u);
                case WarFamily.Storm: return u >= 1f ? 1f : Mathf.Floor(u * 4f) / 4f;
                case WarFamily.Void:
                    if (u < 0.25f) return -0.08f * Mathf.Sin(Mathf.PI * u / 0.25f);
                    float v = (u - 0.25f) / 0.75f;
                    return v * v * v;
                default: return 1f - (1f - u) * (1f - u) * (1f - u);
            }
        }

        /// <summary>
        /// True when key crystal number index is lit at a share of the opening: Ember lights them one after the other,
        /// Storm flickers on with its jumps, Void lights when the fold is done, Glass early and for good.
        /// </summary>
        public static bool LitNow(WarFamily f, float u, int index)
        {
            if (u <= 0f) return false;
            if (u >= 1f) return true;
            switch (f)
            {
                case WarFamily.Ember: return u >= 0.15f + 0.1f * Mathf.Min(index, 5);
                case WarFamily.Storm: return u >= 0.75f || (u >= 0.5f && u < 0.625f);
                case WarFamily.Void: return u >= 0.85f;
                default: return u >= 0.3f;
            }
        }

        /// <summary>The size a part that only shows shut ends at, by family: melted flat, snapped to a line, folded to a point, drawn in.</summary>
        internal static Vector3 VanishSize(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Vector3(1.06f, 0.03f, 1.06f);
                case WarFamily.Storm: return new Vector3(0.04f, 1f, 0.04f);
                case WarFamily.Void: return new Vector3(0.03f, 0.03f, 0.03f);
                default: return new Vector3(1f, 0.03f, 1f);
            }
        }

        /// <summary>Where such a part goes while it ends: Void pulls it inward (away from the front).</summary>
        internal static Vector3 VanishMove(WarFamily f) { return f == WarFamily.Void ? new Vector3(0f, 0f, -0.7f) : Vector3.zero; }

        /// <summary>The size a part that only shows open starts from, by family.</summary>
        internal static Vector3 AppearSize(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: case WarFamily.Storm: return new Vector3(1f, 0.03f, 1f);
                default: return new Vector3(0.03f, 0.03f, 0.03f);
            }
        }

        /// <summary>Where such a part starts: Void lets it fall into place from above.</summary>
        internal static Vector3 AppearMove(WarFamily f) { return f == WarFamily.Void ? new Vector3(0f, 1.5f, 0f) : Vector3.zero; }

        // ------------------------------------------------------------------ opening

        /// <summary>
        /// The 0.6 seconds in which an object made by Make answers in its family; it stays open afterwards, calm, with its
        /// crystal lit. A small component does the moving and removes itself; nothing runs on a thing at rest.
        /// </summary>
        public static void Open(GameObject g, ObjKind k, WarFamily f)
        {
            if (g == null || g.GetComponent<WorldObjectOpening>() != null) return;
            if (!g.activeInHierarchy) { Set(g, k, f, true); return; }
            g.AddComponent<WorldObjectOpening>().Begin(k, f);
        }

        /// <summary>The small lights and pieces of a family at one of the five beats of an opening (0 the strike, 4 the end).</summary>
        internal static void Beat(WarFamily f, int beat, Vector3 mid, float reach, ObjKind k)
        {
            if (_fxBroken) return;
            try
            {
                Vector3 up = Vector3.up;
                if (beat == 0) ObjectSounds.Open(k, f, mid);
                switch (f)
                {
                    case WarFamily.Ember:
                        // Fire runs up the thing and drips off it.
                        if (beat == 0) BattleFx.Glint(mid, f, 2.4f, reach * 3f + 3f, 0.5f);
                        if (beat < 4) BattleFx.Motes(f, mid + up * (reach * (beat * 0.25f - 0.4f)), up, 2.6f, 0.7f, 0.09f, 0.7f, 8);
                        if (beat == 2) BattleFx.Shards(f, mid, -up, 1.6f, 0.8f, 0.07f, 0.6f, 6);
                        break;
                    case WarFamily.Storm:
                        // A crack of light at every jump.
                        BattleFx.Motes(f, mid, up, 9f, 1f, 0.06f, 0.16f, beat == 0 ? 14 : 7);
                        if ((beat & 1) == 0) BattleFx.Glint(mid, f, 2.2f, reach * 3f + 3f, 0.12f);
                        break;
                    case WarFamily.Void:
                        // Everything near is drawn to the middle, then it is still.
                        if (beat < 3) BattleFx.Inward(f, mid, reach * (1.3f - 0.3f * beat), 10 + beat * 6, 0.09f);
                        if (beat == 4) BattleFx.Glint(mid, f, 1.6f, reach * 2f + 2f, 0.35f);
                        break;
                    default:
                        // Fine ice dust drifts off what grows, a few slivers at the end.
                        if (beat < 4) BattleFx.Motes(f, mid, up, 1.4f, 1f, 0.07f, 0.8f, 6);
                        if (beat == 4) { BattleFx.Shards(f, mid, up, 2f, 1f, 0.06f, 0.6f, 6); BattleFx.Glint(mid, f, 1.8f, reach * 2f + 3f, 0.3f); }
                        break;
                }
            }
            catch (Exception e)
            {
                _fxBroken = true;
                Log.Exception("World object opening effects", e);
            }
        }

        /// <summary>The table rows of a kind, for the opening component.</summary>
        internal static void Rows(ObjKind k, out Grp[] groups, out Key[] keys)
        {
            groups = Groups[Index(k)];
            keys = Keys[Index(k)];
        }
    }

    /// <summary>
    /// Moves the children of one world object through its opening and removes itself when it is done. Everything it needs
    /// is gathered once at the start; a frame makes no garbage.
    /// </summary>
    public sealed class WorldObjectOpening : MonoBehaviour
    {
        private ObjKind _kind;
        private WarFamily _family;
        private float _age;
        private int _beat, _count, _keyCount;
        private bool _done;
        private Transform[] _nodes;
        private Vector3[] _fromAt, _fromTurn, _fromSize, _toAt, _toTurn, _toSize;
        private bool[] _leaves;
        private MeshRenderer[] _parts, _keys;
        private Material[][] _partLit, _partDark, _keyLit, _keyDark;
        private bool[] _keyOn;
        private bool _partsOn;

        /// <summary>Gathers the children and starts the opening.</summary>
        internal void Begin(ObjKind k, WarFamily f)
        {
            _kind = k;
            _family = f;
            int family = (int)f & 3;
            WorldObjectLook.Grp[] groups;
            WorldObjectLook.Key[] keys;
            WorldObjectLook.Rows(k, out groups, out keys);
            int n = groups.Length;
            _nodes = new Transform[n];
            _fromAt = new Vector3[n]; _fromTurn = new Vector3[n]; _fromSize = new Vector3[n];
            _toAt = new Vector3[n]; _toTurn = new Vector3[n]; _toSize = new Vector3[n];
            _leaves = new bool[n];
            _parts = new MeshRenderer[n];
            _partLit = new Material[n][]; _partDark = new Material[n][];
            _keys = new MeshRenderer[keys.Length];
            _keyLit = new Material[keys.Length][]; _keyDark = new Material[keys.Length][];
            _keyOn = new bool[keys.Length];
            for (int i = 0; i < n; i++)
            {
                if (!WorldObjectLook.Shown(ref groups[i], family)) continue;
                Transform t = transform.Find(groups[i].Name);
                if (t == null) continue;
                int at = _count++;
                _nodes[at] = t;
                WorldObjectLook.Rest(ref groups[i], family, false, out _fromAt[at], out _fromTurn[at], out _fromSize[at]);
                WorldObjectLook.Rest(ref groups[i], family, true, out _toAt[at], out _toTurn[at], out _toSize[at]);
                _leaves[at] = groups[i].Show == 1;
                if (groups[i].Show == 2) t.gameObject.SetActive(true);
                MeshRenderer r = t.GetComponent<MeshRenderer>();
                LookPart part = r != null && groups[i].Part != null ? LookKit.Get(groups[i].Part) : null;
                if (part != null)
                {
                    _parts[at] = r;
                    _partDark[at] = WorldObjectLook.SkinOf(part, family, false);
                    _partLit[at] = WorldObjectLook.SkinOf(part, family, true);
                }
                for (int j = 0; j < keys.Length; j++)
                {
                    if (keys[j].Group != i) continue;
                    Transform key = t.Find("Key " + j);
                    MeshRenderer kr = key != null ? key.GetComponent<MeshRenderer>() : null;
                    if (kr == null) continue;
                    int kf = keys[j].Family < 0 ? family : keys[j].Family & 3;
                    _keys[_keyCount] = kr;
                    _keyDark[_keyCount] = WorldObjectLook.KeySkin(kf, false);
                    _keyLit[_keyCount] = WorldObjectLook.KeySkin(kf, keys[j].Lit);
                    _keyCount++;
                }
            }
            _beat = 0;
            Step(0f);
        }

        private void Update()
        {
            if (_done) return;
            _age += Time.deltaTime;
            Step(_age / WorldObjectLook.OpenSeconds);
        }

        private void Step(float u)
        {
            float e = WorldObjectLook.Ease(_family, u);
            for (int i = 0; i < _count; i++)
            {
                Transform t = _nodes[i];
                if (t == null) continue;
                t.localPosition = Vector3.LerpUnclamped(_fromAt[i], _toAt[i], e);
                t.localRotation = Quaternion.Euler(Vector3.LerpUnclamped(_fromTurn[i], _toTurn[i], e));
                t.localScale = Vector3.LerpUnclamped(_fromSize[i], _toSize[i], e);
            }
            bool on = WorldObjectLook.LitNow(_family, u, 0);
            if (on != _partsOn)
            {
                _partsOn = on;
                for (int i = 0; i < _count; i++) if (_parts[i] != null) _parts[i].sharedMaterials = on ? _partLit[i] : _partDark[i];
            }
            for (int j = 0; j < _keyCount; j++)
            {
                bool lit = WorldObjectLook.LitNow(_family, u, j);
                if (lit == _keyOn[j] || _keys[j] == null) continue;
                _keyOn[j] = lit;
                _keys[j].sharedMaterials = lit ? _keyLit[j] : _keyDark[j];
            }
            while (_beat <= 4 && u >= _beat * 0.25f)
            {
                Vector3 size = WorldObjectLook.Size(_kind);
                WorldObjectLook.Beat(_family, _beat, transform.TransformPoint(0f, size.y * 0.45f, 0f), Mathf.Clamp(size.y * 0.5f, 0.5f, 3f), _kind);
                _beat++;
            }
            if (u >= 1f) Finish();
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            for (int i = 0; i < _count; i++) if (_leaves[i] && _nodes[i] != null) _nodes[i].gameObject.SetActive(false);
            Destroy(this);
        }

        /// <summary>Stops without finishing: the caller sets the object's state itself.</summary>
        internal void Drop()
        {
            _done = true;
            Destroy(this);
        }

        private void OnDisable()
        {
            // Put away half way (a pool took the model back): it lands open, so nothing is left between two states.
            if (_done) return;
            _beat = 5;
            Step(1f);
        }
    }

    /// <summary>
    /// Turns the forks of light of an awake beacon slowly about the upright (one turn in 15 seconds). It sits on a child that is
    /// only active while the beacon is awake, so a dead beacon runs nothing.
    /// </summary>
    public sealed class WorldObjectTurn : MonoBehaviour
    {
        private void Update() { transform.localRotation = Quaternion.Euler(0f, (Time.time * 24f) % 360f, 0f); }
    }
}
