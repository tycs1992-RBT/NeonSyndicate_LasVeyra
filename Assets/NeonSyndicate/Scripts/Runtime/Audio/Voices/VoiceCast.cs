using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How a voice reaches the ear.</summary>
    public enum VoiceWay
    {
        /// <summary>Somebody who stands there.</summary>
        Plain,
        /// <summary>Narrow, with a little noise, a click before and a short hiss after.</summary>
        Radio,
        /// <summary>Narrow and clean, with soft clicks.</summary>
        Phone,
        /// <summary>An old recording: a log, an archive.</summary>
        Record,
        /// <summary>Two voices at once with an echo: spirits, Hollows, the Veil.</summary>
        Eerie
    }

    /// <summary>Everything that makes one person's voice. Equal numbers give equal sound.</summary>
    public struct VoiceProfile
    {
        /// <summary>Middle pitch in hertz (a deep man 90, a woman 190, a child 260).</summary>
        public float Pitch;
        /// <summary>How lively the melody is (1 normal, 0.5 flat).</summary>
        public float Range;
        /// <summary>Size of the throat as a factor on the vowel colours (1 a man, 1.15 a woman, 1.3 a child).</summary>
        public float Throat;
        /// <summary>Speaking speed (1 normal).</summary>
        public float Speed;
        /// <summary>Gravel, 0 to 1.</summary>
        public float Rough;
        /// <summary>Air in the voice, 0 to 1.</summary>
        public float Breath;
        /// <summary>Clear and bright 1, dark and soft 0.</summary>
        public float Bright;
        /// <summary>How the voice reaches the ear.</summary>
        public VoiceWay Way;
        /// <summary>Loudness factor (1 normal; reading to oneself is quieter).</summary>
        public float Gain;
        /// <summary>Seed of the small irregularities.</summary>
        public int Seed;
    }

    /// <summary>What is known about the body that speaks (from its look), for people without a voice of their own.</summary>
    public struct VoiceBody
    {
        /// <summary>False when nobody was found; the name alone decides then.</summary>
        public bool Known;
        /// <summary>From the look of the body.</summary>
        public bool Female, Child, Elder, Creature;
        /// <summary>Height times build (1 normal).</summary>
        public float Size;
        /// <summary>Tells two people with the same name apart ("Guest").</summary>
        public int Seed;
    }

    /// <summary>
    /// Who sounds how. The people of the story have fixed voices; everybody else gets one from the name and the body, always
    /// the same. Spirits speak with two voices, radio and phone lines are narrow. Pure tables, no engine calls.
    /// </summary>
    public static partial class VoiceCast
    {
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
            "bruiser", "cantor", "driver", "handler", "salvager"
        };

        /// <summary>
        /// The voice for a name as it stands before a line, for example "Ion Solane (radio)". byPhone: the line belongs to a call
        /// even though the name does not say so.
        /// </summary>
        public static VoiceProfile Of(string speaker, VoiceBody body, bool byPhone = false)
        {
            VoiceWay way;
            string who = Person(speaker, out way), low = who.ToLowerInvariant();
            if (way == VoiceWay.Plain && byPhone) way = VoiceWay.Phone;
            float gain = 1f;
            if (HasWord(low, Papers)) { low = "malik"; gain = 0.72f; } // Malik reads it to himself.
            VoiceProfile v;
            bool named = Known.TryGetValue(Alias(low), out v);
            if (!named) v = Stranger(low, body);
            else if (body.Known && !body.Creature && !body.Child && Alias(low) != "ion solane") v = Fit(v, body.Female);
            bool spirit = HasWord(low, Spirits) && !low.StartsWith("dj ", StringComparison.Ordinal) || (!named && body.Known && body.Creature);
            if (way == VoiceWay.Plain && HasWord(low, Records)) way = VoiceWay.Record;
            if (spirit && way == VoiceWay.Plain) way = VoiceWay.Eerie;
            v.Way = way;
            v.Gain = gain;
            v.Seed = Hash(named ? Alias(low) : low) ^ (named || !body.Known ? 0 : body.Seed);
            return v;
        }

        /// <summary>The voice for a name when nothing is known about the body.</summary>
        public static VoiceProfile Of(string speaker) { return Of(speaker, new VoiceBody()); }

        /// <summary>True for somebody with a fixed voice.</summary>
        public static bool Named(string speaker)
        {
            VoiceWay way;
            return Known.ContainsKey(Alias(Person(speaker, out way).ToLowerInvariant()));
        }

        /// <summary>True when the name says that this voice comes from somewhere else (radio, phone, a recording).</summary>
        public static bool Remote(string speaker)
        {
            VoiceWay way;
            string who = Person(speaker, out way);
            return way != VoiceWay.Plain || who.Length != (speaker ?? "").Trim().Length || HasWord(who.ToLowerInvariant(), Records);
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

        /// <summary>A number from a text that is the same on every computer and in every session (FNV-1a).</summary>
        public static int Hash(string s)
        {
            uint h = 2166136261u;
            for (int i = 0; s != null && i < s.Length; i++) { h ^= s[i]; h *= 16777619u; }
            return (int)h;
        }

        // 0 to 1 from a seed and a place.
        private static float Part(int seed, int at)
        {
            uint h = (uint)seed * 2654435761u + (uint)at * 40503u * 2246822519u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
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

        // Quests pick the bodies of some people by chance. What the eye sees counts: the voice keeps its character and moves.
        private static VoiceProfile Fit(VoiceProfile v, bool female)
        {
            if (v.Throat > 1.07f == female) return v;
            v.Pitch *= female ? 1.62f : 0.61f;
            v.Throat *= female ? 1.15f : 0.87f;
            return v;
        }

        private static VoiceProfile Stranger(string low, VoiceBody body)
        {
            int seed = Hash(low) ^ (body.Known ? body.Seed : 0);
            bool child = body.Known ? body.Child : HasWord(low, ChildWords);
            bool elder = body.Known ? body.Elder : HasWord(low, ElderWords);
            bool female = body.Known ? body.Female : HasWord(low, Women) || (!HasWord(low, Men) && Part(seed, 1) < 0.5f);
            float size = body.Known && body.Size > 0f ? Mathf.Clamp(body.Size, 0.8f, 1.4f) : 0.9f + 0.25f * Part(seed, 2);
            float r = Part(seed, 3), q = Part(seed, 4);
            VoiceProfile v = new VoiceProfile
            {
                Range = 0.8f + 0.35f * Part(seed, 5), Speed = 0.94f + 0.16f * Part(seed, 6), Rough = 0.08f + 0.3f * q * q,
                Breath = 0.18f + 0.3f * Part(seed, 7), Bright = 0.3f + 0.35f * Part(seed, 8)
            };
            // Big bodies speak deeper: half from the body, half from chance.
            float deep = Mathf.Clamp01((size - 0.85f) * 1.6f) * 0.5f + r * 0.5f;
            if (child) { v.Pitch = Mathf.Lerp(282f, 236f, deep); v.Throat = Mathf.Lerp(1.33f, 1.25f, r); v.Breath += 0.08f; v.Rough *= 0.3f; }
            else if (female) { v.Pitch = Mathf.Lerp(222f, 166f, deep); v.Throat = Mathf.Lerp(1.2f, 1.1f, r); v.Rough *= 0.6f; }
            else { v.Pitch = Mathf.Lerp(142f, 90f, deep); v.Throat = Mathf.Lerp(1.05f, 0.92f, deep); }
            if (elder) { v.Speed *= 0.88f; v.Rough = Mathf.Min(0.6f, v.Rough + 0.22f); v.Breath += 0.1f; v.Pitch *= female ? 0.94f : 1.06f; }
            return v;
        }

        private static readonly string[] ChildWords = { "child", "kid", "little girl", "little boy" };
        private static readonly string[] ElderWords = { "old", "elder", "grandmother", "grandfather", "lamp keeper", "court keeper" };

        private static string Alias(string low)
        {
            string to;
            return Same.TryGetValue(low, out to) ? to : low;
        }
    }
}
