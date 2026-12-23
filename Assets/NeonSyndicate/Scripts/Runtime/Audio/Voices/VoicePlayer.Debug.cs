using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>Ways to hear and check the voices without waiting for the right scene.</summary>
    public sealed partial class VoicePlayer
    {
        private static readonly string[] Show =
        {
            "Malik", "Luma", "Nessa Vale", "Dante Rook", "Jax Calder", "Ion Solane", "Iris Moon", "Tamsin Reyes", "Corin Pell (radio)", "Officer Valez",
            "Mara Solane (phone)", "June Pyre", "Bram Achterberg", "Old Man Coyle", "Police Scanner", "Recorded voice", "Shard Warden", "Mirror Wraith Queen"
        };

        private readonly Queue<string> _parade = new Queue<string>();

        /// <summary>Shows a line and speaks it, as a scene would. Returns what happened.</summary>
        public static string DebugSay(string who, string text)
        {
            if (_live == null) return "no voices: the boot step did not run";
            if (Game.Hud == null) return "no HUD";
            _live._said = null;
            Game.Hud.Subtitle(who, text, SagaDirection04L.ReadSeconds(text));
            return who + ": " + (_live._wish != null ? "being made" : _live._talking != null && _live._talking.Voice != null ? "speaking" : "silent") + ". " + DebugLine();
        }

        /// <summary>Eighteen people say one line each, one after the other (stop with VoicePlayer.DebugStop()).</summary>
        public static string DebugAll()
        {
            if (_live == null) return "no voices: the boot step did not run";
            _live._parade.Clear();
            for (int i = 0; i < Show.Length; i++) _live._parade.Enqueue(Show[i]);
            return Show.Length + " voices in a row";
        }

        /// <summary>Ends DebugAll and the line that is spoken.</summary>
        public static void DebugStop()
        {
            if (_live == null) return;
            _live._parade.Clear();
            if (Game.Hud != null) Game.Hud.ClearSubtitle();
        }

        /// <summary>One line about what the voices do now.</summary>
        public static string DebugLine()
        {
            VoicePlayer v = _live;
            if (v == null) return "voices: not running";
            Mouth m = v._talking;
            string now = v._broken ? "BROKEN" : m == null || m.Voice == null ? "silent" : (m.Who != null ? "at the head of " + m.Who.DisplayName : "from everywhere") + ", " + m.Left.ToString("0.0") + " s left";
            return "voices: " + now + "; volume " + Settings.VoiceVolume.ToString("0.00") + ", music " + _share.ToString("0.00") + ", kept " + v._kept.Count + " clips "
                + (v._bytes / 1048576f).ToString("0.0") + " MB, last one made in " + v._made.ToString("0") + " ms";
        }

        private void Parade()
        {
            if (_parade.Count == 0 || _wish != null || _making != null || Game.Hud == null) return;
            for (int i = 0; i < _mouths.Length; i++) if (_mouths[i].Voice != null) return;
            string who = _parade.Dequeue();
            Game.Hud.Subtitle(who, "You made it back. I was worried, you know? Sit down, and tell me everything.", 6f);
        }
    }
}
