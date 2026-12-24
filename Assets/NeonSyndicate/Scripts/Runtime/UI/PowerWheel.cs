using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal power wheel. While its button is held, time slows and every power stands in a ring, one quarter for each
    /// family. The mouse or the right stick points at one, letting go chooses it. Locked powers stay dim and say how they are
    /// earned. It opens and closes like the weapon wheel and never at the same time. Layout: PowerWheelRules.
    /// </summary>
    public sealed class PowerWheel : MonoBehaviour
    {
        private const string SlowKey = "powerwheel";

        private static bool _debugHold;
        private Vector2 _point;
        private int _hot;
        private float _openAt;
        private string _numbersFor;
        private int _numbersIndex = -1;
        private float _numbersAt;

        /// <summary>True while the wheel is on screen.</summary>
        public static bool Open { get; private set; }

        /// <summary>Closes the wheel for a clean start of Play mode.</summary>
        public static void ResetStatics()
        {
            Open = false;
            _debugHold = false;
        }

        /// <summary>Keeps the wheel open without a button, for a look at it in Play mode.</summary>
        public static void DebugOpen(bool on)
        {
            _debugHold = on;
        }

        /// <summary>Puts the wheel on the HUD and its card into the book of moves.</summary>
        public void Init()
        {
            HudOverlays.Register("powerwheel", Draw);
            Abilities.AddMoves();
            PowerFacets.AddMove();
        }

        private static bool CanOpen
        {
            get
            {
                return Game.IsPlaying && !GameTime.Paused && Game.Player != null && !Game.Player.IsDead && !GInput.Broken && Game.Abilities != null && Game.Abilities.AnyUnlocked
                    && Game.Hud != null && !Game.Hud.Hidden && !Game.Hud.WheelOpen
                    && (Game.Menus == null || !Game.Menus.IsOpen) && (Game.Phone == null || !Game.Phone.IsOpen)
                    && (Game.Cam == null || !Game.Cam.InCinematic);
            }
        }

        private void Update()
        {
            if (!Open)
            {
                if ((Act.PowerWheelDown || _debugHold) && CanOpen && !GInput.GameplayBlocked) Begin();
                return;
            }
            if (!CanOpen)
            {
                Close(false);
                return;
            }
            if (!Act.PowerWheelHeldRaw && !_debugHold)
            {
                Close(true);
                return;
            }
            Vector2 stick = Pad.Connected ? Pad.RightStick : Vector2.zero;
            if (stick.magnitude > 0.35f) _point = stick;
            else
            {
                _point += GInput.RawMouseDelta * (8f / 60f);
                if (_point.magnitude > 1f) _point.Normalize();
            }
            int was = _hot;
            _hot = PowerWheelRules.Pick(_point, _hot);
            PutOnButton();
            if (_hot != was && Game.Audio != null) Game.Audio.Play2D(SfxId.UIHover, 0.35f);
        }

        private void Begin()
        {
            Open = true;
            _point = Vector2.zero;
            _hot = Game.Abilities.Selected;
            _openAt = Time.unscaledTime;
            _numbersIndex = -1;
            GInput.GameplayBlocked = true;
            GameTime.Request(SlowKey, 0.2f);
            MoveBook.Used("power.wheel");
        }

        private void Close(bool choose)
        {
            Open = false;
            // When the weapon wheel, a menu, a card that stops the game or a new session took over, the input belongs to that one now.
            bool taken = Game.Hud != null && Game.Hud.WheelOpen || Game.Menus != null && Game.Menus.IsOpen || Game.Phone != null && Game.Phone.IsOpen
                || GameTime.Paused || Game.State == GameState.Loading || Game.State == GameState.Title;
            if (!taken) GInput.GameplayBlocked = false;
            GameTime.Release(SlowKey);
            Abilities a = Game.Abilities;
            if (choose && a != null && Act.PowerTap(Time.unscaledTime - _openAt))
            {
                // With bare hands a tap casts the chosen power; with a gun out it still goes back to the power before.
                if (Act.Bare) { a.Cast(a.Selected); return; }
                _hot = PadChords.PowerBefore(a.Unlocked, a.Selected);
            }
            if (!choose || a == null || _hot < 0 || _hot >= a.Unlocked.Length) return;
            if (!a.Unlocked[_hot])
            {
                if (Game.Hud != null) Game.Hud.Notify(Abilities.Spells[_hot].Name + " is locked. " + CrystalPowerRules.HowToGet(_hot), 2.5f);
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.4f);
                return;
            }
            if (a.Selected == _hot) return;
            a.Selected = _hot;
            if (Game.Hud != null) Game.Hud.Notify("Power: " + Abilities.Spells[_hot].Name, 1.5f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.5f);
        }

        /// <summary>A quick button pressed while the wheel is open: the power under the pointer sits there from now on.</summary>
        private void PutOnButton()
        {
            int slot = Act.QuickSlotRaw;
            Abilities a = Game.Abilities;
            if (slot < 0 || a == null || _hot < 0 || _hot >= a.Unlocked.Length || !a.Unlocked[_hot]) return;
            QuickPowerRules.Put(Gauntlets.Save.Quick, slot, _hot);
            if (Game.Hud != null) Game.Hud.Notify(Abilities.Spells[_hot].Name + " sits on quick button " + (slot + 1) + ".", 2f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.6f);
        }

        private void OnDisable()
        {
            if (!Open) return;
            Open = false;
            GInput.GameplayBlocked = false;
            GameTime.Release(SlowKey);
        }

        // ================================================================== drawing

        private static Color Bright(WarFamily f)
        {
            Color c = PowerFx.LightOf(f);
            return Color.Lerp(c, Color.white, f == WarFamily.Void ? 0.35f : 0.18f);
        }

        private void Draw(float w, float h)
        {
            Abilities a = Game.Abilities;
            if (!Open || a == null) return;
            float grow = Mathf.Clamp01((Time.unscaledTime - _openAt) / 0.12f);
            // The wheel is drawn for a screen 1080 high and shrinks on a narrow one.
            float k = Mathf.Min(1f, w / 1240f) * (0.86f + 0.14f * grow);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            UIKit.Rect(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.5f * grow));
            float inner = 232f * k;
            UIKit.Tex(new Rect(c.x - inner, c.y - inner, inner * 2f, inner * 2f), UIKit.Circle, new Color(0.03f, 0.03f, 0.05f, 0.82f));
            // Four quarters: a cross of thin lines, and the name of each family in its own light.
            Color thin = new Color(1f, 1f, 1f, 0.22f);
            float rx = (PowerWheelRules.RadiusX + 60f) * k, ry = (PowerWheelRules.RadiusY + 40f) * k;
            UIKit.Rect(new Rect(c.x - 1f, c.y - ry, 2f, ry - inner - 6f), thin);
            UIKit.Rect(new Rect(c.x - 1f, c.y + inner + 6f, 2f, ry - inner - 6f), thin);
            UIKit.Rect(new Rect(c.x - rx, c.y - 1f, rx - inner - 6f, 2f), thin);
            UIKit.Rect(new Rect(c.x + inner + 6f, c.y - 1f, rx - inner - 6f, 2f), thin);
            for (int q = 0; q < 4; q++)
            {
                WarFamily f = (WarFamily)q;
                Vector2 at = c + PowerWheelRules.NamePlace(f) * k;
                bool own = CrystalPowerRules.FamilyOf(_hot) == f;
                UIKit.Text(new Rect(at.x - 70f, at.y - 16f, 140f, 32f), CrystalPowerRules.FamilyName(f).ToUpperInvariant(), own ? 24 : 20, own ? Bright(f) : new Color(Bright(f).r, Bright(f).g, Bright(f).b, 0.7f), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            for (int i = 0; i < CrystalPowerRules.Count && i < a.Unlocked.Length; i++) Card(a, i, c + PowerWheelRules.Place(i) * k, k);
            Middle(a, c, k);
            string hint = Pad.Connected && Pad.LastUsed ? "Right stick: point     Let go: choose" : "Mouse: point     Let go: choose";
            UIKit.Text(new Rect(c.x - 300f, c.y + ry + 8f, 600f, 28f), hint, 18, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter);
        }

        private void Card(Abilities a, int i, Vector2 at, float k)
        {
            WarFamily f = CrystalPowerRules.FamilyOf(i);
            Color light = Bright(f);
            bool open = a.Unlocked[i], hot = i == _hot;
            float cw = PowerWheelRules.CardW * k * (hot ? 1.08f : 1f), ch = PowerWheelRules.CardH * k * (hot ? 1.08f : 1f);
            Rect r = new Rect(at.x - cw * 0.5f, at.y - ch * 0.5f, cw, ch);
            UIKit.Rect(r, open ? new Color(light.r * 0.16f, light.g * 0.16f, light.b * 0.16f, 0.94f) : new Color(0.05f, 0.05f, 0.06f, 0.85f));
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), open ? light : new Color(light.r, light.g, light.b, 0.35f));
            float cd = a.CooldownOf(i);
            if (open && cd > 0f)
            {
                float left = Mathf.Clamp01(cd / Mathf.Max(0.1f, a.RechargeOf(i)));
                UIKit.Rect(new Rect(r.x + 5f, r.yMax - 5f, (r.width - 5f) * (1f - left), 5f), new Color(light.r, light.g, light.b, 0.8f));
            }
            if (hot) UIKit.Frame(r, Color.white, 3f);
            else if (i == a.Selected) UIKit.Frame(r, UIKit.Gold, 2f);
            Color text = !open ? new Color(0.6f, 0.6f, 0.64f) : cd > 0f ? new Color(0.78f, 0.78f, 0.8f) : Color.white;
            UIKit.Text(new Rect(r.x + 10f, r.y + 2f, r.width - 14f, r.height * 0.6f), Abilities.Spells[i].Name, Mathf.RoundToInt((k < 0.85f ? 14f : 16f)), text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 10f, r.y + r.height * 0.52f, r.width - 14f, r.height * 0.4f), open ? CrystalPowerRules.KindName(CrystalPowerRules.KindOf(i)) : "locked", 13, new Color(text.r, text.g, text.b, 0.75f), TextAnchor.MiddleLeft);
            // The power's own gem in the free corner under its name.
            float sign = 26f * (hot ? 1.08f : 1f);
            PageIcons.Power(new Rect(r.xMax - sign - 4f, r.yMax - sign - 2f, sign, sign), i, !open ? 0.35f : cd > 0f ? 0.6f : 1f);
        }

        private void Middle(Abilities a, Vector2 c, float k)
        {
            int i = Mathf.Clamp(_hot, 0, Abilities.Spells.Length - 1);
            Spell s = Abilities.Spells[i];
            bool open = a.Unlocked[i];
            Color light = Bright(CrystalPowerRules.FamilyOf(i));
            float half = 190f * k;
            PageIcons.Power(new Rect(c.x - 32f, c.y - 122f * k - 62f, PageIcons.Card, PageIcons.Card), i, open ? 1f : 0.45f);
            UIKit.Text(new Rect(c.x - half, c.y - 122f * k, half * 2f, 40f), s.Name, 28, open ? light : new Color(0.75f, 0.75f, 0.78f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(c.x - half, c.y - 78f * k, half * 2f, 96f), s.Description, 18, Color.white, TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            if (_numbersIndex != i || Time.unscaledTime >= _numbersAt)
            {
                // A line of text ten times a second instead of one per frame.
                _numbersIndex = i;
                _numbersAt = Time.unscaledTime + 0.1f;
                float cd = a.CooldownOf(i);
                _numbersFor = "Energy " + Mathf.RoundToInt(a.CostOf(i)) + "     " + (cd > 0.05f ? "Ready in " + cd.ToString("0.0") + " s" : "Recharge " + a.RechargeOf(i).ToString("0.#") + " s");
            }
            if (open) UIKit.Text(new Rect(c.x - half, c.y + 26f * k, half * 2f, 28f), _numbersFor, 19, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            else UIKit.Text(new Rect(c.x - half, c.y + 20f * k, half * 2f, 60f), "LOCKED\n" + CrystalPowerRules.HowToGet(i), 17, new Color(1f, 0.72f, 0.5f), TextAnchor.UpperCenter, FontStyle.Bold, true, true);
            UIKit.Text(new Rect(c.x - half, c.y + 86f * k, half * 2f, 26f), "Your energy " + Mathf.FloorToInt(a.Energy) + " / " + Mathf.RoundToInt(a.MaxEnergy), 16, UIKit.Cyan, TextAnchor.MiddleCenter);
        }
    }
}
