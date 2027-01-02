using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One pair of Wardens of Heartfall (act 3): a Warden and a beast that step onto the field, fight as two bodies with one plain
    /// answer (a perfect guard, a cut thread, both down at once), become one body and fall. The book of the battle decides; this
    /// shows it with bodies, signs, light and words, and tells the book what the fighters did. It never asks for "the player":
    /// everybody it strikes comes from the party of the run.
    /// </summary>
    public sealed partial class WardenPair : MonoBehaviour, IBeastLead
    {
        private enum Phase { Enter, Talk, Two, Merge, One, Fall, Gone }

        private const int BeastSeed = 5203;

        private HeartRun _run;
        private int _i;
        private WarFamily _f;
        private Phase _phase;
        private float _phaseT, _quick = 1f, _round, _aimT, _dull, _hang;
        private readonly float[] _burst = new float[2], _burstFrom = { -99f, -99f };
        private NpcController _man;
        private Creature _beast;
        private CreatureSpecies _beastKind;
        private CompanionBodyFactory.Job _job;
        private CreatureBody _beastBody;
        private LookSuit _suit;
        private BattleFighter _aim, _aim2;
        private Vector3 _enter, _stand;
        private bool _one, _manDown, _beastDown, _hooked, _cleaned, _landed, _beastFailed;
        private float _manScale = 1f, _beastScale = 1f;
        private int _said;

        /// <summary>
        /// Calls a pair onto the field: 0 Kaerd and Brall (Glass), 1 Nhalia Threnn and Siv (Storm), 2 Orrun Dask and Mael (Void).
        /// Never null: without the made bodies they come in plain ones.
        /// </summary>
        public static WardenPair Call(HeartRun run, int index)
        {
            GameObject go = new GameObject("Warden pair " + index);
            if (run != null && run.Home != null) go.transform.SetParent(run.Home, false);
            WardenPair p = go.AddComponent<WardenPair>();
            p.Begin(run, WardenRules.At(index));
            return p;
        }

        private void Begin(HeartRun run, int index)
        {
            _run = run;
            _i = index;
            _f = WardenRules.Family(index);
            _pipsMan = _pipsBeast = WardenRules.Plates / 2;
            if (run == null || run.Site == null || run.Book == null)
            {
                Log.Warn("Wardens: pair " + index + " was called without a running battle.");
                _phase = Phase.Gone;
                return;
            }
            float far, angle = WardenRules.EnterAt(index, out far);
            _enter = run.Site.At(angle, far);
            _stand = index == 0 ? run.Site.At(angle, 26f) : _enter;
            _round = run.Site.Facing + angle;
            try
            {
                string kind = WardenRules.BeastKind(index);
                _job = CompanionBodyFactory.RequestStage(kind, BeastSeed + index, 3, "", CompanionLooks.DetailFor(kind, Settings.Graphics));
            }
            catch (System.Exception e)
            {
                Log.Warn("Wardens: the beast of pair " + index + " has no body: " + e.Message);
                _beastFailed = true;
            }
            BattleHooks.Answered += OnAnswered;
            _hooked = true;
            BattleSounds.Play(BattleSounds.Clip.TellBig, _f, _enter + Vector3.up, 1f, 0.6f);
        }

        // ================================================================== what the battle asks

        /// <summary>It has fallen and its scene is over.</summary>
        public bool Over { get { return _phase == Phase.Gone; } }

        /// <summary>The Oath: signs and steps this much faster.</summary>
        public void Quick(float factor) { _quick = Mathf.Clamp(factor, 1f, 2f); }

        /// <summary>Health of the pair from 0 to 1 for the bar at the top.</summary>
        public float Life01
        {
            get
            {
                if (_man == null || _man.Health == null || _phase >= Phase.Fall) return 0f;
                if (_one || _beast == null || _beast.Health == null) return WardenRules.Life(_man.Health.Health, _man.Health.MaxHealth, 1f, 0f);
                return WardenRules.Life(_man.Health.Health, _man.Health.MaxHealth, _beast.Health.Health, _beast.Health.MaxHealth);
            }
        }

        /// <summary>The name over the bar: the two, then the one body.</summary>
        public string Title { get { return WardenRules.Title(_i, _one); } }

        /// <summary>Plates left of the first pair (0 for the others), and how many there were.</summary>
        public int Pips { get { return _i != 0 ? 0 : _one ? _pipsOne : _pipsMan + _pipsBeast; } }
        public int PipsFull { get { return _i != 0 ? 0 : _one ? WardenRules.OnePlates : WardenRules.Plates; } }

        /// <summary>The living bodies, for the aim of the Echoes (one body: only Man).</summary>
        public CharacterBase Man { get { return _man; } }
        public CharacterBase Beast { get { return _beast; } }

        /// <summary>One short line for the test bot.</summary>
        public string DebugState
        {
            get
            {
                string s = "pair " + _i + " " + _phase + " " + _phaseT.ToString("0.0") + (_one ? " one" : " two");
                s += " man " + (_man == null || _man.Health == null ? "none" : Mathf.RoundToInt(_man.Health.Health) + "/" + Mathf.RoundToInt(_man.Health.MaxHealth)) + (_manDown ? " down" : "");
                s += " beast " + (_beast == null || _beast.Health == null ? "none" : Mathf.RoundToInt(_beast.Health.Health) + "/" + Mathf.RoundToInt(_beast.Health.MaxHealth)) + (_beastDown ? " down" : "");
                s += " move " + _move + (_move == WardenMove.None ? "" : " " + _moveT.ToString("0.00") + "/" + _sign.ToString("0.00")) + " rest " + _rest.ToString("0.0");
                if (_i == 0) s += " pips " + Pips + "/" + PipsFull;
                if (_i == 1) s += " thread " + (_thread == null ? "none" : _thread.IsCut ? "cut" : "holds");
                s += " suit " + (_suit != null ? "made" : "plain") + " quick " + _quick.ToString("0.00") + " done " + _done;
                return s;
            }
        }

        /// <summary>The words of the book that mean this pair.</summary>
        public void Hear(HeartWord w)
        {
            if (w.A != _i || _phase == Phase.Gone) return;
            switch (w.What)
            {
                case HeartNews.PairOpens: Opens(true); break;
                case HeartNews.PairShuts: Opens(false); break;
                case HeartNews.PairOne: if (_phase < Phase.Merge) BeginMerge(); break;
                case HeartNews.PairFell: if (_phase < Phase.Fall) BeginFall(false); break;
            }
        }

        /// <summary>The battle ended: dissolve, clean up, be gone.</summary>
        public void Leave()
        {
            if (_man != null)
            {
                BattleFx.Glint(_man.ChestPosition, _f, 4f, 12f, 0.7f);
                BattleFx.Shards(_f, _man.ChestPosition, Vector3.up, 8f, 0.9f, 0.25f, 0.8f, 14);
            }
            if (_beast != null) BattleFx.Glint(_beast.ChestPosition, _f, 4f, 12f, 0.7f);
            Cleanup();
            _phase = Phase.Gone;
            Destroy(gameObject);
        }

        private void OnDestroy() { Cleanup(); }

        /// <summary>Everything this pair made is taken away (also when the scene ends in the middle).</summary>
        private void Cleanup()
        {
            if (_cleaned) return;
            _cleaned = true;
            if (_hooked) BattleHooks.Answered -= OnAnswered;
            _hooked = false;
            CancelMarks();
            if (_thread != null) _thread.End();
            _thread = null;
            if (_job != null) _job.Cancelled = true;
            if (_beast != null)
            {
                try { _beast.LedLeave(); _beast.Despawn(false); } catch (System.Exception) { }
            }
            _beast = null;
            _suit = null;
            if (_man != null) Destroy(_man.gameObject);
            _man = null;
        }

        /// <summary>True while the book of the battle runs this pair (otherwise, called by hand for a test, it runs itself).</summary>
        private bool Booked
        {
            get
            {
                HeartfallBook b = _run.Book;
                return b != null && b.Act == HeartAct.Wardens && _i < b.Pairs && b.PairIs(_i) != HeartfallBook.PairState.Away;
            }
        }

        /// <summary>Something failed: the book is told so the battle goes on, and the pair is gone.</summary>
        private void Break(string why)
        {
            Log.Warn("Wardens: pair " + _i + " broke off: " + why);
            try
            {
                if (Booked)
                {
                    _run.Book.PairDown(_i, 0);
                    _run.Book.PairDown(_i, 1);
                    _run.Book.OneFell(_i);
                }
            }
            catch (System.Exception) { }
            Cleanup();
            _phase = Phase.Gone;
        }

        // ================================================================== the frame

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_phase == Phase.Gone || dt <= 0f || _run == null) return;
            try { Tick(dt); }
            catch (System.Exception e) { Break(e.Message); }
        }

        /// <summary>A flame that burns on never takes the last of a body: only a blow puts it on the floor.</summary>
        private static void NoFire(CharacterBase c) { if (c != null && c.Health != null && c.Health.Burning > 0f && c.Health.Health < 12f) c.Health.Burning = 0f; }

        private void Next(Phase to)
        {
            _phase = to;
            _phaseT = 0f;
        }

        private void Tick(float dt)
        {
            _phaseT += dt;
            if (_man == null)
            {
                if (_phase != Phase.Enter || _phaseT > 0.5f || !SpawnMan())
                {
                    Break("the Warden has no body");
                    return;
                }
            }
            if (_beast == null && !_beastFailed && _phase <= Phase.Two) BringBeast();
            if (_beast != null && !_beast.Led && _phase < Phase.Fall) _beast.LedTake(this);
            if (_hang > 0f) _hang -= dt;
            NoFire(_man);
            NoFire(_beast);
            Aims(dt);
            switch (_phase)
            {
                case Phase.Enter: TickEnter(dt); break;
                case Phase.Talk:
                    Stand(AimPoint(_man.transform.position));
                    _beastDo = BeastDo.Stand;
                    if (_phaseT >= WardenRules.TalkSeconds) BeginFight();
                    break;
                case Phase.Two:
                case Phase.One: TickFight(dt); break;
                case Phase.Merge: TickMerge(dt); break;
                case Phase.Fall: TickFall(dt); break;
            }
            if (_answered >= 0) Crack();
        }

        /// <summary>He stands where he is and looks at a point; Kaerd and the Gate keep the guard up so the shield stands upright.</summary>
        private void Stand(Vector3 face)
        {
            _man.RivalHold(_man.transform.position, 0f, face);
            if (_i == 0) _man.RivalRaise(0.85f);
        }

        private Vector3 AimPoint(Vector3 from) { return _aim != null ? _aim.Feet : _run.Site.Centre; }

        /// <summary>Whom each of the two goes for: the nearest standing fighter, and the beast another one when there are more.</summary>
        private void Aims(float dt)
        {
            _aimT -= dt;
            if (_aimT > 0f && _aim != null && _aim.Here && _run.Book.IsUp(_aim.Index)) return;
            _aimT = 0.5f;
            if (_man == null) return;
            BattleFighter was = _aim;
            _aim = _run.Party.Nearest(_man.transform.position, _run.Book);
            _aim2 = _aim;
            if (_beast != null && _aim != null && _run.Party.Count > 1)
            {
                Vector3 at = _beast.transform.position;
                float least = float.MaxValue;
                for (int i = 0; i < _run.Party.Count; i++)
                {
                    BattleFighter f = _run.Party[i];
                    if (f == _aim || !f.Here || !_run.Book.IsUp(i)) continue;
                    float d = MathUtil.FlatSqrDistance(f.Feet, at);
                    if (d >= least) continue;
                    least = d;
                    _aim2 = f;
                }
            }
            if (_aim != null && _aim != was && _aim.Body != null && _phase >= Phase.Two && _phase <= Phase.One) _man.Attack(_aim.Body);
        }

        // ================================================================== stepping in

        private void TickEnter(float dt)
        {
            Vector3 centre = _run.Site.Centre;
            if (_i == 0)
            {
                // Out of the mouth, unhurried, the shield up.
                _man.RivalHold(_stand, 3.6f, centre);
                _man.RivalRaise(0.85f);
                _beastDo = BeastDo.Follow;
                if (_phaseT < 8f && MathUtil.FlatDistance(_man.transform.position, _stand) > 1.2f) return;
            }
            else
            {
                // Out of the sky on the beast, or up out of the ground.
                float seconds = _i == 1 ? 1.4f : 1.7f, k = Mathf.Clamp01(_phaseT / seconds);
                float off = _i == 1 ? Mathf.Lerp(36f, 0f, k * k) : Mathf.Lerp(-3.4f, 0f, Mathf.SmoothStep(0f, 1f, k));
                Vector3 at = _enter + Vector3.up * (off + 0.03f);
                _man.RivalHold(at, 0f, centre);
                _man.RivalPlace(at, MathUtil.YawOf(MathUtil.Flat(centre - _enter)));
                _beastDo = BeastDo.Enter;
                _beastOff = off;
                if (_i == 2 && (int)(_phaseT / 0.15f) != (int)((_phaseT - dt) / 0.15f)) BattleFx.Shards(_f, _enter + Vector3.up * 0.2f, Vector3.up, 6f, 1.4f, 0.2f, 0.6f, 2);
                if (k < 1f) return;
            }
            if (!_landed)
            {
                _landed = true;
                Vector3 at = _man.transform.position;
                if (_i != 0)
                {
                    PetUnleashFx.Wave(_f, at, 0.6f, 7f, 0f, 0.45f, true);
                    BattleSounds.Play(BattleSounds.Clip.HitBig, _f, at, 1f, 0.7f);
                    if (Game.Cam != null) Game.Cam.Shake(0.35f);
                }
            }
            PetTitle.Show(WardenRules.Title(_i, false), _i == 0 ? WardenRules.Rank(_i) : WardenRules.Teaches(_i), Ink(), WardenRules.TalkSeconds, false);
            Say(0, 3.6f);
            if (_beast != null && _beastKind != null) CreatureAudio.Play(_beastKind, CreatureCry.Roar, _beast.ChestPosition, 3f);
            Next(Phase.Talk);
        }

        private Color Ink() { return Color.Lerp(MarkFusionRules.FamilyColor(_f), Color.white, 0.25f); }

        /// <summary>The fight begins: both can be hurt and both mean the fighters.</summary>
        private void BeginFight()
        {
            Next(Phase.Two);
            _man.Health.Invulnerable = false;
            if (_aim != null && _aim.Body != null) _man.Attack(_aim.Body);
            if (_beast != null) _beast.Health.Invulnerable = false;
            _beastDo = BeastDo.Keep;
            _rest = 1.6f;
            if (Game.Hud != null) Game.Hud.NotifyBattle(WardenRules.Teaches(_i), 5f);
            if (_i == 1) ThreadBegins();
        }

        // ================================================================== the two bodies

        private bool SpawnMan()
        {
            Vector3 at = _enter, centre = _run.Site.Centre;
            Appearance a = Appearance.Random(new System.Random(7411 + _i * 31));
            a.Female = _i == 1;
            a.Age = AgeClass.Adult;
            a.Height = _i == 1 ? 1.08f : 1.05f;
            a.Bulk = _i == 1 ? 0.9f : 1.22f;
            a.Beard = false;
            a.Glasses = false;
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, MathUtil.YawOf(MathUtil.Flat(centre - at)), NpcRole.Enemy, a, -1);
            if (n == null) return false;
            // Owned at once, so a failure in the setup below can never leave a stray fighter behind.
            _man = n;
            n.transform.SetParent(transform, true);
            n.Persistent = true;
            n.MissionTag = HeartRun.Tag;
            n.FightAs(CrewKind.Striker, _f, 2);
            n.MakeChampion(WardenRules.Man(_i), 0);
            n.EquipArmor(new ArmorLoadout());
            n.DisplayName = WardenRules.Man(_i);
            n.DropsLoot = false;
            n.CashDrop = 0;
            if (n.Health != null)
            {
                n.Health.MaxHealth = n.Health.Health = HeartfallRules.Warden(_run.Tier, _run.Book.Fighters, _run.Might);
                n.Health.Invulnerable = true;
                n.Health.OnLethal = delegate(DamageInfo info) { return true; };
                n.Health.Damaged += ManHurt;
                _manScale = n.Health.DamageScale;
            }
            Wear(false);
            n.RivalHold(at, 0f, centre);
            return true;
        }

        /// <summary>The made body of the Warden, or of the one the two become. Without it on this PC he grows and stays himself.</summary>
        private void Wear(bool one)
        {
            float size = WardenRules.SuitSize(_i, one);
            _suit = LookSuit.Wear(_man, WardenRules.SuitFile(_i, one), WardenRules.SuitKind(_i), null, _f, size);
            // The one body burns from inside: it must stand out of a dark sky.
            if (_suit != null) _suit.Tint(one ? 1.9f : 1.35f, one ? 0.06f : 0.2f, one ? 1.7f : 1.15f);
            else if (_man.Anim != null) _man.Anim.Grow = size;
        }

        /// <summary>The beast steps in as soon as its body is made.</summary>
        private void BringBeast()
        {
            if (_job == null)
            {
                _beastFailed = true;
                return;
            }
            if (_beastBody == null)
            {
                if (_job.Failed || (_job.Finished && _job.Body == null) || _phaseT > 14f && _phase == Phase.Two)
                {
                    Log.Warn("Wardens: the beast of pair " + _i + " has no body: " + _job.Error);
                    _beastFailed = true;
                    return;
                }
                if (!_job.Finished) return;
                _beastBody = _job.Body;
                // The body made for this beast hangs on the same skeleton as the grown pet.
                string file = WardenRules.BeastFile(_i);
                if (_beastBody.Look != null && Resources.Load<TextAsset>("Look/Beasts/" + file) != null) _beastBody.Look.Species = file;
            }
            Vector3 right = Vector3.Cross(Vector3.up, MathUtil.Flat(_run.Site.Centre - _man.transform.position).normalized);
            Vector3 at = _run.Site.Floor(_man.transform.position + right * 4.5f);
            _beastKind = CreatureSpeciesDb.Get(WardenRules.BeastFlies(_i) ? "violet_wyvern" : "crystal_basilisk");
            Creature c = Creature.Spawn(_beastKind, at, MathUtil.YawOf(MathUtil.Flat(_run.Site.Centre - at)), new CreatureSpawnOptions
            {
                Tag = HeartRun.Tag, Hostile = true, Persistent = true, NoRewards = true, CalmUntilProvoked = true, DisplayName = WardenRules.Beast(_i), Seed = BeastSeed + _i
            }, _beastBody, null);
            if (c == null)
            {
                _beastFailed = true;
                return;
            }
            _beast = c;
            c.FreeHand = true;
            c.transform.localScale = Vector3.one * WardenRules.BeastSize(_i);
            if (Game.Creatures != null && Game.Creatures.Live != null && !Game.Creatures.Live.Contains(c)) Game.Creatures.Live.Add(c);
            c.Health.MaxHealth = c.Health.Health = HeartfallRules.Beast(_run.Tier, _run.Book.Fighters, _run.Might);
            c.Health.Invulnerable = _phase != Phase.Two;
            c.Health.OnLethal = delegate(DamageInfo info) { return true; };
            c.Health.Damaged += BeastHurt;
            _beastScale = c.Health.DamageScale;
            _beastDo = _phase == Phase.Two ? BeastDo.Keep : BeastDo.Stand;
            c.LedTake(this);
            if (_phase == Phase.Two && _i == 1 && _thread == null) ThreadBegins();
        }

        // ================================================================== harm that comes in

        private void ManHurt(DamageInfo info) { Hurt(info, _man != null ? _man.Health : null, _man); }
        private void BeastHurt(DamageInfo info) { Hurt(info, _beast != null ? _beast.Health : null, _beast); }

        /// <summary>A blow landed on one of the two: the book hears what it was worth, and closed armour rings dull.</summary>
        private void Hurt(DamageInfo info, CharacterHealth h, CharacterBase who)
        {
            if (h == null || who == null || _run == null || _run.Book == null) return;
            float took = h.LastApplied;
            // One great attack does not skip a fight: what goes beyond a share of them within a few seconds comes back at once.
            int side = who == _man ? 0 : 1;
            if (Time.time > _burstFrom[side] + WardenRules.BurstSeconds)
            {
                _burstFrom[side] = Time.time;
                _burst[side] = 0f;
            }
            _burst[side] += took;
            float over = Mathf.Min(took, _burst[side] - h.MaxHealth * WardenRules.MostBurst);
            if (over > 0f)
            {
                h.Heal(over);
                _burst[side] -= over;
                took -= over;
            }
            BattleFighter f = _run.Party.Of(info.Source);
            if (f != null && took > 0f) _run.Book.Dealt(f.Index, took);
            if (took <= 0f) return;
            if (_suit != null && who == _man) _suit.Burn(0.35f);
            if (_i == 0 && !_run.Book.PairOpen(0) && Pips > 0 && Time.time > _dull)
            {
                _dull = Time.time + 0.45f;
                BattleSounds.Play(BattleSounds.Clip.WardHit, _f, who.ChestPosition, 0.8f, 0.7f);
            }
        }

        /// <summary>What a blow on them is worth right now, as the book says.</summary>
        private void Worth()
        {
            float w = Booked ? _run.Book.PairWorth(_i) : 1f;
            if (w <= 0f) w = 1f;
            if (_man != null && _man.Health != null) _man.Health.DamageScale = _manScale * w;
            if (_beast != null && _beast.Health != null) _beast.Health.DamageScale = _beastScale * w;
        }

        // ================================================================== words

        private void Say(int line, float seconds)
        {
            if ((_said & (1 << line)) != 0) return;
            _said |= 1 << line;
            if (Game.Hud != null) Game.Hud.SubtitleAfter(WardenRules.Man(_i), WardenRules.Line(_i, line), seconds);
        }
    }
}
