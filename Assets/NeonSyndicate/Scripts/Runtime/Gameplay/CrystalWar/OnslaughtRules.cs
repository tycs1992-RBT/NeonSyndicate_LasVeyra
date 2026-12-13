using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>The four beats of the wave pacing loop, in order.</summary>
    public enum OnslaughtPhase
    {
        /// <summary>Enemies arrive at a steady pace while the fight heats up.</summary>
        BuildUp = 0,
        /// <summary>A short rush of 3 to 5 seconds.</summary>
        Peak = 1,
        /// <summary>No new enemies: the fight cools down.</summary>
        Fade = 2,
        /// <summary>A breather of 30 to 45 seconds before the next build up.</summary>
        Relax = 3
    }

    /// <summary>What the wave director is told about one tick of a fight.</summary>
    public struct OnslaughtInput
    {
        /// <summary>Seconds of active play since the last tick (paused time never counts).</summary>
        public float Dt;
        /// <summary>Health the player lost since the last tick.</summary>
        public float DamageTaken;
        public float PlayerMaxHealth;
        /// <summary>War enemies killed near the player since the last tick.</summary>
        public int NearbyKills;
        /// <summary>War bodies alive right now (garrison and waves).</summary>
        public int AliveBodies;
        /// <summary>The body cap of the current graphics quality.</summary>
        public float BodyCap;
    }

    /// <summary>
    /// The wave pacing director's numbers. A fight runs in cycles: build up, a peak of 3 to 5 seconds, a fade, then a
    /// relax of 30 to 45 seconds. The director estimates how hard the fight is from the damage the player takes and the
    /// kills near him, and spends a threat budget per cycle: a base, times the city tier, times the keep level, times a
    /// party multiplier that stays 1 until co-op. It never spawns past the body cap. Engine-free, tested offline.
    /// </summary>
    public static class OnslaughtRules
    {
        /// <summary>Co-op later; single player is always 1.</summary>
        public const float PartyMultiplier = 1f;
        /// <summary>Bodies one cycle may bring at city tier 1 and keep level 1.</summary>
        public const float BaseBudget = 6f;
        /// <summary>The build up may spend this share of a cycle's budget; the rest is kept for the peak.</summary>
        public const float BuildUpShare = 0.6f;
        public const float PeakMinSeconds = 3f;
        public const float PeakMaxSeconds = 5f;
        public const float RelaxMinSeconds = 30f;
        public const float RelaxMaxSeconds = 45f;
        /// <summary>The build up turns into the peak after this long even if the fight stays easy.</summary>
        public const float BuildUpMaxSeconds = 40f;
        /// <summary>The fade turns into the relax after this long even if the fight stays hot.</summary>
        public const float FadeMaxSeconds = 15f;
        /// <summary>The build up turns into the peak when the estimated intensity reaches this.</summary>
        public const float PeakIntensity = 0.7f;
        /// <summary>The fade turns into the relax when the estimated intensity falls to this.</summary>
        public const float CalmIntensity = 0.3f;
        public const float MaxIntensity = 1.5f;
        /// <summary>Seconds between arrivals while building up, and during the peak.</summary>
        public const float BuildUpInterval = 2.5f;
        public const float PeakInterval = 0.8f;
        /// <summary>Never more than this many arrivals in one tick.</summary>
        public const int MaxPerTick = 3;
        /// <summary>Intensity added per share of the player's maximum health lost, and per kill near him.</summary>
        public const float DamageWeight = 1.6f;
        public const float KillWeight = 0.08f;
        /// <summary>Intensity lost per second (faster while relaxing).</summary>
        public const float Decay = 0.03f;
        public const float RelaxDecay = 0.08f;
        /// <summary>Ticks longer than this count as this long (a hitch never skips a whole beat).</summary>
        public const float MaxTick = 0.25f;

        /// <summary>City tier 1 to 5 adds a fifth of the base each.</summary>
        public static float TierFactor(int tier)
        {
            return 1f + 0.2f * (Math.Max(1, Math.Min(5, tier)) - 1);
        }

        /// <summary>Keep level 1 to 5 adds a quarter of the base each.</summary>
        public static float LevelFactor(int level)
        {
            return 1f + 0.25f * (Math.Max(1, Math.Min(5, level)) - 1);
        }

        /// <summary>Bodies one cycle may bring: base times city tier times keep level times party.</summary>
        public static float CycleBudget(int tier, int level, float party)
        {
            if (float.IsNaN(party) || float.IsInfinity(party)) party = PartyMultiplier;
            return BaseBudget * TierFactor(tier) * LevelFactor(level) * Math.Max(1f, Math.Min(4f, party));
        }

        /// <summary>How many more bodies fit under the cap.</summary>
        public static int Room(int alive, float cap)
        {
            if (float.IsNaN(cap) || float.IsInfinity(cap) || cap <= 0f) return 0;
            return Math.Max(0, (int)Math.Floor(cap + 0.0001f) - Math.Max(0, alive));
        }

        /// <summary>The new intensity estimate after one tick.</summary>
        public static float NextIntensity(float intensity, OnslaughtInput input, OnslaughtPhase phase)
        {
            float dt = SafeDt(input.Dt);
            float share = input.PlayerMaxHealth > 1f && input.DamageTaken > 0f && !float.IsInfinity(input.DamageTaken) ? input.DamageTaken / input.PlayerMaxHealth : 0f;
            float next = intensity + share * DamageWeight + Math.Max(0, input.NearbyKills) * KillWeight;
            next -= dt * (phase == OnslaughtPhase.Relax ? RelaxDecay : Decay);
            if (float.IsNaN(next)) next = 0f;
            return Math.Max(0f, Math.Min(MaxIntensity, next));
        }

        /// <summary>Picks an entry with chance in proportion to its weight (weights of 0 or less never come up).</summary>
        public static int Pick(WarRandom rng, IList<int> weights)
        {
            if (weights == null || weights.Count == 0) return -1;
            int total = 0;
            for (int i = 0; i < weights.Count; i++) total += Math.Max(0, weights[i]);
            if (total <= 0) return -1;
            int roll = rng != null ? rng.Range(0, total) : 0;
            for (int i = 0; i < weights.Count; i++)
            {
                int w = Math.Max(0, weights[i]);
                if (roll < w) return i;
                roll -= w;
            }
            return weights.Count - 1;
        }

        public static float SafeDt(float dt)
        {
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt <= 0f) return 0f;
            return Math.Min(MaxTick, dt);
        }
    }

    /// <summary>
    /// One running wave director (a siege's siphon or a counterattack). Tick returns how many bodies to bring in now.
    /// The same seed and the same inputs give the same waves. Engine-free, tested offline.
    /// </summary>
    public sealed class OnslaughtDirector
    {
        private readonly WarRandom _rng;
        private readonly float _cycleBudget;
        private float _spawnTimer;
        private float _buildBudget;

        public OnslaughtPhase Phase { get; private set; }
        public float PhaseTime { get; private set; }
        public float Intensity { get; private set; }
        /// <summary>Bodies this cycle may still bring.</summary>
        public float Budget { get; private set; }
        /// <summary>Cycles finished (0 during the first).</summary>
        public int Cycle { get; private set; }
        public float PeakLength { get; private set; }
        public float RelaxLength { get; private set; }
        /// <summary>Bodies brought in, in this cycle and in total.</summary>
        public int SpawnedThisCycle { get; private set; }
        public int SpawnedTotal { get; private set; }
        public float CycleBudget { get { return _cycleBudget; } }

        public OnslaughtDirector(int seed, float cycleBudget)
        {
            _rng = new WarRandom(seed);
            _cycleBudget = float.IsNaN(cycleBudget) || cycleBudget < 1f ? OnslaughtRules.BaseBudget : Math.Min(60f, cycleBudget);
            StartCycle();
        }

        /// <summary>One tick of the fight. Returns how many bodies to bring in now (never past the cap).</summary>
        public int Tick(OnslaughtInput input)
        {
            float dt = OnslaughtRules.SafeDt(input.Dt);
            Intensity = OnslaughtRules.NextIntensity(Intensity, input, Phase);
            if (dt <= 0f) return 0;
            PhaseTime += dt;
            int want = 0;
            switch (Phase)
            {
                case OnslaughtPhase.BuildUp:
                    _spawnTimer -= dt;
                    if (_spawnTimer <= 0f)
                    {
                        _spawnTimer += OnslaughtRules.BuildUpInterval;
                        if (_buildBudget >= 1f) want = 1;
                    }
                    if (Intensity >= OnslaughtRules.PeakIntensity || PhaseTime >= OnslaughtRules.BuildUpMaxSeconds) Enter(OnslaughtPhase.Peak);
                    break;
                case OnslaughtPhase.Peak:
                    _spawnTimer -= dt;
                    if (_spawnTimer <= 0f)
                    {
                        _spawnTimer += OnslaughtRules.PeakInterval;
                        want = 2;
                    }
                    if (PhaseTime >= PeakLength) Enter(OnslaughtPhase.Fade);
                    break;
                case OnslaughtPhase.Fade:
                    if (Intensity <= OnslaughtRules.CalmIntensity || PhaseTime >= OnslaughtRules.FadeMaxSeconds) Enter(OnslaughtPhase.Relax);
                    break;
                default:
                    if (PhaseTime >= RelaxLength)
                    {
                        Cycle++;
                        StartCycle();
                    }
                    break;
            }
            if (want <= 0) return 0;
            int n = Math.Min(want, Math.Min(OnslaughtRules.MaxPerTick, OnslaughtRules.Room(input.AliveBodies, input.BodyCap)));
            n = Math.Min(n, (int)Math.Floor(Budget + 0.0001f));
            if (Phase == OnslaughtPhase.BuildUp) n = Math.Min(n, (int)Math.Floor(_buildBudget + 0.0001f));
            if (n <= 0) return 0;
            Budget -= n;
            _buildBudget = Math.Max(0f, _buildBudget - n);
            SpawnedThisCycle += n;
            SpawnedTotal += n;
            return n;
        }

        private void StartCycle()
        {
            Phase = OnslaughtPhase.BuildUp;
            PhaseTime = 0f;
            Budget = _cycleBudget;
            _buildBudget = (float)Math.Floor(_cycleBudget * OnslaughtRules.BuildUpShare + 0.0001f);
            SpawnedThisCycle = 0;
            _spawnTimer = 0.5f;
            PeakLength = _rng.Range(OnslaughtRules.PeakMinSeconds, OnslaughtRules.PeakMaxSeconds);
            RelaxLength = _rng.Range(OnslaughtRules.RelaxMinSeconds, OnslaughtRules.RelaxMaxSeconds);
        }

        private void Enter(OnslaughtPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            _spawnTimer = 0f;
        }
    }
}
