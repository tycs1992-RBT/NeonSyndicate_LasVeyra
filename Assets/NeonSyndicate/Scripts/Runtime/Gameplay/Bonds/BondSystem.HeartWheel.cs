using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The assist button. A tap sends the pet (or lets both strike when the link is full); holding it for a third of a
    /// second opens the heart wheel: time slows, the mouse or the right stick points at one of the four crystal hearts, and
    /// letting go sets it. Also the small link display beside the pet's card: a ring that fills until the next Link Strike,
    /// the heart it carries, and the link meter.
    /// </summary>
    public sealed partial class BondSystem
    {
        private const string HeartWheelKey = "pet_hearts";
        private const int RingDots = 16;

        private static readonly string[] HeartSigns = { "EMBER", "STORM", "VOID", "GLASS" };

        private PetPress _petPress;
        private bool _petDown, _heartWheel;
        private Vector2 _heartAim;
        private int _heartPick = -1;
        private float _heartOpenAt;
        private readonly bool[] _heartMine = new bool[PetHeartRules.Families];
        private string _heartWheelTitle = "", _heartWheelLine = "";
        private int _heartLineFor = -1;
        private float _wheelShow;

        /// <summary>True while the heart wheel is open.</summary>
        public bool HeartWheelOpen { get { return _heartWheel; } }

        /// <summary>Called while the player may command the pet: notes the press. A running team chain takes it at once.</summary>
        private void ReadAssistButton()
        {
            if (!Act.CompanionAssist) return;
            if (_synergyRunning04N) _synergyPress04N = true;
            else _petDown = true;
        }

        /// <summary>The weapon wheel, a menu or the phone owns the screen.</summary>
        private static bool ScreenTaken()
        {
            return (Game.Hud != null && Game.Hud.WheelOpen) || (Game.Menus != null && Game.Menus.IsOpen) || (Game.Phone != null && Game.Phone.IsOpen);
        }

        /// <summary>The wheel (or a held press) lives only while Malik stands in the world and nothing else owns the screen.</summary>
        private bool ButtonLives()
        {
            PlayerController pl = Game.Player;
            return Game.State == GameState.Playing && pl != null && !pl.IsDead && !pl.InVehicle && !GInput.Broken && !ScreenTaken()
                && (Game.Cam == null || !Game.Cam.InCinematic) && (_naming == null || !_naming.IsOpen);
        }

        private void TickPetButton()
        {
            bool pressed = _petDown;
            _petDown = false;
            // Another wheel or window blocked the input in the middle of a press: forget it.
            if (!ButtonLives() || (!_heartWheel && GInput.GameplayBlocked))
            {
                CloseWheel(false);
                return;
            }
            bool show = _wheelShow > 0f;
            if (show) _wheelShow -= Time.unscaledDeltaTime;
            // On a controller the context button calls the pet on release, so holding it is read apart.
            if (Act.PadFormHold && FormReady && TryForm())
            {
                _petPress.Reset();
                return;
            }
            switch (_petPress.Update(pressed || show, Act.CompanionAssistHeldRaw || show, Time.unscaledDeltaTime))
            {
                case PetPress.Result.Tap:
                    if (!TryTogether() && !TryTag()) RequestAssist();
                    break;
                case PetPress.Result.Open:
                    // In a fight with a full bond the held button makes them one; else it opens the hearts.
                    if (!show && TryForm()) _petPress.Reset();
                    else OpenWheel();
                    break;
                case PetPress.Result.Close:
                    CloseWheel(true);
                    break;
            }
            if (_heartWheel) Point();
        }

        /// <summary>Debug: opens the heart wheel for some seconds without a button (it starts once no menu is open).</summary>
        public string DebugWheel(float seconds)
        {
            if (Active == null) return "You have no pet.";
            _wheelShow = Mathf.Clamp(seconds, 0.6f, 20f);
            return "The wheel opens.";
        }

        private void OpenWheel()
        {
            CompanionRecord r = Active;
            if (r == null)
            {
                // No pet, no hearts: the normal refusal says so.
                _petPress.Reset();
                _wheelShow = 0f;
                RequestAssist();
                return;
            }
            _heartWheel = true;
            _heartAim = Vector2.zero;
            _heartPick = (int)HeartOf(r);
            _heartOpenAt = Time.unscaledTime;
            _heartLineFor = -1;
            for (int i = 0; i < _heartMine.Length; i++) _heartMine[i] = OwnsHeart(r, (WarFamily)i);
            GInput.GameplayBlocked = true;
            GameTime.Request(HeartWheelKey, PetHeartRules.WheelTime);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIHover, 0.4f);
        }

        private void Point()
        {
            Vector2 stick = Pad.Connected ? Pad.RightStick : Vector2.zero;
            if (stick.magnitude > 0.4f) _heartAim = stick * 60f;
            else
            {
                _heartAim += GInput.RawMouseDelta * 8f;
                if (_heartAim.magnitude > 60f) _heartAim = _heartAim.normalized * 60f;
            }
            int at = PetHeartRules.WheelIndex(_heartAim, 24f);
            if (at < 0 || at == _heartPick) return;
            _heartPick = at;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIHover, 0.35f);
        }

        /// <summary>Closes the wheel and gives time and input back. With choose the heart under the pointer is set.</summary>
        private void CloseWheel(bool choose)
        {
            _petPress.Reset();
            _petDown = false;
            if (!_heartWheel) return;
            _heartWheel = false;
            GameTime.Release(HeartWheelKey);
            // A menu or the weapon wheel that took over owns the input now, and a loading screen keeps it blocked.
            bool loading = Game.State == GameState.Loading || Game.State == GameState.Title;
            if (!ScreenTaken() && !loading && (_naming == null || !_naming.IsOpen)) GInput.GameplayBlocked = false;
            CompanionRecord r = Active;
            if (!choose || r == null || _heartPick < 0) return;
            WarFamily f = (WarFamily)_heartPick;
            if (f == HeartOf(r)) return;
            string message;
            bool ok = SetHeart(r.Uid, f, out message);
            if (!ok) PlayRefuse(true);
            Say(message, ok ? 3.5f : 5f, !ok);
        }

        // ------------------------------------------------------------------ the wheel

        private void DrawHeartWheel(float W, float H)
        {
            CompanionRecord r = Active;
            if (!_heartWheel || r == null) return;
            float grow = Mathf.Clamp01((Time.unscaledTime - _heartOpenAt) / 0.12f);
            float k = Mathf.Min(1f, W / 1100f) * (0.88f + 0.12f * grow);
            Vector2 c = new Vector2(W * 0.5f, H * 0.5f);
            UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.45f * grow));
            float inner = 150f * k;
            UIKit.Tex(new Rect(c.x - inner, c.y - inner, inner * 2f, inner * 2f), UIKit.Circle, new Color(0.03f, 0.03f, 0.05f, 0.86f));
            int worn = (int)HeartOf(r);
            for (int i = 0; i < PetHeartRules.Families; i++)
            {
                Vector2 way = i == 0 ? new Vector2(0f, -218f) : (i == 1 ? new Vector2(300f, 0f) : (i == 2 ? new Vector2(0f, 218f) : new Vector2(-300f, 0f)));
                HeartCard(i, c + way * k, k, i == _heartPick, i == worn);
            }
            HeartMiddle(r, c, k);
            string hint = Pad.Connected && Pad.LastUsed ? "Right stick: point     Let go: choose" : "Mouse: point     Let go: choose";
            UIKit.Text(new Rect(c.x - 300f, c.y + 292f * k, 600f, 28f), hint, 18, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter);
        }

        private void HeartCard(int i, Vector2 at, float k, bool hot, bool worn)
        {
            WarFamily f = (WarFamily)i;
            bool mine = _heartMine[i];
            Color light = PetHeartRules.Ink(f), body = PetHeartRules.Crystal(f);
            float s = k * (hot ? 1.08f : 1f), w = 250f * s, h = 96f * s;
            Rect r = new Rect(at.x - w * 0.5f, at.y - h * 0.5f, w, h);
            UIKit.Rect(r, mine ? new Color(body.r * 0.17f, body.g * 0.17f, body.b * 0.17f, 0.94f) : new Color(0.05f, 0.05f, 0.06f, 0.88f));
            HeartSign(new Vector2(r.x + 44f * s, at.y), 46f * s, mine ? body : new Color(0.30f, 0.30f, 0.33f), mine ? 1f : 0.8f);
            Color text = mine ? Color.white : new Color(0.62f, 0.62f, 0.66f);
            UIKit.Text(new Rect(r.x + 86f * s, r.y + 14f * s, w - 92f * s, 34f), HeartSigns[i], 23, mine ? light : text, TextAnchor.MiddleLeft, FontStyle.Bold);
            string below = worn ? "worn now" : (mine ? PetHeartRules.MarkName(f) : "not won yet");
            UIKit.Text(new Rect(r.x + 86f * s, r.y + 48f * s, w - 92f * s, 28f), below, 16, worn ? UIKit.Gold : new Color(text.r, text.g, text.b, 0.85f), TextAnchor.MiddleLeft);
            if (hot) UIKit.Frame(r, Color.white, 3f);
            else if (worn) UIKit.Frame(r, UIKit.Gold, 2f);
        }

        private void HeartMiddle(CompanionRecord r, Vector2 c, float k)
        {
            if (_heartLineFor != _heartPick)
            {
                // The two lines are put together once per choice, not on every GUI pass.
                _heartLineFor = _heartPick;
                WarFamily f = (WarFamily)Mathf.Max(0, _heartPick);
                _heartWheelTitle = PetHeartRules.Title(f) + " heart";
                _heartWheelLine = _heartMine[(int)f]
                    ? PetHeartRules.Effect(f) + " Leaves " + PetHeartRules.MarkName(f) + "."
                    : "Claim " + PetHeartRules.Named(f) + " keep, or craft it: " + HeartCostText(f) + ".";
            }
            float half = 128f * k;
            UIKit.Text(new Rect(c.x - half, c.y - 92f * k, half * 2f, 26f), NameOf(r), 18, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter);
            UIKit.Text(new Rect(c.x - half, c.y - 66f * k, half * 2f, 36f), _heartWheelTitle, 25, PetHeartRules.Ink((WarFamily)Mathf.Max(0, _heartPick)), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(c.x - half, c.y - 22f * k, half * 2f, 100f), _heartWheelLine, 17, Color.white, TextAnchor.UpperCenter, FontStyle.Normal, true, true);
        }

        /// <summary>A cut crystal heart: two small facets on top of a big one, with a bright edge.</summary>
        private static void HeartSign(Vector2 c, float size, Color body, float alpha)
        {
            Color dark = new Color(body.r * 0.55f, body.g * 0.55f, body.b * 0.55f, alpha), full = new Color(body.r, body.g, body.b, alpha);
            Color bright = new Color(Mathf.Lerp(body.r, 1f, 0.55f), Mathf.Lerp(body.g, 1f, 0.55f), Mathf.Lerp(body.b, 1f, 0.55f), alpha);
            Facet(c + new Vector2(0f, size * 0.10f), size * 0.66f, dark);
            Facet(c + new Vector2(-size * 0.235f, -size * 0.135f), size * 0.36f, full);
            Facet(c + new Vector2(size * 0.235f, -size * 0.135f), size * 0.36f, full);
            Facet(c + new Vector2(0f, size * 0.14f), size * 0.40f, full);
            Facet(c + new Vector2(-size * 0.20f, -size * 0.17f), size * 0.13f, bright);
        }

        private static void Facet(Vector2 c, float size, Color light)
        {
            Matrix4x4 was = GUI.matrix;
            UIKit.RotateAround(c, 45f);
            UIKit.Tex(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), UIKit.White, light);
            GUI.matrix = was;
        }

        // ------------------------------------------------------------------ beside the pet's card

        /// <summary>The link display right of the pet's card: the ring until the next Link Strike, the heart, the meter.</summary>
        private void DrawLinkHud(Rect panel, CompanionRecord r, PlayerController pl)
        {
            if (r == null || pl == null || pl.InVehicle || !BondRules.CanCombatAssist(r.Rank) || r.State == (int)CompanionState.Fused) return;
            WarFamily f = HeartOf(r);
            Color light = PetHeartRules.Ink(f);
            bool awake = r.State != (int)CompanionState.Downed && r.State != (int)CompanionState.Resting;
            float dim = awake ? 1f : 0.4f;
            bool full = PetHeartRules.Full(_linkMeter) && awake;
            Rect box = new Rect(panel.xMax + 8f, panel.y - 4f, 66f, panel.height + 8f);
            UIKit.Rect(box, new Color(0f, 0f, 0f, 0.6f));
            Vector2 c = new Vector2(box.center.x, box.y + 34f);
            float fill = PetHeartRules.RingFill(LinkCooldownLeft);
            int lit = Mathf.FloorToInt(fill * RingDots + 0.001f);
            for (int i = 0; i < RingDots; i++)
            {
                float a = i * Mathf.PI * 2f / RingDots;
                Vector2 p = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 25f;
                float s = i < lit ? 6f : 4f;
                UIKit.Tex(new Rect(p.x - s * 0.5f, p.y - s * 0.5f, s, s), UIKit.Circle, i < lit ? new Color(light.r, light.g, light.b, dim) : new Color(1f, 1f, 1f, 0.2f));
            }
            HeartSign(c, 30f, PetHeartRules.Crystal(f), fill >= 1f ? dim : 0.55f * dim);
            float pulse = full ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
            UIKit.Bar(new Rect(box.x + 7f, box.y + 68f, box.width - 14f, 7f), _linkMeter, full ? new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, pulse) : new Color(light.r, light.g, light.b, 0.85f * dim), new Color(1f, 1f, 1f, 0.14f));
            UIKit.Text(new Rect(box.x, box.y + 77f, box.width, 18f), _formOn ? "ONE" : full ? "HOLD " + (Act.Bare ? AssistKeyName() : Pad.Connected && Pad.LastUsed ? "UP" : "U") : "BOND", 12, full ? UIKit.Gold : new Color(1f, 1f, 1f, 0.6f * dim), TextAnchor.MiddleCenter, FontStyle.Bold);
        }
    }
}
