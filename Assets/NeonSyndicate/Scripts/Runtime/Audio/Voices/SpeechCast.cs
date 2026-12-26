using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>How a voice reaches the ear. The recordings already sound that way.</summary>
    public enum VoiceWay
    {
        /// <summary>Somebody who stands there.</summary>
        Plain,
        /// <summary>Narrow, with a little noise and a click.</summary>
        Radio,
        /// <summary>Narrow and clean, with soft clicks.</summary>
        Phone,
        /// <summary>An old recording: a log, an archive.</summary>
        Record,
        /// <summary>Two voices at once with an echo: spirits, Hollows, the Veil.</summary>
        Eerie
    }

    /// <summary>What is known about the body that speaks (from its look), for people without a voice of their own.</summary>
    public struct VoiceBody
    {
        /// <summary>False when nobody was found; the name alone decides then.</summary>
        public bool Known;
        /// <summary>From the look of the body.</summary>
        public bool Female, Child, Elder, Creature;
        /// <summary>Tells two people with the same name apart ("Guest").</summary>
        public int Seed;
    }

    /// <summary>Who speaks a line, and how it reaches the ear.</summary>
    public struct SpeechVoice
    {
        /// <summary>The voice id: "malik", "nessa_vale", or one of the strangers like "woman_2".</summary>
        public string Id;
        /// <summary>How the voice reaches the ear.</summary>
        public VoiceWay Way;
        /// <summary>True for somebody with a voice of their own.</summary>
        public bool Named;
        /// <summary>True for papers: Malik reads them to himself, quieter.</summary>
        public bool Quiet;
    }

    /// <summary>
    /// Who speaks with which voice. Every named person has a voice id of their own (SpeechCast.People.cs); strangers get one
    /// of nine shared voices from the name and the body, always the same. tools/sound/speech_cast.py reads the tables of these
    /// two files and follows the same rules, so the recordings and the game agree. Pure tables, no engine calls.
    /// </summary>
    public static partial class SpeechCast
    {
        /// <summary>The voices of people without a name: three men, three women, two old people and a child.</summary>
        public static readonly string[] Strangers = { "man_1", "man_2", "man_3", "woman_1", "woman_2", "woman_3", "elder_man", "elder_woman", "child_1" };

        private static readonly string[] Spirits =
        {
            "third eye", "echo", "reflection", "wraith", "hollow", "veil", "shade", "phantom", "ghost", "spirit", "the grove", "the road", "man's voice", "woman's voice", "malik's voice",
            "shard warden", "choir", "afterimage", "djinn", "titan", "queen", "cantor", "hostess", "conductor maren", "abel finch", "kiln regent", "the heart"
        };
        private static readonly string[] Papers = { "letter", "note", "work order" };
        private static readonly string[] Records = { "log", "record", "recorded voice", "recording", "instrument guide", "announcement" };
        private static readonly string[] Women =
        {
            "mother", "sister", "madame", "queen", "hostess", "woman", "girl", "nurse", "mrs", "lady", "aunt", "daughter", "wife", "baroness", "widow", "miss"
        };
        private static readonly string[] Men =
        {
            "uncle", "brother", "deacon", "father", "king", "baron", "doorman", "man", "warlord", "magistrate", "marshal", "mister", "boy", "son", "husband", "steward",
            "bruiser", "cantor", "handler"
        };
        private static readonly string[] Children = { "child", "kid", "little girl", "little boy" };
        // The people of the road stops and the court who always come with an old body are listed by name.
        private static readonly string[] Elders = { "old", "elder", "grandmother", "grandfather", "lamp keeper", "court keeper", "sign painter", "drover" };
        // Names that several people carry at the same time, or that a new face carries every time: the body picks the voice.
        private static readonly string[] Crowd = { "guest", "listener", "fare" };

        /// <summary>
        /// The voice for a name as it stands before a line, for example "Ion Solane (radio)". byPhone: the line belongs to a call
        /// even though the name does not say so.
        /// </summary>
        public static SpeechVoice Of(string speaker, VoiceBody body, bool byPhone = false)
        {
            VoiceWay way;
            string low = Person(speaker, out way).ToLowerInvariant();
            if (way == VoiceWay.Plain && byPhone) way = VoiceWay.Phone;
            SpeechVoice v = new SpeechVoice();
            if (HasWord(low, Papers)) { low = "malik"; v.Quiet = true; }
            string id;
            v.Named = Ids.TryGetValue(low, out id);
            v.Id = v.Named ? id : Stranger(low, body);
            bool spirit = HasWord(low, Spirits) && !low.StartsWith("dj ", StringComparison.Ordinal) || (!v.Named && body.Known && body.Creature);
            if (way == VoiceWay.Plain && HasWord(low, Records)) way = VoiceWay.Record;
            if (way == VoiceWay.Plain && spirit) way = VoiceWay.Eerie;
            v.Way = way;
            return v;
        }

        /// <summary>The voice for a name when nothing is known about the body.</summary>
        public static SpeechVoice Of(string speaker) { return Of(speaker, new VoiceBody()); }

        /// <summary>True for somebody with a voice of their own.</summary>
        public static bool Named(string speaker) { return Of(speaker).Named; }

        /// <summary>True when the name says that this voice comes from somewhere else (radio, phone, a recording).</summary>
        public static bool Remote(string speaker)
        {
            VoiceWay way;
            string who = Person(speaker, out way);
            return way != VoiceWay.Plain || who.Length != (speaker ?? "").Trim().Length || HasWord(who.ToLowerInvariant(), Records);
        }

        /// <summary>True for a woman or a girl, false for a man or a boy, null when the name does not say it.</summary>
        public static bool? Female(string speaker)
        {
            VoiceWay way;
            string low = Person(speaker, out way).ToLowerInvariant();
            char kind;
            if (Kinds.TryGetValue(low, out kind)) return kind == 'w' || kind == 'g';
            if (HasWord(low, Women)) return true;
            if (HasWord(low, Men)) return false;
            return null;
        }

        /// <summary>Takes the hint in brackets off a name: "Ion Solane (radio)" gives "Ion Solane" and Radio.</summary>
        public static string Person(string speaker, out VoiceWay way)
        {
            way = VoiceWay.Plain;
            string s = (speaker ?? "").Trim();
            if (s == "Police Scanner" || s == "Warden Horn" || s == "Crystal Wardens" || s == "Receiver A") { way = VoiceWay.Radio; return s; }
            if (s.EndsWith(", receiver", StringComparison.OrdinalIgnoreCase)) { way = VoiceWay.Radio; return s.Substring(0, s.Length - 10).Trim(); }
            int open = s.LastIndexOf('(');
            if (open <= 0 || !s.EndsWith(")", StringComparison.Ordinal)) return s;
            string hint = s.Substring(open + 1, s.Length - open - 2).Trim().ToLowerInvariant();
            if (hint == "radio" || hint == "dispatch" || hint == "receiver") way = VoiceWay.Radio;
            else if (hint == "phone" || hint == "call") way = VoiceWay.Phone;
            else if (hint == "log" || hint == "record" || hint == "recording") way = VoiceWay.Record;
            return s.Substring(0, open).Trim();
        }

        // ------------------------------------------------------------------ strangers

        /// <summary>Every voice that may say a line under this name in the game (one for a named person).</summary>
        public static string[] Voices(string speaker)
        {
            SpeechVoice v = Of(speaker);
            // Nobody stands there when the voice comes from far away: the name alone decides.
            if (v.Named || Remote(speaker)) return new[] { v.Id };
            VoiceWay way;
            string low = Person(speaker, out way).ToLowerInvariant();
            if (HasWord(low, Children)) return new[] { "child_1" };
            bool? female = Female(speaker);
            List<string> all = new List<string>();
            for (int sex = 0; sex < 2; sex++)
            {
                if (female.HasValue && female.Value != (sex == 1)) continue;
                if (HasWord(low, Elders)) { all.Add(sex == 1 ? "elder_woman" : "elder_man"); continue; }
                int only = HasWord(low, Crowd) ? 0 : Turn(low, 0);
                for (int n = 1; n <= 3; n++) if (only == 0 || only == n) all.Add((sex == 1 ? "woman_" : "man_") + n);
            }
            return all.ToArray();
        }

        private static string Stranger(string low, VoiceBody body)
        {
            // A word in the name goes before the body: a "Mother" speaks like one whoever was sent to play her.
            if (HasWord(low, Children) || body.Known && body.Child) return "child_1";
            bool female = HasWord(low, Women) || !HasWord(low, Men) && (body.Known ? body.Female : (Hash(low) & 64) != 0);
            if (HasWord(low, Elders) || body.Known && body.Elder) return female ? "elder_woman" : "elder_man";
            return (female ? "woman_" : "man_") + Turn(low, body.Known && HasWord(low, Crowd) ? body.Seed : 0);
        }

        // 1, 2 or 3 from a name, and from the body when many people carry the name.
        private static int Turn(string low, int seed) { return 1 + (int)((uint)(Hash(low) ^ seed) % 3u); }

        /// <summary>
        /// The other voices that may speak a stranger's line when it was not recorded in his own: the same sex first, a child
        /// last. Nobody lends a voice to a named person.
        /// </summary>
        public static string[] Instead(string id)
        {
            string[] others;
            return id != null && Near.TryGetValue(id, out others) ? others : None;
        }

        private static readonly string[] None = new string[0];
        private static readonly Dictionary<string, string[]> Near = new Dictionary<string, string[]>
        {
            { "man_1", new[] { "man_2", "man_3", "elder_man", "woman_1", "woman_2", "woman_3", "elder_woman", "child_1" } },
            { "man_2", new[] { "man_3", "man_1", "elder_man", "woman_2", "woman_3", "woman_1", "elder_woman", "child_1" } },
            { "man_3", new[] { "man_1", "man_2", "elder_man", "woman_3", "woman_1", "woman_2", "elder_woman", "child_1" } },
            { "woman_1", new[] { "woman_2", "woman_3", "elder_woman", "man_1", "man_2", "man_3", "elder_man", "child_1" } },
            { "woman_2", new[] { "woman_3", "woman_1", "elder_woman", "man_2", "man_3", "man_1", "elder_man", "child_1" } },
            { "woman_3", new[] { "woman_1", "woman_2", "elder_woman", "man_3", "man_1", "man_2", "elder_man", "child_1" } },
            { "elder_man", new[] { "man_1", "man_2", "man_3", "elder_woman", "woman_1", "woman_2", "woman_3", "child_1" } },
            { "elder_woman", new[] { "woman_1", "woman_2", "woman_3", "elder_man", "man_1", "man_2", "man_3", "child_1" } },
            { "child_1", new[] { "woman_1", "woman_2", "woman_3", "man_1", "man_2", "man_3", "elder_woman", "elder_man" } },
        };

        /// <summary>A number from a text that is the same on every computer and in every session (FNV-1a with 32 bits).</summary>
        public static int Hash(string s)
        {
            uint h = 2166136261u;
            unchecked { for (int i = 0; s != null && i < s.Length; i++) { h ^= s[i]; h *= 16777619u; } }
            return (int)h;
        }

        // Whole words only: "man" is not in "Roman", "note" not in "noted".
        private static bool HasWord(string low, string[] words)
        {
            for (int i = 0; i < words.Length; i++)
            {
                int at = low.IndexOf(words[i], StringComparison.Ordinal);
                if (at < 0) continue;
                int end = at + words[i].Length;
                if ((at == 0 || !char.IsLetter(low[at - 1])) && (end >= low.Length || !char.IsLetter(low[end]) || low[end] == 's')) return true;
            }
            return false;
        }
    }
}
