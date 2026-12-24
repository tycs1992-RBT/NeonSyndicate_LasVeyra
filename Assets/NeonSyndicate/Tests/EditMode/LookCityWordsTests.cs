using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>Fable F4: the words of a modern crime city are swapped where a text is shown, and nowhere else.</summary>
    public sealed class LookCityWordsTests
    {
        [Test]
        public void PlacesKeepTheirKeyAndShowTheirNewName()
        {
            Assert.That(LookWords.Shown("Starlite Motel"), Is.EqualTo("Starlite Wayhouse"));
            Assert.That(LookWords.Shown("Take Luma to the Starlite Motel."), Is.EqualTo("Take Luma to the Starlite Wayhouse."));
            Assert.That(LookWords.Shown("Fuel+ Beltway West Mart"), Is.EqualTo("Flarewell Beltway West Pantry"));
            Assert.That(LookWords.Shown("Gun Vault Downtown"), Is.EqualTo("Focus Vault Core"));
            Assert.That(LookWords.Shown("Old Mile Pawn and Loan"), Is.EqualTo("Old Mile Pledge and Loan"));
            Assert.That(LookWords.Shown("Lotus Casino Slots"), Is.EqualTo("Lotus Gamehouse Fortunes"));
            Assert.That(LookWords.Shown("GADGET SLOTS"), Is.EqualTo("GADGET SLOTS"), "a page word is not a play room");
        }

        [Test]
        public void RidesAndArmsShowInventedNames()
        {
            Assert.That(LookWords.Shown("Metro Response Cruiser"), Is.EqualTo("Wardline Strider"));
            Assert.That(LookWords.Shown("Anvil Sentinel Armored Truck"), Is.EqualTo("Anvil Sentinel Strongwagon"));
            Assert.That(LookWords.Shown("Vanta Metro Cab"), Is.EqualTo("Vanta Wayfarer Cart"));
            Assert.That(LookWords.Shown("Riot Drum Auto Shotgun"), Is.EqualTo("Rout Drum Scatter"));
            Assert.That(LookWords.Shown("Epic Brassjaw Assault Rifle"), Is.EqualTo("Epic Brassjaw Long Focus"));
            Assert.That(LookWords.Shown("Pistol"), Is.EqualTo("Hand Focus"));
        }

        [Test]
        public void SingleWordsKeepTheirCapitalsAndTheirBorders()
        {
            Assert.That(LookWords.Shown("Stop the truck."), Is.EqualTo("Stop the wagon."));
            Assert.That(LookWords.Shown("Truck driver"), Is.EqualTo("Wagon rider"));
            Assert.That(LookWords.Shown("POLICE"), Is.EqualTo("WARDENS"));
            Assert.That(LookWords.Shown("I fix cars, I fix problems."), Is.EqualTo("I fix rides, I fix problems."));
            Assert.That(LookWords.Shown("Vanta Arrow"), Is.EqualTo("Vanta Arrow"), "van inside a name stays");
            Assert.That(LookWords.Shown("a scar on the cart"), Is.EqualTo("a scar on the cart"), "car inside a word stays");
            Assert.That(LookWords.Shown("the crystal bar is full, call your pet at the care station"), Is.EqualTo("the crystal bar is full, call your pet at the care station"));
        }

        [Test]
        public void MarksKeysAndPathsAreLeftAlone()
        {
            Assert.That(LookWords.Shown("<color=#ffcc00>Ready</color> {RB}"), Is.EqualTo("<color=#ffcc00>Ready</color> {RB}"));
            Assert.That(LookWords.Shown("Reward.Cash"), Is.EqualTo("Reward.Cash"));
            Assert.That(LookWords.Shown("Docs/CHEATS.md"), Is.EqualTo("Docs/CHEATS.md"));
            Assert.That(LookWords.Shown("Jenelle van Heerden"), Is.EqualTo("Jenelle van Heerden"), "a credit names its maker as the license asks");
            Assert.That(LookWords.Shown("Rob Tuytel"), Is.EqualTo("Rob Tuytel"));
            Assert.That(LookWords.Shown("ART USED UNDER THE CC BY LICENSE"), Is.EqualTo("ART USED UNDER THE CC BY LICENSE"));
        }

        [Test]
        public void BoardsReadThisWorldsWords()
        {
            Assert.That(LookWords.Sign("STARLITE MOTEL"), Is.EqualTo("STARLITE WAYHOUSE"));
            Assert.That(LookWords.Sign("FUEL+"), Is.EqualTo("FLAREWELL"));
            Assert.That(LookWords.Sign("LOTUS CASINO"), Is.EqualTo("LOTUS GAMEHOUSE"));
            Assert.That(LookWords.Sign("GUN VAULT"), Is.EqualTo("FOCUS VAULT"));
            Assert.That(LookWords.Sign("VEYRA GRAND"), Is.EqualTo("VEYRA GRAND"));
            foreach (string old in new[] { "HOTEL", "MOTEL", "LOUNGE", "WEDDINGS", "BUFFET", "SHOWS", "PAWN", "LIQUOR", "SLOTS", "DINER", "BAR", "CASINO", "NEON RESPRAY" })
            {
                string now = LookWords.Sign(old);
                foreach (string bad in new[] { "MOTEL", "HOTEL", "CASINO", "LIQUOR", "PAWN", "SLOTS", "DINER", "NEON", "GUN", "FUEL", "BUFFET" })
                    Assert.That(now, Does.Not.Contain(bad), old);
            }
        }

        [Test]
        public void EveryTradeHasItsOwnGlyphInsideTheGrid()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int t = 0; t < SignGlyphs.Count; t++)
            {
                byte[] s = SignGlyphs.Strokes(t);
                Assert.That(s.Length % 4, Is.EqualTo(0), "trade " + t);
                Assert.That(s.Length / 4, Is.InRange(3, 8), "trade " + t);
                for (int i = 0; i < s.Length; i++) Assert.That((int)s[i], Is.InRange(0, 15), "trade " + t);
                for (int i = 0; i < s.Length; i += 4) Assert.That(s[i] != s[i + 2] || s[i + 1] != s[i + 3], Is.True, "a stroke of no length in trade " + t);
                Assert.That(seen.Add(System.Convert.ToBase64String(s)), Is.True, "two trades share a glyph: " + t);
            }
            Assert.That(SignGlyphs.Strokes(-1), Is.SameAs(SignGlyphs.Strokes(SignGlyphs.Crystal)));
            Assert.That(SignGlyphs.Strokes(999), Is.SameAs(SignGlyphs.Strokes(SignGlyphs.Crystal)));
            Assert.That(SignGlyphs.Trade(LookWords.Sign("STARLITE MOTEL")), Is.EqualTo(SignGlyphs.Inn));
            Assert.That(SignGlyphs.Trade(LookWords.Sign("HOTEL")), Is.EqualTo(SignGlyphs.Inn));
            Assert.That(SignGlyphs.Trade(LookWords.Sign("FUEL+")), Is.EqualTo(SignGlyphs.Flarewell));
            Assert.That(SignGlyphs.Trade(LookWords.Sign("GUN VAULT")), Is.EqualTo(SignGlyphs.Focus));
            Assert.That(SignGlyphs.Trade("WARDENS"), Is.EqualTo(SignGlyphs.Wardens));
            Assert.That(SignGlyphs.Trade("HEALERS"), Is.EqualTo(SignGlyphs.Healers));
            Assert.That(SignGlyphs.Trade(LookWords.Sign("BAR")), Is.EqualTo(SignGlyphs.Tavern));
            Assert.That(SignGlyphs.Trade(LookWords.Sign("PAWN")), Is.EqualTo(SignGlyphs.Pledge));
            Assert.That(SignGlyphs.Trade("VEYRA GRAND", SignGlyphs.Gamehouse), Is.EqualTo(SignGlyphs.Gamehouse));
            Assert.That(SignGlyphs.Trade(null), Is.EqualTo(SignGlyphs.Crystal));
        }

        [Test]
        public void TheTablesAreSound()
        {
            IReadOnlyList<string> names = LookWords.NamePairs;
            Assert.That(names.Count % 2, Is.EqualTo(0));
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < names.Count; i += 2)
            {
                Assert.That(seen.Add(names[i]), Is.True, "listed twice: " + names[i]);
                Assert.That(names[i + 1], Does.Not.Contain("\u2014").And.Not.Contain("\u2013"), names[i]);
                // A line may grow by a fifth at most (short names get four letters of room).
                Assert.That(names[i + 1].Length, Is.LessThanOrEqualTo(System.Math.Max(names[i].Length + 9, (int)(names[i].Length * 1.2f))), names[i]);
                // What a row makes must not be food for a later row or a single word: one pass is enough.
                Assert.That(LookWords.Shown(names[i + 1]), Is.EqualTo(names[i + 1]), "not at rest: " + names[i + 1]);
            }
            foreach (KeyValuePair<string, string> w in LookWords.WordPairs)
            {
                Assert.That(w.Key, Is.EqualTo(w.Key.ToLowerInvariant()));
                Assert.That(w.Key.Length, Is.InRange(3, 10), w.Key);
                Assert.That(LookWords.Shown(w.Value), Is.EqualTo(w.Value), "not at rest: " + w.Value);
            }
        }

        [Test]
        public void SeenRemembersAndGivesTheSameAnswer()
        {
            LookWords.ResetStatics();
            string a = LookWords.Seen("Lose the police before starting a mission.");
            Assert.That(a, Is.EqualTo(LookWords.Shown("Lose the police before starting a mission.")));
            Assert.That(LookWords.Seen("Lose the police before starting a mission."), Is.SameAs(a));
            Assert.That(LookWords.Seen(null), Is.Null);
            Assert.That(LookWords.Seen(""), Is.EqualTo(""));
            for (int i = 0; i < 7000; i++) LookWords.Seen("Timer " + i);
            Assert.That(LookWords.Seen("Stop the truck."), Is.EqualTo("Stop the wagon."), "the memory empties itself and goes on");
            LookWords.ResetStatics();
        }
    }
}
