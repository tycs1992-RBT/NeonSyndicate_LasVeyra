using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>Who speaks with which voice: everybody of the story and the quests has one, and no two people who talk share it.</summary>
    public sealed class SpeechCastTests
    {
        // People who speak in quests and events without a voice of their own. Everybody else there must be in the cast.
        private static readonly string[] Unnamed =
        {
            "A man's voice", "A woman's voice", "Baker", "Chess Player", "Echo of a Stranger", "Hitchhiker", "Lost Surveyor", "Night Courier", "Receiver A", "Receiver Log",
            "Seat Nineteen", "Someone's Echo", "Street Magician", "Tea Seller", "Workshop Log", "Wounded Warden"
        };

        private static VoiceBody Body(bool female, int seed = 0) { return new VoiceBody { Known = true, Female = female, Seed = seed }; }

        // ------------------------------------------------------------------ names

        [Test]
        public void NamesTellHowAVoiceComes()
        {
            Assert.AreEqual(VoiceWay.Radio, SpeechCast.Of("Ion Solane (radio)").Way);
            Assert.AreEqual(VoiceWay.Phone, SpeechCast.Of("Mara (phone)").Way);
            Assert.AreEqual(SpeechCast.Of("Mara Solane").Id, SpeechCast.Of("Mara (phone)").Id, "the same Mara");
            Assert.AreEqual(VoiceWay.Phone, SpeechCast.Of("Jax Calder", new VoiceBody(), true).Way, "a call from the phone page");
            Assert.AreEqual(VoiceWay.Radio, SpeechCast.Of("Police Scanner").Way);
            Assert.AreEqual(VoiceWay.Record, SpeechCast.Of("Workshop Log").Way);
            Assert.AreEqual(VoiceWay.Eerie, SpeechCast.Of("Shard Warden").Way);
            Assert.AreEqual(VoiceWay.Eerie, SpeechCast.Of("A Hollow").Way);
            Assert.AreEqual(VoiceWay.Eerie, SpeechCast.Of("Stranger", new VoiceBody { Known = true, Creature = true }).Way);
            Assert.AreEqual(VoiceWay.Plain, SpeechCast.Of("DJ Hollow").Way, "a man with a stage name");
            Assert.AreEqual(VoiceWay.Plain, SpeechCast.Of("Roman Oldfield").Way);
            SpeechVoice letter = SpeechCast.Of("Harlan's letter");
            Assert.AreEqual("malik", letter.Id);
            Assert.IsTrue(letter.Quiet, "Malik reads to himself");
            Assert.IsTrue(SpeechCast.Remote("Ion Solane (radio)") && !SpeechCast.Remote("Ion Solane"));
        }

        [Test]
        public void EverybodyInTheCastHasAVoiceOfTheirOwn()
        {
            HashSet<string> ids = new HashSet<string>(SpeechCast.Strangers);
            Assert.AreEqual(9, ids.Count);
            foreach (string id in SpeechCast.Everybody)
            {
                Assert.IsTrue(ids.Add(id), id + " is there twice");
                Assert.That(id, Does.Match("^[a-z][a-z0-9_]*$"));
            }
            foreach (string who in new[] { "Malik", "Luma", "Nessa Vale", "Dante Rook", "Jax Calder", "Ion Solane", "Iris Moon", "Tamsin Reyes", "Corin Pell", "Officer Valez", "Mara Solane", "June Pyre" })
                Assert.IsTrue(SpeechCast.Named(who), who);
            Assert.IsFalse(SpeechCast.Named("Market seller"));
            Assert.IsFalse(SpeechCast.Named(null));
        }

        [Test]
        public void AStrangerSoundsLikeTheBodyOnTheScreenAndAlwaysTheSame()
        {
            foreach (string who in new[] { "Somebody new", "Traveller", "Walker", "Guest" })
            {
                for (int seed = 0; seed < 8; seed++)
                {
                    string man = SpeechCast.Of(who, Body(false, seed)).Id, woman = SpeechCast.Of(who, Body(true, seed)).Id;
                    Assert.That(man, Does.StartWith("man_"), who);
                    Assert.That(woman, Does.StartWith("woman_"), who);
                    Assert.AreEqual(man, SpeechCast.Of(who, Body(false, seed)).Id);
                    CollectionAssert.Contains(SpeechCast.Voices(who), man, "the lines are recorded in every voice that may say them");
                    CollectionAssert.Contains(SpeechCast.Voices(who), woman);
                }
            }
            Assert.AreEqual(6, SpeechCast.Voices("Guest").Length, "guests are many people");
            Assert.AreEqual("child_1", SpeechCast.Of("Child", Body(true)).Id);
            Assert.AreEqual("child_1", SpeechCast.Of("Somebody new", new VoiceBody { Known = true, Child = true }).Id);
            Assert.AreEqual("elder_man", SpeechCast.Of("Old neighbour", Body(false)).Id);
            Assert.AreEqual("elder_woman", SpeechCast.Of("Old neighbour", Body(true)).Id);
            Assert.That(SpeechCast.Of("Mother", Body(false)).Id, Does.StartWith("woman_"), "the word goes before the body");
            Assert.AreEqual("petra_holm", SpeechCast.Of("Petra Holm", Body(false)).Id, "her own voice");
            Assert.AreEqual("ion_solane", SpeechCast.Of("Ion Solane", Body(false)).Id, "the boy keeps his");
        }

        [Test]
        public void EveryStrangerHasNearVoicesToBorrow()
        {
            foreach (string id in SpeechCast.Strangers)
            {
                string[] near = SpeechCast.Instead(id);
                Assert.AreEqual(8, near.Length, id);
                CollectionAssert.AllItemsAreUnique(near);
                CollectionAssert.DoesNotContain(near, id);
                CollectionAssert.IsSubsetOf(near, SpeechCast.Strangers);
            }
            Assert.AreEqual(0, SpeechCast.Instead("malik").Length);
        }

        // ------------------------------------------------------------------ the game's own lines

        [Test]
        public void EverybodyOfTheQuestsAndEventsIsCast()
        {
            List<List<DialogueLine>> talks = Talks();
            Assert.Greater(talks.Count, 200);
            HashSet<string> missing = new HashSet<string>();
            foreach (List<DialogueLine> talk in talks)
                foreach (DialogueLine l in talk)
                {
                    SpeechVoice v = SpeechCast.Of(l.Speaker);
                    if (!v.Named && System.Array.IndexOf(Unnamed, l.Speaker) < 0) missing.Add(l.Speaker);
                }
            CollectionAssert.IsEmpty(missing, "a new person needs a row in SpeechCast.People.cs and in tools/sound/speech_voices.json");
        }

        [Test]
        public void NoTwoPeopleOfAConversationShareAVoice()
        {
            List<string> wrong = new List<string>();
            foreach (List<DialogueLine> talk in Talks()) Check(talk, wrong);
            CollectionAssert.IsEmpty(wrong);
        }

        [Test]
        public void TheStoryMissionsAreCastToo()
        {
            string folder = Path.Combine(Path.Combine(QuestTestData.ResourcesDir, ".."), "Scripts/Runtime/Gameplay");
            if (!Directory.Exists(folder)) Assert.Ignore("the sources are not here");
            List<string> wrong = new List<string>();
            HashSet<string> missing = new HashSet<string>();
            int talks = 0;
            foreach (string file in Directory.GetFiles(folder, "*.cs"))
            {
                string source = File.ReadAllText(file);
                foreach (string call in new[] { ".Talk(", ".Say(" })
                    for (int at = source.IndexOf(call, System.StringComparison.Ordinal); at >= 0; at = source.IndexOf(call, at + 1, System.StringComparison.Ordinal))
                    {
                        List<string> words = Arguments(source, at + call.Length);
                        List<DialogueLine> talk = new List<DialogueLine>();
                        // Name, line, name, line: a name that is not written out in the call is left to the collector.
                        for (int i = 0; i + 1 < words.Count; i += 2) if (words[i] != null) talk.Add(new DialogueLine { Speaker = words[i], Text = words[i + 1] ?? "" });
                        if (talk.Count == 0) continue;
                        talks++;
                        // A fare is a new face every time.
                        foreach (DialogueLine l in talk) if (l.Speaker != "Fare" && !SpeechCast.Named(l.Speaker)) missing.Add(l.Speaker + " (" + Path.GetFileName(file) + ")");
                        Check(talk, wrong);
                    }
            }
            Assert.Greater(talks, 40, "the reader found the conversations of the missions");
            CollectionAssert.IsEmpty(missing);
            CollectionAssert.IsEmpty(wrong);
        }

        [Test]
        public void TheVoiceToolKnowsEveryVoice()
        {
            string file = Path.Combine(QuestTestData.ResourcesDir, "../../../tools/sound/speech_voices.json");
            if (!File.Exists(file)) Assert.Ignore("the tools are not here");
            string table = File.ReadAllText(file);
            List<string> all = new List<string>(SpeechCast.Everybody);
            all.AddRange(SpeechCast.Strangers);
            foreach (string id in all) StringAssert.Contains("\"" + id + "\":", table);
        }

        // What "python tools/sound/speech_cast.py" prints: name, voice, way, all voices that may say its lines.
        private static readonly string[] Tools =
        {
            "Traveller|woman_3|plain|man_3 woman_3",
            "Market seller|man_2|plain|man_2 woman_2",
            "Neighbour|woman_1|plain|man_1 woman_1",
            "Old neighbour|elder_woman|plain|elder_man elder_woman",
            "Mother|woman_3|plain|woman_3",
            "Uncle|man_2|plain|man_2",
            "Child|child_1|plain|child_1",
            "Guest|woman_1|plain|man_1 man_2 man_3 woman_1 woman_2 woman_3",
            "Lamp keeper|elder_man|plain|elder_man elder_woman",
            "Workshop Log|man_3|record|man_3",
            "Harlan's letter|malik|plain|malik",
            "Mara (phone)|mara_solane|phone|mara_solane",
            "Someone's Echo|woman_2|eerie|man_2 woman_2",
            "Receiver A|woman_2|radio|woman_2",
        };

        [Test]
        public void TheToolsCastTheSameWay()
        {
            foreach (string row in Tools)
            {
                string[] r = row.Split('|');
                SpeechVoice v = SpeechCast.Of(r[0]);
                Assert.AreEqual(row, r[0] + "|" + v.Id + "|" + v.Way.ToString().ToLowerInvariant() + "|" + string.Join(" ", SpeechCast.Voices(r[0])));
            }
        }

        [Test]
        public void TheGameFindsEveryLineTheToolsCollected()
        {
            // The list stays on the computer that makes the recordings (tools/sound/speech_collect.py writes it).
            string file = null;
            foreach (string up in new[] { "../../../Builds/LookTools/sound/lines.tsv", "../../../../../LookTools/sound/lines.tsv" })
                if (file == null && File.Exists(Path.Combine(QuestTestData.ResourcesDir, up))) file = Path.Combine(QuestTestData.ResourcesDir, up);
            if (file == null) Assert.Ignore("no list of lines on this computer");
            string[] rows = File.ReadAllLines(file);
            Assert.Greater(rows.Length, 1000);
            System.Text.StringBuilder index = new System.Text.StringBuilder();
            for (int i = 1; i < rows.Length; i++) index.Append(rows[i], 0, 16).Append(' ').Append(10 + i).Append('\n');
            Assert.AreEqual(rows.Length - 1, SpokenLines.Read(index.ToString()), "every key once");
            List<string> wrong = new List<string>();
            for (int i = 1; i < rows.Length; i++)
            {
                string[] c = rows[i].Split('\t');
                string voice = c[1], who = c[3], text = c[4];
                VoiceBody body = new VoiceBody();
                // A stranger's line is recorded for each body that may say it.
                if (!SpeechCast.Named(who) && !SpeechCast.Remote(who)) body = new VoiceBody { Known = true, Female = voice.Contains("woman"), Elder = voice.StartsWith("elder"), Child = voice.StartsWith("child"), Seed = i };
                float seconds;
                string found = SpokenLines.Find(who, body, text, out seconds);
                bool crowd = SpeechCast.Voices(who).Length > 2;
                if (SpokenLines.Key(voice, text) != c[0] || found != voice && !(crowd && found.Substring(0, 3) == voice.Substring(0, 3))) wrong.Add(who + " as " + found + ", not " + voice + ": " + text);
                else if (!crowd && System.Math.Abs(seconds - (10 + i) * 0.1f) > 0.001f) wrong.Add(who + " gets another recording: " + text);
                if (LookWords.Shown(text) != c[7]) wrong.Add("on the screen: " + LookWords.Shown(text) + " / in the list: " + c[7]);
            }
            SpokenLines.ResetStatics();
            CollectionAssert.IsEmpty(wrong, "run tools/sound/speech_collect.py again");
        }

        // ------------------------------------------------------------------ help

        // Every conversation of the quests and the world events: the lines of one step.
        private static List<List<DialogueLine>> Talks()
        {
            List<List<DialogueLine>> all = new List<List<DialogueLine>>();
            List<string> errors = new List<string>();
            foreach (KeyValuePair<string, QuestFile> f in QuestTestData.Load<QuestFile>("Quests", errors, new QuestJsonTrace()))
                foreach (QuestDef q in f.Value.Quests)
                    foreach (QuestPhase p in q.Phases)
                        foreach (QuestStep s in p.Steps)
                            if (s.Lines != null && s.Lines.Count > 0) all.Add(s.Lines);
            foreach (KeyValuePair<string, EventFile> f in QuestTestData.Load<EventFile>("Events", errors, new QuestJsonTrace()))
                foreach (EventTemplate t in f.Value.Events)
                    if (t.Lines != null && t.Lines.Count > 0) all.Add(t.Lines);
            CollectionAssert.IsEmpty(errors);
            return all;
        }

        // Two different people in one conversation with one voice. Papers and voices in his head are Malik himself.
        private static void Check(List<DialogueLine> talk, List<string> wrong)
        {
            Dictionary<string, string> who = new Dictionary<string, string>();
            foreach (DialogueLine l in talk)
            {
                VoiceWay way;
                SpeechVoice v = SpeechCast.Of(l.Speaker);
                string name = v.Named ? v.Id : SpeechCast.Person(l.Speaker, out way), other;
                if (who.TryGetValue(v.Id, out other) && other != name) wrong.Add(other + " and " + name + " both speak as " + v.Id + ": " + l.Text);
                who[v.Id] = name;
            }
        }

        // The arguments of a call: the text when one is a single literal, null for everything else.
        private static List<string> Arguments(string s, int at)
        {
            List<string> all = new List<string>();
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            bool plain = true, any = false;
            int depth = 0;
            for (int i = at; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"')
                {
                    plain &= !any;
                    any = true;
                    for (i++; i < s.Length && s[i] != '"'; i++)
                    {
                        if (s[i] == '\\') i++;
                        text.Append(s[i]);
                    }
                }
                else if (c == '(' || c == '[' || c == '{') { depth++; plain = false; }
                else if ((c == ')' || c == ']' || c == '}') && --depth >= 0) { }
                else if (depth < 0 || c == ',' && depth == 0)
                {
                    all.Add(plain && any ? text.ToString() : null);
                    if (depth < 0) break;
                    text.Length = 0;
                    plain = true;
                    any = false;
                }
                else if (!char.IsWhiteSpace(c)) plain = false;
            }
            return all;
        }
    }
}
