using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What leaves his fists in close combat: the burst of every fist, the shockwave of a charged one, the ring of a ground pound
    /// and of the slam, the wave of a clap, the pane of a Glass palm, and the flight of whoever the giant hand threw. In a breach
    /// the clap, the pound and the shockwave are far wider, because there they have a crowd in front of them.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>The ring of a pound and of a slam runs out this fast (metres a second); a crowd's clap and shockwave.</summary>
        private const float RingSpeed = 20f, SlamRadius = 3.2f, SlamBlows = 0.7f, CrushRadius = 3f, CrowdClap = 11f, CrowdClapHalf = 88f, CrowdShock = 1.3f;

        /// <summary>Somebody the giant hand threw: whom he already hit on his way.</summary>
        private sealed class HandFlight
        {
            public CharacterBase Who;
            public ArmKind Kind;
            public float Until;
            public Vector3 At, Way;
            /// <summary>How much harder a linked throw hits, and the family of the pet that rides along (or -1).</summary>
            public float Power;
            public int Pet;
            public readonly List<CharacterBase> Hit = new List<CharacterBase>(24);
        }

        private readonly HandFlight[] _flights = { new HandFlight(), new HandFlight(), new HandFlight() };
        private readonly List<CharacterBase> _ring = new List<CharacterBase>(80);
        private float _clapReady, _paneFrom = -9f, _paneUntil = -9f;
        private GameObject _pane;

        /// <summary>Seconds until the clap throws its great wave again.</summary>
        public float ClapLeft { get { return Mathf.Max(0f, _clapReady - Time.time); } }

        private static float CrowdWide { get { return HordeSystem.InBreach ? HandMoveRules.Crowd : 1f; } }

        // ================================================================== the blow reaches its hit

        /// <summary>A blow of the bare hands reaches its hit. PlayerCombat says which row of the hands it plays.</summary>
        private void HandStrike(PlayerController p, ArmKind form, MeleeMove m, GauntletHit hit, Vector3 ahead, int level)
        {
            FormSlot row = p.Combat.HandRow;
            HandMove move = HandMoveRules.MoveOf(row);
            HandTone tone = Tone(form);
            bool left = HandMoveRules.LeftLeads(row), big = move == HandMove.Pound || move == HandMove.UpperSlam || move == HandMove.Charged;
            Vector3 fist = HandPoint(p, left), feet = p.transform.position;
            Vector3 front = PedManager.Ground(feet + ahead * Mathf.Max(1.1f, m.Range * 0.65f) + Vector3.up * 0.6f);
            switch (move)
            {
                case HandMove.Charged:
                {
                    float charge = p.Combat.Charged;
                    if (charge < HandMoveRules.ShockFrom)
                    {
                        HandFx.Punch(fist, ahead, m.Range, false, tone, 1f);
                        Jolt(0.16f, 0.5f, 0.3f, 0.1f);
                        // Let go too early for a shock it is a hard punch, and a linked pet answers it as one.
                        if (Game.Bonds != null) Game.Bonds.MirrorHand(HandMove.Fists, form);
                        break;
                    }
                    float reach = HandMoveRules.ShockReach * (HordeSystem.InBreach ? CrowdShock : 1f);
                    HandFx.Charged(fist, ahead, reach, tone, charge);
                    Shockwave(p, form, feet, ahead, m.Range, reach, charge);
                    Jolt(0.3f + 0.15f * charge, 0.9f, 0.5f, 0.18f);
                    Did(HandMove.Charged, form);
                    break;
                }
                case HandMove.UpperSlam:
                    if (row == FormSlot.Launch)
                    {
                        HandFx.Rise(front, ahead, tone, 2.6f);
                        Jolt(0.18f, 0.5f, 0.5f, 0.12f);
                        break;
                    }
                    HandFx.Slam(front, SlamRadius * CrowdWide, tone);
                    RingOut(p, form, front, m.Range, SlamRadius * CrowdWide, SlamBlows, move);
                    Jolt(0.45f, 0.9f, 0.5f, 0.2f);
                    break;
                case HandMove.Pound:
                    front = PedManager.Ground(feet + ahead * 0.35f + Vector3.up * 0.6f);
                    if (p.Combat.LinkPound)
                    {
                        SeedPound(p, form, front, m.Range, tone);
                        Did(HandMove.Pound, form);
                        break;
                    }
                    HandFx.Pound(front, HandMoveRules.PoundRadius * CrowdWide, tone, HordeSystem.InBreach ? 1f : 0.75f);
                    RingOut(p, form, front, m.Range, HandMoveRules.PoundRadius * CrowdWide, HandMoveRules.PoundBlows, move);
                    Jolt(HordeSystem.InBreach ? 0.7f : 0.5f, 1f, 0.5f, 0.22f);
                    Did(HandMove.Pound, form);
                    break;
                case HandMove.Dash:
                    if (p.Combat.LinkDash) DashArrives(p, form, m);
                    HandFx.Punch(fist, ahead, m.Range, false, tone, p.Combat.LinkDash ? 1f : 0.9f);
                    Did(HandMove.Dash, form);
                    break;
                default:
                    if (row == FormSlot.Light4)
                    {
                        Vector3 other = HandPoint(p, !left);
                        HandFx.Palm(fist, fist + ahead * m.Range, left, 0.05f, true, tone);
                        HandFx.Palm(other, other + ahead * m.Range, !left, 0.05f, true, tone);
                    }
                    else HandFx.Punch(fist, ahead, m.Range, left, tone, 0.5f);
                    Did(HandMove.Fists, form);
                    break;
            }
            // What mastery adds to the big hits of a style stays with the hands.
            if (big && level >= 3) Erupt(p, form, front);
            if (hit == GauntletHit.Charged && level >= 5) ThrowFire(p, form, front, ahead, TrailWave, 9f);
        }

        /// <summary>A blow of the bare hands touched somebody for the first time: his family adds its own.</summary>
        internal void HandLanded(PlayerController p, CharacterBase c, ArmKind form, HandMove move, float worth, bool first)
        {
            if (c == null || CrewBattle.KnewIt(c)) return;
            Vector3 way = Flat(c.transform.position - p.transform.position);
            Touch(p, c, form, move, worth, way.sqrMagnitude > 0.001f ? way : p.transform.forward, first);
        }

        // ================================================================== waves and rings

        /// <summary>The shockwave of a charged fist runs along the ground, beyond what the fist itself reached.</summary>
        private void Shockwave(PlayerController p, ArmKind form, Vector3 feet, Vector3 ahead, float from, float reach, float charge)
        {
            float half = HandMoveRules.ShockHalf * CrowdWide;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            bool first = true, pushes = GauntletRules.Family(form) != WarFamily.Void;
            _ring.Clear();
            _ring.AddRange(Foes(p, feet + ahead * (reach * 0.5f) + Vector3.up, reach * 0.5f + half + 1f));
            for (int i = 0; i < _ring.Count; i++)
            {
                CharacterBase c = _ring[i];
                Vector3 d = c.transform.position - feet;
                float z = Vector3.Dot(d, ahead);
                if (z < from + 0.2f || Mathf.Abs(d.y) > 2.5f || !HandMoveRules.InLane(Vector3.Dot(d, side), z, reach, half, Girth(c)) || !Seen(p.ChestPosition, c)) continue;
                Later(new HandHit
                {
                    At = Time.time + z / HandMoveRules.ShockSpeed, Who = c, Blows = HandMoveRules.ShockBlows * charge, Way = ahead, Move = HandMove.Charged, How = GauntletHit.Light, Kind = form,
                    Weak = 1f, Touch = true, Pause = first ? 0.04f : 0f, Push = pushes ? 1.5f : 0f, Throw = charge > 0.8f ? ahead * 5.5f + Vector3.up * 3f : Vector3.zero
                });
                first = false;
            }
        }

        /// <summary>A ring runs out from where he struck the ground, beyond what the blow itself reached. Void draws them in instead.</summary>
        private void RingOut(PlayerController p, ArmKind form, Vector3 spot, float from, float radius, float blows, HandMove move)
        {
            bool draws = GauntletRules.Family(form) == WarFamily.Void, first = true;
            if (draws && HordeSwarm.Instance != null) HordeSwarm.Instance.PullIn(spot, radius, 8f, 0.35f);
            _ring.Clear();
            _ring.AddRange(Foes(p, spot + Vector3.up * 0.9f, radius + 0.5f));
            for (int i = 0; i < _ring.Count; i++)
            {
                CharacterBase c = _ring[i];
                Vector3 d = Flat(c.transform.position - spot);
                float far = d.magnitude, girth = Girth(c);
                // Whom the fist itself met has had his blow.
                if (far - girth > radius || Flat(c.transform.position - p.transform.position).magnitude - girth <= from || Mathf.Abs(c.transform.position.y - spot.y) > 2.2f || !Seen(spot + Vector3.up, c)) continue;
                Later(new HandHit
                {
                    At = Time.time + far / RingSpeed, Who = c, Blows = blows * Mathf.Lerp(1f, 0.6f, far / Mathf.Max(0.1f, radius)), Way = d, Move = move, How = GauntletHit.Light, Kind = form, Weak = 1f,
                    Touch = true, Pause = first ? 0.03f : 0f, Throw = draws ? Vector3.zero : d.normalized * 4.5f + Vector3.up * 4f
                });
                first = false;
            }
        }

        /// <summary>
        /// Both hands meet. Always a short wave; when there is somebody for it and energy for it, the great one through the whole crowd.
        /// </summary>
        private void ClapWave(PlayerController p, ArmKind form, Vector3 ahead)
        {
            bool crowd = HordeSystem.InBreach, great = false;
            float reach = crowd ? CrowdClap : HandMoveRules.ClapGreat, half = crowd ? CrowdClapHalf : HandMoveRules.ClapHalf;
            Vector3 feet = p.transform.position, side = Vector3.Cross(Vector3.up, ahead);
            _ring.Clear();
            _ring.AddRange(Foes(p, p.ChestPosition, reach + 0.5f));
            for (int i = _ring.Count - 1; i >= 0; i--)
            {
                Vector3 d = _ring[i].transform.position - feet;
                if (Mathf.Abs(d.y) > 3f || !HandMoveRules.InWave(Vector3.Dot(d, side), Vector3.Dot(d, ahead), reach, half, Girth(_ring[i])) || !Seen(p.ChestPosition, _ring[i])) _ring.RemoveAt(i);
            }
            if (_ring.Count > 0 && Time.time >= _clapReady)
            {
                _kind = form;
                great = Burn(HandMoveRules.ClapCost);
            }
            if (great) _clapReady = Time.time + HandMoveRules.ClapWait;
            else
            {
                reach = HandMoveRules.ClapSmall;
                half = HandMoveRules.ClapHalf;
            }
            HandFx.Clap(Palms(p), ahead, reach, half, reach / HandMoveRules.ClapSpeed, great, Tone(form));
            BattleHooks.RaiseSwung(form, GauntletHit.Swap, p.ChestPosition + ahead * (reach * 0.5f), reach * 0.5f);
            bool first = true, draws = GauntletRules.Family(form) == WarFamily.Void;
            for (int i = 0; i < _ring.Count; i++)
            {
                CharacterBase c = _ring[i];
                Vector3 d = Flat(c.transform.position - feet);
                float far = d.magnitude - Girth(c);
                if (far > reach || far <= 1.6f || !HandMoveRules.InWave(Vector3.Dot(d, side), Vector3.Dot(d, ahead), reach, half, Girth(c))) continue;
                Later(new HandHit
                {
                    At = Time.time + far / HandMoveRules.ClapSpeed, Who = c, Blows = great ? HandMoveRules.ClapGreatBlows : HandMoveRules.ClapSmallBlows, Way = d, Move = HandMove.Clap, How = GauntletHit.Light,
                    Kind = form, Weak = 1f, Touch = true, Pause = first && great ? 0.05f : 0f, Push = draws ? 0f : 1.6f, Throw = great && !draws ? d.normalized * 6f + Vector3.up * 3f : Vector3.zero
                });
                first = false;
            }
            Jolt(great ? (crowd ? 0.65f : 0.45f) : 0.15f, great ? 1f : 0.4f, 0.6f, great ? 0.22f : 0.1f);
            SowSeeds(p, form, ahead, half);
            Did(HandMove.Clap, form);
        }

        // ================================================================== the pane of a Glass palm

        /// <summary>The pane stands where the Glass palm stopped: enemy bolts break on it, his own go through.</summary>
        private void StandPane(Vector3 at, Vector3 way, float seconds)
        {
            Vector3 flat = Flat(way);
            if (flat.sqrMagnitude < 0.001f) return;
            if (_pane == null) MakePane();
            _pane.transform.SetPositionAndRotation(at, Quaternion.LookRotation(flat.normalized));
            _paneFrom = Time.time + seconds;
            _paneUntil = _paneFrom + HandMoveRules.PaneSeconds;
        }

        private void MakePane()
        {
            _pane = new GameObject("Glass palm pane");
            _pane.transform.SetParent(transform, false);
            _pane.layer = GadgetModels.ShieldLayer;
            // One sided: it looks away from him, so only what comes towards him meets it.
            const float w = 0.8f, h = 1f;
            Mesh m = new Mesh { name = "Glass palm pane" };
            m.vertices = new[] { new Vector3(w, h, 0f), new Vector3(-w, h, 0f), new Vector3(-w, -h, 0f), new Vector3(w, -h, 0f) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _pane.AddComponent<MeshCollider>().sharedMesh = m;
            GadgetShieldFace face = _pane.AddComponent<GadgetShieldFace>();
            face.Alive = () => Time.time < _paneUntil;
            face.OnHit = info => BattleFx.Impact(info.Point, -info.Direction, WarFamily.Glass, 0.45f);
            _pane.SetActive(false);
        }

        private void TickPane()
        {
            if (_pane == null) return;
            bool stands = Time.time >= _paneFrom && Time.time < _paneUntil;
            if (_pane.activeSelf != stands) _pane.SetActive(stands);
        }

        // ================================================================== the throw of the giant hand

        /// <summary>Another enemy near the way the camera looks, for the throw. Null when there is none.</summary>
        internal CharacterBase ThrownAt(PlayerController p, CharacterBase held, Vector3 from, Vector3 look)
        {
            CharacterBase best = null;
            float least = float.MaxValue;
            List<CharacterBase> foes = Foes(p, from, 16f);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (c == held) continue;
                Vector3 to = Flat(c.ChestPosition - from);
                float off = Vector3.Angle(look, to), score = off * 0.25f + to.magnitude;
                if (off > 30f || score >= least || !Seen(from, c)) continue;
                least = score;
                best = c;
            }
            return best;
        }

        /// <summary>The giant hand let go: thrown is the one that flies now, or null when it crushed target where it stood.</summary>
        internal void GiantLetGo(PlayerController p, CharacterBase target, NpcController thrown, ArmKind form, Vector3 velocity)
        {
            float worth = GauntletMoves.BaseDamage(form) * HandMoveRules.FlightBlows;
            Touch(p, target, form, HandMove.GiantHand, worth * 0.5f, velocity, true);
            if (thrown != null)
            {
                HandFlight f = _flights[0];
                for (int i = 0; i < _flights.Length; i++)
                {
                    if (_flights[i].Who == null) { f = _flights[i]; break; }
                    if (_flights[i].Until < f.Until) f = _flights[i];
                }
                f.Who = thrown;
                f.Kind = form;
                f.Until = Time.time + HandMoveRules.FlightSeconds;
                f.At = thrown.ChestPosition;
                f.Way = velocity;
                f.Hit.Clear();
                f.Power = 1f;
                f.Pet = -1;
                if (p.Combat.LinkGiant) LinkThrow(p, f);
                return;
            }
            Vector3 at = target.ChestPosition;
            _ring.Clear();
            _ring.AddRange(Foes(p, at, CrushRadius * CrowdWide + Girth(target)));
            HandHit h = new HandHit { Kind = form, Blows = 1.2f, Move = HandMove.GiantHand, How = GauntletHit.Light, Weak = 1f };
            for (int i = 0; i < _ring.Count; i++)
            {
                if (_ring[i] == target) continue;
                Vector3 away = Flat(_ring[i].ChestPosition - at);
                h.Throw = away.normalized * 5f + Vector3.up * 3.5f;
                Blow(p, _ring[i], ref h, away + Vector3.up * 0.2f);
            }
        }

        /// <summary>Whoever was thrown knocks over everybody he meets.</summary>
        private void TickFlyers(PlayerController p)
        {
            for (int i = 0; i < _flights.Length; i++)
            {
                HandFlight f = _flights[i];
                if (f.Who == null) continue;
                Vector3 at = f.Who.ChestPosition;
                if (Time.time > f.Until)
                {
                    if (f.Pet >= 0) ThrowLands(p, f, at);
                    f.Who = null;
                    continue;
                }
                float radius = HandMoveRules.FlightHalf * CrowdWide;
                bool any = false;
                _ring.Clear();
                _ring.AddRange(Foes(p, at, radius + 0.6f));
                for (int k = 0; k < _ring.Count; k++)
                {
                    CharacterBase c = _ring[k];
                    if (c == f.Who || f.Hit.Contains(c) || (c.ChestPosition - at).magnitude - Girth(c) > radius) continue;
                    f.Hit.Add(c);
                    HandHit h = new HandHit { Kind = f.Kind, Blows = HandMoveRules.FlightBlows * f.Power, Move = HandMove.GiantHand, How = GauntletHit.Charged, Weak = 1f, Throw = Flat(f.Way).normalized * 7f + Vector3.up * 3.5f };
                    Blow(p, c, ref h, f.Way);
                    any = true;
                }
                f.At = at;
                if (!any) continue;
                if (f.Pet >= 0) ThrowMeets(p, f, at);
                BattleFx.Impact(at, -f.Way.normalized, GauntletRules.Family(f.Kind), 0.9f);
                CombatDirector.HitStop(Calm ? 0.02f : 0.05f);
                Jolt(0.25f, 0.7f, 0.4f, 0.12f);
            }
        }
    }
}
