namespace NeonSyndicate
{
    /// <summary>The loot world and the colours chosen in the settings: the chest marks on both maps follow them at once.</summary>
    public sealed partial class LootWorld
    {
        /// <summary>Paints the chest marks again after the colour set was changed. The glow of a chest that already stands near
        /// Malik stays until the chest is built again.</summary>
        public void RepaintMarks() { RefreshBlips(); }
    }
}
