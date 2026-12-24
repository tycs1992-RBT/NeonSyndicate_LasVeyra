using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Teaches the basics while a new player plays: one small card of the move book at a time, only when the move can be used
    /// right now, never in a talk, a cutscene, a menu or a boss fight. A move the player already does is never explained. It
    /// works in the prologue, after a skipped prologue and in Free Roam; what was learned is a player setting (MoveBook).
    /// </summary>
    public sealed class FirstSteps : MonoBehaviour
    {
        /// <summary>The seconds between two looks at the surroundings.</summary>
        private const float LookEvery = 0.25f;

        private float _nextLook, _lessonAt = -99f, _othersAt = -99f, _played, _calm, _guard, _steady, _menuFor;
        private int _candidate = -1, _shots = -1;
        private bool _mine;
        private WeaponId _weapon;
        private PlayerController _who;
        private readonly float[] _cooldown = new float[Abilities.Spells.Length];

        /// <summary>The lesson shown last, for testers.</summary>
        public static string Last { get; private set; } = "";

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics() { Last = ""; }

        /// <summary>Puts the basics into the move book.</summary>
        public void Init()
        {
            foreach (FirstLesson l in FirstStepsRules.Lessons) MoveBook.Add(l.Id, FirstStepsRules.Group, l.Title, l.Keys, l.Pad, l.Text);
        }

        private void Update()
        {
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null || Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                _who = null;
                return;
            }
            if (_who != p)
            {
                _who = p;
                _played = _calm = 0f;
                _shots = p.Weapons.ShotsFired;
                _weapon = p.Weapons.Inventory.Current;
            }
            if (Game.Menus != null && Game.Menus.IsOpen)
            {
                // The journal is a tab of the pause menu: whoever looks around in it has found it.
                _menuFor += Time.unscaledDeltaTime;
                if (_menuFor > 2.5f) MoveBook.Used("first.journal");
                return;
            }
            _menuFor = 0f;
            if (Game.State != GameState.Playing) return;
            float dt = Time.unscaledDeltaTime;
            _played += dt;
            _calm = CombatDirector.InCombat ? 0f : _calm + dt;
            Watch(p, dt);
            float now = Time.unscaledTime;
            if (MoveBook.Busy) { if (_mine) _lessonAt = Mathf.Max(_lessonAt, now - FirstStepsRules.Between * 0.5f); else _othersAt = now; }
            else _mine = false;
            if (now < _nextLook) return;
            _nextLook = now + LookEvery;
            if (MoveBook.Busy || !FirstStepsRules.Time(now - _lessonAt, now - _othersAt, _played) || Held(p)) { _candidate = -1; return; }
            int pick = FirstStepsRules.Pick(See(p), MoveBook.Known);
            if (pick != _candidate) { _candidate = pick; _steady = now; }
            if (pick < 0 || now - _steady < FirstStepsRules.Steady) return;
            _candidate = -1;
            _lessonAt = now;
            _mine = true;
            Last = FirstStepsRules.Lessons[pick].Id;
            MoveBook.Teach(Last);
        }

        /// <summary>Moments that belong to something else: talks, bosses, scenes, and the tools that take pictures.</summary>
        private static bool Held(PlayerController p)
        {
            if (p.IsDead || p.IsRagdolled || LookShots.Busy || QaTools.Busy || StoryWalk.Busy || StoryEnding.Busy || NextStepSystem.CardShows) return true;
            if (Game.Hud != null && (Game.Hud.Hidden || Game.Hud.WheelOpen)) return true;
            if (Game.Phone != null && Game.Phone.IsOpen) return true;
            if (Game.Cam != null && Game.Cam.InCinematic) return true;
            if (Game.Missions != null && Game.Missions.Active != null && Game.Missions.Active.Now.Kind == StepKind.Talk) return true;
            CharacterBase boss;
            float poise;
            string label;
            return CreatureHud.BossBar(p, out boss, out poise, out label);
        }

        /// <summary>What the player does by himself needs no card any more.</summary>
        private void Watch(PlayerController p, float dt)
        {
            PlayerCombat c = p.Combat;
            MeleeMove m = c.CurrentMove;
            if (m != null) MoveBook.Used(m.Kind == MoveKind.Heavy ? "first.heavy" : "first.light");
            if (c.State == PlayerCombat.Phase.Dodging) MoveBook.Used("first.dodge");
            if (c.State == PlayerCombat.Phase.Drinking) MoveBook.Used("first.tonic");
            _guard = c.Guarding ? _guard + dt : 0f;
            if (_guard > 0.3f) MoveBook.Used("first.guard");
            if (c.LockTarget != null) MoveBook.Used("first.lock");
            int shots = p.Weapons.ShotsFired;
            if (shots > _shots && _shots >= 0 && p.Weapons.Current.IsGun) MoveBook.Used("first.aim");
            _shots = shots;
            if (p.Weapons.Inventory.Current != _weapon)
            {
                _weapon = p.Weapons.Inventory.Current;
                if (_played > 3f) MoveBook.Used("first.swap");
            }
            if (p.Weapons.Current.IsGun && !p.InVehicle && Act.Reload) MoveBook.Used("first.vent");
            if (p.InCover) MoveBook.Used("first.cover");
            if (p.TakedownVictim != null) MoveBook.Used("first.takedown");
            if (p.InVehicle && p.CurrentVehicle.Def.IsBike) MoveBook.Used("first.bike");
            if (Act.Map) MoveBook.Used("first.map");
            Abilities a = Game.Abilities;
            if (a == null) return;
            if (a.ThirdEyeActive) MoveBook.Used("first.eye");
            for (int i = 0; i < _cooldown.Length; i++)
            {
                float left = a.CooldownOf(i);
                if (left > _cooldown[i] + 0.2f && _played > 1f) MoveBook.Used("first.cast");
                _cooldown[i] = left;
            }
        }

        /// <summary>Looks around: foes, cover, gun, health and powers.</summary>
        private FirstStepsSight See(PlayerController p)
        {
            Vector3 at = p.transform.position;
            FirstStepsSight s = new FirstStepsSight
            {
                OnFoot = !p.InVehicle && !p.Entering,
                Pad = Pad.Connected && Pad.LastUsed,
                Gun = p.Weapons.Current.IsGun,
                Foe = 9999f,
                Unaware = 9999f,
                Cover = p.CoverPromptVisible,
                Heat = p.Weapons.Heat,
                Health = p.Health.MaxHealth > 0f ? p.Health.Health / p.Health.MaxHealth : 1f,
                Tonics = p.Combat.Tonics,
                Mission = Game.Missions != null && Game.Missions.Active != null,
                Calm = _calm,
                Played = _played
            };
            s.Melee = !s.Gun && p.Weapons.Current.Fire == FireKind.Melee;
            bool gun = false, blade = false;
            foreach (WeaponId id in p.Weapons.Inventory.Owned)
            {
                WeaponDef d = Weapons.Get(id);
                if (d == null) continue;
                gun |= d.IsGun;
                blade |= d.Fire == FireKind.Melee;
            }
            s.Several = gun && blade;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.IsDead || n.NeverHarmed) continue;
                float d = Vector3.Distance(n.transform.position, at);
                if (d > 70f) continue;
                if (n.IsHostileToPlayer && (n.AlarmedH8S || n.State == NpcState.Fight))
                {
                    s.Foe = Mathf.Min(s.Foe, d);
                    if (d > 7f && n.Weapons != null && n.Weapons.Current != null && n.Weapons.Current.IsGun) s.Shooter = true;
                }
                else if (n.StealthTargetableH8S && n.Role == NpcRole.Enemy) s.Unaware = Mathf.Min(s.Unaware, d);
            }
            Abilities a = Game.Abilities;
            if (a == null) return s;
            s.Eye = a.ThirdEyeUnlocked && a.Energy > 30f;
            int sel = a.Selected;
            s.Power = sel >= 0 && sel < a.Unlocked.Length && a.Unlocked[sel] && a.CooldownOf(sel) <= 0f && a.Energy >= Abilities.Spells[sel].Cost * SkillMods.PowerCost;
            return s;
        }
    }
}
