using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Whole evenings of music with silent decks: what is heard when, how long it is quiet, and how a fight comes and goes.</summary>
    public class TuneMindTests
    {
        private const float Dt = 0.05f;

        /// <summary>A deck that makes no sound but keeps time like the real one.</summary>
        private sealed class Silent : ITuneDeck
        {
            public float Length = 100f, OpensIn = 0.4f;
            public HashSet<string> Gone;
            public List<string> Asked = new List<string>();
            private TuneTrack _track;
            private float _open, _fade, _goal, _seconds = 1f, _from;
            private bool _tail, _loop, _hold, _runs;

            public string File { get { return _track != null ? _track.File : ""; } }
            public bool Empty { get { return _track == null; } }
            public bool Ready { get; private set; }
            public bool Sounds { get { return _runs; } }
            public bool Going { get { return _runs && _goal > 0f; } }
            public float At { get; private set; }
            public string Role { get; set; } = "";
            public int Worth { get; set; }
            public float Fade { get { return _runs ? _fade : 0f; } }

            public bool Take(TuneTrack track, float from, bool tail)
            {
                Close();
                _track = track;
                _from = from;
                _tail = tail;
                _open = OpensIn;
                Asked.Add(track.File);
                return true;
            }

            public void Go(float fadeIn, bool loop) { _goal = 1f; _seconds = fadeIn; _loop = loop; _hold = false; if (Ready) _runs = true; }

            public void Leave(float fadeOut, bool hold)
            {
                if (!_runs) { if (!hold) Close(); return; }
                _goal = 0f;
                _seconds = fadeOut;
                _hold = hold;
            }

            public void Close() { _track = null; Ready = _runs = false; _fade = _goal = 0f; }

            public void Step(float dt)
            {
                if (_track == null) return;
                if (!Ready)
                {
                    _open -= dt;
                    if (_open > 0f) return;
                    if (Gone.Contains("not here " + _track.File)) { Gone.Add(_track.File); Close(); return; }
                    Ready = true;
                    At = _tail ? TuneRules.CloseFrom(_track, Length) : _from;
                    _runs = _goal > 0f;
                    return;
                }
                if (!_runs) return;
                At += dt;
                _fade = Mathf.MoveTowards(_fade, _goal, dt / _seconds);
                if (_goal <= 0f && _fade <= 0f) { if (_hold) _runs = false; else Close(); return; }
                if (At < TuneRules.StopAt(_track, Length)) return;
                if (_loop) At = _track.Start; else Close();
            }
        }

        /// <summary>One evening: two decks, the brain and a clock.</summary>
        private sealed class Evening
        {
            public readonly HashSet<string> Gone = new HashSet<string>();
            public readonly Silent A, B;
            public readonly TuneMind Mind;
            public TuneScene Scene = new TuneScene { Place = "day" };

            public Evening(string table, int seed = 7)
            {
                A = new Silent { Gone = Gone };
                B = new Silent { Gone = Gone };
                Mind = new TuneMind(A, B, TuneBook.Read(table), Gone, seed);
            }

            public void Run(float seconds) { for (float t = 0f; t < seconds; t += Dt) Frame(); }

            public void Frame()
            {
                Mind.Step(Dt, Scene);
                A.Step(Dt);
                B.Step(Dt);
            }

            /// <summary>How loud a role is now, 0 to 1.</summary>
            public float Loud(string role) { return Mathf.Max(A.Role == role ? A.Fade : 0f, B.Role == role ? B.Fade : 0f); }

            public string Heard { get { return Mind.Main != null && Mind.Main.Going ? Mind.Main.File : ""; } }

            /// <summary>Seconds until something is so, or -1.</summary>
            public float Until(System.Func<bool> so, float most)
            {
                for (float t = 0f; t < most; t += Dt) { if (so()) return t; Frame(); }
                return -1f;
            }
        }

        private const string Table = "d1|day\nd2|day\nd3|day\nn1|night\nf1|frost\nf2|frost\nw1|wilds\nw2|wilds\nv1|veil\na1|fight\na2|fight\nb1|fight_big\nc1|boss\ne1|breach\nt1|title\nz1|victory\nz2|defeat";

        // ------------------------------------------------------------------ the settings page "Sounds"

        /// <summary>What TuneClips.Switch does: the piece counts as missing, and the deck that plays it is closed from outside.</summary>
        private static void SwitchOff(Evening e, string file)
        {
            e.Gone.Add(file);
            e.Gone.Add("not here " + file);
            if (e.A.File == file) e.A.Close();
            if (e.B.File == file) e.B.Close();
        }

        [Test]
        public void APieceThatIsSwitchedOffInAFightMakesWayForAnother()
        {
            foreach (int seed in new[] { 7, 8, 9, 10 })
            {
                Evening e = new Evening(Table, seed);
                e.Run(20f);
                e.Scene.Fight = true;
                Assert.That(e.Until(() => e.Heard.StartsWith("a"), 20f), Is.GreaterThanOrEqualTo(0f));
                List<string> off = new List<string>();
                while (off.Count < 12 && e.Until(() => e.Heard.Length > 0, 10f) >= 0f)
                {
                    Assert.That(off, Does.Not.Contain(e.Heard), "what is off stays off");
                    off.Add(e.Heard);
                    SwitchOff(e, e.Heard);
                }
                Assert.That(off.GetRange(0, 2), Is.EquivalentTo(new[] { "a1", "a2" }), "the other fight piece takes its turn first");
                Assert.That(off.Count, Is.LessThan(12));
                e.Run(60f);
                Assert.That(e.Heard, Is.Empty, "none is left, so the fight has no music");
                e.Scene.Fight = false;
                Assert.That(e.Until(() => e.Heard.StartsWith("d"), 400f), Is.GreaterThanOrEqualTo(0f), "and the calm pieces go on");
            }
        }

        [Test]
        public void ACalmPieceThatIsSwitchedOffNeverComesBack()
        {
            Evening e = new Evening(Table);
            e.Until(() => e.Heard.Length > 0, 30f);
            string first = e.Heard;
            SwitchOff(e, first);
            for (float t = 0f; t < 3000f; t += Dt)
            {
                e.Frame();
                Assert.That(e.Heard, Is.Not.EqualTo(first));
            }
            Assert.That(e.Until(() => e.Heard.Length > 0, 400f), Is.GreaterThanOrEqualTo(0f));
        }

        // ------------------------------------------------------------------ calm

        [Test]
        public void AnEveningOfCalmPiecesWithTheWorldBetweenThem()
        {
            Evening e = new Evening(Table);
            Assert.That(e.Until(() => e.Heard.Length > 0, 30f), Is.InRange(3f, 12f), "the first piece comes soon");
            string last = "";
            HashSet<string> all = new HashSet<string>();
            for (int i = 0; i < 40; i++)
            {
                Assert.That(e.Heard, Is.Not.EqualTo(last), "never the same piece twice in a row");
                Assert.That(e.Mind.Role, Is.EqualTo("day"));
                last = e.Heard;
                all.Add(last);
                Assert.That(e.Until(() => e.Heard.Length == 0, 200f), Is.InRange(95f, 101f), "a piece is heard to its end");
                Assert.That(e.Until(() => e.Heard.Length > 0, 400f), Is.InRange(89.5f, 201.5f), "then only the world");
            }
            Assert.That(all, Is.SupersetOf(new[] { "d1", "d2", "d3" }));
        }

        [Test]
        public void TheOnlyPieceOfALandLeavesEverySecondTurnToTheWorld()
        {
            Evening e = new Evening("v1|veil");
            e.Scene.Place = "veil";
            for (int i = 0; i < 6; i++)
            {
                Assert.That(e.Until(() => e.Heard == "v1", 500f), i == 0 ? Is.InRange(0f, 12f) : Is.InRange(179f, 403f));
                e.Until(() => e.Heard.Length == 0, 200f);
            }
        }

        [Test]
        public void AnotherLandLetsThePieceGoTheHourDoesNot()
        {
            Evening e = new Evening(Table);
            e.Until(() => e.Heard.Length > 0, 30f);
            e.Scene.Place = "night";
            e.Run(20f);
            Assert.That(e.Heard, Is.Not.Empty, "dusk cuts nothing short");
            e.Scene.Place = "frost";
            e.Run(5f);
            Assert.That(e.Heard, Is.Not.Empty, "a few steps over the border change nothing");
            e.Run(10f);
            Assert.That(e.Loud("day"), Is.EqualTo(0f));
            e.Until(() => e.Heard.Length > 0, 200f);
            Assert.That(e.Heard, Does.StartWith("f"));
            // Up and down the border every half minute: never more than one start in a minute and a half.
            int starts = 0;
            string before = e.Heard;
            for (int i = 0; i < 30; i++)
            {
                e.Scene.Place = i % 2 == 0 ? "wilds" : "frost";
                for (float t = 0f; t < 30f; t += Dt)
                {
                    e.Frame();
                    if (e.Heard.Length > 0 && e.Heard != before) starts++;
                    before = e.Heard;
                }
            }
            Assert.That(starts, Is.InRange(1, 11));
        }

        [Test]
        public void AShortInterruptionHoldsThePieceALongOneEndsIt()
        {
            Evening e = new Evening(Table);
            e.Until(() => e.Heard.Length > 0, 30f);
            string piece = e.Heard;
            e.Run(20f);
            float at = e.Mind.Main.At;
            e.Scene.Quiet = FootQuiet.Vehicle;
            e.Run(12f);
            Assert.That(e.Loud("day"), Is.EqualTo(0f), "silent on the ride");
            e.Scene.Quiet = FootQuiet.None;
            e.Run(1f);
            Assert.That(e.Heard, Is.EqualTo(piece), "it goes on");
            Assert.That(e.Mind.Main.At, Is.InRange(at, at + 4f), "where it stopped");
            e.Scene.Quiet = FootQuiet.Vehicle;
            e.Run(60f);
            Assert.That(e.A.Empty && e.B.Empty, Is.True, "a long ride keeps nothing open");
            e.Scene.Quiet = FootQuiet.None;
            Assert.That(e.Until(() => e.Heard.Length > 0, 300f), Is.GreaterThan(5f), "and not at once when he gets off");
        }

        // ------------------------------------------------------------------ fights

        [Test]
        public void AFightIsThereAtOnceAndLeavesSlowly()
        {
            Evening e = new Evening(Table);
            e.Until(() => e.Heard.Length > 0, 30f);
            e.Run(10f);
            Assert.That(e.A.Asked.Count + e.B.Asked.Count, Is.EqualTo(2), "one calm piece and the fight piece of the place are open");
            e.Scene.Fight = true;
            e.Frame();
            Assert.That(e.Mind.Role, Is.EqualTo("fight"), "it stood ready, nothing is read in this frame");
            Assert.That(e.A.Asked.Count + e.B.Asked.Count, Is.EqualTo(2));
            Assert.That(e.Until(() => e.Loud("fight") >= 0.99f, 5f), Is.LessThanOrEqualTo(0.6f));
            e.Run(30f);
            Assert.That(e.Loud("day"), Is.EqualTo(0f));
            e.Scene.Fight = false;
            Assert.That(e.Until(() => e.Loud("fight") <= 0f, 20f), Is.InRange(3.8f, 4.3f));
            Assert.That(e.Until(() => e.Heard.Length > 0, 400f), Is.InRange(50f, 121f), "calm music does not start again at once");
            Assert.That(e.Mind.Role, Is.EqualTo("day"));
        }

        [Test]
        public void AFightPieceGoesOnWhereItStoppedForAWhile()
        {
            Evening e = new Evening(Table);
            e.Run(3f);
            e.Scene.Fight = true;
            e.Run(30f);
            string piece = e.Heard;
            e.Scene.Fight = false;
            e.Run(1f);
            float at = Mathf.Max(e.A.Fade > 0f ? e.A.At : 0f, e.B.Fade > 0f ? e.B.At : 0f);
            e.Run(60f);
            e.Scene.Fight = true;
            e.Frame();
            Assert.That(e.Heard, Is.EqualTo(piece));
            Assert.That(e.Mind.Main.At, Is.InRange(at, at + 4f), "the same bar, not the beginning");
            e.Run(10f);
            e.Scene.Fight = false;
            e.Run(120f);
            e.Scene.Fight = true;
            e.Run(1f);
            Assert.That(e.Heard, Is.Not.EqualTo(piece).And.Not.Empty, "much later it is another one");
            Assert.That(e.Mind.Main.At, Is.LessThan(2f), "from its beginning");
        }

        [Test]
        public void ABossTakesOverAndHisFallHasAClosing()
        {
            Evening e = new Evening(Table);
            e.Run(3f);
            e.Scene.Fight = true;
            e.Run(8f);
            e.Scene.BossNear = true;
            e.Run(2f);
            e.Scene.Boss = true;
            e.Run(0.1f);
            Assert.That(e.Mind.Role, Is.EqualTo("boss"));
            Assert.That(e.Heard, Is.EqualTo("c1"));
            e.Run(20f);
            e.Scene.Fight = e.Scene.Boss = e.Scene.BossNear = false;
            e.Mind.CloseWith("victory");
            Assert.That(e.Until(() => e.Heard == "z1", 3f), Is.InRange(0f, 0.2f), "the closing stood ready");
            Assert.That(e.Until(() => e.Heard.Length == 0, 30f), Is.LessThanOrEqualTo(6.1f), "the last bars only");
            Assert.That(e.Until(() => e.Heard.Length > 0, 400f), Is.GreaterThan(50f));
        }

        [Test]
        public void ACommonFightHasNoClosingAndALateOneIsLeftOut()
        {
            Evening e = new Evening(Table);
            e.Run(3f);
            e.Scene.Fight = true;
            e.Run(8f);
            e.Scene.Fight = false;
            for (float t = 0f; t < 40f; t += Dt) { e.Frame(); Assert.That(e.Mind.Now, Is.Not.EqualTo(TuneMind.Use.Closing)); }
            e.A.OpensIn = e.B.OpensIn = 6f;
            e.Mind.CloseWith("victory");
            for (float t = 0f; t < 20f; t += Dt) { e.Frame(); Assert.That(e.Mind.Now, Is.Not.EqualTo(TuneMind.Use.Closing), "a closing after six seconds belongs to nothing"); }
        }

        [Test]
        public void DefeatIsHeardOnceWhileEverythingElseIsQuiet()
        {
            Evening e = new Evening(Table);
            e.Run(3f);
            e.Scene.Fight = true;
            e.Run(5f);
            e.Scene.Fight = false;
            e.Scene.Quiet = FootQuiet.NotPlaying;
            e.Mind.CloseWith("defeat");
            Assert.That(e.Until(() => e.Heard == "z2", 3f), Is.InRange(0f, 1f));
            e.Run(8f);
            Assert.That(e.Heard, Is.Empty);
            e.Run(60f);
            Assert.That(e.Heard, Is.Empty);
        }

        // ------------------------------------------------------------------ the title, and no files

        [Test]
        public void TheTitlePlaysOnUntilTheGameBegins()
        {
            Evening e = new Evening(Table);
            e.Scene = new TuneScene { Title = true, Quiet = FootQuiet.NotPlaying, Place = "day" };
            Assert.That(e.Until(() => e.Heard == "t1", 5f), Is.InRange(0f, 1f));
            e.Run(400f);
            Assert.That(e.Heard, Is.EqualTo("t1"), "it begins again by itself");
            e.Scene.Title = false;
            e.Run(3f);
            Assert.That(e.Loud("title"), Is.EqualTo(0f));
            e.Mind.Begin();
            e.Scene.Quiet = FootQuiet.None;
            Assert.That(e.Until(() => e.Heard.StartsWith("d"), 60f), Is.InRange(3f, 12f));
        }

        [Test]
        public void WithoutFilesItIsSilentAndAsksForEachOnlyOnce()
        {
            Evening none = new Evening("");
            none.Run(600f);
            none.Scene.Fight = true;
            none.Run(30f);
            Assert.That(none.A.Asked.Count + none.B.Asked.Count, Is.EqualTo(0));

            Evening e = new Evening(Table);
            foreach (string line in Table.Split('\n')) e.Gone.Add("not here " + line.Split('|')[0]);
            for (int k = 0; k < 6; k++)
            {
                e.Scene.Fight = k % 2 == 1;
                e.Scene.Boss = k == 3;
                e.Run(300f);
                Assert.That(e.Heard, Is.Empty);
            }
            List<string> asked = new List<string>(e.A.Asked);
            asked.AddRange(e.B.Asked);
            Assert.That(asked, Is.Unique, "a missing file is asked for once");
        }

        [Test]
        public void SomeFilesAreEnough()
        {
            // The town and one fight piece are there, the rest is not: every scene has a piece or silence, and nothing hangs.
            Evening e = new Evening(Table);
            foreach (string file in new[] { "d2", "d3", "f1", "f2", "w1", "w2", "v1", "a1", "b1", "c1", "e1", "t1", "z1", "z2" }) e.Gone.Add("not here " + file);
            Assert.That(e.Until(() => e.Heard == "d1", 60f), Is.InRange(0f, 20f));
            e.Scene.Fight = true;
            Assert.That(e.Until(() => e.Heard == "a2", 10f), Is.InRange(0f, 3f));
            e.Scene.Boss = true;
            Assert.That(e.Until(() => e.Mind.Role == "boss" && e.Heard == "a2", 10f), Is.InRange(0f, 4f), "the boss borrows the fight piece");
            e.Scene.Fight = e.Scene.Boss = false;
            e.Mind.CloseWith("victory");
            e.Run(6f);
            Assert.That(e.Heard, Is.Empty);
        }

        [TestCase(FootQuiet.Vehicle)]
        [TestCase(FootQuiet.OtherMusic)]
        public void AClosingNeverPlaysOverTheRadioOrAStoryScene(FootQuiet quiet)
        {
            Evening e = new Evening(Table);
            e.Run(3f);
            e.Scene.Quiet = quiet;
            e.Run(6f);
            e.Mind.CloseWith("victory");
            for (float t = 0f; t < 8f; t += Dt) { e.Frame(); Assert.That(e.Mind.Now, Is.Not.EqualTo(TuneMind.Use.Closing)); }
            // Out of the car again: it is over and does not come late.
            e.Scene.Quiet = FootQuiet.None;
            for (float t = 0f; t < 8f; t += Dt) { e.Frame(); Assert.That(e.Mind.Now, Is.Not.EqualTo(TuneMind.Use.Closing), "a late closing"); }
        }
    }
}
