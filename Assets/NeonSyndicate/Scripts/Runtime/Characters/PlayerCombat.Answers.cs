using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The five answers to a crystal attack. Guard holds it. Parry turns a blow aside as it lands and opens the enemy.
    /// Catch drinks a bolt or a beam with the off hand and makes the next heavy hit or power free and stronger. Slip is a
    /// dodge at the last moment: time slows and the next light hit is a counter. Clash is a charged hit into a great blow.
    /// </summary>
    public sealed partial class PlayerCombat
    {
        /// <summary>How long a caught attack waits in the off hand, and what it makes of the next heavy hit or power.</summary>
        public const float CaughtSeconds = 8f, CaughtPower = 1.6f;
        /// <summary>From this much charge on, a heavy hit can meet a great blow.</summary>
        private const float ClashCharge = 0.35f;

        private float _caughtUntil = -9f, _slippedAt = -9f, _humAt;
        /// <summary>How many heavy hits or powers the caught attack still pays for (one, or two with Drinker).</summary>
        private int _caughtLeft;
        private CharacterBase _clash;

        /// <summary>True while a caught attack waits in the off hand.</summary>
        public bool HasCaught { get { return Time.time < _caughtUntil; } }
        /// <summary>The crystal he caught.</summary>
        public WarFamily CaughtFamily { get; private set; }
        /// <summary>How much of its time is left, 1 to 0.</summary>
        public float CaughtLeft { get { return Mathf.Clamp01((_caughtUntil - Time.time) / CaughtSeconds); } }

        /// <summary>True while he pushes against an enemy in a clash. Nothing else can hurt him then.</summary>
        public bool Clashing { get { return _clash != null; } }

        private bool Charging { get { return State == Phase.Attacking && _gaunt && _move != null && _move.ChargeMax > 0f && !Finishing; } }
        /// <summary>His charged hit is on its way: it meets a great blow it touches.</summary>
        public bool MeetsClash { get { return Charging && Charged >= ClashCharge; } }
        /// <summary>He holds his heavy hit back (or swings a charged one right now) when a great blow comes down on him. A fuller charge starts the clash better.</summary>
        public bool ReadyToClash { get { return Charging && (_charging ? _t >= _move.Windup * 0.5f : Charged >= ClashCharge && _t < _move.Windup + _move.Active + 0.1f); } }

        /// <summary>The time an answer has, with everything that makes it longer.</summary>
        private static float AnswerTime(float seconds) { return seconds * ResonatorRules.AnswerWindow(HearthCore.Level()); }

        private static float ParryTime { get { return AnswerTime(CombatDirector.ParryWindow + (Game.Gear != null ? Game.Gear.ParryBonus : 0f) + SkillMods.ParryWindowBonus); } }

        /// <summary>Seconds his guard has been up (a big number while it is down), and how long a parry lasts.</summary>
        internal float GuardSeconds { get { return Guarding ? Time.time - _guardStart : 99f; } }
        internal static float ParrySeconds { get { return ParryTime; } }

        /// <summary>His guard holds a blow that lands on his pet at the other end of the Link. False when he has not the strength for it.</summary>
        internal bool PayGuard(DamageInfo info, float share)
        {
            float cost = (info.Type == DamageType.Melee ? info.Amount * 0.75f + 6f : 6f) * share * SkillMods.GuardCost;
            if (Game.Gear != null) cost *= Game.Gear.GuardCostMultiplier;
            if (GauntletsOn) cost *= LootGauntlets.GuardCost;
            if (Stamina < cost) return false;
            _staminaDelay = Mathf.Max(_staminaDelay, 0.5f);
            Stamina -= cost;
            P.Anim.GuardHit = 1f;
            return true;
        }

        /// <summary>Tells the damage of his swing which crystal it carries (CombatDirector.Strike).</summary>
        internal void MarkBlow(ref DamageInfo info)
        {
            if (!_gaunt || State != Phase.Attacking) return;
            info.HasFamily = true;
            info.Family = GauntletRules.Family(_moveForm);
        }

        // ------------------------------------------------------------------ guard, parry, catch

        /// <summary>A crystal attack meets his raised guard. True when the answer is given and nothing of it lands.</summary>
        private bool AnswerCrew(CharacterBase attacker, DamageInfo info)
        {
            float held = Time.time - _guardStart;
            bool late = held > (info.Best == BattleAnswer.Catch ? ParryTime * 1.2f : ParryTime);
            if (late)
            {
                // Held in time, but not at the moment: a plain guard. It costs stamina like any other.
                Answered(BattleAnswer.Guard, attacker, info.Family, info.Point, false);
                return false;
            }
            NpcController n = attacker as NpcController;
            switch (info.Best)
            {
                case BattleAnswer.Catch: Catch(n, attacker, info); return true;
                case BattleAnswer.Parry:
                    info.Type = DamageType.Melee;
                    OnParry(attacker, info);
                    Answered(BattleAnswer.Parry, attacker, info.Family, info.Point, true);
                    return true;
                default:
                    // The guard is the best answer here: it costs nothing and shoves the attacker back a little.
                    P.Anim.GuardHit = 1f;
                    P.Anim.ParryT = 0f;
                    Stamina = Mathf.Min(MaxStamina, Stamina + 8f);
                    if (n != null && info.Best == BattleAnswer.Guard) n.Open(0.7f, true);
                    if (n != null) _riposteTarget = n;
                    CombatDirector.HitStop(0.06f);
                    Answered(BattleAnswer.Guard, attacker, info.Family, info.Point, true);
                    NoteGuarded();
                    return true;
            }
        }

        /// <summary>His guard was up just in time: the named glass shield hears of it (ArmWeapons.Named).</summary>
        private static void NoteGuarded() { if (ArmWeapons.Instance != null) ArmWeapons.Instance.NoteGuard(); }

        private void Catch(NpcController n, CharacterBase attacker, DamageInfo info)
        {
            _caughtUntil = Time.time + CaughtSeconds;
            _caughtLeft = LootGauntlets.CatchCharges;
            CaughtFamily = info.Family;
            Stamina = Mathf.Min(MaxStamina, Stamina + 12f);
            P.Anim.ParryT = 0f;
            P.Anim.GuardHit = 1f;
            if (Game.Abilities != null) Game.Abilities.AddEnergy(6f);
            if (n != null) n.Drunk();
            // The slow moment of a catch is a gift, not his own doing: it is refused right after another one.
            AnswerFeelRow r = AnswerFeel.Of(BattleAnswer.Catch, BattleFx.Calm);
            CombatDirector.HitStop(r.Pause);
            CombatDirector.Slow(r.SlowSeconds, r.Slow);
            Pad.Rumble(r.PadLow, r.PadHigh, r.PadSeconds);
            if (Game.Cam != null) Game.Cam.Shake(r.Shake);
            _humAt = Time.time + 0.5f;
            Answered(BattleAnswer.Catch, attacker, info.Family, info.Point, true);
            NoteGuarded();
            ArtifactEffects.NoteCatch(attacker, info);
            MoveBook.Teach("answer.caught");
        }

        /// <summary>
        /// The mirror pair of the Glass fans stands (ArmWeapons.Mirrors): a bolt or beam that would be caught is turned back at
        /// its sender without a raised guard. True when nothing of it lands.
        /// </summary>
        private bool MirrorTurn(DamageInfo info)
        {
            ArmWeapons arms = ArmWeapons.Instance;
            if (arms == null || !arms.Mirrors || !GauntletsOn) return false;
            CharacterBase attacker = info.Source != null ? info.Source.GetComponentInParent<CharacterBase>() : null;
            Answered(BattleAnswer.Catch, attacker, info.Family, info.Point, true);
            arms.TurnBack(P, attacker, info);
            return true;
        }

        /// <summary>The caught attack goes into the next heavy hit or power. False when there is none.</summary>
        public bool SpendCaught()
        {
            if (!HasCaught) return false;
            _caughtLeft--;
            Vector3 at = P.Rig != null && P.Rig.HandL != null ? P.Rig.HandL.position : P.ChestPosition;
            BattleSounds.Play(BattleSounds.Clip.Catch, CaughtFamily, at, 0.6f, _caughtLeft > 0 ? 1.1f : 1.35f);
            MoveBook.Used("answer.caught");
            // With Drinker one catch pays for two: the light in his arm stays until the last one is spent.
            if (_caughtLeft > 0) return true;
            _caughtUntil = -9f;
            BattleFx.CatchSpent(P.transform.forward);
            return true;
        }

        /// <summary>The drunk attack hums in his arm until he spends it.</summary>
        private void HumCaught()
        {
            if (!HasCaught || Time.time < _humAt) return;
            _humAt = Time.time + 1.2f;
            BattleSounds.Play(BattleSounds.Clip.Loaded, CaughtFamily, P.ChestPosition, 0.35f, 1f);
        }

        // ------------------------------------------------------------------ slip

        /// <summary>He rolled through the blow of this attacker right as it landed.</summary>
        private void Slip(CharacterBase attacker, bool family, WarFamily f)
        {
            _perfectUsed = true;
            _perfectCooldown = 1f;
            _slippedAt = Time.time;
            // The Slip is the one slow moment the player earns himself: it is never refused.
            AnswerFeelRow r = AnswerFeel.Of(BattleAnswer.Slip, BattleFx.Calm);
            float longer = LootGauntlets.SlipSeconds;
            CombatDirector.Slow(r.SlowSeconds + longer, r.Slow, true);
            Stamina = Mathf.Min(MaxStamina, Stamina + 18f);
            if (Game.Gear != null) Game.Gear.OnPerfectDodge();
            ProgressionHooks.OnPerfectDodge();
            Pad.Rumble(r.PadLow, r.PadHigh, r.PadSeconds);
            NpcController n = attacker as NpcController;
            if (n != null && !n.IsDead)
            {
                n.Open(1.7f, false);
                _riposteTarget = n;
            }
            Creature beast = attacker as Creature;
            if (beast != null && !beast.IsDead) OpenCounter(beast);
            Answered(BattleAnswer.Slip, attacker, family ? f : GauntletRules.Family(Gauntlets.Main), P.ChestPosition, true);
            // Slipstream: the grey of the slow moment holds as long as the slow time itself.
            if (longer > 0f) BattleFx.SlipGrey(r.SlowSeconds + longer);
        }

        /// <summary>He left the ground under a falling blow at the last moment.</summary>
        internal void SlippedOut(CharacterBase attacker, WarFamily f)
        {
            if (P.IsDead || P.InVehicle || _perfectCooldown > 0f || Time.time - _slippedAt < 0.6f) return;
            if (State != Phase.Dodging && Time.time - _rollEndedAt > 0.2f) return;
            Slip(attacker, true, f);
        }

        // ------------------------------------------------------------------ every answer

        /// <summary>
        /// An answer was given: the light and the sound of it, the word on the screen, the bond with the pet, the count in the
        /// save and everybody who listens (Strains). A plain guard is quiet.
        /// </summary>
        private void Answered(BattleAnswer a, CharacterBase attacker, WarFamily f, Vector3 at, bool good)
        {
            BattleSave s = Gauntlets.Save;
            if (s != null && s.Answers != null && (int)a < s.Answers.Length) s.Answers[(int)a]++;
            BondSystem bond = Game.Bonds;
            if (bond != null) bond.AnswerFill(a, good);
            if (!good)
            {
                BattleHooks.RaiseAnswered(a, attacker, f);
                return;
            }
            Vector3 from = attacker != null ? attacker.ChestPosition : P.ChestPosition + P.transform.forward * 2f;
            BattleFx.Answer(a, at, from, f, a == BattleAnswer.Clash ? 1.6f : 1f);
            BattleSounds.Clip clip = a == BattleAnswer.Parry ? BattleSounds.Clip.ParryRing : a == BattleAnswer.Catch ? BattleSounds.Clip.Drink : a == BattleAnswer.Slip ? BattleSounds.Clip.Hush
                : a == BattleAnswer.Clash ? BattleSounds.Clip.ClashWin : BattleSounds.Clip.Guard;
            if (a != BattleAnswer.Clash) BattleSounds.Play(clip, f, at, 0.9f, 1f);
            // The clash says it with its picture (the burst at the knot), never with a word.
            if (Game.Hud != null && a != BattleAnswer.Clash) Game.Hud.CombatText(AnswerRules.Word(a), AnswerRules.Tint(a));
            MoveBook.Used(AnswerRules.Lesson(a));
            BattleHooks.RaiseAnswered(a, attacker, f);
        }

        // ------------------------------------------------------------------ what enemies do to him

        /// <summary>An anchor or a chain drags him this far.</summary>
        internal void Dragged(Vector3 way)
        {
            const float seconds = 0.46f;
            _poiseUntil = 0f;
            Stagger(seconds, Vector3.ClampMagnitude(way, 9f) / (1.1f * seconds));
        }

        // ------------------------------------------------------------------ the clash

        /// <summary>
        /// A blow of his hands is out right now (fist chain, charged fist, dash punch, uppercut): from a moment before it
        /// lands to the end of its swing. The clash asks this to see whether it meets an enemy's crystal blow.
        /// </summary>
        internal bool HandBlowLive
        {
            get
            {
                if (State != Phase.Attacking || !_gaunt || _move == null || _charging || Finishing || _clash != null) return false;
                return _t >= _move.Windup - 0.06f && _t <= _move.Windup + _move.Active + 0.06f;
            }
        }

        /// <summary>He plants his feet and pushes (CrewBattle runs the clash itself).</summary>
        internal void HoldClash(CharacterBase with)
        {
            if (State == Phase.Attacking) EndAttack04G();
            State = Phase.Free;
            Guarding = false;
            _charging = false;
            _hasQueue = false;
            Motion = Vector3.zero;
            _clash = with;
        }

        /// <summary>One frame of a clash: he faces the enemy and holds his main hand out. False when there is none.</summary>
        private bool TickClash(float dt, bool canControl)
        {
            if (_clash == null) return false;
            if (!canControl || _clash.IsDead || P.InVehicle || P.IsRagdolled)
            {
                LetGoOfClash();
                return false;
            }
            Vector3 to = MathUtil.Flat(_clash.transform.position - P.transform.position);
            if (to.sqrMagnitude > 0.01f) Facing = Mathf.MoveTowardsAngle(Facing, MathUtil.YawOf(to), 540f * Time.unscaledDeltaTime);
            // Fist to fist he holds his ground at arm's length and gives a little when he loses a beat; beam against beam he stands.
            float back = Mathf.Clamp(-CrewBattle.Balance, 0f, 1f) * 0.5f, far = to.magnitude;
            if (CrewBattle.Kind == ClashKind.Beam) Motion = Vector3.zero;
            else Motion = to.normalized * (ClashCoreRules.Stand(far));
            P.Anim.Guard = 0f;
            P.Anim.CrystalStyle04G = CrystalBehavior.PrismThread;
            P.Anim.CrystalCast04G = 1f;
            P.Anim.CombatReady = 1f;
            _lmbDownAt = -1f;
            _lmbConverted = true;
            return true;
        }

        internal void LetGoOfClash()
        {
            // An enemy who was destroyed counts as null for Unity, but the pose still has to end.
            if (ReferenceEquals(_clash, null)) return;
            _clash = null;
            Motion = Vector3.zero;
            P.Anim.CrystalCast04G = 0f;
        }

        internal void ClashOver(bool won, bool great, CharacterBase with, WarFamily theirs)
        {
            LetGoOfClash();
            if (with == null) return;
            Vector3 away = MathUtil.Flat(P.transform.position - with.transform.position).normalized;
            if (won)
            {
                NpcController n = with as NpcController;
                if (n != null) _riposteTarget = n;
                CombatDirector.Slow(great ? 0.6f : 0.45f, 0.35f);
                Answered(BattleAnswer.Clash, with, theirs, Vector3.Lerp(P.ChestPosition, with.ChestPosition, 0.6f), true);
                return;
            }
            _poiseUntil = 0f;
            // He slides back on his feet, never down: he brakes with 12 metres a second for each second.
            Stagger(0.9f, away * Mathf.Sqrt(24f * ClashRules.LostSlide));
            DamageInfo hurt = DamageInfo.Make(ClashRules.LostDamage(Settings.Difficulty), P.ChestPosition, away, with.gameObject, DamageType.Power);
            hurt.Crew = true;
            hurt.HasFamily = true;
            hurt.Family = theirs;
            hurt.Flags = DamageFlags.Unblockable;
            P.Health.TakeDamage(hurt);
        }

        private void ResetAnswers()
        {
            _caughtUntil = -9f;
            _caughtLeft = 0;
            _slippedAt = -9f;
            LetGoOfClash();
        }
    }

    /// <summary>Names, colours and lesson cards of the five answers. Engine-free apart from the colour type.</summary>
    public static class AnswerRules
    {
        /// <summary>How often an answer has to succeed before its word over an enemy becomes a plain sign.</summary>
        public const int LearnedAfter = 5;

        public static string Word(BattleAnswer a)
        {
            switch (a)
            {
                case BattleAnswer.Guard: return "GUARD";
                case BattleAnswer.Parry: return "PARRY";
                case BattleAnswer.Catch: return "CATCH";
                case BattleAnswer.Slip: return "SLIP";
                case BattleAnswer.Clash: return "CLASH";
                default: return "";
            }
        }

        public static Color Tint(BattleAnswer a)
        {
            switch (a)
            {
                case BattleAnswer.Guard: return new Color(0.86f, 0.9f, 0.95f);
                case BattleAnswer.Parry: return new Color(1f, 0.86f, 0.42f);
                case BattleAnswer.Catch: return new Color(0.5f, 1f, 0.72f);
                case BattleAnswer.Slip: return new Color(0.55f, 0.85f, 1f);
                case BattleAnswer.Clash: return new Color(1f, 0.58f, 0.92f);
                default: return Color.white;
            }
        }

        public static string Lesson(BattleAnswer a)
        {
            switch (a)
            {
                case BattleAnswer.Guard: return "answer.guard";
                case BattleAnswer.Parry: return "answer.parry";
                case BattleAnswer.Catch: return "answer.catch";
                case BattleAnswer.Slip: return "answer.slip";
                case BattleAnswer.Clash: return "answer.clash";
                default: return "";
            }
        }

        /// <summary>What an answer adds to the Bond bar (0 to 1). A plain guard adds a little, a clash the most.</summary>
        public static float Bond(BattleAnswer a, bool good)
        {
            if (!good) return 0.02f;
            switch (a)
            {
                case BattleAnswer.Guard: return 0.1f;
                case BattleAnswer.Parry: return 0.16f;
                case BattleAnswer.Catch: return 0.16f;
                case BattleAnswer.Slip: return 0.16f;
                case BattleAnswer.Clash: return 0.34f;
                default: return 0f;
            }
        }

        /// <summary>What a hit takes from the Bond bar: more for a heavy one.</summary>
        public static float Drain(float damage) { return Mathf.Clamp(damage * 0.004f, 0.03f, 0.12f); }
    }
}
