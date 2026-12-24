using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>The four kinds of crystal fighter every crew has.</summary>
    public enum CrewKind { Striker = 0, Caster = 1, Warder = 2, Handler = 3 }

    /// <summary>What a crystal fighter does with one attack.</summary>
    public enum CrewAct { Chain, Slam, Rush, Grasp, Bolts, Fan, Beam, Zone, Pulse, Ward, Call, Surge }

    /// <summary>One attack of a crystal fighter: how long its sign shows, how far it goes, what it costs him and which answer is best.</summary>
    public struct CrewMove
    {
        public string Name;
        public CrewAct Act;
        /// <summary>Which of the five answers is the best one.</summary>
        public BattleAnswer Best;
        /// <summary>Seconds the sign shows before the blow lands, and how long the attack goes on afterwards.</summary>
        public float Tell, Live;
        /// <summary>He uses it when the enemy stands between these distances (metres).</summary>
        public float From, To;
        /// <summary>The half width of a line, the radius of a ring or the reach of a cone.</summary>
        public float Size;
        public float Damage;
        /// <summary>How many blows or bolts.</summary>
        public int Count;
        /// <summary>Seconds until he may use it again.</summary>
        public float Wait;
        /// <summary>He only uses it when he cannot get at his enemy (in a car, on a roof, behind a gap).</summary>
        public bool Far;
    }

    /// <summary>
    /// The rules of crystal fighters: their kinds, their attacks by family, how much a ward takes, what bullets are worth
    /// against crystal, who parries what, and how a squad is mixed. Engine-free, tested by CrewRulesTests.
    /// </summary>
    public static class CrewRules
    {
        /// <summary>No sign of an ordinary crystal attack is shorter than this (seconds before it lands).</summary>
        public const float MinTell = 0.45f;
        /// <summary>From this share of a wind-up on, a light hit no longer stops him. A heavy one does.</summary>
        public const float CommitAt = 0.4f;
        /// <summary>So many enemies press the player at once: one on Story, two on the other levels. In a breach all four full enemies (two on Story).</summary>
        public static int MostPressing(DifficultyLevel d)
        {
            int most = d == DifficultyLevel.Story ? 1 : 2;
            return HordeSystem.InBreach ? most * 2 : most;
        }

        /// <summary>
        /// Health of a crystal fighter against the same person with a gun: ordinary ones by kind, elites and captains by rank
        /// (they have more to begin with). Set so that an ordinary one lasts 4 to 8 seconds, an elite 15 to 25, a champion a minute.
        /// </summary>
        public static float Health(CrewKind k, int rank)
        {
            if (rank >= 2) return 7.5f;
            if (rank == 1) return 2.6f;
            return k == CrewKind.Striker ? 3.2f : k == CrewKind.Caster ? 2.2f : k == CrewKind.Warder ? 1.2f : 1.1f;
        }

        /// <summary>What a bullet is worth against a fighter in crystal, and against a ward that still stands.</summary>
        public const float BulletOnCrystal = 0.4f, BulletOnWard = 0.12f;
        /// <summary>A bullet of the family that beats the ward does this much more.</summary>
        public const float RightBullet = 2f;

        /// <summary>What a ward holds: an ordinary fighter, an elite, a champion or captain.</summary>
        public static float WardPool(int rank) { return rank <= 0 ? 55f : rank == 1 ? 130f : 190f; }

        /// <summary>What a hit takes from a ward.</summary>
        public static float OnWard(float amount, bool bullet, bool hasFamily, WarFamily mine, WarFamily theirs)
        {
            if (bullet) return amount * BulletOnWard * (hasFamily && GauntletRules.Edge(mine, theirs) > 0 ? RightBullet : 1f);
            return amount * (hasFamily ? GauntletRules.WardFactor(mine, theirs) : 1f);
        }

        /// <summary>What a hit is worth against the fighter himself.</summary>
        public static float OnCrystal(bool bullet, bool hasFamily, WarFamily mine, WarFamily theirs)
        {
            float edge = hasFamily ? GauntletRules.HealthFactor(mine, theirs) : 1f;
            return bullet ? BulletOnCrystal * edge : edge;
        }

        /// <summary>What a hit does to his balance: the winning family breaks it much faster.</summary>
        public static float OnBalance(bool hasFamily, WarFamily mine, WarFamily theirs)
        {
            if (!hasFamily) return 1f;
            return GauntletRules.Edge(mine, theirs) > 0 ? 1.8f : GauntletRules.Edge(mine, theirs) < 0 ? 0.6f : 1f;
        }

        /// <summary>A striker parries the same light hit after so many of them in a row.</summary>
        public static int LazyAfter(int rank) { return rank > 0 ? 4 : 5; }
        /// <summary>Two hits further apart than this do not count as a row.</summary>
        public const float LazyGap = 1.1f;

        /// <summary>Seconds he waits after an attack before he asks for the next one.</summary>
        public static float Rest(DifficultyLevel d, int rank, float roll)
        {
            float low = d == DifficultyLevel.Story ? 2.2f : d == DifficultyLevel.Balanced ? 1.2f : 0.8f, high = d == DifficultyLevel.Story ? 3.2f : d == DifficultyLevel.Balanced ? 2.1f : 1.5f;
            return (low + (high - low) * roll) * (rank >= 2 ? 0.6f : rank == 1 ? 0.75f : 1f);
        }

        /// <summary>After he was down or reeling, an elite or captain cannot be thrown off his feet again for so long (seconds).</summary>
        public static float Steady(int rank) { return rank >= 2 ? 7f : rank == 1 ? 4.5f : 0f; }

        /// <summary>So long he gives ground to somebody who comes at him (seconds). Then he stands and fights.</summary>
        public const float MostRetreat = 1.4f;

        /// <summary>The distance he likes to keep while he waits: nearest and farthest. Elites and captains do not hide far away.</summary>
        public static void Keep(CrewKind k, int rank, out float near, out float far)
        {
            if (rank >= 2) { near = 3.2f; far = 7f; return; }
            if (rank == 1 && k != CrewKind.Striker) { near = 4.5f; far = 9f; return; }
            switch (k)
            {
                case CrewKind.Striker: near = 3.2f; far = 5f; break;
                case CrewKind.Caster: near = 8f; far = 13f; break;
                case CrewKind.Warder: near = 6f; far = 10f; break;
                default: near = 8f; far = 13f; break;
            }
        }

        // ------------------------------------------------------------------ the squad

        /// <summary>
        /// The kind the next fighter of a squad becomes, from how many of each kind stand there already. A lone fighter is a
        /// striker or a caster; a warder and a handler come when there is somebody to stand behind.
        /// </summary>
        public static CrewKind Next(int strikers, int casters, int warders, int handlers, bool beastFree, float roll)
        {
            int all = strikers + casters + warders + handlers;
            if (all == 0) return roll < 0.62f ? CrewKind.Striker : CrewKind.Caster;
            if (casters == 0) return CrewKind.Caster;
            if (strikers == 0) return CrewKind.Striker;
            if (all >= 2 && warders == 0 && roll < 0.55f) return CrewKind.Warder;
            if (all >= 2 && handlers == 0 && beastFree && roll < 0.8f) return CrewKind.Handler;
            if (all >= 6 && warders < 2 && roll < 0.5f) return CrewKind.Warder;
            return strikers <= casters + 1 ? CrewKind.Striker : CrewKind.Caster;
        }

        /// <summary>The beast a handler of this family fights beside.</summary>
        public static string Beast(WarFamily f)
        {
            return f == WarFamily.Ember ? "ember_scavenger" : f == WarFamily.Storm ? "neon_jackal" : f == WarFamily.Void ? "hollow_shade" : "glasswing_ambusher";
        }

        /// <summary>What such a fighter is called, for example "Storm Caster".</summary>
        public static string Name(WarFamily f, CrewKind k) { return f + " " + k; }

        // ------------------------------------------------------------------ the attacks

        private static readonly Dictionary<int, CrewMove[]> Cache = new Dictionary<int, CrewMove[]>();

        /// <summary>The attacks of a fighter. Rank 0 is ordinary, 1 an elite, 2 a champion or captain (he mixes all four kinds).</summary>
        public static CrewMove[] Moves(CrewKind k, WarFamily f, int rank)
        {
            int key = (int)k + (int)f * 4 + Math.Max(0, Math.Min(2, rank)) * 16;
            CrewMove[] made;
            lock (Cache)
            {
                if (Cache.TryGetValue(key, out made)) return made;
                List<CrewMove> l = new List<CrewMove>(8);
                if (rank >= 2)
                {
                    CrewMove own = Ward();
                    own.Wait = 18f;
                    l.Add(Chain(f)); l.Add(Leap(f)); l.Add(Shots(f)); l.Add(Beam(f)); l.Add(Zone(f)); l.Add(own); l.Add(Pulse(f)); l.Add(Surge(f));
                }
                else
                {
                    switch (k)
                    {
                        case CrewKind.Striker: l.Add(Chain(f)); l.Add(Leap(f)); l.Add(FromAfar(f)); break;
                        case CrewKind.Caster: l.Add(Shots(f)); l.Add(Beam(f)); l.Add(Zone(f)); l.Add(Pulse(f)); break;
                        case CrewKind.Warder: l.Add(Ward()); l.Add(Pulse(f)); l.Add(One(f)); break;
                        default: l.Add(Call(f)); l.Add(Grasp(f)); l.Add(One(f)); l.Add(Pulse(f)); break;
                    }
                    if (rank == 1 && k == CrewKind.Striker) l.Add(Pulse(f));
                    if (rank == 1) l.Add(Surge(f));
                }
                made = l.ToArray();
                Cache[key] = made;
                return made;
            }
        }

        private static CrewMove Chain(WarFamily f)
        {
            CrewMove m = new CrewMove { Act = CrewAct.Chain, Best = BattleAnswer.Parry, Tell = 0.55f, From = 0f, To = 3f, Size = 2.7f, Wait = 0.6f };
            switch (f)
            {
                case WarFamily.Ember: m.Name = "Cinder chain"; m.Count = 3; m.Damage = 11f; break;
                case WarFamily.Storm: m.Name = "Spark flurry"; m.Count = 4; m.Damage = 7f; m.Tell = 0.5f; m.Best = BattleAnswer.Guard; break;
                case WarFamily.Void: m.Name = "Heavy tide"; m.Count = 2; m.Damage = 16f; m.Tell = 0.65f; break;
                default: m.Name = "Shard cuts"; m.Count = 3; m.Damage = 10f; break;
            }
            return m;
        }

        /// <summary>How a striker closes the gap.</summary>
        private static CrewMove Leap(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new CrewMove { Name = "Kiln slam", Act = CrewAct.Slam, Best = BattleAnswer.Slip, Tell = 0.8f, Live = 0.2f, From = 3f, To = 9f, Size = 2.5f, Damage = 22f, Count = 1, Wait = 6f };
                case WarFamily.Storm: return new CrewMove { Name = "Bolt rush", Act = CrewAct.Rush, Best = BattleAnswer.Slip, Tell = 0.65f, Live = 0.2f, From = 3f, To = 9f, Size = 0.9f, Damage = 18f, Count = 1, Wait = 5f };
                case WarFamily.Void: return Grasp(f);
                default: return new CrewMove { Name = "Pane thrust", Act = CrewAct.Rush, Best = BattleAnswer.Parry, Tell = 0.7f, Live = 0.24f, From = 3f, To = 7f, Size = 0.8f, Damage = 18f, Count = 1, Wait = 5f };
            }
        }

        private static CrewMove Grasp(WarFamily f)
        {
            return new CrewMove { Name = f == WarFamily.Void ? "Anchor grasp" : f == WarFamily.Ember ? "Chain of embers" : f == WarFamily.Storm ? "Spark snare" : "Glass snare",
                Act = CrewAct.Grasp, Best = BattleAnswer.Slip, Tell = 0.75f, Live = 0.25f, From = 3f, To = 11f, Size = 0.7f, Damage = 10f, Count = 1, Wait = 7f };
        }

        private static CrewMove Shots(WarFamily f)
        {
            CrewMove m = new CrewMove { Act = CrewAct.Bolts, Best = BattleAnswer.Catch, From = 4f, To = 26f, Size = 0.35f, Wait = 2.2f };
            switch (f)
            {
                case WarFamily.Ember: m.Name = "Fire lance"; m.Tell = 0.65f; m.Count = 1; m.Damage = 20f; break;
                case WarFamily.Storm: m.Name = "Spark bolts"; m.Tell = 0.5f; m.Count = 3; m.Damage = 9f; break;
                case WarFamily.Void: m.Name = "Dark star"; m.Tell = 0.7f; m.Count = 1; m.Damage = 22f; break;
                default: m.Name = "Needle fan"; m.Act = CrewAct.Fan; m.Best = BattleAnswer.Guard; m.Tell = 0.55f; m.Count = 5; m.Damage = 8f; m.To = 16f; break;
            }
            return m;
        }

        /// <summary>The one small bolt of a warder or handler.</summary>
        private static CrewMove One(WarFamily f)
        {
            return new CrewMove { Name = "Crystal bolt", Act = CrewAct.Bolts, Best = BattleAnswer.Catch, Tell = 0.55f, From = 4f, To = 22f, Size = 0.3f, Damage = 12f, Count = 1, Wait = 3f };
        }

        /// <summary>The bolt of a striker who cannot get close.</summary>
        private static CrewMove FromAfar(WarFamily f)
        {
            CrewMove m = One(f);
            m.Far = true;
            m.From = 0f;
            m.To = 30f;
            return m;
        }

        private static CrewMove Beam(WarFamily f)
        {
            return new CrewMove { Name = f == WarFamily.Ember ? "Burning line" : f == WarFamily.Storm ? "Storm line" : f == WarFamily.Void ? "Night line" : "White line",
                Act = CrewAct.Beam, Best = BattleAnswer.Catch, Tell = 0.85f, Live = 1.1f, From = 5f, To = 20f, Size = 0.45f, Damage = 5f, Count = 9, Wait = 8f };
        }

        private static CrewMove Zone(WarFamily f)
        {
            return new CrewMove { Name = f == WarFamily.Ember ? "Ember bed" : f == WarFamily.Storm ? "Falling storm" : f == WarFamily.Void ? "Sinking ground" : "Glass thorns",
                Act = CrewAct.Zone, Best = BattleAnswer.Slip, Tell = 0.95f, Live = 0.3f, From = 3f, To = 22f, Size = 2.6f, Damage = 18f, Count = 1, Wait = 7f };
        }

        private static CrewMove Pulse(WarFamily f)
        {
            return new CrewMove { Name = "Crystal pulse", Act = CrewAct.Pulse, Best = BattleAnswer.Guard, Tell = 0.65f, Live = 0.2f, From = 0f, To = 3.2f, Size = 3.4f, Damage = 13f, Count = 1, Wait = 4f };
        }

        private static CrewMove Ward()
        {
            return new CrewMove { Name = "Ward", Act = CrewAct.Ward, Best = BattleAnswer.None, Tell = 0.7f, Live = 0.3f, From = 0f, To = 40f, Size = 1f, Damage = 0f, Count = 1, Wait = 6.5f };
        }

        private static CrewMove Call(WarFamily f)
        {
            return new CrewMove { Name = "Call", Act = CrewAct.Call, Best = BattleAnswer.None, Tell = 0.6f, Live = 0.2f, From = 0f, To = 40f, Size = 1f, Damage = 0f, Count = 1, Wait = 9f };
        }

        /// <summary>The great blow of elites, champions and captains: a charged hit into it starts a clash.</summary>
        private static CrewMove Surge(WarFamily f)
        {
            return new CrewMove { Name = f == WarFamily.Ember ? "Kiln surge" : f == WarFamily.Storm ? "Storm surge" : f == WarFamily.Void ? "Night surge" : "Glass surge",
                Act = CrewAct.Surge, Best = BattleAnswer.Clash, Tell = 1.5f, Live = 0.2f, From = 0f, To = 5.5f, Size = 4.6f, Damage = 30f, Count = 1, Wait = 8f };
        }
    }

    /// <summary>The struggle of a clash: who pushes how hard, and when it is over. Engine-free.</summary>
    public static class ClashRules
    {
        /// <summary>It never lasts longer than this (seconds).</summary>
        public const float Longest = 2.2f;
        /// <summary>What one press of an attack button pushes, and holding the button for a second.</summary>
        public const float Press = 0.17f, Hold = 0.5f;

        /// <summary>How hard the enemy pushes back, for each second.</summary>
        public static float Enemy(DifficultyLevel d, bool boss)
        {
            return (d == DifficultyLevel.Story ? 0.35f : d == DifficultyLevel.Balanced ? 0.55f : 0.75f) * (boss ? 1.2f : 1f);
        }

        /// <summary>Where it starts: the family that beats the other has the better of it, a full charge helps.</summary>
        public static float Start(WarFamily mine, WarFamily theirs, float charge)
        {
            float edge = GauntletRules.Edge(mine, theirs) > 0 ? 0.25f : GauntletRules.Edge(mine, theirs) < 0 ? -0.25f : 0f;
            return edge + 0.2f * Math.Max(0f, Math.Min(1f, charge));
        }

        /// <summary>The balance after a step: minus 1 the enemy has won, plus 1 the player has.</summary>
        public static float Step(float balance, float dt, int presses, bool held, float enemy)
        {
            float b = balance + presses * Press + (held ? Hold * dt : 0f) - enemy * dt;
            return Math.Max(-1f, Math.Min(1f, b));
        }

        /// <summary>True when it is decided; the sign of the balance says for whom.</summary>
        public static bool Over(float balance, float seconds) { return balance >= 1f || balance <= -1f || seconds >= Longest; }
    }
}
