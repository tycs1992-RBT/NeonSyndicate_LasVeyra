using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Teaches the ten hand moves while he fights: a short card with the button of the next move he has not done yet. At most two
    /// in one fight, one at a time, and never while the first duel or the Proving Ring already tells him what to press.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private float _lessonIn = 4f;
        private int _lessons;

        private void TickLessons(PlayerController p, float dt)
        {
            if (!CombatDirector.InCombat)
            {
                _lessonIn = 4f;
                _lessons = 0;
                return;
            }
            if (_lessons >= HandMoveRules.LessonsPerFight || p.Combat == null || !p.Combat.GauntletsOn || p.InVehicle || MoveBook.Busy || PrologueDuel.Running || RingSystem.BoutRunning) return;
            _lessonIn -= dt;
            if (_lessonIn > 0f) return;
            _lessonIn = HandMoveRules.LessonEvery;
            HandMove next = HandMoveRules.NextLesson(m => MoveBook.Known(HandMoveWords.Ids[(int)m]));
            if (next == HandMove.Count) return;
            _lessons++;
            MoveBook.Teach(HandMoveWords.Ids[(int)next]);
        }
    }
}
