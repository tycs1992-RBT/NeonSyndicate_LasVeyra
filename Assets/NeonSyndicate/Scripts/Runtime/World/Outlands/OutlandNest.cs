using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A nest to clear: a ring of bones and glowing eggs. Touching it wakes the pack; when most of it is gone, the champion
    /// with its own name comes. Leaving or falling ends the try, and the nest is whole again for the next one.
    /// </summary>
    public sealed class OutlandNest : OutlandActivity
    {
        private readonly List<CharacterBase> _pack = new List<CharacterBase>();
        private CharacterBase _champion;
        private bool _called;
        private float _look;
        private int _killed;

        public OutlandNest(OutlandSystem sys, OutlandSpot spot) : base(sys, spot) { }

        protected override string Prompt { get { return "Press E to break the nest open"; } }

        private string Tag { get { return "outland-" + Spot.Id; } }

        protected override void OnBuild()
        {
            Leave = 85f;
            MeshBuilder b = OutlandLook.Builder();
            for (int i = 0; i < 11; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 32.7f, 0f) * Vector3.forward, foot = way * (1.75f + 0.25f * MathUtil.Hash01(i, Task.Seed));
                float tall = 0.75f + 0.75f * MathUtil.Hash01(i, 3);
                OutlandLook.Rod(b, OutMat.Wood, foot - Vector3.up * 0.1f, foot * 0.86f + Vector3.up * tall, 0.075f, 5);
                OutlandLook.Rod(b, OutMat.Wood, foot * 0.95f + Vector3.up * 0.2f, Quaternion.Euler(0f, 36f, 0f) * foot * 0.95f + Vector3.up * 0.34f, 0.055f, 5);
            }
            b.Sphere((int)OutMat.Rock, Vector3.up * 0.02f, new Vector3(1.75f, 0.24f, 1.75f), 6, 14, Quaternion.identity);
            OutlandLook.Finish(b, Place, "Nest");
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = Place.TransformPoint(Quaternion.Euler(0f, i * 90f + 20f, 0f) * Vector3.forward * 0.72f);
                OutlandLook.Crystal(Root, at + Vector3.up * 0.08f, 0.62f + 0.12f * i, i * 71f, Task.Family, i, true);
            }
            OutlandLook.Lamp(Place, Vector3.up * 0.9f, Tone, 7f, 1.4f);
        }

        protected override void OnBegin()
        {
            _called = false;
            _killed = 0;
            _pack.Clear();
            LocalQuiet.AcquireAdmission(Tag, At, 70f);
            for (int i = 0; i < Task.Pack; i++)
            {
                CharacterBase c = Call(Task.Creature, i * 360f / Task.Pack + 30f, 15f, false);
                if (c != null) _pack.Add(c);
            }
            if (_pack.Count == 0) { Fail("The nest is empty right now. Come back in a moment."); return; }
            if (Game.Fx != null) Game.Fx.RockBurst(At + Vector3.up * 0.4f, Tone, OutlandLook.Calm ? 5 : 16, 2f);
            Objective("Clear the nest");
            Counter("NEST", 0, _pack.Count + 1);
        }

        /// <summary>One creature on free ground around the nest.</summary>
        private CharacterBase Call(string species, float degrees, float far, bool champion)
        {
            return OutlandSystem.Creature(species, Tag, At, degrees, far, Task.Seed + (int)degrees, champion ? Task.ChampionName : null);
        }

        protected override void OnRun(float dt)
        {
            _look -= dt;
            if (_look > 0f) return;
            _look = 0.25f;
            int alive = 0;
            for (int i = 0; i < _pack.Count; i++) if (_pack[i] != null && !_pack[i].IsDead) alive++;
            int killed = _pack.Count - alive;
            if (!_called && alive <= 1)
            {
                _called = true;
                _champion = Call(Task.Champion, MathUtil.YawOf(At - Game.PlayerPosition), 17f, true);
                if (_champion == null) _champion = Call(Task.Champion, 200f, 9f, true);
                if (_champion != null)
                {
                    if (Game.Hud != null) Game.Hud.Banner(Task.ChampionName.ToUpperInvariant(), "The nest belongs to this one", Tone, 3.5f);
                    if (Game.Fx != null) Game.Fx.Flash(_champion.transform.position + Vector3.up * 1.5f, Tone, 5f, 14f, 0.7f);
                    OutlandSounds.Play(OutlandSounds.Clip.Charge, _champion.transform.position, 0.9f, 0.7f, 140f);
                    Objective("Beat " + Task.ChampionName);
                }
            }
            if (_called && _champion != null && _champion.IsDead) killed++;
            if (killed != _killed)
            {
                _killed = killed;
                Counter("NEST", _killed, _pack.Count + 1);
            }
            if (_called && alive == 0 && (_champion == null || _champion.IsDead)) Win();
        }

        protected override void OnEnd(bool won)
        {
            LocalQuiet.Release(Tag);
            if (won) LocalQuiet.AcquireAftermath(Tag, At, 60f);
            else if (Game.Creatures != null) Game.Creatures.DespawnTag(Tag);
            _pack.Clear();
            _champion = null;
        }

        protected override void OnRemove() { LocalQuiet.Release(Tag); }
    }
}
