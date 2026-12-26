using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal a Seal Keeper wears, one strong shape for each kind that shows from far: the stone one carries boulders
    /// of crystal on shoulders, back and fists; the drifting one floats half a metre above the ground with long shards
    /// turning round it; the glass one carries tall thin panes like broken windows. Each right hand move breaks a third
    /// of it off; the last one bursts the Keeper into big pieces that lie there. Looks only: no collider, no light.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class KeeperBody : MonoBehaviour
    {
        /// <summary>Metres the drifting Keeper floats above the ground, and how far it sways.</summary>
        public const float Float = 0.5f, Sway = 0.07f;

        private KeeperKind _kind;
        private NpcController _owner;
        private readonly List<GameObject> _pieces = new List<GameObject>();
        private Transform _ring;
        private int _whole;
        private float _hip = -1f;
        private bool _built, _burst;
        /// <summary>The scale the giant keeps (asked again every frame, so nothing that poses the body can make it a man again).</summary>
        public float Grow = 1f;

        /// <summary>Gives a Keeper its body of crystal (built as soon as its bones are there).</summary>
        public static KeeperBody Put(NpcController owner, KeeperKind kind)
        {
            KeeperBody b = owner.gameObject.AddComponent<KeeperBody>();
            b._owner = owner;
            b._kind = kind;
            return b;
        }

        private static string Style(KeeperKind kind) { return kind == KeeperKind.Stone ? "ember" : kind == KeeperKind.Floating ? "storm" : "glass"; }

        private void Update()
        {
            if (!_built) Build();
            if (_ring != null) _ring.Rotate(0f, 75f * Time.deltaTime, 0f, Space.Self);
        }

        private void LateUpdate()
        {
            if (!_burst && Grow > 1.01f && Mathf.Abs(transform.localScale.y - Grow) > 0.001f) transform.localScale = Vector3.one * Grow;
            // The drifting one: the body is lifted after the pose is set, the feet no longer reach the ground.
            if (_kind != KeeperKind.Floating || _burst || _owner == null || _owner.IsDead) return;
            HumanoidRig rig = _owner.Rig;
            if (rig == null || rig.Hips == null) return;
            if (_hip < 0f) _hip = Mathf.Clamp(rig.Hips.position.y - transform.position.y, 0.7f, 2.6f);
            Vector3 at = rig.Hips.position;
            at.y = transform.position.y + _hip + Float + Sway * Mathf.Sin(Time.time * 1.3f);
            rig.Hips.position = at;
        }

        private void Build()
        {
            HumanoidRig rig = _owner != null ? _owner.Rig : null;
            if (rig == null || rig.Chest == null || rig.UpperArmL == null || rig.UpperArmR == null || rig.HandL == null || rig.HandR == null) return;
            _built = true;
            if (_kind == KeeperKind.Stone)
            {
                Wear(rig.UpperArmL, "cluster_3", new Vector3(-0.06f, -0.02f, 0f), new Vector3(0f, 0f, 22f), 0.62f, Vector3.one);
                Wear(rig.UpperArmR, "cluster_5", new Vector3(0.06f, -0.02f, 0f), new Vector3(0f, 0f, -22f), 0.62f, Vector3.one);
                Wear(rig.Chest, "cluster_7", new Vector3(-0.14f, -0.1f, -0.22f), new Vector3(-28f, 0f, 10f), 0.8f, Vector3.one);
                Wear(rig.Chest, "cluster_2", new Vector3(0.14f, -0.05f, -0.22f), new Vector3(-28f, 0f, -10f), 0.72f, Vector3.one);
                Wear(rig.HandL, "cluster_4", new Vector3(0f, -0.2f, 0f), Vector3.zero, 0.4f, Vector3.one);
                Wear(rig.HandR, "cluster_6", new Vector3(0f, -0.2f, 0f), Vector3.zero, 0.4f, Vector3.one);
            }
            else if (_kind == KeeperKind.Glass)
            {
                Vector3 pane = new Vector3(1.5f, 1f, 0.14f);
                Wear(rig.UpperArmL, "solo_2", new Vector3(-0.08f, -0.1f, -0.04f), new Vector3(0f, 0f, 14f), 1.05f, pane);
                Wear(rig.UpperArmR, "solo_4", new Vector3(0.08f, -0.1f, -0.04f), new Vector3(0f, 0f, -14f), 1.05f, pane);
                Wear(rig.Chest, "solo_6", new Vector3(-0.3f, -0.25f, -0.2f), new Vector3(-12f, 0f, 30f), 1.35f, pane);
                Wear(rig.Chest, "solo_8", new Vector3(0.3f, -0.25f, -0.2f), new Vector3(-12f, 0f, -30f), 1.35f, pane);
                Wear(rig.Chest, "solo_1", new Vector3(-0.1f, -0.2f, -0.24f), new Vector3(-10f, 0f, 9f), 1.6f, pane);
                Wear(rig.Chest, "solo_3", new Vector3(0.1f, -0.2f, -0.24f), new Vector3(-10f, 0f, -9f), 1.5f, pane);
            }
            else
            {
                GameObject ring = new GameObject("Drifting shards");
                ring.transform.SetParent(transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.9f + Float, 0f);
                _ring = ring.transform;
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    Vector3 at = new Vector3(Mathf.Cos(a) * 1.05f, (i % 2) * 0.35f - 0.45f, Mathf.Sin(a) * 1.05f);
                    GameObject go = Piece(_ring, "solo_" + (1 + i), at, 1.1f);
                    go.transform.localRotation = Quaternion.Euler(12f, i * 60f, i % 2 == 0 ? 16f : -16f) * go.transform.localRotation;
                    go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(0.6f, 1f, 0.6f));
                    _pieces.Add(go);
                }
            }
            _whole = _pieces.Count;
        }

        /// <summary>One piece on a bone: placed in the space of the body (so the axes of the bone do not matter), then hung on the bone.</summary>
        private void Wear(Transform bone, string kit, Vector3 offset, Vector3 tilt, float height, Vector3 squeeze)
        {
            Vector3 at = transform.InverseTransformPoint(bone.position) + offset;
            GameObject go = Piece(transform, kit, at, height);
            go.transform.localRotation = Quaternion.Euler(tilt) * go.transform.localRotation;
            go.transform.localScale = Vector3.Scale(go.transform.localScale, squeeze);
            go.transform.SetParent(bone, true);
            _pieces.Add(go);
        }

        private GameObject Piece(Transform parent, string kit, Vector3 at, float height)
        {
            GameObject go = StoryHands.Kit(parent, kit, Style(_kind), at, _pieces.Count * 67f, height, true);
            if (go != null) return go;
            // Without the kit: a dark block with a bright edge, the same size.
            go = Shapes.Box("Keeper crystal", parent, at + Vector3.up * (height * 0.5f), new Vector3(height * 0.4f, height, height * 0.4f), StoryHands.Iron(), false);
            Shapes.Box("Edge", go.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.05f, 0.08f, 1.05f), StoryHands.Glow(StoryHandRules.Tint(StoryHandRules.Shown(_kind)), 1.4f), false);
            return go;
        }

        /// <summary>A right hand move: the crystal is broken down to this share of what it was (2/3, then 1/3).</summary>
        public void BreakTo(float share)
        {
            if (!_built) return;
            int keep = Mathf.CeilToInt(_whole * Mathf.Clamp01(share) - 0.01f);
            while (_pieces.Count > keep) Off(_pieces.Count - 1, 7f);
        }

        private void Off(int i, float lie)
        {
            GameObject go = _pieces[i];
            _pieces.RemoveAt(i);
            if (go == null) return;
            Vector3 side = MathUtil.Flat(go.transform.position - transform.position);
            go.transform.SetParent(transform.parent, true);
            TornPiece.Throw(go, side, lie, _kind == KeeperKind.Glass ? 90f : 72f, i);
            BattleFx.Impact(go.transform.position, Vector3.up, _owner != null ? _owner.CrewFamily : WarFamily.Glass, 0.5f);
        }

        /// <summary>The seal is gone: what is left flies off, the body goes, big pieces of crystal burst out and lie there.</summary>
        public void Burst()
        {
            if (_burst) return;
            _burst = true;
            // Each falls in its own way.
            Camera cam = Camera.main;
            Vector3 look = cam != null ? cam.transform.forward : transform.forward;
            if (_kind == KeeperKind.Stone) KeeperFalls.Crack(transform.position, Vector3.Cross(Vector3.up, look), transform.parent);
            else if (_kind == KeeperKind.Floating) KeeperFalls.Rain(transform.position, transform.parent, Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects ? 6 : 12);
            else KeeperFalls.Slam(transform.position, cam != null ? cam.transform.right : transform.right, 2.7f, transform.parent);
            while (_pieces.Count > 0) Off(_pieces.Count - 1, 10f);
            if (_ring != null) Destroy(_ring.gameObject);
            Vector3 at = transform.position;
            Renderer[] all = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < all.Length; i++) all[i].enabled = false;
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            int n = calm ? 4 : 7;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                string kit = _kind == KeeperKind.Stone ? "cluster_" + (1 + i) : "solo_" + (1 + i);
                GameObject go = StoryHands.Kit(transform.parent, kit, Style(_kind), transform.parent != null ? transform.parent.InverseTransformPoint(at + Vector3.up * (0.5f + 0.2f * (i % 3)) + side * 0.25f) : at + Vector3.up * 0.6f + side * 0.25f, i * 51f, 0.7f + 0.15f * (i % 3), true);
                if (go == null) continue;
                if (_kind == KeeperKind.Glass) go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(1.5f, 1f, 0.14f));
                TornPiece.Throw(go, side, 12f, _kind == KeeperKind.Glass ? 90f : 72f, i);
            }
            BattleFx.Impact(at + Vector3.up, Vector3.up, _owner != null ? _owner.CrewFamily : WarFamily.Glass, 1.5f);
        }
    }
}
