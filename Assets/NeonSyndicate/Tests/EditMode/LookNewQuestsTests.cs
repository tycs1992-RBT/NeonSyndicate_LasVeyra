using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The quests and contracts of the thin regions (open road, wilds, Inner World, the Strip, Skyrail Orbit, Brass Projects)
    /// in the world the game really builds (Gothic Civic H5, revision 10): the files pass the strict reader and the
    /// validator, everybody stands on open ground, wild points lie at their named place, and no quest can dead-end.
    /// The place rules run over the older files as well.
    /// </summary>
    public sealed class LookNewQuestsTests
    {
        private static readonly string[] NewQuestFiles = { "open_road.json", "wilds_trails.json", "veil_echoes.json", "district_stories.json", "road_contracts.json" };
        private static readonly string[] RepeatableBosses = { "glacier_titan", "golem_foreman", "wraith_queen", "mirage_djinn" };

        private CityLayout _world;
        private WildsPlan _plan;
        private List<KeyValuePair<string, QuestFile>> _quests;
        private List<KeyValuePair<string, EventFile>> _events;
        private readonly List<string> _readErrors = new List<string>();
        private readonly QuestJsonTrace _trace = new QuestJsonTrace();

        [OneTimeSetUp]
        public void BuildWorld()
        {
            _world = LookWildsWorld.Build();
            _plan = LookWildsWorld.Plan(_world);
            _quests = LookWildsWorld.Load<QuestFile>("Quests", _readErrors, _trace);
            _events = LookWildsWorld.Load<EventFile>("Events", _readErrors, _trace);
        }

        private static bool IsNew(string file)
        {
            return Array.IndexOf(NewQuestFiles, file) >= 0;
        }

        private IEnumerable<KeyValuePair<string, QuestDef>> Quests(bool onlyNew)
        {
            foreach (KeyValuePair<string, QuestFile> f in _quests)
                if (!onlyNew || IsNew(f.Key))
                    foreach (QuestDef q in f.Value.Quests) yield return new KeyValuePair<string, QuestDef>(f.Key, q);
        }

        // ------------------------------------------------------------------ the data itself

        [Test]
        public void EveryFilePassesTheStrictReaderAndTheValidator()
        {
            Assert.That(_readErrors, Is.Empty, string.Join("\n", _readErrors.ToArray()));
            foreach (CityLayout layout in new[] { TestData.City, _world })
            {
                QuestReport rep = QuestValidator.ValidateAll(_quests, _events, QuestRefs.Build(layout), _trace);
                Assert.That(rep.Errors, Is.Empty, rep.Summary() + "\n" + rep.Details());
                Assert.That(rep.Warnings, Is.Empty, rep.Details());
            }
        }

        [Test]
        public void TheThinRegionsHaveTheirQuests()
        {
            Dictionary<string, int> count = new Dictionary<string, int>();
            int guns = 0, gear = 0, choices = 0, contracts = 0;
            foreach (KeyValuePair<string, QuestFile> f in _quests)
            {
                if (!IsNew(f.Key)) continue;
                count[f.Key] = f.Value.Quests.Count;
                contracts += f.Value.Contracts.Count;
                foreach (QuestDef q in f.Value.Quests)
                    foreach (QuestPhase ph in q.Phases)
                        foreach (QuestStep s in ph.Steps)
                        {
                            if (s.Type == "GiveGun") guns++;
                            if (s.Type == "Choice") choices++;
                            if (s.Type == "Give" && s.Gear != "") gear++;
                        }
            }
            Assert.That(count["open_road.json"], Is.GreaterThanOrEqualTo(6));
            Assert.That(count["wilds_trails.json"], Is.GreaterThanOrEqualTo(6));
            Assert.That(count["veil_echoes.json"], Is.GreaterThanOrEqualTo(5));
            Assert.That(count["district_stories.json"], Is.GreaterThanOrEqualTo(6));
            Assert.That(contracts, Is.GreaterThanOrEqualTo(8));
            Assert.That(guns, Is.GreaterThanOrEqualTo(4), "guns as rewards");
            Assert.That(gear, Is.GreaterThanOrEqualTo(2), "gear as rewards");
            Assert.That(choices, Is.GreaterThanOrEqualTo(4), "choices");
        }

        // ------------------------------------------------------------------ places

        /// <summary>One point a quest uses, in words for the failure message.</summary>
        private struct Spot
        {
            public string Where;
            public Vector3 Point;
            /// <summary>A person or a thing to use stands here (a drive-through point may lie on a road).</summary>
            public bool Stands;
            /// <summary>An exact point: nothing nudges it aside when something is in the way.</summary>
            public bool Exact;
            /// <summary>The game walks a blocked point toward this one (up to 18 m) when nothing beside it is free.</summary>
            public Vector3 Toward;
        }

        /// <summary>Steps that only pass by or call a creature (nobody has to stand and wait there).</summary>
        private static bool Drives(string type)
        {
            return type == "GoTo" || type == "Cinematic" || type == "Kill" || type == "Boss" || type == "Scan";
        }

        private static bool Token(string at)
        {
            return !string.IsNullOrEmpty(at) && (CampaignRules04E.IsPlaceToken(at) || at.StartsWith("Realm:"));
        }

        private List<Spot> Spots(QuestDef q)
        {
            List<Spot> list = new List<Spot>();
            Vector3 giver = Vector3.zero, last = Vector3.zero;
            bool hasLast = false;
            if (!string.IsNullOrEmpty(q.Giver) && !Token(q.Giver))
            {
                Assert.That(QuestPlaces.GiverPosition(_world, q.Giver, q.GiverOffsetX, q.GiverOffsetZ, out giver), Is.True, q.Id + " giver " + q.Giver);
                list.Add(new Spot { Where = q.Id + " giver at " + q.Giver, Point = giver, Toward = giver, Stands = true });
            }
            foreach (QuestPhase ph in q.Phases)
                for (int i = 0; i < ph.Steps.Count; i++)
                {
                    QuestStep s = ph.Steps[i];
                    string where = q.Id + ", " + ph.Id + " step " + (i + 1) + " " + s.Type;
                    bool uses = s.At != "" || s.Look != "" || s.Type == "Interact" || s.Type == "Kill" || s.Type == "Defend" || s.Type == "CloseRift" || s.Type == "Scan";
                    bool atGiver = s.At == "Giver";
                    if (atGiver) { last = giver; hasLast = true; }
                    // The giver's own spot is on the list already; a thing beside the giver is a new spot.
                    if (atGiver && (string.IsNullOrEmpty(q.Giver) || Token(q.Giver) || (s.OffsetX == 0f && s.OffsetZ == 0f))) uses = false;
                    if (uses && !Token(s.At) && s.At != "Player")
                    {
                        Vector3 p;
                        Assert.That(QuestPlaces.Resolve(_world, s.At, s.OffsetX, s.OffsetZ, giver, last, hasLast, Vector3.zero, 7, out p), Is.True, where + " at " + s.At);
                        last = p;
                        hasLast = true;
                        int n = s.Type == "Interact" || s.Type == "CloseRift" ? Mathf.Max(1, s.Count) : 1;
                        if (n == 1) list.Add(new Spot { Where = where, Point = p, Toward = giver, Stands = !Drives(s.Type), Exact = true });
                        else
                            for (int k = 0; k < n; k++)
                                list.Add(new Spot { Where = where + " (" + (k + 1) + " of " + n + ")", Point = QuestWorld.Around(p, s.Radius > 0f ? s.Radius : (s.Type == "Interact" ? 6f : 24f), k, n, s.Type == "Interact" ? 0.3f : 0.6f), Toward = p, Stands = true });
                        for (int k = 0; s.Type == "Defend" && k < s.Allies; k++)
                            list.Add(new Spot { Where = where + " ally " + (k + 1), Point = QuestWorld.Around(p, Mathf.Min(4f, (s.Radius > 0f ? s.Radius : 20f) * 0.3f), k, s.Allies, 0.2f), Toward = p, Stands = true });
                    }
                    if (s.To != "" && !Token(s.To))
                    {
                        Vector3 t;
                        Assert.That(QuestPlaces.Resolve(_world, s.To, s.ToOffsetX, s.ToOffsetZ, giver, last, hasLast, Vector3.zero, 7, out t), Is.True, where + " to " + s.To);
                        list.Add(new Spot { Where = where + " destination", Point = t, Toward = t, Stands = s.Type == "Escort" });
                    }
                }
            return list;
        }

        /// <summary>Why nobody could stand at the point (null when it is open ground).</summary>
        private string Trouble(Vector3 p, bool stands)
        {
            if (!MathUtil.IsFinite(p)) return "is not a point";
            float edge = CityLayout.MapHalf - 20f;
            if (Mathf.Abs(p.x) > edge || Mathf.Abs(p.z) > edge) return "is off the map";
            if (_world.IsInsideBuilding(p, 0.3f)) return "is inside a building";
            if (_world.InsideRidge(p, 1f)) return "is inside a mountain";
            if (Mathf.Abs(p.x) < CityLayout.CoreHalf && Mathf.Abs(p.z - CityLayout.CanalZ) < CityLayout.CanalHalfWidth && !_world.IsOnRoadOrIntersection(p)) return "is in the canal";
            if (stands && _world.IsOnRoadOrIntersection(p)) return "is on a road";
            return null;
        }

        /// <summary>Open ground, or (unless exact) open ground where the game itself moves a blocked point (QuestWorld.OpenGround).</summary>
        private string TroubleNear(Spot s, bool exact)
        {
            string trouble = Trouble(s.Point, s.Stands);
            if (trouble == null || exact) return trouble;
            for (int ring = 1; ring <= 3; ring++)
                for (int k = 0; k < 8; k++)
                    if (Trouble(QuestWorld.Around(s.Point, ring * 1.75f, k, 8, 0f), s.Stands) == null) return null;
            Vector3 way = MathUtil.Flat(s.Toward - s.Point);
            for (float d = 2f; d <= Mathf.Min(18f, way.magnitude); d += 2f)
                if (Trouble(s.Point + way.normalized * d, s.Stands) == null) return null;
            return trouble;
        }

        [Test]
        public void EverybodyInEveryQuestStandsOnOpenGround()
        {
            List<string> bad = new List<string>();
            int checkedSpots = 0;
            foreach (KeyValuePair<string, QuestDef> kv in Quests(false))
            {
                if (!QuestLogic.WorldMatches(kv.Value.Requires, (int)OneGameH8S.World)) continue;
                foreach (Spot s in Spots(kv.Value))
                {
                    checkedSpots++;
                    // The new files are held to the exact point; the older ones may lean on the game's own nudge.
                    string t = TroubleNear(s, IsNew(kv.Key) && s.Exact);
                    // The nudge knows buildings, not traffic: nobody new may be put on a road.
                    if (t == null && IsNew(kv.Key) && s.Stands && _world.IsOnRoadOrIntersection(s.Point)) t = "is on a road";
                    if (t != null) bad.Add(s.Where + " " + s.Point.ToString("0") + " " + t);
                }
            }
            Assert.That(bad, Is.Empty, string.Join("\n", bad.ToArray()));
            Assert.That(checkedSpots, Is.GreaterThan(150));
        }

        [Test]
        public void NobodyIsShutInACourtyard()
        {
            // A point in a courtyard closed on all sides would lock out a player who cannot fly yet.
            List<string> bad = new List<string>();
            foreach (KeyValuePair<string, QuestDef> kv in Quests(true))
                foreach (Spot s in Spots(kv.Value))
                {
                    bool city = Mathf.Abs(s.Point.x) < CityLayout.CoreHalf + 60f && Mathf.Abs(s.Point.z) < CityLayout.CoreHalf + 60f;
                    if (city && !LeadsOut(s.Point)) bad.Add(s.Where + " " + s.Point.ToString("0"));
                }
            Assert.That(bad, Is.Empty, string.Join("\n", bad.ToArray()));
        }

        /// <summary>Walks outward over open ground in 2 m steps: true once a street, or a point 90 m away, is reached on foot.</summary>
        private bool LeadsOut(Vector3 from)
        {
            Queue<Vector2Int> open = new Queue<Vector2Int>();
            HashSet<Vector2Int> seen = new HashSet<Vector2Int>();
            open.Enqueue(Vector2Int.zero);
            seen.Add(Vector2Int.zero);
            int[] step = { 1, 0, -1, 0, 0, 1, 0, -1 };
            while (open.Count > 0)
            {
                Vector2Int c = open.Dequeue();
                Vector3 p = from + new Vector3(c.x * 2f, 0f, c.y * 2f);
                if (_world.IsOnRoadOrIntersection(p) || Mathf.Abs(c.x) >= 45 || Mathf.Abs(c.y) >= 45) return true;
                for (int k = 0; k < 8; k += 2)
                {
                    Vector2Int n = new Vector2Int(c.x + step[k], c.y + step[k + 1]);
                    if (Mathf.Abs(n.x) > 45 || Mathf.Abs(n.y) > 45 || !seen.Add(n)) continue;
                    Vector3 q = from + new Vector3(n.x * 2f, 0f, n.y * 2f);
                    if (_world.IsInsideBuilding(q, 0.5f) || _world.InsideRidge(q, 0.5f)) continue;
                    open.Enqueue(n);
                }
            }
            return false;
        }

        [Test]
        public void WildPointsLieAtTheirNamedPlaceAndClearOfRocksAndWater()
        {
            List<string> bad = new List<string>();
            HashSet<string> visited = new HashSet<string>();
            foreach (KeyValuePair<string, QuestDef> kv in Quests(true))
                foreach (Spot s in Spots(kv.Value))
                {
                    if (!WildsLayout.InWilds(s.Point.x, s.Point.z)) continue;
                    if (WildsLayout.SurfaceAt(_plan, s.Point.x, s.Point.z) > 2.5f) bad.Add(s.Where + " " + s.Point.ToString("0") + " is on a hill");
                    float clear = LookWildsWorld.Clear(_plan, s.Point);
                    if (s.Stands && clear < 1.2f) bad.Add(s.Where + " " + s.Point.ToString("0") + " is " + clear.ToString("0.0") + " m from a rock, a wall or water");
                    foreach (Vector3 keep in LookWildsWorld.EnemyKeeps)
                        if (MathUtil.FlatDistance(keep, s.Point) < 100f) bad.Add(s.Where + " " + s.Point.ToString("0") + " is at an enemy keep");
                    foreach (WildSite w in _plan.Sites) if (MathUtil.FlatDistance(w.Center, s.Point) < w.Radius + 25f) visited.Add(w.Id);
                }
            Assert.That(bad, Is.Empty, string.Join("\n", bad.ToArray()));
            Assert.That(visited.Count, Is.GreaterThanOrEqualTo(10), "named wild places with a quest: " + string.Join(", ", new List<string>(visited).ToArray()));
        }

        [Test]
        public void EveryWildStepNamesThePlaceTheMapNames()
        {
            // A World step of the wilds file sits at the named place its objective speaks of.
            foreach (KeyValuePair<string, QuestDef> kv in Quests(true))
            {
                if (kv.Key != "wilds_trails.json") continue;
                foreach (QuestPhase ph in kv.Value.Phases)
                    foreach (QuestStep s in ph.Steps)
                    {
                        if (s.At != "World") continue;
                        Vector3 p = new Vector3(s.OffsetX, 0f, s.OffsetZ);
                        float best = float.MaxValue;
                        foreach (WildSite w in _plan.Sites) best = Mathf.Min(best, MathUtil.FlatDistance(w.Center, p) - w.Radius);
                        Assert.That(best, Is.LessThan(45f), kv.Value.Id + ", " + ph.Id + " " + s.Type + " " + p.ToString("0") + " is far from every named wild place");
                    }
            }
        }

        // ------------------------------------------------------------------ nothing dead-ends

        [Test]
        public void NoNewQuestCanStrandThePlayer()
        {
            Dictionary<string, QuestDef> byId = new Dictionary<string, QuestDef>();
            foreach (KeyValuePair<string, QuestDef> kv in Quests(false)) byId[kv.Value.Id] = kv.Value;
            foreach (KeyValuePair<string, QuestDef> kv in Quests(true))
            {
                QuestDef q = kv.Value;
                Assert.That(q.Giver, Is.Not.Empty, q.Id + ": its own giver");
                Assert.That(q.Presenter, Is.Not.Empty, q.Id + ": a name for the giver");
                Assert.That(q.Summary, Is.Not.Empty, q.Id);
                Assert.That(q.Done, Is.Not.Empty, q.Id);
                Assert.That(FirstOfChain(q, byId).Requires.Story, Is.GreaterThanOrEqualTo(1), q.Id + ": opens after the prologue");
                bool eye = false, inside = false;
                foreach (QuestPhase ph in q.Phases)
                    for (int i = 0; i < ph.Steps.Count; i++)
                    {
                        QuestStep s = ph.Steps[i];
                        string w = q.Id + ", " + ph.Id + " step " + (i + 1) + " " + s.Type;
                        if (s.Type == "Scan" || s.Type == "Shift" || s.Veil == "Inner") eye = true;
                        if (s.Type == "Shift") inside = s.Inner;
                        if (s.Type == "Boss") Assert.That(RepeatableBosses, Does.Contain(s.Species), w + ": a boss that can be fought again");
                        if (s.Veil == "Inner") Assert.That(s.HoldVeil, Is.True, w + ": the Veil is held open, or an empty crystal bar throws the player out");
                        if (s.Type == "Escort")
                        {
                            Assert.That(s.Health, Is.GreaterThanOrEqualTo(300f), w + ": sturdy enough to protect");
                            Assert.That(s.Look, Is.Not.Empty, w);
                        }
                        if (s.Type == "GoTo") Assert.That(s.Radius, Is.GreaterThanOrEqualTo(8f), w + ": easy to reach at speed");
                        if (s.Type == "GoTo" || s.Type == "Interact" || s.Type == "Defend" || s.Type == "Survive" || s.Type == "Kill" || s.Type == "Hunt" || s.Type == "Escort")
                            Assert.That(s.Objective, Is.Not.Empty, w + ": says what to do and where");
                        if (s.At == "" && (s.Type == "GoTo" || s.Type == "Interact" || s.Type == "Defend" || s.Type == "Escort" || s.Type == "Hunt" || s.Type == "Collect" || s.Type == "CloseRift"))
                            Assert.Fail(w + ": names its place");
                    }
                Assert.That(inside, Is.False, q.Id + ": ends outside the Inner World");
                if (eye) Assert.That(HasThirdEye(q, byId), Is.True, q.Id + ": needs the Third Eye, so it must ask for it");
            }
        }

        private static QuestDef FirstOfChain(QuestDef q, Dictionary<string, QuestDef> byId)
        {
            for (int guard = 0; guard < 40 && q.Requires.Quests.Count > 0; guard++) q = byId[q.Requires.Quests[0]];
            return q;
        }

        private static bool HasThirdEye(QuestDef q, Dictionary<string, QuestDef> byId)
        {
            for (int guard = 0; guard < 40; guard++)
            {
                if (q.Requires.ThirdEye) return true;
                if (q.Requires.Quests.Count == 0) return false;
                q = byId[q.Requires.Quests[0]];
            }
            return false;
        }

        [Test]
        public void TimedRunsLeaveRoomForASlowCarAndEscortsAreShortWalks()
        {
            foreach (KeyValuePair<string, QuestDef> kv in Quests(true))
            {
                QuestDef q = kv.Value;
                foreach (QuestFailCondition f in q.FailIf)
                {
                    if (f.Type != "TimeLimit") continue;
                    Assert.That(f.Phases, Is.Not.Empty, q.Id + ": only the run itself is timed");
                    float metres = 0f;
                    Vector3 giver, last;
                    QuestPlaces.GiverPosition(_world, q.Giver, q.GiverOffsetX, q.GiverOffsetZ, out giver);
                    last = giver;
                    foreach (QuestPhase ph in q.Phases)
                        foreach (QuestStep s in ph.Steps)
                        {
                            if (s.At == "") continue;
                            Vector3 p;
                            if (!QuestPlaces.Resolve(_world, s.At, s.OffsetX, s.OffsetZ, giver, last, true, giver, 7, out p)) continue;
                            // Streets bend: a third more than the straight line.
                            if (f.Phases.Contains(ph.Id)) metres += MathUtil.FlatDistance(last, p) * 1.33f;
                            last = p;
                        }
                    Assert.That(metres, Is.GreaterThan(300f), q.Id + ": a real run");
                    Assert.That(metres / f.Seconds, Is.LessThan(20f), q.Id + ": " + metres.ToString("0") + " m in " + f.Seconds + " s asks for more than a slow car");
                }
                foreach (QuestPhase ph in q.Phases)
                    foreach (QuestStep s in ph.Steps)
                    {
                        if (s.Type != "Escort") continue;
                        Vector3 a, b, giver;
                        QuestPlaces.GiverPosition(_world, q.Giver, q.GiverOffsetX, q.GiverOffsetZ, out giver);
                        QuestPlaces.Resolve(_world, s.At, s.OffsetX, s.OffsetZ, giver, giver, true, giver, 7, out a);
                        QuestPlaces.Resolve(_world, s.To, s.ToOffsetX, s.ToOffsetZ, giver, a, true, giver, 7, out b);
                        Assert.That(MathUtil.FlatDistance(a, b), Is.InRange(60f, 420f), q.Id + ", " + ph.Id + ": escort length");
                    }
            }
        }

        [Test]
        public void NewContractsStayOutOfBossArenasInTheRealWorld()
        {
            int jobs = 0;
            QuestRefs refs = QuestRefs.Build(_world);
            QuestFile givers = new QuestFile();
            foreach (KeyValuePair<string, QuestFile> f in _quests) givers.Givers.AddRange(f.Value.Givers);
            foreach (KeyValuePair<string, QuestFile> f in _quests)
            {
                if (!IsNew(f.Key)) continue;
                foreach (ContractDef c in f.Value.Contracts)
                {
                    Vector3 board;
                    Assert.That(QuestPlaces.GiverPosition(_world, FactionDb.Get(c.Guild).Contact, 0f, 0f, out board), Is.True, c.Guild);
                    for (int serial = 1; serial <= 30; serial++)
                    {
                        ContractOffer o = QuestLogic.MakeContract(c, _world, board, "Giver", serial, serial % 5);
                        Assert.That(o, Is.Not.Null, c.Id + " #" + serial);
                        // The finished job is a quest of its own with its own limits (a long place name makes a long title).
                        QuestFile one = new QuestFile();
                        o.Quest.Order = 1;
                        one.Quests.Add(o.Quest);
                        QuestReport rep = new QuestReport();
                        QuestValidator.ValidateQuests(new List<KeyValuePair<string, QuestFile>> { new KeyValuePair<string, QuestFile>("givers", givers), new KeyValuePair<string, QuestFile>("job", one) }, refs, rep, null);
                        Assert.That(rep.Errors, Is.Empty, c.Id + " #" + serial + ":\n" + rep.Details());
                        Assert.That(QuestPlaces.InBossArena(_world, o.Point, 10f), Is.False, c.Id + " #" + serial + " at " + o.Point.ToString("0"));
                        string t = Trouble(o.Point, c.Kind == "Courier" || c.Kind == "Escort");
                        Assert.That(t, Is.Null, c.Id + " #" + serial + " at " + o.Place + " " + o.Point.ToString("0") + " " + t);
                        if (WildsLayout.InWilds(o.Point.x, o.Point.z))
                            Assert.That(WildsLayout.SurfaceAt(_plan, o.Point.x, o.Point.z), Is.LessThan(12f), c.Id + " #" + serial + " at " + o.Point.ToString("0") + ": no steep height to climb");
                        // The client walks the whole way from the guild's own board.
                        if (c.Kind == "Escort") Assert.That(MathUtil.FlatDistance(board, o.Point), Is.InRange(60f, 440f), c.Id + " to " + o.Place);
                        if (c.Seconds > 0f) Assert.That(MathUtil.FlatDistance(board, o.Point) * 1.33f / c.Seconds, Is.LessThan(20f), c.Id + " to " + o.Place);
                        jobs++;
                    }
                }
            }
            Assert.That(jobs, Is.GreaterThanOrEqualTo(240));
        }
    }

    /// <summary>The real world of the running game for tests: the layout, the wilds plan and the quest data (old and new files).</summary>
    internal static class LookWildsWorld
    {
        /// <summary>The Crystal War keeps held by the enemy: no quest sends people to stand there.</summary>
        public static readonly Vector3[] EnemyKeeps = { new Vector3(-908f, 0f, -1108f), new Vector3(-1072f, 0f, 480f), new Vector3(1116f, 0f, -452f) };

        /// <summary>The city the game builds for every new and old save: seed 61724, revision 10.</summary>
        public static CityLayout Build()
        {
            CityLayout L = new CityLayout(TestData.DefaultSeed);
            L.Generate();
            L.ApplyProfile04O(CityRevision04O.GothicCivicH5, InhabitedCityBindings04C.Select(L, InhabitedCityBindings04CTests.ReadCatalog()));
            return L;
        }

        /// <summary>
        /// The wilds as the game plans them. The reserved spots are the ones WildsSystem collects at boot in this world (forts,
        /// courts, territories, chests); with them the plan has the 16741 pieces the game's own log reports.
        /// </summary>
        public static WildsPlan Plan(CityLayout L)
        {
            List<WildsLayout.Reserved> r = new List<WildsLayout.Reserved>();
            float[] forts = { 1120f, -740f, -1148f, -774f, 1190f, 450f };
            float[] courts = { 1120f, -818f, 1175.2f, -684.8f, 1206.3f, -826.3f, -1148f, -618f, 1190f, 606f };
            float[] lands = { 1240f, 980f, 1456f, 584f, 1160f, 1280f, -1240f, -150f, -1400f, 180f, -1180f, -450f, 180f, -1260f, 520f, -1400f, -180f, -1400f, -1400f, -100f, -1380f, 420f, 460f, -1210f, 1360f, 1200f };
            Add(r, forts, 120f);
            Add(r, courts, 90f);
            Add(r, lands, 85f);
            foreach (LootChestSite s in LootWorldLayout.Chests(L, TestData.DefaultSeed)) r.Add(new WildsLayout.Reserved(s.Pos, 7f));
            return WildsLayout.Plan(L, r);
        }

        private static void Add(List<WildsLayout.Reserved> r, float[] xz, float radius)
        {
            for (int i = 0; i < xz.Length; i += 2) r.Add(new WildsLayout.Reserved(new Vector3(xz[i], 0f, xz[i + 1]), radius));
        }

        /// <summary>Metres from the point to the nearest wild piece that blocks the way or is water (negative: inside it).</summary>
        public static float Clear(WildsPlan plan, Vector3 q)
        {
            float best = 99f;
            foreach (WildPiece p in plan.Pieces)
            {
                if (p.Kind == WildPieceKind.Swell || p.Kind == WildPieceKind.Dune) continue;
                if (!p.Solid && p.Kind != WildPieceKind.Pond) continue;
                float d = MathUtil.FlatDistance(p.Position, q) - Mathf.Max(p.Size.x, p.Size.z) * 0.5f;
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>
        /// Every data file of a Resources folder: the shipped ones, and the ones next to this source file (the same folder in
        /// the project; the new files while they are still being prepared elsewhere). Sorted by name, each name once.
        /// </summary>
        public static List<KeyValuePair<string, T>> Load<T>(string folder, List<string> errors, QuestJsonTrace trace, [CallerFilePath] string here = "") where T : class, new()
        {
            SortedDictionary<string, string> paths = new SortedDictionary<string, string>(StringComparer.Ordinal);
            string beside = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here) ?? "", "..", "..", "Resources"));
            foreach (string root in new[] { QuestTestData.ResourcesDir, beside })
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(Path.Combine(root, folder))) continue;
                foreach (string path in Directory.GetFiles(Path.Combine(root, folder), "*.json")) paths[Path.GetFileName(path)] = path;
            }
            List<KeyValuePair<string, T>> list = new List<KeyValuePair<string, T>>();
            foreach (KeyValuePair<string, string> kv in paths) list.Add(new KeyValuePair<string, T>(kv.Key, QuestJson.Read<T>(File.ReadAllText(kv.Value), kv.Key, errors, trace)));
            return list;
        }
    }
}
