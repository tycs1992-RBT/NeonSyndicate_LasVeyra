using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>Esc and B on a question card press the answer that turns the offer down, and nothing else.</summary>
    public sealed class ChoiceBackTests
    {
        [Test]
        public void OffersCanBeLeft()
        {
            Assert.AreEqual(1, ChoiceBack.Answer(new[] { "ACCEPT", "NOT NOW" }));
            Assert.AreEqual(2, ChoiceBack.Answer(new[] { "Heal (50 vey)", "Donate 500 vey", "Leave" }));
            Assert.AreEqual(2, ChoiceBack.Answer(new[] { "CRAFT / CHECK SALVE", "CALIBRATE LOANED TOOL", "LEAVE IT" }));
            Assert.AreEqual(0, ChoiceBack.Answer(new[] { "CLOSE", "TRACK OBSERVATORY" }));
            Assert.AreEqual(0, ChoiceBack.Answer(new[] { "DISMISS" }));
        }

        [Test]
        public void RealDecisionsCannotBeLeft()
        {
            Assert.AreEqual(-1, ChoiceBack.Answer(new[] { "MERCY", "POWER" }));
            Assert.AreEqual(-1, ChoiceBack.Answer(new[] { "ACCEPT", null }));
            Assert.AreEqual(-1, ChoiceBack.Answer(new string[0]));
            Assert.AreEqual(-1, ChoiceBack.Answer(null));
        }
    }
}
