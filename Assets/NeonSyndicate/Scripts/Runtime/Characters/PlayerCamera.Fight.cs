using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The camera in a fight with the gauntlets: it eases back and a little up (more with many enemies around) and home again
    /// some seconds after the fight. With a locked target it stands so that Malik and the target are both in the picture: beside
    /// the line between them when the target is near, never so far round that the target leaves the picture, tilted so that a
    /// target thrown into the air stays in view. The player's stick and mouse still turn it, inside those limits. Scenery that
    /// is only drawn (CameraScenery) is looked over instead of sat behind. Aiming, cover, travel powers, free running, vehicles
    /// and cutscenes never come here. The numbers are in FightCamRules.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        private float _fight, _fightFoes = 1f, _fightScanAt = -9f, _fightExtra, _sceneLift, _sceneScanAt = -9f, _breach, _sire, _grown;
        private int _foesNear = 1;
        private float _ownPitch, _ownLast, _ownAt = -9f;
        private readonly List<Vector3> _sceneMin = new List<Vector3>(), _sceneMax = new List<Vector3>();

        /// <summary>0 to 1: how far the fight camera is out (for the debug read out and tests in the running game).</summary>
        public float FightBlend { get { return _fight; } }

        /// <summary>The extra tilt in degrees with which the camera looks over scenery right now.</summary>
        public float SceneryLift { get { return _sceneLift; } }

        /// <summary>His hands are bare and nothing else owns the view.</summary>
        private static bool FightCamFree(PlayerController p, bool aim)
        {
            if (p == null || p.Combat == null || aim || p.Aiming || p.InCover || p.CoverDashing || p.Climbing) return false;
            if (p.TravelState != TravelMode.None || p.Gliding || p.FreeRunState != FreeRunState.None) return false;
            return Act.Bare;
        }

        /// <summary>Eases the fight camera out and home, and counts the enemies around him four times a second.</summary>
        private void FightTick(PlayerController p, bool aim, CharacterBase locked, float dt)
        {
            bool free = FightCamFree(p, aim);
            // A breach holds it for its whole run: in the breath between two waves the camera would else creep in and out.
            bool on = free && (CombatDirector.InCombat || locked != null || HordeSystem.InBreach);
            _fight = Mathf.MoveTowards(_fight, on ? 1f : 0f, dt * (on ? FightCamRules.EaseIn : free ? FightCamRules.EaseHome : 3f));
            _breach = Mathf.MoveTowards(_breach, HordeSystem.InBreach ? 1f : 0f, dt * FightCamRules.BreachEase);
            // A grown pet beside him, and far more its ancient shape, needs room in the picture.
            _sire = Mathf.MoveTowards(_sire, Game.Bonds != null ? Game.Bonds.SireView : 0f, dt * FightCamRules.SireEase);
            _grown = Mathf.MoveTowards(_grown, Game.Bonds != null && on ? Game.Bonds.GrownView : 0f, dt * 0.8f);
            if (_fight <= 0f)
            {
                _fightFoes = 1f;
                _fightExtra = 0f;
                return;
            }
            if (Time.unscaledTime - _fightScanAt > 0.25f)
            {
                _fightScanAt = Time.unscaledTime;
                _foesNear = CountFoes(p);
            }
            _fightFoes = Mathf.MoveTowards(_fightFoes, Mathf.Max(1, _foesNear), dt * 2f);
            if (locked == null)
            {
                _fightExtra = Mathf.Lerp(_fightExtra, 0f, MathUtil.Damp(3f, dt));
                if (SireHolds) SireTurn(dt);
                else if (_fight > 0.5f && _noLookTime > FightCamRules.SwingAfter) SwingRoundBodies(p, dt);
            }
        }

        private static int CountFoes(PlayerController p)
        {
            Vector3 at = p.transform.position;
            float rr = FightCamRules.FoeRange * FightCamRules.FoeRange;
            int n = 0;
            foreach (NpcController c in NpcController.All)
                if (c != null && !c.IsDead && c.State == NpcState.Fight && c.Target == p && (c.transform.position - at).sqrMagnitude < rr) n++;
            for (int i = 0; i < Creature.All.Count; i++)
            {
                Creature c = Creature.All[i];
                if (c != null && c.IsEngaged && !c.IsDead && (c.transform.position - at).sqrMagnitude < rr) n++;
            }
            return n;
        }

        /// <summary>Seconds since he last tilted the view himself.</summary>
        private float _noTilt;

        /// <summary>
        /// In a fight without a lock the view goes home by itself when he leaves the tilt alone: a lock on something that flew, an
        /// aimed far move or a tall boss must not leave it tipped to the sky for the rest of the fight.
        /// </summary>
        private void FightLevel(bool locked, float tilt, float dt)
        {
            _noTilt = Mathf.Abs(tilt) > 0.01f ? 0f : _noTilt + dt;
            if (locked || _fight < 0.5f || _noTilt < FightCamRules.LevelAfter) return;
            float home = FightCamRules.Level(Pitch);
            if (Mathf.Abs(home - Pitch) > 0.05f) Pitch = Mathf.Lerp(Pitch, home, MathUtil.Damp(FightCamRules.LevelSpeed, dt));
        }

        /// <summary>Metres the view point rises in a fight.</summary>
        private float FightRise() { return FightCamRules.Rise * Smooth(_fight); }

        /// <summary>Further back and a little wider. Called after the duel framing, before the limits of rooms and passages.</summary>
        private void FightFraming(ref float dist, ref float fov)
        {
            bool reduced = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            float s = Smooth(_sire);
            dist += FightCamRules.SireBack * s + FightCamRules.GrownBack * Smooth(_grown) * (1f - s);
            if (!reduced) fov += FightCamRules.SireWide * s;
            if (_fight <= 0f) return;
            float k = Smooth(_fight);
            dist += (FightCamRules.Pull(_fightFoes) + _fightExtra) * k * Mathf.Lerp(1f, OneRules.FightBack, Smooth(_oneBlend));
            fov += FightCamRules.Fov(_fightFoes, reduced) * k;
            // A swarm is more than the count of foes can say: one more step back and a wider view while a breach runs.
            if (_breach <= 0f) return;
            float b = Smooth(_breach) * k;
            dist += FightCamRules.BreachBack * b;
            if (!reduced) fov += FightCamRules.BreachWide * b;
        }

        private static float Smooth(float k) { return k * k * (3f - 2f * k); }

        /// <summary>True while the ancient sire of a pet is out: then nothing but the player and SireTurn turns the view.</summary>
        private bool SireHolds { get { return _sire > 0.02f && Game.Bonds != null && Game.Bonds.SireView > 0f; } }

        /// <summary>
        /// The greatest thing in the fight must never stand outside the picture: left alone, the view turns softly to the sire until
        /// it stands beside Malik, and rests there.
        /// </summary>
        private void SireTurn(float dt)
        {
            Vector3 at;
            if (_noLookTime < FightCamRules.SireAfter || !Game.Bonds.SireSpot(out at)) return;
            Vector3 to = MathUtil.Flat(at - transform.position);
            if (to.sqrMagnitude > 4f) Yaw += FightCamRules.SireTurn(Mathf.DeltaAngle(Yaw, MathUtil.YawOf(to)), dt);
        }

        /// <summary>Degrees the view tilts up while the ancient sire of a pet towers over the fight.</summary>
        private float SireLook() { return FightCamRules.SireTilt * Smooth(_sire); }

        /// <summary>The player's own look while a target is locked: it still turns the camera, a little slower.</summary>
        private Vector2 FightLook(PlayerController p, Vector2 look)
        {
            return _fight > 0.01f && FightCamFree(p, p.AimingDownSights) ? look * FightCamRules.LockedLook : Vector2.zero;
        }

        /// <summary>
        /// Holds a locked target of man size: turns and tilts the camera only as far as it takes to keep Malik and the target in
        /// the picture. False when the fight camera is not on (a gun, a great beast): then the older lock framing runs.
        /// </summary>
        private bool FightLock(PlayerController p, CharacterBase t, Vector3 flat, float dt)
        {
            if (_fight <= 0.01f || t == null || t.BodyRadius >= 1.2f || !FightCamFree(p, p.AimingDownSights)) return false;
            float away = flat.magnitude, line = MathUtil.YawOf(flat), off = Mathf.DeltaAngle(line, Yaw);
            float dist = Mathf.Max(2f, DistanceToPivot > 0.5f ? DistanceToPivot : _dist);
            float aspect = Cam != null ? Cam.aspect : 1.78f;
            float most = FightCamRules.MaxSide(away, dist, FightCamRules.HalfWide(_fov, aspect) * FightCamRules.KeepSide);
            float least = FightCamRules.MinSide(Mathf.Max(0.3f, away), dist);
            float want = FightCamRules.SideYaw(off, ShoulderLeft ? 1f : -1f, least, most);
            // While the player turns the camera himself it follows gently; left alone, or far outside, it comes firmly.
            bool hands = _noLookTime < 0.35f;
            float wrong = Mathf.Abs(Mathf.DeltaAngle(off, want));
            if (wrong > 0.05f) Yaw = Mathf.LerpAngle(Yaw, line + want, MathUtil.Damp(hands && wrong < 14f ? 2.5f : 7f, dt));

            // Up and down: Malik from feet to head and the target from feet to head, also when it flies.
            float feet = p.transform.position.y - _pivot.y, low = t.transform.position.y - _pivot.y, high = low + Mathf.Max(1f, t.BodyHeight);
            float rest = FightCamRules.Rest(low, high, feet, 0.3f, away, _fightFoes);
            // The tilt he asked for himself: his own look moves it, left alone it goes home. What the camera had to add to keep both
            // in the picture is never taken for his wish, or one squeeze against a wall would leave the view tipped for good.
            if (Time.unscaledTime - _ownAt > 0.5f) _ownPitch = Mathf.Clamp(Pitch, -20f, 24f);
            else _ownPitch = Mathf.Clamp(_ownPitch + (Pitch - _ownLast), -25f, 45f);
            _ownAt = Time.unscaledTime;
            _ownPitch = Mathf.Lerp(_ownPitch, rest, MathUtil.Damp(_noLookTime > 1.5f ? 3f : 0.3f, dt));
            // A wall at his back takes the distance, not the angle.
            float open = Mathf.Max(dist, _dist * 0.85f);
            float extra;
            float fit = FightCamRules.FitPitch(away, want, low, high, feet, 0.3f, open - _fightExtra * Smooth(_fight), _ownPitch, _fov * 0.5f * FightCamRules.KeepTall, out extra);
            Pitch = Mathf.Lerp(Pitch, fit, MathUtil.Damp(Mathf.Abs(fit - Pitch) > 10f ? 8f : 4f, dt));
            _fightExtra = Mathf.Lerp(_fightExtra, extra, MathUtil.Damp(extra > _fightExtra ? 6f : 2f, dt));
            _ownLast = Pitch;
            return true;
        }

        // ------------------------------------------------------------------ scenery that is only drawn

        /// <summary>The extra tilt that takes the camera over scenery between it and Malik (a cloth roof, a post). Eased.</summary>
        private float FightSceneLift(PlayerController p, float yaw, float dt)
        {
            if (_fight <= 0.01f)
            {
                _sceneLift = Mathf.Lerp(_sceneLift, 0f, MathUtil.Damp(4f, dt));
                if (_sceneLift < 0.05f) { _sceneLift = 0f; _sceneMin.Clear(); _sceneMax.Clear(); }
                return _sceneLift;
            }
            if (Time.unscaledTime - _sceneScanAt > 0.25f)
            {
                _sceneScanAt = Time.unscaledTime;
                CameraScenery.Near(_pivot, _dist + 3f, _sceneMin, _sceneMax);
            }
            float want = 0f;
            if (_sceneMin.Count > 0)
            {
                want = FightCamRules.Lift(_pivot, yaw, Pitch, _dist, _sceneMin, _sceneMax);
                // Nothing looks over it: stay where the view is and let the distance give way (FightSceneClamp).
                if (want < 0f) want = _sceneLift;
            }
            _sceneLift = Mathf.Lerp(_sceneLift, want, MathUtil.Damp(want > _sceneLift ? 12f : 2f, dt));
            if (Mathf.Abs(_sceneLift - want) < 0.05f) _sceneLift = want;
            return _sceneLift;
        }

        /// <summary>What is left of the way to the camera when drawn scenery still stands in it: the camera stops in front of it.</summary>
        private float FightSceneClamp(Vector3 pivot, Vector3 back, float dist)
        {
            if (_fight <= 0.01f || _sceneMin.Count == 0) return dist;
            float at = FightCamRules.Blocked(pivot, pivot + back * dist, _sceneMin, _sceneMax);
            return at >= 1f ? dist : Mathf.Max(0.9f, dist * at - 0.25f);
        }
    }
}
