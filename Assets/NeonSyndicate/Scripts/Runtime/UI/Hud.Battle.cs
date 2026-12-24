using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the crystal battle draws in the middle of the screen: the aiming cross of the far move and the filling marks over the enemies.</summary>
    public sealed partial class Hud
    {
        private static readonly Vector2[] CrossWays = { new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-1f, 0f) };

        /// <summary>Four crystal points around the middle in the colour of the main gauntlet. They close in while the crystal charges.</summary>
        private static void DrawFarCross(float W, float H, PlayerController p)
        {
            Color light = LookPower.Light(ArmRules.Family(Gauntlets.Main));
            Vector2 c = new Vector2(W * 0.5f, H * 0.5f);
            float charge = ArmWeapons.Instance != null ? ArmWeapons.Instance.Charge : 0f, gap = Mathf.Lerp(24f, 11f, charge), size = Mathf.Lerp(9f, 13f, charge);
            bool ready = ArmWeapons.Instance == null || ArmWeapons.Instance.FarReady;
            light.a = ready ? 0.95f : 0.4f;
            for (int i = 0; i < CrossWays.Length; i++) Gem(c + CrossWays[i] * gap, size, CrossWays[i].x != 0f, light);
            UIKit.Tex(new Rect(c.x - 2.5f, c.y - 2.5f, 5f, 5f), UIKit.Circle, new Color(1f, 1f, 1f, light.a));
        }

        /// <summary>A small stretched crystal, drawn as a stack of short lines (no picture needed).</summary>
        private static void Gem(Vector2 c, float half, bool flat, Color light)
        {
            const int rows = 5;
            for (int i = -rows; i <= rows; i++)
            {
                float along = half * i / rows, wide = Mathf.Max(1f, half * 0.42f * (1f - Mathf.Abs(i) / (float)(rows + 1)));
                Color k = i < 0 == flat ? Color.Lerp(light, Color.white, 0.35f) : light;
                k.a = light.a;
                float thick = half / rows + 0.6f;
                UIKit.Rect(flat ? new Rect(c.x + along - thick * 0.5f, c.y - wide, thick, wide * 2f) : new Rect(c.x - wide, c.y + along - thick * 0.5f, wide * 2f, thick), k);
            }
        }

        /// <summary>Three small crystals over an enemy fill while the main gauntlet works on its mark (registered by ArmWeapons).</summary>
        internal static void DrawFills(float w, float h)
        {
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null || !Act.Bare) return;
            List<CharacterBase> working = GauntletMarks.UnderWay();
            for (int i = 0; i < working.Count; i++)
            {
                WarFamily family;
                CharacterBase c = working[i];
                float full = GauntletMarks.Filled(c, out family);
                if (full <= 0f || c.IsDead || ResonanceSystem.StateOf(c) != ResonanceState.None) continue;
                Vector3 sp = cam.WorldToScreenPoint(c.HeadPosition + Vector3.up * 0.62f);
                if (sp.z <= 0.1f || sp.z > 40f) continue;
                float k = UIKit.Scale;
                Vector2 g = new Vector2(sp.x / k, (Screen.height - sp.y) / k - 24f);
                Color light = LookPower.Light(ArmRules.Family((ArmKind)(int)family));
                int lit = Mathf.Clamp(Mathf.FloorToInt(full * MarkRules.Need + 0.01f), 0, 3);
                for (int n = 0; n < 3; n++) Gem(new Vector2(g.x + (n - 1) * 15f, g.y), n < lit ? 7f : 5f, false, n < lit ? light : new Color(light.r * 0.35f, light.g * 0.35f, light.b * 0.35f, 0.7f));
            }
        }
    }
}
