using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // How the things of the open world get into the world: planned while the wilds are planned (so the open scatter makes room
    // and later planners can keep off), put into the list and given their rock when this system starts.
    public sealed partial class WorldObjects
    {
        // What the planner found while the world was built. It belongs to the world, not to a play.
        private static WorldObjectPlan _world;

        /// <summary>
        /// Called with the plan of the wilds between planning and building (PlaceSystem.MakeRoom). Whole is the plan everyone
        /// reads, made is the copy the builder gets, in which the hidden places already made room. Gives back that copy
        /// without the small open scatter under the things.
        /// </summary>
        internal static WildsPlan MakeRoom(CityLayout city, WildsPlan whole, WildsPlan made, List<WildsLayout.Reserved> reserved, PlacePlan places)
        {
            try
            {
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
                List<WildsLayout.Reserved> named = new List<WildsLayout.Reserved>(600);
                WorldObjectPlanner.QuestPoints(city, QuestFiles(), named);
                WorldAperture stair = WorldApertures.Find("underheart_stair");
                _world = WorldObjectPlanner.Plan(new WorldObjectAsk
                {
                    City = city, Wilds = whole, Reserved = reserved, Named = named, Places = places, Stair = stair != null ? stair.Rect : new RectF()
                });
                int carved;
                WildsPlan cleared = WorldObjectPlanner.Carve(made, _world, out carved);
                Log.Info(LogPrefix + _world.All.Count + " things for the crystals stand in the world, " + _world.Rocks.Count + " rocks with them, " + carved + " pieces of open scatter make room, planned in " + w.ElapsedMilliseconds + " ms.");
                for (int i = 0; i < _world.Notes.Count; i++) Log.Info(LogPrefix + _world.Notes[i] + ".");
                return cleared;
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Planning the things of the world", e);
                _world = null;
                return made;
            }
        }

        private static List<QuestFile> QuestFiles()
        {
            List<QuestFile> list = new List<QuestFile>(64);
            TextAsset[] files = Resources.LoadAll<TextAsset>("Quests");
            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    QuestFile f = JsonUtility.FromJson<QuestFile>(files[i].text);
                    if (f == null) continue;
                    QuestDefaults.Normalize(f);
                    list.Add(f);
                }
                catch (Exception) { /* The quest book names a broken file itself. */ }
            }
            return list;
        }

        /// <summary>
        /// For planners that look for free ground later: adds the ground of every thing of the open world and of the six hidden
        /// places to a list of kept places.
        /// </summary>
        public static void Reserve(List<WildsLayout.Reserved> into)
        {
            if (into == null) return;
            if (_world != null) into.AddRange(_world.Feet);
            WorldObjectPlanner.PlaceGround(PlaceSystem.PlannedPlaces, 4f, into);
        }

        /// <summary>Where the four rite stones of the Veyari stand. Empty when the lands could not be planned.</summary>
        public static IReadOnlyList<RiteStoneSpot> RiteStones { get { return _world != null ? (IReadOnlyList<RiteStoneSpot>)_world.Stones : new RiteStoneSpot[0]; } }

        /// <summary>The things go into the list, their rock stands up. Called once, from Init.</summary>
        private void Settle()
        {
            if (_world == null) return;
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
            AddWorld(_world);
            GameObject rock = new GameObject("World object rock");
            rock.transform.SetParent(transform, false);
            for (int i = 0; i < _world.Rocks.Count; i++)
            {
                try { WorldObjectRock.Raise(_world.Rocks[i], rock.transform); }
                catch (Exception e) { Log.Exception(LogPrefix + "Rock " + _world.Rocks[i].Kind, e); }
            }
            Physics.SyncTransforms();
            Log.Info(LogPrefix + _world.Rocks.Count + " rocks for lifts, bridges and rooms stand in " + w.ElapsedMilliseconds + " ms.");
        }
    }
}
