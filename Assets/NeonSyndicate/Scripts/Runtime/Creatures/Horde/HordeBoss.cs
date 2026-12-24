using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The one great enemy at the end of a breach. It wears the body of a creature, but the fight is its own: three moves,
    /// each shown by a sign before it lands and each with one best answer of the five, two of them made out of its swarm
    /// (it calls, eats, throws, lights, hides behind and rides through its own swarmers). While it acts the swarm gives
    /// way and does not bite; while it rests the swarm presses. At half health it changes once. Beaten, it turns to
    /// crystal, stands for a breath, and the tear takes the pieces.
    /// It runs before the swarm each frame, so what it does to swarmers is what the swarm then walks and draws.
    /// The numbers and the choice of moves are in HordeBossRules, the grown crystal in HordeBossLook.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed partial class HordeBoss : MonoBehaviour, IDamageFilter, ICrystalSign
    {
        public const string BodyTag = "horde_boss";

        private enum Stage { None, Enter, Rest, Prelude, Sign, Live, Fall, Gone }

        /// <summary>The boss that fights now, or null.</summary>
        public static HordeBoss Instance { get; private set; }

        /// <summary>The sign of the boss that fights now, for the answer letter on the screen (Hud.DrawExchange), or null.</summary>
        public static ICrystalSign Sign { get { return Instance != null && !Instance.Beaten && Instance.Body != null ? Instance : null; } }

        public CharacterBase Body { get; private set; }
        public int Tier;
        public HordeSwarm Swarm;
        /// <summary>True from the moment its health is gone.</summary>
        public bool Beaten { get; private set; }
        /// <summary>True once it has changed at half health.</summary>
        public bool Changed { get; private set; }
        /// <summary>Where the tear is: the pieces of the beaten boss fall into it. Begin sets it to where the boss stands.</summary>
        public Vector3 TearAt;
        /// <summary>Raised once when its health is gone (the fall still plays for a few seconds).</summary>
        public event Action<HordeBoss> Fell;

        private Creature _beast;
        private HordeBossRow _row;
        private HordeBossLook _look;
        private IDamageFilter _inner;
        private WarFamily _family;
        private Stage _stage;
        private float _strike, _clock, _rest, _t, _halfClock = -1f, _setOffAt, _owed;
        private int _move = -1, _last = -1, _errors, _turns, _forcedMove = -1;
        private HordeMove _m;
        private bool _raw, _listening, _bound;
        private readonly float[] _waits = new float[HordeBossRules.MovesEach];
        private readonly BossCrystal _crystal = new BossCrystal();
        private readonly BossCrystalMove _shot = new BossCrystalMove(), _own = new BossCrystalMove();
        private BossCrystalMove _forced;

        public static string Name(int tier) { return HordeBossRules.Name(tier); }

        public static WarFamily Family(int tier) { return HordeBossRules.Family(tier); }

        /// <summary>The crystal family it has now (The Tear Itself turns through all four).</summary>
        public WarFamily FamilyNow { get { return _family; } }

        /// <summary>Its health from 1 to 0.</summary>
        public float HealthShare
        {
            get { return Body != null && Body.Health != null ? Mathf.Clamp01(Body.Health.Health / Mathf.Max(1f, Body.Health.MaxHealth)) : 0f; }
        }

        /// <summary>The radius of its body.</summary>
        private float Wide { get { return _beast != null ? _beast.Radius : Body != null ? Mathf.Max(0.5f, Body.BodyRadius) : 1f; } }

        private float Tall { get { return _beast != null ? _beast.Size : Body != null ? Mathf.Max(1f, Body.BodyHeight) : 2f; } }

        /// <summary>Forgets the boss of the last game and its voices. Call from the hub that resets the horde.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            HordeBossSounds.ResetStatics();
            HordeBossLook.ResetStatics();
        }

        // ================================================================== begin and end

        /// <summary>
        /// The fight begins: body is the creature it wears (HordeBoss.SpawnBody makes the right one), tier 1 to 5, swarm the
        /// swarm of its breach (may be null: then it fights with its own body only).
        /// </summary>
        public void Begin(CharacterBase body, int tier, HordeSwarm swarm)
        {
            Unbind();
            Body = body;
            Tier = Mathf.Clamp(tier, 1, HordeRules.Tiers);
            Swarm = swarm;
            _beast = body as Creature;
            _row = HordeBossRules.Row(Tier);
            _family = _row.Family;
            _strike = HordeBossRules.Strike(Tier);
            Beaten = false;
            Changed = false;
            _clock = 0f;
            _halfClock = -1f;
            _turns = 0;
            _errors = 0;
            _move = _last = _forcedMove = -1;
            _m = null;
            _forced = null;
            _owed = 0f;
            _setOffAt = 0f;
            for (int i = 0; i < _waits.Length; i++) _waits[i] = 0f;
            if (body == null || body.Health == null)
            {
                _stage = Stage.None;
                return;
            }
            TearAt = body.transform.position;
            Instance = this;
            enabled = true;
            if (_beast != null)
            {
                _beast.HordeBegin(Poses(_row), _row.Hold);
                // Its balance breaks a handful of times in a fight, not at every blow.
                _beast.MaxPoise = body.Health.MaxHealth * HordeBossRules.PoiseShare;
                _beast.Poise = _beast.MaxPoise;
            }
            _inner = body.Health.Filter;
            if (ReferenceEquals(_inner, this)) _inner = _beast;
            body.Health.Filter = this;
            body.Health.Damaged += OnDamaged;
            body.Health.Died += OnDied;
            BattleHooks.SetOff += OnSetOff;
            BattleHooks.Answered += OnAnswered;
            if (Swarm != null) Swarm.Fallen += OnFallen;
            _bound = true;
            try { _look = _beast != null ? HordeBossLook.Dress(_beast, Tier, _family) : null; }
            catch (Exception e) { Log.Exception("Horde boss look", e); _look = null; }
            Enter();
        }

        /// <summary>The poses of the body: one for each move, and a roar. They hit nothing.</summary>
        private static CreatureAttack[] Poses(HordeBossRow row)
        {
            CreatureAttack[] a = new CreatureAttack[row.Moves.Length + 1];
            for (int i = 0; i < row.Moves.Length; i++)
            {
                HordeMove m = row.Moves[i];
                a[i] = Pose(m.Name, m.Pose, m.Prelude + m.Sign, m.Act == HordeAct.Ride ? 0.6f : 0.3f);
            }
            a[row.Moves.Length] = Pose("Roar", CreatureAction.Roar, 0.5f, 0.7f);
            return a;
        }

        private static CreatureAttack Pose(string name, CreatureAction action, float windup, float active)
        {
            return new CreatureAttack
            {
                Name = name, Action = action, Shape = AttackShape.Call, Windup = windup, Active = active, Recovery = 0.4f, Cooldown = 0f,
                Damage = 0f, MinRange = 0f, MaxRange = 0f, Reach = 0f, Weight = 0f, Force = 0f, Melee = false, Flags = DamageFlags.None
            };
        }

        private void Unbind()
        {
            if (!_bound) return;
            _bound = false;
            BattleHooks.SetOff -= OnSetOff;
            BattleHooks.Answered -= OnAnswered;
            if (Swarm != null) Swarm.Fallen -= OnFallen;
            if (Body != null && Body.Health != null)
            {
                Body.Health.Damaged -= OnDamaged;
                Body.Health.Died -= OnDied;
                if (ReferenceEquals(Body.Health.Filter, this)) Body.Health.Filter = _inner;
            }
        }

        /// <summary>
        /// The breach folds before the boss is beaten (the player left, a load, the title): everything of it goes at once,
        /// without a reward and without a show.
        /// </summary>
        public void Fold()
        {
            try { StopMove(); EndCourt(false); DropZones(); }
            catch (Exception e) { Log.Exception("Horde boss fold", e); }
            Unbind();
            if (_look != null) { _look.Remove(); _look = null; }
            if (Swarm != null) Swarm.Angry = true;
            if (Body != null && !Beaten)
            {
                if (_beast != null) _beast.Despawn(true);
                else Destroy(Body.gameObject);
            }
            else if (Body != null && _stage == Stage.Fall) Destroy(Body.gameObject);
            Body = null;
            _beast = null;
            _stage = Stage.Gone;
            if (Instance == this) Instance = null;
            enabled = false;
        }

        private void OnDestroy()
        {
            try { StopMove(); EndCourt(false); DropZones(); }
            catch (Exception) { }
            Unbind();
            if (_look != null) { _look.Remove(); _look = null; }
            if (Instance == this) Instance = null;
        }

        // ================================================================== every frame

        private void Update()
        {
            if (_stage == Stage.None || _stage == Stage.Gone) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || !Game.IsPlaying) return;
            dt = Mathf.Min(dt, 0.05f);
            if (Body == null)
            {
                // The body went without telling (a clean-up from outside).
                if (_stage == Stage.Fall) { _stage = Stage.Gone; enabled = false; return; }
                Fold();
                return;
            }
            try { Frame(dt); }
            catch (Exception e)
            {
                Log.Exception("Horde boss", e);
                // One broken move may not break every frame after it: the move is dropped, and after three the boss only hunts.
                _errors++;
                try { StopMove(); } catch (Exception) { _m = null; _move = -1; _stage = Stage.Rest; }
                _rest = 1.5f;
                if (_errors >= 3 && _stage != Stage.Fall) { _stage = Stage.None; if (Swarm != null) Swarm.Angry = true; }
            }
        }

        private void LateUpdate()
        {
            // A rush looks where it goes, whatever the body's own brain wanted this frame.
            if (_faceWay && _beast != null && !Beaten && Body != null) _beast.HordeFace(_way);
            KeepApart();
            if (_look != null && Body != null)
            {
                float sign = 0f;
                if (_m != null && _stage == Stage.Sign) sign = _crystalOn ? Mathf.Clamp01(_ct / Mathf.Max(0.1f, _crystal.Sign)) : Mathf.Clamp01(_t / Mathf.Max(0.1f, _sign));
                else if (_m != null && _stage == Stage.Prelude) sign = 0.3f;
                _look.Tick(Time.deltaTime, _load, sign, Changed);
            }
        }

        /// <summary>Nobody ends up inside the boss or on its back: who stands where its body is gets moved out to the side.</summary>
        private void KeepApart()
        {
            PlayerController p = Game.Player;
            if (p == null || Body == null || Beaten || p.IsDead || p.InVehicle || p.Controller == null || !p.Controller.enabled) return;
            Vector3 feet = Body.transform.position, d = MathUtil.Flat(p.transform.position - feet);
            float need = Wide * 0.75f + 0.4f;
            if (d.sqrMagnitude >= need * need || p.transform.position.y > feet.y + Tall * 0.85f) return;
            Vector3 side = Vector3.Cross(Vector3.up, MathUtil.Flat(Body.transform.forward).normalized);
            if (Vector3.Dot(side, d) < 0f) side = -side;
            Vector3 way = d.sqrMagnitude > 0.2f ? (d.normalized + side).normalized : side;
            if (way.sqrMagnitude < 0.1f) way = Vector3.right;
            p.Controller.Move(way * Mathf.Min(need - d.magnitude, 14f * Time.deltaTime));
        }

        private void Frame(float dt)
        {
            if (_stage == Stage.Fall) { TickFall(dt); return; }
            if (Beaten) return;
            _clock += dt;
            for (int i = 0; i < _waits.Length; i++) if (_waits[i] > 0f) _waits[i] -= dt;
            _load = Mathf.MoveTowards(_load, 0f, dt * 0.12f);
            if (_beast != null) _beast.HordeHold();
            PayOwed();
            TickCourt(dt);
            PlayerController p = Game.Player;
            TickZones(p, dt);
            if (Tier == HordeRules.Tiers) TickTurn();
            TickHalf();
            if (p == null || p.IsDead || p.Combat == null)
            {
                if (_m != null) StopMove();
                Angry(true);
                return;
            }
            bool reels = _beast != null && _beast.IsStaggered;
            if (reels && _m != null)
            {
                // Its balance broke in the middle of a move: the move is lost.
                StopMove();
                _rest = Mathf.Max(_rest, 0.6f);
            }
            switch (_stage)
            {
                case Stage.Enter:
                    Angry(false);
                    _t += dt;
                    if (_t >= HordeBossRules.Enters) { _stage = Stage.Rest; _rest = 0.8f; }
                    break;
                case Stage.Rest:
                    Angry(true);
                    if (reels) break;
                    _rest -= dt;
                    if (_rest <= 0f) Choose(p);
                    break;
                case Stage.Prelude:
                case Stage.Sign:
                case Stage.Live:
                    Angry(false);
                    TickMove(p, dt);
                    break;
            }
        }

        /// <summary>While the boss acts the swarm does not bite; while it rests the swarm presses.</summary>
        private void Angry(bool on)
        {
            if (Swarm != null && Swarm.Angry != on) Swarm.Angry = on;
        }

        private void Enter()
        {
            _stage = Stage.Enter;
            _t = 0f;
            _rest = 0f;
            Vector3 feet = Body.transform.position;
            if (_beast != null) _beast.HordePose(_row.Moves.Length);
            HordeBossSounds.Play(HordeBossSounds.Clip.Enter, _family, Body.ChestPosition, 1f, 1f);
            BattleFx.Ring(_family, feet + Vector3.up * 0.1f, Vector3.up, 0.6f, Wide + 7f, 0.3f, 0.9f, false);
            BattleFx.Glint(Body.ChestPosition, _family, 5f, 16f, 0.6f);
            if (Swarm != null) Swarm.BossGiveWay(feet, Wide + 5f, 7f, _held, 0);
            if (Game.Cam != null) Game.Cam.Shake(0.5f);
            if (Game.Hud != null) Game.Hud.CombatText(_row.Name, BattleFx.Hot(_family));
        }

        /// <summary>The distance from the edge of its body to him, flat.</summary>
        private float Edge(PlayerController p)
        {
            return Mathf.Max(0f, MathUtil.FlatDistance(p.transform.position, Body.transform.position) - Wide - 0.4f);
        }

        private void Choose(PlayerController p)
        {
            if (_forced != null)
            {
                // The change at half health owes a blow (the ring of The Tear Itself when it turns).
                BossCrystalMove f = _forced;
                _forced = null;
                _m = _row.Moves[0];
                _move = -1;
                BeginExtra(f);
                return;
            }
            int i = _forcedMove >= 0 ? _forcedMove : HordeBossRules.Pick(Tier, Edge(p), Swarm != null ? Swarm.Alive : 0, _last, _waits, UnityEngine.Random.value);
            _forcedMove = -1;
            StartMove(Mathf.Clamp(i, 0, _row.Moves.Length - 1), p);
        }

        // ================================================================== being hit

        /// <summary>
        /// Every hit on it: the creature's own rules first, then the wheel of four, the size of the fight, the ward of a
        /// court, and the cap that keeps any one hit from ending it.
        /// </summary>
        public bool FilterDamage(ref DamageInfo info)
        {
            if (_inner != null && !ReferenceEquals(_inner, this) && !_inner.FilterDamage(ref info)) return false;
            if (Beaten || Body == null || Body.Health == null) return false;
            if (_raw) return true;
            float ward = _courtUp ? HordeBossRules.CourtTaken : 1f;
            if (ward < 1f && _ward != null) _ward.Hit(info.Point);
            bool wheel = info.HasFamily && !(info.FromPlayer && LootGauntlets.NeverWeak(info.Family) && GauntletRules.Beats(_family) == info.Family);
            info.Amount = HordeBossRules.HitOn(Tier, info.Amount, Body.Health.MaxHealth, wheel, info.Family, _family, ward);
            if (wheel)
            {
                // Its balance follows the wheel too: the creature reads Poise for a blow of the hands and adds it for a power.
                float f = HordeBossRules.BalanceOn(true, info.Family, _family);
                if (info.Type == DamageType.Melee) info.Poise = (info.Poise > 0f ? info.Poise : info.Amount * 0.5f) * f;
                else if (info.Type == DamageType.Power) info.Poise = info.Poise * f + info.Amount * 0.6f * (f - 1f);
            }
            return true;
        }

        private void OnDamaged(DamageInfo info)
        {
            // A charged hit into its great blow starts the clash.
            if (_crystalOn) _crystal.Struck(info);
            if (_look != null) _look.Hurt();
        }

        private void OnDied(DamageInfo info)
        {
            if (Beaten) return;
            try { BeginFall(info); }
            catch (Exception e)
            {
                Log.Exception("Horde boss fall", e);
                Beaten = true;
                _stage = Stage.Gone;
            }
            if (Fell != null)
            {
                try { Fell(this); }
                catch (Exception e) { Log.Exception("Horde boss fell", e); }
            }
        }

        /// <summary>
        /// A mark set off on it: a share of its health on top, it reels, the move it was making is lost, the ward of a court
        /// breaks, and the blast jumps on into its swarm.
        /// </summary>
        private void OnSetOff(CharacterBase target, WarFamily mark, WarFamily by, BattleSource source)
        {
            if (target == null || target != Body || Beaten || _stage == Stage.Fall) return;
            if (_clock < _setOffAt) return;
            _setOffAt = _clock + HordeBossRules.SetOffAgain;
            // This arrives in the middle of a hit: the damage is paid in the next frame.
            _owed += Body.Health.MaxHealth * HordeBossRules.SetOffShare * GauntletRules.HealthFactor(by, _family);
            _owedBy = by;
        }

        private WarFamily _owedBy;

        private void PayOwed()
        {
            if (_owed <= 0f) return;
            float amount = _owed;
            _owed = 0f;
            WarFamily by = _owedBy;
            Vector3 chest = Body.ChestPosition, feet = Body.transform.position;
            if (_m != null) StopMove();
            if (_courtUp) EndCourt(true);
            if (_beast != null) _beast.Stagger(HordeBossRules.SetOffReels);
            _rest = Mathf.Max(_rest, 0.4f);
            BattleFx.Ring(by, feet + Vector3.up * 0.15f, Vector3.up, Wide, Wide + 8f, 0.3f, 0.55f, false);
            BattleFx.Shards(by, chest, Vector3.up, 9f, 1f, 0.3f, 0.9f, 18);
            BattleFx.Glint(chest, by, 7f, 18f, 0.35f);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, by, chest, 1f, 0.8f);
            CombatDirector.HitStop(0.09f);
            if (Game.Cam != null) Game.Cam.Shake(0.7f);
            if (_look != null) _look.Hurt();
            // The blast jumps on through the crowd around it.
            if (Swarm != null) Swarm.Chain(chest, by, 6);
            PlayerController p = Game.Player;
            DamageInfo info = DamageInfo.Make(amount, chest, Vector3.up, p != null ? p.gameObject : null, DamageType.Power);
            info.HasFamily = true;
            info.Family = by;
            _raw = true;
            try { Body.Health.TakeDamage(info); }
            finally { _raw = false; }
        }

        /// <summary>The Hollow Maw after half: every swarmer that dies near it feeds it.</summary>
        private void OnFallen(int kind, Vector3 at, bool mine)
        {
            if (Beaten || Body == null || !Changed || Tier != 3 || Body.Health == null) return;
            if (MathUtil.FlatDistance(at, Body.transform.position) > HordeBossRules.StarvedReach + Wide) return;
            Body.Health.Heal(Body.Health.MaxHealth * HordeBossRules.StarvedHeals);
            Vector3 mouth = Mouth();
            BattleFx.Motes(_family, at + Vector3.up * 0.5f, (mouth - at).normalized, 12f, 0.2f, 0.14f, 0.5f, 4);
            _load = Mathf.Min(1f, _load + 0.15f);
        }

        private void OnAnswered(BattleAnswer a, CharacterBase attacker, WarFamily f)
        {
            // Only what he answered while one of its own blows touched him, and only the answer that blow asks for.
            if (_listening && _m != null && a == _m.Best && attacker == Body) _answered = a;
        }

        // ================================================================== half health and the turning tear

        private void TickHalf()
        {
            if (Changed || HealthShare > HordeBossRules.HalfAt || Body.IsDead) return;
            Changed = true;
            _halfClock = _clock;
            if (_m != null) StopMove();
            Vector3 feet = Body.transform.position, chest = Body.ChestPosition;
            if (_beast != null) _beast.HordePose(_row.Moves.Length);
            _stage = Stage.Rest;
            _rest = 1.6f;
            HordeBossSounds.Play(HordeBossSounds.Clip.Half, _family, chest, 1f, 1f);
            BattleFx.Ring(_family, feet + Vector3.up * 0.15f, Vector3.up, Wide, Wide + 10f, 0.35f, 0.8f, false);
            BattleFx.Shards(_family, chest, Vector3.up, 10f, 1f, 0.34f, 1.1f, 24);
            BattleFx.Glint(chest, _family, 8f, 20f, 0.5f);
            CombatDirector.HitStop(0.07f);
            if (Game.Cam != null) Game.Cam.Shake(0.8f);
            if (Swarm != null) Swarm.BossGiveWay(feet, Wide + 9f, 9f, _held, 0);
            if (_look != null) _look.Half();
            if (Game.Hud != null) Game.Hud.CombatText(_row.HalfName, BattleFx.Hot(_family));
            // Each boss answers its change with the move that shows it.
            if (Tier == 2) _forcedMove = 0;
            else if (Tier == 4) _forcedMove = 2;
            else if (Tier == 1) _forcedMove = 1;
        }

        /// <summary>The Tear Itself turns to the next crystal family, faster after half; after half every turn owes a ring.</summary>
        private void TickTurn()
        {
            int turns = HordeBossRules.TearTurns(_clock, _halfClock);
            if (turns == _turns) return;
            _turns = turns;
            _family = HordeBossRules.TearFamily(turns);
            Vector3 chest = Body.ChestPosition;
            HordeBossSounds.Play(HordeBossSounds.Clip.Turn, _family, chest, 0.9f, 1f);
            BattleFx.Ring(_family, chest, Vector3.up, 0.4f, Wide + 3f, 0.22f, 0.5f, false);
            BattleFx.Glint(chest, _family, 5f, 14f, 0.4f);
            if (_look != null) _look.Tint(_family);
            if (Changed) _forced = _row.HalfBlow;
        }

        // ================================================================== the sign over its head

        public bool CrystalSign(out BattleAnswer best, out float run, out float left)
        {
            best = BattleAnswer.None;
            run = 0f;
            left = -1f;
            if (Beaten || Body == null || _m == null) return false;
            if (_crystalOn) return _crystal.CrystalSign(out best, out run, out left);
            if (_stage != Stage.Sign && !(_stage == Stage.Live && _m.Act == HordeAct.Ride && !_passed)) return false;
            left = OwnLeft();
            if (left < 0f) return false;
            best = _m.Best;
            run = Mathf.Clamp01(1f - left / Mathf.Max(0.1f, _sign));
            return true;
        }

        public Vector3 SignHead { get { return Body != null ? Body.HeadPosition + Vector3.up * 0.6f : transform.position; } }

        public Vector3 SignChest { get { return Body != null ? Body.ChestPosition : transform.position; } }

        /// <summary>Where swarmers go to be eaten, and where its breath and its bolts begin.</summary>
        private Vector3 Mouth()
        {
            if (_look != null && _look.Core != null && Tier == 1) return _look.Core.position;
            if (_beast != null && _beast.CRig != null && _beast.CRig.MouthPoint != null) return _beast.CRig.MouthPoint.position;
            return Body.HeadPosition;
        }
    }
}
