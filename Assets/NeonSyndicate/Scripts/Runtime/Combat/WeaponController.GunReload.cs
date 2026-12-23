using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The reload of the player's crystal guns: it vents the heat in three beats (open, fresh crystal with a spark, close)
    /// while Malik works the gun with both hands, with one perfect moment, a small cost for a miss, and a dodge that may
    /// break it off once the fresh crystal is in. An overheated gun reloads by itself. The rules are in GunReloadRules.
    /// </summary>
    public sealed partial class WeaponController
    {
        private int _rlKey = int.MinValue;
        private float _rlSeconds = 1f, _rlFrom, _rlTo;
        private float _rlPose = -1f;
        private int _rlBeats;
        private bool _rlTried, _rlDodged;
        private int _rlCount;
        private GunReloadPress _rlResult = GunReloadPress.Ignored;
        private float _rlResultAt = -9f;
        private GameObject _rlCrystal;

        /// <summary>True while the crystal gun in hand reloads (vents).</summary>
        public bool GunReloading { get { return IsPlayer && _rlKey != int.MinValue && _crHeat != null && _crHeat.IsVenting(_rlKey); } }

        /// <summary>Progress of the reload, 0 to 1.</summary>
        public float GunReloadT
        {
            get
            {
                if (!GunReloading) return 0f;
                return Mathf.Clamp01(1f - _crHeat.VentLeftOf(_rlKey) / Mathf.Max(0.05f, _crHeat.VentTotalOf(_rlKey)));
            }
        }

        /// <summary>The bright zone of this reload (shares of it), whether the one try is used up, and how the last one went.</summary>
        public float GunReloadFrom { get { return _rlFrom; } }
        /// <summary>The end of the bright zone.</summary>
        public float GunReloadTo { get { return _rlTo; } }
        /// <summary>True once reload was pressed again during this reload.</summary>
        public bool GunReloadTried { get { return _rlTried; } }
        /// <summary>What the last press did.</summary>
        public GunReloadPress GunReloadResult { get { return _rlResult; } }
        /// <summary>When it was pressed (unscaled time).</summary>
        public float GunReloadResultAt { get { return _rlResultAt; } }

        /// <summary>The reload for the pose of the arms: 0 to 1, or -1 when the hands are free (the old magazines count too).</summary>
        public float ReloadPoseT
        {
            get
            {
                if (Reloading) return Mathf.Clamp01(ReloadProgress);
                return _rlPose;
            }
        }

        private void GunReloadUpdate(WeaponDef d, CrystalBehavior b, float dt)
        {
            int key = CrystalKey(d);
            if (_rlKey != key && _rlKey != int.MinValue) GunReloadForget();
            bool venting = _crHeat.IsVenting(key);
            if (venting && _rlKey != key) GunReloadBegin(d, b, key);
            if (_rlKey == int.MinValue) return;
            if (!venting)
            {
                GunReloadFinish(d, dt);
                return;
            }
            // The hand is free for the crystal: no casting pose over it.
            _castPulse04G = 0f;
            float t = GunReloadT;
            _rlPose = Mathf.MoveTowards(Mathf.Max(0f, _rlPose), t, dt * 3.5f);
            GunReloadPad(d, t);
            if (!_crHeat.IsVenting(key)) return;
            float pitch = GunFeelRules.Maker(GunFeelRules.MakerOf(d)).Pitch;
            if (_rlBeats == 0 && t >= GunReloadRules.BeatOpen) GunBeat(GunFeelSounds.Clip.Open, pitch, 0.12f, 0.2f);
            if (_rlBeats == 1 && t >= GunReloadRules.BeatCrystal)
            {
                GunBeat(GunFeelSounds.Clip.Crystal, pitch, 0.2f, 0.45f);
                GunSpark(CrystalSparkColor(d), 5);
            }
            if (_rlBeats == 2 && t >= GunReloadRules.BeatClose) GunBeat(GunFeelSounds.Clip.Close, pitch, 0.3f, 0.2f);
            ShowSpareCrystal(_rlPose > 0.4f && _rlPose < GunReloadRules.BeatCrystal, d);
            bool dodging = Game.Player != null && Game.Player.Combat != null && Game.Player.Combat.State == PlayerCombat.Phase.Dodging;
            if (dodging && !_rlDodged && GunReloadRules.DodgeCancels(t))
            {
                _crHeat.CutVent(key);
                MirrorCrystalHeat(d);
                GunReloadForget();
                return;
            }
            _rlDodged = dodging;
        }

        private void GunReloadBegin(WeaponDef d, CrystalBehavior b, int key)
        {
            int maker = GunFeelRules.MakerOf(d);
            float left = _crHeat.VentLeftOf(key), total = _crHeat.VentTotalOf(key);
            bool fresh = left >= total - 0.15f;
            _rlKey = key;
            _rlTried = !fresh;
            _rlDodged = true;
            _rlResult = GunReloadPress.Ignored;
            _rlResultAt = -9f;
            if (fresh) _crHeat.SetVentLength(key, GunPartRules.ReloadSeconds(d, b, _crHeat.HeatOf(key)));
            _rlSeconds = _crHeat.VentTotalOf(key);
            GunReloadRules.Zone(maker, _rlCount, _rlSeconds, out _rlFrom, out _rlTo);
            if (fresh) _rlCount++;
            float t = GunReloadT;
            _rlPose = t;
            _rlBeats = t >= GunReloadRules.BeatClose ? 3 : t >= GunReloadRules.BeatCrystal ? 2 : t >= GunReloadRules.BeatOpen ? 1 : 0;
            MoveBook.Teach("gun.reload");
        }

        /// <summary>
        /// Reload was pressed while the gun already vents: this is the try for the perfect moment. Returns false when no
        /// reload of this gun runs (the press then starts one).
        /// </summary>
        private bool GunReloadPressed(WeaponDef d, int key)
        {
            if (_rlKey != key || !_crHeat.IsVenting(key)) return false;
            GunReloadPress r = GunReloadRules.Press(GunReloadT, _rlFrom, _rlTo, _rlTried);
            if (r != GunReloadPress.Ignored) GunReloadJudged(d, key, r);
            return true;
        }

        private void GunReloadJudged(WeaponDef d, int key, GunReloadPress r)
        {
            _rlTried = true;
            _rlResult = r;
            _rlResultAt = Time.unscaledTime;
            float pitch = GunFeelRules.Maker(GunFeelRules.MakerOf(d)).Pitch;
            if (r == GunReloadPress.Perfect)
            {
                _crHeat.FinishVent(key);
                _gfPowerUntil = Time.time + GunReloadRules.PerfectSeconds;
                GunFeelSounds.Play(GunFeelSounds.Clip.Perfect, MuzzlePosition, 0.75f, Mathf.Lerp(1f, pitch, 0.5f));
                GunSpark(UIKit.Gold, 14);
                if (Pad.LastUsed) Pad.Rumble(0.35f, 0.7f, 0.14f);
                CrystalFlash("Perfect reload", UIKit.Gold);
                GunFeelSystem.CountPerfect();
            }
            else
            {
                _crHeat.ExtendVent(key, GunReloadRules.Cost(_rlSeconds));
                GunFeelSounds.Play(GunFeelSounds.Clip.Miss, MuzzlePosition, 0.6f, pitch);
                if (Pad.LastUsed) Pad.Rumble(0.4f, 0.1f, 0.12f);
            }
            MirrorCrystalHeat(d);
        }

        /// <summary>
        /// On a pad the reload is a tap that only counts when the button is let go. The perfect moment is judged on the
        /// press itself, so nobody misses it by a slow thumb.
        /// </summary>
        private void GunReloadPad(WeaponDef d, float t)
        {
            if (_rlTried || InVehicle || !Pad.Connected || GInput.GameplayBlocked || Game.State != GameState.Playing) return;
            if (!Pad.Down(PadButton.DDown) || Pad.Held(PadButton.LB)) return;
            if (GunReloadRules.Press(t, _rlFrom, _rlTo, _rlTried) == GunReloadPress.Ignored) return;
            Pad.Consume(PadButton.DDown);
            GunReloadPressed(d, _rlKey);
        }

        /// <summary>The vent is over (by itself, by a perfect press or by a Resonance Burst): the hands finish the movement.</summary>
        private void GunReloadFinish(WeaponDef d, float dt)
        {
            if (_rlBeats < 3)
            {
                if (_rlResult != GunReloadPress.Perfect) GunBeat(GunFeelSounds.Clip.Close, GunFeelRules.Maker(GunFeelRules.MakerOf(d)).Pitch, 0.25f, 0.2f);
                _rlBeats = 3;
            }
            ShowSpareCrystal(false, d);
            _castPulse04G = 0f;
            _rlPose = Mathf.MoveTowards(Mathf.Max(_rlPose, 0.55f), 1f, dt * 3.4f);
            // Shooting again takes the hands back at once.
            if (_rlPose >= 1f || Time.time - _gfShotAt < 0.05f) GunReloadForget();
        }

        private void GunReloadForget()
        {
            _rlKey = int.MinValue;
            _rlPose = -1f;
            ShowSpareCrystal(false, null);
        }

        private void GunBeat(GunFeelSounds.Clip clip, float pitch, float low, float high)
        {
            _rlBeats++;
            GunFeelSounds.Play(clip, MuzzlePosition, 0.55f, pitch);
            if (Pad.LastUsed) Pad.Rumble(low, high, 0.06f);
        }

        // ------------------------------------------------------------------ what one sees

        private static Color CrystalSparkColor(WeaponDef d)
        {
            Color c = d != null && d.Loot != null ? GearSystem.RarityColor(d.Loot.Rarity) : UIKit.Cyan;
            return Color.Lerp(c, Color.white, 0.25f);
        }

        private Vector3 GunHeart { get { return Rig != null && Rig.HandR != null ? Vector3.Lerp(Rig.HandR.position, MuzzlePosition, 0.35f) + Vector3.up * 0.04f : MuzzlePosition; } }

        private void GunSpark(Color c, int sparks)
        {
            if (Game.Fx == null) return;
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            Vector3 at = GunHeart;
            Game.Fx.Sparks(at, Vector3.up * 1.6f, calm ? Mathf.Max(2, sparks / 3) : sparks);
            if (!calm) Game.Fx.Flash(at, c, 1.6f, 3f, 0.12f);
        }

        /// <summary>The fresh crystal in Malik's left hand on its way from the belt to the gun.</summary>
        private void ShowSpareCrystal(bool show, WeaponDef d)
        {
            if (!show)
            {
                if (_rlCrystal != null && _rlCrystal.activeSelf) _rlCrystal.SetActive(false);
                return;
            }
            if (Rig == null || Rig.HandL == null) return;
            if (_rlCrystal == null) _rlCrystal = GunFeelSystem.MakeCrystal(Rig.HandL);
            if (_rlCrystal == null || _rlCrystal.activeSelf) return;
            Color c = CrystalSparkColor(d);
            Renderer r = _rlCrystal.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = Mats.Emissive(new Color(c.r, c.g, c.b), 1.6f);
            _rlCrystal.SetActive(true);
        }

        // ------------------------------------------------------------------ debug (GunFeelSystem)

        /// <summary>Heats the crystal gun in hand to 85 percent and starts its reload.</summary>
        internal void DebugHeatAndReload()
        {
            WeaponDef d = Current;
            if (!IsPlayer || BehaviorOf(d) == CrystalBehavior.None) return;
            EnsureCrystal();
            int key = CrystalKey(d);
            _crHeat.Add(key, Mathf.Max(0f, 0.85f - _crHeat.HeatOf(key)), 1.5f);
            StartReload();
        }

        /// <summary>Counts as a press in the perfect moment (starts a reload first when none runs).</summary>
        internal void DebugPerfect()
        {
            WeaponDef d = Current;
            if (!IsPlayer || BehaviorOf(d) == CrystalBehavior.None) return;
            if (!GunReloading) DebugHeatAndReload();
            int key = CrystalKey(d);
            if (_rlKey != key) GunReloadBegin(d, BehaviorOf(d), key);
            if (GunReloading) GunReloadJudged(d, key, GunReloadPress.Perfect);
        }
    }
}
