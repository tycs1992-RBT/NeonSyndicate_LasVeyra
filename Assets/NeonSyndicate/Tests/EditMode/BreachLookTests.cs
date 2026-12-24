using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The shapes and numbers behind the look of a breach: outlines, budgets, the run of the waves, the pillar, the chest, the sounds.</summary>
    public class BreachLookTests
    {
        private static readonly WarFamily[] Families = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        [Test]
        public void EveryFamilyTearsTheWorldInItsOwnShape()
        {
            float c, w;
            // Glass: a clean diamond, straight sides, widest in the middle, never off centre.
            BreachShapes.Outline(WarFamily.Glass, 0.25f, out c, out w);
            float quarter = w;
            BreachShapes.Outline(WarFamily.Glass, 0.5f, out c, out w);
            Assert.AreEqual(quarter * 2f, w, 1e-4f);
            Assert.AreEqual(0f, c, 1e-6f);
            // Storm: a thin bolt whose middle jumps from side to side.
            float left = 0f, right = 0f, widest = 0f;
            // Void: square steps, so only a few different widths exist.
            HashSet<int> steps = new HashSet<int>();
            // Ember: a flame, its belly low.
            float belly = 0f, bellyAt = 0f;
            for (int i = 1; i < 200; i++)
            {
                float t = i / 200f;
                BreachShapes.Outline(WarFamily.Storm, t, out c, out w);
                left = Mathf.Min(left, c);
                right = Mathf.Max(right, c);
                widest = Mathf.Max(widest, w);
                BreachShapes.Outline(WarFamily.Void, t, out c, out w);
                steps.Add(Mathf.RoundToInt(w * 1000f));
                Assert.Greater(w, 0f, "the Void tear has blocks from foot to top");
                BreachShapes.Outline(WarFamily.Ember, t, out c, out w);
                if (w > belly) { belly = w; bellyAt = t; }
            }
            Assert.Less(left, -0.2f);
            Assert.Greater(right, 0.2f);
            Assert.Less(widest, 0.3f);
            Assert.LessOrEqual(steps.Count, 3);
            Assert.Less(bellyAt, 0.45f);
        }

        [Test]
        public void ATearIsShutAtItsFootAndItsTop()
        {
            foreach (WarFamily f in Families)
            {
                float c, w;
                BreachShapes.Outline(f, 0f, out c, out w);
                Assert.AreEqual(0f, w);
                BreachShapes.Outline(f, 1f, out c, out w);
                Assert.AreEqual(0f, w);
                BreachShapes.Outline(f, 1.2f, out c, out w);
                Assert.AreEqual(0f, w);
            }
        }

        [Test]
        public void AStandingTearStaysInsideItsBudgetAndEveryTierGrowsIt()
        {
            int motes = BreachShapes.Motes(1).Triangles;
            Assert.AreEqual((BreachShapes.PourShards + BreachShapes.BreathShards + BreachShapes.BurstShards) * 8, motes);
            foreach (WarFamily f in Families)
            {
                int last = 0;
                for (int tier = 1; tier <= 5; tier++)
                {
                    BreachMesh crystal = BreachShapes.Splinters(f, tier, 1), cracks = BreachShapes.Cracks(tier, 3);
                    Whole(crystal);
                    Whole(cracks);
                    Assert.LessOrEqual(2 + crystal.Triangles + cracks.Triangles + motes, 6000, f + " tier " + tier);
                    Assert.Greater(crystal.Triangles, last, "a higher tier has more crystal at its edge");
                    last = crystal.Triangles;
                    Assert.AreEqual(0, cracks.P.Count % 2, "crack corners come in pairs: the ground is laid under each pair");
                }
            }
            Assert.Greater(BreachShapes.TearHeight(5), BreachShapes.TearHeight(1));
            Assert.Greater(BreachShapes.TearWide(5), BreachShapes.TearWide(1));
            Assert.Greater(BreachShapes.CrackReach(5), BreachShapes.CrackReach(1));
            Assert.AreEqual(6f, BreachShapes.TearHeight(2), 0.01f);
            Assert.AreEqual(BreachShapes.TearHeight(1), BreachShapes.TearHeight(-3));
            Assert.AreEqual(BreachShapes.TearHeight(5), BreachShapes.TearHeight(99));
        }

        private static void Whole(BreachMesh m)
        {
            Assert.Greater(m.P.Count, 0);
            Assert.AreEqual(m.P.Count, m.C.Count);
            Assert.AreEqual(m.P.Count, m.A.Count);
            Assert.AreEqual(m.P.Count, m.B.Count);
            Assert.AreEqual(m.P.Count, m.D.Count);
            Assert.AreEqual(0, m.T.Count % 3);
            for (int i = 0; i < m.T.Count; i++) Assert.IsTrue(m.T[i] >= 0 && m.T[i] < m.P.Count);
            for (int i = 0; i < m.P.Count; i++) Assert.IsFalse(float.IsNaN(m.P[i].x + m.P[i].y + m.P[i].z));
        }

        [Test]
        public void CracksStayOnTheGroundAndWithinTheirReach()
        {
            for (int tier = 1; tier <= 5; tier++)
            {
                BreachMesh m = BreachShapes.Cracks(tier, 7);
                float reach = BreachShapes.CrackReach(tier);
                for (int i = 0; i < m.P.Count; i++)
                {
                    Assert.AreEqual(0f, m.P[i].y);
                    Assert.LessOrEqual(new Vector2(m.P[i].x, m.P[i].z).magnitude, reach * 1.6f);
                    Assert.IsTrue(m.A[i].x >= 0f && m.A[i].x <= 1f);
                }
            }
        }

        [Test]
        public void TheWavesOpenItLightItAndCrackTheGroundStepByStep()
        {
            Assert.Less(BreachShapes.Open(-1), BreachShapes.Open(0));
            Assert.Less(BreachShapes.Open(0), BreachShapes.Open(1));
            Assert.Greater(BreachShapes.BossOpen, BreachShapes.Open(3));
            for (int waves = 3; waves <= 6; waves++)
            {
                Assert.AreEqual(0f, BreachShapes.CrackShare(0, waves));
                Assert.AreEqual(1f, BreachShapes.CrackShare(waves, waves), 1e-5f);
                Assert.AreEqual(1f, BreachShapes.Light(waves, waves), 1e-5f);
                Assert.Less(BreachShapes.Light(0, waves), BreachShapes.Light(1, waves), "the quiet is darker than any wave");
                for (int w = 1; w < waves; w++)
                {
                    Assert.Greater(BreachShapes.CrackShare(w + 1, waves), BreachShapes.CrackShare(w, waves));
                    Assert.Greater(BreachShapes.Light(w + 1, waves), BreachShapes.Light(w, waves));
                    Assert.Greater(BreachShapes.Grown(w + 1, waves), BreachShapes.Grown(w, waves));
                    Assert.Greater(BreachShapes.ChordStep(w + 1), BreachShapes.ChordStep(w), "the chord climbs a step each wave");
                }
            }
            Assert.AreEqual(1f, BreachShapes.ChordStep(0), 1e-5f);
            Assert.AreEqual(2f, BreachShapes.ChordStep(7), 1e-4f, "after seven steps it is an octave up");
            Assert.LessOrEqual(BreachShapes.FoldSeconds, 2f);
            Assert.AreEqual(3, BreachShapes.DebugWaves(1));
            Assert.AreEqual(6, BreachShapes.DebugWaves(5));
        }

        [Test]
        public void ThePillarLeansLikeSmokeWithoutAKinkAndOpensIntoItsWound()
        {
            for (int tier = 1; tier <= 5; tier++)
            {
                Vector3[] p = BreachShapes.PillarPath(tier, 1);
                Assert.AreEqual(0f, p[0].x);
                Assert.AreEqual(0f, p[0].z);
                Assert.AreEqual(BreachShapes.PillarHeight(tier), p[p.Length - 1].y, 0.5f);
                float far = 0f, kink = 0f;
                for (int i = 1; i < p.Length; i++)
                {
                    Assert.Greater(p[i].y, p[i - 1].y, "it only ever climbs");
                    far = Mathf.Max(far, new Vector2(p[i].x, p[i].z).magnitude);
                    if (i > 1)
                    {
                        Vector3 a = p[i - 1] - p[i - 2], b = p[i] - p[i - 1];
                        kink = Mathf.Max(kink, Vector3.Angle(a, b));
                    }
                }
                Assert.Greater(far, 10f);
                Assert.Less(far, 90f);
                Assert.Less(kink, 12f, "from far a kink reads as a scribble in the sky");
                Assert.Greater(BreachShapes.PillarHalf(tier, 1f), BreachShapes.PillarHalf(tier, 0.5f) * 2f);
                Assert.GreaterOrEqual(BreachShapes.PillarHalf(tier, 0.5f), 4f, "broad enough to read from a kilometre away");
                BreachMesh m = BreachShapes.Pillar(tier, 1);
                Whole(m);
                Assert.Less(m.Triangles, 400);
            }
            Assert.Greater(BreachShapes.Pillar(5, 1).Triangles, BreachShapes.Pillar(1, 1).Triangles, "a higher tier throws more shards");
        }

        [Test]
        public void ThePillarIsGoneNearThePlayerAndWholeFromFar()
        {
            Assert.AreEqual(0f, BreachShapes.PillarNear(0f));
            Assert.AreEqual(0f, BreachShapes.PillarNear(BreachShapes.PillarNearFrom));
            Assert.AreEqual(0.5f, BreachShapes.PillarNear(60f), 1e-4f);
            Assert.AreEqual(1f, BreachShapes.PillarNear(BreachShapes.PillarNearTo));
            Assert.AreEqual(1f, BreachShapes.PillarNear(900f));
            float last = 0f;
            for (int i = 0; i <= 100; i++)
            {
                float k = BreachShapes.PillarNear(i);
                Assert.GreaterOrEqual(k, last);
                last = k;
            }
        }

        [Test]
        public void TheChestFitsItsPlaceAndABetterOneHasMoreBlades()
        {
            int last = 0;
            for (int rarity = 0; rarity <= 5; rarity++)
            {
                BreachMesh m = BreachShapes.Chest(rarity, 1);
                Whole(m);
                Vector3 min, max;
                m.Box(out min, out max);
                Assert.LessOrEqual(max.x - min.x, BreachShapes.ChestX + 0.1f);
                Assert.LessOrEqual(max.y - min.y, BreachShapes.ChestY + 0.1f);
                Assert.LessOrEqual(max.z - min.z, BreachShapes.ChestZ + 0.1f);
                Assert.Greater(max.x - min.x, BreachShapes.ChestX * 0.75f);
                Assert.Greater(m.Triangles, last);
                last = m.Triangles;
                // Only the blades of the lid carry a push: ten corners each, six blades and one more for each rarity.
                int pushed = 0;
                for (int i = 0; i < m.D.Count; i++) if (m.D[i].y > 0f) pushed++;
                Assert.AreEqual((6 + rarity) * 10, pushed);
            }
            Assert.AreEqual(BreachShapes.Chest(0, 1).Triangles, BreachShapes.Chest(-4, 1).Triangles);
        }

        [Test]
        public void TheMapMarkIsADiamondTornDownItsMiddle()
        {
            int solid = 0, torn = 0;
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float u = (x + 0.5f) / 16f - 1f, v = (y + 0.5f) / 16f - 1f;
                    float mark = BreachShapes.IconTorn(u, v), back = BreachShapes.IconBack(u, v);
                    Assert.LessOrEqual(mark, back + 1e-4f, "the mark never leaves its dark backing");
                    if (mark > 0.5f) solid++;
                    if (back > 0.5f && mark < 0.5f) torn++;
                }
            }
            Assert.Greater(solid, 150);
            Assert.Greater(torn, 80);
            Assert.AreEqual(0f, BreachShapes.IconTorn(0.15f * BreachShapes.Zig(0.3f), 0f), "the rip runs through the middle");
            Assert.AreEqual(0f, BreachShapes.IconBack(1f, 1f));
        }

        [Test]
        public void TheSoundsAreShortWholeAndTheDropHoldsItsBreath()
        {
            for (int i = 0; i < (int)BreachSounds.Clip.Count; i++)
            {
                float[] b = BreachSounds.Make((BreachSounds.Clip)i);
                Assert.Greater(b.Length, AudioSynth.Rate / 2);
                Assert.Less(b.Length, AudioSynth.Rate * 5);
                float peak = 0f;
                for (int k = 0; k < b.Length; k++)
                {
                    Assert.IsFalse(float.IsNaN(b[k]));
                    peak = Mathf.Max(peak, Mathf.Abs(b[k]));
                }
                Assert.Greater(peak, 0.5f);
                Assert.LessOrEqual(peak, 1f);
            }
            float[] drop = BreachSounds.Make(BreachSounds.Clip.Drop);
            float quiet = 0f, blow = 0f;
            for (int k = (int)(0.25f * AudioSynth.Rate); k < (int)((BreachSounds.DropSilence - 0.02f) * AudioSynth.Rate); k++) quiet = Mathf.Max(quiet, Mathf.Abs(drop[k]));
            for (int k = (int)(BreachSounds.DropSilence * AudioSynth.Rate); k < (int)((BreachSounds.DropSilence + 0.3f) * AudioSynth.Rate); k++) blow = Mathf.Max(blow, Mathf.Abs(drop[k]));
            Assert.Less(quiet, 0.03f, "nothing is heard in the breath before the blow");
            Assert.Greater(blow, 0.7f);
            Assert.AreEqual(BreachSounds.DropSilence, BreachLook.OpenDelay);
            Assert.Less(BreachSounds.Voice(WarFamily.Void), BreachSounds.Voice(WarFamily.Ember));
            Assert.Greater(BreachSounds.Voice(WarFamily.Glass), BreachSounds.Voice(WarFamily.Storm));
        }
    }
}
