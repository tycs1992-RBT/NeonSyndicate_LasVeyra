using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The in-game HUD: minimap with health/armor/crystal bars, money, wanted heat crystals, weapon and ammo, crosshair and
    /// hit markers, help prompts and notifications, subtitles, objectives, mission timers and counters, banners,
    /// FLATLINED/CUFFED/MISSION COMPLETE messages, district and vehicle name popups, speedometer, radio display, damage
    /// direction indicators, screen fades and the weapon wheel.
    /// </summary>
    public sealed partial class Hud : MonoBehaviour
    {
        private sealed class Note
        {
            public string Text;
            public float Time;
            public bool Battle;
        }

        private sealed class Popup
        {
            public int Amount;
            public float Time;
        }

        public bool Hidden;
        public bool MinimapExpanded;
        public bool WheelOpen { get; private set; }

        private readonly List<Note> _notes = new List<Note>();
        private readonly List<Popup> _money = new List<Popup>();
        private string _subSpeaker;
        private string _subLine;
        private float _subTime;
        /// <summary>Where the text at the bottom centre begins this frame (0 when nothing is said or asked).</summary>
        private float _saidTop, _saidWas;
        private int _saidFrame = -9;
        /// <summary>The top of what is said or asked at the bottom of the screen (0: nothing), for cards that must stay clear of it.</summary>
        internal float SaidTop { get { return Time.frameCount - _saidFrame <= 1 ? _saidWas : 0f; } }
        private string _bannerTitle;
        private string _bannerSub;
        private Color _bannerColor;
        private float _bannerTime;
        private float _bannerMax;
        private string _bigText;
        private string _bigSub;
        private Color _bigColor;
        private float _bigTime;
        private string _objective;
        private float _objectiveFlash;
        private float _timer = -1f;
        private string _timerLabel;
        private string _counterLabel;
        private int _counterA;
        private int _counterB;
        private string _progressLabel;
        private float _progress;
        private int _progressFrame = -1;
        private float _damageAlpha;
        private Vector3 _damageFrom;
        private float _damageDirTime;
        private string _vehicleName;
        private float _vehicleTime;
        private string _districtName;
        private float _districtTime;
        private District _lastDistrict = (District)(-1);
        // 04E: the one-line district chip on foot (HudLayout04E.DistrictChipFoot), fitted once per district and width.
        private string _districtChip = "";
        private string _districtChipName = "";
        private string _districtChipText = "";
        private int _districtChipSize = 24;
        private float _districtChipFitW = -1f;
        // 04E: the player is in the Underheart this frame (the prompts then start under the heat row).
        private bool _underground;
        private float _fade;
        private float _fadeTarget;
        private float _fadeSpeed = 1f;
        // The first seconds of a session: how long play runs, and how long ago the last stop was (FadeRules).
        private float _sincePlay, _calm, _word;
        // True while the black after a loading waits: nothing that is to be read runs out behind it.
        private bool _dark;
        private int _wheelSlot = -1;
        private Vector2 _wheelMouse;
        private float _fpsTimer;
        private int _fpsFrames;
        private float _fps;
        private bool _help;
        private bool _wheelReleaseSelect;

        // ------------------------------------------------------------------ api

        public void Notify(string text, float seconds) { AddNote(text, seconds, false); }

        /// <summary>What a great battle says. While it runs nothing else speaks: short news is dropped, long news waits for the end.</summary>
        public void NotifyBattle(string text, float seconds) { AddNote(text, seconds, true); }

        private void AddNote(string text, float seconds, bool battle)
        {
            if (string.IsNullOrEmpty(text) || (!battle && HeartfallSystem.Running && text.Length <= 46)) return;
            text = LookWords.Shown(PadWords.Now(text));
            foreach (Note n in _notes) if (n.Text == text) { n.Time = Mathf.Max(n.Time, seconds); return; }
            if (!battle && HeartfallSystem.Running && WaitingNotes() >= 3) return;
            _notes.Add(new Note { Text = text, Time = seconds, Battle = battle });
            if (_notes.Count > 7) _notes.RemoveAt(0);
            if (Game.Audio != null) Game.Audio.Note();
        }

        private int WaitingNotes()
        {
            int k = 0;
            for (int i = 0; i < _notes.Count; i++) if (!_notes[i].Battle) k++;
            return k;
        }

        /// <summary>Long notes (tips, new quests) wait while the player fights; short ones that matter now still show.</summary>
        private static bool Waits(Note n)
        {
            if (HeartfallSystem.Running) return !n.Battle;
            return n.Text.Length > 46 && CombatDirector.InCombat && Game.IsPlaying;
        }

        public void Subtitle(string speaker, string line, float seconds)
        {
            // The words stay as long as somebody speaks them.
            seconds = VoicePlayer.Stay(speaker, line, seconds);
            FootMusic.Speech(seconds);
            VoicePlayer.Line(speaker, line, seconds);
            if (!Settings.Subtitles && speaker != "Police Scanner" && speaker != "Warden Horn") return;
            _subSpeaker = LookWords.Shown(speaker);
            _subLine = line;
            _subTime = seconds;
        }

        public void ClearSubtitle()
        {
            FootMusic.SpeechEnd();
            _subTime = 0f;
            VoicePlayer.Quiet();
        }

        public void Banner(string title, string sub, Color color, float seconds)
        {
            CalmBanner(title, PadWords.Now(sub), color, seconds);
        }

        public void BigMessage(string text, string sub, Color color, float seconds)
        {
            _bigText = LookWords.Shown(text);
            _bigSub = sub;
            _bigColor = color;
            _bigTime = seconds;
        }

        public void ClearBigMessage()
        {
            _bigTime = 0f;
        }

        public void SetObjective(string text)
        {
            text = PadWords.Now(text);
            if (_objective != text) _objectiveFlash = 1f;
            _objective = text;
        }

        public void ClearObjective()
        {
            _objective = null;
        }

        public void SetTimer(string label, float seconds)
        {
            _timerLabel = label;
            _timer = seconds;
        }

        public void ClearTimer()
        {
            _timer = -1f;
        }

        public void SetCounter(string label, int a, int b)
        {
            _counterLabel = label;
            _counterA = a;
            _counterB = b;
        }

        public void ClearCounter()
        {
            _counterLabel = null;
        }

        /// <summary>Shows a progress bar for this frame (call every frame while active).</summary>
        public void SetProgress(string label, float progress)
        {
            _progressLabel = label;
            _progress = progress;
            _progressFrame = Time.frameCount;
        }

        public void HitMarker(bool kill)
        {
            HitMarks.Plain(kill);
        }

        public void DamageFlash(DamageInfo info)
        {
            float effectScale=Game.CrystalCombat!=null && Game.CrystalCombat.ReducedEffects?.3f:1f;
            float most = RedFlashAllowed() ? 1f : SeeingRules.SmallRed;
            _damageAlpha = Mathf.Max(_damageAlpha, Mathf.Min(most * effectScale, _damageAlpha + (info.Amount / 40f + .15f) * effectScale));
            if (info.Source != null)
            {
                _damageFrom = info.Source.transform.position;
                _damageDirTime = 1.2f;
            }
        }

        /// <summary>
        /// A full red picture counts as one flash of the whole screen: at most three of those in ten seconds, whoever makes them
        /// (ScreenFlashes). A hit that comes while a red picture still fades belongs to it.
        /// </summary>
        private bool RedFlashAllowed()
        {
            if (_damageAlpha > SeeingRules.SmallRed) return true;
            return ScreenFlashes.Ask();
        }

        public void MoneyPopup(int amount)
        {
            _money.Add(new Popup { Amount = amount, Time = 2.2f });
            if (_money.Count > 4) _money.RemoveAt(0);
        }

        public void ShowVehicleName(string name)
        {
            _vehicleName = name;
            _vehicleTime = 3.5f;
        }

        public void FadeTo(float alpha, float duration)
        {
            _fadeTarget = Mathf.Clamp01(alpha);
            _fadeSpeed = duration <= 0.001f ? 1000f : 1f / duration;
            if (duration <= 0.001f) _fade = _fadeTarget;
        }

        public float FadeAlpha { get { return _fade; } }

        /// <summary>One frame of the fade. After the loading the black stays until the world is set out, then the picture comes evenly.</summary>
        private void StepFade(float dt)
        {
            bool loading = Game.State == GameState.Loading || Game.State == GameState.Title;
            _sincePlay = loading ? 0f : _sincePlay + dt;
            _calm = loading ? 0f : FadeRules.CalmAfter(_calm, dt);
            bool scene = loading || (Game.Cam != null && Game.Cam.InCinematic);
            _word = Mathf.MoveTowards(_word, FadeRules.Speaks(_fade, _fadeTarget, _sincePlay, scene) ? 1f : 0f, Mathf.Min(dt, FadeRules.LargestStep) * 3f);
            _dark = FadeRules.Waits(_fade, _fadeTarget, _sincePlay, _calm, scene);
            if (_dark) return;
            _fade = Mathf.MoveTowards(_fade, _fadeTarget, FadeRules.Step(_fade, _fadeTarget, _sincePlay, dt, scene) * _fadeSpeed);
        }

        // ------------------------------------------------------------------ update

        /// <summary>Nothing in this game uses the automatic page layout, so the extra layout round of every page is skipped.</summary>
        private void Start()
        {
            foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (m != null && m.useGUILayout && m.GetType().Namespace == "NeonSyndicate") m.useGUILayout = false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // Two notes at a time are shown; the others keep their full time until it is their turn.
            float seen = _dark ? 0f : dt;
            for (int i = 0, read = 0; i < _notes.Count && read < 2; i++)
            {
                if (Waits(_notes[i])) continue;
                read++;
                _notes[i].Time -= seen;
                if (_notes[i].Time <= 0f) _notes.RemoveAt(i--);
            }
            for (int i = _money.Count - 1; i >= 0; i--)
            {
                _money[i].Time -= seen;
                if (_money[i].Time <= 0f) _money.RemoveAt(i);
            }
            // The words wait through a pause, with the voice in the middle of its line or without one.
            if (!VoicePlayer.Waits && !GameTime.Paused) _subTime -= dt;
            TickWaitingLines(dt);
            if (CalmHud.BannerRuns) _bannerTime -= seen;
            _bigTime -= dt;
            _damageDirTime -= dt;
            _vehicleTime -= dt;
            _districtTime -= seen;
            _objectiveFlash = Mathf.MoveTowards(_objectiveFlash, 0f, dt);
            _damageAlpha = Mathf.MoveTowards(_damageAlpha, 0f, dt * 0.8f);
            StepFade(dt);
            if (_timer > 0f && Game.IsPlaying) _timer = Mathf.Max(0f, _timer - Time.deltaTime);
            _fpsFrames++;
            _fpsTimer += dt;
            if (_fpsTimer >= 0.5f)
            {
                _fps = _fpsFrames / _fpsTimer;
                _fpsFrames = 0;
                _fpsTimer = 0f;
            }
            if (CalmHud.HudKeyTapped()) Hidden = !Hidden;
            if ((GInput.Down(Keys.Help) || Act.HelpChord(_help)) && Game.IsPlaying) TurnHelp();
            if (Game.Player != null && Game.IsPlaying)
            {
                District d = CityLayout.DistrictAt(Game.PlayerPosition);
                WatchZones(d);
                if (d != _lastDistrict)
                {
                    _lastDistrict = d;
                    string name = CityLayout.DistrictName(d);
                    _districtName = name;
                    _districtTime = 4f;
                    GangDef g = TurfSystem.Open ? null : Gangs.ForDistrict(d);
                    if (g != null) _districtName += "\n<size=20><color=#ffb060>" + g.Name + " turf</color></size>";
                    _districtChipName = "<b>" + name + "</b>";
                    _districtChip = _districtChipName + (g != null ? "   <size=17><color=#ffb060>" + g.Name + " turf</color></size>" : "");
                    _districtChipFitW = -1f;
                }
                _underground = WorldBounds.IsUnderground(Game.PlayerPosition);
            }
            else _underground = false;
            UpdateWheel();
            UpdateCombatHud(dt);
            UpdateCalm(dt);
        }

        private float _wheelOpenAt;
        private bool _wheelPointed;

        private void UpdateWheel()
        {
            bool canOpen = Game.IsPlaying && Game.Player != null && !Game.Player.IsDead && !GInput.Broken && (Game.Menus == null || !Game.Menus.IsOpen) && (Game.Phone == null || !Game.Phone.IsOpen);
            bool held = canOpen && Act.WeaponWheelHeld(WheelOpen);
            if (held && !WheelOpen)
            {
                WheelOpen = true;
                _wheelOpenAt = Time.unscaledTime;
                _wheelPointed = false;
                _wheelMouse = Vector2.zero;
                _wheelSlot = SlotIndexOf(Game.Player.Weapons.Current.Slot);
                GInput.GameplayBlocked = true;
                GameTime.Request("wheel", 0.2f);
            }
            else if (!held && WheelOpen)
            {
                WheelOpen = false;
                GInput.GameplayBlocked = false;
                GameTime.Release("wheel");
                // A short tap draws the last gun or puts it away; held, the wheel chooses.
                if (Game.Player != null && !Game.Player.InVehicle && !_wheelPointed && Time.unscaledTime - _wheelOpenAt < PadChords.TapSeconds) Game.Player.ToggleGun();
                else if (_wheelSlot >= 0 && Game.Player != null) SelectWheelSlot(_wheelSlot);
            }
            if (WheelOpen)
            {
                Vector2 raw = GInput.RawMouseDelta;
                _wheelMouse = PadChords.Point(_wheelMouse + raw * 8f, Act.WheelStick, 60f);
                if (_wheelMouse.magnitude > 60f) _wheelMouse = _wheelMouse.normalized * 60f;
                if (_wheelMouse.magnitude > 25f)
                {
                    _wheelPointed = true;
                    float ang = Mathf.Atan2(_wheelMouse.x, _wheelMouse.y) * Mathf.Rad2Deg;
                    _wheelSlot = Mathf.RoundToInt(Mathf.Repeat(ang, 360f) / 45f) % 8;
                }
                float scroll = Act.WheelNext ? 1f : GInput.Scroll;
                if (Mathf.Abs(scroll) > 0.01f && _wheelSlot >= 0)
                {
                    _wheelPointed = true;
                    // Scroll cycles weapons inside the highlighted slot.
                    WeaponSlot slot = WheelSlots[_wheelSlot];
                    Game.Player.Weapons.Inventory.SelectSlot(slot);
                }
            }
        }

        private static readonly WeaponSlot[] WheelSlots =
        {
            WeaponSlot.Handgun, WeaponSlot.SMG, WeaponSlot.Shotgun, WeaponSlot.Rifle, WeaponSlot.Sniper, WeaponSlot.Heavy, WeaponSlot.Throwable, WeaponSlot.Melee
        };

        private static int SlotIndexOf(WeaponSlot s)
        {
            if (s == WeaponSlot.Unarmed) s = WeaponSlot.Melee;
            for (int i = 0; i < WheelSlots.Length; i++) if (WheelSlots[i] == s) return i;
            return 7;
        }

        private void SelectWheelSlot(int i)
        {
            WeaponInventory inv = Game.Player.Weapons.Inventory;
            WeaponSlot slot = WheelSlots[i];
            if (Weapons.Get(inv.Current).Slot == slot || (slot == WeaponSlot.Melee && Weapons.Get(inv.Current).Slot == WeaponSlot.Unarmed)) return;
            WeaponId best = inv.BestInSlot(slot);
            if (best != WeaponId.Fists || slot == WeaponSlot.Melee) inv.Select(best);
        }

        // ------------------------------------------------------------------ drawing

        private void OnGUI()
        {
            if (Game.State == GameState.Loading || Game.State == GameState.Title) { DrawFade(); return; }
            GUI.depth = 10;
            UIKit.BeginScaled();
            float W = UIKit.Width, H = UIKit.Height;
            PlayerController p = Game.Player;
            bool show = !CalmHidden && p != null && (Game.Menus == null || !Game.Menus.IsOpen) && (Game.Cam == null || !Game.Cam.InCinematic);
            if (show && Game.IsPlaying)
            {
                DrawVignettes(W, H, p);
                DrawMinimap(W, H, p);
                DrawTopRight(W, H, p);
                DrawCrosshair(W, H, p);
                DrawPopups(W, H, p);
                DrawCombatHud(W, H, p);
                HudOverlays.DrawAll(W, H);
                DrawPrompts(W, H, p);
                if (WheelOpen) DrawWheel(W, H, p);
                if (_help) DrawHelp(W, H);
            }
            if (!CalmHidden) DrawMessages(W, H);
            CalmFade.Set(1f);
            if (Settings.ShowFps) UIKit.Text(new Rect(W - 140f, H - 30f, 130f, 24f), Mathf.RoundToInt(_fps) + " FPS", 18, Color.white, TextAnchor.MiddleRight);
            if (GInput.Broken)
            {
                UIKit.Rect(new Rect(W * 0.5f - 520f, 40f, 1040f, 110f), new Color(0.6f, 0f, 0f, 0.9f));
                UIKit.Text(new Rect(W * 0.5f - 500f, 50f, 1000f, 90f), GInput.Problem, 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            }
            DrawFade();
            if (_word > 0.01f && _fade > 0.01f && !Hidden) UIKit.Text(new Rect(0f, H * 0.5f - 24f, W, 48f), "The world wakes ...", 30, new Color(0.74f, 0.84f, 1f, 0.8f * _word * _fade), TextAnchor.MiddleCenter);
        }

        private void DrawFade()
        {
            if (_fade <= 0.001f) return;
            Matrix4x4 m = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            UIKit.Rect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, _fade));
            GUI.matrix = m;
        }

        private void DrawVignettes(float W, float H, PlayerController p)
        {
            float hp = p.Health.Health / Mathf.Max(1f, p.Health.MaxHealth);
            float low = hp < 0.3f ? (0.3f - hp) / 0.3f * (0.6f + Mathf.Sin(Time.unscaledTime * 6f) * 0.25f) : 0f;
            float a = SeeingRules.RedAlpha(Settings.HitRed, _damageAlpha, low);
            // Down in a great battle he has to see whom to strike: only a red rim then.
            if (p.Kneels) a = Mathf.Min(a, 0.28f);
            if (a > 0.01f) DrawRed(new Rect(0f, 0f, W, H), a);
            if (Game.Abilities != null && Game.Abilities.ThirdEyeActive) UIKit.Tex(new Rect(0f, 0f, W, H), UIKit.Vignette, new Color(0.2f, 0.9f, 1f, 0.55f));
            DrawVeilVignette(W, H);
            if (WheelOpen) UIKit.Rect(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.35f));
            if (_damageDirTime > 0f && Game.Cam != null)
            {
                Vector3 to = MathUtil.Flat(_damageFrom - Game.Player.transform.position);
                float ang = MathUtil.SignedFlatAngle(Game.Cam.FlatForward, to);
                Vector2 c = new Vector2(W * 0.5f, H * 0.5f);
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, c * UIKit.Scale);
                UIKit.Tex(new Rect(c.x - 40f, c.y - 240f, 80f, 60f), UIKit.Arrow, MarkColors.Enemy(new Color(1f, 0.1f, 0.1f, Mathf.Clamp01(_damageDirTime))));
                GUI.matrix = m;
            }
        }

        private void DrawMinimap(float W, float H, PlayerController p)
        {
            if (CalmHud.On && DrawCompassCalm(W, H, p)) return;
            float mw = 330f, mh = mw * 336f / 512f;
            float x = 36f, y = H - mh - 70f;
            if (UseCrystalCompass04O(p))
            {
                CrystalUi.Panel(new Rect(x - 4f, y - 4f, mw + 8f, mh + 8f + 26f), CrystalUi.Gold, 1f, 0.6f);
                DrawCrystalCompass04O(x, y, mw, mh);
                return;
            }
            DrawMapStone(x, y, mw, mh);
            // North marker.
            if (Game.Cam != null)
            {
                float ang = -Game.Cam.Yaw * Mathf.Deg2Rad;
                Vector2 c = new Vector2(x + mw * 0.5f, y + mh * 0.5f);
                Vector2 n = c + new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang)) * (mh * 0.5f - 12f);
                n.x = Mathf.Clamp(n.x, x + 10f, x + mw - 10f);
                n.y = Mathf.Clamp(n.y, y + 10f, y + mh - 10f);
                CrystalUi.Socket(new Rect(n.x - 12f, n.y - 12f, 24f, 24f), CrystalUi.Gold, 1f);
                UIKit.Text(new Rect(n.x - 12f, n.y - 13f, 24f, 24f), "N", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            }
            // Health, stamina and energy live in the top-left vitals; the selected power sits under the map.
            float by = y + mh + 6f;
            // With bare hands LB and RT are the special of the off hand, so the pad has no button to name here.
            if (Game.Abilities != null && Game.Abilities.AnyUnlocked && !(Act.Bare && Pad.Connected && Pad.LastUsed))
            {
                Spell s = Abilities.Spells[Game.Abilities.Selected];
                float cd = Game.Abilities.CooldownOf(Game.Abilities.Selected);
                string key = Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.LB) + "+" + Pad.Tag(PadButton.RT) + " " : "[B] ";
                string txt = key + s.Name + (cd > 0f ? "  " + cd.ToString("0.0") + "s" : "");
                UIKit.Text(new Rect(x, by, mw, 20f), txt, 16, cd > 0f ? new Color(0.7f, 0.7f, 0.7f) : s.Color, TextAnchor.UpperLeft);
            }
            if (Game.Abilities != null && Game.Abilities.ThirdEyeUnlocked)
            {
                string key = Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.LB) + "+" + Pad.Tag(PadButton.RB) + " " : "[Caps] ";
                UIKit.Text(new Rect(x, by, mw, 20f), key + "Third Eye", 16, Game.Abilities.ThirdEyeActive ? UIKit.Cyan : new Color(0.8f, 0.8f, 0.8f), TextAnchor.UpperRight);
            }
            // GPS distance.
            if (Game.Gps != null && Game.Gps.HasTarget)
            {
                float d = Game.Gps.DistanceToTarget;
                string ds = d >= 1000f ? (d / 1000f).ToString("0.0") + " km" : Mathf.RoundToInt(d) + " m";
                // Inside the cut corners of the frame.
                UIKit.Text(new Rect(x + 40f, y + 6f, mw - 80f, 22f), ds, 17, Game.Gps.HasMissionTarget ? UIKit.Gold : new Color(0.8f, 0.6f, 1f), TextAnchor.UpperRight, FontStyle.Bold);
            }
            // Time of day and weather.
            if (Game.Atmo != null) UIKit.Text(new Rect(x + 40f, y + 6f, 200f, 22f), Game.Atmo.ClockText, 17, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
        }

        private void DrawTopRight(float W, float H, PlayerController p)
        {
            if (CalmHud.On) { DrawTopRightCalm(W, H, p); return; }
            float x = W - 40f;
            float y = 30f;
            // The Wardens' hunt as five lanterns.
            if (Game.Wanted != null)
            {
                int stars = Game.Wanted.Stars;
                UIKit.Stars(x, y, 38f, stars, Game.Wanted.Flashing, stars > 0 ? 1f : 0.6f);
                y += 46f;
            }
            // Money.
            if (Game.Economy != null)
            {
                string money = MathUtil.Money(Mathf.RoundToInt(Game.Economy.DisplayMoney));
                UIKit.Text(new Rect(x - 400f, y, 400f, 44f), money, 38, CrystalUi.Gold, TextAnchor.UpperRight, FontStyle.Bold);
                y += 46f;
                float py = y;
                foreach (Popup pop in _money)
                {
                    float a = Mathf.Clamp01(pop.Time);
                    string s = (pop.Amount >= 0 ? "+" : "-") + MathUtil.Money(Mathf.Abs(pop.Amount)).Replace("-", "");
                    UIKit.Text(new Rect(x - 400f, py, 400f, 30f), s, 26, pop.Amount >= 0 ? new Color(1f, 0.90f, 0.62f, a) : new Color(1f, 0.4f, 0.4f, a), TextAnchor.UpperRight, FontStyle.Bold);
                    py += 28f;
                }
                y = Mathf.Max(y, py);
            }
            // Weapon.
            WeaponController wc = p.Weapons;
            WeaponDef d = wc.Current;
            UIKit.Rect(new Rect(x - 300f, y + 4f, 300f, 64f), new Color(0f, 0f, 0f, 0.45f));
            UIKit.Text(new Rect(x - 290f, y + 8f, 280f, 28f), d.Name, 24, LootArmory.NameColor(d, Color.white), TextAnchor.UpperRight, FontStyle.Bold);
            string ammo;
            if (!d.UsesAmmo) ammo = LootArmory.HeatText(wc) ?? Weapons.SlotName(d.Slot);
            else if (d.ClipSize > 0) ammo = wc.Inventory.Clip[(int)d.Id] + " / " + wc.Inventory.Reserve(d.Id);
            else ammo = wc.Inventory.Ammo[(int)d.Ammo].ToString();
            if (wc.Reloading) ammo = "Reloading...";
            UIKit.Text(new Rect(x - 290f, y + 36f, 280f, 26f), ammo, 22, wc.Reloading ? UIKit.Gold : new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperRight);
            y += 76f;
            if (Game.CrystalCombat != null && !p.InVehicle) y += Game.CrystalCombat.DrawChargeHud(x - 300f, y, 300f);
            // Timer and counter.
            if (_timer >= 0f)
            {
                int t = Mathf.CeilToInt(_timer);
                string ts = (t / 60) + ":" + (t % 60).ToString("00");
                CrystalUi.Panel(new Rect(x - 300f, y, 300f, 42f), CrystalUi.Gold, 0.9f, 0.55f);
                UIKit.Text(new Rect(x - 286f, y + 6f, 140f, 30f), string.IsNullOrEmpty(_timerLabel) ? "TIME" : _timerLabel, 20, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Text(new Rect(x - 150f, y + 2f, 140f, 36f), ts, 32, _timer < 15f && (Mathf.FloorToInt(Time.unscaledTime * 2f) & 1) == 0 ? new Color(1f, 0.3f, 0.3f) : Color.white, TextAnchor.UpperRight, FontStyle.Bold);
                y += 48f;
            }
            if (!string.IsNullOrEmpty(_counterLabel))
            {
                CrystalUi.Panel(new Rect(x - 300f, y, 300f, 42f), CrystalUi.Gold, 0.9f, 0.55f);
                UIKit.Text(new Rect(x - 286f, y + 6f, 190f, 30f), _counterLabel, 20, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Text(new Rect(x - 150f, y + 2f, 140f, 36f), _counterA + " / " + _counterB, 30, UIKit.Gold, TextAnchor.UpperRight, FontStyle.Bold);
            }
        }

        private void DrawCrosshair(float W, float H, PlayerController p)
        {
            if (p.InVehicle && !p.Aiming) return;
            if (Game.Cam != null && Game.Cam.ScopeActive)
            {
                DrawScope(W, H);
                return;
            }
            if (Act.FarAimHeld)
            {
                DrawFarCross(W, H, p);
                return;
            }
            WeaponDef d = p.Weapons.Current;
            bool gun = d.IsGun || d.Fire == FireKind.Throw;
            if (!gun && !p.Aiming) return;
            if (!p.Aiming && !p.AimingDownSights && !p.ShowsCoverAim) return;
            Vector2 c = new Vector2(W * 0.5f, H * 0.5f);
            bool enemy = p.AimTarget != null && (p.AimTarget.IsHostileTo() || (p.AimTarget.Team != null && p.AimTarget.Team.Team == NeonSyndicate.Team.Police));
            Color col = enemy ? MarkColors.Enemy(new Color(1f, 0.25f, 0.25f)) : (p.AimTarget != null ? MarkColors.Friend(new Color(1f, 0.85f, 0.4f)) : Color.white);
            float spread = !d.IsGun ? 0f : p.ShowsCoverAim ? p.CoverAimSpread : p.Weapons.CurrentSpread(p.AimingDownSights, p.FlatVelocity.magnitude, p.Crouched);
            // The gap is the true edge of the spread at this view angle.
            float gap = 4f + GunFeelRules.ConePixels(spread, H, Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam.fieldOfView : 60f);
            UIKit.Tex(new Rect(c.x - 3f, c.y - 3f, 6f, 6f), UIKit.Circle, col);
            if (d.IsGun)
            {
                UIKit.Rect(new Rect(c.x - gap - 10f, c.y - 1f, 10f, 2f), col);
                UIKit.Rect(new Rect(c.x + gap, c.y - 1f, 10f, 2f), col);
                UIKit.Rect(new Rect(c.x - 1f, c.y - gap - 10f, 2f, 10f), col);
                UIKit.Rect(new Rect(c.x - 1f, c.y + gap, 2f, 10f), col);
            }
            if (p.AimTarget != null && !p.AimTarget.IsDead && enemy)
            {
                float hp = p.AimTarget.Health.Health / Mathf.Max(1f, p.AimTarget.Health.MaxHealth);
                UIKit.Bar(new Rect(c.x - 30f, c.y + 28f, 60f, 5f), hp, MarkColors.Enemy(new Color(1f, 0.3f, 0.3f)), new Color(0f, 0f, 0f, 0.6f));
            }
        }

        private void DrawScope(float W, float H)
        {
            float size = H * 0.92f;
            Rect r = new Rect(W * 0.5f - size * 0.5f, H * 0.5f - size * 0.5f, size, size);
            UIKit.Rect(new Rect(0f, 0f, r.x + 2f, H), Color.black);
            UIKit.Rect(new Rect(r.xMax - 2f, 0f, W - r.xMax + 2f, H), Color.black);
            UIKit.Tex(r, UIKit.Vignette, new Color(0f, 0f, 0f, 0.9f));
            UIKit.Tex(new Rect(r.x - size * 0.02f, r.y - size * 0.02f, size * 1.04f, size * 1.04f), UIKit.Ring, Color.black);
            UIKit.Rect(new Rect(r.x + size * 0.05f, H * 0.5f - 1f, size * 0.9f, 2f), new Color(0f, 0f, 0f, 0.85f));
            UIKit.Rect(new Rect(W * 0.5f - 1f, r.y + size * 0.05f, 2f, size * 0.9f), new Color(0f, 0f, 0f, 0.85f));
            UIKit.Tex(new Rect(W * 0.5f - 3f, H * 0.5f - 3f, 6f, 6f), UIKit.Circle, new Color(1f, 0.2f, 0.2f));
            UIKit.Text(new Rect(W * 0.5f + 20f, H * 0.5f + 20f, 300f, 30f), "Scroll to zoom", 18, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft);
        }

        private void DrawPopups(float W, float H, PlayerController p)
        {
            float x = W - 40f;
            float y = H - 60f;
            // Speedometer.
            if (p.InVehicle && Settings.ShowSpeedometer)
            {
                Vehicle v = p.CurrentVehicle;
                int mph = Mathf.RoundToInt(Mathf.Abs(v.ForwardSpeed) * 2.23694f);
                UIKit.Text(new Rect(x - 300f, y - 70f, 300f, 64f), mph.ToString(), 60, Color.white, TextAnchor.LowerRight, FontStyle.Bold);
                string gear = v.Gear < 0 ? "R" : (v.Speed < 0.5f ? "N" : v.Gear.ToString());
                UIKit.Text(new Rect(x - 300f, y - 8f, 300f, 26f), "SPEED   " + gear + (v.NitroCharges > 0 ? "   FLARE x" + v.NitroCharges : ""), 20, new Color(0.8f, 0.8f, 0.8f), TextAnchor.UpperRight, FontStyle.Bold);
                float h = v.Health / v.Def.Health;
                UIKit.Bar(new Rect(x - 180f, y + 18f, 180f, 6f), h, h < 0.3f ? new Color(1f, 0.3f, 0.2f) : new Color(0.9f, 0.9f, 0.9f), new Color(0f, 0f, 0f, 0.5f));
                y -= 110f;
            }
            if (_vehicleTime > 0f && !string.IsNullOrEmpty(_vehicleName))
            {
                float a = Mathf.Clamp01(_vehicleTime);
                UIKit.Text(new Rect(x - 600f, y - 40f, 600f, 40f), _vehicleName, 34, new Color(0.4f, 0.95f, 1f, a), TextAnchor.LowerRight, FontStyle.Bold);
                y -= 46f;
            }
            if (_districtTime > 0f && !string.IsNullOrEmpty(_districtName) && !HeartfallSystem.Running)
            {
                float a = Mathf.Clamp01(_districtTime);
                // Above the speedometer in a vehicle (as before). On foot (or with the speedometer off) the two large lines
                // used to print over the Lumen readout: one line in its own slot instead (HudLayout04E), and none while an
                // objective or a subtitle holds the bottom of the screen.
                if (p.InVehicle && Settings.ShowSpeedometer)
                    UIKit.Text(new Rect(x - 600f, y - 70f, 600f, 70f), _districtName, 34, new Color(1f, 1f, 1f, a), TextAnchor.LowerRight, FontStyle.Bold, true, true);
                else if (string.IsNullOrEmpty(_objective) && _subTime <= 0f)
                    DrawDistrictChip(W, H, a);
            }
            // Radio.
            if (CalmHud.TopFree && Game.Radio != null && Game.Radio.ShowTimer > 0f && p.InVehicle && !string.IsNullOrEmpty(Game.Radio.NowPlaying))
            {
                float a = Mathf.Clamp01(Game.Radio.ShowTimer);
                UIKit.Text(new Rect(W * 0.5f - 500f, 30f, 1000f, 70f), Game.Radio.NowPlaying, 24, new Color(1f, 0.85f, 0.4f, a), TextAnchor.UpperCenter, FontStyle.Bold, true, true);
            }
            // Arrest bar.
            if (Game.Police != null && Game.Police.ArrestProgress > 0.01f)
            {
                UIKit.Text(new Rect(W * 0.5f - 200f, H * 0.62f - 34f, 400f, 30f), "THE WARDENS ARE BINDING YOU. MOVE!", 24, CrystalUi.WardenBlue, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Bar(new Rect(W * 0.5f - 150f, H * 0.62f, 300f, 10f), Game.Police.ArrestProgress, CrystalUi.WardenBlue, new Color(0f, 0f, 0f, 0.6f));
            }
            if (_progressFrame >= Time.frameCount - 1 && !string.IsNullOrEmpty(_progressLabel))
            {
                UIKit.Text(new Rect(W * 0.5f - 300f, H * 0.66f - 34f, 600f, 30f), _progressLabel, 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Bar(new Rect(W * 0.5f - 160f, H * 0.66f, 320f, 10f), _progress, UIKit.Gold, new Color(0f, 0f, 0f, 0.6f));
            }
        }

        /// <summary>
        /// 04E: the district name on foot as one right-aligned line in its HudLayout04E slot (the name, then the turf in
        /// small type). The font steps down for a long line, and the turf is dropped when even the smallest size is too wide.
        /// </summary>
        private void DrawDistrictChip(float W, float H, float a)
        {
            Rect r = HudLayout04E.DistrictChipFoot(W, H);
            if (_districtChipFitW != r.width)
            {
                _districtChipFitW = r.width;
                float avail = r.width - 16f;
                float full = UIKit.Measure(_districtChip, 24, FontStyle.Bold).x;
                _districtChipText = _districtChip;
                _districtChipSize = HudLayout04E.FitFontSize(full, avail, 24, 16);
                if (full * _districtChipSize / 24f > avail)
                {
                    _districtChipText = _districtChipName;
                    _districtChipSize = HudLayout04E.FitFontSize(UIKit.Measure(_districtChipName, 24, FontStyle.Bold).x, avail, 24, 16);
                }
            }
            CrystalUi.Panel(r, CrystalUi.Pale, 0.8f * a, 0.45f);
            UIKit.Text(new Rect(r.x + 8f, r.y, r.width - 16f, r.height), _districtChipText, _districtChipSize, new Color(1f, 1f, 1f, a), TextAnchor.MiddleRight, FontStyle.Bold, true, false);
        }

        private void DrawPrompts(float W, float H, PlayerController p)
        {
            if (CalmHud.On) { DrawPromptsCalm(W, H, p); return; }
            List<string> lines = new List<string>();
            if (p.Focus != null && !p.InVehicle) lines.Add(GInput.Prompt(p.Focus.CurrentPrompt));
            else if (p.EnterCandidate != null && !p.InVehicle && !p.Entering)
            {
                Vehicle v = p.EnterCandidate;
                string verb = v.Driver != null && !v.Driver.IsPlayer ? "take the " : v.Def.IsBike ? "ride the " : "enter the ";
                lines.Add(GInput.Prompt("Press F to " + verb + v.Def.Name));
            }
            else if (!p.InVehicle)
            {
                string why = Interactable.ReasonNear(p.transform.position, false);
                if (why.Length > 0) lines.Add(why);
            }
            int read = 0;
            foreach (Note n in _notes)
            {
                if (Waits(n)) continue;
                lines.Add(GInput.Prompt(n.Text));
                if (++read >= 2) break;
            }
            // Contextual prompts sit low in the centre, clear of the vitals and the minimap. 04E: underground on foot they
            // start under the Underheart heat row, which owns the top of this column there (HudLayout04E.PromptsTop).
            float y = HudLayout04E.PromptsTop(H, _underground && !p.InVehicle);
            foreach (string line in lines)
            {
                Vector2 size = UIKit.Measure(line, 22);
                float w = Mathf.Min(760f, size.x + 40f);
                float h = Mathf.Max(44f, Mathf.Ceil(size.x / 720f) * 28f + 16f);
                Rect r = new Rect(W * 0.5f - w * 0.5f, y, w, h);
                CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.62f), new Color(0.6f, 0.45f, 1f, 0.9f));
                UIKit.Text(new Rect(r.x + 20f, r.y + 8f, w - 40f, h - 16f), line, 22, Color.white, TextAnchor.UpperCenter, FontStyle.Normal, false, true);
                y += h + 6f;
            }
        }

        private void DrawMessages(float W, float H)
        {
            // Big center messages (FLATLINED, CUFFED, MISSION COMPLETE).
            CalmFade.Set(CalmHud.BigAlpha);
            if (CalmHud.On) DrawCalmBig(W, H);
            else if (_bigTime > 0f && !string.IsNullOrEmpty(_bigText))
            {
                float a = Mathf.Clamp01(_bigTime * 1.5f);
                CrystalUi.Plate(new Rect(W * 0.14f, H * 0.36f, W * 0.72f, 150f), new Color(0f, 0f, 0f, 0.6f * a), new Color(_bigColor.r, _bigColor.g, _bigColor.b, a));
                UIKit.Text(new Rect(0f, H * 0.36f + 10f, W, 90f), _bigText, 84, new Color(_bigColor.r, _bigColor.g, _bigColor.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
                if (!string.IsNullOrEmpty(_bigSub)) UIKit.Text(new Rect(0f, H * 0.36f + 96f, W, 44f), _bigSub, 30, new Color(1f, 1f, 1f, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            // Banners (achievements, unique stunts, chapter titles).
            CalmFade.Set(CalmHud.BannerAlpha);
            if (CalmHud.On) DrawCalmBanner(W, H);
            else if (_bannerTime > 0f && !string.IsNullOrEmpty(_bannerTitle))
            {
                float t = _bannerMax - _bannerTime;
                float a = Mathf.Clamp01(Mathf.Min(t * 3f, _bannerTime * 1.5f));
                float y = H * 0.18f;
                UIKit.Text(new Rect(0f, y, W, 60f), _bannerTitle, 50, new Color(_bannerColor.r, _bannerColor.g, _bannerColor.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
                if (!string.IsNullOrEmpty(_bannerSub)) UIKit.Text(new Rect(W * 0.15f, y + 58f, W * 0.7f, 60f), _bannerSub, 26, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            }
            CalmFade.Set(1f);
            if (!Game.IsPlaying && Game.State != GameState.Wasted && Game.State != GameState.Busted && Game.State != GameState.Cutscene) return;
            // Objective.
            float sy = H - 150f;
            _saidTop = 0f;
            if (_subTime > 0f && !string.IsNullOrEmpty(_subLine))
            {
                string speaker = string.IsNullOrEmpty(_subSpeaker) ? "" : "<color=#ffd24d>" + _subSpeaker + ":</color> ";
                int font04L = Mathf.RoundToInt(28f * Settings.SubtitleScale04L);
                float width04L = CalmHud.SubtitleWidth(W);
                float rows04L = Mathf.Ceil((_subLine.Length + (_subSpeaker == null ? 0 : _subSpeaker.Length) + 2f)
                    / Mathf.Max(12f, width04L / (font04L * .56f)));
                float height04L = Mathf.Clamp((rows04L + .5f) * font04L * 1.3f, 64f, 230f);
                sy = H - CalmHud.SaidFloor - height04L;
                _saidTop = sy - 8f;
                _saidWas = _saidTop;
                _saidFrame = Time.frameCount;
                CrystalUi.Panel(new Rect(W * .5f - width04L * .5f - 12f, sy - 8f, width04L + 24f, height04L + 16f), CrystalUi.Gold, .85f, .78f);
                UIKit.Text(new Rect(W * .5f - width04L * .5f, sy, width04L, height04L), speaker + _subLine, font04L, Color.white, TextAnchor.UpperCenter, FontStyle.Bold, true, true);
                sy -= 64f;
            }
            if (!string.IsNullOrEmpty(_objective))
            {
                _saidTop = sy - 10f;
                if (CalmHud.On) { _saidTop = DrawCalmGoal(W, sy); return; }
                Color oc = Color.Lerp(Color.white, UIKit.Gold, _objectiveFlash);
                UIKit.Text(new Rect(W * 0.15f, sy - 10f, W * 0.7f, 50f), _objective, 28, oc, TextAnchor.LowerCenter, FontStyle.Bold, true, true);
            }
        }

        private void DrawWheel(float W, float H, PlayerController p)
        {
            Vector2 c = new Vector2(W * 0.5f, H * 0.5f);
            float radius = 250f;
            WeaponInventory inv = p.Weapons.Inventory;
            UIKit.Tex(new Rect(c.x - radius - 90f, c.y - radius - 90f, (radius + 90f) * 2f, (radius + 90f) * 2f), UIKit.Circle, new Color(0f, 0f, 0f, 0.55f));
            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f * Mathf.Deg2Rad;
                Vector2 pos = c + new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang)) * radius;
                WeaponSlot slot = WheelSlots[i];
                List<WeaponId> list = inv.InSlot(slot);
                WeaponId best = inv.BestInSlot(slot);
                bool has = list.Count > 0 && (slot == WeaponSlot.Melee || best != WeaponId.Fists);
                bool sel = i == _wheelSlot;
                Rect r = new Rect(pos.x - 95f, pos.y - 48f, 190f, 96f);
                UIKit.Rect(r, sel ? new Color(1f, 0.82f, 0.3f, 0.9f) : new Color(0.1f, 0.1f, 0.12f, has ? 0.85f : 0.45f));
                UIKit.Text(new Rect(r.x, r.y + 6f, r.width, 22f), Weapons.SlotName(slot), 18, sel ? Color.black : new Color(0.75f, 0.75f, 0.75f), TextAnchor.UpperCenter, FontStyle.Bold, !sel);
                if (has)
                {
                    WeaponId show = Weapons.Get(inv.Current).Slot == slot ? inv.Current : best;
                    WeaponDef d = Weapons.Get(show);
                    UIKit.Text(new Rect(r.x + 4f, r.y + 30f, r.width - 8f, 30f), d.Name, 20, sel ? Color.black : LootArmory.NameColor(d, Color.white), TextAnchor.UpperCenter, FontStyle.Bold, !sel, true);
                    if (d.UsesAmmo) UIKit.Text(new Rect(r.x, r.y + 66f, r.width, 24f), inv.TotalAmmo(show).ToString(), 18, sel ? Color.black : UIKit.Gold, TextAnchor.UpperCenter, FontStyle.Normal, !sel);
                    if (list.Count > 1) UIKit.Text(new Rect(r.x, r.y + 66f, r.width - 8f, 24f), "+" + (list.Count - 1), 16, sel ? Color.black : Color.white, TextAnchor.UpperRight, FontStyle.Normal, !sel);
                }
                else UIKit.Text(new Rect(r.x, r.y + 40f, r.width, 30f), "Empty", 18, new Color(0.5f, 0.5f, 0.5f), TextAnchor.UpperCenter);
            }
            WeaponDef cur = p.Weapons.Current;
            UIKit.Text(new Rect(c.x - 200f, c.y - 40f, 400f, 40f), cur.Name, 30, LootArmory.NameColor(cur, Color.white), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(c.x - 220f, c.y, 440f, 60f), cur.Blurb, 18, new Color(0.8f, 0.8f, 0.8f), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
            UIKit.Text(new Rect(c.x - 300f, c.y + radius + 70f, 600f, 30f), WheelHint(), 18, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperCenter);
        }
    }
}
