using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The four rite stones of the Veyari and the rite that makes a pet grow. A stone stands in the land of each crystal
    /// (WorldObjectPlanner.Stones); any pet may use any stone. He lays his hand on it, light runs from both his palms into the
    /// cocoon that closes round the pet, the camera goes round once, the cocoon breaks and the new shape stands there with
    /// its new title. The stage changes only when the cocoon breaks, so a rite that is broken off costs nothing. In Free Roam
    /// a stone asks for no deeds. Times and places stand in RiteRules.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>One stone in the world.</summary>
        private sealed class RiteStone
        {
            public RiteStoneSpot Spot;
            public GameObject Go;
            public Collider Block;
            public Blip Mark;
            public float Share = -1f;

            public Vector3 World(Vector3 local) { return Spot.At + Quaternion.Euler(0f, Spot.Yaw, 0f) * local; }
        }

        private const float StoneSight = 380f, StoneAsleep = 0f, StoneCalls = 0.35f;

        private readonly List<RiteStone> _stones = new List<RiteStone>(4);
        private float _stoneScan;

        private RiteStone _riteAt;
        private CompanionRecord _riteFor;
        private int _riteTo, _riteBeat;
        private float _riteT, _riteTall, _riteLift;
        private readonly float[] _riteCrane = new float[RiteRules.CraneCount];
        private PetSize _riteSize;
        private readonly BeamLook[] _riteBeams = new BeamLook[2];
        private float _riteGrownAt;
        private bool _riteGrown, _riteTitled, _riteControls, _riteOwed, _riteHidden;
        private WarFamily _riteHeart;

        /// <summary>True while a pet grows at a stone.</summary>
        public bool RiteOn { get { return _riteAt != null; } }

        /// <summary>Seconds since the rite began (0 when there is none).</summary>
        public float RiteTime { get { return _riteAt != null ? _riteT : 0f; } }

        public int StoneCount { get { return _stones.Count; } }

        // ------------------------------------------------------------------ the stones

        /// <summary>Builds the stones (one in a frame), shows them when he is near and lets them glow when his pet is ready.</summary>
        private void TickStones()
        {
            if (Game.State != GameState.Playing || Game.Player == null) return;
            IReadOnlyList<RiteStoneSpot> plan = WorldObjects.RiteStones;
            if (plan != null && _stones.Count < plan.Count)
            {
                _stones.Add(MakeStone(plan[_stones.Count], _stones.Count));
                return;
            }
            if (Time.unscaledTime < _stoneScan || _stones.Count == 0) return;
            _stoneScan = Time.unscaledTime + 0.4f;
            CompanionRecord r = Active;
            bool calls = r != null && _loan == null && MayGrow(r), ready = calls && ReadyToGrow(r);
            Vector3 at = Game.Player.transform.position;
            for (int i = 0; i < _stones.Count; i++)
            {
                RiteStone s = _stones[i];
                if (s.Go == null) continue;
                bool near = (s.Spot.At - at).sqrMagnitude < StoneSight * StoneSight;
                if (s.Go.activeSelf != near) s.Go.SetActive(near);
                float share = s == _riteAt ? 1f : calls ? StoneCalls : StoneAsleep;
                if (s.Mark != null) s.Mark.EdgeClamp = ready;
                if (!near || Mathf.Approximately(share, s.Share)) continue;
                s.Share = share;
                RiteStoneLook.Wake(s.Go, share);
            }
        }

        private RiteStone MakeStone(RiteStoneSpot spot, int number)
        {
            RiteStone s = new RiteStone { Spot = spot };
            try
            {
                Quaternion turn = Quaternion.Euler(0f, spot.Yaw, 0f);
                s.Go = RiteStoneLook.Build(transform, spot.Family, 71 + number * 13);
                s.Go.transform.SetPositionAndRotation(spot.At, turn);
                GameObject block = new GameObject("Rite stone block");
                block.layer = Layers.World;
                block.transform.SetParent(s.Go.transform, false);
                CapsuleCollider c = block.AddComponent<CapsuleCollider>();
                c.radius = 0.72f;
                c.height = 4.4f;
                c.center = Vector3.up * 2f;
                s.Block = c;
                Interactable use = Interactable.Create("Rite stone " + spot.Family, s.World(new Vector3(0f, 0.4f, RiteRules.HandStand)), 2.3f, "Veyari stone", delegate { UseStone(s); }, s.Go.transform);
                use.HeightTolerance = 2.4f;
                use.Condition = delegate { return !RiteOn && !CombatDirector.InCombat && !UnleashOn; };
                use.DynamicPrompt = delegate { return StonePrompt(); };
                s.Mark = Blip.Add(BlipKind.Activity, null, spot.At, PetHeartRules.Crystal(spot.Family), "S", "Veyari stone (" + PetHeartRules.Title(spot.Family) + "): a pet grows here", false);
            }
            catch (System.Exception e) { Log.Exception("Bonds: rite stone " + spot.Family, e); }
            return s;
        }

        private string StonePrompt()
        {
            CompanionRecord r = Active;
            if (r == null || _loan != null) return "Veyari stone";
            return MayGrow(r) ? "Lay your hand on the stone: " + NameOf(r) + " grows up" : "Veyari stone";
        }

        /// <summary>True when a stone would let this pet grow now. In Free Roam it asks for no deeds.</summary>
        private static bool MayGrow(CompanionRecord r)
        {
            if (r == null || StageOf(r) >= PetStageRules.Master) return false;
            return (Game.Root != null && Game.Root.FreeRoam) || ReadyToGrow(r);
        }

        private void UseStone(RiteStone s)
        {
            string why;
            if (!StartRite(s, out why)) Say(why, 6f, false);
        }

        /// <summary>The number of the nearest stone, or -1.</summary>
        public int NearestStone(Vector3 from)
        {
            int best = -1;
            for (int i = 0; i < _stones.Count; i++)
                if (best < 0 || (_stones[i].Spot.At - from).sqrMagnitude < (_stones[best].Spot.At - from).sqrMagnitude) best = i;
            return best;
        }

        /// <summary>Sets the way to the nearest stone on the map. The message says how far it is.</summary>
        public bool MarkStone(out string message)
        {
            int i = Game.Player != null ? NearestStone(Game.Player.transform.position) : -1;
            if (i < 0 || Game.Gps == null)
            {
                message = "The stones are not standing yet.";
                return false;
            }
            RiteStoneSpot s = _stones[i].Spot;
            Game.Gps.SetWaypoint(s.At);
            message = "Marked: the " + PetHeartRules.Title(s.Family) + " stone, " + Mathf.RoundToInt(MathUtil.FlatDistance(s.At, Game.Player.transform.position)) + " m away.";
            return true;
        }

        /// <summary>Free Roam only: sets him down before the nearest stone, his pet beside him.</summary>
        public bool GoToStone(int number, out string message)
        {
            PlayerController pl = Game.Player;
            if (number < 0 || number >= _stones.Count || pl == null || Game.Root == null || !Game.Root.FreeRoam || pl.InVehicle || RiteOn)
            {
                message = pl != null && pl.InVehicle ? "Step down first." : "Not now.";
                return false;
            }
            RiteStone s = _stones[number];
            pl.Teleport(s.World(new Vector3(0.6f, 0.05f, 5.5f)), s.Spot.Yaw + 180f);
            if (Game.Cam != null)
            {
                Game.Cam.Yaw = s.Spot.Yaw + 180f;
                Game.Cam.Pitch = 6f;
            }
            _placeRetry = 0f;
            if (_body != null && !_folded && Active != null) PlaceBesidePlayer(Active, false);
            message = "The " + PetHeartRules.Title(s.Spot.Family) + " stone. Lay your hand on it.";
            return true;
        }

        // ------------------------------------------------------------------ the rite

        /// <summary>Begins the rite at a stone by its number (debug page, pictures).</summary>
        public bool BeginRite(int number, out string message)
        {
            message = "There is no such stone.";
            return number >= 0 && number < _stones.Count && StartRite(_stones[number], out message);
        }

        /// <summary>Why no rite can begin now, or "".</summary>
        private string RiteProblem(CompanionRecord r, PlayerController pl)
        {
            if (RiteOn) return "The rite is under way.";
            if (r == null || _loan != null) return "The stone is silent. It waits for a pet at your side.";
            if (StageOf(r) >= PetStageRules.Master) return NameOf(r) + " is a master. The stone has nothing more to give.";
            if (!MayGrow(r)) return NameOf(r) + " is not ready yet. Missing: " + MissingToGrow(r) + ".";
            if (CombatDirector.InCombat) return "Not during a fight.";
            if (pl == null || pl.IsDead || pl.InVehicle || pl.IsRagdolled || _formOn || UnleashOn || _rescue != null) return "Not now.";
            if (r.State == (int)CompanionState.Downed) return NameOf(r) + " has to get back on its feet first.";
            if (_body == null || r.State == (int)CompanionState.Resting || r.State == (int)CompanionState.Fused) return "Call " + NameOf(r) + " to your side first.";
            return "";
        }

        private bool StartRite(RiteStone s, out string message)
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            message = RiteProblem(r, pl);
            if (message.Length > 0) return false;
            EndAssist();
            EndBrace(false);
            if (_folded) Unfolded();
            _body.StopLeap();
            _body.ClearAction();
            _body.FightSet = false;
            int stage = StageOf(r);
            _riteAt = s;
            _riteFor = r;
            _riteTo = PetStageRules.Limit(stage + 1);
            _riteTall = PetStageRules.BodyHeight(r.Archetype, _riteTo);
            _riteSize = PetStageRules.Size(r.Archetype, _riteTo);
            CompanionProfile grown = PetStageProfile.For(CompanionArchetypes.Get(r.Archetype), _riteTo);
            _riteLift = grown != null && grown.HoverHeight > 0f ? grown.HoverHeight : 0f;
            _riteHeart = HeartOf(r);
            _riteT = 0f;
            _riteBeat = 0;
            _riteGrown = _riteTitled = _riteHidden = false;
            r.State = (int)CompanionState.Following;
            if (s.Block != null) s.Block.enabled = false;
            if (!_riteOwed) _riteControls = pl.ControlsEnabled;
            _riteOwed = false;
            pl.ControlsEnabled = false;
            pl.Health.Invulnerable = true;
            pl.Teleport(s.World(new Vector3(0f, 0.05f, RiteRules.HandStand)), s.Spot.Yaw + 180f);
            // It stands on its place and looks at him.
            Vector3 place = RitePlace();
            _revealT = -1f;
            _body.SetHidden(false);
            _body.SetDissolve(0f);
            _body.Mode = CompanionMode.Wait;
            _body.WaitPoint = place;
            _body.Teleport(place, s.Spot.Yaw + 180f);
            _body.SetLook(pl.HeadPosition);
            RiteStoneLook.Wake(s.Go, 1f);
            s.Share = 1f;
            PetRiteFx.Play(place, _riteHeart, PetStageRules.BodyHeight(r.Archetype, stage), _riteTall, PetStageRules.RiteSeconds, null, null, Quaternion.Euler(0f, s.Spot.Yaw, 0f) * RiteRules.Dir(RiteRules.CameraTurn(2.4f)));
            PetTitle.Bars(true);
            BattleSounds.Play(BattleSounds.Clip.WardUp, _riteHeart, s.World(new Vector3(0f, RiteRules.HollowHigh, RiteRules.HollowDeep)), 0.9f, 0.7f);
            RiteLookAhead();
            RiteCamera(true);
            Log.Info("Bonds: the rite of " + NameOf(r) + " begins at the " + s.Spot.Family + " stone (" + PetStageRules.Word(stage) + " to " + PetStageRules.Word(_riteTo) + ").");
            return true;
        }

        private Vector3 RitePlace() { return _riteAt.World(new Vector3(0f, 0f, RiteRules.Place(_riteTall))); }

        /// <summary>One frame of the rite: his hands, the light, the moment the cocoon breaks, the title and the camera.</summary>
        private void TickRite(float dt)
        {
            PlayerController pl = Game.Player;
            if (_riteOwed)
            {
                // Given back one frame late, so that the last press of the scene does nothing else.
                _riteOwed = false;
                if (pl != null) pl.ControlsEnabled = _riteControls;
            }
            if (!RiteOn) return;
            bool on = Game.State == GameState.Playing || Game.State == GameState.Paused;
            if (!on || pl == null || pl.IsDead || pl.InVehicle || _body == null || Active != _riteFor)
            {
                EndRite(false);
                return;
            }
            if (dt <= 0f) return;
            _riteT += dt;
            float t = _riteT;
            RiteHands(pl, t, dt);
            if (!_riteHidden && !_riteGrown && t >= RiteRules.Closed)
            {
                // Closed: nothing of the old shape may look out of the cocoon.
                _riteHidden = true;
                _body.SetHidden(true);
            }
            if (!_riteGrown && t >= RiteRules.Break && OrderBody(_riteFor, _riteTo, _riteFor.Specialization ?? "")) RiteBreaks(pl);
            if (_riteGrown && !_riteTitled && t >= RiteRules.TitleAt)
            {
                _riteTitled = true;
                PetTitle.Show(StageTitle(_riteFor), NameOf(_riteFor) + " is now a " + PetStageRules.Word(_riteTo).ToLowerInvariant() + ".", PetHeartRules.Ink(_riteHeart), RiteRules.TitleFor, true);
                PetSounds.Play2D(PetSounds.Clip.LinkFull, 0.9f, 0.9f);
            }
            RiteCamera(false);
            if (t >= PetStageRules.RiteSeconds && (_riteGrown || t > PetStageRules.RiteSeconds + 6f)) EndRite(true);
        }

        /// <summary>
        /// The body during the rite: it waits on its place and shrinks into the light as the cocoon closes; the new shape grows out
        /// of the light. The next shape is made meanwhile.
        /// </summary>
        private void RiteBody()
        {
            _body.Mode = CompanionMode.Wait;
            _body.WaitPoint = RitePlace();
            if (!_riteGrown) OrderBody(_riteFor, _riteTo, _riteFor.Specialization ?? "");
            _body.SetDissolve(_riteGrown ? RiteRules.InLight(Mathf.Max(RiteRules.Break, RiteRules.Break + _riteT - _riteGrownAt)) : RiteRules.InLight(Mathf.Min(_riteT, RiteRules.Break - 0.01f)));
        }

        /// <summary>The cocoon breaks: the new shape stands there and rears, and he stands beside it.</summary>
        private void RiteBreaks(PlayerController pl)
        {
            _riteGrown = true;
            _riteGrownAt = _riteT;
            RiteStone s = _riteAt;
            Vector3 place = RitePlace();
            _body.Teleport(place, s.Spot.Yaw + RiteRules.Heading);
            GrowTo(_riteFor, _riteTo);
            BuildBody(_riteFor, _riteTo, _riteFor.Specialization ?? "");
            _revealT = -1f;
            _body.SetHidden(false);
            _body.SetDissolve(RiteRules.ShrinkShare);
            _body.Mode = CompanionMode.Wait;
            _body.WaitPoint = place;
            _body.PlayAction(CreatureAction.Charge, 2.6f, 0.45f, 0.9f, null);
            _body.Glow(3f);
            RiteBeams(false, place, 0f);
            Vector3 beside = s.World(RiteRules.Beside(_riteTall, _riteSize, PetStageRules.HalfWidth(_riteTo)));
            Vector3 head = s.World(new Vector3(0f, 0f, RiteRules.Place(_riteTall)) + RiteRules.Dir(RiteRules.Heading) * (_riteSize.Front * 0.7f));
            RaycastHit floor;
            if (Physics.Raycast(beside + Vector3.up * 1.6f, Vector3.down, out floor, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) beside = floor.point;
            pl.Teleport(beside + Vector3.up * 0.02f, MathUtil.YawOf(MathUtil.Flat(head - beside)));
            _body.SetLook(pl.HeadPosition);
            RiteStoneLook.Beam(s.Go, 2.8f);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, _riteHeart, place + Vector3.up, 1f, 0.8f);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            Pad.Rumble(0.7f, 0.8f, 0.4f);
        }

        /// <summary>His hands: the right palm on the stone, then both palms toward the pet, and the light that runs from them.</summary>
        private void RiteHands(PlayerController pl, float t, float dt)
        {
            HumanoidPose pose = pl.Anim != null ? pl.Anim.Pose : null;
            RiteStone s = _riteAt;
            Vector3 middle = RitePlace() + Vector3.up * Mathf.Min(1.35f, 0.45f * _riteTall + 0.55f);
            if (t < RiteRules.HandOff)
            {
                float lift = s.Spot.Family == WarFamily.Void ? 0.3f : 0f;
                Vector3 hollow = s.World(new Vector3(0f, RiteRules.HollowHigh + lift, RiteRules.HollowDeep));
                SetHands(pose, hollow, 4, HandShape.Palm);
                if (_riteBeat == 0 && t > 0.35f)
                {
                    _riteBeat = 1;
                    BattleFx.Cable(_riteHeart, hollow, _body.ChestPosition, 0.9f);
                }
                return;
            }
            if (_riteGrown || t >= RiteRules.Break)
            {
                SetHands(pose, middle, 0, HandShape.Count);
                return;
            }
            // He turns round to his pet.
            float turn = Mathf.Clamp01((t - RiteRules.HandOff) / (RiteRules.Palms - RiteRules.HandOff));
            if (turn < 1f || _riteBeat == 1)
            {
                pl.Teleport(pl.transform.position, s.Spot.Yaw + 180f + 180f * Mathf.SmoothStep(0f, 1f, turn));
                SetHands(pose, middle, 0, HandShape.Count);
                if (turn >= 1f) _riteBeat = 2;
                return;
            }
            SetHands(pose, middle, 2, HandShape.Spread);
            RiteBeams(t > RiteRules.Palms + 0.2f && t < RiteRules.Break - 0.1f, middle, t);
        }

        /// <summary>The light that runs from both his palms into the cocoon. It swells with every beat.</summary>
        private void RiteBeams(bool on, Vector3 middle, float t)
        {
            PlayerController pl = Game.Player;
            if (!on || pl == null || pl.Rig == null || pl.Rig.HandR == null || pl.Rig.HandL == null)
            {
                for (int i = 0; i < 2; i++) if (_riteBeams[i] != null) _riteBeams[i].Off();
                if (!on) _riteBeams[0] = _riteBeams[1] = null;
                return;
            }
            float beat = 0f;
            for (int i = 0; i < 3; i++) beat = Mathf.Max(beat, 1f - Mathf.Clamp01(Mathf.Abs(t - (3.55f + i)) / 0.3f));
            float wide = (0.05f + 0.02f * (t - RiteRules.Palms)) * (1f + 0.9f * beat);
            for (int i = 0; i < 2; i++)
            {
                if (_riteBeams[i] == null) _riteBeams[i] = BattleFx.Beam(_riteHeart);
                Vector3 hand = i == 0 ? pl.Rig.HandR.position : pl.Rig.HandL.position, way = (middle - hand).normalized;
                _riteBeams[i].Set(hand + way * 0.14f, middle - way * (RiteRules.Cocoon(_riteTall) * 0.66f) + Vector3.up * (i == 0 ? 0.12f : -0.12f), wide);
            }
        }

        private static void SetHands(HumanoidPose pose, Vector3 at, int kind, HandShape shape)
        {
            if (pose == null) return;
            pose.HandGoal = at;
            pose.HandGoalKind = kind;
            pose.HandGoalShape = shape;
        }

        /// <summary>
        /// Once, at the start: how far the camera has to rise at every step of its way so that no rock or wall before it hides the
        /// pet. Only the nearer half of the view counts, a standing stone beside the cocoon may stay in the picture.
        /// </summary>
        private void RiteLookAhead()
        {
            for (int i = 0; i < _riteCrane.Length; i++)
            {
                float t = i * RiteRules.CraneStep;
                _riteCrane[i] = 0f;
                if (t < RiteRules.Cut) continue;
                Vector3 at = _riteAt.World(RiteRules.Camera(t, _riteTall, _riteSize, _riteLift)), look = _riteAt.World(RiteRules.CameraLook(t, _riteTall, _riteSize, _riteLift));
                float up = 0f;
                while (up < RiteRules.CraneMost && !RiteClear(at + Vector3.up * up, look)) up += 0.5f;
                _riteCrane[i] = Mathf.Min(up, RiteRules.CraneMost);
            }
        }

        private static bool RiteClear(Vector3 at, Vector3 look)
        {
            const float Room = 0.45f;
            Vector3 way = look - at;
            RaycastHit hit;
            return !Physics.CheckSphere(at, Room, Layers.WorldMask, QueryTriggerInteraction.Ignore) &&
                   !Physics.SphereCast(at, 0.35f, way.normalized, out hit, way.magnitude * 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// The camera stands exactly where RiteRules says in every frame. (The scene camera follows its target softly, which would
        /// cut the round short.)
        /// </summary>
        private void RiteCamera(bool cut)
        {
            PlayerCamera cam = Game.Cam;
            if (cam == null || _riteAt == null) return;
            Vector3 at = _riteAt.World(RiteRules.Camera(_riteT, _riteTall, _riteSize, _riteLift)), look = _riteAt.World(RiteRules.CameraLook(_riteT, _riteTall, _riteSize, _riteLift));
            RaycastHit hit;
            at.y += RiteRules.Crane(_riteCrane, _riteT);
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out hit, 8f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at.y = Mathf.Max(at.y, hit.point.y + 0.35f);
            float lens = RiteRules.CameraLens(_riteT, _riteSize);
            cam.SetCinematic(at, look, lens);
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation((look - at).normalized, Vector3.up));
            if (cam.Cam != null && (cut || Mathf.Abs(cam.Cam.fieldOfView - lens) > 4f)) cam.Cam.fieldOfView = lens;
        }

        /// <summary>Gives everything back. A rite that was broken off before the cocoon broke has changed nothing.</summary>
        private void EndRite(bool done)
        {
            if (_riteAt == null) return;
            RiteStone s = _riteAt;
            PlayerController pl = Game.Player;
            _riteAt = null;
            if (s.Block != null) s.Block.enabled = true;
            s.Share = -1f;
            if (pl != null)
            {
                _riteOwed = true;
                // Not what it was before: a ward that ran out during the rite would never end.
                pl.Health.Invulnerable = Game.Root != null && Game.Root.GodMode;
                if (pl.Anim != null) SetHands(pl.Anim.Pose, pl.transform.position, 0, HandShape.Count);
            }
            RiteBeams(false, s.Spot.At, 0f);
            PetTitle.Bars(false);
            if (!done)
            {
                PetRiteFx.Cancel();
                PetTitle.Hide();
            }
            if (Game.Cam != null && Game.Cam.InCinematic)
            {
                Game.Cam.ClearCinematic();
                // The view goes on toward the new shape.
                if (done && _body != null && pl != null)
                {
                    Game.Cam.Yaw = MathUtil.YawOf(MathUtil.Flat(_body.transform.position - pl.transform.position)) + 24f;
                    Game.Cam.Pitch = 4f;
                }
            }
            if (_body != null)
            {
                _body.SetHidden(false);
                _body.SetDissolve(0f);
                _body.ClearLook();
                _body.Mode = CompanionMode.Follow;
                _unfoldLock = Time.time + 2f;
            }
            if (!_riteGrown) return;
            _autosaveWanted = true;
            MoveBook.Used("pet.grow");
        }

        private void ClearRite()
        {
            EndRite(false);
            _riteFor = null;
        }
    }
}
