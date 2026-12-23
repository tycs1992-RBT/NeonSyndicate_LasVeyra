namespace NeonSyndicate
{
    /// <summary>The one place the home base asks for the level of Hearthspire's core. The level belongs to the Crystal War's book.</summary>
    public static class HearthCore
    {
        /// <summary>The level of Hearthspire's core (1 or more).</summary>
        public static int Level()
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            return war != null && war.Book != null ? System.Math.Max(1, war.Book.CoreLevel) : 1;
        }
    }
}
