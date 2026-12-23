namespace NeonSyndicate
{
    /// <summary>HUD: the controls help over the running game (F1, or LT with View). Each press turns a page, the last one closes it. In a
    /// vehicle the driving page comes first.</summary>
    public sealed partial class Hud
    {
        private readonly ControlsPage _helpPage = new ControlsPage();

        /// <summary>Opens the help, turns its page, or closes it after the last page.</summary>
        public void TurnHelp()
        {
            if (!_help)
            {
                _help = true;
                _helpPage.Rewind();
            }
            else if (!_helpPage.TurnPage()) _help = false;
        }

        private void DrawHelp(float W, float H)
        {
            bool driving = Game.Player != null && Game.Player.InVehicle;
            string next = MenuDebug.PadShown ? Pad.Glyph(PadChords.Help.Hold) + " + " + Pad.Glyph(PadChords.Help.Press) : "F1";
            _helpPage.DrawOverlay(W, H, driving, next);
        }
    }
}
