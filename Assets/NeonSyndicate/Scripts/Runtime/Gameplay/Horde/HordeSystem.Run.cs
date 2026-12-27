using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // One breach from its opening to its end: the opening, the waves with a breath between them, the boss, the fold. Every way
    // out goes through Release, which gives back everything the breach had taken from the world.
    public sealed partial class HordeSystem
    {
        /// <summary>Everything about the one breach that is open.</summary>
        private sealed class Run
        {
            public HordeKind Kind;
            public HordeStage Stage;
            /// <summary>Seconds in this stage, and since it opened.</summary>
            public float T, Clock;
            /// <summary>How long he has flown over it, and whether it sent its flying wave (once).</summary>
            public float Aloft;
            public bool Winged;
            /// <summary>The ground under the tear, the middle he has to stay near, and how far away he may go.</summary>
            public Vector3 At, Centre;
            public float Reach;
            public int Tier, Waves, Wave;
            public WarFamily Family;
            public bool Boss, InVeil, Pouring, LeaderDown;
            public Mark Mark;
            public Action<bool> Done;
            public GRand Rand;
            public GameObject Tear;
            public HordeSwarm Swarm;
            public HordeBoss Leader;
            /// <summary>Swarmers of this wave (or of this pack of the boss), and how many of them came out.</summary>
            public int Total, Poured;
            public float Pour, FoeWait, PackWait, Away;
            /// <summary>Seconds since the swarm of this wave broke while full enemies still stand.</summary>
            public float Lull;
            /// <summary>Full enemies that still wait in the tear.</summary>
            public readonly List<HordeFoe> Queue = new List<HordeFoe>(4);
            public int Kills, Crystals, Foes;
            /// <summary>The tier the swarm has the numbers of, and the family of the first wave (the endless breach changes both).</summary>
            public int Woken;
            public WarFamily First;
        }

        private const float OpeningSeconds = 2.2f, PourAfter = 0.6f, PourFan = 75f, FallSeconds = 2.6f, FoldSeconds = 1.7f, FoeGap = 4f, PackGap = 5f;
        private const float FoesFrom = 0.25f, FleeMetres = 30f;
        private const int Pack = 6, FirstPack = 12;

        // ---- readouts of the last breach, for the test bot
        /// <summary>How the last breach ended ("won", or the reason it folded), its seconds and its kills.</summary>
        public static string LastEnd { get; private set; }
        public static float LastSeconds { get; private set; }
        public static int LastKills { get; private set; }
        /// <summary>Breaches opened and won since the game started.</summary>
        public static int Opened { get; private set; }
        public static int Closed { get; private set; }

        private Run _run;
        private HordeSwarm _folding;
        private float _clearAt, _frameTime;
        private int _frames, _capStep, _capForced;
        private bool _heldWardens, _ownSuppressed;

        /// <summary>The most swarmers at once this PC can hold now (or the number the debug page forces).</summary>
        private int Cap { get { return _capForced > 0 ? _capForced : HordeRules.Cap(_capStep); } }

        // ================================================================== the beginning

        /// <summary>Opens a breach that is filled in (kind, place, tier, family, waves). False when something went wrong; then nothing is left.</summary>
        private bool Begin(Run r)
        {
            PlayerController p = Game.Player;
            FinishFold();
            DropStrays();
            PayPrizeNow(null);
            _run = r;
            InBreach = true;
            _troubles = 0;
            try
            {
                r.Rand = r.Rand ?? new GRand(unchecked(Environment.TickCount * 31 + ++_serial));
                r.InVeil = InVeil;
                r.First = r.Family;
                r.Stage = HordeStage.Opening;
                if (r.Kind != HordeKind.Endless)
                {
                    // The ring keeps the wardens and the others away by itself.
                    LocalQuiet.AcquireAdmission(QuietKey, r.Centre, QuietMetres);
                    HoldWardens(true);
                }
                if (r.Tear == null) r.Tear = BreachLook.Tear(r.At, r.Family, r.Tier);
                BreachLook.Stage(r.Tear, 0, r.Waves);
                r.Swarm = HordeSwarm.Make(transform);
                Wake(r);
                r.Swarm.Fallen -= OnFallen;
                r.Swarm.Fallen += OnFallen;
                Plan(r, 1);
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Opening a breach", e);
                Lose("a fault", true);
                return false;
            }
            Opened++;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.Power, 0.6f, 0.6f);
            if (Game.Cam != null) Game.Cam.Shake(0.35f);
            Pad.Rumble(0.6f, 0.2f, 0.6f);
            if (r.Kind != HordeKind.Endless && Game.Hud != null)
                Game.Hud.Banner(HordeRules.Tier(r.Tier).Name.ToUpperInvariant(), OpeningLine(r), CrystalUi.Family(r.Family), 3.4f);
            Log.Info(LogPrefix + r.Kind + " opens at " + r.At.ToString("0") + ": tier " + r.Tier + ", " + r.Family + ", " + r.Waves + " waves" + (r.Boss ? " and " + HordeBoss.Name(r.Tier) : "") + ", streak " + _streak + ".");
            if (p != null) Teach(p);
            return true;
        }

        /// <summary>The swarm wakes with the numbers of the tier. The gear trait against swarmers is taken off their health.</summary>
        private static void Wake(Run r)
        {
            r.Woken = r.Tier;
            float hit = Hit, city = CityHealth;
            r.Swarm.Begin(r.At, r.Tier, HordeRules.SwarmHealth(r.Tier, hit, city) / (1f + GearShare(AffixType.SwarmDamage)), HordeRules.Tier(r.Tier).Bite, hit * city);
        }

        private static string OpeningLine(Run r)
        {
            return RingRules.FamilyNames[(int)r.Family] + " breach, tier " + r.Tier + ". " + r.Waves + (r.Waves == 1 ? " wave." : " waves.");
        }

        /// <summary>Works out who comes in a wave: the number of swarmers and the full enemies among them.</summary>
        private void Plan(Run r, int wave)
        {
            r.Poured = 0;
            r.Pour = 0f;
            if (r.Kind == HordeKind.Endless)
            {
                // From wave to wave the family turns, and every fifth wave the swarmers are of the next tier.
                r.Family = (WarFamily)(((int)r.First + wave - 1) % FamilyCrystals.Families);
                r.Tier = HordeRules.EndlessTier(wave);
                r.Total = HordeRules.EndlessBodies(wave);
                r.Queue.Clear();
                if (HordeRules.EndlessFull(wave)) r.Queue.Add(new HordeFoe { Kind = (CrewKind)r.Rand.Range(0, 4), Rank = wave >= 12 ? 1 : 0 });
                return;
            }
            // A room may have more or fewer waves than its tier: the size follows how far in it is.
            HordeTier t = HordeRules.Tier(r.Tier);
            int like = r.Waves <= 1 ? t.Waves : 1 + Mathf.RoundToInt((wave - 1f) / (r.Waves - 1f) * (t.Waves - 1f));
            r.Total = HordeRules.Bodies(r.Tier, like);
            HordeRules.Foes(r.Tier, wave < 2 ? 1 : Mathf.Max(2, like), r.Rand, r.Queue);
        }

        // ================================================================== every frame

        private void TickRun(float dt, bool poll)
        {
            Run r = _run;
            PlayerController p = Game.Player;
            if (p == null || p.Health == null)
            {
                Lose("nobody is here", true);
                return;
            }
            r.T += dt;
            r.Clock += dt;
            if (r.Kind == HordeKind.Endless)
            {
                if (!RingSystem.BoutRunning)
                {
                    Lose("the bout is over", false);
                    return;
                }
            }
            else if (Ends(r, p, dt)) return;
            if (r.Swarm == null || !ReferenceEquals(r.Swarm, HordeSwarm.Instance))
            {
                // Something removed the swarm (it can only be a new scene): there is nothing left to fight.
                Lose("the swarm is gone", true);
                return;
            }
            // The swarm's own trait code sets this a few times a second without the hops of the gear.
            HordeSwarm.ExtraHops = (LootGauntlets.Active(LootGauntletRules.LongChain) ? 6 : 0) + GearHops;
            WatchFrames(r);
            TickFoes(r, p, poll);
            if (poll) SendPeopleAway(r);
            switch (r.Stage)
            {
                case HordeStage.Opening: if (r.T >= OpeningSeconds) StartWave(r, 1); break;
                case HordeStage.Wave: TickWave(r, p, dt); break;
                case HordeStage.Breath: TickBreath(r, p, dt); break;
                case HordeStage.BossComes: if (r.T >= BreachLook.OpenDelay) SummonBoss(r, p); break;
                case HordeStage.Boss: TickBoss(r, p, dt); break;
                case HordeStage.Falling:
                    if (r.T < (r.Leader != null ? FallSeconds : 0.8f)) break;
                    BreachLook.Fold(r.Tear, true);
                    r.Tear = null;
                    Go(r, HordeStage.Closing);
                    break;
                case HordeStage.Closing: if (r.T >= FoldSeconds) Win(r); break;
            }
        }

        private static void Go(Run r, HordeStage stage)
        {
            r.Stage = stage;
            r.T = 0f;
        }

        /// <summary>The ways out that are not a win: something greater begins, he shifts through the Veil, he goes away. True when the breach ended.</summary>
        private bool Ends(Run r, PlayerController p, float dt)
        {
            string greater = Greater();
            if (greater == null && InVeil != r.InVeil) greater = "the Veil";
            bool gone = p.InVehicle || (p.transform.position - r.Centre).sqrMagnitude > r.Reach * r.Reach;
            r.Away = gone ? r.Away + dt : 0f;
            bool left = r.Away >= HordeRules.LeaveSeconds;
            if (greater == null && !left) return false;
            if (r.Stage >= HordeStage.Falling)
            {
                // The boss is down: whatever comes now, the breach is won.
                Win(r);
                return true;
            }
            Lose(greater ?? "he left", greater != null);
            if (greater != null) Note("The breach folds: " + greater + " comes first.", 4f);
            else
            {
                Note("You went too far. The breach folds, and its mark stays.", 5f);
                EndStreak(null);
            }
            return true;
        }

        /// <summary>He was beaten: the breach folds without pay and the streak ends. A breach whose boss is down already counts as won.</summary>
        private void HeFell()
        {
            Run r = _run;
            if (r.Stage >= HordeStage.Falling) Win(r);
            else Lose("he fell", false);
            EndStreak(null);
        }

        // ================================================================== the waves

        private void StartWave(Run r, int wave)
        {
            r.Wave = wave;
            r.Lull = 0f;
            Go(r, HordeStage.Wave);
            r.FoeWait = 0f;
            if (r.Woken != r.Tier) Wake(r);
            r.Swarm.Angry = true;
            BreachLook.Stage(r.Tear, r.Kind == HordeKind.Endless ? 1 + (wave - 1) % 5 : wave, r.Kind == HordeKind.Endless ? 5 : r.Waves);
            SwarmFx.WaveRoar(r.Kind == HordeKind.Endless ? 1 + (wave - 1) % 6 : wave, r.Family);
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
            Pad.Rumble(0.45f, 0.1f, 0.7f);
        }

        private void TickWave(Run r, PlayerController p, float dt)
        {
            if (r.T < PourAfter) return;
            PourOut(r, p, dt);
            WingsUp(r, p, dt);
            r.FoeWait -= dt;
            if (r.Queue.Count > 0 && r.FoeWait <= 0f && r.Poured >= r.Total * FoesFrom && FoesAlive < HordeRules.MostFull)
            {
                r.FoeWait = FoeGap;
                StepOut(r, p);
            }
            int left = r.Total - r.Poured + r.Swarm.Alive;
            bool swarm = r.Poured >= r.Total && left <= r.Total - Mathf.CeilToInt(r.Total * HordeRules.WaveDone);
            // The crowd is the point of a breach: when only full enemies still stand, the next wave does not wait for the last
            // duel, it comes over them. Before the last wave ends all of them have to fall.
            r.Lull = swarm && r.Queue.Count == 0 ? r.Lull + dt : 0f;
            bool more = r.Kind == HordeKind.Endless || r.Wave < r.Waves;
            if (HordeRules.WaveOver(FoesAlive, r.Lull, more)) EndWave(r);
            else if (r.T >= HordeRules.WaveLongest && HordeRules.TimeEnds(r.Kind == HordeKind.Endless, left, r.Total, r.T)) EndWave(r);
        }

        /// <summary>Lets the rest of a wave or a pack out of the tear, faster with every tier, as many at once as the tier and the PC allow.</summary>
        private void PourOut(Run r, PlayerController p, float dt)
        {
            if (r.Poured >= r.Total)
            {
                StopPour(r);
                return;
            }
            int most = r.Kind == HordeKind.Endless ? Mathf.Min(Cap, SwarmMesh.Most) : HordeRules.AtOnce(r.Tier, Cap);
            if (!r.Pouring)
            {
                r.Pouring = true;
                BreachLook.Pour(r.Tear, true);
            }
            if (r.Swarm.Alive >= most) return;
            r.Pour = Mathf.Min(r.Pour + HordeRules.Pour(r.Tier) * dt, 6f);
            while (r.Pour >= 1f && r.Poured < r.Total && r.Swarm.Alive < most)
            {
                r.Pour -= 1f;
                if (!PourOne(r, p)) return;
                r.Poured++;
            }
        }

        /// <summary>He flies over the breach: once it sends a wave of flyers up to him (HordeSwarm.Sky).</summary>
        private void WingsUp(Run r, PlayerController p, float dt)
        {
            if (r.Winged || r.Kind == HordeKind.Room) return;
            r.Aloft = HordeSwarm.Aloft(p) && MathUtil.FlatDistance(p.transform.position, r.At) < 95f ? r.Aloft + dt : 0f;
            if (r.Aloft < 3f) return;
            r.Winged = true;
            Vector3 tear = r.At + Vector3.up * 3f;
            // A full crowd makes room: some of those that run go back into the tear and come out of it with wings.
            r.Poured = Mathf.Max(0, r.Poured - r.Swarm.MakeRoom(HordeSwarm.WingRow * HordeSwarm.WingRows, tear));
            r.Swarm.BeginWings(tear, r.Family);
            for (int i = 0; i < HordeSwarm.WingRow * HordeSwarm.WingRows; i++) r.Swarm.Fly(i % 3 == 0 ? (int)SwarmKind.GlassEye : HordeRules.KindFor(r.Family, r.Rand), i);
            SkyFightFx.Ribbon(tear, SkyHunter.Middle(p), r.Family, 2.4f);
            SwarmFx.WaveRoar(5, r.Family);
            Note("WINGS FROM THE TEAR. They come in rows: roll through a lit lane, or bite and breathe into the row.", 5f);
            MoveBook.Teach("sky.fight");
            Log.Info(LogPrefix + "A flying wave leaves the tear.");
        }

        private static void StopPour(Run r)
        {
            if (!r.Pouring) return;
            r.Pouring = false;
            BreachLook.Pour(r.Tear, false);
        }

        /// <summary>A spot around him where one can break out of the ground: level with the tear, in the open, inside the breach.</summary>
        private static bool GroundSpot(Run r, PlayerController p, out Vector3 spot)
        {
            Vector3 me = p.transform.position;
            float limit = Mathf.Min(r.Reach, HordeRules.SiteRadius + 4f) - 1.5f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = me + MathUtil.DirFromYaw(r.Rand.Range(0f, 360f)) * r.Rand.Range(HordeRules.GroundNear, HordeRules.GroundFar);
                if (MathUtil.FlatDistance(at, r.Centre) > limit) continue;
                RaycastHit hit;
                if (!Physics.Raycast(new Vector3(at.x, r.At.y + 3f, at.z), Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(hit.point.y - r.At.y) > 1.8f || hit.normal.y < 0.8f) continue;
                if (Physics.CheckSphere(hit.point + Vector3.up * 0.95f, 0.45f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                spot = hit.point;
                return true;
            }
            spot = Vector3.zero;
            return false;
        }

        /// <summary>One swarmer tumbles out of the mouth, or breaks out of the ground, and runs in a wide fan around him. False when every row is taken.</summary>
        private static bool PourOne(Run r, PlayerController p)
        {
            Vector3 hole;
            if (r.Poured >= 8 && r.Rand.Chance(HordeRules.GroundShare) && GroundSpot(r, p, out hole))
                return r.Swarm.Add(HordeRules.KindFor(r.Family, r.Rand), hole, MathUtil.Flat(p.transform.position - hole)) >= 0;
            Vector3 to = MathUtil.Flat(p.transform.position - r.At);
            if (to.sqrMagnitude < 1f) to = MathUtil.Flat(p.transform.forward);
            float yaw = MathUtil.YawOf(to);
            Vector3 way = MathUtil.DirFromYaw(yaw + r.Rand.Range(-PourFan, PourFan));
            Vector3 at = r.At + MathUtil.DirFromYaw(yaw + 90f) * (r.Rand.Range(-1f, 1f) * BreachShapes.TearWide(r.Tier)) + way * 0.4f;
            return r.Swarm.Add(HordeRules.KindFor(r.Family, r.Rand), at, way) >= 0;
        }

        /// <summary>The wave is over: the last ones break, crystals fly to him, the tear breathes and the next wave is worked out.</summary>
        private void EndWave(Run r)
        {
            int left = r.Total - r.Poured + r.Swarm.Alive;
            float share = r.Total > 0 ? 1f - left / (float)r.Total : 1f;
            StopPour(r);
            r.Swarm.Angry = false;
            r.Swarm.ShatterAll();
            PlaceSounds.Gap(PlaceSounds.WaveDown, r.Family, r.At);
            PayWave(r, share >= HordeRules.WaveDone ? 1f : share);
            BreachLook.Stage(r.Tear, 0, r.Kind == HordeKind.Endless ? 5 : r.Waves);
            Log.Info(LogPrefix + "Wave " + r.Wave + " over after " + r.T.ToString("0") + " s, " + left + " left, " + FoesAlive + " full enemies, cap " + Cap + ", swarm " + HordeSwarm.Cost.ToString("0.00") + " ms.");
            if (r.Kind == HordeKind.Endless)
            {
                EndlessWaveDone(r);
                if (HordeRules.EndlessBoss(r.Wave))
                {
                    r.Queue.Clear();
                    Go(r, HordeStage.BossComes);
                    BreachLook.Open(r.Tear);
                    return;
                }
                Plan(r, r.Wave + 1);
                Go(r, HordeStage.Breath);
                return;
            }
            if (r.Wave < r.Waves)
            {
                Plan(r, r.Wave + 1);
                Go(r, HordeStage.Breath);
            }
            else if (r.Boss)
            {
                r.Queue.Clear();
                Go(r, HordeStage.Breath);
            }
            else Go(r, HordeStage.Falling);
        }

        /// <summary>Six seconds of quiet. His health comes back a little, and the next wave gathers.</summary>
        private void TickBreath(Run r, PlayerController p, float dt)
        {
            if (!p.IsDead) p.Health.Heal(p.Health.MaxHealth * HordeRules.BreathHeals * dt / HordeRules.Breath);
            if (r.T < HordeRules.Breath) return;
            if (r.Kind == HordeKind.Endless || r.Wave < r.Waves)
            {
                StartWave(r, r.Wave + 1);
                return;
            }
            Go(r, HordeStage.BossComes);
            BreachLook.Open(r.Tear);
        }

        // ================================================================== the end

        private void Win(Run r)
        {
            Closed++;
            bool prize = r.Kind == HordeKind.Breach;
            Release(r, true, false);
            if (!prize) return;
            try { PayWin(r); }
            catch (Exception e) { Log.Exception(LogPrefix + "The chest", e); }
        }

        /// <summary>The breach folds without a win. Hard means that everything of it is gone in this frame.</summary>
        private void Lose(string why, bool hard)
        {
            Run r = _run;
            if (r == null) return;
            if (!hard) PlaceSounds.Gap(PlaceSounds.KindEnd, r.Family, r.At);
            Release(r, false, hard);
            LastEnd = why;
        }

        /// <summary>
        /// The one way out of a breach, whatever ended it. Every step stands alone, so that a fault in one of them can never
        /// keep the others from happening.
        /// </summary>
        private void Release(Run r, bool won, bool hard)
        {
            _run = null;
            InBreach = false;
            LastEnd = won ? "won" : LastEnd;
            LastSeconds = r.Clock;
            LastKills = r.Kills;
            Safe("quiet", delegate { if (r.Kind != HordeKind.Endless) LocalQuiet.Release(QuietKey); });
            Safe("wardens", delegate { HoldWardens(false); });
            Safe("fighters", delegate { SendFoesAway(hard ? 0f : 1.4f); });
            Safe("boss", delegate { if (r.Leader != null && !won) r.Leader.Fold(); });
            Safe("swarm", delegate
            {
                if (r.Swarm == null) return;
                r.Swarm.Fallen -= OnFallen;
                r.Swarm.Angry = false;
                if (hard || won)
                {
                    r.Swarm.Clear();
                    return;
                }
                // They break where they stand; when he fell nothing moves any more, so they are simply taken away with the picture.
                if (Game.IsPlaying) r.Swarm.ShatterAll();
                _folding = r.Swarm;
                _clearAt = Time.time + 0.9f;
            });
            Safe("tear", delegate
            {
                if (r.Tear != null)
                {
                    if (hard) Destroy(r.Tear);
                    else BreachLook.Fold(r.Tear, won);
                }
                r.Tear = null;
                if (r.Mark == null) return;
                r.Mark.Tear = null;
                r.Mark.ClosedUntil = Time.time + HordeRules.ComeBackAfter;
                if (won) CloseMark(r.Mark, true);
            });
            HordeSwarm.ExtraHops = LootGauntlets.Active(LootGauntletRules.LongChain) ? 6 : 0;
            Log.Info(LogPrefix + r.Kind + " over: " + (won ? "won" : "folded") + " after " + r.Clock.ToString("0") + " s in wave " + r.Wave + ", stage " + r.Stage + ", " + r.Kills + " swarmers, " + r.Foes + " fighters, " + r.Crystals + " crystals.");
            Action<bool> done = r.Done;
            r.Done = null;
            if (done != null) Safe("answer", delegate { done(won); });
        }

        private static void Safe(string what, Action step)
        {
            try { step(); }
            catch (Exception e) { Log.Exception(LogPrefix + "Cleaning up: " + what, e); }
        }

        /// <summary>A moment after a soft fold the broken swarm goes to sleep.</summary>
        private void TickFold()
        {
            if (_folding != null && Time.time >= _clearAt) FinishFold();
        }

        private void FinishFold()
        {
            HordeSwarm s = _folding;
            _folding = null;
            if (s != null) s.Clear();
        }

        // ================================================================== around it

        /// <summary>Nobody calls the wardens on a breach: his own setting is kept and comes back on every way out.</summary>
        private void HoldWardens(bool on)
        {
            if (on == _heldWardens) return;
            _heldWardens = on;
            if (Game.Wanted == null) return;
            if (on)
            {
                _ownSuppressed = Game.Wanted.Suppressed;
                Game.Wanted.Suppressed = true;
            }
            else Game.Wanted.Suppressed = _ownSuppressed;
        }

        /// <summary>People who happen to be near run away from the tear.</summary>
        private static void SendPeopleAway(Run r)
        {
            if (r.Kind == HordeKind.Endless) return;
            List<NpcController> all = NpcController.All;
            for (int i = 0; i < all.Count; i++)
            {
                NpcController n = all[i];
                if (n == null || n.IsDead || n.Role != NpcRole.Civilian || n.State == NpcState.Flee) continue;
                if (MathUtil.FlatSqrDistance(n.transform.position, r.Centre) < FleeMetres * FleeMetres) n.Flee(r.Centre, 9f);
            }
        }

        /// <summary>Every four seconds with a crowd on the ground: long frames mean fewer bodies at once, short ones bring them back.</summary>
        private void WatchFrames(Run r)
        {
            if (r.Swarm.Alive < 20)
            {
                _frameTime = 0f;
                _frames = 0;
                return;
            }
            _frameTime += Time.unscaledDeltaTime;
            _frames++;
            if (_frameTime < 4f) return;
            int next = HordeRules.CapStep(_capStep, _frameTime * 1000f / _frames);
            if (next != _capStep) Log.Info(LogPrefix + "Frames of " + (_frameTime * 1000f / _frames).ToString("0.0") + " ms: at most " + HordeRules.Cap(next) + " swarmers at once.");
            _capStep = next;
            _frameTime = 0f;
            _frames = 0;
        }
    }
}
