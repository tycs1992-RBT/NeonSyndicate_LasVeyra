using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Pays out the forms of the gauntlets that are won in the world: the whip for the first keep captain who falls, the
    /// scythe and the fans for the first win against their named boss (FormEarnRules has the table), and the maul, the spear
    /// and the hook when a Forge makes them. A save that already shows such a win gets its form the moment it is loaded
    /// (only saved facts count: a boss in the list of defeated bosses, a keep whose Heartshard was siphoned). Each earned
    /// form gets one short big moment once the fight is over: the crystal grows, its name, one line on how it fights and
    /// the buttons that put it on. It pauses the game like the desk at home; mouse, keyboard and controller all work.
    /// </summary>
    public sealed class FormRewards : MonoBehaviour
    {
        public const string LogPrefix = "[FORMS] ";
        /// <summary>The moment waits this long after a form was earned, and after the last fight.</summary>
        public const float Wait = 2.5f, GrowSeconds = 1.4f;

        private static readonly List<int> _queue = new List<int>();

        /// <summary>The live system, or null before the game has started.</summary>
        public static FormRewards Instance { get; private set; }

        private CreatureDirector _heard;
        private bool _open, _closeRequested;
        private int _showing = -1, _wear;
        private float _openedAt, _nextLook, _showAfter;

        /// <summary>True while the moment of a new form is on screen (the game is paused).</summary>
        public bool IsOpen { get { return _open; } }

        /// <summary>Forgets the waiting moments (called through CrystalWarStatics).</summary>
        public static void ResetStatics()
        {
            Instance = null;
            _queue.Clear();
        }

        /// <summary>Starts the system once, on its own object under the given systems (called when the arm weapons start).</summary>
        public static FormRewards Boot(Transform systems)
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Form rewards");
            if (systems != null) go.transform.SetParent(systems, false);
            Instance = go.AddComponent<FormRewards>();
            AddLessons();
            return Instance;
        }

        /// <summary>The section of Pause > MOVES that says where the forms come from.</summary>
        private static void AddLessons()
        {
            const string group = "Styles and how they are earned";
            // Shown with the first crystal he gets (MaterialStore.Add).
            MoveBook.Add("battle.crystals", group, "Family crystals", "Esc, then GAUNTLETS", "Start, then GAUNTLETS", "Crystal fighters, beasts and bosses leave crystals of their family. They raise your core, buy Strains and make new styles.");
            MoveBook.Add("form.page", group, "The GAUNTLETS page", "Esc, then GAUNTLETS", "Start, then GAUNTLETS", "One page shows both pairs, all twelve styles, the core, the sockets and your powers. Press a style, then FIRST PAIR or SECOND PAIR.");
            MoveBook.Add("form.story", group, "Blade, cannon, fist, shield", "Your story", "Your story", "The first four styles wake with your story. In Free Roam they are yours from the start.");
            MoveBook.Add("form.trial", group, "Claws and bow", "Proving Ring", "Proving Ring", "Win their trials in the Proving Ring in front of Veyra Lofts.");
            MoveBook.Add("form.captain", group, "Whip", "A keep captain", "A keep captain", "Beat a keep captain for the first time. The Ash Marshal at Cinderhall is the first one you meet.");
            MoveBook.Add("form.boss", group, "Scythe and fans", "Two great bosses", "Two great bosses", "The Shard Golem Foreman on the quarry floor gives the scythe. The Mirage Djinn on the Mirage Flats gives the fans.");
            MoveBook.Add("form.forge", group, "Maul, spear and hook", "Any Forge, GAUNTLETS", "Any Forge, GAUNTLETS", "A Forge makes them from thirty crystals of their family and two common finds. One crew, fought for an hour, leaves enough.");
        }

        // ================================================================== earning

        /// <summary>Gives a form for good and lines up its moment. False when he had it already.</summary>
        public static bool Earn(ArmKind k, string why)
        {
            if ((int)k < 0 || (int)k >= GauntletRules.Forms || !Gauntlets.Grant(k)) return false;
            if (!_queue.Contains((int)k)) _queue.Add((int)k);
            if (Instance != null) Instance._showAfter = Time.unscaledTime + Wait;
            Log.Info(LogPrefix + GauntletRules.Names[(int)k] + " earned: " + why + ".");
            MoveBook.Teach("form.page");
            return true;
        }

        /// <summary>Makes a form at the Forge for its price. False with a short reason when it cannot be done.</summary>
        public static bool Forge(ArmKind k, out string why)
        {
            CoreCost cost = FormEarnRules.Price(k);
            if (cost == null) { why = "A Forge cannot make this style."; return false; }
            if (Gauntlets.Earned(k)) { why = GauntletRules.Names[(int)k] + " is yours already."; return false; }
            if (Game.Materials == null) { why = "The Forge is not ready."; return false; }
            for (int i = 0; i < cost.Materials.Count; i++)
            {
                if (Game.Materials.Has(cost.Materials[i].Key, cost.Materials[i].Value)) continue;
                why = "You need " + cost.Materials[i].Value + " " + MaterialDb.NameOf(cost.Materials[i].Key) + ".";
                return false;
            }
            if (!Game.Materials.Spend(cost.Materials)) { why = "Some materials are missing."; return false; }
            if (!Earn(k, "made at a Forge"))
            {
                for (int i = 0; i < cost.Materials.Count; i++) Game.Materials.Add(cost.Materials[i].Key, cost.Materials[i].Value, false);
                why = "It could not be made.";
                return false;
            }
            why = null;
            return true;
        }

        /// <summary>For trying things out: earns a form now (0 to 11), or only shows its moment when it is owned already.</summary>
        public static void DebugGrant(int form)
        {
            if (form < 0 || form >= GauntletRules.Forms) return;
            if (!Earn((ArmKind)form, "debug") && !_queue.Contains(form)) _queue.Add(form);
            if (Instance != null) Instance._showAfter = 0f;
        }

        private void OnKilled(CreatureKill kill)
        {
            if (kill.Species == null || !kill.Species.Boss || !kill.ByPlayer) return;
            int form = FormEarnRules.FormOf(kill.Species.Id, false);
            if (form >= 0) Earn((ArmKind)form, "first win against " + kill.Species.Name);
        }

        /// <summary>Hears the creature director of this session (a new one after a reload of the world).</summary>
        private void Hook()
        {
            CreatureDirector d = Game.Creatures;
            if (d == _heard) return;
            if (_heard != null) _heard.Killed -= OnKilled;
            _heard = d;
            if (d != null) d.Killed += OnKilled;
        }

        /// <summary>The captain of the keep he fights at fell.</summary>
        private void WatchCaptain()
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            KeepGarrison g = war != null ? war.Garrison : null;
            NpcController captain = g != null ? g.Captain : null;
            if (captain == null || !captain.IsDead) return;
            int form = FormEarnRules.FormOf(g.View != null && g.View.Definition != null ? g.View.Definition.id : FormEarnRules.FirstKeep, true);
            if (form >= 0) Earn((ArmKind)form, "a keep captain fell");
        }

        /// <summary>What the save already shows: defeated bosses and keeps whose Heartshard was siphoned.</summary>
        private void CatchUp()
        {
            CreatureDirector d = Game.Creatures;
            for (int i = 0; d != null && i < GauntletRules.Forms; i++)
            {
                string boss = FormEarnRules.BossOf((ArmKind)i);
                if (boss.Length > 0 && !Gauntlets.Earned((ArmKind)i) && d.IsBossDefeated(boss)) Earn((ArmKind)i, "the save shows the win against " + boss);
            }
            CrystalWarSystem war = CrystalWarSystem.Instance;
            int whip = FormEarnRules.FormOf(FormEarnRules.FirstKeep, true);
            if (war == null || war.Book == null || whip < 0 || Gauntlets.Earned((ArmKind)whip)) return;
            for (int i = 0; i < war.Book.Count; i++)
            {
                KeepStatus s = war.Book.Status(war.Book.IdAt(i));
                if (s == null || !s.FirstSiphonDone) continue;
                Earn((ArmKind)whip, "the save shows a keep that was won");
                return;
            }
        }

        // ================================================================== the moment

        private void Update()
        {
            if (Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                // Another session begins: what waited belongs to the old one.
                _queue.Clear();
                CloseSilently();
                return;
            }
            if (_open)
            {
                if (Act.Pause || GInput.UiBack)
                {
                    // The release of B must not become a dodge roll once gameplay has the pad again.
                    Pad.Consume(PadButton.East);
                    _closeRequested = true;
                }
                return;
            }
            if (!Game.IsPlaying || Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + 0.5f;
            try
            {
                Hook();
                WatchCaptain();
                CatchUp();
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Looking for earned forms", e);
                _nextLook = Time.unscaledTime + 10f;
            }
            if (_queue.Count > 0 && Calm()) Show();
        }

        /// <summary>True when nothing else wants the player: no fight, no scene, no menu, on foot and alive.</summary>
        private bool Calm()
        {
            if (Time.unscaledTime < _showAfter) return false;
            if (CombatDirector.InCombat) { _showAfter = Time.unscaledTime + Wait; return false; }
            if (Game.Menus != null && (Game.Menus.IsOpen || Game.Menus.TitleOpen)) return false;
            if (Game.Phone != null && Game.Phone.IsOpen) return false;
            if (Game.Cam != null && Game.Cam.InCinematic) return false;
            PlayerController p = Game.Player;
            return p != null && !p.IsDead && !p.InVehicle && !MoveBook.Busy;
        }

        private void Show()
        {
            _showing = _queue[0];
            _queue.RemoveAt(0);
            _open = true;
            _closeRequested = false;
            _wear = 0;
            _openedAt = Time.unscaledTime;
            GInput.GameplayBlocked = true;
            GInput.SetCursorLocked(false);
            GameTime.SetPaused(true);
            Game.State = GameState.Paused;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.7f);
            PlayerController p = Game.Player;
            if (p != null) ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 1f, 0.8f, 90f);
        }

        /// <summary>Closes without touching input or time (new game, load, title: the session code resets those).</summary>
        public void CloseSilently()
        {
            _open = _closeRequested = false;
            _showing = -1;
        }

        private void DoClose()
        {
            int form = _showing, wear = _wear;
            CloseSilently();
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            GameTime.SetPaused(false);
            if (Game.State == GameState.Paused) Game.State = GameState.Playing;
            if (Game.State == GameState.Playing) GInput.SetCursorLocked(true);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
            _showAfter = Time.unscaledTime + 1f;
            if (form < 0 || wear == 0) return;
            // The arm changes in the running game, where he can see the crystal grow.
            if (wear == 1) Gauntlets.SetMain((ArmKind)form);
            else Gauntlets.SetOff((ArmKind)form);
            PlayerController p = Game.Player;
            if (p != null) ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 0.9f, 1.1f);
        }

        // Closing waits for LateUpdate, so the same Esc press cannot also open the pause menu this frame.
        private void LateUpdate()
        {
            if (_open && _closeRequested) DoClose();
        }

        private void OnDestroy()
        {
            if (_heard != null) _heard.Killed -= OnKilled;
            _heard = null;
            if (Instance == this) Instance = null;
        }

        private void OnGUI()
        {
            if (!_open) return;
            try { Draw(); }
            catch (Exception e)
            {
                // A drawing bug must not leave the game stuck behind a broken screen.
                Log.Exception(LogPrefix + "Moment", e);
                _closeRequested = true;
            }
        }

        private void Draw()
        {
            if (_showing < 0 || _showing >= GauntletRules.Forms) { _closeRequested = true; return; }
            GUI.depth = 0;
            UIKit.BeginScaledMenu();
            ArmKind k = (ArmKind)_showing;
            WarFamily f = GauntletRules.Family(k);
            Color c = CrystalUi.Family(f), ink = Color.Lerp(c, Color.white, 0.3f);
            float W = UIKit.Width, H = UIKit.Height;
            UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.66f));
            Rect p = FormMomentLayout.Panel(W, H);
            CrystalUi.Plate(p, UIKit.Panel, new Color(c.r, c.g, c.b, 0.8f));
            float grown = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - _openedAt) / GrowSeconds));
            GauntletsPage.BigCrystal(FormMomentLayout.Crystal(p), k, 3, 0f, Mathf.Max(0.04f, grown));
            Rect t = FormMomentLayout.Words(p);
            CrystalUi.Head(new Rect(t.x, t.y, t.width, 30f), "A NEW STYLE FOR YOUR HANDS", 18, CrystalUi.Gold, TextAnchor.MiddleLeft);
            UIKit.Text(new Rect(t.x, t.y + 36f, t.width, 60f), GauntletRules.Names[_showing], 48, ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(t.x, t.y + 100f, t.width, 28f), MarkFusionRules.FamilyName(f) + " crystal", 20, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft);
            UIKit.Text(new Rect(t.x, t.y + 140f, t.width, 70f), GauntletRules.Blurbs[_showing], 24, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            HandSpecial special = SpecialRules.Of(k);
            UIKit.Text(new Rect(t.x, t.y + 216f, t.width, 56f), "As your second pair: " + special.Name + ".", 19, new Color(1f, 1f, 1f, 0.75f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            if (UIKit.Button(FormMomentLayout.Button(p, 0), "WEAR IT", false, 22)) { _wear = 1; _closeRequested = true; }
            if (UIKit.Button(FormMomentLayout.Button(p, 1), "SECOND PAIR", false, 20)) { _wear = 2; _closeRequested = true; }
            if (UIKit.Button(FormMomentLayout.Button(p, 2), "LATER", false, 20)) _closeRequested = true;
            UIKit.Text(new Rect(p.x, p.yMax - 34f, p.width, 24f), "Pause > GAUNTLETS shows all your styles and where the others are earned.", 16, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        }
    }

    /// <summary>Where the pieces of the moment of a new form stand, free of the engine (tested offline).</summary>
    public static class FormMomentLayout
    {
        /// <summary>The plate in the middle of a screen of this size (UIKit's scaled space).</summary>
        public static Rect Panel(float w, float h)
        {
            float pw = Mathf.Min(1040f, w - 60f), ph = Mathf.Min(520f, h - 60f);
            return new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);
        }

        /// <summary>The growing crystal at the left of the plate.</summary>
        public static Rect Crystal(Rect panel) { return new Rect(panel.x + 50f, panel.y + 40f, 220f, panel.height - 90f); }

        /// <summary>The words at the right of the crystal.</summary>
        public static Rect Words(Rect panel)
        {
            float x = Crystal(panel).xMax + 46f;
            return new Rect(x, panel.y + 40f, panel.xMax - 40f - x, panel.height - 170f);
        }

        /// <summary>One of the three buttons below the words (wear it, off hand, later).</summary>
        public static Rect Button(Rect panel, int button)
        {
            Rect t = Words(panel);
            float w = Mathf.Min(210f, (t.width - 24f) / 3f);
            return new Rect(t.x + button * (w + 12f), panel.yMax - 112f, w, 56f);
        }
    }
}
