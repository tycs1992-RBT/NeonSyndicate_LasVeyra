using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The world events of the wilds, the open road, the Strip and the starter court, in the world the game really builds:
    /// each of them finds a place where it should happen, something can happen at every hour, and the protected starter
    /// court only ever gets calm events.
    /// </summary>
    public sealed class LookNewEventsTests
    {
        /// <summary>Where a new event may start: the director's own distances (WorldEvents.SpawnMin and SpawnMax).</summary>
        private const float Near = 80f, Far = 160f;

        private static readonly Vector3[] Court = { new Vector3(0f, 0f, -31f), new Vector3(-39f, 0f, 72f), new Vector3(60f, 0f, 0f), new Vector3(130f, 0f, 0f), new Vector3(200f, 0f, 0f) };

        private CityLayout _world;
        private WildsPlan _plan;
        private readonly List<EventTemplate> _all = new List<EventTemplate>();
        private readonly List<EventTemplate> _new = new List<EventTemplate>();

        [OneTimeSetUp]
        public void BuildWorld()
        {
            _world = LookWildsWorld.Build();
            _plan = LookWildsWorld.Plan(_world);
            List<string> errors = new List<string>();
            foreach (KeyValuePair<string, EventFile> f in LookWildsWorld.Load<EventFile>("Events", errors, new QuestJsonTrace()))
            {
                QuestDefaults.Normalize(f.Value);
                _all.AddRange(f.Value.Events);
                if (f.Key == "wilds_events.json" || f.Key == "road_events.json") _new.AddRange(f.Value.Events);
            }
            Assert.That(errors, Is.Empty, string.Join("\n", errors.ToArray()));
        }

        private int CountNew(District d)
        {
            int n = 0;
            foreach (EventTemplate t in _new) if (EventSelector.DistrictAllowed(t, d)) n++;
            return n;
        }

        [Test]
        public void TheThinRegionsGetNewEvents()
        {
            Assert.That(_new.Count, Is.GreaterThanOrEqualTo(16));
            Assert.That(CountNew(District.QuartzBadlands), Is.GreaterThanOrEqualTo(10), "wilds and open road");
            Assert.That(CountNew(District.Frostline), Is.GreaterThanOrEqualTo(2), "Rimewood");
            Assert.That(CountNew(District.MirageStrip), Is.GreaterThanOrEqualTo(3), "Mirage Strip");
            Assert.That(CountNew(District.LasVeyraCore), Is.GreaterThanOrEqualTo(3), "starter court");
        }

        /// <summary>The places where the event could start for a player standing at from (the director's own filter).</summary>
        private List<Vector3> Places(EventTemplate t, Vector3 from)
        {
            List<Vector3> list = new List<Vector3>();
            QuestPlaces.AnchorCandidates(_world, t.Anchor, from, Near, Far, list);
            list.RemoveAll(p => _world.IsInsideBuilding(p, 0.5f) || !EventSelector.DistrictAllowed(t, CityLayout.DistrictAt(p)));
            return list;
        }

        [Test]
        public void EveryNewEventFindsAPlaceAtEveryNamedWildPlace()
        {
            int spots = 0, open = 0;
            foreach (WildSite w in _plan.Sites)
            {
                District d = CityLayout.DistrictAt(w.Center);
                foreach (EventTemplate t in _new)
                {
                    if (!EventSelector.DistrictAllowed(t, d)) continue;
                    List<Vector3> places = Places(t, w.Center);
                    Assert.That(places, Is.Not.Empty, t.Id + " near " + w.Id);
                    foreach (Vector3 p in places)
                    {
                        spots++;
                        if (LookWildsWorld.Clear(_plan, p) > 0.6f && !_world.InsideRidge(p, 0.5f)) open++;
                    }
                }
            }
            Assert.That(spots, Is.GreaterThan(300), "enough places looked at to mean something");
            Assert.That(open / (float)spots, Is.GreaterThan(0.9f), "places clear of the wild rocks and ponds: " + open + " of " + spots);
        }

        [Test]
        public void TheStripEventsFindAPlaceAtEveryCasino()
        {
            int from = 0;
            foreach (Poi poi in _world.Pois)
            {
                if (poi.Type != PoiType.Casino) continue;
                from++;
                foreach (EventTemplate t in _new)
                    if (EventSelector.DistrictAllowed(t, District.MirageStrip)) Assert.That(Places(t, poi.Position), Is.Not.Empty, t.Id + " near " + poi.Name);
            }
            Assert.That(from, Is.GreaterThanOrEqualTo(8));
        }

        private static EventSituation At(District d, float hours, int story)
        {
            return new EventSituation { District = d, Hours = hours, Weather = Weather.Clear, Story = story, ThirdEye = story > 0, Now = 100000f };
        }

        [Test]
        public void SomethingNewCanHappenAtEveryHour()
        {
            List<EventTemplate> list = new List<EventTemplate>();
            foreach (District d in new[] { District.QuartzBadlands, District.Frostline, District.MirageStrip })
                for (int h = 0; h < 24; h++)
                {
                    EventSelector.Eligible(_new, At(d, h + 0.5f, 2), null, null, list);
                    Assert.That(list.Count, Is.GreaterThanOrEqualTo(2), d + " at " + h + ":30");
                }
        }

        [Test]
        public void TheStarterCourtGetsCalmEventsAtEveryHourAndNothingElse()
        {
            HashSet<string> blocked = new HashSet<string>();
            PeacefulEvents.BlockOthers(_all, blocked);
            List<EventTemplate> scratch = new List<EventTemplate>();
            HashSet<string> seen = new HashSet<string>();
            for (int h = 0; h < 24; h++)
                for (int seed = 1; seed <= 40; seed++)
                {
                    // Story 0: a brand new player who has not passed a mission yet.
                    EventTemplate t = EventSelector.Pick(_all, At(District.LasVeyraCore, h + 0.5f, 0), null, blocked, new GRand(seed * 97 + h), scratch);
                    Assert.That(t, Is.Not.Null, "court at " + h + ":30");
                    Assert.That(PeacefulEvents.Allows(t), Is.True, t.Id);
                    seen.Add(t.Id);
                }
            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(5), string.Join(", ", new List<string>(seen).ToArray()));
            foreach (Vector3 stand in Court)
                foreach (string id in new[] { "ev_court_lamps_out", "ev_court_lost_letters", "ev_court_chess", "ev_court_bread" })
                {
                    EventTemplate t = _new.Find(x => x.Id == id);
                    Assert.That(t, Is.Not.Null, id);
                    Assert.That(PeacefulEvents.Allows(t), Is.True, id);
                    Assert.That(Places(t, stand), Is.Not.Empty, id + " from " + stand.ToString("0"));
                }
        }

        [Test]
        public void ACalmEventNeverBringsAFight()
        {
            int calm = 0;
            foreach (EventTemplate t in _all)
            {
                if (!PeacefulEvents.Allows(t)) continue;
                calm++;
                Assert.That(t.Species + t.Species2 + t.FactionA + t.FactionB, Is.Empty, t.Id);
                Assert.That(t.Guards + t.Count + t.Count2, Is.EqualTo(0), t.Id);
            }
            Assert.That(calm, Is.InRange(4, _all.Count / 2));
            Assert.That(PeacefulEvents.Allows(null), Is.False);
            Assert.That(PeacefulEvents.Allows(new EventTemplate { Kind = "Rift" }), Is.False);
            Assert.That(PeacefulEvents.Allows(new EventTemplate { Kind = "Pickup", Guards = 1, FactionA = "ember_court" }), Is.False);
            Assert.That(PeacefulEvents.Allows(new EventTemplate { Kind = "Relight", Species = "hollow_shade" }), Is.False);
            Assert.That(PeacefulEvents.Allows(new EventTemplate { Kind = "Talk", ManualOnly = true }), Is.False);
        }
    }
}
