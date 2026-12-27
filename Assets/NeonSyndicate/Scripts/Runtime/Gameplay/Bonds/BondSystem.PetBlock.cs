using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The one place on the screen that tells everything about the pet: its face in the ring of the next Link Strike, its stage
    /// as four pips and in words, its health and the Bond bar, what the pet button does now, and its two pills. Takes the place
    /// of the old card and the link box beside it (HudLayout04E.PetBlock). The strings come from RefreshCardH8S four times a
    /// second.
    /// </summary>
    public sealed partial class BondSystem
    {
        private void DrawPetBlock(Rect panel, CompanionRecord r, CompanionProfile prof, PlayerController pl)
        {
            RefreshCardH8S(r, prof, pl);
            Rect block = HudLayout04E.PetBlockOf(panel);
            int stage = StageOf(r);
            WarFamily f = HeartOf(r);
            Color ink = PetHeartRules.Ink(f), pale = new Color(0.85f, 0.88f, 0.92f);
            bool downed = r.State == (int)CompanionState.Downed, partner = Partner(r), reduced = ReducedEffectsH8S;
            bool tired = UnleashRests, awake = !downed && !tired && r.State != (int)CompanionState.Resting, full = PetHeartRules.Full(_linkMeter) && awake && partner;
            CrystalUi.Plate(block, new Color(0f, 0f, 0f, 0.62f), ink);
            Vector2 c = new Vector2(block.x + 50f, block.y + 44f);
            DrawFace(r, c, 72f, stage, f, awake ? 1f : 0.45f);
            if (partner && !UnleashOn) DrawLinkRing(c, 42f, ink, awake ? 1f : 0.4f);
            DrawStagePips(new Vector2(c.x - 33f, block.yMax - 9f), 22f, 11f, r, stage, ink);
            if (downed || tired) UIKit.Text(new Rect(c.x - 40f, c.y - 22f, 80f, 44f), Mathf.CeilToInt(tired ? RestLeft : r.RecoverIn).ToString(), 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            float x = block.x + 104f, w = block.xMax - 8f - x, y = block.y + 4f;
            UIKit.Text(new Rect(x, y, w, 26f), NameOf(r), 20, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x + 90f, y + 4f, w - 90f, 22f), UnleashOn ? PetStageRules.SireName(r.Archetype) : _whole ? OneRules.Name(_wholeKind) : StageTitle(r), 14, ink, TextAnchor.UpperRight, FontStyle.Bold);

            // Health; a baby cannot be hurt.
            if (stage == PetStageRules.Baby) UIKit.Text(new Rect(x, y + 25f, w, 17f), "A baby: nothing can hurt it", 13, new Color(pale.r, pale.g, pale.b, 0.8f), TextAnchor.MiddleLeft);
            else
            {
                bool low = CompanionCardRulesH8S.LowHealth(r.Health01);
                Color hc = downed ? new Color(0.5f, 0.5f, 0.55f) : (low ? new Color(1f, 0.36f, 0.3f) : UIKit.Health);
                if (low && !downed && !reduced) hc.a = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
                UIKit.Bar(new Rect(x, y + 30f, w - 62f, 9f), r.Health01, hc, new Color(1f, 1f, 1f, 0.13f));
                UIKit.Text(new Rect(x + w - 58f, y + 26f, 58f, 17f), _cardHpH8S, 13, low ? new Color(1f, 0.55f, 0.5f) : pale, TextAnchor.MiddleRight, FontStyle.Bold);
            }

            // The Bond bar: gold when it is full; the clock of an Unleash or of the Bond Form while that lasts.
            if (partner)
            {
                float fill = UnleashOn ? UnleashLeft01 : tired ? RestDone01 : _formOn ? FormLeft01 : _linkMeter;
                float beat = full && !reduced ? 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
                bool gold = full || UnleashOn || _formOn;
                Rect bar = new Rect(x, y + 45f, w, 11f);
                UIKit.Bar(bar, fill, tired ? new Color(0.62f, 0.64f, 0.70f, 0.8f) : gold ? new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, beat) : new Color(ink.r, ink.g, ink.b, 0.9f), new Color(1f, 1f, 1f, 0.13f));
                for (int i = 1; i < 4; i++) UIKit.Rect(new Rect(bar.x + bar.width * 0.25f * i, bar.y, 1f, bar.height), new Color(0f, 0f, 0f, 0.5f));
            }

            // What the pet button does now, or what it is doing.
            string hint = PetHint(r, stage, full);
            if (hint.Length > 0) UIKit.Text(new Rect(x, y + 57f, w, 17f), hint, 13, full ? UIKit.Gold : Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, true, false);
            else
            {
                Color mc = CompanionCardRulesH8S.ColorOf(_cardModeH8S);
                float pulse = CompanionCardRulesH8S.PulseAlpha(Time.unscaledTime - _cmdAtH8S, reduced);
                Color glow = _cmdRefusedH8S ? new Color(1f, 0.55f, 0.25f) : mc;
                Rect chip = new Rect(x, y + 58f, 104f, 16f);
                UIKit.Rect(chip, new Color(mc.r, mc.g, mc.b, 0.16f + 0.5f * pulse));
                UIKit.Rect(new Rect(chip.x, chip.y, 3f, chip.height), pulse > 0f ? glow : mc);
                UIKit.Text(new Rect(chip.x + 7f, chip.y - 1f, chip.width - 9f, 18f), _folded ? "FOLDED" : CompanionCardRulesH8S.Label(_cardModeH8S), 12, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(chip.xMax + 7f, y + 57f, w - chip.width - 7f, 18f), _folded ? (Pad.Connected && Pad.LastUsed ? "hold " + Pad.Tag(PadButton.LB) + " + D-pad down" : "at your shoulder, hold N to call") : CardLine(w - chip.width - 7f), 12,
                    _cardDetailWarnH8S ? new Color(1f, 0.75f, 0.45f) : pale, TextAnchor.MiddleLeft, FontStyle.Normal, true, false);
            }

            // Its two pills.
            float half = (w - 6f) * 0.5f;
            Rect left = new Rect(x, y + 76f, half, 17f), right = new Rect(x + half + 6f, y + 76f, half, 17f);
            if (partner)
            {
                Pill(left, _cardCombatH8S, _cardCombatStateH8S, _cardCombatFillH8S, ink);
                float step = StepInLeft, whole = Mathf.Max(1f, PetBattleRules.StepInCooldown(r.Rank));
                Pill(right, "Steps in", step > 0f ? Mathf.CeilToInt(step) + "s" : "READY", 1f - Mathf.Clamp01(step / whole), ink);
            }
            else if (stage == PetStageRules.Baby)
            {
                float wait = Mathf.Max(0f, _sparkAskedAt - Time.time);
                Pill(left, "Spark", wait > 0f ? Mathf.CeilToInt(wait) + "s" : "READY", 1f - Mathf.Clamp01(wait / PetStageRules.SparkAsked), ink);
                Pill(right, _cardExploreH8S, _cardExploreStateH8S, _cardExploreFillH8S, ink);
            }
            else
            {
                DrawPillH8S(new Rect(left.x, left.y, left.width, 18f), _cardCombatH8S, _cardCombatStateH8S, _cardCombatFillH8S, ink, true);
                Pill(right, _cardExploreH8S, _cardExploreStateH8S, _cardExploreFillH8S, ink);
            }
        }

        private static void Pill(Rect r, string name, string state, float fill, Color ink)
        {
            UIKit.Rect(r, new Color(0f, 0f, 0f, 0.35f));
            if (fill > 0f) UIKit.Rect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), new Color(ink.r, ink.g, ink.b, fill >= 1f ? 0.36f : 0.2f));
            UIKit.Text(new Rect(r.x + 5f, r.y, r.width - 50f, r.height), name, 12, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal, true, false);
            UIKit.Text(new Rect(r.xMax - 50f, r.y, 46f, r.height), state, 12, fill >= 1f ? ink : Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
        }

        /// <summary>What the pet button does at this moment in a fight ("" = say what the pet is doing instead).</summary>
        private string PetHint(CompanionRecord r, int stage, bool full)
        {
            if (UnleashOn) return "UNLEASHED";
            if (UnleashRests) return "RESTS: it gave everything";
            if (_lineOn) return LineHint();
            if (_whole) return OneHint();
            if (_formOn) return "ONE WITH YOU";
            if (!CombatDirector.InCombat || r.State == (int)CompanionState.Downed || r.State == (int)CompanionState.Resting) return "";
            bool pad = Pad.Connected && Pad.LastUsed;
            string key = pad ? Pad.Tag(PadButton.North) : Act.Bare ? AssistKeyName() : "U";
            if (stage == PetStageRules.Baby) return Time.time >= _sparkAskedAt ? key + ": spark that leaves its mark" : "";
            string line = _lineShows ? (pad ? Pad.Tag(PadButton.LT) + "+" + key : "RMB+C") + ": LINK" : "";
            if (!full && OneReady) return "hold " + key + ": ONE" + (line.Length > 0 ? "   " + line : "");
            if (!full && line.Length > 0) return line;
            if (!full) return NearWorth(Gauntlets.Main) > 1f ? "NEAR YOU: your " + PetHeartRules.Title(HeartOf(r)) + " blows hit 20% harder" : "";
            string both = key + ": together   hold " + key + ": one";
            return stage >= PetStageRules.Master && Act.Bare ? both + "   " + (pad ? Pad.Tag(PadButton.LT) + "+" + key : "RMB+" + key) + ": UNLEASH" : both;
        }

        /// <summary>The dots round its face: how soon the next Link Strike is ready.</summary>
        private void DrawLinkRing(Vector2 c, float radius, Color ink, float dim)
        {
            int lit = Mathf.FloorToInt(PetHeartRules.RingFill(LinkCooldownLeft) * RingDots + 0.001f);
            for (int i = 0; i < RingDots; i++)
            {
                float a = i * Mathf.PI * 2f / RingDots, s = i < lit ? 5f : 3f;
                Vector2 p = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * radius;
                UIKit.Tex(new Rect(p.x - s * 0.5f, p.y - s * 0.5f, s, s), UIKit.Circle, i < lit ? new Color(ink.r, ink.g, ink.b, dim) : new Color(1f, 1f, 1f, 0.22f));
            }
        }

        /// <summary>Four pips: how far it has grown. The next one beats when only the rite is left.</summary>
        internal static void DrawStagePips(Vector2 at, float step, float size, CompanionRecord r, int stage, Color ink)
        {
            bool ready = ReadyToGrow(r);
            for (int i = 0; i < PetStageRules.Count; i++)
            {
                bool lit = i <= stage;
                Color k = lit ? ink : new Color(1f, 1f, 1f, 0.22f);
                if (!lit && ready && i == stage + 1) k = new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)));
                Facet(at + new Vector2(step * i, 0f), size, k);
            }
        }

        /// <summary>Its face: the picture of this pet in this stage on a dark disc in the colour of its heart.</summary>
        private void DrawFace(CompanionRecord r, Vector2 c, float size, int stage, WarFamily f, float alpha)
        {
            float flash = FaceFlash;
            Color edge = Color.Lerp(PetHeartRules.Ink(f), Color.white, flash);
            CrystalUi.Socket(new Rect(c.x - size * 0.5f - 4f, c.y - size * 0.5f - 4f, size + 8f, size + 8f), edge, alpha);
            Texture2D face = PetFaces.Face(r.Archetype, stage);
            if (face != null && !_folded)
            {
                Color tint = Color.Lerp(Color.white, PetHeartRules.Crystal(f), 0.18f);
                UIKit.Tex(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), face, new Color(tint.r, tint.g, tint.b, alpha));
            }
            else HeartSign(c, size * (_folded ? 0.42f : 0.56f), PetHeartRules.Crystal(f), alpha);
            if (flash > 0f) UIKit.Tex(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), UIKit.Circle, new Color(1f, 1f, 1f, 0.35f * flash));
        }
    }
}
