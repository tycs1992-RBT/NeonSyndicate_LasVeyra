using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The recorded effects: names, lists, takes, and that nothing at all is searched for while there is no list.</summary>
    public sealed class RecordedSoundTests
    {
        /// <summary>A folder that is only a table, and counts what is asked of it.</summary>
        private sealed class FakeFolder : RecordedSource
        {
            public string Index, Levels;
            public int Texts, Clips, Laters, Lines;
            public override string Text(string path) { Texts++; return path.EndsWith("index", StringComparison.Ordinal) ? Index : Levels; }
            public override AudioClip Clip(string path) { Clips++; return null; }
            public override void Later(string path, Action<AudioClip> done) { Laters++; }
            public override void Say(string line) { Lines++; }
        }

        [TearDown]
        public void Forget() { RecordedSounds.ResetStatics(); }

        [Test]
        public void SlugsFollowTheOnePage()
        {
            Assert.AreEqual("battle_hit_ember_1", RecordedRules.Slug("Battle Hit Ember 1"));
            Assert.AreEqual("uiclick", RecordedRules.Slug("UIClick"));
            Assert.AreEqual("original_04c_forge_room_tone", RecordedRules.Slug("Original 04C forge room tone"));
            Assert.AreEqual("a_b", RecordedRules.Slug("  A -- (b)! "));
            Assert.AreEqual("", RecordedRules.Slug(null));
            Assert.AreEqual("Sound/Effects/step_1", RecordedRules.File("step_1", 0));
            Assert.AreEqual("Sound/Effects/step_1__2", RecordedRules.File("step_1", 1));
            Assert.AreEqual("Sound/Effects/step_1__3", RecordedRules.File("step_1", 2));
        }

        [Test]
        public void TheListIsReadAndBrokenRowsAreLeftOut()
        {
            Dictionary<string, RecordedRow> rows = RecordedRules.ReadIndex("# slug takes seconds\nstep_1 3 0.21\r\n\nuiclick,1,0.05\nblow_flesh_0\t99\t0.4\nroar\nbad x y\n");
            Assert.AreEqual(5, rows.Count);
            Assert.AreEqual(3, rows["step_1"].Takes);
            Assert.AreEqual(0.21f, rows["step_1"].Seconds, 1e-5f);
            Assert.AreEqual(RecordedRules.MostTakes, rows["blow_flesh_0"].Takes);
            Assert.AreEqual(1, rows["roar"].Takes);
            Assert.AreEqual(1, rows["bad"].Takes);
            Assert.AreEqual(0, RecordedRules.ReadIndex(null).Count);
            Assert.AreEqual(0, RecordedRules.ReadIndex("  \n# nothing yet\n").Count);
        }

        [Test]
        public void LevelsStayInTheirLimits()
        {
            Dictionary<string, float> levels = RecordedRules.ReadLevels("# slug factor\nstep_1 0.5\nroar 9\nhum -1\nalone\nword x\n");
            Assert.AreEqual(3, levels.Count);
            Assert.AreEqual(0.5f, levels["step_1"], 1e-5f);
            Assert.AreEqual(RecordedRules.MostLevel, levels["roar"], 1e-5f);
            Assert.AreEqual(0f, levels["hum"], 1e-5f);
        }

        [Test]
        public void TheSameTakeNeverComesTwiceInARow()
        {
            for (int takes = 2; takes <= RecordedRules.MostTakes; takes++)
            {
                bool[] seen = new bool[takes];
                int last = -1;
                for (int i = 0; i < 400; i++)
                {
                    int next = RecordedRules.NextTake(last, takes, (i * 0.6180339f) % 1f);
                    Assert.AreNotEqual(last, next);
                    Assert.That(next, Is.InRange(0, takes - 1));
                    seen[next] = true;
                    last = next;
                }
                Assert.IsFalse(Array.IndexOf(seen, false) >= 0, "every take comes, " + takes);
            }
            Assert.AreEqual(0, RecordedRules.NextTake(0, 1, 0.9f));
            Assert.AreEqual(1, RecordedRules.NextTake(0, 2, float.NaN));
            Assert.AreEqual(0.97f, RecordedRules.Pitch(0f), 1e-5f);
            Assert.AreEqual(1.03f, RecordedRules.Pitch(1f), 1e-5f);
            Assert.AreEqual(1f, RecordedRules.Pitch(0.5f), 1e-5f);
        }

        [Test]
        public void NoListMeansNoSearch()
        {
            foreach (string index in new[] { null, "", "# nothing here yet\n" })
            {
                FakeFolder folder = new FakeFolder { Index = index };
                RecordedSounds.Use(folder);
                Assert.IsFalse(RecordedSounds.Has("UIClick"));
                Assert.IsNull(RecordedSounds.Clip("UIClick"));
                Assert.IsNull(RecordedSounds.Clip("Battle Light Ember 1"));
                Assert.AreEqual(1f, RecordedSounds.Level("UIClick"));
                Assert.IsNull(RecordedSounds.Vary(null));
                Assert.AreEqual(1, folder.Texts, "only the list itself is asked for, once");
                Assert.AreEqual(0, folder.Clips, "no file is searched for");
                Assert.AreEqual(0, folder.Laters);
                Assert.AreEqual(1, folder.Lines, "one calm line in the log");
            }
        }

        [Test]
        public void AListWithoutItsFilesCountsAsEmpty()
        {
            FakeFolder folder = new FakeFolder { Index = "uiclick 1 0.05\nroar 2 1.2\nstep_1 3 0.2\nstep_2 3 0.2\nstep_3 3 0.2\n" };
            RecordedSounds.Use(folder);
            Assert.LessOrEqual(folder.Clips, RecordedRules.MostMisses);
            int asked = folder.Clips;
            Assert.IsFalse(RecordedSounds.Has("Roar"));
            Assert.IsNull(RecordedSounds.Clip("Roar"));
            Assert.IsNull(RecordedSounds.Clip("Step 1"));
            Assert.AreEqual(asked, folder.Clips, "no further search");
            Assert.AreEqual(1, folder.Lines);
        }

        [Test]
        public void OnlyTheThreeFoldersGetTheirSettings()
        {
            Assert.AreEqual(SoundFolder.Effects, SoundFileRules.FolderOf("Assets/NeonSyndicate/Resources/Sound/Effects/step_1.ogg"));
            Assert.AreEqual(SoundFolder.Voices, SoundFileRules.FolderOf("Assets\\NeonSyndicate\\Resources\\Sound\\Voices\\malik_1.ogg"));
            Assert.AreEqual(SoundFolder.Music, SoundFileRules.FolderOf("Assets/NeonSyndicate/Resources/Sound/Music/street.ogg"));
            Assert.AreEqual(SoundFolder.None, SoundFileRules.FolderOf("Assets/NeonSyndicate/Resources/Sound/other.ogg"));
            Assert.AreEqual(SoundFolder.None, SoundFileRules.FolderOf("Assets/Else/Sound/Effects/step_1.ogg"));
            Assert.AreEqual(SoundFolder.None, SoundFileRules.FolderOf(null));
            Assert.AreEqual("step_1", SoundFileRules.SlugOf("Assets/X/step_1__3.ogg"));
            Assert.AreEqual("step_1", SoundFileRules.SlugOf("step_1.ogg"));
            SoundFilePlan quick = SoundFileRules.Plan(SoundFolder.Effects, 0.4f, false), loop = SoundFileRules.Plan(SoundFolder.Effects, 0.9f, true), far = SoundFileRules.Plan(SoundFolder.Effects, 4f, false);
            Assert.IsTrue(quick.Mono && quick.Quick && !quick.Streamed && !quick.Later);
            Assert.IsTrue(loop.Mono && !loop.Quick && !loop.Streamed);
            Assert.IsTrue(!far.Quick);
            SoundFilePlan voice = SoundFileRules.Plan(SoundFolder.Voices, 3f, false), music = SoundFileRules.Plan(SoundFolder.Music, 180f, true);
            Assert.IsTrue(voice.Mono && voice.Later && !voice.Quick && !voice.Streamed);
            Assert.IsTrue(!music.Mono && music.Streamed && !music.Quick);
            Assert.AreEqual(0.6f, voice.Quality, 1e-5f);
            Assert.AreEqual(0.65f, music.Quality, 1e-5f);
        }

        [Test]
        public void TheLengthOfAnOggIsReadFromItsPages()
        {
            byte[] file = new byte[200];
            Page(file, 0, 0);
            byte[] head = { 1, (byte)'v', (byte)'o', (byte)'r', (byte)'b', (byte)'i', (byte)'s', 0, 0, 0, 0, 2 };
            Array.Copy(head, 0, file, 28, head.Length);
            Array.Copy(BitConverter.GetBytes(44100u), 0, file, 40, 4);
            Page(file, 120, 44100 * 3);
            float seconds;
            int channels;
            Assert.IsTrue(SoundFileRules.ReadOgg(file, out seconds, out channels));
            Assert.AreEqual(3f, seconds, 1e-4f);
            Assert.AreEqual(2, channels);
            Assert.IsFalse(SoundFileRules.ReadOgg(new byte[300], out seconds, out channels));
            Assert.IsFalse(SoundFileRules.ReadOgg(null, out seconds, out channels));
        }

        private static void Page(byte[] file, int at, long samples)
        {
            file[at] = (byte)'O';
            file[at + 1] = (byte)'g';
            file[at + 2] = (byte)'g';
            file[at + 3] = (byte)'S';
            Array.Copy(BitConverter.GetBytes(samples), 0, file, at + 6, 8);
            file[at + 26] = 1;
        }

        [Test]
        public void EveryBankHasASoundForEveryId()
        {
            List<MadeSound> all = SoundCatalogue.All();
            Assert.Greater(all.Count, 600);
            HashSet<string> slugs = new HashSet<string>();
            foreach (MadeSound s in all)
            {
                Assert.IsTrue(slugs.Add(s.Slug), "two sounds with one file name: " + s.Name);
                Assert.IsFalse(RecordedRules.IsFileName(s.Name), "a made sound must not look like a file: " + s.Name);
                Assert.IsTrue(RecordedRules.IsFileName(s.Slug), s.Name);
                Assert.IsFalse(s.Slug.Contains(RecordedRules.TakeMark), s.Name);
                Assert.IsNotNull(s.Make, s.Name);
            }
        }

        [Test]
        public void EverySoundCanBeMade()
        {
            foreach (MadeSound s in SoundCatalogue.All())
            {
                float[] b = s.Make();
                Assert.IsNotNull(b, s.Name);
                Assert.Greater(b.Length, s.Rate / 100, s.Name);
                float peak = 0f;
                for (int i = 0; i < b.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(b[i]));
                Assert.Greater(peak, 0.001f, s.Name + " is silent");
                Assert.IsFalse(float.IsNaN(peak) || float.IsInfinity(peak), s.Name);
            }
        }

        [Test]
        [Category("NeedsEngine")]
        public void EveryBankStillGetsAClip()
        {
            RecordedSounds.Use(new FakeFolder());
            foreach (MadeSound s in SoundCatalogue.All())
            {
                AudioClip clip = RecordedSounds.ClipOrMade(s.Name, s.Make, s.Rate);
                Assert.IsNotNull(clip, s.Name);
                Assert.Greater(clip.samples, 0, s.Name);
                Assert.IsFalse(RecordedSounds.IsRecorded(clip));
                Assert.AreSame(clip, RecordedSounds.Vary(clip));
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }
    }
}
