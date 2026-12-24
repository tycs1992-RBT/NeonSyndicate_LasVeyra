using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Look Revamp wardrobe, review helpers: a row of townspeople before the camera and a switch for the thin clothes.</summary>
    public static partial class LookWardrobe
    {
        /// <summary>True while everybody is forced into the thin clothes (review only).</summary>
        internal static bool Thin;
        private static LookWardrobeRow _row;

        private static void ResetDebug()
        {
            Thin = false;
            _row = null;
            FamilyAt = null;
        }

        /// <summary>
        /// First call: six townspeople of six trades (smith, courier, gardener, herb seller, scholar, rigger) stand in a row
        /// 1.6 metres before the camera and hold still. Second call: they go away again. Returns what happened in plain words.
        /// </summary>
        public static string DebugRow()
        {
            if (_row != null)
            {
                _row.Release();
                _row = null;
                return "The six townspeople are gone.";
            }
            if (!LookMats.On || Game.Cam == null) return "No row: the new look is off or there is no camera.";
            Transform cam = Game.Cam.transform;
            Vector3 ahead = cam.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 1e-4f) ahead = Vector3.forward;
            ahead.Normalize();
            Vector3 feet = Game.Player != null ? new Vector3(cam.position.x, Game.Player.transform.position.y, cam.position.z) : cam.position + Vector3.down * 1.6f;
            GameObject holder = new GameObject("Look wardrobe row");
            _row = holder.AddComponent<LookWardrobeRow>();
            _row.Begin(feet + ahead * 1.6f, ahead);
            return "Six townspeople stand 1.6 m before the camera: smith, courier, gardener, herb seller, scholar, rigger. Call again to let them go.";
        }

        /// <summary>Switches everybody to the thin clothes, and back on the next call. Returns the state in plain words.</summary>
        public static string DebugThin()
        {
            Thin = !Thin;
            int count = 0;
            foreach (LookWardrobeBody body in Object.FindObjectsByType<LookWardrobeBody>(FindObjectsSortMode.None))
            {
                body.Recheck();
                count++;
            }
            return (Thin ? "Thin clothes on " : "Clothes by distance again on ") + count + " people.";
        }

        /// <summary>Dresses one person of the row in a named outfit with the dyes of a seed. False until the body has arrived.</summary>
        internal static bool DressRow(GameObject person, string outfit, int seed)
        {
            LookWardrobeBody worn = person != null ? person.GetComponentInChildren<LookWardrobeBody>(true) : null;
            if (worn == null || worn.Worn == null) return false;
            if (worn.Body == "men" || worn.Body == "women")
            {
                Put(worn, worn.Body + "_" + outfit);
                Color pin = Pin(person);
                Dye(worn, slot => Townsfolk(worn.Outfit, slot, seed, Rgb(0.16f, 0.10f, 0.07f), pin));
                LookFaces.Put(worn, seed + 3);
            }
            return true;
        }
    }
}
