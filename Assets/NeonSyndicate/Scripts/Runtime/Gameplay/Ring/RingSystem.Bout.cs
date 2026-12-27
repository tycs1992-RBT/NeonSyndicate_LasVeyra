using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the result card shows after a bout.</summary>
    public sealed class RingResult
    {
        public RingEnd End;
        public RingMode Mode;
        public string Title = "", Says = "";
        public float Seconds, Best, Damage;
        public int Answers, Fallen, Medal, Waves, BestWave;
        public bool NewBest;
        public readonly List<string> Gains = new List<string>();
    }

    // The bout itself: echoes step out one after the other, bow and fight; the ring counts, catches him before death, ends
    // kindly when he leaves, and always cleans up after itself.
    public sealed partial class RingSystem
    {
        private sealed class Slot
        {
            public RingFoe Foe;
            public Vector3 At;
            public float T, OfferT, Since;
            public NpcController Npc;
            public bool Spawned, Fighting, Fell, Free;
            public int Index;
        }

        private readonly List<Slot> _slots = new List<Slot>();
        private readonly List<RingFoe> _queue = new List<RingFoe>();
        private RingTally _tally = new RingTally();
        private RingMode _mode;
        private TrialDef _trial;
        private RingResult _result;
        private Func<DamageInfo, bool> _ownLethal, _ringLethal;
        private bool _fighting, _caught, _clockOn, _ownSuppressed, _hadSuppress;
        private int _wave, _total, _floorMost, _stepped, _waveSize, _waveStep;
        private float _clock, _off, _gap, _lastHealth, _crowd, _skipHold, _cardAt = -1f, _moodUntil;
        private WarFamily _family;

        /// <summary>The result of the last bout, or null.</summary>
        public RingResult Result { get { return _result; } }
        /// <summary>The trial that runs or ran last, or null.</summary>
        public TrialDef Trial { get { return _trial; } }
        /// <summary>The kind of bout that runs or ran last.</summary>
        public RingMode Mode { get { return _mode; } }

        private int Alive()
        {
            int n = 0;
            for (int i = 0; i < _slots.Count; i++) if (_slots[i].Npc != null && !_slots[i].Fell) n++;
            return n;
        }

        // ================================================================== beginning

        /// <summary>Begins a bout. False with a plain reason when it cannot begin now.</summary>
        public bool Begin(RingMode mode, TrialDef trial, out string why)
        {
            why = Problem();
            if (why != null) return false;
            if (_fighting)
            {
                why = "A bout is running.";
                return false;
            }
            if (mode == RingMode.Trial && trial == null)
            {
                why = "No such trial.";
                return false;
            }
            _cardAt = -1f;
            _result = null;
            _mode = mode;
            _trial = mode == RingMode.Trial ? trial : null;
            _tally = new RingTally();
            _slots.Clear();
            _queue.Clear();
            _wave = _stepped = _troubles = 0;
            _clock = _off = _skipHold = 0f;
            _gap = 0.5f;
            _caught = _clockOn = false;
            _fighting = true;
            PlayerController p = Game.Player;
            try
            {
                SeedSetup();
                StartLoan();
                ApplySetup();
                if (Game.Wanted != null)
                {
                    _ownSuppressed = Game.Wanted.Suppressed;
                    _hadSuppress = true;
                    Game.Wanted.Suppressed = true;
                }
                LocalQuiet.AcquireAdmission(QuietKey, _place.Centre, 45f);
                if (_ringLethal == null) _ringLethal = Lethal;
                if (!ReferenceEquals(p.Health.OnLethal, _ringLethal)) _ownLethal = p.Health.OnLethal;
                p.Health.OnLethal = _ringLethal;
                p.Health.Heal(p.Health.MaxHealth);
                p.Health.Burning = 0f;
                p.Teleport(mode == RingMode.Rival ? Vector3.MoveTowards(_place.StartSpot, new Vector3(_place.Centre.x, _place.StartSpot.y, _place.Centre.z), 2.6f) : _place.StartSpot, _place.StartYaw);
                _lastHealth = p.Health.Health + p.Health.Armor;
                if (mode != RingMode.Endless && mode != RingMode.Rival) LoadWave(0);
                _total = mode == RingMode.Trial ? RingTrials.Foes(_trial) : mode == RingMode.First ? FirstFoes() : mode == RingMode.Rival ? 1 : _queue.Count;
                _family = _queue.Count > 0 ? _queue[0].Family : mode == RingMode.Endless ? (WarFamily)_rand.Next(4) : WarFamily.Glass;
                _place.Curtain(true, _family);
                _place.SetMood(RingMood.Bout, _family);
                if (mode == RingMode.Rival) StartRival();
                if (mode == RingMode.Endless)
                {
                    // The tear opens at the far side of the floor, where he looks when he begins.
                    Vector3 far = _place.Centre + MathUtil.Flat(_place.Centre - _place.StartSpot).normalized * (RingPlace.Radius * 0.78f);
                    if (!HordeSystem.BeginEndless(_place.Centre, RingPlace.Radius, far, _family)) throw new InvalidOperationException("The endless breach did not open.");
                    _clockOn = true;
                }
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Beginning a bout", e);
                Finish(RingEnd.Broken, "The ring could not begin. Nothing is lost.");
                why = "Not now.";
                return false;
            }
            Log.Info(LogPrefix + "Bout begins: " + Title(mode) + ".");
            return true;
        }

        private string Title(RingMode mode)
        {
            if (mode == RingMode.Rival) return RivalTitle;
            return mode == RingMode.Trial ? _trial.Name : mode == RingMode.First ? "The first bout" : mode == RingMode.Endless ? "The endless breach" : mode == RingMode.Hands ? "The ten hand moves" : RingRules.Describe(_setup);
        }

        /// <summary>Begins the bout the panel shows. For the panel and the result card.</summary>
        public bool BeginChosen(out string why) { return Begin(RingMode.Free, null, out why); }

        /// <summary>The same bout as the last one, once more.</summary>
        public bool Again(out string why) { return Begin(_mode, _trial, out why); }

        private bool Lethal(DamageInfo info)
        {
            // The ring catches him: he keeps one breath of health, and the bout decides what follows.
            _caught = true;
            return true;
        }

        private void LoadWave(int wave)
        {
            _wave = wave;
            RingFoe[] foes;
            if (_mode == RingMode.First)
            {
                RingRules.Lesson l = RingRules.FirstBout[Mathf.Clamp(wave, 0, RingRules.FirstBout.Length - 1)];
                foes = l.Foes;
                _floorMost = 3;
                BeginLesson(l);
            }
            else if (_mode == RingMode.Hands)
            {
                foes = HandFoes;
                _floorMost = HandFoes.Length;
                _handsDone = 0;
                AskHand(0);
            }
            else if (_mode == RingMode.Trial)
            {
                foes = _trial.Waves[Mathf.Clamp(wave, 0, _trial.Waves.Length - 1)];
                _floorMost = Mathf.Max(1, _trial.Floor);
            }
            else
            {
                foes = RingRules.Compose(_setup, _rand.Next());
                _floorMost = RingRules.FloorMost;
            }
            _queue.AddRange(foes);
            _waveSize = Mathf.Max(1, foes.Length);
            _waveStep = 0;
        }

        // ================================================================== the fight

        private void TickBout(float dt)
        {
            PlayerController p = Game.Player;
            if (p == null || p.Health == null || _place == null)
            {
                Finish(RingEnd.Broken, null);
                return;
            }
            if (Busy(false))
            {
                Finish(RingEnd.Left, "The ring rests: something greater begins.");
                return;
            }
            if (p.InVehicle)
            {
                Finish(RingEnd.Left, null);
                return;
            }
            float hp = p.Health.Health + p.Health.Armor;
            if (hp < _lastHealth) _tally.DamageTaken += _lastHealth - hp;
            _lastHealth = hp;
            if (_caught || p.IsDead)
            {
                _caught = false;
                if (p.IsDead) p.Health.Revive(p.Health.MaxHealth);
                _tally.Caught++;
                if (_mode != RingMode.First)
                {
                    Finish(RingEnd.Lost, null);
                    return;
                }
                Mend(p);
                Note("The ring holds you up. Go on.", 3f);
            }
            else if (_mode == RingMode.First && p.Health.Health < p.Health.MaxHealth * RingRules.HealBelow) Mend(p);

            float away = MathUtil.FlatDistance(p.transform.position, _place.Centre);
            _off = RingRules.OnFloor(away, RingPlace.Radius) ? 0f : _off + dt;
            if (RingRules.Left(_off, away))
            {
                Finish(RingEnd.Left, null);
                return;
            }
            _skipHold = Pad.Connected && Pad.Held(PadButton.Select) ? _skipHold + dt : 0f;
            if (GInput.Down(KeyCode.Backspace) || _skipHold > 0.6f)
            {
                Finish(_mode == RingMode.First ? RingEnd.Skipped : RingEnd.Left, null);
                return;
            }

            _gap -= dt;
            if (_queue.Count > 0 && _gap <= 0f && _slots.Count < _floorMost) StepOut();
            for (int i = _slots.Count - 1; i >= 0; i--) TickSlot(_slots[i], dt, p);
            if (_clockOn)
            {
                _clock += dt;
                _tally.Seconds = _clock;
            }
            if (_mode == RingMode.First) TickLesson();
            if (_mode == RingMode.Hands) TickHands(p);
            if (!_fighting) return;
            _crowd -= dt;
            if (_crowd <= 0f)
            {
                _crowd = 1f;
                KeepOthersOut();
            }
            if (_mode == RingMode.Rival)
            {
                TickRival(dt, p);
                return;
            }
            if (_mode == RingMode.Endless)
            {
                // HordeSystem runs the waves. When it had to stop by itself, the bout stops with it.
                if (!HordeSystem.EndlessRunning) Finish(RingEnd.Broken, "The breach closed by itself. Nothing is lost.");
                return;
            }
            if (_mode == RingMode.Trial && RingTrials.Endless(_trial) && RingTrials.Won(_trial, _tally, _total))
            {
                Finish(RingEnd.Won, null);
                return;
            }
            if (_queue.Count == 0 && _slots.Count == 0) NextWave(p);
        }

        private void Mend(PlayerController p)
        {
            p.Health.Heal(p.Health.MaxHealth);
            p.Health.Burning = 0f;
            _lastHealth = p.Health.Health + p.Health.Armor;
            if (_place != null)
            {
                _place.SetMood(RingMood.Lost, _family);
                _moodUntil = Time.time + 0.6f;
            }
        }

        private void StepOut()
        {
            RingFoe foe = _queue[0];
            _queue.RemoveAt(0);
            Vector3 at = _place.FoeSpot(_waveStep % _waveSize, _waveSize);
            if (_mode == RingMode.First || _mode == RingMode.Hands) at = Nearer(at);
            _waveStep++;
            _place.StepOut(at, foe.Family);
            _slots.Add(new Slot { Foe = foe, At = at, Index = _stepped++ });
            _gap = RingRules.StepGap;
        }

        /// <summary>The same side of the ring, but no further from him than a lesson needs.</summary>
        private Vector3 Nearer(Vector3 at)
        {
            PlayerController p = Game.Player;
            if (p == null) return at;
            Vector3 to = MathUtil.Flat(at - p.transform.position);
            float far = to.magnitude;
            if (far <= RingRules.LessonReach) return at;
            Vector3 near = p.transform.position + to / far * RingRules.LessonReach;
            near.y = at.y;
            return near;
        }

        private void TickSlot(Slot s, float dt, PlayerController p)
        {
            s.T += dt;
            if (s.Npc == null)
            {
                if (s.Spawned)
                {
                    // He is gone without a word (something else removed him): he counts as beaten, so the bout can end.
                    _tally.Fallen++;
                    _slots.Remove(s);
                }
                else if (s.T >= RingRules.StepOutSeconds) Spawn(s, p);
                return;
            }
            NpcController n = s.Npc;
            if (s.Fell || n.IsDead)
            {
                Fall(s);
                return;
            }
            Vector3 pos = n.transform.position;
            if (pos.y < _place.Centre.y - 8f || MathUtil.FlatDistance(pos, _place.Centre) > 40f)
            {
                Fall(s);
                return;
            }
            if (_mode == RingMode.Hands)
            {
                HoldEcho(s, n, p);
                return;
            }
            if (!s.Fighting)
            {
                if (s.T < RingRules.StepOutSeconds + RingRules.BowSeconds) return;
                n.Attack(p);
                s.Fighting = true;
                _clockOn = true;
                return;
            }
            if (n.Target == null || n.Target.IsDead || !n.Hostile) n.Attack(p);
            if (s.Foe.Offer == BattleAnswer.None || s.Free) return;
            s.Since += dt;
            s.OfferT -= dt;
            if (_mode == RingMode.First && (_lessonMet || s.Since > RingRules.OfferSeconds))
            {
                n.RingFree();
                s.Free = true;
                return;
            }
            if (s.Since > RingRules.OfferSeconds)
            {
                // A trial keeps asking, with a breath of free fighting in between so nobody stands around.
                n.RingFree();
                s.Since = -5f;
                return;
            }
            if (s.Since < 0f || s.OfferT > 0f) return;
            s.OfferT = 0.5f;
            if (!n.RingOffer(s.Foe.Offer)) s.Free = true;
        }

        private static readonly int[] CrewOf = { 0, 1, 4, 7, 2, 3, 5, 6 };

        private void Spawn(Slot s, PlayerController p)
        {
            s.Spawned = true;
            RingFoe foe = s.Foe;
            GangDef g = Gangs.Get(CrewOf[Mathf.Clamp((int)foe.Family, 0, 3) * 2 + (s.Index & 1)]);
            Appearance look = g != null ? Gangs.Look(g, _rand) : Appearance.Random(_rand);
            Vector3 at = PedManager.Ground(s.At + Vector3.up * 0.5f);
            if (Mathf.Abs(at.y - s.At.y) > 3f) at = s.At;
            float yaw = MathUtil.YawOf(MathUtil.Flat(p.transform.position - at));
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, yaw, NpcRole.Enemy, look, -1);
            if (n == null) return;
            // Owned at once, so a failure in the setup below can never leave a stray fighter behind.
            s.Npc = n;
            n.transform.SetParent(_root, true);
            n.Persistent = true;
            n.MissionTag = FoeTag;
            string name = (foe.Rank == 2 ? "Captain echo, " : foe.Rank == 1 ? "Elite echo, " : "Echo, ") + CrewRules.Name(foe.Family, foe.Kind);
            n.FightAs(foe.Kind, foe.Family, foe.Rank);
            if (foe.Rank == 1) n.MakeElite(name);
            else if (foe.Rank >= 2) n.MakeChampion(name, 0);
            n.DisplayName = name;
            // Echoes carry nothing and are worth nothing.
            n.DropsLoot = false;
            n.CashDrop = 0;
            if (foe.Slow) n.RingSlow(RingRules.SlowTell);
            if (_mode == RingMode.First && n.Health != null)
            {
                // The first bout is a lesson of a minute and a half, not a siege.
                n.Health.MaxHealth *= foe.Rank >= 2 ? 0.2f : 0.7f;
                n.Health.Health = n.Health.MaxHealth;
            }
            if (n.Health == null) return;
            // The echoes of the practice are whole again after every blow that would break them.
            if (_mode == RingMode.Hands) n.Health.OnLethal = delegate(DamageInfo info) { n.Health.Heal(n.Health.MaxHealth); return true; };
            else n.Health.OnLethal = delegate(DamageInfo info) { s.Fell = true; return true; };
        }

        /// <summary>An echo breaks: shards and sound, the count goes up, the object goes a moment later.</summary>
        private void Fall(Slot s)
        {
            _slots.Remove(s);
            _tally.Fallen++;
            Retire(s.Npc, 1.4f);
            s.Npc = null;
        }

        private static void Retire(NpcController n, float after)
        {
            if (n == null) return;
            try { n.RingRetire(true); }
            catch (Exception e) { Log.Exception(LogPrefix + "An echo leaves", e); }
            if (after <= 0f) Destroy(n.gameObject);
            else Destroy(n.gameObject, after);
        }

        private void NextWave(PlayerController p)
        {
            if (_mode == RingMode.Free)
            {
                Finish(RingEnd.Won, null);
                return;
            }
            if (_mode == RingMode.Hands)
            {
                // Something else removed all of them: they simply step out again.
                _queue.AddRange(HandFoes);
                _waveStep = 0;
                return;
            }
            if (_mode == RingMode.First)
            {
                if (_wave + 1 >= RingRules.FirstBout.Length) Finish(RingEnd.Won, null);
                else
                {
                    LoadWave(_wave + 1);
                    _gap = 1.2f;
                }
                return;
            }
            if (RingTrials.Won(_trial, _tally, _total))
            {
                Finish(RingEnd.Won, null);
                return;
            }
            if (RingTrials.Endless(_trial))
            {
                LoadWave(_wave);
                _gap = 0.8f;
                return;
            }
            if (_wave + 1 >= _trial.Waves.Length)
            {
                Finish(RingEnd.Won, null);
                return;
            }
            LoadWave(_wave + 1);
            _gap = 1.6f;
            Mend(p);
            if (Game.Abilities != null) Game.Abilities.Refill();
            Note("Wave " + (_wave + 1) + " of " + _trial.Waves.Length + ".", 3f);
        }

        /// <summary>People who wandered onto the floor are asked to go.</summary>
        private void KeepOthersOut()
        {
            List<NpcController> all = NpcController.All;
            for (int i = 0; i < all.Count; i++)
            {
                NpcController n = all[i];
                if (n == null || n == _keeper || n.IsDead || n.Role != NpcRole.Civilian || n.MissionTag == FoeTag) continue;
                if (MathUtil.FlatDistance(n.transform.position, _place.Centre) < RingPlace.Radius + 3f) n.Flee(_place.Centre, 6f);
            }
        }

        // ================================================================== what the fight tells the ring

        private void OnAnswered(BattleAnswer a, CharacterBase attacker, WarFamily f) { if (_fighting) _tally.Answer(a); }
        private void OnSetOff(CharacterBase target, WarFamily mark, WarFamily by, BattleSource source) { if (_fighting) _tally.SetOff((int)mark, (int)by); }
        private void OnPetTagged(CharacterBase target) { if (_fighting) _tally.LinkStrikes++; }
        private void OnBondForm(bool on) { if (_fighting && on) _tally.BondForms++; }
        private void OnSwapped(ArmKind main, ArmKind off) { if (_fighting) _tally.Swaps++; }

        // ================================================================== ending

        /// <summary>Ends the bout: the echoes go, the light changes, his own things come back, and a won bout pays.</summary>
        private void Finish(RingEnd end, string note)
        {
            if (!_fighting && !_loan) return;
            bool fought = _fighting;
            _fighting = false;
            if (_mode == RingMode.Endless)
            {
                HordeSystem.EndEndless();
                _tally.Fallen = HordeSystem.EndlessKills;
            }
            SendEchoesAway(1.4f);
            EndRival(end == RingEnd.Won, false);
            GiveBack(true);
            if (_place != null)
            {
                _place.Curtain(false, _family);
                _place.SetMood(end == RingEnd.Won ? RingMood.Won : end == RingEnd.Lost ? RingMood.Lost : RingMood.Ready, _family);
                _moodUntil = Time.time + 6f;
            }
            if (!fought) return;
            Bouts++;
            LastWon = end == RingEnd.Won;
            LastSeconds = _clock;
            LastAnswers = _tally.AnswersGiven;
            LastDamage = _tally.DamageTaken;
            LastFallen = _tally.Fallen;
            LastEnd = end.ToString();
            RingResult r = new RingResult { End = end, Mode = _mode, Seconds = _clock, Answers = _tally.AnswersGiven, Damage = _tally.DamageTaken, Fallen = _tally.Fallen };
            r.Title = Title(_mode);
            try { Reward(r); }
            catch (Exception e) { Log.Exception(LogPrefix + "Rewards", e); }
            r.Says = RingRules.KeeperSays(end == RingEnd.Won || (_mode == RingMode.Endless && r.NewBest), end == RingEnd.Left || end == RingEnd.Skipped || end == RingEnd.Broken, _clock, r.NewBest);
            _result = r;
            Log.Info(LogPrefix + "Bout over: " + end + ", " + RingRules.Clock(_clock) + ", answers " + r.Answers + ", damage " + r.Damage.ToString("0") + ", fallen " + r.Fallen + ".");
            if (!string.IsNullOrEmpty(note)) Note(note, 4f);
            switch (end)
            {
                case RingEnd.Won:
                    if (Game.Hud != null) Game.Hud.Banner(_mode == RingMode.First ? "PROVEN" : _mode == RingMode.Hands ? _handsDone + " OF " + HandsAll : "WON",
                        _mode == RingMode.First ? "The ring knows your hands now." : _mode == RingMode.Hands ? "Your hands know the moves." : r.Title + "  " + RingRules.Clock(_clock), UIKit.Gold, 3.2f);
                    if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.8f, 1.15f);
                    if (Game.Cam != null) Game.Cam.Shake(0.2f);
                    // His last word is heard before the card stops the world.
                    _cardAt = Time.time + (_mode == RingMode.Rival ? 5.4f : _mode == RingMode.First ? 2.6f : 1.8f);
                    break;
                case RingEnd.Lost:
                    if (r.Waves > 0 && Game.Hud != null) Game.Hud.Banner((r.NewBest ? "NEW BEST: WAVE " : "WAVE ") + r.Waves, "The ring caught you. No harm done, you stand up whole.", UIKit.Gold, 3f);
                    else if (Game.Hud != null) Game.Hud.Banner("THE RING CAUGHT YOU", "No harm done. You stand up whole.", new Color(1f, 0.35f, 0.35f), 3f);
                    _cardAt = Time.time + 1.8f;
                    break;
                case RingEnd.Skipped:
                    _cardAt = Time.time + 0.4f;
                    break;
                case RingEnd.Left:
                    if (string.IsNullOrEmpty(note)) Note("You left the floor. The bout ends, and nothing is lost.", 4f);
                    // The endless breach only ends this way or by being caught, so its score is shown here too.
                    if (string.IsNullOrEmpty(note) && r.Waves > 0) _cardAt = Time.time + 1f;
                    break;
            }
        }

        /// <summary>
        /// Drops the bout without a word. With back his own powers return too; without it they are left alone, because a load
        /// or a new game has just written the right ones.
        /// </summary>
        private void Drop(bool back)
        {
            _cardAt = -1f;
            if (_panel != null) _panel.CloseSilently();
            EndRival(false, true);
            if (!_fighting && !_loan && _slots.Count == 0) return;
            _fighting = false;
            if (_mode == RingMode.Endless) HordeSystem.EndEndless();
            SendEchoesAway(0f);
            GiveBack(back);
            if (_place != null)
            {
                _place.Curtain(false, _family);
                _place.SetMood(RingMood.Ready, _family);
            }
        }

        private void Drop() { Drop(false); }

        private void SendEchoesAway(float after)
        {
            for (int i = 0; i < _slots.Count; i++) Retire(_slots[i].Npc, after);
            _slots.Clear();
            _queue.Clear();
            // Whatever of the ring is still under its root goes too.
            for (int i = _root != null ? _root.childCount - 1 : -1; i >= 0; i--)
            {
                NpcController n = _root.GetChild(i).GetComponent<NpcController>();
                if (n != null && n != _keeper && n.MissionTag == FoeTag && !n.RingRetired) Retire(n, after);
            }
        }

        /// <summary>The world and his body as they were: wardens may be called again, the ground is free, he is whole, the loan ends.</summary>
        private void GiveBack(bool back)
        {
            if (_hadSuppress && Game.Wanted != null) Game.Wanted.Suppressed = _ownSuppressed;
            _hadSuppress = false;
            LocalQuiet.Release(QuietKey);
            PlayerController p = Game.Player;
            if (p != null && p.Health != null)
            {
                if (_ringLethal != null && ReferenceEquals(p.Health.OnLethal, _ringLethal)) p.Health.OnLethal = _ownLethal;
                if (back)
                {
                    if (p.IsDead) p.Health.Revive(p.Health.MaxHealth);
                    p.Health.Heal(p.Health.MaxHealth);
                    p.Health.Burning = 0f;
                }
            }
            _ownLethal = null;
            _caught = false;
            EndLoan(back);
        }

        /// <summary>What a won bout pays: the first bout crystals of all four families, a trial its medals and its form, a free bout its best time.</summary>
        private void Reward(RingResult r)
        {
            BattleSave s = Save;
            if (_mode == RingMode.Endless)
            {
                // The waves have paid already; the card only says it.
                r.Waves = HordeSystem.EndlessWaves;
                r.BestWave = HordeSystem.EndlessBest;
                r.NewBest = HordeSystem.EndlessNewBest;
                if (HordeSystem.EndlessPaid > 0) r.Gains.Add(HordeSystem.EndlessPaid + " crystals of each family");
                return;
            }
            if (_mode == RingMode.Free)
            {
                string key = RingRules.Key(_setup);
                float best;
                _bestFree.TryGetValue(key, out best);
                r.Best = best;
                if (r.End != RingEnd.Won) return;
                r.NewBest = RingRules.Better(_clock, best);
                if (r.NewBest) _bestFree[key] = r.Best = _clock;
                return;
            }
            if (_mode == RingMode.Rival)
            {
                RewardRival(r);
                return;
            }
            if (_mode == RingMode.Hands)
            {
                if (r.End != RingEnd.Won || _handsDone < HandMoveRules.Moves || (s.Ring & HandsBit) != 0) return;
                s.Ring |= HandsBit;
                for (int f = 0; f < 4; f++) FamilyCrystals.Give((WarFamily)f, RingRules.FirstCrystals, false);
                Note("All ten hand moves: " + RingRules.FirstCrystals + " crystals of each family.", 5f);
                return;
            }
            if (_mode == RingMode.First)
            {
                if (r.End != RingEnd.Won || (s.Ring & FirstBit) != 0) return;
                s.Ring |= FirstBit;
                for (int f = 0; f < 4; f++) FamilyCrystals.Give((WarFamily)f, RingRules.FirstCrystals, false);
                r.Gains.Add(RingRules.FirstCrystals + " crystals of each family");
                if (Game.Gps != null && Game.Gps.LeadKey == LeadKey) Game.Gps.ClearLead();
                return;
            }
            int id = _trial.Id;
            r.Best = s.TrialBest[id];
            if (r.End != RingEnd.Won) return;
            s.Trials |= 1 << id;
            r.NewBest = RingRules.Better(_clock, s.TrialBest[id]);
            if (r.NewBest) s.TrialBest[id] = r.Best = _clock;
            r.Medal = RingTrials.Medal(_trial, _clock);
            int from, to;
            RingTrials.NewMedals(s.TrialMedal[id], r.Medal, out from, out to);
            for (int m = from; m <= to; m++)
            {
                TrialPay pay = RingTrials.Pay(_trial, m);
                if (pay.Family < 0) for (int f = 0; f < 4; f++) FamilyCrystals.Give((WarFamily)f, pay.Crystals, false);
                else FamilyCrystals.Give((WarFamily)pay.Family, pay.Crystals, false);
                r.Gains.Add(RingTrials.MedalNames[m] + ": " + pay.Crystals + (pay.Family < 0 ? " crystals of each family" : " " + RingRules.FamilyNames[pay.Family] + " crystals"));
                if (pay.Stone && Game.Player != null && PowerFacets.FindStone(Game.Player.ChestPosition)) r.Gains.Add("A facet stone");
            }
            if (r.Medal > s.TrialMedal[id]) s.TrialMedal[id] = r.Medal;
            if (_trial.Grant >= 0 && FormRewards.Earn((ArmKind)_trial.Grant, "its trial in the Proving Ring"))
            {
                string form = GauntletRules.Names[_trial.Grant];
                r.Gains.Add("The " + form + " is yours for good");
                if (Game.Hud != null) Game.Hud.Banner("THE " + form.ToUpperInvariant() + " IS YOURS", "Put it on at the style wheel.", CrystalUi.Family((ArmKind)_trial.Grant), 5f);
            }
        }

        /// <summary>After a won or lost bout the result card opens by itself; after the first bout the panel with all the choices.</summary>
        private void TickAfter()
        {
            if (_place != null && _moodUntil > 0f && Time.time > _moodUntil)
            {
                _moodUntil = 0f;
                _place.SetMood(_fighting ? RingMood.Bout : RingMood.Ready, _family);
            }
            if (_cardAt < 0f || Time.time < _cardAt || _fighting) return;
            _cardAt = -1f;
            if (_place == null || _panel == null || MathUtil.FlatDistance(Game.PlayerPosition, _place.Centre) > RingRules.AwayMetres + 10f) return;
            SeedSetup();
            // When something else owns the screen the card is simply not shown: the banner has said it already.
            _panel.Open(_mode == RingMode.First ? RingPanel.Page.Choose : _mode == RingMode.Hands ? RingPanel.Page.Hands : RingPanel.Page.Result);
        }
    }
}
