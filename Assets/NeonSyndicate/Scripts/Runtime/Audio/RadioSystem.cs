using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One station of the radio: its name, and what its host says. The invented titles are only shown.</summary>
    public sealed class StationStyle
    {
        public string Name;
        public string[] Titles;
        public string[] Hosts;
    }

    /// <summary>
    /// The radio in vehicles. Station number n plays the recorded pieces with the role radio_n, one after the other, and crosses
    /// from the end of a piece into its beginning when it has only one. A station without a piece is not on the air: it is
    /// skipped, and when no station has one the radio never switches itself on.
    /// </summary>
    public sealed class RadioSystem : MonoBehaviour
    {
        public static readonly StationStyle[] Stations =
        {
            new StationStyle { Name = "Pulse Shard", Titles = new[] { "Rain on Brass", "Glasshouse Loop", "Signal Fever" }, Hosts = new[] { "This city never sleeps; it hums.", "Pulse Shard. Crystal light after dark, all night long." } },
            new StationStyle { Name = "Midnight Ember", Titles = new[] { "Ember Smoke Hymn", "No Name No Trouble", "Bridge Saints" }, Hosts = new[] { "The road is only a suggestion tonight.", "Midnight Ember. Turn it up, ride it down." } },
            new StationStyle { Name = "Storm Break", Titles = new[] { "Stormglass Bass", "Signal Fever", "Blue Lantern Dub" }, Hosts = new[] { "Word of wild riding is unproven and frankly stylish.", "Storm Break. Breaks, bass, bad choices." } },
            new StationStyle { Name = "Harbor Hum", Titles = new[] { "Blue Lantern Dub", "Market After Dark", "Cinder Waltz" }, Hosts = new[] { "Keep both hands on the bars and one eye behind you.", "Harbor Hum. Low and slow from Sunken Row." } },
            new StationStyle { Name = "Glass Chime", Titles = new[] { "Glasshouse Loop", "Market After Dark", "Rain on Brass" }, Hosts = new[] { "If a lantern finds you, wave as you ride on.", "Glass Chime. Glass Heights, glass hearts, good times." } },
            new StationStyle { Name = "Old Mile Echo", Titles = new[] { "Cinder Waltz", "Bridge Saints", "Ember Smoke Hymn" }, Hosts = new[] { "Old Mile Echo. Late songs for long rides.", "This is Old Mile Echo, keeping Old Silver company since forever." } },
        };

        /// <summary>The station he has chosen, -1 for off.</summary>
        public int Station = -1;
        public bool PlayerInVehicle;

        private const float Level = 0.6f, Between = 1.5f;
        private TuneDeck _deck;
        private readonly int[] _turn = new int[6];
        private string _last = "";
        private bool _off, _tell;
        private float _wait;

        public string NowPlaying { get; private set; }
        public float ShowTimer { get; private set; }
        /// <summary>True while a station can really be heard.</summary>
        public bool Playing { get { return _deck != null && _deck.Going; } }

        public void Init()
        {
            _deck = new TuneDeck(transform, "Radio") { Worth = 6, Role = TuneRole.RadioHead };
            Station = Random.Range(0, Stations.Length);
        }

        private void OnDestroy() { if (_deck != null) _deck.Destroy(); }

        /// <summary>The title screen counts as a vehicle for the rest of the game, but it has its own piece.</summary>
        private bool Riding { get { return PlayerInVehicle && Game.State != GameState.Title && Game.State != GameState.Loading; } }

        /// <summary>True when a station has a piece on this PC.</summary>
        public static bool OnAir(int station) { return station >= 0 && station < Stations.Length && TuneClips.May(TuneRole.Radio(station)); }

        /// <summary>The next station that is on the air from a number on, in a direction; -1 (off) lies between the last and the first.</summary>
        public static int Find(int from, int step, System.Func<int, bool> onAir)
        {
            int places = Stations.Length + 1;
            for (int i = 0; i < places; i++)
            {
                int s = ((from + 1 + step * i) % places + places) % places - 1;
                if (s < 0 || onAir(s)) return s;
            }
            return -1;
        }

        public void Next() { Tune(Find(Station + 1 >= Stations.Length ? -1 : Station + 1, 1, OnAir)); }

        public void Previous() { Tune(Find(Station - 1 < -1 ? Stations.Length - 1 : Station - 1, -1, OnAir)); }

        /// <summary>Chooses a station, -1 for off. A station that is not on the air stays silent and says nothing.</summary>
        public void Tune(int station)
        {
            Station = Mathf.Clamp(station, -1, Stations.Length - 1);
            _off = Station < 0;
            _wait = 0f;
            if (_deck != null) _deck.Leave(0.25f, false);
            if (_off)
            {
                NowPlaying = "Song crystal quiet";
                ShowTimer = Riding ? 2.5f : 0f;
                return;
            }
            _tell = true;
            if (Riding && OnAir(Station) && Game.Audio != null) Game.Audio.Play2D(SfxId.UIClick, 0.4f);
        }

        private void Update()
        {
            if (_deck == null) return;
            ShowTimer = Mathf.Max(0f, ShowTimer - Time.unscaledDeltaTime);
            if (GameTime.Paused || AudioListener.pause) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            // The Underheart has its own score; the music setting at zero opens no file.
            bool play = Riding && !_off && Settings.MusicVolume > 0.001f;
            if (play) Play(dt);
            else if (_deck.Going) _deck.Leave(0.7f, true);
            else if (!Riding && !_deck.Empty && !_deck.Sounds) _deck.Worth = 0;
            // In slow moments the radio sinks with the world.
            float pitch = Time.timeScale < 0.9f ? Mathf.Lerp(0.7f, 1f, Time.timeScale) : 1f;
            _deck.Step(dt, Settings.MusicVolume * Level * VoicePlayer.MusicShare, pitch);
        }

        private void Play(float dt)
        {
            if (_deck.Going) return;
            if (!_deck.Empty)
            {
                if (_deck.Sounds) return;
                // He got on again: the piece goes on where it stopped.
                if (_deck.Ready) { _deck.Worth = 6; _deck.Go(0.8f, Pieces(Station) < 2); Tell(); }
                return;
            }
            _wait -= dt;
            if (_wait > 0f) return;
            if (!OnAir(Station))
            {
                // The station of the first ride has nothing to play: another one, or the radio stays off for good.
                int other = Find(Station, 1, OnAir);
                if (other < 0) other = Find(0, 1, OnAir);
                if (other < 0) { _wait = 30f; return; }
                Station = other;
            }
            TuneTrack t = TuneRules.Pick(TuneClips.Book, TuneRole.Radio(Station), _last, TuneClips.Missing, _turn[Station]++, true);
            if (t == null) { _wait = Between; return; }
            _deck.Worth = 6;
            if (!_deck.Take(t, t.Start, false)) { _wait = 0.2f; return; }
            _last = t.File;
            _wait = Between;
            _tell = true;
        }

        private static int Pieces(int station) { return TuneClips.Book.Of(TuneRole.Radio(station)).Count; }

        /// <summary>Shows the station only when it can really be heard.</summary>
        private void Tell()
        {
            if (!_tell || Station < 0) return;
            _tell = false;
            StationStyle s = Stations[Station];
            int n = _turn[Station];
            NowPlaying = s.Name + "  -  \"" + s.Titles[n % s.Titles.Length] + "\"\n" + s.Hosts[n % s.Hosts.Length];
            ShowTimer = 4f;
        }

        public void OnEnterVehicle(bool police)
        {
            PlayerInVehicle = true;
            _tell = true;
        }

        public void OnExitVehicle() { PlayerInVehicle = false; }

        /// <summary>One line for the debug pages.</summary>
        public string DebugLine()
        {
            return "Radio: " + (_off ? "off" : Station < 0 ? "no station" : Stations[Station].Name + (OnAir(Station) ? "" : " (nothing on the air)")) + (_deck != null ? "; " + _deck.DebugWords() : "");
        }
    }
}
