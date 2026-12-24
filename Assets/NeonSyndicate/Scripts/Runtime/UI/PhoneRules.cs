using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One short message on the player's phone, kept in the save. Append fields only.</summary>
    [Serializable]
    public sealed class PhoneNote
    {
        /// <summary>Who wrote it.</summary>
        public string Who = "";
        /// <summary>The message itself.</summary>
        public string Text = "";
        /// <summary>The day it came in (the city clock).</summary>
        public int Day = 1;
        /// <summary>The hour it came in (0 to 24).</summary>
        public float Hour;
        /// <summary>True once the player has opened the Messages list.</summary>
        public bool Read;
        /// <summary>True when the message points to a place (X and Z).</summary>
        public bool HasSpot;
        /// <summary>The place, east and west.</summary>
        public float X;
        /// <summary>The place, north and south.</summary>
        public float Z;
    }

    /// <summary>What a contact does for the player when called.</summary>
    public enum PhoneJob
    {
        /// <summary>Only talks.</summary>
        None,
        /// <summary>Marks the nearest closed chest on the map.</summary>
        FindChest,
        /// <summary>Fills the tonics.</summary>
        Tonics,
        /// <summary>Brings a box of crafting materials.</summary>
        Parts,
        /// <summary>Brings a car.</summary>
        Car,
        /// <summary>Repairs the ride beside the player.</summary>
        Repair,
        /// <summary>Drives the player to a known place.</summary>
        Taxi,
        /// <summary>Sends two helpers for 90 seconds.</summary>
        Helpers,
        /// <summary>Fills the power energy.</summary>
        Energy,
        /// <summary>Makes a payphone ring with a contract.</summary>
        Contract,
        /// <summary>Makes the wardens stop searching.</summary>
        Bribe,
        /// <summary>Buys the guns the player does not want.</summary>
        SellGuns,
        /// <summary>Pays for hidden satchels and names the bounties.</summary>
        Satchels
    }

    /// <summary>One service on the phone: who gives it, what it is called, what it costs and how long the contact needs afterwards.</summary>
    public sealed class PhoneService
    {
        /// <summary>The contact's name, exactly as in the contact list.</summary>
        public string Who;
        /// <summary>What it does.</summary>
        public PhoneJob Job;
        /// <summary>The name of the service on the phone.</summary>
        public string Title;
        /// <summary>One short line that explains it.</summary>
        public string Small;
        /// <summary>The fixed price, or 0 when it is free or worked out when called.</summary>
        public int Price;
        /// <summary>Seconds before the contact does it again.</summary>
        public float Wait;
    }

    /// <summary>
    /// The pure rules of the phone: the services of the contacts with prices and waiting times, the fare of a ride, and when
    /// a message may come in and how the list of messages is kept.
    /// </summary>
    public static class PhoneRules
    {
        /// <summary>Seconds between two messages.</summary>
        public const float NewsGap = 180f;
        /// <summary>The most messages the phone keeps.</summary>
        public const int MaxNotes = 60;
        /// <summary>Seconds Dante's helpers stay.</summary>
        public const float HelperSeconds = 90f;
        /// <summary>What a runner takes for one tonic.</summary>
        public const int TonicPrice = 60;

        /// <summary>Every service, in the order of the contact list.</summary>
        public static readonly PhoneService[] Services =
        {
            new PhoneService { Who = "Luma", Job = PhoneJob.FindChest, Title = "Listen for a chest", Small = "Marks the nearest closed chest. Free.", Wait = 60f },
            new PhoneService { Who = "Mara Solane", Job = PhoneJob.Tonics, Title = "Refill my tonics", Small = "A runner brings them, 60 vey for each.", Wait = 120f },
            new PhoneService { Who = "Ion Solane", Job = PhoneJob.Parts, Title = "Send a box of parts", Small = "Forge materials, picked at random.", Price = 500, Wait = 300f },
            new PhoneService { Who = "Jax Calder", Job = PhoneJob.Car, Title = "Bring me a ride", Small = "A fast one, parked near you.", Price = 1000, Wait = 20f },
            new PhoneService { Who = "Jax Calder", Job = PhoneJob.Repair, Title = "Repair my ride here", Small = "The ride you sit in or stand beside.", Wait = 30f },
            new PhoneService { Who = "Nico Ash", Job = PhoneJob.Taxi, Title = "Drive me somewhere", Small = "Pick a place you know. Paid by distance.", Wait = 60f },
            new PhoneService { Who = "Dante Rook", Job = PhoneJob.Helpers, Title = "Send two of your people", Small = "They fight for you for 90 seconds.", Price = 1500, Wait = 300f },
            new PhoneService { Who = "June Pyre", Job = PhoneJob.Energy, Title = "Fill my power", Small = "All your energy, at once.", Price = 400, Wait = 150f },
            new PhoneService { Who = "Iris Moon", Job = PhoneJob.Contract, Title = "Ask for a contract", Small = "A calling stone near you starts to sing.", Wait = 10f },
            new PhoneService { Who = "Officer Valez", Job = PhoneJob.Bribe, Title = "Lose my file", Small = "The wardens stop searching. 1,000 vey a lantern.", Wait = 90f },
            new PhoneService { Who = "Sable Knox", Job = PhoneJob.SellGuns, Title = "Buy my old guns", Small = "Spare guns up to Rare. Never favorites.", Wait = 5f },
            new PhoneService { Who = "The Collector", Job = PhoneJob.Satchels, Title = "Report to the Collector", Small = "Pay for hidden satchels, and today's bounties.", Wait = 5f },
        };

        /// <summary>The fare for a ride over this distance in meters, rounded to ten.</summary>
        public static int Fare(float meters)
        {
            if (float.IsNaN(meters) || meters < 0f) meters = 0f;
            return Mathf.Clamp(Mathf.RoundToInt((40f + meters * 0.2f) / 10f) * 10, 50, 600);
        }

        /// <summary>Why the driver does not come now ("" when he does).</summary>
        public static string WhyNoTaxi(bool mission, bool fight, int stars, bool inVehicle, bool outside, bool falling)
        {
            if (mission) return "You're working. I don't drive into other people's jobs.";
            if (stars > 0) return "Lose the wardens first. I just washed the wagon.";
            if (fight) return "People are shooting at you. Call me when that is over.";
            if (inVehicle) return "You already have a ride. Get out first.";
            if (!outside) return "I can't drive in there. Come out to the street.";
            if (falling) return "Stand still on the ground first.";
            return "";
        }

        /// <summary>True when a message may come in now: at most one every three minutes, never in fights, scenes, missions or pursuits.</summary>
        public static bool MayBuzz(float now, float last, bool playing, bool mission, bool fight, int stars, bool scene, bool menu)
        {
            return playing && !mission && !fight && stars == 0 && !scene && !menu && now - last >= NewsGap;
        }

        /// <summary>True when the list holds this text already, and it is younger than this many hours of city time.</summary>
        public static bool Knows(List<PhoneNote> list, string text, int day, float hour, float hours)
        {
            if (list == null) return false;
            foreach (PhoneNote n in list)
                if (n != null && n.Text == text && (day - n.Day) * 24f + hour - n.Hour < hours) return true;
            return false;
        }

        /// <summary>Puts a new message on top and drops the oldest ones.</summary>
        public static void Add(List<PhoneNote> list, PhoneNote note)
        {
            if (list == null || note == null || string.IsNullOrEmpty(note.Text)) return;
            list.RemoveAll(n => n == null || n.Text == note.Text);
            list.Insert(0, note);
            while (list.Count > MaxNotes) list.RemoveAt(list.Count - 1);
        }

        /// <summary>How many messages the player has not read.</summary>
        public static int Unread(List<PhoneNote> list)
        {
            int n = 0;
            if (list != null) foreach (PhoneNote m in list) if (m != null && !m.Read) n++;
            return n;
        }

        /// <summary>Repairs a loaded list: no empty messages, no broken numbers, not too long. Null becomes an empty list.</summary>
        public static List<PhoneNote> Clean(List<PhoneNote> list)
        {
            List<PhoneNote> all = list ?? new List<PhoneNote>();
            all.RemoveAll(n => n == null || string.IsNullOrEmpty(n.Text));
            foreach (PhoneNote n in all)
            {
                if (n.Who == null) n.Who = "";
                if (float.IsNaN(n.Hour) || float.IsInfinity(n.Hour)) n.Hour = 0f;
                if (float.IsNaN(n.X) || float.IsNaN(n.Z) || float.IsInfinity(n.X) || float.IsInfinity(n.Z)) { n.HasSpot = false; n.X = 0f; n.Z = 0f; }
            }
            while (all.Count > MaxNotes) all.RemoveAt(all.Count - 1);
            return all;
        }

        /// <summary>A copy of a message (the save block is copied whole).</summary>
        public static PhoneNote Copy(PhoneNote n)
        {
            return new PhoneNote { Who = n.Who, Text = n.Text, Day = n.Day, Hour = n.Hour, Read = n.Read, HasSpot = n.HasSpot, X = n.X, Z = n.Z };
        }
    }
}
