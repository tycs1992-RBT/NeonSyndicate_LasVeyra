using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Footsteps on foot: every step lands when the foot does (it follows the walk of the body, not a distance), sounds like
    /// the ground under it and like the weight on it. Malik, people nearby, armoured enemies and the companion's claws.
    /// The old single step and landing sounds come through here as well (AudioManager asks Take first). LookStepRules has
    /// the rules and the recipes; the clips are made on a worker thread and handed over a few per frame.
    /// </summary>
    public sealed class StepSounds : MonoBehaviour
    {
        private const float CrowdRange = 13f, EnemyRange = 20f;
        private static readonly int Grounds = Enum.GetValues(typeof(StepGround)).Length;
        private static readonly int Extras = Enum.GetValues(typeof(StepExtra)).Length;

        private static StepSounds _live;

        private readonly AudioClip[] _steps = new AudioClip[9 * 3 * LookStepRules.Variations];
        private readonly AudioClip[] _extras = new AudioClip[6 * LookStepRules.ExtraVariations];
        private readonly int[] _lastStep = new int[27];
        private readonly int[] _lastExtra = new int[6];
        private float[][] _made;
        private volatile bool _madeAll;
        private volatile string _error;
        private int _handed;
        private bool _ready;

        private readonly Dictionary<int, float> _phases = new Dictionary<int, float>(64);
        private float _phase = -1f, _crowd, _petWait;
        private int _ranFrame = -10, _count;
        private Transform _petBody;
        private CompanionController _pet;
        private Vector3 _petAt;
        private StepGround _saidGround;
        private float _saidSpeed = -1f, _saidVolume;

        /// <summary>Clears everything (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _live = null;
        }

        /// <summary>Starts making the clips. Until they are there the old sounds play.</summary>
        public void Init()
        {
            _live = this;
            for (int i = 0; i < _lastStep.Length; i++) _lastStep[i] = -1;
            for (int i = 0; i < _lastExtra.Length; i++) _lastExtra[i] = -1;
            ThreadPool.QueueUserWorkItem(MakeAll);
        }

        private void MakeAll(object unused)
        {
            try
            {
                float[][] all = new float[_steps.Length + _extras.Length][];
                for (int i = 0; i < all.Length; i++) if (!RecordedSounds.Has("Step " + i)) all[i] = MakeOne(i);
                _made = all;
            }
            catch (Exception e) { _error = e.GetType().Name + ": " + e.Message; }
            _madeAll = true;
        }

        /// <summary>The samples of step number i: 9 grounds times 3 gaits times the variations, then the 6 extras.</summary>
        internal static float[] MakeOne(int i)
        {
            int steps = 9 * 3 * LookStepRules.Variations;
            if (i < steps) return LookStepRules.Make((StepGround)(i / (3 * LookStepRules.Variations)), (StepGait)(i / LookStepRules.Variations % 3), i % LookStepRules.Variations);
            return LookStepRules.MakeExtra((StepExtra)((i - steps) / LookStepRules.ExtraVariations), (i - steps) % LookStepRules.ExtraVariations);
        }

        private void OnDestroy()
        {
            foreach (AudioClip c in _steps) RecordedSounds.Free(c);
            foreach (AudioClip c in _extras) RecordedSounds.Free(c);
            if (_live == this) _live = null;
        }

        private void Update()
        {
            if (_ready || !_madeAll) return;
            if (_error != null)
            {
                Log.Error("Step sounds could not be made: " + _error);
                enabled = false;
                return;
            }
            for (int k = 0; k < 6 && _handed < _made.Length; k++, _handed++)
            {
                int i = _handed;
                float[] made = _made[i];
                AudioClip c = RecordedSounds.ClipOrMade("Step " + i, () => made ?? MakeOne(i));
                if (_handed < _steps.Length) _steps[_handed] = c;
                else _extras[_handed - _steps.Length] = c;
                _made[_handed] = null;
            }
            if (_handed < _made.Length) return;
            _made = null;
            _ready = true;
        }

        // ------------------------------------------------------------------ who walks

        private void LateUpdate()
        {
            if (!_ready || GameTime.Paused || Game.Audio == null) return;
            PlayerController p = Game.Player;
            if (p == null || p.Anim == null || p.Anim.Pose == null) return;
            _ranFrame = Time.frameCount;
            Own(p);
            float dt = Time.deltaTime;
            _crowd = Mathf.Min(3f, _crowd + dt * 6f);
            Vector3 ear = Game.Cam != null ? Game.Cam.transform.position : p.transform.position;
            Others(ear);
            _petWait -= dt;
            Pet(ear);
        }

        private void Own(PlayerController p)
        {
            float phase = p.Anim.Pose.Phase, before = _phase;
            _phase = phase;
            float speed = p.FlatVelocity.magnitude;
            // Surge has its own quick patter, which comes in through Take.
            if (before < 0f || p.InVehicle || p.IsDead || p.IsRagdolled || !p.IsGroundedPublic || speed < 0.6f || p.Anim.TravelBlend > 0.3f) return;
            if (!LookStepRules.Lands(before, phase, 0f) && !LookStepRules.Lands(before, phase, 0.5f)) return;
            Vector3 at = p.transform.position;
            StepGround g = GroundAt(at);
            bool low = p.Crouched || p.InCover || p.Anim.CrouchWeight > 0.4f;
            float volume = LookStepRules.Volume(speed, low, 1f);
            Play(g, LookStepRules.Gait(speed), at, volume, LookStepRules.Pitch(1f, UnityEngine.Random.value), LookStepRules.Reach(speed, 1f));
            float cloth = LookStepRules.Cloth(speed, low);
            if (cloth > 0.01f)
            {
                Extra(StepExtra.Cloth, at + Vector3.up, cloth, 0.92f + 0.16f * UnityEngine.Random.value, 10f);
                if (++_count % 2 == 0) Extra(StepExtra.Gear, at + Vector3.up, cloth * 0.6f, 0.9f + 0.2f * UnityEngine.Random.value, 9f);
            }
            _saidGround = g;
            _saidSpeed = speed;
            _saidVolume = volume;
        }

        private void Others(Vector3 ear)
        {
            if (_phases.Count > 90) _phases.Clear();
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.Anim == null || n.Anim.Pose == null) continue;
                float d = (n.transform.position - ear).sqrMagnitude;
                if (d > EnemyRange * EnemyRange) continue;
                bool foe = n.State == NpcState.Fight || n.IsHostileToPlayer;
                if (!foe && d > CrowdRange * CrowdRange) continue;
                int id = n.GetInstanceID();
                float phase = n.Anim.Pose.Phase, before;
                bool known = _phases.TryGetValue(id, out before);
                _phases[id] = phase;
                if (!known || n.IsDead || n.InVehicle || n.IsRagdolled || !n.Anim.Grounded) continue;
                float speed = MathUtil.Flat(n.Velocity).magnitude;
                if (speed < 0.5f || (!LookStepRules.Lands(before, phase, 0f) && !LookStepRules.Lands(before, phase, 0.5f))) continue;
                // A street full of people is a murmur of steps, not a drum roll.
                if (!foe)
                {
                    if (_crowd < 1f) continue;
                    _crowd -= 1f;
                }
                float size = n.Rig != null ? n.Rig.Scale : 1f;
                bool plates = n.Plates != null && n.Health != null && n.Health.Armor > 1f;
                float weight = Mathf.Clamp(size * size * (plates ? 1.7f : 1f), 0.4f, 3.5f);
                Vector3 at = n.transform.position;
                float volume = LookStepRules.Volume(speed, false, weight) * (foe ? 0.8f : 0.42f);
                Play(GroundAt(at), LookStepRules.Gait(speed), at, volume, LookStepRules.Pitch(weight, UnityEngine.Random.value), LookStepRules.Reach(speed, weight));
                if (plates) Extra(StepExtra.Plate, at + Vector3.up, 0.13f, 0.9f + 0.2f * UnityEngine.Random.value, 16f);
                if (size > 1.35f) Extra(StepExtra.Heavy, at, Mathf.Min(0.4f, 0.16f * size), LookStepRules.Pitch(weight, UnityEngine.Random.value), 30f);
            }
        }

        private void Pet(Vector3 ear)
        {
            Transform body = Game.Bonds != null ? Game.Bonds.ActiveBody : null;
            if (body != _petBody)
            {
                _petBody = body;
                _pet = body != null ? body.GetComponent<CompanionController>() : null;
            }
            if (_pet == null || _pet.Rig == null || _pet.Rig.Pose == null || _petWait > 0f) return;
            if (_pet.Rig.Pose.FootPlantMask == 0 || (body.position - ear).sqrMagnitude > 14f * 14f) return;
            // Standing still a paw makes no sound, whatever its pose says.
            if ((body.position - _petAt).sqrMagnitude < 0.012f) return;
            _petAt = body.position;
            _petWait = 0.085f;
            StepGround g = GroundAt(body.position);
            float weight = Mathf.Clamp(_pet.Profile != null ? _pet.Profile.BodyHeight * 0.55f : 0.4f, 0.25f, 1.6f), roll = UnityEngine.Random.value;
            bool hard = g != StepGround.Grass && g != StepGround.Sand && g != StepGround.Snow;
            if (hard) Extra(StepExtra.Claw, body.position, 0.12f, 0.88f + 0.24f * roll, 11f);
            Extra(StepExtra.Paw, body.position, 0.1f, LookStepRules.Pitch(weight, roll), 11f);
            if (!hard) Play(g, StepGait.Walk, body.position, 0.07f, 1.25f + 0.1f * roll, 11f);
        }

        // ------------------------------------------------------------------ the ground

        /// <summary>What lies under a foot right now.</summary>
        public static StepGround GroundAt(Vector3 foot)
        {
            bool inside = (Game.Inhabited != null && (Game.Inhabited.Inside || Game.Inhabited.Roofed)) || (Game.Interiors != null && Game.Interiors.Inside);
            RaycastHit hit;
            ImpactSurface surface = ImpactSurface.Concrete;
            bool found = Physics.Raycast(foot + Vector3.up * 0.5f, Vector3.down, out hit, 1.4f, Layers.GroundMask, QueryTriggerInteraction.Ignore);
            bool wild = CityLayout.IsWilderness(CityLayout.DistrictAt(foot));
            if (found)
            {
                int layer = hit.collider.gameObject.layer;
                surface = layer == Layers.Vehicles || layer == Layers.Debris ? ImpactSurface.Metal : GunMarks.SurfaceAt(hit.collider, hit.point);
            }
            bool below = WorldBounds.IsUnderground(foot);
            bool road = wild && Game.Layout != null && Game.Layout.RoadAt(foot, 0.5f) != null;
            // Out there the hills are meshes; anything else above the plain was built (floors, stairs, bridges).
            bool built = wild && found && hit.point.y > 0.3f && !(hit.collider is MeshCollider);
            bool onLand = !inside && !below && !road && !built && (wild ? foot.y < 90f : foot.y < 0.5f);
            GroundKind land = onLand ? SkyGround.Classify(Game.Layout, foot.x, foot.z) : GroundKind.Concrete;
            if (onLand && land == GroundKind.Snow && CityLayout.IsOnFrozenLake(foot.x, foot.z)) return StepGround.Crystal;
            float rain = Game.Atmo != null && !below ? Game.Atmo.RainAmount : 0f;
            // On a road in the wilds the ground is only reported as bare earth because of its height.
            if (road && (surface == ImpactSurface.Dirt || surface == ImpactSurface.Water)) surface = ImpactSurface.Concrete;
            return LookStepRules.GroundOf(surface, land, onLand, inside, rain, Game.Inner != null && Game.Inner.IsInner);
        }

        // ------------------------------------------------------------------ playing

        private void Play(StepGround g, StepGait gait, Vector3 at, float volume, float pitch, float reach)
        {
            int row = (int)g * 3 + (int)gait;
            int i = LookStepRules.Pick(_lastStep[row], LookStepRules.Variations, UnityEngine.Random.value);
            _lastStep[row] = i;
            Game.Audio.PlayClipAt(_steps[row * LookStepRules.Variations + i], at, volume, pitch, 2f, reach);
        }

        private void Extra(StepExtra e, Vector3 at, float volume, float pitch, float reach)
        {
            int i = LookStepRules.Pick(_lastExtra[(int)e], LookStepRules.ExtraVariations, UnityEngine.Random.value);
            _lastExtra[(int)e] = i;
            Game.Audio.PlayClipAt(_extras[(int)e * LookStepRules.ExtraVariations + i], at, volume, pitch, 1.5f, reach);
        }

        /// <summary>
        /// AudioManager asks this before it plays a sound. True when it was a step or a landing and has been dealt with
        /// here: wall runs, Surge, cover and every landing sound like the ground they touch.
        /// </summary>
        public static bool Take(SfxId id, Vector3 at, float volume, float pitch, float reach)
        {
            StepSounds s = _live;
            if (s == null || !s._ready || (id != SfxId.Footstep && id != SfxId.Land)) return false;
            PlayerController p = Game.Player;
            bool own = id == SfxId.Footstep && p != null && p.Anim != null && (p.transform.position - at).sqrMagnitude < 1f;
            // On the ground his steps follow his feet already (Own), so the old step per metre is dropped, in cover as well.
            if (own && p.Anim.TravelBlend <= 0.3f && p.IsGroundedPublic && Time.frameCount - s._ranFrame < 4) return true;
            StepGround g = GroundAt(at);
            if (id == SfxId.Land)
            {
                // Hop, drop or fall: the harder he comes down, the more of him is heard.
                float hard = Mathf.InverseLerp(0.3f, 0.6f, volume);
                s.Play(g, StepGait.Land, at, LookStepRules.Landing(volume), pitch * Mathf.Lerp(1.08f, 0.94f, hard), Mathf.Max(reach, 20f));
                s.Extra(StepExtra.Cloth, at + Vector3.up * 0.8f, 0.12f, pitch, 10f);
                if (hard > 0.5f)
                {
                    s.Extra(StepExtra.Heavy, at, 0.42f, pitch, 30f);
                    s.Extra(StepExtra.Gear, at + Vector3.up * 0.8f, 0.14f, pitch, 12f);
                }
                return true;
            }
            if (own && p.Anim.TravelBlend > 0.3f)
            {
                // Surge: hard quick steps with the coat flying behind.
                s.Play(g, StepGait.Run, at, LookStepRules.Loudest, pitch * 0.95f, 26f);
                s.Extra(StepExtra.Heavy, at, 0.16f, pitch * 1.25f, 22f);
                if (++s._count % 2 == 0) s.Extra(StepExtra.Cloth, at + Vector3.up, 0.14f, pitch * 1.1f, 12f);
                return true;
            }
            s.Play(g, StepGait.Run, at, Mathf.Min(LookStepRules.Loudest, volume), pitch, reach);
            if (pitch < 0.8f) s.Extra(StepExtra.Heavy, at, volume, pitch + 0.2f, reach);
            return true;
        }

        // ------------------------------------------------------------------ debug

        /// <summary>Plays one step of every ground, a third of a second apart (gait: "walk", "run" or "land").</summary>
        public static string DebugAll(string gait)
        {
            if (_live == null || !_live._ready || Game.Audio == null) return "The step sounds are not ready.";
            StepGait how = gait == "run" ? StepGait.Run : (gait == "land" ? StepGait.Land : StepGait.Walk);
            _live.StartCoroutine(_live.Row(how));
            return Grounds + " grounds, " + Extras + " extras";
        }

        private System.Collections.IEnumerator Row(StepGait how)
        {
            foreach (StepGround g in Enum.GetValues(typeof(StepGround)))
            {
                Play(g, how, Game.PlayerPosition, 0.6f, 1f, 25f);
                yield return new WaitForSecondsRealtime(0.35f);
            }
        }

        /// <summary>The last step of the player: ground, gait, speed, volume.</summary>
        public static string DebugLine()
        {
            StepSounds s = _live;
            if (s == null || !s._ready) return "Steps: " + (s == null ? "not running" : "being made");
            if (s._saidSpeed < 0f) return "Steps: no step yet";
            return "Steps: " + s._saidGround + ", " + LookStepRules.Gait(s._saidSpeed) + " at " + s._saidSpeed.ToString("0.0") + " m/s, volume " + s._saidVolume.ToString("0.00");
        }
    }
}
