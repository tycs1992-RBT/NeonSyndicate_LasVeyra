using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// Run 3 look: words the player reads that are built from ids (place names that quests and saves remember) or in
    /// files this pass must not change. The id stays as it is; only the shown text is swapped here, at the moment it is
    /// put on the screen. Engine-free, so it is tested offline.
    /// </summary>
    public static partial class LookWords
    {
        private static readonly Dictionary<string, string> Whole = new Dictionary<string, string>
        {
            { "CUFFED", "BOUND" },
            { "BUSTED", "BOUND" },
            { "LVPD Central", "Central Ward House" },
            { "LVPD Old Silver Precinct", "Old Silver Ward House" },
            { "LVPD Strip Division", "Strip Ward House" },
            { "Police Scanner", "Warden Horn" },
            { "Officer Valez", "Warden Valez" },
            { "Brass Projects Hospital", "Brass Projects Healers' House" },
        };

        private static readonly string[] Parts =
        {
            "LVPD Central", "Central Ward House",
            "LVPD Old Silver Precinct", "Old Silver Ward House",
            "LVPD Strip Division", "Strip Ward House",
            "LVPD", "The Ward house",
            "Officer Valez", "Warden Valez",
            "Signal Hill Radio Shack", "Signal Hill Crystal Hut",
            " (radio)", " (far crystal)",
            " (phone)", " (slate)",
            "Neon Respray ", "Colour Glaze ",
            "Hospital bill ", "Healers' fee ",
            "Brass Projects Hospital", "Brass Projects Healers' House",
            "Hold Tab for the weapon wheel. The mouse wheel or keys 1-8 cycle weapons instantly.", "Hold Tab for the form wheel. The mouse wheel changes your gauntlet form at once.",
            "Press F next to a car to get in. If somebody's driving, Malik pulls them out.", "Press F next to a ride to get in. If somebody is riding it, Malik pulls them off.",
            "Tap E in an emergency vehicle for the siren. Hold it for the horn.", "Tap E in a warden ride for its lanterns and call. Hold it for the horn.",
            "Press J in a taxi, police vehicle or ambulance to start side jobs.", "Press J in a wayfarer cart, warden ride or healers' wagon to start ride work.",
            "Payphones with a green P are ringing.", "Calling stones with a green P are singing.",
            "Aim a gun at a store clerk to rob the register. Expect company.", "Threaten a shop keeper and the wardens come. Expect company.",
            "Buy properties (green $) for daily income", "Buy properties (green V) for daily income",
            "Type cheat codes while playing. Docs/CHEATS.md has the full list.", "Type cheat words while playing. Docs/CHEATS.md has the full list.",
            "Vehicles take visible damage.", "Rides take damage you can see.",
            "The phone camera (P) works too.", "The picture glass on the slate (P) works too.",
            "Press M for the map, P for the phone, F1 for controls.", "Press M for the map, P for the slate, F1 for controls.",
            "and half your ammo went missing in the evidence room.", "and half your charge stayed in their vault.",
            "leave the flashing search area to lose your wanted level", "leave the lit search ground and the wardens give up",
            "Resprays wipe your wanted level if no officer is watching", "A colour glaze ends a warden hunt if no warden is watching",
            // Fable F4: what was left of the crime city in texts drawn by files this pass may not change (boot tips, old lines).
            "Street races are marked with a white F. Drive into the marker to race Nico's crew.", "Rider's races are marked with a white F. Ride into the marker to race Nico's crew.",
            "Street races", "Rider's races",
            "Street race", "Rider's race",
            "Ringing payphone", "Singing calling stone",
            "ringing payphone", "singing calling stone",
            "Payphones", "Calling stones",
            "payphones", "calling stones",
            "Payphone", "Calling stone",
            "payphone", "calling stone",
            "Rampages", "Routs",
            "police helicopter", "lantern construct",
            "helicopter", "lantern construct",
            "the police", "the wardens",
            "The police", "The wardens",
            "police", "warden",
            "the cops", "the wardens",
            "stolen", "taken",
            "Taxi Missions", "Wayfarer rides",
            "Vigilante Missions", "Ward watch",
            "Paramedic Missions", "Healer runs",
            "ambulance", "healers' wagon",
            "hospital", "healers' house",
            "your garage", "your ride hall",
            "Jax's garage", "Jax's workshop",
            "my garage", "my workshop",
            "the phone", "the slate",
            "your phone", "your slate",
        };

        /// <summary>The city's own coin, as written after an amount ("5,000 vey"). The word is the same for one and many.</summary>
        public const string Coin = "vey";

        /// <summary>An amount of money as text: "5,000 vey", "-250 vey".</summary>
        public static string Coins(int amount)
        {
            return (amount < 0 ? "-" : "") + System.Math.Abs((long)amount).ToString("N0") + " " + Coin;
        }

        /// <summary>True for a text that is one amount and nothing else ("5,000 vey", "+250 vey"): the coin picture goes beside it.</summary>
        public static bool LoneAmount(string text)
        {
            if (text == null || text.Length < 5 || text.Length > 24 || !text.EndsWith(" vey", System.StringComparison.Ordinal)) return false;
            bool digit = false;
            for (int i = 0; i < text.Length - 4; i++)
            {
                char ch = text[i];
                if (ch >= '0' && ch <= '9') digit = true;
                else if (ch != ',' && ch != '.' && ch != '+' && ch != '-' && ch != ' ' && ch != '\u00A0') return false;
            }
            return digit;
        }

        /// <summary>The text as the player should read it. Returns the same string object when nothing changes.</summary>
        public static string Shown(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string whole;
            if (Whole.TryGetValue(text, out whole) || CityWhole.TryGetValue(text, out whole)) return whole;
            for (int i = 0; i < Parts.Length; i += 2)
                if (text.IndexOf(Parts[i], System.StringComparison.Ordinal) >= 0) text = text.Replace(Parts[i], Parts[i + 1]);
            return City(text);
        }
    }
}
