using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Choosing and learning: the form wheel (time slows, four quarters with three forms each, mouse or right stick, let go to
    /// put the form into the main hand, one button gives it to the off hand), the gauntlet panel at the bottom of the screen,
    /// and the banners and move cards.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private const string WheelKey = "arm wheel";

        private bool _wheel, _pointed, _gaveOff, _wheelGuard;
        private Vector2 _wheelMouse;
        private int _pick, _owned = -1, _news = -1;
        private float _newsIn, _nextLook, _wheelAsk = -1f;

        // ================================================================== the wheel

        /// <summary>True while the form wheel is open.</summary>
        public bool WheelOpen { get { return _wheel; } }

        /// <summary>Y opens the wheel at once. On a controller a tap of LB with D-pad right draws or puts away the gun, held it is the wheel.</summary>
        private void ReadWheelButton(PlayerController p)
        {
            if (Act.FormWheelDown)
            {
                _wheelAsk = Time.unscaledTime;
                _wheelGuard = Act.LongGuard;
            }
            if (_wheelAsk < 0f) return;
            bool key = GInput.Held(Act.ArmKey);
            if (!Act.FormWheelHeldRaw)
            {
                if (!_wheelGuard && Time.unscaledTime - _wheelAsk < Act.TapTime + 0.05f) p.ToggleGun();
                _wheelAsk = -1f;
                return;
            }
            if (!key && Time.unscaledTime - _wheelAsk < Act.TapTime) return;
            _wheelAsk = -1f;
            if (_move != Move.None) StopMove(p);
            OpenWheel(p);
        }

        private void OpenWheel(PlayerController p)
        {
            if (Game.Hud != null && Game.Hud.WheelOpen) return;
            _wheel = true;
            _pointed = false;
            _gaveOff = false;
            _pick = (int)Gauntlets.Main;
            _wheelMouse = Vector2.zero;
            GInput.GameplayBlocked = true;
            GameTime.Request(WheelKey, 0.2f);
            MoveBook.Used("arm.wheel");
        }

        private void CloseWheel(bool take)
        {
            _wheel = false;
            GameTime.Release(WheelKey);
            bool menu = (Game.Menus != null && Game.Menus.IsOpen) || (Game.Phone != null && Game.Phone.IsOpen) || (Game.Hud != null && Game.Hud.WheelOpen) || GameTime.Paused || Game.State == GameState.Loading || Game.State == GameState.Title;
            if (!menu) GInput.GameplayBlocked = false;
            PlayerController p = Game.Player;
            if (!take || p == null) return;
            if (_pointed && !_gaveOff && Gauntlets.Owns((ArmKind)_pick) && (ArmKind)_pick != Gauntlets.Main) Gauntlets.SetMain((ArmKind)_pick);
            p.PutGunAway();
        }

        private void TickWheel(PlayerController p)
        {
            if (!Act.FormWheelHeldRaw) { CloseWheel(true); return; }
            _wheelMouse += GInput.RawMouseDelta * 8f;
            if (_wheelMouse.magnitude > 60f) _wheelMouse = _wheelMouse.normalized * 60f;
            int want = FormWheelRules.Pick(_wheelMouse.x, _wheelMouse.y, 25f, _pick);
            bool moved = _wheelMouse.magnitude >= 25f;
            if (Pad.Connected && Pad.RightStick.magnitude > 0.5f)
            {
                want = FormWheelRules.Pick(Pad.RightStick.x, Pad.RightStick.y, 0.5f, want);
                moved = true;
            }
            if (moved && (want != _pick || !_pointed))
            {
                _pointed = true;
                _gaveOff = false;
                _pick = want;
                ArmSounds.Play(ArmSounds.Clip.Tick, p.ChestPosition, 0.6f, 1f + 0.05f * want);
            }
            if (!Act.WheelOffHand || !_pointed) return;
            if (!Gauntlets.Owns((ArmKind)_pick)) { ArmSounds.Play(ArmSounds.Clip.Denied, p.ChestPosition, 0.5f); return; }
            Gauntlets.SetOff((ArmKind)_pick);
            _gaveOff = true;
            ArmSounds.Play(ArmSounds.Clip.Grow, p.ChestPosition, 0.8f, 1.1f);
        }

        // ================================================================== drawing

        private void DrawHud(float w, float h)
        {
            PlayerController p = Game.Player;
            if (p == null || p.InVehicle || p.IsDead) return;
            if (_wheel) DrawWheel(w, h);
            else DrawPanel(w, h);
        }

        /// <summary>A small sign made of diamonds: a tall one, a crown, a heavy block, a broad pane. The eight newer forms have their own (FormSign).</summary>
        private static void DrawSign(int kind, Vector2 c, float s, Color light)
        {
            if (kind >= 4 && FormSign(kind, c, s, light)) return;
            switch (kind % 4)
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
            const float radius = 300f;
            UIKit.Tex(new Rect(c.x - radius - 100f, c.y - radius - 100f, (radius + 100f) * 2f, (radius + 100f) * 2f), UIKit.Circle, new Color(0.01f, 0.01f, 0.03f, 0.66f));
            ArmKind main = Gauntlets.Main, off = Gauntlets.Off;
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                float a = FormWheelRules.Angle(k) * Mathf.Deg2Rad;
                Vector2 at = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * radius;
                bool has = Gauntlets.Owns(k), chosen = i == _pick;
                Color light = LookPower.Light(ArmRules.Family(k));
                float size = chosen ? 66f : 54f;
                UIKit.Tex(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), UIKit.Circle, chosen ? new Color(light.r * 0.30f, light.g * 0.30f, light.b * 0.30f, 0.96f) : new Color(0.05f, 0.05f, 0.08f, 0.90f));
                UIKit.Tex(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), UIKit.Ring, chosen ? UIKit.Gold : new Color(light.r, light.g, light.b, has ? 0.75f : 0.18f));
                PageIcons.Form(PageIcons.Around(new Vector2(at.x, at.y - 10f), chosen ? 56f : 48f), k, has ? 1f : 0.28f);
                string hand = !has ? "" : k == main ? "MAIN" : k == off ? "OFF" : "";
                if (hand.Length > 0) UIKit.Text(new Rect(at.x - 50f, at.y + 18f, 100f, 22f), hand, 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                else if (has) DrawPips(new Vector2(at.x, at.y + 30f), Gauntlets.Level(k), light, 5f);
            }
            ArmKind pick = (ArmKind)_pick;
            Color own = LookPower.Light(ArmRules.Family(pick));
            bool mine = Gauntlets.Owns(pick);
            UIKit.Text(new Rect(c.x - 190f, c.y - 104f, 380f, 40f), GauntletRules.Names[_pick], 32, Color.Lerp(own, Color.white, 0.45f), TextAnchor.MiddleCenter, FontStyle.Bold);
            DrawPips(new Vector2(c.x, c.y - 52f), Gauntlets.Level(pick), own, 8f);
            UIKit.Text(new Rect(c.x - 175f, c.y - 34f, 350f, 74f), mine ? GauntletRules.Blurbs[_pick] : HowToEarn(pick), 18, mine ? Color.white : UIKit.Gold, TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            if (mine)
            {
                HandSpecial special = SpecialRules.Of(pick);
                UIKit.Text(new Rect(c.x - 175f, c.y + 44f, 350f, 50f), "Second pair: " + special.Name + ". " + special.Text, 16, new Color(1f, 1f, 1f, 0.72f), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            }
            bool pad = Pad.Connected && Pad.LastUsed;
            string help = pad ? "Right stick: choose.  Let go: first pair.  " + Pad.Tag(PadButton.RB) + ": second pair." : "Mouse: choose.  Let go of Y: first pair.  Right mouse button: second pair.";
            UIKit.Text(new Rect(c.x - 420f, c.y + radius + 84f, 840f, 28f), help, 19, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter);
        }

        /// <summary>One to five small stones: how well he knows a form.</summary>
        private static void DrawPips(Vector2 c, int level, Color light, float size)
        {
            for (int i = 0; i < GauntletRules.MasteryLevels; i++)
                Gem(c + new Vector2((i - 2) * size * 2.1f, 0f), size * 1.1f, size * 1.7f, 0f, i < level ? light : new Color(1f, 1f, 1f, 0.16f));
        }

        /// <summary>Where a form that he does not have yet is earned.</summary>
        public static string HowToEarn(ArmKind k)
        {
            switch (GauntletRules.Source(k))
            {
                case FormSource.Story: return "Your story wakes it.";
                case FormSource.Trial: return "Win its trial in the Proving Ring in front of Veyra Lofts.";
                case FormSource.Captain: return "Beat a keep captain.";
                case FormSource.Boss: return "Beat one of the great bosses.";
                default: return "Grow it at the Forge with family crystals.";
            }
        }

        // ================================================================== earning them

        private static string Lesson(ArmKind k) { return "arm." + ArmRules.Family(k); }

        private static void AddLessons()
        {
            for (int i = 0; i < HandMoveRules.Moves; i++)
                MoveBook.Add(HandMoveWords.Ids[i], HandMoveWords.Group, HandMoveWords.Names[i], HandMoveWords.Keys[i], HandMoveWords.Pads[i], HandMoveWords.Says[i]);
            for (int i = 0; i < 4; i++)
                MoveBook.Add(HandMoveWords.FamilyIds[i], HandMoveWords.FamilyGroup, HandMoveWords.FamilyNames[i], "Any " + RingRules.FamilyNames[i] + " style", "Any " + RingRules.FamilyNames[i] + " style", HandMoveWords.FamilySays[i]);
            for (int i = 0; i < LinkRules.Count; i++) MoveBook.Add(LinkWords.Ids[i], LinkWords.Group, LinkWords.Names[i], LinkWords.Keys[i], LinkWords.Pads[i], LinkWords.Whole(i));
            const string group = "Crystal gauntlets";
            MoveBook.Add("battle.far", group, "Far move of your style", "Hold right mouse, tap X", "Hold LT, tap RT", "The weapon of your style flashes out of your hand and strikes from afar. Each of the twelve styles does it in its own way.");
            MoveBook.Add("battle.special", group, "Special of your second pair", "X", "LB + RT", "The second pair of gauntlets has one strong move. It sets off the marks on your enemies.");
            MoveBook.Add("battle.swap", group, "Change your pair", "R", "X", "The clap changes your first and second pair, also in the middle of a chain. The next hit sets a mark off.");
            MoveBook.Add("battle.mark", group, "Marks", "Hit", "Hit", "Your hits left a mark. Set it off: with the clap, the special of your second pair, a power or your pet. Two crystal families make a Fusion.");
            MoveBook.Add("battle.setoff", group, "Fusion", "X, R, 1 to 4 or C", "LB + RT, X, D-pad or Y", "Another crystal family on a marked enemy makes a Fusion, the same family an Overtone.");
            MoveBook.Add("battle.quick", group, "Quick powers", "1 to 4", "D-pad", "Four crystal powers sit on four buttons. In the power wheel the same buttons put another power there.");
            MoveBook.Add("arm.wheel", group, "Style wheel", "Hold Y", "Hold LB + D-pad right", "Point at a style and let go: your first pair. Right mouse button (RB) while you point: your second pair.");
            MoveBook.Add("battle.air", group, "Air attack", "Space, then left mouse", "A, then RB or RT", "A light hit hangs in the air. A heavy one drops you like a stone, and the ground bursts.");
            MoveBook.Add("battle.gun", group, "Draw a gun", "Tab (tap)", "LB + D-pad right (tap)", "A gun is a tool among others: tap to draw it or to put it away. After a fight it goes away by itself.");
            const string five = "The five answers";
            MoveBook.Add("answer.guard", five, "Guard", "Hold right mouse", "Hold LB", "White G: hold your guard. Raise it just as the blow lands and it costs you nothing.");
            MoveBook.Add("answer.parry", five, "Parry", "Right mouse as it lands", "LB as it lands", "Gold P: raise your guard at the last moment. The blow is turned aside and the enemy stands open.");
            MoveBook.Add("answer.catch", five, "Catch", "Right mouse as it arrives", "LB as it arrives", "Green C: raise your guard as the bolt or beam arrives. Your open hand drinks it.");
            MoveBook.Add("answer.caught", five, "Give it back", "Hold left mouse or 1 to 4", "RT or D-pad", "You caught an attack. Your next heavy hit or power is free and much stronger.");
            MoveBook.Add("answer.slip", five, "Slip", "Shift as it lands", "B as it lands", "Blue S: dodge at the last moment. Time slows, and your next light hit is a counter.");
            MoveBook.Add("answer.clash", five, "Clash", "Hit into the glint, then left mouse on each beat", "Hit into the glint, then RB on each beat", "Strike as an enemy's fist glints, or turn your Twin Beam on a caster. Press ONCE each time the ring touches the knot. Two good beats of three win.");
            MoveBook.Add("answer.ward", five, "Wards", "Hit", "Hit", "A ward takes every blow until it breaks. The family that beats his breaks it fast: Ember beats Glass, Glass beats Storm, Storm beats Void, Void beats Ember.");
            MoveBook.Add("answer.lazy", five, "They learn", "Change your move", "Change your move", "A plate on their arm shows the hand move they know by now: they block or dodge it. Any other hand move breaks the plate, and they stand open.");
            AddCatchLesson();
            for (int i = 0; i < ArmRules.Count; i++)
                MoveBook.Add(Lesson((ArmKind)i), group, GauntletRules.Names[i], "Y (hold)", "LB + D-pad right (hold)", GauntletRules.Blurbs[i]);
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
            bool pad = Pad.Connected && Pad.LastUsed;
            string wheel = pad ? "Hold " + Pad.Tag(PadButton.LB) + " + D-pad right" : "Hold Y";
            if (to - from > 1)
            {
                Game.Hud.Banner("CRYSTAL GAUNTLETS", "Two pairs of gauntlets are yours. " + wheel + " to choose their styles.", UIKit.Cyan, 6.5f);
                MoveBook.Teach("arm.wheel");
                MoveBook.Teach("battle.special");
                MoveBook.Teach("hands.clap");
                return;
            }
            ArmKind k = (ArmKind)from;
            string[] wake =
            {
                "Crystal wakes on your hands and burns. Strike with them: they are never bare again.",
                "Lightning answers. Your second pair is awake: clap your hands (" + (pad ? "X" : "R") + ") to change between them.",
                "The stone grows heavy. " + wheel + " to choose which pair wears it.",
                "The crystal turns to ice. In either hand its shield guards you."
            };
            Game.Hud.Banner("GAUNTLET: " + GauntletRules.Names[from].ToUpperInvariant(), wake[from], LookPower.Light(ArmRules.Family(k)), 6.5f);
            MoveBook.Teach(Lesson(k));
            if (from == 1)
            {
                Gauntlets.SetOff(k);
                MoveBook.Teach("hands.clap");
                MoveBook.Teach("battle.special");
            }
            if (from == 2) MoveBook.Teach("arm.wheel");
        }
    }
}
