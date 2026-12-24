using System;
using UnityEngine;

namespace NeonSyndicate
{
    // The same run in two other places: a breach that shuts a hidden place (a room, nothing on the map, no streak, no chest),
    // and the endless one on the floor of the Proving Ring, where RingSystem holds him, catches his fall and shows the result.
    public sealed partial class HordeSystem
    {
        /// <summary>True while a breach room runs.</summary>
        public static bool RoomRunning { get { return Instance != null && Instance._run != null && Instance._run.Kind == HordeKind.Room; } }

        /// <summary>
        /// Opens a breach inside a hidden place: the tear stands at its far side, the waves come, with a boss at the end when it
        /// is wished. done hears once whether he won. False when it cannot begin; then done is never called.
        /// </summary>
        public static bool BeginRoom(Vector3 centre, float radius, int tier, WarFamily family, int waves, bool boss, Action<bool> done)
        {
            HordeSystem s = Instance;
            PlayerController p = Game.Player;
            if (s == null || p == null) return false;
            string why = s._run != null ? "A breach is open already." : Problem();
            if (why != null)
            {
                Log.Info(LogPrefix + "A breach room cannot begin: " + why);
                return false;
            }
            tier = Mathf.Clamp(tier, 1, HordeRules.Tiers);
            radius = Mathf.Clamp(radius, 6f, 60f);
            // The far side of the room, seen from him, as long as the way there is free; else the middle.
            Vector3 way = MathUtil.Flat(centre - p.transform.position);
            way = way.sqrMagnitude > 1f ? way.normalized : MathUtil.Flat(p.transform.forward).normalized;
            Vector3 at = Floor(centre), far = Floor(centre + way * (radius * 0.55f));
            if (Mathf.Abs(far.y - at.y) < 1.5f && !Physics.Linecast(at + Vector3.up * 1.4f, far + Vector3.up * 1.4f + way * 1.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at = far;
            return s.Begin(new Run
            {
                Kind = HordeKind.Room, At = at, Centre = centre, Reach = radius + 14f, Tier = tier, Waves = Mathf.Clamp(waves, 1, 12), Family = family, Boss = boss, Done = done
            });
        }

        /// <summary>Folds a breach room at once (he left the place). Its done hears false.</summary>
        public static void AbortRoom()
        {
            if (RoomRunning) Instance.Lose("the place shuts", false);
        }

        private static Vector3 Floor(Vector3 at)
        {
            float y;
            if (CreatureDirector.GroundAt(at + Vector3.up * 0.5f, 1.5f, out y) && Mathf.Abs(y - at.y) < 6f) at.y = y;
            return at;
        }

        // ================================================================== the endless breach of the Proving Ring

        /// <summary>True while the endless breach runs.</summary>
        public static bool EndlessRunning { get { return Instance != null && Instance._run != null && Instance._run.Kind == HordeKind.Endless; } }
        /// <summary>The best wave he ever finished.</summary>
        public static int EndlessBest { get { return Book.EndlessBest; } }
        /// <summary>Of the endless breach that runs or ran last: the waves he finished, the bodies he broke, the crystals of each family he got, and whether it was his best.</summary>
        public static int EndlessWaves { get; private set; }
        public static int EndlessKills { get; private set; }
        public static int EndlessPaid { get; private set; }
        public static bool EndlessNewBest { get; private set; }

        /// <summary>RingSystem has begun a bout of this kind: the tear opens at the rim of the floor.</summary>
        public static bool BeginEndless(Vector3 centre, float radius, Vector3 tearAt, WarFamily family)
        {
            HordeSystem s = Instance;
            if (s == null || Game.Player == null) return false;
            if (s._run != null) s.Lose("another breach opens", true);
            EndlessWaves = EndlessKills = EndlessPaid = 0;
            EndlessNewBest = false;
            return s.Begin(new Run { Kind = HordeKind.Endless, At = tearAt, Centre = centre, Reach = radius + 14f, Tier = HordeRules.EndlessTier(1), Waves = 5, Family = family });
        }

        /// <summary>The bout is over: the echoes go. The numbers of the run stay readable above.</summary>
        public static void EndEndless()
        {
            if (!EndlessRunning) return;
            EndlessKills = Instance._run.Kills;
            Instance.Lose("the bout is over", false);
        }

        /// <summary>A wave of the endless breach is finished: the best one is kept, and each fifth new best pays two crystals of every family.</summary>
        private void EndlessWaveDone(Run r)
        {
            EndlessWaves = r.Wave;
            _payLine = "";
            HordeSave book = Book;
            if (r.Wave <= book.EndlessBest) return;
            book.EndlessBest = r.Wave;
            EndlessNewBest = true;
            if (r.Wave % 5 != 0) return;
            for (int f = 0; f < FamilyCrystals.Families; f++)
            {
                FamilyCrystals.Give((WarFamily)f, 2, false);
                Fly(r.At + Vector3.up * 3f, (WarFamily)f, 2);
            }
            EndlessPaid += 2;
            _payLine = "New best: +2 crystals of every family";
        }
    }
}
