using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The calm screen at run time. Hud reads the situation into Facts once per frame, Step turns it into one visibility per
    /// block (CalmRules), and gives every message its turn (CalmSlot), so two never lie on top of each other. The drawing
    /// code asks with Part(block) before it draws. With the setting "Screen: Full" everything is drawn as it always was.
    /// </summary>
    public static partial class CalmHud
    {
        private const string Pref = "NSLV_screen_mode";
        private static int _mode = -1;

        /// <summary>The situation, read by Hud once per frame.</summary>
        public static readonly CalmFacts Facts = new CalmFacts();

        // The members of the four places that only one message may use at a time, by importance.
        private const int MidBig = 0, MidPhase = 1, MidBanner = 2;
        private const int RightPickup = 0, RightGear = 1, RightToast = 2, RightSite = 3, RightCard = 4;
        private const int LowLink = 0, LowPrompt = 1, LowChain = 2;
        private const int FootCover = 0, FootTravel = 1, FootLine = 2, FootWarn = 3;
        private static readonly CalmSlot Middle = new CalmSlot(3), Right = new CalmSlot(5), Low = new CalmSlot(3), Foot = new CalmSlot(4);

        private static readonly CalmFader[] _faders = new CalmFader[(int)CalmBlock.Count];
        private static CalmKey _key;
        private static float _drop, _foot, _sinceCard = 999f, _sinceFight, _played, _afterMenu, _forceUntil;
        private static bool _menuWasOpen;
        private static int _toastFrame = -99;

        /// <summary>Where the row of Strain icons begins: beside the tonics, under the bars that show now (HUD units).</summary>
        internal static float StrainLeft = 40f, StrainTop = 60f;

        // ------------------------------------------------------------------ the setting

        /// <summary>The setting "Screen" (pause, SETTINGS, General). Calm is the default; kept in PlayerPrefs, never in a save.</summary>
        public static ScreenMode Mode
        {
            get
            {
                if (_mode < 0) _mode = Mathf.Clamp(PlayerPrefs.GetInt(Pref, (int)ScreenMode.Calm), 0, 1);
                return (ScreenMode)_mode;
            }
            set
            {
                _mode = (int)value;
                PlayerPrefs.SetInt(Pref, _mode);
            }
        }

        /// <summary>True for the calm screen.</summary>
        public static bool On { get { return Mode == ScreenMode.Calm; } }

        /// <summary>Back to the default.</summary>
        public static void ResetSetting() { Mode = ScreenMode.Calm; }

        /// <summary>The button on the General page of the settings (mouse, keys and controller through UIKit).</summary>
        public static void SettingButton(Rect r)
        {
            if (UIKit.Button(r, "Screen: " + (On ? "Calm" : "Full"), On, 20)) Mode = On ? ScreenMode.Full : ScreenMode.Calm;
        }

        /// <summary>Everything as after a fresh start (called by GameExtras.ResetStatics). It also resets CalmFade.</summary>
        public static void ResetStatics()
        {
            _mode = -1;
            Facts.Quiet();
            Facts.Slim = Facts.HasPet = Facts.HasGadget = false;
            Middle.Clear();
            Right.Clear();
            Low.Clear();
            Foot.Clear();
            for (int i = 0; i < _faders.Length; i++) _faders[i] = default(CalmFader);
            _key = default(CalmKey);
            _drop = 0f;
            _foot = 0f;
            _sinceCard = 999f;
            _sinceFight = 0f;
            _played = 0f;
            _afterMenu = 0f;
            _forceUntil = 0f;
            _menuWasOpen = false;
            _toastFrame = -99;
            _card = 1f;
            StrainLeft = 40f;
            StrainTop = 60f;
            _overlays.Clear();
            _site = null;
            CalmFade.ResetStatics();
        }

        // ------------------------------------------------------------------ keys and time

        /// <summary>True when the HUD key should hide or show the whole HUD: at once in the full screen, after a short tap in the calm one (holding it shows everything).</summary>
        public static bool HudKeyTapped()
        {
            if (!On) return GInput.Down(Keys.HideHud);
            return _key.Step(GInput.Held(Keys.HideHud), Time.unscaledDeltaTime);
        }

        /// <summary>The HUD key is held: everything shows, also a HUD that was hidden with it.</summary>
        internal static bool HudKeyHeld { get { return On && _key.Holding; } }

        /// <summary>The player asks for everything: the HUD key or the map key held, the phone open, or a menu that has just closed.</summary>
        internal static bool AskedForAll()
        {
            if (_key.Holding || _afterMenu > 0f || GInput.Held(Keys.Map)) return true;
            if (Game.Phone != null && Game.Phone.IsOpen) return true;
            // With LB or LT the same button opens the weapon wheel or the help.
            if (!Pad.Connected || Pad.Held(PadButton.LB) || Pad.Held(PadButton.LT)) return false;
            return Pad.Held(PadButton.Select) || Pad.Held(PadButton.Touchpad);
        }

        /// <summary>The pause menu, a shop or the map is open.</summary>
        internal static bool MenuOpen { get { return Game.Menus != null && Game.Menus.IsOpen; } }

        /// <summary>True while a debug command holds a made-up situation.</summary>
        internal static bool Forced { get { return Time.unscaledTime < _forceUntil; } }

        /// <summary>Debug: keeps the situation that was written into Facts for some seconds.</summary>
        internal static void Force(float seconds) { _forceUntil = Time.unscaledTime + seconds; }

        // ------------------------------------------------------------------ once per frame

        /// <summary>
        /// Turns the situation into visibilities. big, banner, gear and prompt say what the main HUD has to show; the
        /// overlays tell for themselves.
        /// </summary>
        internal static void Step(float dt, bool big, bool banner, bool gear, bool prompt, bool warn)
        {
            bool menu = MenuOpen;
            if (_menuWasOpen && !menu) _afterMenu = 1.5f;
            else if (!menu) _afterMenu -= dt;
            _menuWasOpen = menu;
            _played = Game.State == GameState.Title || Game.State == GameState.Loading ? 0f : _played + dt;
            _sinceCard += dt;
            _sinceFight = Facts.Busy ? _sinceFight + dt : 0f;
            Facts.Fusion = Shows(Role.Fusion);
            for (int i = 0; i < _faders.Length; i++) _faders[i].Step(CalmRules.Want((CalmBlock)i, Facts), dt, Facts.Held);
            _drop = Mathf.MoveTowards(_drop, Facts.Slim ? 1f : 0f, dt / CalmRules.FadeSeconds);

            Middle.Step(Bit(MidBig, big) | Bit(MidPhase, CombatBannerH8S.Showing) | Bit(MidBanner, banner && !menu), dt);
            Overlay before = _site, site = PickSite();
            if (site != null && site != before) Facts.Note(CalmBlock.SiteHint);
            Right.Step(Bit(RightPickup, Facts.Pickup) | Bit(RightGear, gear) | Bit(RightToast, Time.frameCount - _toastFrame <= 2) | Bit(RightSite, site != null && Alpha(CalmBlock.SiteHint) > 0f) | Bit(RightCard, MoveBook.Busy || NextStepSystem.CardShows), dt);
            Low.Step(Bit(LowLink, Shows(Role.Link)) | Bit(LowPrompt, prompt) | Bit(LowChain, Shows(Role.Chain)), dt);
            Foot.Step(Bit(FootCover, Facts.InCover) | Bit(FootTravel, Shows(Role.Travel)) | Bit(FootLine, Shows(Role.Line)) | Bit(FootWarn, warn), dt);
            float foot = Foot.Holder < 0 ? 0f : Foot.Holder == FootCover && Facts.CoverHint ? CalmLayout.TallFoot : 1f;
            _foot = Mathf.MoveTowards(_foot, GauntletPanel ? Mathf.Max(foot, CalmLayout.TallFoot) : foot, dt / CalmRules.FadeSeconds);
            StepOverlays(dt);
        }

        private static int Bit(int member, bool yes) { return yes ? 1 << member : 0; }

        // ------------------------------------------------------------------ asked by the drawing code

        /// <summary>How visible this block is now (always 1 with the full screen).</summary>
        public static float Alpha(CalmBlock b) { return On ? _faders[(int)b].Alpha : 1f; }

        /// <summary>What is drawn from here on belongs to this block. End with Part(CalmBlock.World).</summary>
        public static void Part(CalmBlock b) { CalmFade.Set(Alpha(b)); }

        /// <summary>A box of the left column at its place: lower while the slim compass is up.</summary>
        public static Rect Down(Rect r)
        {
            return On && _drop > 0f ? CalmLayout.Down(r, CalmLayout.Drop(UIKit.Width, UIKit.Height) * _drop) : r;
        }

        /// <summary>How far the left column has come down, in HUD units.</summary>
        internal static float DropNow { get { return On ? CalmLayout.Drop(UIKit.Width, UIKit.Height) * _drop : 0f; } }

        // The turn each kind of message has now, 0 to 1 (always 1 with the full screen).
        internal static float BigAlpha { get { return On ? Middle.Alpha(MidBig) : 1f; } }
        internal static float BannerAlpha { get { return On ? Middle.Alpha(MidBanner) : 1f; } }
        /// <summary>A banner's time runs only while it can be read.</summary>
        internal static bool BannerRuns { get { return !On || Middle.Alpha(MidBanner) > 0.5f; } }
        internal static float GearAlpha { get { return On ? Right.Alpha(RightGear) : 1f; } }
        internal static float PromptAlpha { get { return On ? Low.Alpha(LowPrompt) : 1f; } }
        internal static float WarnAlpha { get { return On ? Foot.Alpha(FootWarn) : 1f; } }

        /// <summary>The time of a gear card runs only while it can be read.</summary>
        internal static float GearClock { get { return !On || Right.Alpha(RightGear) > 0.5f ? 1f : 0f; } }
        /// <summary>The strip at the very top is free for the name of a song (not in a chase).</summary>
        internal static bool TopFree { get { return !On || (!Facts.Busy && !Shows(Role.War) && !Shows(Role.Home)); } }
        /// <summary>The box in the lower middle is in use.</summary>
        internal static bool LowTaken { get { return Low.Holder >= 0; } }
        /// <summary>A faction says how it stands to the player now.</summary>
        internal static bool StandingShows { get { return Shows(Role.Standing); } }
        /// <summary>A boss warns of a blow, or is open for a moment.</summary>
        internal static bool TellShows { get { return Shows(Role.Tell); } }

        /// <summary>The messages of the bestiary share the right side: under the weapon card, and one kind of thing at a time.</summary>
        internal static float OpenToasts(float normal, int count)
        {
            if (!On) return normal;
            if (count > 0) _toastFrame = Time.frameCount;
            CalmFade.Set(Right.Alpha(RightToast));
            return Game.Hud != null ? Mathf.Max(normal, Game.Hud.CalmRightEnd + 8f) : normal;
        }

        /// <summary>The box of a hint about a place nearby.</summary>
        internal static Rect Site(Rect r) { return On ? CalmLayout.Site(r, UIKit.Height, Alpha(CalmBlock.Gadgets), Facts.Vehicle) : r; }

        /// <summary>The card that says whose street this is may show: nothing else uses the strip at the top. Until then its time stands still.</summary>
        internal static bool LandMay
        {
            get { return !On || (Middle.Holder < 0 && !Shows(Role.Home) && !Shows(Role.War) && !Shows(Role.Search) && !Shows(Role.Event) && !Shows(Role.Place)); }
        }

        /// <summary>The place of that card.</summary>
        internal static Rect Land(Rect r) { return On ? CalmLayout.Land(UIKit.Width) : r; }

        /// <summary>The bar of a boss's warning, above the boss's name.</summary>
        internal static float TellTop(float normal) { return On && Game.Hud != null ? Game.Hud.CalmTellTop(normal) : normal; }

        /// <summary>The place of a Strain icon: in the row of the tonics.</summary>
        internal static Rect StrainIcon(int i) { return new Rect(StrainLeft + i * 26f, StrainTop, 22f, 22f); }

        /// <summary>How wide a line of the pet may be: it stays in its column.</summary>
        internal static float PetLine(float normal) { return On ? Mathf.Min(normal, CalmLayout.ColumnRight - HudLayout04E.MinimapX) : normal; }

        // Sizes that give way in the calm screen.
        internal static float SaidFloor { get { return On ? CalmLayout.SaidFloor(_foot) : 72f; } }
        internal static float FootTall { get { return _foot; } }

        /// <summary>The panel with the two gauntlets and the four quick powers stands at the bottom of the screen: nothing else goes there.</summary>
        internal static bool GauntletPanel { get { return On && Act.Bare && Alpha(CalmBlock.ArmIcon) > 0.02f; } }
        internal static float SubtitleWidth(float w) { return On ? CalmLayout.SubtitleWidth(w, Facts.Vehicle) : w * 0.6f; }
        internal static float BossWidth(float w) { return On ? CalmLayout.BossWidth(w, Facts.Vehicle) : Mathf.Min(900f, w * 0.55f); }
        internal static int MaxCallouts { get { return On ? CalmLayout.MaxCallouts : HudLayout04E.MaxCallouts; } }

        /// <summary>The top of the box in the lower middle (the pet's link prompt): where it was, or above a boss bar and a long subtitle.</summary>
        internal static float LowTop(float normal, float height) { return On && Game.Hud != null ? Game.Hud.CalmLowTop(height) : normal; }

        // ------------------------------------------------------------------ move cards

        /// <summary>True when a new move card may open now.</summary>
        internal static bool CardMay()
        {
            // The card of a new area has the place, and the next move card keeps its distance to it.
            if (NextStepSystem.CardShows) { _sinceCard = 0f; return false; }
            if (!On) return true;
            bool free = Game.Root != null && Game.Root.FreeRoam;
            if (!CalmCards.May(_sinceCard, Facts.Busy, _sinceFight, free, _played, Right.Holder == RightCard && !MenuOpen)) return false;
            _sinceCard = 0f;
            return true;
        }

        /// <summary>How visible an open card is. While it steps back its clock stands still.</summary>
        internal static float CardAlpha(ref float openedAt)
        {
            if (!On) return 1f;
            bool back = CalmCards.StepsBack(Facts.Busy, _sinceFight, Right.Holder == RightCard);
            if (back && Event.current != null && Event.current.type == EventType.Repaint) openedAt += Time.unscaledDeltaTime;
            _card = Mathf.MoveTowards(_card, back ? 0f : 1f, Event.current != null && Event.current.type == EventType.Repaint ? Time.unscaledDeltaTime / CalmRules.FadeSeconds : 0f);
            return _card;
        }

        private static float _card = 1f;

        /// <summary>The top of the move card.</summary>
        internal static float CardTop(float h) { return On ? CalmLayout.MoveCardTop(h, Facts.Fusion) : h * 0.56f; }
    }
}
