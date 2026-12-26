using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// People who fight with crystal. The first time a crew fighter, a warden or a mission enemy meets somebody in a fight
    /// it takes the crystal of its family (LookPower.CrewOf) and becomes a striker, a caster, a warder or a handler
    /// (CrewRules). Its gun goes away. Every attack shows a sign first, and only two of them press the player at once.
    /// </summary>
    public sealed partial class NpcController
    {
        /// <summary>He follows his enemy with his aim for this share of the sign, then he is committed.</summary>
        private const float FollowShare = 0.62f;

        private bool _crewAsked, _crewOn, _crewLanded, _crewClash, _crewWind, _crewStrikesBack, _crewStood;
        private float _crewSteady;
        private CrewLook _crewLook;
        private CrewWard _crewWard;
        private CrewMove[] _crewMoves;
        private float[] _crewReady;
        private int _crewNow = -1, _crewBlow, _crewBlowOf = -1, _crewRank, _crewShots;
        private float _crewT, _crewTell, _crewTick, _crewInsideAt = -9f, _crewNearAt, _crewAway, _crewBack;
        private Vector3 _crewAt, _crewWay;
        private float _crewReach;
        private TellMark _crewMark, _crewFlare;
        private BeamLook _crewBeam;
        private NpcController _crewAlly;
        private CharacterBase _crewBeast;
        private WeaponId _crewGun = WeaponId.Fists;
        private Collider[] _crewNearBy;
        private RaycastHit[] _crewRay;
        private bool _crewFar;
        private readonly System.Collections.Generic.List<CharacterBase> _crewHurt = new System.Collections.Generic.List<CharacterBase>(6);

        /// <summary>True once this person fights with crystal.</summary>
        public bool FightsWithCrystal { get { return _crewOn; } }
        public CrewKind CrewKind { get; private set; }
        public WarFamily CrewFamily { get; private set; }

        /// <summary>The Warden of the Veilwell takes another crystal in the middle of the fight: moves, body crystal and marks follow.</summary>
        internal void CrewTurn(WarFamily family)
        {
            if (_crewMoves == null || family == CrewFamily) return;
            CancelCrew();
            CrewFamily = family;
            _crewMoves = CrewRules.Moves(CrewKind, family, CrewRank);
            _crewReady = new float[_crewMoves.Length];
            _crewLook = BattleFx.Crew(this, family, (int)CrewKind);
        }
        /// <summary>0 an ordinary fighter, 1 an elite, 2 a champion or captain.</summary>
        public int CrewRank { get { return _crewRank; } }
        public CrewWard Ward { get { return _crewWard; } }
        /// <summary>The handler's beast, or null.</summary>
        public CharacterBase CrewBeast { get { return _crewBeast; } }

        // ================================================================== becoming a crystal fighter

        private bool CrystalFighter()
        {
            if (_crewAsked) return _crewOn && EncounterRole == null;
            _crewAsked = true;
            if (IsCreature || Pacifist || EncounterRole != null || Health == null || Rig == null) return false;
            if (Role != NpcRole.Gang && Role != NpcRole.Enemy && Role != NpcRole.Police && Role != NpcRole.Swat) return false;
            _crewOn = true;
            // Somebody who shoots from far away keeps his place and throws his bolts farther.
            _crewFar = Weapons.Current != null && Weapons.Current.Slot == WeaponSlot.Sniper;
            BeginCrystal(FamilyOfFighter(), PickKind(), IsChampion || HasCrystalRole04F ? 2 : Elite ? 1 : 0);
            return true;
        }

        /// <summary>Makes this person a crystal fighter of a chosen kind, family and rank (the Proving Ring, the first duel, the fight tester).</summary>
        public void FightAs(CrewKind kind, WarFamily family, int rank)
        {
            if (_crewAsked || IsCreature || Health == null || Rig == null) return;
            _crewAsked = _crewOn = true;
            BeginCrystal(family, kind, Mathf.Clamp(rank, 0, 2));
        }

        private void BeginCrystal(WarFamily family, CrewKind kind, int rank)
        {
            CrewFamily = family;
            CrewKind = kind;
            _crewRank = rank;
            _crewMoves = CrewRules.Moves(kind, family, rank);
            _crewReady = new float[_crewMoves.Length];
            _crewNearBy = new Collider[32];
            _crewRay = new RaycastHit[16];
            // An ordinary fighter opens soon: he lasts only a few seconds, and one attack of his belongs into every fight.
            for (int i = 0; i < _crewReady.Length; i++) _crewReady[i] = Time.time + Random.Range(0f, _crewMoves[i].Wait * (_crewRank == 0 ? 0.15f : 0.6f));
            _nextAttackAt = Mathf.Max(_nextAttackAt, Time.time + Random.Range(0.3f, 1.1f));
            // The gun goes away: his hands are crystal now. He may still leave it behind when he falls.
            if (Weapons.Current != null && Weapons.Current.Id != WeaponId.Fists)
            {
                _crewGun = Weapons.Current.Id;
                if (!Weapons.Inventory.Owned.Contains(WeaponId.Fists)) Weapons.Inventory.Give(WeaponId.Fists, 0);
                Weapons.Inventory.Select(WeaponId.Fists);
                Weapons.RefreshModel();
            }
            float k = CrewRules.Health(CrewKind, _crewRank);
            Health.MaxHealth *= k;
            Health.Health *= k;
            // The older leaders had a guard of their own that came and went by the clock. The new ward takes its place.
            NpcWard04F old = GetComponent<NpcWard04F>();
            if (old != null)
            {
                old.enabled = false;
                if (ReferenceEquals(Health.Filter, old)) Health.Filter = null;
                Anim.Guard = 0f;
            }
            _crewWard = CrewWard.Attach(this);
            if (_crewRank > 0) _crewWard.Raise(CrewRules.WardPool(_crewRank));
            _crewLook = BattleFx.Crew(this, CrewFamily, (int)CrewKind);
            CrewStance();
        }

        /// <summary>He stands and strikes like the crystal of his crew: the first form of its family, a captain like the third (maul, spear, hook, fans).</summary>
        private void CrewStance() { Anim.Form1 = 1 + (int)CrewFamily + (_crewRank == 2 ? 8 : 0); }

        /// <summary>
        /// He has been down or reeling a moment ago: an elite or captain stands firm now, whatever hits him. The very first
        /// attack of an ordinary fighter stands firm too (hits still hurt), so there is something to answer in every fight.
        /// </summary>
        private bool CrewSteady { get { return _crewOn && (_crewRank > 0 ? Time.time < _crewSteady : CrewOpens); } }

        /// <summary>True while an ordinary fighter winds up the first attack of the fight, or the next one after an attack that was broken off.</summary>
        private bool CrewOpens
        {
            get
            {
                if (!_crewOn || _crewRank > 0 || _crewStood) return false;
                return _crewNow >= 0 ? !_crewLanded : _crewBlowOf >= 0 && _attack != null && _attackT <= _attack.Windup + 0.1f;
            }
        }

        /// <summary>He goes down or reels. When he is up again he answers at once with a pulse that makes room.</summary>
        private void CrewThrown(float seconds)
        {
            if (!_crewOn || _crewRank <= 0 || seconds < 1f) return;
            _crewSteady = Time.time + seconds + CrewRules.Steady(_crewRank);
            _crewStrikesBack = true;
        }

        /// <summary>He became an elite or a champion after he had put on his crystal: the attacks, the health and the ward of that rank.</summary>
        private void RankUp(int rank)
        {
            float k = CrewRules.Health(CrewKind, rank) / CrewRules.Health(CrewKind, _crewRank);
            Health.MaxHealth *= k;
            Health.Health *= k;
            CancelCrew();
            _crewRank = rank;
            CrewStance();
            _crewMoves = CrewRules.Moves(CrewKind, CrewFamily, rank);
            _crewReady = new float[_crewMoves.Length];
            for (int i = 0; i < _crewReady.Length; i++) _crewReady[i] = Time.time + Random.Range(0f, Mathf.Min(6f, _crewMoves[i].Wait) * 0.6f);
            if (_crewWard != null) _crewWard.Raise(CrewRules.WardPool(rank));
        }

        /// <summary>The crystal his crew wears. Wardens carry glass; hunters without a street share the crystal of the place they come from.</summary>
        private WarFamily FamilyOfFighter()
        {
            if (Role == NpcRole.Police || Role == NpcRole.Swat) return WarFamily.Glass;
            switch (LookPower.CrewOf(this))
            {
                case "ember": return WarFamily.Ember;
                case "storm": return WarFamily.Storm;
                case "void": return WarFamily.Void;
                case "glass": return WarFamily.Glass;
            }
            Vector3 p = transform.position;
            return (WarFamily)(Mathf.Abs(Mathf.FloorToInt(p.x / 90f) * 7 + Mathf.FloorToInt(p.z / 90f) * 3) & 3);
        }

        private CrewKind PickKind()
        {
            if (HasCrystalRole04F)
            {
                if (CrystalRole04F == CrystalNpcRole04F.WardSentinel) return CrewKind.Warder;
                return CrystalRole04F == CrystalNpcRole04F.BladeWarden || CrystalRole04F == CrystalNpcRole04F.RiftDuelist ? CrewKind.Striker : CrewKind.Caster;
            }
            if (Weapons.Current != null && Weapons.Current.Slot == WeaponSlot.Sniper) return CrewKind.Caster;
            int strikers = 0, casters = 0, warders = 0, handlers = 0, beasts = 0;
            for (int i = 0; i < All.Count; i++)
            {
                NpcController n = All[i];
                if (n == null || n == this || !n._crewOn || n.IsDead || n._crewMoves == null) continue;
                if (n.CrewKind == CrewKind.Handler) beasts++;
                if (!SameSide(n) || MathUtil.FlatSqrDistance(n.transform.position, transform.position) > 40f * 40f) continue;
                switch (n.CrewKind)
                {
                    case CrewKind.Striker: strikers++; break;
                    case CrewKind.Caster: casters++; break;
                    case CrewKind.Warder: warders++; break;
                    default: handlers++; break;
                }
            }
            bool beast = Game.Creatures != null && beasts < 2 && Target != null && Target.IsPlayer && !Elite;
            return CrewRules.Next(strikers, casters, warders, handlers, beast, Random.value);
        }

        // ================================================================== the fight

        /// <summary>The fight of a crystal fighter. False when this person does not fight with crystal.</summary>
        private bool UpdateCrystalFight(float dt, Vector3 targetPos, Vector3 flatTo, float dist, out float speed)
        {
            speed = 0f;
            if (!CrystalFighter()) return false;
            Anim.Aiming = false;
            Anim.Hold = Weapons.Current != null ? Weapons.Current.Hold : HoldType.None;
            Anim.HoldBlade = Anim.TwoHanded = false;
            int rank = IsChampion || HasCrystalRole04F ? 2 : Elite ? 1 : 0;
            if (rank > _crewRank) RankUp(rank);
            _meleeReady = true;
            if (_crewClash)
            {
                FaceTowards(targetPos, dt);
                Anim.CrystalCast04G = 1f;
                _hasGoal = false;
                return true;
            }
            if (_attack != null)
            {
                speed = UpdateNpcAttack(dt, Weapons.Current, targetPos);
                if (_attack == null) BlowDone(dist);
                return true;
            }
            if (_crewNow >= 0)
            {
                speed = UpdateCrewMove(dt, targetPos, flatTo, dist);
                return true;
            }
            if (Anim.CrystalCast04G > 0f) Anim.CrystalCast04G = Mathf.MoveTowards(Anim.CrystalCast04G, 0f, dt * 3f);
            if (_crewStrikesBack)
            {
                _crewStrikesBack = false;
                _nextAttackAt = Mathf.Min(_nextAttackAt, Time.time);
                for (int i = 0; i < _crewMoves.Length; i++) if (_crewMoves[i].Act == CrewAct.Pulse) _crewReady[i] = Time.time;
            }
            bool vsPlayer = Target.IsPlayer;
            if (!_hasLos || dist > (_crewFar ? 64f : 28f))
            {
                CombatDirector.ReleaseMeleeToken(this);
                _goal = _hasLos || _lastSeen < 0f || Time.time - _lastSeen < 5f ? Target.transform.position : _lastKnown;
                _hasGoal = true;
                speed = dist > 6f ? RunSpeed : WalkSpeed * 1.6f;
                return true;
            }
            FaceTowards(targetPos, dt);
            bool away = Target.InVehicle || Mathf.Abs(Target.transform.position.y - transform.position.y) > 2.2f;
            _crewAway = away ? _crewAway + dt : 0f;
            // Wards and calls to the beast press nobody: they need no turn.
            int pick = PickMove(dist, true, away);
            if (pick >= 0)
            {
                BeginMove(pick, TellOf(_crewMoves[pick]), targetPos);
                return true;
            }
            bool ready = Time.time >= _nextAttackAt && (!vsPlayer || TryMeleeTokenH8S());
            if (ready)
            {
                pick = PickMove(dist, false, away);
                if (pick >= 0)
                {
                    float tell = TellOf(_crewMoves[pick]);
                    if (!vsPlayer || CombatCadenceH8S.Fits(this, tell))
                    {
                        BeginMove(pick, tell, targetPos);
                        return true;
                    }
                    CombatDirector.ReleaseMeleeToken(this);
                    _cadenceRetryAtH8S = Time.time + CombatCadenceH8S.RetrySeconds;
                }
                else if (!away && dist > 2.4f && ClosesIn && Time.time - _crewNearAt < 4f)
                {
                    // His turn: he comes at his enemy.
                    _goal = Target.transform.position;
                    _hasGoal = true;
                    speed = dist > 5f ? RunSpeed : WalkSpeed * 2.1f;
                    return true;
                }
                else
                {
                    CombatDirector.ReleaseMeleeToken(this);
                    _nextAttackAt = Time.time + 0.4f;
                }
            }
            else _crewNearAt = Time.time;
            speed = Wait(dt, flatTo, dist);
            return true;
        }

        private bool ClosesIn { get { return CrewKind == CrewKind.Striker || _crewRank == 2; } }

        /// <summary>Circling at the distance his kind likes, stepping in and out.</summary>
        private float Wait(float dt, Vector3 flatTo, float dist)
        {
            _circleSwap -= dt;
            if (_circleSwap <= 0f)
            {
                _circleSwap = Random.Range(1.4f, 3.2f);
                if (Random.value < 0.45f) _circleDir = -_circleDir;
            }
            float near, far;
            CrewRules.Keep(CrewKind, _crewRank, out near, out far);
            Vector3 n = flatTo.normalized, side = MathUtil.RightOf(n) * _circleDir;
            bool stay = _crewFar || _crewAway > 0f;
            if (stay && dist > near)
            {
                // On a roof, or against somebody in a car, he keeps his place.
                _hasGoal = false;
                return 0f;
            }
            // He gives ground for a moment, never for ever: whoever comes close gets his fight.
            bool back = dist < near && _crewBack < CrewRules.MostRetreat;
            _crewBack = back ? _crewBack + dt : dist < near ? _crewBack : Mathf.Max(0f, _crewBack - dt * 0.35f);
            Vector3 radial = back ? -n : dist > far ? n : Vector3.zero;
            _goal = transform.position + side * 1.4f + radial * 2.2f;
            _hasGoal = true;
            return back && dist < near * 0.6f ? WalkSpeed * 1.7f : dist > far + 4f ? RunSpeed * 0.8f : WalkSpeed * 1.05f;
        }

        private float TellOf(CrewMove m) { return Mathf.Max(CrewRules.MinTell, m.Tell * CombatDirector.EnemyWindupScale); }

        /// <summary>The attack (or help) that fits this distance, by chance. Minus 1 when there is none.</summary>
        private int PickMove(float dist, bool help, bool away)
        {
            float sum = 0f;
            int best = -1;
            for (int i = 0; i < _crewMoves.Length; i++)
            {
                CrewMove m = _crewMoves[i];
                bool helps = m.Act == CrewAct.Ward || m.Act == CrewAct.Call;
                if (helps != help || Time.time < _crewReady[i] || dist < m.From || dist > (_crewFar && m.Act == CrewAct.Bolts ? 62f : m.To)) continue;
                float w;
                switch (m.Act)
                {
                    case CrewAct.Ward: _crewAlly = WhoNeedsWard(); w = _crewAlly != null ? 4f : 0f; break;
                    case CrewAct.Call: w = Game.Creatures != null && Target.IsPlayer ? 4f : 0f; break;
                    case CrewAct.Bolts: w = m.Far ? (away && _crewAway > 0.8f ? 4f : 0f) : 3f; break;
                    case CrewAct.Fan: w = 2.5f; break;
                    case CrewAct.Beam: w = away && Target.InVehicle ? 0f : 1.8f; break;
                    case CrewAct.Zone: w = away ? 0f : 2f; break;
                    case CrewAct.Pulse: w = away ? 0f : 4f; break;
                    case CrewAct.Surge: w = away ? 0f : 2f; break;
                    case CrewAct.Chain: w = away ? 0f : 3f; break;
                    default: w = away ? 0f : 2.5f; break;
                }
                if (w <= 0f) continue;
                sum += w;
                if (Random.value * sum <= w) best = i;
            }
            return best;
        }

        /// <summary>The friend nearby who has no ward and needs one most: first those at the enemy's throat, then himself.</summary>
        private NpcController WhoNeedsWard()
        {
            NpcController best = null;
            float score = float.MinValue;
            for (int i = 0; i < All.Count; i++)
            {
                NpcController n = All[i];
                if (n == null || n.IsDead || !n._crewOn || n._crewWard == null || n._crewWard.Up || n.State != NpcState.Fight || n != this && !SameSide(n)) continue;
                float d = MathUtil.FlatDistance(n.transform.position, transform.position);
                if (d > 18f) continue;
                float s = (n == this ? -6f : 0f) + (CombatDirector.HasMeleeToken(n) ? 4f : 0f) + (n.CrewKind == CrewKind.Striker ? 3f : 0f) - d * 0.1f + (1f - n.Health.Health / Mathf.Max(1f, n.Health.MaxHealth)) * 2f;
                if (s <= score) continue;
                score = s;
                best = n;
            }
            return best;
        }

        // ================================================================== blows with the gauntlets

        private static readonly MeleeAnim[][] BlowAnims =
        {
            new[] { MeleeAnim.SlashRight, MeleeAnim.SlashLeft, MeleeAnim.Overhead },
            new[] { MeleeAnim.Jab, MeleeAnim.Cross, MeleeAnim.Jab, MeleeAnim.Hook },
            new[] { MeleeAnim.Hook, MeleeAnim.Slam },
            new[] { MeleeAnim.SlashRight, MeleeAnim.SlashLeft, MeleeAnim.Thrust }
        };

        private void StartBlow(int index, int n)
        {
            CrewMove m = _crewMoves[index];
            _crewBlowOf = index;
            _crewBlow = n;
            bool last = n >= m.Count - 1;
            float scale = Mathf.Max(0.1f, CombatDirector.EnemyWindupScale);
            float tell = Mathf.Max(CrewRules.MinTell, (n == 0 ? m.Tell : m.Tell * 0.86f) * scale);
            MeleeAnim[] anims = BlowAnims[(int)CrewFamily];
            MeleeMove b = new MeleeMove
            {
                Name = m.Name, Kind = last && m.Count > 1 ? MoveKind.Heavy : MoveKind.Light, Anim = anims[n % anims.Length], Windup = tell / scale, Active = 0.14f, Recovery = last ? 0.6f : 0.14f,
                Damage = m.Damage * (last && m.Count > 1 ? 1.25f : 1f) / 18f, Poise = 1f, Range = 1.9f, Arc = 100f, Lunge = n == 0 ? 1.5f : 1f, Force = last ? 6.5f : 3f
            };
            StartNpcAttack(b);
            Anim.AttackMirror = (n & 1) == 1 && CrewFamily == WarFamily.Storm;
            Anim.FormSlot = (int)(last && m.Count > 1 ? FormSlot.Heavy : (FormSlot)((int)FormSlot.Light1 + Mathf.Min(n, 2)));
            if (!Target.IsPlayer) return;
            Transform hand = (n & 1) == 0 ? Rig.HandR : Rig.HandL;
            _crewFlare = BattleFx.Flare(hand, CrewFamily, last ? 0.3f : 0.22f, tell);
            if (last && m.Count > 1) _crewMark = BattleFx.Cone(transform.position, transform.forward, 2.6f, 50f, CrewFamily, tell);
            BattleSounds.Play(BattleSounds.Clip.Tell, CrewFamily, ChestPosition, n == 0 ? 0.6f : 0.4f, 1f + 0.08f * n);
            TeachAnswer(m.Best);
        }

        /// <summary>A blow is over: the next one of the chain follows while his enemy stands there.</summary>
        private void BlowDone(float dist)
        {
            if (_crewBlowOf < 0) return;
            CrewMove m = _crewMoves[_crewBlowOf];
            if (_crewBlow + 1 < m.Count && Target != null && !Target.IsDead && dist < 3.6f && !IsStaggered && (!Target.IsPlayer || CombatDirector.TryMeleeToken(this)))
            {
                StartBlow(_crewBlowOf, _crewBlow + 1);
                return;
            }
            _crewReady[_crewBlowOf] = Time.time + m.Wait;
            _crewStood = true;
            _crewBlowOf = -1;
            _crewSpoke = true;
            CombatDirector.ReleaseMeleeToken(this);
            _nextAttackAt = Time.time + CrewRules.Rest(Settings.Difficulty, _crewRank, Random.value);
        }

        /// <summary>Tells the damage of his blow which crystal it is and how it is best answered (CombatDirector.Strike).</summary>
        internal void MarkBlow(ref DamageInfo info)
        {
            info.Crew = true;
            info.HasFamily = true;
            info.Family = CrewFamily;
            info.Best = _crewBlowOf >= 0 && _crewMoves != null ? _crewMoves[_crewBlowOf].Best : BattleAnswer.Parry;
        }

        // ================================================================== everything else he does

        private void BeginMove(int index, float tell, Vector3 targetPos)
        {
            CrewMove m = _crewMoves[index];
            if (m.Act == CrewAct.Chain)
            {
                StartBlow(index, 0);
                return;
            }
            _crewNow = index;
            _crewT = 0f;
            _crewTell = tell;
            _crewTick = 0f;
            _crewLanded = false;
            _crewShots = 0;
            _crewInsideAt = -9f;
            _hasGoal = false;
            _crewHurt.Clear();
            bool seen = Target.IsPlayer || m.Damage <= 0f && MathUtil.FlatDistance(transform.position, Game.PlayerPosition) < 30f;
            Vector3 feet = transform.position, goal = Feet(Target);
            Vector3 way = MathUtil.Flat(goal - feet);
            float dist = way.magnitude;
            _crewWay = dist > 0.05f ? way / dist : transform.forward;
            _crewReach = Mathf.Clamp(dist + 1.6f, 3f, m.To + 2f);
            _crewAt = goal;
            if (seen)
            {
                switch (m.Act)
                {
                    case CrewAct.Slam:
                    case CrewAct.Zone: _crewMark = BattleFx.Ring(goal, m.Size, CrewFamily, tell); break;
                    case CrewAct.Rush:
                    case CrewAct.Grasp: _crewMark = BattleFx.Line(feet, feet + _crewWay * _crewReach, m.Size * 2f, CrewFamily, tell); break;
                    case CrewAct.Beam: _crewReach = m.To + 2f; _crewMark = BattleFx.Line(feet, feet + _crewWay * _crewReach, m.Size * 2f, CrewFamily, tell); break;
                    case CrewAct.Bolts: _crewMark = BattleFx.Line(feet, goal, 0.55f, CrewFamily, tell); break;
                    case CrewAct.Fan: _crewReach = Mathf.Min(m.To, dist + 3f); _crewMark = BattleFx.Cone(feet, _crewWay, _crewReach, 26f, CrewFamily, tell); break;
                    case CrewAct.Pulse: _crewMark = BattleFx.Ring(feet, m.Size, CrewFamily, tell); break;
                    case CrewAct.Surge: _crewMark = BattleFx.Cone(feet, _crewWay, m.Size + 1.2f, 58f, CrewFamily, tell); break;
                }
                bool big = m.Act == CrewAct.Surge || _crewRank == 2;
                _crewFlare = BattleFx.Flare(m.Act == CrewAct.Ward || m.Act == CrewAct.Call ? Rig.HandL : Rig.HandR, CrewFamily, big ? 0.38f : 0.27f, tell);
                BattleSounds.Play(big ? BattleSounds.Clip.TellBig : BattleSounds.Clip.Tell, CrewFamily, ChestPosition, big ? 0.9f : 0.65f, 1f);
                if (Target.IsPlayer) TeachAnswer(m.Best);
            }
            if (m.Act == CrewAct.Slam || m.Act == CrewAct.Rush || m.Act == CrewAct.Surge) WindUp(m.Act == CrewAct.Rush ? MeleeAnim.Thrust : MeleeAnim.Slam, m);
        }

        private void WindUp(MeleeAnim anim, CrewMove m)
        {
            _crewWind = true;
            float total = _crewTell + m.Live + 0.5f;
            Anim.AttackAnim = anim;
            Anim.AttackMirror = false;
            Anim.FormSlot = (int)(m.Act == CrewAct.Rush ? FormSlot.Dash : m.Act == CrewAct.Surge ? FormSlot.Finish : FormSlot.Heavy);
            Anim.AttackT = 0f;
            Anim.AttackWindup = _crewTell / total;
            Anim.AttackActive = m.Live / total;
        }

        /// <summary>The light of his crystal follows his arm while the blow is live.</summary>
        private void CrewSwing(float seconds)
        {
            if (!_crewOn || _crewLook == null) return;
            _crewLook.Swing(Anim.AttackMirror, seconds, _crewRank == 2 ? 1.4f : 1f);
            BattleSounds.FamilyPlay(FamilySound.Swing, CrewFamily, ChestPosition, 0.45f);
        }

        private static Vector3 Feet(CharacterBase c) { return c.InVehicle && c.CurrentVehicle != null ? c.CurrentVehicle.transform.position : c.transform.position; }

        private float UpdateCrewMove(float dt, Vector3 targetPos, Vector3 flatTo, float dist)
        {
            CrewMove m = _crewMoves[_crewNow];
            _crewT += dt;
            float tell = _crewTell, k = Mathf.Clamp01(_crewT / tell);
            if (_crewWind) Anim.AttackT = Mathf.Clamp01(_crewT / (tell + m.Live + 0.5f));
            else Anim.CrystalCast04G = Mathf.Clamp01(_crewT < tell ? k * 1.7f : 1f - (_crewT - tell - m.Live) * 2f);
            Anim.CrystalStyle04G = m.Act == CrewAct.Beam ? CrystalBehavior.PrismThread : CrystalBehavior.None;
            if (_crewLook != null) _crewLook.Flare(false, _crewT < tell ? k : 0.6f);
            if (_crewT < tell)
            {
                Aim(m, k, dt, targetPos);
                return 0f;
            }
            if (!_crewLanded)
            {
                _crewLanded = _crewStood = true;
                _crewMark = null;
                _crewFlare = null;
                if (_crewWind) CrewSwing(Mathf.Max(0.12f, m.Live));
                Land(m, targetPos);
                if (_crewNow < 0) return 0f;
            }
            _faceOverride = true;
            bool more = Live(m, dt, targetPos);
            if (_crewNow < 0) return 0f;
            if (!more && _crewT >= tell + m.Live + (m.Act == CrewAct.Surge || m.Act == CrewAct.Slam ? 0.5f : 0.28f)) EndMove(true);
            return 0f;
        }

        /// <summary>The sign: he follows his enemy at first, then he has to stand by his aim.</summary>
        private void Aim(CrewMove m, float k, float dt, Vector3 targetPos)
        {
            bool line = m.Act == CrewAct.Rush || m.Act == CrewAct.Grasp || m.Act == CrewAct.Beam || m.Act == CrewAct.Bolts || m.Act == CrewAct.Fan;
            if (k < FollowShare || m.Act == CrewAct.Bolts && k < 0.85f)
            {
                FaceTowards(targetPos, dt);
                Vector3 goal = Feet(Target), way = MathUtil.Flat(goal - transform.position);
                if (way.sqrMagnitude > 0.01f) _crewWay = way.normalized;
                if (line)
                {
                    if (m.Act == CrewAct.Rush || m.Act == CrewAct.Grasp) _crewReach = Mathf.Clamp(way.magnitude + 1.6f, 3f, m.To + 2f);
                    if (_crewMark != null && _crewMark.Live) _crewMark.Aim(transform.position, m.Act == CrewAct.Bolts ? goal : transform.position + _crewWay * _crewReach);
                }
                else if (m.Act == CrewAct.Slam || m.Act == CrewAct.Zone)
                {
                    // A little ahead of a runner, so standing still or running straight on is no answer.
                    Vector3 lead = MathUtil.Flat(Target.Velocity) * (_crewTell * (1f - k) * 0.35f);
                    _crewAt = goal + Vector3.ClampMagnitude(lead, 2.2f);
                    if (_crewMark != null && _crewMark.Live) _crewMark.Aim(_crewAt, _crewAt);
                }
            }
            else _faceOverride = true;
            _forced = true;
            _forcedVel = Vector3.zero;
            if (m.Act == CrewAct.Slam && _crewT > _crewTell - 0.38f)
            {
                Vector3 to = MathUtil.Flat(_crewAt - transform.position);
                float left = Mathf.Max(0.05f, _crewTell - _crewT);
                if (to.magnitude > 0.8f) _forcedVel = Vector3.ClampMagnitude(to.normalized * ((to.magnitude - 0.8f) / left), 17f);
            }
            if (Target.IsPlayer && _crewTell - _crewT < 0.36f && Inside(m, Target)) _crewInsideAt = Time.time;
        }

        /// <summary>True while somebody stands where the blow will land.</summary>
        private bool Inside(CrewMove m, CharacterBase who)
        {
            if (who == null || who.InVehicle) return false;
            Vector3 p = who.transform.position, d = MathUtil.Flat(p - transform.position);
            if (Mathf.Abs(p.y - transform.position.y) > 3f) return false;
            float body = Mathf.Max(0.35f, who.BodyRadius);
            switch (m.Act)
            {
                case CrewAct.Slam:
                case CrewAct.Zone: return MathUtil.FlatDistance(p, _crewAt) < m.Size + body * 0.5f;
                case CrewAct.Pulse: return d.magnitude < m.Size + body * 0.5f;
                case CrewAct.Surge: return d.magnitude < m.Size + 1.2f + body && Vector3.Angle(_crewWay, d) < 62f;
                case CrewAct.Rush:
                case CrewAct.Grasp:
                case CrewAct.Beam:
                    float along = Vector3.Dot(d, _crewWay);
                    return along > -0.4f && along < _crewReach + body && (d - _crewWay * along).magnitude < m.Size + body;
                default: return false;
            }
        }

        /// <summary>The moment the sign is over.</summary>
        private void Land(CrewMove m, Vector3 targetPos)
        {
            switch (m.Act)
            {
                case CrewAct.Slam:
                case CrewAct.Zone:
                    BattleFx.Impact(_crewAt + Vector3.up * 0.1f, Vector3.up, CrewFamily, 1.5f);
                    BattleFx.Zone(_crewAt, m.Size, CrewFamily, 1.1f);
                    BattleSounds.Play(BattleSounds.Clip.Zone, CrewFamily, _crewAt, 0.8f, 1f);
                    if (m.Act == CrewAct.Slam && Target.IsPlayer && Game.Cam != null) Game.Cam.Shake(0.22f);
                    HurtAll(m, Vector3.up);
                    break;
                case CrewAct.Pulse:
                    BattleFx.Impact(transform.position + Vector3.up * 0.3f, Vector3.up, CrewFamily, 1.9f);
                    BattleSounds.Play(BattleSounds.Clip.Zone, CrewFamily, transform.position, 0.7f, 1.15f);
                    HurtAll(m, Vector3.zero);
                    break;
                case CrewAct.Surge:
                    if (Target.IsPlayer && Inside(m, Target) && Game.Player.Combat != null && Game.Player.Combat.ReadyToClash && CrewBattle.TryClash(this, Game.Player.Combat.Charged)) return;
                    BattleFx.Impact(transform.position + _crewWay * 2f + Vector3.up * 0.4f, _crewWay, CrewFamily, 2.6f);
                    BattleSounds.Play(BattleSounds.Clip.Zone, CrewFamily, transform.position, 1f, 0.8f);
                    if (Target.IsPlayer && Game.Cam != null) Game.Cam.Shake(0.35f);
                    HurtAll(m, Vector3.zero);
                    break;
                case CrewAct.Grasp:
                    BattleFx.Impact(CrewHand(), _crewWay, CrewFamily, 0.8f);
                    BattleSounds.Play(BattleSounds.Clip.Beam, CrewFamily, transform.position, 0.6f, 0.9f);
                    HurtAll(m, Vector3.zero);
                    break;
                case CrewAct.Beam:
                    _crewBeam = BattleFx.Beam(CrewFamily);
                    BattleSounds.Play(BattleSounds.Clip.Beam, CrewFamily, transform.position, 0.8f, 1f);
                    _crewTick = 0f;
                    break;
                case CrewAct.Ward:
                    if (_crewAlly != null && !_crewAlly.IsDead && _crewAlly._crewWard != null) _crewAlly._crewWard.Raise(CrewRules.WardPool(_crewAlly._crewRank));
                    break;
                case CrewAct.Call: CallBeast(); break;
            }
        }

        /// <summary>What goes on after it landed. True while it is not finished.</summary>
        private bool Live(CrewMove m, float dt, Vector3 targetPos)
        {
            float since = _crewT - _crewTell;
            _forced = true;
            _forcedVel = Vector3.zero;
            switch (m.Act)
            {
                case CrewAct.Rush:
                    if (since < m.Live)
                    {
                        _forcedVel = _crewWay * ((_crewReach - 1f) / Mathf.Max(0.05f, m.Live));
                        // He strikes whoever he reaches on the way.
                        HurtNear(m, 1.5f);
                        return true;
                    }
                    if (Target.IsPlayer) SlipCheck(m);
                    return false;
                case CrewAct.Bolts:
                case CrewAct.Fan:
                    _crewTick -= dt;
                    if (_crewShots < (m.Act == CrewAct.Fan ? 1 : m.Count) && _crewTick <= 0f)
                    {
                        _crewTick = 0.24f;
                        _crewShots++;
                        Shoot(m, targetPos);
                    }
                    if (_crewShots < (m.Act == CrewAct.Fan ? 1 : m.Count))
                    {
                        FaceTowards(targetPos, dt);
                        return true;
                    }
                    return false;
                case CrewAct.Beam:
                    if (since < m.Live)
                    {
                        Sweep(m, dt, targetPos);
                        return true;
                    }
                    BeamOff();
                    return false;
                default: return false;
            }
        }

        /// <summary>The middle of his casting hand.</summary>
        internal Vector3 CrewHand()
        {
            Transform h = Rig != null ? Rig.HandR : null;
            Vector3 p = h != null ? h.position : ChestPosition;
            return p + transform.forward * 0.2f;
        }

        private void Shoot(CrewMove m, Vector3 targetPos)
        {
            Vector3 from = CrewHand();
            if (Physics.Linecast(ChestPosition, from, Layers.WorldMask, QueryTriggerInteraction.Ignore)) from = ChestPosition;
            float speed = CrewFamily == WarFamily.Void ? 14f : CrewFamily == WarFamily.Storm ? 24f : 19f;
            Vector3 lead = Target.Velocity * (Vector3.Distance(from, targetPos) / speed * (Target.IsPlayer ? 0.35f : 0.7f)), aim = targetPos + Vector3.ClampMagnitude(lead, 4f) - from;
            if (aim.sqrMagnitude < 0.01f) aim = transform.forward;
            float damage = m.Damage;
            if (m.Act == CrewAct.Fan)
            {
                for (int i = 0; i < m.Count; i++)
                {
                    float turn = (i - (m.Count - 1) * 0.5f) * 11f;
                    CrewBattle.Fire(this, CrewFamily, from, Quaternion.Euler(0f, turn, 0f) * aim, speed, damage, 0.18f, m.To + 6f, m.Best);
                }
            }
            else CrewBattle.Fire(this, CrewFamily, from, aim, _crewFar ? speed * 1.5f : speed, damage, m.Size * (CrewFamily == WarFamily.Void ? 1.5f : 1f), _crewFar ? 74f : m.To + 8f, m.Best);
            BattleSounds.Play(BattleSounds.Clip.Bolt, CrewFamily, from, Target.IsPlayer ? 0.7f : 0.35f, 1f + 0.06f * _crewShots);
            Threats.Report(from, 32f, gameObject, ThreatKind.Violence);
        }

        private void Sweep(CrewMove m, float dt, Vector3 targetPos)
        {
            Vector3 from = CrewHand(), want = MathUtil.Flat(targetPos - from);
            if (want.sqrMagnitude > 0.01f) _crewWay = Vector3.RotateTowards(_crewWay, want.normalized, 34f * Mathf.Deg2Rad * dt, 0f);
            _yaw = MathUtil.YawOf(_crewWay);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            float flat = Mathf.Max(1f, want.magnitude), drop = Mathf.Clamp((targetPos.y - from.y) / flat, -0.8f, 0.8f);
            Vector3 way = new Vector3(_crewWay.x, drop, _crewWay.z).normalized;
            float reach = m.To + 3f;
            CharacterBase hit = null;
            Vector3 end = from + way * reach;
            RaycastHit wall;
            if (Physics.Raycast(from, way, out wall, reach, Layers.WorldMask, QueryTriggerInteraction.Ignore)) end = wall.point;
            float open = Vector3.Distance(from, end), near = open;
            int n = Physics.SphereCastNonAlloc(from, m.Size * 0.6f, way, _crewRay, open, 1 << Layers.Characters, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                CharacterBase c = _crewRay[i].collider != null ? _crewRay[i].collider.GetComponentInParent<CharacterBase>() : null;
                if (c == null || !NpcCrystal04F.CanDamage(this, c) || _crewRay[i].distance >= near) continue;
                near = _crewRay[i].distance;
                hit = c;
            }
            PetStandIn pet = Target as PetStandIn;
            float at;
            if (pet != null && PetInLine(pet, from, way, open, m.Size * 0.6f, out at) && at < near)
            {
                near = at;
                hit = pet;
            }
            if (hit != null) end = from + way * Mathf.Max(0.4f, near);
            if (_crewBeam != null) _crewBeam.Set(from, end, m.Size * 0.55f);
            _crewTick -= dt;
            if (_crewTick > 0f || hit == null) return;
            _crewTick = m.Live / Mathf.Max(1, m.Count);
            CrewHurt(hit, m.Damage, end, way, m.Best, true, false);
        }

        private void BeamOff()
        {
            if (_crewBeam != null) _crewBeam.Off();
            _crewBeam = null;
        }

        /// <summary>Everybody who stands where it lands.</summary>
        private void HurtAll(CrewMove m, Vector3 push)
        {
            float wide = Mathf.Max(m.Size, _crewReach) + 1.5f;
            int n = Physics.OverlapSphereNonAlloc(m.Act == CrewAct.Slam || m.Act == CrewAct.Zone ? _crewAt : transform.position, wide, _crewNearBy, (1 << Layers.Characters) | (1 << Layers.Ragdoll), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                CharacterBase c = _crewNearBy[i] != null ? _crewNearBy[i].GetComponentInParent<CharacterBase>() : null;
                if (c == null || c == this || c.IsDead || _crewHurt.Contains(c) || !Inside(m, c) || !NpcCrystal04F.CanDamage(this, c)) continue;
                _crewHurt.Add(c);
                Strike(m, c, push);
            }
            // The pet has no collider of its own: whoever goes for it asks by place.
            if (Target is PetStandIn && !Target.IsDead && !_crewHurt.Contains(Target) && Inside(m, Target))
            {
                _crewHurt.Add(Target);
                Strike(m, Target, push);
            }
            if (Target != null && Target.IsPlayer) SlipCheck(m);
        }

        /// <summary>True when the pet he goes for stands in the way of a beam or a bolt.</summary>
        internal static bool PetInLine(PetStandIn pet, Vector3 from, Vector3 way, float reach, float wide, out float at)
        {
            at = 0f;
            if (pet == null || pet.IsDead) return false;
            Vector3 to = pet.ChestPosition - from;
            at = Vector3.Dot(to, way);
            return at > 0f && at < reach && (to - way * at).magnitude < wide + 0.6f;
        }

        private void HurtNear(CrewMove m, float reach)
        {
            if (Target is PetStandIn && !Target.IsDead && !_crewHurt.Contains(Target) && (Target.ChestPosition - ChestPosition).magnitude < reach + 0.4f)
            {
                _crewHurt.Add(Target);
                Strike(m, Target, Vector3.zero);
                if (_crewNow < 0) return;
            }
            int n = Physics.OverlapSphereNonAlloc(ChestPosition, reach, _crewNearBy, 1 << Layers.Characters, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                CharacterBase c = _crewNearBy[i] != null ? _crewNearBy[i].GetComponentInParent<CharacterBase>() : null;
                if (c == null || c == this || c.IsDead || _crewHurt.Contains(c) || !NpcCrystal04F.CanDamage(this, c)) continue;
                _crewHurt.Add(c);
                Strike(m, c, Vector3.zero);
                if (_crewNow < 0) return;
            }
        }

        private void Strike(CrewMove m, CharacterBase c, Vector3 push)
        {
            Vector3 way = push.sqrMagnitude > 0f ? c.transform.position - _crewAt + push * 0.4f : c.transform.position - transform.position;
            if (way.sqrMagnitude < 0.01f) way = transform.forward;
            bool block = m.Best != BattleAnswer.Slip || m.Act == CrewAct.Rush;
            float before = c.Health.Health;
            CrewHurt(c, m.Damage, c.ChestPosition - way.normalized * 0.3f, way.normalized, m.Best, block, m.Act != CrewAct.Pulse);
            // The grasp drags whoever it caught to his feet.
            if (m.Act != CrewAct.Grasp || c.IsDead || c.Health.Health >= before) return;
            Vector3 pull = MathUtil.Flat(transform.position + transform.forward * 1.7f - c.transform.position);
            if (c.IsPlayer) Game.Player.Combat.Dragged(pull);
            _crewReady[0] = 0f;
            _nextAttackAt = Time.time;
        }

        /// <summary>He got out of it at the very last moment: that counts as a Slip too.</summary>
        private void SlipCheck(CrewMove m)
        {
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null || _crewHurt.Contains(p) || Time.time - _crewInsideAt > 0.42f) return;
            p.Combat.SlippedOut(this, CrewFamily);
        }

        /// <summary>One hit of his crystal on somebody.</summary>
        internal void CrewHurt(CharacterBase who, float amount, Vector3 point, Vector3 way, BattleAnswer best, bool block, bool heavy)
        {
            if (who == null || who.Health == null || who.IsDead) return;
            DamageInfo info = DamageInfo.Make(amount * MeleeDamageScale, point, way, gameObject, DamageType.Power);
            info.Crew = true;
            info.HasFamily = true;
            info.Family = CrewFamily;
            info.Best = best;
            info.Flags = block ? DamageFlags.Parryable : DamageFlags.Unblockable;
            if (heavy) info.Flags |= DamageFlags.Heavy;
            info.Force = heavy ? 6f : 2.5f;
            info.Poise = amount;
            who.Health.TakeDamage(info);
        }

        private void EndMove(bool done)
        {
            if (_crewNow < 0) return;
            CrewMove m = _crewMoves[_crewNow];
            _crewReady[_crewNow] = Time.time + (done ? m.Wait : m.Wait * 0.5f);
            if (done && m.Damage > 0f) _crewSpoke = true;
            _crewNow = -1;
            _forced = false;
            BeamOff();
            if (_crewMark != null) _crewMark.Cancel();
            if (_crewFlare != null) _crewFlare.Cancel();
            _crewMark = null;
            _crewFlare = null;
            if (_crewWind)
            {
                _crewWind = false;
                Anim.AttackT = -1f;
            }
            if (_crewLook != null) _crewLook.Flare(false, 0f);
            CombatDirector.ReleaseMeleeToken(this);
            if (m.Damage > 0f && _nextAttackAt <= Time.time) _nextAttackAt = Time.time + CrewRules.Rest(Settings.Difficulty, _crewRank, Random.value);
        }

        /// <summary>Whatever he was doing with crystal is over (a stagger, a fall, a new state).</summary>
        private void CancelCrew()
        {
            if (!_crewOn) return;
            // Broken off before it landed: his next attack stands firm, so that he gets his turn too and it has to be answered.
            if (_crewRank == 0 && (_crewNow >= 0 ? !_crewLanded : _crewBlowOf >= 0 && _attack != null && _attackT < _attack.Windup)) _crewStood = false;
            if (_crewNow >= 0) EndMove(false);
            if (_crewBlowOf >= 0)
            {
                _crewBlowOf = -1;
                if (_crewMark != null) _crewMark.Cancel();
                if (_crewFlare != null) _crewFlare.Cancel();
                _crewMark = null;
                _crewFlare = null;
                _nextAttackAt = Mathf.Max(_nextAttackAt, Time.time + 0.5f);
            }
        }

        /// <summary>He leaves the world (despawned, not beaten): nothing of his crystal stays behind.</summary>
        private void LeaveCrew()
        {
            if (!_crewOn) return;
            CancelCrew();
            _crewClash = false;
            if (_crewWard != null) _crewWard.Drop();
            if (_crewLook != null) _crewLook.Off();
            _crewLook = null;
        }

        /// <summary>His first attack of a fight has been thrown to the end (so there was at least one exchange).</summary>
        private bool _crewSpoke;

        /// <summary>Past a certain point of a wind-up a light hit does not stop him any more. A heavy one does. His very first attack no light hit stops.</summary>
        private bool CrewHolds(DamageInfo info)
        {
            if (CrewOpens) return true;
            if (!_crewOn || (info.Flags & DamageFlags.Heavy) != 0) return false;
            float commit = _crewSpoke ? CrewRules.CommitAt : 0f;
            if (_attack != null) return _attackT > _attack.Windup * commit;
            return _crewNow >= 0 && _crewT > _crewTell * commit;
        }

        // ================================================================== what the player does to him

        /// <summary>He reels for a moment, and the next hit is a counter.</summary>
        internal void Open(float seconds, bool reel)
        {
            if (IsDead) return;
            if (reel) Stagger(seconds);
            _riposteUntil = Mathf.Max(_riposteUntil, Time.time + seconds);
        }

        /// <summary>His ward broke: he stands open.</summary>
        internal void WardBroke()
        {
            Open(Elite ? 1.5f : 1.2f, true);
            Poise = MaxPoise;
        }

        /// <summary>The player drank his bolt or his beam.</summary>
        internal void Drunk()
        {
            if (_crewNow < 0 || _crewMoves[_crewNow].Act != CrewAct.Beam) return;
            EndMove(true);
            Open(1.1f, true);
        }

        /// <summary>True when he could turn a lazy hit aside: hands free, eyes on the player.</summary>
        internal bool CanTurnAside(Vector3 way)
        {
            if (IsStaggered || IsRagdolled || _attack != null || _crewNow >= 0 || _crewClash) return false;
            if (CrewKind != CrewKind.Striker && _crewRank < 1) return false;
            way.y = 0f;
            return way.sqrMagnitude < 0.01f || Vector3.Angle(transform.forward, -way) < 80f;
        }

        /// <summary>He parries the player's lazy hit and strikes back at once.</summary>
        internal void TurnAside(PlayerController p)
        {
            Anim.ParryT = 0f;
            Vector3 at = Vector3.Lerp(ChestPosition, p.ChestPosition, 0.4f);
            BattleFx.Answer(BattleAnswer.Parry, at, p.ChestPosition, CrewFamily, 0.9f);
            BattleSounds.Play(BattleSounds.Clip.Parry, CrewFamily, at, 0.8f, 0.85f);
            if (p.Combat != null) p.Combat.WasParried(this);
            _nextAttackAt = 0f;
            _cadenceRetryAtH8S = 0f;
            if (_crewMoves[0].Act == CrewAct.Chain && Target != null && (!Target.IsPlayer || CombatDirector.TryMeleeToken(this))) StartBlow(0, 0);
        }

        // ------------------------------------------------------------------ the clash

        internal bool InClash { get { return _crewClash; } }

        /// <summary>His great blow is coming: a charged hit into it starts a clash.</summary>
        internal bool ClashWaits { get { return !IsDead && !_crewClash && _crewNow >= 0 && _crewMoves[_crewNow].Act == CrewAct.Surge && _crewT > _crewTell * 0.25f && _crewT < _crewTell + 0.12f; } }

        internal void ClashBegan()
        {
            EndMove(true);
            _crewClash = true;
            _hasGoal = false;
        }

        internal void ClashFellApart()
        {
            _crewClash = false;
            Anim.CrystalCast04G = 0f;
        }

        internal void ClashOver(bool playerWon)
        {
            _crewClash = false;
            Anim.CrystalCast04G = 0f;
            if (IsDead) return;
            if (playerWon)
            {
                if (_crewWard != null && _crewWard.Up) _crewWard.Raise(1f);
                Open(2.4f, true);
                return;
            }
            _nextAttackAt = Time.time + 1.2f;
        }

        // ------------------------------------------------------------------ the handler and his beast

        private void CallBeast()
        {
            if (Game.Creatures == null) return;
            if (_crewBeast != null && !_crewBeast.IsDead)
            {
                // He gives his beast strength and sends it on.
                _crewBeast.Health.Heal(_crewBeast.Health.MaxHealth * 0.2f);
                BattleFx.Impact(_crewBeast.ChestPosition, Vector3.up, CrewFamily, 1f);
                Creature c = _crewBeast as Creature;
                // The pet at the player's side first, then whoever he fights himself.
                if (c != null && PetStandIn.Active != null) c.Provoke(PetStandIn.Active);
                else if (c != null && Target != null) c.Provoke(Target);
                return;
            }
            if (_crewBeast != null && _crewBeast.IsDead) return;
            Vector3 at = transform.position + transform.right * 2f + transform.forward * 1.2f;
            RaycastHit floor;
            if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out floor, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at = floor.point;
            _crewBeast = Game.Creatures.Spawn(CrewRules.Beast(CrewFamily), at, transform.eulerAngles.y, new CreatureSpawnOptions
            {
                // Where the handler carries nothing (an echo of the Proving Ring), his beast carries nothing either.
                Tag = MissionTag, Hostile = true, HealthScale = 0.7f, DamageScale = 0.7f, NoRewards = !DropsLoot
            });
            Creature fresh = _crewBeast as Creature;
            if (fresh != null && PetStandIn.Active != null) fresh.Provoke(PetStandIn.Active);
            BattleFx.Impact(at + Vector3.up * 0.6f, Vector3.up, CrewFamily, 1.8f);
            BattleSounds.Play(BattleSounds.Clip.Zone, CrewFamily, at, 0.7f, 1.2f);
        }

        // ------------------------------------------------------------------ the end

        /// <summary>He falls: he turns to crystal, breaks, and leaves crystals of his family.</summary>
        private void CrewFell(DamageInfo info, bool byPlayer)
        {
            if (!_crewOn) return;
            CancelCrew();
            ClashFellApart();
            if (_crewWard != null) _crewWard.Drop();
            if (_crewLook != null) _crewLook.Off();
            _crewLook = null;
            if (_crewBeast != null && !_crewBeast.IsDead) LeaveWithHim(_crewBeast);
            if (MathUtil.FlatDistance(transform.position, Game.PlayerPosition) > 60f) return;
            BattleFx.Shatter(this, CrewFamily, _crewRank == 2 ? 1.5f : _crewRank == 1 ? 1.2f : 1f, info.Point, info.Direction, ShatterTier.Auto);
            if (byPlayer && DropsLoot) FamilyCrystals.Give(CrewFamily, LootGauntlets.Crystals(FamilyCrystals.Drop(_crewRank, Random.value)));
        }

        /// <summary>The beast belongs to its handler's crystal: it breaks when he falls.</summary>
        private void LeaveWithHim(CharacterBase beast)
        {
            BattleFx.Shatter(beast, CrewFamily, 0.8f);
            beast.Health.TakeDamage(DamageInfo.Make(beast.Health.MaxHealth * 6f, beast.ChestPosition, Vector3.up, null, DamageType.Power));
        }

        /// <summary>Seconds until his crystal attack lands on the player, for the spacing of blows (MeleeImpactInH8S).</summary>
        private bool CrewImpact(out float seconds)
        {
            seconds = 0f;
            if (!_crewOn || _crewNow < 0 || IsDead || IsStaggered || State != NpcState.Fight || Target == null || !Target.IsPlayer) return false;
            if (_crewMoves[_crewNow].Damage <= 0f || _crewT >= _crewTell) return false;
            seconds = _crewTell - _crewT;
            return true;
        }

        /// <summary>The gun he put away lies beside him now and then.</summary>
        private WeaponId GunLeftBehind(WeaponId inHand)
        {
            return _crewOn && inHand == WeaponId.Fists && _crewGun != WeaponId.Fists && Random.value < 0.3f ? _crewGun : inHand;
        }

        // ------------------------------------------------------------------ what the screen shows

        /// <summary>The attack he is winding up: its best answer and how far the sign has run (0 to 1). False when there is none.</summary>
        internal bool CrewSign(out BattleAnswer best, out float run, out float left)
        {
            best = BattleAnswer.None;
            run = 0f;
            left = 0f;
            if (!_crewOn || IsDead || IsStaggered) return false;
            if (_attack != null && _crewBlowOf >= 0)
            {
                if (_attackT >= _attack.Windup) return false;
                best = _crewMoves[_crewBlowOf].Best;
                run = Mathf.Clamp01(_attackT / Mathf.Max(0.01f, _attack.Windup));
                left = _attack.Windup - _attackT;
                return true;
            }
            if (_crewNow < 0 || _crewMoves[_crewNow].Damage <= 0f || _crewT >= _crewTell) return false;
            best = _crewMoves[_crewNow].Best;
            run = Mathf.Clamp01(_crewT / Mathf.Max(0.01f, _crewTell));
            left = _crewTell - _crewT;
            return true;
        }

        private void TeachAnswer(BattleAnswer a)
        {
            switch (a)
            {
                case BattleAnswer.Guard: MoveBook.Teach("answer.guard"); break;
                case BattleAnswer.Parry: MoveBook.Teach("answer.parry"); break;
                case BattleAnswer.Catch: MoveBook.Teach("answer.catch"); break;
                case BattleAnswer.Slip: MoveBook.Teach("answer.slip"); break;
                case BattleAnswer.Clash: MoveBook.Teach("answer.clash"); break;
            }
        }
    }
}
