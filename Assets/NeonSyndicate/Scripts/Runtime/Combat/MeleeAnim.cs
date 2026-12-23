namespace NeonSyndicate
{
    /// <summary>Body motion the animator plays for a move (key poses in HumanoidPose: wind-up, strike, follow-through).</summary>
    public enum MeleeAnim
    {
        Jab, Cross, Hook, Uppercut,
        SlashRight, SlashLeft, Stab, Overhead,
        HomeRun, Thrust, Slam, SpinSlash, Flurry,
        ShieldBash,
        /// <summary>A push kick into the middle of the body.</summary>
        Kick,
        /// <summary>From low at the side up across the body.</summary>
        RisingSlash
    }
}
