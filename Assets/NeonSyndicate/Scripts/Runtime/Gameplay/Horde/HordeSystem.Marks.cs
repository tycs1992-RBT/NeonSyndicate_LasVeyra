using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    // The two or three marks on the map: finding good ground for them, the pillar, the tear and the prompt when he comes near,
    // and the new one that opens some time after a win. HordeSites asks the plans, this part asks the real ground.
    public sealed partial class HordeSystem
    {
        /// <summary>One breach that waits on the map.</summary>
        private sealed class Mark
        {
            public HordeMarkSave Save;
            public Vector3 At;
            public string Label, Prompting;
            public GameObject Pillar, Tear;
            public Blip Blip;
            public Interactable Prompt;
            /// <summary>After a breach that folded the tear stays shut until this time.</summary>
            public float ClosedUntil;
            public WarFamily Family { get { return (WarFamily)Save.Family; } }
        }

        private struct Place
        {
            public float X, Z;
            public int Region;
        }

        /// <summary>The search for one new mark: places the plans allow, looked at on the real ground one each frame.</summary>
        private sealed class Search
        {
            public readonly List<Place> Places = new List<Place>(64);
            public readonly List<int> Offered = new List<int>(HordeRules.Regions);
            public int Region = -1, Looked, Turn;
        }

        private const float TearFrom = 80f, TearUntil = 110f, PromptFrom = 40f, HumMetres = 60f, PromptRadius = 6f, SearchAgain = 15f, ReadyAfter = 5f;
        private const string Uneven = "uneven ground", NoGround = "no ground", Covered = "something above", Walls = "walls around", Under = "under the ground", Quiet = "held by an encounter", NearPlace = "too near a door, a keep, a chest or a mark on the map", NearMark = "too near the next breach", SameRegion = "the region has one already";

        private readonly List<Mark> _marks = new List<Mark>(HordeRules.MostMarks + 1);
        private readonly Dictionary<string, int> _refused = new Dictionary<string, int>();
        private readonly List<Vector3> _keep = new List<Vector3>(256);
        private readonly float[] _heights = new float[9];
        private HordeSites _sites;
        private List<Vector3> _chests;
        private Search _search;
        private bool _noSites, _humTurn;
        private float _nextMarkIn, _readyFor;

        private static int Today { get { return Mathf.FloorToInt(CrystalWarSystem.NowHours / 24f); } }

        /// <summary>The best tier he has closed so far, 0 before the first.</summary>
        private static int BestTier
        {
            get
            {
                int[] won = Book.WinsByTier;
                for (int i = won.Length - 1; i >= 0; i--) if (won[i] > 0) return i + 1;
                return 0;
            }
        }

        // ================================================================== twice a second

        private void TickMarks(float dt, bool poll)
        {
            if (_nextMarkIn > 0f) _nextMarkIn -= dt;
            if (_search != null) StepSearch();
            if (!poll) return;
            if (Game.Layout == null || !PastPrologue)
            {
                if (_marks.Count > 0) ClearMarks();
                _readyFor = 0f;
                return;
            }
            _readyFor += PollEvery;
            MatchBook();
            Vector3 me = Game.PlayerPosition;
            bool seen = !InVeil;
            int today = Today;
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                Mark m = _marks[i];
                if (_run != null && _run.Mark == m) continue;
                if (m.Save.Day > today) m.Save.Day = today;
                float far = MathUtil.FlatDistance(me, m.At);
                if (today >= m.Save.Day + HordeRules.MarkDays && far > 2f * HordeRules.LeaveAt)
                {
                    Log.Info(LogPrefix + m.Label + " closes by itself after " + HordeRules.MarkDays + " days.");
                    CloseMark(m, false);
                    continue;
                }
                ShowMark(m, seen, far);
            }
            _humTurn = !_humTurn;
            if (_humTurn && _run == null && seen) Hum(me);
            if (_run == null && seen) Tell();
            if (_search == null && _run == null && seen && _readyFor >= ReadyAfter && _nextMarkIn <= 0f && _marks.Count < HordeRules.MostMarks) BeginSearch();
        }

        /// <summary>The marks in the world are those of the save: a load or a new game changes the list, and this follows it.</summary>
        private void MatchBook()
        {
            List<HordeMarkSave> saved = Book.Marks;
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                if (saved.Contains(_marks[i].Save)) continue;
                Unmake(_marks[i]);
                _marks.RemoveAt(i);
            }
            for (int i = 0; i < saved.Count; i++)
            {
                bool there = false;
                for (int k = 0; k < _marks.Count; k++) if (ReferenceEquals(_marks[k].Save, saved[i])) there = true;
                if (!there) Make(saved[i]);
            }
        }

        private void Make(HordeMarkSave s)
        {
            Mark m = new Mark { Save = s, At = new Vector3(s.X, s.Y, s.Z), Label = "Breach, tier " + s.Tier };
            m.Prompting = "Open the breach: " + HordeRules.Tier(s.Tier).Name + ", tier " + s.Tier + ", " + RingRules.FamilyNames[s.Family];
            m.Blip = Blip.Add(BlipKind.Activity, null, m.At, CrystalUi.Family(m.Family), "", m.Label, true);
            m.Blip.Sign = BreachLook.SignTexture;
            _marks.Add(m);
        }

        /// <summary>The pillar stands while he is on this side of the Veil; the tear itself only when he is near.</summary>
        private void ShowMark(Mark m, bool seen, float far)
        {
            m.Blip.Visible = seen;
            if (seen && m.Pillar == null)
            {
                m.Pillar = BreachLook.Pillar(m.At, m.Family, m.Save.Tier);
                if (m.Pillar != null) m.Pillar.transform.SetParent(_root, true);
            }
            if (m.Pillar != null && m.Pillar.activeSelf != seen) m.Pillar.SetActive(seen);
            bool near = seen && Time.time >= m.ClosedUntil && far < (m.Tear != null ? TearUntil : TearFrom);
            if (near && m.Tear == null)
            {
                // The place was chosen from far away: the ground there is looked at once more before the tear hangs over it.
                Vector3 at;
                string why = Ground(m.Save.X, m.Save.Z, out at);
                if (why != null)
                {
                    Log.Info(LogPrefix + m.Label + " closes: " + why + " at " + m.At.ToString("0") + ".");
                    CloseMark(m, false);
                    return;
                }
                m.At = at;
                m.Save.Y = at.y;
                m.Blip.Position = at;
                m.Tear = BreachLook.Tear(at, m.Family, m.Save.Tier);
                if (m.Tear != null) m.Tear.transform.SetParent(_root, true);
            }
            else if (!near && m.Tear != null)
            {
                Destroy(m.Tear);
                m.Tear = null;
            }
            bool ask = seen && far < PromptFrom;
            if (ask && m.Prompt == null)
            {
                m.Prompt = Interactable.Create("Breach / open", m.At + Vector3.up * 0.4f, PromptRadius, "Open the breach", delegate { OpenMark(m); }, _root);
                m.Prompt.HeightTolerance = 4f;
                m.Prompt.Priority = 2;
                m.Prompt.DynamicPrompt = delegate { return m.Prompting; };
                m.Prompt.Condition = delegate { return _run == null && m.Tear != null && Time.time >= m.ClosedUntil && Problem() == null; };
                m.Prompt.Blocked = delegate
                {
                    if (_run != null) return "";
                    float wait = m.ClosedUntil - Time.time;
                    return wait > 0f ? "The breach opens again in " + Mathf.CeilToInt(wait) + " s." : Problem() ?? "";
                };
            }
            else if (!ask && m.Prompt != null)
            {
                Destroy(m.Prompt.gameObject);
                m.Prompt = null;
            }
        }

        /// <summary>Under sixty metres the ground hums and the pad shakes softly, stronger the nearer he comes.</summary>
        private void Hum(Vector3 me)
        {
            for (int i = 0; i < _marks.Count; i++)
            {
                Mark m = _marks[i];
                if (m.Tear == null) continue;
                float d = MathUtil.FlatDistance(me, m.At);
                if (d > HumMetres || d < 4f) continue;
                float k = 1f - d / HumMetres;
                if (Game.Audio != null) Game.Audio.PlayAt(SfxId.Heartbeat, m.At + Vector3.up * 2f, 0.25f + 0.45f * k, 0.5f, 90f);
                if (Game.Player != null && !Game.Player.InVehicle) Pad.Rumble(0.06f + 0.14f * k, 0f, 0.32f);
                return;
            }
        }

        // ================================================================== opening and closing

        /// <summary>The use prompt under the tear.</summary>
        private void OpenMark(Mark m)
        {
            if (_run != null || m == null || m.Tear == null) return;
            string why = Problem();
            if (why != null)
            {
                Note(why, 4f);
                return;
            }
            HordeTier t = HordeRules.Tier(m.Save.Tier);
            Run r = new Run { Kind = HordeKind.Breach, At = m.At, Centre = m.At, Reach = HordeRules.LeaveAt, Tier = m.Save.Tier, Waves = t.Waves, Family = m.Family, Boss = true, Mark = m, Tear = m.Tear };
            if (Begin(r) && Game.Gps != null && Game.Gps.LeadKey == LeadKey) Game.Gps.ClearLead();
        }

        private void CloseMark(Mark m, bool won)
        {
            if (Game.Gps != null && Game.Gps.LeadKey == LeadKey && MathUtil.FlatSqrDistance(Game.Gps.Lead, m.At) < 9f) Game.Gps.ClearLead();
            Book.Marks.Remove(m.Save);
            _marks.Remove(m);
            Unmake(m);
            _nextMarkIn = won ? HordeRules.NextMarkAfter : Mathf.Min(_nextMarkIn, 2f);
        }

        private static void Unmake(Mark m)
        {
            if (m.Pillar != null) Destroy(m.Pillar);
            if (m.Tear != null) Destroy(m.Tear);
            if (m.Prompt != null) Destroy(m.Prompt.gameObject);
            Blip.Remove(m.Blip);
            m.Pillar = m.Tear = null;
            m.Prompt = null;
            m.Blip = null;
        }

        /// <summary>Takes the marks out of the world. The save keeps its list.</summary>
        private void ClearMarks()
        {
            for (int i = 0; i < _marks.Count; i++) Unmake(_marks[i]);
            _marks.Clear();
            _search = null;
            _nextMarkIn = 0f;
            _readyFor = 0f;
        }

        // ================================================================== finding a place

        /// <summary>Reads the plans of the city and the wilds, once: on the title screen, where a few milliseconds are not felt.</summary>
        private void ReadPlans()
        {
            if (_sites != null || _noSites || Game.Layout == null) return;
            try { _sites = new HordeSites(Game.Layout, Game.Wilds != null ? Game.Wilds.Plan : null); }
            catch (Exception e)
            {
                _noSites = true;
                Log.Exception(LogPrefix + "Reading the plans of the map", e);
            }
        }

        private void BeginSearch()
        {
            _nextMarkIn = SearchAgain;
            ReadPlans();
            if (_sites == null) return;
            _refused.Clear();
            KeepClearOf();
            Search s = new Search { Turn = Book.MarkSerial };
            Vector3 me = Game.PlayerPosition;
            int seed = unchecked(Book.MarkSerial * 7919 + Environment.TickCount / 250);
            int[] count = new int[HordeRules.Regions];
            for (int n = 0; n < HordeSites.Tries; n++)
            {
                float x, z;
                HordeSites.Candidate(me.x, me.z, HordeRules.MarkNear, HordeRules.MarkFar, seed, n, out x, out z);
                string why = _sites.Problem(x, z);
                int region = why == null ? (int)HordeRules.RegionAt(x, z) : 0;
                if (why == null) why = BesideOthers(x, z, region);
                if (why != null)
                {
                    Refuse(why);
                    continue;
                }
                if (count[region] >= HordeSites.Kept) continue;
                count[region]++;
                s.Places.Add(new Place { X = x, Z = z, Region = region });
            }
            _search = s;
        }

        private string BesideOthers(float x, float z, int region)
        {
            Vector3 at = new Vector3(x, 0f, z);
            for (int i = 0; i < _marks.Count; i++)
            {
                if (_marks[i].Save.Region == region) return SameRegion;
                if (MathUtil.FlatSqrDistance(_marks[i].At, at) < HordeRules.MarkApart * HordeRules.MarkApart) return NearMark;
            }
            return null;
        }

        private void Refuse(string why)
        {
            int n;
            _refused.TryGetValue(why, out n);
            _refused[why] = n + 1;
        }

        /// <summary>One place of the region that waited longest is looked at on the real ground.</summary>
        private void StepSearch()
        {
            Search s = _search;
            if (_run != null || InVeil)
            {
                _search = null;
                return;
            }
            if (s.Region < 0)
            {
                s.Offered.Clear();
                for (int k = 0; k < HordeRules.Regions; k++)
                {
                    int region = (k + s.Turn * 5) % HordeRules.Regions;
                    for (int i = 0; i < s.Places.Count; i++)
                        if (s.Places[i].Region == region)
                        {
                            s.Offered.Add(region);
                            break;
                        }
                }
                s.Region = HordeRules.NextRegion(s.Offered, Book.LastIn);
                if (s.Region < 0)
                {
                    Log.Info(LogPrefix + "No place for another breach near here: " + Refusals() + ".");
                    _search = null;
                    return;
                }
            }
            int found = -1;
            for (int i = s.Places.Count - 1; i >= 0 && found < 0; i--) if (s.Places[i].Region == s.Region) found = i;
            if (found < 0)
            {
                s.Region = -1;
                return;
            }
            Place p = s.Places[found];
            s.Places.RemoveAt(found);
            s.Looked++;
            Vector3 at;
            string why = Ground(p.X, p.Z, out at) ?? Around(at);
            if (why != null)
            {
                Refuse(why);
                return;
            }
            _search = null;
            OpenNew(at, p.Region, s.Looked);
        }

        /// <summary>Why the real ground of a place is no good, or null: flat enough, open to the sky, no walls through the circle.</summary>
        private string Ground(float x, float z, out Vector3 at)
        {
            at = new Vector3(x, 0f, z);
            float radius = HordeSites.RadiusAt(x, z) * 0.9f;
            float land = LookRoadPlan.GroundAt(Game.Layout, Game.Wilds != null ? Game.Wilds.Plan : null, at), y;
            at.y = land;
            for (int i = 0; i < _heights.Length; i++)
            {
                Vector3 p = at;
                if (i > 0) p += MathUtil.DirFromYaw(i * 45f) * radius;
                if (!CreatureDirector.GroundAt(p, 25f, out y)) return NoGround;
                _heights[i] = y;
            }
            if (Mathf.Abs(_heights[0] - land) > 6f) return Covered;
            if (!HordeRules.Flat(_heights)) return Uneven;
            at.y = _heights[0];
            if (CreatureDirector.IsUndergroundPoint(at)) return Under;
            if (Physics.Raycast(at + Vector3.up, Vector3.up, 60f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return Covered;
            int blocked = 0;
            for (int i = 1; i < _heights.Length; i++)
            {
                Vector3 rim = at + MathUtil.DirFromYaw(i * 45f) * radius;
                rim.y = _heights[i];
                if (Physics.Linecast(at + Vector3.up * 1.3f, rim + Vector3.up * 1.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) blocked++;
            }
            if (blocked > 2) return Walls;
            // Nothing taller than a man near the tear, in the streets too: a tree there would stand between him and the fight.
            return Physics.CheckBox(at + Vector3.up * 3.4f, new Vector3(HordeSites.InnerClear * 0.8f, 1.2f, HordeSites.InnerClear * 0.8f), Quaternion.identity, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? HordeSites.InTheWay : null;
        }

        /// <summary>Why the neighbours of a place forbid it, or null.</summary>
        private string Around(Vector3 at)
        {
            if (LocalQuiet.Blocks(at)) return Quiet;
            const float clear = HordeRules.PlaceClear * HordeRules.PlaceClear;
            for (int i = 0; i < _keep.Count; i++) if (MathUtil.FlatSqrDistance(_keep[i], at) < clear) return NearPlace;
            return null;
        }

        /// <summary>Every door, keep, chest, crew ground and standing mark of the map. Chests never move, so they are read once.</summary>
        private void KeepClearOf()
        {
            _keep.Clear();
            if (_chests == null)
            {
                _chests = new List<Vector3>();
                List<LootChestSite> all = LootWorldLayout.Chests(Game.Layout, Game.Seed);
                for (int i = 0; i < all.Count; i++) _chests.Add(all[i].Pos);
            }
            _keep.AddRange(_chests);
            if (Game.Interiors != null && Game.Interiors.Sites != null)
                for (int i = 0; i < Game.Interiors.Sites.Count; i++) _keep.Add(Game.Interiors.Sites[i].Outside);
            if (Game.Territories != null) _keep.AddRange(Game.Territories.PlacedOrigins());
            if (Game.Strongholds != null)
            {
                Vector3 p;
                foreach (string id in new[] { "hearthspire", "galehook", "sunscar" }) if (Game.Strongholds.TryGetVisualAnchor(id, out p)) _keep.Add(p);
            }
            for (int i = 0; i < Blip.All.Count; i++)
            {
                Blip b = Blip.All[i];
                if (b == null || b.Target != null || b.Dead || b.Kind == BlipKind.Waypoint || b.Kind == BlipKind.Pickup || b.Kind == BlipKind.Enemy) continue;
                _keep.Add(b.Position);
            }
        }

        /// <summary>A new breach stands on the map: the next family in turn, the tier of its region, and always one he can win.</summary>
        private void OpenNew(Vector3 at, int region, int looked)
        {
            HordeSave book = Book;
            int serial = ++book.MarkSerial;
            book.LastIn[region] = serial;
            int family = serial % FamilyCrystals.Families;
            for (int tries = 0; tries < FamilyCrystals.Families && FamilyStands(family); tries++) family = (family + 1) % FamilyCrystals.Families;
            int tier = HordeRules.MarkTier(HordeRules.TierAt(at.x, at.z, GearScore.Tier), BestTier, LeastTier());
            HordeMarkSave s = new HordeMarkSave { X = at.x, Y = at.y, Z = at.z, Family = family, Tier = tier, Region = region, Day = Today };
            book.Marks.Add(s);
            MatchBook();
            _nextMarkIn = 1.5f;
            string where = HordeRules.RegionName((HordeRegion)region);
            Log.Info(LogPrefix + "A breach opens in " + where + " at " + at.ToString("0") + ": tier " + tier + ", " + (WarFamily)family + ", " + MathUtil.FlatDistance(at, Game.PlayerPosition).ToString("0") + " m away, place " + looked + " looked at.");
            if (_streak > 0) LeadToNext();
            // The first marks of a session come quietly; later ones are news.
            if (_marks.Count >= HordeRules.MostMarks && _announce) Note("A breach has torn open: " + where + ", tier " + tier + ".", 5f);
            if (_marks.Count >= HordeRules.MostMarks) _announce = true;
        }

        private bool _announce;

        private bool FamilyStands(int family)
        {
            for (int i = 0; i < _marks.Count; i++) if (_marks[i].Save.Family == family) return true;
            return false;
        }

        /// <summary>The lowest tier among the marks that stand, or 99 when none stands.</summary>
        private int LeastTier()
        {
            int least = 99;
            for (int i = 0; i < _marks.Count; i++) least = Mathf.Min(least, _marks[i].Save.Tier);
            return least;
        }

        // ================================================================== for the other pages

        private Mark Nearest(Vector3 from)
        {
            Mark best = null;
            float bd = float.MaxValue;
            for (int i = 0; i < _marks.Count; i++)
            {
                float d = MathUtil.FlatSqrDistance(_marks[i].At, from);
                if (d < bd)
                {
                    bd = d;
                    best = _marks[i];
                }
            }
            return best;
        }

        /// <summary>After a win the light leads him to the next breach, unless something else leads him already.</summary>
        private void LeadToNext()
        {
            if (Game.Gps == null || (Game.Gps.HasLead && Game.Gps.LeadKey != LeadKey)) return;
            Mark next = Nearest(Game.PlayerPosition);
            if (next != null) Game.Gps.SetLead(next.At, next.Label, LeadKey);
        }

        private string Refusals()
        {
            StringBuilder b = new StringBuilder();
            foreach (KeyValuePair<string, int> r in _refused) b.Append(b.Length > 0 ? ", " : "").Append(r.Value).Append(" x ").Append(r.Key);
            return b.Length > 0 ? b.ToString() : "nothing refused";
        }

        /// <summary>The torn diamond with its pips over each breach on the pause map.</summary>
        private void DrawMap(MapContext ctx)
        {
            if (InVeil) return;
            for (int i = 0; i < _marks.Count; i++)
            {
                Mark m = _marks[i];
                Vector2 s = ctx.ToScreen(m.At);
                if (s.x < -30f || s.y < -30f || s.x > ctx.Local.width + 30f || s.y > ctx.Local.height + 30f) continue;
                float beat = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 2.4f + i), w = 31f * beat, h = 37f * beat;
                BreachLook.Icon(new Rect(s.x - w, s.y - h, w * 2f, h * 2f), m.Family, m.Save.Tier);
                UIKit.Text(new Rect(s.x - 60f, s.y + 38f, 120f, 20f), "BREACH", 14, CrystalUi.Family(m.Family), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }
    }
}
