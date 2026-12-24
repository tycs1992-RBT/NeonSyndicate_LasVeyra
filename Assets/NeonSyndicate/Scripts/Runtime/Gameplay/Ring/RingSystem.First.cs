using UnityEngine;

namespace NeonSyndicate
{
    // The guided first bout: four short lessons. Each opponent keeps offering the attack of his lesson until it was answered
    // once or twelve seconds passed, and nobody is punished: at low health he is healed and it goes on.
    public sealed partial class RingSystem
    {
        private RingRules.Lesson _lesson;
        private RingTally _lessonBase;
        private bool _lessonMet;
        private float _lessonMetAt;

        private static int FirstFoes()
        {
            int n = 0;
            for (int i = 0; i < RingRules.FirstBout.Length; i++) n += RingRules.FirstBout[i].Foes.Length;
            return n;
        }

        private void BeginLesson(RingRules.Lesson l)
        {
            _lesson = l;
            _lessonMet = false;
            _lessonBase = new RingTally { Swaps = _tally.Swaps, SetOffs = _tally.SetOffs };
            for (int i = 0; i < _tally.Answers.Length; i++) _lessonBase.Answers[i] = _tally.Answers[i];
            if (Game.Abilities != null) Game.Abilities.Refill();
            if (!l.FillBond) return;
            EnsurePet();
            if (Game.Bonds != null) Game.Bonds.FillBond(1f);
        }

        private void TickLesson()
        {
            if (_lesson == null || _lessonMet || !RingRules.LessonMet(_lesson, _lessonBase, _tally)) return;
            _lessonMet = true;
            _lessonMetAt = Time.time;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.6f, 1.3f);
        }
    }
}
