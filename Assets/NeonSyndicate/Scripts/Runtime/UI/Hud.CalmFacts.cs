using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The calm screen, reading: once per frame Hud looks at the game, notes what changed since the last frame, and lets
    /// CalmHud decide what may be seen. Banners wait in a line here, so a new one never cuts the last one off.
    /// </summary>
    public sealed partial class Hud
    {
        private readonly CalmBanners _calmLine = new CalmBanners();
        private int _calmWeapon = -1, _calmAmmoNow, _calmStars = -1, _calmMoney = int.MinValue, _calmLumen = int.MinValue, _calmTonics = -1, _calmPower = -1, _calmRewards = -1;
        private float _calmShot, _calmCharge = -1f, _calmEnergy, _calmPet = 1f, _calmGoal = -1f;
        private string _calmObjective, _calmLead, _calmQuest;
        private bool _calmEcho, _calmGadget;
        private District _calmDistrict = (District)(-1);
        private int _calmBossFrame = -99;
        private float _calmBossRise = CalmLayout.BossRise;

        /// <summary>One frame of the calm screen. Nothing happens with the setting "Screen: Full".</summary>
        private void UpdateCalm(float dt)
        {
            if (!CalmHud.On)
            {
                _calmLine.Clear();
                return;
            }
            PlayerController p = Game.Player;
            // Words of the last game do not belong into the next one.
            if (Game.State == GameState.Loading || Game.State == GameState.Title)
            {
                _bannerTime = 0f;
                _calmLine.Clear();
                _notes.Clear();
            }
            CalmFacts f = CalmHud.Facts;
            f.Tick(dt);
            if (p != null && Game.IsPlaying && !CalmHud.Forced) ReadCalm(f, p);
            // The next banner comes when the last one has gone.
            CalmBanners.Item next;
            _calmLine.Shorten(ref _bannerTime, ref _bannerMax);
            if (_bannerTime <= 0f && _calmLine.Count > 0 && !CalmHud.MenuOpen && _calmLine.Next(Time.unscaledTime, out next)) ShowBanner(next.Title, next.Sub, next.Color, next.Seconds);
            bool foot = p != null && !p.InVehicle;
            bool prompt = foot && (p.Focus != null || (p.EnterCandidate != null && !p.Entering));
            // A closed place says why, in the same box.
            _calmWhy = foot && !prompt ? Interactable.ReasonNear(p.transform.position, false) : "";
            prompt |= _calmWhy.Length > 0;
            bool warn = foot && CombatDirector.InCombat && p.Combat != null && p.Combat.CurrentMove == null && p.Combat.Stamina < 15f;
            // The entrance of a boss and a talk scene have the screen for themselves; a banner waits for their end.
            bool stage = BannerWaits;
            CalmHud.Step(dt, _bigTime > 0f && !string.IsNullOrEmpty(_bigText) && !CalmHud.MenuOpen && !stage, _bannerTime > 0f && !string.IsNullOrEmpty(_bannerTitle) && !stage, _loot.Count > 0, prompt, warn);
            UpdateCalmNotes(dt);
        }

        /// <summary>True while something else owns the picture: the entrance of a boss or a scene with a story camera.</summary>
        private static bool BannerWaits { get { return BossShow.OnStage || PetTitle.Up || (Game.State == GameState.Cutscene && !StoryEnding.Busy); } }

        /// <summary>A banner in the calm screen: at once when nothing is shown, else after the one on the screen.</summary>
        private void CalmBanner(string title, string sub, Color color, float seconds)
        {
            if (!CalmHud.On || _bannerTime <= 0f || title == _bannerTitle) ShowBanner(title, sub, color, seconds);
            else _calmLine.Add(title, sub, color, seconds, Time.unscaledTime);
        }

        private void ShowBanner(string title, string sub, Color color, float seconds)
        {
            _bannerTitle = title;
            _bannerSub = sub;
            _bannerColor = color;
            _bannerTime = seconds;
            _bannerMax = seconds;
        }

        private void ReadCalm(CalmFacts f, PlayerController p)
        {
            f.Held = CalmHud.AskedForAll();
            f.Scene = Game.Cam != null && Game.Cam.InCinematic;
            f.Fight = CombatDirector.InCombat;
            CrystalWarSystem war = CrystalWarSystem.Instance;
            f.Siege = war != null && war.Book != null && (war.Book.ActiveSiege != null || war.Book.ActiveAttack != null);
            f.SiteBusy = (Game.Strongholds != null && Game.Strongholds.Book != null && Game.Strongholds.Book.ActiveRaid != null) || (Game.Territories != null && Game.Territories.HasActiveEncounter);
            f.Pickup = Game.Loot != null && Game.Loot.PickupShown;
            f.InCover = p.InCover;
            f.CoverHint = p.InCover && p.CoverEdgeHint;
            f.Vehicle = p.InVehicle;
            f.Flying = p.TravelState != TravelMode.None;
            f.Veil = Game.Inner != null && Game.Inner.IsInner;
            f.Slim = UseCrystalCompass04O(p) && !_underground;
            f.Health = p.Health.Health / Mathf.Max(1f, p.Health.MaxHealth);
            if (Time.time - p.Health.LastDamageTime < 0.1f) f.Note(CalmBlock.Health);
            ReadCalmBody(f, p);
            ReadCalmWeapon(f, p);
            ReadCalmPurse(f);
            ReadCalmPath(f);
            ReadCalmFriends(f);
            ReadCalmQuest(f);
        }

        private void ReadCalmBody(CalmFacts f, PlayerController p)
        {
            PlayerCombat c = p.Combat;
            f.Stamina = c != null ? c.Stamina / Mathf.Max(1f, c.MaxStamina) : 1f;
            if (c != null && Changed(ref _calmTonics, c.Tonics)) f.Note(CalmBlock.Tonics);
            Abilities a = Game.Abilities;
            f.ThirdEye = a != null && a.ThirdEyeActive;
            f.Energy = a != null ? a.Energy / Mathf.Max(1f, a.MaxEnergy) : 1f;
            if (a == null) return;
            if (Changed(ref _calmPower, a.Selected) || a.Energy < _calmEnergy - 4f) f.Note(CalmBlock.PowerLine);
            _calmEnergy = a.Energy;
        }

        private void ReadCalmWeapon(CalmFacts f, PlayerController p)
        {
            WeaponController wc = p.Weapons;
            WeaponDef d = wc.Current;
            f.Aiming = p.Aiming || p.AimingDownSights || p.ShowsCoverAim;
            int ammo = !d.UsesAmmo ? 0 : d.ClipSize > 0 ? wc.Inventory.Clip[(int)d.Id] + wc.Inventory.Reserve(d.Id) * 1000 : wc.Inventory.Ammo[(int)d.Ammo];
            bool used = Changed(ref _calmWeapon, (int)d.Id) | Changed(ref _calmAmmoNow, ammo);
            used |= wc.Reloading || wc.Overheated || wc.Heat > 0.05f || wc.LastShotTime != _calmShot || WheelOpen || (p.Combat != null && p.Combat.CurrentMove != null);
            _calmShot = wc.LastShotTime;
            if (used) f.Note(CalmBlock.Weapon);
            CrystalCombat04F cc = Game.CrystalCombat;
            if (cc == null) { f.LowCharge = false; return; }
            f.LowCharge = cc.Charge < 4f;
            if (Mathf.Abs(cc.Charge - _calmCharge) < 3f) return;
            if (_calmCharge >= 0f) f.Note(CalmBlock.Resonance);
            _calmCharge = cc.Charge;
        }

        private void ReadCalmPurse(CalmFacts f)
        {
            int stars = Game.Wanted != null ? Game.Wanted.Stars : 0;
            f.Wanted = stars > 0;
            if (Changed(ref _calmStars, stars)) f.Note(CalmBlock.Wanted);
            if (Game.Economy != null && (Changed(ref _calmMoney, Game.Economy.Money) || _money.Count > 0)) f.Note(CalmBlock.Money);
            Progression pr = Game.Progress;
            if (pr == null) return;
            if (Changed(ref _calmLumen, pr.Lumen) || (_lumenGain > 0 && _lumenTime > 0f) || (pr.EchoActive && !_calmEcho)) f.Note(CalmBlock.Lumen);
            _calmEcho = pr.EchoActive;
        }

        /// <summary>Where to go: a new target, a new goal or a new part of the city brings the compass and the lead back.</summary>
        private void ReadCalmPath(CalmFacts f)
        {
            Gps g = Game.Gps;
            float goal = g == null || !g.HasTarget ? 0f : 1f + g.ActiveTarget.x * 3f + g.ActiveTarget.z * 7f;
            string lead = g != null && g.LeadOwnsRoute ? g.LeadLabel : null;
            if (!ReferenceEquals(lead, _calmLead)) { _calmLead = lead; f.Note(CalmBlock.Lead); }
            if (Mathf.Abs(goal - _calmGoal) > 60f || _lastDistrict != _calmDistrict) f.Note(CalmBlock.Compass);
            _calmGoal = goal;
            _calmDistrict = _lastDistrict;
            if (!ReferenceEquals(_objective, _calmObjective))
            {
                _calmObjective = _objective;
                f.Note(CalmBlock.Objective);
                f.Note(CalmBlock.Tracker);
            }
            // A goal that came while somebody speaks is shown afterwards, for its full time.
            else if (_subTime > 0f && f.Since(CalmBlock.Objective) < CalmRules.Keep(CalmBlock.Objective)) f.Note(CalmBlock.Objective);
        }

        private void ReadCalmFriends(CalmFacts f)
        {
            BondSystem b = Game.Bonds;
            CompanionRecord r = b != null ? b.Active : null;
            f.HasPet = r != null && r.State != (int)CompanionState.Fused;
            f.PetDown = r != null && r.State == (int)CompanionState.Downed;
            float health = r != null ? r.Health01 : 1f;
            if (health < _calmPet - 0.005f || (b != null && b.CalmTouched)) f.Note(CalmBlock.PetDetail);
            f.PetHealth = health;
            _calmPet = health;
            GadgetSystem gadgets = Game.Gadgets;
            f.HasGadget = gadgets != null && gadgets.CalmHasGadget;
            f.GadgetBusy = gadgets != null && gadgets.CalmGadgetBusy;
            f.WardBusy = gadgets != null && gadgets.CalmWardBusy;
            // One that is ready again says so for a moment.
            if (_calmGadget && !f.GadgetBusy) f.Note(CalmBlock.Gadgets);
            _calmGadget = f.GadgetBusy;
            f.ArmBusy = ArmWeapons.Instance != null && ArmWeapons.Instance.CalmArmBusy;
            if (Game.Builds != null && Changed(ref _calmRewards, Game.Builds.Ledger.PendingCount)) f.Note(CalmBlock.Rewards);
        }

        /// <summary>The line of the quest that runs: it comes back when its count changes.</summary>
        private void ReadCalmQuest(CalmFacts f)
        {
            string now = Game.Quests != null ? Game.Quests.CalmProgress : null;
            if (ReferenceEquals(now, _calmQuest)) return;
            _calmQuest = now;
            f.Note(CalmBlock.Tracker);
        }

        /// <summary>True when the number is another one than last time. The first look only remembers it.</summary>
        private static bool Changed(ref int last, int now)
        {
            if (last == now) return false;
            bool first = last == -1 || last == int.MinValue;
            last = now;
            return !first;
        }
    }
}
