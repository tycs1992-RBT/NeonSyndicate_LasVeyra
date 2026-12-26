using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The film of a fight (only when a tester asks for it): "-fightFilm folder" films every fight of the run from his own
    /// camera with its sound, "-fightPlace x,z,yaw" and "-fightHour 21" choose the place and the light, "-fightTake 3" another
    /// roll of the dice, "-fightHands 0,9" the two named pairs he wears, "-fightLevel 1" the difficulty for this run only (0 Story,
    /// 1 Balanced, 2 Veteran), "-fightKeys 1" lets him play on a mouse and a keyboard. The enemies then come from further away, as they would on the street. Beside each film lies events.txt with the second of every clash, catch, throw, link and fall.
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

        private static int _filmMain = -1, _filmOff = -1, _filmLevel = -1;
        /// <summary>"-fightHud 1" leaves the bars, cards and words on the screen in the film; without it the film shows the fight alone.</summary>
        private static bool _filmHud;

        private static readonly string[] EventNames =
        {
            "clash", "clash won", "clash lost", "caught", "thrown hit", "link giant", "link pound", "link dash", "pet giant", "pet pound", "pet dash", "blocked", "dodged", "broken", "fell"
        };

        private FightFilm _film;
        private int[] _seen;
        private bool _dressed;
        private readonly System.Text.StringBuilder _events = new System.Text.StringBuilder();

        private static void ResetFilm()
        {
            FilmTo = null;
            Hour = 14f;
            Take = 0;
            _filmMain = _filmOff = _filmLevel = -1;
            _filmHud = false;
            OnKeys = false;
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
                else if (args[i] == "-fightHud") _filmHud = next == "1";
                else if (args[i] == "-fightKeys") OnKeys = next == "1";
                else if (args[i] == "-fightLevel" && Number(next, out v)) _filmLevel = Mathf.Clamp(Mathf.RoundToInt(v), 0, 2);
                else if (args[i] == "-fightHands")
                {
                    string[] two = next.Split(',');
                    float a, b;
                    if (two.Length != 2 || !Number(two[0], out a) || !Number(two[1], out b)) continue;
                    _filmMain = Mathf.Clamp(Mathf.RoundToInt(a), 0, 11);
                    _filmOff = Mathf.Clamp(Mathf.RoundToInt(b), 0, 11);
                }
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

        private DifficultyLevel _wasLevel;

        /// <summary>The difficulty of the film. The player's own comes back in <see cref="LevelBack"/>, before the settings are written.</summary>
        private void LevelOn()
        {
            _wasLevel = Settings.Difficulty;
            if (_filmLevel >= 0) Settings.Difficulty = (DifficultyLevel)_filmLevel;
        }

        private void LevelBack() { Settings.Difficulty = _wasLevel; }

        /// <summary>For the film he wears two named pairs from the loot (nothing of it reaches his saves).</summary>
        private void Dress()
        {
            if (_dressed || _filmMain < 0) return;
            _dressed = true;
            LootGauntlets.DebugGive(_filmOff, 4, true);
            LootGauntlets.DebugGive(_filmMain, 4, true);
            _main = (ArmKind)_filmMain;
            _off = (ArmKind)_filmOff;
            Gauntlets.SetMain(_main);
            Gauntlets.SetOff(_off);
        }

        private int[] Counts()
        {
            int fell = 0;
            for (int i = 0; i < _foes.Count; i++) if (_foes[i].Fallen) fell++;
            return new[]
            {
                CrewBattle.ClashBegun, CrewBattle.ClashWon, CrewBattle.ClashLost, ArmWeapons.CaughtCount, ArmWeapons.ThrownHits, ArmWeapons.LinkCount(0), ArmWeapons.LinkCount(1), ArmWeapons.LinkCount(2),
                ArmWeapons.PetLinkCount(0), ArmWeapons.PetLinkCount(1), ArmWeapons.PetLinkCount(2), CrewBattle.BlockedCount, CrewBattle.DodgedCount, CrewBattle.BrokenCount, fell
            };
        }

        /// <summary>Writes down what happened in this frame and at which second of the film.</summary>
        private void FilmTick()
        {
            if (_film == null) return;
            int[] now = Counts();
            for (int i = 0; _seen != null && i < now.Length; i++)
                if (now[i] > _seen[i]) _events.Append(_film.Seconds.ToString("0.00", CultureInfo.InvariantCulture)).Append('|').Append(EventNames[i]).Append('\n');
            _seen = now;
        }

        /// <summary>The fight begins: the camera runs.</summary>
        private void FilmOn(FightRound r)
        {
            if (string.IsNullOrEmpty(FilmTo) || _film != null) return;
            _film = FightFilm.Begin(Path.Combine(FilmTo, r.Name + "_" + Take.ToString("00", CultureInfo.InvariantCulture)), FilmRate);
            _events.Clear();
            _seen = Counts();
            _hudWas = Game.Hud != null && Game.Hud.Hidden;
            if (Game.Hud != null && !_filmHud) Game.Hud.Hidden = true;
        }

        private bool _hudWas;

        private void FilmOff()
        {
            if (_film == null) return;
            FilmTick();
            _film.End();
            if (Game.Hud != null) Game.Hud.Hidden = _hudWas;
            File.WriteAllText(Path.Combine(_film.Folder, "events.txt"), _events.ToString());
            Say("filmed " + _film.Written + " pictures, " + _film.Missed + " left out");
            _film = null;
        }
    }
}
