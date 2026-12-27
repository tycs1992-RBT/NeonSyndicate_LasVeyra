using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One fight against the rival in the Proving Ring: Ilven Sarrow steps out with his beast Vesk, says his line and fights with the
    /// attacks of a crystal captain, Vesk with the attacks of its kind. In between the two do something together (Moves): in the second
    /// fight they hold a line of light between them, in the third they become one (One). The ring starts it, steps it and ends it.
    /// </summary>
    public sealed partial class RivalDuel : IBeastLead
    {
        /// <summary>The mark he and his beast carry. The echoes of the ring carry another one, so nothing sweeps the two away.</summary>
        internal const string Mark = "ring rival";
        private const int BeastSeed = 4417;

        private enum Phase { StepOut, Talk, Merge, Fight, Leave, Gone }
        private enum BeastDo { Stand, Keep, Go, Leap, Sweep, Join }

        /// <summary>Which of the three fights it is (1 to 3).</summary>
        public readonly int Fight;

        private readonly RingPlace _place;
        private readonly Transform _root;
        private readonly int _hard;
        private readonly float _floor;
        private readonly CompanionBodyFactory.Job _job;
        private NpcController _man;
        private Creature _beast;
        private CreatureBody _beastBody;
        private LookRivalBody _one;
        private Phase _phase;
        private BeastDo _do;
        private float _phaseT, _beastDown = -1f;
        private Vector3 _manAt, _beastAt;
        private bool _fell, _won, _second;
        private int _said;

        /// <summary>True once the two fight (the clock of the bout runs).</summary>
        public bool Fights { get { return _phase == Phase.Fight; } }
        /// <summary>True when he is beaten.</summary>
        public bool Beaten { get { return _fell; } }
        /// <summary>True when he could not step out.</summary>
        public bool Broken { get; private set; }
        /// <summary>True when both have left the ring.</summary>
        public bool Gone { get { return _phase == Phase.Gone; } }
        internal NpcController Man { get { return _man; } }
        internal Creature Beast { get { return _beast; } }

        public RivalDuel(int fight, RingPlace place, Transform root, int difficulty)
        {
            Fight = Mathf.Clamp(fight, 1, RivalRules.Fights);
            _place = place;
            _root = root;
            _hard = difficulty;
            _floor = place.Centre.y;
            _manAt = place.FoeSpot(0, 1);
            Vector3 aside = Vector3.Cross(Vector3.up, MathUtil.Flat(place.Centre - _manAt).normalized);
            _beastAt = Inside(_manAt + aside * 3.4f + MathUtil.Flat(place.Centre - _manAt).normalized * 0.6f);
            _job = CompanionBodyFactory.RequestStage(BondIds.NeonJackal, BeastSeed, PetStageRules.Senior, "", CompanionLooks.DetailFor(BondIds.NeonJackal, Settings.Graphics));
            place.StepOut(_manAt, WarFamily.Glass);
        }

        // ================================================================== the frame

        /// <summary>One frame of the running bout.</summary>
        public void Tick(float dt, PlayerController p)
        {
            _phaseT += dt;
            if (_phase != Phase.StepOut && _phase < Phase.Leave && _man == null)
            {
                Broken = true;
                return;
            }
            switch (_phase)
            {
                case Phase.StepOut:
                    if (_phaseT < RingRules.StepOutSeconds) return;
                    SpawnMan(p);
                    if (_man == null)
                    {
                        Broken = true;
                        return;
                    }
                    Say(Fight == 1 ? 0 : Fight == 2 ? 4 : 8, 4.5f);
                    Next(Phase.Talk);
                    return;
                case Phase.Talk:
                    _man.RivalHold(_man.transform.position, 0f, p.transform.position);
                    _man.RivalRaise(Mathf.Clamp01((_phaseT - RivalRules.IntroSeconds + 0.9f) / 0.7f));
                    if (_beast == null) BringBeast(1f, p);
                    if (_phaseT < RivalRules.IntroSeconds || (_beast == null && !_job.Failed && _phaseT < 12f)) return;
                    if (_beast == null) Log.Warn(RingSystem.LogPrefix + "The rival's beast has no body: " + _job.Error);
                    if (Fight == 3 && _beast != null) BeginMerge();
                    else Begin(p);
                    return;
                case Phase.Merge:
                    TickMerge(p);
                    return;
                case Phase.Fight:
                    TickFight(dt, p);
                    return;
            }
        }

        private void Next(Phase to)
        {
            _phase = to;
            _phaseT = 0f;
        }

        /// <summary>The fight begins: both can be hurt and both mean him.</summary>
        private void Begin(PlayerController p)
        {
            Next(Phase.Fight);
            _man.Health.Invulnerable = false;
            _man.RivalTalks = false;
            _man.Attack(p);
            _man.RivalFree(0.7f);
            _rest = Fight == 2 ? 2.2f : 3.2f;
            _laneIn = 1.5f;
            if (_beast == null || _beast.IsDead) return;
            _beast.Health.Invulnerable = false;
            Loose(p);
        }

        private void TickFight(float dt, PlayerController p)
        {
            if (_fell) return;
            if (_man.Target == null || !_man.Hostile) _man.Attack(p);
            TickBeast(dt, p);
            TickLine(dt);
            if (_laneIn > 0f) _laneIn -= dt;
            if (Fight == 3 && !_second && _man.Health.Health < _man.Health.MaxHealth * 0.5f && _move == RivalMove.None)
            {
                _second = true;
                _rest = Mathf.Min(_rest, 0.6f);
                Say(9, 3.5f);
            }
            if (_move != RivalMove.None)
            {
                TickMove(dt, p);
                return;
            }
            // His great moment is his: nothing new begins while the great attack or an unleashed beast is out.
            if (Game.Bonds != null && (Game.Bonds.GreatHolds || Game.Bonds.UnleashOn)) return;
            _rest -= dt;
            if (_rest > 0f || !_man.RivalQuiet || p.IsDead) return;
            if (Fight <= 2 && (_beast == null || _beast.IsDead)) return;
            RivalMove next = RivalRules.Next(Fight, _line, _second, _laneIn <= 0f, MathUtil.FlatDistance(_man.transform.position, p.transform.position), _last, Random.value);
            if (next != RivalMove.None) BeginMove(next, p);
        }

        // ================================================================== the two bodies

        private static Appearance Looks()
        {
            Appearance a = Appearance.Random(new System.Random(9071));
            a.Female = false;
            a.Age = AgeClass.Adult;
            a.Skin = 0;
            // Silver white hair, tied back, no beard, tall and lean.
            a.Hair = 4;
            a.Shirt = 1;
            a.Pants = 0;
            a.HairStyle = HairStyle.Bun;
            a.Beard = false;
            a.Headwear = Headwear.None;
            a.Glasses = false;
            a.Jacket = true;
            a.LongSleeves = true;
            a.Height = 1.05f;
            a.Bulk = 0.92f;
            a.SuitStyle = 0;
            a.Glow = 0;
            a.Implant = 0;
            a.VisorStyle = a.ShellStyle = a.GauntletStyle = a.StriderStyle = 0;
            return a;
        }

        private void SpawnMan(PlayerController p)
        {
            Vector3 at = PedManager.Ground(_manAt + Vector3.up * 0.5f);
            if (Mathf.Abs(at.y - _manAt.y) > 3f) at = _manAt;
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, MathUtil.YawOf(MathUtil.Flat(p.transform.position - at)), NpcRole.Enemy, Looks(), -1);
            if (n == null) return;
            // Owned at once, so a failure in the setup below can never leave a stray fighter behind.
            _man = n;
            n.transform.SetParent(_root, true);
            n.Persistent = true;
            n.MissionTag = Mark;
            n.PaleHeir = n.RivalTalks = true;
            n.FightAs(CrewKind.Striker, WarFamily.Glass, 2);
            n.MakeChampion(RivalRules.Person, 0);
            // His coat is his armour: no plates and no helmet over the face.
            n.EquipArmor(new ArmorLoadout());
            n.DisplayName = RivalRules.Person;
            n.DropsLoot = false;
            n.CashDrop = 0;
            if (n.Health != null)
            {
                n.Health.MaxHealth = n.Health.Health = RivalRules.Health(Fight, _hard);
                n.Health.Invulnerable = true;
                n.Health.OnLethal = delegate(DamageInfo info) { _fell = true; return true; };
            }
            n.Attack(p);
        }

        /// <summary>Vesk steps out as soon as its body is made.</summary>
        private void BringBeast(float share, PlayerController p)
        {
            if (_beastBody == null)
            {
                if (!_job.Finished || _job.Failed || _job.Body == null) return;
                _beastBody = _job.Body;
            }
            Vector3 at = PedManager.Ground(_beastAt + Vector3.up * 0.5f);
            if (Mathf.Abs(at.y - _floor) > 2f) at = _beastAt;
            _place.StepOut(at, WarFamily.Glass);
            Creature c = Creature.Spawn(CreatureSpeciesDb.Get(BondIds.NeonJackal), at, MathUtil.YawOf(MathUtil.Flat(p.transform.position - at)), new CreatureSpawnOptions
            {
                Tag = Mark, Hostile = true, Persistent = true, NoRewards = true, DisplayName = RivalRules.Beast, Seed = BeastSeed
            }, _beastBody, null);
            if (c == null) return;
            _beast = c;
            c.FreeHand = true;
            if (Game.Creatures != null && Game.Creatures.Live != null && !Game.Creatures.Live.Contains(c)) Game.Creatures.Live.Add(c);
            c.Health.MaxHealth = RivalRules.BeastHealth(Fight, _hard);
            c.Health.Health = c.Health.MaxHealth * share;
            if (c.CRig != null && c.CRig.Renderer != null) RivalFx.Look(c.CRig.Renderer, true);
            _beastDown = -1f;
            if (_phase == Phase.Fight)
            {
                Loose(p);
                return;
            }
            c.Health.Invulnerable = true;
            _do = BeastDo.Stand;
            c.LedTake(this);
        }

        /// <summary>Its own brain wakes and means him.</summary>
        private void Loose(PlayerController p)
        {
            if (_beast == null || _beast.IsDead) return;
            _beast.LedLeave();
            _beast.SkyAnger(p);
        }

        /// <summary>A fallen Vesk is back after a while with half its strength.</summary>
        private void TickBeast(float dt, PlayerController p)
        {
            if (Fight == 3 || (_beast != null && !_beast.IsDead)) return;
            if (_beastDown < 0f)
            {
                if (_beastBody == null) return;
                _beastDown = RivalRules.BeastBack;
                if (_line) LineEnds(p);
                if (_beast != null) _beast.LedLeave();
                if (_move != RivalMove.None) EndMove();
                SayOnce(1, 3f);
                // The line breaks with it: for a moment he has only himself.
                if (Fight == 2) _man.RingSway(RivalRules.Reel);
                return;
            }
            _beastDown -= dt;
            if (_beastDown > 0f) return;
            _beast = null;
            _beastAt = Inside(_man.transform.position + Vector3.Cross(Vector3.up, MathUtil.Flat(p.transform.position - _man.transform.position).normalized) * 3f);
            BringBeast(RivalRules.BeastShare, p);
            if (_beast == null) _beastDown = 2f;
        }

        // ================================================================== small helpers

        private void Say(int line, float seconds)
        {
            _said |= 1 << line;
            if (Game.Hud != null) Game.Hud.SubtitleAfter(RivalRules.Person, RivalRules.Line(line), seconds);
        }

        private void SayOnce(int line, float seconds) { if ((_said & (1 << line)) == 0) Say(line, seconds); }

        /// <summary>The same place on the floor of the ring, never outside of it.</summary>
        private Vector3 Inside(Vector3 at)
        {
            Vector3 off = MathUtil.Flat(at - _place.Centre);
            float most = RingPlace.Radius - 0.8f;
            if (off.magnitude > most) off = off.normalized * most;
            return new Vector3(_place.Centre.x + off.x, _floor, _place.Centre.z + off.z);
        }

        /// <summary>Boss bar of the HUD: who, his poise and what the two are doing.</summary>
        internal bool Bar(out CharacterBase boss, out float poise, out string label)
        {
            boss = _man;
            poise = 0f;
            label = "";
            if (_man == null || _phase > Phase.Fight || _phase == Phase.StepOut) return false;
            poise = Mathf.Clamp01(_man.Poise / Mathf.Max(1f, _man.MaxPoise));
            if (Fight == 3) label = _one == null ? "THE LAST DOOR" : _second ? "LAST INHERITANCE" : "AS ONE";
            else if (_beastDown > 0f) label = "VESK IS BACK IN " + Mathf.CeilToInt(_beastDown);
            else label = _line ? "THE LINE HOLDS" : "SIDE BY SIDE";
            return true;
        }

        /// <summary>One line for logs and the test bot.</summary>
        internal string State()
        {
            return "rival " + Fight + " " + _phase + " " + _phaseT.ToString("0.0") + " move " + _move + (_move == RivalMove.None ? "" : " " + _moveT.ToString("0.00") + "/" + _sign.ToString("0.00")) + " line " + _line + " health " + (_man != null ? Mathf.RoundToInt(_man.Health.Health) + "/" + Mathf.RoundToInt(_man.Health.MaxHealth) : "none") +
                   " beast " + (_beast == null ? "none" : _beast.IsDead ? "down" : Mathf.RoundToInt(_beast.Health.Health).ToString()) + (_one != null ? " one" : "") + (_second ? " second" : "") + " moves " + Done;
        }
    }
}
