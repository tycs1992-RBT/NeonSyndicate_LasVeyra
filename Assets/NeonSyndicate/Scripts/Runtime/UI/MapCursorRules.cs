using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One mark the map cross can jump to.</summary>
    public struct MapMark
    {
        public Vector3 Position;
        public string Name;
        /// <summary>One of the kinds of MapCursorRules (missions, quests, keeps, shops, places).</summary>
        public int Kind;
    }

    /// <summary>
    /// The maths of the map cross for a controller and the arrow keys (engine-free, tested offline): moving, zooming, the
    /// part of the map that is on screen, the order in which marks are visited, and when a press clears the waypoint.
    /// Map positions are texture coordinates, 0 to 1, with v pointing north.
    /// </summary>
    public static class MapCursorRules
    {
        public const int Missions = 0;
        public const int Quests = 1;
        public const int Keeps = 2;
        public const int Shops = 3;
        public const int Places = 4;
        public const int Kinds = 5;

        public const float MinZoom = 1f;
        public const float MaxZoom = 12f;
        /// <summary>Stick travel that does nothing.</summary>
        public const float DeadZone = 0.2f;
        /// <summary>A full push crosses this many map heights (as shown) in a second.</summary>
        public const float PanSpeed = 0.85f;
        /// <summary>A mark this close to the cross counts as under it, in pixels of the menu.</summary>
        public const float SnapPixels = 15f;

        private static readonly string[] KindNames = { "MISSION", "QUESTS", "KEEPS AND BOSSES", "SHOPS AND HOMES", "PLACES FOUND" };

        /// <summary>The heading shown over the name of a mark.</summary>
        public static string KindName(int kind)
        {
            return kind >= 0 && kind < Kinds ? KindNames[kind] : "";
        }

        /// <summary>Stick or arrow keys to a smooth push: nothing in the dead zone, fine near it, full at the rim.</summary>
        public static Vector2 Push(Vector2 stick)
        {
            float m = stick.magnitude;
            if (m <= DeadZone) return Vector2.zero;
            float k = Mathf.Clamp01((m - DeadZone) / (1f - DeadZone));
            return stick / m * (k * k);
        }

        /// <summary>The new centre of the map after a push for dt seconds. spanV is the part of the map height on screen, so
        /// the map runs under the cross at the same speed on screen at every zoom. The centre stays on the map.</summary>
        public static Vector2 Pan(Vector2 center, Vector2 push, float spanV, float dt)
        {
            return Clamp(center + push * (PanSpeed * Mathf.Max(0f, spanV) * Mathf.Max(0f, dt)));
        }

        /// <summary>Keeps the cross on the map, so that every edge and corner can be reached.</summary>
        public static Vector2 Clamp(Vector2 center)
        {
            return new Vector2(Mathf.Clamp01(center.x), Mathf.Clamp01(center.y));
        }

        /// <summary>Zoom after holding the zoom axis (-1 to 1) for dt seconds.</summary>
        public static float Zoom(float zoom, float axis, float dt)
        {
            float a = Mathf.Abs(axis) < DeadZone ? 0f : axis;
            return Mathf.Clamp(zoom * Mathf.Exp(a * 1.7f * Mathf.Max(0f, dt)), MinZoom, MaxZoom);
        }

        /// <summary>The part of the map picture inside the view: its texture rectangle and where that lies on screen. False
        /// when the view shows none of it.</summary>
        public static bool Sheet(Rect view, Rect local, out Rect uv, out Rect screen)
        {
            float u0 = Mathf.Max(0f, view.xMin), u1 = Mathf.Min(1f, view.xMax), v0 = Mathf.Max(0f, view.yMin), v1 = Mathf.Min(1f, view.yMax);
            uv = new Rect(u0, v0, u1 - u0, v1 - v0);
            screen = local;
            if (u1 <= u0 || v1 <= v0 || view.width <= 0f || view.height <= 0f) return false;
            screen = new Rect(local.x + (u0 - view.xMin) / view.width * local.width, local.y + (view.yMax - v1) / view.height * local.height,
                (u1 - u0) / view.width * local.width, (v1 - v0) / view.height * local.height);
            return true;
        }

        /// <summary>The kind of a mark on the map, or -1 for marks the tour leaves out (chests, police, ordinary doors,
        /// places not found yet). Letters are the ones the map draws.</summary>
        public static int KindOf(BlipKind kind, string letter, string label)
        {
            string l = letter ?? "", name = label ?? "";
            switch (kind)
            {
                case BlipKind.Objective:
                case BlipKind.Destination:
                case BlipKind.VehicleTarget: return Missions;
                case BlipKind.Contact: return l == "Q" ? Quests : Missions;
                case BlipKind.Service:
                    if (l == "I" || l == "*") return -1;
                    return l == "\u03A9" ? Places : Shops;
                case BlipKind.Activity: break;
                default: return -1;
            }
            if (name.StartsWith("Resume", System.StringComparison.Ordinal)) return Quests;
            switch (l)
            {
                case "E":
                case "Q": return Quests;
                case "C": return name == "Sanctuary" ? Places : Quests;
                case "H":
                case "K":
                case "R":
                case "B": return name.IndexOf("chest", System.StringComparison.OrdinalIgnoreCase) >= 0 ? -1 : Keeps;
                case "A": return Shops;
                case "+":
                case "V":
                case "k":
                case "?": return -1;
                default: return name.Length > 0 ? Places : -1;
            }
        }

        /// <summary>Sorts the marks for the tour: by kind, the nearest to Malik first inside a kind.</summary>
        public static void Sort(List<MapMark> marks, Vector3 from)
        {
            if (marks == null) return;
            marks.Sort((a, b) =>
            {
                if (a.Kind != b.Kind) return a.Kind.CompareTo(b.Kind);
                int d = Flat(a.Position, from).CompareTo(Flat(b.Position, from));
                return d != 0 ? d : string.CompareOrdinal(a.Name, b.Name);
            });
        }

        /// <summary>The mark visited last, found again after the list was made anew (marks can move); -1 when it is gone.</summary>
        public static int Find(IList<MapMark> marks, string name, Vector3 at)
        {
            int best = -1;
            float bd = 150f * 150f;
            for (int i = 0; marks != null && i < marks.Count; i++)
            {
                if (marks[i].Name != name) continue;
                float d = Flat(marks[i].Position, at);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>The mark after the current one, around the end; with nextKind the first mark of the next kind. Current -1
        /// starts at the beginning. Returns -1 only for an empty list.</summary>
        public static int Next(IList<MapMark> marks, int current, bool nextKind)
        {
            int n = marks != null ? marks.Count : 0;
            if (n == 0) return -1;
            if (current < 0 || current >= n) return 0;
            if (!nextKind) return (current + 1) % n;
            for (int k = 1; k <= n; k++)
            {
                int i = (current + k) % n;
                if (marks[i].Kind != marks[current].Kind) return i;
            }
            return 0;
        }

        /// <summary>The mark under the cross, or -1. reach is in metres (SnapPixels at the present zoom).</summary>
        public static int Under(IList<MapMark> marks, Vector3 cross, float reach)
        {
            int best = -1;
            float bd = reach * reach;
            for (int i = 0; marks != null && i < marks.Count; i++)
            {
                float d = Flat(marks[i].Position, cross);
                if (d <= bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>True when a press at the cross takes the waypoint away (it stands under the cross) instead of setting one.</summary>
        public static bool Clears(bool hasWaypoint, Vector3 waypoint, Vector3 cross, float reach)
        {
            return hasWaypoint && Flat(waypoint, cross) <= reach * reach;
        }

        /// <summary>A distance in short words.</summary>
        public static string Metres(float m)
        {
            return m < 950f ? Mathf.RoundToInt(m / 10f) * 10 + " m" : (Mathf.Round(m / 100f) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " km";
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return x * x + z * z;
        }
    }
}
