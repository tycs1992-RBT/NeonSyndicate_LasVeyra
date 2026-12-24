using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The crystal shader reads the fourth colour value of a corner: 0.75 (root) to 1 (tip) is a body, exactly 0.1, 0.3 or 0.5 is a
    /// flickering spark, and anything else under 0.7 is drawn as flat white lightning. A whole hidden place once turned white that way.
    /// </summary>
    public sealed class LookCrystalValueTests
    {
        [Test, Category("NeedsEngine")]
        public void EveryCrystalCornerIsABodyOrASpark()
        {
            TextAsset[] parts = Resources.LoadAll<TextAsset>("Look/Kit");
            Assert.That(parts.Length, Is.GreaterThan(100), "the kit was not found");
            StringBuilder wrong = new StringBuilder();
            foreach (TextAsset part in parts)
            {
                string bad = Wrong(part.bytes);
                if (bad.Length > 0) wrong.Append(part.name).Append(": ").Append(bad).Append("\n");
            }
            Assert.That(wrong.ToString(), Is.Empty);
        }

        /// <summary>The first slot of a kit file with a corner that would turn into flat lightning, or nothing.</summary>
        private static string Wrong(byte[] d)
        {
            if (d.Length < 16 || d[0] != 'L' || d[1] != 'K' || d[2] != 'M' || d[3] != '1') return "";
            int at = 4, levels = BitConverter.ToInt32(d, at);
            at += 4;
            for (int l = 0; l < levels; l++)
            {
                int vertices = BitConverter.ToInt32(d, at), slots = BitConverter.ToInt32(d, at + 4), total = 0;
                at += 8;
                List<string> names = new List<string>();
                List<Vector2Int> ranges = new List<Vector2Int>();
                for (int s = 0; s < slots; s++)
                {
                    int length = BitConverter.ToInt32(d, at);
                    names.Add(Encoding.ASCII.GetString(d, at + 4, length));
                    at += 4 + length;
                    int first = BitConverter.ToInt32(d, at), count = BitConverter.ToInt32(d, at + 4);
                    at += 8;
                    total += count;
                    ranges.Add(new Vector2Int(first, count));
                }
                int corners = at, index = at + vertices * 24;
                at = index + total * 4;
                for (int s = 0; s < slots; s++)
                {
                    if (names[s] != "crystal" && names[s] != "scale" && names[s] != "membrane") continue;
                    for (int i = 0; i < ranges[s].y; i++)
                    {
                        byte a = d[corners + BitConverter.ToInt32(d, index + (ranges[s].x + i) * 4) * 24 + 19];
                        if (a >= 178 || Math.Abs(a - 26) < 6 || Math.Abs(a - 77) < 6 || Math.Abs(a - 128) < 6) continue;
                        return "level " + l + " slot " + names[s] + " value " + (a / 255f).ToString("0.00");
                    }
                }
            }
            return "";
        }
    }
}
