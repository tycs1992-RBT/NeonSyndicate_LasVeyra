using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules behind what is seen and heard when a shot goes out and lands: markers, colours, marks, pools, sounds and small meshes.</summary>
    public class LookGunFxTests
    {
        private static readonly CrystalBehavior[] Crystals =
        {
            CrystalBehavior.Shardwake, CrystalBehavior.PrismThread, CrystalBehavior.GyreCrescent, CrystalBehavior.Sunderheart, CrystalBehavior.MirageChoir, CrystalBehavior.Mirrorwake
        };

        private static readonly Element[] Elements = { Element.Volt, Element.Ember, Element.Frost, Element.Void };

        private static HitFacts Facts(float health, float armor)
        {
            return new HitFacts { Health = health, Armor = armor };
        }

        [Test]
        public void EveryHitGetsTheRightMarker()
        {
            Assert.AreEqual(HitMarkKind.Hit, LookGunRules.MarkFor(Facts(20f, 0f)));
            HitFacts f = Facts(20f, 0f);
            f.Crit = true;
            Assert.AreEqual(HitMarkKind.Crit, LookGunRules.MarkFor(f));
            f.Weak = true;
            Assert.AreEqual(HitMarkKind.Weak, LookGunRules.MarkFor(f), "a weak point says more than a lucky roll");
            Assert.AreEqual(HitMarkKind.Armor, LookGunRules.MarkFor(Facts(4f, 16f)));
            f = Facts(0f, 18f);
            f.Weak = true;
            Assert.AreEqual(HitMarkKind.Armor, LookGunRules.MarkFor(f), "a helmet that took the hit is no weak point");
            f.Broke = true;
            Assert.AreEqual(HitMarkKind.Break, LookGunRules.MarkFor(f));
            Assert.AreEqual(HitMarkKind.Shield, LookGunRules.MarkFor(Facts(0f, 0f)), "a hit that did nothing says so");
            f = Facts(12f, 0f);
            f.Blocked = true;
            Assert.AreEqual(HitMarkKind.Shield, LookGunRules.MarkFor(f));
        }

        [Test]
        public void AKillBeatsEverythingAndABurstKillHasItsOwnMarker()
        {
            HitFacts f = Facts(30f, 0f);
            f.Killed = true;
            f.Broke = true;
            f.Weak = true;
            Assert.AreEqual(HitMarkKind.Kill, LookGunRules.MarkFor(f));
            f.Burst = true;
            Assert.AreEqual(HitMarkKind.BurstKill, LookGunRules.MarkFor(f));
        }

        [Test]
        public void ALesserMarkerNeverHidesAFreshKill()
        {
            Assert.IsFalse(LookGunRules.Replaces(HitMarkKind.Kill, 0.02f, HitMarkKind.Hit));
            Assert.IsFalse(LookGunRules.Replaces(HitMarkKind.Break, 0.05f, HitMarkKind.Armor));
            Assert.IsTrue(LookGunRules.Replaces(HitMarkKind.Hit, 0.02f, HitMarkKind.Kill));
            Assert.IsTrue(LookGunRules.Replaces(HitMarkKind.Hit, 0.02f, HitMarkKind.Hit), "every hit of a volley jumps again");
            Assert.IsTrue(LookGunRules.Replaces(HitMarkKind.Kill, LookGunRules.Life(HitMarkKind.Kill) * 0.8f, HitMarkKind.Hit), "an old marker makes room");
            Assert.IsFalse(LookGunRules.Replaces(HitMarkKind.None, 0f, HitMarkKind.None));
        }

        [Test]
        public void MarkersAreShortAndLookDifferent()
        {
            HashSet<string> colors = new HashSet<string>();
            for (int i = 1; i <= (int)HitMarkKind.BurstKill; i++)
            {
                HitMarkKind k = (HitMarkKind)i;
                Assert.Greater(LookGunRules.Life(k), 0.1f, k.ToString());
                Assert.Less(LookGunRules.Life(k), 0.6f, k.ToString());
                Color c = LookGunRules.MarkColor(k);
                Assert.IsTrue(colors.Add(c.r.ToString("0.00") + c.g.ToString("0.00") + c.b.ToString("0.00")), "two markers share a colour: " + k);
            }
            Assert.AreEqual(0f, LookGunRules.Life(HitMarkKind.None));
            Assert.AreEqual(1f, LookGunRules.MarkerAlpha(0f));
            Assert.AreEqual(0f, LookGunRules.MarkerAlpha(1f));
        }

        [Test]
        public void BurningAndShockTicksStayQuietUntilTheyKill()
        {
            Assert.IsTrue(LookGunRules.StatusTick(true, 2.6f, -1, false));
            Assert.IsFalse(LookGunRules.StatusTick(true, 2.6f, -1, true), "the killing tick shows");
            Assert.IsFalse(LookGunRules.StatusTick(true, 40f, -1, false), "a real power hit shows");
            Assert.IsFalse(LookGunRules.StatusTick(false, 2f, -1, false));
            Assert.IsFalse(LookGunRules.StatusTick(true, 2f, 12, false), "a weak gun is still a gun");
        }

        [Test]
        public void ShotsCarryTheElementOrTheCrystalsOwnColour()
        {
            foreach (CrystalBehavior b in Crystals)
            {
                Color own = LookGunRules.ShotColor(Element.None, b), pal = CrystalFocusModels.PaletteOf(b).Active;
                Assert.AreEqual(pal.r, own.r, 0.001f);
                Assert.AreEqual(1f, own.a);
                foreach (Element e in Elements) Assert.AreEqual(LookGunRules.ElementColor(e), LookGunRules.ShotColor(e, b));
            }
            for (int i = 0; i < Elements.Length; i++)
            {
                Color a = LookGunRules.ElementColor(Elements[i]);
                Assert.Greater(Mathf.Max(a.r, Mathf.Max(a.g, a.b)), 0.9f, "bright enough for a sunlit street");
                for (int k = i + 1; k < Elements.Length; k++)
                {
                    Color c = LookGunRules.ElementColor(Elements[k]);
                    Assert.Greater(Mathf.Abs(a.r - c.r) + Mathf.Abs(a.g - c.g) + Mathf.Abs(a.b - c.b), 0.4f, Elements[i] + " and " + Elements[k]);
                }
            }
        }

        [Test]
        public void HeavyShotsFlashBiggerAndEveryFlashIsAFewFrames()
        {
            foreach (CrystalBehavior b in Crystals)
            {
                Assert.Greater(LookGunRules.FlashSize(b, true), LookGunRules.FlashSize(b, false));
                if (b != CrystalBehavior.Sunderheart) Assert.Greater(LookGunRules.FlashSize(CrystalBehavior.Sunderheart, false), LookGunRules.FlashSize(b, false), b.ToString());
                Assert.Less(LookGunRules.FlashPower(b, true), 6f);
                Assert.Less(LookGunRules.FlashRange(b, true), 11f);
            }
            Assert.That(LookGunRules.StarLife * 60f, Is.InRange(2f, 3.01f), "two or three frames at 60 a second");
            Assert.AreEqual(1f, LookGunRules.FlashScale(0f));
            Assert.AreEqual(0f, LookGunRules.FlashScale(1f));
        }

        [Test]
        public void ChipsAreFewAndOffWithReducedEffects()
        {
            foreach (CrystalBehavior b in Crystals)
            {
                Assert.That(LookGunRules.ChipCount(b, false, false), Is.InRange(1, 2));
                Assert.AreEqual(LookGunRules.ChipCount(b, false, false) + 1, LookGunRules.ChipCount(b, true, false));
                Assert.AreEqual(0, LookGunRules.ChipCount(b, true, true));
            }
            Assert.AreEqual(40, LookGunRules.ChipPool);
            Assert.LessOrEqual(LookGunRules.ChunkPool + LookGunRules.StarPool + LookGunRules.RimPool, 40);
        }

        [Test]
        public void EverySurfaceGetsItsPicture()
        {
            Assert.AreEqual(GunMark.Stone, LookGunRules.MarkOf(ImpactSurface.Concrete, false, false, false));
            Assert.AreEqual(GunMark.Metal, LookGunRules.MarkOf(ImpactSurface.Metal, false, false, false));
            Assert.AreEqual(GunMark.Glass, LookGunRules.MarkOf(ImpactSurface.Glass, false, false, false));
            Assert.AreEqual(GunMark.Wood, LookGunRules.MarkOf(ImpactSurface.Wood, false, false, false));
            Assert.AreEqual(GunMark.Crystal, LookGunRules.MarkOf(ImpactSurface.Crystal, false, false, false));
            Assert.AreEqual(GunMark.Soil, LookGunRules.MarkOf(ImpactSurface.Dirt, false, false, false));
            Assert.AreEqual(GunMark.Sand, LookGunRules.MarkOf(ImpactSurface.Dirt, false, false, true));
            Assert.AreEqual(GunMark.Snow, LookGunRules.MarkOf(ImpactSurface.Dirt, false, true, false));
            Assert.AreEqual(GunMark.Snow, LookGunRules.MarkOf(ImpactSurface.Water, false, true, false), "the game reports snow as water");
            Assert.AreEqual(GunMark.Water, LookGunRules.MarkOf(ImpactSurface.Water, true, false, false));
            Assert.AreEqual(GunMark.None, LookGunRules.MarkOf(ImpactSurface.Flesh, false, false, false));
            Assert.AreEqual(GunMark.None, LookGunRules.MarkOf(ImpactSurface.Shadow, false, false, false));
        }

        [Test]
        public void MarkPicturesAreSolidInTheMiddleAndClearAtTheEdge()
        {
            for (int i = 1; i <= (int)GunMark.Scorch; i++)
            {
                GunMark m = (GunMark)i;
                float most = 0f;
                for (int k = 0; k < 64; k++)
                {
                    float s = (k + 0.5f) / 64f;
                    float edge = Mathf.Max(Mathf.Max(Tex.LookGunPixel(m, s, 0.004f).a, Tex.LookGunPixel(m, s, 0.996f).a), Mathf.Max(Tex.LookGunPixel(m, 0.004f, s).a, Tex.LookGunPixel(m, 0.996f, s).a));
                    Assert.Less(edge, 0.12f, m + " is cut off at the edge of its picture");
                    for (int n = 0; n < 64; n++) most = Mathf.Max(most, Tex.LookGunPixel(m, s, (n + 0.5f) / 64f).a);
                }
                Assert.Greater(most, 0.7f, m + " is hardly visible");
            }
        }

        [Test]
        public void MarksStayAboutTwentyFiveSecondsThenFade()
        {
            for (int i = 1; i <= (int)GunMark.Scorch; i++)
            {
                GunMark m = (GunMark)i;
                Assert.AreEqual(1f, LookGunRules.MarkAlpha(m, 0f), 0.001f, m.ToString());
                Assert.AreEqual(0f, LookGunRules.MarkAlpha(m, LookGunRules.LifeOf(m)), m.ToString());
                Assert.Greater(LookGunRules.MarkSize(m, 0f), 0.05f);
                Assert.GreaterOrEqual(LookGunRules.MarkSize(m, 1f), LookGunRules.MarkSize(m, 0f));
                Assert.Less(LookGunRules.MarkSize(m, 1f), 1.3f);
            }
            Assert.AreEqual(25f, LookGunRules.LifeOf(GunMark.Stone));
            Assert.AreEqual(1f, LookGunRules.MarkAlpha(GunMark.Stone, 20f), 0.001f);
            Assert.That(LookGunRules.MarkAlpha(GunMark.Stone, 23f), Is.InRange(0.4f, 0.6f));
            Assert.Less(LookGunRules.LifeOf(GunMark.Water), 2f);
        }

        [Test]
        public void NeighbouringMarksNeverShareAHeight()
        {
            for (int i = 0; i < LookGunRules.MarkPool; i++)
            {
                Assert.That(LookGunRules.MarkLift(i), Is.InRange(0.008f, 0.025f));
                Assert.Greater(Mathf.Abs(LookGunRules.MarkLift(i) - LookGunRules.MarkLift(i + 1)), 0.001f);
            }
        }

        [Test]
        public void MaterialNamesTellTheSurface()
        {
            Assert.AreEqual(ImpactSurface.Glass, LookGunRules.SurfaceByName("Window Warm"));
            Assert.AreEqual(ImpactSurface.Glass, LookGunRules.SurfaceByName("Look GLASS tower"));
            Assert.AreEqual(ImpactSurface.Wood, LookGunRules.SurfaceByName("Palm Trunk"));
            Assert.AreEqual(ImpactSurface.Metal, LookGunRules.SurfaceByName("Brass trim"));
            Assert.AreEqual(ImpactSurface.Crystal, LookGunRules.SurfaceByName("Quartz spire"));
            Assert.AreEqual(ImpactSurface.Concrete, LookGunRules.SurfaceByName("Sidewalk"));
            Assert.AreEqual(ImpactSurface.Concrete, LookGunRules.SurfaceByName(null));
        }

        [Test]
        public void PlatesCrackAtHalfStrengthAndFallIntoTwoOrThreePieces()
        {
            Assert.IsFalse(LookGunRules.Cracked(60f, 100f));
            Assert.IsTrue(LookGunRules.Cracked(50f, 100f));
            Assert.IsTrue(LookGunRules.Cracked(3f, 100f));
            Assert.IsFalse(LookGunRules.Cracked(0f, 100f), "a broken plate is gone, not cracked");
            Assert.IsFalse(LookGunRules.Cracked(5f, 0f));
            Assert.AreEqual(3, LookGunRules.ChunkCount(0.3f, false));
            Assert.AreEqual(2, LookGunRules.ChunkCount(0.08f, false));
            Assert.AreEqual(2, LookGunRules.ChunkCount(0.3f, true));
        }

        [Test]
        public void EveryMakerSoundsDifferent()
        {
            HashSet<LookGunSounds.Clip> layers = new HashSet<LookGunSounds.Clip>();
            foreach (LootMaker m in (LootMaker[])Enum.GetValues(typeof(LootMaker)))
            {
                if ((int)m > (int)LootMaker.Oddwire) continue;
                Assert.IsTrue(layers.Add(LookGunSounds.LayerOf(m)), m.ToString());
                Assert.That(LookGunRules.MakerPitch(m), Is.InRange(0.8f, 1.2f), m.ToString());
            }
            Assert.Less(LookGunRules.MakerPitch(LootMaker.Brassjaw), LookGunRules.MakerPitch(LootMaker.Cinderline));
            Assert.Greater(LookGunRules.TailVolume(CrystalBehavior.Sunderheart, true), LookGunRules.TailVolume(CrystalBehavior.Shardwake, false));
        }

        [Test]
        public void EverySoundIsShortCleanAndAudible()
        {
            for (int i = 0; i < (int)LookGunSounds.Clip.Count; i++)
            {
                LookGunSounds.Clip c = (LookGunSounds.Clip)i;
                float[] b = LookGunSounds.Make(c);
                float peak = 0f, sum = 0f;
                for (int k = 0; k < b.Length; k++)
                {
                    Assert.IsFalse(float.IsNaN(b[k]) || float.IsInfinity(b[k]), c.ToString());
                    peak = Mathf.Max(peak, Mathf.Abs(b[k]));
                    sum += Mathf.Abs(b[k]);
                }
                Assert.That(peak, Is.InRange(0.3f, 1f), c.ToString());
                Assert.Greater(sum / b.Length, 0.002f, c.ToString());
                Assert.AreEqual(0f, b[b.Length - 1], 0.001f, c + " must end in silence");
                Assert.Less((float)b.Length / AudioSynth.Rate, c == LookGunSounds.Clip.TailOut ? 2f : 1f, c.ToString());
                if (c <= LookGunSounds.Clip.MarkArmor) Assert.Less((float)b.Length / AudioSynth.Rate, 0.25f, c.ToString());
            }
        }

        [Test]
        public void TheMarkerSoundsFollowTheMarkers()
        {
            Assert.AreEqual((int)HitMarkKind.Hit - 1, (int)LookGunSounds.Clip.MarkHit);
            Assert.AreEqual((int)HitMarkKind.Weak - 1, (int)LookGunSounds.Clip.MarkWeak);
            Assert.AreEqual((int)HitMarkKind.Shield - 1, (int)LookGunSounds.Clip.MarkShield);
            Assert.AreEqual((int)HitMarkKind.BurstKill - 1, (int)LookGunSounds.Clip.MarkBurst);
        }

        [Test]
        public void SmallMeshesAreCheapAndFaceOutward()
        {
            List<MeshBuilder> solid = new List<MeshBuilder> { LookGunShapes.Chip() };
            for (int i = 0; i < LookGunShapes.ChunkKinds; i++) solid.Add(LookGunShapes.Chunk(i));
            foreach (MeshBuilder b in solid)
            {
                IReadOnlyList<int> t = b.Triangles(0);
                Assert.That(t.Count / 3, Is.InRange(8, 24));
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 p = b.Vertices[t[i]], q = b.Vertices[t[i + 1]], r = b.Vertices[t[i + 2]];
                    Assert.Greater(Vector3.Dot(Vector3.Cross(q - p, r - p), b.Normals[t[i]]), 0f, "wound against its normal");
                    Assert.LessOrEqual(p.magnitude, 0.75f);
                }
            }
            Assert.LessOrEqual(LookGunShapes.Star().Triangles(0).Count / 3, 12);
            Assert.LessOrEqual(LookGunShapes.Glow().Triangles(0).Count / 3, 12);
        }

        [Test]
        public void OnlyTheBodyTheOrbLandedOnCountsAsAWeakPointHit()
        {
            LookGunBlast.ResetStatics();
            DamageInfo blast = new DamageInfo { Amount = 50f, Type = DamageType.Explosion, Focus04N = CrystalBehavior.Sunderheart };
            Assert.IsFalse(LookGunBlast.Counts(blast), "a body that is only near the blast");
            Vector3 at = LookGunBlast.Begin(7, new Vector3(1f, 2f, 3f));
            Assert.AreEqual(new Vector3(1f, 2f, 3f), at, "without a remembered landing the blast's own middle counts");
            Assert.IsTrue(LookGunBlast.Counts(blast));
            DamageInfo grenade = new DamageInfo { Amount = 50f, Type = DamageType.Explosion };
            Assert.IsFalse(LookGunBlast.Counts(grenade), "another explosion in the same moment");
            LookGunBlast.End();
            Assert.IsFalse(LookGunBlast.Counts(blast));
        }
    }
}
