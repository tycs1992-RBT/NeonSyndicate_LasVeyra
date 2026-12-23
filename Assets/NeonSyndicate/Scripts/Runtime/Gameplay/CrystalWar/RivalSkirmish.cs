using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Once a day two syndicates meet at a street corner and fight each other, three to five a side. Malik may watch, join
    /// (whoever he shoots becomes his enemy) or stay away. Nobody stands there until he comes near; a mission clears the
    /// street at once, and an unwatched fight ends by itself. Helping the winners pays a little money and some respect.
    /// </summary>
    public sealed class RivalSkirmish
    {
        private const string Tag = "street_fight";
        private const float ComeNear = 100f, Forget = 210f, WaitMax = 360f, FightMax = 170f, ThinkEvery = 0.8f;

        /// <summary>One syndicate's people in this fight.</summary>
        private sealed class Side
        {
            public FactionDef Faction;
            public GangDef Gang;
            public readonly List<NpcController> People = new List<NpcController>();
            public int ByPlayer;
            public float HeatBefore;

            public int Alive
            {
                get
                {
                    int n = 0;
                    for (int i = 0; i < People.Count; i++) if (People[i] != null && !People[i].IsDead) n++;
                    return n;
                }
            }
        }

        private readonly Side[] _sides = { new Side(), new Side() };
        private readonly Vector3 _at;
        private readonly string _place;
        private readonly Action<string> _record;
        private readonly Blip _blip;
        private float _age, _fight = -1f, _think;

        /// <summary>True when it is finished and may be forgotten.</summary>
        public bool Over { get; private set; }

        private RivalSkirmish(FactionDef a, FactionDef b, Vector3 at, Action<string> record)
        {
            _sides[0].Faction = a;
            _sides[1].Faction = b;
            for (int i = 0; i < _sides.Length; i++)
            {
                _sides[i].Gang = Gangs.Get(_sides[i].Faction.GangId);
                _sides[i].HeatBefore = Heat(_sides[i]);
            }
            _at = at;
            _place = CityLayout.DistrictName(CityLayout.DistrictAt(at));
            _record = record;
            _blip = Blip.Add(BlipKind.Activity, null, at, a.Color, "F", "Street fight: " + a.Name + " against " + b.Name, false);
            if (Game.Hud != null) Game.Hud.Notify("Street fight at " + _place + ": " + a.Name + " against " + b.Name + ". Watch, join or stay away.", 7f);
            Log.Info(HearthSystem.LogPrefix + "Street fight: " + a.Id + " against " + b.Id + " at " + Mathf.RoundToInt(at.x) + ", " + Mathf.RoundToInt(at.z) + ".");
        }

        /// <summary>Starts today's street fight, or says why there is none. Forced (debug): closer to the player.</summary>
        public static RivalSkirmish Begin(int day, bool forced, Action<string> record, out string why)
        {
            why = null;
            WarRandom dice = WarRandom.For(Game.Seed, 9700, day + (forced ? Time.frameCount : 0));
            Vector3 at;
            if (Game.Player == null || !HearthStreets.Find(dice, Game.PlayerPosition, forced ? 60f : 150f, forced ? 170f : 380f, null, 0f, out at))
            {
                why = "no free street corner in reach.";
                return null;
            }
            FactionDef a, b;
            Pick(dice, CityLayout.DistrictAt(at), out a, out b);
            if (a == null || b == null)
            {
                why = "no two syndicates to meet.";
                return null;
            }
            return new RivalSkirmish(a, b, at, record);
        }

        /// <summary>The syndicate of this district meets its sworn rival, or any other one.</summary>
        private static void Pick(WarRandom dice, District where, out FactionDef a, out FactionDef b)
        {
            List<FactionDef> all = new List<FactionDef>();
            a = b = null;
            foreach (FactionDef f in FactionDb.All)
            {
                if (f.Kind != FactionKind.Syndicate || Gangs.Get(f.GangId) == null) continue;
                all.Add(f);
                if (f.Home == where) a = f;
            }
            if (all.Count < 2) return;
            if (a == null) a = all[dice.Range(0, all.Count)];
            foreach (FactionDef f in all) if (f.Id == a.Rival) b = f;
            all.Remove(a);
            if (b == null) b = all[dice.Range(0, all.Count)];
        }

        private static float Heat(Side s)
        {
            int g = s.Faction.GangId;
            return g >= 0 && g < Gangs.Heat.Length ? Gangs.Heat[g] : 0f;
        }

        // ================================================================== the frame

        /// <summary>One frame. Stop: a mission or a night at home runs, so the street is cleared at once.</summary>
        public void Tick(float dt, bool stop)
        {
            if (Over) return;
            if (stop)
            {
                End(false);
                return;
            }
            _age += dt;
            float far = MathUtil.FlatDistance(Game.PlayerPosition, _at);
            if (_fight < 0f)
            {
                if (far < ComeNear) Gather();
                else if (_age > WaitMax)
                {
                    // Nobody came to watch: it happened anyway, somewhere in the city.
                    int won = (_age.GetHashCode() & 1) == 0 ? 0 : 1;
                    Tell(_sides[won].Faction.Name + " beat " + _sides[1 - won].Faction.Name + " in the street at " + _place);
                    End(false);
                }
                return;
            }
            _fight += dt;
            _think -= dt;
            if (_think <= 0f)
            {
                _think = ThinkEvery;
                Think();
            }
            int left = _sides[0].Alive, right = _sides[1].Alive;
            if (left == 0 || right == 0 || _fight > FightMax || far > Forget) Finish(left == right ? -1 : (left > right ? 0 : 1), far);
        }

        /// <summary>Both crews step into the street, across the player's line of sight.</summary>
        private void Gather()
        {
            _fight = 0f;
            float cap = KeepGarrison.BodyCap();
            int each = Mathf.Clamp(3 + GearScore.Tier / 2, 3, cap >= 14f ? 5 : (cap >= 9f ? 4 : 3));
            Vector3 to = MathUtil.Flat(Game.PlayerPosition - _at);
            to = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, to);
            System.Random dice = new System.Random(Game.Seed + Mathf.RoundToInt(_at.x * 7f + _at.z * 13f));
            for (int s = 0; s < _sides.Length; s++)
                for (int i = 0; i < each; i++)
                {
                    Vector3 want = _at + across * (s == 0 ? -8.5f : 8.5f) + to * ((i - (each - 1) * 0.5f) * 2.3f);
                    Vector3 p = HearthStreets.Stand(_at, want);
                    NpcController n = NpcController.Spawn(p + Vector3.up * 0.05f, MathUtil.YawOf(across * (s == 0 ? 1f : -1f)), NpcRole.Gang, Gangs.Look(_sides[s].Gang, dice), _sides[s].Gang.Id);
                    if (n == null) continue;
                    _sides[s].People.Add(n);
                    n.Persistent = true;
                    n.MissionTag = Tag;
                    n.CashDrop = 35;
                    n.DropsLoot = i == 0;
                    WeaponId gun;
                    if (Gun(_sides[s].Gang, dice, out gun)) n.Arm(gun);
                    if (i == 0) n.EquipArmor(new ArmorLoadout { Pool = 25f, Chest = true, Helmet = true, Crystal = LookPower.CrewFamily(_sides[s].Faction.Id) });
                    Side side = _sides[s];
                    n.OnKilled = delegate(NpcController who)
                    {
                        GameObject by = who != null && who.Health != null ? who.Health.LastAttacker : null;
                        if (by != null && by.GetComponentInParent<PlayerController>() != null) side.ByPlayer++;
                    };
                }
            Think();
        }

        /// <summary>A gun from the crew's own arsenal (blades of two crews would not hurt each other).</summary>
        private static bool Gun(GangDef g, System.Random dice, out WeaponId gun)
        {
            gun = WeaponId.VectorSidearm;
            int first = dice.Next(0, g.Arsenal.Length);
            for (int i = 0; i < g.Arsenal.Length; i++)
            {
                WeaponDef d = Weapons.Get(g.Arsenal[(first + i) % g.Arsenal.Length]);
                if (d == null || (d.Fire != FireKind.Semi && d.Fire != FireKind.Auto)) continue;
                gun = d.Id;
                return true;
            }
            return true;
        }

        /// <summary>Everybody without a living rival looks for the nearest one. Whoever hunts the player keeps hunting him.</summary>
        private void Think()
        {
            for (int s = 0; s < _sides.Length; s++)
            {
                List<NpcController> mine = _sides[s].People, theirs = _sides[1 - s].People;
                for (int i = 0; i < mine.Count; i++)
                {
                    NpcController n = mine[i];
                    if (n == null || n.IsDead || n.IsRagdolled) continue;
                    if (n.State == NpcState.Fight && n.Target != null && !n.Target.IsDead) continue;
                    NpcController best = null;
                    float near = float.MaxValue;
                    for (int k = 0; k < theirs.Count; k++)
                    {
                        if (theirs[k] == null || theirs[k].IsDead) continue;
                        float d = MathUtil.FlatSqrDistance(theirs[k].transform.position, n.transform.position);
                        if (d < near) { near = d; best = theirs[k]; }
                    }
                    if (best == null) continue;
                    n.Attack(best);
                    // This is between the two crews: Malik may stand and watch.
                    n.Hostile = false;
                }
            }
        }

        // ================================================================== the end

        private void Finish(int won, float far)
        {
            if (won < 0)
            {
                Tell(_sides[0].Faction.Name + " and " + _sides[1].Faction.Name + " fought at " + _place + ", nobody won");
                End(true);
                return;
            }
            Side winner = _sides[won], loser = _sides[1 - won];
            bool helped = loser.ByPlayer > 0 && loser.ByPlayer > winner.ByPlayer;
            if (helped)
            {
                int money = 150 + 60 * GearScore.Tier;
                if (Game.Economy != null) Game.Economy.Earn(money, "Street fight");
                if (Game.Factions != null) Game.Factions.AddRep(winner.Faction.Id, 4, "Helped in a street fight");
                if (Game.Hud != null) Game.Hud.Notify(winner.Faction.Name + " won the street with your help: " + MathUtil.Money(money) + ".", 6f);
                Tell(winner.Faction.Name + " won a street fight with your help");
            }
            else
            {
                if (far < 120f && Game.Hud != null) Game.Hud.Notify(winner.Faction.Name + " holds the street.", 4f);
                Tell(winner.Faction.Name + " beat " + loser.Faction.Name + " in the street at " + _place);
            }
            End(true);
        }

        private void Tell(string line)
        {
            if (_record != null) _record(line);
        }

        /// <summary>
        /// Ends it. Stay: the survivors remain as ordinary crew members and leave when the player is far. Otherwise the
        /// street is cleared at once. What happened here heats the two crews up only a little.
        /// </summary>
        public void End(bool stay)
        {
            if (Over) return;
            Over = true;
            if (_blip != null) Blip.Remove(_blip);
            for (int s = 0; s < _sides.Length; s++)
            {
                int g = _sides[s].Faction.GangId;
                if (_fight >= 0f && g >= 0 && g < Gangs.Heat.Length) Gangs.Heat[g] = Mathf.Min(Gangs.Heat[g], Mathf.Max(_sides[s].HeatBefore, 0.35f));
                foreach (NpcController n in _sides[s].People)
                {
                    if (n == null) continue;
                    n.OnKilled = null;
                    if (!stay)
                    {
                        UnityEngine.Object.Destroy(n.gameObject);
                        continue;
                    }
                    n.Persistent = false;
                    n.MissionTag = null;
                    if (!n.IsDead && (n.Target == null || !n.Target.IsPlayer)) n.GuardAt(n.transform.position);
                }
                _sides[s].People.Clear();
            }
        }

        /// <summary>One slim line at the top while he is near: who still stands.</summary>
        public void Draw(float W, float H)
        {
            if (Over || _fight < 0f || MathUtil.FlatDistance(Game.PlayerPosition, _at) > 130f) return;
            Rect r = HearthSystem.Strip(W, H, 40f);
            UIKit.Rect(r, UIKit.Panel);
            float third = (r.width - 24f) / 3f;
            UIKit.Text(new Rect(r.x + 12f, r.y, third, r.height), _sides[0].Faction.Name + "  " + _sides[0].Alive, 17, _sides[0].Faction.Color, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 12f + third, r.y, third, r.height), "STREET FIGHT", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 12f + third * 2f, r.y, third, r.height), _sides[1].Alive + "  " + _sides[1].Faction.Name, 17, _sides[1].Faction.Color, TextAnchor.MiddleRight, FontStyle.Bold);
        }
    }
}
