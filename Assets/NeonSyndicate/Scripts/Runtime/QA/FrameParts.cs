using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.LowLevel;

namespace NeonSyndicate
{
    /// <summary>
    /// Only for the speed run: how long each part of the last frame took. A tiny marker stands before every step of Unity's own
    /// frame loop; the time between two markers belongs to the step of the first one. With this a long frame says by itself
    /// whether scripts, physics, drawing or waiting for the graphics card made it long. Off in a normal game.
    /// </summary>
    public static class FrameParts
    {
        private static PlayerLoopSystem _before;
        private static bool _on;
        private static List<string> _names = new List<string>();
        private static long[] _sum = new long[0], _last = new long[0];
        private static long _since;
        private static int _now = -1;
        private static readonly string[] _said = new string[12];
        private static readonly int[] _saidIn = new int[12];
        private static int _saidAt;

        public static void ResetStatics()
        {
            Application.logMessageReceived -= Heard;
            _saidAt = 0;
            for (int i = 0; i < _said.Length; i++) { _said[i] = null; _saidIn[i] = -1; }
            _on = false;
            _names = new List<string>();
            _sum = _last = new long[0];
            _since = 0;
            _now = -1;
        }

        /// <summary>Puts the markers in.</summary>
        public static void Begin()
        {
            if (_on) return;
            _names.Clear();
            _before = PlayerLoop.GetCurrentPlayerLoop();
            PlayerLoopSystem marked = _before;
            if (_before.subSystemList == null) return;
            marked.subSystemList = (PlayerLoopSystem[])_before.subSystemList.Clone();
            for (int i = 0; i < marked.subSystemList.Length; i++)
            {
                PlayerLoopSystem part = marked.subSystemList[i];
                if (part.subSystemList == null || part.subSystemList.Length == 0) continue;
                List<PlayerLoopSystem> steps = new List<PlayerLoopSystem>(part.subSystemList.Length * 2);
                foreach (PlayerLoopSystem step in part.subSystemList)
                {
                    int index = _names.Count;
                    _names.Add((part.type != null ? part.type.Name : "?") + "." + (step.type != null ? step.type.Name : "?"));
                    steps.Add(new PlayerLoopSystem { type = typeof(FrameParts), updateDelegate = delegate { Mark(index); } });
                    steps.Add(step);
                }
                part.subSystemList = steps.ToArray();
                marked.subSystemList[i] = part;
            }
            _sum = new long[_names.Count];
            _last = new long[_names.Count];
            _now = -1;
            _on = true;
            PlayerLoop.SetPlayerLoop(marked);
            Application.logMessageReceived += Heard;
        }

        /// <summary>Takes the markers out again.</summary>
        public static void End()
        {
            if (!_on) return;
            _on = false;
            Application.logMessageReceived -= Heard;
            PlayerLoop.SetPlayerLoop(_before);
        }

        /// <summary>Keeps the last few lines of the log with their frame, so that a long frame can say what was at work in it.</summary>
        private static void Heard(string text, string stack, LogType type)
        {
            _said[_saidAt] = text;
            _saidIn[_saidAt] = Time.frameCount;
            _saidAt = (_saidAt + 1) % _said.Length;
        }

        /// <summary>What the log said in this frame, shortened, or a dash.</summary>
        public static string Said(int frame)
        {
            StringBuilder b = new StringBuilder();
            for (int i = 0; i < _said.Length; i++)
            {
                int k = (_saidAt + i) % _said.Length;
                if (_saidIn[k] != frame || string.IsNullOrEmpty(_said[k])) continue;
                string line = _said[k].Replace('\n', ' ').Replace("[NeonSyndicate] ", "");
                b.Append(b.Length > 0 ? " | " : "").Append(line.Length > 90 ? line.Substring(0, 90) : line);
            }
            return b.Length > 0 ? b.ToString() : "-";
        }

        private static void Mark(int index)
        {
            long t = System.Diagnostics.Stopwatch.GetTimestamp();
            if (_now >= 0 && _now < _sum.Length) _sum[_now] += t - _since;
            _since = t;
            _now = index;
            if (index != 0) return;
            // A new frame begins: what was added up is the last one.
            long[] old = _last;
            _last = _sum;
            _sum = old;
            for (int i = 0; i < _sum.Length; i++) _sum[i] = 0;
        }

        /// <summary>The steps of the last whole frame that took longer than this many milliseconds, the longest first.</summary>
        public static string Report(double least)
        {
            StringBuilder b = new StringBuilder();
            bool[] told = new bool[_last.Length];
            for (int n = 0; n < 6; n++)
            {
                int best = -1;
                for (int i = 0; i < _last.Length; i++) if (!told[i] && (best < 0 || _last[i] > _last[best])) best = i;
                if (best < 0) break;
                told[best] = true;
                double ms = _last[best] * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                if (ms < least) break;
                b.Append(b.Length > 0 ? " | " : "").Append(_names[best]).Append(' ').Append(ms.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
            }
            return b.Length > 0 ? b.ToString() : "-";
        }
    }
}
