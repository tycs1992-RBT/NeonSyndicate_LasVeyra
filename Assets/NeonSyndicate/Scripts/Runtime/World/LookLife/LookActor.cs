using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A thing a working person holds.</summary>
    public enum LookTool { None, Broom, Lute, Wrench, Ladle, Staff }

    /// <summary>
    /// Gives an ordinary person a place and something to do there: sit, sweep, cook, play, clap. It poses the body after the
    /// normal animation, looks at and greets the player, talks when asked, and walks back to its place after a scare.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class LookActor : MonoBehaviour
    {
        public NpcController Npc;
        public LookJob Job;
        /// <summary>Where this person belongs and which way it looks there (degrees).</summary>
        public Vector3 Spot;
        public float Yaw;
        /// <summary>Height of the seat for Sit.</summary>
        public float Seat = 0.45f;
        /// <summary>A point to look at when the player is not near (a performer, a fire).</summary>
        public Vector3 Watch;
        public bool Watches;
        /// <summary>True while someone else walks this person (travellers).</summary>
        public bool Led;
        public string Who = "";
        public string[] Lines;
        /// <summary>Called when the player talks to this person; returns true when it said something itself.</summary>
        public System.Func<LookActor, bool> Asked;
        public LookTool Tool;
        private Transform _tool;
        private float _weight, _next, _calm, _greetAt, _talkUntil, _speak, _scaredAt = -1f;
        private int _line, _seed;
        private bool _returning;
        private LookJob _then;
        private bool _change;

        public bool Free { get { return Npc != null && !Npc.IsDead && !Npc.IsRagdolled && (Npc.State == NpcState.Scripted || Npc.State == NpcState.Idle); } }
        /// <summary>True when this person stands at its place and does its job.</summary>
        public bool Home { get { return Free && !Led && !_returning && MathUtil.FlatSqrDistance(transform.position, Spot) < 0.36f; } }

        public void Begin(int seed)
        {
            _seed = seed & 0x7fffffff;
            _next = Time.time + (_seed % 100) * 0.003f;
            _line = _seed % 7;
            _greetAt = Time.time + 2f + _seed % 5;
            _tool = LookLifeProps.Tool(Tool, transform);
        }

        /// <summary>Goes over to another job: the old pose fades out first, then the new one fades in.</summary>
        public void Do(LookJob job)
        {
            if ((_change ? _then : Job) == job) return;
            _then = job;
            _change = true;
        }

        /// <summary>Sends this person to a new place; it walks there and goes on with its job.</summary>
        public void Go(Vector3 spot, float yaw)
        {
            Spot = spot;
            Yaw = yaw;
            _calm = 0f;
            _next = 0f;
        }

        /// <summary>Says a line now, with the hands moving.</summary>
        public void Say(string line, float seconds)
        {
            if (Game.Hud != null) Game.Hud.Subtitle(Who, line, seconds);
            // The hands move as long as the words last.
            _talkUntil = Time.time + Mathf.Max(Mathf.Min(seconds, 3.5f), VoicePlayer.Stay(Who, line, 0f));
        }

        /// <summary>The player asked: a special answer first, else the next of the usual lines.</summary>
        public void Talk()
        {
            if (!Free) return;
            if (Asked != null && Asked(this)) return;
            if (Lines == null || Lines.Length == 0) return;
            Say(Lines[_line % Lines.Length], 4.5f);
            _line++;
        }

        private void Update()
        {
            if (Npc == null || Npc.IsDead) return;
            if (Time.time >= _next)
            {
                _next = Time.time + 0.25f;
                Think();
            }
            bool home = Home;
            if (home) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, Yaw, 0f), Time.deltaTime * 240f);
            bool faces = home && Quaternion.Angle(transform.rotation, Quaternion.Euler(0f, Yaw, 0f)) < 12f;
            if (_change && _weight <= 0.01f) { Job = _then; _change = false; }
            bool works = faces && !_change && Job != LookJob.Walk;
            _weight = Mathf.MoveTowards(_weight, works ? 1f : 0f, Time.deltaTime * (works ? 1.8f : _change ? 3f : 5f));
            // The last step: walking ends a little before the place, so the feet slide the rest slowly.
            if (home && !_change)
            {
                Vector3 p = transform.position, to = new Vector3(Spot.x, p.y, Spot.z);
                if ((to - p).sqrMagnitude > 0.0004f) transform.position = Vector3.MoveTowards(p, to, Time.deltaTime * 0.5f);
            }
            _speak = Mathf.MoveTowards(_speak, Time.time < _talkUntil ? 1f : 0f, Time.deltaTime * 3f);
        }

        private void Think()
        {
            if (Npc.IsRagdolled) return;
            bool scared = Npc.State == NpcState.Flee || Npc.State == NpcState.Cower || Npc.State == NpcState.HandsUp || Npc.State == NpcState.Phone;
            if (!scared) _scaredAt = -1f;
            else if (_scaredAt < 0f) _scaredAt = Time.time;
            if (scared)
            {
                _calm = Time.time + 3f;
                _returning = true;
                // A person with a tag would stay on the ground for ever; it gets up again when nothing more happens.
                if (Npc.State == NpcState.Cower && Time.time - _scaredAt > 9f) Npc.SetState(NpcState.Wander);
            }
            else if (Led && Npc.State != NpcState.Scripted)
            {
                if (Time.time > _calm) Arrived(Npc);
            }
            else if (!Led && Time.time > _calm && MathUtil.FlatSqrDistance(transform.position, Spot) > 0.3f)
            {
                _returning = true;
                // A walk ends 0.77 m before its goal, so the goal lies that much behind the place.
                Vector3 way = MathUtil.Flat(Spot - transform.position);
                Npc.MoveTo(Spot + way.normalized * 0.7f, way.sqrMagnitude > 900f, Arrived);
                _calm = Time.time + 4f;
            }
            else if (_returning && Npc.State != NpcState.Scripted && !Led) Arrived(Npc);
            if (Npc.Anim == null || Game.Player == null) return;
            Vector3 to = Game.Player.transform.position - transform.position;
            float d = MathUtil.Flat(to).magnitude;
            bool ahead = Vector3.Dot(MathUtil.Flat(to), transform.forward) > d * -0.1f && Mathf.Abs(to.y) < 2.5f;
            bool looks = !scared && ahead && d < 7f && Job != LookJob.Repair;
            Npc.Anim.HeadLook = looks || (Watches && !scared);
            Npc.Anim.LookTarget = looks ? Game.Player.HeadPosition : Watch;
            if (looks && d < 5.5f && Time.time > _greetAt && Job != LookJob.Play && Job != LookJob.Dance && !Game.Player.InVehicle)
            {
                _greetAt = Time.time + 75f + _seed % 40;
                Npc.Anim.Greet();
            }
        }

        private void Arrived(NpcController n)
        {
            _returning = false;
            if (n != null && !n.IsDead) n.SetState(NpcState.Scripted);
        }

        private void LateUpdate()
        {
            if (_tool != null) _tool.gameObject.SetActive(Npc != null && !Npc.IsDead && !Npc.IsRagdolled && (_weight > 0.3f || Tool == LookTool.Staff));
            if (Npc == null || Npc.Rig == null || Npc.Rig.Bones == null || Npc.IsDead || Npc.IsRagdolled || GameTime.Paused) return;
            HumanoidRig rig = Npc.Rig;
            float t = Time.time;
            if (_weight > 0.001f && Job != LookJob.Stand)
            {
                LookPose p = LookActorPose.Solve(Job, t, Seat / Mathf.Max(0.5f, rig.Scale), _seed);
                Apply(rig, p, Mathf.SmoothStep(0f, 1f, _weight), Npc.Anim != null && Npc.Anim.Greeting);
            }
            if (_speak > 0.001f && Job != LookJob.Play && Job != LookJob.Dance && (Npc.Anim == null || !Npc.Anim.Greeting))
            {
                LookPose s = LookActorPose.Solve(LookJob.Talk, t, Seat, _seed);
                Arm(rig, 8, 9, s.UpR, s.ForeR, _speak);
            }
            LookLifeProps.Hold(Tool, _tool, rig, transform);
        }

        internal static void Apply(HumanoidRig rig, LookPose p, float w, bool waving)
        {
            Transform[] b = rig.Bones;
            if (p.Legs)
            {
                rig.Hips.localPosition = Vector3.Lerp(rig.Hips.localPosition, p.Hips * rig.Scale, w);
                Turn(b[0], p.HipsTurn, w);
                Turn(b[11], p.ThighL, w);
                Turn(b[12], p.ShinL, w);
                Turn(b[13], p.FootL, w);
                Turn(b[14], p.ThighR, w);
                Turn(b[15], p.ShinR, w);
                Turn(b[16], p.FootR, w);
            }
            if (p.Trunk)
            {
                Turn(b[1], p.Spine, w);
                Turn(b[2], p.Chest, w);
            }
            if (!p.Arms) return;
            Arm(rig, 5, 6, p.UpL, p.ForeL, w);
            if (!waving) Arm(rig, 8, 9, p.UpR, p.ForeR, w);
        }

        private static void Arm(HumanoidRig rig, int upper, int fore, Vector3 up, Vector3 fo, float w)
        {
            Turn(rig.Bones[upper], CastGestures04E.UpperArm(up, fo), w);
            Turn(rig.Bones[fore], CastGestures04E.Forearm(CastGestures04E.Elbow(up, fo)), w);
        }

        private static void Turn(Transform bone, Quaternion to, float w)
        {
            if (bone != null) bone.localRotation = w >= 0.999f ? to : Quaternion.Slerp(bone.localRotation, to, w);
        }
    }
}
