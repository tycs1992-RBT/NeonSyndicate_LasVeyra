using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The three links between two hand moves: which one is open, whom it is about, and what the second move does with it. An
    /// uppercut lets them hang in the air for the giant hand, a clap leaves seeds in the ground for the pound, and whoever the
    /// palm pushed can be flown after with a dash punch. The numbers stand in LinkRules, his body is in PlayerCombat.Links, the
    /// signs are drawn by LinkSign, and the pet's own part is in BondSystem.HandLinks.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>Somebody the uppercut sent up.</summary>
        private sealed class AirFoe
        {
            public CharacterBase Who;
            public float From, Ground, Top, DropAt;
            public readonly List<Rigidbody> Parts = new List<Rigidbody>(14);
        }

        private readonly AirFoe[] _air = { new AirFoe(), new AirFoe(), new AirFoe(), new AirFoe() };
        private readonly CharacterBase[] _linkWho = new CharacterBase[LinkRules.Count];
        private readonly float[] _linkFrom = { -9f, -9f, -9f }, _linkUntil = { -9f, -9f, -9f };
        private readonly int[] _linkDone = new int[LinkRules.Count], _petLinks = new int[LinkRules.Count];
        private readonly Vector3[] _seeds = new Vector3[LinkRules.SeedMost];
        private int _seedCount, _seedSown;
        private Vector3 _seedMiddle;

        // ================================================================== for others (the fight tester reads these)

        /// <summary>Which link is open now: 0 uppercut into giant hand, 1 clap into ground pound, 2 palm blast into dash punch, or -1. The newest when there are two.</summary>
        public static int OpenLink
        {
            get
            {
                if (Instance == null) return LinkRules.None;
                int best = LinkRules.None;
                for (int i = 0; i < LinkRules.Count; i++)
                    if (Instance.LinkLives(i) && (best < 0 || Instance._linkFrom[i] > Instance._linkFrom[best])) best = i;
                return best;
            }
        }

        /// <summary>The enemy an open link is about (null for the seeds of a clap, or when it is closed).</summary>
        public static CharacterBase LinkTarget(int link) { return Instance != null && link >= 0 && link < LinkRules.Count && Instance.LinkLives(link) ? Instance._linkWho[link] : null; }

        /// <summary>How often he has done this link since the game started, and how often the pet joined it.</summary>
        public static int LinkCount(int link) { return Instance != null && link >= 0 && link < LinkRules.Count ? Instance._linkDone[link] : 0; }
        public static int PetLinkCount(int link) { return Instance != null && link >= 0 && link < LinkRules.Count ? Instance._petLinks[link] : 0; }

        // ================================================================== is it open, and for whom

        private bool LinkLives(int link)
        {
            return Time.time < _linkUntil[link] && (link == LinkRules.Pound ? _seedCount > 0 : Fair(_linkWho[link]));
        }

        private void OpenIt(PlayerController p, int link, CharacterBase who, ArmKind form, float delay)
        {
            _linkWho[link] = who;
            _linkFrom[link] = Time.time;
            _linkUntil[link] = Time.time + delay + LinkRules.Window(link);
            LinkSign.Open(link, GauntletRules.Family(form), p, who, delay);
            // The words come once, the first time it could be done; after that the sign alone speaks.
            MoveBook.Teach(LinkWords.Ids[link]);
        }

        private void CloseIt(int link, bool used)
        {
            _linkUntil[link] = -9f;
            _linkWho[link] = null;
            LinkSign.Close(link, used);
        }

        /// <summary>The enemy he can go for with the second move of this link right now, or null.</summary>
        internal CharacterBase LinkFoe(PlayerController p, int link)
        {
            if (link == LinkRules.Pound || !LinkLives(link)) return null;
            CharacterBase c = _linkWho[link];
            Vector3 to = c.ChestPosition - p.ChestPosition;
            float up = to.y, far = Flat(to).magnitude - Girth(c);
            if (link == LinkRules.Giant) return far <= LinkRules.GiantReach && Mathf.Abs(up) < 4f && Seen(p.ChestPosition, c) ? c : null;
            return LinkRules.InFlight(far, up) && Seen(p.ChestPosition, c) ? c : null;
        }

        /// <summary>True when a link that is not about one enemy is open here (the seeds of a clap).</summary>
        internal bool LinkReady(PlayerController p, int link)
        {
            if (link != LinkRules.Pound || !LinkLives(link)) return false;
            float reach = LinkRules.PoundReach(HandMoveRules.PoundRadius);
            for (int i = 0; i < _seedCount; i++) if (Flat(_seeds[i] - p.transform.position).magnitude < reach) return true;
            return false;
        }

        /// <summary>The second move of a link has begun: the door is closed, the sign goes over into the blow.</summary>
        internal void LinkStarts(int link) { CloseIt(link, true); }

        /// <summary>The palm that opened the link is out: it makes room for the dash punch. False while it still gathers.</summary>
        internal bool PalmYields(PlayerController p)
        {
            if (_move != Move.Hand || _hand != HandMove.Palm || !_struck) return false;
            StopMove(p);
            return true;
        }

        /// <summary>He hops up for the pound: the seeds wait for him, and the pet lights them meanwhile.</summary>
        internal void PoundStarts(PlayerController p)
        {
            ArmKind form = Gauntlets.Main;
            LinkStarts(LinkRules.Pound);
            LinkSign.HoldSeeds(LinkRules.SeedWait);
            // The clap brought both pairs together: the pet follows whichever of them this link belongs to.
            WarFamily front = GauntletRules.Family(form);
            PetJoins(p, LinkRules.Pound, LinkRules.PetHands(LinkRules.Pound, front, GauntletRules.Family(Gauntlets.Off)) == front ? form : Gauntlets.Off, _seedMiddle, null);
        }

        /// <summary>He did a link: it counts, its card is learned, and the pet joins when this is the one it joins.</summary>
        internal void TookLink(PlayerController p, int link, ArmKind form, CharacterBase who)
        {
            LinkStarts(link);
            _linkDone[link]++;
            MoveBook.Used(LinkWords.Ids[link]);
            WarFamily f = GauntletRules.Family(form);
            BattleSounds.FamilyPlay(FamilySound.Charge, f, p.ChestPosition, 0.7f);
            if (link == LinkRules.Giant) HangOn(who);
            if (link != LinkRules.Dash) return;
            // The dash punch throws him on, and the pet's bolt comes down where he lands.
            Vector3 way = Flat(who.transform.position - p.transform.position);
            way = way.sqrMagnitude > 0.01f ? way.normalized : p.transform.forward;
            LinkSign.Burst(who.ChestPosition, way, f, 1.2f);
            Fling(p, who, way * LinkRules.DashThrow + Vector3.up * LinkRules.DashLift);
            CombatDirector.HitStop(Calm ? 0.03f : 0.08f);
            Jolt(0.4f, 1f, 0.6f, 0.2f);
            PetJoins(p, link, form, who.ChestPosition, who);
        }

        private bool PetJoins(PlayerController p, int link, ArmKind form, Vector3 at, CharacterBase who)
        {
            if (Game.Bonds == null || !Game.Bonds.JoinHandLink(link, GauntletRules.Family(form), at, who)) return false;
            _petLinks[link]++;
            return true;
        }

        // ================================================================== once a frame

        private void TickLinks(PlayerController p, float dt)
        {
            TickAir(p, dt);
            // A link whose enemy died, or that ran out, closes without a word.
            for (int i = 0; i < LinkRules.Count; i++) if (_linkUntil[i] > 0f && !LinkLives(i)) CloseIt(i, false);
            if (p.Combat != null && p.Combat.LinkFlying) FlyOn(p, dt);
        }

        /// <summary>The body goes at its own best speed already (PlayerCombat); what is missing to the speed of the flight comes from here.</summary>
        private void FlyOn(PlayerController p, float dt)
        {
            CharacterBase c = p.Combat.LinkPrey;
            float gap = p.Combat.LinkGap;
            // In the saddle his own body does not walk.
            if (c == null || dt <= 0f || gap <= 0.02f || !p.Controller.enabled) return;
            Vector3 to = Flat(c.ChestPosition - p.transform.position);
            float already = p.Combat.Motion.magnitude, more = Mathf.Min(LinkRules.DashSpeed - already, gap / dt - already);
            if (more <= 0f) return;
            Vector3 step = to.normalized * (more * dt);
            // Never over an edge: where there is no ground within two metres below, he stays on this side.
            if (!Physics.Raycast(p.transform.position + step + to.normalized * 0.5f + Vector3.up * 0.6f, Vector3.down, 2.6f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
            Step(p, step);
        }

        /// <summary>
        /// The fist of a linked dash punch is there. A body that lies or flies is not found by an ordinary blow (it is searched where
        /// he stood), so it is met here.
        /// </summary>
        private void DashArrives(PlayerController p, ArmKind form, MeleeMove m)
        {
            CharacterBase c = p.Combat.LinkPrey;
            if (c == null || !c.IsRagdolled || !Fair(c) || Flat(c.ChestPosition - p.transform.position).magnitude - Girth(c) > m.Range + 0.8f) return;
            Vector3 way = Flat(c.ChestPosition - p.transform.position);
            Hit(p, c, form, GauntletMoves.BaseDamage(form) * m.Damage * LinkRules.DashPower, way.sqrMagnitude > 0.01f ? way.normalized : p.transform.forward, DamageType.Melee, 60f, GauntletHit.Dash);
            p.Combat.LinkMet(c);
        }

        // ================================================================== uppercut: they hang in the air

        /// <summary>His uppercut met these (the new ones begin at from). Whoever it threw up hangs in the air for a moment.</summary>
        internal void Uppercut(PlayerController p, List<CharacterBase> who, int from)
        {
            for (int i = from; i < who.Count; i++)
            {
                if (!(who[i] is NpcController) || !Fair(who[i]) || !LightOne(who[i])) continue;
                AirFoe a = null;
                for (int k = 0; k < _air.Length && a == null; k++) if (_air[k].Who == null) a = _air[k];
                if (a == null) return;
                a.Who = who[i];
                a.From = Time.time;
                a.DropAt = -1f;
                a.Parts.Clear();
            }
        }

        private void TickAir(PlayerController p, float dt)
        {
            for (int i = 0; i < _air.Length; i++)
            {
                AirFoe a = _air[i];
                if (a.Who == null) continue;
                float age = Time.time - a.From;
                Rigidbody hips = a.Who.IsRagdolled ? a.Who.Ragdoll.HipsBody : null;
                // Whoever kept his feet, died, was taken, or has hung long enough is let go.
                if (a.Who.IsDead || age > LinkRules.HangSeconds || (hips == null && age > 0.2f) || (hips != null && hips.isKinematic))
                {
                    LetFall(a);
                    continue;
                }
                if (hips == null) continue;
                if (a.Parts.Count == 0 && !Rises(p, a, hips)) continue;
                if (a.DropAt > 0f && Time.time >= a.DropAt)
                {
                    // The slam comes down: so does he.
                    Push(a, Vector3.down * LinkRules.SlamDrop);
                    LetFall(a);
                    continue;
                }
                Vector3 v = hips.linearVelocity;
                float want = LinkRules.HangSpeed(hips.position.y - a.Ground, a.Top, age), limit = 70f * dt;
                float brake = Mathf.Clamp01(5f * dt);
                Push(a, new Vector3(-v.x * brake, Mathf.Clamp(want - v.y, -limit, limit) - Physics.gravity.y * dt, -v.z * brake));
            }
        }

        /// <summary>He is off his feet: how high may he go here? The first one of them opens the link.</summary>
        private bool Rises(PlayerController p, AirFoe a, Rigidbody hips)
        {
            Vector3 at = hips.position;
            a.Ground = PedManager.Ground(at + Vector3.up * 0.3f).y;
            RaycastHit hit;
            float room = Physics.Raycast(at, Vector3.up, out hit, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : 3f;
            if (room < LinkRules.HangRoom)
            {
                a.Who = null;
                return false;
            }
            a.Top = Mathf.Min(LinkRules.HangHeight, at.y - a.Ground + room - 0.7f);
            a.Who.GetComponentsInChildren(false, a.Parts);
            a.From = Time.time;
            if (!LinkLives(LinkRules.Giant)) OpenIt(p, LinkRules.Giant, a.Who, p.Combat.MoveForm, 0f);
            return a.Parts.Count > 0;
        }

        /// <summary>Every part of his body gets the same push, so he moves as one and his arms and legs still dangle.</summary>
        private static void Push(AirFoe a, Vector3 by)
        {
            for (int i = 0; i < a.Parts.Count; i++) if (a.Parts[i] != null && !a.Parts[i].isKinematic) a.Parts[i].linearVelocity += by;
        }

        private void LetFall(AirFoe a)
        {
            a.Who = null;
            a.Parts.Clear();
        }

        /// <summary>The giant hand reaches for him: he hangs on until its fingers are around him (from then on it carries him, see TickAir).</summary>
        private void HangOn(CharacterBase who)
        {
            for (int i = 0; i < _air.Length; i++) if (_air[i].Who == who) _air[i].From = Mathf.Max(_air[i].From, Time.time - LinkRules.HangSeconds + LinkRules.GiantHold);
        }

        /// <summary>He jumps after them for the slam: when he comes down, they come down.</summary>
        internal void SlamTakes(float after)
        {
            for (int i = 0; i < _air.Length; i++) if (_air[i].Who != null) _air[i].DropAt = Time.time + after;
            if (_linkUntil[LinkRules.Giant] > 0f) CloseIt(LinkRules.Giant, false);
        }

        /// <summary>A linked throw is harder, and with the right hands the pet has its part in it.</summary>
        private void LinkThrow(PlayerController p, HandFlight f)
        {
            f.Power = LinkRules.GiantPower;
            WarFamily hands = GauntletRules.Family(f.Kind);
            if (PetJoins(p, LinkRules.Giant, f.Kind, f.At, f.Who)) f.Pet = (int)hands;
        }

        /// <summary>The thrown one met somebody: the pet's shards splinter there.</summary>
        private void ThrowMeets(PlayerController p, HandFlight f, Vector3 at)
        {
            if (f.Pet == (int)WarFamily.Glass && Game.Bonds != null) Game.Bonds.HandLinkHit(LinkRules.Giant, WarFamily.Glass, at, f.Way);
        }

        /// <summary>His flight is over: the pet holds him down, or its shards burst where he lies.</summary>
        private void ThrowLands(PlayerController p, HandFlight f, Vector3 at)
        {
            if (Game.Bonds != null) Game.Bonds.HandLinkHit(LinkRules.Giant, (WarFamily)f.Pet, at, f.Way);
        }

        // ================================================================== clap: seeds in the ground

        /// <summary>Where the wave of the clap ran, crystal seeds stay in the ground.</summary>
        private void SowSeeds(PlayerController p, ArmKind form, Vector3 ahead, float half, float seconds = LinkRules.SeedSeconds)
        {
            Vector3 feet = p.transform.position;
            WarFamily f = GauntletRules.Family(form);
            int n = LinkRules.Seeds(Calm);
            _seedCount = 0;
            Vector3 middle = Vector3.zero;
            LinkSign.ClearSeeds();
            for (int i = 0; i < n; i++)
            {
                float degrees, metres;
                LinkRules.Seed(i, Calm, half, out degrees, out metres);
                Vector3 way = Quaternion.Euler(0f, degrees, 0f) * ahead, chest = feet + Vector3.up * 0.9f;
                RaycastHit hit;
                // No seed behind a wall, and none over an edge.
                if (Physics.Raycast(chest, way, out hit, metres + 0.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) metres = hit.distance - 0.4f;
                if (metres < 1.2f) continue;
                Vector3 normal, at = BattleFx.Ground(chest + way * metres, out normal);
                if (Mathf.Abs(at.y - feet.y) > 1.6f) continue;
                _seeds[_seedCount++] = at;
                middle += at;
                LinkSign.Sow(at, normal, f, metres / HandMoveRules.ClapSpeed, seconds);
            }
            _seedSown = _seedCount;
            if (_seedCount == 0) return;
            _seedMiddle = middle / _seedCount;
            OpenIt(p, LinkRules.Pound, null, form, LinkRules.SeedFar / HandMoveRules.ClapSpeed);
        }

        /// <summary>He pounds while the seeds lie there: every one of them bursts as the ring reaches it, twice as far as before.</summary>
        private void SeedPound(PlayerController p, ArmKind form, Vector3 front, float from, HandTone tone)
        {
            float plain = HandMoveRules.PoundRadius * CrowdWide, radius = LinkRules.PoundReach(plain);
            HandFx.Pound(front, radius, tone, 1f);
            RingOut(p, form, front, from, radius, HandMoveRules.PoundBlows * LinkRules.PoundPower, HandMove.Pound);
            LinkSign.BurstSeeds(front, RingSpeed, radius);
            Jolt(HordeSystem.InBreach ? 0.8f : 0.65f, 1f, 0.7f, 0.3f);
            CombatDirector.HitStop(Calm ? 0.02f : 0.05f);
            _seedCount = 0;
            TookLink(p, LinkRules.Pound, form, null);
        }

        /// <summary>The places of the last clap's seeds and how many there were (the pet lights them).</summary>
        internal Vector3[] LinkSeeds { get { return _seeds; } }
        internal int LinkSeedCount { get { return _seedSown; } }

        // ================================================================== palm blast: he glows

        /// <summary>The palm blast is on its way to him: from the moment it arrives he glows, and a dash punch flies after him.</summary>
        private void OpenDash(PlayerController p, CharacterBase who, float seconds) { OpenIt(p, LinkRules.Dash, who, _kind, seconds); }

        // ================================================================== for captures and the test player

        private bool _playsLink;

        /// <summary>
        /// Plays one whole link on the nearest enemy, without cost: 0 uppercut into giant hand, 1 clap into ground pound, 2 palm
        /// blast into dash punch. He is set in front of the enemy first. False when he cannot now or nobody is there.
        /// </summary>
        public static bool DebugLink(int link)
        {
            PlayerController p = Game.Player;
            if (Instance == null || link < 0 || link >= LinkRules.Count || Instance._playsLink || !CanUse(p) || p.Combat == null) return false;
            CharacterBase foe = Instance.NearestFoe(p, 40f);
            if (foe == null)
            {
                Log.Info("Links: no enemy within 40 metres.");
                return false;
            }
            Instance.StartCoroutine(Instance.PlayLink(link, foe));
            return true;
        }

        private CharacterBase NearestFoe(PlayerController p, float reach)
        {
            CharacterBase best = null;
            float least = float.MaxValue;
            List<CharacterBase> foes = Foes(p, p.ChestPosition, reach);
            for (int i = 0; i < foes.Count; i++)
            {
                float far = Flat(foes[i].transform.position - p.transform.position).magnitude + (foes[i] is NpcController && LightOne(foes[i]) ? 0f : 20f);
                if (foes[i].IsRagdolled || far >= least) continue;
                least = far;
                best = foes[i];
            }
            return best;
        }

        /// <summary>
        /// Shows only the sign of an open link and keeps it for some seconds, so that it can be looked at from all sides: the hand
        /// goes on flashing, the nearest enemy wears the ring, the seeds of a clap glow. He does nothing.
        /// </summary>
        public static bool DebugLinkSign(int link, float seconds)
        {
            PlayerController p = Game.Player;
            if (Instance == null || p == null || link < 0 || link >= LinkRules.Count) return false;
            CharacterBase foe = Instance.NearestFoe(p, 40f);
            if (foe == null && link != LinkRules.Pound) return false;
            if (link == LinkRules.Pound) Instance.SowSeeds(p, Gauntlets.Main, p.transform.forward, 55f, seconds);
            else Instance.OpenIt(p, link, foe, Gauntlets.Main, 0f);
            Instance._linkUntil[link] = Time.time + seconds;
            LinkSign.Hold(link, seconds);
            return true;
        }

        /// <summary>
        /// Lets the pet do its part of the link of one family at once (0 Ember, 1 Storm, 2 Void, 3 Glass), without his move and
        /// without its rest. For Ember the seeds of a clap are sown first, so that it has something to light.
        /// </summary>
        public static bool DebugPetPart(int family)
        {
            PlayerController p = Game.Player;
            if (Instance == null || p == null || Game.Bonds == null || family < 0 || family > 3) return false;
            CharacterBase foe = Instance.NearestFoe(p, 40f);
            if (foe == null) return false;
            WarFamily f = (WarFamily)family;
            Game.Bonds.RestHandLink();
            if (f == WarFamily.Ember) Instance.SowSeeds(p, Gauntlets.Main, p.transform.forward, 55f);
            if (!Game.Bonds.JoinHandLink(LinkRules.PetLink(f), f, foe.ChestPosition, foe)) return false;
            if (f == WarFamily.Void) Game.Bonds.HandLinkHit(LinkRules.Giant, f, foe.ChestPosition, p.transform.forward);
            return true;
        }

        /// <summary>Puts him in front of the enemy with the camera behind him: a step away for the uppercut and the clap, further for the palm.</summary>
        private static void SetBefore(PlayerController p, CharacterBase foe, int link)
        {
            Vector3 back = Flat(p.transform.position - foe.transform.position);
            back = back.sqrMagnitude > 0.01f ? back.normalized : -foe.transform.forward;
            float away = Girth(foe) + (link == LinkRules.Dash ? 5.5f : link == LinkRules.Pound ? 2.2f : 1.3f);
            p.Teleport(PedManager.Ground(foe.transform.position + back * away + Vector3.up * 1f), MathUtil.YawOf(-back));
            if (Game.Cam != null) Game.Cam.SnapBehindPlayer();
        }

        private IEnumerator PlayLink(int link, CharacterBase foe)
        {
            _playsLink = _free = true;
            PlayerController p = Game.Player;
            p.PutGunAway();
            int was = _linkDone[link];
            float until;
            // Twice at most: an ordinary fighter stands firm through the first attack of a fight, so no uppercut lifts him just then.
            for (int go = 0; go < 2 && !LinkLives(link) && Fair(foe); go++)
            {
                SetBefore(p, foe, link);
                yield return new WaitForSeconds(0.25f);
                until = Time.time + 1.2f;
                HandMove first = LinkRules.First(link);
                while (Time.time < until && !DebugHand((int)first, 0f)) yield return null;
                until = Time.time + 1.6f;
                while (Time.time < until && !LinkLives(link)) yield return null;
            }
            // Long enough to see the sign, short enough to flow.
            yield return new WaitForSeconds(link == LinkRules.Giant ? 0.3f : 0.34f);
            until = Time.time + 1f;
            while (Time.time < until && LinkLives(link) && !p.Combat.DebugLinkPress(link)) yield return null;
            yield return new WaitForSeconds(1.2f);
            Log.Info("Links: " + LinkWords.Names[link] + (_linkDone[link] > was ? " done, " : " did not come off, ") + _linkDone[link] + " in all, with the pet " + _petLinks[link] + ".");
            _playsLink = false;
        }
    }
}
