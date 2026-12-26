using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the exchange shows on the screen: over a crystal fighter a ring that closes until his blow lands, with the letter
    /// (and, until it is learned, the word and the button) of the best answer; the crystal he carries and whether the main
    /// gauntlet beats it; his ward; the bar of a clash; and the attack waiting in the off hand.
    /// </summary>
    public sealed partial class Hud
    {
        private const float SignRange = 42f, StoneRange = 26f, EyeRange = 120f;

        /// <summary>Registered by ArmWeapons as a HUD overlay.</summary>
        internal static void DrawExchange(float w, float h)
        {
            PlayerController p = Game.Player;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (p == null || cam == null || p.IsDead || p.Combat == null) return;
            if (CrewBattle.Clashing)
            {
                DrawClash(w, h);
                return;
            }
            CharacterBase locked = p.Combat.LockTarget;
            Vector3 here = p.transform.position;
            bool eye = RelicMods.SeesFears;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.IsDead || !n.FightsWithCrystal) continue;
                bool fights = n.State == NpcState.Fight && n.Target != null && n.Target.IsPlayer;
                // The Reader's Eye reads an enemy before the fight, and from far away.
                if (!fights && !(eye && LootCombat.IsFoe(n, p.gameObject))) continue;
                float d = Vector3.Distance(n.transform.position, here);
                if (d > (eye ? EyeRange : SignRange)) continue;
                Vector2 g;
                bool seen = OnScreen(cam, n.HeadPosition + Vector3.up * 0.42f, w, h, out g);
                BattleAnswer best;
                float run, left;
                if (fights && d <= SignRange && n.CrewSign(out best, out run, out left)) DrawSign(seen ? g : AtTheEdge(cam, n.ChestPosition, w, h), best, run, d, !seen);
                if (!seen || d > StoneRange && n != locked && !eye) continue;
                bool ward = n.Ward != null && n.Ward.Up, fresh = Time.time - n.Health.LastDamageTime < 5f || ward;
                if (n == locked || fresh || d < 9f || eye) DrawStone(g, n, ward, n == locked);
            }
            DrawSignOf(BossShow.Sign, cam, here, w, h);
            DrawSignOf(HordeBoss.Sign, cam, here, w, h);
            DrawSignOf(GuardianBrain.Sign, cam, here, w, h);
            if (p.Combat.HasCaught) DrawCaught(w, h, p.Combat);
        }

        /// <summary>The same ring for a boss who winds up a crystal attack: over his head, on his chest when that is all one sees of him, else at the edge.</summary>
        private static void DrawSignOf(ICrystalSign who, Camera cam, Vector3 here, float w, float h)
        {
            BattleAnswer best;
            float run, left;
            if (who == null || !who.CrystalSign(out best, out run, out left)) return;
            Vector2 g;
            Vector3 chest = who.SignChest;
            bool seen = OnScreen(cam, who.SignHead, w, h, out g) || OnScreen(cam, chest, w, h, out g);
            DrawSign(seen ? g : AtTheEdge(cam, chest, w, h), best, run, Vector3.Distance(chest, here), !seen);
        }

        private static bool OnScreen(Camera cam, Vector3 at, float w, float h, out Vector2 g)
        {
            Vector3 sp = cam.WorldToScreenPoint(at);
            float k = Mathf.Max(0.01f, UIKit.Scale);
            g = new Vector2(sp.x / k, (Screen.height - sp.y) / k);
            return sp.z > 0.2f && g.x > 24f && g.x < w - 24f && g.y > 24f && g.y < h - 24f;
        }

        /// <summary>Where the sign of an enemy outside the picture stands: near the edge, on his side.</summary>
        private static Vector2 AtTheEdge(Camera cam, Vector3 at, float w, float h)
        {
            Vector3 l = cam.transform.InverseTransformPoint(at);
            Vector2 way = new Vector2(l.x, l.z < 0f ? Mathf.Abs(l.z) * 0.8f + 0.2f : -l.y);
            if (way.sqrMagnitude < 0.0001f) way = new Vector2(0f, 1f);
            way.Normalize();
            return new Vector2(w * 0.5f + way.x * w * 0.36f, h * 0.5f + way.y * h * 0.33f);
        }

        /// <summary>The ring closes on the letter of the answer; the moment they meet, the blow lands.</summary>
        private static void DrawSign(Vector2 g, BattleAnswer best, float run, float d, bool edge)
        {
            if (best == BattleAnswer.None) return;
            Color tint = AnswerRules.Tint(best);
            float near = Mathf.Lerp(1f, 0.78f, Mathf.InverseLerp(8f, 32f, d)), inner = 30f * near, outer = Mathf.Lerp(82f * near, inner, run);
            Vector2 c = new Vector2(g.x, edge ? g.y : g.y - 44f * near);
            tint.a = Mathf.Lerp(0.55f, 1f, run);
            CrystalUi.Ring(new Rect(c.x - outer * 0.5f, c.y - outer * 0.5f, outer, outer), tint, 1f);
            UIKit.Tex(new Rect(c.x - inner * 0.5f, c.y - inner * 0.5f, inner, inner), UIKit.Circle, new Color(0.04f, 0.05f, 0.09f, 0.72f));
            // The picture of the answer (shield, crossed blades, open hand, side step, two fists); the ring keeps its colour.
            PageIcons.Answer(PageIcons.Around(c, 38f * near), best, tint.a);
            BattleSave s = Gauntlets.Save;
            bool learned = s != null && s.Answers != null && (int)best < s.Answers.Length && s.Answers[(int)best] >= AnswerRules.LearnedAfter * (best == BattleAnswer.Guard ? 3 : 1);
            if (learned && !edge) return;
            string words = AnswerRules.Word(best) + (learned ? "" : "  " + AnswerKey(best));
            UIKit.Text(new Rect(c.x - 160f, c.y - 52f * near - 8f, 320f, 24f), words, 17, new Color(tint.r, tint.g, tint.b, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        /// <summary>The button of an answer, for the keyboard or the controller in use.</summary>
        internal static string AnswerKey(BattleAnswer a)
        {
            bool pad = Pad.Connected && Pad.LastUsed;
            switch (a)
            {
                case BattleAnswer.Guard: return pad ? "hold " + Pad.Tag(PadButton.LB) : "hold [RMB]";
                case BattleAnswer.Parry:
                case BattleAnswer.Catch: return pad ? Pad.Tag(PadButton.LB) + " as it lands" : "[RMB] as it lands";
                case BattleAnswer.Slip: return pad ? Pad.Tag(PadButton.East) + " as it lands" : "[Shift] as it lands";
                case BattleAnswer.Clash: return pad ? "hold " + Pad.Tag(PadButton.RT) : "hold [LMB]";
                default: return "";
            }
        }

        /// <summary>The crystal he carries, an arrow when the main gauntlet beats it or loses to it, and his ward.</summary>
        private static void DrawStone(Vector2 g, NpcController n, bool ward, bool locked)
        {
            Color light = LookPower.Light(ArmRules.Family((ArmKind)(int)n.CrewFamily));
            Vector2 c = new Vector2(g.x + (locked ? 70f : 0f), g.y + (locked ? 2f : -8f));
            PageIcons.Crystal(PageIcons.Around(c, 24f), n.CrewFamily);
            int edge = GauntletRules.Edge(GauntletRules.Family(Gauntlets.Main), n.CrewFamily);
            if (edge < 0 && LootGauntlets.NeverWeak(GauntletRules.Family(Gauntlets.Main))) edge = 0;
            if (edge != 0 && Act.Bare) Arrow(new Vector2(c.x + 19f, c.y), 7f, edge > 0, edge > 0 ? new Color(0.6f, 1f, 0.66f) : new Color(1f, 0.52f, 0.42f));
            if (!ward) return;
            Rect bar = new Rect(g.x - 42f, g.y + (locked ? -10f : 4f), 84f, 6f);
            CrystalUi.Bar(bar, n.Ward.Share, light, 0.85f);
        }

        private static void Arrow(Vector2 c, float size, bool up, Color k)
        {
            const int rows = 6;
            for (int i = 0; i < rows; i++)
            {
                float t = i / (float)(rows - 1), wide = size * (0.15f + 0.85f * (up ? t : 1f - t));
                UIKit.Rect(new Rect(c.x - wide, c.y - size + t * size * 2f, wide * 2f, size * 2f / rows + 0.5f), k);
            }
        }

        /// <summary>
        /// The three beats of a clash, a crystal for each: his own when he won it, the enemy's when he lost it, an empty ring
        /// while it is still to come. The timing itself is the ring of light on the knot. Until he has won a few clashes the
        /// button stands under them.
        /// </summary>
        private static void DrawClash(float w, float h)
        {
            WarFamily mine = GauntletRules.Family(Gauntlets.Main), theirs = CrewBattle.Theirs;
            float y = h * 0.79f, step = 58f;
            bool open = false;
            for (int i = 0; i < ClashRules.Beats; i++)
            {
                Vector2 c = new Vector2(w * 0.5f + (i - 1) * step, y);
                ClashBeat b = CrewBattle.BeatWas(i);
                UIKit.Tex(new Rect(c.x - 21f, c.y - 21f, 42f, 42f), UIKit.Circle, new Color(0.03f, 0.04f, 0.08f, 0.62f));
                if (b != ClashBeat.Open)
                {
                    PageIcons.Crystal(PageIcons.Around(c, 34f), b == ClashBeat.Good ? mine : theirs, b == ClashBeat.Good ? 1f : 0.55f);
                    continue;
                }
                Color ring = LookPower.Light(ArmRules.Family(Gauntlets.Main));
                ring.a = open ? 0.35f : 1f;
                CrystalUi.Ring(new Rect(c.x - 19f, c.y - 19f, 38f, 38f), ring, 1f);
                open = true;
            }
            BattleSave s = Gauntlets.Save;
            if (s != null && s.Answers != null && (int)BattleAnswer.Clash < s.Answers.Length && s.Answers[(int)BattleAnswer.Clash] >= AnswerRules.LearnedAfter) return;
            bool pad = Pad.Connected && Pad.LastUsed;
            UIKit.Text(new Rect(w * 0.5f - 260f, y + 28f, 520f, 26f), (pad ? Pad.Tag(PadButton.RB) : "[LMB]") + " as the ring closes", 18, new Color(1f, 0.94f, 0.72f, 0.95f), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static void DrawCaught(float w, float h, PlayerCombat c)
        {
            Color light = LookPower.Light(ArmRules.Family((ArmKind)(int)c.CaughtFamily));
            float y = h * 0.66f, half = 92f;
            PageIcons.Crystal(PageIcons.Around(new Vector2(w * 0.5f, y - 18f), 28f), c.CaughtFamily);
            UIKit.Text(new Rect(w * 0.5f - 200f, y - 4f, 400f, 22f), "CAUGHT: next heavy hit or power", 15, new Color(0.92f, 0.96f, 1f, 0.95f), TextAnchor.MiddleCenter, FontStyle.Bold);
            CrystalUi.Bar(new Rect(w * 0.5f - half, y + 20f, half * 2f, 5f), c.CaughtLeft, light, 0.6f);
        }
    }
}
