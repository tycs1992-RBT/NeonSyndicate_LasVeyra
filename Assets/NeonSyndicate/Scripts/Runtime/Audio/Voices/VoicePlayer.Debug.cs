using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Ways to hear and check the voices without waiting for the right scene.</summary>
    public sealed partial class VoicePlayer
    {
        // Everybody Malik meets in the story and the houses, then some of the odder ones. The line is recorded for each of them.
        private static readonly string[] Show =
        {
            "Malik", "Luma", "Nessa Vale", "Dante Rook", "Jax Calder", "Ion Solane", "Iris Moon", "Tamsin Reyes", "Corin Pell", "Officer Valez",
            "Mara Solane", "June Pyre", "Sable Knox", "Nico Ash", "Bram Achterberg", "Old Man Coyle", "Shard Warden", "Mirror Wraith Queen"
        };
        private const string ShowLine = "You made it back. I was worried, you know? Sit down, and tell me everything.";

        private readonly Queue<string> _missed = new Queue<string>();
        private int _show = -1;

        /// <summary>Shows a line and speaks it, as a scene would. Returns what happened.</summary>
        public static string DebugSay(string who, string text)
        {
            if (_live == null) return "no voices: the boot step did not run";
            if (Game.Hud == null) return "no HUD";
            _live._said = null;
            Game.Hud.Subtitle(who, text, SagaDirection04L.ReadSeconds(text));
            return who + ": " + DebugFind(who, text) + ". " + DebugLine();
        }

        /// <summary>Which recording a line would play: the voice id, the key and the seconds, or that there is none.</summary>
        public static string DebugFind(string who, string text)
        {
            if (_live == null) return "no voices: the boot step did not run";
            NpcController near;
            float seconds;
            VoiceBody body = _live.BodyOf(who, out near);
            string id = SpokenLines.Find(who, body, text, out seconds);
            if (id.Length > 0) return id + " " + SpokenLines.Key(id, text) + ", " + seconds.ToString("0.0") + " s";
            string own = SpeechCast.Of(who, body).Id;
            return "no recording (" + own + " " + SpokenLines.Key(own, text) + ")";
        }

        /// <summary>Eighteen people say one line each, one after the other (stop with VoicePlayer.DebugStop()).</summary>
        public static string DebugAll()
        {
            if (_live == null) return "no voices: the boot step did not run";
            _live._show = 0;
            return Show.Length + " voices in a row";
        }

        /// <summary>Ends DebugAll and the line that is spoken.</summary>
        public static void DebugStop()
        {
            if (_live == null) return;
            _live._show = -1;
            if (Game.Hud != null) Game.Hud.ClearSubtitle();
        }

        /// <summary>One line about what the voices do now.</summary>
        public static string DebugLine()
        {
            VoicePlayer v = _live;
            if (v == null) return "voices: not running";
            Mouth m = v._talking;
            string now = v._broken ? "BROKEN" : v._wish != null ? "loading" : m == null || m.Voice == null ? "silent"
                : (m.Who != null ? "at the head of " + m.Who.DisplayName : "from everywhere") + ", " + m.Left.ToString("0.0") + " s left";
            return "voices: " + now + "; " + SpokenLines.Count + " recorded lines, " + v._kept.Count + " kept, " + v._played + " played, " + v._lost + " files missing, "
                + v._missed.Count + " lines without a recording lately; volume " + Settings.VoiceVolume.ToString("0.00") + ", music " + _share.ToString("0.00");
        }

        /// <summary>The last lines that were shown and had no recording (at most twenty).</summary>
        public static string DebugSilent()
        {
            return _live == null || _live._missed.Count == 0 ? "every line had a voice" : string.Join("\n", _live._missed.ToArray());
        }

        private void Miss(string said)
        {
            if (_missed.Contains(said)) return;
            while (_missed.Count >= 20) _missed.Dequeue();
            _missed.Enqueue(said);
        }

        private void Parade()
        {
            if (_show < 0 || _wish != null || Game.Hud == null || (_said != null && Time.unscaledTime < _saidUntil - 0.3f)) return;
            for (int i = 0; i < _mouths.Length; i++) if (_mouths[i].Voice != null) return;
            if (_show >= Show.Length) { _show = -1; return; }
            Game.Hud.Subtitle(Show[_show++], ShowLine, 6f);
        }
    }
}
