using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The entrance of a boss: the first time the camera goes to it for 2.6 seconds (roar, dust, crystals, a large name), on
    /// every later start only the name card shows. The player keeps the state "Playing" and cannot be hurt; any key or
    /// button ends it. A scene of the story always goes first. The HUD steps aside by itself while the camera is taken, but
    /// what somebody says at that moment stays readable.
    /// </summary>
    public sealed partial class BossShow
    {
        /// <summary>Seconds of the entrance before the boss roars.</summary>
        private const float RoarAt = 0.35f;
        /// <summary>A boss further away than this is only named: the camera stays with the player.</summary>
        private const float EntranceReach = 90f;
        /// <summary>A boss that has not noticed the player yet is introduced when they come this near.</summary>
        private const float NoticeReach = 40f;

        private float _age = -1f;
        private Fight _star;
        private bool _ownCam, _ownControls, _roared, _cut;
        private Vector3 _front = Vector3.forward;
        private float _side = 1f;

        /// <summary>True while the camera is on a boss.</summary>
        private bool Running { get { return _age >= 0f; } }

        /// <summary>True while an entrance is on the screen: banners and big messages wait until it is over.</summary>
        public static bool OnStage { get { return Instance != null && Instance.Running; } }

        /// <summary>Decides how a fight that has just begun is introduced; waits for scenes and for a beast under the ground.</summary>
        private void Introduce(Fight f, float dt)
        {
            PlayerController p = Game.Player;
            float away = MathUtil.FlatDistance(p.transform.position, FeetOf(f));
            bool scene = SceneNow();
            // A quest's boss may stand somewhere ahead for a while: it enters when the two meet.
            bool meets = f.Brain == null || away < NoticeReach || f.Brain.Npc.CreatureEngaged || f.Health.Health < f.Health.MaxHealth - 0.5f;
            if (!meets && !scene) return;
            f.Waited += dt;
            if (scene) f.SceneBefore = true;
            // A story step may open its scene a moment after its boss appears.
            if (f.Waited < (CrystalWarSystem.StoryMission ? 0.35f : 0.05f)) return;
            if (scene && f.Waited < BossShowRules.SceneWait) return;
            // An open wheel, phone or panel is closed first.
            if (GInput.GameplayBlocked && f.Waited < BossShowRules.SceneWait) return;
            bool below = f.Beast != null && f.Beast.Burrowed;
            if (below && f.Waited < 8f) return;
            // Nobody loses the ground under their feet for it: a player in the air or down lands first.
            bool tumbling = !p.InVehicle && (p.IsRagdolled || !p.IsGroundedPublic);
            if (tumbling && f.Waited < 1.6f) return;
            BossMoment m = new BossMoment
            {
                Met = _met.Contains(f.Entry.Id),
                Playing = Game.State == GameState.Playing,
                Alive = !p.IsDead,
                Controls = p.ControlsEnabled && !GInput.GameplayBlocked,
                Scene = scene,
                Capture = QaTools.Busy || LookShots.Busy,
                Riding = below || tumbling || p.InVehicle || away > EntranceReach,
                SceneBefore = f.SceneBefore
            };
            BossEntrance how = BossShowRules.Entrance(m);
            f.Introduced = true;
            _introduced.Add(f.Body.GetInstanceID());
            // A card because the player sat in a car does not count as a meeting: the entrance is still to come.
            if (how == BossEntrance.Full || f.SceneBefore) Meet(f.Entry.Id);
            if (how == BossEntrance.Full) StartEntrance(f);
            else if (how == BossEntrance.Card) ShowName(f);
            Log.Info(LogPrefix + f.Entry.Id + " is introduced: " + how + ".");
        }

        private void StartEntrance(Fight f)
        {
            PlayerController p = Game.Player;
            _star = f;
            _age = 0f;
            _roared = false;
            _cut = true;
            _card = null;
            Vector3 to = MathUtil.Flat(p.transform.position - FeetOf(f));
            _front = to.sqrMagnitude > 0.5f ? to.normalized : MathUtil.Flat(f.Body.transform.forward).normalized;
            if (_front.sqrMagnitude < 0.5f) _front = Vector3.forward;
            _side = Room(f, 1f) >= Room(f, -1f) - 0.5f ? 1f : -1f;
            _ownControls = p.ControlsEnabled;
            p.ControlsEnabled = false;
            _ownCam = Game.Cam != null;
            Safe(BossShowRules.EntranceSeconds + BossShowRules.SafeTail);
            Hold(f, BossShowRules.EntranceSeconds + 0.4f);
            BossShowSounds.PlayFlat(BossShowSounds.Clip.Card, 0.7f, 0.9f);
            FrameBoss(f, 0f);
        }

        private void TickEntrance(float real)
        {
            if (!Running) return;
            _age += real;
            Fight f = _star;
            PlayerController p = Game.Player;
            bool broken = f == null || f != _fight || f.Body == null || !f.Health.IsAlive || p == null || p.IsDead || Game.State != GameState.Playing;
            if (broken || _age >= BossShowRules.EntranceSeconds || (BossShowRules.MaySkip(_age) && GInput.AnyKeyDown))
            {
                EndEntrance(!broken);
                return;
            }
            if (!_roared && _age >= RoarAt)
            {
                _roared = true;
                Roar(f, 1f);
                BreakGround(f, 0.7f);
                Pad.Rumble(0.5f, 0.3f, 0.6f);
            }
            FrameBoss(f, _age / BossShowRules.EntranceSeconds);
        }

        /// <summary>Gives the camera and the controls back. aim turns the view to the boss.</summary>
        private void EndEntrance(bool aim)
        {
            if (!Running) return;
            Fight f = _star;
            _age = -1f;
            _star = null;
            PlayerController p = Game.Player;
            if (_ownCam && Game.Cam != null)
            {
                Game.Cam.ClearCinematic();
                if (aim && f != null && f.Body != null && p != null)
                {
                    Vector3 to = MathUtil.Flat(FeetOf(f) - p.transform.position);
                    if (to.sqrMagnitude > 1f) Game.Cam.Yaw = MathUtil.YawOf(to);
                }
            }
            // Given back in the next frame, so the press that skipped the entrance does not fire a shot as well.
            _owedControls = _ownControls;
            _safeUntil = Mathf.Min(_safeUntil, _clock + BossShowRules.SafeTail);
            if (aim && f != null && BossShowRules.Hint(f.Entry, BossShowRules.Losses(_lossIds, _lossCounts, f.Entry.Id)).Length > 0) ShowName(f);
        }

        /// <summary>A low camera in front of the boss that moves in slowly; the boss stands right of the middle, the name left.</summary>
        private void FrameBoss(Fight f, float t)
        {
            if (Game.Cam == null) return;
            float tall = TallOf(f), size = SizeOf(f), k = Mathf.SmoothStep(0f, 1f, t);
            Vector3 look = FeetOf(f) + Vector3.up * (tall * 0.6f);
            Vector3 pos = Eye(f, _side, Mathf.Lerp(size * 1.75f + 2.2f, size * 1.4f + 1.7f, k));
            float g;
            if (CreatureDirector.GroundAt(pos, 3f, out g)) pos.y = Mathf.Max(pos.y, g + 0.5f);
            Vector3 along = MathUtil.Flat(look - pos);
            if (along.sqrMagnitude < 0.01f) along = -_front;
            look -= BossPatterns.Turn(along.normalized, 90f) * (size * 0.2f);
            if (_cut)
            {
                // A hard cut: the camera begins there instead of flying over.
                _cut = false;
                Game.Cam.SetCinematic(pos, look, 42f);
                Game.Cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation((look - pos).normalized, Vector3.up));
                return;
            }
            Game.Cam.SetCinematic(pos, look, Mathf.Lerp(42f, 38f, k));
        }

        private Vector3 Eye(Fight f, float side, float away)
        {
            float tall = TallOf(f);
            Vector3 dir = (_front + BossPatterns.Turn(_front, 90f) * (0.34f * side)).normalized;
            return FeetOf(f) + dir * away + Vector3.up * (tall * 0.3f + 0.3f);
        }

        /// <summary>How much room the picture needs. The bosses below the city are longer than they are tall.</summary>
        private static float SizeOf(Fight f)
        {
            return f.Under != null ? TallOf(f) * 1.25f : Mathf.Max(TallOf(f) + 0.45f, WideOf(f) * 2.2f);
        }

        /// <summary>The free metres from the boss toward the camera's place on one side.</summary>
        private float Room(Fight f, float side)
        {
            float tall = TallOf(f), size = SizeOf(f);
            Vector3 from = FeetOf(f) + Vector3.up * (tall * 0.6f), to = Eye(f, side, size * 1.75f + 2.2f) - from;
            float far = to.magnitude;
            RaycastHit hit;
            return Physics.SphereCast(from, 0.35f, to / Mathf.Max(0.1f, far), out hit, far, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : far;
        }

        /// <summary>Dust, stones and a crown of crystals around the boss (looks only).</summary>
        private void BreakGround(Fight f, float power)
        {
            Vector3 ground = GroundOf(f);
            float wide = WideOf(f), tall = TallOf(f);
            Color tint = MarkFusionRules.FamilyColor(f.Entry.Look);
            float spike = Mathf.Clamp(tall * 0.26f, 0.6f, 1.9f) * power;
            _shards.Crown(ground, f.Entry.Look, wide + 1.3f, spike, 9, 0f);
            _shards.Crown(ground, f.Entry.Look, wide + 2.9f, spike * 0.6f, 12, 0.09f);
            if (Game.Fx != null)
            {
                Game.Fx.GroundDust(ground, Mathf.Clamp(wide * 1.5f, 1.2f, 3.5f), Mathf.RoundToInt(14f * power));
                Game.Fx.RockBurst(ground + Vector3.up * 0.3f, tint, Mathf.RoundToInt(16f * power), 1.6f + wide);
                Game.Fx.Flash(ground + Vector3.up * (tall * 0.5f), tint, 5f * power, 10f + tall * 2f, 0.5f);
            }
            if (Game.Cam != null) Game.Cam.Shake(0.45f * power);
        }
    }
}
