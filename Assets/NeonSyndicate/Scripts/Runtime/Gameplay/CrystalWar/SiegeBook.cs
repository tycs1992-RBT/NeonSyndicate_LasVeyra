using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>A read-only copy of one keep's state, for views. Changing it changes nothing.</summary>
    public sealed class KeepStatus
    {
        public string Id;
        public int Index;
        public SiegeState State;
        public int Pylons;
        public int PylonMask;
        public float Siphon;
        public bool SiphonFull;
        public bool FirstSiphonDone;
        public bool Suspended;
        public int Level;
        public float AwaySeconds;
        public float ClaimedAt;
        public float AttackAt;
        public bool Announced;
        public bool AttackRunning;
        public float AttackElapsed;
        /// <summary>Seconds the player has been away from a running defense (lost at the grace).</summary>
        public float AttackAway;
        public int Attacks;
        public float AftershockUntil;
        public float ShatteredAt;
        public float TributeDays;

        public int PylonsDown { get { return SiegeBook.BitCount(PylonMask); } }
        public bool PylonDown(int index) { return index >= 0 && index < 31 && (PylonMask & (1 << index)) != 0; }
        /// <summary>Alerted, ward down or siphoning (not yet full) and not suspended.</summary>
        public bool Active { get { return SiegeBook.IsOpenState(State, SiphonFull) && !Suspended; } }
        public bool WardUp { get { return State == SiegeState.Dormant || State == SiegeState.Alerted; } }
        public bool AwaitingChoice { get { return State == SiegeState.Siphoning && SiphonFull; } }
        public float SiphonShare { get { return Math.Max(0f, Math.Min(1f, Siphon / SiegeBook.SiphonSeconds)); } }
        /// <summary>Seconds until a left siege's ward returns.</summary>
        public float WardReturnIn
        {
            get
            {
                if (!SiegeBook.IsOpenState(State, SiphonFull)) return 0f;
                float limit = PylonMask == 0 && Siphon <= 0f ? SiegeBook.QuietReturnSeconds : SiegeBook.WardReturnSeconds;
                return Math.Max(0f, limit - AwaySeconds);
            }
        }
    }

    /// <summary>
    /// The Crystal War's book: every keep's siege state, the Strains, the Resonator sockets, the tribute and the War
    /// Clock. It is a deterministic state machine in the style of StrongholdBook. Every change is a guarded request
    /// method that refuses what the rules do not allow (and returns false); the book decides and views only display.
    /// This is the multiplayer boundary: no view ever writes state, and randomness comes from seeded streams.
    /// Engine-free and tested offline.
    /// </summary>
    public sealed partial class SiegeBook
    {
        /// <summary>Seconds of standing in the shard ring a full siphon takes.</summary>
        public const float SiphonSeconds = 75f;
        /// <summary>A left siege's ward returns after this many seconds away (ten minutes).</summary>
        public const float WardReturnSeconds = 600f;
        /// <summary>An alert where nothing was broken stands down after this long away.</summary>
        public const float QuietReturnSeconds = 30f;
        /// <summary>The longest step one siphon advance may take (a hitch never jumps the bar).</summary>
        public const float MaxStep = 0.25f;
        public const int MaxLevel = 5;

        private sealed class Keep
        {
            public string Id;
            public int Index;
            public int Pylons;
            public SiegeState State;
            public int PylonMask;
            public float Siphon;
            public bool SiphonFull;
            public bool FirstSiphonDone;
            public bool Suspended;
            public int Level;
            public float Away;
            public float ClaimedAt = -1f;
            public float AttackAt = -1f;
            public bool Announced;
            public bool AttackRunning;
            public float AttackElapsed;
            public float AttackAway;
            public bool PostponeNoted;
            public int Attacks;
            public float AftershockUntil = -1f;
            public float ShatteredAt = -1f;
            public float TributeDays;
            public bool TributeFullNoted;
        }

        private readonly KeepCatalog _catalog;
        private readonly int _seed;
        private readonly List<Keep> _keeps = new List<Keep>();
        private readonly List<string> _owned = new List<string>();
        private readonly List<string> _sockets = new List<string>();
        private readonly List<string> _pending = new List<string>();
        private int _serial;
        private int _coreLevel = 1;
        private float _lastNow = -1f;

        /// <summary>Counts accepted changes, so a view can tell when to refresh what it shows.</summary>
        public int Revision { get; private set; }
        public int Count { get { return _keeps.Count; } }
        public KeepCatalog Catalog { get { return _catalog; } }
        public IList<string> StrainsOwned { get { return _owned.AsReadOnly(); } }
        public IList<string> Sockets { get { return _sockets.AsReadOnly(); } }
        public IList<string> PendingEchoes { get { return _pending.AsReadOnly(); } }

        /// <summary>The keep whose siege is running (alerted, ward down or siphoning, not suspended), or null.</summary>
        public string ActiveSiege
        {
            get { foreach (Keep k in _keeps) if (Running(k)) return k.Id; return null; }
        }

        /// <summary>The keep whose counterattack is being fought right now, or null.</summary>
        public string ActiveAttack
        {
            get { foreach (Keep k in _keeps) if (k.AttackRunning) return k.Id; return null; }
        }

        public SiegeBook(KeepCatalog catalog, int seed)
        {
            if (catalog == null) throw new ArgumentNullException("catalog");
            List<string> errors = new List<string>();
            if (!catalog.Validate(null, null, null, errors)) throw new InvalidOperationException("The keep catalog is invalid: " + string.Join("; ", errors.ToArray()));
            _catalog = catalog;
            _seed = seed;
            Reset();
        }

        /// <summary>A fresh war: every keep dormant with its ward up, no Strains, empty sockets.</summary>
        /// <summary>What the crystal battle remembers: the forms in both hands, mastery, quick powers, facets and the pets' experience.</summary>
        public BattleSave Battle { get; private set; } = new BattleSave();

        /// <summary>What the breaches remember: wins, the marks that stand on the map, streaks.</summary>
        public HordeSave Horde { get; private set; } = new HordeSave();

        public void Reset()
        {
            Battle = new BattleSave();
            Horde = new HordeSave();
            _keeps.Clear();
            for (int i = 0; i < _catalog.keeps.Count; i++)
            {
                KeepDefinition d = _catalog.keeps[i];
                _keeps.Add(new Keep { Id = d.id, Index = i, Pylons = d.pylons, Level = Math.Max(1, Math.Min(MaxLevel, d.level)), State = SiegeState.Dormant });
            }
            _owned.Clear();
            _pending.Clear();
            _sockets.Clear();
            for (int i = 0; i < StrainRules.SocketCount; i++) _sockets.Add("");
            _coreLevel = 1;
            _serial = 0;
            _lastNow = -1f;
            Changed();
        }

        public string IdAt(int index) { return index >= 0 && index < _keeps.Count ? _keeps[index].Id : null; }
        public KeepDefinition Definition(string id) { return _catalog.Find(id); }

        public KeepStatus Status(string id)
        {
            Keep k = Find(id);
            if (k == null) return null;
            return new KeepStatus
            {
                Id = k.Id, Index = k.Index, State = k.State, Pylons = k.Pylons, PylonMask = k.PylonMask, Siphon = k.Siphon,
                SiphonFull = k.SiphonFull, FirstSiphonDone = k.FirstSiphonDone, Suspended = k.Suspended, Level = k.Level,
                AwaySeconds = k.Away, ClaimedAt = k.ClaimedAt, AttackAt = k.AttackAt, Announced = k.Announced,
                AttackRunning = k.AttackRunning, AttackElapsed = k.AttackElapsed, AttackAway = k.AttackAway, Attacks = k.Attacks,
                AftershockUntil = k.AftershockUntil, ShatteredAt = k.ShatteredAt, TributeDays = k.TributeDays
            };
        }

        // ================================================================== the siege

        /// <summary>
        /// The player came close to a dormant keep: the siege begins (the garrison wakes, the pylons can break). A
        /// suspended siege at this keep resumes instead, with everything broken still broken. Starting a siege here
        /// ends any other open siege at no cost (its ward returns). Refused while the war is closed or a story mission
        /// runs, and while a counterattack is being fought.
        /// </summary>
        public bool Begin(string id, bool warOpen, bool storyMission)
        {
            Keep k = Find(id);
            if (k == null || !warOpen || storyMission || ActiveAttack != null) return false;
            if (IsOpenState(k.State, k.SiphonFull) && k.Suspended)
            {
                k.Suspended = false;
                k.Away = 0f;
                EndOthers(k);
                Changed();
                return true;
            }
            if (k.State != SiegeState.Dormant) return false;
            EndOthers(k);
            k.State = SiegeState.Alerted;
            k.PylonMask = 0;
            k.Siphon = 0f;
            k.SiphonFull = false;
            k.Suspended = false;
            k.Away = 0f;
            Changed();
            return true;
        }

        /// <summary>A ward pylon broke. When the last one falls the ward is down and the shard ring opens.</summary>
        public bool DestroyPylon(string id, int index)
        {
            Keep k = Find(id);
            if (k == null || k.State != SiegeState.Alerted || k.Suspended || index < 0 || index >= k.Pylons) return false;
            int bit = 1 << index;
            if ((k.PylonMask & bit) != 0) return false;
            k.PylonMask |= bit;
            if (BitCount(k.PylonMask) >= k.Pylons) k.State = SiegeState.WardDown;
            Changed();
            return true;
        }

        /// <summary>
        /// One step of the siphon. It only moves while the player stands in the shard ring; outside it simply waits
        /// (it never resets). When it fills, the choice is due; the first fill at a keep also adds its Strain echo.
        /// </summary>
        public SiphonResult AdvanceSiphon(string id, float dt, bool inRing)
        {
            Keep k = Find(id);
            if (k == null || !inRing || k.Suspended || float.IsNaN(dt) || float.IsInfinity(dt) || dt <= 0f) return SiphonResult.None;
            if (k.State != SiegeState.WardDown && !(k.State == SiegeState.Siphoning && !k.SiphonFull)) return SiphonResult.None;
            bool started = k.State == SiegeState.WardDown;
            k.State = SiegeState.Siphoning;
            k.Away = 0f;
            k.Siphon = Math.Min(SiphonSeconds, k.Siphon + Math.Min(MaxStep, dt));
            if (k.Siphon + 0.0001f < SiphonSeconds)
            {
                if (started) Changed();
                return SiphonResult.Progress;
            }
            k.Siphon = SiphonSeconds;
            k.SiphonFull = true;
            bool first = !k.FirstSiphonDone;
            if (first)
            {
                k.FirstSiphonDone = true;
                string strain = _catalog.keeps[k.Index].strain;
                if (!_owned.Contains(strain) && !_pending.Contains(strain)) _pending.Add(strain);
            }
            Changed();
            return first ? SiphonResult.CompletedFirst : SiphonResult.Completed;
        }

        /// <summary>The choice at a full siphon: Claim (tribute, one counterattack later) or Shatter (ruins, then a rebuild).</summary>
        public bool Choose(string id, SiegeChoice choice, float now)
        {
            Keep k = Find(id);
            if (k == null || k.State != SiegeState.Siphoning || !k.SiphonFull || float.IsNaN(now) || float.IsInfinity(now) || now < 0f) return false;
            if (choice != SiegeChoice.Claim && choice != SiegeChoice.Shatter) return false;
            k.Siphon = 0f;
            k.SiphonFull = false;
            k.PylonMask = 0;
            k.Away = 0f;
            k.Suspended = false;
            k.TributeDays = 0f;
            k.TributeFullNoted = false;
            k.AttackRunning = false;
            k.AttackElapsed = 0f;
            k.AttackAway = 0f;
            k.Announced = false;
            k.PostponeNoted = false;
            if (choice == SiegeChoice.Claim)
            {
                k.State = SiegeState.Claimed;
                k.ClaimedAt = now;
                _serial++;
                k.AttackAt = WarClockRules.FirstAttackAt(now, WarRandom.For(_seed, k.Index, _serial));
                k.ShatteredAt = -1f;
            }
            else
            {
                k.State = SiegeState.Shattered;
                k.ShatteredAt = now;
                k.ClaimedAt = -1f;
                k.AttackAt = -1f;
            }
            Changed();
            return true;
        }

        /// <summary>
        /// The player left, fell or gave up: the fighting stops and the siege waits. Nothing is lost; if he stays away
        /// for ten minutes the ward returns. Coming back resumes it (Begin).
        /// </summary>
        public bool Abandon(string id)
        {
            Keep k = Find(id);
            if (k == null || !Running(k)) return false;
            k.Suspended = true;
            Changed();
            return true;
        }

        // ================================================================== the clock

        /// <summary>
        /// Advances every keep: the away timer of a left siege, tribute at claimed keeps, the counterattack (announced,
        /// started when the player is at that keep, otherwise resolved by the rules with the loss cap), and the ruins and
        /// rebuild after a Shatter. presentAt is the keep the player stands at (null when at none). dtSeconds is active
        /// play time; now is the absolute in-game hour. Events for the player go into events (may be null).
        /// </summary>
        public void Tick(float dtSeconds, float now, string presentAt, bool storyMission, List<WarEvent> events)
        {
            if (float.IsNaN(dtSeconds) || float.IsInfinity(dtSeconds) || dtSeconds < 0f) dtSeconds = 0f;
            if (float.IsNaN(now) || float.IsInfinity(now) || now < 0f) return;
            float dtHours = _lastNow >= 0f && now >= _lastNow ? now - _lastNow : 0f;
            _lastNow = now;
            foreach (Keep k in _keeps)
            {
                bool here = presentAt != null && presentAt == k.Id;
                if (IsOpenState(k.State, k.SiphonFull))
                {
                    if (here && !k.Suspended) k.Away = 0f;
                    else
                    {
                        k.Away += dtSeconds;
                        float limit = k.PylonMask == 0 && k.Siphon <= 0f ? QuietReturnSeconds : WardReturnSeconds;
                        if (k.Away >= limit)
                        {
                            WardReturns(k);
                            Add(events, WarEventKind.WardReturned, k.Id, 0f);
                        }
                    }
                }
                if (k.State == SiegeState.Claimed) ClaimedTick(k, dtSeconds, dtHours, now, here, storyMission, events);
                else if (k.State == SiegeState.Shattered && now >= WarClockRules.RuinEnds(k.ShatteredAt))
                {
                    k.State = SiegeState.Rebuilding;
                    Changed();
                    Add(events, WarEventKind.RebuildStarted, k.Id, 0f);
                }
                if (k.State == SiegeState.Rebuilding && now >= WarClockRules.RebuildEnds(k.ShatteredAt))
                {
                    k.State = SiegeState.Dormant;
                    k.Level = Math.Min(MaxLevel, k.Level + 1);
                    k.ShatteredAt = -1f;
                    k.PylonMask = 0;
                    k.Siphon = 0f;
                    Changed();
                    Add(events, WarEventKind.Rebuilt, k.Id, 0f);
                }
            }
        }

        private void ClaimedTick(Keep k, float dtSeconds, float dtHours, float now, bool here, bool storyMission, List<WarEvent> events)
        {
            float before = k.TributeDays;
            k.TributeDays = WarClockRules.Accrue(k.TributeDays, dtHours);
            if (!k.TributeFullNoted && k.TributeDays >= WarClockRules.TributeCapDays - 0.0001f && before < k.TributeDays)
            {
                k.TributeFullNoted = true;
                Add(events, WarEventKind.TributeFull, k.Id, 0f);
            }
            if (k.AttackRunning)
            {
                if (!here)
                {
                    // A short step away (chasing an attacker, a dodge through the Veil) is forgiven; a long one loses the defense.
                    k.AttackAway += dtSeconds;
                    if (k.AttackAway >= WarClockRules.CounterattackGraceSeconds) Resolve(k, false, now, events);
                    return;
                }
                k.AttackAway = 0f;
                k.AttackElapsed += dtSeconds;
                if (k.AttackElapsed >= WarClockRules.CounterattackSeconds) Resolve(k, true, now, events);
                return;
            }
            if (k.AttackAt < 0f)
            {
                // CW6: a save from before the repeating clock had its one attack; the syndicate plans the next.
                k.AttackAt = PlanNext(k, now);
                Changed();
                return;
            }
            if (!k.Announced && now >= WarClockRules.AnnounceAt(k.AttackAt))
            {
                // Every attack is announced at least the lead ahead, even if the clock jumped past the planned hour.
                k.Announced = true;
                k.AttackAt = Math.Max(k.AttackAt, now + WarClockRules.AnnounceLeadHours);
                Changed();
                Add(events, WarEventKind.AttackAnnounced, k.Id, 0f);
                return;
            }
            if (!k.Announced || now < k.AttackAt) return;
            bool otherSiege = ActiveSiege != null || OtherAttack(k);
            if (!WarClockRules.MayStart(now, k.AttackAt, storyMission, otherSiege, k.AftershockUntil))
            {
                k.AttackAt = Math.Max(WarClockRules.Postponed(now), k.AftershockUntil);
                if (!k.PostponeNoted)
                {
                    k.PostponeNoted = true;
                    Add(events, WarEventKind.AttackPostponed, k.Id, 0f);
                }
                Changed();
                return;
            }
            if (here)
            {
                k.AttackRunning = true;
                k.AttackElapsed = 0f;
                k.AttackAway = 0f;
                Changed();
                Add(events, WarEventKind.AttackStarted, k.Id, 0f);
            }
            else Resolve(k, false, now, events);
        }

        /// <summary>The player fell during the counterattack: it is lost (at most a quarter of the stored tribute).</summary>
        public bool FailCounterattack(string id, float now, List<WarEvent> events)
        {
            Keep k = Find(id);
            if (k == null || !k.AttackRunning || float.IsNaN(now)) return false;
            Resolve(k, false, now, events);
            return true;
        }

        private void Resolve(Keep k, bool held, float now, List<WarEvent> events)
        {
            float lost = 0f;
            if (held) k.TributeDays = Math.Min(WarClockRules.TributeCapDays, k.TributeDays + WarClockRules.DefendBonusDays);
            else
            {
                lost = WarClockRules.LossDays(k.TributeDays);
                k.TributeDays = Math.Max(0f, k.TributeDays - lost);
            }
            k.AttackRunning = false;
            k.AttackElapsed = 0f;
            k.AttackAway = 0f;
            k.Attacks++;
            k.Announced = false;
            k.PostponeNoted = false;
            // CW6: the War Clock plans the next one, a day or two later (after the aftershock ward).
            k.AttackAt = PlanNext(k, now);
            k.AftershockUntil = now + WarClockRules.AftershockHours;
            if (k.TributeDays < WarClockRules.TributeCapDays - 0.0001f) k.TributeFullNoted = false;
            Changed();
            Add(events, held ? WarEventKind.AttackHeld : WarEventKind.AttackLost, k.Id, lost);
        }

        /// <summary>CW6: the hour of the next attack on a claimed keep, seeded, never close to an attack on another keep.</summary>
        private float PlanNext(Keep k, float now)
        {
            _serial++;
            List<float> others = new List<float>();
            foreach (Keep o in _keeps) if (o != k && o.State == SiegeState.Claimed && o.AttackAt >= 0f) others.Add(o.AttackAt);
            return WarRepeatRules.NextAttackAt(now, WarRandom.For(_seed, k.Index, _serial), others);
        }

        /// <summary>
        /// CW3: takes a share of the tribute stored at one claimed keep (a lost night at home, or the Flight Dais flying it
        /// home) and returns the in-game days it was worth.
        /// </summary>
        public float TakeTribute(string id, float share)
        {
            Keep k = Find(id);
            if (k == null || k.State != SiegeState.Claimed || k.AttackRunning || float.IsNaN(share) || share <= 0f) return 0f;
            float days = k.TributeDays * Math.Min(1f, share);
            k.TributeDays = Math.Max(0f, k.TributeDays - days);
            if (k.TributeDays < WarClockRules.TributeCapDays - 0.0001f) k.TributeFullNoted = false;
            Changed();
            return days;
        }

        // ================================================================== tribute and Strains

        /// <summary>Pays out the tribute stored at a claimed keep (whole money and material pieces).</summary>
        public bool CollectTribute(string id, out int money, out int material)
        {
            money = 0;
            material = 0;
            Keep k = Find(id);
            if (k == null || k.State != SiegeState.Claimed || k.AttackRunning) return false;
            KeepDefinition d = _catalog.keeps[k.Index];
            money = WarClockRules.Money(k.TributeDays, d.tributeMoney);
            material = WarClockRules.Material(k.TributeDays, d.tributeMaterialCount);
            if (money <= 0 && material <= 0) return false;
            k.TributeDays = 0f;
            k.TributeFullNoted = false;
            Changed();
            return true;
        }

        /// <summary>A carried echo becomes a Strain at the Hearthspire core (and takes a free socket, if one is empty).</summary>
        public bool InfuseEcho(string strain, bool homeReady)
        {
            if (!homeReady || strain == null || !_pending.Contains(strain) || _owned.Contains(strain)) return false;
            _pending.Remove(strain);
            _owned.Add(strain);
            int free = _sockets.IndexOf("");
            if (free >= 0 && !_sockets.Contains(strain)) _sockets[free] = strain;
            Changed();
            return true;
        }

        /// <summary>Puts an owned Strain in a socket (moving it from the other socket if it was there).</summary>
        public bool Socket(int slot, string strain)
        {
            if (slot < 0 || slot >= _sockets.Count || strain == null || !_owned.Contains(strain)) return false;
            if (_sockets[slot] == strain) return false;
            int other = _sockets.IndexOf(strain);
            if (other >= 0) _sockets[other] = "";
            _sockets[slot] = strain;
            Changed();
            return true;
        }

        public bool Unsocket(int slot)
        {
            if (slot < 0 || slot >= _sockets.Count || _sockets[slot].Length == 0) return false;
            _sockets[slot] = "";
            Changed();
            return true;
        }

        public bool IsSocketed(string strain) { return strain != null && strain.Length > 0 && _sockets.Contains(strain); }
        public bool Owns(string strain) { return strain != null && _owned.Contains(strain); }

        /// <summary>The earliest announced counterattack (keep and hour), if any.</summary>
        public bool NextAttack(out string id, out float at)
        {
            id = null;
            at = -1f;
            foreach (Keep k in _keeps)
                if (k.State == SiegeState.Claimed && k.Announced && k.AttackAt >= 0f && (id == null || k.AttackAt < at)) { id = k.Id; at = k.AttackAt; }
            return id != null;
        }

        /// <summary>The Resonator's core level, 1 to ResonatorRules.MaxCore.</summary>
        public int CoreLevel { get { return _coreLevel; } }

        /// <summary>Raises the core by one level (the caller has taken the price). New sockets take owned Strains that rest.</summary>
        public bool RaiseCore()
        {
            if (_coreLevel >= ResonatorRules.MaxCore) return false;
            DebugSetCore(_coreLevel + 1);
            return true;
        }

        /// <summary>Sets the core level at once: opens or closes sockets and fills new free ones with owned Strains.</summary>
        public void DebugSetCore(int level)
        {
            int before = _sockets.Count;
            _coreLevel = ResonatorRules.Clamp(level);
            FitSockets();
            for (int i = before; i < _sockets.Count; i++)
                foreach (string s in _owned) if (!_sockets.Contains(s)) { _sockets[i] = s; break; }
            Changed();
        }

        /// <summary>As many sockets as the core level opens; a Strain in a socket that closes stays owned.</summary>
        private void FitSockets()
        {
            int n = ResonatorRules.SocketsFor(_coreLevel);
            while (_sockets.Count < n) _sockets.Add("");
            while (_sockets.Count > n) _sockets.RemoveAt(_sockets.Count - 1);
        }

        // ================================================================== debug requests (F2 > War)

        /// <summary>Debug: breaks every pylon of a keep (beginning its siege if it was dormant).</summary>
        public bool DebugDropWard(string id)
        {
            Keep k = Find(id);
            if (k == null) return false;
            if (k.State == SiegeState.Dormant || k.Suspended) Begin(id, true, false);
            if (k.State != SiegeState.Alerted) return false;
            for (int i = 0; i < k.Pylons; i++) DestroyPylon(id, i);
            return k.State == SiegeState.WardDown;
        }

        /// <summary>Debug: fills a keep's siphon at once (the ward must be down).</summary>
        public SiphonResult DebugFillSiphon(string id)
        {
            Keep k = Find(id);
            if (k == null) return SiphonResult.None;
            SiphonResult r = SiphonResult.None;
            for (int guard = 0; guard < 2000 && (k.State == SiegeState.WardDown || (k.State == SiegeState.Siphoning && !k.SiphonFull)); guard++)
                r = AdvanceSiphon(id, MaxStep, true);
            return r;
        }

        /// <summary>Debug: owns a Strain at once (and sockets it if a socket is free).</summary>
        public bool DebugGrantStrain(string strain)
        {
            if (!StrainRules.IsKnown(strain) || _owned.Contains(strain)) return false;
            _pending.Remove(strain);
            _pending.Add(strain);
            return InfuseEcho(strain, true);
        }

        /// <summary>Debug: announces a claimed keep's counterattack for two in-game hours from now.</summary>
        public bool DebugScheduleAttack(string id, float now)
        {
            Keep k = Find(id);
            if (k == null || k.State != SiegeState.Claimed || k.AttackRunning || float.IsNaN(now)) return false;
            k.AttackAt = now + WarClockRules.AnnounceLeadHours;
            k.Announced = true;
            k.AftershockUntil = -1f;
            k.PostponeNoted = false;
            Changed();
            return true;
        }

        /// <summary>Debug: starts a claimed keep's counterattack now, skipping the announcement (a test tool only).</summary>
        public bool DebugStartAttack(string id)
        {
            Keep k = Find(id);
            if (k == null || k.State != SiegeState.Claimed || k.AttackRunning || ActiveSiege != null || OtherAttack(k)) return false;
            k.AttackRunning = true;
            k.AttackElapsed = 0f;
            k.AttackAway = 0f;
            k.Announced = true;
            Changed();
            return true;
        }

        // ================================================================== saves

        /// <summary>The lasting state. A siege in progress is saved as dormant (its ward returns); a full siphon is kept.</summary>
        public CrystalWarSave Capture()
        {
            CrystalWarSave s = new CrystalWarSave { Serial = _serial };
            foreach (Keep k in _keeps)
            {
                CrystalWarKeepSave ks = new CrystalWarKeepSave
                {
                    Id = k.Id, FirstSiphonDone = k.FirstSiphonDone, Level = k.Level, ClaimedAt = k.ClaimedAt, AttackAt = k.AttackAt,
                    Announced = k.Announced, Attacks = k.Attacks, AftershockUntil = k.AftershockUntil, ShatteredAt = k.ShatteredAt,
                    TributeDays = k.TributeDays
                };
                if (k.State == SiegeState.Siphoning && k.SiphonFull) { ks.State = (int)SiegeState.Siphoning; ks.SiphonFull = true; }
                else if (k.State == SiegeState.Claimed || k.State == SiegeState.Shattered || k.State == SiegeState.Rebuilding) ks.State = (int)k.State;
                else ks.State = (int)SiegeState.Dormant;
                if (k.AttackRunning)
                {
                    // A defense is never resolved by a load: it comes back announced, a little later.
                    ks.AttackAt = (_lastNow >= 0f ? _lastNow : Math.Max(0f, k.AttackAt)) + WarClockRules.PostponeHours;
                    ks.Announced = true;
                }
                s.Keeps.Add(ks);
            }
            s.CoreLevel = _coreLevel;
            s.StrainsOwned.AddRange(_owned);
            s.Sockets.AddRange(_sockets);
            s.PendingEchoes.AddRange(_pending);
            s.Battle = BattleSave.Fixed(Battle);
            s.Horde = HordeSave.Fixed(Horde);
            s.Battle.Version = 1;
            return s;
        }

        /// <summary>Restores a saved war; a missing, future or broken block gives a fresh war. Unknown ids are ignored.</summary>
        public void Restore(CrystalWarSave save)
        {
            Reset();
            if (save == null || save.Version != 1) return;
            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            if (save.Keeps != null)
                foreach (CrystalWarKeepSave ks in save.Keeps)
                {
                    if (ks == null || ks.Id == null || !used.Add(ks.Id)) continue;
                    Keep k = Find(ks.Id);
                    if (k == null) continue;
                    SiegeState st = (SiegeState)ks.State;
                    bool full = st == SiegeState.Siphoning && ks.SiphonFull;
                    if (!(st == SiegeState.Dormant || full || st == SiegeState.Claimed || st == SiegeState.Shattered || st == SiegeState.Rebuilding)) st = SiegeState.Dormant;
                    k.State = st;
                    k.SiphonFull = full;
                    k.Siphon = full ? SiphonSeconds : 0f;
                    k.PylonMask = full ? (1 << k.Pylons) - 1 : 0;
                    k.FirstSiphonDone = ks.FirstSiphonDone || st != SiegeState.Dormant;
                    k.Level = Math.Max(1, Math.Min(MaxLevel, ks.Level));
                    k.Attacks = Math.Max(0, ks.Attacks);
                    k.AftershockUntil = Clock(ks.AftershockUntil);
                    k.TributeDays = st == SiegeState.Claimed ? WarClockRules.Accrue(ks.TributeDays, 0f) : 0f;
                    if (st == SiegeState.Claimed)
                    {
                        k.ClaimedAt = Clock(ks.ClaimedAt);
                        k.AttackAt = Clock(ks.AttackAt);
                        k.Announced = k.AttackAt >= 0f && ks.Announced;
                    }
                    if (st == SiegeState.Shattered || st == SiegeState.Rebuilding)
                    {
                        k.ShatteredAt = Clock(ks.ShatteredAt);
                        if (k.ShatteredAt < 0f) k.ShatteredAt = 0f;
                    }
                }
            // The sockets must stand before the saved Strains go into them.
            _coreLevel = ResonatorRules.Clamp(save.CoreLevel);
            FitSockets();
            if (save.StrainsOwned != null)
                foreach (string id in save.StrainsOwned) if (StrainRules.IsKnown(id) && !_owned.Contains(id)) _owned.Add(id);
            if (save.PendingEchoes != null)
                foreach (string id in save.PendingEchoes) if (StrainRules.IsKnown(id) && !_owned.Contains(id) && !_pending.Contains(id)) _pending.Add(id);
            if (save.Sockets != null)
                for (int i = 0; i < Math.Min(_sockets.Count, save.Sockets.Count); i++)
                {
                    string id = save.Sockets[i] ?? "";
                    if (id.Length > 0 && _owned.Contains(id) && !_sockets.Contains(id)) _sockets[i] = id;
                }
            _serial = Math.Max(0, save.Serial);
            Battle = BattleSave.Fixed(save.Battle);
            Horde = HordeSave.Fixed(save.Horde);
            _lastNow = -1f;
            Changed();
        }

        // ================================================================== helpers

        public static bool IsOpenState(SiegeState s, bool siphonFull)
        {
            return s == SiegeState.Alerted || s == SiegeState.WardDown || (s == SiegeState.Siphoning && !siphonFull);
        }

        public static int BitCount(int n)
        {
            int c = 0;
            uint u = unchecked((uint)n);
            while (u != 0u) { c += (int)(u & 1u); u >>= 1; }
            return c;
        }

        private static bool Running(Keep k) { return IsOpenState(k.State, k.SiphonFull) && !k.Suspended; }

        private bool OtherAttack(Keep k)
        {
            foreach (Keep o in _keeps) if (o != k && o.AttackRunning) return true;
            return false;
        }

        private void EndOthers(Keep keep)
        {
            foreach (Keep o in _keeps) if (o != keep && IsOpenState(o.State, o.SiphonFull)) WardReturns(o);
        }

        private void WardReturns(Keep k)
        {
            k.State = SiegeState.Dormant;
            k.PylonMask = 0;
            k.Siphon = 0f;
            k.SiphonFull = false;
            k.Suspended = false;
            k.Away = 0f;
            Changed();
        }

        private Keep Find(string id)
        {
            if (id == null) return null;
            foreach (Keep k in _keeps) if (k.Id == id) return k;
            return null;
        }

        private static float Clock(float hours)
        {
            return float.IsNaN(hours) || float.IsInfinity(hours) || hours < 0f ? -1f : hours;
        }

        private static void Add(List<WarEvent> events, WarEventKind kind, string id, float lost)
        {
            if (events != null) events.Add(new WarEvent(kind, id, lost));
        }

        private void Changed() { Revision++; }
    }
}
