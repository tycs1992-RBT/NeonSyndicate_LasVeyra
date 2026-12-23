using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pause map for a controller and the arrow keys. A cross stands in the middle and the map moves under it: left
    /// stick or arrows move, right stick or Page Up and Page Down zoom, A or Enter sets or clears the waypoint at the
    /// cross, X or Home goes to Malik, Y or N goes to the next mark (held, or with Shift: to the next kind of mark). The
    /// D-pad leaves the cross for the buttons and lists; the stick comes back to it. The mouse works as before.
    /// </summary>
    public sealed partial class MenuSystem
    {
        /// <summary>The cross is on: a controller or the arrow keys steer the map.</summary>
        private bool _mapCross;
        /// <summary>The D-pad chose the buttons and lists on the map page; the cross waits.</summary>
        private bool _mapLists;
        /// <summary>The cross was used in this visit: the centre may stand anywhere on the map, also at its edge.</summary>
        private bool _mapLoose;
        /// <summary>A was pressed; handled at the next drawing, where the map layers can take the press first.</summary>
        private bool _crossPress;
        private Vector2 _mapSize = new Vector2(1800f, 820f);
        private readonly List<MapMark> _marks = new List<MapMark>();
        private float _marksAt = -9f;
        private MapMark _mark;
        /// <summary>The cross stands on the mark it jumped to and has not moved since.</summary>
        private bool _onMark;

        private bool MapPageShown { get { return _screen == MenuScreen.Pause && _page == null && _tab == Tab.Map; } }

        /// <summary>True while the map takes the stick, A, X and Y, so the menu focus (PadNav) must not.</summary>
        public bool MapOwnsInput { get { return _mapCross && MapPageShown; } }

        /// <summary>Forgets the cross of the last visit (each time the pause menu opens).</summary>
        private void BeginMapVisit()
        {
            _mapCross = false;
            _mapLists = false;
            _mapLoose = false;
            _crossPress = false;
            _onMark = false;
            _marksAt = -9f;
        }

        /// <summary>Reads stick, triggers and keys for the map once per frame.</summary>
        private void TickMapCursor()
        {
            if (!MapPageShown)
            {
                _mapCross = false;
                _crossPress = false;
                return;
            }
            if (Time.frameCount == _pauseOpenedFrame) return;
            Vector2 stick = Vector2.zero;
            float zoom = 0f;
            bool press = false, home = false, next = false, nextKind = false, lists = false;
            if (Pad.Connected)
            {
                stick = Pad.LeftStick;
                zoom = Pad.RightStick.y;
                lists = Pad.Down(PadButton.DUp) || Pad.Down(PadButton.DDown) || Pad.Down(PadButton.DLeft) || Pad.Down(PadButton.DRight);
                press = Pad.Down(PadButton.South) && !_mapLists;
                home = Pad.Down(PadButton.West);
                next = Pad.Tapped(PadButton.North);
                nextKind = Pad.HoldStarted(PadButton.North);
            }
            Vector2 keys = new Vector2((GInput.Held(KeyCode.RightArrow) ? 1f : 0f) - (GInput.Held(KeyCode.LeftArrow) ? 1f : 0f),
                (GInput.Held(KeyCode.UpArrow) ? 1f : 0f) - (GInput.Held(KeyCode.DownArrow) ? 1f : 0f));
            if (keys != Vector2.zero) stick = keys.normalized;
            if (GInput.Held(KeyCode.PageUp) || GInput.Held(KeyCode.Equals) || GInput.Held(KeyCode.KeypadPlus)) zoom = 1f;
            if (GInput.Held(KeyCode.PageDown) || GInput.Held(KeyCode.Minus) || GInput.Held(KeyCode.KeypadMinus)) zoom = -1f;
            press |= GInput.Down(KeyCode.Return) || GInput.Down(KeyCode.KeypadEnter);
            home |= GInput.Down(KeyCode.Home);
            if (GInput.Down(KeyCode.N))
            {
                if (GInput.Held(KeyCode.LeftShift) || GInput.Held(KeyCode.RightShift)) nextKind = true;
                else next = true;
            }

            Vector2 push = MapCursorRules.Push(stick);
            bool steered = push != Vector2.zero || Mathf.Abs(zoom) > MapCursorRules.DeadZone || home || next || nextKind;
            bool pad = Pad.Connected && Pad.LastUsed;
            if (lists) { _mapLists = true; _mapCross = false; }
            else if (steered || press && _mapCross || pad && !_mapLists)
            {
                _mapCross = true;
                _mapLists = false;
                _mapLoose = true;
            }
            if (!pad && !steered && GInput.RawMouseDelta.sqrMagnitude > 4f) _mapCross = false;
            if (!_mapCross) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (Mathf.Abs(zoom) > MapCursorRules.DeadZone) _mapZoom = MapCursorRules.Zoom(_mapZoom, zoom, dt);
            if (push != Vector2.zero)
            {
                _mapCenter = MapCursorRules.Pan(_mapCenter, push, 1f / _mapZoom, dt);
                _onMark = false;
            }
            if (home)
            {
                _mapCenter = MapCursorRules.Clamp(MapTexture.WorldToUV(Game.PlayerPosition));
                _onMark = false;
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIHover, 0.5f);
            }
            if (next || nextKind) NextMark(nextKind);
            if (press) _crossPress = true;
        }

        /// <summary>For debug lines: steers the map cross as stick and buttons would. push moves for a second.</summary>
        public void SteerMap(Vector2 push, float zoomTo, bool nextMark, bool press)
        {
            if (!MapPageShown) return;
            _mapCross = true;
            _mapLists = false;
            _mapLoose = true;
            if (zoomTo > 0f) _mapZoom = Mathf.Clamp(zoomTo, MapCursorRules.MinZoom, MapCursorRules.MaxZoom);
            if (push != Vector2.zero) { _mapCenter = MapCursorRules.Pan(_mapCenter, push, 1f / _mapZoom, 1f); _onMark = false; }
            if (nextMark) NextMark(false);
            if (press) _crossPress = true;
        }

        /// <summary>Goes to the next mark, or to the first mark of the next kind.</summary>
        private void NextMark(bool nextKind)
        {
            GatherMarks();
            int at = MapCursorRules.Next(_marks, _onMark || !string.IsNullOrEmpty(_mark.Name) ? MapCursorRules.Find(_marks, _mark.Name, _mark.Position) : -1, nextKind);
            if (at < 0) { Status("No marks on the map yet."); return; }
            _mark = _marks[at];
            _onMark = true;
            _mapCross = true;
            _mapLoose = true;
            _mapCenter = MapCursorRules.Clamp(MapTexture.WorldToUV(_mark.Position));
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIHover, 0.5f);
        }

        /// <summary>All marks the tour visits, sorted: missions, quests, keeps, shops, places found.</summary>
        private void GatherMarks()
        {
            _marksAt = Time.unscaledTime;
            _marks.Clear();
            for (int i = 0; i < Blip.All.Count; i++)
            {
                Blip b = Blip.All[i];
                if (b == null || !b.ShowOnMap || !b.Visible || b.Dead) continue;
                int kind = MapCursorRules.KindOf(b.Kind, b.Letter, b.Label);
                if (kind < 0) continue;
                _marks.Add(new MapMark { Position = b.WorldPosition, Name = string.IsNullOrEmpty(b.Label) ? MapCursorRules.KindName(kind) : b.Label, Kind = kind });
            }
            if (Game.Campaign != null) Game.Campaign.AddMapMarks(_marks);
            MapCursorRules.Sort(_marks, Game.PlayerPosition);
        }

        /// <summary>Keeps the view on the map. The mouse keeps the old limits; the cross may reach every edge.</summary>
        private void LimitMapCenter(float spanU, float spanV)
        {
            if (_mapLoose) { _mapCenter = MapCursorRules.Clamp(_mapCenter); return; }
            // When zoomed out further than the map is wide, keep it centred instead of pinning it to one side.
            _mapCenter.x = spanU >= 1.2f ? 0.5f : Mathf.Clamp(_mapCenter.x, spanU * 0.5f - 0.1f, 1.1f - spanU * 0.5f);
            _mapCenter.y = spanV >= 1.2f ? 0.5f : Mathf.Clamp(_mapCenter.y, spanV * 0.5f - 0.1f, 1.1f - spanV * 0.5f);
        }

        /// <summary>Draws the part of the map picture that is in view, with a thin line at the edge of the world.</summary>
        private void DrawMapSheet(Rect local, Texture2D tex, Rect view)
        {
            _mapSize = local.size;
            Rect uv, screen;
            if (!MapCursorRules.Sheet(view, local, out uv, out screen)) return;
            GUI.DrawTextureWithTexCoords(screen, tex, uv);
            UIKit.Frame(screen, new Color(1f, 1f, 1f, 0.18f), 1.5f);
        }

        /// <summary>The point the map asks about: the cross when it is on, else the mouse.</summary>
        private Vector2 MapPoint(Event e, Rect local)
        {
            return _mapCross ? local.center : e.mousePosition;
        }

        /// <summary>True on the one drawing event that carries a press of A at the cross.</summary>
        private bool CrossPressed(Event e)
        {
            return _mapCross && _crossPress && e.type == EventType.Repaint;
        }

        /// <summary>Metres that SnapPixels are at the present zoom.</summary>
        private float SnapMetres { get { return MapCursorRules.SnapPixels * 2f * CityLayout.MapHalf / (_mapZoom * Mathf.Max(100f, _mapSize.y)); } }

        /// <summary>Draws the cross with the name under it, and sets or clears the waypoint when A was pressed and no map
        /// layer took the press.</summary>
        private void DrawMapCross(Event e, Rect local, Func<Vector2, Vector3> toWorld, bool used)
        {
            if (!_mapCross || e.type != EventType.Repaint) return;
            if (Time.unscaledTime - _marksAt > 1f) GatherMarks();
            Vector2 c = local.center;
            Vector3 at = toWorld(c);
            float reach = SnapMetres;
            MapMark under = _mark;
            bool any = _onMark;
            if (!any)
            {
                int i = MapCursorRules.Under(_marks, at, reach);
                if (i >= 0) { under = _marks[i]; any = true; }
            }
            if (_crossPress)
            {
                _crossPress = false;
                if (!used && Game.Gps != null) ToggleWaypoint(any ? under.Position : at, reach);
            }
            Color line = any ? UIKit.Gold : Color.white;
            CrossArm(new Rect(c.x - 26f, c.y - 1.5f, 16f, 3f), line);
            CrossArm(new Rect(c.x + 10f, c.y - 1.5f, 16f, 3f), line);
            CrossArm(new Rect(c.x - 1.5f, c.y - 26f, 3f, 16f), line);
            CrossArm(new Rect(c.x - 1.5f, c.y + 10f, 3f, 16f), line);
            string name = any ? under.Name : "";
            string far = MapCursorRules.Metres(MathUtil.FlatDistance(Game.PlayerPosition, at)) + " from Malik";
            string head = any ? MapCursorRules.KindName(under.Kind) + "   " + far : far;
            float w = Mathf.Min(local.width - 40f, Mathf.Max(UIKit.Measure(name, 23, FontStyle.Bold).x, UIKit.Measure(head, 16).x) + 36f);
            Rect box = new Rect(c.x - w * 0.5f, c.y + 38f, w, any ? 62f : 30f);
            UIKit.Rect(box, new Color(0f, 0f, 0f, 0.72f));
            UIKit.Text(new Rect(box.x, box.y + 4f, w, 22f), head, 16, new Color(0.8f, 0.85f, 0.9f), TextAnchor.MiddleCenter);
            if (any) UIKit.Text(new Rect(box.x + 6f, box.y + 26f, w - 12f, 32f), name, 23, UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private static void CrossArm(Rect r, Color c)
        {
            UIKit.Rect(new Rect(r.x - 1.5f, r.y - 1.5f, r.width + 3f, r.height + 3f), new Color(0f, 0f, 0f, 0.8f));
            UIKit.Rect(r, c);
        }

        private void ToggleWaypoint(Vector3 at, float reach)
        {
            if (!MapCursorRules.Clears(Game.Gps.HasWaypoint, Game.Gps.Waypoint, at, reach)) { Game.Gps.SetWaypoint(at); return; }
            Game.Gps.ClearWaypoint();
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIBack, 0.5f);
        }

        /// <summary>The first three lines of the legend: how to use the map with what the player holds.</summary>
        private string MapLegend(int line)
        {
            if (MenuDebug.PadShown)
                return line == 0 ? "Left stick: move   Right stick: zoom" : line == 1 ? Pad.Glyph(PadButton.South) + ": waypoint   " + Pad.Glyph(PadButton.West) + ": Malik" : Pad.Glyph(PadButton.North) + ": next mark   D-pad: lists";
            if (_mapCross)
                return line == 0 ? "Arrows: move   Page Up, Down: zoom" : line == 1 ? "Enter: waypoint   Home: Malik" : "N: next mark";
            return line == 0 ? "Click: set waypoint" : line == 1 ? "Right click: clear waypoint" : "Drag: pan   Wheel: zoom";
        }

        /// <summary>The buttons of the map for the bottom line.</summary>
        private string MapHintLine()
        {
            if (MenuDebug.PadShown)
                return "[Left stick] move     [Right stick] zoom     " + Pad.Tag(PadButton.South) + " waypoint     " + Pad.Tag(PadButton.West) + " Malik     " +
                       Pad.Tag(PadButton.North) + " next mark, hold: next kind     [D-pad] lists     " + Pad.Tag(PadButton.East) + " close";
            return "Click or Enter waypoint     drag or arrows move     wheel or Page Up, Page Down zoom     Home Malik     N next mark     Esc close";
        }
    }
}
