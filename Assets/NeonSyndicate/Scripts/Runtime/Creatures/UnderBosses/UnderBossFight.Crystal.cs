using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Small doors for the crystal attack of the Matron, the Vaultbreaker and the Regent (BossCrystal): when the fight leaves
    /// room for it, how the body stands and what pose it takes while the attack is wound up, and the window a good answer
    /// opens. The fight's own moves, phases and rewards are not changed.
    /// </summary>
    public abstract partial class UnderBossFight
    {
        /// <summary>How near a mark of the room (a furnace ring) may lie to the player when the attack begins.</summary>
        private const float CrystalClear = 7f;
        private float _crystalFrom, _crystalLands, _crystalUntil = -9f;
        private Vector3 _crystalFace;
        private bool _crystalPress, _crystalHurt;

        /// <summary>None of its own attacks is winding up, burning or on the ground near the player, and it does not stand open.</summary>
        internal bool CrystalFree
        {
            get
            {
                float now = Time.time;
                if (State != FightState.Fighting || CurrentBeat != Beat.Idle || Window.IsOpen(now) || now < _phasePauseUntil || MovePending) return false;
                for (int i = 0; i < _hazards.Count; i++)
                {
                    Hazard h = _hazards[i];
                    if (h.Kind == HazardKind.Pool || h.Burst) continue;
                    if (h.Kind != HazardKind.Ring || MathUtil.FlatDistance(PlayerFeet, h.Center) < h.Radius + CrystalClear) return false;
                }
                return true;
            }
        }

        /// <summary>The attack may go on: the fight runs, and the body has begun nothing else and does not stand open meanwhile.</summary>
        internal bool CrystalGoesOn
        {
            get { return State == FightState.Fighting && CurrentBeat == Beat.Idle && !Window.IsOpen(Time.time) && Time.time >= _phasePauseUntil; }
        }

        /// <summary>Its next own attack waits a moment longer.</summary>
        internal void CrystalWait(float seconds) { NextMoveAt = Mathf.Max(NextMoveAt, Time.time + seconds); }

        /// <summary>Breaks off what it is winding up (debug call only). False while something of its own is under way.</summary>
        internal bool CrystalMakeRoom()
        {
            if (State != FightState.Fighting) return false;
            CancelTelegraph(null);
            if (CurrentBeat == Beat.Recovery) FinishMove(Time.time);
            return CurrentBeat == Beat.Idle;
        }

        /// <summary>The body plants itself and winds up: the sign takes these seconds, all of it no longer than total.</summary>
        internal void CrystalBegin(Vector3 face, float sign, float total)
        {
            _crystalFrom = Time.time;
            _crystalLands = _crystalFrom + sign;
            _crystalUntil = _crystalFrom + total;
            _crystalFace = face;
            _crystalPress = false;
            CrystalWait(total + 0.5f);
        }

        /// <summary>It turns towards this side while it winds up.</summary>
        internal void CrystalFace(Vector3 face) { _crystalFace = face; }

        /// <summary>The body stands still for some seconds more (a clash).</summary>
        internal void CrystalStay(float seconds)
        {
            _crystalUntil = Mathf.Max(_crystalUntil, Time.time + seconds);
            CrystalWait(seconds + 0.5f);
        }

        /// <summary>The body holds its blow against the player's (true while a clash runs).</summary>
        internal void CrystalPress(bool on)
        {
            _crystalPress = on;
            CrystalStay(0.35f);
        }

        /// <summary>The attack is over: the fight goes on.</summary>
        internal void CrystalEnd()
        {
            _crystalUntil = -9f;
            _crystalPress = false;
        }

        /// <summary>The blow came down: the arm that struck follows through.</summary>
        internal virtual void CrystalLanded() { }

        /// <summary>The part of the body the attack comes from.</summary>
        internal virtual Transform CrystalHand { get { return Body; } }

        /// <summary>The move whose pose the body borrows while it winds up.</summary>
        protected virtual UBossMove CrystalPose { get { return UBossMove.None; } }

        /// <summary>How fast it turns after the player while it winds up (degrees per second).</summary>
        protected virtual float CrystalTurn { get { return 160f; } }

        /// <summary>The same for the attack: a blow never comes from where the body does not look.</summary>
        internal float CrystalTurnRate { get { return CrystalTurn; } }

        /// <summary>How far the wind-up pose stays up after it landed, 0 to 1. Minus 1: the body follows through.</summary>
        protected virtual float CrystalAfter { get { return -1f; } }

        /// <summary>The move whose window a good answer opens (its weak point, its bonus and its line).</summary>
        protected virtual UBossMove CrystalWindow { get { return UBossMove.None; } }

        /// <summary>What a good answer breaks on a body that has no balance to lose.</summary>
        internal virtual void CrystalBalance(float share) { }

        /// <summary>It stands open for some seconds, by its own rules.</summary>
        internal void CrystalOpen(float seconds)
        {
            if (State != FightState.Fighting) return;
            CancelTelegraph(null);
            UBossPart focus;
            float mul;
            string label;
            WindowFor(CrystalWindow, out focus, out mul, out label);
            OpenWindow(Time.time, seconds, mul, focus, label);
        }

        /// <summary>A lost clash hurts the whole body: no part takes more or less of it.</summary>
        internal void CrystalHurt(DamageInfo info)
        {
            if (Health == null) return;
            _crystalHurt = true;
            try { Health.TakeDamage(info); }
            finally { _crystalHurt = false; }
        }

        // Called by the frame right after the fight's own movement: a body that winds up stays where it stood and turns.
        private void StandForCrystal(Vector3 stood, float looked, float dt)
        {
            if (Time.time >= _crystalUntil || State != FightState.Fighting || Body == null) return;
            Body.position = stood;
            BodyYaw = looked;
            if (_crystalFace.sqrMagnitude > 0.01f) TurnToward(_crystalFace, CrystalTurn, dt);
        }

        // The pose of one of its own moves is borrowed for the time of the drawing only; the fight's state is put back at once.
        private void PoseBody(float dt, float now)
        {
            UBossMove pose = now < _crystalUntil && State == FightState.Fighting ? CrystalPose : UBossMove.None;
            if (pose == UBossMove.None)
            {
                AnimateBody(dt, now);
                return;
            }
            UBossMove move = Move;
            Beat beat = CurrentBeat;
            float start = BeatStart, until = BeatUntil;
            try
            {
                // How far up the pose stands: it rises with the sign, and a clash or a ray holds it there.
                float hold = _crystalPress ? 0.6f : now >= _crystalLands ? CrystalAfter : -1f;
                Move = pose;
                CurrentBeat = hold >= 0f || now < _crystalLands ? Beat.Telegraph : Beat.Active;
                BeatStart = hold >= 0f ? now - hold : _crystalFrom;
                BeatUntil = hold >= 0f ? now + 1f - hold : _crystalLands;
                AnimateBody(dt, now);
            }
            finally
            {
                Move = move;
                CurrentBeat = beat;
                BeatStart = start;
                BeatUntil = until;
            }
        }
    }

    public sealed partial class CinderMatronFight
    {
        // The ring of embers comes from the lash of her tail.
        protected override UBossMove CrystalPose { get { return UBossMove.MaTailSweep; } }

        internal override Transform CrystalHand { get { return _heart != null ? _heart : Body; } }

        /// <summary>Her shell cracks for a moment: the ember heart is not the only place that hurts her then.</summary>
        internal override void CrystalBalance(float share) { _crackedUntil = Mathf.Max(_crackedUntil, Time.time + 6f * share); }
    }

    public sealed partial class VaultbreakerFight
    {
        protected override UBossMove CrystalPose { get { return UBossMove.VbHammer; } }

        internal override Transform CrystalHand { get { return _foreL != null ? _foreL : Body; } }

        // It turns slowly: whoever runs round its flank is out of the blow.
        protected override float CrystalTurn { get { return TurnRate * 2f; } }

        internal override void CrystalLanded() { _slam = 1f; }

        /// <summary>The blow that came back runs through the seam that is cracked most.</summary>
        internal override void CrystalBalance(float share)
        {
            int seam = -1;
            for (int i = 0; i < 3; i++)
            {
                if (_broken[i] || _seam[i] == null || i == 2 && Phase < 1) continue;
                if (seam < 0 || _fracture[i] > _fracture[seam]) seam = i;
            }
            if (seam < 0) return;
            // Never the last bit: breaking a seam stays the work of the player's hits.
            float full = VaultHeat.SeamThreshold(Diff);
            _fracture[seam] = Mathf.Min(full * 0.95f, _fracture[seam] + full * share);
            _seamFlash[seam] = 1f;
        }
    }

    public sealed partial class KilnRegentFight
    {
        // The crown gathers light as for its great pulse.
        protected override UBossMove CrystalPose { get { return UBossMove.RgDisruption; } }

        protected override float CrystalAfter { get { return 1f; } }

        // Its arms and its chest are in reach of a fist, its crown is not.
        protected override UBossMove CrystalWindow { get { return UBossMove.RgSlam; } }

        internal override Transform CrystalHand { get { return _crown != null ? _crown : Body; } }
    }
}
