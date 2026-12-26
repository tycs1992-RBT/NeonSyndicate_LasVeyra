using System;
using System.Globalization;

namespace NeonSyndicate
{
    /// <summary>One row of the settings page "Sounds".</summary>
    public struct SoundRow
    {
        /// <summary>The name of the sound, and the version of it that was heard last.</summary>
        public string Name, Last;
        /// <summary>What it is for, in plain words.</summary>
        public string Words;
        /// <summary>When it was heard, and how often. Empty in the list of what is switched off.</summary>
        public string When;
        public bool On;
        /// <summary>It can be played again here. Music only in a pause, never over the piece of the title screen.</summary>
        public bool Again;
        /// <summary>The size its words are drawn at, 0 until they were measured.</summary>
        public int Font;
    }

    /// <summary>The numbers behind the settings page "Sounds" (engine-free, tested offline).</summary>
    public static class SoundsPageRules
    {
        /// <summary>The height of a row with its gap.</summary>
        public const float RowHeight = 48f;
        /// <summary>The gap between two columns.</summary>
        public const float ColumnGap = 40f;
        /// <summary>From this width on there are two columns.</summary>
        public const float WideFrom = 1300f;
        /// <summary>The room of the two buttons at the right end of a row.</summary>
        public const float ButtonRoom = 200f;
        /// <summary>A sound that is played again stops after so many seconds, a piece of music later.</summary>
        public const float AgainSeconds = 5f, AgainMusic = 15f;

        /// <summary>How many columns fit into this width.</summary>
        public static int Columns(float width) { return width >= WideFrom ? 2 : 1; }

        /// <summary>How many rows fit under each other into this height.</summary>
        public static int Rows(float height) { return Math.Max(1, (int)(height / RowHeight)); }

        /// <summary>How wide a column is.</summary>
        public static float ColumnWidth(float width)
        {
            int n = Columns(width);
            return (width - ColumnGap * (n - 1)) / n;
        }

        /// <summary>How many leaves the list needs, one at least.</summary>
        public static int Leaves(int rows, int onOne) { return rows <= 0 || onOne <= 0 ? 1 : (rows + onOne - 1) / onOne; }

        /// <summary>When a sound was heard and how often, in words.</summary>
        public static string When(float now, float at, int times, bool still)
        {
            float ago = now - at;
            string s = still || ago < 0.5f ? "now" : ago < 90f ? Number(ago) + " s ago" : Number(ago / 60f) + " min ago";
            return times > 1 ? s + ", " + times.ToString(CultureInfo.InvariantCulture) + " times" : s;
        }

        private static string Number(float value) { return Math.Max(1, (int)Math.Round(value)).ToString(CultureInfo.InvariantCulture); }
    }
}
