using System.Collections.Generic;
using System.Text;

namespace NeonSyndicate
{
    /// <summary>
    /// Fable F4: the last words of a modern crime city, taken out where a text is drawn. Keys stay keys: a place is still
    /// looked up as "Starlite Motel", a ride is still spawned as "Metro Response Cruiser"; only what the player reads is
    /// changed. Three steps after the older table: whole texts (short labels), names and lines (LookWords.Names.cs), and
    /// single words on word borders with their capitals kept. Engine-free, so it is tested offline.
    /// </summary>
    public static partial class LookWords
    {
        /// <summary>
        /// Single words, written small. "Police" becomes "Wardens", "POLICE" becomes "WARDENS", "police" never gets here
        /// (the older table took it). Words that also live in this world are not listed: bar, call, station, drive, race,
        /// street, club, bank, store, shop, gun, money, credits, patrol, dispatch, strip, neon.
        /// </summary>
        private static readonly Dictionary<string, string> Terms = new Dictionary<string, string>
        {
            { "police", "wardens" }, { "cop", "warden" }, { "cops", "wardens" }, { "officer", "warden" }, { "officers", "wardens" },
            { "precinct", "ward house" }, { "siren", "warden call" }, { "sirens", "warden calls" }, { "badge", "sigil" }, { "warrant", "writ" },
            { "lawyer", "advocate" }, { "lawyers", "advocates" },
            { "gang", "crew" }, { "gangs", "crews" }, { "turf", "land" }, { "biker", "rider" }, { "bikers", "riders" },
            { "car", "ride" }, { "cars", "rides" }, { "truck", "wagon" }, { "trucks", "wagons" }, { "trucker", "wagoner" }, { "truckers", "wagoners" },
            { "sedan", "coach" }, { "bus", "coach" }, { "limousine", "long coach" },
            { "taxi", "wayfarer cart" }, { "cab", "wayfarer cart" }, { "driver", "rider" }, { "drivers", "riders" }, { "mechanic", "wright" },
            { "garage", "workshop" }, { "airstrip", "skyfield" }, { "hangar", "sky hall" }, { "fuel", "flare" },
            { "cash", "coin" }, { "ammo", "charge" }, { "bullet", "shot" }, { "bullets", "shots" },
            { "pistol", "hand focus" }, { "shotgun", "scatter focus" }, { "smg", "burst focus" }, { "rifle", "long focus" },
            { "grenade", "burst shard" }, { "grenades", "burst shards" },
            { "phone", "slate" }, { "radio", "song crystal" }, { "television", "picture glass" },
            { "motel", "wayhouse" }, { "hotel", "inn" }, { "casino", "gamehouse" }, { "diner", "cookhouse" }, { "liquor", "cellar" },
        };

        /// <summary>Texts that are one short label and nothing else: rows of the controls book, tab names, start up steps.</summary>
        private static readonly Dictionary<string, string> CityWhole = new Dictionary<string, string>
        {
            // The controls book.
            { "GUNS", "SHARDFIRE" }, { "DRIVING", "RIDING" }, { "Gas, brake", "Go, brake" }, { "Handbrake", "Hard brake" }, { "Lights", "Lanterns" },
            { "Side jobs", "Ride work" }, { "Get in a vehicle", "Get on a ride" }, { "Pick up a gun", "Pick up a focus" }, { "Throw a grenade", "Throw a burst shard" },
            { "Weapon wheel", "Style wheel" }, { "Blind fire", "Fire unseen" },
            // Start up steps and pages a player can see.
            { "Wanted system", "Warden hunt" }, { "Wanted System", "Warden Hunt" }, { "Reset wanted", "Reset the hunt" }, { "Traffic", "Rides on the road" },
            { "Pedestrians", "Townspeople" }, { "Clear pedestrians", "Clear townspeople" }, { "Traffic signals", "Road crystals" }, { "Street lights", "Street lanterns" },
            { "Garage doors", "Ride halls" }, { "Loot armory", "Focus armory" }, { "Gun feel", "Focus feel" }, { "Gun looks", "Focus looks" }, { "Gun traits", "Focus traits" },
            { "Taxi", "Wayfarer" }, { "Pistol", "Hand Focus" }, { "Shotgun", "Scatter Focus" }, { "SMG", "Burst Focus" }, { "Wanted", "Hunted" }, { "Parking", "Cart yard" }, { "Biker", "Rider" }, { "AMMO", "CHARGE" },
        };

