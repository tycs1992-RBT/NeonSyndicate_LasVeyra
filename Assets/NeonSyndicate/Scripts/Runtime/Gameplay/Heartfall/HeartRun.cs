using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What an act wants of a fighter the PC plays (the Echoes ask for it a few times a second).</summary>
    public enum EchoTask { Follow, Break, Hold, Fight, Cut, Flee }

    /// <summary>
    /// One running battle: the place, the fighters, the book that decides, and what hangs on them. Every part of the battle gets
    /// this and nothing else, so none of them ever asks for "the player".
    /// </summary>
    public sealed class HeartRun
    {
        /// <summary>The tag of everybody who came with the battle (they all leave with it).</summary>
        public const string Tag = "heartfall";

        public BattleSite Site;
        public readonly BattleParty Party = new BattleParty();
        public HeartfallBook Book;
        public int Tier = 1;
        /// <summary>How strong enemies are against the gear of the one who called it (1 is a fresh start), and the difficulty 0 to 2.</summary>
        public float Might = 1f;
        public int Difficulty = 1;
        /// <summary>Everything the battle makes hangs here.</summary>
        public Transform Home;
        /// <summary>The fallen shard once it stands. The second pair of Wardens, as one, feeds from it.</summary>
        public Transform Shard;
        public HordeSwarm Swarm;
        /// <summary>The battle gives one breath: nobody starts a new attack until then.</summary>
        public float QuietUntil;
        /// <summary>What the fighters do together, and whom a fighter of the PC should strike now.</summary>
        internal HeartTeam Team;
        internal System.Func<int, CharacterBase> Aim;
        /// <summary>True while the blow of two joined great attacks lands.</summary>
        internal bool Twin;
        /// <summary>How much faster enemies press now (1 normal, under 1 waits are shorter).</summary>
        public float Press = 1f;

        public bool Quiet { get { return Time.time < QuietUntil; } }

        /// <summary>Blows that are on their way to a place, for whoever wants to get out of it in time (Echoes, the test player).</summary>
        internal readonly System.Collections.Generic.List<HeartDue> Due = new System.Collections.Generic.List<HeartDue>(16);

        /// <summary>A blow will fill this ball (or ring on the ground) in so many seconds.</summary>
        internal void Comes(Vector3 at, float radius, float seconds, BattleAnswer best, bool ground)
        {
            for (int i = Due.Count - 1; i >= 0; i--) if (Time.time > Due[i].When + 0.1f) Due.RemoveAt(i);
            Due.Add(new HeartDue { At = at, Radius = radius, When = Time.time + seconds, Best = best, Ground = ground });
        }

        /// <summary>A share of health a blow of the battlefield takes at this tier, with this many fighters and lost anchors.</summary>
        public float Harm(float share)
        {
            float lost = Book != null && Book.Act == HeartAct.Titan ? 1f + HeartfallRules.LostAnchorHarm * Book.AnchorsLost : 1f;
            return share * HeartfallRules.HarmScale(Tier) * HeartfallRules.Hard(Difficulty) * (Book != null ? HeartfallRules.ActHarm(Book.Act) : 1f) * lost;
        }

        // ------------------------------------------------------------------ what the acts ask of the Echoes

        private readonly EchoTask[] _task = new EchoTask[HeartfallRules.MostFighters];
        private readonly Vector3[] _spot = new Vector3[HeartfallRules.MostFighters];
        private readonly CharacterBase[] _aim = new CharacterBase[HeartfallRules.MostFighters];

        public void Give(int fighter, EchoTask task, Vector3 spot, CharacterBase aim)
        {
            _task[fighter] = task;
            _spot[fighter] = spot;
            _aim[fighter] = aim;
        }

        /// <summary>What this fighter should do now: where, and whom to strike (null: whoever is near).</summary>
        public EchoTask TaskOf(int fighter, out Vector3 spot, out CharacterBase aim)
        {
            spot = _spot[fighter];
            aim = _aim[fighter];
            return _task[fighter];
        }

        // ------------------------------------------------------------------ blows of the field on everybody who stands there

        /// <summary>Everybody in a ring on the ground (between two radii) takes a share of health. Low: who is in the air is over it.</summary>
        public int Ring(Vector3 centre, float inner, float outer, float share, CharacterBase by, WarFamily family, BattleAnswer best, bool block, bool heavy, bool low)
        {
            int hit = 0;
            for (int i = 0; i < Party.Count; i++)
            {
                BattleFighter f = Party[i];
                if (!Book.IsUp(i) || !f.Here) continue;
                float d = MathUtil.FlatDistance(f.Feet, centre);
                if (d < inner || d > outer || (low && Over(f, centre.y))) continue;
                if (f.Struck(Harm(share), centre, by, family, best, block, heavy)) hit++;
            }
            return hit;
        }

        /// <summary>Everybody in a lane from a to b takes a share of health.</summary>
        public int Lane(Vector3 a, Vector3 b, float half, float share, CharacterBase by, WarFamily family, BattleAnswer best, bool block, bool heavy, bool low)
        {
            int hit = 0;
            for (int i = 0; i < Party.Count; i++)
            {
                BattleFighter f = Party[i];
                if (!Book.IsUp(i) || !f.Here || (low && Over(f, a.y))) continue;
                if (OffLane(f.Feet, a, b) > half + 0.35f) continue;
                if (f.Struck(Harm(share), a, by, family, best, block, heavy)) hit++;
            }
            return hit;
        }

        /// <summary>Everybody in a cone from a point takes a share of health.</summary>
        public int Cone(Vector3 from, Vector3 way, float reach, float halfAngle, float share, CharacterBase by, WarFamily family, BattleAnswer best, bool block, bool heavy)
        {
            int hit = 0;
            for (int i = 0; i < Party.Count; i++)
            {
                BattleFighter f = Party[i];
                if (!Book.IsUp(i) || !f.Here) continue;
                Vector3 to = MathUtil.Flat(f.Feet - from);
                if (to.magnitude > reach || Vector3.Angle(MathUtil.Flat(way), to) > halfAngle) continue;
                if (f.Struck(Harm(share), from, by, family, best, block, heavy)) hit++;
            }
            return hit;
        }

        /// <summary>A blow that fills a ball in the air (a palm, a falling shard).</summary>
        public int Ball(Vector3 at, float radius, float share, CharacterBase by, WarFamily family, BattleAnswer best, bool block, bool heavy)
        {
            int hit = 0;
            for (int i = 0; i < Party.Count; i++)
            {
                BattleFighter f = Party[i];
                if (!Book.IsUp(i) || !f.Here || (f.Middle - at).sqrMagnitude > (radius + 0.6f) * (radius + 0.6f)) continue;
                if (f.Struck(Harm(share), at, by, family, best, block, heavy)) hit++;
            }
            return hit;
        }

        /// <summary>True for a fighter who is in the air over a low blow: a jump is enough.</summary>
        public static bool Over(BattleFighter f, float ground) { return f.Aloft || f.Feet.y > ground + 0.55f; }

        /// <summary>How far a point on the ground is from the line between a and b.</summary>
        public static float OffLane(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 along = MathUtil.Flat(b - a), to = MathUtil.Flat(p - a);
            float len = along.magnitude;
            if (len < 0.01f) return to.magnitude;
            along /= len;
            float t = Mathf.Clamp(Vector3.Dot(to, along), 0f, len);
            return (to - along * t).magnitude;
        }
    }
}
