using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>Messages name the buttons of the device in hand.</summary>
    public sealed class LookPadWordsTests
    {
        private static string Say(string text)
        {
            return PadWords.Rewrite(text, b => "[" + b + "]");
        }

        [TestCase("Press E to take up the blade", "Press [North] to take up the blade")]
        [TestCase("Walk up to the giver and press E.", "Walk up to the giver and press [North].")]
        [TestCase("Press F next to it to hop on.", "Press [North] next to it to hop on.")]
        [TestCase("Press J to start taxi missions.", "Hold [DUp] to start taxi missions.")]
        [TestCase("Glint is stuck. Hold N to call it.", "Glint is stuck. Hold [LB] + [DDown] to call it.")]
        [TestCase("Glint waits here. Tap N to call it on, hold N to call it to your side.", "Glint waits here. Tap [LB] + [DDown] to call it on, hold [LB] + [DDown] to call it to your side.")]
        [TestCase("Use the form's ability (U) 2 more times.", "Use the form's ability ([LB] + [DUp]) 2 more times.")]
        [TestCase("Press Enter to retry", "Hold [South] to retry")]
        public void KeysBecomeButtons(string keys, string pad)
        {
            Assert.AreEqual(pad, Say(keys));
        }

        [TestCase("Press Enter")]
        [TestCase("Tap Nico on the shoulder")]
        [TestCase("Impress Ella")]
        [TestCase("Hold Umber Lane until dawn")]
        [TestCase("")]
        [TestCase(null)]
        public void OtherWordsStay(string text)
        {
            string s = Say(text);
            if (text == "Press Enter") Assert.AreEqual("Press [South]", s);
            else Assert.AreEqual(text, s);
        }
    }
}
