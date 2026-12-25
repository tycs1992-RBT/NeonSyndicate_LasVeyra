using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The fist moves in the four families: the punch of the chain, the charged fist, the dash punch and the uppercut. Each
    /// begins as a hand (an echo fist of crystal light, a flare at the knuckles) and then speaks its family: Ember rough
    /// coal with fire between and embers that fall again, Storm thin forks that jump on, Void pulls inward first and then
    /// pushes dark slabs out that hang, Glass straight thin blades and splinters. The ground moves (pound and slam) are in
    /// HandFx.Fists.Ground.cs. Looks and sounds only: who is hit is decided elsewhere.
    /// </summary>
    public static partial class HandFx
    {
        private static Vector3 _gatherAt;
        private static HandTone _gatherTone, _dashTone;
        private static float _gatherShare, _gatherSpin, _gatherEmit, _dashLeft, _dashEmit;
        private static int _gatherFrame = -100;
        private static bool _gatherFull;
        private static Transform _dashBody;
        private static Vector3 _dashAhead, _dashFrom;

        private static void ResetFistMoves()
        {
            _gatherFrame = -100; _gatherShare = 0f; _gatherSpin = 0f; _gatherEmit = 0f; _gatherFull = false;
            _dashBody = null; _dashLeft = 0f; _dashEmit = 0f;
        }

        private static Color RarityOf(HandTone tone) { return GearSystem.RarityColor((Rarity)Mathf.Clamp(tone.Rarity, 0, 5)); }

        private static Vector3 SideOf(Vector3 ahead)
        {
            Vector3 s = Vector3.Cross(Vector3.up, ahead);
            return s.sqrMagnitude < 1e-4f ? Vector3.right : s.normalized;
        }

        /// <summary>The flat way ahead, never zero.</summary>
        private static Vector3 FsAhead(Vector3 ahead)
        {
            ahead.y = 0f;
            return ahead.sqrMagnitude < 1e-6f ? Vector3.forward : ahead.normalized;
        }

        private static Quaternion FsFacing(Vector3 ahead, Vector3 up)
        {
            return ahead.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.LookRotation(ahead, up);
        }

        /// <summary>The floor under a point with a small lift, and its normal.</summary>
        private static Vector3 FistFloor(Vector3 p, out Vector3 normal)
        {
            Vector3 g = BattleFx.Ground(p, out normal);
            return g + normal * 0.04f;
        }

        // ------------------------------------------------------------------ 1 Crystal Fists

        static partial void DrawPunch(Vector3 fist, Vector3 ahead, float reach, bool left, HandTone tone, float power)
        {
            if (!FistReady()) return;
            ahead = ahead.sqrMagnitude < 1e-6f ? Vector3.forward : ahead.normalized;
            WarFamily f = tone.Family;
            float s = HandFistRules.PunchScale(power), fly = 0.07f;
            Vector3 front = fist + ahead * (reach * HandFistRules.PunchFly), tip = fist + ahead * reach, side = SideOf(ahead) * (left ? -1f : 1f);
            HandLight.Throw(HandShape.Fist, left, fist, front, FsFacing(ahead, Vector3.up), HandFistRules.PunchFist * HandFistRules.FistOf(f) * s, fly, tone);
            // His own fist carries the family while it flies.
            Vector3 back = (Vector3.up * 0.45f - ahead).normalized;
            if (f == WarFamily.Ember)
            {
                FsFlame(fist + ahead * 0.1f, back * (0.75f * s), 0.10f * s, 0.24f, 0f);
                FsFlame(front - ahead * 0.1f, back * (0.95f * s), 0.13f * s, 0.26f, 0.03f);
            }
            else if (f == WarFamily.Void)
                for (int k = HandFistRules.Count(5, BattleFx.Calm); k > 0; k--) FsInward(f, front, FistDir() * 0.7f - ahead, 1.5f * s, 0.7f * s, 0.045f * s, 0.12f, 0f);
            FsFlare(f, fist + ahead * 0.08f, 0.34f * s, 0.07f, 0f, HandFistRules.Edge(f));
            float burst = HandFistRules.BurstScale(power);
            PunchBurst(f, front, ahead, side, burst, fly, power >= 0.9f);
            // Real crystal breaks out where the fist lands, along the blow and away from the arm. Void folds in and grows none.
            if (f != WarFamily.Void) FistSoon(f, front - ahead * 0.12f, ahead * 1.3f + side * 0.9f, (f == WarFamily.Ember ? 0.28f : 0.4f) * burst, fly, power >= 0.9f ? 0.24f : 0.13f, power >= 0.9f, false);
            // The crack it leaves on the body: one hard slanted line with a twig, dark under the light.
            Vector3 slant = (side * 0.8f + Vector3.up * 0.6f).normalized;
            FsLine(f, tip - slant * (0.3f * s), tip + slant * (0.3f * s), 0.035f * s, 0.1f * s, 0.32f, fly + 0.01f, HandFistRules.Edge(f));
            FsLine(f, tip, tip + (side * 0.35f - Vector3.up).normalized * (0.22f * s), 0.02f * s, 0.06f * s, 0.28f, fly + 0.03f, HandFistRules.Light(f));
            if (HandFistRules.Rim(tone.Rarity)) FsFlare(f, front + Vector3.up * (0.05f * s), 0.24f * s, 0.12f, fly, RarityOf(tone));
            if (HandFistRules.ShardRing(tone.Rarity) && power >= 0.9f) RarityRing(tone, front, ahead, 0.3f * s, fly);
            HandSounds.Play(power >= 0.9f ? HandSound.Fist : HandSound.Knuckle, f, fist, power >= 0.9f ? 0.95f : 0.7f);
        }

        /// <summary>The family's burst at the front of a fist. Small and hard; big is the end of the chain or a dash.</summary>
        private static void PunchBurst(WarFamily f, Vector3 at, Vector3 ahead, Vector3 side, float s, float delay, bool big)
        {
            bool calm = BattleFx.Calm;
            Vector3 up = Vector3.up;
            switch (f)
            {
                case WarFamily.Ember:
                    for (int k = HandFistRules.Count(big ? 6 : 3, calm); k > 0; k--) FsChip(f, at, (ahead * 5f + up * FistRnd(1.5f, 4f) + FistDir() * 2f) * (0.7f + 0.3f * s), FistRnd(0.07f, 0.12f) * s, 0.55f, delay, true, 17f, 0.5f, float.NegativeInfinity);
                    for (int k = HandFistRules.Count(big ? 5 : 3, calm); k > 0; k--) FsStreak(f, at, ahead * FistRnd(2f, 5f) + up * FistRnd(2.5f, 5f) + FistDir() * 1.5f, 0.34f * s, 0.035f * s, 0.6f, delay, 12f, 0.8f, HandFistRules.Edge(f), false);
                    // Fire bursts out of the blow to three sides, the coal flies in it.
                    FsFlame(at - up * (0.1f * s), (up * 0.9f + ahead * 0.6f) * (0.75f * s), 0.15f * s, 0.30f, delay);
                    for (int k = -1; k <= 1; k += 2) FsFlame(at, (side * (0.8f * k) + ahead * 0.7f + up * 0.35f) * (0.5f * s), 0.10f * s, 0.24f, delay + 0.02f);
                    break;
                case WarFamily.Storm:
                    for (int k = HandFistRules.Count(big ? 4 : 3, calm); k > 0; k--)
                        FsBolt(f, at, at + (ahead + side * FistRnd(-0.8f, 0.8f) + up * FistRnd(-0.5f, 0.7f)).normalized * (0.8f * s), 0.026f * s, 0.09f * s, 0.13f, delay, 4);
                    // The spark that jumps on, to the side of the hand that struck.
                    FsBolt(f, at, at + (side + ahead * 0.8f + up * 0.1f).normalized * (1.3f * s), 0.016f * s, 0.14f * s, 0.14f, delay + 0.03f, 6);
                    break;
                case WarFamily.Void:
                    // Space folds in while the fist flies, then pushes out slabs that hang.
                    for (int k = HandFistRules.Count(big ? 6 : 4, calm); k > 0; k--) FsInward(f, at, FistDir() - ahead * 0.5f, 0.75f * s, 0.4f * s, 0.05f * s, delay + 0.03f, 0f);
                    FsDisc(f, at, -ahead, 0.3f * s, 0.26f, delay);
                    for (int k = HandFistRules.Count(big ? 5 : 3, calm); k > 0; k--) FsChip(f, at, (ahead * 1.6f + FistDir()).normalized * FistRnd(3f, 6f), FistRnd(0.08f, 0.13f) * s, 0.55f, delay + 0.05f, true, 0f, 7f, float.NegativeInfinity);
                    break;
                default:
                    for (int k = HandFistRules.Count(big ? 7 : 5, calm), n = k; k > 0; k--)
                    {
                        float a = k * 6.2832f / n + FistRnd(-0.3f, 0.3f);
                        Vector3 d = (ahead + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * 0.75f).normalized;
                        FsLine(f, at, at + d * (FistRnd(0.6f, 0.9f) * s), 0.03f * s, 0.085f * s, 0.22f, delay, HandFistRules.Edge(f));
                        if ((k & 1) == 0) FsChip(f, at + d * (0.3f * s), d * FistRnd(7f, 11f), FistRnd(0.09f, 0.14f) * s, 0.36f, delay + 0.04f, true, 4f, 2f, float.NegativeInfinity);
                    }
                    break;
            }
        }

        /// <summary>Legendary and Mythic: one extra ring of small sparks in the rarity colour around the axis of the blow.</summary>
        private static void RarityRing(HandTone tone, Vector3 at, Vector3 axis, float radius, float delay)
        {
            Vector3 u = SideOf(axis), w = Vector3.Cross(axis, u);
            Color c = RarityOf(tone);
            for (int k = HandFistRules.Count(10, BattleFx.Calm), n = k; k > 0; k--)
            {
                float a = k * 6.2832f / n;
                Vector3 d = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                FsStreak(tone.Family, at + d * radius, d * 5f + axis * 2f, 0.16f, 0.022f, 0.3f, delay, 6f, 2f, c, false);
            }
        }

        // ------------------------------------------------------------------ 3 Charged Fist

        static partial void DrawGather(Vector3 fist, HandTone tone, float share)
        {
            if (!FistReady()) return;
            if (Time.frameCount - _gatherFrame > 2)
            {
                _gatherFull = false;
                _gatherEmit = 0f;
                HandSounds.Play(HandSound.Gather, tone.Family, fist, 0.7f);
            }
            _gatherFrame = Time.frameCount;
            _gatherAt = fist;
            _gatherTone = tone;
            _gatherShare = Mathf.Clamp01(share);
            _fistAwake = true;
        }

        static partial void DrawCharged(Vector3 fist, Vector3 ahead, float reach, HandTone tone, float charge)
        {
            if (!FistReady()) return;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude < 1e-6f ? Vector3.forward : ahead.normalized;
            WarFamily f = tone.Family;
            bool calm = BattleFx.Calm;
            float wide = HandFistRules.Wide(tone.Crowd), strong = Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(charge));
            Vector3 side = SideOf(ahead), normal;
            // The fist is still behind him when he lets go: the ground breaks open a step in front of him, not at his knees.
            Vector3 g = FistFloor(fist + ahead * 1.2f, out normal);
            _gatherFrame = -100;
            HandLight.Throw(HandShape.Fist, false, fist + ahead * 0.3f, fist + ahead * 2.4f, FsFacing(ahead, Vector3.up), HandFistRules.ChargedFist * strong, 0.16f, tone);
            FsFlare(f, fist + ahead * 0.2f, 1.1f * strong, 0.09f, 0f, HandFistRules.Edge(f));
            if (HandFistRules.Rim(tone.Rarity)) FsFlare(f, fist + ahead * 0.25f, 1.5f * strong, 0.16f, 0.02f, RarityOf(tone));
            if (HandFistRules.ShardRing(tone.Rarity)) RarityRing(tone, fist + ahead * 1.2f, ahead, 0.8f, 0.08f);
            switch (f)
            {
                case WarFamily.Ember:
                    // The wave erupts: a glowing seam and three ember spires in a row.
                    FsCrack(f, g, ahead * reach, normal, 0.16f * wide, 1.3f, 0.05f);
                    for (int k = 1; k <= 3; k++)
                    {
                        // Coal is thrown up on both sides of the lane, so that the one who is hit stays in sight; fire runs between.
                        FsFlame(g + ahead * (reach * (k - 0.4f) / 3.1f), Vector3.up * (0.7f + 0.15f * k), 0.2f * wide, 0.45f, 0.03f + 0.08f * k);
                        for (int e = -1; e <= 1; e += 2)
                        {
                            Vector3 n2, at = FistFloor(g + ahead * (reach * k / 3.1f) + side * (e * (0.75f + 0.15f * k) * wide), out n2);
                            FistSoon(f, at, ahead * 0.06f + side * (0.16f * e), (0.9f + 0.2f * k) * strong * Mathf.Sqrt(wide), 0.05f + 0.08f * k, 0.5f, ((k + e) & 2) == 0, e > 0);
                        }
                    }
                    break;
                case WarFamily.Storm:
                    // Ground lightning: three jagged runs that flicker, with forks that leap up.
                    for (int k = -1; k <= 1; k++) FsCrack(f, g + side * (0.25f * k), (ahead + side * (0.16f * k * wide)).normalized * reach, normal, 0.07f, 0.42f, 0.04f + 0.02f * Mathf.Abs(k));
                    for (int k = HandFistRules.Count(5, calm), n = k; k > 0; k--)
                    {
                        Vector3 at = g + ahead * (reach * k / n) + side * FistRnd(-0.5f, 0.5f) * wide;
                        FsBolt(f, at, at + Vector3.up * FistRnd(1.1f, 1.9f) + side * FistRnd(-0.5f, 0.5f), 0.035f, 0.2f, 0.2f, 0.05f + 0.035f * k, 5);
                    }
                    break;
                case WarFamily.Void:
                {
                    // Inward first, then the fist pushes: a dark ring flies down the lane and stones hang where it passed.
                    Vector3 heart = fist + ahead * 0.4f;
                    for (int k = HandFistRules.Count(8, calm); k > 0; k--) FsInward(f, heart, FistDir() + ahead * 0.4f, 1.4f, 0.6f, 0.06f, 0.12f, 0f);
                    FsWave(f, heart + ahead * 0.3f, side, Vector3.up, ahead * (reach / 0.3f), 0.5f, 1.5f * wide, 0.2f, 0.3f, 0.1f);
                    FsWave(f, heart, side, Vector3.up, ahead * (reach / 0.42f), 0.3f, 1.0f * wide, 0.12f, 0.36f, 0.14f);
                    FsCrack(f, g, ahead * reach, normal, 0.14f * wide, 0.9f, 0.1f);
                    for (int k = HandFistRules.Count(6, calm), n = k; k > 0; k--)
                        FsFloat(f, g + ahead * (reach * (k - 0.5f) / n) + side * FistRnd(-0.9f, 0.9f) * wide, FistRnd(0.5f, 1.5f), FistRnd(0.1f, 0.2f), 0.95f, 0.12f + 0.03f * k);
                    break;
                }
                default:
                    // A crack runs over the ground and needles stand up in it.
                    FsCrack(f, g, ahead * reach, normal, 0.09f, 1.1f, 0.04f);
                    for (int k = HandFistRules.Count(tone.Crowd ? 11 : 7, calm), n = k; k > 0; k--)
                    {
                        float e = (k & 1) == 0 ? 1f : -1f;
                        Vector3 n2, at = FistFloor(g + ahead * (reach * (k - 0.3f) / n) + side * (e * FistRnd(0.55f, 0.95f) * wide), out n2);
                        FistSoon(f, at, ahead * 0.12f + side * (0.24f * e), FistRnd(0.8f, 1.35f) * strong, 0.04f + 0.24f * k / n, 0.45f, false, false);
                    }
                    break;
            }
            BattleFx.Trace(f, g + ahead * (reach * 0.5f), ahead, reach * 0.45f);
            // The lamp of the blow stands at the one who is hit: next to the fist it painted his whole coat.
            BattleFx.Glint(fist + ahead * 3.2f + Vector3.up * 0.3f, f, 1.6f, 4f, 0.16f);
            HandSounds.Play(HandSound.Shock, f, fist, 1f);
            BattleSounds.FamilyPlay(FamilySound.Heavy, f, fist, 0.8f);
        }

        // ------------------------------------------------------------------ 5 Uppercut

        static partial void DrawRise(Vector3 ground, Vector3 ahead, HandTone tone, float height)
        {
            if (!FistReady()) return;
            WarFamily f = tone.Family;
            bool calm = BattleFx.Calm;
            Vector3 normal, up = Vector3.up, g = FistFloor(ground, out normal), side = SideOf(ahead.sqrMagnitude < 1e-6f ? Vector3.forward : ahead);
            FsFlare(f, g + up * 0.9f, 0.7f, 0.08f, 0f, HandFistRules.Edge(f));
            if (HandFistRules.Rim(tone.Rarity)) FsFlare(f, g + up * (height * 0.7f), 0.8f, 0.16f, 0.06f, RarityOf(tone));
            // The fist that lifts: it goes up through the middle and breaks at the top.
            HandLight.Throw(HandShape.Fist, false, g + up * 0.7f, g + up * (height * 0.95f), FsFacing(up, -FsAhead(ahead)), 1.0f * HandFistRules.Wide(tone.Crowd), 0.16f, tone);
            switch (f)
            {
                case WarFamily.Ember:
                    // A pillar of flame: four tongues from a mouth of coal.
                    for (int k = 0; k < HandFistRules.Count(4, calm); k++) FsFlame(g + (side * Mathf.Cos(k * 1.57f) + Vector3.Cross(side, up) * Mathf.Sin(k * 1.57f)) * 0.22f, up * (height + 0.3f + 0.25f * k), 0.24f, 0.5f, 0.02f * k);
                    FistSoon(f, g, Vector3.zero, 0.9f, 0f, 0.35f, true, false);
                    for (int k = HandFistRules.Count(6, calm); k > 0; k--) FsStreak(f, g + up * FistRnd(0.3f, height), up * FistRnd(4f, 8f) + FistDir() * 2.5f, 0.24f, 0.035f, 0.9f, 0.05f, 12f, 0.5f, HandFistRules.Edge(f), false);
                    break;
                case WarFamily.Storm:
                    // A bolt out of the ground.
                    for (int k = 0; k < 3; k++) FsBolt(f, g + side * (0.2f * (k - 1)), g + up * (height + 0.9f) + side * (0.35f * (k - 1)), k == 1 ? 0.075f : 0.03f, 0.32f, 0.3f, 0.015f * k, 7);
                    for (int k = HandFistRules.Count(3, calm); k > 0; k--)
                    {
                        Vector3 at = g + up * (height * k / 3f);
                        FsBolt(f, at, at + (FistDir() + up * 0.3f).normalized * 1.1f, 0.022f, 0.15f, 0.16f, 0.05f * k, 4);
                    }
                    FsWave(f, g, side, Vector3.Cross(side, up), Vector3.zero, 0.2f, 1.3f, 0.12f, 0.22f, 0f);
                    break;
                case WarFamily.Void:
                    // Gravity lets go: a black floor, stones that rise and hang, slow dark threads upward.
                    FsDisc(f, g, up, 1.15f, 0.75f, 0f);
                    // Pillars of night with a violet heart, standing round them: what lifts them can be seen.
                    for (int k = HandFistRules.Count(6, calm), n = k; k > 0; k--)
                    {
                        float an = k * 6.2832f / n + 0.4f;
                        Vector3 at = g + (side * Mathf.Cos(an) + Vector3.Cross(side, up) * Mathf.Sin(an)) * 0.72f;
                        FsNight(at, up * (height * (0.8f + 0.5f * ((k * 5) % n) / n)), 0.26f, 0.55f, 0.02f * k);
                    }
                    for (int k = HandFistRules.Count(7, calm), n = k; k > 0; k--) FsFloat(f, g + (side * FistRnd(-1f, 1f) + Vector3.Cross(side, up) * FistRnd(-1f, 1f)) * 0.9f, height * (0.25f + 0.75f * k / n), FistRnd(0.09f, 0.2f), 0.85f, 0.02f * k);
                    for (int k = HandFistRules.Count(5, calm); k > 0; k--) FsStreak(f, g + FistDir() * 0.6f + up * 0.6f, up * FistRnd(2.5f, 4.5f), 0.7f, 0.05f, 0.7f, 0.03f * k, 0f, 1.2f, HandFistRules.Body(f), true);
                    break;
                default:
                    // A spire of glass lifts them, two blades beside it, thin rays straight up.
                    FistSoon(f, g, ahead * 0.06f, height * 0.68f, 0f, 0.35f, false, false);
                    FistSoon(f, g + side * 0.5f, side * 0.5f, height * 0.38f, 0.03f, 0.3f, false, false);
                    FistSoon(f, g - side * 0.5f, -side * 0.5f, height * 0.34f, 0.05f, 0.3f, false, false);
                    for (int k = HandFistRules.Count(5, calm); k > 0; k--)
                    {
                        Vector3 at = g + (side * FistRnd(-0.6f, 0.6f) + Vector3.Cross(side, up) * FistRnd(-0.6f, 0.6f));
                        FsLine(f, at, at + up * FistRnd(height * 0.6f, height * 1.2f), 0.022f, 0.05f, 0.3f, 0.02f * k, HandFistRules.Edge(f));
                    }
                    FsWave(f, g, side, Vector3.Cross(side, up), Vector3.zero, 0.2f, 1.1f, 0.1f, 0.25f, 0f);
                    break;
            }
            HandSounds.Play(HandSound.Rise, f, g, 0.9f);
        }

        // ------------------------------------------------------------------ 6 Dash Punch

        static partial void DrawDash(PlayerController p, Vector3 ahead, float seconds, HandTone tone)
        {
            if (p == null || !FistReady()) return;
            ahead = ahead.sqrMagnitude < 1e-6f ? p.transform.forward : ahead.normalized;
            _dashBody = p.transform;
            _dashAhead = ahead;
            _dashLeft = Mathf.Max(0.05f, seconds);
            _dashTone = tone;
            _dashEmit = 0f;
            _dashFrom = _dashBody.position + Vector3.up * 1.2f;
            _fistAwake = true;
            Vector3 fist = _dashFrom + ahead * 0.55f;
            HandLight.Throw(HandShape.Fist, false, fist, fist + ahead * 5f, FsFacing(ahead, Vector3.up), 0.75f, _dashLeft, tone);
            FsFlare(tone.Family, fist, 0.8f, 0.08f, 0f, HandFistRules.Edge(tone.Family));
            if (tone.Family == WarFamily.Void) for (int k = HandFistRules.Count(8, BattleFx.Calm); k > 0; k--) FsInward(tone.Family, fist + ahead * 1.5f, FistDir() + ahead, 2.2f, 0.9f, 0.05f, 0.14f, 0f);
            HandSounds.Play(HandSound.Dash, tone.Family, fist, 0.9f);
        }

        /// <summary>The moves that are led every frame: the fist that gathers and the dash. True while one of them lives.</summary>
        private static bool StepFistMoves(float dt)
        {
            bool live = false;
            if (Time.frameCount - _gatherFrame <= 1)
            {
                live = true;
                StepGather(dt);
            }
            if (_dashLeft > 0f && _dashBody != null)
            {
                live = true;
                StepDash(dt);
            }
            return live;
        }

        private static void StepGather(float dt)
        {
            WarFamily f = _gatherTone.Family;
            _hard = f == WarFamily.Glass;
            float share = _gatherShare;
            Color light = HandFistRules.Light(f), edge = HandFistRules.Edge(f), body = HandFistRules.Body(f);
            _gatherSpin += dt * (1.5f + 5f * share);
            // Chips fly INTO the fist, faster the fuller it is.
            _gatherEmit += dt * (10f + 22f * share) * (BattleFx.Calm ? 0.5f : 1f);
            while (_gatherEmit >= 1f)
            {
                _gatherEmit -= 1f;
                FsInward(f, _gatherAt, FistDir(), FistRnd(0.5f, 0.9f), f == WarFamily.Storm ? 0.45f : 0.2f, f == WarFamily.Ember ? 0.06f : f == WarFamily.Void ? 0.05f : 0.022f, 0.16f, 0f);
            }
            // The crystal that grows round the real fist: a crown of shards that closes in.
            int n = 3 + (int)(share * 5f);
            float far = Mathf.Lerp(0.44f, 0.27f, share), near = Mathf.Lerp(0.30f, 0.09f, share);
            float half = f == WarFamily.Ember ? 0.075f : f == WarFamily.Storm ? 0.02f : f == WarFamily.Void ? 0.06f : 0.03f;
            for (int k = 0; k < n; k++)
            {
                float a = _gatherSpin * (f == WarFamily.Void ? -1f : 1f) + k * 6.2832f / n;
                Vector3 d = _fistCamRight * Mathf.Cos(a) + _fistCamUp * Mathf.Sin(a), s = (_fistCamUp * Mathf.Cos(a) - _fistCamRight * Mathf.Sin(a)) * half;
                Vector3 root = _gatherAt + d * far, tip = _gatherAt + d * near;
                if (f == WarFamily.Storm) FsJagNow(root + d * 0.2f, tip, 0.02f, 0.05f, k * 17 + (int)(Time.time / Reseed), edge);
                else
                {
                    FistTri(true, root - s, root + s, tip, FsFade(body, 0.95f), FsFade(body, 0.95f), FsFade(body, 0.8f));
                    FistLine(false, root + s, tip, 0.012f, 0.02f, FsFade(light, 0.6f), FsFade(edge, 0.6f + 0.4f * share));
                }
            }
            if (share >= 1f && !_gatherFull)
            {
                _gatherFull = true;
                // Small and short: the hand flies on at once, and a big star stayed behind at his hip.
                FsFlare(f, _gatherAt, 0.45f, 0.07f, 0f, edge);
                if (HandFistRules.Rim(_gatherTone.Rarity)) FsFlare(f, _gatherAt, 0.4f, 0.07f, 0f, RarityOf(_gatherTone));
                BattleSounds.Play(BattleSounds.Clip.Loaded, f, _gatherAt, 0.7f, 1.2f);
            }
        }

        private static void FsJagNow(Vector3 a, Vector3 b, float width, float wild, int seed, Color c) { FistJag(a, b, width, wild, seed, 3, c, c); }

        private static void StepDash(float dt)
        {
            WarFamily f = _dashTone.Family;
            _hard = f == WarFamily.Glass;
            bool calm = BattleFx.Calm;
            Vector3 ahead = _dashAhead, up = Vector3.up, side = SideOf(ahead), body = _dashBody.position + up * 1.2f, fist = body + ahead * 0.55f;
            Color light = HandFistRules.Light(f), edge = HandFistRules.Edge(f), dark = HandFistRules.Body(f);
            _dashLeft -= dt;
            _dashEmit += dt * (calm ? 30f : 60f);
            int emit = (int)_dashEmit;
            _dashEmit -= emit;
            switch (f)
            {
                case WarFamily.Ember:
                    // A comet: three tongues swept back from the fist, coal and embers shed behind.
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 tail = fist - ahead * (1.6f - 0.4f * Mathf.Abs(k)) + (side * k + up * (0.3f * Mathf.Abs(k))) * 0.3f, s = (k == 0 ? up : side) * 0.16f;
                        Vector3 nose = fist + ahead * 0.35f + s * (0.6f * k);
                        FistBlade(true, nose, (tail - nose) * 1.15f, 0.62f, FsFade(dark, 0.7f), FsFade(dark, 0.4f));
                        FistBlade(false, nose, tail - nose, k == 0 ? 0.5f : 0.36f, FsFade(edge, 1f), FsFade(light, 1f));
                    }
                    for (int k = 0; k < emit; k++)
                    {
                        if ((k & 1) == 0) FsChip(f, body + FistDir() * 0.3f, -ahead * 2f + FistDir() * 2f, FistRnd(0.05f, 0.1f), 0.7f, 0f, true, 14f, 0.5f, _dashBody.position.y + 0.02f);
                        else FsStreak(f, body + FistDir() * 0.25f, up * FistRnd(1f, 3f) - ahead * 1.5f + FistDir(), 0.2f, 0.03f, 0.6f, 0f, 9f, 0.8f, edge, false);
                    }
                    break;
                case WarFamily.Storm:
                    // A blink: one bolt from where he stood to the fist, and afterimages of arcs in the shape of a man.
                    FistJag(_dashFrom, fist, 0.1f, 0.22f, (int)(Time.time / Reseed) * 37, 7, FsFade(light, 0.55f), FsFade(light, 0.5f));
                    FistJag(_dashFrom, fist, 0.035f, 0.22f, (int)(Time.time / Reseed) * 37, 7, edge, edge);
                    if (emit > 0 && FistRnd() < 0.3f)
                    {
                        Vector3 feet = _dashBody.position;
                        FsBolt(f, feet + side * 0.18f, feet + up * 1.75f, 0.022f, 0.16f, 0.3f, 0f, 6);
                        FsBolt(f, feet - side * 0.18f, feet + up * 1.45f + ahead * 0.5f, 0.022f, 0.16f, 0.3f, 0f, 6);
                    }
                    break;
                case WarFamily.Void:
                    // He pulls the world past him: dark threads with violet rims rush backward through a tube around him.
                    for (int k = 0; k < emit; k++)
                    {
                        float a = FistRnd() * 6.2832f;
                        Vector3 at = body + ahead * FistRnd(2f, 3.5f) + (side * Mathf.Cos(a) + up * Mathf.Sin(a) * 0.7f) * FistRnd(0.6f, 1.2f);
                        FsStreak(f, at, -ahead * FistRnd(18f, 26f), 1.4f, 0.06f, 0.22f, 0f, 0f, 0f, dark, true);
                        if ((k & 1) == 0) FsStreak(f, at + up * 0.03f, -ahead * 22f, 1.0f, 0.016f, 0.2f, 0f, 0f, 0f, light, false);
                    }
                    break;
                default:
                    // A ram of three panes in front of the fist, straight thin lines behind.
                    for (int k = 0; k < 3; k++)
                    {
                        float size = 0.55f - 0.13f * k;
                        Vector3 c = fist + ahead * (0.35f + 0.32f * k), u = side * size, w = up * (size * 1.15f);
                        Vector3 c0 = c - u - w, c1 = c + u - w * 0.7f, c2 = c + u * 0.8f + w, c3 = c - u * 0.9f + w * 0.8f;
                        FistQuad(true, c0, c1, c2, c3, FsFade(dark, 0.4f), FsFade(dark, 0.1f), FsFade(dark, 0.35f), FsFade(dark, 0.12f));
                        FistQuad(false, c0, c1, c2, c3, FsFade(light, 0.28f), FsFade(light, 0.05f), FsFade(light, 0.4f), FsFade(light, 0.08f));
                        FistLine(false, c0, c1, 0.022f, 0.022f, edge, edge); FistLine(false, c1, c2, 0.022f, 0.022f, edge, edge);
                        FistLine(false, c2, c3, 0.022f, 0.022f, edge, edge); FistLine(false, c3, c0, 0.022f, 0.022f, edge, edge);
                    }
                    for (int k = 0; k < emit; k += 2) FsLine(f, body + (side * FistRnd(-0.5f, 0.5f) + up * FistRnd(-0.6f, 0.5f)), body - ahead * FistRnd(0.9f, 1.6f) + (side * FistRnd(-0.5f, 0.5f) + up * FistRnd(-0.6f, 0.5f)), 0.018f, 0f, 0.16f, 0f, edge);
                    break;
            }
            if (_dashLeft > 0f) return;
            // He arrives: the family's burst at the fist, twice the size of a light hit.
            PunchBurst(f, fist + ahead * 0.5f, ahead, side, 2f, 0f, true);
            FsFlare(f, fist + ahead * 0.4f, 1f, 0.09f, 0f, edge);
            if (HandFistRules.Rim(_dashTone.Rarity)) FsFlare(f, fist + ahead * 0.45f, 1.3f, 0.16f, 0.02f, RarityOf(_dashTone));
            if (f == WarFamily.Glass)
                for (int k = HandFistRules.Count(9, calm); k > 0; k--) FsChip(f, fist + ahead * 0.8f, (ahead * 1.5f + FistDir()).normalized * FistRnd(6f, 12f), FistRnd(0.08f, 0.16f), 0.45f, 0f, true, 6f, 1.5f, _dashBody.position.y + 0.02f);
            _dashBody = null;
        }
    }
}
