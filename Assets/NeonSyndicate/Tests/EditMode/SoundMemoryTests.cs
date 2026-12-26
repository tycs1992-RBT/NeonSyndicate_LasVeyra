using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The settings page "Sounds": what was heard, in which order it stands there, and what stays switched off.</summary>
    public sealed class SoundMemoryTests
    {
        /// <summary>A folder with a list but no files, that keeps the switched off names like the real one.</summary>
        private sealed class Keeper : RecordedSource
        {
            public string Saved = "";
            public int Saves;
            public bool Pause;
            public override string Text(string path)
            {
                return path.EndsWith("words", StringComparison.Ordinal) ? "# name, tab, words\nstep\tFootsteps on every ground\n" : "step_1 1 0.2\n";
            }
            public override AudioClip Clip(string path) { return null; }
            public override void Later(string path, Action<AudioClip> done) { }
            public override void Say(string line) { }
            public override string Kept() { return Saved; }
            public override void Keep(string names) { Saved = names; Saves++; }
            public override bool Still { get { return Pause; } }
        }

        [TearDown]
        public void Forget() { RecordedSounds.ResetStatics(); }

        [Test]
        public void AllVersionsOfASoundShareOneName()
        {
            Assert.AreEqual("step", SoundMemory.Family("step_12"));
            Assert.AreEqual("place_shrine", SoundMemory.Family("place_shrine_0"));
            Assert.AreEqual("step", SoundMemory.Family("step_1__2"));
            Assert.AreEqual("battle_hit_ember", SoundMemory.Family("battle_hit_ember"));
            Assert.AreEqual("town_pass", SoundMemory.Family("town_pass3"));
            Assert.AreEqual("place_objbreak", SoundMemory.Family("place_objbreak2__3"));
            Assert.AreEqual("enginev8", SoundMemory.Family("enginev8"));
            Assert.AreEqual("a_1b", SoundMemory.Family("a_1b"));
            Assert.AreEqual("12", SoundMemory.Family("12"));
            Assert.AreEqual("a_b", SoundMemory.Family("a_b_1_2"));
            Assert.AreEqual("", SoundMemory.Family(null));
        }

        [Test]
        public void TheLastOneStandsOnTopAndTheMenusAtTheEnd()
        {
            SoundMemory m = new SoundMemory();
            m.Heard("roar", "roar", 3f, false);
            m.Heard("uiclick", "uiclick", 9f, true);
            m.Heard("step", "step_4", 5f, false);
            m.Heard("roar", "roar", 7f, false);
            List<HeardSound> rows = m.Rows();
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("roar", rows[0].Name);
            Assert.AreEqual(2, rows[0].Times);
            Assert.AreEqual("step", rows[1].Name);
            Assert.AreEqual("step_4", rows[1].Last, "exactly this version can be heard again");
            Assert.AreEqual("uiclick", rows[2].Name);
        }

        [Test]
        public void AMenuDoesNotMoveASoundOfTheGame()
        {
            SoundMemory m = new SoundMemory();
            m.Heard("uiclick", "uiclick", 2f, false);
            m.Heard("roar", "roar", 3f, false);
            for (int i = 0; i < 10; i++) m.Heard("uiclick", "uiclick", 4f, true);
            List<HeardSound> rows = m.Rows();
            Assert.AreEqual("roar", rows[0].Name);
            Assert.AreEqual(1, rows[1].Times);
            Assert.IsFalse(rows[1].InMenu);
            m.Heard("uiback", "uiback", 4f, true);
            m.Heard("uiback", "uiback", 6f, false);
            Assert.AreEqual("uiback", m.Rows()[0].Name, "heard in the game later, it belongs to the game");
        }

        [Test]
        public void TheOldestMakesRoom()
        {
            SoundMemory m = new SoundMemory();
            for (int i = 0; i < SoundMemory.Most + 15; i++) m.Heard("sound" + i, "", i, false);
            List<HeardSound> rows = m.Rows();
            Assert.AreEqual(SoundMemory.Most, rows.Count);
            Assert.AreEqual("sound" + (SoundMemory.Most + 14), rows[0].Name);
            Assert.AreEqual("sound15", rows[rows.Count - 1].Name);
        }

        [Test]
        public void SwitchedOffNamesComeBackFromTheirText()
        {
            SoundMemory m = new SoundMemory();
            Assert.IsTrue(m.Set("step", false));
            Assert.IsFalse(m.Set("step", false), "off already");
            Assert.IsTrue(m.Set("music:fight_1", false));
            Assert.IsTrue(m.Set("roar", false));
            Assert.IsTrue(m.Set("roar", true));
            Assert.IsFalse(m.Set("a,b", false), "a comma parts the names");
            Assert.AreEqual("music:fight_1,step", m.Write());
            SoundMemory next = new SoundMemory();
            next.Read(m.Write());
            Assert.AreEqual(2, next.OffCount);
            Assert.IsTrue(next.IsOff("step") && next.IsOff("music:fight_1"));
            Assert.IsFalse(next.IsOff("roar"));
            next.Read(" , step ,,");
            Assert.AreEqual("step", next.Write());
            next.Read(null);
            Assert.AreEqual(0, next.OffCount);
        }

        [Test]
        public void ANameWithoutWordsIsStillReadable()
        {
            Assert.AreEqual("Battle hit ember", SoundMemory.Words("battle_hit_ember"));
            Assert.AreEqual("Music: fight 1", SoundMemory.Words("music:fight_1"));
            Assert.AreEqual("", SoundMemory.Words(null));
            Dictionary<string, string> words = SoundMemory.ReadWords("# a remark\tx\nstep\tFootsteps\r\nbroken row\n\tno name\nroar\t\n");
            Assert.AreEqual(1, words.Count);
            Assert.AreEqual("Footsteps", words["step"]);
            Assert.AreEqual(0, SoundMemory.ReadWords(null).Count);
        }

        [Test]
        public void TheSwitchIsKeptForTheNextStart()
        {
            Keeper pc = new Keeper();
            RecordedSounds.Use(pc);
            RecordedSounds.Switch("step", false);
            RecordedSounds.Switch("step", false);
            Assert.AreEqual("step", pc.Saved);
            Assert.AreEqual(1, pc.Saves);
            RecordedSounds.Use(pc);
            Assert.IsTrue(RecordedSounds.Memory.IsOff("step"), "after a restart it is still off");
            List<SoundRow> rows = RecordedSounds.Page(true);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("Footsteps on every ground", rows[0].Words);
            Assert.IsFalse(rows[0].On);
            Assert.IsTrue(rows[0].Again);
            RecordedSounds.Switch("music:fight_1", false);
            Assert.IsFalse(RecordedSounds.Page(true)[0].Again, "the title screen has its own music");
            pc.Pause = true;
            Assert.IsTrue(RecordedSounds.Page(true)[0].Again);
            Assert.AreEqual("music:fight_1,step", pc.Saved);
            RecordedSounds.AllOn();
            Assert.AreEqual("", pc.Saved);
            Assert.AreEqual(0, RecordedSounds.Page(true).Count);
        }

        [Test]
        [Category("NeedsEngine")]
        public void EveryListedSoundAndPieceHasPlainWords()
        {
            TextAsset index = Resources.Load<TextAsset>(RecordedRules.Folder + "index"), words = Resources.Load<TextAsset>(RecordedRules.Folder + "words"), music = Resources.Load<TextAsset>(TuneBook.Table);
            Assert.IsNotNull(index);
            Assert.IsNotNull(words, "Effects/words.txt, written by tools/sound/sound_words.py");
            Dictionary<string, string> say = SoundMemory.ReadWords(words.text);
            foreach (string slug in RecordedRules.ReadIndex(index.text).Keys) Assert.IsTrue(say.ContainsKey(SoundMemory.Family(slug)), slug);
            foreach (TuneTrack t in TuneBook.Read(music.text).Tracks) Assert.IsTrue(say.ContainsKey(SoundMemory.MusicHead + t.File), t.File);
            foreach (KeyValuePair<string, string> pair in say) Assert.That(pair.Value.Length, Is.InRange(3, 80), pair.Key);
        }

        [Test]
        public void ThePageFitsBothScreens()
        {
            // The pause menu is 1800 wide, the settings of the title screen 1040.
            Assert.AreEqual(2, SoundsPageRules.Columns(1720f));
            Assert.AreEqual(1, SoundsPageRules.Columns(960f));
            Assert.AreEqual(840f, SoundsPageRules.ColumnWidth(1720f), 0.01f);
            Assert.AreEqual(960f, SoundsPageRules.ColumnWidth(960f), 0.01f);
            Assert.AreEqual(10, SoundsPageRules.Rows(490f));
            Assert.AreEqual(1, SoundsPageRules.Rows(3f));
            Assert.AreEqual(1, SoundsPageRules.Leaves(0, 20));
            Assert.AreEqual(1, SoundsPageRules.Leaves(20, 20));
            Assert.AreEqual(3, SoundsPageRules.Leaves(41, 20));
            Assert.AreEqual("now", SoundsPageRules.When(50f, 20f, 1, true));
            Assert.AreEqual("now, 4 times", SoundsPageRules.When(50f, 49.8f, 4, false));
            Assert.AreEqual("30 s ago, 2 times", SoundsPageRules.When(50f, 20f, 2, false));
            Assert.AreEqual("1 s ago", SoundsPageRules.When(50f, 49.4f, 1, false));
            Assert.AreEqual("3 min ago", SoundsPageRules.When(200f, 20f, 1, false));
        }
    }
}
