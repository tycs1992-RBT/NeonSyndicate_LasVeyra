using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The hero powers' side of Abilities: the Shard Gaze beam is the twelfth selectable power (cast it with the power
    /// button and keep the button held; the player controller runs the beam itself in PlayerController.Hero.cs and
    /// drains energy through AddEnergy), it opens with the Super Leap (the first story mission, or Free Roam) without
    /// any new save field, and the beam's light is one line that is kept and moved. The dive slam and the rush strike spend
    /// crystal energy through the same bar.
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>Index of the Shard Gaze in Spells (appended after Sunbolt).</summary>
        public const int ShardGazeIndex = 11;

        /// <summary>The Shard Gaze's colour, for its beam, flashes and the HUD.</summary>
        public static Color ShardGazeColor { get { return Spells[ShardGazeIndex].Color; } }

        /// <summary>Opens the hero power with the Super Leap (an older save without the entry gains it the same way).</summary>
        private void SyncHeroUnlocksH8S()
        {
            if (Unlocked[ShardGazeIndex]) return;
            if (Game.Travel == null || !Game.Travel.LeapUnlocked) return;
            Unlocked[ShardGazeIndex] = true;
            if (!Unlocked[Mathf.Clamp(Selected, 0, Unlocked.Length - 1)]) Selected = ShardGazeIndex;
            if (Game.Hud != null) Game.Hud.Notify(PadWords.Pick("New power: Shard Gaze. Hold O and choose it, then hold B to fire.", "New power: Shard Gaze. Hold " + Pad.Tag(PadButton.LB) + " + " + Pad.Tag(PadButton.DLeft) + " and choose it, then hold " + Pad.Tag(PadButton.LB) + " + " + Pad.Tag(PadButton.RT) + " to fire."), 5f);
        }

        private LineRenderer _gazeLine;
        private int _gazeFrame;

        /// <summary>Moves the beam for this frame. It is one line that is kept, and it goes dark as soon as nobody moves it (HideGazeLine).</summary>
        public void BeamVisualH8S(Vector3 from, Vector3 to, Color color)
        {
            if (_gazeLine == null)
            {
                _gazeLine = NewBeamLine("Shard Gaze");
                // Even light from the hands to the target (the glow of the short spell beams fades toward both ends).
                _gazeLine.sharedMaterial = BattleFx.LineMat;
            }
            _gazeLine.startColor = _gazeLine.endColor = color;
            _gazeLine.SetPosition(0, from);
            _gazeLine.SetPosition(1, to);
            _gazeLine.enabled = true;
            _gazeFrame = Time.frameCount;
        }

        private void HideGazeLine()
        {
            if (_gazeLine != null && Time.frameCount > _gazeFrame + 1) _gazeLine.enabled = false;
        }

        /// <summary>Spends crystal energy for a hero move; false (and a HUD note) when the bar is too low.</summary>
        public bool SpendHeroEnergyH8S(float cost)
        {
            if (Energy < cost)
            {
                if (Game.Hud != null) Game.Hud.Notify("Not enough crystal energy.", 1.5f);
                return false;
            }
            Energy -= cost;
            return true;
        }
    }
}
