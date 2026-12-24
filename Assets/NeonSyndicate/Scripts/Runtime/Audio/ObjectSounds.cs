using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the world objects: opening (the voice of the family that opens it, over the matter it is made of,
    /// at a pitch for its size), the dull knock of the wrong crystal, digging, breaking, reading and linking. Every
    /// play is pitched a little differently, so forty urns never sound like one machine. Clips are kept by the bank of
    /// the place sounds and played through the game's pooled voices.
    /// </summary>
    public static class ObjectSounds
    {
        private const int Sorts = 6, SortOpen = 0, SortRefuse = 1, SortDig = 2, SortBreak = 3, SortRead = 4, SortLink = 5;
        private const float Full = 4f, Gone = 48f;

        private static BattleVoiceGate _gate;
        private static int _plays;
        private static bool _warm;

        /// <summary>Forgets what was played. Call from the hub in GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            _gate = null;
            _plays = 0;
            _warm = false;
        }

        private static int Fam(WarFamily f) { return (int)f & 3; }

        /// <summary>Asks for every object sound to be made (45 short clips, under 3 MB). PlaceSounds.Warm calls it; call it at the boot step of the world objects too.</summary>
        public static void Warm()
        {
            if (_warm) return;
            _warm = true;
            for (int f = 0; f < PlaceSynth.Families; f++)
                for (PlaceClip c = PlaceClip.ObjOpen; c < PlaceClip.Casket; c++) PlaceClipBank.Want(c, f, PlaceClipBank.Shared, false);
            for (int m = 0; m < PlaceSynth.Matters; m++) PlaceClipBank.Want(PlaceClip.Matter, m, PlaceClipBank.Shared, false);
        }

        /// <summary>At most three of a sort within 60 ms: a row of urns broken by one blast stays a handful of sounds.</summary>
        private static bool May(int sort)
        {
            if (_gate == null) _gate = new BattleVoiceGate(Sorts);
            return _gate.Allow(sort, Time.unscaledTime, 0);
        }

        private static void Play(PlaceClip c, int index, Vector3 at, float volume, float pitch)
        {
            Warm();
            _plays++;
            PlaceSounds.Shot(c, index, PlaceClipBank.Shared, at, volume, pitch * PlaceSynth.Vary(_plays, (int)c), false, Full, Gone);
        }

        /// <summary>
        /// It opens, struck by the family it needed. The pay-off of the sound falls 0.6 s in, when the opening is over.
        /// A breakable breaks, a node gives way and a stele is read instead: those have their own sounds.
        /// </summary>
        public static void Open(ObjKind k, WarFamily f, Vector3 at)
        {
            if (k == ObjKind.Breakable) { Break(f, at); return; }
            if (k == ObjKind.Node) { Dig(f, at, 2); return; }
            if (k == ObjKind.Stele) { Read(f, at); return; }
            if (!May(SortOpen)) return;
            float size = PlaceSynth.KindSize((int)k);
            Play(PlaceClip.ObjOpen, Fam(f), at, 1f, size);
            Play(PlaceClip.Matter, PlaceSynth.Matter((int)k), at, 0.7f, size);
        }

        /// <summary>He struck it with the wrong family: a dull knock and a hint of the right one.</summary>
        public static void Refuse(ObjKind k, WarFamily needs, Vector3 at)
        {
            if (!May(SortRefuse)) return;
            Play(PlaceClip.ObjRefuse, Fam(needs), at, 0.8f, PlaceSynth.KindSize((int)k));
        }

        /// <summary>A strike into a node of the family: hit 0 and 1 are the two strikes, 2 (or more) is the one it gives way on.</summary>
        public static void Dig(WarFamily f, Vector3 at, int hit)
        {
            if (!May(SortDig)) return;
            Play(hit >= 2 ? PlaceClip.ObjDigLast : hit == 1 ? PlaceClip.ObjDig2 : PlaceClip.ObjDig, Fam(f), at, 0.9f, 1f);
        }

        /// <summary>A breakable breaks: one of three sounds of the family.</summary>
        public static void Break(WarFamily f, Vector3 at)
        {
            if (!May(SortBreak)) return;
            Play(PlaceClip.ObjBreak + (_plays % 3), Fam(f), at, 0.9f, 1f);
        }

        /// <summary>A stele is read: three quiet notes of the family.</summary>
        public static void Read(WarFamily f, Vector3 at)
        {
            if (!May(SortRead)) return;
            Play(PlaceClip.ObjRead, Fam(f), at, 0.8f, 1f);
        }

        /// <summary>Two objects are linked: heard between them.</summary>
        public static void Link(WarFamily f, Vector3 from, Vector3 to)
        {
            if (!May(SortLink)) return;
            Play(PlaceClip.ObjLink, Fam(f), (from + to) * 0.5f, 0.85f, 1f);
        }

        /// <summary>
        /// Debug: all objects one after another, each named in the Console: the 25 kinds opening (in the family of their
        /// group, at their size), then for each family the refusal, the three dig strikes, the three breaks, the reading
        /// and the link, then the five matters.
        /// </summary>
        public static void DebugRow()
        {
            Warm();
            PlaceSounds.DebugChord(0);
            for (int k = 0; k < PlaceSynth.Kinds; k++)
            {
                int f = k < 20 ? k / 5 : 0;
                ObjKind kind = (ObjKind)k;
                PlaceClip c = kind == ObjKind.Breakable ? PlaceClip.ObjBreak : kind == ObjKind.Node ? PlaceClip.ObjDigLast : kind == ObjKind.Stele ? PlaceClip.ObjRead : PlaceClip.ObjOpen;
                PlaceSounds.RowAdd("object " + kind + " opens (" + (WarFamily)f + ", matter " + PlaceSynth.Matter(k) + ")", c, f, PlaceClipBank.Shared, PlaceSynth.KindSize(k));
            }
            for (int f = 0; f < PlaceSynth.Families; f++)
                for (PlaceClip c = PlaceClip.ObjRefuse; c < PlaceClip.Casket; c++)
                    PlaceSounds.RowAdd("object " + (WarFamily)f + ": " + c, c, f, PlaceClipBank.Shared, 1f);
            for (int m = 0; m < PlaceSynth.Matters; m++) PlaceSounds.RowAdd("object matter " + m, PlaceClip.Matter, m, PlaceClipBank.Shared, 1f);
            Log.Info("Object sounds: row of " + (PlaceSynth.Kinds + PlaceSynth.Families * 9 + PlaceSynth.Matters) + " sounds");
        }
    }
}
