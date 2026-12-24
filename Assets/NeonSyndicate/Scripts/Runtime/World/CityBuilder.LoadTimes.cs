using System;
using System.Collections;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The last long steps of the city build: each has its own line on the loading picture, and what takes long is written to the log.</summary>
    public sealed partial class CityBuilder
    {
        /// <summary>Runs one part of the build; a part that takes more than a third of a second leaves a line in the log.</summary>
        internal static void Timed(string what, Action work)
        {
            float from = Time.realtimeSinceStartup;
            work();
            float took = Time.realtimeSinceStartup - from;
            if (took >= 0.33f) Log.Info("[LOAD] city part " + what + " took " + took.ToString("0.00") + " s.");
        }

        /// <summary>Realm landscape, Gothic Heart and the fractured wilds, one after the other with a picture in between.</summary>
        private IEnumerator BuildRealms(Action<float, string> progress)
        {
            Timed("spine", BuildSpine04O);
            if (progress != null) progress(0.87f, "Raising cliffs and crystal");
            yield return null;
            Timed("realm landscape", BuildRealmLandscape04OB);
            if (progress != null) progress(0.88f, "Building the Gothic Heart");
            yield return null;
            Timed("gothic heart", BuildGothicHeartH3);
            if (progress != null) progress(0.89f, "Growing the fractured wilds");
            yield return null;
            Timed("fractured wilds", BuildFracturedWilds04OC);
            Timed("surface sources", SealSurfaceSourcesWR02);
        }
    }
}
