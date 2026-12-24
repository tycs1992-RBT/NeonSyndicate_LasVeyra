using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>Copies what the page NEXT remembers between two guidance blocks (loading and saving). Pure.</summary>
    public static class NextStepSave
    {
        /// <summary>Copies every NEXT field. Lists are new ones, and a list that is missing in an old save becomes an empty one.</summary>
        public static void Copy(GuidanceSave from, GuidanceSave to)
        {
            if (from == null || to == null) return;
            to.NextVersion = from.NextVersion;
            to.NextPlayed = from.NextPlayed;
            to.NextCardAt = from.NextCardAt;
            to.NextCityCard = from.NextCityCard;
            to.NextAreas = List(from.NextAreas);
            to.NextShown = List(from.NextShown);
            to.NextShownAt = List(from.NextShownAt);
            to.NextRested = List(from.NextRested);
        }

        private static List<T> List<T>(List<T> from) { return from != null ? new List<T>(from) : new List<T>(); }
    }
}
