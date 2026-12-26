using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The first view of Pause > BONDS: how the chosen pet grows up. Four large pictures (the shapes to come as dark outlines),
    /// what each stage can do, what is still missing for the next one, the nearest Veyari stone, and in Free Roam a button
    /// under each stage that sets it at once. The older numbers (rank, assists, hearts, tuning, care) stand under DETAILS.
    /// </summary>
    public static partial class BondsPage
    {
        private static bool _details;

        private static readonly Color Soft = new Color(0.82f, 0.85f, 0.9f);

        private static void DrawSwitch(Rect r)
        {
            float half = (r.width - 10f) * 0.5f;
            if (UIKit.Button(new Rect(r.x, r.y, half, r.height), "GROWING", !_details, 18)) _details = false;
            if (UIKit.Button(new Rect(r.x + half + 10f, r.y, half, r.height), "DETAILS", _details, 18)) _details = true;
        }

        private static void DrawGrowing(Rect r, BondSystem b, CompanionRecord c, bool active)
        {
            UIKit.Rect(r, new Color(0f, 0f, 0f, 0.35f));
            float x = r.x + 18f, w = r.width - 36f, y = r.y + 10f;
            int stage = BondSystem.StageOf(c);
            WarFamily heart = BondSystem.HeartOf(c);
            Color ink = PetHeartRules.Ink(heart);
            bool free = Game.Root != null && Game.Root.FreeRoam;
            UIKit.Text(new Rect(x, y, w, 38f), BondSystem.NameOf(c), 32, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            float after = UIKit.Measure(BondSystem.NameOf(c), 32, FontStyle.Bold).x + 22f;
            UIKit.Text(new Rect(x + after, y + 10f, w - after, 26f), BondSystem.StageTitle(c) + ", pet level " + b.PetLevelOf(c) + ", " + PetHeartRules.Title(heart) + " heart level " + BondSystem.HeartLevelOf(heart) + ", " + BondRules.RankName(c.Rank), 18, ink, TextAnchor.UpperLeft, FontStyle.Bold, true, false);
            y += 46f;

            // The four stages. The pictures keep the sizes apart: a baby is small, a master fills its frame.
            float foot = free ? 40f : 0f, room = r.yMax - y - 224f - foot, tall = Mathf.Clamp(room, 250f, 430f), gap = 14f, cw = (w - gap * 3f) / 4f;
            for (int s = 0; s < PetStageRules.Count; s++)
            {
                Rect cell = new Rect(x + s * (cw + gap), y, cw, tall);
                DrawStage(cell, c, s, stage, heart);
                if (!free) continue;
                Rect set = new Rect(cell.x, cell.yMax + 6f, cw, 34f);
                if (s == stage) FocusChosen(c, set);
                if (UIKit.Button(set, s == stage ? "IT IS A " + PetStageRules.Word(s).ToUpperInvariant() + " NOW" : "SET: " + PetStageRules.Word(s).ToUpperInvariant(), s == stage, 17) && s != stage) SetIt(b, c, s, active);
            }
            y += tall + foot + 12f;

            // What is still missing, and where the rite takes place.
            y = DrawNext(new Rect(x, y, w, 96f), b, c, stage, heart, ink);

            float bw = 250f, bx = x;
            string main = !active ? "Make active" : c.State == (int)CompanionState.Resting ? "Summon" : "Send home to rest";
            FocusChosen(c, new Rect(bx, y, bw, 42f));
            if (UIKit.Button(new Rect(bx, y, bw, 42f), main, false, 19))
            {
                if (!active) b.SetActive(c.Uid, out _message);
                else if (c.State == (int)CompanionState.Resting) b.Summon(c.Uid, out _message);
                else b.SendHome(c.Uid, out _message);
            }
            bx += bw + 12f;
            if (stage < PetStageRules.Master)
            {
                if (UIKit.Button(new Rect(bx, y, 300f, 42f), "MARK THE NEAREST STONE", false, 18)) b.MarkStone(out _message);
                bx += 312f;
                if (free)
                {
                    if (UIKit.Button(new Rect(bx, y, 190f, 42f), "TAKE ME THERE", false, 18)) TakeThere(b, c, active);
                    bx += 202f;
                }
            }
            if (AerieRules.Number(b.Aeries) < AerieRules.Count)
            {
                if (UIKit.Button(new Rect(bx, y, 300f, 42f), "MARK THE NEAREST AERIE", false, 18)) b.MarkAerie(out _message);
                bx += 312f;
            }
            UIKit.Text(new Rect(x, y + 50f, w, 24f), AerieRules.Line(b.Aeries), 17, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, false);
            if (!string.IsNullOrEmpty(_message)) UIKit.Text(new Rect(bx + 6f, y, r.xMax - bx - 18f, 44f), _message, 16, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
        }

        /// <summary>With the controller: a pet chosen in the list hands the focus on to its stage (in the story to its first button).</summary>
        private static void FocusChosen(CompanionRecord c, Rect button)
        {
            if (_toStage == 0 || _toStage != c.Uid) return;
            _toStage = 0;
            PadNav.FocusOn(button);
        }

        /// <summary>Free Roam: this pet in this stage at once, and it comes to him when it was not with him.</summary>
        private static void SetIt(BondSystem b, CompanionRecord c, int stage, bool active)
        {
            string why = "";
            bool here = active || b.SetActive(c.Uid, out why);
            if (here && c.State == (int)CompanionState.Resting) here = b.Summon(c.Uid, out why);
            b.SetStage(c.Uid, stage, out _message);
            if (!here) _message += " " + why;
        }

        /// <summary>Free Roam: the menu closes and he stands before the nearest stone with this pet.</summary>
        private static void TakeThere(BondSystem b, CompanionRecord c, bool active)
        {
            if (!active && !b.SetActive(c.Uid, out _message)) return;
            if (c.State == (int)CompanionState.Resting && !b.Summon(c.Uid, out _message)) return;
            int near = Game.Player != null ? b.NearestStone(Game.Player.transform.position) : -1;
            if (b.GoToStone(near, out _message) && Game.Menus != null) Game.Menus.Close();
        }

        private static void DrawStage(Rect cell, CompanionRecord c, int s, int stage, WarFamily heart)
        {
            Color ink = PetHeartRules.Ink(heart), crystal = PetHeartRules.Crystal(heart);
            bool reached = s <= stage, now = s == stage;
            CrystalUi.Plate(cell, new Color(0f, 0f, 0f, now ? 0.62f : 0.5f), reached ? ink : new Color(ink.r, ink.g, ink.b, 0.35f));
            if (now)
            {
                UIKit.Frame(cell, UIKit.Gold, 3f);
                UIKit.Text(new Rect(cell.x, cell.y + 6f, cell.width - 12f, 24f), "NOW", 17, UIKit.Gold, TextAnchor.UpperRight, FontStyle.Bold);
            }
            const float words = 118f;
            float side = Mathf.Min(cell.width - 16f, cell.height - words - 10f), share = Mathf.Lerp(0.46f, 1f, s / 3f), size = side * share * Wider(c.Archetype);
            // Spread wings may run out of the frame, so that the body itself is large enough to see.
            GUI.BeginClip(new Rect(cell.x + 3f, cell.y + 3f, cell.width - 6f, cell.height - 6f));
            Rect at = new Rect(cell.width * 0.5f - 3f - size * 0.5f, 5f + side - size * Foot(c.Archetype), size, size);
            Texture2D whole = PetFaces.Whole(c.Archetype, s), edge = PetFaces.Edge(c.Archetype, s);
            if (whole == null) UIKit.Text(new Rect(0f, side * 0.5f, cell.width - 6f, 24f), "...", 20, new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleCenter);
            else if (reached)
            {
                Color tint = Color.Lerp(Color.white, crystal, 0.14f);
                UIKit.Tex(at, whole, new Color(tint.r, tint.g, tint.b, 1f));
            }
            else
            {
                // Still to come: only the dark shape and its outline.
                UIKit.Tex(at, whole, new Color(0.02f, 0.02f, 0.03f, 1f));
                UIKit.Tex(at, edge, new Color(ink.r, ink.g, ink.b, s == stage + 1 ? 0.95f : 0.55f));
            }
            GUI.EndClip();
            PetSize real = PetStageRules.Size(c.Archetype, s);
            float y = cell.yMax - words;
            Color dim = reached ? Color.white : new Color(0.72f, 0.74f, 0.78f);
            UIKit.Text(new Rect(cell.x + 12f, y, cell.width - 24f, 28f), PetStageRules.Word(s).ToUpperInvariant(), 22, reached ? ink : dim, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(cell.x + 12f, y + 4f, cell.width - 24f, 22f), real.High.ToString("0.0") + " m tall", 15, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperRight);
            UIKit.Text(new Rect(cell.x + 12f, y + 28f, cell.width - 24f, 22f), PetStageRules.Title(c.Archetype, s), 16, dim, TextAnchor.UpperLeft, FontStyle.Bold, true, false);
            UIKit.Text(new Rect(cell.x + 12f, y + 50f, cell.width - 24f, 64f), PetStageRules.Does(s), 15, reached ? Soft : new Color(0.62f, 0.65f, 0.7f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        /// <summary>The winged ones are photographed with wings spread and would be small in their frame.</summary>
        private static float Wider(string archetype)
        {
            return archetype == BondIds.StormSkimmer ? 1.55f : archetype == BondIds.VioletWyvern ? 1.5f : archetype == BondIds.QuartzGuide ? 1.4f : 1f;
        }

        /// <summary>Where the feet stand in the picture, as a share of its height (the winged ones leave air below).</summary>
        private static float Foot(string archetype) { return Wider(archetype) > 1f ? 0.86f : 1f; }

        /// <summary>The way to the next stage: one bar for each thing it needs, then the rite.</summary>
        private static float DrawNext(Rect r, BondSystem b, CompanionRecord c, int stage, WarFamily heart, Color ink)
        {
            float x = r.x, y = r.y, w = r.width;
            bool pad = Pad.Connected && Pad.LastUsed;
            if (stage >= PetStageRules.Master)
            {
                float half = (w - 24f) * 0.5f, x2 = x + half + 24f;
                UIKit.Text(new Rect(x, y, half, 28f), "BECOME ONE: " + OneRules.Name(c.Archetype), 22, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold, true, false);
                UIKit.Text(new Rect(x, y + 30f, half, 48f), (pad ? "Hold " + Pad.Tag(PadButton.LB) + " + D-pad up (in a fight hold " + Pad.Tag(PadButton.North) + ")" : "Hold C") + ", whenever you like. " + OneRules.Text(c.Archetype), 17, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                UIKit.Text(new Rect(x2, y, half, 28f), "UNLEASH: " + PetStageRules.SireName(c.Archetype), 22, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold, true, false);
                string keys = pad ? "hold " + Pad.Tag(PadButton.LT) + " and tap " + Pad.Tag(PadButton.North) : "hold the right mouse button and tap C";
                UIKit.Text(new Rect(x2, y + 30f, half, 48f), "In a fight with a full Bond bar " + keys + ": ten seconds as its ancient sire, three times as big. Then it rests.", 17, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return r.yMax;
            }
            string next = PetStageRules.Word(stage + 1).ToUpperInvariant();
            if (BondSystem.ReadyToGrow(c))
            {
                UIKit.Text(new Rect(x, y, w, 28f), "READY TO BECOME A " + next + ". Go to a Veyari stone and lay your hand on it.", 22, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold, true, false);
                UIKit.Text(new Rect(x, y + 32f, w, 44f), "Four stones stand in the lands (S on the map). Any stone will do. The rite takes ten seconds.", 17, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return r.yMax;
            }
            bool free = Game.Root != null && Game.Root.FreeRoam;
            UIKit.Text(new Rect(x, y, w, 28f), "NEXT: " + next, 22, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            float after = UIKit.Measure("NEXT: " + next, 22, FontStyle.Bold).x + 20f;
            UIKit.Text(new Rect(x + after, y + 5f, w - after, 24f), free ? "In Free Roam a stone asks for nothing: go there and see the rite. In the story it needs this first:" : "It still needs this, then the rite at a Veyari stone (S on the map):", 16, Soft, TextAnchor.UpperLeft, FontStyle.Normal, true, false);
            float bw = Mathf.Min(400f, (w - 28f) / 3f), by = y + 36f;
            int level = b.PetLevelOf(c), need = stage == PetStageRules.Baby ? PetStageRules.JuniorPetLevel : stage == PetStageRules.Junior ? PetStageRules.SeniorPetLevel : PetStageRules.MasterPetLevel;
            Need(new Rect(x, by, bw, 48f), "Pet level", level, need, PetBattleRules.PetProgress(b.PetXp(c)), ink);
            if (stage == PetStageRules.Junior) Need(new Rect(x + bw + 14f, by, bw, 48f), PetHeartRules.Title(heart) + " heart level", BondSystem.HeartLevelOf(heart), PetStageRules.SeniorHeartLevel, PetBattleRules.HeartProgress(BondSystem.HeartXp(heart)), ink);
            else if (stage == PetStageRules.Senior) Need(new Rect(x + bw + 14f, by, bw, 48f), "Trust", c.Trust, PetStageRules.MasterTrust, -1f, ink);
            int story = BondSystem.StoryMissions;
            if (story >= 0) Need(new Rect(x + (bw + 14f) * (stage == PetStageRules.Baby ? 1f : 2f), by, bw, 48f), "or story missions", story, PetStageRules.StoryFrom(stage), -1f, ink);
            return r.yMax;
        }

        /// <summary>One thing it needs: a name, "2 of 4" and a bar (part = the way to the next level, or below 0 for a plain share).</summary>
        private static void Need(Rect r, string name, int have, int want, float part, Color ink)
        {
            bool done = have >= want;
            float fill = done ? 1f : part < 0f ? have / (float)Mathf.Max(1, want) : (have - 1 + Mathf.Clamp01(part)) / Mathf.Max(1, want - 1);
            Color k = done ? ProgressionUI.Good : ink;
            UIKit.Text(new Rect(r.x, r.y, r.width - 90f, 24f), name, 17, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x, r.y, r.width, 24f), done ? "done" : have + " of " + want, 17, k, TextAnchor.UpperRight, FontStyle.Bold);
            UIKit.Bar(new Rect(r.x, r.y + 27f, r.width, 9f), Mathf.Clamp01(fill), k, new Color(1f, 1f, 1f, 0.13f));
        }
    }
}
