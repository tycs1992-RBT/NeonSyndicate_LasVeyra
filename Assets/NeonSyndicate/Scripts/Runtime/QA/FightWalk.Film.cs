using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The film of a fight (only when a tester asks for it): "-fightFilm folder" films every fight of the run from his own
    /// camera with its sound, "-fightPlace x,z,yaw" and "-fightHour 21" choose the place and the light, "-fightTake 3" another
    /// roll of the dice. The enemies then come from further away, as they would on the street.
    /// </summary>
    public sealed partial class FightWalk
    {
        /// <summary>The folder the films go into, or null for none.</summary>
        public static string FilmTo;
        /// <summary>The hour of the day of every fight, and the number of the take (another number, another fight).</summary>
        public static float Hour = 14f;
        public static int Take;

        private const float FilmOut = 2.6f;
        private const int FilmRate = 30;

        private FightFilm _film;

        private static void ResetFilm()
        {
            FilmTo = null;
            Hour = 14f;
            Take = 0;
        }

        /// <summary>Reads the film's part of the command line.</summary>
        private static void ReadFilm(string[] args)
        {
            for (int i = 0; args != null && i + 1 < args.Length; i++)
            {
                string next = args[i + 1];
                float v;
                if (args[i] == "-fightFilm") FilmTo = next;
                else if (args[i] == "-fightHour" && Number(next, out v)) Hour = Mathf.Repeat(v, 24f);
                else if (args[i] == "-fightTake" && Number(next, out v)) Take = Mathf.RoundToInt(v);
                else if (args[i] == "-fightPlace")
                {
                    string[] p = next.Split(',');
                    float x, z, yaw;
                    if (p.Length != 3 || !Number(p[0], out x) || !Number(p[1], out z) || !Number(p[2], out yaw)) continue;
                    Arena = new Vector3(x, 0f, z);
                    Facing = yaw;
                }
            }
        }

        private static bool Number(string s, out float v) { return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v); }

        /// <summary>The fight begins: the camera runs.</summary>
        private void FilmOn(FightRound r)
        {
            if (string.IsNullOrEmpty(FilmTo) || _film != null) return;
            _film = FightFilm.Begin(Path.Combine(FilmTo, r.Name + "_" + Take.ToString("00", CultureInfo.InvariantCulture)), FilmRate);
        }

        private void FilmOff()
        {
            if (_film == null) return;
            _film.End();
            Say("filmed " + _film.Written + " pictures, " + _film.Missed + " left out");
            _film = null;
        }
    }
}
