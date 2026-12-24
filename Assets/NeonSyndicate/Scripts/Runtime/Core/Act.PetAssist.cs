namespace NeonSyndicate
{
    /// <summary>
    /// The pet assist button (U, or LB with D-pad up) while the heart wheel is open: the wheel owns the input then, so the
    /// ordinary "held" property would read false and the wheel would close at once.
    /// </summary>
    public static partial class Act
    {
        /// <summary>The pet assist button is held, also while a wheel owns the input. On a pad letting go of either button ends it.</summary>
        public static bool CompanionAssistHeldRaw
        {
            get { return !GInput.Broken && (GInput.Held(Keys.CompanionAssist) || PetKeyHeld || (Pad.Connected && Pad.Held(PadButton.LB) && Pad.Held(PadButton.DUp))); }
        }
    }
}
