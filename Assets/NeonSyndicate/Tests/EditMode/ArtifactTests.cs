using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the twelve Artifacts: their words, how the last six are earned, and the sums behind the effects.</summary>
    public sealed class ArtifactTests
    {
        private static string Seconds(float s) { return s.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture); }

        private static string Percent(float share) { return Mathf.RoundToInt(share * 100f) + " percent"; }

        [Test]
        public void EveryArtifactHasANameALineARuleAndAHint()
        {
            Assert.AreEqual(12, ArtifactRules.Count);
            Assert.AreEqual(ArtifactRules.Count, ArtifactTable.Rows.Length);
            Assert.AreEqual(ArtifactRules.Count, ArtifactTable.Names.Length);
            Assert.AreEqual(ArtifactRules.Count, ArtifactTable.Lies.Length);
            HashSet<string> names = new HashSet<string>(), lines = new HashSet<string>();
            int[] families = new int[4];
            for (int i = 0; i < ArtifactRules.Count; i++)
            {
                string name = ArtifactRules.Name(i);
                Assert.IsTrue(names.Add(name), name + " is there twice");
                Assert.IsTrue(lines.Add(ArtifactRules.Line(i)), name + " says what another one says");
                Assert.That(ArtifactRules.Line(i).Length, Is.InRange(12, 40), name);
                Assert.That(ArtifactRules.What(i).Length, Is.InRange(40, 170), name);
                Assert.That(ArtifactRules.Hint(i), Does.StartWith("Said to "), name);
                string all = name + ArtifactRules.Line(i) + ArtifactRules.What(i) + ArtifactRules.Hint(i);
                foreach (char c in all) Assert.That((int)c, Is.InRange(32, 126), name + " has a character outside plain text");
                families[(int)ArtifactRules.Family(i)]++;
            }
            Assert.That(families, Is.EqualTo(new[] { 3, 3, 3, 3 }), "three for each family");
        }

        [Test]
        public void TheWordsNameTheSameNumbersAsTheRules()
        {
            StringAssert.Contains(ArtifactRules.KilnEvery + "rd", ArtifactRules.What(ArtifactRules.KilnHeart));
            StringAssert.Contains(Seconds(ArtifactRules.KilnReach) + " metres", ArtifactRules.What(ArtifactRules.KilnHeart));
            StringAssert.Contains(Percent(ArtifactRules.KilnShare), ArtifactRules.What(ArtifactRules.KilnHeart));
            StringAssert.Contains("half again", ArtifactRules.What(ArtifactRules.ChoirLens));
            Assert.AreEqual(1.5f, ArtifactRules.LensShare);
            StringAssert.Contains(Seconds(ArtifactRules.KnotReach) + " metres", ArtifactRules.What(ArtifactRules.TideKnot));
            StringAssert.Contains(Seconds(ArtifactRules.KnotPull) + " metres", ArtifactRules.What(ArtifactRules.TideKnot));
            StringAssert.Contains(ArtifactRules.KeyJumps + " more", ArtifactRules.What(ArtifactRules.StormcageKey));
            StringAssert.Contains(Seconds(ArtifactRules.KeyReach) + " metres", ArtifactRules.What(ArtifactRules.StormcageKey));
            StringAssert.Contains(Percent(ArtifactRules.KeyShare), ArtifactRules.What(ArtifactRules.StormcageKey));
            StringAssert.Contains(Seconds(ArtifactRules.MirrorSeconds) + " seconds", ArtifactRules.What(ArtifactRules.RimeMirror));
            StringAssert.Contains(Percent(ArtifactRules.MirrorWorth - 1f), ArtifactRules.What(ArtifactRules.RimeMirror));
            StringAssert.Contains(Seconds(ArtifactRules.MirrorRest) + " seconds", ArtifactRules.What(ArtifactRules.RimeMirror));
            StringAssert.Contains(Seconds(ArtifactRules.TearSeconds) + " seconds", ArtifactRules.What(ArtifactRules.VeilCompass));
            StringAssert.Contains(Seconds(ArtifactRules.TearReach) + " metres", ArtifactRules.What(ArtifactRules.VeilCompass));
            StringAssert.Contains(Percent(ArtifactRules.TearWorth - 1f), ArtifactRules.What(ArtifactRules.VeilCompass));
            StringAssert.Contains(Seconds(ArtifactRules.TearShows) + " metres", ArtifactRules.What(ArtifactRules.VeilCompass));
            StringAssert.Contains(Percent(ArtifactRules.KnuckleBond), ArtifactRules.What(ArtifactRules.BrannochsKnuckle));
            StringAssert.Contains(Percent(ArtifactRules.CrownStep), ArtifactRules.What(ArtifactRules.HordeCrown));
            StringAssert.Contains("up to " + Mathf.RoundToInt(ArtifactRules.CrownMost * 100f), ArtifactRules.What(ArtifactRules.HordeCrown));
            StringAssert.Contains(Seconds(ArtifactRules.CrownKeeps) + " seconds", ArtifactRules.What(ArtifactRules.HordeCrown));
            StringAssert.Contains(Percent(ArtifactRules.EyeWard - 1f), ArtifactRules.What(ArtifactRules.ReadersEye));
            StringAssert.Contains(ArtifactRules.SickleMore + " more", ArtifactRules.What(ArtifactRules.HarvestSickle));
            StringAssert.Contains(ArtifactRules.SickleAMinute + " times a minute", ArtifactRules.What(ArtifactRules.HarvestSickle));
            StringAssert.Contains(Percent(1f - ArtifactRules.ScaleTag), ArtifactRules.What(ArtifactRules.DeepcoilScale));
            StringAssert.Contains(Seconds(ArtifactRules.ScaleStep) + " seconds", ArtifactRules.What(ArtifactRules.DeepcoilScale));
            StringAssert.Contains(Seconds(ArtifactRules.SigilEnergy) + " energy", ArtifactRules.What(ArtifactRules.KeepbreakerSigil));
        }

        [Test]
        public void OwningIsOneBitForEach()
        {
            int bits = 0;
            Assert.AreEqual(0, ArtifactRules.CountOf(bits));
            for (int i = 0; i < ArtifactRules.Count; i++)
            {
                Assert.IsFalse(ArtifactRules.Owns(bits, i));
                bits = ArtifactRules.With(bits, i);
                Assert.IsTrue(ArtifactRules.Owns(bits, i));
                Assert.AreEqual(bits, ArtifactRules.With(bits, i), "a second one changes nothing");
                Assert.AreEqual(i + 1, ArtifactRules.CountOf(bits));
            }
            Assert.AreEqual(ArtifactRules.All, bits);
            Assert.AreEqual(bits, ArtifactRules.With(bits, -1));
            Assert.AreEqual(bits, ArtifactRules.With(bits, 12));
            Assert.IsFalse(ArtifactRules.Owns(-1, 12));
            Assert.IsFalse(ArtifactRules.Owns(-1, -1));
        }

        [Test]
        public void DeedsEarnTheFiveThatAreCounted()
        {
            Assert.AreEqual(0, ArtifactRules.Earned(5, 0, 13, 39, 3));
            Assert.AreEqual(1 << ArtifactRules.BrannochsKnuckle, ArtifactRules.Earned(6, 0, 13, 39, 3));
            Assert.AreEqual(1 << ArtifactRules.HordeCrown, ArtifactRules.Earned(5, 1, 13, 39, 3));
            Assert.AreEqual(1 << ArtifactRules.ReadersEye, ArtifactRules.Earned(5, 0, 14, 39, 3));
            Assert.AreEqual(1 << ArtifactRules.HarvestSickle, ArtifactRules.Earned(5, 0, 13, 40, 3));
            Assert.AreEqual(1 << ArtifactRules.KeepbreakerSigil, ArtifactRules.Earned(5, 0, 13, 39, 4));
            int all = ArtifactRules.Earned(12, 9, 14, 400, 9);
            Assert.AreEqual(5, ArtifactRules.CountOf(all));
            for (int i = 0; i < ArtifactRules.Count; i++) Assert.AreEqual(ArtifactRules.Owns(all, i), ArtifactRules.Needs(i) > 0, ArtifactRules.Name(i));
        }

        [Test]
        public void HeavyChargedAndRisingBlowsFeedTheKiln()
        {
            Assert.IsTrue(ArtifactRules.Heavy(GauntletHit.Heavy));
            Assert.IsTrue(ArtifactRules.Heavy(GauntletHit.Charged));
            Assert.IsTrue(ArtifactRules.Heavy(GauntletHit.Launcher));
            Assert.IsFalse(ArtifactRules.Heavy(GauntletHit.Light));
            Assert.IsFalse(ArtifactRules.Heavy(GauntletHit.Far));
            Assert.IsFalse(ArtifactRules.Heavy(GauntletHit.Special));
            Assert.IsFalse(ArtifactRules.Heavy(GauntletHit.Swap));
        }

        [Test]
        public void ACaughtBoltComesBackHalfAgainAsStrong()
        {
            Assert.AreEqual(30f, ArtifactRules.Returned(20f), 0.001f);
            Assert.AreEqual(ArtifactRules.LensLeast, ArtifactRules.Returned(0f));
            Assert.AreEqual(ArtifactRules.LensMost, ArtifactRules.Returned(5000f));
            Assert.AreEqual(ArtifactRules.LensLeast, ArtifactRules.Returned(float.NaN));
        }

        [Test]
        public void ThePullEndsBeforeTheSpotAndNeverPassesIt()
        {
            Vector3 spot = new Vector3(10f, 2f, -4f);
            Vector3 far = ArtifactRules.Pull(spot + new Vector3(6f, 5f, 0f), spot);
            Assert.AreEqual(ArtifactRules.KnotPull, far.magnitude, 0.001f);
            Assert.AreEqual(0f, far.y);
            Assert.Less(far.x, 0f);
            Vector3 near = ArtifactRules.Pull(spot + new Vector3(0f, 0f, 2f), spot);
            Assert.AreEqual(2f - ArtifactRules.KnotStop, near.magnitude, 0.001f);
            Assert.AreEqual(Vector3.zero, ArtifactRules.Pull(spot + new Vector3(0f, 0f, 1f), spot));
            Assert.AreEqual(Vector3.zero, ArtifactRules.Pull(spot, spot));
            Assert.AreEqual(Vector3.zero, ArtifactRules.Pull(spot + new Vector3(7.5f, 0f, 0f), spot), "too far away");
        }

        [Test]
        public void KillsInARowGrowToTheMostAndEndAfterAPause()
        {
            int row = 0;
            for (int i = 1; i <= 10; i++)
            {
                row = ArtifactRules.Row(row, 1f);
                Assert.AreEqual(i, row);
                Assert.AreEqual(1f + 0.04f * i, ArtifactRules.Crown(row), 0.0001f);
            }
            row = ArtifactRules.Row(row, 0.1f);
            Assert.AreEqual(10, row);
            Assert.AreEqual(1f + ArtifactRules.CrownMost, ArtifactRules.Crown(row), 0.0001f);
            Assert.AreEqual(1, ArtifactRules.Row(row, ArtifactRules.CrownKeeps + 0.1f), "the row begins again");
            Assert.AreEqual(1f, ArtifactRules.Crown(0));
            Assert.AreEqual(1f, ArtifactRules.Crown(-3));
            Assert.AreEqual(1f + ArtifactRules.CrownMost, ArtifactRules.Crown(999), 0.0001f);
        }

        [Test]
        public void SteppingInRestsShorterButNeverNothing()
        {
            Assert.AreEqual(30f, ArtifactRules.StepRest(40f, ArtifactRules.ScaleStep));
            Assert.AreEqual(12f, ArtifactRules.StepRest(22f, ArtifactRules.ScaleStep));
            Assert.AreEqual(ArtifactRules.ScaleLeast, ArtifactRules.StepRest(12f, ArtifactRules.ScaleStep));
            Assert.AreEqual(5f, ArtifactRules.StepRest(5f, ArtifactRules.ScaleStep), "never longer than it was");
            Assert.AreEqual(22f, ArtifactRules.StepRest(22f, 0f));
            Assert.AreEqual(22f, ArtifactRules.StepRest(22f, -5f));
        }

        [Test]
        public void NoMoreThanSixPayInAMinute()
        {
            float[] last = new float[ArtifactRules.SickleAMinute];
            for (int i = 0; i < last.Length; i++) last[i] = -99f;
            for (int i = 0; i < ArtifactRules.SickleAMinute; i++) Assert.IsTrue(ArtifactRules.MayPay(last, i), "number " + i);
            Assert.IsFalse(ArtifactRules.MayPay(last, 10f));
            Assert.IsFalse(ArtifactRules.MayPay(last, 59f));
            Assert.IsTrue(ArtifactRules.MayPay(last, 60f), "the first one is a minute old");
            Assert.IsFalse(ArtifactRules.MayPay(last, 60.5f));
            Assert.IsTrue(ArtifactRules.MayPay(last, 61f));
        }

        [Test]
        public void TheWornOneChangesTheNumbersOthersReadAndNothingElse()
        {
            try
            {
                RelicMods.ResetStatics();
                float win = GauntletRules.WardFactor(WarFamily.Ember, WarFamily.Glass), lose = GauntletRules.WardFactor(WarFamily.Glass, WarFamily.Ember), even = GauntletRules.WardFactor(WarFamily.Ember, WarFamily.Ember);
                for (int worn = -1; worn <= ArtifactRules.Count; worn++)
                {
                    RelicMods.Worth = 1.24f;
                    RelicMods.Put(worn);
                    Assert.AreEqual(1f, RelicMods.Worth, "a row of kills never goes over to another one");
                    Assert.AreEqual(worn == ArtifactRules.ReadersEye, RelicMods.SeesFears);
                    Assert.AreEqual(worn == ArtifactRules.ReadersEye ? win * ArtifactRules.EyeWard : win, GauntletRules.WardFactor(WarFamily.Ember, WarFamily.Glass), 0.0001f);
                    Assert.AreEqual(lose, GauntletRules.WardFactor(WarFamily.Glass, WarFamily.Ember), 0.0001f, "the weaker family stays as it was");
                    Assert.AreEqual(even, GauntletRules.WardFactor(WarFamily.Ember, WarFamily.Ember), 0.0001f);
                    Assert.AreEqual(worn == ArtifactRules.DeepcoilScale ? ArtifactRules.ScaleTag : 1f, RelicMods.TagRest);
                    Assert.AreEqual(worn == ArtifactRules.DeepcoilScale ? ArtifactRules.ScaleStep : 0f, RelicMods.StepSooner);
                    Assert.AreEqual(worn == ArtifactRules.KeepbreakerSigil, RelicMods.FarFree);
                    Assert.AreEqual(worn == ArtifactRules.HarvestSickle ? ArtifactRules.SickleMore : 0, RelicMods.MoreCrystals);
                }
            }
            finally { RelicMods.ResetStatics(); }
        }

        [Test]
        public void TheSaveKeepsWhatHeOwnsAndCleansWhatCannotBe()
        {
            BattleSave old = BattleSave.Fixed(null);
            Assert.AreEqual(0, old.Artifacts);
            Assert.AreEqual(-1, old.Artifact);
            Assert.AreEqual(-1, old.ArtifactNew);
            BattleSave kept = BattleSave.Fixed(new BattleSave { Artifacts = 1 << ArtifactRules.TideKnot | 1 << ArtifactRules.HordeCrown, Artifact = ArtifactRules.HordeCrown, ArtifactNew = ArtifactRules.TideKnot });
            Assert.IsTrue(ArtifactRules.Owns(kept.Artifacts, ArtifactRules.TideKnot));
            Assert.IsTrue(ArtifactRules.Owns(kept.Artifacts, ArtifactRules.HordeCrown));
            Assert.AreEqual(2, ArtifactRules.CountOf(kept.Artifacts));
            Assert.AreEqual(ArtifactRules.HordeCrown, kept.Artifact);
            Assert.AreEqual(ArtifactRules.TideKnot, kept.ArtifactNew);
            BattleSave broken = BattleSave.Fixed(new BattleSave { Artifacts = -1, Artifact = 99, ArtifactNew = -7 });
            Assert.AreEqual(ArtifactRules.All, broken.Artifacts);
            Assert.That(broken.Artifact, Is.InRange(-1, ArtifactRules.Count - 1));
            Assert.AreEqual(-1, broken.ArtifactNew);
        }

        // ------------------------------------------------------------------ the page

        /// <summary>The rectangle of the pause menu on wide, ordinary and narrow screens, with one or two rows of tabs over it.</summary>
        private static IEnumerable<Rect> Bodies()
        {
            foreach (float wide in new[] { 1920f, 2580f, 1440f, 1728f })
                foreach (float top in new[] { 188f, 190f, 234f }) yield return new Rect(60f, top, wide - 120f, 1080f - 70f - top);
        }

        private static void Within(Rect piece, Rect whole, string what)
        {
            Assert.That(piece.width > 1f && piece.height > 1f, Is.True, what + " has no room: " + piece);
            Assert.That(piece.xMin >= whole.xMin - 0.1f && piece.xMax <= whole.xMax + 0.1f && piece.yMin >= whole.yMin - 0.1f && piece.yMax <= whole.yMax + 0.1f, Is.True, what + " leaves its place: " + piece + " in " + whole);
        }

        private static void Apart(List<Rect> all, string what)
        {
            for (int i = 0; i < all.Count; i++)
                for (int k = i + 1; k < all.Count; k++)
                    Assert.That(all[i].xMin < all[k].xMax - 0.1f && all[k].xMin < all[i].xMax - 0.1f && all[i].yMin < all[k].yMax - 0.1f && all[k].yMin < all[i].yMax - 0.1f, Is.False, what + ": piece " + i + " lies over piece " + k);
        }

        [Test]
        public void TheSocketStandsUnderTheCoreAndLeavesTheRestItsRoom()
        {
            foreach (Rect body in Bodies())
            {
                Rect right = GauntletsPageLayout.Right(body), socket = GauntletsPageLayout.Artifact(right);
                List<Rect> side = new List<Rect> { socket, GauntletsPageLayout.Core(right), GauntletsPageLayout.SocketHead(right), GauntletsPageLayout.PowerHead(right), GauntletsPageLayout.PowerFoot(right) };
                for (int i = 0; i < ResonatorRules.MaxSockets; i++) side.Add(GauntletsPageLayout.Socket(right, i));
                for (int i = 0; i < GauntletsPageLayout.Powers; i++) side.Add(GauntletsPageLayout.Power(right, i));
                foreach (Rect r in side) Within(r, right, "side column of " + body);
                Apart(side, "side column of " + body);
                Assert.That(GauntletsPageLayout.Power(right, 0).height, Is.GreaterThanOrEqualTo(30f), "a power still has two lines");
                if (body.y > 200f) continue;
                Assert.That(socket.height, Is.GreaterThanOrEqualTo(60f), "with one row of tabs the socket is a strip with a large round picture");
                Assert.That(socket.y, Is.GreaterThan(GauntletsPageLayout.Core(right).yMax));
                Assert.That(socket.yMax, Is.LessThan(GauntletsPageLayout.SocketHead(right).y));
                Assert.That(socket.width, Is.EqualTo(right.width).Within(0.1f));
            }
        }

        [Test]
        public void TheShelfHasAPlaceForEveryPiece()
        {
            foreach (Rect body in Bodies())
            {
                Rect inside = GauntletsPageLayout.Inside(body), plate = ArtifactShelfLayout.Plate(inside);
                List<Rect> all = new List<Rect> { ArtifactShelfLayout.Head(inside), plate, ArtifactShelfLayout.Foot(inside), ArtifactShelfLayout.RowName(inside, 0), ArtifactShelfLayout.RowName(inside, 1) };
                for (int i = 0; i < ArtifactRules.Count; i++)
                {
                    Rect card = ArtifactShelfLayout.Card(inside, i);
                    all.Add(card);
                    List<Rect> parts = new List<Rect> { ArtifactShelfLayout.CardIcon(card), ArtifactShelfLayout.CardName(card), ArtifactShelfLayout.CardWords(card), ArtifactShelfLayout.CardBar(card) };
                    foreach (Rect r in parts) Within(r, card, "card of " + body);
                    Apart(parts, "card of " + body);
                    Assert.That(parts[0].width, Is.EqualTo(parts[0].height).Within(0.1f), "a round picture");
                    Assert.That(parts[0].width, Is.GreaterThanOrEqualTo(96f), "large enough to be told apart");
                }
                foreach (Rect r in all) Within(r, inside, "shelf of " + body);
                Apart(all, "shelf of " + body);
                List<Rect> on = new List<Rect> { ArtifactShelfLayout.PlateRing(plate) };
                for (int i = 0; i < ArtifactShelfLayout.Buttons; i++) on.Add(ArtifactShelfLayout.Button(plate, i));
                for (int i = 0; i < ArtifactShelfLayout.Lines; i++) on.Add(ArtifactShelfLayout.PlateLine(plate, i));
                foreach (Rect r in on) Within(r, plate, "plate of " + body);
                Apart(on, "plate of " + body);
                // The longest rule at about half its height in width for each letter, on three lines at most.
                Rect rule = ArtifactShelfLayout.PlateLine(plate, ArtifactShelfLayout.Rule);
                float letter = GauntletsPageLayout.IsNarrow(body) ? 16f * 0.52f : 18f * 0.52f;
                for (int i = 0; i < ArtifactRules.Count; i++)
                    Assert.That(ArtifactRules.What(i).Length * letter, Is.LessThan(rule.width * 2.7f), ArtifactRules.Name(i) + ": its rule is too long for " + body);
            }
        }
    }
}
