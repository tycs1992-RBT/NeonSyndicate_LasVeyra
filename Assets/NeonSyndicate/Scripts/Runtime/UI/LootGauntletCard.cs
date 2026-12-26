using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pickup card of a loot gauntlet on the HUD. When LootGauntlets.Gained fires, a card slides in at the right edge for
    /// five seconds: a beam and a plate in the colour of the rarity, the icon, the name, the worth against what that form
    /// wears now with an arrow and "Better" or "Not better", and the traits in short. Holding the use button wears it at
    /// once, otherwise it waits in the bag. Several found at once wait in a line. A named gauntlet gets a larger golden card
    /// with its rule. The card keeps clear of the speech box and the answers display, and while nothing is shown it does
    /// nothing and makes no garbage: every word is put together once, when a card appears.
    /// </summary>
    public static class LootGauntletCard
    {
        /// <summary>The key of the HUD overlay.</summary>
        public const string Key = "loot_gauntlet_card";
        /// <summary>While true, found shells show no card (the debug calls that fill the bag).</summary>
        public static bool Quiet;

        private const float SlideIn = 0.22f, FadeOut = 0.4f, AfterWear = 1.3f;
        private static readonly Color Good = new Color(0.45f, 1f, 0.55f), Bad = new Color(1f, 0.45f, 0.40f);

        private static readonly LootGauntletSave[] Line = new LootGauntletSave[GauntletShellLayout.CardQueue];
        private static readonly string[] TraitNames = new string[GauntletShellLayout.TraitRows];
        private static readonly int[] TraitIds = new int[GauntletShellLayout.TraitRows];
        private static int _waiting, _traits, _verdict, _lastFrame = -1;
        private static LootGauntletSave _shown;
        private static float _age, _held;
        private static bool _armed, _open, _worn, _named;
        private static string _name, _under, _worth, _diff, _answer, _rule, _promptKeys, _promptPad, _more;

        /// <summary>True while a card is on screen or waits.</summary>
        public static bool Busy { get { return _shown != null || _waiting > 0; } }

        /// <summary>Forgets every card (call it from the hub that resets LootGauntlets).</summary>
        public static void ResetStatics()
        {
            System.Array.Clear(Line, 0, Line.Length);
            System.Array.Clear(TraitNames, 0, TraitNames.Length);
            _waiting = _traits = _verdict = 0;
            _lastFrame = -1;
            _shown = null;
            _age = _held = 0f;
            _armed = _open = _worn = _named = Quiet = false;
            _name = _under = _worth = _diff = _answer = _rule = _promptKeys = _promptPad = _more = null;
        }

        /// <summary>Listens for found shells and puts the card on the HUD. Call it once when the game starts, after LootGauntlets was reset.</summary>
        public static void Init()
        {
            LootGauntlets.Gained -= Found;
            LootGauntlets.Gained += Found;
            HudOverlays.Register(Key, Draw);
        }

        /// <summary>Debug: shows the card of a sample shell of this rarity (0 to 5), or of a named gauntlet. Nothing goes into the bag.</summary>
        public static void DebugShow(int rarity, bool named)
        {
            ArmKind form = named ? (ArmKind)(Time.frameCount % GauntletRules.Forms) : Gauntlets.Main;
            LootGauntletSave s = LootGauntletRules.Make(9001 + Time.frameCount, form, (Rarity)Mathf.Clamp(rarity, 0, 5), 20 + Mathf.Clamp(rarity, 0, 5) * 6, named);
            HudOverlays.Register(Key, Draw);
            Add(s);
        }

        private static void Found(LootGauntletSave s)
        {
            if (Quiet || s == null || s.Uid <= 0) return;
            Add(s);
        }

        private static void Add(LootGauntletSave s)
        {
            // A full line lets the oldest waiting one go: it is in the bag anyway.
            if (_waiting >= Line.Length)
            {
                for (int i = 1; i < _waiting; i++) Line[i - 1] = Line[i];
                _waiting--;
            }
            Line[_waiting++] = s;
            More();
        }

        private static void More() { _more = _waiting > 0 ? "+" + _waiting + " more" : null; }

        /// <summary>Takes the next shell of the line and puts its words together, once.</summary>
        private static void Next()
        {
            LootGauntletSave s = Line[0];
            for (int i = 1; i < _waiting; i++) Line[i - 1] = Line[i];
            Line[--_waiting] = null;
            More();
            _shown = s;
            _age = _held = 0f;
            _armed = _worn = false;
            ArmKind form = (ArmKind)Mathf.Clamp(s.Form, 0, GauntletRules.Forms - 1);
            _named = s.Named >= 0 && s.Named < LootGauntletRules.Named.Length;
            _open = Gauntlets.Earned(form);
            LootGauntletSave worn = LootGauntlets.WornOf(form);
            float mine = LootGauntletRules.Worth(s), theirs = ReferenceEquals(worn, s) ? 1f : LootGauntletRules.Worth(worn);
            _verdict = GauntletShellLayout.Verdict(mine, theirs);
            _name = LootGauntletRules.NameOf(s);
            _under = GearSystem.RarityName((Rarity)Mathf.Clamp(s.Rarity, 0, 5)) + " " + GauntletRules.Names[(int)form] + ", level " + s.Level;
            _worth = GauntletShellLayout.Signed(GauntletShellLayout.Percent(mine));
            _diff = _verdict == 0 ? "same" : GauntletShellLayout.Signed(GauntletShellLayout.Percent(mine) - GauntletShellLayout.Percent(theirs));
            _answer = !_open ? "Sealed" : _verdict > 0 ? "Better" : "Not better";
            _rule = _named ? LootGauntletRules.Named[s.Named].Rule : null;
            _traits = 0;
            for (int i = 0; i < s.Traits.Count && _traits < TraitNames.Length; i++)
            {
                int id = s.Traits[i];
                if (id < 0 || id >= LootGauntletRules.Traits.Length) continue;
                TraitIds[_traits] = id;
                TraitNames[_traits++] = LootGauntletRules.Traits[id].Name;
            }
            _promptKeys = "Hold [" + UIKit.KeyName(Keys.Interact) + "] to wear it now";
            _promptPad = "Hold " + Pad.Tag(PadButton.North) + " to wear it now";
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, _named ? 0.8f : 0.45f);
        }

        private static void Draw(float w, float h)
        {
            // Not now: a clash owns the screen, the card waits until it is over.
            if (CrewBattle.InClash) return;
            if (_shown == null)
            {
                if (_waiting == 0) return;
                if (Game.Player == null || Game.Player.IsDead) return;
                Next();
            }
            Event e = Event.current;
            if (e != null && e.type == EventType.Repaint && _lastFrame != Time.frameCount)
            {
                _lastFrame = Time.frameCount;
                Step(Mathf.Min(0.1f, Time.unscaledDeltaTime));
                if (_shown == null) return;
            }
            LootGauntletSave s = _shown;
            float stay = _worn ? AfterWear : GauntletShellLayout.CardSeconds;
            float a = Mathf.Clamp01(Mathf.Min(_age / SlideIn, (stay - _age) / FadeOut));
            Hud hud = Game.Hud;
            Rect r = GauntletShellLayout.Hud(w, h, _named, hud != null ? hud.SaidTop : 0f);
            float slide = (1f - Mathf.Clamp01(_age / SlideIn)) * 60f;
            r.x += slide;
            Color rarity = GearSystem.RarityColor((Rarity)Mathf.Clamp(s.Rarity, 0, 5)), plate = _named ? CrystalUi.Gold : rarity;
            WarFamily f = GauntletRules.Family((ArmKind)s.Form);

            // The beam: a bright bar of the rarity that shoots past the card and settles on its left edge.
            float burst = 1f - Mathf.Clamp01(_age / 0.6f), reach = burst * 90f;
            CrystalUi.Glow(new Rect(r.x - 44f, r.y - reach - 30f, 88f, r.height + reach * 2f + 60f), new Color(rarity.r, rarity.g, rarity.b, a * (0.30f + 0.5f * burst)));
            CrystalUi.Panel(r, plate, a, _named ? 0.90f : 0.86f);
            UIKit.Rect(new Rect(r.x - 3f, r.y - reach, 6f, r.height + reach * 2f), new Color(rarity.r, rarity.g, rarity.b, a));
            if (_named) CrystalUi.Edge(r, CrystalUi.Gold, a);

            Rect icon = GauntletShellLayout.HudIcon(r, _named);
            CrystalUi.Glow(new Rect(icon.x - 16f, icon.y - 16f, icon.width + 32f, icon.height + 32f), new Color(rarity.r, rarity.g, rarity.b, a * 0.35f));
            GauntletsPage.ShellIcon(icon, s, a);
            Color white = new Color(1f, 1f, 1f, a);
            Color nameInk = _named ? CrystalUi.Gold : Color.Lerp(rarity, Color.white, 0.35f);
            nameInk.a = a;
            UIKit.Text(GauntletShellLayout.HudLine(r, _named, 0), _name, _named ? 27 : 22, nameInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(GauntletShellLayout.HudLine(r, _named, 1), _under, 15, new Color(1f, 1f, 1f, a * 0.85f), TextAnchor.MiddleLeft);
            if (_more != null) UIKit.Text(new Rect(r.xMax - 90f, r.y - 22f, 86f, 20f), _more, 14, new Color(1f, 1f, 1f, a * 0.8f), TextAnchor.MiddleRight, FontStyle.Bold);

            Rect line = GauntletShellLayout.HudLine(r, _named, 2);
            Color ink = !_open ? CrystalUi.Gold : _verdict > 0 ? Good : _verdict < 0 ? Bad : Color.white;
            ink.a = a;
            UIKit.Text(new Rect(line.x, line.y, 84f, line.height), _worth, 25, white, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (_verdict != 0) GauntletsPage.Arrow(new Vector2(line.x + 94f, line.center.y), 8f, _verdict > 0, ink);
            UIKit.Text(new Rect(line.x + 108f, line.y, 62f, line.height), _diff, 18, ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(line.x + 172f, line.y, line.xMax - line.x - 172f, line.height), _answer, 17, ink, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (_named)
            {
                Color gold = CrystalUi.Gold;
                gold.a = a;
                UIKit.Text(GauntletShellLayout.HudRule(r), _rule, 17, gold, TextAnchor.UpperLeft, FontStyle.Bold, true, true);
            }
            for (int i = 0; i < _traits; i++)
            {
                Rect t = GauntletShellLayout.HudTrait(r, _named, i);
                LookIcons.Draw(new Rect(t.x, t.y, t.height, t.height), IconKind.Trait, TraitIds[i], f, -1, a);
                UIKit.Text(new Rect(t.x + t.height + 8f, t.y, t.width - t.height - 8f, t.height), TraitNames[i], 15, new Color(1f, 1f, 1f, a * 0.92f), TextAnchor.MiddleLeft);
            }

            Rect prompt = GauntletShellLayout.HudPrompt(r), bar = GauntletShellLayout.HudBar(r);
            if (_worn)
            {
                Color good = Good;
                good.a = a;
                UIKit.Text(prompt, "On your hands now.", 16, good, TextAnchor.MiddleLeft, FontStyle.Bold);
                return;
            }
            if (!_open) UIKit.Text(prompt, "Its style is not yours yet. It waits in your bag.", 15, new Color(CrystalUi.Gold.r, CrystalUi.Gold.g, CrystalUi.Gold.b, a), TextAnchor.MiddleLeft, FontStyle.Bold);
            else
            {
                UIKit.Text(prompt, Pad.Connected && Pad.LastUsed ? _promptPad : _promptKeys, 16, new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, a), TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(prompt, "or find it in the bag", 13, new Color(1f, 1f, 1f, a * 0.6f), TextAnchor.MiddleRight);
            }
            // One bar: it fills while the button is held, else it runs down with the time that is left.
            bool holding = _held > 0f;
            CrystalUi.Bar(bar, holding ? _held / GauntletShellLayout.WearHold : 1f - _age / GauntletShellLayout.CardSeconds, holding ? Good : rarity, 0.6f * a);
        }

        /// <summary>Time and the held button, once a frame.</summary>
        private static void Step(float dt)
        {
            _age += dt;
            if (_age >= (_worn ? AfterWear : GauntletShellLayout.CardSeconds)) { _shown = null; return; }
            if (_worn || !_open) return;
            bool held = !GInput.GameplayBlocked && (GInput.Held(Keys.Interact) || (Pad.Connected && Pad.Held(PadButton.North)));
            // The press that opened the chest does not count: the button must be let go once.
            if (!_armed) { _armed = !held; return; }
            if (!held) { _held = 0f; return; }
            _held += dt;
            // The card waits while the button is held.
            _age = Mathf.Min(_age, GauntletShellLayout.CardSeconds - FadeOut - 0.05f);
            if (_held < GauntletShellLayout.WearHold) return;
            _held = 0f;
            if (_shown.Uid > 0 && LootGauntlets.Find(_shown.Uid) != null && !LootGauntlets.Wear(_shown.Uid)) return;
            _worn = true;
            _age = 0.3f;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.6f);
        }
    }
}
