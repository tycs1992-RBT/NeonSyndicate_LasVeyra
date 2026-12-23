using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The desk at Hearthspire: what the ward and the four modules can do, what the next level gives and costs, the repair
    /// after a lost night, the night itself (call it now for a quarter more), and the waygate's destinations. It pauses
    /// the game like a shop. Mouse, keyboard and pad all work: click or press A on a button, Esc or B closes it. The panel
    /// only asks; HearthSystem and its book decide.
    /// </summary>
    public sealed class HearthPanel : MonoBehaviour
    {
        /// <summary>The home base this desk belongs to.</summary>
        public HearthSystem Home;

        private bool _open, _closeRequested, _travel, _callNight;
        private string _go;

        /// <summary>True while the desk or the waygate list is on screen (the game is paused).</summary>
        public bool IsOpen { get { return _open; } }

        /// <summary>Opens the desk. False when a menu, the phone or anything else owns the screen.</summary>
        public bool Open()
        {
            return Show(false);
        }

        /// <summary>Opens the list of keeps the waygate can reach.</summary>
        public bool OpenTravel()
        {
            return Show(true);
        }

        private bool Show(bool travel)
        {
            if (_open || Home == null) return false;
            if (Game.Menus != null && (Game.Menus.IsOpen || Game.Menus.TitleOpen)) return false;
            if (Game.Phone != null && Game.Phone.IsOpen) return false;
            if (Game.State != GameState.Playing) return false;
            _travel = travel;
            _open = true;
            _closeRequested = _callNight = false;
            _go = null;
            GInput.GameplayBlocked = true;
            GInput.SetCursorLocked(false);
            GameTime.SetPaused(true);
            Game.State = GameState.Paused;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneOpen, 0.5f);
            return true;
        }

        /// <summary>Closes without touching input or time (new game, load, title: the session code resets those).</summary>
        public void CloseSilently()
        {
            _open = _closeRequested = _callNight = false;
            _go = null;
        }

        private void DoClose()
        {
            string go = _go;
            bool call = _callNight;
            CloseSilently();
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            GameTime.SetPaused(false);
            if (Game.State == GameState.Paused) Game.State = GameState.Playing;
            if (Game.State == GameState.Playing) GInput.SetCursorLocked(true);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
            // What he chose happens in the running game, not behind the panel.
            if (go != null) Home.Travel(go);
            if (!call) return;
            string why;
            if (!Home.BeginNight(true, out why) && Game.Hud != null) Game.Hud.Notify(why, 4f);
        }

        private void Update()
        {
            if (!_open) return;
            if (Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                CloseSilently();
                return;
            }
            if (Act.Pause || GInput.UiBack)
            {
                // The release of B must not become a dodge roll once gameplay has the pad again.
                Pad.Consume(PadButton.East);
                _closeRequested = true;
            }
        }

        // Closing waits for LateUpdate, so the same Esc press cannot also open the pause menu this frame.
        private void LateUpdate()
        {
            if (_open && _closeRequested) DoClose();
        }

        private void OnGUI()
        {
            if (!_open) return;
            try { Draw(); }
            catch (Exception e)
            {
                // A drawing bug must not leave the game stuck behind a broken screen.
                Log.Exception(HearthSystem.LogPrefix + "Desk", e);
                _closeRequested = true;
            }
        }

        // ================================================================== drawing

        private void Draw()
        {
            GUI.depth = 0;
            UIKit.BeginScaledMenu();
            float W = UIKit.Width, H = UIKit.Height;
            UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.62f));
            float pw = Mathf.Min(1360f, W - 60f), ph = Mathf.Min(_travel ? 640f : 760f, H - 60f);
            Rect p = new Rect((W - pw) * 0.5f, (H - ph) * 0.5f, pw, ph);
            Color glow = LookPower.Light("glass");
            UIKit.Rect(p, UIKit.Panel);
            UIKit.Frame(p, new Color(glow.r, glow.g, glow.b, 0.7f), 2f);
            if (_travel) DrawTravel(p);
            else DrawDesk(p);
            UIKit.Text(new Rect(p.x, p.yMax - 30f, p.width, 24f), "Esc or B: back", 16, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        }

        private void DrawDesk(Rect p)
        {
            HearthBook book = Home.Book;
            float x = p.x + 30f, w = p.width - 60f, y = p.y + 20f;
            UIKit.Text(new Rect(x, y, w, 42f), "HEARTHSPIRE", 34, LookPower.Light("glass"), TextAnchor.UpperLeft, FontStyle.Bold);
            string purse = Game.Economy != null ? MathUtil.Money(Game.Economy.Money) : "";
            UIKit.Text(new Rect(x, y + 4f, w, 34f), purse, 26, UIKit.Gold, TextAnchor.UpperRight, FontStyle.Bold);
            y += 46f;
            string line = "Ward " + Mathf.RoundToInt(HearthRules.WardStrength(HearthCore.Level(), book.Level(HearthModule.Bulwark))) + "   Core level " + HearthCore.Level() +
                          "   Nights held " + book.NightsWon + (book.NightsLost > 0 ? ", lost " + book.NightsLost : "");
            UIKit.Text(new Rect(x, y, w, 26f), line, 19, Color.white, TextAnchor.MiddleLeft);
            y += 38f;

            float gap = 18f, cw = (w - gap) * 0.5f, ch = (p.yMax - 150f - y - gap) * 0.5f;
            for (int i = 0; i < HearthRules.Modules; i++)
                DrawModule((HearthModule)i, new Rect(x + (i % 2) * (cw + gap), y + (i / 2) * (ch + gap), cw, ch));

            Rect foot = new Rect(x, p.yMax - 132f, w, 92f);
            UIKit.Rect(foot, UIKit.PanelLight);
            if (book.Offline) DrawRepair(foot, book);
            else DrawNight(foot);
        }

        private void DrawModule(HearthModule m, Rect r)
        {
            HearthBook book = Home.Book;
            int level = book.Built(m);
            Color c = LookPower.Light(HearthRules.FamilyOf(m));
            UIKit.Rect(r, UIKit.PanelLight);
            UIKit.Frame(r, new Color(c.r, c.g, c.b, book.Offline ? 0.2f : 0.55f), 2f);
            float x = r.x + 16f, w = r.width - 32f, y = r.y + 10f;
            UIKit.Text(new Rect(x, y, w, 32f), HearthRules.NameOf(m).ToUpperInvariant(), 25, c, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < HearthRules.MaxLevel; i++)
            {
                Rect pip = new Rect(r.xMax - 16f - (HearthRules.MaxLevel - i) * 30f, y + 8f, 24f, 14f);
                UIKit.Rect(pip, i < level ? (book.Offline ? new Color(0.4f, 0.4f, 0.45f, 1f) : c) : new Color(0f, 0f, 0f, 0.55f));
                UIKit.Frame(pip, new Color(1f, 1f, 1f, 0.35f), 1f);
            }
            y += 36f;
            UIKit.Text(new Rect(x, y, w, 46f), book.Offline && level > 0 ? "Dark until it is repaired." : HearthRules.Gives(m, level), 18, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 48f;
            HearthCost cost = HearthRules.CostOf(m, level + 1);
            if (cost == null)
            {
                UIKit.Text(new Rect(x, y, w, 26f), "Complete.", 18, UIKit.Health, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (m == HearthModule.Conservatory) DrawGuard(new Rect(x, r.yMax - 52f, w, 40f));
                return;
            }
            if (level > 0) UIKit.Text(new Rect(x, y, w, 44f), "Next: " + HearthRules.Gives(m, level + 1), 16, new Color(1f, 1f, 1f, 0.72f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            string problem = Home.PriceProblem(m);
            float bw = Mathf.Min(230f, w * 0.42f);
            DrawPrice(new Rect(x, r.yMax - 58f, w - bw - 12f, 50f), cost);
            if (UIKit.Button(new Rect(r.xMax - 16f - bw, r.yMax - 54f, bw, 42f), problem == null ? (level == 0 ? "BUILD" : "RAISE TO " + (level + 1)) : problem, false, problem == null ? 22 : 16))
            {
                bool done = problem == null && Home.Buy(m);
                if (Game.Audio != null) Game.Audio.Play2D(done ? SfxId.CashPickup : SfxId.UIBack, 0.5f);
            }
            if (m == HearthModule.Conservatory && level > 0) DrawGuard(new Rect(x, r.yMax - 104f, w, 38f));
        }

        /// <summary>The price in one or two lines: money, then each material as have / need, red where it is short.</summary>
        private static void DrawPrice(Rect r, HearthCost cost)
        {
            bool rich = Game.Economy != null && Game.Economy.CanAfford(cost.Money);
            UIKit.Text(new Rect(r.x, r.y, r.width, 24f), MathUtil.Money(cost.Money), 19, rich ? UIKit.Gold : UIKit.Pink, TextAnchor.MiddleLeft, FontStyle.Bold);
            float x = r.x;
            for (int i = 0; i < cost.Materials.Length; i++)
            {
                int have = Game.Materials != null ? Game.Materials.Count(cost.Materials[i]) : 0;
                UIKit.Text(new Rect(x, r.y + 24f, r.width * 0.5f, 24f), MaterialDb.NameOf(cost.Materials[i]) + " " + have + "/" + cost.Counts[i], 16, have >= cost.Counts[i] ? Color.white : UIKit.Pink, TextAnchor.MiddleLeft);
                x += r.width * 0.5f;
            }
        }

        private void DrawGuard(Rect r)
        {
            string name = Home.GuardName();
            if (UIKit.Button(r, "GUARD PET: " + (name ?? "NONE") + "   (press: next)", false, 17)) Home.NextGuard();
        }

        private void DrawRepair(Rect r, HearthBook book)
        {
            int cost = HearthRules.RepairCost(book.Sum);
            UIKit.Text(new Rect(r.x + 16f, r.y + 10f, r.width - 360f, 30f), "THE MODULES ARE DARK", 22, UIKit.Pink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 16f, r.y + 42f, r.width - 360f, 44f), "The ward fell. Nothing is destroyed: light them again and every level is back.", 18, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            bool rich = Game.Economy != null && Game.Economy.CanAfford(cost);
            if (UIKit.Button(new Rect(r.xMax - 316f, r.y + 20f, 300f, 52f), rich ? "REPAIR  " + MathUtil.Money(cost) : "NEED " + MathUtil.Money(cost), false, 22))
            {
                bool done = rich && Home.RepairAll();
                if (Game.Audio != null) Game.Audio.Play2D(done ? SfxId.CashPickup : SfxId.UIBack, 0.5f);
            }
        }

        private void DrawNight(Rect r)
        {
            string problem = Home.NightProblem();
            NightBoss boss = ShatterNightRules.Boss(Home.Book.NightsWon, GearScore.Tier);
            int waves = ShatterNightRules.Waves(GearScore.Tier, HearthCore.Level());
            UIKit.Text(new Rect(r.x + 16f, r.y + 8f, r.width - 400f, 30f), "SHATTER NIGHT", 22, new Color(0.78f, 0.5f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            string text = Home.NightLine() + " " + waves + " waves, then " + boss.Name + ". Pays " + MathUtil.Money(ShatterNightRules.Money(waves, GearScore.Tier, true)) + ", materials and a gun (" +
                          ShatterNightRules.ChestRarity(Home.Book.NightsWon) + ") if you call it now.";
            UIKit.Text(new Rect(r.x + 16f, r.y + 38f, r.width - 400f, 50f), text, 17, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            if (problem != null)
            {
                UIKit.Text(new Rect(r.xMax - 366f, r.y + 12f, 350f, 68f), problem, 17, UIKit.Gold, TextAnchor.MiddleRight, FontStyle.Normal, true, true);
                return;
            }
            if (!UIKit.Button(new Rect(r.xMax - 366f, r.y + 20f, 350f, 52f), "CALL THE NIGHT NOW  +25%", false, 21)) return;
            _callNight = true;
            _closeRequested = true;
        }

        private void DrawTravel(Rect p)
        {
            float x = p.x + 30f, w = p.width - 60f, y = p.y + 20f;
            UIKit.Text(new Rect(x, y, w, 42f), "WAYGATE", 34, LookPower.Light("void"), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 44f, w, 26f), "Step through to a keep of yours. The same crystals there bring you home.", 18, Color.white, TextAnchor.MiddleLeft);
            y += 86f;
            SiegeBook war = CrystalWarSystem.Instance != null ? CrystalWarSystem.Instance.Book : null;
            int shown = 0;
            for (int i = 0; war != null && i < war.Count; i++)
            {
                string id = war.IdAt(i);
                KeepStatus s = war.Status(id);
                KeepDefinition d = war.Definition(id);
                if (s == null || d == null || s.State != SiegeState.Claimed) continue;
                Rect b = new Rect(x + (shown % 2) * (w * 0.5f + 8f), y + (shown / 2) * 66f, w * 0.5f - 8f, 54f);
                shown++;
                if (!UIKit.Button(b, d.title.ToUpperInvariant(), false, 23)) continue;
                _go = id;
                _closeRequested = true;
            }
            if (shown == 0) UIKit.Text(new Rect(x, y, w, 60f), "You hold no keep yet. Win a siege and choose Claim: its name appears here.", 20, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }
    }
}
