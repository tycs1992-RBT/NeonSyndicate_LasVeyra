using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a pooled bolt remembers about itself.</summary>
    public sealed class BattleBoltBody : MonoBehaviour
    {
        internal WarFamily Family;
        internal Transform Spin;
        internal TrailRenderer Trail;
        /// <summary>Void only: the thin violet seam that closes the tail behind the bolt.</summary>
        internal TrailRenderer Seam;
        internal bool Out;
        internal float Size;
    }

    public static partial class BattleFx
    {
        private const int BoltCap = 40, PulseCap = 18;

        private static readonly List<BattleBoltBody> _bolts = new List<BattleBoltBody>();
        private static readonly ParticleSystem[] _shards = new ParticleSystem[Families], _motes = new ParticleSystem[Families];
        private static readonly Pulse[] _pulses = new Pulse[PulseCap];
        private static readonly Vector3[][] _pulseShape = new Vector3[Families][];
        private static readonly Vector3[] _ringPts = new Vector3[40];
        private static int _nextPulse;
        private static float _moteClock;

        private struct Pulse
        {
            public LineRenderer Line;
            public float Age, Life, From, To, Width;
            public Color Tint;
            public WarFamily Family;
        }

        private static void ResetBolts()
        {
            _bolts.Clear();
        }

        private static void ResetBursts()
        {
            for (int i = 0; i < Families; i++) { _shards[i] = null; _motes[i] = null; _pulseShape[i] = null; }
            for (int i = 0; i < PulseCap; i++) _pulses[i] = default(Pulse);
            _nextPulse = 0;
            _moteClock = 0f;
        }

        // ------------------------------------------------------------------ bolts

        /// <summary>
        /// The pooled body of a flying bolt with its trail. The caller moves it (its z axis is the way it flies) and gives
        /// it back with Return. Size 1 is a bolt as long as a forearm.
        /// </summary>
        public static GameObject Bolt(WarFamily f, float size)
        {
            if (Root == null) return null;
            BattleBoltBody b = null;
            for (int i = 0; i < _bolts.Count && b == null; i++)
                if (_bolts[i] != null && !_bolts[i].Out && _bolts[i].Family == f) b = _bolts[i];
            if (b == null)
            {
                // Past the cap the oldest bolt of any family is not taken away from its owner: a plain new one is made.
                b = MakeBolt(f);
                if (_bolts.Count < BoltCap) _bolts.Add(b);
            }
            b.Out = true;
            b.Size = Mathf.Max(0.05f, size) * (Calm ? 0.8f : 1f);
            b.transform.localScale = Vector3.one * b.Size;
            b.Trail.widthMultiplier = 0.16f * b.Size * (f == WarFamily.Void ? 1.25f : f == WarFamily.Glass ? 0.6f : 1f);
            // The trail starts only after the caller has put the bolt where it belongs (see StepBolts).
            b.Trail.emitting = false;
            b.Trail.Clear();
            if (b.Seam != null)
            {
                b.Seam.widthMultiplier = 0.035f * b.Size;
                b.Seam.emitting = false;
                b.Seam.Clear();
            }
            b.gameObject.SetActive(true);
            return b.gameObject;
        }

        /// <summary>Gives a bolt back to the pool. Anything else is simply destroyed.</summary>
        public static void Return(GameObject bolt)
        {
            if (bolt == null) return;
            BattleBoltBody b = bolt.GetComponent<BattleBoltBody>();
            if (b == null || !_bolts.Contains(b)) { Object.Destroy(bolt); return; }
            b.Out = false;
            b.Trail.Clear();
            if (b.Seam != null) b.Seam.Clear();
            bolt.SetActive(false);
            if (_root != null && bolt.transform.parent != _root) bolt.transform.SetParent(_root, false);
        }

        private static BattleBoltBody MakeBolt(WarFamily f)
        {
            GameObject go = new GameObject("Bolt " + f);
            go.transform.SetParent(Root, false);
            BattleBoltBody b = go.AddComponent<BattleBoltBody>();
            b.Family = f;
            MeshRenderer body = Part("Body", go.transform, BoltMesh(f), f == WarFamily.Void ? Stone(f) : Lit(f));
            b.Spin = body.transform;
            if (f == WarFamily.Void)
            {
                // A small dark core that bends the light around it: the air goes dark towards it, a thin violet rim
                // stands where the light is turned back, and two faint arcs of bent light lie further out.
                Part("Cracks", body.transform, VoidHeart(), Lit(f)).transform.localScale = Vector3.one * 0.45f;
                MeshRenderer shade = Part("Lens shade", go.transform, VoidLens(false), DarkMat);
                shade.gameObject.AddComponent<BattleFace>();
                Part("Lens rim", shade.transform, VoidLens(true), LineMat);
            }
            else
            {
                // Glass is pale: a soft glow round it was a plain white ball. It flies in cut rays instead.
                bool cut = f == WarFamily.Glass;
                MeshRenderer halo = Part("Halo", go.transform, Square(), cut ? Flare() : Glow(f));
                halo.transform.localScale = Vector3.one * (cut ? 0.95f : 0.55f);
                halo.gameObject.AddComponent<BattleFace>();
            }
            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = f == WarFamily.Void ? DarkMat : LineMat;
            trail.time = f == WarFamily.Ember ? 0.30f : f == WarFamily.Glass ? 0.16f : f == WarFamily.Void ? 0.12f : 0.22f;
            trail.minVertexDistance = 0.12f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.numCapVertices = 0;
            // The tail of Void is short and pinches shut behind the core; the others taper evenly.
            trail.widthCurve = f == WarFamily.Void ? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 0.42f), new Keyframe(1f, 0f)) : new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            Color c = f == WarFamily.Void ? new Color(0.02f, 0.005f, 0.05f, 0.9f) : Tint(f);
            trail.startColor = c;
            trail.endColor = new Color(c.r, c.g, c.b, 0f);
            b.Trail = trail;
            if (f == WarFamily.Void)
            {
                GameObject seamGo = new GameObject("Seam");
                seamGo.transform.SetParent(go.transform, false);
                TrailRenderer seam = seamGo.AddComponent<TrailRenderer>();
                seam.sharedMaterial = LineMat;
                seam.time = 0.2f;
                seam.minVertexDistance = 0.12f;
                seam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                seam.receiveShadows = false;
                seam.numCapVertices = 0;
                seam.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                Color v = BattleFxFamilyRules.SignLight(f);
                seam.startColor = new Color(v.r, v.g, v.b, 0.9f);
                seam.endColor = new Color(v.r, v.g, v.b, 0f);
                b.Seam = seam;
            }
            go.SetActive(false);
            return b;
        }

        private static Material _flare;

        /// <summary>The cut rays round a flying bolt of Glass, laid over the picture in a deep blue.</summary>
        private static Material Flare()
        {
            if (_flare == null) _flare = PowerFx.Laid(LightMat("Battle flare Glass", new Color(0.22f, 0.95f, 1.9f, 1f), Tex.PowerFlare(WarFamily.Glass)));
            return _flare;
        }

        /// <summary>The body of a bolt, one unit long, flying along z.</summary>
        private static Mesh BoltMesh(WarFamily f)
        {
            return Kept("bolt " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                Vector3 z = Vector3.forward;
                switch (f)
                {
                    case WarFamily.Ember:
                        // A burning spike with barbs that trail behind it.
                        LookGear.Shard(p, n, t, z * -0.45f, z, 0.085f, 1f, 0f);
                        for (int k = 0; k < 4; k++)
                        {
                            Vector3 d = new Vector3(Mathf.Cos(k * 1.5708f + 0.4f), Mathf.Sin(k * 1.5708f + 0.4f), 0f);
                            LookGear.Shard(p, n, t, z * (0.05f - 0.07f * k), (d * 0.8f - z).normalized, 0.045f, 0.34f + 0.05f * k, k);
                        }
                        break;
                    case WarFamily.Storm:
                        // Three thin prongs that branch forward, like the tip of a lightning rod.
                        LookGear.Shard(p, n, t, z * -0.40f, z, 0.04f, 0.95f, 0f);
                        for (int k = 0; k < 5; k++)
                        {
                            Vector3 d = new Vector3(Mathf.Cos(k * 1.2566f), Mathf.Sin(k * 1.2566f), 0f);
                            LookGear.Shard(p, n, t, z * (-0.25f + 0.10f * k), (d * 0.9f + z).normalized, 0.028f, 0.30f, k);
                        }
                        break;
                    case WarFamily.Void:
                        // A small dark core: two blunt points of black stone, base to base.
                        LookGear.Shard(p, n, t, z * -0.24f, z, 0.17f, 0.44f, 0.3f);
                        LookGear.Shard(p, n, t, z * 0.24f, -z, 0.17f, 0.44f, 0.9f);
                        break;
                    default:
                        // A thin clear blade.
                        LookGear.Shard(p, n, t, z * -0.50f, z, 0.11f, 1.05f, 0f);
                        for (int i = 0; i < p.Count; i++)
                        {
                            p[i] = new Vector3(p[i].x, p[i].y * 0.22f, p[i].z);
                            n[i] = new Vector3(n[i].x * 0.22f, n[i].y, n[i].z).normalized;
                        }
                        break;
                }
                return Bake(p, n, t);
            });
        }

        /// <summary>
        /// The bent light around a Void bolt, flat and turned to the camera. The shade (rim false) is a disc that is black
        /// at the core and clear at 0.27; the rim (rim true) is a thin violet ring at 0.19 and two faint arcs at 0.25.
        /// </summary>
        internal static Mesh VoidLens(bool rim)
        {
            return Kept(rim ? "void lens rim" : "void lens shade", () =>
            {
                const int around = 28;
                List<Vector3> p = new List<Vector3>();
                List<Color> c = new List<Color>();
                List<int> t = new List<int>();
                Color v = BattleFxFamilyRules.SignLight(WarFamily.Void);
                for (int k = 0; k <= around; k++)
                {
                    float a = k * Mathf.PI * 2f / around;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    if (rim)
                    {
                        // The arcs lie to the left and the right of the core, a third of the way round each.
                        float arc = Mathf.Clamp01(Mathf.Abs(Mathf.Cos(a)) * 2.4f - 1.2f);
                        p.Add(d * 0.184f); p.Add(d * 0.200f); p.Add(d * 0.246f); p.Add(d * 0.256f);
                        c.Add(new Color(v.r, v.g, v.b, 1f)); c.Add(new Color(v.r, v.g, v.b, 1f));
                        c.Add(new Color(v.r, v.g, v.b, 0.55f * arc)); c.Add(new Color(v.r, v.g, v.b, 0.55f * arc));
                    }
                    else
                    {
                        p.Add(Vector3.zero); p.Add(d * 0.17f); p.Add(d * 0.17f); p.Add(d * 0.27f);
                        c.Add(new Color(0.01f, 0.004f, 0.02f, 0.96f)); c.Add(new Color(0.01f, 0.004f, 0.02f, 0.9f));
                        c.Add(new Color(0.01f, 0.004f, 0.02f, 0.9f)); c.Add(new Color(0.01f, 0.004f, 0.02f, 0f));
                    }
                    if (k == around) break;
                    int o = k * 4;
                    for (int pair = 0; pair < 4; pair += 2)
                    {
                        t.Add(o + pair); t.Add(o + pair + 5); t.Add(o + pair + 1);
                        t.Add(o + pair); t.Add(o + pair + 4); t.Add(o + pair + 5);
                    }
                }
                Mesh m = new Mesh();
                m.SetVertices(p);
                m.SetColors(c);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            });
        }

        /// <summary>The violet light in the cracks of Void stone: three thin slivers through the block.</summary>
        internal static Mesh VoidHeart()
        {
            return Kept("void heart", () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                for (int k = 0; k < 3; k++)
                {
                    Vector3 d = new Vector3(Mathf.Cos(k * 2.1f), Mathf.Sin(k * 2.1f), 0.35f * (k - 1)).normalized;
                    LookGear.Shard(p, n, t, d * -0.27f, d, 0.035f, 0.54f, k);
                }
                return Bake(p, n, t);
            });
        }

        private static void StepBolts(float dt)
        {
            for (int i = 0; i < _bolts.Count; i++)
            {
                BattleBoltBody b = _bolts[i];
                if (b == null) { _bolts.RemoveAt(i); i--; continue; }
                if (!b.Out || b.Spin == null) continue;
                if (!b.Trail.emitting)
                {
                    b.Trail.Clear();
                    b.Trail.emitting = true;
                    // Skein's own bolt flies as thin jagged arcs instead of the ribbon (LookPetArcs).
                    if (b.Family == WarFamily.Storm && LookPetArcs.Fly(b.transform)) b.Trail.widthMultiplier = 0.02f * b.Size;
                    if (b.Seam != null)
                    {
                        b.Seam.Clear();
                        b.Seam.emitting = true;
                    }
                }
                // Ember and Storm bore through the air, Void tumbles slowly, a Glass blade keeps its edge to the wind.
                float turn = b.Family == WarFamily.Ember ? 540f : b.Family == WarFamily.Storm ? 900f : b.Family == WarFamily.Void ? 140f : 0f;
                if (turn > 0f) b.Spin.Rotate(b.Family == WarFamily.Void ? new Vector3(0.6f, 0.3f, 1f) : Vector3.forward, turn * dt, Space.Self);
            }
            _moteClock += dt;
            if (_moteClock < 0.05f) return;
            _moteClock = 0f;
            if (Calm) return;
            for (int i = 0; i < _bolts.Count; i++)
            {
                BattleBoltBody b = _bolts[i];
                if (b == null || !b.Out) continue;
                Vector3 at = b.transform.position;
                if (b.Family == WarFamily.Void) Inward(b.Family, at, 0.5f * b.Size, 1, 0.05f * b.Size);
                else Motes(b.Family, at, -b.transform.forward, 1.2f, 0.8f, b.Family == WarFamily.Glass ? 0.04f : 0.07f, 0.35f, 1);
            }
        }

        // ------------------------------------------------------------------ shards, sparks and rings

        private static ParticleSystem Particles(string name, Material mat, Mesh mesh, float gravity, int cap, bool stretch)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(Root, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = cap;
            main.gravityModifier = gravity;
            main.startLifetime = 1f;
            main.startSpeed = 0f;
            main.startRotation3D = mesh != null;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.65f, 0.9f), new Keyframe(1f, 0f)));
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (mesh != null)
            {
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = mesh;
                r.alignment = ParticleSystemRenderSpace.World;
            }
            else if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f;
                r.lengthScale = 1.5f;
            }
            ps.Play();
            return ps;
        }

        /// <summary>One loose piece of each family: a spike, a splinter, a block, a blade.</summary>
        private static Mesh ShardMesh(WarFamily f)
        {
            return Kept("shard " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                float r = f == WarFamily.Ember ? 0.13f : f == WarFamily.Storm ? 0.08f : f == WarFamily.Void ? 0.36f : 0.20f;
                float h = f == WarFamily.Void ? 0.62f : 1f;
                LookGear.Shard(p, n, t, Vector3.up * (-h * 0.5f), Vector3.up, r, h, 0.4f);
                if (f == WarFamily.Storm) LookGear.Shard(p, n, t, Vector3.zero, new Vector3(0.8f, 0.6f, 0f), 0.05f, 0.45f, 1f);
                if (f == WarFamily.Glass)
                    for (int i = 0; i < p.Count; i++)
                    {
                        p[i] = new Vector3(p[i].x, p[i].y, p[i].z * 0.2f);
                        n[i] = new Vector3(n[i].x, n[i].y, n[i].z * 0.2f).normalized;
                    }
                return Bake(p, n, t);
            });
        }

        private static ParticleSystem ShardSystem(WarFamily f)
        {
            int i = (int)f & 3;
            if (_shards[i] == null && Root != null) _shards[i] = Particles("Shards " + f, Stone(f), ShardMesh(f), f == WarFamily.Void ? 2.2f : 1.5f, 260, false);
            return _shards[i];
        }

        private static ParticleSystem MoteSystem(WarFamily f)
        {
            int i = (int)f & 3;
            // Embers rise, sparks fly straight and fast, Void motes hang where they are pulled, ice dust sinks.
            if (_motes[i] == null && Root != null)
                _motes[i] = Particles("Motes " + f, DotMat, null, f == WarFamily.Ember ? -0.35f : f == WarFamily.Glass ? 0.35f : f == WarFamily.Storm ? 0.15f : 0f, 420, f == WarFamily.Storm);
            return _motes[i];
        }

        /// <summary>Loose crystal pieces that fly off, fall and shrink away.</summary>
        internal static void Shards(WarFamily f, Vector3 at, Vector3 dir, float speed, float spread, float size, float life, int count)
        {
            ParticleSystem ps = ShardSystem(f);
            if (ps == null) return;
            if (Calm) count = (count + 1) / 2;
            ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (dir + Random.insideUnitSphere * spread).normalized * (speed * Random.Range(0.45f, 1.1f));
                e.position = at + Random.insideUnitSphere * (size * 0.6f);
                e.velocity = v;
                e.startSize = size * Random.Range(0.55f, 1.25f);
                e.startLifetime = life * Random.Range(0.7f, 1.1f);
                e.rotation3D = new Vector3(Random.value * 360f, Random.value * 360f, Random.value * 360f);
                e.angularVelocity3D = Random.insideUnitSphere * (f == WarFamily.Void ? 240f : 620f);
                e.startColor = Color.white;
                ps.Emit(e, 1);
            }
        }

        /// <summary>Small lights: embers, sparks, ice dust.</summary>
        internal static void Motes(WarFamily f, Vector3 at, Vector3 dir, float speed, float spread, float size, float life, int count)
        {
            ParticleSystem ps = MoteSystem(f);
            if (ps == null) return;
            if (Calm) count = (count + 1) / 2;
            Color light = Tint(f), hot = Hot(f);
            ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                e.position = at + Random.insideUnitSphere * (size * 1.5f);
                e.velocity = (dir + Random.insideUnitSphere * spread) * (speed * Random.Range(0.4f, 1.1f));
                e.startSize = size * Random.Range(0.6f, 1.3f);
                e.startLifetime = life * Random.Range(0.6f, 1.2f);
                e.startColor = Color.Lerp(light, hot, Random.value * 0.7f);
                ps.Emit(e, 1);
            }
        }

        /// <summary>Small lights that start on a shell and are pulled to its centre: the sign of Void.</summary>
        internal static void Inward(WarFamily f, Vector3 centre, float radius, int count, float size)
        {
            ParticleSystem ps = MoteSystem(f);
            if (ps == null) return;
            Color light = Tint(f);
            ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere;
                float life = Random.Range(0.22f, 0.36f);
                e.position = centre + d * radius;
                e.velocity = d * (-radius / life);
                e.startSize = size * Random.Range(0.7f, 1.3f);
                e.startLifetime = life;
                e.startColor = light;
                ps.Emit(e, 1);
            }
        }

        /// <summary>The outline every family draws in the air: a spiked star, a zigzag ring, a square of blocks, a clean ring.</summary>
        private static Vector3[] PulseShape(WarFamily f)
        {
            int i = (int)f & 3;
            if (_pulseShape[i] != null) return _pulseShape[i];
            int n = f == WarFamily.Void ? 8 : f == WarFamily.Glass ? 36 : 32;
            Vector3[] pts = new Vector3[n];
            for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.PI * 2f / n, r = 1f;
                if (f == WarFamily.Ember) r = (k & 1) == 0 ? 1.18f : 0.74f;
                else if (f == WarFamily.Storm) r = (k & 1) == 0 ? 1.06f : 0.90f;
                else if (f == WarFamily.Void) r = (k & 1) == 0 ? 1.10f : 0.86f;
                pts[k] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }
            _pulseShape[i] = pts;
            return pts;
        }

        /// <summary>The outline of a family at a radius, in a shared scratch list (use it at once).</summary>
        internal static Vector3[] Scaled(WarFamily f, float radius)
        {
            Vector3[] shape = PulseShape(f);
            for (int k = 0; k < shape.Length; k++) _ringPts[k] = shape[k] * radius;
            return _ringPts;
        }

        /// <summary>
        /// A ring of light around a point, facing a direction, that grows from one radius to another and fades. A Void ring
        /// is best given a larger start than end: it closes instead of opening.
        /// </summary>
        internal static void Ring(WarFamily f, Vector3 at, Vector3 facing, float from, float to, float width, float life, bool hot)
        {
            if (Root == null) return;
            int i = _nextPulse;
            _nextPulse = (i + 1) % PulseCap;
            Pulse p = _pulses[i];
            if (p.Line == null)
            {
                GameObject go = new GameObject("Ring");
                go.transform.SetParent(_root, false);
                p.Line = go.AddComponent<LineRenderer>();
                p.Line.useWorldSpace = false;
                p.Line.loop = true;
                p.Line.alignment = LineAlignment.TransformZ;
                p.Line.sharedMaterial = LineMat;
                p.Line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p.Line.receiveShadows = false;
                p.Line.numCornerVertices = 0;
            }
            p.Family = f;
            p.Line.positionCount = PulseShape(f).Length;
            p.Line.transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing.sqrMagnitude < 1e-6f ? Vector3.up : facing.normalized, Mathf.Abs(facing.y) > 0.9f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0f, 0f, Random.value * 90f));
            p.Line.enabled = true;
            p.Age = 0f;
            p.Life = Mathf.Max(0.05f, life) * (Calm ? 0.7f : 1f);
            p.From = from;
            p.To = to;
            p.Width = width;
            p.Tint = hot ? Hot(f) : Tint(f);
            _pulses[i] = p;
            StepPulse(i, 0f);
        }

        private static void StepPulse(int i, float dt)
        {
            Pulse p = _pulses[i];
            p.Age += dt;
            float t = p.Age / p.Life;
            if (t >= 1f) p.Line.enabled = false;
            else
            {
                float eased = 1f - (1f - t) * (1f - t), radius = Mathf.Lerp(p.From, p.To, eased), left = 1f - t;
                p.Line.SetPositions(Scaled(p.Family, radius));
                p.Line.widthMultiplier = p.Width * left;
                Color c = new Color(p.Tint.r, p.Tint.g, p.Tint.b, left);
                p.Line.startColor = c;
                p.Line.endColor = c;
            }
            _pulses[i] = p;
        }

        private static void StepBursts(float dt)
        {
            for (int i = 0; i < PulseCap; i++)
                if (_pulses[i].Line != null && _pulses[i].Line.enabled) StepPulse(i, dt);
        }

        /// <summary>
        /// A bolt, a blade or a fist of crystal lands: pieces of the family fly off the surface, its ring opens (the Void
        /// ring closes), and a big hit lights the ground for a blink. Size 1 is the hit of one bolt.
        /// </summary>
        public static void Impact(Vector3 at, Vector3 normal, WarFamily f, float size)
        {
            if (Root == null) return;
            if (normal.sqrMagnitude < 1e-6f) normal = Vector3.up;
            normal.Normalize();
            float s = Mathf.Clamp(size, 0.2f, 4f) * (Calm ? 0.7f : 1f);
            Vector3 off = at + normal * 0.05f;
            switch (f)
            {
                case WarFamily.Ember:
                    Shards(f, off, normal, 5.5f * Mathf.Sqrt(s), 0.55f, 0.11f * s, 0.55f, 7);
                    Motes(f, off, normal + Vector3.up * 0.6f, 2.6f, 0.9f, 0.07f * s, 1.0f, 12);
                    Ring(f, off, normal, 0.15f * s, 0.95f * s, 0.10f * s, 0.26f, false);
                    break;
                case WarFamily.Storm:
                    Shards(f, off, normal, 6.5f * Mathf.Sqrt(s), 0.8f, 0.09f * s, 0.40f, 5);
                    Motes(f, off, normal, 9f, 1.0f, 0.06f * s, 0.22f, 16);
                    Ring(f, off, normal, 0.10f * s, 1.15f * s, 0.07f * s, 0.20f, true);
                    Ring(f, off, normal, 0.05f * s, 0.60f * s, 0.05f * s, 0.30f, false);
                    break;
                case WarFamily.Void:
                    Shards(f, off, normal, 3.4f * Mathf.Sqrt(s), 0.6f, 0.10f * s, 0.60f, 6);
                    Inward(f, off + normal * (0.25f * s), 1.0f * s, Calm ? 6 : 12, 0.08f * s);
                    Ring(f, off, normal, 1.25f * s, 0.10f * s, 0.12f * s, 0.24f, false);
                    break;
                default:
                    Shards(f, off, normal, 5f * Mathf.Sqrt(s), 0.9f, 0.10f * s, 0.65f, 9);
                    Motes(f, off, normal, 1.6f, 1.0f, 0.045f * s, 0.7f, 8);
                    Ring(f, off, normal, 0.10f * s, 0.90f * s, 0.035f * s, 0.30f, true);
                    break;
            }
            if (s >= 0.9f) Glint(off + normal * 0.3f, f, 3.2f * Mathf.Min(2f, s), 5f + 2f * s, 0.14f);
        }
    }

    /// <summary>Keeps a glow turned to the camera.</summary>
    public sealed class BattleFace : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
