using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The HUD's own stones: the colours of its bars, the health stone with the pale shard of what was just lost, and the map
    /// in its eight-sided frame. The pieces themselves come from CrystalUi.
    /// </summary>
    public sealed partial class Hud
    {
        /// <summary>How dark the empty part of a bar is.</summary>
        private const float BarGround = 0.70f;
        private static readonly Color StaminaStone = new Color(0.36f, 0.90f, 0.52f), SpentStone = new Color(0.62f, 0.64f, 0.30f), EnergyStone = new Color(0.46f, 0.74f, 1f);
        private static readonly Color TonicStone = new Color(0.40f, 1f, 0.84f), FoeStone = new Color(0.98f, 0.24f, 0.26f), LostStone = new Color(1f, 0.86f, 0.60f, 0.85f);
        private static readonly Color DyingStone = new Color(0.62f, 0.07f, 0.09f);

        /// <summary>Health: a red stone, behind it what was lost a moment ago, and a slow beat when little is left.</summary>
        private static void LifeStone(Rect r, float health, float ghost)
        {
            Color c = health < 0.25f ? Color.Lerp(DyingStone, CrystalUi.Life, Mathf.PingPong(Time.unscaledTime * 3f, 1f)) : CrystalUi.Life;
            CrystalUi.Bar(r, ghost, LostStone, 0.82f);
            CrystalUi.Fill(r, health, c);
        }

        /// <summary>The map's picture in its frame, and the plate below it that carries the chosen power.</summary>
        private static void DrawMapStone(float x, float y, float width, float height)
        {
            Rect map = new Rect(x, y, width, height);
            CrystalUi.Panel(new Rect(x - 4f, y + height + 3f, width + 8f, 28f), CrystalUi.Pale, 0.75f, 0.55f);
            if (Game.Minimap != null && Game.Minimap.Texture != null) CrystalUi.MapPicture(map, Game.Minimap.Texture, 1f);
            CrystalUi.MapFrame(map, 1f);
        }
    }
}
