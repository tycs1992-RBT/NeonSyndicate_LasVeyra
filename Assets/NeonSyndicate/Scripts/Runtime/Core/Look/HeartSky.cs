using UnityEngine;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>
    /// The sky and the light of Heartfall. Begin remembers the hour, the weather and whether the clock ran, and takes them
    /// over; Act blends to the light of an act (1 late gold, 2 steel storm with a turning cloud wall and sheet lightning,
    /// 3 clear dusk eye with violet rim light, 4 black storm with rain, 5 strings in darkness, 6 torn burning sky); End gives
    /// everything back. It owns two lights without shadows (a key light at the centre, a fill sun from the centre's side that
    /// keeps bodies readable), the cloud wall and the wound in the sky. The hour and the weather go through Atmosphere's own
    /// public fields and calls, so its file is not touched. Set Centre before Begin (else the fighter's place is taken).
    /// </summary>
    public static class HeartSky
    {
        private struct Look
        {
            public float Hours, KeyPower, FillPower, Wall, Lightning, Wound, Ash, Burn, High;
            public Color Key, Fill, Cloud;
        }

        private static Transform _root;
        private static Material _cloud;
        private static Light _key, _fill;
        private static MeshRenderer _wallA, _wallB, _wallBolt, _woundHalo, _woundCore, _woundVeil;
        private static Look _from, _to, _cur;
        private static float _t, _dur, _hours0, _time, _nextBolt, _bolt, _boltTurn, _nextAsh, _weatherCheck;
        private static float _woundOpen, _woundOpenFor, _woundClose, _woundCloseFor, _woundAge;
        private static bool _on, _ending, _frozen0, _centreSet, _wound, _hoursMoving;
        private static Weather _weather0, _weather;
        private static int _act;
        private static Vector3 _woundAt, _woundAlong;

        /// <summary>The middle of the battle field: the key light and the cloud wall stand here.</summary>
        public static Vector3 Centre { get; private set; }

        /// <summary>True between Begin and the finish of End.</summary>
        public static bool Running { get { return _on; } }

        /// <summary>The act whose light is shown or blended to (0 before the first).</summary>
        public static int CurrentAct { get { return _act; } }

        /// <summary>Says where the middle of the field is. Call it before Begin, or any time the field moves.</summary>
        public static void SetCentre(Vector3 centre)
        {
            Centre = centre;
            _centreSet = true;
        }

        /// <summary>Forgets everything (the objects went with the scene). It does not give the hour back: call End for that.</summary>
        public static void ResetStatics()
        {
            _root = null;
            _cloud = null;
            _key = _fill = null;
            _wallA = _wallB = _wallBolt = _woundHalo = _woundCore = _woundVeil = null;
            _from = _to = _cur = default(Look);
            _t = _dur = _hours0 = _time = _nextBolt = _bolt = _boltTurn = _nextAsh = _weatherCheck = 0f;
            _woundOpen = _woundOpenFor = _woundClose = _woundCloseFor = _woundAge = 0f;
            _on = _ending = _frozen0 = _centreSet = _wound = _hoursMoving = false;
            _weather0 = _weather = Weather.Clear;
            _act = 0;
            _woundAt = _woundAlong = Vector3.zero;
            Centre = Vector3.zero;
        }

        /// <summary>Remembers time of day, weather and whether the clock ran, and takes them over. The clock stands still until End.</summary>
        public static void Begin()
        {
            if (_on && !_ending) return;
            Atmosphere atmo = Game.Atmo;
            if (!_on)
            {
                if (atmo != null)
                {
                    _hours0 = atmo.Hours;
                    _frozen0 = atmo.Frozen;
                    _weather0 = atmo.Target;
                    atmo.Frozen = true;
                }
                if (!_centreSet) Centre = Game.PlayerPosition;
                _cur = default(Look);
                _cur.Hours = atmo != null ? atmo.Hours : 15.5f;
                _cur.Key = _cur.Fill = Color.white;
                _cur.Cloud = new Color(0.25f, 0.29f, 0.37f);
                _cur.Wound = _cur.High = 1f;
                _weather = _weather0;
            }
            _on = true;
            _ending = false;
            _from = _to = _cur;
            _t = _dur = 0f;
            if (HeartFx.Root == null) return;
        }

        /// <summary>Blends to the light, sky and weather of an act (1 to 6) over that many seconds.</summary>
        public static void Act(int act, float seconds)
        {
            try
            {
                Begin();
                act = Mathf.Clamp(act, 1, 6);
                _act = act;
                _from = _cur;
                _to = LookOf(act);
                _t = 0f;
                _dur = Mathf.Max(0.01f, seconds);
                _hoursMoving = true;
                _weather = act == 4 ? Weather.Storm : act == 1 || act == 3 ? Weather.Clear : Weather.Cloudy;
                Atmosphere atmo = Game.Atmo;
                if (atmo != null) atmo.SetWeather(_weather, seconds < 1f);
                _weatherCheck = 10f;
            }
            catch (System.Exception e) { Log.Warn("Heartfall sky: act failed: " + e.Message); }
        }

        /// <summary>Everything back as it was (hour, weather, the running clock) over that many seconds; lights, wall and wound go.</summary>
        public static void End(float seconds)
        {
            if (!_on) { HideAll(); return; }
            _ending = true;
            _from = _cur;
            _to = _cur;
            _to.Hours = _hours0;
            _to.KeyPower = _to.FillPower = _to.Wall = _to.Lightning = _to.Ash = _to.Burn = 0f;
            _t = 0f;
            _dur = Mathf.Max(0.01f, seconds);
            _hoursMoving = true;
            Atmosphere atmo = Game.Atmo;
            if (atmo != null) atmo.SetWeather(_weather0, seconds < 1f);
            _weather = _weather0;
            if (_wound && _woundCloseFor <= 0f) CloseWound(Mathf.Max(0.3f, seconds));
        }

        /// <summary>
        /// Everything back in this very frame: for a battle that is broken off, one that was lost behind the dark picture, and a game
        /// that is loaded in the middle of it. Nothing writes the hour afterwards, so the hour of the loaded game stands.
        /// </summary>
        public static void Drop()
        {
            _wound = false;
            _woundClose = _woundCloseFor = 0f;
            if (_on)
            {
                _on = _ending = _hoursMoving = false;
                _act = 0;
                _t = _dur = 0f;
                Atmosphere atmo = Game.Atmo;
                if (atmo != null)
                {
                    atmo.SetTime(_hours0);
                    atmo.SetWeather(_weather0, true);
                    atmo.Frozen = _frozen0;
                }
            }
            HideAll();
        }

        /// <summary>The hour and the weather as they were before the battle. False when no battle holds them.</summary>
        public static bool Before(out float hours, out Weather weather)
        {
            hours = _hours0;
            weather = _weather0;
            return _on;
        }

        private static Look LookOf(int act)
        {
            Look l = default(Look);
            l.Hours = R.ActHours(act);
            l.Key = R.ActKey(act);
            l.KeyPower = R.ActKeyPower(act);
            l.Fill = R.ActFill(act);
            l.FillPower = R.ActFillPower(act);
            l.Wall = R.ActWall(act);
            l.Lightning = R.ActLightning(act);
            l.Wound = R.ActWound(act);
            l.High = R.ActWallHigh(act);
            l.Ash = R.ActAsh(act);
            l.Burn = act >= 6 ? 1f : 0f;
            l.Cloud = act == 4 ? new Color(0.07f, 0.08f, 0.11f) : act == 5 ? new Color(0.05f, 0.05f, 0.07f) : act >= 6 ? new Color(0.22f, 0.10f, 0.20f) : act == 3 ? new Color(0.17f, 0.11f, 0.23f) : act == 2 ? new Color(0.27f, 0.34f, 0.46f) : new Color(0.25f, 0.29f, 0.37f);
            return l;
        }

        private static Look Mix(Look a, Look b, float u)
        {
            Look l = default(Look);
            l.Hours = Mathf.Repeat(a.Hours + Mathf.DeltaAngle(a.Hours * 15f, b.Hours * 15f) / 15f * u, 24f);
            l.Key = Color.Lerp(a.Key, b.Key, u);
            l.Fill = Color.Lerp(a.Fill, b.Fill, u);
            l.Cloud = Color.Lerp(a.Cloud, b.Cloud, u);
            l.KeyPower = Mathf.Lerp(a.KeyPower, b.KeyPower, u);
            l.FillPower = Mathf.Lerp(a.FillPower, b.FillPower, u);
            l.Wall = Mathf.Lerp(a.Wall, b.Wall, u);
            l.Lightning = Mathf.Lerp(a.Lightning, b.Lightning, u);
            l.Wound = Mathf.Lerp(a.Wound, b.Wound, u);
            l.High = Mathf.Lerp(a.High, b.High, u);
            l.Ash = Mathf.Lerp(a.Ash, b.Ash, u);
            l.Burn = Mathf.Lerp(a.Burn, b.Burn, u);
            return l;
        }

        private static bool Build()
        {
            if (_root != null) return true;
            Transform parent = HeartFx.Root;
            if (parent == null) return false;
            GameObject go = new GameObject("Heartfall sky");
            go.transform.SetParent(parent, false);
            _root = go.transform;
            _key = HeartFx.NewLight(_root, "Key light", R.KeyRange);
            _fill = HeartFx.NewLight(_root, "Fill light", 10f);
            _fill.type = LightType.Directional;
            Material cloud = CloudMat();
            _wallA = BattleFx.Part("Cloud wall A", _root, HeartShapes.Wall(), cloud);
            _wallB = BattleFx.Part("Cloud wall B", _root, HeartShapes.Wall(), cloud);
            _wallBolt = BattleFx.Part("Cloud wall light", _root, HeartShapes.Wall(), HeartFx.Line);
            _woundVeil = BattleFx.Part("Wound veil", _root, HeartShapes.Tear(), BigMats.Fire(false));
            _woundHalo = BattleFx.Part("Wound halo", _root, HeartShapes.Tear(), HeartFx.Line);
            _woundCore = BattleFx.Part("Wound core", _root, HeartShapes.Tear(), HeartFx.Line);
            _wallA.enabled = _wallB.enabled = _wallBolt.enabled = false;
            _woundVeil.enabled = _woundHalo.enabled = _woundCore.enabled = false;
            return true;
        }

        /// <summary>The paint of the cloud wall: soft rolls of cloud, not the fine grain of fire (that flickers at this distance).</summary>
        private static Material CloudMat()
        {
            if (_cloud != null) return _cloud;
            Material m = BattleFx.LightMat("Heart cloud", Color.white, null);
            if (m == null || !m.HasProperty("_Pane")) return BigMats.Fire(false);
            m.SetFloat("_Pane", 4f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _cloud = m;
            return m;
        }

        private static void HideAll()
        {
            if (_key != null) _key.enabled = false;
            if (_fill != null) _fill.enabled = false;
            if (_wallA != null) _wallA.enabled = false;
            if (_wallB != null) _wallB.enabled = false;
            if (_wallBolt != null) _wallBolt.enabled = false;
            if (!_wound)
            {
                if (_woundVeil != null) _woundVeil.enabled = false;
                if (_woundHalo != null) _woundHalo.enabled = false;
                if (_woundCore != null) _woundCore.enabled = false;
            }
        }

        /// <summary>The tear opens over a point along a direction in the given seconds and stays. Called by HeartFx.TearSky.</summary>
        internal static void OpenWound(Vector3 above, Vector3 along, float seconds)
        {
            if (!Build()) return;
            float floor = Game.PlayerPosition.y + R.TearMinHeight;
            if (above.y < floor) above.y = floor;
            _woundAt = above;
            _woundAlong = along.sqrMagnitude < 1e-6f ? Vector3.forward : along.normalized;
            _woundOpen = 0f;
            _woundOpenFor = Mathf.Max(0.1f, seconds);
            _woundClose = 0f;
            _woundCloseFor = 0f;
            _woundAge = 0f;
            _wound = true;
            if (_cur.Wound <= 0f) _cur.Wound = 1f;
        }

        /// <summary>The tear closes like an eye in the given seconds and is gone.</summary>
        internal static void CloseWound(float seconds)
        {
            if (!_wound) return;
            _woundClose = 0f;
            _woundCloseFor = Mathf.Max(0.1f, seconds);
        }

        /// <summary>One frame: blends the look, moves the hour, the lights, the wall, the lightning and the wound.</summary>
        internal static void Step(float dt)
        {
            if (!_on && !_wound) return;
            if (!Build()) return;
            _time += dt;
            if (_on)
            {
                if (_t < _dur)
                {
                    _t = Mathf.Min(_dur, _t + dt);
                    float u = _t / _dur;
                    _cur = Mix(_from, _to, u * u * (3f - 2f * u));
                }
                Atmosphere atmo = Game.Atmo;
                if (atmo != null)
                {
                    // The hour is written into the weather's own field while it moves; its Update draws it. Then once for good.
                    if (_hoursMoving)
                    {
                        atmo.Frozen = true;
                        atmo.Hours = _cur.Hours;
                        if (_t >= _dur)
                        {
                            _hoursMoving = false;
                            atmo.SetTime(_cur.Hours);
                        }
                    }
                    // The weather rolls its own dice now and then: put the act's weather back when it did.
                    _weatherCheck -= dt;
                    if (_weatherCheck <= 0f)
                    {
                        _weatherCheck = 10f;
                        if (!_ending && atmo.Target != _weather) atmo.SetWeather(_weather, false);
                    }
                }
                StepLights();
                StepWall(dt, atmo);
                StepAsh(dt);
                if (_ending && _t >= _dur)
                {
                    _on = false;
                    _ending = false;
                    _act = 0;
                    if (atmo != null) atmo.Frozen = _frozen0;
                    HideAll();
                }
            }
            StepWound(dt);
        }

        private static void StepLights()
        {
            if (_key != null)
            {
                _key.enabled = _cur.KeyPower > 0.03f;
                _key.color = _cur.Key;
                // The key light beats slowly like a heart in the last act.
                _key.intensity = _cur.KeyPower * (1f + 0.25f * _cur.Burn * R.Beat(_time * 1.2f));
                _key.transform.position = Centre + Vector3.up * R.KeyHeight;
            }
            if (_fill != null)
            {
                _fill.enabled = _cur.FillPower > 0.03f;
                _fill.color = _cur.Fill;
                _fill.intensity = _cur.FillPower;
                Vector3 way = Game.PlayerPosition - Centre;
                way.y = 0f;
                way = way.sqrMagnitude < 4f ? Vector3.forward : way.normalized;
                _fill.transform.rotation = Quaternion.LookRotation((way + Vector3.down * R.FillSteep).normalized, Vector3.up);
            }
        }

        private static void StepWall(float dt, Atmosphere atmo)
        {
            if (_wallA == null) return;
            float wall = _cur.Wall;
            bool show = wall > 0.01f;
            _wallA.enabled = _wallB.enabled = show;
            if (!show) { _wallBolt.enabled = false; return; }
            Vector3 foot = Centre + Vector3.down * 12f;
            float breathe = 1f + 0.02f * Mathf.Sin(_time * 0.21f);
            float high = R.CloudHeight * Mathf.Max(0.1f, _cur.High);
            Place(_wallA, foot, _time * 2.2f, R.CloudRadius * breathe, high);
            Place(_wallB, foot, -_time * 1.3f + 40f, R.CloudRadius * 1.12f, high * 1.25f);
            Color c = _cur.Cloud;
            HeartFx.Paint(_wallA, new Color(c.r, c.g, c.b, 0.86f * wall));
            HeartFx.Paint(_wallB, new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.75f, 0.72f * wall));
            // Sheet lightning: the inside of the wall lights up in two quick beats, somewhere else each time.
            if (_cur.Lightning > 0.001f)
            {
                _nextBolt -= dt;
                if (_nextBolt <= 0f)
                {
                    _nextBolt = (0.5f + HeartFx.Dice()) / Mathf.Max(0.05f, _cur.Lightning);
                    _bolt = 0.34f;
                    _boltTurn = HeartFx.Dice() * 360f;
                }
            }
            if (_bolt > 0f)
            {
                _bolt -= dt;
                float u = 1f - Mathf.Clamp01(_bolt / 0.34f), beat = u < 0.25f ? u / 0.25f : u < 0.45f ? 0.25f : u < 0.6f ? 0.9f : (1f - u) / 0.4f;
                float calm = LookRain.Flash;
                Place(_wallBolt, foot + Vector3.up * 20f, _boltTurn, R.CloudRadius * 0.985f, high * 0.7f);
                HeartFx.Paint(_wallBolt, new Color(0.72f, 0.80f, 1f, 0.42f * beat * wall * calm));
                _wallBolt.enabled = true;
                if (atmo != null) atmo.HoldFlash(0.24f * beat * calm);
            }
            else _wallBolt.enabled = false;
        }

        private static void Place(MeshRenderer r, Vector3 at, float turn, float radius, float high)
        {
            Transform t = r.transform;
            t.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            t.localScale = new Vector3(radius, high, radius);
        }

        private static void StepAsh(float dt)
        {
            if (_cur.Ash <= 0.01f) return;
            _nextAsh -= dt;
            if (_nextAsh > 0f) return;
            _nextAsh = (BattleFx.Calm ? 2f : 1f) / _cur.Ash;
            bool rise = _cur.Burn > 0.5f;
            float a = HeartFx.Dice() * Mathf.PI * 2f, r = 4f + 14f * HeartFx.Dice();
            Vector3 p = Game.PlayerPosition + HeartFx.Ring(a) * r + Vector3.up * (rise ? 0.5f + 3f * HeartFx.Dice() : 5f + 5f * HeartFx.Dice());
            BattleFx.Motes(rise ? WarFamily.Ember : WarFamily.Glass, p, rise ? Vector3.up : Vector3.down, rise ? 5f : 1.2f, 0.4f, rise ? 0.14f : 0.09f, rise ? 2.2f : 3f, 3);
        }

        private static void StepWound(float dt)
        {
            if (!_wound || _woundCore == null) return;
            _woundAge += dt;
            _woundOpen = Mathf.Min(1f, _woundOpen + dt / Mathf.Max(0.01f, _woundOpenFor));
            float shut = 0f;
            if (_woundCloseFor > 0f)
            {
                _woundClose += dt;
                shut = Mathf.Clamp01(_woundClose / _woundCloseFor);
                if (shut >= 1f)
                {
                    _wound = false;
                    _woundCloseFor = 0f;
                    _woundVeil.enabled = _woundHalo.enabled = _woundCore.enabled = false;
                    return;
                }
            }
            // It opens as a thin white line that runs across the sky, then widens into the wound over two more seconds.
            float open = _woundOpen, settle = Mathf.Clamp01((_woundAge - _woundOpenFor) / 2f), eye = 1f - shut * shut;
            float wide = R.TearWidth * Mathf.Max(0.2f, _cur.Wound) * Mathf.Lerp(0.3f, 1f, settle) * eye;
            float len = R.TearLength * (1f - (1f - open) * (1f - open)) * (1f - 0.5f * shut);
            float breath = 0.85f + 0.15f * Mathf.Sin(_time * 0.7f), burn = _cur.Burn;
            Quaternion rot = Quaternion.LookRotation(_woundAlong, Vector3.up);
            Color violet = R.HeartViolet, hotCore = Color.Lerp(Color.white, Color.Lerp(R.HeartViolet, R.HeartGold, burn), settle * 0.55f);
            SetTear(_woundVeil, _woundAt + Vector3.up * 2f, rot, wide * 2.6f, len * 1.02f);
            HeartFx.Paint(_woundVeil, new Color(0.10f, 0.03f, 0.18f, 0.7f * settle * eye));
            SetTear(_woundHalo, _woundAt, rot, wide * 1.5f, len);
            HeartFx.Paint(_woundHalo, HeartFx.A(Color.Lerp(violet, R.HeartGold, burn * 0.5f), R.TearGlow * breath * (0.4f + 0.6f * settle) * eye));
            SetTear(_woundCore, _woundAt - Vector3.up * 1f, rot, wide * Mathf.Lerp(0.5f, 0.42f, settle) * (1f + 0.1f * Mathf.Sin(_time * 1.9f)), len * 0.97f);
            HeartFx.Paint(_woundCore, HeartFx.A(hotCore, Mathf.Lerp(1f, 0.75f, settle) * eye * (0.9f + 0.1f * Mathf.Sin(_time * 3.7f))));
            _woundVeil.enabled = settle > 0.01f;
            _woundHalo.enabled = _woundCore.enabled = true;
        }

        private static void SetTear(MeshRenderer r, Vector3 at, Quaternion rot, float wide, float length)
        {
            Transform t = r.transform;
            t.SetPositionAndRotation(at, rot);
            t.localScale = new Vector3(wide, 1f, Mathf.Max(0.01f, length));
        }
    }
}
