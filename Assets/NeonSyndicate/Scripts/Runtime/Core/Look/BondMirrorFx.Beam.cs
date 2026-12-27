using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The mirrored Twin Beam: one beam for each beast that is asked for again every frame while it runs. It starts
    /// bright, follows the place and the direction of each call, and breaks off shortly after the last one.
    /// </summary>
    public static partial class BondMirrorFx
    {
        private const int BeamCap = 3;

        private sealed class Ray
        {
            public GameObject Go;
            public Transform Wide, Core;
            public MeshRenderer WideR, CoreR;
            public int Pet = -1;
            public bool On;
            public WarFamily F;
            public float Age, Left, Reach, SparkIn;
            public Vector3 From, Dir;
        }

        private static readonly Ray[] _rays = new Ray[BeamCap];
        private static readonly Material[] _wideMat = new Material[4], _coreMat = new Material[4];

        private static Material BeamMat(WarFamily f, bool core)
        {
            int i = (int)f & 3;
            Material[] set = core ? _coreMat : _wideMat;
            if (set[i] == null)
            {
                Color c = core ? BattleFx.Hot(f) : BattleFx.Tint(f);
                float gain = core ? 1.6f : 1.1f;
                set[i] = BattleFx.LightMat((core ? "Mirror beam core " : "Mirror beam ") + f, new Color(c.r * gain, c.g * gain, c.b * gain, 1f), null);
            }
            return set[i];
        }

        private static void HoldBeam(int pet, WarFamily f, Vector3 from, Vector3 dir, float reach, float seconds)
        {
            Ray r = null;
            for (int i = 0; i < BeamCap; i++) if (_rays[i] != null && _rays[i].On && _rays[i].Pet == pet) r = _rays[i];
            if (r == null)
            {
                for (int i = 0; i < BeamCap && r == null; i++)
                {
                    if (_rays[i] == null) _rays[i] = new Ray();
                    if (!_rays[i].On) r = _rays[i];
                }
                if (r == null) return;
                if (r.Go == null)
                {
                    Transform root = BattleFx.Root;
                    if (root == null) return;
                    r.Go = new GameObject("Mirror beam");
                    r.Go.transform.SetParent(root, false);
                    r.WideR = BattleFx.Part("Wide", r.Go.transform, BondFxShapes.Beam(), BeamMat(f, false));
                    r.CoreR = BattleFx.Part("Core", r.Go.transform, BondFxShapes.Beam(), BeamMat(f, true));
                    r.Wide = r.WideR.transform;
                    r.Core = r.CoreR.transform;
                }
                r.On = true;
                r.Pet = pet;
                r.Age = 0f;
                r.SparkIn = 0f;
                r.WideR.sharedMaterial = BeamMat(f, false);
                r.CoreR.sharedMaterial = BeamMat(f, true);
                r.Go.SetActive(true);
                // The first call: the heart stone flashes and throws a ring.
                int old = BigKit.Owner;
                BigKit.Owner = BondFxShapes.OwnerMirror;
                BondFxShapes.Flash(0f, from, 1.8f, 0.22f, BigKit.Light(f, 1f, true));
                BigKit.Owner = old;
                BattleFx.Ring(f, from + dir * 0.3f, dir, 0.2f, 1.3f, 0.12f, 0.25f, true);
                BattleFx.Shards(f, from, dir, 6f, 0.5f, 0.07f, 0.6f, 5);
                BattleFx.Glint(from, f, 5f, 6f, 0.25f);
            }
            r.F = f;
            r.From = from;
            r.Dir = dir;
            r.Reach = reach;
            r.Left = Mathf.Max(0.05f, seconds);
            Place(r);
        }

        private static void Place(Ray r)
        {
            if (r.Go == null) return;
            // Bright and broad as it starts, then steady with a quick shiver; thin as it breaks off.
            float start = 1f + 1.3f * Mathf.Exp(-r.Age * 9f), end = Mathf.Clamp01(r.Left / 0.12f), shiver = 0.92f + 0.08f * Mathf.Sin(r.Age * 47f);
            float wide = 0.95f * start * end * shiver, core = 0.30f * start * end;
            Quaternion rot = BigKit.Along(r.Dir) * Quaternion.AngleAxis(r.Age * 200f, Vector3.up);
            r.Wide.SetPositionAndRotation(r.From, rot);
            r.Wide.localScale = new Vector3(wide, r.Reach, wide);
            r.Core.SetPositionAndRotation(r.From, rot);
            r.Core.localScale = new Vector3(core, r.Reach, core);
        }

        private static void StepBeams(float dt)
        {
            for (int i = 0; i < BeamCap; i++)
            {
                Ray r = _rays[i];
                if (r == null || !r.On) continue;
                r.Age += dt;
                r.Left -= dt;
                if (r.Left <= 0f || r.Go == null)
                {
                    r.On = false;
                    if (r.Go != null)
                    {
                        r.Go.SetActive(false);
                        // It breaks off: the last of it falls as shards from where it ended.
                        BattleFx.Shards(r.F, r.From + r.Dir * (r.Reach * 0.5f), r.Dir, 3f, 0.8f, 0.07f, 0.7f, 5);
                        BattleFx.Motes(r.F, r.From + r.Dir * r.Reach, -r.Dir, 3f, 0.9f, 0.07f, 0.6f, 6);
                    }
                    continue;
                }
                Place(r);
                r.SparkIn -= dt;
                if (r.SparkIn <= 0f)
                {
                    r.SparkIn = 0.09f;
                    BattleFx.Motes(r.F, r.From + r.Dir * r.Reach, -r.Dir, 4f, 0.9f, 0.07f, 0.4f, 2);
                    BattleFx.Motes(r.F, r.From + r.Dir * (r.Reach * Random.value), Vector3.up, 1.2f, 0.8f, 0.05f, 0.5f, 1);
                }
            }
        }

        private static void ResetBeams()
        {
            for (int i = 0; i < BeamCap; i++)
            {
                if (_rays[i] != null && _rays[i].Go != null) Object.Destroy(_rays[i].Go);
                _rays[i] = null;
            }
            for (int i = 0; i < 4; i++)
            {
                if (_wideMat[i] != null) Object.Destroy(_wideMat[i]);
                if (_coreMat[i] != null) Object.Destroy(_coreMat[i]);
                _wideMat[i] = null;
                _coreMat[i] = null;
            }
        }
    }
}
