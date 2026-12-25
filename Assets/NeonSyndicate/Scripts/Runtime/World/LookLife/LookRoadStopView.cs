using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One built stop: its props in one mesh, its lamps, its people and the little things that happen there.</summary>
    public sealed partial class LookRoadStopView
    {
        public readonly LookRoadStop Stop;
        public bool Gone { get; private set; }
        private readonly LookRoadLife _owner;
        private readonly List<LookActor> _people = new List<LookActor>();
        private readonly List<Light> _lamps = new List<Light>();
        private readonly List<float> _power = new List<float>();
        private readonly System.Random _random;
        private Transform _root;
        private Vector3 _at;
        private float _night = -1f, _sparkNext, _steamNext, _lampNext;
        private Vector3 _sparkAt, _steamAt;
        private bool _sparks, _steam;

        public LookRoadStopView(LookRoadStop stop, LookRoadLife owner)
        {
            Stop = stop;
            _owner = owner;
            _random = new System.Random(stop.Seed + (Game.Atmo != null ? Game.Atmo.Day * 131 : 0));
        }

        /// <summary>Looks for really free ground at the planned place, or a little further along the road.</summary>
        public bool FindGround()
        {
            int[] tries = { 0, 8, -8, 16, -16, 26, -26 };
            foreach (int shift in tries)
            {
                Vector3 p = Stop.Position + Stop.Along * shift, g;
                if (!LookPeople.Ground(p, Stop.Position.y + 24f, out g) || Mathf.Abs(g.y - Stop.Position.y) > 1.2f) continue;
                bool level = true;
                for (int i = 0; i < 6 && level; i++)
                {
                    Vector3 e;
                    Vector3 q = p + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 5.5f;
                    level = LookPeople.Ground(q, Stop.Position.y + 24f, out e) && Mathf.Abs(e.y - g.y) < 0.45f;
                }
                if (!level) continue;
                if (Physics.CheckBox(g + Vector3.up * 1.7f, new Vector3(5.5f, 1.2f, 4.5f), Quaternion.Euler(0f, Stop.Yaw, 0f), Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                _at = g;
                return true;
            }
            return false;
        }

        /// <summary>Builds the stop in small steps, one per frame.</summary>
        public IEnumerator<int> Build()
        {
            GameObject go = new GameObject("Road stop " + Stop.Index + " " + Stop.Kind);
            _root = go.transform;
            _root.SetPositionAndRotation(_at, Quaternion.Euler(0f, Stop.Yaw, 0f));
            yield return 0;
            IEnumerator<int> rest;
            switch (Stop.Kind)
            {
                case LookRoadKind.FoodStand: rest = Food(); break;
                case LookRoadKind.Breakdown: rest = Breakdown(); break;
                case LookRoadKind.Travellers: rest = Travellers(); break;
                case LookRoadKind.Pilgrims: rest = Pilgrims(); break;
                case LookRoadKind.Signs: rest = Signs(); break;
                default: rest = Salvage(); break;
            }
            while (!Gone && rest.MoveNext()) yield return 0;
        }

        public void Remove()
        {
            if (Gone) return;
            Gone = true;
            for (int i = 0; i < _people.Count; i++) LookPeople.Remove(_people[i]);
            _people.Clear();
            if (_beast != null) Object.Destroy(_beast.gameObject);
            if (_root != null) Object.Destroy(_root.gameObject);
        }

        public void Tick(float dt, Vector3 player)
        {
            if (Gone || _root == null) return;
            float d = MathUtil.FlatDistance(player, _root.position);
            if (Time.time > _lampNext)
            {
                _lampNext = Time.time + 0.5f;
                float night = Game.Atmo != null ? Mathf.Clamp01(Game.Atmo.NightFactor * 1.4f + 0.12f) : 1f;
                if (Mathf.Abs(night - _night) > 0.02f)
                {
                    _night = night;
                    for (int i = 0; i < _lamps.Count; i++) if (_lamps[i] != null) _lamps[i].intensity = _power[i] * night;
                }
            }
            if (Game.Fx != null && d < 60f)
            {
                bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
                if (_sparks && Time.time > _sparkNext)
                {
                    _sparkNext = Time.time + Random.Range(0.5f, calm ? 6f : 2.6f);
                    Vector3 at = _root.TransformPoint(_sparkAt);
                    Game.Fx.Sparks(at, Vector3.up * 2.2f + Random.insideUnitSphere * 1.4f, calm ? 5 : 14);
                    if (d < 30f && Game.Audio != null) Game.Audio.PlayAt(SfxId.Ricochet, at, 0.10f, Random.Range(1.5f, 2.1f));
                }
                if (_steam && Time.time > _steamNext)
                {
                    _steamNext = Time.time + (calm ? 0.8f : 0.3f);
                    Game.Fx.Smoke(_root.TransformPoint(_steamAt), new Vector3(Random.Range(-0.1f, 0.1f), 0.75f, Random.Range(-0.1f, 0.1f)), 0.34f, _steamDark);
                }
            }
            if (_tick != null) _tick(dt, player, d);
        }

        private float _steamDark = 0.02f;
        private System.Action<float, Vector3, float> _tick;

        // ------------------------------------------------------------------ helpers of all kinds

        private Vector3 World(float x, float y, float z) { return _root.TransformPoint(new Vector3(x, y, z)); }

        private void Lamp(Vector3 local, Color c, float range, float power)
        {
            Light l = LookLifeProps.Lamp(_root, local, c, range, power);
            _lamps.Add(l);
            _power.Add(power);
            _night = -1f;
        }

        private static readonly Color Warm = new Color(1f, 0.66f, 0.34f);

        private LookActor Person(LookJob job, Vector3 local, float yaw, string who, string[] lines, LookTool tool = LookTool.None, bool elder = false, float seat = 0.45f)
        {
            Vector3 at = _root.TransformPoint(local), g;
            if (LookPeople.Ground(at, _at.y + 2.2f, out g) && Mathf.Abs(g.y - _at.y) < 0.5f) at = g;
            else at.y = _at.y;
            Appearance look = elder ? Appearance.Elder(_random) : BodyFactory.CivilianLook(_random);
            LookActor a = LookPeople.Spawn(job, at, _root.eulerAngles.y + yaw, look, who, lines, tool, seat);
            if (a != null) _people.Add(a);
            return a;
        }

        /// <summary>A painted board with words that face the road.</summary>
        private void Board(Vector3 local, float yaw, float width, string words, float size, Color c)
        {
            Font font = Mats.UIFont;
            if (font == null) return;
            GameObject go = new GameObject("Words");
            go.transform.SetParent(_root, false);
            go.transform.localPosition = local + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.035f;
            go.transform.localRotation = Quaternion.Euler(0f, yaw + 180f, 0f);
            TextMesh t = go.AddComponent<TextMesh>();
            t.font = font;
            t.text = words;
            t.fontSize = 64;
            t.characterSize = size;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = c;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = LookMats.Text(font);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LookMats.Fit(t, width);
            // Brass letters on dark wood; the arms of a signpost are lower than the board of a stall.
            LookPlate.Dress(t, width, width > 1.5f ? 0.38f : 0.56f, PlateKind.Scroll);
        }

        /// <summary>A small steady fire of the look's own flames.</summary>
        public static ParticleSystem Flame(Transform root, Vector3 at, float size, Color tint)
        {
            GameObject go = new GameObject("Flame");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * size, 1.3f * size);
            m.startSize = new ParticleSystem.MinMaxCurve(0.42f * size, 0.85f * size);
            m.startRotation = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            m.maxParticles = 24;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = 15f;
            ParticleSystem.ShapeModule s = ps.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 9f;
            s.radius = 0.16f * size;
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LookMats.Burn(ps, true, tint, 0.45f);
            ps.Play();
            return ps;
        }

        /// <summary>Hands out the small thing of the day once; a full belt gives nothing away and can be tried again.</summary>
        private bool GiveTonic(LookActor who, string line)
        {
            if (_owner.GaveToday(Stop) || Game.Player == null || Game.Player.Combat == null) return false;
            PlayerCombat c = Game.Player.Combat;
            if (c.Tonics >= c.MaxTonics) { who.Say("Your tonic belt is full. Come back when you need one.", 3.5f); return true; }
            c.Tonics++;
            _owner.Gave(Stop);
            who.Say(line, 4f);
            if (Game.Hud != null) Game.Hud.Notify("You got a tonic.", 2.5f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.ItemPickup, 0.6f, 1f);
            return true;
        }

        private bool GiveHint(LookActor who)
        {
            if (_owner.GaveToday(Stop)) return false;
            string hint = LookRoadLife.Hint(_root.position);
            if (hint == null) return false;
            _owner.Gave(Stop);
            who.Say(hint, 6f);
            return true;
        }
    }
}
