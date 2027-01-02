using UnityEngine;

namespace NeonSyndicate
{
    // What the screen shows of a Heartfall: one panel at the top with the act, the threat as one to four marks, the Second Winds and
    // the clock; under it what this act is about; the names of the other fighters at the left; and the ring when he is down.
    public sealed partial class HeartfallSystem
    {
        private const float Wide = 640f, High = 74f;
        private static readonly Color Dim = new Color(0.45f, 0.5f, 0.6f, 0.6f), Danger = new Color(1f, 0.34f, 0.3f), Ink = new Color(0.02f, 0.02f, 0.05f, 0.75f);
        private static readonly string[] ActTitles = { "", "THE FALL", "THE STORM", "THE WARDENS", "THE TITAN", "THE HEART IS HELD", "THE HEART WENT HOME" };

        private readonly string[] _clockTexts = new string[3];
        private readonly int[] _clockKeys = { -1, -1, -1 };
        private float _lifeShown = 1f;

        private string ClockText(int slot, float seconds)
        {
            int key = Mathf.Max(0, Mathf.CeilToInt(seconds));
            if (key != _clockKeys[slot])
            {
                _clockKeys[slot] = key;
                _clockTexts[slot] = (key / 60) + ":" + (key % 60).ToString("00");
            }
            return _clockTexts[slot];
        }

