using UnityEngine;

namespace NeonSyndicate
{
    // The two become one, and how they leave the ring: he does not break like an echo, he is a person. He says his last word, his beast
    // stands beside him, and a light takes both.
    public sealed partial class RivalDuel
    {
        private void BeginMerge()
        {
            Next(Phase.Merge);
            _do = BeastDo.Join;
            RivalFx.Merge(_man.transform.position, RivalRules.MergeSeconds);
            BattleSounds.Play(BattleSounds.Clip.WardUp, WarFamily.Glass, _man.ChestPosition, 1f, 0.5f);
            PetTitle.Show("SYNKRASIS", "The two become one.", new Color(1f, 0.42f, 0.36f), 2.4f, false);
        }

        private void TickMerge(PlayerController p)
        {
            _man.RivalHold(_man.transform.position, 0f, p.transform.position);
            _man.RivalRaise(1f);
            float burst = 0.8f * RivalRules.MergeSeconds;
            if (_one == null && _phaseT >= burst && _beast != null)
            {
                _one = LookRivalBody.Show(_man, _beast);
                // Without the made body on this PC he grows and stays himself.
                if (_one == null && _man.Anim != null) _man.Anim.Grow = 1.3f;
                _beast.Despawn(false);
                _beast = null;
                _man.DisplayName = RivalRules.Both;
                BattleSounds.Play(BattleSounds.Clip.ClashWin, WarFamily.Glass, _man.ChestPosition, 1f, 0.6f);
                CreatureAudio.Play(CreatureSpeciesDb.Get(BondIds.NeonJackal), CreatureCry.Roar, _man.ChestPosition, 3f);
                if (_one != null)
                {
                    _one.Burn(1f);
                    _one.Roar(1.2f);
                }
                if (Game.Cam != null) Game.Cam.Shake(0.5f);
                Pad.Rumble(0.7f, 0.5f, 0.3f);
            }
            if (_phaseT >= RivalRules.MergeSeconds) Begin(p);
        }

        /// <summary>The bout is over: he stops, says his word and leaves.</summary>
        public void Leave(bool won)
        {
            if (_phase >= Phase.Leave) return;
            EndMove();
            _line = false;
            _won = won;
            Next(Phase.Leave);
            if (_man == null) return;
            _man.RivalRest();
            if (_one != null)
            {
                // They part again: he stands there himself, and Vesk beside him.
                _one.End();
                _one = null;
                BattleFx.Shards(WarFamily.Glass, _man.ChestPosition, Vector3.up, 9f, 0.9f, 0.3f, 0.8f, 18);
                BattleFx.Glint(_man.ChestPosition, WarFamily.Glass, 4f, 12f, 0.7f);
                _man.DisplayName = RivalRules.Person;
                _beastAt = Inside(_man.transform.position + _man.transform.right * 2.8f);
                if (Game.Player != null) BringBeast(0.5f, Game.Player);
            }
            else if (_man.Anim != null) _man.Anim.Grow = 1f;
            if (_beast != null && !_beast.IsDead)
            {
                _beast.Health.Invulnerable = true;
                _do = BeastDo.Stand;
                if (!_beast.Led) _beast.LedTake(this);
            }
            if (won) Say(Fight == 1 ? 3 : Fight == 2 ? 7 : 11, 5f);
        }

        /// <summary>One frame after the bout, until both are gone.</summary>
        public void TickLeaving(float dt)
        {
            if (_phase != Phase.Leave) return;
            _phaseT += dt;
            if (_phaseT < (_won ? 5f : 1.8f)) return;
            if (_man != null) _place.StepOut(_man.transform.position, WarFamily.Glass);
            End();
        }

        /// <summary>Everything of the two goes at once.</summary>
        public void End()
        {
            EndMove();
            _line = false;
            Next(Phase.Gone);
            if (_one != null) _one.End();
            _one = null;
            if (_beast != null) _beast.Despawn(false);
            _beast = null;
            if (_man != null) Object.Destroy(_man.gameObject);
            _man = null;
        }
    }
}