        /// <summary>What a board in the world says instead of its old neon words (the key on the building stays).</summary>
        private static readonly Dictionary<string, string> Boards = new Dictionary<string, string>
        {
            { "FUEL+", "FLAREWELL" }, { "GUN VAULT", "FOCUS VAULT" }, { "NEON RESPRAY", "COLOUR GLAZE" }, { "BAR", "TAVERN" }, { "SUNDIAL 24/7", "SUNDIAL PANTRY" },
            { "WEDDINGS", "VOWS" }, { "BUFFET", "FEAST HALL" }, { "SHOWS", "PLAYERS" }, { "SLOTS", "FORTUNE" }, { "PAWN", "PLEDGE" }, { "THE NEON SPHINX", "THE LANTERN SPHINX" },
            { "STREET CLINIC", "HEALERS" },
        };

        private static string[] _upper;
        private static readonly Dictionary<string, string> Seen_ = new Dictionary<string, string>(512);
        private const int MostSeen = 3000;

        /// <summary>Forgets the texts looked up so far (the tables themselves never change).</summary>
        public static void ResetStatics()
        {
            Seen_.Clear();
        }

        /// <summary>
        /// Shown, remembered: the same text asked every frame costs one look up. Every drawn text of the game goes
        /// through here (UIKit.Text), so no screen has to know the tables.
        /// </summary>
        public static string Seen(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string shown;
            if (Seen_.TryGetValue(text, out shown)) return shown;
            shown = Shown(text);
            if (Seen_.Count >= MostSeen) Seen_.Clear();
            Seen_[text] = shown;
            return shown;
        }

        /// <summary>The words on a board in the world. Capitals stay capitals.</summary>
        public static string Sign(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string board;
            if (Boards.TryGetValue(text, out board)) return board;
            return Shown(text);
        }

        /// <summary>Names and lines first, then single words. Returns the same string object when nothing changes.</summary>
        private static string City(string text)
        {
            bool capitals = AllCapitals(text);
            if (capitals && _upper == null)
            {
                string[] made = new string[Names.Length];
                for (int i = 0; i < Names.Length; i++) made[i] = Names[i].ToUpperInvariant();
                _upper = made;
            }
            string[] names = capitals ? _upper : Names;
            for (int i = 0; i < names.Length; i += 2)
                if (text.IndexOf(names[i], System.StringComparison.Ordinal) >= 0) text = text.Replace(names[i], names[i + 1]);
            // The play room of a gamehouse ("Lotus Casino Slots"); pages that say "GADGET SLOTS" keep their word.
            if (!capitals && text.EndsWith(" Slots", System.StringComparison.Ordinal)) text = text.Substring(0, text.Length - 6) + " Fortunes";
            return Words(text);
        }

        private static bool AllCapitals(string text)
        {
            bool letter = false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch >= 'a' && ch <= 'z') return false;
                if (ch >= 'A' && ch <= 'Z') letter = true;
            }
            return letter;
        }

        private static bool Letter(char ch) { return (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z'); }

        /// <summary>Swaps listed words that stand alone (not inside a longer word, a colour mark or a key name in braces).</summary>
        private static string Words(string text)
        {
            StringBuilder made = null;
            int copied = 0, n = text.Length, i = 0;
            while (i < n)
            {
                if (!Letter(text[i])) { i++; continue; }
                int start = i;
                while (i < n && Letter(text[i])) i++;
                int length = i - start;
                if (length < 3 || length > 10) continue;
                char before = start > 0 ? text[start - 1] : ' ', after = i < n ? text[i] : ' ';
                // "<color", "{RB}", "#ff8800", "Docs/CHEATS.md" and words glued to a digit or a hyphen are left alone.
                if (before == '.' && start >= 2 && Letter(text[start - 2])) continue;
                if (before == '<' || before == '{' || before == '#' || before == '/' || before == '_' || after == '_' || after == '=' || (before >= '0' && before <= '9') || (after >= '0' && after <= '9')) continue;
                string word = text.Substring(start, length), to;
                if (!Terms.TryGetValue(word.ToLowerInvariant(), out to)) continue;
                bool first = word[0] >= 'A' && word[0] <= 'Z', all = first;
                for (int k = 1; all && k < length; k++) if (word[k] >= 'a' && word[k] <= 'z') all = false;
                if (all) to = to.ToUpperInvariant();
                else if (first) to = char.ToUpperInvariant(to[0]) + to.Substring(1);
                if (made == null) made = new StringBuilder(n + 16);
                made.Append(text, copied, start - copied).Append(to);
                copied = i;
            }
            if (made == null) return text;
            made.Append(text, copied, n - copied);
            return made.ToString();
        }

        // ------------------------------------------------------------------ for the tests and the report

        /// <summary>The names and lines, old and new in turn.</summary>
        public static IReadOnlyList<string> NamePairs { get { return Names; } }

        /// <summary>The single words, old to new.</summary>
        public static IReadOnlyDictionary<string, string> WordPairs { get { return Terms; } }

        /// <summary>The board words, old to new.</summary>
        public static IReadOnlyDictionary<string, string> BoardPairs { get { return Boards; } }
    }
}
