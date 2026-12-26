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

        private static readonly Material[] _caughtHalo = new Material[Families];

        private static void ResetCaught()
        {
            for (int i = 0; i < _palmLooks.Length; i++) _palmLooks[i] = null;
            for (int i = 0; i < _caughtHalo.Length; i++) _caughtHalo[i] = null;
        }

        /// <summary>The light round a caught bolt, laid over the picture: a glow that adds itself burned out to white in the pictures of the night.</summary>
        private static Material CaughtHalo(WarFamily f)
        {
            if (f == WarFamily.Glass) return Flare();
            int i = (int)f & 3;
            if (_caughtHalo[i] == null)
            {
                Color c = ReadSignShapes.Paint(BattleFxFamilyRules.SignLight(f), BattleFxFamilyRules.SignHot(f), f, 1) * 1.15f;
                _caughtHalo[i] = PowerFx.Laid(LightMat("Caught glow " + f, new Color(c.r, c.g, c.b, 1f), Tex.SoftDot()));
            }
            return _caughtHalo[i];
        }

        /// <summary>The bolt of a family in the right (0) or left (1) palm: its crystal stands upright and turns in a cup of its own dark splinters, with a glow.</summary>
        internal static CaughtLook Caught(WarFamily f, int hand)
        {
            if (Root == null) return null;
            int i = (hand & 1) * Families + ((int)f & 3);
            CaughtLook c = _palmLooks[i];
            if (c == null || c.Go == null)
            {
                c = new CaughtLook { Family = f, Go = new GameObject("Caught bolt " + f) };
                c.Go.transform.SetParent(_root, false);
                MeshRenderer body = Part("Body", c.Go.transform, f == WarFamily.Void ? CaughtVoid() : BoltMesh(f), f == WarFamily.Void ? Stone(f) : Lit(f));
                c.Body = body.transform;
                if (f == WarFamily.Void) Part("Veins", body.transform, CaughtVeins(), Lit(f));
                // Clear ice is lost on pale stone by day: its cup is deep blue, so the bright crystal has a dark edge beside it.
                c.Cage = Part("Cage", c.Go.transform, CaughtCage(f), f == WarFamily.Glass ? Mats.Solid(new Color(0.03f, 0.10f, 0.22f), 0.85f) : Stone(f)).transform;
                MeshRenderer halo = Part("Halo", c.Go.transform, Square(), CaughtHalo(f));
                halo.gameObject.AddComponent<BattleFace>();
                c.Halo = halo.transform;
                _palmLooks[i] = c;
            }
            c.NextPulse = 0f;
            c.Go.SetActive(true);
            return c;
        }

        /// <summary>Six splinters of the family's stone that hold the crystal from below like the fingers of a hand. About 0.35 m across at scale 1.</summary>
        private static Mesh CaughtCage(WarFamily f)
        {
            return Kept("caught cup " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                float thick = f == WarFamily.Ember ? 0.030f : f == WarFamily.Storm ? 0.019f : f == WarFamily.Void ? 0.036f : 0.024f;
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    LookGear.Shard(p, n, t, d * 0.065f + Vector3.down * 0.17f, (Vector3.up + d * 0.62f).normalized, thick, (k & 1) == 0 ? 0.25f : 0.19f, a);
                }
                return Bake(p, n, t);
            });
        }

        /// <summary>The black crystal of Void in the hand: two points that meet in the middle, along z like every bolt.</summary>
        private static Mesh CaughtVoid()
        {
            return Kept("caught void", () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                LookGear.Shard(p, n, t, Vector3.zero, Vector3.forward, 0.145f, 0.56f, 0.3f);
                LookGear.Shard(p, n, t, Vector3.zero, Vector3.back, 0.145f, 0.42f, -0.3f);
                return Bake(p, n, t);
            });
        }

        /// <summary>The violet light on it: a vein along every second edge, so it is not lost in the dark.</summary>
        private static Mesh CaughtVeins()
        {
            return Kept("caught veins", () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                for (int k = 0; k < 3; k++)
                {
                    float a = 0.3f + k * Mathf.PI * 2f / 3f;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    LookGear.Shard(p, n, t, d * 0.142f + Vector3.back * 0.20f, (Vector3.forward + d * 0.035f).normalized, 0.026f, 0.60f, k);
                }
                return Bake(p, n, t);
            });
        }

        internal static void StepCaught(CaughtLook c, Vector3 at, float held, float tremble)
        {
            float shake = tremble * 0.02f, grow = Mathf.Clamp01(held / 0.14f), size = Calm ? 0.8f : 1f;
            c.Go.transform.position = at + new Vector3(Mathf.Sin(held * 61f), Mathf.Sin(held * 73f), Mathf.Sin(held * 53f)) * shake;
            // It came lying in the air and stands up in the hand, tilted a little, and turns.
            c.Body.localRotation = Quaternion.Euler(0f, held * 260f, 0f) * Quaternion.Euler(Mathf.Lerp(-10f, -76f, grow), 0f, 0f);
            c.Body.localScale = new Vector3(0.64f, 0.64f, 0.44f) * (Mathf.Lerp(1.5f, 1f, grow) * size);
            c.Cage.localRotation = Quaternion.Euler(0f, -held * 90f, 0f);
            // The cup closes round it like a hand.
            c.Cage.localScale = Vector3.one * (Mathf.Lerp(1.9f, 1f, Mathf.Clamp01(held / 0.22f)) * size * (1f + 0.25f * tremble));
            c.Halo.localScale = Vector3.one * ((c.Family == WarFamily.Glass ? 0.62f : 0.46f) * size * (1f + 0.12f * Mathf.Sin(held * 9f)));
            // Rings only when it is about to fall apart: then he has to throw it now.
            if (tremble <= 0f || Time.time < c.NextPulse) return;
            c.NextPulse = Time.time + 0.18f;
            Camera cam = Camera.main;
            Ring(c.Family, at, cam != null ? cam.transform.forward : Vector3.up, 0.16f * size, 0.34f * size, 0.04f, 0.26f, false);
        }

        /// <summary>The bolt stops in his palm: the air folds in round it.</summary>
        internal static void CaughtBegins(WarFamily f, Vector3 palm, Vector3 from)
        {
            if (Root == null) return;
            Vector3 way = from - palm;
            way = way.sqrMagnitude < 1e-4f ? Vector3.forward : way.normalized;
            Ring(f, palm + way * 0.1f, way, 0.60f, 0.16f, 0.06f, 0.20f, false);
            Shards(f, palm, way, 4.5f, 0.75f, 0.075f, 0.4f, Calm ? 4 : 8);
            Glint(palm + way * 0.2f, f, 3f, 5f, 0.2f);
        }

        /// <summary>It leaves his palm.</summary>
        internal static void CaughtLeaves(WarFamily f, Vector3 at, Vector3 way)
        {
            if (Root == null) return;
            Ring(f, at + way * 0.15f, way, 0.12f, 0.55f, 0.06f, 0.18f, false);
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
