using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The surfaces of the Kiln. Outside the red rock of the badlands, burnt dark towards its tops; inside a warm grey
    /// brown stone that one can read by day; black slag; lines of fire and beds of coals; real bodies of ember crystal;
    /// and the light that fire and day paint on the stone (one mesh, laid over the picture, never added to it).
    /// </summary>
    public sealed partial class PlaceKilnRig
    {
        private static readonly Color Ember = new Color(1f, 0.40f, 0.09f), Gold = new Color(1f, 0.74f, 0.30f);
        private static readonly Color EmberVein = new Color(1f, 0.34f, 0.05f), GoldVein = new Color(1f, 0.70f, 0.24f);
        // The paint of fire on stone and of the day in its two shafts, before the strength of the material.
        private static readonly Color EmberWash = new Color(1f, 0.33f, 0.055f), GoldWash = new Color(1f, 0.66f, 0.22f), DayWash = new Color(0.80f, 0.74f, 0.62f);
        private const float WashStrength = 1.9f;

        private readonly List<MeshRenderer> _fired = new List<MeshRenderer>();
        private readonly List<int> _firedSlot = new List<int>();
        private readonly List<bool> _firedLava = new List<bool>();
        private Material _rockOut, _rockIn, _char, _slag, _iron, _hide, _veinHot, _veinGold, _lavaHot, _lavaGold, _crystal, _flame, _wash, _spark;
        private Texture2D _palette;
        private float _day = -1f;

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        private void MakeMaterials()
        {
            bool look = LookKit.On;
            _rockOut = look ? LookKit.Surface("place_kiln_rock", "rock", "red") : null;
            if (_rockOut == null) _rockOut = Mats.Solid(C(0.46f, 0.20f, 0.12f), 0.12f);
            if (look)
            {
                // Inside: the same stone lifted two stops, warm grey brown, so the rooms can be read at noon.
                LookRow rock = new LookRow { Map = "RockCliff", Tile = 4.6f, Desat = 0.25f, Tint = C(1.10f, 0.86f, 0.72f), Bump = 1.5f, Smooth = 0.6f, Grime = 0.3f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f, Map2 = "RockDry", Tile2 = 2.6f, Tint2 = C(0.95f, 0.66f, 0.52f), BlendSize = 6f, BlendBias = -0.16f, Strata = 1f, Vary = true };
                _rockIn = Kit(Own(LookMats.Make("Kiln inner rock", rock)));
                // The burnt tops of the chimney, the ridge and the domes, and the broken cone round the mouth.
                LookRow burnt = new LookRow { Map = "RockCliff", Tile = 4.6f, Desat = 0.7f, Tint = C(0.26f, 0.20f, 0.18f), Bump = 1.6f, Smooth = 0.75f, Grime = 0.4f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f, Map2 = "RockDry", Tile2 = 2.6f, Tint2 = C(0.17f, 0.14f, 0.13f), BlendSize = 6f, BlendBias = -0.1f, Strata = 1f, Vary = true };
                _char = Kit(Own(LookMats.Make("Kiln burnt rock", burnt)));
                // Slag: black glass, run and set, but not a hole in the picture.
                LookRow slag = new LookRow { Map = "RockDry", Tile = 1.4f, Desat = 1f, Bump = 1.1f, Smooth = 1.0f, SmoothAdd = 0.14f, Grime = 0.1f, Moss = 0f, Dust = 0.15f, Snow = 0f, Wet = 0f };
                _slag = Kit(Own(LookMats.Make("Kiln slag", slag, LookMats.TintTo(slag, C(0.14f, 0.115f, 0.10f)))));
                _iron = LookKit.Surface("place_kiln_dress", "iron", "");
            }
            if (_rockIn == null) _rockIn = Mats.Solid(C(0.40f, 0.30f, 0.24f), 0.1f);
            if (_char == null) _char = Mats.Solid(C(0.085f, 0.065f, 0.058f), 0.2f);
            if (_slag == null) _slag = Mats.Solid(C(0.06f, 0.05f, 0.045f), 0.85f);
            if (_iron == null) _iron = Mats.DarkMetal;
            _hide = Mats.Solid(C(0.15f, 0.085f, 0.055f), 0.25f);
            _veinHot = Vein("Kiln vein", EmberVein, 1.5f);
            _veinGold = Vein("Kiln vein gold", GoldVein, 1.15f);
            _lavaHot = Coals("Kiln coals", EmberVein, 2.4f);
            _lavaGold = Coals("Kiln coals gold", GoldVein, 1.5f);
            _crystal = Crystal("Kiln ember crystal", false);
            _flame = Crystal("Kiln flame crystal", true);
            _palette = Own(new Texture2D(2, 1, TextureFormat.RGBA32, false, true) { name = "Kiln light colours", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp });
            Daylight(true);
            _wash = Own(BattleFx.LightMat("Kiln light on stone", new Color(WashStrength, WashStrength, WashStrength, 1f), _palette));
            Laid(_wash, 0.75f);
            // The second half of the palette is daylight: its shafts must never stand before the eye as a pale board.
            if (_wash.HasProperty("_Sheet")) _wash.SetFloat("_Sheet", 0.5f);
            _spark = Own(BattleFx.LightMat("Kiln sparks", new Color(Ember.r * 1.9f, Ember.g * 1.9f, Ember.b * 1.9f, 1f), Tex.SoftDot()));
            Laid(_spark, 0.7f);
        }

        private static Material Kit(Material m)
        {
            if (m != null && m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            return m;
        }

        /// <summary>Laid over the picture, not added to it: so it stays orange over pale stone and bright sky, and goes down as the eye opens.</summary>
        private static void Laid(Material m, float eyeShare)
        {
            if (m == null) return;
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_EyeShare")) m.SetFloat("_EyeShare", eyeShare);
        }

        /// <summary>A thin line of fire: cut crystal that carries its own light, one of a kind so the place can change it.</summary>
        private Material Vein(string name, Color c, float power)
        {
            Material from = LookMats.GearGlow(c, power);
            Material m = Own(new Material(from != null ? from : Mats.Emissive(c, power)));
            if (m.HasProperty("_EyeOwn")) m.SetFloat("_EyeOwn", 1f);
            m.name = name;
            return m;
        }

        /// <summary>A bed of coals: a dark crust whose skin opens over the fire. Wide faces wear it (the channel, the hearth).</summary>
        private Material Coals(string name, Color c, float power)
        {
            Material from = LookMats.Coals(c, power);
            Material m = Own(new Material(from != null ? from : Mats.Emissive(c, power * 0.5f)));
            m.name = name;
            return m;
        }

        /// <summary>
        /// Ember crystal of the look, as our own copy. The growths in the rooms are part of big meshes, so they take
        /// the light in the heart and the cracks alike everywhere; the flame stands on its own middle and has its heart
        /// low in the body, bright only in its cracks and at its edges.
        /// </summary>
        private Material Crystal(string name, bool flame)
        {
            Material from = LookMats.FamilyCrystal("ember");
            if (from == null) return flame ? _veinHot : Own(new Material(Mats.Solid(C(0.20f, 0.03f, 0.02f), 0.9f)) { name = name });
            Material m = Own(new Material(from));
            m.name = name;
            if (!flame)
            {
                m.SetFloat("_Kit", 0f);
                m.SetFloat("_Scale", 1.0f);
                return m;
            }
            m.SetFloat("_Kit", 1f);
            m.SetColor("_BaseColor", C(0.40f, 0.075f, 0.02f));
            m.SetVector("_Heart", new Vector4(0.75f, 0.8f, 1.5f, 1.7f));
            // Every kit crystal turns dark after sunset: a fire does not.
            m.SetVector("_NightLook", new Vector4(0f, 0f, 1f, -1f));
            return m;
        }

        private Material Surface(string slot, bool inside, bool bellows)
        {
            switch (slot)
            {
                case "rock": return bellows ? _hide : inside ? _rockIn : _rockOut;
                case "char": return _char;
                case "slag": return _slag;
                case "iron": return _iron;
                case "vein": return _done ? _veinGold : _veinHot;
                case "lava": return _done ? _lavaGold : _lavaHot;
                case "crystal": return _crystal;
                case "wash": return _wash;
                default: return _rockOut;
            }
        }

        /// <summary>
        /// The two colours of the painted light: fire (ember, gold when done) and day. The day goes with the sun, so
        /// the two shafts fade at night; called twice a second, it writes only when the day has moved.
        /// </summary>
        private void Daylight(bool atOnce)
        {
            if (_palette == null) return;
            float day = Game.Atmo != null ? 1f - Mathf.Clamp01(Game.Atmo.NightFactor) : 1f;
            if (!atOnce && Mathf.Abs(day - _day) < 0.02f) return;
            _day = day;
            Color fire = _done ? GoldWash : EmberWash, sky = DayWash;
            sky.a = day;
            _palette.SetPixels(new[] { fire, sky });
            _palette.Apply(false);
        }

        /// <summary>Ember or gold on every line of fire, bed of coals, painted light and flame.</summary>
        private void ApplyLook()
        {
            for (int i = 0; i < _fired.Count; i++)
            {
                if (_fired[i] == null) continue;
                Material[] mats = _fired[i].sharedMaterials;
                if (_firedSlot[i] >= mats.Length) continue;
                mats[_firedSlot[i]] = _firedLava[i] ? (_done ? _lavaGold : _lavaHot) : (_done ? _veinGold : _veinHot);
                _fired[i].sharedMaterials = mats;
            }
            Daylight(true);
            if (_spark != null) _spark.SetColor("_BaseColor", _done ? new Color(Gold.r * 1.9f, Gold.g * 1.9f, Gold.b * 1.9f, 1f) : new Color(Ember.r * 1.9f, Ember.g * 1.9f, Ember.b * 1.9f, 1f));
            if (_flame != null && _flame.HasProperty("_HeartColor"))
            {
                _flame.SetColor("_HeartColor", _done ? new Color(1.3f, 0.60f, 0.08f, 1f) : new Color(2.4f, 0.42f, 0.05f, 1f));
                _flame.SetColor("_HotColor", _done ? new Color(2.2f, 1.25f, 0.22f, 1f) : new Color(4.2f, 1.7f, 0.28f, 1f));
            }
        }
    }
}
