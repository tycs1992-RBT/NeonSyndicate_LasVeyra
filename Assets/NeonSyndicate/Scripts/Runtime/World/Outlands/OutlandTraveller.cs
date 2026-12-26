using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A stranded traveller beside a broken wagon. The lost pack lies somewhere around the camp (for the second traveller
    /// something has already found it); bring it back and choose: return it whole, or keep the best of it.
    /// </summary>
    public sealed class OutlandTraveller : OutlandActivity
    {
        private LookActor _who;
        private Transform _pack;
        private Blip _mark;
        private bool _have, _called;
        private float _again, _say, _look;
        private int _alive;
        private readonly Queue<string> _lines = new Queue<string>();

        public OutlandTraveller(OutlandSystem sys, OutlandSpot spot) : base(sys, spot) { }

        protected override string Prompt { get { return "Press E to talk to " + Task.Who; } }

        private string Tag { get { return "outland-" + Spot.Id; } }
        private bool First { get { return Task.Nth == 0; } }

        protected override void OnBuild()
        {
            Leave = 190f;
            MeshBuilder b = OutlandLook.Builder();
            Quaternion q = Quaternion.Euler(0f, 62f, 0f), lean = q * Quaternion.Euler(Done ? 0f : 5f, 0f, Done ? 0f : -6f);
            Vector3 cart = new Vector3(-2.9f, Done ? 0f : -0.1f, -1.2f);
            OutlandLook.Wagon(b, cart, lean, First ? OutMat.Linen : OutMat.Red, !Done);
            OutlandLook.Crate(b, new Vector3(0.9f, 0f, -2.2f), 14f, 0.62f);
            OutlandLook.Crate(b, new Vector3(1.6f, 0f, -1.7f), 52f, 0.5f);
            Vector3 lamp = OutlandLook.LampPost(b, new Vector3(2.3f, 0f, -0.4f), -60f, 2.5f);
            OutlandLook.Finish(b, Place, "Wagon");
            OutlandLook.Lamp(Place, lamp, new Color(1f, 0.72f, 0.42f), 9f, 1.7f);
            OutlandLook.Solid(Place, cart + Vector3.up * 1.25f, new Vector3(2f, 2.3f, 4f), q);
            OutlandLook.Solid(Place, new Vector3(1.2f, 0.3f, -2f), new Vector3(1.4f, 0.6f, 1f), Quaternion.identity);
            Interactable talk = Interactable.Create("Talk " + Task.Who, At + Vector3.up * 0.6f, 2.8f, "Press E to talk to " + Task.Who, Talk, Root);
            talk.Condition = () => _who != null && (Running || Done);
            string give = "Press E to give " + Task.Who + " the pack", ask = "Press E to talk to " + Task.Who;
            talk.DynamicPrompt = () => Running && _have ? give : ask;
        }

        protected override void OnTick(float dt, float distance)
        {
            _again -= dt;
            if (_who == null && distance < 110f && _again <= 0f)
            {
                _again = 4f;
                _who = OutlandSystem.Person(LookJob.Stand, At, Spot.Yaw + 180f, Task.Who, Task.Seed, First, null, LookTool.None);
            }
            if (_lines.Count == 0) return;
            _say -= dt;
            if (_say > 0f) return;
            string line = _lines.Dequeue();
            _say = VoicePlayer.Stay(Task.Who, line, 4.6f);
            Say(line);
        }

        private void Say(string line)
        {
            if (Game.Hud != null) Game.Hud.Subtitle(Task.Who, line, 4.6f);
            if (_who != null && _who.Npc != null && _who.Npc.Anim != null) _who.Npc.Anim.Greet();
        }

        protected override void OnBegin()
        {
            _have = false;
            _called = false;
            _lines.Clear();
            _say = 0f;
            if (First)
            {
                _lines.Enqueue("A wheel gone, and my pack with it. It slid off somewhere out there.");
                _lines.Enqueue("My water filters are inside. Bring it to me and I will share what I have.");
            }
            else
            {
                _lines.Enqueue("Do not go loud. My pack fell off, and things made of glass are sitting on it.");
                _lines.Enqueue("There is salt money inside. Bring it to me and you get your part.");
            }
            int spot = MathUtil.Hash(Task.Seed, Sys.Tries++) & 0x7fffffff;
            Vector3 at = OutlandSystem.Ground(Spot.Points[spot % Spot.Points.Length]);
            Pack(at);
            _mark = Blip.Add(BlipKind.Activity, null, at, Tone, "P", "The lost pack", true);
            Objective("Find the lost pack");
        }

        private void Pack(Vector3 at)
        {
            _pack = new GameObject("Lost pack").transform;
            _pack.SetParent(Root, false);
            _pack.SetPositionAndRotation(at, Quaternion.Euler(0f, Task.Seed * 37f, 0f));
            MeshBuilder b = OutlandLook.Builder();
            b.Sphere((int)OutMat.Linen, Vector3.up * 0.34f, new Vector3(0.36f, 0.42f, 0.28f), 8, 12, Quaternion.Euler(0f, 0f, 14f));
            b.Cylinder((int)OutMat.Red, new Vector3(-0.36f, 0.78f, 0f), 0.13f, 0.13f, 0.72f, 10, Quaternion.Euler(0f, 0f, -90f), true);
            for (int i = -1; i <= 1; i += 2) OutlandLook.Rod(b, OutMat.Iron, new Vector3(i * 0.2f, 0.1f, 0.26f), new Vector3(i * 0.18f, 0.75f, 0.2f), 0.025f, 5);
            OutlandLook.Lantern(b, new Vector3(0.52f, 0.2f, 0.1f), 0.3f);
            OutlandLook.Finish(b, _pack, "Pack");
            OutlandLook.Lamp(_pack, new Vector3(0.52f, 0.5f, 0.2f), new Color(1f, 0.72f, 0.42f), 8f, 2.2f);
            OutlandLook.Ring(_pack, Vector3.up * 0.08f, 1.1f, OutlandLook.Shine(Task.Family, 1.6f), true);
            Interactable take = Interactable.Create("Take pack", at + Vector3.up * 0.5f, 2.2f, "Press E to pick up the pack", Take, _pack);
            take.Condition = () => Running && !_have && _alive == 0 && (_called || Task.Pack == 0);
        }

        private void Take()
        {
            _have = true;
            OutlandSounds.Play(OutlandSounds.Clip.Pass, _pack.position, 0.7f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.ItemPickup, 0.6f);
            Object.Destroy(_pack.gameObject);
            _pack = null;
            if (_mark != null) { _mark.Position = At; _mark.Label = Task.Who; }
            Objective("Bring the pack back to " + Task.Who);
        }

        protected override void OnRun(float dt)
        {
            if (Task.Pack == 0 || _have || _pack == null) return;
            _look -= dt;
            if (_look > 0f) return;
            _look = 0.25f;
            if (!_called)
            {
                if (MathUtil.FlatDistance(Game.PlayerPosition, _pack.position) > 27f) return;
                _called = true;
                for (int i = 0; i < Task.Pack; i++) OutlandSystem.Creature(Task.Creature, Tag, _pack.position, i * 120f + 40f, 4.5f, Task.Seed + i, null);
                Objective("Drive the creatures off the pack");
            }
            int alive = Game.Creatures != null ? Game.Creatures.AliveWithTag(Tag) : 0;
            if (alive == 0 && _alive > 0) Objective("Pick up the pack");
            _alive = alive;
        }

        private void Talk()
        {
            if (!Running) { Say(First ? "The wheel holds. I will put in a good word for you on the road." : "Salt keeps, and so does a good name. Thank you."); return; }
            if (!_have) { Say("It cannot be far. Look for the light of my lantern."); return; }
            string what = Task.Count + " " + MaterialDb.NameOf(Task.Material);
            List<OutlandPanel.Choice> c = new List<OutlandPanel.Choice>
            {
                new OutlandPanel.Choice("Give it all back", MathUtil.Money(Task.Money) + ", " + what + ", " + Task.Lumen + " Lumen and a piece of a skill point as thanks.", () => Give(true)),
                new OutlandPanel.Choice("Keep the best of it", MathUtil.Money(Keep) + " for you and nothing else. " + Task.Who + " will notice.", () => Give(false))
            };
            Sys.Panel.Show(Task.Who.ToUpperInvariant(), "The pack is heavy. It was packed with care, and nobody else knows what was inside.", Tone, c);
        }

        private int Keep { get { return Mathf.RoundToInt(Task.Money * 2.2f / 50f) * 50; } }

        private void Give(bool whole)
        {
            if (!Running) return;
            _lines.Clear();
            Say(whole ? (First ? "All of it? You are the first honest face since the last well." : "Every coin is here. Then take your part, and my thanks.")
                      : (First ? "Lighter than I remember. Well. I am alive, that is something." : "I can count, you know. Go on then, before I say it louder."));
            if (whole) Win();
            else Win(Keep, false);
        }

        protected override void OnEnd(bool won)
        {
            if (_mark != null) Blip.Remove(_mark);
            _mark = null;
            if (_pack != null) Object.Destroy(_pack.gameObject);
            _pack = null;
            _alive = 0;
            if (!won && Game.Creatures != null && Task.Pack > 0) Game.Creatures.DespawnTag(Tag);
        }

        protected override void OnRemove() { LookPeople.Remove(_who); }
    }
}
