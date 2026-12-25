using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where the blocks of the calm screen stand, in HUD units (1080 high at the default HUD scale). It builds on
    /// HudLayout04E: the left column comes down while the slim compass stands in for the map, and what is said at the bottom
    /// pushes everything above it up, so nothing lies on top of anything else. Pure and tested at 16:9, 16:10 and 21:9.
    /// </summary>
    public static class CalmLayout
    {
        /// <summary>The right edge of the left column (the pet's link box and the arm icon end here).</summary>
        public const float ColumnRight = 444f;
        /// <summary>The space between two notes.</summary>
        public const float NoteGap = 6f;
        /// <summary>The size of a move card.</summary>
        public const float MoveCardWidth = 430f, MoveCardHeight = 132f;
        /// <summary>Two combat words at most, one line each.</summary>
        public const int MaxCallouts = 2;
        private const float BottomGap = 36f;

        // ------------------------------------------------------------------ left column

        /// <summary>The slim compass card: place and distance, a band with the directions, and one small line.</summary>
        public static Rect Compass(float W, float H) { return new Rect(HudLayout04E.MinimapX, H - BottomGap - 82f, HudLayout04E.MinimapW, 82f); }

        /// <summary>How far the pet card, the ward panel and the rewards chip come down while the slim compass is up.</summary>
        public static float Drop(float W, float H)
        {
            return Mathf.Max(0f, Compass(W, H).y - 18f - HudLayout04E.BondsPanel(W, H).yMax);
        }

        /// <summary>A box of the left column, moved down by `drop`.</summary>
        public static Rect Down(Rect r, float drop) { return new Rect(r.x, r.y + drop, r.width, r.height); }

        /// <summary>The small pet card (portrait, name, health), at the foot of the panel's place.</summary>
        public static Rect PetSmall(Rect panel) { return new Rect(panel.x - 4f, panel.yMax + 4f - 46f, 214f, 46f); }

        /// <summary>The pet's link box beside its open card (drawn by BondSystem.DrawLinkHud).</summary>
        public static Rect PetLink(Rect panel) { return new Rect(panel.xMax + 8f, panel.y - 4f, 66f, panel.height + 8f); }

        /// <summary>The arm weapon's icon right of the slim compass; its button stands below it.</summary>
        public static Rect ArmIcon(float H) { return new Rect(382f, H - BottomGap - 82f, 54f, 54f); }

        /// <summary>The button of the arm weapon, under its icon.</summary>
        public static Rect ArmLabel(float H) { return new Rect(374f, H - BottomGap - 26f, ColumnRight - 374f, 20f); }

        /// <summary>A note is 420 wide, less on a narrow screen (the box of an underground boss stands beside it).</summary>
        public static float NoteWidth(float W) { return Mathf.Clamp(W * 0.5f - 498f, 320f, 420f); }

        /// <summary>Where the notes begin: under the faction messages.</summary>
        public static float NotesTop(float W, float H, float drop)
        {
            float chip = HudLayout04E.RewardsChip(W, H, 520f).y + drop;
            return Mathf.Clamp(chip - 100f, 138f, 284f);
        }

        /// <summary>True when a large HUD leaves no room for the notes under the messages of the factions: then the notes wait for those.</summary>
        public static bool NotesMeetStanding(float W, float H, float drop) { return NotesTop(W, H, drop) < 278f; }

        /// <summary>How much height the notes may use before they meet the rewards chip.</summary>
        public static float NotesRoom(float W, float H, float drop)
        {
            return Mathf.Max(44f, HudLayout04E.RewardsChip(W, H, 520f).y + drop - 4f - NotesTop(W, H, drop));
        }

        /// <summary>The height of a note whose text is this wide on one line.</summary>
        public static float NoteHeight(float W, float textWidth) { return Mathf.Min(4f, Mathf.Max(1f, Mathf.Ceil(textWidth / (NoteWidth(W) - 44f)))) * 23f + 14f; }

        // ------------------------------------------------------------------ top right

        /// <summary>The width of the weapon card and the first line of the corner.</summary>
        public const float RightWidth = 300f, TopMargin = 30f;
        /// <summary>The heights in the corner: wanted crystals, money, weapon card, quiet weapon line, Resonance bar, clock.</summary>
        public const float WantedStep = 42f, MoneyStep = 36f, CardHeight = 54f, LineHeight = 26f, ResonanceHeight = 38f, ClockHeight = 38f;

        /// <summary>The top of the weapon card: under the wanted crystals and the money, each taking room only as far as it is visible.</summary>
        public static float WeaponTop(float wanted, float money) { return TopMargin + WantedStep * wanted + MoneyStep * money; }

        /// <summary>The height of the weapon block between its quiet line (0) and its card (1).</summary>
        public static float WeaponHeight(float card) { return Mathf.Lerp(LineHeight, CardHeight, card) + 4f; }

        // ------------------------------------------------------------------ the middle

        /// <summary>The card that says whose street this is: in the free strip at the top, under the name of a song.</summary>
        public static Rect Land(float W) { return new Rect(W * 0.5f - 133f, 104f, 266f, 54f); }

        /// <summary>A banner stands between the faction messages (left) and the bestiary messages (right).</summary>
        public static Rect Banner(float W, float H, int rows)
        {
            float w = Mathf.Clamp(W - 2f * 568f, 560f, 900f);
            return new Rect(W * 0.5f - w * 0.5f, H * 0.18f, w, 58f + Mathf.Min(3, rows) * 27f);
        }

        /// <summary>The one big message (a mission is complete): between the notes and the cards at the right.</summary>
        public static Rect Big(float W, float H)
        {
            float w = Mathf.Clamp(W - 2f * 474f, 600f, 1200f);
            return new Rect(W * 0.5f - w * 0.5f, H * 0.36f, w, 146f);
        }

        // ------------------------------------------------------------------ bottom centre, from the bottom up

        /// <summary>
        /// The lowest line of what is said: 72 above the edge, higher while a small panel stands there (1: cover, flight or one
        /// line, TallFoot: the cover panel with its hint above it).
        /// </summary>
        public static float SaidFloor(float foot) { return 72f + 44f * foot; }

        /// <summary>The cover panel with the line above it.</summary>
        public const float TallFoot = 1.6f;

        /// <summary>The bottom edge of the goal line when nobody speaks (sy as in Hud.DrawMessages).</summary>
        public static float GoalBottom(float H, float sy, float foot) { return Mathf.Min(sy + 40f, H - SaidFloor(foot) + 8f); }

        /// <summary>The room at each side of the lower middle: the left column on foot, the names of the vehicle and the district when driving.</summary>
        private static float Aside(bool vehicle) { return vehicle ? 496f : ColumnRight + 20f; }

        /// <summary>The subtitle and the goal line keep clear of both sides on every screen.</summary>
        public static float SubtitleWidth(float W, bool vehicle) { return Mathf.Max(420f, Mathf.Min(W * 0.6f, 1100f, W - 2f * Aside(vehicle))); }

        /// <summary>The boss bar keeps clear of both sides too.</summary>
        public static float BossWidth(float W, bool vehicle) { return Mathf.Max(420f, Mathf.Min(900f, W * 0.55f, W - 2f * Aside(vehicle))); }

        /// <summary>What stands above the top edge of a boss's bar: its name; with an Underheart boss also what drives it and the move it winds up.</summary>
        public const float BossRise = 34f, UnderBossRise = 86f;

        /// <summary>The boss bar stands above what is said (the rule of Hud.BossBarTop).</summary>
        public static float BossTop(float H, float saidTop) { return saidTop > 0f ? Mathf.Min(H - 150f, saidTop - 30f) : H - 150f; }

        /// <summary>
        /// The top of the one box above it all (the button to press, or the pet's link prompt): at its usual height, or
        /// higher when a boss bar or a long subtitle needs the room.
        /// </summary>
        public static float LowTop(float H, bool underground, bool boss, float saidTop, float height) { return LowTop(H, underground, boss, saidTop, height, BossRise); }

        /// <summary>The same with the height a boss's lines take above its bar.</summary>
        public static float LowTop(float H, bool underground, bool boss, float saidTop, float height, float bossRise)
        {
            float top = HudLayout04E.PromptsTop(H, underground);
            float floor = boss ? BossTop(H, saidTop) - bossRise : saidTop > 0f ? saidTop - 4f : H - 130f;
            if (top + height <= floor) return top;
            top = floor - height - 2f;
            float heat = HudLayout04E.HeatTop(H);
            // Underground the heat row stands there: go above it.
            if (underground && top < heat + HudLayout04E.HeatRowHeight + 4f) top = Mathf.Min(top, heat - height - 4f);
            return top;
        }

        /// <summary>The crosshair and the short words of the guns reach this far below the middle of the screen.</summary>
        public const float CrosshairFoot = 138f;

        /// <summary>How many combat words fit between the crosshair and whatever stands below them: two, one when it is tight, none when nothing would be left of the crosshair.</summary>
        public static int CalloutLines(float H, float below)
        {
            return Mathf.Clamp(Mathf.FloorToInt((below - 6f - H * 0.5f - CrosshairFoot) / HudLayout04E.CalloutStep), 0, MaxCallouts);
        }

        /// <summary>The combat words: under the crosshair zone, and above whatever stands below them.</summary>
        public static float CalloutTop(float H, float below)
        {
            return Mathf.Min(H * 0.5f + CrosshairFoot + 4f, below - CalloutLines(H, below) * HudLayout04E.CalloutStep - 6f);
        }

        // ------------------------------------------------------------------ right side

        /// <summary>The top edge of the gadget circles and their keys.</summary>
        public static float GadgetsTop(float H) { return H - 255f; }

        /// <summary>
        /// The hint about a place nearby: where it was, higher while the gadget circles show (0 to 1), and in a vehicle above
        /// the names of the vehicle and the district.
        /// </summary>
        public static Rect Site(Rect r, float H, float gadgets, bool vehicle)
        {
            float free = vehicle ? H - 286f : GadgetsTop(H);
            return new Rect(r.x, Mathf.Lerp(r.y, Mathf.Min(r.y, free - 7f - r.height), vehicle ? 1f : gadgets), r.width, r.height);
        }

        /// <summary>The move card stands at the right, above the fusion panel while that is up.</summary>
        public static float MoveCardTop(float H, bool fusion) { return fusion ? H * 0.28f : H * 0.56f; }
    }
}
