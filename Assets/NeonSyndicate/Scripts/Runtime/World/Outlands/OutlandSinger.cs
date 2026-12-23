using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A crystal that sings under the ground. The note is louder, higher and faster the closer the player is, and a ring of
    /// light at his feet beats with it. Digging at the right spot wakes a shard; after the third the buried chest opens.
    /// </summary>
    public sealed class OutlandSinger : OutlandActivity
    {
        private Transform _pulse, _chest;
        private int _find, _try;
        private float _left, _next, _beat;
        private Vector3 _song;

        public OutlandSinger(OutlandSystem sys, OutlandSpot spot) : base(sys, spot) { }

        protected override string Prompt { get { return "Press E to listen to the crystal"; } }

        protected override void OnBuild()
        {
            Leave = 100f;
            MeshBuilder b = OutlandLook.Builder();
            b.Cylinder((int)OutMat.Stone, Vector3.zero, 0.8f, 0.62f, 0.2f, 9, Quaternion.identity, true);
            OutlandLook.Rod(b, OutMat.Wood, new Vector3(0.7f, 0f, 0.25f), new Vector3(0.52f, 1.25f, 0.2f), 0.028f, 6);
            b.Box((int)OutMat.Iron, new Vector3(0.72f, 0.02f, 0.25f), new Vector3(0.22f, 0.3f, 0.03f), Quaternion.Euler(0f, 0f, 8f), UVMode.World);
            OutlandLook.Finish(b, Place, "Listening stone");
            OutlandLook.Crystal(Root, At + Vector3.up * 0.14f, 1.35f, Spot.Yaw, Task.Family, 0, true);
            OutlandLook.Lamp(Place, Vector3.up * 1.1f, Tone, 7f, 1.4f);
            _pulse = OutlandLook.Ring(Root, At, 1f, OutlandLook.Shine(Task.Family, 1.8f), true);
            _pulse.gameObject.SetActive(false);
            Interactable dig = Interactable.Create("Dig", At, 0f, "Press E to dig", Dig, Root);
            dig.Radius = 400f;
            dig.Condition = () => Running;
            dig.HeightTolerance = 14f;
        }

        protected override void OnBegin()
        {
            _try++;
            _find = 0;
            Hide();
        }

        /// <summary>Hides the next shard.</summary>
        private void Hide()
        {
            int i = OutlandRules.SongSpot(Task.Seed, _try, _find, Spot.Points.Length);
            _song = OutlandSystem.Ground(Spot.Points[Mathf.Clamp(i, 0, Spot.Points.Length - 1)]);
            _left = OutlandRules.SongSeconds;
            _next = 0.3f;
            Objective("Find the singing shard and dig it up");
            Counter("SHARDS", _find, OutlandRules.Songs);
        }

        private void Dig()
        {
            if (!Running) return;
            Vector3 p = Game.PlayerPosition;
            OutlandSounds.Play(OutlandSounds.Clip.Dig, p, 0.7f);
            if (Game.Fx != null) Game.Fx.GroundDust(p + Vector3.up * 0.1f, 1.1f, 6);
            float d = MathUtil.FlatDistance(p, _song);
            if (d > OutlandRules.DigReach)
            {
                _left -= 4f;
                if (Game.Hud != null) Game.Hud.Notify(d < 8f ? "Close. Very close." : "Only dust. Listen again.", 1.8f);
                return;
            }
            _find++;
            Pad.Rumble(0.3f, 0.4f, 0.25f);
            if (Game.Fx != null)
            {
                Game.Fx.CrystalBurst(_song + Vector3.up * 0.4f, Tone, OutlandLook.Calm ? 6 : 20, 2f);
                Game.Fx.Flash(_song + Vector3.up, Tone, OutlandLook.Calm ? 2f : 5f, 12f, 0.6f);
            }
            if (_find < OutlandRules.Songs)
            {
                OutlandSounds.Play(OutlandSounds.Clip.Pass, _song, 0.8f, OutlandRules.ChimePitch(_find));
                if (Game.Hud != null) Game.Hud.Notify("A shard. The song moves on.", 2.2f);
                Hide();
                return;
            }
            Chest();
            Win();
        }

        /// <summary>The chest comes out of the ground where the last shard lay.</summary>
        private void Chest()
        {
            if (_chest != null) return;
            _chest = new GameObject("Chest").transform;
            _chest.SetParent(Root, false);
            _chest.SetPositionAndRotation(_song, Quaternion.Euler(0f, MathUtil.YawOf(Game.PlayerPosition - _song), 0f));
            MeshBuilder b = OutlandLook.Builder();
            OutlandLook.Chest(b, -Vector3.up * 0.1f, 0f, 1.1f);
            OutlandLook.Finish(b, _chest, "Chest");
            OutlandLook.Lamp(_chest, Vector3.up * 0.9f, Tone, 6f, 2f);
            OutlandSounds.Play(OutlandSounds.Clip.Open, _song, 0.9f);
        }

        protected override void OnRun(float dt)
        {
            _left -= dt;
            _next -= dt;
            _beat = Mathf.MoveTowards(_beat, 0f, dt * 2.6f);
            if (Game.Hud != null) Game.Hud.SetTimer("SONG", Mathf.Max(0f, _left));
            if (_left <= 0f) { Fail("The song ended. Listen again when you like."); return; }
            Vector3 p = Game.PlayerPosition;
            float d = MathUtil.FlatDistance(p, _song), loud = OutlandRules.SongLoudness(d);
            if (Game.Hud != null) Game.Hud.SetProgress("SONG", loud);
            if (_next <= 0f)
            {
                _next = OutlandRules.SongPulse(d);
                _beat = 1f;
                // From the shard's side, but never so far off that it cannot be heard.
                Vector3 way = _song - p;
                way.y = 0f;
                Vector3 from = p + Vector3.up * 1.4f + (way.sqrMagnitude > 0.01f ? way.normalized : Vector3.zero) * Mathf.Min(6f, d);
                OutlandSounds.Play(OutlandSounds.Clip.Song, from, 0.25f + 0.75f * loud, 0.75f + 0.55f * loud, 60f);
            }
            bool lit = _beat > 0.02f;
            if (_pulse.gameObject.activeSelf != lit) _pulse.gameObject.SetActive(lit);
            if (!lit) return;
            _pulse.position = p + Vector3.up * 0.12f;
            _pulse.localScale = Vector3.one * (0.6f + (1f - _beat) * (0.6f + 1.8f * loud));
        }

        protected override void OnEnd(bool won) { _pulse.gameObject.SetActive(false); }
    }
}
