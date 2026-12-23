using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The pure rules of the phone: services, fares, when a message may come in and how the list is kept.</summary>
    public sealed class LookPhoneTests
    {
        [Test]
        public void EveryContactHasAServiceThatFitsTheScreen()
        {
            string[] people = { "Luma", "Mara Solane", "Ion Solane", "Jax Calder", "Nico Ash", "Dante Rook", "June Pyre", "Iris Moon", "Officer Valez", "Sable Knox", "The Collector" };
            foreach (string who in people)
            {
                int n = 0;
                foreach (PhoneService s in PhoneRules.Services) if (s.Who == who) n++;
                Assert.That(n, Is.GreaterThan(0), who + " only talks");
            }
            HashSet<PhoneJob> jobs = new HashSet<PhoneJob>();
            foreach (PhoneService s in PhoneRules.Services)
            {
                Assert.That(jobs.Add(s.Job), Is.True, s.Title + " is there twice");
                Assert.That(people, Does.Contain(s.Who));
                Assert.That(s.Title.Length, Is.LessThanOrEqualTo(26), s.Title);
                Assert.That(s.Small.Length, Is.LessThanOrEqualTo(60), s.Small);
                Assert.That(s.Price >= 0 && s.Wait > 0f, Is.True, s.Title + " needs a price or a wait");
            }
        }

        [Test]
        public void TheFareGrowsWithTheWayAndHasALimit()
        {
            Assert.That(PhoneRules.Fare(0f), Is.EqualTo(50));
            Assert.That(PhoneRules.Fare(1000f), Is.EqualTo(240));
            Assert.That(PhoneRules.Fare(1e6f), Is.EqualTo(600));
            Assert.That(PhoneRules.Fare(float.NaN), Is.EqualTo(50));
            Assert.That(PhoneRules.Fare(812f) % 10, Is.EqualTo(0));
        }

        [Test]
        public void TheDriverStaysAwayFromTrouble()
        {
            Assert.That(PhoneRules.WhyNoTaxi(false, false, 0, false, true, false), Is.EqualTo(""));
            Assert.That(PhoneRules.WhyNoTaxi(true, false, 0, false, true, false), Is.Not.Empty);
            Assert.That(PhoneRules.WhyNoTaxi(false, true, 0, false, true, false), Is.Not.Empty);
            Assert.That(PhoneRules.WhyNoTaxi(false, false, 2, false, true, false), Is.Not.Empty);
            Assert.That(PhoneRules.WhyNoTaxi(false, false, 0, true, true, false), Is.Not.Empty);
            Assert.That(PhoneRules.WhyNoTaxi(false, false, 0, false, false, false), Is.Not.Empty);
            Assert.That(PhoneRules.WhyNoTaxi(false, false, 0, false, true, true), Is.Not.Empty);
        }

        [Test]
        public void MessagesWaitThreeMinutesAndNeverComeInAFight()
        {
            Assert.That(PhoneRules.MayBuzz(1000f, 820f, true, false, false, 0, false, false), Is.True);
            Assert.That(PhoneRules.MayBuzz(1000f, 821f, true, false, false, 0, false, false), Is.False, "too soon");
            Assert.That(PhoneRules.MayBuzz(1000f, 0f, false, false, false, 0, false, false), Is.False, "not playing");
            Assert.That(PhoneRules.MayBuzz(1000f, 0f, true, true, false, 0, false, false), Is.False, "mission");
            Assert.That(PhoneRules.MayBuzz(1000f, 0f, true, false, true, 0, false, false), Is.False, "fight");
            Assert.That(PhoneRules.MayBuzz(1000f, 0f, true, false, false, 1, false, false), Is.False, "pursuit");
            Assert.That(PhoneRules.MayBuzz(1000f, 0f, true, false, false, 0, true, false), Is.False, "scene");
            Assert.That(PhoneRules.MayBuzz(1000f, 0f, true, false, false, 0, false, true), Is.False, "menu");
        }

        [Test]
        public void TheListKeepsTheNewestOnTopAndForgetsTheOldest()
        {
            List<PhoneNote> list = new List<PhoneNote>();
            for (int i = 0; i < 30; i++) PhoneRules.Add(list, new PhoneNote { Who = "A", Text = "Message " + i, Day = 1, Hour = i * 0.5f });
            Assert.That(list.Count, Is.EqualTo(PhoneRules.MaxNotes));
            Assert.That(list[0].Text, Is.EqualTo("Message 29"));
            Assert.That(PhoneRules.Unread(list), Is.EqualTo(PhoneRules.MaxNotes));
            list[0].Read = true;
            Assert.That(PhoneRules.Unread(list), Is.EqualTo(PhoneRules.MaxNotes - 1));
        }

        [Test]
        public void TheSameMessageComesAgainOnlyAfterItsTime()
        {
            List<PhoneNote> list = new List<PhoneNote>();
            PhoneRules.Add(list, new PhoneNote { Who = "Luma", Text = "Care", Day = 2, Hour = 20f });
            Assert.That(PhoneRules.Knows(list, "Care", 3, 10f, 24f), Is.True, "14 hours later");
            Assert.That(PhoneRules.Knows(list, "Care", 3, 21f, 24f), Is.False, "25 hours later");
            Assert.That(PhoneRules.Knows(list, "Other", 3, 10f, 24f), Is.False);
            Assert.That(PhoneRules.Knows(null, "Care", 3, 10f, 24f), Is.False);
        }

        [Test]
        public void BrokenListsAreCleaned()
        {
            Assert.That(PhoneRules.Clean(null), Is.Empty);
            List<PhoneNote> list = new List<PhoneNote> { null, new PhoneNote { Text = "" }, new PhoneNote { Who = null, Text = "Hi", Hour = float.NaN, HasSpot = true, X = float.NaN } };
            list = PhoneRules.Clean(list);
            Assert.That(list.Count, Is.EqualTo(1));
            Assert.That(list[0].Who, Is.EqualTo(""));
            Assert.That(list[0].Hour, Is.EqualTo(0f));
            Assert.That(list[0].HasSpot, Is.False);
        }

        [Test]
        public void TheSaveFieldsOfAMessageStay()
        {
            string[] want = { "Who:String", "Text:String", "Day:Int32", "Hour:Single", "Read:Boolean", "HasSpot:Boolean", "X:Single", "Z:Single" };
            List<string> have = new List<string>();
            foreach (System.Reflection.FieldInfo f in typeof(PhoneNote).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)) have.Add(f.Name + ":" + f.FieldType.Name);
            Assert.That(have, Is.SupersetOf(want));
        }
    }
}
