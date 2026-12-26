using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The picture of one bolt that sits in his palm. Place it every frame, Off when it leaves.</summary>
    public sealed class CaughtLook
    {
        internal GameObject Go;
        internal Transform Body, Cage, Halo;
        internal WarFamily Family;
        internal float NextPulse;

        /// <summary>Where it is now.</summary>
        public Vector3 At { get; private set; }

        /// <summary>Puts it at a point: held is the seconds since the catch, tremble 0 to 1 how near it is to falling apart.</summary>
        public void Place(Vector3 at, float held, float tremble)
        {
            if (Go == null) return;
            At = at;
            BattleFx.StepCaught(this, at, held, tremble);
        }

        /// <summary>Puts it out.</summary>
        public void Off() { if (Go != null) Go.SetActive(false); }
    }

    public static partial class BattleFx
    {
        /// <summary>One body for each hand and family, made when it is first needed.</summary>
        private static readonly CaughtLook[] _palmLooks = new CaughtLook[2 * Families];

        private static void ResetCaught() { for (int i = 0; i < _palmLooks.Length; i++) _palmLooks[i] = null; }

        /// <summary>The bolt of a family in the right (0) or left (1) palm: the crystal of the bolt, a cage of its own splinters round it, a glow.</summary>
        internal static CaughtLook Caught(WarFamily f, int hand)
        {
            if (Root == null) return null;
            int i = (hand & 1) * Families + ((int)f & 3);
            CaughtLook c = _palmLooks[i];
            if (c == null || c.Go == null)
            {
                c = new CaughtLook { Family = f, Go = new GameObject("Caught bolt " + f) };
                c.Go.transform.SetParent(_root, false);
                MeshRenderer body = Part("Body", c.Go.transform, BoltMesh(f), f == WarFamily.Void ? Stone(f) : Lit(f));
                c.Body = body.transform;
                if (f == WarFamily.Void) Part("Cracks", body.transform, VoidHeart(), Lit(f)).transform.localScale = Vector3.one * 0.45f;
                c.Cage = Part("Cage", c.Go.transform, CaughtCage(f), Stone(f)).transform;
                MeshRenderer halo = Part("Halo", c.Go.transform, Square(), f == WarFamily.Glass ? Flare() : Glow(f));
                halo.gameObject.AddComponent<BattleFace>();
                c.Halo = halo.transform;
                _palmLooks[i] = c;
            }
            c.NextPulse = 0f;
            c.Go.SetActive(true);
            return c;
        }

        /// <summary>Eight splinters of the family's stone that stand round the bolt like closed fingers. About 0.3 m across at scale 1.</summary>
        private static Mesh CaughtCage(WarFamily f)
        {
            return Kept("caught cage " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                int count = f == WarFamily.Void ? 6 : 8;
                for (int k = 0; k < count; k++)
                {
                    float a = k * Mathf.PI * 2f / count, up = (k & 1) == 0 ? 1f : -1f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 root = d * 0.17f + Vector3.up * (up * 0.10f), way = (Vector3.up * -up + d * 0.15f).normalized;
                    LookGear.Shard(p, n, t, root, way, f == WarFamily.Void ? 0.036f : f == WarFamily.Ember ? 0.028f : 0.016f, f == WarFamily.Glass ? 0.24f : 0.19f, a);
                }
                return Bake(p, n, t);
            });
        }

        internal static void StepCaught(CaughtLook c, Vector3 at, float held, float tremble)
        {
            float shake = tremble * 0.02f, grow = Mathf.Clamp01(held / 0.14f), size = Calm ? 0.8f : 1f;
            c.Go.transform.position = at + new Vector3(Mathf.Sin(held * 61f), Mathf.Sin(held * 73f), Mathf.Sin(held * 53f)) * shake;
            c.Body.localRotation = Quaternion.Euler(held * 110f, held * 300f, 0f);
            c.Body.localScale = Vector3.one * (Mathf.Lerp(0.55f, 0.30f, grow) * size);
            c.Cage.localRotation = Quaternion.Euler(18f, -held * 200f, 0f);
            // The cage closes round it like a hand.
            c.Cage.localScale = Vector3.one * (Mathf.Lerp(1.9f, 1f, Mathf.Clamp01(held / 0.22f)) * size * (1f + 0.25f * tremble));
            c.Halo.localScale = Vector3.one * ((c.Family == WarFamily.Glass ? 0.62f : 0.46f) * size * (1f + 0.12f * Mathf.Sin(held * 9f)));
            if (Time.time < c.NextPulse) return;
            c.NextPulse = Time.time + (tremble > 0f ? 0.16f : 0.4f);
            Camera cam = Camera.main;
            Ring(c.Family, at, cam != null ? cam.transform.forward : Vector3.up, 0.36f * size, 0.15f * size, 0.045f, 0.34f, false);
        }

        /// <summary>The bolt stops in his palm: the air folds in round it.</summary>
        internal static void CaughtBegins(WarFamily f, Vector3 palm, Vector3 from)
        {
            if (Root == null) return;
            Vector3 way = from - palm;
            way = way.sqrMagnitude < 1e-4f ? Vector3.forward : way.normalized;
            Ring(f, palm + way * 0.1f, way, 0.95f, 0.18f, 0.10f, 0.22f, true);
            Shards(f, palm, way, 4.5f, 0.75f, 0.075f, 0.4f, Calm ? 4 : 8);
            Glint(palm + way * 0.2f, f, 3f, 5f, 0.2f);
        }

        /// <summary>It leaves his palm.</summary>
        internal static void CaughtLeaves(WarFamily f, Vector3 at, Vector3 way)
        {
            if (Root == null) return;
            Ring(f, at + way * 0.15f, way, 0.15f, 0.85f, 0.10f, 0.20f, true);
            Shards(f, at, way, 9f, 0.35f, 0.08f, 0.35f, Calm ? 4 : 8);
            Glint(at, f, 3f, 5f, 0.12f);
        }

        /// <summary>It falls apart in the hand, without harm.</summary>
        internal static void CaughtBursts(WarFamily f, Vector3 at)
        {
            if (Root == null) return;
            Shards(f, at, Vector3.up, 2.2f, 1f, 0.06f, 0.55f, Calm ? 5 : 10);
            Ring(f, at, Vector3.up, 0.12f, 0.45f, 0.05f, 0.22f, false);
        }
    }
}
