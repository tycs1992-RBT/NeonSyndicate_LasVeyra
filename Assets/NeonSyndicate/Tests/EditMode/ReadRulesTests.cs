using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Enemies that learn: what counts as the same move, when the plate stands, when a move is refused and when it breaks them open.</summary>
    public sealed class ReadRulesTests
    {
        private const int Fists = (int)HandMove.Fists, Palm = (int)HandMove.Palm, Clap = (int)HandMove.Clap;
        private static readonly float Story = ReadRules.Holds(0);

        /// <summary>One blow on somebody with the plate that stands before it, as CrewBattle.Learn does it. The plate grows afterwards.</summary>
        private static ReadVerdict Blow(ReadMemory m, int move, int serial, float now, ref int plate)
        {
            m.Note(move, serial, now);
            ReadVerdict v = m.On(plate, move, true, now, Story);
            if (v == ReadVerdict.Refused) m.WasRefused(now);
            plate = v == ReadVerdict.Breaks ? ReadRules.Other : m.Knows(now);
            return v;
        }

        [Test]
        public void TheSecondSameMoveIsKnownTheThirdIsRefused()
        {
            ReadMemory m = new ReadMemory();
            int plate = ReadRules.Other;
            Assert.AreEqual(ReadVerdict.Lands, Blow(m, Palm, 1, 0f, ref plate));
            Assert.AreEqual(ReadRules.Other, plate);
            Assert.AreEqual(ReadVerdict.Lands, Blow(m, Palm, 2, 1f, ref plate));
            Assert.AreEqual(Palm, plate);
            Assert.AreEqual(ReadVerdict.Refused, Blow(m, Palm, 3, 2f, ref plate));
        }

        [Test]
        public void AfterARefusedMoveTheNextOneAlwaysLands()
        {
            ReadMemory m = new ReadMemory();
            int plate = ReadRules.Other, refused = 0;
            bool last = false;
            for (int i = 1; i <= 12; i++)
            {
                bool now = Blow(m, Palm, i, i, ref plate) == ReadVerdict.Refused;
                Assert.IsFalse(now && last, "two refused in a row at " + i);
                last = now;
                if (now) refused++;
            }
            Assert.AreEqual(5, refused);
        }

        [Test]
        public void ThePlateIsDullExactlyWhileTheNextOneWouldLand()
        {
            ReadMemory m = new ReadMemory();
            int plate = ReadRules.Other;
            Blow(m, Palm, 1, 0f, ref plate);
            Assert.IsFalse(m.Ready(0f), "nobody knows it yet");
            for (int i = 2; i <= 9; i++)
            {
                bool bright = m.Ready(i - 0.5f);
                ReadVerdict v = Blow(m, Palm, i, i, ref plate);
                if (i > 2) Assert.AreEqual(bright, v == ReadVerdict.Refused, "blow " + i);
            }
        }

        [Test]
        public void AWholePunchChainCountsOnce()
        {
            ReadMemory m = new ReadMemory();
            for (int punch = 0; punch < 5; punch++) m.Note(Fists, 7, punch * 0.3f);
            Assert.AreEqual(1, m.Count);
            Assert.AreEqual(ReadRules.Other, m.Knows(1.3f));
            m.Note(Fists, 8, 2f);
            Assert.AreEqual(Fists, m.Knows(2f));
        }

        [Test]
        public void OneMoveThatReachesFourOfThemCountsOnceAndAllRefuseIt()
        {
            ReadMemory m = new ReadMemory();
            m.Note(Clap, 1, 0f);
            m.Note(Clap, 2, 1f);
            for (int who = 0; who < 4; who++)
            {
                m.Note(Clap, 3, 2f);
                Assert.AreEqual(ReadVerdict.Refused, m.On(Clap, Clap, true, 2f, Story));
                Assert.AreEqual(who == 0, m.WasRefused(2f));
            }
            Assert.AreEqual(3, m.Count);
        }

        [Test]
        public void ARefusedChainIsNotADeadEnd()
        {
            // The first punches of the third chain are blocked, the rest of it lands.
            ReadMemory m = new ReadMemory();
            m.Note(Fists, 1, 0f);
            m.Note(Fists, 2, 2f);
            m.Note(Fists, 3, 4f);
            Assert.AreEqual(ReadVerdict.Refused, m.On(Fists, Fists, true, 4f, Story));
            m.WasRefused(4f);
            m.Note(Fists, 3, 4.5f);
            Assert.AreEqual(ReadVerdict.Refused, m.On(Fists, Fists, true, 4.5f, Story));
            m.Note(Fists, 3, 5.2f);
            Assert.AreEqual(ReadVerdict.Lands, m.On(Fists, Fists, true, 5.2f, Story));
        }

        [Test]
        public void AnotherMoveBreaksThePlateAndStartsAnew()
        {
            ReadMemory m = new ReadMemory();
            int plate = ReadRules.Other;
            Blow(m, Fists, 1, 0f, ref plate);
            Blow(m, Fists, 2, 1f, ref plate);
            Assert.AreEqual(ReadVerdict.Breaks, Blow(m, Palm, 3, 2f, ref plate));
            Assert.AreEqual(ReadRules.Other, plate);
            Assert.AreEqual(1, m.Count);
            Assert.AreEqual(ReadVerdict.Lands, Blow(m, Palm, 4, 3f, ref plate));
        }

        [Test]
        public void ABeamIsRememberedThoughAPalmBlastBeginsIt()
        {
            const int beam = (int)HandMove.Beam;
            ReadMemory m = new ReadMemory();
            for (int press = 1; press <= 2; press++)
            {
                m.Note(Palm, press, press * 3f, true);
                m.Note(beam, press, press * 3f + 0.3f);
                // A blast that arrives late at somebody farther away changes nothing.
                Assert.IsFalse(m.Note(Palm, press, press * 3f + 0.4f));
                m.Note(beam, press, press * 3f + 0.5f);
                Assert.AreEqual(press, m.Count);
            }
            Assert.AreEqual(beam, m.Knows(7f));
            Assert.IsFalse(m.Note(Palm, 3, 9f, true), "the blast that begins the third beam says nothing");
            Assert.AreEqual(beam, m.Knows(9f), "so the plate stands on");
            Assert.IsTrue(m.Note(beam, 3, 9.3f));
            Assert.AreEqual(ReadVerdict.Refused, m.On(beam, beam, true, 9.3f, Story));
        }

        [Test]
        public void ATappedPalmBreaksThePlateOfTheBeam()
        {
            const int beam = (int)HandMove.Beam;
            ReadMemory m = new ReadMemory();
            m.Note(beam, 1, 0f);
            m.Note(beam, 2, 2f);
            Assert.AreEqual(beam, m.Knows(2f));
            Assert.IsTrue(m.Note(Palm, 3, 4f));
            Assert.AreEqual(ReadVerdict.Breaks, m.On(beam, Palm, true, 4f, Story));
        }

        [Test]
        public void TheGiantHandNeverCountsAsTheSameButBreaksAPlate()
        {
            Assert.AreEqual(ReadRules.Other, ReadRules.Counted(HandMove.GiantHand));
            ReadMemory m = new ReadMemory();
            int plate = ReadRules.Other;
            for (int i = 1; i < 6; i++) Assert.AreEqual(ReadVerdict.Lands, Blow(m, ReadRules.Counted(HandMove.GiantHand), i, i, ref plate));
            Blow(m, Palm, 11, 7f, ref plate);
            Blow(m, Palm, 12, 8f, ref plate);
            Assert.AreEqual(ReadVerdict.Breaks, Blow(m, ReadRules.Other, 0, 9f, ref plate));
            Assert.AreEqual(ReadRules.Other, m.Knows(9f));
        }

        [Test]
        public void TheyForgetAfterEightSeconds()
        {
            ReadMemory m = new ReadMemory();
            m.Note(Palm, 1, 0f);
            m.Note(Palm, 2, 1f);
            Assert.AreEqual(Palm, m.Knows(8.9f));
            Assert.AreEqual(ReadRules.Other, m.Knows(9.1f));
            m.Note(Palm, 3, 9.2f);
            Assert.AreEqual(1, m.Count);
        }

        [Test]
        public void WhoeverCannotDefendHimselfIsHit()
        {
            ReadMemory m = new ReadMemory();
            for (int i = 1; i <= 3; i++) m.Note(Palm, i, i);
            Assert.AreEqual(ReadVerdict.Lands, m.On(Palm, Palm, false, 3f, Story));
            Assert.AreEqual(ReadVerdict.Lands, m.On(ReadRules.Other, Palm, true, 3f, Story));
            Assert.AreEqual(ReadVerdict.Refused, m.On(Palm, Palm, true, 3f, Story));
        }

        [Test]
        public void WardersAndStrikersBlockCastersAndHandlersStepAside()
        {
            Assert.IsTrue(ReadRules.Blocks(CrewKind.Striker, 0));
            Assert.IsTrue(ReadRules.Blocks(CrewKind.Warder, 1));
            Assert.IsFalse(ReadRules.Blocks(CrewKind.Caster, 1));
            Assert.IsFalse(ReadRules.Blocks(CrewKind.Handler, 0));
            Assert.IsTrue(ReadRules.Blocks(CrewKind.Caster, 2), "a captain blocks");
        }

        [Test]
        public void NobodyStrikesBackOnStory()
        {
            Assert.IsFalse(ReadRules.StrikesBack(0));
            Assert.IsTrue(ReadRules.StrikesBack(1));
            Assert.IsTrue(ReadRules.StrikesBack(2));
        }

        [Test]
        public void EveryMoveHasItsOwnPictureWithFacesToTheViewer()
        {
            bool[] used = new bool[(int)ReadShape.Count];
            for (int i = 0; i < HandMoveRules.Moves; i++)
            {
                if (ReadRules.Counted((HandMove)i) < 0) continue;
                ReadShape s = ReadRules.Shape(i);
                Assert.IsFalse(used[(int)s], ((HandMove)i) + " shares its picture");
                used[(int)s] = true;
                LooksAtHim(ReadSignShapes.Sign(s), 3, 160, s.ToString());
            }
            LooksAtHim(ReadSignShapes.Rim(), 16, 16, "rim");
            Assert.AreEqual(32, ReadSignShapes.Slab().Tris.Count / 3);
        }

        [TestCase(WarFamily.Ember)]
        [TestCase(WarFamily.Storm)]
        [TestCase(WarFamily.Void)]
        [TestCase(WarFamily.Glass)]
        public void ThePlateKeepsTheColourOfItsFamilyByDay(WarFamily f)
        {
            Color light = BattleFxFamilyRules.SignLight(f), hot = BattleFxFamilyRules.SignHot(f);
            Color dull = ReadSignShapes.Paint(light, hot, f, 0), rim = ReadSignShapes.Paint(light, hot, f, 1), sign = ReadSignShapes.Paint(light, hot, f, 2);
            float low = Mathf.Min(rim.r, Mathf.Min(rim.g, rim.b)), high = Mathf.Max(rim.r, Mathf.Max(rim.g, rim.b));
            Assert.Less(low, high * 0.2f, "a deep colour, not a pale one");
            Assert.LessOrEqual(high * 1.9f, 1.3f, "it does not burn out to white");
            Assert.Greater(sign.r + sign.g + sign.b, rim.r + rim.g + rim.b, "the picture stands out from the rim");
            Assert.Less(dull.r + dull.g + dull.b, (rim.r + rim.g + rim.b) * 0.25f, "used up it is dark");
        }

        [Test]
        public void ABrokenPlateBurstsWhereItSatBeforeItFlies()
        {
            Assert.AreEqual(0f, ReadSignShapes.BurstOut(0f), 1e-4f);
            Assert.Greater(ReadSignShapes.BurstOut(0.05f), 0.2f, "apart at once");
            Assert.Less(ReadSignShapes.BurstOut(ReadSignShapes.BurstHolds), 0.35f, "but close together, about a metre with both arms");
            Assert.Greater(ReadSignShapes.BurstOut(0.4f), 0.8f, "then they fly");
            float last = 0f;
            for (float t = 0.01f; t < 0.6f; t += 0.01f)
            {
                Assert.GreaterOrEqual(ReadSignShapes.BurstOut(t), last);
                last = ReadSignShapes.BurstOut(t);
            }
        }

        [Test]
        public void ABrokenPlateFliesApartInEightPieces()
        {
            List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            ReadSignShapes.Faces slab = ReadSignShapes.Slab(), rim = ReadSignShapes.Rim();
            Assert.AreEqual(8 * ReadSignShapes.SlabPiece, slab.Points.Count);
            Assert.AreEqual(8 * ReadSignShapes.RimPiece, rim.Points.Count);
            ReadSignShapes.Fly(slab, ReadSignShapes.SlabPiece, 0f, 0.6f, points, normals);
            for (int i = 0; i < points.Count; i++) Assert.Less((points[i] - slab.Points[i]).magnitude, 0.001f);
            ReadSignShapes.Fly(rim, ReadSignShapes.RimPiece, 0.3f, 0.6f, points, normals);
            Assert.AreEqual(rim.Points.Count, points.Count);
            // Neighbours that touched are apart by now.
            Assert.Greater((points[1] - points[ReadSignShapes.RimPiece]).magnitude, 0.2f);
            ReadSignShapes.Fly(rim, ReadSignShapes.RimPiece, 0.6f, 0.6f, points, normals);
            Assert.Less((points[1] - points[0]).magnitude, 0.001f, "gone at the end");
        }

        private static void LooksAtHim(ReadSignShapes.Faces f, int least, int most, string what)
        {
            int count = f.Tris.Count / 3;
            Assert.That(count, Is.InRange(least, most), what);
            for (int i = 0; i < f.Tris.Count; i += 3)
            {
                Vector3 a = f.Points[f.Tris[i]], b = f.Points[f.Tris[i + 1]], c = f.Points[f.Tris[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                Assert.Less(n.z, 0f, what + " triangle " + i / 3 + " looks away");
                Assert.Less(Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(a.y)), 0.62f, what);
            }
        }
    }
}
