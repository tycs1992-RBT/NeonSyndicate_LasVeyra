using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Choosing and learning: the arm wheel (time slows, four quarters, mouse or right stick, let go to take it), the small
    /// icon next to the map, and the banners and move cards when a new arm weapon wakes up.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private const string WheelKey = "arm wheel";
        private static readonly string[] Signs = { "EMBER", "STORM", "VOID", "GLASS" };

        private bool _wheel;
        private Vector2 _wheelMouse;
        private int _pick, _owned = -1, _news = -1;
        private float _newsIn, _nextLook;

        // ================================================================== the wheel

        private void OpenWheel(PlayerController p)
        {
            if (Game.Hud != null && Game.Hud.WheelOpen) return;
            _wheel = true;
            _pressed = false;
            _pick = (int)_kind;
            _wheelMouse = Vector2.zero;
            GInput.GameplayBlocked = true;
            GameTime.Request(WheelKey, 0.2f);
            BringOut(p);
            MoveBook.Used("arm.wheel");
        }

        private void CloseWheel(bool take)
        {
            _wheel = false;
            GameTime.Release(WheelKey);
            bool menu = (Game.Menus != null && Game.Menus.IsOpen) || (Game.Phone != null && Game.Phone.IsOpen) || (Game.Hud != null && Game.Hud.WheelOpen) || GameTime.Paused || Game.State == GameState.Loading || Game.State == GameState.Title;
            if (!menu) GInput.GameplayBlocked = false;
            if (!take) return;
            _idle = 0f;
            _kind = (ArmKind)_pick;
            PlayerPrefs.SetInt(Pref, _pick);
        }

        private void TickWheel(PlayerController p)
        {
            if (!Act.ArmHeldRaw) { CloseWheel(true); return; }
            if (p.Weapons != null) p.Weapons.SetHidden(true);
            _wheelMouse += GInput.RawMouseDelta * 8f;
            if (_wheelMouse.magnitude > 60f) _wheelMouse = _wheelMouse.normalized * 60f;
            int want = ArmRules.Pick(_wheelMouse.x, _wheelMouse.y, 25f, _pick);
            if (Pad.Connected) want = ArmRules.Pick(Pad.RightStick.x, Pad.RightStick.y, 0.5f, want);
            if (want == _pick || !Has((ArmKind)want)) return;
            _pick = want;
            _kind = (ArmKind)want;
            LookArms look = LookArms.Of(p);
            if (look != null) look.Grow(_kind);
            ArmSounds.Play(ArmSounds.Clip.Tick, p.ChestPosition, 0.6f, 1f + 0.08f * want);
        }

        // ================================================================== drawing

        private void DrawHud(float w, float h)
        {
            PlayerController p = Game.Player;
            if (p == null || p.InVehicle || p.IsDead) return;
            if (_wheel) DrawWheel(w, h);
            else if (Has(ArmKind.Ember)) DrawCalmIcon(h);
        }

        /// <summary>Right of the map: the sign of the chosen weapon, its cooldown, its button and what it costs.</summary>
        private void DrawIcon(float h)
        {
            int k = (int)_kind;
            Color light = LookPower.Light(ArmRules.Family(_kind));
            float left = Mathf.Max(0f, _ready[k] - Time.time), part = _wait[k] > 0f ? Mathf.Clamp01(left / _wait[k]) : 0f;
            float cost = ArmRules.Cost(_kind, 0f, false) * SkillMods.PowerCost;
            bool poor = !_free && Game.Abilities != null && Game.Abilities.Energy < cost;
            float dim = poor ? 0.40f : part > 0f ? 0.55f : 1f;
            Rect r = new Rect(380f, h - 128f, 60f, 60f);
            UIKit.Tex(r, UIKit.Circle, new Color(0f, 0f, 0f, 0.58f));
            UIKit.Tex(r, UIKit.Ring, new Color(light.r, light.g, light.b, _out ? 1f : 0.55f * dim));
            DrawSign(k, r.center, 21f, new Color(light.r, light.g, light.b, dim));
            if (part > 0f)
            {
                UIKit.Tex(r, UIKit.Circle, new Color(0f, 0f, 0f, 0.45f));
                UIKit.Text(r, left.ToString("0.0"), 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            string key = Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.LB) + " " + Pad.Tag(PadButton.DRight) : "Y";
            UIKit.Text(new Rect(372f, h - 66f, 132f, 20f), key, 15, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(444f, h - 112f, 70f, 22f), Mathf.CeilToInt(cost).ToString(), 18, poor ? new Color(1f, 0.35f, 0.3f) : UIKit.Energy, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        /// <summary>A small sign made of diamonds: a tall one, a crown, a heavy block, a broad pane.</summary>
        private static void DrawSign(int kind, Vector2 c, float s, Color light)
        {
            switch (kind)
            {
                case 0:
                    Gem(c + new Vector2(0f, -s * 0.10f), s * 0.42f, s * 1.75f, 24f, light);
                    Gem(c + new Vector2(-s * 0.30f, s * 0.52f), s * 0.28f, s * 0.75f, -34f, light);
                    break;
                case 1:
                    for (int i = -2; i <= 2; i++) Gem(c + new Vector2(i * s * 0.36f, -s * 0.12f + Mathf.Abs(i) * s * 0.16f), s * 0.24f, s * 1.2f, i * 17f, light);
                    UIKit.Tex(new Rect(c.x - s * 0.24f, c.y + s * 0.42f, s * 0.48f, s * 0.48f), UIKit.Circle, new Color(1f, 1f, 1f, light.a));
                    break;
                case 2:
                    Gem(c, s * 1.15f, s * 1.3f, 0f, light);
                    Gem(c + new Vector2(-s * 0.62f, -s * 0.42f), s * 0.42f, s * 0.62f, -28f, light);
                    Gem(c + new Vector2(s * 0.62f, -s * 0.42f), s * 0.42f, s * 0.62f, 28f, light);
                    UIKit.Tex(new Rect(c.x - s * 0.2f, c.y - s * 0.2f, s * 0.4f, s * 0.4f), UIKit.Circle, new Color(0.05f, 0.02f, 0.12f, light.a));
                    break;
                default:
                    Gem(c, s * 1.35f, s * 1.9f, 0f, new Color(light.r, light.g, light.b, light.a * 0.75f));
                    Gem(c, s * 0.70f, s * 1.05f, 0f, new Color(1f, 1f, 1f, light.a * 0.9f));
                    break;
            }
        }

        /// <summary>A diamond: a square turned by 45 degrees inside a stretched frame.</summary>
        private static void Gem(Vector2 c, float wide, float high, float turn, Color light)
        {
            Matrix4x4 was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(new Vector3(c.x, c.y, 0f), Quaternion.Euler(0f, 0f, turn), new Vector3(wide * 0.007071f, high * 0.007071f, 1f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 45f));
            UIKit.Tex(new Rect(-50f, -50f, 100f, 100f), UIKit.White, light);
            GUI.matrix = was;
        }

        private void DrawWheel(float w, float h)
        {
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            const float radius = 230f;
            UIKit.Tex(new Rect(c.x - radius - 90f, c.y - radius - 90f, (radius + 90f) * 2f, (radius + 90f) * 2f), UIKit.Circle, new Color(0f, 0f, 0f, 0.58f));
            for (int i = 0; i < ArmRules.Count; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                Vector2 at = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * radius;
                bool has = Has((ArmKind)i), chosen = i == _pick;
                Color light = LookPower.Light(ArmRules.Family((ArmKind)i));
                Rect box = new Rect(at.x - 105f, at.y - 60f, 210f, 120f);
                UIKit.Rect(box, chosen ? new Color(light.r * 0.30f, light.g * 0.30f, light.b * 0.30f, 0.95f) : new Color(0.07f, 0.07f, 0.09f, 0.88f));
                UIKit.Frame(box, chosen ? UIKit.Gold : new Color(light.r, light.g, light.b, has ? 0.5f : 0.15f), chosen ? 3f : 1f);
                DrawSign(i, new Vector2(at.x, at.y - 18f), 26f, new Color(light.r, light.g, light.b, has ? 1f : 0.18f));
                float left = _ready[i] - Time.time;
                string line = has ? left > 0.05f ? Signs[i] + "  " + left.ToString("0.0") : Signs[i] : i == 0 ? "After the first night" : "After story mission " + i;
                UIKit.Text(new Rect(box.x, box.yMax - 34f, box.width, 28f), line, has ? 20 : 16, has ? Color.white : new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            UIKit.Text(new Rect(c.x - 170f, c.y - 48f, 340f, 40f), ArmRules.Names[_pick], 30, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(c.x - 130f, c.y - 6f, 260f, 64f), ArmRules.Blurbs[_pick], 17, Color.white, TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            string help = Pad.Connected && Pad.LastUsed ? "Right stick: choose. Let go: take it." : "Mouse: choose. Let go of Y: take it.";
            UIKit.Text(new Rect(c.x - 300f, c.y + radius + 98f, 600f, 28f), help, 18, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter);
        }

        // ================================================================== earning them

        private static string Lesson(ArmKind k) { return "arm." + ArmRules.Family(k); }

        /// <summary>True when this weapon has been earned (Free Roam has all four).</summary>
        public bool Has(ArmKind k)
        {
            return _free || ArmRules.Unlocked(k, Game.Missions != null ? Game.Missions.StoryProgress : 0, Game.Root != null && Game.Root.FreeRoam);
        }

        private static void AddLessons()
        {
            for (int i = 0; i < ArmRules.Count; i++)
                MoveBook.Add(Lesson((ArmKind)i), "Arm weapons", ArmRules.Names[i], i == (int)ArmKind.Ember || i == (int)ArmKind.Void ? "Y" : "Y (hold)", i == (int)ArmKind.Ember || i == (int)ArmKind.Void ? "LB + D-pad right" : "LB + D-pad right (hold)", ArmRules.Lessons[i]);
            MoveBook.Add("arm.wheel", "Arm weapons", "Arm wheel", "Hold Y", "Hold LB + D-pad right", "Hold the button while the arm is folded, point at a weapon and let go. It folds back by itself, or when you fire or aim.");
        }

        /// <summary>Looks at the story now and then. A new weapon gets its banner and its move card once nothing else is going on.</summary>
        private void TickLearning()
        {
            if (!Game.IsPlaying || Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + 0.5f;
            int owned = ArmRules.Owned(Game.Missions != null ? Game.Missions.StoryProgress : 0, Game.Root != null && Game.Root.FreeRoam);
            if (_owned != owned)
            {
                bool first = _owned < 0;
                if (owned > Mathf.Max(0, _owned) && (!first || !MoveBook.Known(owned > 1 ? "arm.wheel" : Lesson(ArmKind.Ember))))
                {
                    // One that was not announced yet (a mission followed at once) is told together with the new one.
                    int from = first ? 0 : Mathf.Max(0, _owned);
                    _news = _news >= 0 ? Mathf.Min(_news, from) : from;
                    _newsIn = first ? 14f : 4f;
                }
                _owned = owned;
                if (_news >= owned) _news = -1;
                if (!Has(_kind)) _kind = ArmKind.Ember;
            }
            if (_news < 0) return;
            bool busy = (Game.Missions != null && Game.Missions.Active != null) || (Game.Cam != null && Game.Cam.InCinematic) || CombatDirector.InCombat || !CanUse(Game.Player);
            if (busy) { _newsIn = Mathf.Max(_newsIn, 2f); return; }
            _newsIn -= 0.5f;
            if (_newsIn > 0f || Game.Hud == null) return;
            Announce(_news, _owned);
            _news = -1;
        }

        private void Announce(int from, int to)
        {
            string key = Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.LB) + " + D-pad right" : "Y";
            if (to - from > 1)
            {
                Game.Hud.Banner("ARM WEAPONS", "Crystal grows out of your bracer. Tap " + key + " to strike, hold it to choose one of " + to + ".", UIKit.Cyan, 6.5f);
                MoveBook.Teach(Lesson(_kind));
                MoveBook.Teach("arm.wheel");
                return;
            }
            _kind = (ArmKind)from;
            PlayerPrefs.SetInt(Pref, from);
            string[] wake =
            {
                "Your bracer wakes. Tap " + key + " and a burning blade grows out of it.",
                "Lightning answers the bracer. Tap " + key + " to shoot. While the cannon is out, hold it to charge.",
                "The bracer grows heavy. Tap " + key + " to punch, tap again to slam.",
                "The bracer turns to ice. Tap " + key + " to throw a pane of it. While the shield is out, hold it to stand behind it."
            };
            Game.Hud.Banner("ARM WEAPON: " + ArmRules.Names[from].ToUpperInvariant(), wake[from], LookPower.Light(ArmRules.Family(_kind)), 6.5f);
            MoveBook.Teach(Lesson(_kind));
            if (from == 1) MoveBook.Teach("arm.wheel");
        }
    }
}
