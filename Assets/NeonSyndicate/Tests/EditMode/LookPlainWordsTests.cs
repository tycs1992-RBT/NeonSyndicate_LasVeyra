using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The words a player reads carry no work codes, and the start messages are short plain English.</summary>
    public sealed class LookPlainWordsTests
    {
        [TestCase("New venues (04E)", "New venues")]
        [TestCase("Crystal arsenal (04D)", "Crystal arsenal")]
        [TestCase("Live world art (H8S)", "Live world art")]
        [TestCase("04F indoor neighborhood contracts", "Indoor neighborhood contracts")]
        [TestCase("Crystal Realm 04O-B", "Crystal Realm")]
        [TestCase("Live world art belongs to Gothic Civic H5 (world revision 10).", "Live world art belongs to Gothic Civic (world revision 10).")]
        [TestCase("The crystal arsenal (04D) did not start.", "The crystal arsenal did not start.")]
        public void CodesAreTakenOut(string text, string plain)
        {
            Assert.AreEqual(plain, PlainWords.Clean(text));
            Assert.IsTrue(PlainWords.HasCode(text));
            Assert.IsFalse(PlainWords.HasCode(PlainWords.Clean(text)));
        }

        [TestCase("Quests")]
        [TestCase("3 of 3 optional indoor jobs loaded.")]
        [TestCase("Hold L1 or R2, then press E / Y. It is 05PM.")]
        [TestCase("Creature-vehicle fusion")]
        [TestCase("lower case stays when nothing is taken out")]
        public void NormalTextStaysAsItIs(string text)
        {
            Assert.AreEqual(text, PlainWords.Clean(text));
            Assert.IsFalse(PlainWords.HasCode(text));
        }

        [Test]
        public void EmptyTextIsSafe()
        {
            Assert.AreEqual("", PlainWords.Clean(null));
            Assert.AreEqual("", PlainWords.Clean(""));
            Assert.AreEqual("", PlainWords.Start(null));
            Assert.IsFalse(PlainWords.HasCode(null));
        }

        [Test]
        public void TheSessionCardTellsWhereYouAre()
        {
            StringAssert.Contains("Free Roam", PlainWords.Session(true, 4, 12));
            Assert.AreEqual("Story: 3 of 12 missions done", PlainWords.Session(false, 3, 12));
            Assert.AreEqual("Story: 0 of 12 missions done", PlainWords.Session(false, -1, 12));
            StringAssert.Contains("told", PlainWords.Session(false, 12, 12));
            Assert.AreEqual("Story", PlainWords.Session(false, 0, 0));
        }

        [Test]
        public void EveryRefusedStartSaysWhatToDo()
        {
            string[] refusals =
            {
                "FANTASY WORLD COULD NOT LOAD: stop the ordinary QA capture first.",
                "FANTASY WORLD COULD NOT LOAD: wait for ordinary gameplay or return to Title.",
                "FANTASY WORLD COULD NOT LOAD: return to Title first. Your current story session was kept.",
                "FANTASY WORLD COULD NOT LOAD: finish the current scene, quest, combat or pursuit first. Its original controls were kept.",
                "FANTASY WORLD COULD NOT LOAD: this project has no verified checkout stamp. Stop Play and choose Acceptance > Verify Fantasy World.",
                "FANTASY WORLD COULD NOT LOAD: the original game is still booting.",
                "FANTASY WORLD COULD NOT LOAD: the expected revision-10 Free Roam district is unavailable."
            };
            foreach (string text in refusals)
            {
                string plain = PlainWords.Start(text);
                Assert.Greater(plain.Length, 20, text);
                Assert.Less(plain.Length, 140, text);
                Assert.IsFalse(plain.Contains("COULD NOT") || plain.Contains("stamp") || plain.Contains("Stop Play") || plain.Contains("revision"), plain);
            }
            StringAssert.Contains("Free Roam", PlainWords.Start(refusals[4]));
            Assert.AreEqual("Loading the world.", PlainWords.Start("Fantasy review requested. Waiting for the original Free Roam session."));
        }
    }
}
