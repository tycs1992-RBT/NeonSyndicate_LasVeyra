using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The music of the street, recorded pieces by role: a club behind a door (street_0, only the low parts come through), the
    /// street musician (street_1) and the tune at the court (street_2). Without a piece for it a place stays silent.
    /// </summary>
    public static class LookStreetMusic
    {
        public enum Tune { Club, Street, Court, Count }

        /// <summary>Clears everything (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics() { StreetTune.ResetStatics(); }

        /// <summary>The role of a tune in tracks.txt.</summary>
        public static string Role(Tune tune) { return TuneRole.Street((int)tune); }

        /// <summary>The clip a tune plays right now, or null. Nothing is made or read by asking.</summary>
        public static AudioClip Clip(Tune tune) { return StreetTune.ClipOf(Role(tune)); }

        /// <summary>Puts a tune at a place; its owner sets the volume. Null when this PC has no piece for it.</summary>
        public static AudioSource Play(Tune tune, Transform parent, Vector3 world, float near, float far)
        {
            if (parent == null || !TuneClips.May(Role(tune))) return null;
            GameObject go = new GameObject("Music " + tune);
            go.transform.SetParent(parent, false);
            go.transform.position = world;
            AudioSource s = go.AddComponent<AudioSource>();
            s.loop = false;
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = near;
            s.maxDistance = far;
            s.volume = 0f;
            bool club = tune == Tune.Club;
            StreetTune.Add(s, Role(tune), club ? 2f : 18f, club ? 5f : 40f, club);
            return s;
        }

        /// <summary>True when street music belongs to the place where he stands (the music on foot then keeps quiet).</summary>
        public static bool Near(Vector3 at) { return StreetTune.Near(at); }
    }
}
