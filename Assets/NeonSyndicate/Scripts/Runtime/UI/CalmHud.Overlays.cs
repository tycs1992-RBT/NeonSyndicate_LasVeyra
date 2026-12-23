using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The calm screen and the HUD overlays (HudOverlays.Register): every overlay is still called each time, but the ones
    /// with a role here fade or wait for their turn. An overlay without a role, also a new one, is always shown.
    /// </summary>
    public static partial class CalmHud
    {
        private enum Role
        {
            Free, Tracker, Rewards, Standing, Site, Phase, Event, Place, Search, Slot, Travel, Line, Link, Chain, Fusion, Home, War, Tell
        }

        private sealed class Overlay
        {
            /// <summary>The key it was registered with.</summary>
            public string Key;
            /// <summary>What it is for.</summary>
            public Role Role;
            /// <summary>The last frame in which it had something to show, seen or not.</summary>
            public int Drew = -99;
            /// <summary>Its own visibility, for roles without a place that is shared by turns.</summary>
            public CalmFader Fade;
            /// <summary>For the site hints: which one goes first.</summary>
            public int Order;
        }

        private static readonly Dictionary<string, Overlay> _overlays = new Dictionary<string, Overlay>(StringComparer.Ordinal);
        private static Overlay _site;

        private static Role RoleOf(string key)
        {
            switch (key)
            {
                case "quest_tracker": return Role.Tracker;
                case "builds_04e": return Role.Rewards;
                case "faction_toasts": return Role.Standing;
                case "crystal_strongholds_02i":
                case "living_territories_04b":
                case "crystal_discovery_02g": return Role.Site;
                case "combat_banner_h8s": return Role.Phase;
                case "world_events": return Role.Event;
                case "look_veil":
                case "inhabited_city_04c": return Role.Place;
                case "lootworld": return Role.Search;
                case "uboss04e":
                case "ecology04e":
                case "turf":
                case "crystal_arsenal": return Role.Slot;
                case "travel": return Role.Travel;
                case "crystal_encounters_04d": return Role.Line;
                case "synergy_04n": return Role.Link;
                case "resonance_chains_04n": return Role.Chain;
                case "fusion_04e": return Role.Fusion;
                case "hearthspire home": return Role.Home;
                case "boss04d": return Role.Tell;
                case CrystalWarSystem.HudKey: return Role.War;
                default: return Role.Free;
            }
        }

        private static Overlay Find(string key)
        {
            Overlay o;
            if (_overlays.TryGetValue(key, out o)) return o;
            o = new Overlay { Key = key, Role = RoleOf(key), Order = key == "crystal_strongholds_02i" ? 0 : key == "living_territories_04b" ? 1 : 2 };
            o.Fade.Alpha = 1f;
            _overlays[key] = o;
            return o;
        }

        /// <summary>Called by HudOverlays.DrawAll for every overlay instead of the overlay itself.</summary>
        public static void DrawOverlay(string key, Action<float, float> draw, float w, float h)
        {
            if (!On) { draw(w, h); return; }
            Overlay o = Find(key);
            int before = CalmFade.Drawn;
            CalmFade.Set(OverlayAlpha(o));
            try { draw(w, h); }
            finally
            {
                CalmFade.Set(1f);
                if (CalmFade.Drawn != before) o.Drew = Time.frameCount;
            }
        }

        private static bool Fresh(Overlay o) { return o != null && Time.frameCount - o.Drew <= 2; }

        /// <summary>True while an overlay of this role has something to show (seen or not).</summary>
        private static bool Shows(Role role)
        {
            foreach (KeyValuePair<string, Overlay> kv in _overlays) if (kv.Value.Role == role && Fresh(kv.Value)) return true;
            return false;
        }

        /// <summary>Of the hints about a place nearby only one shows: it keeps its turn while it has something to say.</summary>
        private static Overlay PickSite()
        {
            if (Fresh(_site)) return _site;
            _site = null;
            foreach (KeyValuePair<string, Overlay> kv in _overlays)
                if (kv.Value.Role == Role.Site && Fresh(kv.Value) && (_site == null || kv.Value.Order < _site.Order)) _site = kv.Value;
            return _site;
        }

        private static float OverlayAlpha(Overlay o)
        {
            switch (o.Role)
            {
                case Role.Tracker: return Alpha(CalmBlock.Tracker);
                case Role.Rewards: return Alpha(CalmBlock.Rewards);
                case Role.Site: return o == _site ? Mathf.Min(Right.Alpha(RightSite), Alpha(CalmBlock.SiteHint)) : 0f;
                case Role.Phase: return Middle.Alpha(MidPhase);
                case Role.Travel: return Foot.Alpha(FootTravel);
                case Role.Line: return Foot.Alpha(FootLine);
                case Role.Link: return Low.Alpha(LowLink);
                case Role.Chain: return Low.Alpha(LowChain);
                default: return o.Fade.Alpha;
            }
        }

        private static void StepOverlays(float dt)
        {
            bool home = Shows(Role.Home), war = Shows(Role.War), happens = Shows(Role.Event), search = Shows(Role.Search);
            foreach (KeyValuePair<string, Overlay> kv in _overlays)
            {
                Overlay o = kv.Value;
                bool may = true;
                // The strip at the top: a fight at home, then what the Third Eye finds, a street event, the name of a place.
                if (o.Role == Role.Search) may = Middle.Holder < 0 && !home;
                else if (o.Role == Role.Event) may = Middle.Holder < 0 && !home && !search;
                else if (o.Role == Role.Place) may = Middle.Holder < 0 && !home && !war && !happens && !search;
                else if (o.Role == Role.Slot) may = Middle.Holder != MidBig && Middle.Holder != MidPhase;
                o.Fade.Step(may ? 1f : 0f, dt, false);
            }
        }
    }
}
