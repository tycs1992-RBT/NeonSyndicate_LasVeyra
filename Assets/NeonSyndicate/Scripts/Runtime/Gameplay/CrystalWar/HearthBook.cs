using System;

namespace NeonSyndicate
{
    /// <summary>Where the current Shatter Night stands.</summary>
    public enum NightStage
    {
        Quiet = 0,
        /// <summary>Announced at dawn: tonight the ward will be tested.</summary>
        Announced = 1,
        /// <summary>Dusk: he is called home and the ward waits for him.</summary>
        Calling = 2,
        Running = 3
    }

    /// <summary>What the night clock asks the game to do now.</summary>
    public enum NightCue
    {
        None = 0,
        Announce = 1,
        CallHome = 2,
        /// <summary>He is home and the hour has come: the night may begin.</summary>
        Begin = 3,
        /// <summary>He stayed away: the night passes with a small loss.</summary>
        Skipped = 4,
        /// <summary>He was busy with something important: the night passes without a loss and comes again soon.</summary>
        Passed = 5
    }

    /// <summary>
    /// The home base's book: module levels, whether they are offline, how many nights were held, and the clock of the
    /// Shatter Nights. The book decides, the live system only shows and asks. Engine-free, tested offline.
    /// </summary>
    public sealed class HearthBook
    {
        private readonly int[] _levels = new int[HearthRules.Modules];
        private bool _wasBusy;

        /// <summary>After a lost night every module is dark until it is repaired.</summary>
        public bool Offline { get; private set; }
        /// <summary>Nights held so far (the chest and the bosses grow with it).</summary>
        public int NightsWon { get; private set; }
        /// <summary>Nights in which the ward fell.</summary>
        public int NightsLost { get; private set; }
        /// <summary>The in-game day of the last night that was held, lost or skipped (-1: none yet).</summary>
        public int LastNightDay { get; private set; }
        /// <summary>The rarity of the gun waiting in the night's chest (-1: no chest).</summary>
        public int Chest { get; private set; }
        /// <summary>The pet that keeps guard at the Conservatory (0: none).</summary>
        public int GuardUid;
        /// <summary>The in-game day of the last dawn report (-1: none yet).</summary>
        public int LastReportDay = -1;
        /// <summary>The in-game day of the last street fight (-1: none yet).</summary>
        public int LastSkirmishDay = -1;
        /// <summary>The in-game day of the last Veil surge (-1: none yet).</summary>
        public int LastSurgeDay = -1;

        /// <summary>Where the current night stands.</summary>
        public NightStage Stage { get; private set; }
        /// <summary>The day the announced or running night belongs to.</summary>
        public int NightDay { get; private set; }
        /// <summary>He called the night early: a quarter more reward.</summary>
        public bool Early { get; private set; }

        /// <summary>An empty book: nothing built, no night yet.</summary>
        public HearthBook()
        {
            Reset();
        }

        /// <summary>A new game: nothing built, no night yet.</summary>
        public void Reset()
        {
            for (int i = 0; i < _levels.Length; i++) _levels[i] = 0;
            Offline = false;
            NightsWon = NightsLost = 0;
            LastNightDay = LastReportDay = LastSkirmishDay = LastSurgeDay = -1;
            Chest = -1;
            GuardUid = 0;
            Stage = NightStage.Quiet;
            NightDay = -1;
            Early = _wasBusy = false;
        }

        // ================================================================== modules

        /// <summary>The level that was built (0 to 3), working or not.</summary>
        public int Built(HearthModule m)
        {
            return HearthRules.Valid(m) ? _levels[(int)m] : 0;
        }

        /// <summary>The level that works right now (0 while the modules are offline).</summary>
        public int Level(HearthModule m)
        {
            return Offline ? 0 : Built(m);
        }

