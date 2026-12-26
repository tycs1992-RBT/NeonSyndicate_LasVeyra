using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// The lines of the running play that wait until the one before them is out, so that no voice is cut off in the middle of a
    /// sentence. Plain data: the HUD says every frame whether words still stand on the screen.
    /// </summary>
    public sealed class LineQueue
    {
        /// <summary>A line that had to wait longer than this is not said any more: the play has moved on.</summary>
        public const float Patience = 16f;
        /// <summary>At most so many lines wait; with one more, the oldest goes.</summary>
        public const int Most = 4;
        /// <summary>
        /// So long it must have been quiet before a line that waited begins. Between two lines of a conversation it is quiet for
        /// a frame or two at most, so nobody talks into it.
        /// </summary>
        public const float Breath = 0.35f;

        /// <summary>One line that waits, and since when.</summary>
        public struct Waiting
        {
            public string Speaker, Text;
            public float Seconds, Since;
        }

        private readonly List<Waiting> _lines = new List<Waiting>(Most);

        /// <summary>How many lines wait.</summary>
        public int Count { get { return _lines.Count; } }

        /// <summary>Nothing waits any more.</summary>
        public void Clear() { _lines.Clear(); }

        /// <summary>Puts a line at the end. A line that waits already does not wait twice.</summary>
        public void Add(string speaker, string text, float seconds, float now)
        {
            if (string.IsNullOrEmpty(text)) return;
            for (int i = 0; i < _lines.Count; i++) if (_lines[i].Text == text && _lines[i].Speaker == speaker) return;
            if (_lines.Count >= Most) _lines.RemoveAt(0);
            _lines.Add(new Waiting { Speaker = speaker, Text = text, Seconds = seconds, Since = now });
        }

        /// <summary>Gives the next line once it has been quiet for a breath. Lines that waited too long are left out.</summary>
        public bool Next(float now, float quiet, out Waiting line)
        {
            line = new Waiting();
            while (_lines.Count > 0 && now - _lines[0].Since > Patience) _lines.RemoveAt(0);
            if (quiet < Breath || _lines.Count == 0) return false;
            line = _lines[0];
            _lines.RemoveAt(0);
            return true;
        }
    }
}
