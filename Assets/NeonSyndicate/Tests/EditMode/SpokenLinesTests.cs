using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The recorded lines: keys (the same as in tools/sound/speech_lines.py), the list, and how long a line stands.</summary>
    public sealed class SpokenLinesTests
    {
        // The same examples stand in tools/sound/speech_lines.py: voice, line, words, key.
        private static readonly string[][] Vectors =
        {
            new[] { "malik", "We are home.", "we are home", "bb3ad02a82c58748" },
            new[] { "malik", "  WE are,   home!! ", "we are home", "bb3ad02a82c58748" },
            new[] { "luma", "Dad... they heard it.", "dad they heard it", "1d052c5ea80069b2" },
            new[] { "woman_2", "Don't stop at 22:45 (not now).", "don t stop at 22 45 not now", "8817a246e27ef5fa" },
            new[] { "third_eye", "FATHER-BOND DETECTED.", "father bond detected", "2cc99ad9e548315b" },
            new[] { "malik", "", "", "f686bf9db20c5dc3" },
        };

        [TearDown]
        public void After() { VoicePlayer.ResetStatics(); }

        [Test]
        public void TheKeysAreTheSameAsInTheTools()
        {
            foreach (string[] v in Vectors)
            {
                Assert.AreEqual(v[2], SpokenLines.Plain(v[1]), v[1]);
                Assert.AreEqual(v[3], SpokenLines.Key(v[0], v[1]), v[0] + ": " + v[1]);
            }
            Assert.AreEqual("", SpokenLines.Plain(null));
            Assert.AreNotEqual(SpokenLines.Key("malik", "We are home."), SpokenLines.Key("luma", "We are home."), "every voice has its own recording");
        }

        [Test]
        public void ReadsTheListAndPassesOverBrokenRows()
        {
            int n = SpokenLines.Read("# a note\r\nbb3ad02a82c58748 37\r\n1d052c5ea80069b2\t125\r\n\r\nzz3ad02a82c58748 10\nbb3ad02a 4\n8817a246e27ef5fa \n2cc99ad9e548315b 0\n2cc99ad9e548315b 9");
            Assert.AreEqual(3, n);
            Assert.AreEqual(3, SpokenLines.Count);
            Assert.AreEqual(3.7f, SpokenLines.Length("malik", "we are home"), 0.001f);
            Assert.AreEqual(12.5f, SpokenLines.Seconds("Luma", "Dad... they heard it."), 0.001f);
            Assert.AreEqual(0.9f, SpokenLines.Seconds("Third Eye", "Father-bond detected."), 0.001f, "a last row without an end");
            Assert.AreEqual(0f, SpokenLines.Seconds("Dante Rook", "We are home."), "his voice did not record it");
            SpokenLines.Drop("bb3ad02a82c58748");
            Assert.AreEqual(0f, SpokenLines.Seconds("Malik", "We are home."), "a file that is gone is taken off the list");
            Assert.AreEqual(0, SpokenLines.Read(null));
            Assert.AreEqual(0, SpokenLines.Count);
        }

        [Test]
        public void AStrangerBorrowsANearVoiceAndANamedPersonNever()
        {
            const string line = "Mind the wet stones.";
            SpokenLines.Read(SpokenLines.Key("woman_1", line) + " 20\n" + SpokenLines.Key("man_2", line) + " 30");
            float seconds;
            foreach (bool female in new[] { false, true })
                for (int seed = 0; seed < 6; seed++)
                {
                    VoiceBody body = new VoiceBody { Known = true, Female = female, Seed = seed };
                    Assert.AreEqual(female ? "woman_1" : "man_2", SpokenLines.Find("Guest", body, line, out seconds), "the same sex first");
                    Assert.AreEqual(female ? 2f : 3f, seconds, 0.001f);
                }
            Assert.AreEqual("", SpokenLines.Find("Nessa Vale", new VoiceBody(), line, out seconds));
            Assert.AreEqual(0f, seconds);
        }

        [Test]
        public void ALineStandsAtLeastAsLongAsItIsSpoken()
        {
            Assert.AreEqual(4.5f, SpokenLines.Stay(4.5f, 0f), "no recording: the time to read it, as before");
            Assert.AreEqual(4.5f, SpokenLines.Stay(4.5f, 3f), "a short recording changes nothing");
            Assert.AreEqual(6.35f, SpokenLines.Stay(4.5f, 6f), 0.001f, "the words wait for the voice, and a breath");
            Assert.AreEqual(4.45f, SpokenLines.Stay(4.4f, 4.1f), 0.001f);
        }

        [Test]
        public void WithoutAPlayerNothingHappens()
        {
            VoicePlayer.ResetStatics();
            VoicePlayer.Line("Malik", "We are home.", 5f);
            VoicePlayer.Soon("Luma", "Dad... they heard it.");
            VoicePlayer.Quiet();
            Assert.AreEqual(5f, VoicePlayer.Stay("Malik", "We are home.", 5f));
            Assert.AreEqual(1f, VoicePlayer.MusicShare);
            Assert.IsFalse(VoicePlayer.Speaking);
            Assert.IsFalse(VoicePlayer.Waits);
        }
    }
}
