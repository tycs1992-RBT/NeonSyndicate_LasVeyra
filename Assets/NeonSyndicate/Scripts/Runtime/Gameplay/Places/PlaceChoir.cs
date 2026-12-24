using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Hanging Choir. Stand in: bare ground until its maker delivers the place.</summary>
    public static class PlaceChoir
    {
        /// <summary>Builds the whole place under a root and says where everything is.</summary>
        public static PlaceParts Build(PlaceSite s, Transform root)
        {
            PlaceParts p = new PlaceParts
            {
                BreachCentre = s.Origin, GuardianCentre = s.Origin, GuardianSpawn = s.Origin, ShrineSpot = s.Origin, ShortCutEnd = s.Origin,
                BreachRadius = 20f, GuardianRadius = 16f
            };
            p.SetDoor = (door, open) => { };
            p.SetDone = done => { };
            return p;
        }

        /// <summary>The shape one sees from far away, without collision.</summary>
        public static GameObject Far(PlaceSite s) { return new GameObject("Far " + s.Name); }
    }
}
