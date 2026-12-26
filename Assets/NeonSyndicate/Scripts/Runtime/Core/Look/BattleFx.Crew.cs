using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a crew fighter wears on the bones of its rig, in the crystal of its family. A handful of plain meshes that
    /// share their materials, so ten fighters cost next to nothing. It goes with the body when the body is destroyed.
    /// </summary>
    public sealed class CrewLook
    {
        internal readonly List<MeshRenderer> Parts = new List<MeshRenderer>(4);
        internal readonly List<int> Side = new List<int>(4);
        internal readonly List<Vector3> Size = new List<Vector3>(4);
        internal readonly List<LookArmShape> Arms = new List<LookArmShape>(2);
        internal WarFamily Family;
        /// <summary>Two points on each fist (0 and 1 the left, 2 and 3 the right): the ribbon of a blow runs between them.</summary>
        internal readonly Transform[] Ends = new Transform[4];

        /// <summary>
        /// Lets the crystal of one hand light up (strength 0 to 1); 0 puts it out again. Each crew speaks the language of
        /// its family, as the hero does: Ember swells and glows, Storm flickers, the Void draws in and stays dark until
        /// the blow is near and then shows its rim, Glass stays cold and gives one hard glint.
        /// </summary>
        public void Flare(bool left, float strength)
        {
            strength = Mathf.Clamp01(strength);
            bool lit;
            float swell;
            switch (Family)
            {
                case WarFamily.Ember: lit = strength > 0.35f; swell = 0.26f * strength; break;
                case WarFamily.Storm: lit = strength > 0.35f && (BattleFx.Calm || ((int)(Time.time / 0.05f) % 3) != 0); swell = 0.10f * strength; break;
                case WarFamily.Void: lit = strength > 0.58f; swell = strength > 0.58f ? 0.14f * strength : -0.07f * strength; break;
                default: lit = strength > 0.55f; swell = 0.08f * strength; break;
            }
            for (int i = 0; i < Parts.Count; i++)
            {
                MeshRenderer r = Parts[i];
                if (r == null || Side[i] == (left ? 1 : 0)) continue;
                Material want = lit ? BattleFx.Lit(Family) : BattleFx.Stone(Family);
                if (r.sharedMaterial != want) r.sharedMaterial = want;
                r.transform.localScale = Size[i] * (1f + swell);
            }
        }

        /// <summary>The middle of the crystal fist of one arm: one end of the ribbon of its blow. Null without that arm.</summary>
        public Transform SwingMid(bool left) { return Ends[left ? 0 : 2]; }

        /// <summary>The tip of the crystal fist of one arm: the cutting end of the ribbon of its blow. Null without that arm.</summary>
        public Transform SwingTip(bool left) { return Ends[left ? 1 : 3]; }

        /// <summary>The ribbon of a blow of this fighter, in the language of its family, for the hit window and 0.12 s more (BattleFx.Swing).</summary>
        public void Swing(bool left, float seconds, float power)
        {
            BattleFx.Swing(Family, SwingMid(left), SwingTip(left), seconds, power);
        }

        /// <summary>Takes everything off the fighter.</summary>
        public void Off()
        {
            for (int i = 0; i < Parts.Count; i++) if (Parts[i] != null) Object.Destroy(Parts[i].gameObject);
            for (int i = 0; i < Arms.Count; i++) Arms[i].Remove();
            for (int i = 0; i < Ends.Length; i++)
            {
                if (Ends[i] != null) Object.Destroy(Ends[i].gameObject);
                Ends[i] = null;
            }
            Arms.Clear();
            Parts.Clear();
            Side.Clear();
            Size.Clear();
        }
    }

    /// <summary>Keeps a focus crystal floating above a hand, whatever the hand does, and turns it slowly.</summary>
    public sealed class BattleFloat : MonoBehaviour
    {
        internal float Height;
        private float _turn;

        private void LateUpdate()
        {
            Transform hand = transform.parent;
            if (hand == null) return;
            _turn = Mathf.Repeat(_turn + Time.deltaTime * 70f, 360f);
            transform.SetPositionAndRotation(hand.position + Vector3.up * (Height * (1f + 0.08f * Mathf.Sin(_turn * 0.07f))), Quaternion.Euler(0f, _turn, 0f));
        }
    }

    public static partial class BattleFx
    {
        private const string CrewTag = "Battle crew";

        private static void ResetCrew() { }

        /// <summary>
        /// Dresses a crew fighter in the crystal of its family, on the bones of its rig: kind 0 striker (two gauntlets),
        /// 1 caster (a focus crystal floating over one hand), 2 warder (tall plates on the back and a pane on one arm),
        /// 3 handler (a whip handle and a shoulder crest). Calling it again for the same fighter replaces what it wore.
        /// </summary>
        public static CrewLook Crew(NpcController n, WarFamily f, int kind)
        {
            CrewLook look = new CrewLook { Family = f };
            HumanoidRig rig = n != null ? n.Rig : null;
            if (rig == null) return look;
            Strip(rig.ForearmL); Strip(rig.ForearmR); Strip(rig.HandL); Strip(rig.HandR); Strip(rig.Chest); Strip(rig.UpperArmL); Strip(rig.UpperArmR);
            float s = Mathf.Max(0.3f, rig.Scale);
            // The carved gauntlets of his crew on both arms, larger than life so they read at fifteen metres.
            Arm(look, rig, f, false, s * ((kind & 3) == 0 ? 1.5f : 1.3f));
            Arm(look, rig, f, true, s * ((kind & 3) == 0 ? 1.5f : 1.3f));
            switch (kind & 3)
            {
                case 0:
                    Wear(look, rig.ForearmL, Gauntlet(f), Vector3.zero, Quaternion.identity, s * 1.35f, 0);
                    Wear(look, rig.ForearmR, Gauntlet(f), Vector3.zero, Quaternion.identity, s * 1.35f, 1);
                    break;
                case 1:
                    MeshRenderer focus = Wear(look, rig.HandR, Focus(f), Vector3.zero, Quaternion.identity, s * 1.6f, 2);
                    if (focus != null) focus.gameObject.AddComponent<BattleFloat>().Height = 0.34f * s;
                    break;
                case 2:
                    Wear(look, rig.Chest, BackPlates(f), new Vector3(0f, 0.06f, -0.13f) * s, Quaternion.identity, s * 1.35f, 2);
                    Wear(look, rig.ForearmL, ArmPane(f), new Vector3(-0.075f, -0.15f, 0f) * s, Quaternion.Euler(0f, -90f, 0f), s, 0);
                    break;
                default:
                    Wear(look, rig.HandR, WhipHandle(f), new Vector3(0f, -0.07f, 0f) * s, Quaternion.identity, s, 1);
                    Wear(look, rig.UpperArmL, Crest(f), new Vector3(-0.05f, 0.05f, -0.02f) * s, Quaternion.FromToRotation(Vector3.up, new Vector3(-0.75f, 1f, -0.3f).normalized), s, 0);
                    break;
            }
            return look;
        }

        /// <summary>The crown of a champion: seven tall crystals of his family in a ring over his head.</summary>
        internal static Transform Crown(Transform parent, WarFamily f, float height)
        {
            MeshRenderer r = Part("Champion crown", parent, CrownMesh(f), Lit(f));
            r.gameObject.layer = parent.gameObject.layer;
            r.transform.localPosition = new Vector3(0f, height, 0f);
            return r.transform;
        }

        private static Mesh CrownMesh(WarFamily f)
        {
            return Kept("crown " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                for (int k = 0; k < 7; k++)
                {
                    float a = k * Mathf.PI * 2f / 7f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    LookGear.Shard(p, n, t, d * 0.26f, (Vector3.up + d * 0.42f).normalized, k == 0 ? 0.050f : 0.034f, k == 0 ? 0.40f : 0.20f + 0.05f * (k % 3), a);
                    LookGear.Shard(p, n, t, d * 0.26f, (Vector3.down * 0.6f + d * 0.1f).normalized, 0.026f, 0.10f, a);
                }
                return Bake(p, n, t);
            });
        }

        /// <summary>One arm of the crew's carved gauntlets: a piece on the forearm and one on the shoulder.</summary>
        private static void Arm(CrewLook look, HumanoidRig rig, WarFamily f, bool left, float scale)
        {
            Transform fore = left ? rig.ForearmL : rig.ForearmR, upper = left ? rig.UpperArmL : rig.UpperArmR, hand = left ? rig.HandL : rig.HandR;
            if (fore == null) return;
            LookArmShape arm = new LookArmShape((ArmKind)(int)f, LookArmRules.Crew(f), fore, hand, null, upper, scale, left);
            arm.Pose(1f, 0f, 0f, 0f);
            look.Arms.Add(arm);
            // The two ends of the ribbon of a blow ride on the forearm: the wrist and a hand past the knuckle crystals.
            for (int e = 0; e < 2; e++)
            {
                Transform end = new GameObject(CrewTag).transform;
                end.SetParent(fore, false);
                end.localPosition = new Vector3(0f, -(e == 0 ? LookArmRules.ArmLength * 0.9f : BattleFxFamilyRules.WeaponTip(LookArmRules.Muzzle * 1.2f, LookArmRules.ArmLength, true)) * Mathf.Max(0.3f, rig.Scale), 0f);
                look.Ends[(left ? 0 : 2) + e] = end;
            }
        }

        private static void Strip(Transform bone)
        {
            if (bone == null) return;
            for (int i = bone.childCount - 1; i >= 0; i--)
            {
                GameObject old = bone.GetChild(i).gameObject;
                if (old.name == CrewTag) Object.Destroy(old);
            }
        }

        private static MeshRenderer Wear(CrewLook look, Transform bone, Mesh mesh, Vector3 at, Quaternion turn, float scale, int side)
        {
            if (bone == null || mesh == null) return null;
            MeshRenderer r = Part(CrewTag, bone, mesh, Stone(look.Family));
            r.gameObject.layer = bone.gameObject.layer;
            r.transform.localPosition = at;
            r.transform.localRotation = turn;
            r.transform.localScale = Vector3.one * scale;
            look.Parts.Add(r);
            look.Side.Add(side);
            look.Size.Add(Vector3.one * scale);
            return r;
        }

        // ------------------------------------------------------------------ the pieces (bones run down their own y axis)

        private static void Around(List<Vector3> p, List<Vector3> n, List<int> t, int count, float y0, float y1, float radius, float lean, float thick, float tall, float phase)
        {
            for (int k = 0; k < count; k++)
            {
                float a = phase + k * Mathf.PI * 2f / count, y = Mathf.Lerp(y0, y1, count < 2 ? 0f : (k * 0.618f) % 1f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                LookGear.Shard(p, n, t, d * radius + Vector3.up * y, (Vector3.up + d * lean).normalized, thick, tall * (0.8f + 0.2f * ((k * 7) % 3)), a);
            }
        }

        /// <summary>A crystal gauntlet around a forearm, with knuckle crystals past the fist.</summary>
        private static Mesh Gauntlet(WarFamily f)
        {
            return Kept("gauntlet " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                switch (f)
                {
                    case WarFamily.Ember:
                        Around(p, n, t, 7, -0.25f, -0.13f, 0.040f, 0.55f, 0.022f, 0.15f, 0f);
                        for (int k = 0; k < 3; k++) LookGear.Shard(p, n, t, new Vector3((k - 1) * 0.028f, -0.30f, 0.01f), new Vector3((k - 1) * 0.25f, -1f, 0.15f).normalized, 0.016f, 0.13f - 0.02f * Mathf.Abs(k - 1), k);
                        break;
                    case WarFamily.Storm:
                        Around(p, n, t, 11, -0.26f, -0.10f, 0.040f, 0.95f, 0.011f, 0.11f, 0.3f);
                        Around(p, n, t, 5, -0.30f, -0.29f, 0.030f, -1.6f, 0.010f, 0.10f, 0.1f);
                        break;
                    case WarFamily.Void:
                        Around(p, n, t, 4, -0.24f, -0.14f, 0.030f, 0.30f, 0.045f, 0.11f, 0.4f);
                        LookGear.Shard(p, n, t, new Vector3(0f, -0.27f, 0f), Vector3.down, 0.062f, 0.13f, 0.5f);
                        break;
                    default:
                        Around(p, n, t, 6, -0.25f, -0.16f, 0.038f, 0.35f, 0.017f, 0.19f, 0f);
                        LookGear.Shard(p, n, t, new Vector3(0f, -0.29f, 0.01f), new Vector3(0f, -1f, 0.1f).normalized, 0.020f, 0.17f, 0f);
                        break;
                }
                return Bake(p, n, t);
            });
        }

        /// <summary>A small band of crystal at the wrist of the hand that holds a focus.</summary>
        private static Mesh Cuff(WarFamily f)
        {
            return Kept("cuff " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                Around(p, n, t, f == WarFamily.Void ? 4 : 6, -0.25f, -0.22f, 0.036f, 0.5f, f == WarFamily.Void ? 0.030f : 0.014f, 0.07f, 0f);
                return Bake(p, n, t);
            });
        }

        /// <summary>A focus crystal: two points, tip to tip, with small ones around its waist.</summary>
        private static Mesh Focus(WarFamily f)
        {
            return Kept("focus " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                float r = f == WarFamily.Void ? 0.058f : f == WarFamily.Storm ? 0.030f : 0.040f, h = f == WarFamily.Void ? 0.10f : 0.15f;
                LookGear.Shard(p, n, t, Vector3.zero, Vector3.up, r, h, 0f);
                LookGear.Shard(p, n, t, Vector3.zero, Vector3.down, r, h * 0.8f, 0.5f);
                if (f != WarFamily.Glass)
                    for (int k = 0; k < (f == WarFamily.Storm ? 6 : 4); k++)
                    {
                        float a = k * Mathf.PI * 2f / (f == WarFamily.Storm ? 6 : 4);
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        LookGear.Shard(p, n, t, d * (r * 1.9f), (d + Vector3.up * (f == WarFamily.Ember ? 1.2f : 0.2f)).normalized, r * 0.34f, h * 0.45f, a);
                    }
                return Bake(p, n, t);
            });
        }

        /// <summary>Tall plates of crystal that stand up behind the shoulders.</summary>
        private static Mesh BackPlates(WarFamily f)
        {
            return Kept("back " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                int count = f == WarFamily.Void ? 3 : 5;
                for (int k = 0; k < count; k++)
                {
                    float x = (k - (count - 1) * 0.5f) / Mathf.Max(1f, (count - 1) * 0.5f);
                    float tall = (f == WarFamily.Void ? 0.38f : 0.50f) * (1f - 0.32f * Mathf.Abs(x)), thick = f == WarFamily.Void ? 0.075f : f == WarFamily.Storm ? 0.030f : 0.045f;
                    LookGear.Shard(p, n, t, new Vector3(x * 0.17f, -0.05f, 0f), new Vector3(x * 0.45f, 1f, -0.35f).normalized, thick, tall, k);
                }
                // Plates, not spikes: every piece is pressed flat against the back.
                for (int i = 0; i < p.Count; i++)
                {
                    p[i] = new Vector3(p[i].x * 1.25f, p[i].y, p[i].z * (f == WarFamily.Void ? 0.8f : 0.5f));
                    n[i] = new Vector3(n[i].x, n[i].y, n[i].z * 1.6f).normalized;
                }
                return Bake(p, n, t);
            });
        }

        /// <summary>A pane of crystal worn on the forearm like a shield. It faces along its z axis.</summary>
        private static Mesh ArmPane(WarFamily f)
        {
            return Kept("pane " + f, () =>
            {
                Mesh plate = PlateMesh(f);
                Vector3[] v = plate.vertices, nn = plate.normals;
                for (int i = 0; i < v.Length; i++) v[i] = new Vector3(v[i].x * 0.52f, v[i].y * 0.52f, v[i].z * 0.6f);
                Mesh m = new Mesh();
                m.vertices = v;
                m.normals = nn;
                m.colors = plate.colors;
                m.triangles = plate.triangles;
                m.RecalculateBounds();
                return m;
            });
        }

        /// <summary>The handle of a crystal whip with the first links of its lash hanging from it.</summary>
        private static Mesh WhipHandle(WarFamily f)
        {
            return Kept("whip " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                float r = f == WarFamily.Void ? 0.026f : 0.017f;
                LookGear.Shard(p, n, t, new Vector3(0f, 0f, -0.07f), Vector3.forward, r, 0.20f, 0f);
                LookGear.Shard(p, n, t, new Vector3(0f, 0f, -0.07f), Vector3.back, r * 1.3f, 0.06f, 0.4f);
                Vector3 at = new Vector3(0f, 0f, 0.13f), dir = new Vector3(0f, -0.35f, 1f).normalized;
                for (int k = 0; k < 6; k++)
                {
                    float len = 0.085f - 0.006f * k;
                    LookGear.Shard(p, n, t, at, dir, r * (0.8f - 0.08f * k), len, k);
                    at += dir * (len * 0.82f);
                    dir = (dir + new Vector3(0.10f * ((k & 1) == 0 ? 1f : -1f), -0.42f, -0.10f)).normalized;
                }
                return Bake(p, n, t);
            });
        }

        /// <summary>A crown of crystals for a shoulder; it grows along its y axis.</summary>
        private static Mesh Crest(WarFamily f)
        {
            return Kept("crest " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                int count = f == WarFamily.Storm ? 9 : f == WarFamily.Void ? 4 : 6;
                float thick = f == WarFamily.Storm ? 0.017f : f == WarFamily.Void ? 0.042f : 0.022f;
                LookGear.Shard(p, n, t, Vector3.zero, Vector3.up, thick * 1.2f, f == WarFamily.Void ? 0.13f : f == WarFamily.Storm ? 0.29f : 0.20f, 0f);
                Around(p, n, t, count, -0.01f, 0.01f, 0.03f, f == WarFamily.Storm ? 1.1f : 0.7f, thick, f == WarFamily.Void ? 0.09f : f == WarFamily.Storm ? 0.21f : 0.13f, 0.5f);
                return Bake(p, n, t);
            });
        }
    }
}
