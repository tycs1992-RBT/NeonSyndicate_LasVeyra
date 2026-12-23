using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The choice at a full siphon: Claim or Shatter. It pauses the game the way a shop or the Forge does (gameplay input
    /// blocked, time paused, the cursor free) and says plainly what each choice gives and costs. Mouse, keyboard and pad
    /// all work: click or press A on a button; Esc or B closes it and the Heartshard waits ("Decide later"). The panel
    /// only asks: the war system sends the choice to the book, which decides.
    /// </summary>
    public sealed class CrystalWarChoicePanel : MonoBehaviour
    {
        public CrystalWarSystem War;

        private bool _open;
        private bool _closeRequested;
        private KeepView _view;

        public bool IsOpen { get { return _open; } }

        /// <summary>Opens for a keep whose siphon is full. False when a menu is open or the game is not being played.</summary>
        public bool Open(KeepView view)
        {
            if (_open || view == null || War == null || War.Book == null) return false;
            if (Game.Menus != null && (Game.Menus.IsOpen || Game.Menus.TitleOpen)) return false;
            // Never over the phone (it does not pause): the Heartshard's prompt opens the choice once the phone is away.
            if (Game.Phone != null && Game.Phone.IsOpen) return false;
            if (Game.State != GameState.Playing) return false;
            KeepStatus s = War.Book.Status(view.Definition.id);
            if (s == null || !s.AwaitingChoice) return false;
            _view = view;
            _open = true;
            _closeRequested = false;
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
            _open = false;
            _closeRequested = false;
            _view = null;
        }

        private void DoClose()
        {
            _open = false;
            _closeRequested = false;
            _view = null;
            GInput.GameplayBlocked = false;
            GInput.LatchMouse();
            GameTime.SetPaused(false);
            if (Game.State == GameState.Paused) Game.State = GameState.Playing;
            if (Game.State == GameState.Playing) GInput.SetCursorLocked(true);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.45f);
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
                Log.Exception(CrystalWarSystem.LogPrefix + "Choice panel", e);
                _closeRequested = true;
            }
        }

        private void Draw()
        {
            GUI.depth = 0;
            UIKit.BeginScaledMenu();
            float W = UIKit.Width, H = UIKit.Height;
            UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.62f));
            KeepDefinition d = _view != null ? _view.Definition : null;
            KeepStatus s = d != null && War != null && War.Book != null ? War.Book.Status(d.id) : null;
            if (d == null || s == null || !s.AwaitingChoice)
            {
                _closeRequested = true;
                return;
            }
            Color glow = KeepLook.Glow(_view.Family);
            float pw = Mathf.Min(1240f, W - 60f), ph = Mathf.Min(660f, H - 60f);
            Rect panel = new Rect((W - pw) * 0.5f, (H - ph) * 0.5f, pw, ph);
            UIKit.Rect(panel, UIKit.Panel);
            UIKit.Frame(panel, new Color(glow.r, glow.g, glow.b, 0.7f), 2f);
            FactionDef owner = FactionDb.Get(d.faction);
            FactionDef rival = owner != null && !string.IsNullOrEmpty(owner.Rival) ? FactionDb.Get(owner.Rival) : null;
            string ownerName = owner != null ? owner.Name : d.faction;
            float x = panel.x + 34f, y = panel.y + 24f, cw = panel.width - 68f;
            UIKit.Text(new Rect(x, y, cw, 44f), "THE HEARTSHARD OF " + d.title.ToUpperInvariant(), 34, glow, TextAnchor.UpperLeft, FontStyle.Bold);
            y += 48f;
            UIKit.Text(new Rect(x, y, cw, 30f), "Held by " + ownerName + ". Its " + d.family + " shard is the source of " + d.power + ". " +
                       (s.FirstSiphonDone ? "The echo you siphoned stays yours, whatever you choose." : ""), 20, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
            y += 54f;
            float colW = (cw - 30f) * 0.5f, colH = panel.yMax - y - 100f;
            Rect claim = new Rect(x, y, colW, colH), shatter = new Rect(x + colW + 30f, y, colW, colH);
            MaterialDef mat = MaterialDb.Get(d.tributeMaterial);
            string matName = mat != null ? mat.Name : d.tributeMaterial;
            Column(claim, "CLAIM", KeepLook.Malik, new[]
            {
                "Your banners fly over " + d.title + " and its beacon burns in your colour on the map.",
                "Tribute: " + MathUtil.Money(d.tributeMoney) + " and " + d.tributeMaterialCount + " " + matName + " for every in-game day, stored for up to three days. Collect it at the Heartshard.",
                "The syndicate comes back every day or two. You are warned at least two in-game hours ahead, never during a story mission or another fight.",
                "Hold the keep for two minutes to keep everything. If you are away or fall, you lose at most a quarter of the stored tribute. A day of quiet follows any attack."
            });
            int guns = WarOutcomeRules.ShatterGuns(s.Level);
            Column(shatter, "SHATTER", UIKit.Pink, new[]
            {
                "The Heartshard breaks in one large burst of loot: " + guns + " guns, " + MathUtil.Money(WarOutcomeRules.ShatterMoney(s.Level, d.tributeMoney)) + " and " +
                    WarOutcomeRules.ShatterMaterial(s.Level, d.tributeMaterialCount) + " " + matName + ".",
                ownerName + " will hate you for it: -" + WarOutcomeRules.ShatterRepLoss + " reputation" +
                    (rival != null ? ". Its rival " + rival.Name + " likes it: +" + WarOutcomeRules.ShatterRivalGain + "." : "."),
                "The keep lies in ruins for a day, then " + ownerName + " rebuilds it over seven in-game days, a level stronger.",
                "No counterattack: there is nothing left to come back for until it stands again."
            });
            float by = panel.yMax - 84f;
            if (UIKit.Button(new Rect(claim.x + 20f, by, claim.width - 40f, 56f), "CLAIM " + d.title.ToUpperInvariant(), false, 24))
            {
                if (War.Choose(_view, SiegeChoice.Claim)) _closeRequested = true;
            }
            if (UIKit.Button(new Rect(shatter.x + 20f, by, shatter.width - 40f, 56f), "SHATTER THE HEARTSHARD", false, 24))
            {
                if (War.Choose(_view, SiegeChoice.Shatter)) _closeRequested = true;
            }
            UIKit.Text(new Rect(panel.x, panel.yMax - 24f, panel.width, 22f), "Esc or B: decide later (the Heartshard waits for you)", 16,
                       new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        }

        private static void Column(Rect r, string title, Color c, string[] lines)
        {
            UIKit.Rect(r, UIKit.PanelLight);
            UIKit.Frame(r, new Color(c.r, c.g, c.b, 0.55f), 2f);
            UIKit.Text(new Rect(r.x + 18f, r.y + 12f, r.width - 36f, 36f), title, 28, c, TextAnchor.UpperLeft, FontStyle.Bold);
            float y = r.y + 56f;
            foreach (string line in lines)
            {
                UIKit.Text(new Rect(r.x + 18f, y, r.width - 36f, 70f), line, 19, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                y += 72f;
            }
        }
    }
}
