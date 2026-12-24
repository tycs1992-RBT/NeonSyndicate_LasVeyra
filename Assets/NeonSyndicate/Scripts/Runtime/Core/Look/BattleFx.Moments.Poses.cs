using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The bodies of the answers. BattleFx knows when an answer is given, so it also tells the pose solver of the fighter
    /// which answer pose to show and how much of it (HumanoidPose.AnswerKind, AnswerWeight, AnswerPhase), on real time. A
    /// fighter has one pose at a time; a stronger one takes over and the weaker comes back when its owner asks again.
    /// Also here: the colour the world loses in a Slip (PostGrade.Slip) and the light Malik loses with a clash (OwnLight).
    /// </summary>
    public static partial class BattleFx
    {
        private const int DriveCap = 6;

        private struct PoseDrive
        {
            public CharacterBase Who;
            public AnswerPose Kind;
            /// <summary>Seconds since it began, the age at which it was let go (negative: held), and the age at which it is over.</summary>
            public float Age, Released, EndAt;
            public float Phase, PhaseTo, PhaseRate;
        }

        private static readonly PoseDrive[] _drives = new PoseDrive[DriveCap];
        private static bool _answerHooked, _slipLive;
        private static float _lostAt = -9f, _slipAt = -9f, _slipFor;

        /// <summary>
        /// How bright Malik's own crystal is right now, 1 as always: after a lost clash a fifth for a second. The gauntlets
        /// multiply their light with it.
        /// </summary>
        public static float OwnLight { get { return AnswerFeel.OwnLight(Time.unscaledTime - _lostAt); } }

        private static void ResetAnswerPoses()
        {
            for (int i = 0; i < DriveCap; i++)
            {
                if (_drives[i].Who != null) WritePose(_drives[i].Who, AnswerPose.None, 0f, 0f);
                _drives[i] = default(PoseDrive);
            }
            BattleHooks.Answered -= OnAnswered;
            _answerHooked = false;
            if (_slipLive) PostGrade.Slip = 0f;
            _slipLive = false;
            _slipAt = -9f;
            _slipFor = 0f;
            _lostAt = -9f;
        }

        /// <summary>Listens for answers, so the one who was parried is known (the look call itself does not name him).</summary>
        private static void HookAnswered()
        {
            if (_answerHooked) return;
            _answerHooked = true;
            BattleHooks.Answered -= OnAnswered;
            BattleHooks.Answered += OnAnswered;
        }

        private static void OnAnswered(BattleAnswer a, CharacterBase attacker, WarFamily f)
        {
            if (a == BattleAnswer.Parry)
            {
                if (attacker == null) return;
                // His weapon arm is thrown wide, and the white line and the falling shards lie on that arm.
                PoseBegin(attacker, AnswerPose.Parried);
                MomentBody m = _lastParry;
                if (m != null && m.Live && m.Kind == MomentParry && m.Age < 0.1f && attacker.Rig != null)
                {
                    m.Arm = attacker.Rig.ForearmR;
                    m.Hand = attacker.Rig.HandR;
                }
            }
            else if (a == BattleAnswer.Guard) GuardStruck(f);
        }

        // ------------------------------------------------------------------ poses

        private static int Rank(AnswerPose k)
        {
            switch (k)
            {
                case AnswerPose.None: return 0;
                case AnswerPose.Catch: return 1;
                case AnswerPose.Guard: return 2;
                case AnswerPose.Parry:
                case AnswerPose.Parried: return 3;
                default: return 4;
            }
        }

        private static void WritePose(CharacterBase who, AnswerPose kind, float weight, float phase)
        {
            HumanoidPose pose = who != null && who.Anim != null ? who.Anim.Pose : null;
            if (pose == null) return;
            pose.AnswerKind = (int)kind;
            pose.AnswerWeight = weight;
            pose.AnswerPhase = phase;
        }

        private static int DriveOf(CharacterBase who, bool make)
        {
            int free = -1;
            for (int i = 0; i < DriveCap; i++)
            {
                if (_drives[i].Who == who) return i;
                if (free < 0 && _drives[i].Who == null) free = i;
            }
            return make ? free : -1;
        }

        /// <summary>Puts a fighter into the pose of an answer, now. A pose with a time of its own (parry, parried) lets go by itself.</summary>
        public static void PoseBegin(CharacterBase who, AnswerPose kind)
        {
            if (who == null || who.Anim == null || who.Anim.Pose == null || kind <= AnswerPose.None || kind >= AnswerPose.Count) return;
            int i = DriveOf(who, true);
            if (i < 0) return;
            PoseDrive d = _drives[i];
            if (d.Who == who && d.Kind == kind && d.Released < 0f) return;
            // It starts from as much pose as the body shows already, so one answer after another does not drop to rest between.
            float had = d.Who == who ? AnswerPoseRules.Weight(d.Kind, d.Age, d.Released) : 0f;
            d.Who = who;
            d.Kind = kind;
            d.Age = AnswerPoseRules.In(kind) * (1f - Mathf.Sqrt(1f - Mathf.Clamp01(had)));
            d.Phase = 0f;
            d.PhaseTo = 0f;
            d.PhaseRate = 0f;
            float hold = AnswerPoseRules.Hold(kind);
            d.Released = hold > 0f ? AnswerPoseRules.In(kind) + hold : -1f;
            d.EndAt = hold > 0f ? AnswerPoseRules.Length(kind) : -1f;
            _drives[i] = d;
        }

        /// <summary>
        /// Keeps a fighter in a held pose (guard, loaded arm) as long as it is called every frame or so: it begins the pose
        /// when he has none or a weaker one, and leaves a stronger one alone.
        /// </summary>
        internal static void PoseHold(CharacterBase who, AnswerPose kind, float phase)
        {
            if (who == null) return;
            int i = DriveOf(who, false);
            if (i >= 0 && _drives[i].Kind == kind && _drives[i].Released < 0f) return;
            // A stronger pose that is still held (or has not yet let go by itself) keeps the body.
            if (i >= 0 && Rank(_drives[i].Kind) > Rank(kind) && (_drives[i].Released < 0f || _drives[i].Age < _drives[i].Released)) return;
            PoseBegin(who, kind);
            i = DriveOf(who, false);
            if (i < 0) return;
            _drives[i].Phase = phase;
            _drives[i].PhaseTo = phase;
        }

        /// <summary>
        /// Turns a fighter's pose into this kind without losing it and moves it to its second pose within seconds. With
        /// holdAfter above 0 it lets go by itself that long after it has arrived.
        /// </summary>
        internal static void PoseTurn(CharacterBase who, AnswerPose kind, float phaseTo, float seconds, float holdAfter)
        {
            if (who == null) return;
            PoseBegin(who, kind);
            int i = DriveOf(who, false);
            if (i < 0 || _drives[i].Kind != kind) return;
            PoseDrive d = _drives[i];
            d.PhaseTo = Mathf.Clamp01(phaseTo);
            d.PhaseRate = 1f / Mathf.Max(0.02f, seconds);
            if (holdAfter > 0f)
            {
                d.Released = d.Age + seconds + holdAfter;
                d.EndAt = d.Released + AnswerPoseRules.Out(kind);
            }
            else
            {
                d.Released = -1f;
                d.EndAt = -1f;
            }
            _drives[i] = d;
        }

        /// <summary>Lets a held pose go: the fighter returns to what he was doing.</summary>
        public static void PoseRelease(CharacterBase who, AnswerPose kind)
        {
            if (who == null) return;
            int i = DriveOf(who, false);
            if (i < 0 || _drives[i].Kind != kind || _drives[i].Released >= 0f) return;
            _drives[i].Released = _drives[i].Age;
            _drives[i].EndAt = _drives[i].Age + AnswerPoseRules.Out(kind);
        }

        private static void StepPoses(float dt)
        {
            for (int i = 0; i < DriveCap; i++)
            {
                PoseDrive d = _drives[i];
                if (d.Kind == AnswerPose.None) continue;
                if (d.Who == null) { _drives[i] = default(PoseDrive); continue; }
                d.Age += dt;
                d.Phase = Mathf.MoveTowards(d.Phase, d.PhaseTo, d.PhaseRate * dt);
                if (d.Released >= 0f && d.Age >= d.EndAt)
                {
                    WritePose(d.Who, AnswerPose.None, 0f, 0f);
                    _drives[i] = default(PoseDrive);
                    continue;
                }
                WritePose(d.Who, d.Kind, AnswerPoseRules.Weight(d.Kind, d.Age, d.Released), d.Phase);
                _drives[i] = d;
            }
        }

        // ------------------------------------------------------------------ the colour of the world in a Slip

        /// <summary>The world loses its colour for a Slip, held this many seconds of real time (eased in and out by AnswerFeel.SlipGrey).</summary>
        public static void SlipGrey(float holdSeconds)
        {
            if (holdSeconds <= 0f || Root == null) return;
            _slipAt = Time.unscaledTime;
            _slipFor = holdSeconds;
            _slipLive = true;
        }

        /// <summary>The colour comes back now (the counter of the Slip landed).</summary>
        private static void SlipGreyEnd()
        {
            if (!_slipLive) return;
            _slipFor = Mathf.Min(_slipFor, Mathf.Max(AnswerFeel.SlipGreyIn, Time.unscaledTime - _slipAt));
        }

        private static void StepSlipGrey()
        {
            if (!_slipLive) return;
            float age = Time.unscaledTime - _slipAt;
            if (age >= _slipFor + AnswerFeel.SlipGreyOut)
            {
                _slipLive = false;
                PostGrade.Slip = 0f;
                return;
            }
            PostGrade.Slip = AnswerFeel.SlipGrey(age, _slipFor, Calm);
        }
    }
}
