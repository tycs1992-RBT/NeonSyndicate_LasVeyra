using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One place on the screen that only one message may use at a time. The members are numbered by importance (0 first).
    /// The most important one that wants the place gets it, and it appears only after the one before it has faded out.
    /// </summary>
    public sealed class CalmSlot
    {
        private readonly float[] _alpha;

        /// <summary>A place for this many members.</summary>
        public CalmSlot(int members) { _alpha = new float[members]; }

        /// <summary>Who has the place now, or -1.</summary>
        public int Holder { get; private set; } = -1;

        /// <summary>How visible this member is, 0 to 1.</summary>
        public float Alpha(int member) { return _alpha[member]; }

        /// <summary>The most important member among the set bits, or -1.</summary>
        public static int First(int wants)
        {
            for (int i = 0; i < 31; i++) if ((wants & (1 << i)) != 0) return i;
            return -1;
        }

        /// <summary>One frame. The set bits are the members that have something to say.</summary>
        public void Step(int wants, float dt)
        {
            Holder = First(wants);
            float step = dt / CalmRules.FadeSeconds;
            bool free = true;
            for (int i = 0; i < _alpha.Length; i++)
            {
                if (i == Holder) continue;
                _alpha[i] = Mathf.MoveTowards(_alpha[i], 0f, step);
                if (_alpha[i] > 0f) free = false;
            }
            if (Holder >= 0 && Holder < _alpha.Length && free) _alpha[Holder] = Mathf.MoveTowards(_alpha[Holder], 1f, step);
        }

        /// <summary>Nobody has the place and nothing is visible.</summary>
        public void Clear()
        {
            Holder = -1;
            for (int i = 0; i < _alpha.Length; i++) _alpha[i] = 0f;
        }
    }

    /// <summary>
    /// Banners that wait for the one on the screen, so a new one never cuts the last one off. At most three wait; when more
    /// come the oldest is dropped, and one that waited too long is no longer news.
    /// </summary>
    public sealed class CalmBanners
    {
        /// <summary>One waiting banner.</summary>
        public struct Item
        {
            /// <summary>The words.</summary>
            public string Title, Sub;
            /// <summary>The colour of the title.</summary>
            public Color Color;
            /// <summary>How long it stays, and when it was sent.</summary>
            public float Seconds, At;
        }

        /// <summary>At most this many wait.</summary>
        public const int Most = 3;
        /// <summary>One that waited longer than this is no longer news.</summary>
        public const float Stale = 14f;
        /// <summary>While others wait, a banner stays this long in all.</summary>
        public const float ShortSeconds = 2.6f;
        private readonly List<Item> _wait = new List<Item>();

        /// <summary>How many wait.</summary>
        public int Count { get { return _wait.Count; } }

        /// <summary>Nobody waits any more.</summary>
        public void Clear() { _wait.Clear(); }

        /// <summary>Puts a banner in the line. One with the same title replaces the older one.</summary>
        public void Add(string title, string sub, Color color, float seconds, float now)
        {
            for (int i = 0; i < _wait.Count; i++) if (_wait[i].Title == title) { _wait.RemoveAt(i); break; }
            if (_wait.Count >= Most) _wait.RemoveAt(0);
            _wait.Add(new Item { Title = title, Sub = sub, Color = color, Seconds = seconds, At = now });
        }

        /// <summary>The next banner that is still news. False when nothing waits.</summary>
        public bool Next(float now, out Item item)
        {
            item = default(Item);
            while (_wait.Count > 0)
            {
                item = _wait[0];
                _wait.RemoveAt(0);
                if (now - item.At <= Stale) return true;
            }
            return false;
        }

        /// <summary>
        /// The banner on the screen goes sooner while others wait, but never without its fade. Both times shrink together, so
        /// how long it has been up stays the same.
        /// </summary>
        public void Shorten(ref float left, ref float total)
        {
            if (_wait.Count == 0) return;
            float keep = Mathf.Max(0.6f, ShortSeconds - (total - left));
            if (left <= keep) return;
            total -= left - keep;
            left = keep;
        }
    }

    /// <summary>When a move card may open. Pure and tested.</summary>
    public static class CalmCards
    {
        /// <summary>Never two cards within this many seconds (from opening to opening).</summary>
        public const float Gap = 25f;
        /// <summary>The first minutes of Free Roam are calmer still.</summary>
        public const float FirstMinutes = 180f, FirstGap = 30f;
        /// <summary>The first seconds of a fight belong to the fight.</summary>
        public const float FightQuiet = 2f;

        /// <summary>True when the next card may open now. Times are seconds since the last card opened, since the fight began and since play began.</summary>
        public static bool May(float sinceCard, bool fight, float sinceFight, bool freeRoam, float played, bool placeFree)
        {
            if (!placeFree || (fight && sinceFight < FightQuiet)) return false;
            return sinceCard >= (freeRoam && played < FirstMinutes ? FirstGap : Gap);
        }

        /// <summary>An open card steps back (and its time stands still) in the first seconds of a fight and while something else has its place.</summary>
        public static bool StepsBack(bool fight, float sinceFight, bool placeFree) { return !placeFree || (fight && sinceFight < FightQuiet); }
    }
}
