using UnityEngine;

namespace NeonSyndicate
{
    // What the gameplay HUD shows of a breach: one panel of crystal at the top with the wave, the bodies that are left and the
    // streak, the warning when he goes too far, and after a win the clock to the next breach.
    public sealed partial class HordeSystem
    {
        private const float PanelWide = 500f, PanelHigh = 82f;
        private static readonly Color Danger = new Color(1f, 0.35f, 0.35f);

        // The words are put together only when a number in them changes.
        private string _title = "", _under = "", _leftText = "", _awayText = "", _clockText = "", _payLine = "";
        private int _titleKey = -1, _leftShown = -1, _awayShown = -1, _clockShown = -1;
        private float _barShown = 1f, _wordsAt;

        private void DrawHud(float W, float H)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            if (_run != null) DrawRun(_run, W, H);
            else if (_streak > 0 && !RingSystem.BoutRunning) DrawStreak(W);
        }

        // ================================================================== while it runs

        private void DrawRun(Run r, float W, float H)
        {
            Color tint = CrystalUi.Family(r.Family);
            int key = (int)r.Stage * 1000 + r.Wave * 8 + (r.LeaderDown ? 1 : 0);
            if (key != _titleKey)
            {
                _titleKey = key;
                _title = TitleOf(r);
                _under = UnderOf(r);
                _barShown = r.Stage == HordeStage.Wave ? 0f : _barShown;
            }
            // Counted, not guessed: what still waits in the tear and what stands, swarmers and full enemies together.
            int left = r.Stage == HordeStage.Wave ? Mathf.Max(0, r.Total - r.Poured) + (r.Swarm != null ? r.Swarm.Alive : 0) + r.Queue.Count + FoesAlive : 0;
            if (left != _leftShown)
            {
                _leftShown = left;
                _leftText = left.ToString();
            }
            Rect box = new Rect((W - PanelWide) * 0.5f, 14f, PanelWide, PanelHigh);
            CrystalUi.Panel(box, tint, 0.88f);
            BreachLook.Icon(new Rect(box.x + 14f, box.y + 10f, 50f, 60f), r.Family, r.Tier);
            float x = box.x + 78f, w = box.width - 78f - 98f;
            UIKit.Text(new Rect(x, box.y + 7f, w, 28f), _title, 22, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            float want = r.Stage == HordeStage.Wave ? (r.Total > 0 ? 1f - Mathf.Clamp01(left / (float)(r.Total + 1)) : 0f)
                : r.Stage == HordeStage.Boss && r.Leader != null ? r.Leader.HealthShare
                : r.Stage == HordeStage.Breath || r.Stage == HordeStage.Opening ? 1f - Mathf.Clamp01(r.T / (r.Stage == HordeStage.Breath ? HordeRules.Breath : OpeningSeconds)) : 1f;
            _barShown = Mathf.MoveTowards(_barShown, want, Time.unscaledDeltaTime * 1.6f);
            if (r.Stage != HordeStage.Boss) CrystalUi.Bar(new Rect(x, box.y + 38f, w, 14f), _barShown, tint, 0.7f);
            bool pays = _payLine.Length > 0 && (r.Stage == HordeStage.Breath || r.Stage == HordeStage.BossComes);
            UIKit.Text(new Rect(x, box.y + (r.Stage == HordeStage.Boss ? 42f : 54f), w, 22f), pays && r.T < 2.6f ? _payLine : _under, 15, pays && r.T < 2.6f ? CrystalUi.Gold : CrystalUi.Soft, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (r.Stage == HordeStage.Wave)
            {
                UIKit.Text(new Rect(box.xMax - 98f, box.y + 6f, 84f, 40f), _leftText, 34, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.Text(new Rect(box.xMax - 98f, box.y + 42f, 84f, 18f), "LEFT", 13, CrystalUi.Soft, TextAnchor.MiddleRight, FontStyle.Bold);
            }
            if (r.Kind == HordeKind.Breach) Gems(new Rect(box.xMax - 98f, box.y + 60f, 84f, 14f), StreakOf(r));
            if (r.Away > 0.4f) DrawAway(r, W, H);
        }

        private void DrawAway(Run r, float W, float H)
        {
            int left = Mathf.Max(1, Mathf.CeilToInt(HordeRules.LeaveSeconds - r.Away));
            if (left != _awayShown)
            {
                _awayShown = left;
                _awayText = "Back to the breach, or it folds: " + left;
            }
            Rect warn = new Rect((W - 560f) * 0.5f, H * 0.36f, 560f, 56f);
            CrystalUi.Panel(warn, Danger, 0.9f);
            UIKit.Text(warn, _awayText, 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static string TitleOf(Run r)
        {
            bool endless = r.Kind == HordeKind.Endless;
            switch (r.Stage)
            {
                case HordeStage.Opening: return endless ? "ENDLESS BREACH" : HordeRules.Tier(r.Tier).Name.ToUpperInvariant() + ", TIER " + r.Tier;
                case HordeStage.Wave: return endless ? "ENDLESS, WAVE " + r.Wave : "WAVE " + r.Wave + " OF " + r.Waves;
                case HordeStage.Breath: return endless || r.Wave < r.Waves ? "WAVE " + r.Wave + " BROKEN" : "SOMETHING COMES";
                case HordeStage.BossComes: return "SOMETHING COMES";
                case HordeStage.Boss: return HordeBoss.Name(BossTier(r)).ToUpperInvariant();
                default: return "THE BREACH CLOSES";
            }
        }

        /// <summary>The small line: before a wave who comes next, in a wave who is among them.</summary>
        private string UnderOf(Run r)
        {
            switch (r.Stage)
            {
                case HordeStage.Opening: return "First: " + Coming(r);
                case HordeStage.Wave: return Coming(r);
                case HordeStage.Breath: return r.Kind == HordeKind.Endless || r.Wave < r.Waves ? "Next: " + Coming(r) : "Next: " + HordeBoss.Name(BossTier(r));
                case HordeStage.BossComes: return HordeBoss.Name(BossTier(r)) + " climbs out";
                case HordeStage.Boss: return "The swarm feeds it. Break them, then strike it";
                default: return "Its crystals are yours";
            }
        }

        private static string Coming(Run r)
        {
            string text = r.Total + " " + RingRules.FamilyNames[(int)r.Family] + " and " + RingRules.FamilyNames[(int)GauntletRules.Beats(r.Family)];
            int n = r.Queue.Count;
            if (n <= 0) return text;
            int rank = 0;
            for (int i = 0; i < n; i++) rank = Mathf.Max(rank, r.Queue[i].Rank);
            string who = rank >= 2 ? "a captain" : rank == 1 ? "an elite" : n == 1 ? "a fighter" : "";
            int more = rank > 0 ? n - 1 : n == 1 ? 0 : n;
            if (who.Length > 0) text += ", " + who;
            if (more > 0) text += (who.Length > 0 ? " and " : ", ") + more + (more == 1 ? " fighter" : " fighters");
            return text;
        }

        // ================================================================== from breach to breach

        private void DrawStreak(float W)
        {
            int left = Mathf.Max(0, Mathf.CeilToInt(_streakLeft));
            if (left != _clockShown || Time.unscaledTime > _wordsAt)
            {
                _clockShown = left;
                _wordsAt = Time.unscaledTime + 0.5f;
                Mark next = Nearest(Game.PlayerPosition);
                string where = _prize != null && !_prize.Open ? "Open the chest" : next == null ? "The next breach opens soon"
                    : "Next breach " + GuidanceRules04E.DistanceText(MathUtil.FlatDistance(Game.PlayerPosition, next.At), QuestWorld.Direction(Game.PlayerPosition, next.At));
                _clockText = left / 60 + ":" + (left % 60).ToString("00") + "    " + where;
            }
            Rect box = new Rect((W - 460f) * 0.5f, 14f, 460f, 44f);
            CrystalUi.Panel(box, CrystalUi.Gold, 0.8f);
            Gems(new Rect(box.x + 14f, box.y + 14f, 96f, 16f), _streak);
            UIKit.Text(new Rect(box.x + 122f, box.y, box.width - 134f, box.height), _clockText, 19, left <= 30 ? Danger : Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        /// <summary>The streak as five small stones.</summary>
        private static void Gems(Rect r, int lit)
        {
            float step = r.width / HordeRules.TopStreak, size = Mathf.Min(step - 2f, r.height);
            for (int i = 0; i < HordeRules.TopStreak; i++) CrystalUi.Gem(new Rect(r.x + i * step, r.y, size, size), CrystalUi.Gold, i < lit ? 1f : 0f);
        }
    }
}
