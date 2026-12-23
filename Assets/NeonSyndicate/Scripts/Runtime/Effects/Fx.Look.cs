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

        /// <summary>Brighter than white, so sparks and tracers glow in the picture instead of being drawn as yellow paint.</summary>
        private void HeatUp()
        {
            if (!LookMats.On) return;
            _sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Additive("Look spark", new Color(4.2f, 2.9f, 1.6f, 1f), Tex.SoftDot());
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
