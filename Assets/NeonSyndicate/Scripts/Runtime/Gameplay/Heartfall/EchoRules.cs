using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What an Echo can do with its hands.</summary>
    public enum EchoMove { None = 0, Slam = 1, Pound = 2, Volley = 3, Lance = 4, Palm = 5, Pull = 6, SetOff = 7, Dodge = 8 }

    /// <summary>
    /// The numbers and choices of the Echoes (Ashka 0, Virel 1, Onn 2): who they are, how hard they hit, what they pick and
    /// where they stand. Plain maths, no engine calls, so it is tested offline (EchoRulesTests).
    /// </summary>
    public static class EchoRules
    {
        public const int Count = 3;
        public const int Ashka = 0, Virel = 1, Onn = 2;

        /// <summary>Health against the hero's, the wait before it heals and the share of health a second.</summary>
        public const float HealthTimes = 1.3f, HealAfter = 6f, HealShare = 0.01f;
        /// <summary>How often a blow that comes near is dodged, and how long a dodge lasts and shields.</summary>
        public const float DodgeShare = 0.6f, DodgeSeconds = 0.45f;
        /// <summary>Fighters keep this far from each other.</summary>
        public const float Apart = 2f;
        /// <summary>Standing over a fallen fighter for so long lifts him, from this near.</summary>
        public const float HelpSeconds = 2f, HelpReach = 1.7f;
        /// <summary>The Link: seconds it holds, seconds between two, the gap between two cuts on one enemy, how near the line cuts.</summary>
        public const float LinkSeconds = 4f, LinkEvery = 14f, LinkCutGap = 0.8f, LinkHalf = 0.9f, LinkDamage = 26f;
        public const int LinkCrowd = 6;
        /// <summary>One spoken line of the whole party in so many seconds.</summary>
        public const float SpeakGap = 40f;
        /// <summary>It thinks so many times a second at most.</summary>
        public const float ThinkGap = 1f / 6f;
        /// <summary>Ashka slams what comes this near to her post; her ground pound wants so many within its reach.</summary>
        public const float HoldReach = 7f, PoundReach = 5.5f, SlamReach = 3.3f, SlamHalfAngle = 60f;
        public const int PoundCrowd = 5;
        /// <summary>Virel's volleys reach from here to here; nobody shoots farther than the last number.</summary>
        public const float VolleyNear = 12f, VolleyFar = 24f, ShotReach = 30f;
        /// <summary>Onn pulls a crowd of so many from so far to a ball this wide.</summary>
        public const float PullReach = 8f, PullBall = 3.5f;
        public const int PullCrowd = 4;
        /// <summary>The pet's blow and the blow an enemy's own attack is worth on an Echo (a share of its health).</summary>
        public const float PetDamage = 26f, CrewShare = 0.05f;

        private static readonly string[] Names = { "Ashka", "Virel", "Onn" };
        private static readonly string[] Files = { "echo_ashka", "echo_virel", "echo_onn" };
        private static readonly string[] Pets = { "ash_warden", "storm_skimmer", "violet_wyvern" };
        private static readonly string[] Forms = { "ash_warden", "neon_jackal", "neon_jackal" };
        private static readonly string[] Lines =
        {
            "I hold here. Go.", "On your feet. It is not done.",
            "Mine. The one in the air.", "Now, while it looks at me!",
            "Together. Strike where I strike.", "The thread. Cut it."
        };

        private static int Who(int which) { return which < 0 ? 0 : which >= Count ? Count - 1 : which; }

        public static string Name(int which) { return Names[Who(which)]; }
        public static string File(int which) { return Files[Who(which)]; }
        /// <summary>The kind of pet that walks with it.</summary>
        public static string Pet(int which) { return Pets[Who(which)]; }
        /// <summary>The pet whose frame the bones of its made body follow.</summary>
        public static string Form(int which) { return Forms[Who(which)]; }
        public static WarFamily Family(int which) { return (WarFamily)Who(which); }
        /// <summary>One of its two lines (n is 0 or 1).</summary>
        public static string Line(int which, int n) { return Lines[Who(which) * 2 + (n > 0 ? 1 : 0)]; }

        /// <summary>The light of its body (0 to 1 for each of red, green, blue).</summary>
        public static Vector3 Light(int which)
        {
            switch (Who(which))
            {
                case Ashka: return new Vector3(1f, 0.667f, 0.314f);
                case Virel: return new Vector3(0.588f, 0.824f, 1f);
                default: return new Vector3(0.588f, 0.392f, 0.941f);
            }
        }

        /// <summary>Full health of an Echo beside a hero with this much.</summary>
        public static float Health(float heroFull) { return Mathf.Max(100f, heroFull) * HealthTimes; }

        /// <summary>Health after one step of time: a hundredth a second once nothing hit it for six seconds.</summary>
        public static float Heal(float health, float full, float sinceHit, float dt)
        {
            if (sinceHit < HealAfter || health >= full || health <= 0f) return Mathf.Min(health, full);
            return Mathf.Min(full, health + full * HealShare * dt);
        }

        /// <summary>
        /// How much harder it strikes what the act asks it to strike (a seal, a Warden, a part of the Titan). Those grow with every
        /// fighter, so an Echo has to be worth most of a fighter there; the crowd it beats with its plain blows.
        /// </summary>
        public static float Worth(HeartAct act) { return act == HeartAct.Titan ? 3f : act == HeartAct.Wardens ? 2f : act == HeartAct.Fall ? 1.5f : 1f; }

        /// <summary>It looks for a way out when a sign lands within so many seconds.</summary>
        public const float SignLooks = 0.32f;

        /// <summary>Rolls whether a blow that comes near is dodged (six of ten).</summary>
        public static bool Dodges(GRand r) { return r != null && r.Value() < DodgeShare; }

        /// <summary>Seconds until the pet strikes again (3 to 4).</summary>
        public static float PetGap(GRand r) { return r != null ? r.Range(3f, 4f) : 3.5f; }

        /// <summary>What one landing of a move takes from an enemy. Over a fight it comes to 20 to 28 a second with the pet.</summary>
        public static float Damage(EchoMove m)
        {
            switch (m)
            {
                case EchoMove.Slam: return 32f;
                case EchoMove.Pound: return 58f;
                case EchoMove.Volley: return 13f;
                case EchoMove.Lance: return 50f;
                case EchoMove.Palm: return 30f;
                case EchoMove.Pull: return 28f;
                case EchoMove.SetOff: return 30f;
                default: return 0f;
            }
        }

        /// <summary>How long a move takes.</summary>
        public static float Seconds(EchoMove m)
        {
            switch (m)
            {
                case EchoMove.Slam: return 0.8f;
                case EchoMove.Pound: return 1.2f;
                case EchoMove.Volley: return 0.9f;
                case EchoMove.Lance: return 0.7f;
                case EchoMove.Palm: return 0.6f;
                case EchoMove.Pull: return 1.1f;
                case EchoMove.SetOff: return 0.5f;
                case EchoMove.Dodge: return DodgeSeconds;
                default: return 0f;
            }
        }

        /// <summary>The share of a move after which it lands (a volley: its first bolt).</summary>
        public static float LandsAt(EchoMove m)
        {
            switch (m)
            {
                case EchoMove.Slam: return 0.45f;
                case EchoMove.Pound: return 0.5f;
                case EchoMove.Volley: return 0.33f;
                case EchoMove.Lance: return 0.55f;
                case EchoMove.Palm: return 0.5f;
                case EchoMove.Pull: return 0.82f;
                case EchoMove.SetOff: return 0.5f;
                default: return 1f;
            }
        }

        /// <summary>Seconds from the start of a move until it may come again.</summary>
        public static float Wait(EchoMove m)
        {
            switch (m)
            {
                case EchoMove.Slam: return 1.6f;
                case EchoMove.Pound: return 8f;
                case EchoMove.Volley: return 2f;
                case EchoMove.Lance: return 6f;
                case EchoMove.Palm: return 1.5f;
                case EchoMove.Pull: return 9f;
                case EchoMove.SetOff: return 2.5f;
                case EchoMove.Dodge: return 2.5f;
                default: return 0f;
            }
        }

        /// <summary>One bit for a move in the set of those that are ready.</summary>
        public static int Bit(EchoMove m) { return 1 << (int)m; }

        /// <summary>
        /// What it does now. dist: metres to its aim on the ground; high: the aim hangs out of an arm's reach; near: enemies within
        /// its own crowd reach (Ashka: round her, Onn: round the aim); marked: the aim carries a mark of somebody else; ready: the
        /// bits of the moves whose wait is over.
        /// </summary>
        public static EchoMove Choose(int which, float dist, bool high, int near, bool marked, int ready)
        {
            switch (Who(which))
            {
                case Ashka:
                    if (near >= PoundCrowd && (ready & Bit(EchoMove.Pound)) != 0) return EchoMove.Pound;
                    if (!high && dist <= SlamReach) return (ready & Bit(EchoMove.Slam)) != 0 ? EchoMove.Slam : EchoMove.None;
                    if (high && dist <= ShotReach && (ready & Bit(EchoMove.Palm)) != 0) return EchoMove.Palm;
                    return EchoMove.None;
                case Virel:
                    if (dist > ShotReach) return EchoMove.None;
                    if ((high || dist >= VolleyNear) && (ready & Bit(EchoMove.Lance)) != 0) return EchoMove.Lance;
                    return (ready & Bit(EchoMove.Volley)) != 0 ? EchoMove.Volley : EchoMove.None;
                default:
                    if (dist > VolleyFar) return EchoMove.None;
                    if (marked && (ready & Bit(EchoMove.SetOff)) != 0) return EchoMove.SetOff;
                    if (near >= PullCrowd && dist <= 16f && (ready & Bit(EchoMove.Pull)) != 0) return EchoMove.Pull;
                    return (ready & Bit(EchoMove.Palm)) != 0 ? EchoMove.Palm : EchoMove.None;
            }
        }

        /// <summary>
        /// How much it wants an enemy; the least wins. Ashka takes the nearest on the ground, Virel the flyers and the far ones,
        /// Onn the ones that carry a mark. The one its task names always wins.
        /// </summary>
        public static float Score(int which, float dist, float height, bool marked, bool asked)
        {
            float s;
            switch (Who(which))
            {
                case Ashka: s = dist + Mathf.Max(0f, height - 2f) * 4f; break;
                case Virel: s = Mathf.Abs(dist - 18f) * 0.5f + (height > 3f ? -20f : 0f) + (dist > ShotReach ? 40f : 0f); break;
                default: s = dist + (marked ? -30f : 0f); break;
            }
            return asked ? s - 1000f : s;
        }

        /// <summary>How far from its aim it likes to stand.</summary>
        public static float Range(int which, bool high)
        {
            switch (Who(which))
            {
                case Ashka: return high ? 9f : 2.3f;
                case Virel: return 18f;
                default: return 9f;
            }
        }

        /// <summary>The step that takes me out of another fighter's two metres (zero when I am far enough).</summary>
        public static Vector3 Spread(Vector3 me, Vector3 other)
        {
            Vector3 d = me - other;
            d.y = 0f;
            float far = d.magnitude;
            if (far >= Apart) return Vector3.zero;
            if (far < 0.05f) return new Vector3(Apart, 0f, 0f);
            return d / far * (Apart - far);
        }

        /// <summary>
        /// Who runs to a fallen fighter: the nearest of those who may (on their feet, and not the fallen one). -1: nobody.
        /// </summary>
        public static int Helper(Vector3 fallen, Vector3[] at, bool[] may, int count, int fallenIndex)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (i == fallenIndex || !may[i]) continue;
                Vector3 d = at[i] - fallen;
                d.y = 0f;
                float far = d.sqrMagnitude;
                if (far >= least) continue;
                least = far;
                best = i;
            }
            return best;
        }

        /// <summary>True when a Link should begin: the act asks for a cut or a crowd stands between the two, and its rest is over.</summary>
        public static bool LinkDue(bool cut, int crowd, float sinceEnd, bool petOut, bool otherHolds)
        {
            if (!petOut || otherHolds || sinceEnd < LinkEvery - LinkSeconds) return false;
            return cut || crowd >= LinkCrowd;
        }

        /// <summary>True when the line may cut the same enemy again.</summary>
        public static bool MayCut(float last, float now) { return now - last >= LinkCutGap - 1e-4f; }

        /// <summary>True when somebody of the party may speak again.</summary>
        public static bool MaySpeak(float partyLast, float now) { return now - partyLast >= SpeakGap; }

        /// <summary>How far a point is from the line between a and b, and how far along it (0 at a, 1 at b).</summary>
        public static float OffLine(Vector3 a, Vector3 b, Vector3 p, out float along)
        {
            Vector3 ab = b - a;
            float len = ab.sqrMagnitude;
            along = len < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len);
            return (p - (a + ab * along)).magnitude;
        }

        /// <summary>Where it stands so that the line to its pet crosses a spot: on the far side of the spot, so many metres behind it.</summary>
        public static Vector3 CutStand(Vector3 spot, Vector3 pet, float far)
        {
            Vector3 d = spot - pet;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.1f) d = new Vector3(0f, 0f, 1f);
            else d /= len;
            return spot + d * far;
        }

        /// <summary>A point on a circle round a middle (angle in radians), for the one who never stands still.</summary>
        public static Vector3 Orbit(Vector3 centre, float angle, float radius)
        {
            return centre + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
        }
    }
}
