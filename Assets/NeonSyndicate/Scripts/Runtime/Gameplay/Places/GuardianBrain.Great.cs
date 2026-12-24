using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The great attack of a guardian: once when a third of his health is gone and once at two thirds. He stops, lifts his
    /// weapon, and the pattern of his place is drawn on the ground in the marks every crystal fighter uses, with the best
    /// answer in the ring over his head. The first marks land after 0.7 to 0.9 seconds. The right answer to a strike that
    /// reaches the hero ends the attack and leaves him open (GuardianRules.Opening).
    /// </summary>
    public sealed partial class GuardianBrain
    {
        private const int Most = 32;

        private readonly List<BossStrike> _strikes = new List<BossStrike>(Most);
        private readonly TellMark[] _mark = new TellMark[Most];
        private readonly float[] _inside = new float[Most];
        private readonly bool[] _shown = new bool[Most], _landed = new bool[Most];
        private TellMark _flare;
        private BattleAnswer _best, _answered;
        private float _sign, _ends, _lastHit;
        private bool _signing, _listening;

        private void BeginGreat(PlayerController p)
        {
            _fired++;
            if (Place == (int)PlaceId.Well) TurnTo(GuardianRules.WellNext(Family, _worn, _heroFamily), true);
            _stage = Stage.Great;
            _t = 0f;
            _signing = true;
            _answered = BattleAnswer.None;
            _lastHit = -10f;
            _best = GuardianRules.Best(Place, Family);
            _sign = GuardianRules.Sign(CombatPressureRules.WindupScale(Settings.Difficulty));
            Npc.SetState(NpcState.Scripted);
            Vector3 feet = Npc.transform.position;
            BossPatterns.Build(GuardianRules.Move(Place), feet, p.transform.position, 0.6f, _seed + _fired * 131, 1f, _strikes);
            if (_strikes.Count > Most) _strikes.RemoveRange(Most, _strikes.Count - Most);
            _ends = 0f;
            for (int i = 0; i < _strikes.Count; i++)
            {
                BossStrike s = _strikes[i];
                s.Fill = _sign;
                s.Delay *= GuardianRules.DelayScale;
                s.At.y = feet.y + 0.05f;
                if (s.Lane) s.Length = Mathf.Min(s.Length, GuardianRules.LaneMost);
                _strikes[i] = s;
                _shown[i] = _landed[i] = false;
                _inside[i] = -10f;
                _mark[i] = null;
                _ends = Mathf.Max(_ends, s.Delay + s.Fill);
            }
            BattleSounds.Play(BattleSounds.Clip.TellBig, Family, feet + Vector3.up * 1.6f, 1f, 1f);
            PlaceSounds.Guardian(PlaceSounds.WindUp, Family, feet + Vector3.up * 1.6f, _sign);
            if (Npc.Rig != null && Npc.Rig.HandR != null) _flare = BattleFx.Flare(Npc.Rig.HandR, Family, 0.8f, _sign);
            if (Npc.Anim != null) { Npc.Anim.Telegraph = 1f; Npc.Anim.CrystalCast04G = 1f; }
        }

        private void TickGreat(PlayerController p, float dt)
        {
            if (Npc.State != NpcState.Scripted && !Npc.IsStaggered) Npc.SetState(NpcState.Scripted);
            _signing = _t < _sign;
            if (_signing && p != null) FaceTo(p.transform.position, 8f);
            if (!_signing && Npc.Anim != null) { Npc.Anim.Telegraph = 0f; Npc.Anim.CrystalCast04G = 0f; }
            bool alive = p != null && !p.IsDead && !p.InVehicle;
            Vector3 hero = alive ? p.transform.position : Vector3.zero;
            for (int i = 0; i < _strikes.Count; i++)
            {
                if (_landed[i]) continue;
                BossStrike s = _strikes[i];
                if (_t < s.Delay) continue;
                if (!_shown[i])
                {
                    _shown[i] = true;
                    _mark[i] = s.Lane ? BattleFx.Line(s.At, s.At + s.Dir * s.Length, s.Size * 2f, Family, s.Fill) : BattleFx.Ring(s.At, s.Size, Family, s.Fill);
                }
                bool on = alive && Mathf.Abs(hero.y - s.At.y) < 2.5f && s.Covers(hero);
                if (on) _inside[i] = Time.time;
                if (_t < s.Delay + s.Fill) continue;
                _landed[i] = true;
                Land(p, s, i, on);
                if (_answered == _best && _best != BattleAnswer.None)
                {
                    Opened(p);
                    return;
                }
            }
            if (_t < _ends + 0.5f) return;
            EndGreat();
            _stage = Stage.Fight;
            _t = 0f;
            if (alive) Npc.Attack(p);
        }

        private void Land(PlayerController p, BossStrike s, int i, bool on)
        {
            if (s.Lane)
            {
                for (int k = 0; k < 3; k++) BattleFx.Impact(s.At + s.Dir * (s.Length * (0.2f + 0.3f * k)), Vector3.up, Family, s.Size);
                BattleFx.Shards(Family, s.At + Vector3.up * 0.4f, s.Dir, 14f, 0.25f, 0.22f, 0.7f, 10);
            }
            else
            {
                BattleFx.Impact(s.At, Vector3.up, Family, s.Size * 0.7f);
                BattleFx.Shards(Family, s.At + Vector3.up * 0.2f, Vector3.up, 7f, 0.8f, 0.2f, 0.7f, 6);
            }
            if (i % 3 == 0) BattleSounds.Play(BattleSounds.Clip.Zone, Family, s.At, 0.8f, 1f);
            if (p == null || p.IsDead || p.InVehicle || p.Health == null) return;
            if (on)
            {
                if (Time.time - _lastHit < GuardianRules.HitGap) return;
                _lastHit = Time.time;
                Vector3 way = s.Lane ? s.Dir : MathUtil.Flat(p.transform.position - s.At);
                DamageInfo info = DamageInfo.Make(GuardianRules.Hit(p.Health.MaxHealth, Settings.Difficulty, CombatDirector.PlayerDamageTaken, s.Damage), p.ChestPosition,
                    way.sqrMagnitude > 0.01f ? way.normalized : Npc.transform.forward, Npc.gameObject, DamageType.Power);
                info.Crew = true;
                info.HasFamily = true;
                info.Family = Family;
                info.Best = _best;
                info.Flags = _best == BattleAnswer.Slip ? DamageFlags.Unblockable | DamageFlags.Heavy : _best == BattleAnswer.Guard ? DamageFlags.None : DamageFlags.Parryable | DamageFlags.Heavy;
                info.Force = 6f;
                info.Poise = info.Amount;
                _listening = true;
                try { p.Health.TakeDamage(info); }
                finally { _listening = false; }
            }
            else if (_best == BattleAnswer.Slip && Time.time - _inside[i] < 0.42f && p.Combat != null)
            {
                // He left the mark with a roll at the very last moment: that is a Slip too.
                _listening = true;
                try { p.Combat.SlippedOut(Npc, Family); }
                finally { _listening = false; }
            }
        }

        private void OnAnswered(BattleAnswer a, CharacterBase attacker, WarFamily f)
        {
            // Only what he answered while one of the great strikes touched him, and only the answer it asks for.
            if (_listening && _stage == Stage.Great && a == _best && attacker == Npc) _answered = a;
        }

        /// <summary>The right answer: the rest of the pattern is lost and he stands open.</summary>
        private void Opened(PlayerController p)
        {
            Vector3 chest = Npc.ChestPosition;
            EndGreat();
            _stage = Stage.Fight;
            _t = 0f;
            if (p != null && !p.IsDead) Npc.Attack(p);
            Npc.Open(GuardianRules.Opening(_best), true);
            PlaceSounds.Guardian(PlaceSounds.Stagger, Family, chest);
            BattleFx.Glint(chest, Family, 6f, 14f, 0.3f);
            BattleFx.Shards(Family, chest, Vector3.up, 6f, 1f, 0.2f, 0.7f, 10);
        }

        /// <summary>Takes every mark of the great attack away. Safe to call at any time.</summary>
        private void EndGreat()
        {
            for (int i = 0; i < Most; i++)
            {
                if (_mark[i] != null) _mark[i].Cancel();
                _mark[i] = null;
            }
            _strikes.Clear();
            if (_flare != null) _flare.Cancel();
            _flare = null;
            _signing = false;
            _answered = BattleAnswer.None;
            if (Npc != null && Npc.Anim != null) { Npc.Anim.Telegraph = 0f; Npc.Anim.CrystalCast04G = 0f; }
        }
    }
}
