using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The pet's own blow, its far attack with the landing, and the baby's spark.</summary>
    public static partial class PetFx
    {
        /// <summary>
        /// The own blow at the enemy: 0 Prism Bite (fan of five blades out of the floor), 1 Kiln Slam (ring of teeth),
        /// 2 Arc Dive (streak and burst), 3 Neon Fang (three claws), 4 Talon Rake (two claws). Feet is his floor point,
        /// at his chest, dir from the pet. Every length is times size.
        /// </summary>
        public static void Own(int pet, WarFamily f, int stage, Vector3 feet, Vector3 at, Vector3 dir, float size)
        {
            float s = Mathf.Clamp(size, 0.2f, 4f) * 1.33f;
            Vector3 way = Flat(dir);
            Quaternion turn = Quaternion.LookRotation(way, Vector3.up);
            Piece p;
            switch (pet)
            {
                case 1:
                    p = Crystal(LTeeth, f, feet, Quaternion.Euler(0f, Random.value * 60f, 0f), Vector3.one * (2.0f * s), 0f, 0.7f, Rise);
                    Shape(p, 0.14f, 0.2f, Vector3.one * (2.0f * s));
                    if (p != null) p.Break = 1.4f * s;
                    Slam(f, feet, 2.2f * s, 0.9f, true);
                    break;
                case 2:
                    Streak(f, at - way * (4f * s) + Vector3.up * (2.6f * s), feet + Vector3.up * 0.1f, 0.4f * s, 0f, 0.38f, true);
                    p = Crystal(LBurst, f, feet, turn, Vector3.one * (1.2f * s), 0.05f, 0.52f, Pop);
                    Shape(p, 0.18f, 0.3f, Vector3.one * (1.2f * s));
                    if (p != null) p.Break = 1.0f * s;
                    Slam(f, feet, 1.3f * s, 0.6f, true);
                    break;
                case 3:
                case 4:
                    {
                        int n = pet == 3 ? 3 : 2;
                        float len = (pet == 3 ? 2.0f : 2.2f) * s;
                        Quaternion roll = turn * Quaternion.Euler(0f, 0f, pet == 3 ? 0f : -24f);
                        p = Crystal(pet == 3 ? LClaw3 : LClaw2, f, at, roll, Vector3.one * (len * 0.55f), 0f, 0.4f, Pop);
                        Shape(p, 0.22f, 0.3f, Vector3.one * len);
                        if (p != null) p.Break = 0.7f * s;
                        Piece band = Light(ClawLight(n), f, false, 1.5f, at - way * 0.05f, roll, Vector3.one * (len * 0.6f), 0f, 0.46f);
                        if (band != null) { band.ScaleTo = Vector3.one * (len * 1.12f); band.In = 0.1f; band.Out = 0.6f; }
                        Halo(f, at, 1.1f * s, 0f, 0.14f);
                        BattleFx.Glint(at, f, 3f, 5f + 2f * s, 0.14f);
                    }
                    break;
                default:
                    p = Crystal(LFan, f, feet, turn, new Vector3(1.6f * s, 1.2f * s, 1.6f * s), 0f, 0.6f, Rise);
                    Shape(p, 0.16f, 0.16f, new Vector3(1.6f * s, 1.2f * s, 1.6f * s));
                    if (p != null) p.Break = 0.9f * s;
                    Slam(f, feet, 1.4f * s, 0.8f, true);
                    break;
            }
        }

        /// <summary>
        /// The body and trail of the far attack flying for the given seconds: 0 Quartz Lance, 1 Cinder Lob (an arc 3 m
        /// high), 2 Sky Bolt (a bolt with forks), 3 Howl Wave (a crescent), 4 Dusk Spit (an orb). The landing is FarLand.
        /// </summary>
        public static void Far(int pet, WarFamily f, int stage, Vector3 from, Vector3 to, float seconds, float size)
        {
            float s = Mathf.Clamp(size, 0.2f, 4f), life = Mathf.Max(0.06f, seconds);
            Vector3 way = to - from;
            if (way.sqrMagnitude < 1e-4f) return;
            Quaternion turn = Quaternion.LookRotation(way.normalized);
            Piece p, trail;
            switch (pet)
            {
                case 1:
                    p = Crystal(LLump, f, from, turn, Vector3.one * (0.5f * s), 0f, life, Fade);
                    Move(p, from, to, 3f * s, 540f, false);
                    trail = Light(StreakMesh(), f, false, 1.3f, from, turn, new Vector3(0.4f * s, 0.4f * s, 1.5f * s), 0f, life);
                    Move(trail, from, to, 3f * s, 0f, true);
                    if (trail != null) { trail.In = 0.1f; trail.Out = 0.05f; }
                    if (f == WarFamily.Ember) BattleFx.Motes(f, from, way.normalized + Vector3.up, 3f, 0.6f, 0.07f * s, 0.8f, 6);
                    break;
                case 2:
                    Streak(f, from, to, 0.3f * s, 0f, Mathf.Max(0.2f, life), true);
                    Streak(f, from, to, 0.75f * s, 0f, Mathf.Max(0.14f, life * 0.7f), false);
                    if (f == WarFamily.Storm) LookPetArcs.Play(from, to, Mathf.Max(0.2f, life));
                    else
                    {
                        p = Crystal(LLance, f, from, turn, Vector3.one * (1.0f * s), 0f, life, Fade);
                        Move(p, from, to, 0f, 0f, true);
                    }
                    Halo(f, from, 0.9f * s, 0f, 0.12f);
                    break;
                case 3:
                    p = Crystal(LCrescent, f, from, turn, Vector3.one * (2.0f * s), 0f, life, Fade);
                    Move(p, from, to, 0f, 0f, true);
                    trail = Light(CrescentLight(), f, false, 1.4f, from, turn, Vector3.one * (2.2f * s), 0f, life);
                    Move(trail, from, to, 0f, 0f, true);
                    if (trail != null) { trail.In = 0.08f; trail.Out = 0.05f; }
                    break;
                case 4:
                    p = Crystal(LLump, f, from, turn, Vector3.one * (0.5f * s), 0f, life, Fade);
                    Move(p, from, to, 0f, 300f, false);
                    trail = Light(StreakMesh(), f, false, 1.2f, from, turn, new Vector3(0.45f * s, 0.45f * s, 1.3f * s), 0f, life);
                    Move(trail, from, to, 0f, 0f, true);
                    if (trail != null) { trail.In = 0.1f; trail.Out = 0.05f; }
                    Piece halo = Halo(f, from, 1.0f * s, 0f, life);
                    Move(halo, from, to, 0f, 0f, false);
                    if (halo != null) { halo.In = 0.1f; halo.Out = 0.05f; }
                    break;
                default:
                    p = Crystal(LLance, f, from, turn, Vector3.one * (1.6f * s), 0f, life, Fade);
                    Move(p, from, to, 0f, 360f, true);
                    trail = Light(StreakMesh(), f, false, 1.3f, from, turn, new Vector3(0.32f * s, 0.32f * s, 4f * s), 0f, life);
                    Move(trail, from, to, 0f, 0f, true);
                    if (trail != null) { trail.In = 0.1f; trail.Out = 0.05f; }
                    break;
            }
        }

        /// <summary>The far attack lands: splinters of the lance, the Lob's crater ring, the bolt's burst, the wave's cut, the orb's implosion.</summary>
        public static void FarLand(int pet, WarFamily f, int stage, Vector3 at, Vector3 dir, float size)
        {
            float s = Mathf.Clamp(size, 0.2f, 4f);
            Vector3 way = Flat(dir), normal;
            Quaternion turn = Quaternion.LookRotation(way, Vector3.up);
            Vector3 ground = BattleFx.Ground(at, out normal);
            Piece p;
            switch (pet)
            {
                case 1:
                    p = Crystal(LTeeth, f, ground, Quaternion.Euler(0f, Random.value * 60f, 0f), Vector3.one * (1.5f * s), 0f, 0.6f, Rise);
                    Shape(p, 0.14f, 0.2f, Vector3.one * (1.5f * s));
                    if (p != null) p.Break = 1.1f * s;
                    Burst(f, ground + Vector3.up * 0.2f, 0.9f * s);
                    Slam(f, ground, 1.7f * s, 0.9f, true);
                    break;
                case 2:
                    p = Crystal(LBurst, f, at, Quaternion.FromToRotation(Vector3.up, -way), Vector3.one * (0.8f * s), 0f, 0.3f, Pop);
                    Shape(p, 0.2f, 0.35f, Vector3.one * (0.8f * s));
                    if (p != null) p.Break = 0.8f * s;
                    Slam(f, ground, 1.0f * s, 0.5f, true);
                    break;
                case 3:
                    p = Crystal(LClaw3, f, at, turn * Quaternion.Euler(0f, 0f, 90f), Vector3.one * (1.0f * s), 0f, 0.26f, Pop);
                    Shape(p, 0.2f, 0.3f, Vector3.one * (1.6f * s));
                    if (p != null) p.Break = 0.7f * s;
                    Halo(f, at, 1.2f * s, 0f, 0.14f);
                    break;
                case 4:
                    p = Crystal(LBurst, f, at, Quaternion.FromToRotation(Vector3.up, -way), Vector3.one * (1.5f * s), 0f, 0.34f, Fade);
                    Shape(p, 0f, 0f, Vector3.one * (0.25f * s));
                    if (p != null) p.Break = 0.9f * s;
                    BattleFx.Inward(f, at, 1.5f * s, BattleFx.Calm ? 7 : 14, 0.09f * s);
                    BattleFx.Ring(f, at, Vector3.up, 1.5f * s, 0.12f * s, 0.11f * s, 0.32f, false);
                    Halo(f, at, 1.6f * s, 0.26f, 0.16f);
                    BattleFx.Glint(at, f, 3f, 5f + 2f * s, 0.2f);
                    break;
                default:
                    p = Crystal(LBurst, f, at, Quaternion.FromToRotation(Vector3.up, -way), Vector3.one * (0.7f * s), 0f, 0.28f, Pop);
                    Shape(p, 0.2f, 0.35f, Vector3.one * (0.7f * s));
                    if (p != null) p.Break = 0.7f * s;
                    Halo(f, at, 1.0f * s, 0f, 0.12f);
                    break;
            }
        }

        /// <summary>The Baby's spark: 0.25 m with a 1.5 m trail; the big one is 0.6 m and ends in a burst of one metre.</summary>
        public static void Spark(WarFamily f, Vector3 from, Vector3 to, bool big)
        {
            Vector3 way = to - from;
            float far = way.magnitude;
            if (far < 0.01f) return;
            float wide = big ? 0.6f : 0.25f, life = Mathf.Clamp(far / (big ? 14f : 18f), 0.12f, 0.6f);
            Quaternion turn = Quaternion.LookRotation(way / far);
            Piece p = Crystal(LLump, f, from, turn, Vector3.one * wide, 0f, life, Fade);
            Move(p, from, to, far * 0.08f, 720f, false);
            Shape(p, 0.1f, 0f, Vector3.one * wide);
            Piece trail = Light(StreakMesh(), f, true, 1.3f, from, turn, new Vector3(wide * 0.9f, wide * 0.9f, big ? 2.2f : 1.5f), 0f, life);
            Move(trail, from, to, far * 0.08f, 0f, true);
            if (trail != null) { trail.In = 0.1f; trail.Out = 0.05f; }
            Piece halo = Halo(f, from, wide * 2.4f, 0f, life);
            Move(halo, from, to, far * 0.08f, 0f, false);
            if (halo != null) { halo.In = 0.1f; halo.Out = 0.05f; }
            if (!big)
            {
                if (p != null) p.Break = 0.3f;
                return;
            }
            Piece burst = Crystal(LBurst, f, to, Quaternion.FromToRotation(Vector3.up, -way / far), Vector3.one * 0.6f, life, 0.32f, Pop);
            Shape(burst, 0.2f, 0.35f, Vector3.one * 1.0f);
            if (burst != null) burst.Break = 0.9f;
            Halo(f, to, 1.6f, life, 0.14f);
        }
    }
}
