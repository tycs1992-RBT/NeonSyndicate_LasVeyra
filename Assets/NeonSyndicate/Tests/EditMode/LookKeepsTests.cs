using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The eight keeps of the Crystal War: they stand in the order they get harder, each one belongs to its syndicate's
    /// crystal family, in the default world each finds a free place while the first three stay where players have them, and
    /// each has its own sigil, pylon and shard whose meshes are sound and leave the weak point in sight. Engine-free, not
    /// run in Unity.
    /// </summary>
    public sealed class LookKeepsTests
    {
        private static readonly string[] Ids =
        {
            "keep_ember_court", "keep_static_saints", "keep_brass_union", "keep_glass_jury", "keep_quartz_kings", "keep_roof_oni", "keep_mirage_lotus", "keep_canal_choir"
        };

        private static List<Vector3> _places;

        private static List<Vector3> Places { get { return _places ?? (_places = LookKeepsWorld.Places(CrystalWarSiegeBookTests.ReadCatalog())); } }

        [Test]
        public void EightKeepsEachWithItsSyndicatePowerAndStrain()
        {
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            WarFamily[] families = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass, WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
            string[] powers = { "Ember Chain", "Static Lance", "Gravity Well", "Glass Sight", "Quartz Ward", "Roc Call", "Mirage Step", "Canal Mend" };
            Assert.That(c.keeps.Count, Is.EqualTo(8));
            for (int i = 0; i < 8; i++)
            {
                KeepDefinition k = c.keeps[i];
                Assert.That(k.id, Is.EqualTo(Ids[i]), "keep ids are saved: never rename or reorder one");
                Assert.That(k.faction, Is.EqualTo(KeepBalance.Order[i]));
                Assert.That(k.Family, Is.EqualTo(families[i]), k.title);
                Assert.That(k.power, Is.EqualTo(powers[i]), k.title);
                Assert.That(k.strain, Is.EqualTo(StrainRules.All[i]), k.title);
                Assert.That(StrainRules.FamilyOf(k.strain), Is.EqualTo(k.Family), k.title + ": the Strain belongs to the keep's family");
                Assert.That(k.captain.Length, Is.InRange(5, 40), k.title);
                Assert.That(k.taunt.Length, Is.InRange(15, 70), k.title + ": one line that can be read in five seconds");
                Assert.That(LookPower.CrewFamily(k.faction), Is.EqualTo(k.Family.ToString().ToLowerInvariant()), k.title + ": the crew carries its keep's crystal");
            }
            HashSet<string> once = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeepDefinition k in c.keeps)
                foreach (string name in new[] { k.title, k.captain, k.taunt, k.waveCreature }) Assert.That(once.Add(name), Is.True, name + " is used twice");
        }

        [Test]
        public void EveryKeepHasRealCreaturesAndMaterials()
        {
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            foreach (KeepDefinition k in c.keeps)
            {
                CreatureSpecies s = CreatureSpeciesDb.Get(k.waveCreature);
                Assert.That(s, Is.Not.Null, k.title + ": " + k.waveCreature);
                Assert.That(MaterialDb.Get(k.tributeMaterial), Is.Not.Null, k.title + ": " + k.tributeMaterial);
            }
        }

        [Test]
        public void TheKeepsGetHarderInOrderAndNeverBringMorePeople()
        {
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            Assert.That(KeepBalance.Problems(c), Is.Empty, string.Join("\n", KeepBalance.Problems(c).ToArray()));
            int most = 0;
            for (int i = 0; i < 3; i++) most = Mathf.Max(most, c.keeps[i].Crew);
            Assert.That(KeepBalance.MaxCrew, Is.EqualTo(most), "the first three keeps set the count of live enemies");
            for (int i = 1; i < 8; i++)
            {
                Assert.That(c.keeps[i].level, Is.GreaterThanOrEqualTo(c.keeps[i - 1].level), c.keeps[i].title);
                Assert.That(c.keeps[i].tributeMoney, Is.GreaterThan(c.keeps[i - 1].tributeMoney), c.keeps[i].title + " pays more than the keep before it");
            }
        }

        [Test]
        public void TheFirstThreeKeepsStayExactlyWhereTheyAre()
        {
            for (int i = 0; i < 3; i++) Assert.That(LookKeepsWorld.Near(Places[i], LookKeepsWorld.Logged[i], 0.5f), Is.True, Ids[i] + " moved to " + Places[i]);
        }

        [Test]
        public void EveryKeepFindsAPlaceOfItsOwn()
        {
            CityLayout L = LookKeepsWorld.City;
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            Assert.That(L.OpenGardenR2.Valid, Is.True, "the open garden belongs to this world");
            for (int i = 0; i < Places.Count; i++)
            {
                Vector3 p = Places[i];
                string who = c.keeps[i].title + " at " + p;
                Console.WriteLine(who + ", " + KeepPlacementWords.Side(p) + " of the city");
                Assert.That(KeepPlacementRules.InOutskirts(p.x, p.z), Is.True, who + " lies outside the Beltway");
                Assert.That(StrongholdPlacement.RegionAllowed(p), Is.True, who);
                List<Vector3> others = new List<Vector3>(Places);
                others.RemoveAt(i);
                foreach (Vector3 q in others) Assert.That(LookKeepsWorld.Near(p, q, KeepPlacement.KeepSpacing), Is.False, who + " is too close to the keep at " + q);
                Assert.That(LookKeepsWorld.Near(p, LookKeepsWorld.Hearthspire, KeepPlacement.KeepSpacing), Is.False, who + " is too close to Hearthspire");
                others.Add(LookKeepsWorld.Hearthspire);
                others.Add(LookKeepsWorld.Galehook);
                others.Add(LookKeepsWorld.Sunscar);
                Assert.That(LookKeepsWorld.LayoutRefusal(p, others), Is.Null, who + " stands on a road, a quest place, a building or a pickup");
                Assert.That(QuestPlaces.InBossArena(L, p, KeepPlacementRules.KeepHalf), Is.False, who + " stands in a boss arena");
                float reach = KeepPlacementRules.KeepHalf + 20f;
                bool garden = p.x > L.OpenGardenR2.X0 - reach && p.x < L.OpenGardenR2.X1 + reach && p.z > L.OpenGardenR2.Z0 - reach && p.z < L.OpenGardenR2.Z1 + reach;
                Assert.That(garden, Is.False, who + " touches the open garden");
            }
        }

        [Test]
        public void EveryKeepHasMoreThanOnePlotToFallBackOn()
        {
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            List<Vector3> before = new List<Vector3>();
            for (int i = 0; i < c.keeps.Count; i++)
            {
                if (i >= 3) Assert.That(LookKeepsWorld.FreePlots(c.keeps[i], before, 3).Count, Is.EqualTo(3), c.keeps[i].title + ": when a plot is refused on the ground there are two more");
                before.Add(Places[i]);
            }
        }

        // ================================================================== looks

        [Test]
        public void EveryKeepHasItsOwnLookAndTheFirstThreeKeepTheirs()
        {
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            Assert.That(KeepStyle.All.Length, Is.EqualTo(8));
            HashSet<KeepSigil> sigils = new HashSet<KeepSigil>();
            HashSet<PylonShape> pylons = new HashSet<PylonShape>();
            HashSet<ShardCut> cuts = new HashSet<ShardCut>();
            for (int i = 0; i < 8; i++)
            {
                KeepStyle s = KeepStyle.For(c.keeps[i].id, c.keeps[i].Family);
                Assert.That(s.KeepId, Is.EqualTo(c.keeps[i].id));
                Assert.That(sigils.Add(s.Sigil), Is.True, s.KeepId + " shares its sigil");
                if (i < 3)
                {
                    Assert.That(s.Pylon, Is.EqualTo(PylonShape.Obelisk), "the first keeps look as they did");
                    Assert.That(s.Cut, Is.EqualTo(ShardCut.Family));
                    continue;
                }
                Assert.That(pylons.Add(s.Pylon) && s.Pylon != PylonShape.Obelisk, Is.True, s.KeepId);
                Assert.That(cuts.Add(s.Cut) && s.Cut != ShardCut.Family, Is.True, s.KeepId);
                for (int k = 0; k < i; k++) Assert.That(Apart(s.Stone, KeepStyle.All[k].Stone) + Apart(s.Trim, KeepStyle.All[k].Trim), Is.GreaterThan(0.25f), s.KeepId + " looks like " + KeepStyle.All[k].KeepId);
            }
            Assert.That(KeepStyle.All[0].Stone, Is.EqualTo(new Color(0.36f, 0.29f, 0.26f)));
            Assert.That(KeepStyle.All[1].Trim, Is.EqualTo(new Color(0.74f, 0.78f, 0.86f)));
            Assert.That(KeepStyle.For("keep_from_a_mod", WarFamily.Void).KeepId, Is.EqualTo("keep_brass_union"), "an unknown keep takes its family's look");
        }

        private static float Apart(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b); }

        [Test]
        public void EveryShardCutStandsOnThePlinthUnderTheCore()
        {
            foreach (KeepStyle s in KeepStyle.All)
            {
                MeshBuilder m = new MeshBuilder(1);
                KeepGeometry.BuildHeartshard(m, s.Cut, WarFamily.Glass, 12345);
                Sound(m, s.Cut + " shard");
                float top = 0f;
                foreach (Vector3 v in m.Vertices)
                {
                    Assert.That(v.y, Is.GreaterThan(0.75f), s.Cut + " stands on the plinth");
                    Assert.That(new Vector2(v.x, v.z).magnitude, Is.LessThan(KeepGeometry.RingRadius - 1.6f), s.Cut + " leaves the shard ring free");
                    top = Mathf.Max(top, v.y);
                }
                Assert.That(top, Is.InRange(3.8f, KeepGeometry.CoreHeight - 0.75f * 1.4f + 0.05f), s.Cut + " reaches up to the floating core without touching it");
                Assert.That(Volume(m), Is.GreaterThan(0.8f), s.Cut + ": closed shards that face outward");
            }
        }

        [Test]
        public void EveryPylonIsAsTallAsTheFirstAndShowsItsWeakPoint()
        {
            foreach (KeepStyle s in KeepStyle.All)
            {
                MeshBuilder m = new MeshBuilder(3);
                KeepGeometry.BuildPylon(m, s.Pylon);
                Sound(m, s.Pylon + " pylon");
                float top = 0f;
                foreach (Vector3 v in m.Vertices)
                {
                    top = Mathf.Max(top, v.y);
                    Assert.That(Mathf.Abs(v.x), Is.LessThan(1.35f), s.Pylon + " stays on its base");
                    Assert.That(Mathf.Abs(v.z), Is.LessThan(1.35f), s.Pylon + " stays on its base");
                }
                Assert.That(top, Is.EqualTo(KeepGeometry.PylonHeight).Within(0.15f), s.Pylon + ": the beam starts at its tip");
                Assert.That(m.Triangles(0).Count, Is.GreaterThan(0), "a base stays when it breaks");
                Assert.That(m.Triangles(1).Count, Is.GreaterThan(0), "there is crystal");
                // Looking at it from outside, nothing may cover the glowing sphere (centre 2.7 high, 0.34 forward, radius 0.36).
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad, r = i == 8 ? 0f : 0.24f;
                    Vector3 from = new Vector3(Mathf.Cos(a) * r, KeepGeometry.WeakPointHeight + Mathf.Sin(a) * r, 6f);
                    Assert.That(FirstHit(m, from), Is.LessThan(0.34f + Mathf.Sqrt(0.36f * 0.36f - r * r)), s.Pylon + " covers its weak point");
                }
                bool touches = false;
                foreach (Vector3 v in new[] { new Vector3(0f, KeepGeometry.WeakPointHeight, 6f), new Vector3(0f, KeepGeometry.WeakPointHeight - 0.2f, 6f) }) touches |= FirstHit(m, v) > -0.1f;
                Assert.That(touches, Is.True, s.Pylon + ": the weak point sits on the crystal, not in the air");
            }
        }

        [Test]
        public void EverySigilIsAFlatSignSeenFromBothSides()
        {
            foreach (KeepSigil g in (KeepSigil[])Enum.GetValues(typeof(KeepSigil)))
            {
                MeshBuilder m = new MeshBuilder(1);
                KeepGeometry.BuildSigil(m, g);
                Sound(m, g + " sigil");
                float front = 0f, back = 0f;
                IReadOnlyList<int> t = m.Triangles(0);
                for (int i = 0; i < t.Count; i += 3)
                {
                    float area = Vector3.Cross(m.Vertices[t[i + 1]] - m.Vertices[t[i]], m.Vertices[t[i + 2]] - m.Vertices[t[i]]).z * 0.5f;
                    if (area > 0f) front += area; else back -= area;
                }
                Assert.That(front, Is.InRange(0.6f, 2.6f), g + " is neither a thread nor a slab");
                Assert.That(back, Is.EqualTo(front).Within(0.01f), g + " looks the same from the court");
                foreach (Vector3 v in m.Vertices) Assert.That(Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y)), Is.LessThan(1.06f), g + " fits its square");
            }
        }

        /// <summary>
        /// The existing budget test (it needs Unity) measures the first shapes only. This one adds up what each keep really
        /// draws; the pieces of the shared castle kit count with the 4352 triangles Unity measured for them.
        /// </summary>
        [Test]
        public void NoKeepIsMuchHeavierThanTheFirst()
        {
            const int kit = 4352;
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            MeshBuilder shell = new MeshBuilder(KeepGeometry.ShellMats), dome = new MeshBuilder(1), ring = new MeshBuilder(1);
            KeepGeometry.BuildShell(shell);
            KeepGeometry.BuildDome(dome);
            KeepGeometry.BuildRing(ring);
            int first = 0;
            for (int i = 0; i < c.keeps.Count; i++)
            {
                KeepDefinition k = c.keeps[i];
                KeepStyle s = KeepStyle.For(k.id, k.Family);
                MeshBuilder heart = new MeshBuilder(1), pylon = new MeshBuilder(3), sigil = new MeshBuilder(1);
                KeepGeometry.BuildHeartshard(heart, s.Cut, k.Family, 61724);
                KeepGeometry.BuildPylon(pylon, s.Pylon);
                KeepGeometry.BuildSigil(sigil, s.Sigil);
                int signs = KeepGeometry.Plan(k.pylons, 3).Banners.Count + 1;
                int total = kit + Count(shell) + Count(dome) + Count(ring) + Count(heart) + k.pylons * Count(pylon) + signs * Count(sigil);
                if (i == 0) first = total;
                Console.WriteLine(k.title + " draws " + total + " triangles (Heartshard " + Count(heart) + ", pylon " + Count(pylon) + " x " + k.pylons + ", sigil " + Count(sigil) + " x " + signs + ")");
                Assert.That(total, Is.LessThan(40000), k.title + ": a keep is one landmark, not a city block");
                Assert.That(total, Is.LessThan(first * 1.35f), k.title + " costs about what the first keep costs");
            }
        }

        private static int Count(MeshBuilder m)
        {
            int n = 0;
            for (int i = 0; i < m.SubmeshCount; i++) n += m.Triangles(i).Count / 3;
            return n;
        }

        [Test]
        public void TheMapWordsNameTheSide()
        {
            Assert.That(KeepPlacementWords.Side(new Vector3(0f, 0f, 1200f)), Is.EqualTo("north"));
            Assert.That(KeepPlacementWords.Side(new Vector3(1200f, 0f, 0f)), Is.EqualTo("east"));
            Assert.That(KeepPlacementWords.Side(new Vector3(-900f, 0f, -900f)), Is.EqualTo("south-west"));
            Assert.That(KeepPlacementWords.Side(new Vector3(-20f, 0f, 1200f)), Is.EqualTo("north"));
        }

        // ================================================================== helpers

        private static void Sound(MeshBuilder m, string what)
        {
            Assert.That(m.VertexCount, Is.InRange(12, 9000), what);
            foreach (Vector3 v in m.Vertices) Assert.That(float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z), Is.False, what + " is finite");
            foreach (Vector3 n in m.Normals) Assert.That(n.magnitude, Is.EqualTo(1f).Within(0.02f), what + " has unit normals");
        }

        private static float Volume(MeshBuilder m)
        {
            float v = 0f;
            IReadOnlyList<int> t = m.Triangles(0);
            for (int i = 0; i < t.Count; i += 3) v += Vector3.Dot(m.Vertices[t[i]], Vector3.Cross(m.Vertices[t[i + 1]], m.Vertices[t[i + 2]])) / 6f;
            return v;
        }

        /// <summary>How far forward (z) a look straight back from a point first meets the mesh; -99 when it passes.</summary>
        private static float FirstHit(MeshBuilder m, Vector3 from)
        {
            float best = -99f;
            for (int sub = 0; sub < 3; sub++)
            {
                IReadOnlyList<int> t = m.Triangles(sub);
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 a = m.Vertices[t[i]], b = m.Vertices[t[i + 1]], c = m.Vertices[t[i + 2]];
                    float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                    if (Mathf.Abs(area) < 1e-7f) continue;
                    float u = ((b.x - from.x) * (c.y - from.y) - (c.x - from.x) * (b.y - from.y)) / area;
                    float v = ((c.x - from.x) * (a.y - from.y) - (a.x - from.x) * (c.y - from.y)) / area;
                    if (u < 0f || v < 0f || u + v > 1f) continue;
                    best = Mathf.Max(best, u * a.z + v * b.z + (1f - u - v) * c.z);
                }
            }
            return best;
        }
    }
}
