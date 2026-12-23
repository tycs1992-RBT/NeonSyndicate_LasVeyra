using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The extra people of the road stops, the Strip and the court. One shared budget keeps their number small near the player;
    /// they are ordinary civilians (they flee, they can be hurt, children never), and they all leave with their place.
    /// </summary>
    public static class LookPeople
    {
        /// <summary>The tag every one of them carries, so quests and crowds never count them.</summary>
        public const string Tag = "look_life";
        public static readonly List<LookActor> All = new List<LookActor>();
        /// <summary>For the study list of the debug page: the last reason why nobody was placed.</summary>
        public static string LastRefusal = "";

        public static void ResetStatics()
        {
            All.Clear();
            LastRefusal = "";
        }

        /// <summary>The most extra people at once for the chosen graphics.</summary>
        public static int Most
        {
            get
            {
                switch (Settings.Graphics)
                {
                    case GraphicsPreset.Low: return 5;
                    case GraphicsPreset.Medium: return 9;
                    default: return 14;
                }
            }
        }

        public static int Room { get { Sweep(); return Mathf.Max(0, Most - All.Count); } }

        private static void Sweep()
        {
            for (int i = All.Count - 1; i >= 0; i--) if (All[i] == null) All.RemoveAt(i);
        }

        /// <summary>A person with a job at a place, or null when the budget is full. The caller removes it again.</summary>
        public static LookActor Spawn(LookJob job, Vector3 at, float yaw, Appearance look, string who, string[] lines, LookTool tool = LookTool.None, float seat = 0.45f)
        {
            if (Room <= 0) { LastRefusal = "budget of " + Most + " is full"; return null; }
            NpcController npc = NpcController.Spawn(at, yaw, NpcRole.Civilian, look, -1);
            if (npc == null) { LastRefusal = "no person built"; return null; }
            npc.name = "Life: " + who;
            npc.Persistent = true;
            npc.MissionTag = Tag;
            npc.DisplayName = who;
            npc.DropsLoot = false;
            npc.Courage = 0f;
            npc.Pacifist = true;
            npc.Home = at;
            npc.SetState(NpcState.Scripted);
            LookActor a = npc.gameObject.AddComponent<LookActor>();
            a.Npc = npc;
            a.Job = job;
            a.Spot = at;
            a.Yaw = yaw;
            a.Seat = seat;
            a.Who = who;
            a.Lines = lines;
            a.Tool = tool;
            a.Begin(npc.GetInstanceID() * 7919);
            if (lines != null && lines.Length > 0)
            {
                Interactable it = Interactable.Create("Talk to " + who, at + Vector3.up * 0.6f, 2.3f, "Press E to talk", a.Talk, npc.transform);
                it.Condition = () => a != null && a.Free && (Game.Inner == null || !Game.Inner.IsInner);
            }
            All.Add(a);
            return a;
        }

        /// <summary>Takes one person away.</summary>
        public static void Remove(LookActor a)
        {
            if (a == null) return;
            All.Remove(a);
            Object.Destroy(a.gameObject);
        }

        /// <summary>True while the use key (E, or Y on a pad) is held down.</summary>
        public static bool UseHeld
        {
            get { return !GInput.GameplayBlocked && (GInput.Held(Keys.Interact) || (Pad.Connected && Pad.Held(PadButton.North))); }
        }

        /// <summary>True when extra life may appear now: the look is on and the player is in the normal world.</summary>
        public static bool Allowed
        {
            get { return LookMats.On && Game.Player != null && Game.Layout != null && (Game.Inner == null || (!Game.Inner.IsInner && Game.Inner.Blend < 0.05f)); }
        }

        /// <summary>The height of the ground at a point, from above (false when there is nothing).</summary>
        public static bool Ground(Vector3 p, float from, out Vector3 at)
        {
            RaycastHit hit;
            at = p;
            if (!Physics.Raycast(new Vector3(p.x, from, p.z), Vector3.down, out hit, from + 12f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            at = hit.point;
            return true;
        }
    }
}
