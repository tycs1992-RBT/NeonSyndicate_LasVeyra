using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a large vehicle carries.</summary>
    public enum FleetLoad
    {
        /// <summary>A riveted box with pointed panels and a company name.</summary>
        Box,
        /// <summary>Wooden sides under a laced canvas.</summary>
        Tarp,
        /// <summary>The armoured truck: thick plates and a round vault door.</summary>
        Vault,
        /// <summary>The passenger coach.</summary>
        Coach
    }

    /// <summary>One Blender part of a vehicle: where its origin stands and how far it is stretched to fit.</summary>
    public struct FleetPiece
    {
        /// <summary>File name in Resources/Look/Kit, without the ending.</summary>
        public string Part;
        /// <summary>The part's origin in the space of the vehicle.</summary>
        public Vector3 At;
        /// <summary>Stretch per axis (right, up, forward).</summary>
        public Vector3 Scale;
        /// <summary>Turn to the left or right in degrees.</summary>
        public float Yaw;

        /// <summary>A part at a place with a stretch and a turn.</summary>
        public FleetPiece(string part, Vector3 at, Vector3 scale, float yaw = 0f)
        {
            Part = part;
            At = at;
            Scale = scale;
            Yaw = yaw;
        }
    }

    /// <summary>
    /// Look Revamp: the plain numbers of the freight trucks and the coach. The Blender parts (tools/look/blender/kit_fleet.py)
    /// were made for a 7.6 m truck and an 11 m coach; here they are fitted to the size a vehicle really has, so size, pads,
    /// seats and collision stay what they always were.
    /// </summary>
    public static class LookFleetRules
    {
        /// <summary>Part names.</summary>
        public const string Cab = "fleet_cab", Door = "fleet_cab_door", Stack = "fleet_stack", Pod = "fleet_pod", Rack = "fleet_rack", Canister = "fleet_canister", Lantern = "fleet_lantern", Mirror = "fleet_mirror", BackDoors = "fleet_vanback";

        /// <summary>Material places of a large body. Glass must stay second: a wreck paints that one black.</summary>
        public const int Paint = 0, Glass = 1, Chrome = 2, Dark = 3, Leather = 4, Accent = 5, Steel = 6, Brass = 7, Canvas = 8, Places = 9;

        /// <summary>The light of a freight or coach engine.</summary>
        public static readonly Color Violet = new Color(0.56f, 0.24f, 1f);

        private const float TruckWidth = 2.4f, TruckHeight = 3.2f, TruckClearance = 0.32f, CabLength = 2.2f, LoadLength = 5.4f, CoachWidth = 2.55f, CoachLength = 11f;

        private static readonly string[] Companies = { "VEYRA FREIGHT", "BRASS CROWN HAULAGE", "OLD SILVER ALES", "LANTERN BREAD", "QUARTZ ROAD STONE", "NIGHT TIDE FISH" };

        private static readonly District[] Stops = { District.OldSilver, District.GlassHeights, District.MirageStrip, District.SunkenRow, District.BrassProjects, District.SkyrailOrbit, District.AshUnderpass };

        /// <summary>True for the body styles drawn here.</summary>
        public static bool Covers(BodyStyle body) { return body == BodyStyle.BoxTruck || body == BodyStyle.Bus; }

        /// <summary>The same paint always gives the same load and company, so a truck kept in a garage looks the same after loading.</summary>
        public static int KeyOf(Color paint)
        {
            return Mathf.Abs(Mathf.RoundToInt(paint.r * 100f) * 7 + Mathf.RoundToInt(paint.g * 100f) * 3 + Mathf.RoundToInt(paint.b * 100f) * 5);
        }

        /// <summary>What this vehicle carries.</summary>
        public static FleetLoad LoadOf(BodyStyle body, VehicleClass cls, Color paint)
        {
            if (body == BodyStyle.Bus) return FleetLoad.Coach;
            if (cls == VehicleClass.Armored) return FleetLoad.Vault;
            return KeyOf(paint) % 5 < 3 ? FleetLoad.Box : FleetLoad.Tarp;
        }

        /// <summary>The Blender part behind the cab, or the whole coach.</summary>
        public static string PartOf(FleetLoad load)
        {
            switch (load)
            {
                case FleetLoad.Tarp: return "fleet_tarp";
                case FleetLoad.Vault: return "fleet_vault";
                case FleetLoad.Coach: return "fleet_bus";
                default: return "fleet_box";
            }
        }

        /// <summary>Everything that is merged into the body mesh.</summary>
        public static List<FleetPiece> Pieces(FleetLoad load, float length, float width, float height, float clearance)
        {
            List<FleetPiece> list = new List<FleetPiece>(4);
            float up = (height - clearance) / (TruckHeight - TruckClearance), foot = clearance - TruckClearance * up;
            if (load == FleetLoad.Coach)
            {
                list.Add(new FleetPiece(PartOf(load), new Vector3(0f, foot, 0f), new Vector3(width / CoachWidth, up, length / CoachLength)));
                return list;
            }
            float wide = width / TruckWidth;
            list.Add(new FleetPiece(Cab, new Vector3(0f, 0f, length * 0.5f), new Vector3(wide, 1f, 1f)));
            list.Add(new FleetPiece(PartOf(load), new Vector3(0f, foot, -length * 0.5f), new Vector3(wide, up, (length - CabLength) / LoadLength)));
            for (int s = -1; s <= 1; s += 2) list.Add(new FleetPiece(Stack, new Vector3(s * wide, foot + 1.68f * up, length * 0.5f - 2.125f), new Vector3(1f, up, 1f)));
            return list;
        }

        /// <summary>The hinge of a cab door, at its front edge.</summary>
        public static Vector3 Hinge(float side, float length, float width) { return new Vector3(side * 1.10f * width / TruckWidth, 0f, length * 0.5f - 0.555f); }

        /// <summary>The middle of a headlight glass.</summary>
        public static Vector3 Headlight(FleetLoad load, float side, float length, float width)
        {
            if (load == FleetLoad.Coach) return new Vector3(side * 0.975f * width / CoachWidth, 0.87f, length * 0.5f + 0.004f);
            return new Vector3(side * 0.905f * width / TruckWidth, 0.905f, length * 0.5f + 0.019f);
        }

        /// <summary>The middle of a tail light glass.</summary>
        public static Vector3 Taillight(FleetLoad load, float side, float length, float width, float height, float clearance)
        {
            if (load == FleetLoad.Coach) return new Vector3(side * 1.075f * width / CoachWidth, 1.02f, -length * 0.5f - 0.004f);
            float up = (height - clearance) / (TruckHeight - TruckClearance);
            return new Vector3(side * 0.93f * width / TruckWidth, clearance + (0.515f - TruckClearance) * up, -length * 0.5f - 0.109f * (length - CabLength) / LoadLength);
        }

        /// <summary>Where the smoke of a truck leaves its right stack.</summary>
        public static Vector3 Exhaust(float length, float width, float height, float clearance)
        {
            return new Vector3(width / TruckWidth, clearance + (3.30f - TruckClearance) * (height - clearance) / (TruckHeight - TruckClearance), length * 0.5f - 2.125f);
        }

        /// <summary>The middle of the name board on the side of a box, just in front of its surface.</summary>
        public static Vector3 NameBoard(float side, float length, float width, float height, float clearance)
        {
            float up = (height - clearance) / (TruckHeight - TruckClearance);
            return new Vector3(side * 1.178f * width / TruckWidth, clearance + (1.41f - TruckClearance) * up, -length * 0.5f + 2.70f * (length - CabLength) / LoadLength);
        }

        /// <summary>The middle of the route board over the windshield, just in front of it.</summary>
        public static Vector3 RouteBoard(float length) { return new Vector3(0f, 2.57f, 5.186f * length / CoachLength); }

        /// <summary>The name on a freight box.</summary>
        public static string Company(int key) { return Companies[Mathf.Abs(key) % Companies.Length]; }

        /// <summary>The words on a coach: a line number and the district it drives to.</summary>
        public static string Route(int key)
        {
            int k = Mathf.Abs(key) % Stops.Length;
            return (k * 3 + 2) + "  " + CityLayout.DistrictName(Stops[k]).ToUpperInvariant();
        }

        /// <summary>The second livery colour: ivory on the coach and on dark trucks, deep ink on pale trucks, plain steel on armour.</summary>
        public static Color Second(FleetLoad load, Color paint)
        {
            if (load == FleetLoad.Vault) return new Color(0.25f, 0.25f, 0.27f);
            if (load == FleetLoad.Coach) return new Color(0.70f, 0.66f, 0.55f);
            return paint.r * 0.30f + paint.g * 0.59f + paint.b * 0.11f > 0.45f ? new Color(0.10f, 0.15f, 0.19f) : new Color(0.62f, 0.57f, 0.46f);
        }

        /// <summary>
        /// The material place of a slot, or -1 for the two slots that shine (they are a mesh of their own that goes dark on a
        /// wreck). The farthest level needs fewer materials.
        /// </summary>
        public static int PlaceOf(string slot, int level)
        {
            switch (slot)
            {
                case "paint": return Paint;
                case "glass": return Glass;
                case "chrome": return level > 1 ? Dark : Chrome;
                case "dark": return Dark;
                case "leather": return Leather;
                case "accent": return Accent;
                case "steel": return level > 1 ? Dark : Steel;
                case "brass": return Brass;
                case "canvas": return Canvas;
                default: return -1;
            }
        }

        /// <summary>The stretch of the shared pod for a pad: narrow and long under a truck, wider for its length under a car.</summary>
        public static Vector3 PodScale(float radius, float width)
        {
            float s = radius / 0.5f;
            return new Vector3(width > 0.32f ? s : s * 1.3f, s, s);
        }

        /// <summary>
        /// The parts bolted to a van. Its body part ends in an open arch, so every van gets a pair of back doors; delivery vans
        /// and ambulances also carry a spare crystal and two lanterns, delivery vans a loaded roof rack.
        /// </summary>
        public static List<FleetPiece> AddOns(BodyStyle body, VehicleClass cls, float length, float width, float height, float clearance)
        {
            List<FleetPiece> list = new List<FleetPiece>(5);
            if (body != BodyStyle.Van) return list;
            float wide = width / 2.02f, up = (height - clearance) / 2.0f, along = length / 5.3f, foot = clearance - 0.20f * up;
            list.Add(new FleetPiece(BackDoors, new Vector3(0f, foot, 0f), new Vector3(wide, up, along)));
            if (cls != VehicleClass.Van && cls != VehicleClass.Ambulance) return list;
            list.Add(new FleetPiece(Canister, new Vector3(0f, foot + 1.155f * up, -2.685f * along), new Vector3(1f, 1f, 1.4f), 90f));
            for (int s = -1; s <= 1; s += 2) list.Add(new FleetPiece(Lantern, new Vector3(s * 0.93f * wide, foot + 1.62f * up, -0.18f * along), new Vector3(s * 0.8f, 0.8f, 0.8f)));
            if (cls != VehicleClass.Van) return list;
            list.Add(new FleetPiece(Rack, new Vector3(0f, foot + 2.20f * up, -0.75f * along), new Vector3(0.75f * wide, 0.46f, 1.0f * along)));
            return list;
        }
    }
}
