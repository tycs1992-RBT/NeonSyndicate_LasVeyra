using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The swarm of a breach: up to 64 small enemies that one brain moves together. Each has a thin body (Creature.Swarm) so
    /// that every blow and power finds it, and a row in Agents that SwarmDraw draws. HordeSystem adds them and hears who fell.
    /// Parts: Move (ground, ways, room between them), Brain (what each one does), Fall (hits, deaths, marks and chains).
    /// </summary>
    public sealed partial class HordeSwarm : MonoBehaviour
    {
        public const string BodyTag = "horde_swarm";
        public const int Most = SwarmMesh.Most;
        /// <summary>From this few on each one shows on the round map, so that nobody has to search for the last of a wave.</summary>
        public const int ShownAlone = 6;

        /// <summary>The living swarm, or null while there never was one.</summary>
        public static HordeSwarm Instance { get; private set; }
        /// <summary>True only while a swarmer's bite is being dealt: it stings without breaking his step.</summary>
        public static bool Biting { get; private set; }

        /// <summary>What the drawing reads. A row with size 0 is free.</summary>
        public readonly SwarmAgent[] Agents = new SwarmAgent[Most];

        private struct Mind
        {
            public SwarmDeed Deed;
            public float T, Length, Next, LookAt, FrozenUntil, BurnUntil, FloatUntil, BurnTick, SpentUntil;
            public Vector3 Vel, From, To, Way;
            public bool Done, Asleep;
            public ResonanceState Mark;
            /// <summary>Whom it hunts (a place in Preys), and when it thinks about it again.</summary>
            public int Prey;
            public float ThinkAt;
        }

        private readonly Mind[] _mind = new Mind[Most];
        private readonly Creature[] _body = new Creature[Most];
        private readonly bool[] _alive = new bool[Most];
        private int _count, _tier = 1;
        private float _health = 20f, _bite = 4f, _blow = 20f, _clock;
        private bool _awake;

        /// <summary>A swarmer fell: its kind, where, and whether the player's side did it.</summary>
        public event Action<int, Vector3, bool> Fallen;

        /// <summary>How many live now, and how many fell since Begin.</summary>
        public int Alive { get { return _count; } }
        public int Killed { get; private set; }
        /// <summary>True while the swarm may bite. Off in the breath between two waves and when he has left.</summary>
        public bool Angry = true;
        /// <summary>Milliseconds the brain took in the last frames, for the test pages.</summary>
        public static float Cost { get; private set; }

        public static void ResetStatics()
        {
            Instance = null;
            Biting = false;
            Cost = 0f;
            ExtraHops = 0;
            ExtraReach = 0f;
        }

        /// <summary>Makes the swarm with its bodies, all asleep. Making 64 thin bodies takes a few milliseconds, once.</summary>
        public static HordeSwarm Make(Transform parent)
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Horde swarm");
            if (parent != null) go.transform.SetParent(parent, false);
            HordeSwarm s = go.AddComponent<HordeSwarm>();
            Instance = s;
            for (int i = 0; i < Most; i++)
            {
                s._body[i] = Creature.MakeSwarmer(s, i, go.transform);
                s._mind[i].Asleep = true;
            }
            s.Listen(true);
            return s;
        }

        /// <summary>
        /// Readies the swarm for a breach: health of one swarmer, the damage of a bite, and what one light hit of a beginner's
        /// ember blade is worth (chains and thrown bodies are measured by it).
        /// </summary>
        public void Begin(Vector3 centre, int tier, float health, float bite, float blow)
        {
            Clear();
            _fixed = Preys.Count > 0;
            _tier = Mathf.Clamp(tier, 1, HordeRules.Tiers);
            _health = Mathf.Max(1f, health);
            _bite = Mathf.Max(0.5f, bite);
            _blow = Mathf.Max(1f, blow);
            Killed = 0;
            Angry = true;
            _awake = true;
            _mainKills = 0;
            StartGround(centre);
        }

        /// <summary>Puts one swarmer into the world at the mouth of the tear. Way is where it runs first. -1 when all rows are taken.</summary>
        public int Add(int kind, Vector3 at, Vector3 way, int prey = -1)
        {
            int k = Mathf.Clamp(kind, 0, SwarmMesh.Kinds - 1);
            for (int i = 0; i < Most; i++)
            {
                if (Agents[i].Size > 0f || !_mind[i].Asleep) continue;
                float size = UnityEngine.Random.Range(0.86f, 1.18f);
                way.y = 0f;
                Vector3 go = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
                Agents[i] = new SwarmAgent { Pos = at, Kind = k, Size = size, Rise = 1f, Phase = UnityEngine.Random.value * 10f, Yaw = Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg };
                _mind[i] = new Mind { Prey = prey, Deed = SwarmDeed.Rise, Length = SwarmRules.RiseTime, Way = go, Vel = go * SwarmRules.RiseSpeed, Next = Time.time + UnityEngine.Random.Range(0.4f, 1.6f) };
                _wing[i] = default(Wing);
                _alive[i] = true;
                _count++;
                _body[i].SwarmWake(k, size, _health, at);
                SwarmFx.Spawn(at, k);
                return i;
            }
            return -1;
        }

        /// <summary>The living swarmer nearest to a point within a reach, or -1.</summary>
        public int Nearest(Vector3 at, float reach)
        {
            int best = -1;
            float least = reach * reach;
            for (int i = 0; i < Most; i++)
            {
                if (!_alive[i]) continue;
                float d = (Agents[i].Pos - at).sqrMagnitude;
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        /// <summary>One is taken out from outside (a clean-up that knows creatures only): it goes without a sight or a sound.</summary>
        internal void Lose(int i)
        {
            if (i < 0 || i >= Most || !_alive[i]) return;
            _alive[i] = false;
            _count--;
            Agents[i] = default(SwarmAgent);
            _mind[i] = new Mind { Asleep = true };
            _body[i].SwarmSleep();
        }

        /// <summary>Takes everything away at once, without a sight or a sound (the breach folded, a load, the title).</summary>
        public void Clear()
        {
            for (int i = 0; i < Most; i++)
            {
                _alive[i] = false;
                Agents[i] = default(SwarmAgent);
                _mind[i] = new Mind { Asleep = true };
                if (_body[i] != null) _body[i].SwarmSleep();
            }
            _count = 0;
            _awake = false;
            _chains.Clear();
            _blasts.Clear();
            DropShards();
        }

        private void OnDestroy()
        {
            Listen(false);
            DropShards();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!_awake) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || !Game.IsPlaying) return;
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            PlayerController p = Game.Player;
            dt = Mathf.Min(dt, 0.05f);
            _clock += dt;
            try
            {
                Ground(p != null ? p.transform.position : transform.position);
                TickFalls(dt);
                TickWings(p, dt);
                if (p != null) for (int i = 0; i < Most; i++) if (Agents[i].Size > 0f) Step(i, p, dt);
                Room(p, dt);
                TickShards(p, dt);
                for (int i = 0; i < Most; i++) if (_alive[i]) _body[i].SwarmPlace(Agents[i].Pos + Vector3.up * Agents[i].Lift, Agents[i].Yaw, _mind[i].Vel);
            }
            catch (Exception e)
            {
                Log.Exception("Horde swarm", e);
                Clear();
            }
            float ms = (System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000f / System.Diagnostics.Stopwatch.Frequency;
            Cost = Mathf.Lerp(Cost, ms, 0.05f);
        }

        private void LateUpdate()
        {
            if (!_awake) return;
            // The effects step once a frame whoever asks first; what is still in the air after the last body goes on by itself.
            SwarmFx.Step(Time.deltaTime);
            SwarmFx.Pack(Agents, Most);
            // Instanced bodies are drawn for one frame only, so this runs while the game is paused too.
            SwarmDraw.Draw(Agents, Most, Game.Cam != null ? Game.Cam.Cam : Camera.main);
        }
    }
}
