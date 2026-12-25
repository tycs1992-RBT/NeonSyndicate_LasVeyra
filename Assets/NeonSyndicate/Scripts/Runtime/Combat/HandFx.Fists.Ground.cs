using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The two fist moves that strike the ground, the ground pound and the slam that ends the uppercut, in the four
    /// families. The ground answers: a wave runs outward in a quarter of a second, crystal stands as high as a man where
    /// the wave passed and falls after 0.6 s, and one thing stays a little longer (a scar, a burning floor, stones that
    /// hang). Ember a ring of eruptions, Storm a dome of lightning, Void drags everything inward first, Glass a crown of
    /// blades with splinters. Also the debug call of the fist moves.
    /// </summary>
    public static partial class HandFx
    {
        // ------------------------------------------------------------------ 4 Ground Pound

        static partial void DrawPound(Vector3 ground, float radius, HandTone tone, float power)
        {
            if (!FistReady()) return;
            Vector3 normal, g = FistFloor(ground, out normal);
            float scale = Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(power));
            // The fist of crystal light that comes down a blink before the ground answers.
            HandLight.Throw(HandShape.Fist, false, g + Vector3.up * 1.7f, g + Vector3.up * 0.25f, FsFacing(Vector3.down, Vector3.forward), 1.7f * HandFistRules.Wide(tone.Crowd), 0.08f, tone);
            GroundBlast(g, normal, Mathf.Max(1.5f, radius), tone, scale, false);
            HandSounds.Play(HandSound.Pound, tone.Family, g, 1f);
            BattleSounds.FamilyPlay(FamilySound.Special, tone.Family, g, 0.8f);
        }

        // ------------------------------------------------------------------ 5 Slam

        static partial void DrawSlam(Vector3 ground, float radius, HandTone tone)
        {
            if (!FistReady()) return;
            WarFamily f = tone.Family;
            bool calm = BattleFx.Calm;
            Vector3 normal, up = Vector3.up, g = FistFloor(ground, out normal);
            switch (f)
            {
                case WarFamily.Ember:
                    // The meteor fist: a fist of crystal light with a tail of fire, straight down.
                    HandLight.Throw(HandShape.Fist, false, g + up * 3.4f, g + up * 0.3f, FsFacing(Vector3.down, Vector3.forward), 1.35f, 0.07f, tone);
                    FsLine(f, g + up * 4.2f, g + up * 0.3f, 0.34f, 0.5f, 0.24f, 0f, HandFistRules.Light(f));
                    FsLine(f, g + up * 3.6f, g + up * 0.3f, 0.1f, 0f, 0.2f, 0f, HandFistRules.Edge(f));
                    break;
                case WarFamily.Storm:
                    // Thunder strikes with the slam: one thick bolt out of the sky and a thin twin.
                    FsBolt(f, g + up * 11f + FistDir() * 1.5f, g, 0.16f, 0.7f, 0.24f, 0f, 8);
                    FsBolt(f, g + up * 8f + FistDir() * 2.5f, g + FistDir() * 0.4f, 0.05f, 0.5f, 0.2f, 0.03f, 7);
                    break;
                case WarFamily.Void:
                    // Gravity doubles: dark threads are pressed straight down into the floor.
                    for (int k = HandFistRules.Count(9, calm); k > 0; k--)
                    {
                        Vector3 at = g + new Vector3(FistRnd(-1f, 1f), 0f, FistRnd(-1f, 1f)) * (radius * 0.5f) + up * FistRnd(2.2f, 3.6f);
                        FsStreak(f, at, Vector3.down * FistRnd(18f, 26f), 1.2f, 0.07f, 0.14f, 0.01f * k, 0f, 0f, HandFistRules.Body(f), true);
                    }
                    break;
                default:
                    // The spire breaks under the slam: its pieces fly, one thin line shows where the blow came down.
                    FsLine(f, g + up * 3.2f, g + up * 0.2f, 0.035f, 0.08f, 0.2f, 0f, HandFistRules.Edge(f));
                    for (int k = HandFistRules.Count(14, calm); k > 0; k--)
                        FsChip(f, g + up * FistRnd(0.4f, 2.2f), (FistDir() + up * 0.3f).normalized * FistRnd(6f, 13f), FistRnd(0.09f, 0.2f), 0.6f, 0.02f, true, 12f, 1f, g.y);
                    break;
            }
            GroundBlast(g, normal, Mathf.Max(1.5f, radius), tone, 0.68f, true);
            HandSounds.Play(HandSound.Slam, f, g, 1f);
            BattleSounds.FamilyPlay(FamilySound.Heavy, f, g, 0.8f);
        }

        /// <summary>The answer of the ground around a point, as wide as the radius. Scale 1 is the pound, the slam is a little lower.</summary>
        private static void GroundBlast(Vector3 g, Vector3 normal, float r, HandTone tone, float scale, bool slam)
        {
            WarFamily f = tone.Family;
            bool calm = BattleFx.Calm;
            Vector3 up = Vector3.up, x = Vector3.Cross(normal, Vector3.forward).normalized, z = Vector3.Cross(x, normal);
            float thick = 0.24f * scale * (tone.Crowd ? 1.3f : 1f), turn = FistRnd() * 6.2832f;
            // Void drags everything to the fist first; the others answer at once.
            float wait = f == WarFamily.Void ? 0.16f : 0f;
            FsFlare(f, g + up * 0.35f, 1.5f * scale, 0.09f, 0f, HandFistRules.Edge(f));
            if (HandFistRules.Rim(tone.Rarity)) FsFlare(f, g + up * 0.4f, 2.1f * scale, 0.18f, 0.03f, RarityOf(tone));
            if (HandFistRules.ShardRing(tone.Rarity)) RarityRing(tone, g + up * 0.3f, up, r * 0.35f, wait + 0.08f);
            FsWave(f, g, x, z, Vector3.zero, 0.4f, r, thick, HandFistRules.WaveSeconds + 0.07f, wait);
            FsWave(f, g, x, z, Vector3.zero, 0.2f, r * 0.7f, thick * 0.6f, HandFistRules.WaveSeconds + 0.05f, wait + 0.07f);
            // The crystal that stands where the wave passed, as high as a man, leaning outward.
            int ring = slam ? Mathf.Max(4, HandFistRules.Ring(f, r, calm) * 2 / 3) : HandFistRules.Ring(f, r, calm);
            Vector3 view = Game.Cam != null ? g - Game.Cam.transform.position : Vector3.zero;
            float ringAt = r * 0.62f, lean = f == WarFamily.Glass ? 0.5f : f == WarFamily.Storm ? 0.3f : f == WarFamily.Void ? 0.08f : 0.22f;
            Vector3 last = Vector3.zero;
            for (int k = 0; k < ring; k++)
            {
                float a = turn + (k + FistRnd(-0.25f, 0.25f)) * 6.2832f / ring, at = ringAt * FistRnd(0.9f, 1.1f);
                Vector3 dir = x * Mathf.Cos(a) + z * Mathf.Sin(a), n2, p = FistFloor(g + dir * at, out n2);
                float near = NearCam(p);
                if (near <= 0f) continue;
                if (f == WarFamily.Storm && near >= 1f)
                {
                    // Thunder stands where the wave passed, then it jumps from crystal to crystal. Every third gap stays open: a closed ring is an enemy's sign.
                    float when = wait + HandFistRules.Reach(at, r);
                    FsBolt(f, p + up * FistRnd(2.6f, 3.8f) + dir * 0.4f, p, 0.075f, 0.35f, 0.34f, when, 6);
                    if (k % 3 != 0 && last != Vector3.zero) FsBolt(f, last, p + up * 0.8f, 0.035f, 0.32f, 0.62f, when + 0.12f, 6);
                    last = p + up * 0.8f;
                }
                else last = Vector3.zero;
                FistSoon(f, p, dir * lean, HandFistRules.Tall(f, FistRnd()) * (f == WarFamily.Storm ? 0.55f : 1f) * scale * near * HandFistRules.Sight(dir, view), wait + HandFistRules.Reach(at, r), HandFistRules.CrystalHold, f != WarFamily.Glass && (k & 1) == 0, f == WarFamily.Ember);
            }
            for (int k = 0, inner = Mathf.Max(3, ring / 2); k < inner; k++)
            {
                float a = turn + 0.4f + k * 6.2832f / inner;
                Vector3 dir = x * Mathf.Cos(a) + z * Mathf.Sin(a);
                float near = NearCam(g + dir * (r * 0.3f));
                if (near <= 0f) continue;
                FistSoon(f, g + dir * (r * 0.3f), dir * lean, HandFistRules.Tall(f, FistRnd()) * scale * 0.6f * near * HandFistRules.Sight(dir, view), wait + HandFistRules.Reach(r * 0.3f, r), HandFistRules.CrystalHold * 0.8f, false, false);
            }
            int rays = HandFistRules.Count(f == WarFamily.Glass ? 6 : f == WarFamily.Ember ? 5 : 4, calm);
            for (int k = 0; k < rays; k++)
            {
                float a = turn + 0.2f + k * 6.2832f / rays;
                Vector3 dir = x * Mathf.Cos(a) + z * Mathf.Sin(a);
                FsCrack(f, g + dir * 0.3f, dir * (r * 0.85f), normal, f == WarFamily.Storm ? 0.06f : 0.1f * scale, f == WarFamily.Storm ? 0.4f : 1.1f, wait);
            }
            switch (f)
            {
                case WarFamily.Ember:
                    // The floor burns for two seconds (the pound only).
                    if (!slam)
                        for (int k = HandFistRules.Count(7, calm); k > 0; k--)
                        {
                            float a = FistRnd() * 6.2832f;
                            FsFlame(g + (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * (r * FistRnd(0.15f, 0.55f)), up * FistRnd(0.5f, 0.9f), 0.16f, 2f, FistRnd(0.2f, 0.5f));
                        }
                    break;
                case WarFamily.Storm:
                {
                    // A dome of lightning: ribs from its top to its rim that flicker.
                    Vector3 top = g + up * (r * 0.5f);
                    for (int k = HandFistRules.Count(slam ? 5 : 8, calm), n = k; k > 0; k--)
                    {
                        float a = turn + k * 6.2832f / n;
                        Vector3 dir = x * Mathf.Cos(a) + z * Mathf.Sin(a), knee = g + dir * (r * 0.62f) + up * (r * 0.36f);
                        if (NearCam(g + dir * (r * 0.75f)) < 1f) continue;
                        FsBolt(f, top, knee, 0.045f, 0.22f, 0.6f, 0.02f, 4);
                        FsBolt(f, knee, g + dir * (r * 0.88f), 0.045f, 0.22f, 0.6f, 0.02f, 4);
                    }
                    break;
                }
                case WarFamily.Void:
                    // Everybody is dragged to the fist: threads run inward over a black floor, stones hang and drop.
                    for (int k = HandFistRules.Count(12, calm), n = k; k > 0; k--)
                    {
                        float a = turn + k * 6.2832f / n;
                        FsInward(f, g + up * 0.25f, x * Mathf.Cos(a) + z * Mathf.Sin(a) + up * FistRnd(0f, 0.25f), r * 0.95f, r * 0.3f, 0.08f, wait + 0.02f, 0f);
                    }
                    FsDisc(f, g, normal, r * 0.55f, 0.55f, 0f);
                    for (int k = HandFistRules.Count(8, calm); k > 0; k--)
                    {
                        float a = FistRnd() * 6.2832f;
                        if (NearCam(g + (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * (r * 0.5f)) < 1f) continue;
                        FsFloat(f, g + (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * (r * FistRnd(0.2f, 0.7f)), FistRnd(0.7f, 2.2f) * scale, FistRnd(0.12f, 0.26f), 0.95f, wait + FistRnd(0f, 0.1f));
                    }
                    break;
                default:
                    // Splinters fly out low and straight.
                    for (int k = HandFistRules.Count(16, calm), n = k; k > 0; k--)
                    {
                        float a = turn + k * 6.2832f / n;
                        Vector3 dir = x * Mathf.Cos(a) + z * Mathf.Sin(a);
                        FsStreak(f, g + dir * (r * 0.3f) + up * 0.3f, (dir + up * FistRnd(0.05f, 0.4f)) * FistRnd(14f, 22f), 0.7f, 0.028f, 0.3f, 0.05f, 2f, 1f, HandFistRules.Edge(f), false);
                    }
                    break;
            }
            BattleFx.Trace(f, g, z, Mathf.Min(r * 0.6f, 4f));
            BattleFx.Glint(g + up * 0.8f, f, 2.4f, r * 1.4f, 0.2f);
        }

        /// <summary>How much of a standing thing may be shown at this place, so that nothing fills the camera (0, a half or 1).</summary>
        private static float NearCam(Vector3 p)
        {
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            if (cam == null) return 1f;
            Vector3 d = p - cam.position;
            d.y = 0f;
            return HandFistRules.NearCamera(d.magnitude);
        }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// Debug: shows one of the fist moves in front of the player (1 fists, 3 charged, 4 pound, 5 uppercut and then the
        /// slam, 6 dash; 11 the end of the chain, 13 only the gathering). False when the move is not a fist move.
        /// </summary>
        internal static bool DebugFists(int move, HandTone tone)
        {
            Transform body = Game.Player != null ? Game.Player.transform : Game.Cam != null ? Game.Cam.transform : null;
            if (body == null) return false;
            Vector3 ahead = body.forward;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.forward : ahead.normalized;
            Vector3 feet = Game.Player != null ? body.position : body.position + ahead * 4f - Vector3.up * 1.5f, fist = feet + Vector3.up * 1.3f + ahead * 0.45f;
            switch (move)
            {
                case 1: Punch(fist, ahead, 1.6f, (Time.frameCount & 1) == 0, tone, 0.5f); return true;
                case 11: Punch(fist, ahead, 1.8f, false, tone, 1f); return true;
                case 13: Gather(fist, tone, 1f); return true;
                case 3: Charged(fist, ahead, 7f, tone, 1f); return true;
                case 4: Pound(feet + ahead * 1f, tone.Crowd ? 8f : 5f, tone, 1f); return true;
                case 5:
                    Rise(feet + ahead * 1.6f, ahead, tone, 2.5f);
                    Slam(feet + ahead * 5f, tone.Crowd ? 6f : 4f, tone);
                    return true;
                case 6:
                    if (Game.Player == null) return false;
                    Dash(Game.Player, ahead, 0.2f, tone);
                    return true;
                default: return false;
            }
        }
    }
}
