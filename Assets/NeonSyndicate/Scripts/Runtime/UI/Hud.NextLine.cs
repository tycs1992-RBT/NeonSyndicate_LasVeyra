using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Spoken lines in the middle of the play: each waits until the words before it are gone.</summary>
    public sealed partial class Hud
    {
        private readonly LineQueue _waiting = new LineQueue();
        private float _quiet = LineQueue.Breath;

        /// <summary>
        /// Shows and speaks a line as soon as the one on the screen is out, so it never cuts a voice short. When it has been quiet
        /// it comes at once. A line that had to wait too long is left out.
        /// </summary>
        public void SubtitleAfter(string speaker, string line, float seconds)
        {
            _waiting.Add(speaker, line, seconds, Time.time);
            TickWaitingLines(0f);
        }

        /// <summary>A conversation begins, or the mission is over: what was still to be said is not said any more.</summary>
        public void ForgetWaitingLines() { _waiting.Clear(); }

        private void TickWaitingLines(float dt)
        {
            _quiet = _subTime > 0f || VoicePlayer.Speaking ? 0f : Mathf.Min(1f, _quiet + dt);
            if (_waiting.Count == 0 || GameTime.Paused || Game.State == GameState.Paused) return;
            if (Game.State != GameState.Playing && Game.State != GameState.Cutscene) { _waiting.Clear(); return; }
            LineQueue.Waiting next;
            if (!_waiting.Next(Time.time, _quiet, out next)) return;
            _quiet = 0f;
            Subtitle(next.Speaker, next.Text, next.Seconds);
        }
    }
}
