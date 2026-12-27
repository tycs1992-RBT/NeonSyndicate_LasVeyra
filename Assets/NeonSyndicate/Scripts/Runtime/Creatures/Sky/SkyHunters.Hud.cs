using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the screen says in a fight in the air: over a hunter that shows a sign stands the answer, and an arrow at the edge points to one he does not see.</summary>
    public sealed partial class SkyHunters
    {
        /// <summary>The answer to an attack, in few words with its button.</summary>
        private static string AnswerTo(SkyMove m)
        {
            bool pad = Pad.Connected && Pad.LastUsed;
            string roll = pad ? "[" + Pad.Tag(PadButton.East) + "]" : "[Shift]", race = pad ? "[hold " + Pad.Tag(PadButton.East) + "]" : "[hold Shift]";
            switch (m)
            {
                case SkyMove.TalonPass:
                case SkyMove.GaleLane:
                case SkyMove.Stoop: return "ROLL  " + roll + "  or bite it";
                case SkyMove.WingGale: return "RACE THROUGH  " + race;
                case SkyMove.DarkPull:
                case SkyMove.ClawFall: return "RACE OUT  " + race;
                case SkyMove.NightDive: return pad ? "SINK  [" + Pad.Tag(PadButton.L3) + "]" : "SINK  [Ctrl]";
                case SkyMove.FireSweep: return pad ? "CLIMB  [" + Pad.Tag(PadButton.South) + "]" : "CLIMB  [Space]";
                case SkyMove.BeakChain: return pad ? "GUARD  [" + Pad.Tag(PadButton.LB) + "]" : "GUARD  [RMB]";
                case SkyMove.FeatherStorm: return "THROUGH A GAP";
                case SkyMove.EmberMines: return "FLY ROUND THE COALS";
                case SkyMove.TailWhip: return "KEEP OFF ITS TAIL";
                default: return "TURN AWAY";
            }
        }

        private void DrawHud(float W, float H)
        {
            PlayerController p = Game.Player;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (p == null || cam == null || _all.Count == 0) return;
            for (int i = 0; i < _all.Count; i++)
            {
                SkyHunter h = _all[i];
                if (h.Body == null || h.Body.IsDead) continue;
                bool sign = h.Phase == SkyPhase.Sign || (h.Phase == SkyPhase.Strike && (h.Move == SkyMove.EmberMines || h.Move == SkyMove.BeakChain || h.Move == SkyMove.DarkPull));
                bool open = h.Phase == SkyPhase.Open || h.Phase == SkyPhase.Tumble;
                if (!sign && !open) continue;
                Vector3 head = h.Body.HeadPosition, view = cam.WorldToViewportPoint(head);
                Color ink = sign ? MarkColors.Enemy(new Color(1f, 0.32f, 0.2f)) : new Color(1f, 0.86f, 0.42f);
                string line = sign ? AnswerTo(h.Move) : "OPEN: STRIKE IT";
                if (view.z > 0f && view.x > 0.04f && view.x < 0.96f && view.y > 0.12f && view.y < 0.97f)
                {
                    Vector2 g = new Vector2(view.x * W, (1f - view.y) * H - 26f - 60f * h.Body.Size / Mathf.Max(6f, view.z));
                    g.y = Mathf.Max(64f, g.y);
                    UIKit.Text(new Rect(g.x - 200f, g.y - 14f, 400f, 28f), line, 18, ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                    continue;
                }
                if (!sign) continue;
                Vector3 local = cam.transform.InverseTransformPoint(head);
                float ang = Mathf.Atan2(local.x, local.z);
                Vector2 at = new Vector2(W * 0.5f + Mathf.Sin(ang) * W * 0.34f, H * 0.5f - Mathf.Cos(ang) * H * 0.34f);
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang * Mathf.Rad2Deg, at * UIKit.Scale);
                UIKit.Tex(new Rect(at.x - 24f, at.y - 24f, 48f, 48f), UIKit.Arrow, ink);
                GUI.matrix = m;
                UIKit.Text(new Rect(at.x - 200f, at.y + 24f, 400f, 26f), line, 17, ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }
    }
}
