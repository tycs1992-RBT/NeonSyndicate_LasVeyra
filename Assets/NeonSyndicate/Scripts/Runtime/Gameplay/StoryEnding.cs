using System.Collections;
using System.Reflection;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The ending of the story. After the last choice the game goes black and Luma tells, over ten shots of the real city at
    /// sunrise, what became of everybody: one film for the law of Mercy and one for the law of Power. Then the credits roll,
    /// and the player stands where he stood before and can go on playing. Holding Backspace (or B) skips the film. Once seen,
    /// it can be watched again from the credits page.
    /// </summary>
    [DefaultExecutionOrder(31500)]
    public sealed partial class StoryEnding : MonoBehaviour
    {
        /// <summary>The player setting that remembers which versions were seen (1 Mercy, 2 Power).</summary>
        public const string SeenPref = "NSLV_ending_seen";

        /// <summary>This long the skip button must be held.</summary>
        public const float SkipHold = 1f;

        private static StoryEnding _live;

        /// <summary>True from the last choice until the player has control again.</summary>
        public static bool Busy { get { return _live != null && _live._stage < 3; } }

        /// <summary>What the ending is doing, for testers.</summary>
        public static string Report { get; private set; } = "";

        private bool _power, _again, _fromTitle, _film, _skip;
        private int _stage; // 0 waiting, 1 film, 2 credits, 3 over
        private float _wait, _held;
        private float _black, _blackGoal, _blackPer = 1f, _bars;
        private string _speaker = "", _line = "";
        private float _lineAge, _lineFor, _cardAge = -1f, _nextAge = -1f;

        /// <summary>True when this version of the ending was seen on this computer.</summary>
        public static bool HasSeen(bool power) { return (PlayerPrefs.GetInt(SeenPref, 0) & (power ? 2 : 1)) != 0; }

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics()
        {
            _live = null;
            Report = "";
        }

        /// <summary>Called when the last mission is passed: the film of the law that was chosen, then the credits.</summary>
        public static void AfterTheChoice()
        {
            if (StoryWalk.Busy || _live != null) return;
            Create(Game.Abilities != null && Game.Abilities.Law == "Power", 5f, false, false);
        }

        /// <summary>Plays the ending again (true: Power). Returns an empty text, or why it cannot be shown right now.</summary>
        public static string Play(bool power)
        {
            if (_live != null) return "The ending is already running.";
            string no = WhyNot();
            if (no.Length == 0) Create(power, 0f, true, false);
            return no;
        }

        /// <summary>Plays the ending from the title screen: a Free Roam game is started for it and left again afterwards.</summary>
        public static string PlayFromTitle(bool power)
        {
            if (_live != null) return "The ending is already running.";
            if (Game.Root == null || Game.State != GameState.Title || Game.Root.NeedsOneGameReloadH8S)
                return "Start or load a game first, then open this page in the pause menu.";
            Create(power, 0f, true, true);
            if (Game.Missions != null) Game.Missions.CancelPrologueSkip();
            Game.Root.NewGame(true);
            return "";
        }

        private static void Create(bool power, float wait, bool again, bool fromTitle)
        {
            GameObject go = new GameObject("Story ending");
            _live = go.AddComponent<StoryEnding>();
            _live._power = power;
            _live._wait = wait;
            _live._again = again;
            _live._fromTitle = fromTitle;
            if (fromTitle) _live._black = _live._blackGoal = 1f;
            StoryTune.Play(power);
            _live.StartCoroutine(_live.Run());
            Tell("starts, " + (power ? "Power" : "Mercy"));
        }

        private static void Tell(string what)
        {
            Report = what;
            Log.Info("[Ending] " + what);
        }

        /// <summary>Why the film cannot start at this moment (empty when it can).</summary>
        private static string WhyNot()
        {
            PlayerController p = Game.Player;
            if (p == null || Game.Cam == null || Game.State == GameState.Title || Game.State == GameState.Loading) return "Start or load a game first.";
            if (p.IsDead || p.IsRagdolled || (Game.State != GameState.Playing && Game.State != GameState.Paused)) return "Not right now.";
            if (Game.Missions != null && Game.Missions.Active != null) return "Finish or leave the running mission first.";
            if (Game.Wanted != null && Game.Wanted.Stars > 0) return "Lose the wardens first.";
            if (Game.Inner != null && Game.Inner.IsInner) return "Leave the Veil first.";
            if (WorldBounds.IsUnderground(p.transform.position) || Mathf.Abs(p.transform.position.y) > 400f) return "Go outside first.";
            return "";
        }

        /// <summary>True when somebody else (a tester's tool) already keeps the autosave quiet: then it must stay quiet.</summary>
        private static bool SaveHeld()
        {
            FieldInfo last = typeof(GameRoot).GetField("_lastAutosave", BindingFlags.Instance | BindingFlags.NonPublic);
            return last != null && Game.Root != null && (float)last.GetValue(Game.Root) > Time.unscaledTime + 1000f;
        }

        /// <summary>Seconds of this frame while the game is not paused.</summary>
        private static float Dt { get { return GameTime.Paused ? 0f : Mathf.Min(Time.unscaledDeltaTime, 0.05f); } }

        // ------------------------------------------------------------------ the running order

        private IEnumerator Run()
        {
            yield return For(_wait, false);
            float patience = _fromTitle ? 60f : 120f;
            while (Game.State != GameState.Playing || GameTime.Paused || WhyNot().Length > 0)
            {
                patience -= Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (patience > 0f) { yield return null; continue; }
                // Never forced on the player: it waits on the credits page instead.
                Tell("no quiet moment came, the ending waits on the credits page");
                Remember();
                StoryTune.FadeOut(1f);
                if (_fromTitle) LookShots.HoldAutosave(false);
                ToBlack(0f, 0.3f);
                if (Game.Hud != null) Game.Hud.Notify("You can watch the ending in Pause > SETTINGS > CREDITS.", 8f);
                Destroy(gameObject);
                yield break;
            }
            _stage = 1;
            ToBlack(1f, _again ? 0.4f : 0.9f);
            if (_again) _black = 1f;
            yield return For(0.95f, false);
            Prepare();
            yield return Film();
            Tell(_skip ? "film skipped" : "film shown");
            ToBlack(1f, 0.4f);
            yield return For(0.45f, false);
            if (!_skip)
            {
                _cardAge = 0f;
                yield return For(StoryEndingText.Card);
                _cardAge = -1f;
            }
            Remember();
            _stage = 2;
            CreditsRoll.Show(true);
            while (CreditsRoll.Open) yield return null;
            StoryTune.FadeOut(4f);
            Restore(true);
            _stage = 3;
            ToBlack(0f, 1.2f);
            if (_fromTitle) yield return BackToTitle();
            else if (!_again) yield return FreePlay();
            else yield return For(1.3f, false);
            Tell("over");
            Destroy(gameObject);
        }

        /// <summary>All shots: a cut inside one place, a dip to black between two places.</summary>
        private IEnumerator Film()
        {
            EndingShot[] shots = StoryEndingText.Shots;
            Stage(0);
            for (int i = 0; i < shots.Length && !_skip; i++)
            {
                bool cut = StoryEndingText.Cut(i);
                Tell("shot " + (i + 1) + " of " + shots.Length + ": " + shots[i].Id);
                Frame(i);
                if (!cut)
                {
                    // The first place gets a moment longer: textures and people are loading.
                    yield return For(i == 0 ? 1.8f : StoryEndingText.Hold);
                    Frame(i);
                    ToBlack(0f, 0.5f);
                }
                // The people of the next shot take their places while this one is on screen.
                if (i + 1 < shots.Length) Stage(i + 1);
                yield return Shoot(i);
            }
        }

        private IEnumerator Shoot(int i)
        {
            EndingShot shot = StoryEndingText.Shots[i];
            EndingLine[] lines = shot.Lines(_power);
            bool fades = !StoryEndingText.Cut(i + 1);
            float length = shot.Seconds(_power), t = 0f, next = StoryEndingText.LeadIn;
            // A line whose recording is longer than its reading time makes the shot longer.
            for (int k = 0; k < lines.Length; k++) length += Spoken(lines[k]) - lines[k].Seconds;
            int said = 0;
            while (t < length && !_skip)
            {
                MoveCamera(i, t / length);
                if (said < lines.Length && t >= next)
                {
                    Say(i, lines[said]);
                    next = t + Spoken(lines[said]) + StoryEndingText.Gap;
                    said++;
                }
                if (fades && t > length - StoryEndingText.FadeOut) ToBlack(1f, StoryEndingText.FadeOut);
                t += Dt;
                yield return null;
            }
            _line = "";
            VoicePlayer.Quiet();
        }

        /// <summary>How long a line of the film stands: its reading time, or as long as it is spoken.</summary>
        private static float Spoken(EndingLine line)
        {
            return VoicePlayer.Stay(line.Speaker, line.Text, line.Seconds);
        }

        private void Say(int i, EndingLine line)
        {
            VoicePlayer.Line(line.Speaker, line.Text, line.Seconds);
            _speaker = line.Speaker;
            _line = line.Text;
            _lineAge = 0f;
            _lineFor = Spoken(line);
            Perform(i, line);
        }

        private void ToBlack(float goal, float seconds)
        {
            _blackGoal = goal;
            _blackPer = Mathf.Max(0.05f, seconds);
        }

        private IEnumerator For(float seconds, bool skippable = true)
        {
            float t = 0f;
            while (t < seconds && !(skippable && _skip)) { t += Dt; yield return null; }
        }

        private void Remember()
        {
            PlayerPrefs.SetInt(SeenPref, PlayerPrefs.GetInt(SeenPref, 0) | (_power ? 2 : 1));
            PlayerPrefs.Save();
        }

        private IEnumerator BackToTitle()
        {
            _black = 1f;
            ToBlack(1f, 0.1f);
            if (Game.Root != null) Game.Root.ReturnToTitle();
            float limit = 20f;
            while (Game.State != GameState.Title && limit > 0f) { limit -= Mathf.Min(Time.unscaledDeltaTime, 0.05f); yield return null; }
            LookShots.HoldAutosave(false);
        }

        private IEnumerator FreePlay()
        {
            yield return For(1.4f, false);
            _nextAge = 0f;
            yield return For(4f, false);
            // The city as it is after the story, with the player where he stands.
            if (Game.Root != null && Game.State == GameState.Playing) Game.Root.Autosave();
            yield return For(NextSeconds - 4f, false);
            _nextAge = -1f;
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            float dt = Dt;
            if (_stage == 0 && !_fromTitle && (Game.State == GameState.Title || Game.State == GameState.Loading))
            {
                // It still waited for a quiet moment: another game gets no film.
                Tell("left before it began");
                Remember();
                StopAllCoroutines();
                StoryTune.FadeOut(0.6f);
                Destroy(gameObject);
                return;
            }
            if (_film && (Game.State == GameState.Title || Game.State == GameState.Loading || (!GameTime.Paused && Game.State != GameState.Cutscene)))
            {
                // Another game was loaded, or something took the scene over: give everything back and stop.
                Tell("left (" + Game.State + ")");
                StopAllCoroutines();
                StoryTune.FadeOut(0.6f);
                Restore(false);
                Destroy(gameObject);
                return;
            }
            if (_fromTitle && Game.Root != null) LookShots.HoldAutosave(_stage < 3);
            _black = Mathf.MoveTowards(_black, _blackGoal, dt / _blackPer);
            _bars = Mathf.MoveTowards(_bars, _film ? 1f : 0f, dt / 0.6f);
            _lineAge += dt;
            if (_cardAge >= 0f) _cardAge += dt;
            if (_nextAge >= 0f) _nextAge += dt;
            if (_stage != 1 || !_film || GameTime.Paused) return;
            bool hold = GInput.Held(KeyCode.Backspace) || Pad.Held(PadButton.East);
            _held = hold ? _held + dt : Mathf.Max(0f, _held - dt * 3f);
            if (_held >= SkipHold) _skip = true;
        }

        private void OnDestroy()
        {
            Restore(false);
            if (_live == this) _live = null;
        }
    }
}
