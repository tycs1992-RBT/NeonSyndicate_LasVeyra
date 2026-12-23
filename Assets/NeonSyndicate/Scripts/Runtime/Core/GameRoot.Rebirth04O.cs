using UnityEngine;
namespace NeonSyndicate
{
    public sealed partial class GameRoot
    {
        private void DrawWorld04O(Rect rect)
        {
            UIKit.Rect(rect,UIKit.Panel);
            bool revised=Game.Layout!=null && Game.Layout.Revision04O!=CityRevision04O.Legacy04N;
            bool compact=Game.Layout!=null && Game.Layout.Gothic04OB;
            UIKit.Text(new Rect(rect.x+24,rect.y+20,rect.width-48,40),Game.Layout!=null && Game.Layout.Realms04OD?"THE CRYSTAL REALMS":Game.Layout!=null && Game.Layout.Fractured04OC?"THE FRACTURED WILDS":compact?"THE GOTHIC CRYSTAL REALM":revised?"THE SHATTERED METROPOLIS":"LEGACY LAS VEYRA",28,UIKit.Cyan,TextAnchor.UpperLeft,FontStyle.Bold);
            UIKit.Text(new Rect(rect.x+24,rect.y+72,rect.width-48,100),compact? "Las Veyra as it stands today: the walled crystal city, the badlands, the snowline and the wilds around it. Every road on the map can be walked, driven or flown." : revised?
                "This save was made in an earlier version of the city, and it plays there. New Game, Continue and Free Roam on the title screen play the current world.":
                "This session plays an older save in the original city it was made in. Old saves are never silently relocated. New Game, Continue and Free Roam on the title screen play the current world.",21,Color.white,TextAnchor.UpperLeft,FontStyle.Normal,false,true);
            if(UIKit.Button(new Rect(rect.x+24,rect.y+185,390,48),Settings.CrystalCompass04O?"Navigation: crystal compass":"Navigation: road minimap",false,21))
            { Settings.CrystalCompass04O=!Settings.CrystalCompass04O;Settings.Save(); }
            UIKit.Text(new Rect(rect.x+24,rect.y+250,rect.width-48,100),"The full map, the route to your goal and the wardens' search circle work with both. In a vehicle and while you are hunted you always see the road map. An older save opens in the world it was made in.",20,Color.white,TextAnchor.UpperLeft,FontStyle.Normal,false,true);
        }
    }
}
