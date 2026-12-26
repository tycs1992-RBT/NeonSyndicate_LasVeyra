using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The table of the recorded pieces (tracks.txt): what a line says, and that a slip of the hand never stops the music.</summary>
    public class TuneBookTests
    {
        [Test]
        public void ALineSaysFileRolesGainStartAndEnd()
        {
            TuneBook b = TuneBook.Read("# a remark\r\n\r\ncity_calm_1 | day, night | 0.9 | 1.5 | 12\r\nfight_1.ogg|fight\nradio_a\tradio_0 street_2\t1.2");
            Assert.That(b.Problems, Is.Empty);
            Assert.That(b.Tracks.Count, Is.EqualTo(3));
            TuneTrack t = b.Tracks[0];
            Assert.That(t.File, Is.EqualTo("city_calm_1"));
            Assert.That(t.Roles, Is.EqualTo(new[] { "day", "night" }));
            Assert.That(t.Gain, Is.EqualTo(0.9f).Within(0.0001f));
            Assert.That(t.Start, Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(t.End, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(b.Tracks[1].File, Is.EqualTo("fight_1"), "the ending may be written or not");
            Assert.That(b.Tracks[1].Gain, Is.EqualTo(1f));
            Assert.That(b.Of("night")[0], Is.SameAs(t));
            Assert.That(b.Of(TuneRole.Radio(0))[0].File, Is.EqualTo("radio_a"));
            Assert.That(b.Of(TuneRole.Street(2)), Has.Count.EqualTo(1));
            Assert.That(b.Of("boss"), Is.Empty);
            Assert.That(b.Of(null), Is.Empty);
            Assert.That(b.Find("fight_1").Is("fight"), Is.True);
        }

        [Test]
        public void NoTableIsAnEmptyBookAndSilence()
        {
            foreach (string text in new[] { null, "", "\n\n# only a remark\n" })
            {
                TuneBook b = TuneBook.Read(text);
                Assert.That(b.Tracks, Is.Empty);
                Assert.That(b.Problems, Is.Empty);
                foreach (string role in TuneRole.All()) Assert.That(TuneRules.Pick(b, role, "", null, 1, true), Is.Null);
            }
        }

        [Test]
        public void AWrongLineIsLeftOutAndSaid()
        {
            TuneBook b = TuneBook.Read("My Song | day\ngood | day, disco | 9 | x\ngood | night\nlost | polka\nfine | boss | 1 | 0 | 0");
            Assert.That(b.Tracks.Count, Is.EqualTo(2));
            Assert.That(b.Find("good").Roles, Is.EqualTo(new[] { "day" }));
            Assert.That(b.Find("good").Gain, Is.EqualTo(TuneBook.MostGain));
            Assert.That(b.Find("good").Start, Is.EqualTo(0f));
            Assert.That(b.Find("fine"), Is.Not.Null, "the lines after a wrong one count");
            string all = string.Join("\n", b.Problems);
            Assert.That(all, Does.Contain("line 1").And.Contain("line 2").And.Contain("line 3").And.Contain("line 4"));
            Assert.That(all, Does.Not.Contain("line 5"));
        }

        [Test]
        public void EveryRoleHasOneWordAndNumbersEnd()
        {
            HashSet<string> seen = new HashSet<string>();
            foreach (string role in TuneRole.All())
            {
                Assert.That(seen.Add(role), Is.True, role);
                Assert.That(TuneRole.Valid(role), Is.True);
                Assert.That(TuneRules.Chain(role)[0], Is.EqualTo(role), "a role looks for itself first");
                foreach (string help in TuneRules.Chain(role)) Assert.That(TuneRole.Valid(help), Is.True);
            }
            Assert.That(TuneRole.Valid("radio_99"), Is.False);
            Assert.That(TuneRole.Radio(-1), Is.EqualTo(""));
            Assert.That(RadioSystem.Stations.Length, Is.LessThanOrEqualTo(12));
            for (int i = 0; i < RadioSystem.Stations.Length; i++) Assert.That(TuneRole.Valid(TuneRole.Radio(i)), Is.True);
            for (int i = 0; i < (int)LookStreetMusic.Tune.Count; i++) Assert.That(TuneRole.Valid(LookStreetMusic.Role((LookStreetMusic.Tune)i)), Is.True);
        }

        /// <summary>The table that lies in the game. A copy without it is fine and silent.</summary>
        [Test]
        public void TheTableOfTheGameIsRight()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Assets/NeonSyndicate/Resources/" + TuneBook.Table + ".txt");
            if (!File.Exists(path)) return;
            string text = File.ReadAllText(path);
            foreach (char c in text) Assert.That(c < 128, Is.True, "plain letters only");
            TuneBook b = TuneBook.Read(text);
            Assert.That(b.Problems, Is.Empty);
            if (b.Tracks.Count == 0) return;
            foreach (string role in new[] { "day", "night", "strip", "wilds", "frost", "veil", "home", "underheart", "fight", "fight_big", "boss", "breach" })
                Assert.That(TuneRules.Pick(b, role, "", null, 3, true), Is.Not.Null, "no piece for " + role);
        }

        [Test]
        public void TheRadioSkipsStationsWithoutAPieceAndStaysOffWithoutAny()
        {
            System.Func<int, bool> two = s => s == 1 || s == 4, none = s => false;
            Assert.That(RadioSystem.Find(0, 1, two), Is.EqualTo(1));
            Assert.That(RadioSystem.Find(2, 1, two), Is.EqualTo(4));
            Assert.That(RadioSystem.Find(5, 1, two), Is.EqualTo(-1), "after the last one the radio is off");
            Assert.That(RadioSystem.Find(3, -1, two), Is.EqualTo(1));
            Assert.That(RadioSystem.Find(0, -1, two), Is.EqualTo(-1));
            for (int from = -1; from < 6; from++)
                foreach (int step in new[] { 1, -1 }) Assert.That(RadioSystem.Find(from, step, none), Is.EqualTo(-1));
        }
    }
}
