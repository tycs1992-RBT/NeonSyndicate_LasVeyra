using UnityEngine;

namespace NeonSyndicate
{
    // The guided first bout: five short lessons (parry, catch, swap hands, partner, clash). An echo cannot fall while its
    // lesson waits, a lesson that does not come is passed over kindly, and nobody is punished: at low health he is healed and
    // it goes on. The bout code calls BeginLesson for each step and TickLesson every frame; the minute itself (arrival,
    // keeper, prompt, praise, the end card) is in RingSystem.Minute.cs.
    public sealed partial class RingSystem
    {
        // The older hint box at the top reads this. It stays empty: the minute draws its own prompt in the lower middle.
        private RingRules.Lesson _lesson;
        private RingTally _lessonBase;
        private bool _lessonMet;

        /// <summary>True while a lesson of the first bout stands on the screen: then no other fight words may cover it.</summary>
        public static bool Teaching { get { return Instance != null && Instance._mode == RingMode.First && Instance._lesson != null; } }

        private float _lessonMetAt;

        private static int FirstFoes()
        {
            int n = 0;
            for (int i = 0; i < RingRules.FirstBout.Length; i++) n += RingRules.FirstBout[i].Foes.Length;
            return n;
        }

        private void BeginLesson(RingRules.Lesson l)
        {
            _lesson = null;
            _lessonMet = false;
            _lessonBase = new RingTally { Swaps = _tally.Swaps, SetOffs = _tally.SetOffs, LinkStrikes = _tally.LinkStrikes, BondForms = _tally.BondForms };
            for (int i = 0; i < _tally.Answers.Length; i++) _lessonBase.Answers[i] = _tally.Answers[i];
            if (Game.Abilities != null) Game.Abilities.Refill();
            BeginStep(l);
        }

        private void TickLesson()
        {
            try { TickMinute(Mathf.Min(Time.deltaTime, 0.1f)); }
            catch (System.Exception e)
            {
                // A fault in the lessons must never hold an echo up for ever: the step is passed over and the bout goes on.
                if (Time.unscaledTime - _logged > 10f)
                {
                    _logged = Time.unscaledTime;
                    Log.Exception(LogPrefix + "First bout", e);
                }
                _stepPassed = true;
                StopCircle();
            }
        }
    }
}