        private void DrawHud(float W, float H)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            if (_run == null || _run.Book == null || _scene != Scene.Fighting) return;
            HeartfallBook b = _run.Book;
            if (b.Act < HeartAct.Fall || b.Act > HeartAct.Titan) return;
            Color tint = ActTint(b);
            Rect box = new Rect((W - Wide) * 0.5f, 12f, Wide, High);
            CrystalUi.Panel(box, tint, 0.9f);
            DrawThreat(new Rect(box.x + 18f, box.y + 12f, 112f, 24f), HeartfallRules.Threat(b.Fighters), tint);
            UIKit.Text(new Rect(box.x + 18f, box.y + 40f, 112f, 20f), "TIER " + b.Tier, 15, CrystalUi.Soft, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(box.x + 130f, box.y + 6f, box.width - 260f, 32f), ActTitles[(int)b.Act], 25, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            DrawWinds(new Rect(box.xMax - 124f, box.y + 9f, 106f, 28f), b.Winds);
            UIKit.Text(new Rect(box.xMax - 124f, box.y + 40f, 106f, 20f), ClockText(0, b.Clock), 17, CrystalUi.Soft, TextAnchor.MiddleRight, FontStyle.Bold);
            Rect mid = new Rect(box.x + 130f, box.y + 40f, box.width - 260f, 22f);
            switch (b.Act)
            {
                case HeartAct.Fall: DrawFall(b, mid, tint); break;
                case HeartAct.Storm: DrawStorm(b, mid, box, tint, W); break;
                case HeartAct.Wardens: DrawWardens(b, box, W); break;
                case HeartAct.Titan: DrawTitan(b, box, W, H); break;
            }
            DrawFriends(b, H);
            if (b.IsDown(_run.Party.Mine.Index)) DrawDown(b, W, H);
            else if (_rally) UIKit.Text(new Rect(0f, H - 236f, W, 34f), "RALLY: EVERY BLOW FILLS THE BOND", 24, HeartParts.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static Color ActTint(HeartfallBook b)
        {
            switch (b.Act)
            {
                case HeartAct.Fall: return HeartParts.Gold;
                case HeartAct.Storm: return CrystalUi.Family(WarFamily.Storm);
                case HeartAct.Wardens: return CrystalUi.Family(WarFamily.Glass);
                default: return b.Phase == 3 ? HeartParts.Gold : CrystalUi.Family(WarFamily.Void);
            }
        }

        /// <summary>The threat: one mark for each fighter it is made for.</summary>
        internal static void DrawThreat(Rect r, int marks, Color tint)
        {
            for (int i = 0; i < HeartfallRules.MostFighters; i++)
                CrystalUi.Gem(new Rect(r.x + i * (r.height + 4f), r.y, r.height, r.height), i < marks ? tint : Dim, i < marks ? 1f : 0f);
        }

        /// <summary>The Second Winds of the party: three small wings of light.</summary>
        private static void DrawWinds(Rect r, int winds)
        {
            for (int i = 0; i < HeartfallRules.SecondWinds; i++)
            {
                Rect c = new Rect(r.xMax - (i + 1) * 34f, r.y, 28f, 28f);
                bool on = i < winds;
                if (on) CrystalUi.Glow(new Rect(c.x - 7f, c.y - 7f, 42f, 42f), new Color(1f, 0.85f, 0.5f, 0.5f));
                CrystalUi.Ring(c, on ? HeartParts.Gold : Dim, on ? 1f : 0f);
                UIKit.Tex(new Rect(c.x + 7f, c.y + 7f, 14f, 14f), UIKit.Star, on ? HeartParts.White : Dim);
            }
        }

        private void DrawFall(HeartfallBook b, Rect mid, Color tint)
        {
            if (!_struck)
            {
                UIKit.Text(mid, "Ride to the falling shard", 16, CrystalUi.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                return;
            }
            float w = (mid.width - 16f) / 3f;
            for (int i = 0; i < HeartfallRules.Seals; i++) CrystalUi.Bar(new Rect(mid.x + i * (w + 8f), mid.y + 4f, w, 14f), b.Seals[i] / b.SealFull, tint, 0.7f);
        }

        private void DrawStorm(HeartfallBook b, Rect mid, Rect box, Color tint, float W)
        {
            string line = b.WaveIs == HeartfallBook.WavePart.Call ? (HeartfallRules.IsFlood(b.Wave) ? "THE TIDE COMES" : "WAVE " + b.Wave + " COMES") : b.WaveIs == HeartfallBook.WavePart.Breath ? "WAVE " + b.Wave + " HELD" : "WAVE " + b.Wave + " OF " + HeartfallRules.Waves;
            UIKit.Text(mid, line, 17, CrystalUi.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            const float w = 196f, h = 46f;
            float x = (W - 3f * w - 24f) * 0.5f, y = box.yMax + 8f;
            for (int i = 0; i < HeartfallRules.Anchors; i++)
            {
                Rect r = new Rect(x + i * (w + 12f), y, w, h);
                bool stands = b.Stands(i), aimed = stands && (b.WaveAims & (1 << i)) != 0 && b.WaveIs != HeartfallBook.WavePart.Breath, full = stands && b.Charge[i] >= 1f;
                // A wave that turned leaves some of them at the anchor it came to first.
                bool bitten = stands && !aimed && _bittenAt[i] > 0f && Time.time - _bittenAt[i] < 2.5f;
                float life = Mathf.Clamp01(b.Anchors[i] / b.AnchorFull);
                Color c = !stands ? Dim : life < 0.35f ? Danger : aimed || bitten ? CrystalUi.Gold : CrystalUi.Pale;
                CrystalUi.Panel(r, c, aimed ? 0.95f : 0.7f);
                CrystalUi.Ring(new Rect(r.x + 8f, r.y + 7f, 32f, 32f), full ? HeartParts.Gold : CrystalUi.Pale, stands ? b.Charge[i] : 0f);
                UIKit.Text(new Rect(r.x + 8f, r.y + 7f, 32f, 32f), (i + 1).ToString(), 18, stands ? Color.white : Dim, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Text(new Rect(r.x + 48f, r.y + 4f, w - 56f, 20f), !stands ? "LOST" : full ? "FULL: SING OR KEEP" : aimed ? "THEY COME HERE" : bitten ? "THEY BITE IT" : "HOLDS", full ? 13 : 14, full ? HeartParts.Gold : c, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (stands) CrystalUi.Bar(new Rect(r.x + 48f, r.y + 26f, w - 58f, 11f), life, c, 0.7f);
            }
        }

        private void DrawWardens(HeartfallBook b, Rect box, float W)
        {
            UIKit.Text(new Rect(box.x + 110f, box.y + 40f, box.width - 220f, 22f), "Pair " + Mathf.Min(b.Pairs, b.PairsFallen + 1) + " of " + b.Pairs + Answer(), 16, CrystalUi.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            for (int i = 0; i < _pairs.Count; i++)
            {
                WardenPair p = _pairs[i];
                if (p == null || p.Over) continue;
                Rect r = new Rect((W - 620f) * 0.5f, box.yMax + 8f + i * 46f, 620f, 40f);
                UIKit.Text(new Rect(r.x, r.y, r.width, 20f), p.Title, 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                for (int k = 0; k < p.PipsFull; k++) CrystalUi.Gem(new Rect(r.xMax - (k + 1) * 24f, r.y, 18f, 18f), k < p.Pips ? CrystalUi.Gold : Dim, k < p.Pips ? 1f : 0f);
                CrystalUi.Bar(new Rect(r.x, r.y + 22f, r.width, 15f), p.Life01, CrystalUi.Life, 0.75f);
            }
        }

        /// <summary>What opens the pair that fights now, as long as it stands.</summary>
        private string Answer()
        {
            for (int i = 0; i < _pairs.Count; i++) if (_pairs[i] != null && !_pairs[i].Over) return ": " + WardenRules.Short(_pairs[i].Number);
            return "";
        }

        private void DrawTitan(HeartfallBook b, Rect box, float W, float H)
        {
            string line = b.Shift > 0f ? "It changes" : b.Phase == 1 ? "Its crown and shoulders: break them from the air" : b.Phase == 2 ? (b.HeartFor > 0f ? "ITS CHEST LIES OPEN" : "Only the Link cuts the strings") : _run.Party.Mine.IsOne ? "BREAK THE HEART" : "BECOME ONE, BREAK THE HEART";
            UIKit.Text(new Rect(box.x + 110f, box.y + 40f, box.width - 220f, 22f), line, 16, CrystalUi.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            float wide = Mathf.Min(980f, W - 520f);
            Rect r = new Rect((W - wide) * 0.5f, box.yMax + 8f, wide, 20f);
            _lifeShown = Mathf.MoveTowards(_lifeShown, b.Life01, Time.unscaledDeltaTime * 0.35f);
            Color c = b.Phase == 3 ? HeartParts.Gold : CrystalUi.Family(WarFamily.Void);
            CrystalUi.Bar(r, _lifeShown, c, 0.8f);
            // Where the phases end: nothing goes past these before the phase is done.
            for (int k = 1; k < HeartfallRules.Phases; k++) UIKit.Rect(new Rect(r.x + r.width * HeartfallRules.Floor(k) - 1.5f, r.y - 4f, 3f, r.height + 8f), Color.white);
            // The parts, left to right as they sit on it: bright whole, dim broken.
            float y = r.yMax + 7f;
            int n = (int)TitanPart.Heart;
            float pw = 58f, x = (W - n * (pw + 6f)) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                TitanPart p = (TitanPart)i;
                bool broken = b.Broken(p), asked = HeartfallRules.Asked(b.Phase, p);
                if (broken) UIKit.Rect(new Rect(x + i * (pw + 6f), y + 3f, pw, 5f), new Color(Dim.r, Dim.g, Dim.b, 0.35f));
                else CrystalUi.Bar(new Rect(x + i * (pw + 6f), y, pw, 9f), b.Parts[i] / b.PartFull[i], asked ? CrystalUi.Gold : CrystalUi.Pale, 0.6f);
            }
            if (b.Phase == 2 && b.HeartFor > 0f) DrawClock(new Rect(W * 0.5f - 150f, y + 18f, 300f, 34f), "OPEN " + ClockText(1, b.HeartFor), b.HeartFor / HeartfallRules.HeartOpenSeconds, HeartParts.Gold);
            if (b.Phase == 3)
            {
                float left = HeartfallRules.RaceSeconds - b.Race;
                DrawClock(new Rect(W * 0.5f - 190f, y + 18f, 380f, 40f), "THE HEART GOES HOME IN " + ClockText(1, left), left / HeartfallRules.RaceSeconds, left < 20f ? Danger : HeartParts.Gold);
                if (HeartfallRules.TwinHeart(b.Fighters) && b.Broken(TitanPart.Chest)) DrawHalves(b, W, H, y + 66f);
            }
        }

        /// <summary>Four fighters: the heart has two halves that must break within some seconds of each other. A ring on each one shows its time.</summary>
        private void DrawHalves(HeartfallBook b, float W, float H, float y)
        {
            bool near = b.LastBlow;
            UIKit.Text(new Rect(0f, y, W, 26f), near ? "BOTH HALVES AT ONCE: one of you left, one right" : "Two halves: you and the first Echo left, the others right", 18, near ? HeartParts.Gold : CrystalUi.Soft, TextAnchor.MiddleCenter, FontStyle.Bold);
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null || _titan == null) return;
            Vector3 heart = _titan.HeartAt, right = MathUtil.RightOf(MathUtil.Flat(_titan.Ahead).normalized);
            for (int k = 0; k < 2; k++)
            {
                // Its left half lies on the right of the picture for those who stand before it.
                Vector3 sp = cam.WorldToScreenPoint(heart + right * (k == 0 ? -1.5f : 1.5f));
                if (sp.z < 1f) continue;
                float x = sp.x / Screen.width * W, top = (1f - sp.y / Screen.height) * H, half = Mathf.Clamp(900f / sp.z, 18f, 46f);
                float struck = b.Half[k] < 0f ? 0f : Mathf.Clamp01(1f - (b.Clock - b.Half[k]) / HeartfallRules.TwinSeconds);
                CrystalUi.Ring(new Rect(x - half, top - half, half * 2f, half * 2f), struck > 0f ? Color.white : HeartParts.Gold, struck > 0f ? struck : 1f);
                if (struck > 0f) CrystalUi.Glow(new Rect(x - half * 1.6f, top - half * 1.6f, half * 3.2f, half * 3.2f), new Color(1f, 0.9f, 0.6f, 0.5f));
            }
        }

        private static void DrawClock(Rect r, string text, float share, Color c)
        {
            CrystalUi.Panel(r, c, 0.9f);
            CrystalUi.Bar(new Rect(r.x + 10f, r.yMax - 10f, r.width - 20f, 5f), share, c, 0.5f);
            UIKit.Text(new Rect(r.x, r.y + 2f, r.width, r.height - 12f), text, 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        /// <summary>The other fighters with their health, at the left.</summary>
        private void DrawFriends(HeartfallBook b, float H)
        {
            for (int i = 1; i < _run.Party.Count; i++)
            {
                BattleFighter f = _run.Party[i];
                Rect r = new Rect(24f, H * 0.34f + (i - 1) * 52f, 230f, 44f);
                Color c = CrystalUi.Family(f.Family);
                CrystalUi.Panel(r, c, 0.75f);
                FighterState st = b.Who[i].State;
                UIKit.Text(new Rect(r.x + 12f, r.y + 3f, 130f, 20f), f.Name, 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Text(new Rect(r.x + 120f, r.y + 3f, 98f, 20f), st == FighterState.Down ? "DOWN" : st == FighterState.Out ? "OUT" : f.IsOne ? "ONE" : _run.Team != null && _run.Team.Charge(i) >= 1f ? "READY" : "", 15, st == FighterState.Up ? HeartParts.Gold : Danger, TextAnchor.MiddleRight, FontStyle.Bold);
                CrystalUi.Bar(new Rect(r.x + 12f, r.y + 26f, r.width - 24f, 10f), st == FighterState.Down ? b.Who[i].Left / HeartfallRules.DownSeconds : st == FighterState.Out ? 0f : b.Who[i].Share, st == FighterState.Up ? c : Danger, 0.7f);
            }
        }

        private void DrawDown(HeartfallBook b, float W, float H)
        {
            int me = _run.Party.Mine.Index;
            float left = b.Who[me].Left, u = Mathf.Clamp01(left / HeartfallRules.DownSeconds);
            UIKit.Tex(new Rect(0f, 0f, W, H), UIKit.Vignette, new Color(0.5f, 0.02f, 0.05f, 0.75f - 0.25f * u));
            Rect ring = new Rect(W * 0.5f - 62f, H * 0.62f, 124f, 124f);
            CrystalUi.Glow(new Rect(ring.x - 40f, ring.y - 40f, 204f, 204f), new Color(1f, 0.5f, 0.35f, 0.45f));
            CrystalUi.Ring(ring, left < 3f ? Danger : HeartParts.Gold, u);
            UIKit.Text(ring, Mathf.CeilToInt(left).ToString(), 52, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(0f, ring.y - 88f, W, 50f), "DOWN, NOT OUT", 42, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(0f, ring.y - 42f, W, 30f), "Beat one enemy and you rise. Your pet fights for it too.", 22, CrystalUi.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(0f, ring.yMax + 8f, W, 28f), PadWords.Active ? MoveBook.PadNames("RB: palm blast     Hold RB: beam") : "Left mouse: palm blast     Hold it: beam", 20, CrystalUi.Soft, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
    }
}
