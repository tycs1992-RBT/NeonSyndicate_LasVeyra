using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The tag moves, the showpieces of the five pets, and the pieces of their chains.</summary>
    public static partial class PetFx
    {
        /// <summary>
        /// The showpiece centred on a point, alive for the given seconds: 0 LANCE DANCE (a pillar of light, five lances on a
        /// ring that drop), 1 KILN TAUNT (a half dome of plates and a pulsing floor ring), 2 STORM CHAIN (a sky pillar),
        /// 3 PACK RUN (the burst of a bite), 4 TALON LIFT (a column that lifts stones).
        /// </summary>
        public static void Tag(int pet, WarFamily f, int stage, Vector3 petAt, Vector3 at, Vector3 dir, float size, float seconds)
        {
            float s = Mathf.Clamp(size, 0.2f, 4f), life = Mathf.Max(0.3f, seconds);
            Vector3 normal;
            Vector3 ground = BattleFx.Ground(at, out normal);
            Quaternion turn = Quaternion.LookRotation(Flat(dir), Vector3.up);
            Piece p;
            switch (pet)
            {
                case 1:
                    {
                        // Clear glass of the family: one sees through it. The hot rims and cracks shimmer slowly over it.
                        float up = Mathf.Min(0.3f, 0.35f / life), down = Mathf.Min(0.3f, 0.3f / life);
                        // With the lens inside, its glass would lay one colour over the whole picture: then only the rims stand.
                        Camera lens = Game.Cam != null ? Game.Cam.Cam : Camera.main;
                        bool inside = lens != null && (lens.transform.position - ground).magnitude < 4f * s + 0.8f;
                        Piece glass = inside ? null : Take(DomeGlass(f), BackMat, ground, turn, Vector3.one * (4f * s), 0f, life);
                        if (glass != null) { glass.Env = Rise; glass.In = up; glass.Out = down; glass.Spin = 10f; }
                        p = Light(DomeRim(f), f, true, 1.5f, ground, turn, Vector3.one * (4f * s), 0f, life);
                        if (p != null) { p.Env = Rise; p.In = up; p.Out = down; p.Spin = 10f; p.Pulse = 0.4f; p.Break = 2.2f * s; }
                    }
                    p = Light(AuraRing(), f, false, 1.5f, ground + Vector3.up * 0.06f, turn, new Vector3(4f * s, 1f, 4f * s), 0f, life);
                    if (p != null) { p.Pulse = 1f; p.In = 0.04f; p.Out = 0.1f; p.Spin = -20f; }
                    p = Light(Cracks(), f, false, 1.0f, ground + Vector3.up * 0.04f, turn, new Vector3(4.2f * s, 1f, 4.2f * s), 0.1f, life - 0.1f);
                    if (p != null) { p.Pulse = 1f; p.In = 0.04f; p.Out = 0.1f; }
                    Slam(f, ground, 3f * s, 0.8f, true);
                    break;
                case 2:
                    SkyPillar(f, ground, s, life, true);
                    break;
                case 3:
                    Pack(f, petAt, ground, Flat(dir), s, life);
                    break;
                case 4:
                    p = Light(Pillar(), f, false, 1.2f, ground, turn, new Vector3(1.0f * s, 6f * s, 1.0f * s), 0f, life);
                    if (p != null) { p.Env = Rise; p.In = 0.1f; p.Out = 0.2f; p.Spin = 160f; }
                    p = Crystal(LLump, f, ground, turn, Vector3.one * (0.9f * s), 0f, life, Pop);
                    Move(p, ground + Vector3.up * (0.3f * s), ground + Vector3.up * (2.2f * s), 0f, 120f, false);
                    Shape(p, 0.1f, 0.15f, Vector3.one * (0.9f * s));
                    if (p != null) p.Break = 1.2f * s;
                    {
                        // One great claw closes round him in the first third, then pulls up.
                        float close = life * 0.3f, pull = life - close;
                        Vector3 open = new Vector3(2.4f * s, 2.8f * s, 2.4f * s), shut = new Vector3(1.0f * s, 2.8f * s, 1.0f * s), top = ground + Vector3.up * (2.2f * s);
                        for (int k = 0; k < 2; k++)
                        {
                            float fit = k == 0 ? 1f : 0.86f;
                            Piece claw = Light(GreatClaw(), f, k == 1, k == 0 ? 1.3f : 1.6f, ground, turn, open * fit, 0f, close);
                            if (claw != null) { claw.ScaleTo = shut * fit; claw.In = 0.25f; claw.Out = 0f; }
                            claw = Light(GreatClaw(), f, k == 1, k == 0 ? 1.3f : 1.6f, ground, turn, shut * fit, close, pull);
                            if (claw != null) { claw.To = top; claw.In = 0f; claw.Out = 0.2f; if (k == 0) claw.Break = 1.0f * s; }
                        }
                    }
                    BattleFx.Shards(f, ground + Vector3.up * 0.2f, Vector3.up, 4.5f, 0.3f, 0.15f * s, 1.1f, 8);
                    BattleFx.Inward(f, ground + Vector3.up * s, 1.6f * s, BattleFx.Calm ? 6 : 12, 0.09f * s);
                    Slam(f, ground, 1.6f * s, life, true);
                    break;
                default:
                    {
                        // The pillar stands for the whole dance; the lances hover and turn, then drop at 0.77 and break at the end.
                        float hover = life * 0.65f, drop = life * 0.12f, stand = life - hover - drop, r = 2.5f * Mathf.Min(s, 1.1f);
                        p = Light(Pillar(), f, false, 1.2f, ground, turn, new Vector3(0.8f * s, 5f * s, 0.8f * s), 0f, life);
                        if (p != null) { p.Env = Rise; p.In = 0.08f; p.Out = 0.2f; p.Spin = 90f; }
                        Vector3 high = ground + Vector3.up * (1.5f * s), low = ground + Vector3.up * (1.1f * s);
                        p = Crystal(LLanceRing, f, high, turn, Vector3.one * (r * 0.6f), 0f, hover, Pop);
                        Shape(p, 0.15f, 0f, Vector3.one * r);
                        Move(p, high, low, 0f, 200f, false);
                        Quaternion landed = turn * Quaternion.Euler(0f, 200f * hover, 0f);
                        p = Crystal(LLanceRing, f, low, landed, Vector3.one * r, hover, drop, Fade);
                        Move(p, low, ground, 0f, 0f, false);
                        for (int k = 0; k < 2 && p != null; k++) { p.Hurry = true; p = p.Twin; }
                        p = Crystal(LLanceRing, f, ground, landed, Vector3.one * r, hover + drop, stand, Rise);
                        Shape(p, 0f, 0.25f, Vector3.one * r);
                        if (p != null) p.Break = 1.6f * s;
                        Piece cracks = Light(Cracks(), f, false, 1.2f, ground + Vector3.up * 0.04f, turn, new Vector3(r, 1f, r), hover + drop, stand + 0.3f);
                        if (cracks != null) { cracks.ScaleTo = new Vector3(r * 1.4f, 1f, r * 1.4f); cracks.In = 0.05f; cracks.Out = 0.5f; }
                        Piece ring = Light(LandRing(), f, true, 1.6f, ground + Vector3.up * 0.05f, landed, new Vector3(r * 0.8f, 1f, r * 0.8f), hover + drop, stand + 0.4f);
                        if (ring != null) { ring.ScaleTo = new Vector3(r * 1.08f, 1f, r * 1.08f); ring.In = 0.06f; ring.Out = 0.5f; }
                        Slam(f, ground, 1.0f * s, 0.6f, true);
                        if (s > 1.2f) LanceCrown(f, ground, Flat(dir), s, hover + drop, stand + 0.35f);
                    }
                    break;
            }
        }

        /// <summary>
        /// One piece of a chain: 2 Skein's bolt with its sky pillar at the far end, 3 the Jackal's ribbon with the burst of a
        /// bite, 4 the Wyvern's drop ring at the far end. Other pets get a thin line.
        /// </summary>
        public static void TagLink(int pet, WarFamily f, Vector3 from, Vector3 to, float size, float seconds)
        {
            float s = Mathf.Clamp(size, 0.2f, 4f), life = Mathf.Max(0.2f, seconds);
            Vector3 normal;
            Vector3 ground = BattleFx.Ground(to, out normal);
            Vector3 way = Flat(to - from);
            Quaternion turn = Quaternion.LookRotation(way, Vector3.up);
            switch (pet)
            {
                case 2:
                    Streak(f, from, to, 0.4f * s, 0f, life, true);
                    if (f == WarFamily.Storm) LookPetArcs.Play(from, to, life);
                    SkyPillar(f, ground, s, life, false);
                    break;
                case 3:
                    {
                        Piece ribbon = Streak(f, from, to, 0.5f * s, 0f, life, false);
                        if (ribbon != null) { ribbon.ScaleTo = ribbon.Scale; ribbon.Out = 0.7f; }
                        Streak(f, from, to, 0.18f * s, 0f, life * 0.6f, true);
                        Bite(f, ground, to, turn, s, false);
                    }
                    break;
                case 4:
                    {
                        Piece p = Crystal(LTeeth, f, ground, Quaternion.Euler(0f, Random.value * 60f, 0f), Vector3.one * (3f * s), 0f, Mathf.Max(0.6f, life), Rise);
                        Shape(p, 0.12f, 0.2f, Vector3.one * (3f * s));
                        if (p != null) p.Break = 1.8f * s;
                        Streak(f, from, ground, 0.6f * s, 0f, 0.25f, true);
                        Burst(f, ground + Vector3.up * 0.2f, 1.2f * s);
                        Slam(f, ground, 3.3f * s, 1.0f, true);
                    }
                    break;
                default:
                    Streak(f, from, to, 0.25f * s, 0f, life, true);
                    break;
            }
        }

        /// <summary>
        /// The dance of a big pet ends in a crown: great lances shoot out of the ground in a half circle behind the enemy, as
        /// the camera sees him, so none of them ever stands before Malik or the lens.
        /// </summary>
        private static void LanceCrown(WarFamily f, Vector3 ground, Vector3 dir, float s, float wait, float life)
        {
            Camera cam = Game.Cam != null ? Game.Cam.Cam : Camera.main;
            Vector3 away = cam != null ? Flat(ground - cam.transform.position) : dir;
            int n = BattleFx.Calm ? 5 : 9;
            for (int k = 0; k < n; k++)
            {
                float part = k / (n - 1f) * 2f - 1f;
                Vector3 way = Quaternion.Euler(0f, part * 78f, 0f) * away;
                Vector3 normal, at = BattleFx.Ground(ground + way * (2.6f + 0.9f * s + 0.35f * H(k, 61)), out normal);
                float tall = (2.5f - 0.9f * Mathf.Abs(part) + 0.3f * H(k, 62)) * s;
                Quaternion lean = Quaternion.LookRotation((Vector3.up + way * 0.32f).normalized, way);
                Piece p = Crystal(LLance, f, at + Vector3.up * (tall * 0.36f), lean, Vector3.one * tall, wait + 0.05f * Mathf.Abs(part), life, Pop);
                Shape(p, 0.10f, 0.25f, Vector3.one * tall);
                if (p != null) p.Break = 0.45f * s;
            }
        }

        /// <summary>
        /// The pack: six beasts of light, 1.4 m high, race from behind the pet through the enemy and on, 12 m in all, each in
        /// its own lane. The ground keeps their claw marks and light for a moment; where the enemy stands it breaks open.
        /// </summary>
        private static void Pack(WarFamily f, Vector3 petAt, Vector3 ground, Vector3 way, float s, float life)
        {
            Vector3 normal;
            Vector3 start = BattleFx.Ground(petAt - way * (2f * s), out normal);
            float through = Vector3.Dot(ground - start, way), run = Mathf.Max(12f * s, through + 4f * s), spread = 5f * s;
            Vector3 right = Vector3.Cross(Vector3.up, way);
            Quaternion turn = Quaternion.LookRotation(way, Vector3.up);
            // The lanes are centred on the line from the pet through the enemy.
            Vector3 mid = start + right * Vector3.Dot(ground - start, right) * 0.5f;
            mid.y = Mathf.Lerp(start.y, ground.y, 0.5f);
            float each = Mathf.Clamp(life * 0.4f, 0.45f, 0.9f), stagger = Mathf.Max(0f, Mathf.Min(life - each, life * 0.35f));
            // The copies of its own body run instead wherever they can (PetPack).
            int beasts = PetPack.Ready ? 0 : BattleFx.Calm ? 3 : 6;
            for (int i = 0; i < beasts; i++)
            {
                int lane = BattleFx.Calm ? i * 2 + (i & 1) : i;
                Vector3 from = mid + right * ((lane - 2.5f) / 5f * spread), to = from + way * run;
                Piece beast = Light(Beast(false), f, (i & 1) == 1, 1.5f, from, turn, Vector3.one * (1.4f * s), stagger * H(i, 51), each);
                if (beast == null) continue;
                beast.To = to;
                beast.In = 0.08f;
                beast.Out = 0.12f;
                beast.Alt = Beast(true);
                beast.Flip = 9f;
                beast.Arc = 0.25f * s;
            }
            Piece marks = Light(PackMarks(), f, false, 1.4f, mid + Vector3.up * 0.05f, turn, new Vector3(spread, 1f, run), each * 0.3f, life + 0.6f);
            if (marks != null) { marks.In = 0.15f; marks.Out = 0.5f; }
            float hit = Mathf.Clamp01(through / run) * each;
            Piece star = Light(FloorStar(), f, true, 1.5f, ground + Vector3.up * 0.06f, turn, Vector3.one * (1.0f * s), hit, 0.3f);
            if (star != null) { star.ScaleTo = Vector3.one * (2.6f * s); star.In = 0.05f; star.Out = 0.7f; }
            Piece band = Light(ClawLight(3), f, true, 1.6f, ground + Vector3.up * (1.0f * s), turn, Vector3.one * (1.2f * s), hit, 0.4f);
            if (band != null) { band.ScaleTo = Vector3.one * (2.6f * s); band.In = 0.1f; band.Out = 0.6f; band.Break = 1.2f * s; }
            BattleFx.Glint(ground + Vector3.up * 0.6f, f, 3.4f, 7f + 2f * s, 0.2f);
        }

        /// <summary>A pillar from the sky, 8 m high, with a small burst of crystal where it strikes.</summary>
        private static void SkyPillar(WarFamily f, Vector3 ground, float s, float life, bool light)
        {
            Quaternion turn = Quaternion.Euler(0f, Random.value * 360f, 0f);
            Piece p = Light(Pillar(), f, true, 1.2f, ground, turn, new Vector3(0.5f * s, 8f * s, 0.5f * s), 0f, life);
            if (p != null) { p.Env = Rise; p.In = 0.08f; p.Out = 0.3f; p.Spin = 240f; }
            p = Crystal(LBurst, f, ground, turn, Vector3.one * (0.9f * s), 0.03f, Mathf.Min(life, 0.6f), Pop);
            Shape(p, 0.15f, 0.3f, Vector3.one * (0.9f * s));
            if (p != null) p.Break = 0.9f * s;
            if (f == WarFamily.Storm) LookPetArcs.Play(ground + Vector3.up * (8f * s), ground, Mathf.Min(life, 0.3f));
            Slam(f, ground, 1.2f * s, 0.6f, light);
        }

        /// <summary>The burst of a bite, 1.5 m in radius, with three claws through the chest.</summary>
        private static void Bite(WarFamily f, Vector3 ground, Vector3 chest, Quaternion turn, float s, bool light)
        {
            Piece p = Crystal(LBurst, f, ground, turn, Vector3.one * (0.9f * s), 0f, 0.45f, Pop);
            Shape(p, 0.16f, 0.3f, Vector3.one * (1.5f * s));
            if (p != null) p.Break = 1.1f * s;
            if (chest.y < ground.y + 0.5f) chest = ground + Vector3.up * 1.0f;
            Piece band = Light(ClawLight(3), f, false, 1.5f, chest, turn, Vector3.one * (1.0f * s), 0f, 0.34f);
            if (band != null) { band.ScaleTo = Vector3.one * (2.0f * s); band.In = 0.1f; band.Out = 0.6f; }
            Slam(f, ground, 1.5f * s, 0.6f, light);
        }
    }
}
