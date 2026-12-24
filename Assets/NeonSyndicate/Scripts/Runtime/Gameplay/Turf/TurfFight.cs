using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Two syndicates fight for a street in two or three waves, or one comes for the player's land. Nobody stands there
    /// until the player comes near. He may help one side, beat both and keep the street, or stay away. Whoever is left owns
    /// the land. A mission or anything bigger clears the street at once.
    /// </summary>
    public sealed class TurfFight
    {
        /// <summary>The mark on everybody in this fight.</summary>
        public const string Tag = "turf_fight";
        private const string Lease = "turf fight";
        private const float ComeNear = 105f, Forget = 235f, WaitMax = 200f, FightMax = 220f, BothMax = 60f, ThinkEvery = 0.8f;

        private enum Stage { Waiting, Fighting, Claim, Both, Over }

        /// <summary>One side: a syndicate's people, or (without a gang) the player himself.</summary>
        private sealed class Side
        {
            public int Owner;
            public GangDef Gang;
            public FactionDef Faction;
            public Vector3 Way;
            public readonly List<NpcController> People = new List<NpcController>();
            public int ByPlayer, Sent, Total, Waves;
            public float SinceWave, HeatBefore;

            public string Name { get { return TurfBook.Name(Owner); } }
            public int WavesLeft { get { return Waves - Sent; } }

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

        private readonly TurfSystem _turf;
        private readonly int _land;
        private readonly Vector3 _at;
        private readonly Side[] _sides = { new Side(), new Side() };
        private readonly bool _mine;
        private readonly System.Random _dice;
        private readonly Blip _blip;
        private Stage _stage = Stage.Waiting;
        private float _age, _fight, _think, _claim, _both;
        private int _winner = -1, _winnerByPlayer, _shownLeft = -1, _shownRight = -1;
        private Stage _shownStage = Stage.Over;
        private string _leftText = "", _rightText = "", _hint = "";

        /// <summary>True when it is finished and may be forgotten.</summary>
        public bool Over { get { return _stage == Stage.Over; } }
        /// <summary>The land it is about.</summary>
        public int Land { get { return _land; } }
        /// <summary>Where it is.</summary>
        public Vector3 At { get { return _at; } }

        /// <summary>True for the noise of a running fight and for its own people: nobody calls the police about a gang war. Everybody else still counts.</summary>
        public bool Covers(Vector3 at, GameObject victim)
        {
            if (Over || _stage == Stage.Waiting || MathUtil.FlatDistance(at, _at) > 65f) return false;
            if (victim == null) return true;
            NpcController n = victim.GetComponentInParent<NpcController>();
            return n != null && n.MissionTag == Tag;
        }

        /// <summary>Marks the place and tells the player. Pusher and defender are Gangs ids; defender may be the player.</summary>
        public TurfFight(TurfSystem turf, int land, Vector3 at, int pusher, int defender)
        {
            _turf = turf;
            _land = land;
            _at = at;
            _mine = defender == TurfRules.Player;
            _dice = new System.Random(unchecked(Game.Seed * 31 + Mathf.RoundToInt(at.x * 7f + at.z * 13f) + Time.frameCount));
            Set(_sides[0], pusher);
            Set(_sides[1], defender);
            string place = TurfMap.All[land].Name;
            string label = _mine ? "Turf fight: defend " + place + " against " + _sides[0].Name : "Turf fight: " + _sides[0].Name + " against " + _sides[1].Name;
            _blip = Blip.Add(BlipKind.Activity, null, at, _mine ? TurfSystem.ColorOf(TurfRules.Player) : TurfSystem.ColorOf(pusher), "T", label, true);
            if (_blip != null) _blip.Flash = true;
            LocalQuiet.AcquireAdmission(Lease, at, 55f);
            if (Game.Hud != null)
                Game.Hud.Notify(_mine ? _sides[0].Name + " are at your street in " + place + ". Beat them there (T on the map)." :
                    "Turf fight in " + place + ": " + _sides[0].Name + " against " + _sides[1].Name + ". Help one side, or beat both and take the street (T on the map).", 8f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.Notify, 0.45f, 0.9f);
            Log.Info(TurfSystem.LogPrefix + label + " in " + place + " at " + Mathf.RoundToInt(at.x) + ", " + Mathf.RoundToInt(at.z) + ".");
        }

        private static void Set(Side s, int owner)
        {
            s.Owner = owner;
            s.Gang = Gangs.Get(owner);
            s.Faction = s.Gang != null ? FactionDb.ForGang(owner) : null;
            s.HeatBefore = s.Gang != null && owner < Gangs.Heat.Length ? Gangs.Heat[owner] : 0f;
        }

        // ================================================================== the frame

        /// <summary>One frame. Stop: something bigger began, so the street is cleared at once.</summary>
        public void Tick(float dt, bool stop)
        {
            if (Over) return;
            if (stop || Game.Player == null)
            {
                End(false);
                return;
            }
            _turf.Book.KeepOpen(_land);
            _age += dt;
            float far = MathUtil.FlatDistance(Game.PlayerPosition, _at);
            if (_stage == Stage.Waiting)
            {
                if (far < ComeNear && !TurfSystem.NoStreet(Game.PlayerPosition)) Gather();
                else if (_age > WaitMax || far > Forget * 1.6f) Unseen();
                return;
            }
            _fight += dt;
            if (Game.Player.IsDead || far > Forget || _fight > FightMax)
            {
                Leave(far);
                return;
            }
            for (int s = 0; s < 2; s++) TickWaves(_sides[s], _sides[1 - s], dt);
            _think -= dt;
            if (_think <= 0f)
            {
                _think = ThinkEvery;
                Think(far);
            }
            Words();
            switch (_stage)
            {
                case Stage.Fighting: TickFighting(far); break;
                case Stage.Claim: TickClaim(dt); break;
                default:
                    _both += dt;
                    if (_sides[_winner].Alive == 0) Win(TurfRules.Player);
                    else if (_both > BothMax && far > 45f) Win(_sides[_winner].Owner);
                    break;
            }
        }

        private void TickWaves(Side s, Side other, float dt)
        {
            if (s.Gang == null || _stage != Stage.Fighting) return;
            s.SinceWave += dt;
            if (TurfFightRules.NextWave(s.Alive, s.WavesLeft, s.SinceWave)) Send(s, other, TurfPlaces.Arrive(_at, s.Way));
        }

        private void TickFighting(float far)
        {
            int a = _sides[0].Alive + _sides[0].WavesLeft, b = _mine ? 1 : _sides[1].Alive + _sides[1].WavesLeft;
            if (a > 0 && b > 0) return;
            if (_mine) { Win(TurfRules.Player); return; }
            if (a == 0 && b == 0)
            {
                int people = _sides[0].People.Count + _sides[1].People.Count;
                Win(TurfFightRules.TakesBoth(_sides[0].ByPlayer, _sides[1].ByPlayer, people) ? TurfRules.Player : _sides[1].Owner);
                return;
            }
            _winner = a > 0 ? 0 : 1;
            _winnerByPlayer = _sides[_winner].ByPlayer;
            if (_winnerByPlayer > 0 && far < 60f) TurnOnPlayer();
            else if (far < 60f)
            {
                _stage = Stage.Claim;
                _claim = TurfFightRules.ClaimSeconds;
            }
            else Win(_sides[_winner].Owner);
        }

        /// <summary>The winners stand there for a moment. Whoever wants the street himself attacks them now.</summary>
        private void TickClaim(float dt)
        {
            Side w = _sides[_winner];
            bool attacked = w.ByPlayer > _winnerByPlayer;
            for (int i = 0; i < w.People.Count && !attacked; i++)
            {
                NpcController n = w.People[i];
                if (n == null || n.IsDead || n.Health == null) continue;
                attacked = Time.time - n.Health.LastDamageTime < 0.6f && FromPlayer(n) && _claim < TurfFightRules.ClaimSeconds - 0.6f;
            }
            if (attacked) { TurnOnPlayer(); return; }
            _claim -= dt;
            if (_claim <= 0f || w.Alive == 0) Win(w.Owner);
        }

        private void TurnOnPlayer()
        {
            _stage = Stage.Both;
            _both = 0f;
            _think = 0f;
            if (Game.Hud != null) Game.Hud.Notify("Now beat " + _sides[_winner].Name + " and the street is yours.", 5f);
        }

        // ================================================================== people

        private void Gather()
        {
            _stage = Stage.Fighting;
            float room = KeepGarrison.BodyCap();
            Vector3 to = MathUtil.Flat(Game.PlayerPosition - _at);
            to = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, to);
            for (int s = 0; s < 2; s++)
            {
                Side side = _sides[s];
                if (side.Gang == null) continue;
                side.Way = _mine ? -to : across * (s == 0 ? -1f : 1f);
                side.Total = TurfFightRules.Total(GearScore.Tier, room, _mine);
                side.Waves = TurfFightRules.Waves(side.Total);
                Send(side, _sides[1 - s], TurfPlaces.Stand(_at, _at + side.Way * (_mine ? 2f : 8.5f)));
            }
            _think = 0f;
        }

        private void Send(Side s, Side other, Vector3 from)
        {
            int n = TurfFightRules.InWave(s.Total, s.Waves, s.Sent);
            bool last = s.Sent == s.Waves - 1, first = s.Sent == 0;
            s.Sent++;
            s.SinceWave = 0f;
            Vector3 row = Vector3.Cross(Vector3.up, s.Way);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = TurfPlaces.Stand(from, from + row * ((i - (n - 1) * 0.5f) * 2.2f));
                NpcController who = NpcController.Spawn(p + Vector3.up * 0.05f, MathUtil.YawOf(-s.Way), NpcRole.Gang, Gangs.Look(s.Gang, _dice), s.Gang.Id);
                if (who == null) continue;
                bool leader = last && i == 0;
                s.People.Add(who);
                who.Persistent = true;
                who.MissionTag = Tag;
                who.CashDrop = leader ? 120 : 40;
                who.DropsLoot = leader || i == 0;
                who.Arm(Gun(s.Gang));
                if (leader) who.EquipArmor(new ArmorLoadout { Pool = 30f + 8f * GearScore.Tier, Chest = true, Helmet = true, Crystal = s.Faction != null ? LookPower.CrewFamily(s.Faction.Id) : null });
                who.OnKilled = delegate(NpcController dead) { if (FromPlayer(dead)) s.ByPlayer++; };
            }
            if (first || Game.Hud == null || MathUtil.FlatDistance(Game.PlayerPosition, _at) > 90f) return;
            Game.Hud.Notify("More " + s.Name + " arrive.", 3f);
        }

        private static bool FromPlayer(NpcController n)
        {
            GameObject by = n != null && n.Health != null ? n.Health.LastAttacker : null;
            return by != null && by.GetComponentInParent<PlayerController>() != null;
        }

        /// <summary>A gun from the crew's own arsenal (blades of two crews would not hurt each other).</summary>
        private WeaponId Gun(GangDef g)
        {
            int first = _dice.Next(0, g.Arsenal.Length);
            for (int i = 0; i < g.Arsenal.Length; i++)
            {
                WeaponDef d = Weapons.Get(g.Arsenal[(first + i) % g.Arsenal.Length]);
                if (d != null && (d.Fire == FireKind.Semi || d.Fire == FireKind.Auto)) return d.Id;
            }
            return WeaponId.VectorSidearm;
        }

        /// <summary>Everybody without a living rival looks for the nearest one. Whoever hunts the player keeps hunting him.</summary>
        private void Think(float far)
        {
            for (int s = 0; s < 2; s++)
            {
                List<NpcController> mine = _sides[s].People, theirs = _sides[1 - s].People;
                for (int i = 0; i < mine.Count; i++)
                {
                    NpcController n = mine[i];
                    if (n == null || n.IsDead || n.IsRagdolled) continue;
                    if (n.State == NpcState.Fight && n.Target != null && !n.Target.IsDead) continue;
                    if (_mine || (_stage == Stage.Both && s == _winner))
                    {
                        if (far < 75f) n.Attack(Game.Player);
                        continue;
                    }
                    NpcController best = Nearest(n, theirs);
                    if (best == null) continue;
                    n.Attack(best);
                    // This is between the two crews: Malik may stand and watch.
                    n.Hostile = false;
                }
            }
        }

        private static NpcController Nearest(NpcController n, List<NpcController> from)
        {
            NpcController best = null;
            float near = float.MaxValue;
            for (int k = 0; k < from.Count; k++)
            {
                if (from[k] == null || from[k].IsDead) continue;
                float d = MathUtil.FlatSqrDistance(from[k].transform.position, n.transform.position);
                if (d < near) { near = d; best = from[k]; }
            }
            return best;
        }

        // ================================================================== the end

        /// <summary>Nobody came to watch: it happened anyway. The player's own land is left to the clock.</summary>
        private void Unseen()
        {
            if (!_mine)
            {
                bool falls = _dice.NextDouble() < TurfFightRules.UnseenChance(_turf.Book.State(_land).Strength);
                _turf.FightDone(_land, falls ? _sides[0].Owner : _turf.Book.Owner(_land), false);
            }
            End(false);
        }

        /// <summary>The player fell, ran or took too long: whoever has more people left holds the street; his own land goes on by the clock.</summary>
        private void Leave(float far)
        {
            if (!_mine)
            {
                int a = _sides[0].Alive + _sides[0].WavesLeft, b = _sides[1].Alive + _sides[1].WavesLeft;
                _turf.FightDone(_land, a > b ? _sides[0].Owner : _sides[1].Owner, false);
            }
            End(far < Forget && !Game.Player.IsDead);
        }

        private void Win(int owner)
        {
            Side w = owner == _sides[0].Owner ? _sides[0] : _sides[1], l = w == _sides[0] ? _sides[1] : _sides[0];
            bool byPlayer = owner == TurfRules.Player || TurfFightRules.Helped(l.ByPlayer, w.ByPlayer);
            _turf.FightDone(_land, owner, byPlayer);
            if (byPlayer) Reward(owner, w);
            else if (owner == _sides[1].Owner && Game.Hud != null && MathUtil.FlatDistance(Game.PlayerPosition, _at) < 120f) Game.Hud.Notify(w.Name + " held the street.", 4f);
            End(true);
        }

        private void Reward(int owner, Side w)
        {
            if (Game.Materials != null) Game.Materials.Add("shard_chunk", 3, true);
            if (owner != TurfRules.Player && Game.Factions != null && w.Faction != null) Game.Factions.AddRep(w.Faction.Id, 6, "Helped in a turf fight");
            // Holding the own street pays money; taking one also leaves a gun behind.
            if (owner != TurfRules.Player || _mine) return;
            if (Game.Loot == null) return;
            Rarity r = LootDropRules.RollRarity(LootSource.Champion, LootArmory.Veteran, UnityEngine.Random.value);
            Game.Loot.SpawnDrop(Game.Loot.NewGun(r < Rarity.Rare ? Rarity.Rare : r, LootSource.Champion), _at + Vector3.up * 0.4f, true);
        }

        /// <summary>
        /// Ends it. Stay: the survivors remain as ordinary crew members and leave when the player is far. Otherwise the
        /// street is cleared at once. What happened here heats the crews up only a little.
        /// </summary>
        public void End(bool stay)
        {
            if (Over) return;
            bool fought = _stage != Stage.Waiting;
            _stage = Stage.Over;
            if (_blip != null) Blip.Remove(_blip);
            LocalQuiet.Release(Lease);
            for (int s = 0; s < 2; s++)
            {
                Side side = _sides[s];
                if (fought && side.Gang != null && side.Owner < Gangs.Heat.Length) Gangs.Heat[side.Owner] = Mathf.Min(Gangs.Heat[side.Owner], Mathf.Max(side.HeatBefore, 0.35f));
                foreach (NpcController n in side.People)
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
                side.People.Clear();
            }
        }

        // ================================================================== debug and HUD

        /// <summary>Debug: everybody of one side falls (0 attackers, 1 defenders).</summary>
        public void DebugFell(int side)
        {
            if (_stage == Stage.Waiting) Gather();
            Side s = _sides[Mathf.Clamp(side, 0, 1)];
            s.Sent = s.Waves;
            foreach (NpcController n in s.People)
                if (n != null && !n.IsDead && Game.Player != null)
                    n.Health.TakeDamage(DamageInfo.Make(99999f, n.transform.position + Vector3.up, Vector3.up, Game.Player.gameObject, DamageType.Bullet));
        }

        /// <summary>The strip's texts, made anew only when a number changes.</summary>
        private void Words()
        {
            int left = _sides[0].Alive, right = _sides[1].Alive;
            if (left == _shownLeft && right == _shownRight && _stage == _shownStage) return;
            _shownLeft = left;
            _shownRight = right;
            _shownStage = _stage;
            _leftText = _sides[0].Name + "  " + left;
            _rightText = _mine ? "Your land" : right + "  " + _sides[1].Name;
            _hint = Hint();
        }

        /// <summary>Two slim lines at the top while he is near: who still stands, and what to do.</summary>
        public void Draw(float W, float H)
        {
            if (Over || _stage == Stage.Waiting || HordeSystem.InBreach || RingSystem.BoutRunning || MathUtil.FlatDistance(Game.PlayerPosition, _at) > 130f) return;
            Rect r = HudLayout04E.EcologyBox(W, H, 1);
            UIKit.Rect(r, UIKit.Panel);
            const float Middle = 92f;
            float side = (r.width - 24f - Middle) * 0.5f;
            Rect row = new Rect(r.x + 12f, r.y + 2f, side, 26f);
            UIKit.Text(row, _leftText, 17, TurfSystem.ColorOf(_sides[0].Owner), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(row.x + side, row.y, Middle, 26f), "TURF FIGHT", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(row.x + side + Middle, row.y, side, 26f), _rightText, 17, TurfSystem.ColorOf(_sides[1].Owner), TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 12f, r.y + 27f, r.width - 24f, 24f), _hint, 15, _stage == Stage.Fighting ? new Color(0.85f, 0.85f, 0.88f) : UIKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private string Hint()
        {
            switch (_stage)
            {
                case Stage.Claim: return _sides[_winner].Name + " won. Attack them now to take the street.";
                case Stage.Both: return "Beat " + _sides[_winner].Name + " and the street is yours.";
                default: return _mine ? "Beat them all to hold your land." : "Help one side, or beat both and take the street.";
            }
        }
    }
}
