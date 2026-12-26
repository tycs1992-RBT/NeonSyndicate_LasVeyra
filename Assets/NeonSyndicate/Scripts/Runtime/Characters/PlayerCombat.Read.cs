using UnityEngine;

namespace NeonSyndicate
{
    // What enemies that learn ask about his close blows, and what a bolt caught with an open palm counts for.
    public sealed partial class PlayerCombat
    {
        private int _chainSerial, _riseSerial;

        /// <summary>
        /// Called when any close blow reaches its hit, whether it meets somebody or not: a light chain has one number from its first
        /// punch to its last, and the slam belongs to the uppercut it ends.
        /// </summary>
        private void NoteBlow()
        {
            int serial = (int)ActionSerial04N;
            if (_chainFromStart || _chainSerial == 0) _chainSerial = serial;
            if (_handRow == FormSlot.Launch) _riseSerial = serial;
        }

        /// <summary>
        /// Which of the ten hand moves the running blow is, and its number. False for a counter after a parry and for everything
        /// that is not a blow of his hands: those are never remembered.
        /// </summary>
        internal bool BlowOf(out int move, out int serial)
        {
            move = ReadRules.Other;
            serial = (int)ActionSerial04N;
            if (_giantOn || LinkPound || LinkDash) return true;
            if (State != Phase.Attacking || !_gaunt || _move == null || Finishing || _move.Kind == MoveKind.Riposte) return false;
            HandMove m = _burst ? HandMove.Clap : _slam ? HandMove.UpperSlam
                : _styleBlow ? (_move.Kind == MoveKind.Light ? HandMove.Fists : HandMove.Charged) : HandMoveRules.MoveOf(_handRow);
            move = ReadRules.Counted(m);
            if (m == HandMove.Fists) serial = _chainSerial != 0 ? _chainSerial : serial;
            else if (_slam && _riseSerial != 0) serial = _riseSerial;
            return true;
        }

        /// <summary>A hand move they knew cost him nothing on Story: the breath of it comes back.</summary>
        internal void GiveBack()
        {
            if (_move != null && State == Phase.Attacking) Stamina = Mathf.Min(MaxStamina, Stamina + _move.Stamina);
        }

        /// <summary>An open palm took a bolt: it counts as a catch for the save, the bond with the pet and everybody who listens. No word on the screen.</summary>
        internal void PalmCaught(CharacterBase sender, WarFamily f)
        {
            BattleSave s = Gauntlets.Save;
            if (s != null && s.Answers != null && (int)BattleAnswer.Catch < s.Answers.Length) s.Answers[(int)BattleAnswer.Catch]++;
            if (Game.Bonds != null) Game.Bonds.AnswerFill(BattleAnswer.Catch, true);
            Stamina = Mathf.Min(MaxStamina, Stamina + 8f);
            if (Game.Abilities != null) Game.Abilities.AddEnergy(4f);
            BattleHooks.RaiseAnswered(BattleAnswer.Catch, sender, f);
        }
    }
}
