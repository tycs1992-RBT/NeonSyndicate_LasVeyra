using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The places of the side jobs, for the Jobs page of the phone (show on map).</summary>
    public sealed partial class Activities
    {
        /// <summary>One side job with its place in the city.</summary>
        public struct Spot
        {
            /// <summary>The name of the job.</summary>
            public string Title;
            /// <summary>What kind of job it is and whether it is done.</summary>
            public string Small;
            /// <summary>Where it starts.</summary>
            public Vector3 At;
        }

        /// <summary>What a race is called on the map, in hints and in the list of things to do (one word for all of them).</summary>
        public const string RaceWord = "Rider's race";

        /// <summary>The name of a kind of ride work as the player reads it. The kind itself stays the word the code compares.</summary>
        private static string JobShown(string kind)
        {
            return kind == "Taxi" ? "Wayfarer rides" : kind == "Vigilante" ? "Ward watch" : "Healer runs";
        }

        /// <summary>Adds the ringing payphone and the nearest two races and two rampages that are open; unfinished ones first.</summary>
        public void Spots(Vector3 from, List<Spot> into)
        {
            if (into == null) return;
            if (_ringing != null) into.Add(new Spot { Title = "Calling stone", Small = "It rings now, a contract", At = _ringing.Position });
            List<Spot> all = new List<Spot>();
            if (IsUnlocked(RaceUnlock))
                foreach (RaceInfo r in _races) all.Add(new Spot { Title = r.Name, Small = Completed.Contains(r.Id) ? "Race, won" : RaceWord, At = r.TriggerPos });
            Nearest(from, all, into);
            all.Clear();
            if (IsUnlocked(RampageUnlock))
                foreach (RampageInfo r in _rampages) if (!Completed.Contains(r.Id)) all.Add(new Spot { Title = r.Name, Small = "Rout", At = r.Pos });
            Nearest(from, all, into);
        }

        private static void Nearest(Vector3 from, List<Spot> all, List<Spot> into)
        {
            all.Sort((a, b) =>
            {
                bool da = a.Small.EndsWith("won"), db = b.Small.EndsWith("won");
                return da != db ? (da ? 1 : -1) : MathUtil.FlatDistance(a.At, from).CompareTo(MathUtil.FlatDistance(b.At, from));
            });
            for (int i = 0; i < all.Count && i < 2; i++) into.Add(all[i]);
        }
    }
}
