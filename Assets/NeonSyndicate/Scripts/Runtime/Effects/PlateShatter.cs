using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Armour plates and creature parts show that they are about to give way: at half strength glowing cracks run over them
    /// and they hang a little crooked. When one breaks it falls into two or three chunks that fly off along the shot with
    /// sparks, spin, bounce, clank and lie around for a few seconds. How much a plate holds stays with ArmorRules.
    /// </summary>
    public static class PlateShatter
    {
        private const string CrackName = "Look Crack", SkinName = "Look Crack Skin";
        private static readonly List<MeshRenderer> _work = new List<MeshRenderer>();

        /// <summary>Clears everything (chained from LookGunFx.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _work.Clear();
        }

        /// <summary>A plate was hurt but holds: cracks it once it is down to half its strength.</summary>
        public static void OnHurt(GameObject piece, float hp, float max, Color trim, DamageInfo info)
        {
            if (piece == null || !LookGunRules.Cracked(hp, max) || !LookMats.On || piece.transform.Find(CrackName) != null) return;
            try { Crack(piece, trim, info); }
            catch (System.Exception e) { LookGunFx.Failed("cracks in a plate", e); }
        }

        private static void Crack(GameObject piece, Color trim, DamageInfo info)
        {
            GameObject done = new GameObject(CrackName);
            done.transform.SetParent(piece.transform, false);
            Color c = Color.Lerp(new Color(1f, 0.62f, 0.24f), trim, 0.35f);
            Material crack = LookGunFx.Glow(c, 3, Tex.LookGunCracks());
            piece.GetComponentsInChildren(false, _work);
            for (int i = 0; i < _work.Count && i < 6; i++)
            {
                MeshFilter f = _work[i].GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                Material[] all = new Material[Mathf.Max(1, f.sharedMesh.subMeshCount)];
                for (int k = 0; k < all.Length; k++) all[k] = crack;
                GameObject skin = Shapes.MeshObject(SkinName, f.sharedMesh, all, _work[i].transform, false);
                skin.GetComponent<MeshRenderer>().receiveShadows = false;
                skin.layer = _work[i].gameObject.layer;
                // Grown a hair around the middle of the piece, so the cracks lie on top of it without flickering.
                Vector3 mid = f.sharedMesh.bounds.center;
                const float grow = 1.015f;
                skin.transform.localScale = new Vector3(grow, grow, grow);
                skin.transform.localPosition = mid * (1f - grow);
            }
            _work.Clear();
            ShareLevels(piece);
            piece.transform.localRotation *= Quaternion.Euler(Side(4f, 7f), Side(2f, 4f), Side(4f, 8f));
            if (Game.Fx != null) Game.Fx.GunSparks(info.Point - info.Direction * 0.1f, -info.Direction * 1.6f + Vector3.up, c, 6, 0.03f, 1.6f);
        }

        /// <summary>Pieces with a near and a far model switch their cracks together with the model they lie on.</summary>
        private static void ShareLevels(GameObject piece)
        {
            LODGroup group = piece.GetComponentInChildren<LODGroup>();
            if (group == null) return;
            LOD[] levels = group.GetLODs();
            for (int l = 0; l < levels.Length; l++)
            {
                Renderer[] had = levels[l].renderers;
                List<Renderer> all = new List<Renderer>(had);
                for (int i = 0; i < had.Length; i++)
                {
                    Transform skin = had[i] != null ? had[i].transform.Find(SkinName) : null;
                    if (skin != null) all.Add(skin.GetComponent<Renderer>());
                }
                levels[l].renderers = all.ToArray();
            }
            group.SetLODs(levels);
        }

        private static float Side(float least, float most)
        {
            float a = Random.Range(least, most);
            return Random.value < 0.5f ? -a : a;
        }

        /// <summary>The pieces of a creature part were hurt but hold.</summary>
        public static void OnPart(List<GameObject> pieces, float hp, float max, Color tint, DamageInfo info)
        {
            if (pieces == null || !LookGunRules.Cracked(hp, max)) return;
            for (int i = 0; i < pieces.Count; i++) OnHurt(pieces[i], hp, max, tint, info);
        }

        /// <summary>A piece breaks into chunks. False when the look library is off: then the caller throws the whole piece as before.</summary>
        public static bool Break(GameObject piece, DamageInfo info, Color trim)
        {
            LookGunFx fx = LookMats.On && piece != null ? LookGunFx.Get() : null;
            if (fx == null) return false;
            try { return Shatter(fx, piece, info, trim); }
            catch (System.Exception e)
            {
                LookGunFx.Failed("a breaking plate", e);
                return false;
            }
        }

        private static bool Shatter(LookGunFx fx, GameObject piece, DamageInfo info, Color trim)
        {
            piece.GetComponentsInChildren(false, _work);
            Material mat = null;
            Bounds b = new Bounds(piece.transform.position, Vector3.zero);
            for (int i = 0; i < _work.Count; i++)
            {
                if (_work[i].name == SkinName || _work[i].sharedMaterial == null) continue;
                if (mat == null)
                {
                    mat = _work[i].sharedMaterial;
                    b = _work[i].bounds;
                }
                else b.Encapsulate(_work[i].bounds);
            }
            _work.Clear();
            if (mat == null) return false;
            float size = Mathf.Clamp(b.size.magnitude * 0.42f, 0.07f, 0.9f);
            Vector3 along = info.Direction.sqrMagnitude > 0.01f ? info.Direction.normalized : Vector3.back;
            int n = LookGunRules.ChunkCount(size, LookGunFx.Reduced);
            for (int i = 0; i < n; i++)
            {
                Vector3 v = along * Random.Range(1.6f, 3.4f) + Vector3.up * Random.Range(1.8f, 3.4f) + Random.insideUnitSphere * 1.3f;
                fx.Chunks.Throw(b.center + Random.insideUnitSphere * (size * 0.3f), v, size * Random.Range(0.62f, 1f), LookGunRules.ChunkLife * Random.Range(0.85f, 1.1f), 3, mat);
            }
            if (Game.Fx != null)
            {
                Game.Fx.GunSparks(b.center, along * 3.2f + Vector3.up * 2f, Color.Lerp(trim, Color.white, 0.25f), LookGunFx.Reduced ? 4 : 12, 0.04f, 3f);
                Game.Fx.Flash(b.center + Vector3.up * 0.15f, Color.Lerp(trim, Color.white, 0.2f), 2.2f, 4.5f, 0.1f);
            }
            Object.Destroy(piece);
            return true;
        }

        /// <summary>Hurts the chest plates of everyone close by until they crack, through the normal damage path.</summary>
        public static void DebugCrackNearby(float radius)
        {
            if (Game.Player == null) return;
            Vector3 from = Game.Player.transform.position;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.IsDead || n.Health == null || n.Health.Plates == null || (n.transform.position - from).magnitude > radius) continue;
                float hp = n.Health.Plates.PieceHp(ArmorPiece.Chest), max = n.Health.Plates.PieceMax(ArmorPiece.Chest);
                if (hp <= max * LookGunRules.CrackShare) continue;
                Vector3 to = n.ChestPosition - from;
                n.Health.TakeDamage(DamageInfo.Make(hp - max * 0.4f, n.ChestPosition, to, Game.Player.gameObject, DamageType.Bullet));
            }
        }
    }
}
