using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The recorded music of the ending and the credits (roles end_mercy and end_power). It fades in and out, begins again by
    /// itself, and also plays while the game is paused (credits opened from the pause menu). Without a piece it is silent.
    /// </summary>
    public sealed class StoryTune : MonoBehaviour
    {
        private const float Level = 0.75f;
        private static StoryTune _live;

        private TuneDeck _deck;
        private string _want = "";
        private float _in = 3f;

        /// <summary>Starts the music of one version (true: Power), or keeps it playing.</summary>
        public static void Play(bool power)
        {
            if (_live == null)
            {
                GameObject go = new GameObject("Story music");
                DontDestroyOnLoad(go);
                _live = go.AddComponent<StoryTune>();
            }
            _live._want = power ? TuneRole.EndPower : TuneRole.EndMercy;
            _live._in = 3f;
        }

        /// <summary>Lets the music fade away.</summary>
        public static void FadeOut(float seconds)
        {
            if (_live == null) return;
            _live._want = "";
            _live._deck.Leave(Mathf.Max(0.1f, seconds), false);
        }

        /// <summary>True while the story has the word (the music on foot then keeps quiet), also when it has no piece.</summary>
        public static bool Heard { get { return _live != null && (_live._want.Length > 0 || _live._deck.Sounds); } }

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics() { _live = null; }

        private void Awake() { _deck = new TuneDeck(transform, "Story music voice", true) { Worth = 9 }; }

        private void Update()
        {
            // The other version is wanted: the old one leaves first.
            if (_want.Length > 0 && _deck.Role != _want)
            {
                if (_deck.Sounds) _deck.Leave(_in, false);
                else
                {
                    _deck.Close();
                    TuneTrack t = TuneRules.Pick(TuneClips.Book, _want, "", TuneClips.Missing, 0, true);
                    if (t != null && _deck.Take(t, t.Start, false)) _deck.Role = _want;
                }
            }
            else if (_want.Length > 0 && !_deck.Going && !_deck.Empty) _deck.Go(_in, true);
            else if (_deck.Empty) _deck.Role = "";
            _deck.Step(Mathf.Min(Time.unscaledDeltaTime, 0.05f), Settings.MusicVolume * Level * VoicePlayer.MusicShare);
        }

        private void OnDestroy()
        {
            if (_deck != null) _deck.Destroy();
            if (_live == this) _live = null;
        }
    }
}
