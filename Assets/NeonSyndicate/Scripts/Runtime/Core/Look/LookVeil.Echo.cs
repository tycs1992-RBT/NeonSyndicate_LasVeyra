using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The people of the richer Veil who are not there: pale echoes that replay a short moment, and whispered lines.</summary>
    public sealed partial class LookVeil
    {
        private LookVeilEcho _echo;
        private float _echoAt, _whisperAt, _whisperStart;
        private int _whisper = -1, _heard, _whisperCount, _lastEcho = -1;
        private Vector2 _whisperPlace;

        /// <summary>Builds one body of the echo ahead of time (0 or 1).</summary>
        private void MakeEcho(int body)
        {
            if (_echo == null)
            {
                GameObject go = new GameObject("Veil echo");
                go.transform.SetParent(_root, false);
                _echo = go.AddComponent<LookVeilEcho>();
                _echo.Init(Light("Look veil echo", 1f, new Color(0.72f, 0.80f, 1.15f, 1f), new Color(1.1f, 0.45f, 1.5f)));
            }
            _echo.Prepare(body, _random);
        }

        private void TickEchoes(Vector3 player, float blend, float dt)
        {
            if (_echo == null) return;
            _echo.Tick(player, blend, dt);
            if (_echo.Busy || Time.time < _echoAt || !Game.Inner.IsInner) return;
            _echoAt = Time.time + 1.5f;
            Vector3 at;
            if (!EchoPlace(player, out at)) return;
            int kind = _random.Next(5);
            if (kind == _lastEcho) kind = (kind + 1 + _random.Next(4)) % 5;
            _lastEcho = kind;
            _echo.Begin((LookVeilRules.EchoKind)kind, at, player, _amount.Echoes, _random);
            _echoAt = Time.time + LookVeilRules.EchoLife((LookVeilRules.EchoKind)kind) + 5f + (float)_random.NextDouble() * 9f;
        }

        /// <summary>A free, flat place 12 to 24 metres away that the player can see.</summary>
        private bool EchoPlace(Vector3 player, out Vector3 at)
        {
            at = player;
            Camera cam = Camera.main;
            if (cam == null) return false;
            for (int i = 0; i < 6; i++)
            {
                float yaw = cam.transform.eulerAngles.y + ((float)_random.NextDouble() * 2f - 1f) * 34f, d = 12f + (float)_random.NextDouble() * 12f;
                Vector3 p = player + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * d, g;
                if (!LookPeople.Ground(p, player.y + 2.6f, out g) || Mathf.Abs(g.y - player.y) > 1.8f) continue;
                if (Physics.CheckCapsule(g + Vector3.up * 0.85f, g + Vector3.up * 1.5f, 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(cam.transform.position, g + Vector3.up * 1.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                at = g;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ whispers

        private void TickWhispers(float blend, float dt)
        {
            if (_whisper >= 0)
            {
                if (Time.time - _whisperStart > LookVeilRules.WhisperSeconds) _whisper = -1;
                return;
            }
            if (Time.time < _whisperAt || blend < 0.95f || !Game.Inner.IsInner) return;
            // Never over a scene or a talk.
            if (GInput.GameplayBlocked || (Game.Hud != null && Game.Hud.Hidden)) { _whisperAt = Time.time + 3f; return; }
            _whisper = LookVeilRules.NextWhisper(_heard, (float)_random.NextDouble());
            _heard |= 1 << _whisper;
            _whisperStart = Time.time;
            _whisperCount++;
            _whisperAt = Time.time + LookVeilRules.WhisperSeconds + LookVeilRules.WhisperWait(_whisperCount, (float)_random.NextDouble());
            _whisperPlace = new Vector2((_whisperCount % 2 == 0 ? 1f : -1f) * (0.10f + 0.06f * (float)_random.NextDouble()), 0.27f + 0.05f * (float)_random.NextDouble());
            LookVeilSounds.Whisper(transform, _whisperPlace.x * 4f);
        }

        private void DrawWhisper(float w, float h)
        {
            if (_whisper < 0 || !_shown) return;
            float age = Time.time - _whisperStart, a = LookVeilRules.WhisperAlpha(age);
            if (a <= 0.01f) return;
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            float sway = calm ? 0f : Mathf.Sin(age * 0.9f) * 6f;
            Rect r = new Rect(w * (0.5f + _whisperPlace.x) - 420f + sway, h * _whisperPlace.y - age * 3f, 840f, 44f);
            string line = LookVeilRules.Whispers[_whisper];
            // A faint second voice a little beside the first.
            if (!calm) UIKit.Text(new Rect(r.x + 5f, r.y + 3f, r.width, r.height), line, 27, new Color(0.95f, 0.35f, 0.95f, a * 0.22f), TextAnchor.MiddleCenter, FontStyle.Italic, false);
            UIKit.Text(r, line, 27, new Color(0.88f, 0.84f, 1f, a * 0.86f), TextAnchor.MiddleCenter, FontStyle.Italic);
        }
    }

    /// <summary>
    /// One echo: one or two bodies made of pale light that walk, talk, dance, rest or wave for some seconds and come apart. They
    /// are pictures only: no collision, no health, nobody can target them. The bodies are built once and used again.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class LookVeilEcho : MonoBehaviour
    {
        private sealed class Body
        {
            public GameObject Go;
            public HumanoidRig Rig;
            public HumanoidAnimator Anim;
            public LookJob Job;
            public Vector3 At;
            public float Yaw, Speed;
            public int Seed;
        }

        private static readonly int IdFade = Shader.PropertyToID("_Fade"), IdFrom = Shader.PropertyToID("_From");
        private readonly Body[] _bodies = new Body[2];
        private Material _mat;
        private LookVeilRules.EchoKind _kind;
        private float _age, _life, _hurt = -1f;
        private int _count;
        private bool _waved;

        public bool Busy { get; private set; }

        public void Init(Material mat)
        {
            _mat = mat;
            _mat.SetFloat("_Cull", 2f);
            _mat.SetFloat("_ZWrite", 1f);
        }

        private void OnDestroy() { if (_mat != null) Destroy(_mat); }

        /// <summary>Builds a body before it is needed.</summary>
        public void Prepare(int body, System.Random random)
        {
            if (body < 0 || body >= _bodies.Length || _bodies[body] != null) return;
            _bodies[body] = Make(random);
            _bodies[body].Go.SetActive(false);
        }

        /// <summary>Starts a moment at a place; most is how many bodies may be used.</summary>
        public void Begin(LookVeilRules.EchoKind kind, Vector3 at, Vector3 player, int most, System.Random random)
        {
            _kind = kind;
            _age = 0f;
            _life = LookVeilRules.EchoLife(kind);
            _hurt = -1f;
            _waved = false;
            bool pair = most > 1 && (kind == LookVeilRules.EchoKind.Talk || kind == LookVeilRules.EchoKind.Dance || kind == LookVeilRules.EchoKind.Rest);
            _count = pair ? 2 : 1;
            float yaw = (float)random.NextDouble() * 360f, toPlayer = MathUtil.YawOf(MathUtil.Flat(player - at));
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < _count; i++)
            {
                Body b = _bodies[i] ?? (_bodies[i] = Make(random));
                b.Seed = random.Next(1 << 20);
                b.Speed = 0f;
                float s = i == 0 ? -1f : 1f;
                switch (kind)
                {
                    case LookVeilRules.EchoKind.Walk:
                        b.Job = LookJob.Walk;
                        b.Yaw = toPlayer + (random.Next(2) == 0 ? 78f : -78f);
                        b.At = at - Quaternion.Euler(0f, b.Yaw, 0f) * Vector3.forward * 3.4f;
                        b.Speed = 1.25f;
                        break;
                    case LookVeilRules.EchoKind.Call:
                        b.Job = LookJob.Stand;
                        b.At = at;
                        b.Yaw = toPlayer;
                        break;
                    default:
                        b.Job = kind == LookVeilRules.EchoKind.Talk ? LookJob.Talk : kind == LookVeilRules.EchoKind.Dance ? LookJob.Dance : LookJob.SitGround;
                        b.At = pair ? at + q * new Vector3(0f, 0f, s * 0.62f) : at;
                        b.Yaw = pair ? yaw + (i == 0 ? 0f : 180f) + (kind == LookVeilRules.EchoKind.Rest ? s * 60f : 0f) : toPlayer + 40f;
                        break;
                }
                b.Go.transform.SetPositionAndRotation(b.At, Quaternion.Euler(0f, b.Yaw, 0f));
                b.Anim.Velocity = Vector3.zero;
                b.Anim.ResetFeet();
                b.Go.SetActive(true);
            }
            _mat.SetVector(IdFrom, new Vector4(0f, at.y, 0f, 0f));
            _mat.SetFloat(IdFade, 0f);
            Busy = true;
        }

        public void Stop()
        {
            Busy = false;
            for (int i = 0; i < _bodies.Length; i++) if (_bodies[i] != null) _bodies[i].Go.SetActive(false);
        }

        private Body Make(System.Random random)
        {
            GameObject go = new GameObject("Echo body");
            go.transform.SetParent(transform, false);
            Body b = new Body { Go = go };
            b.Rig = HumanoidRig.Build(go, BodyFactory.CivilianLook(random), BodyFactory.AmbientDetail);
            b.Rig.Body.sharedMaterial = _mat;
            b.Rig.Body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.Rig.Body.receiveShadows = false;
            b.Rig.Body.skinnedMotionVectors = false;
            b.Anim = go.AddComponent<HumanoidAnimator>();
            b.Anim.Rig = b.Rig;
            b.Anim.AlwaysAnimate = true;
            return b;
        }

        public void Tick(Vector3 player, float blend, float dt)
        {
            if (!Busy) return;
            _age += dt;
            float near = float.MaxValue;
            for (int i = 0; i < _count; i++)
            {
                Body b = _bodies[i];
                near = Mathf.Min(near, MathUtil.FlatDistance(b.Go.transform.position, player));
                // The walker slows down and stops before he is gone.
                float speed = b.Speed * Mathf.Clamp01((_life - 2.6f - _age) / 0.7f);
                Vector3 v = Quaternion.Euler(0f, b.Yaw, 0f) * Vector3.forward * speed;
                Vector3 p = b.Go.transform.position + v * dt, g;
                if (speed > 0.01f && LookPeople.Ground(p, p.y + 1.2f, out g)) p.y = Mathf.Lerp(p.y, g.y, 0.3f);
                b.Go.transform.position = p;
                b.Anim.Velocity = v;
            }
            if (!_waved && (_kind == LookVeilRules.EchoKind.Call && _age > 1.6f || _kind == LookVeilRules.EchoKind.Walk && _age > _life - 2.5f))
            {
                _waved = true;
                _bodies[0].Anim.Greet();
            }
            if (_hurt < 0f && near < LookVeilRules.EchoClose)
            {
                _hurt = 0f;
                if (Game.Audio != null) Game.Audio.PlayAt(SfxId.CrystalChime, _bodies[0].Go.transform.position + Vector3.up, 0.16f, 0.55f, 26f);
            }
            if (_hurt >= 0f) _hurt += dt;
            _mat.SetFloat(IdFade, LookVeilRules.EchoFade(_age, _life, _hurt) * blend);
            if (_age >= _life || _hurt > 0.95f) Stop();
        }

        private void LateUpdate()
        {
            if (!Busy || GameTime.Paused) return;
            for (int i = 0; i < _count; i++)
            {
                Body b = _bodies[i];
                if (b.Job == LookJob.Stand || b.Job == LookJob.Walk || b.Rig == null || b.Rig.Bones == null) continue;
                LookActor.Apply(b.Rig, LookActorPose.Solve(b.Job, Time.time, 0f, b.Seed), 1f, b.Anim.Greeting);
            }
        }
    }
}
