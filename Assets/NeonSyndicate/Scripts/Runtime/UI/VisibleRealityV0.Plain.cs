using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The page a player sees in Pause > EXPLORE: places worth a visit, one button each that marks the way, in plain words. The older
    /// page with the look switches and the comparison stays one button away for testing.
    /// </summary>
    public sealed partial class VisibleRealityV0
    {
        private sealed class PlainPlace
        {
            public string Title = "", About = "";
            public Vector3 At;
        }

        private readonly List<PlainPlace> _places = new List<PlainPlace>();
        private float _placesAt = -10f;
        private bool _testPage;

        /// <summary>Draws the plain page and returns true. While the test page is open it only draws the way back and returns false.</summary>
        private bool DrawPlain(Rect r)
        {
            if (_testPage)
            {
                if (UIKit.Button(new Rect(r.xMax - 270f, r.y, 260f, 30f), "Back to the places", false, 16)) _testPage = false;
                return false;
            }
            if (Time.unscaledTime - _placesAt > 3f) RefreshPlaces();
            float y = r.y;
            Line(r, ref y, "PLACES WORTH A VISIT", UIKit.Gold, 30f);
            Line(r, ref y, "Pick a place and follow the line on the map. A running mission keeps its own route. Clear the mark on the map to go back to your story.", Color.white);
            Line(r, ref y, _route.Length > 0 ? _route : " ", UIKit.Cyan, 26f);
            foreach (PlainPlace p in _places)
            {
                if (UIKit.Button(new Rect(r.x, y, 260f, 42f), p.Title, false, 17)) MarkPlace(p);
                UIKit.Text(new Rect(r.x + 276f, y, r.width - 276f, 46f), p.About, 17, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
                y += 52f;
            }
            if (_places.Count == 0) Line(r, ref y, "The places are still being built. Look again in a moment.", Color.white);
            HordeSystem.ExploreRows(r, ref y);
            OutlandPage.Rows(r, ref y);
            TravelPowers t = Game.Travel;
            Line(r, ref y, VisibleRealityRulesV0.Ability(t != null && t.SurgeUnlocked, t != null && t.LeapUnlocked, t != null && t.FlightUnlocked), UIKit.Cyan);
            if (UIKit.Button(new Rect(r.x, y, 300f, 36f), "Look switches (for testing)", false, 16)) _testPage = true;
            _exploreHeight = y + 60f;
            return true;
        }

        /// <summary>Looks up where the places are. Only places that really stand in this world get a row.</summary>
        private void RefreshPlaces()
        {
            _placesAt = Time.unscaledTime;
            _places.Clear();
            if (Game.Player == null) return;
            Vector3 at;
            string label;
            HeartPresentationFR01 heart = HeartFR01;
            AddToken("The Forge and Dante", "Venue:forge.exit", "Dante makes your weapons stronger at his anvil. East of the home court. Talk to him with E / Y.");
            AddToken("The Archive", "Venue:archive.exit", "The old library of the city. Its towers stand over the home court.");
            if (heart != null && heart.Route(out at)) AddPlace("The gothic quarter", at, "Stone houses, arches and a crystal gate, a short walk from the home court.");
            if (heart != null && heart.LivingRoute(out at)) AddPlace("The living streets", at, "Houses, rooflines and a market on the way west to the Office.");
            AddToken("The Pressure House", "Venue:pressure.exit", "Tamsin's house. Its stair leads down to the Underheart, the world under the city.");
            if (StarterHabitat.Instance != null && StarterHabitat.Instance.VisitPoint(out at))
                AddPlace("The creature sanctuary", at, "Calm creatures near your first court (C on the map). Walk up slowly and watch one with E / Y.");
            AddToken("The stone threshold", "Realm:threshold", "The path to the crystal seam at the edge of the city.");
            AddToken("The mineral grotto", "Realm:grotto", "A cave you can walk through, on the way to Shardwood.");
            AddToken("The Azure Glade", "Realm:azure", "A clearing in the woods, behind the threshold and the grotto.");
            if (_wild != null)
                AddPlace("Nearest wild place", _wild.Center + Vector3.back * (_wild.Radius + 12f),
                    _wild.Name + ", " + WildsLayout.BiomeName(_wild.Biome) + ". The way ends just south of it. Walk in to discover it.");
            if (Game.Wilds != null && Game.Wilds.ArtWalkL2(out at, out label)) AddPlace("The Redspire rocks", at, "Red rock towers and old dead trees, far out in the wilds.");
            if (_art != null && _art.LandmarkApproach("OasisPavilion", out at)) AddPlace("Mirrorwell Oasis", at, "A carved stone pavilion by the water, out in the desert.");
        }

        private void AddToken(string title, string token, string about)
        {
            Vector3 at;
            if (TryResolveWorldRewriteRouteWR02C(token, out at)) AddPlace(title, at, about);
        }

        private void AddPlace(string title, Vector3 at, string about)
        {
            _places.Add(new PlainPlace { Title = title, At = at, About = about });
        }

        private void MarkPlace(PlainPlace p)
        {
            if (Game.Gps == null || Game.Player == null) { _route = "The map is not ready yet."; return; }
            Game.Gps.SetWaypoint(p.At);
            _route = "Marked: " + p.Title + ". " + (Game.Gps.HasMissionTarget ? "Your mission route comes first." : "Close the menu and follow the line on the map.");
            if (Game.Hud != null) Game.Hud.Notify(_route, 5f);
        }
    }
}
