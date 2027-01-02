using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the player sees of the streets on the HUD and the pause map: a small card when he enters somebody's land or
    /// beats somebody there, the line of a running turf fight, and the owners' colours on the map. Also the F2 page.
    /// </summary>
    public sealed partial class TurfSystem
    {
        private const float CardSeconds = 5.5f, SameAgain = 60f;

        private int _hereOwner = -1, _cardLand = -1, _shownOwner = -2;
        private float _cardFor, _shownAt = -999f;
        private bool _cardBar;
        private string _cardTitle = "", _cardLine = "", _debugLine = "";
        private Color _cardColor = Color.white;
        private TurfSigns _signs;

        private void Entered(int land, int owner)
        {
            if (land < 0) return;
            if (owner == _shownOwner && Time.time - _shownAt < SameAgain) return;
            _shownOwner = owner;
            _shownAt = Time.time;
            string name = TurfMap.All[land].Name;
            _cardLand = land;
            _cardBar = false;
            _cardFor = CardSeconds;
            _cardColor = ColorOf(owner);
            if (owner == TurfRules.Player)
            {
                _cardTitle = "YOUR LAND";
                _cardLine = name + ", " + TurfRules.Word(Book.State(land).Strength) + ".";
                return;
            }
            if (owner == TurfRules.Nobody)
            {
                _cardTitle = "NOBODY'S LAND";
                _cardLine = name + ". Gangs want it.";
                return;
            }
            FactionDef f = FactionDb.ForGang(owner);
            FactionRank rank = f != null && Game.Factions != null ? Game.Factions.RankOf(f.Id) : FactionRank.Neutral;
            _cardTitle = TurfBook.Name(owner).ToUpperInvariant() + " LAND";
            _cardLine = name + ". " + TurfRules.Mood(rank, Gangs.Heat[owner] > FactionRules.AttackOnSightHeat);
        }

        /// <summary>After a beaten gang member: how strong the land still is.</summary>
        private void ShowStrength(int land)
        {
            TurfState s = Book.State(land);
            _cardLand = land;
            _cardBar = true;
            _cardFor = 4f;
            _cardColor = ColorOf(s.Owner);
            _cardTitle = TurfMap.All[land].Name.ToUpperInvariant();
            _cardLine = s.Owner == TurfRules.Player ? "Yours, " + TurfRules.Word(s.Strength) : TurfBook.Name(s.Owner) + ", " + TurfRules.Word(s.Strength);
        }

        private void DrawHud(float W, float H)
        {
            if (this == null || Book == null || HeartfallSystem.Running) return;
            if (_fight != null) _fight.Draw(W, H);
            if (_cardFor <= 0f || _cardLand < 0 || !CalmHud.LandMay) return;
            if (Event.current != null && Event.current.type == EventType.Repaint) _cardFor -= Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(_cardFor * 1.5f);
            // Beside the minimap, where the HUD keeps a free place.
            Rect r = CalmHud.Land(new Rect(384f, HudLayout04E.MinimapTop(H) - 62f, 266f, 54f));
            CrystalUi.Plate(r, new Color(0.02f, 0.03f, 0.05f, 0.7f * a), new Color(_cardColor.r, _cardColor.g, _cardColor.b, a));
            UIKit.Text(new Rect(r.x + 14f, r.y + 4f, r.width - 20f, 26f), _cardTitle, _cardTitle.Length > 20 ? 16 : 19, Readable(_cardColor, a), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 14f, r.y + 28f, r.width - 20f, 20f), _cardLine, _cardLine.Length > 36 ? 13 : 15, new Color(1f, 1f, 1f, a), TextAnchor.MiddleLeft);
            if (_cardBar) UIKit.Bar(new Rect(r.x + 5f, r.yMax - 4f, r.width - 5f, 4f), Book.State(_cardLand).Strength / 100f, new Color(_cardColor.r, _cardColor.g, _cardColor.b, a), new Color(0f, 0f, 0f, 0.6f * a));
        }

        // ================================================================== the pause map

        private void DrawMap(MapContext ctx)
        {
            if (this == null || Book == null || !Open || Event.current == null || Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < Book.Count; i++)
            {
                TurfState s = Book.State(i);
                if (s.Owner == TurfRules.Nobody && s.Phase == TurfPhase.Quiet) continue;
                TurfLand land = TurfMap.All[i];
                Color c = ColorOf(s.Owner);
                float pulse = s.Phase == TurfPhase.Quiet ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                if (pulse > 0f) c = Color.Lerp(c, ColorOf(s.Pusher), pulse * 0.7f);
                RectF[] pieces = TurfMap.Pieces(i);
                for (int k = 0; k < pieces.Length; k++)
                {
                    Rect r = OnMap(ctx, pieces[k].X0, pieces[k].Z0, pieces[k].X1, pieces[k].Z1);
                    if (r.Overlaps(ctx.Local)) UIKit.Rect(r, new Color(c.r, c.g, c.b, s.Owner == TurfRules.Player ? 0.24f : 0.15f));
                }
                Rect all = OnMap(ctx, Mathf.Max(land.X0, -1150f), Mathf.Max(land.Z0, -1150f), Mathf.Min(land.X1, 1150f), Mathf.Min(land.Z1, 1000f));
                if (!all.Overlaps(ctx.Local)) continue;
                if (pieces.Length == 1) UIKit.Frame(all, new Color(c.r, c.g, c.b, 0.55f), s.Owner == TurfRules.Player ? 3f : 1.5f);
                if (all.width < 92f || all.height < 44f) continue;
                Rect text = new Rect(all.x + 4f, all.yMax - 42f, all.width - 8f, 38f);
                string who = s.Owner == TurfRules.Player ? "YOURS" : TurfBook.Name(s.Owner);
                UIKit.Text(text, land.Name + "\n<size=12>" + who + " " + Mathf.RoundToInt(s.Strength) + (s.Phase == TurfPhase.Quiet ? "" : ", " + TurfBook.Name(s.Pusher) + " attack") + "</size>", 14,
                    new Color(1f, 1f, 1f, 0.9f), TextAnchor.LowerLeft, FontStyle.Bold);
            }
        }

        private static Rect OnMap(MapContext ctx, float x0, float z0, float x1, float z1)
        {
            Vector2 a = ctx.ToScreen(new Vector3(x0, 0f, z1)), b = ctx.ToScreen(new Vector3(x1, 0f, z0));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        // ================================================================== banners in the street

        private void TickSigns(float dt)
        {
            if (!LookMats.On || Game.Layout == null) return;
            if (_signs == null) _signs = new TurfSigns(transform);
            _signs.Tick(Open && !NoStreet(Game.PlayerPosition) ? Book : null, dt);
        }

        // ================================================================== debug

        /// <summary>Debug: a turf fight near the player now. Null when it began, or else why not.</summary>
        public static string DebugFight() { return Instance == null ? "off" : Instance.StartFight(true, false); }

        /// <summary>Debug: somebody attacks the player's land right here. Null when it began.</summary>
        public static string DebugDefend() { return Instance == null ? "off" : Instance.StartFight(true, true); }

        /// <summary>Debug: everybody of one side of the running fight falls to the player (0 attackers, 1 defenders).</summary>
        public static void DebugFell(int side) { if (FightOn) Instance._fight.DebugFell(side); }

        /// <summary>Debug: gives the land the player stands in to somebody (8 is the player, -1 nobody).</summary>
        public static void DebugGive(int owner)
        {
            if (Instance == null) return;
            int land = TurfMap.LandAt(Game.PlayerPosition);
            Instance.Book.Give(land, owner, 60f);
            Instance._shownOwner = -2;
        }

        /// <summary>Debug: lets some in-game hours pass for the streets.</summary>
        public static void DebugHours(float hours)
        {
            if (Instance == null) return;
            for (float h = 0f; h < hours; h += 0.5f) Instance.Book.Advance(0.5f, Instance._events);
            Instance.Announce();
        }

        /// <summary>Debug: a syndicate sets out for the land the player stands in (the player's land gets its warning first).</summary>
        public static bool DebugPush(int gang)
        {
            if (Instance == null) return false;
            bool sent = Instance.Book.Force(TurfMap.LandAt(Game.PlayerPosition), gang, Instance._events);
            Instance.Announce();
            return sent;
        }

        private void DrawDebugPage(Rect r)
        {
            if (this == null || Book == null) return;
            float x = r.x, y = r.y, bw = 230f;
            UIKit.Text(new Rect(x, y, r.width, 28f), "STREETS (Console prefix [TURF])", 22, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, y + 28f, r.width, 24f), "Open: " + (Open ? "yes" : "after the first mission") + "   waits: " + (Waits ? "yes" : "no") + "   next fight in " + Mathf.Max(0f, _fightWait).ToString("0") + " s   pot " +
                MathUtil.Money(Mathf.FloorToInt(Book.Pot)) + "   " + _debugLine, 16, Color.white, TextAnchor.UpperLeft);
            y += 58f;
            string[] names = { "Turf fight here", "Attack on my land here", "Attackers fall", "Defenders fall", "This land is mine", "Roof Oni own this land", "Ember Court push here", "Let 3 hours pass" };
            for (int i = 0; i < names.Length; i++)
            {
                if (!UIKit.Button(new Rect(x + (i % 4) * (bw + 10f), y + (i / 4) * 42f, bw, 36f), names[i], false, 16)) continue;
                switch (i)
                {
                    case 0: _debugLine = DebugFight() ?? "fight set"; break;
                    case 1: _debugLine = DebugDefend() ?? "attack set"; break;
                    case 2: DebugFell(0); break;
                    case 3: DebugFell(1); break;
                    case 4: DebugGive(TurfRules.Player); break;
                    case 5: DebugGive(7); break;
                    case 6: _debugLine = DebugPush(0) ? "sent" : "cannot"; break;
                    default: DebugHours(3f); break;
                }
            }
            y += 96f;
            for (int i = 0; i < Book.Count; i++)
            {
                TurfState s = Book.State(i);
                UIKit.Text(new Rect(x + (i % 2) * r.width * 0.5f, y + (i / 2) * 23f, r.width * 0.5f - 10f, 22f), TurfMap.All[i].Name + ": " + TurfBook.Name(s.Owner) + " " + s.Strength.ToString("0") +
                    (s.Phase == TurfPhase.Quiet ? (s.Rest > 0f ? ", rests " + s.Rest.ToString("0.0") + " h" : "") : ", " + s.Phase + " by " + TurfBook.Name(s.Pusher) + " " + s.Left.ToString("0.0") + " h, force " + s.Force.ToString("0")),
                    15, ColorOf(s.Owner), TextAnchor.UpperLeft, FontStyle.Bold);
            }
        }

        /// <summary>The colour of a crew, lifted towards white until dark letters read on the dark plate.</summary>
        private static Color Readable(Color c, float alpha)
        {
            float light = 0.5f * c.grayscale + 0.5f * Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            Color to = Color.Lerp(c, Color.white, Mathf.Clamp01(0.85f - light));
            to.a = alpha;
            return to;
        }
    }
}
