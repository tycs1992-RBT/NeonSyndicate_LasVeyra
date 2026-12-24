using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The fire of the Kiln. A fire here has a shape: the hearth burns as two tufts of flame grown as ember crystal that
    /// turn against each other and rise with the bellows, over a bed of coals, with small sparks; the shrine's light is
    /// a thin sheaf of the same crystal that hangs point down over the pedestal and turns slowly. Six real lights at most
    /// (the hearth alone with shadows); they go down as the eye opens at night. No soft ball of light anywhere.
    /// </summary>
    public sealed partial class PlaceKilnRig
    {
        // The light of the rooms is the light of fire on stone, paler than the fire itself, so the stone keeps its own colour.
        // The rooms were one flat orange: half the light, and paler, so that stone, iron and lava each keep their colour.
        private const float RoomShare = 0.5f;
        private static readonly Color Lamp = new Color(1f, 0.70f, 0.47f), LampGold = new Color(1f, 0.80f, 0.50f);
        private static readonly Vector3 TuftA = new Vector3(1.7f, 1.75f, 1.7f), TuftB = new Vector3(1.15f, 2.3f, 1.15f), SheafSize = new Vector3(0.5f, 1.5f, 0.5f);
        private const float EyeShareOfLights = 0.85f;

        private Light[] _lights = new Light[0];
        private float[] _lightBase = new float[0];
        private Transform _tuftA, _tuftB, _sheaf;
        private ParticleSystem _sparks, _hearthSparks, _smoke;

        /// <summary>The lights (six at most, the hearth alone with shadows). The first hangs in the crack outside and is the colour of the fire.</summary>
        private void MakeLights()
        {
            float[] d = PlaceKilnPlan.LightData;
            int count = d.Length / 6;
            bool low = Settings.Graphics == GraphicsPreset.Low;
            List<Light> lights = new List<Light>();
            List<float> strength = new List<float>();
            for (int i = 0; i < count; i++)
            {
                int k = i * 6;
                bool shadow = d[k + 5] > 0.5f;
                // On the lowest setting only the crack, the breach and the hearth keep their light.
                if (low && i != 0 && i != 3 && !shadow) continue;
                Light l = HearthLook.Lamp(transform, new Vector3(d[k], d[k + 1], d[k + 2]), i == 0 ? Ember : Lamp, d[k + 3], d[k + 4]);
                if (l == null) continue;
                l.name = i == 0 ? "Kiln fire in the crack" : "Kiln fire " + i;
                if (shadow && !low) l.shadows = LightShadows.Soft;
                lights.Add(l);
                strength.Add(d[k + 4] * RoomShare);
            }
            _lights = lights.ToArray();
            _lightBase = strength.ToArray();
        }

        /// <summary>The flame of the hearth (two tufts) and the sheaf of the shrine, all of one kit part.</summary>
        private void MakeFlames()
        {
            LookPart part = LookKit.Get("place_kiln_fire");
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null || _flame == null)
            {
                if (!_warned) Log.Warn("Cinderthroat Kiln: the kit part place_kiln_fire is missing; the hearth keeps its coals and its light only.");
                _warned = true;
                return;
            }
            _tuftA = Tuft(part.Levels[0], "Kiln flame", PlaceKilnPlan.FireAt, TuftA, Quaternion.identity);
            _tuftB = Tuft(part.Levels[0], "Kiln flame inner", PlaceKilnPlan.FireAt, TuftB, Quaternion.Euler(0f, 120f, 0f));
            _sheaf = Tuft(part.Levels[0], "Kiln shrine sheaf", PlaceKilnPlan.SheafAt, SheafSize, Quaternion.Euler(180f, 40f, 0f));
        }

        private Transform Tuft(Mesh mesh, string name, Vector3 at, Vector3 size, Quaternion turn)
        {
            GameObject go = Shapes.MeshObject(name, mesh, new[] { _flame }, transform, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>
        /// Sparks over the mouth: small, sharp and drawn out along their flight, never a ball. The far shape draws them a
        /// little bigger (under half a metre) so they still count at 600 m.
        /// </summary>
        private ParticleSystem Sparks(bool far)
        {
            ParticleSystem ps = Particles("Kiln sparks", PlaceKilnPlan.SparksAt, _spark);
            if (ps == null) return null;
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(9f, 14f);
            m.startSize = far ? new ParticleSystem.MinMaxCurve(0.25f, 0.45f) : new ParticleSystem.MinMaxCurve(0.07f, 0.2f);
            m.maxParticles = 160;
            m.prewarm = true;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = far ? 10f : 16f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 5f;
            s.radius = 1.6f;
            ParticleSystem.NoiseModule n = ps.noise;
            n.enabled = true;
            n.strength = 1.4f;
            n.frequency = 0.12f;
            Fade(ps, 0.06f, 0.7f);
            Stretch(ps, 3.5f);
            ps.Play();
            return ps;
        }

        /// <summary>Sparks that rise out of the hearth through the middle of its grate.</summary>
        private ParticleSystem HearthSparks()
        {
            ParticleSystem ps = Particles("Kiln hearth sparks", PlaceKilnPlan.FireAt + new Vector3(0f, 1.2f, 0f), _spark);
            if (ps == null) return null;
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            m.maxParticles = 48;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 14f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 14f;
            s.radius = 0.9f;
            ParticleSystem.NoiseModule n = ps.noise;
            n.enabled = true;
            n.strength = 0.6f;
            n.frequency = 0.5f;
            Fade(ps, 0.1f, 0.6f);
            Stretch(ps, 3f);
            ps.Play();
            return ps;
        }

        /// <summary>
        /// The slow column of smoke over the mouth: a few big cards of the look's own lit smoke (smoke alone may be soft),
        /// leaning with the wind. Without the look's flame shader there is no smoke rather than a wrong one.
        /// </summary>
        private ParticleSystem Smoke(bool far)
        {
            if (!LookMats.On) return null;
            ParticleSystem ps = Particles("Kiln smoke", PlaceKilnPlan.SmokeAt, null);
            if (ps == null) return null;
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(22f, 28f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3f);
            m.startSize = far ? new ParticleSystem.MinMaxCurve(9f, 13f) : new ParticleSystem.MinMaxCurve(7f, 11f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.maxParticles = 16;
            m.prewarm = true;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 0.55f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 4f;
            s.radius = 2f;
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0.5f);
            v.y = new ParticleSystem.MinMaxCurve(0f);
            v.z = new ParticleSystem.MinMaxCurve(0.15f);
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.7f)));
            Fade(ps, 0.1f, 0.6f);
            LookMats.Burn(ps, false, new Color(0.26f, 0.22f, 0.21f, 0.8f), 1.2f);
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            if (r.sharedMaterial == null)
            {
                Destroy(ps.gameObject);
                return null;
            }
            ps.Play();
            return ps;
        }

        private ParticleSystem Particles(string name, Vector3 at, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.startColor = Color.white;
            m.gravityModifier = 0f;
            m.loop = true;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.sharedMaterial = mat;
            return ps;
        }

        private static void Fade(ParticleSystem ps, float inBy, float holdTo)
        {
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inBy), new GradientAlphaKey(0.8f, holdTo), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        private static void Stretch(ParticleSystem ps, float length)
        {
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = length;
            r.velocityScale = 0.02f;
        }

        /// <summary>Ember or gold in the lights; done, the sparks end and the smoke thins.</summary>
        private void ApplyFire(bool atOnce)
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                bool crack = _lights[i].name == "Kiln fire in the crack";
                _lights[i].color = crack ? (_done ? Gold : Ember) : (_done ? LampGold : Lamp);
            }
            Quiet(_sparks, atOnce);
            Quiet(_hearthSparks, atOnce);
            if (_smoke != null)
            {
                ParticleSystem.EmissionModule e = _smoke.emission;
                e.rateOverTime = _done ? 0.25f : 0.55f;
            }
        }

        private void Quiet(ParticleSystem ps, bool atOnce)
        {
            if (ps == null) return;
            if (_done) ps.Stop(true, atOnce ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
            else if (!ps.isPlaying) ps.Play();
        }

        /// <summary>
        /// Each frame while he is near: the flames turn and rise with the bellows, the lights flicker and go down as the
        /// eye opens at night (the picture is then lifted up to 3.5 times), the painted light breathes with the throat.
        /// </summary>
        private void Burn(float press)
        {
            float calm = _done ? 0.3f : 1f;
            if (_tuftA != null)
            {
                _tuftA.localRotation = Quaternion.Euler(0f, _clock * 14f * calm, 0f);
                _tuftA.localScale = new Vector3(TuftA.x, TuftA.y * (1f + calm * (0.06f * Mathf.Sin(_clock * 2.1f) + 0.35f * press)), TuftA.z);
            }
            if (_tuftB != null)
            {
                _tuftB.localRotation = Quaternion.Euler(0f, 120f - _clock * 9f * calm, 0f);
                _tuftB.localScale = new Vector3(TuftB.x, TuftB.y * (1f + calm * (0.08f * Mathf.Sin(_clock * 1.7f + 1f) + 0.5f * press)), TuftB.z);
            }
            if (_sheaf != null) _sheaf.localRotation = Quaternion.Euler(180f, 40f + _clock * 6f, 0f);
            float eye = Mathf.Pow(Mathf.Max(1f, Shader.GetGlobalFloat("_LookEye")), -EyeShareOfLights);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                float k = _done ? 0.85f : 0.84f + 0.16f * Mathf.PerlinNoise(_clock * 2.3f, i * 7.13f);
                if (!_done && _lights[i].shadows != LightShadows.None) k *= 1f + 0.5f * press;
                _lights[i].intensity = _lightBase[i] * k * eye;
            }
            if (_wash != null)
            {
                float w = WashStrength * (0.93f + calm * (0.07f * Mathf.Sin(_clock * 0.9f) + 0.2f * press));
                _wash.SetColor("_BaseColor", new Color(w, w, w, 1f));
            }
        }
    }
}
