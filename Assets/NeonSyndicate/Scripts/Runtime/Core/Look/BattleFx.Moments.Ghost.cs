using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The ghosts of a Slip: his own body as he was, baked from the skinned meshes he shows and drawn with the ghost
    /// paint (Resources/Look/Shaders/LookGhost.shader): a bright edge in the colour of his crystal around a body that is
    /// one tenth dark and otherwise clear. Four ghosts, each with one kept mesh for each of his skinned parts (eight at
    /// most), so after the first Slip nothing is made any more. Without the paint, on the plain render path, or when a
    /// mesh cannot be baked, that part simply does not show.
    /// </summary>
    public static partial class BattleFx
    {
        private const int GhostCap = AnswerFeel.SlipGhosts, GhostParts = 8, GhostSubs = 8;

        private static readonly GhostBody[] _ghostBodies = new GhostBody[GhostCap];
        private static readonly Material[] _ghostMats = new Material[GhostCap];
        private static readonly Material[][][] _ghostSets = new Material[GhostCap][][];
        private static SkinnedMeshRenderer[] _ghostSkins;
        private static CharacterBase _ghostOf;
        private static bool _ghostTried;
        private static Shader _ghostShader;
        private static int _ghostTintId, _ghostFadeId, _ghostInsideId;

        private sealed class GhostBody
        {
            public Transform Root;
            public readonly MeshRenderer[] Render = new MeshRenderer[GhostParts];
            public readonly MeshFilter[] Filter = new MeshFilter[GhostParts];
            public readonly Mesh[] Baked = new Mesh[GhostParts];
            public bool Shown;
        }

        private static void ResetGhosts()
        {
            for (int i = 0; i < GhostCap; i++)
            {
                _ghostBodies[i] = null;
                _ghostMats[i] = null;
                _ghostSets[i] = null;
            }
            _ghostSkins = null;
            _ghostOf = null;
            _ghostTried = false;
            _ghostShader = null;
        }

        /// <summary>The paint of ghost number slot, or null where ghosts cannot be drawn.</summary>
        private static Material GhostMat(int slot)
        {
            if (_ghostMats[slot] != null) return _ghostMats[slot];
            if (!_ghostTried)
            {
                _ghostTried = true;
                _ghostTintId = Shader.PropertyToID("_Tint");
                _ghostFadeId = Shader.PropertyToID("_Fade");
                _ghostInsideId = Shader.PropertyToID("_Inside");
                Shader s = null;
                try { s = Resources.Load<Shader>("Look/Shaders/LookGhost"); } catch (System.Exception) { s = null; }
                _ghostShader = s != null && s.isSupported && RenderPath.IsURP ? s : null;
            }
            if (_ghostShader == null) return null;
            Material m = new Material(_ghostShader) { name = "Battle ghost " + slot };
            m.SetFloat(_ghostInsideId, BattleFxHitRules.GhostInside);
            _ghostMats[slot] = m;
            return m;
        }

        /// <summary>A ghost paint of its own for someone else's ghosts (the images a dash leaves), or null where it cannot be drawn.</summary>
        internal static Material GhostPaint(string name)
        {
            GhostMat(0);
            if (_ghostShader == null) return null;
            Material m = new Material(_ghostShader) { name = name };
            m.SetFloat(_ghostInsideId, BattleFxHitRules.GhostInside);
            return m;
        }

        /// <summary>The colour of the edge of such a ghost.</summary>
        internal static Color GhostEdge(WarFamily f) { return GhostTint(f); }

        /// <summary>The same paint once for every part of a mesh.</summary>
        private static Material[] GhostSet(int slot, int parts)
        {
            parts = Mathf.Clamp(parts, 1, GhostSubs);
            if (_ghostSets[slot] == null) _ghostSets[slot] = new Material[GhostSubs + 1][];
            Material[] set = _ghostSets[slot][parts];
            Material m = GhostMat(slot);
            if (set != null && set[0] == m) return set;
            set = new Material[parts];
            for (int i = 0; i < parts; i++) set[i] = m;
            _ghostSets[slot][parts] = set;
            return set;
        }

        /// <summary>The colour of a ghost's edge: the family's own, saturated and under white (the paint multiplies nothing on top).</summary>
        private static Color GhostTint(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.3f, 0.05f);
                case WarFamily.Storm: return new Color(0.08f, 0.95f, 0.85f);
                case WarFamily.Void: return new Color(0.5f, 0.1f, 1f);
                default: return new Color(0.1f, 0.62f, 1f);
            }
        }

        /// <summary>
        /// Freezes the body of a fighter as he is now into ghost number slot, moved by offset (zero: where he stands).
        /// </summary>
        private static void GhostTake(CharacterBase who, int slot, Vector3 offset, WarFamily f)
        {
            if (who == null || Root == null || slot < 0 || slot >= GhostCap) return;
            Material mat = GhostMat(slot);
            if (mat == null) return;
            if (_ghostOf != who || _ghostSkins == null)
            {
                // Looked up once for a fighter (this makes a list), not again while he stays the same.
                _ghostSkins = who.GetComponentsInChildren<SkinnedMeshRenderer>(false);
                _ghostOf = who;
            }
            GhostBody body = _ghostBodies[slot];
            if (body == null || body.Root == null)
            {
                body = new GhostBody();
                GameObject go = new GameObject("Slip ghost " + slot);
                go.transform.SetParent(Root, false);
                body.Root = go.transform;
                _ghostBodies[slot] = body;
            }
            mat.SetColor(_ghostTintId, GhostTint(f));
            mat.SetFloat(_ghostFadeId, 1f);
            int part = 0;
            for (int i = 0; i < _ghostSkins.Length && part < GhostParts; i++)
            {
                SkinnedMeshRenderer skin = _ghostSkins[i];
                if (skin == null || !skin.enabled || !skin.gameObject.activeInHierarchy || skin.sharedMesh == null) continue;
                if (body.Render[part] == null)
                {
                    body.Baked[part] = new Mesh { name = "Slip ghost " + slot + " part " + part };
                    body.Baked[part].MarkDynamic();
                    body.Render[part] = Part("Part " + part, body.Root, body.Baked[part], mat);
                    body.Filter[part] = body.Render[part].GetComponent<MeshFilter>();
                }
                Mesh mesh = body.Baked[part];
                bool baked;
                try
                {
                    skin.BakeMesh(mesh, true);
                    baked = mesh.vertexCount > 0;
                }
                catch (System.Exception) { baked = false; }
                if (!baked) continue;
                mesh.RecalculateBounds();
                MeshRenderer r = body.Render[part];
                if (body.Filter[part].sharedMesh != mesh) body.Filter[part].sharedMesh = mesh;
                r.transform.SetPositionAndRotation(skin.transform.position + offset, skin.transform.rotation);
                r.transform.localScale = Vector3.one;
                r.sharedMaterials = GhostSet(slot, mesh.subMeshCount);
                r.enabled = true;
                part++;
            }
            for (int i = part; i < GhostParts; i++)
                if (body.Render[i] != null) body.Render[i].enabled = false;
            body.Shown = part > 0;
        }

        /// <summary>How much of ghost number slot is left, 1 fresh to 0 gone (it is hidden then).</summary>
        private static void GhostFade(int slot, float left)
        {
            if (slot < 0 || slot >= GhostCap) return;
            GhostBody body = _ghostBodies[slot];
            if (body == null || !body.Shown) return;
            if (left <= 0.004f || body.Root == null)
            {
                GhostHide(slot);
                return;
            }
            Material m = _ghostMats[slot];
            if (m != null) m.SetFloat(_ghostFadeId, Mathf.Clamp01(left) * AnswerFeel.Light(Calm));
        }

        private static void GhostHide(int slot)
        {
            GhostBody body = _ghostBodies[slot];
            if (body == null || !body.Shown) return;
            body.Shown = false;
            for (int i = 0; i < GhostParts; i++)
                if (body.Render[i] != null) body.Render[i].enabled = false;
        }

        private static void GhostsHide()
        {
            for (int i = 0; i < GhostCap; i++) GhostHide(i);
        }
    }
}
