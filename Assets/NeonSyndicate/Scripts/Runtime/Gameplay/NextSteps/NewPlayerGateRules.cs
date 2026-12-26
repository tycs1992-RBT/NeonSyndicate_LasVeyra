using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>The card that introduces one area of the game: what it is, why it is fun and where to go.</summary>
    public sealed class AreaCard
    {
        public readonly string Key, Head, Title, Text, Where;

        public AreaCard(string key, string head, string title, string text, string where)
        {
            Key = key;
            Head = head;
            Title = title;
            Text = text;
            Where = where;
        }
    }

    /// <summary>
    /// What a new player is told, and when. During the prologue nothing but the story, then the pet joins; after the first
    /// mission one area every few minutes, each with one card. Free Roam and saves that are past that point have everything open.
    /// Engine-free, tested offline.
    /// </summary>
    public static class NewPlayerGateRules
    {
        /// <summary>Played seconds between two new areas.</summary>
        public const float Between = 180f;
        /// <summary>Calm seconds after the prologue until the pet joins with the first card.</summary>
        public const float PetAfter = 40f;
        /// <summary>Missions that must be passed first: the prologue and the first mission.</summary>
        public const int FromMission = 2;
        /// <summary>A player who roams this long after the prologue, without the first mission, gets the cards as well.</summary>
        public const float Roaming = 720f;
        /// <summary>Seconds a card stays.</summary>
        public const float CardSeconds = 14f;
        /// <summary>Seconds between two notes of the areas, so that they come one after another.</summary>
        public const float NoteEvery = 25f;

        /// <summary>The cards in the order they come.</summary>
        public static readonly AreaCard[] Cards =
        {
            new AreaCard("companions", "A COMPANION", "Glint flies with you",
                "Still a baby: it finds hidden ways, its sparks mark enemies for you to set off, and with you it grows up.", "Pause, BONDS shows how Glint grows."),
            new AreaCard("quests", "PEOPLE WHO NEED YOU", "The guilds have work",
                "Every quest is a story of its own, and pays with money, guns and skill points.", "A Q on the map marks who is waiting for you."),
            new AreaCard("wilds", "BEYOND THE STREETS", "Old places nobody opened",
                "Ruins in the desert and the snow, lit doors in the city, chests and shrines: go and look.", "A ? on the map marks a place in the wilds."),
            new AreaCard("home", "A HOME OF YOUR OWN", "Hearthspire has no owner",
                "Claim this crystal fort. Rest there, build it up, and it makes your powers stronger.", "The K on the map marks the fort."),
            new AreaCard("streets", "WHO OWNS THE STREETS", "Every street has a crew",
                "Beat its people where they stand and the street is yours. From then on it pays you every day.", "The map shows in colour who owns what."),
            new AreaCard("keeps", "THE CRYSTAL KEEPS", "Eight forts, eight crystals",
                "Break into a keep and take its crystal: it changes how all your guns hit.", "Pause, WAR lists them. Cinderhall is the easiest."),
            new AreaCard("contracts", "QUICK JOBS", "The boards of the guilds",
                "Short jobs for a few minutes: a hunt, a delivery, a fight. Good when you want money fast.", "A C on the map marks a board."),
            new AreaCard("relays", "CRYSTAL RELAYS", "Nine old relays wait",
                "Each one has wardens around it. Beat them once and the place is yours, with crystals for the Forge.", "A T on the map marks a relay."),
            new AreaCard("underheart", "THE CITY BELOW", "Somebody knocks down there",
                "Under Las Veyra lies an older city with its own people, roads and monsters.", "Nessa Vale beside Veyra Lofts knows the way down.")
        };

        /// <summary>The card of an area, or null.</summary>
        public static AreaCard Card(string key)
        {
            string k = Key(key);
            foreach (AreaCard c in Cards) if (c.Key == k) return c;
            return null;
        }

        /// <summary>The area a word stands for: some parts of the game share one card.</summary>
        public static string Key(string area)
        {
            string a = (area ?? "").Trim().ToLowerInvariant();
            switch (a)
            {
                case "forts": return "home";
                case "factions":
                case "lands": return "streets";
                case "chests":
                case "shrines":
                case "rooms":
                case "beasts": return "wilds";
                default: return a;
            }
        }

        /// <summary>The area a card of the move book belongs to ("pet.tame" gives companions), or "" for the moves of the player himself.</summary>
        public static string AreaOfMove(string move)
        {
            string m = move ?? "";
            return m.StartsWith("pet.", StringComparison.Ordinal) ? "companions" : m.StartsWith("turf.", StringComparison.Ordinal) ? "streets" : m.StartsWith("home.", StringComparison.Ordinal) ? "home" : "";
        }

        /// <summary>True for an area that waits for its card. Every other word is never held back.</summary>
        public static bool Known(string area)
        {
            string k = Key(area);
            if (k == "events") return true;
            foreach (AreaCard c in Cards) if (c.Key == k) return true;
            return false;
        }

        /// <summary>
        /// May this area be spoken of? allOpen: Free Roam, or the story is told. told holds the areas that had their card.
        /// Street events come with the first of them. An unknown word is always allowed, so a mistake can never silence a
        /// part of the game.
        /// </summary>
        public static bool Allows(string area, bool allOpen, IList<string> told)
        {
            if (allOpen || told == null || !Known(area)) return true;
            string k = Key(area);
            return k == "events" ? told.Count > 0 : told.Contains(k);
        }

        /// <summary>True when the next area may be introduced. The first card, the pet, comes right after the prologue. The others
        /// come when the first mission is passed (or the player has roamed a while without it) and the last card is some
        /// minutes old. since is the played time since that card, negative before the first.</summary>
        public static bool Due(int missions, float roamed, float since)
        {
            if (since < 0f) return missions >= FromMission || (missions >= 1 && roamed >= PetAfter);
            if (missions < FromMission && (missions < 1 || roamed < Roaming)) return false;
            return since >= Between;
        }

        /// <summary>The next area to introduce: the first in the order that had no card and has something to do now. Null when there is none.</summary>
        public static string Next(IList<string> told, Func<string, bool> hasSomething)
        {
            foreach (AreaCard c in Cards)
                if ((told == null || !told.Contains(c.Key)) && (hasSomething == null || hasSomething(c.Key))) return c.Key;
            return null;
        }

        /// <summary>
        /// The areas that need no card when a save without this list is loaded: all of them past the first mission, before it
        /// only those the player has already used.
        /// </summary>
        public static List<string> ForOldSave(int missions, Func<string, bool> used)
        {
            List<string> told = new List<string>();
            foreach (AreaCard c in Cards) if (missions >= FromMission || (used != null && used(c.Key))) told.Add(c.Key);
            return told;
        }
    }
}
