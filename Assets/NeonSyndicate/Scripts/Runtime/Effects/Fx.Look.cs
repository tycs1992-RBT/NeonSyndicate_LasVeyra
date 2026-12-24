using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp effects: hot sparks and tracers, a muzzle flash with flying powder, and flashes that light what is
    /// around them. Same pools and the same frame as before, so hit timing and damage are untouched.
    /// </summary>
    public sealed partial class Fx
    {
        private float _glintAt;
        private int _glints;
        private bool _stones, _thinSparks;

        /// <summary>Brighter than white, so sparks and tracers glow in the picture instead of being drawn as yellow paint.</summary>
        private void HeatUp()
        {
            if (!LookMats.On) return;
            _sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = SparkMat();
            // Thin streaks: a wide spark reads as a paper oval.
            _sparks.GetComponent<ParticleSystemRenderer>().lengthScale = 2.6f;
            _thinSparks = true;
            BreakStones();
            LookMats.Burn(_fire, true, Color.white, 0.55f);
            LookMats.Burn(_smoke, false, new Color(0.62f, 0.62f, 0.64f, 0.85f), 0.8f);
            LookMats.Burn(_dust, false, new Color(1f, 1f, 1f, 0.8f), 0.6f);
            Material tracer = Mats.Additive("Look tracer", new Color(3.4f, 2.3f, 1.1f, 1f), null);
            foreach (LineRenderer lr in _tracers)
            {
                lr.sharedMaterial = tracer;
                lr.widthMultiplier = 0.024f;
                lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.6f));
            }
            Material star = Mats.Additive("Look muzzle", new Color(1.9f, 1.0f, 0.36f, 1f), Tex.SoftDot());
            foreach (GameObject m in _muzzles)
            {
                m.GetComponent<MeshRenderer>().sharedMaterial = star;
                Light l = m.GetComponent<Light>();
                l.range = 9f;
                l.intensity = 1.1f;
                l.color = new Color(1f, 0.70f, 0.38f);
            }
        }

        /// <summary>The light of sparks. It goes down as the eye opens: at night a few sparks from a brass plate burned the picture white.</summary>
        private static Material SparkMat()
        {
            Material m = BattleFx.LightMat("Look spark", new Color(3.0f, 2.4f, 1.8f, 1f), Tex.SoftDot());
            if (m != null && m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", 1f);
            return m;
        }

        /// <summary>A light flash lights what is around it, it never bleaches it: strong ones are brought down.</summary>
        private static float SoftFlash(float intensity)
        {
            return intensity <= 1f ? intensity : 1f + (intensity - 1f) * 0.3f;
        }

        /// <summary>Broken pieces are small tumbling stones that bounce, instead of flat dark squares.</summary>
        private void BreakStones()
        {
            ParticleSystemRenderer r = _debris.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.SetMeshes(new[] { StoneChip(3), StoneChip(11), StoneChip(29) });
            r.sharedMaterial = Mats.Solid(new Color(0.33f, 0.31f, 0.29f), 0.12f);
            r.alignment = ParticleSystemRenderSpace.World;
            r.receiveShadows = true;
            ParticleSystem.MainModule m = _debris.main;
            m.startRotation3D = true;
            // Their size stays; they are simply gone at the end, like stones that rolled away.
            ParticleSystem.SizeOverLifetimeModule size = _debris.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.8f, 0.9f), new Keyframe(1f, 0f)));
            ParticleSystem.CollisionModule c = _debris.collision;
            c.enabled = true;
            c.type = ParticleSystemCollisionType.World;
            c.mode = ParticleSystemCollisionMode.Collision3D;
            c.collidesWith = 1 << Layers.World;
            c.quality = ParticleSystemCollisionQuality.Medium;
            c.bounce = 0.32f;
            c.dampen = 0.38f;
            c.lifetimeLoss = 0.05f;
            c.radiusScale = 0.35f;
            _stones = true;
        }

        private static void Tumble(ref ParticleSystem.EmitParams p)
        {
            p.rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
            p.angularVelocity3D = Random.insideUnitSphere * 520f;
        }

        /// <summary>A small broken stone: a block with its corners knocked about, every face with its own hard edge.</summary>
        private static Mesh StoneChip(int seed)
        {
            System.Random rnd = new System.Random(seed);
            Vector3[] corner = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3 at = new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.36f : 0.36f, (i & 4) == 0 ? -0.42f : 0.42f);
                float pull = 0.55f + (float)rnd.NextDouble() * 0.45f;
                corner[i] = new Vector3(at.x * pull, at.y * (0.5f + (float)rnd.NextDouble() * 0.5f), at.z * pull);
            }
            int[] quads = { 0, 2, 3, 1, 4, 5, 7, 6, 0, 1, 5, 4, 2, 6, 7, 3, 0, 4, 6, 2, 1, 3, 7, 5 };
            List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            List<int> faces = new List<int>();
            for (int q = 0; q < quads.Length; q += 4)
                for (int half = 0; half < 2; half++)
                {
                    Vector3 a = corner[quads[q]], b = corner[quads[q + 1 + half]], c = corner[quads[q + 2 + half]];
                    Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                    if (Vector3.Dot(n, a + b + c) < 0f)
                    {
                        n = -n;
                        Vector3 swap = b;
                        b = c;
                        c = swap;
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        faces.Add(points.Count);
                        points.Add(k == 0 ? a : k == 1 ? b : c);
                        normals.Add(n);
                    }
                }
            Mesh mesh = new Mesh { name = "Stone chip " + seed, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, points.ConvertAll(v => new Vector2(v.x + v.y, v.z + v.y)));
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Burning powder and a lick of flame out of the barrel.</summary>
        private void MuzzleLook(Vector3 pos, Vector3 dir, float size)
        {
            if (!LookMats.On) return;
            Emit(_fire, pos + dir * (0.10f * size), dir * 5f, 0.30f * size, 0.07f, new Color(1f, 0.58f, 0.24f, 0.9f), 1, 0.4f);
            Emit(_sparks, pos + dir * 0.08f, dir * 11f, 0.020f, 0.14f, new Color(1f, 0.72f, 0.36f), 4, 2.6f);
        }

        /// <summary>A short glint of light where a round strikes something hard, only near the camera and a few at a time.</summary>
        private void ImpactLook(Vector3 point, Vector3 normal, ImpactSurface surface)
        {
            if (!LookMats.On || surface == ImpactSurface.Flesh || surface == ImpactSurface.Water || surface == ImpactSurface.Dirt || surface == ImpactSurface.Wood) return;
            float now = Time.unscaledTime;
            if (now > _glintAt)
            {
                _glintAt = now + 0.1f;
                _glints = 0;
            }
            if (_glints >= 3 || Game.Cam == null || Game.Cam.Cam == null || (Game.Cam.Cam.transform.position - point).sqrMagnitude > 900f) return;
            _glints++;
            bool cold = surface == ImpactSurface.Glass || surface == ImpactSurface.Crystal || surface == ImpactSurface.Shadow;
            Flash(point + normal * 0.14f, cold ? new Color(0.62f, 0.78f, 1f) : new Color(1f, 0.66f, 0.32f), 1.1f, 4.5f, 0.09f);
        }

        /// <summary>Embers that rain down and a ring of dust rolling away from the blast.</summary>
        private void ExplosionLook(Vector3 pos, float radius)
        {
            if (!LookMats.On) return;
            float s = Mathf.Clamp(radius * 0.4f, 0.8f, 4f);
            Emit(_sparks, pos + Vector3.up * 0.4f, Vector3.up * 5f, 0.045f, 2.2f, new Color(1f, 0.46f, 0.14f), 30, radius * 1.3f);
            // Smoke stands above and around the fire, so the fire is seen first and the smoke stays after it.
            Emit(_smoke, pos + Vector3.up * (radius * 0.40f), Vector3.up * 1.5f, s * 1.6f, 3.6f, new Color(0.42f, 0.38f, 0.36f, 0.75f), 9, radius * 0.40f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * (Mathf.PI * 2f / 14f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(_dust, pos + d * 0.5f + Vector3.up * 0.25f, d * (radius * 1.7f) + Vector3.up * 0.5f, s, 1.5f, new Color(0.56f, 0.51f, 0.44f, 0.30f), 1, 0.5f);
            }
        }
    }
}