        /// <summary>All levels added up.</summary>
        public int Sum
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _levels.Length; i++) n += _levels[i];
                return n;
            }
        }

        /// <summary>Raises a module by one level (the caller has taken the price). Refused at the top, offline or during a night.</summary>
        public bool Raise(HearthModule m)
        {
            if (!HearthRules.Valid(m) || Offline || Stage == NightStage.Running || _levels[(int)m] >= HearthRules.MaxLevel) return false;
            _levels[(int)m]++;
            return true;
        }

        /// <summary>Debug: sets a level directly.</summary>
        public void DebugSet(HearthModule m, int level)
        {
            if (HearthRules.Valid(m)) _levels[(int)m] = HearthRules.Clamp(level);
        }

        /// <summary>Brings every module back after a lost night (the caller has taken the price).</summary>
        public bool Repair()
        {
            if (!Offline || Stage == NightStage.Running) return false;
            Offline = false;
            return true;
        }

        /// <summary>Debug: forgets that this day already had a night.</summary>
        public void DebugFreshDay()
        {
            LastNightDay = -1;
        }

        // ================================================================== the night clock

        /// <summary>True when he may call the night right now at the core: once per in-game day and not in the middle of one.</summary>
        public bool MayCallEarly(int day)
        {
            return Stage != NightStage.Running && day != LastNightDay;
        }

        /// <summary>
        /// One look at the clock. Ready: home is his and a first echo is infused. Busy: a story mission, a quest, a siege or
        /// another fight runs. The game must answer Begin with Start; Skipped and Passed are already booked.
        /// </summary>
        public NightCue Tick(int day, float hour, bool ready, bool busy, bool atHome)
        {
            if (Stage == NightStage.Running) return NightCue.None;
            if (!ready)
            {
                Stage = NightStage.Quiet;
                return NightCue.None;
            }
            if (Stage != NightStage.Quiet && day != NightDay)
            {
                // The clock jumped past the night (he slept through it): nothing is lost, it is announced again.
                Stage = NightStage.Quiet;
                return NightCue.None;
            }
            switch (Stage)
            {
                case NightStage.Quiet:
                    if (busy || !ShatterNightRules.Due(day, LastNightDay) || hour < ShatterNightRules.DawnHour || hour >= ShatterNightRules.LastAnnounceHour) return NightCue.None;
                    Stage = NightStage.Announced;
                    NightDay = day;
                    _wasBusy = false;
                    return NightCue.Announce;
                case NightStage.Announced:
                    if (busy && hour < ShatterNightRules.StartHour) return NightCue.None;
                    if (hour < ShatterNightRules.CallHour) return NightCue.None;
                    Stage = NightStage.Calling;
                    _wasBusy = busy;
                    return busy ? NightCue.None : NightCue.CallHome;
                default:
                    if (hour >= ShatterNightRules.GiveUpHour)
                    {
                        Stage = NightStage.Quiet;
                        if (busy || _wasBusy) return NightCue.Passed;
                        LastNightDay = day;
                        return NightCue.Skipped;
                    }
                    if (busy)
                    {
                        _wasBusy = true;
                        return NightCue.None;
                    }
                    return atHome && hour >= ShatterNightRules.StartHour ? NightCue.Begin : NightCue.None;
            }
        }

        /// <summary>The night begins. Refused when one is running or this day already had one.</summary>
        public bool Start(int day, bool early)
        {
            if (!MayCallEarly(day)) return false;
            Stage = NightStage.Running;
            NightDay = day;
            Early = early;
            return true;
        }

        /// <summary>The running night is over. Held: a chest waits and the count goes up. Lost: the modules go offline.</summary>
        public void End(bool held)
        {
            if (Stage != NightStage.Running) return;
            Stage = NightStage.Quiet;
            LastNightDay = NightDay;
            if (held)
            {
                Chest = Math.Max(Chest, (int)ShatterNightRules.ChestRarity(NightsWon));
                NightsWon++;
            }
            else
            {
                NightsLost++;
                Offline = Sum > 0;
            }
        }

        /// <summary>Stops a running night without a result (a load, a story mission that must start): it is announced again.</summary>
        public void Abort()
        {
            if (Stage == NightStage.Running) Stage = NightStage.Quiet;
        }

        /// <summary>He opened the chest. Returns the rarity of the gun, or -1 when there is none.</summary>
        public int TakeChest()
        {
            int was = Chest;
            Chest = -1;
            return was;
        }

        // ================================================================== saves (inside the Crystal War's block)

        /// <summary>Writes the home base into the war's save block.</summary>
        public void Capture(CrystalWarSave s)
        {
            if (s == null) return;
            s.HearthLevels = (int[])_levels.Clone();
            s.HearthOffline = Offline;
            s.NightsWon = NightsWon;
            s.NightsLost = NightsLost;
            s.LastNightDay = LastNightDay;
            s.NightChest = Chest;
            s.HearthGuard = GuardUid;
            s.LastReportDay = LastReportDay;
            s.LastSkirmishDay = LastSkirmishDay;
            s.LastSurgeDay = LastSurgeDay;
        }

        /// <summary>Reads the home base from the war's save block. A missing or old block gives an empty yard.</summary>
        public void Restore(CrystalWarSave s)
        {
            Reset();
            if (s == null) return;
            if (s.HearthLevels != null)
                for (int i = 0; i < Math.Min(_levels.Length, s.HearthLevels.Length); i++) _levels[i] = HearthRules.Clamp(s.HearthLevels[i]);
            Offline = s.HearthOffline && Sum > 0;
            NightsWon = Math.Max(0, s.NightsWon);
            NightsLost = Math.Max(0, s.NightsLost);
            LastNightDay = Math.Max(-1, s.LastNightDay);
            Chest = s.NightChest >= 0 && s.NightChest <= (int)Rarity.Mythic ? s.NightChest : -1;
            GuardUid = Math.Max(0, s.HearthGuard);
            LastReportDay = Math.Max(-1, s.LastReportDay);
            LastSkirmishDay = Math.Max(-1, s.LastSkirmishDay);
            LastSurgeDay = Math.Max(-1, s.LastSurgeDay);
        }
    }

    /// <summary>
    /// The strengths of one running night: the ward at the core, the barricade in the gate and up to two turrets. Hits
    /// come in, the numbers go down; at zero ward the night is lost. Engine-free, tested offline.
    /// </summary>
    public sealed class NightFight
    {
        /// <summary>Full strength of the ward, the gate barricade and each turret.</summary>
        public readonly float WardMax, GateMax, TurretMax;
        /// <summary>How many waves come before the boss.</summary>
        public readonly int Waves;
        /// <summary>What the ward has left.</summary>
        public float Ward { get; private set; }
        /// <summary>What the barricade has left.</summary>
        public float Gate { get; private set; }
        private readonly float[] _turret = new float[2];

        /// <summary>A fresh night: everything at full strength for these levels.</summary>
        public NightFight(int coreLevel, int bulwark, int watchtower, int waves)
        {
            Ward = WardMax = HearthRules.WardStrength(coreLevel, bulwark);
            Gate = GateMax = HearthRules.GateStrength(bulwark);
            TurretMax = HearthRules.TowerStrength(watchtower);
            Waves = Math.Max(1, waves);
            for (int i = 0; i < HearthRules.TowerCount(watchtower) && i < _turret.Length; i++) _turret[i] = TurretMax;
        }

        /// <summary>The ward from 0 (fallen) to 1 (whole).</summary>
        public float WardShare { get { return WardMax > 0f ? Ward / WardMax : 0f; } }
        /// <summary>The barricade from 0 to 1.</summary>
        public float GateShare { get { return GateMax > 0f ? Gate / GateMax : 0f; } }
        /// <summary>True while the barricade stands.</summary>
        public bool GateUp { get { return Gate > 0f; } }
        /// <summary>True when the ward is gone: the night is lost.</summary>
        public bool Fallen { get { return Ward <= 0f; } }
        /// <summary>One turret from 0 to 1.</summary>
        public float TurretShare(int i) { return i >= 0 && i < _turret.Length && TurretMax > 0f ? _turret[i] / TurretMax : 0f; }
        /// <summary>True while this turret works.</summary>
        public bool TurretUp(int i) { return i >= 0 && i < _turret.Length && _turret[i] > 0f; }

        /// <summary>The ward takes a hit. True when this hit broke it.</summary>
        public bool HitWard(float amount)
        {
            if (Bad(amount) || Fallen) return false;
            Ward = Math.Max(0f, Ward - amount);
            return Fallen;
        }

        /// <summary>The barricade takes a hit. True when this hit broke it.</summary>
        public bool HitGate(float amount)
        {
            if (Bad(amount) || !GateUp) return false;
            Gate = Math.Max(0f, Gate - amount);
            return !GateUp;
        }

        /// <summary>A turret takes a hit. True when this hit silenced it.</summary>
        public bool HitTurret(int i, float amount)
        {
            if (Bad(amount) || !TurretUp(i)) return false;
            _turret[i] = Math.Max(0f, _turret[i] - amount);
            return !TurretUp(i);
        }

        /// <summary>A break between waves: the ward grows back a little (never from zero).</summary>
        public void Mend(float share)
        {
            if (!Fallen && !Bad(share)) Ward = Math.Min(WardMax, Ward + WardMax * share);
        }

        private static bool Bad(float v)
        {
            return float.IsNaN(v) || float.IsInfinity(v) || v <= 0f;
        }
    }
}
