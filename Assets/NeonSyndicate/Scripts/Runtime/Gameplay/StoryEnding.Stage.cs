using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The stage work of the ending: finds safe places for the camera and the people at every spot, puts Malik out of the
    /// picture (or into it, in the last shot), moves the camera and gives everything back afterwards.
    /// </summary>
    public sealed partial class StoryEnding
    {
        /// <summary>One shot made ready: where the camera runs, where Malik waits, who is in it.</summary>
        private sealed class Scene
        {
            public Vector3 EyeFrom, EyeTo, LookFrom, LookTo, Malik;
            public float MalikYaw, Focus = 8f;
            public NpcController Star;
            public Vector3 StarLook;
            public readonly List<GameObject> People = new List<GameObject>();
        }

        private static readonly float[] Turns = { 0f, 14f, -14f, 28f, -28f, 45f, -45f, 65f, -65f, 90f, -90f, 125f, -125f, 160f, -160f, 180f };

        private readonly Scene[] _scenes = new Scene[StoryEndingText.Shots.Length];
        private int _now = -1;
        private Vector3 _eye, _look;
        private float _fov = 45f, _focus = 8f;

        private Vector3 _home;
        private float _homeYaw, _hour;
        private bool _hudHidden, _skyFrozen, _invulnerable, _carCritical, _air, _saveHeld;
        private Weather _weather;
        private WeaponId _weapon;
        private Vehicle _car;

        private static int Solid { get { return Layers.WorldMask | 1 << Layers.Vehicles; } }

        // ------------------------------------------------------------------ before and after

        /// <summary>Takes the scene over: camera, player, clock, weather and HUD. Everything taken is remembered.</summary>
        private void Prepare()
        {
            PlayerController p = Game.Player;
            _film = true;
            _saveHeld = !_fromTitle && SaveHeld();
            LookShots.HoldAutosave(true);
            if (Game.Phone != null) Game.Phone.Close();
            _car = p.InVehicle ? p.CurrentVehicle : null;
            if (_car != null)
            {
                _carCritical = _car.MissionCritical;
                _car.MissionCritical = true;
                p.ExitVehicleImmediate(false);
            }
            _home = p.transform.position;
            _homeYaw = p.transform.eulerAngles.y;
            _air = !p.IsGroundedPublic;
            _invulnerable = p.Health.Invulnerable;
            _weapon = p.Weapons.Inventory.Current;
            p.ControlsEnabled = false;
            p.Health.Invulnerable = true;
            p.Weapons.Inventory.Select(WeaponId.Fists);
            if (Game.Wanted != null) Game.Wanted.ClearAll();
            if (Game.Police != null) Game.Police.ClearAll();
            if (Game.Hud != null)
            {
                _hudHidden = Game.Hud.Hidden;
                Game.Hud.Hidden = true;
                Game.Hud.ClearBigMessage();
                Game.Hud.ClearSubtitle();
                Game.Hud.Banner("", "", Color.white, 0f);
            }
            if (Game.Atmo != null)
            {
                _hour = Game.Atmo.Hours;
                _skyFrozen = Game.Atmo.Frozen;
                _weather = Game.Atmo.Target;
                Game.Atmo.Frozen = true;
                Game.Atmo.SetWeather(_power ? Weather.Cloudy : Weather.Clear, true);
            }
            Game.State = GameState.Cutscene;
        }

        /// <summary>Gives everything back. back puts the player where he stood; without it another game has already taken over.</summary>
        private void Restore(bool back)
        {
            if (!_film) return;
            _film = false;
            for (int i = 0; i < _scenes.Length; i++) Clear(i);
            // From the title the borrowed game must never be saved: that hold ends when the title is back.
            if (!_fromTitle && !_saveHeld) LookShots.HoldAutosave(false);
            if (Game.Hud != null) Game.Hud.Hidden = _hudHidden;
            if (Game.Atmo != null)
            {
                Game.Atmo.Frozen = _skyFrozen;
                // The first time the morning after the story stays. A repeat leaves the clock as it was.
                if (_again)
                {
                    Game.Atmo.SetWeather(_weather, true);
                    Game.Atmo.SetTime(_hour);
                }
                else Game.Atmo.SetWeather(Weather.Clear, true);
            }
            if (Game.Cam != null) Game.Cam.ClearCinematic();
            PlayerController p = Game.Player;
            if (p != null)
            {
                p.ControlsEnabled = true;
                if (p.Health != null) p.Health.Invulnerable = _invulnerable;
                p.Weapons.Inventory.Select(_weapon);
                if (p.Anim != null) p.Anim.Release04L(this);
            }
            if (_car != null) _car.MissionCritical = _carCritical;
            if (!back || p == null) return;
            p.Teleport((_air ? GameRoot.FindGround(_home) : _home) + Vector3.up * 0.05f, _homeYaw);
            if (_car != null && !_car.IsDestroyed && !_car.HasPlayer && MathUtil.FlatDistance(_car.transform.position, _home) < 30f) p.EnterVehicleImmediate(_car, 0);
            if (Game.State == GameState.Cutscene) Game.State = GameState.Playing;
            if (Game.Cam != null)
            {
                Game.Cam.SnapBehindPlayer();
                Game.Cam.CutHistory();
            }
        }

        private void Clear(int i)
        {
            Scene s = i >= 0 && i < _scenes.Length ? _scenes[i] : null;
            if (s == null) return;
            foreach (GameObject go in s.People) if (go != null) Destroy(go);
            _scenes[i] = null;
        }

        // ------------------------------------------------------------------ making a shot ready

        /// <summary>Works out one shot and lets its people take their places, while the shot before it is on screen.</summary>
        private void Stage(int i)
        {
            if (_scenes[i] != null) return;
            EndingShot shot = StoryEndingText.Shots[i];
            Scene s = new Scene();
            _scenes[i] = s;
            Vector3 site = shot.Site.Length > 0 ? MissionManager.SitePos(shot.Site, new Vector3(470f, 0f, 1470f)) : Vector3.zero;
            try
            {
                if (shot.View == EndingView.Place) StagePlace(shot, s, site);
                else if (shot.View == EndingView.Person) StagePerson(shot, s);
                else StageDawn(shot, s, site);
            }
            catch (System.Exception e) { Log.Exception("Ending shot " + shot.Id, e); }
            // The last shot looks for its spot around the Manor, so it is made ready while Malik is still there.
            int last = _scenes.Length - 1;
            if (i == 0 && last > 0) Stage(last);
        }

        private static void StagePlace(EndingShot shot, Scene s, Vector3 site)
        {
            float lift = 0f;
            while (lift < 14f && Physics.CheckSphere(site + shot.From + Vector3.up * lift, 0.6f, Solid, QueryTriggerInteraction.Ignore)) lift += 2f;
            Vector3 up = Vector3.up * lift;
            s.EyeFrom = site + shot.From + up;
            s.EyeTo = site + shot.To + up;
            s.LookFrom = site + shot.LookFrom + up;
            s.LookTo = site + shot.LookTo + up;
            Vector3 way = MathUtil.Flat(s.LookFrom - s.EyeFrom).normalized;
            s.Malik = s.EyeFrom - way * shot.Behind;
            s.MalikYaw = MathUtil.YawOf(way);
            RaycastHit hit;
            s.Focus = Physics.Raycast(s.EyeFrom, (s.LookFrom - s.EyeFrom).normalized, out hit, 45f, Solid, QueryTriggerInteraction.Ignore) ? Mathf.Max(3f, hit.distance - 0.6f) : 45f;
        }

        private void StagePerson(EndingShot shot, Scene s)
        {
            Vector3 at = Open(shot.Spot, 0.4f);
            Vector3 view = MathUtil.DirFromYaw(shot.Yaw);
            for (int k = 0; k < Turns.Length; k++)
            {
                Vector3 d = MathUtil.DirFromYaw(shot.Yaw + Turns[k]);
                if (!Sees(at, at - d * (shot.Distance + 0.35f) + Vector3.up * 1.5f)) continue;
                view = d;
                break;
            }
            Vector3 right = MathUtil.RightOf(view), eye = at - view * shot.Distance + Vector3.up * 1.5f;
            s.EyeFrom = eye - view * 0.3f - right * (0.12f * shot.Side);
            s.EyeTo = eye + view * 0.12f + right * (0.12f * shot.Side);
            s.LookFrom = s.LookTo = at + Vector3.up * 1.38f - right * (0.47f * shot.Side);
            s.Focus = shot.Distance;
            s.Malik = eye - view * shot.Behind;
            s.MalikYaw = MathUtil.YawOf(view);
            // The person looks a little past the camera into the empty half of the picture; under the law of Power, at the ground.
            Vector3 face = (-view - right * (0.42f * shot.Side)).normalized;
            s.StarLook = _power ? at + face * 1.5f + Vector3.up * 0.35f : at + face * 9f + Vector3.up * 1.7f;
            s.Star = Person(s, shot.Who, NpcRole.Civilian, StoryMissions.ContactLook04L(shot.Who), at, MathUtil.YawOf(face));
            Company(s, at, view, right, shot.Side);
        }

        /// <summary>Who else is in the picture: neighbors under the law of Mercy, two guards close behind under the law of Power.</summary>
        private void Company(Scene s, Vector3 at, Vector3 view, Vector3 right, float side)
        {
            System.Random r = new System.Random(4100 + Mathf.RoundToInt(at.x * 3f + at.z));
            int count = _power ? 2 : 3;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = _power
                    ? at + view * 2.3f + right * (i == 0 ? -1.5f : 1.5f)
                    : at + view * (6f + i * 1.1f) - right * (side * (0.8f + i * 1.25f));
                Vector3 g = Open(p, 0.35f);
                if (MathUtil.FlatDistance(g, p) > 2.2f || Mathf.Abs(g.y - at.y) > 1.2f || MathUtil.FlatDistance(g, at) < 1.2f) continue;
                Vector3 toward = _power ? -view : (at + view * 7f - right * (side * 2f)) - g;
                Person(s, "", NpcRole.Civilian, _power ? Appearance.Police(r) : BodyFactory.CivilianLook(r), g, MathUtil.YawOf(MathUtil.Flat(toward)));
            }
        }

        /// <summary>Lets one person take a place. Named people wear their own look and costume and get the fine body.</summary>
        private NpcController Person(Scene s, string name, NpcRole role, Appearance look, Vector3 at, float yaw)
        {
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, yaw, role, look, -1);
            if (n == null) return null;
            s.People.Add(n.gameObject);
            n.Persistent = true;
            n.IgnoreThreats = true;
            n.Pacifist = true;
            n.DropsLoot = false;
            n.CashDrop = 0;
            if (n.Health != null) n.Health.Invulnerable = true;
            n.SetState(NpcState.Scripted);
            n.transform.SetParent(transform, true);
            if (name.Length > 0)
            {
                n.DisplayName = name;
                if (Settings.Graphics != GraphicsPreset.Low && n.Rig.Detail < 2)
                {
                    n.Rig.Detail = 2;
                    n.Rig.ChangeLook(look);
                }
                foreach (CastDef04E def in CastRoster04E.All)
                {
                    if (def.Name != name) continue;
                    CastCostumeBuilder04E.Dress(n.Rig, def.Costume);
                    break;
                }
            }
            return n;
        }

        /// <summary>The last picture: father and daughter from behind, the sun coming up over the city in front of them.</summary>
        private void StageDawn(EndingShot shot, Scene s, Vector3 manor)
        {
            Vector3 sun = RealismRulesH8S.SunDirection(shot.Hour / 24f * 360f - 90f, SkyMath.SunYaw, RealismRulesH8S.SunPathTiltDegrees, RealismRulesH8S.SunPathSide);
            Vector3 view = MathUtil.Flat(sun).normalized, right = MathUtil.RightOf(view);
            Vector3 best = GameRoot.FindGround(manor + view * 24f);
            float most = Worth(best, manor, sun, view, right);
            if (MathUtil.FlatDistance(_home, manor) < 160f)
            {
                Vector3 own = GameRoot.FindGround(_home);
                float w = Worth(own, manor, sun, view, right);
                if (w > most) { most = w; best = own; }
            }
            for (int ring = 0; ring < 6; ring++)
            {
                for (int a = 0; a < 12; a++)
                {
                    Vector3 c = manor + MathUtil.DirFromYaw(a * 30f + ring * 11f) * (16f + ring * 13f);
                    Vector3 g = GameRoot.FindGround(new Vector3(c.x, manor.y, c.z));
                    if (Mathf.Abs(g.y - manor.y) > 5f) continue;
                    float w = Worth(g, manor, sun, view, right);
                    if (w <= most) continue;
                    most = w;
                    best = g;
                }
            }
            s.Malik = best - right * 0.5f;
            s.MalikYaw = MathUtil.YawOf(view) + 7f;
            s.EyeFrom = best - view * 4.1f + right * 0.35f + Vector3.up * 1.15f;
            s.EyeTo = best - view * 5.6f + right * 0.1f + Vector3.up * 2.35f;
            s.LookFrom = best + view * 6f + Vector3.up * 1.45f;
            s.LookTo = best + view * 6f + Vector3.up * 1.95f;
            s.Focus = 7f;
            Vector3 hers = GameRoot.FindGround(best + right * 0.42f);
            if (Mathf.Abs(hers.y - best.y) > 0.8f) hers = best + right * 0.42f;
            s.Star = Person(s, "Luma", NpcRole.Companion, Appearance.Luma(), hers, MathUtil.YawOf(view) - 9f);
            s.StarLook = best + view * 30f + Vector3.up * 5f;
        }

        /// <summary>How good a spot is for the last picture: room for two people and the camera, the sun and a long view in front.</summary>
        private static float Worth(Vector3 g, Vector3 manor, Vector3 sun, Vector3 view, Vector3 right)
        {
            // The capsule starts clear of the ground: touching it would rule out every spot there is.
            if (Physics.CheckCapsule(g + Vector3.up * 1.15f, g + Vector3.up * 1.75f, 0.95f, Solid, QueryTriggerInteraction.Ignore)) return -100f;
            Vector3 eye = g - view * 5.6f + right * 0.1f + Vector3.up * 2.35f;
            if (!Sees(g, eye) || !Sees(g, g - view * 4.1f + right * 0.35f + Vector3.up * 1.15f)) return -60f;
            // The ring of tall crystals around the Manor must not stand in the picture (CityDressing puts them there).
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Vector3 c = manor + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 18f, way = MathUtil.Flat(c - eye);
                float along = Vector3.Dot(way, view);
                if (along > -2f && along < 26f && Mathf.Abs(Vector3.Dot(way, right)) < 2f + Mathf.Max(0f, along) * 0.42f) return -50f;
            }
            RaycastHit hit;
            float far = Physics.Raycast(eye, view, out hit, 260f, Solid, QueryTriggerInteraction.Ignore) ? hit.distance : 260f;
            bool light = !Physics.Raycast(g + Vector3.up * 1.6f, sun, 500f, Solid, QueryTriggerInteraction.Ignore);
            return far * 0.3f + (light ? 60f : 0f) - MathUtil.FlatDistance(g, manor) * 0.05f;
        }

        // ------------------------------------------------------------------ places

        /// <summary>Free ground close to a point: the point itself, or the nearest of a few rings around it.</summary>
        private static Vector3 Open(Vector3 p, float radius)
        {
            for (int ring = 0; ring < 5; ring++)
            {
                for (int a = 0; a < (ring == 0 ? 1 : 8); a++)
                {
                    Vector3 g = GameRoot.FindGround(p + MathUtil.DirFromYaw(a * 45f) * (ring * 0.9f));
                    if (Mathf.Abs(g.y - p.y) > 4f) continue;
                    if (!Physics.CheckCapsule(g + Vector3.up * (radius + 0.12f), g + Vector3.up * 1.65f, radius, Solid, QueryTriggerInteraction.Ignore)) return g;
                }
            }
            return GameRoot.FindGround(p);
        }

        /// <summary>A camera at eye has room and sees the person at a spot from head to knee.</summary>
        private static bool Sees(Vector3 person, Vector3 eye)
        {
            return !Physics.CheckSphere(eye, 0.35f, Solid, QueryTriggerInteraction.Ignore)
                && !Physics.Linecast(person + Vector3.up * 1.6f, eye, Solid, QueryTriggerInteraction.Ignore)
                && !Physics.Linecast(person + Vector3.up * 0.7f, eye, Solid, QueryTriggerInteraction.Ignore);
        }

        // ------------------------------------------------------------------ on screen

        /// <summary>Cuts to a shot: clock, camera, Malik's place, and nobody walking through the picture.</summary>
        private void Frame(int i)
        {
            Stage(i);
            Scene s = _scenes[i];
            EndingShot shot = StoryEndingText.Shots[i];
            if (Game.Atmo != null) Game.Atmo.SetTime(shot.Hour);
            // The first call sets the scene up in the dark, the second one (after the wait) puts late ground right.
            if (_now != i)
            {
                if (_now >= 0 && !StoryEndingText.Cut(i)) for (int k = 0; k < i; k++) Clear(k);
                _now = i;
            }
            PlayerController p = Game.Player;
            if (p != null) p.Teleport(GameRoot.FindGround(s.Malik) + Vector3.up * 0.05f, s.MalikYaw);
            if (s.Star != null)
            {
                Vector3 at = s.Star.transform.position, g = GameRoot.FindGround(at + Vector3.up * 0.5f);
                if (Mathf.Abs(g.y - at.y) > 0.3f && Mathf.Abs(g.y - at.y) < 4f) s.Star.transform.position = g;
                if (Game.Peds != null) Game.Peds.ClearAround(at, 5f);
            }
            _fov = shot.Fov;
            _focus = s.Focus;
            MoveCamera(i, 0f);
            Perform(i, default);
            if (Game.Cam == null) return;
            WriteCamera();
            Game.Cam.CutHistory();
        }

        private void MoveCamera(int i, float k)
        {
            Scene s = _scenes[i];
            if (s == null) return;
            _eye = Vector3.Lerp(s.EyeFrom, s.EyeTo, k);
            _look = Vector3.Lerp(s.LookFrom, s.LookTo, k);
        }

        /// <summary>Faces and gestures: everybody in the picture gets a mood and something to look at, the speaker moves.</summary>
        private void Perform(int i, EndingLine line)
        {
            Scene s = _scenes[i];
            if (s == null || s.Star == null || s.Star.Anim == null) return;
            EndingShot shot = StoryEndingText.Shots[i];
            SagaEmotion04L mood = _power ? SagaEmotion04L.Grief : SagaEmotion04L.Warmth;
            PlayerController p = Game.Player;
            if (shot.View != EndingView.Dawn || p == null || p.Anim == null)
            {
                s.Star.Anim.Direct04L(this, mood, false, false, s.StarLook, shot.Seconds(_power) + 3f);
                return;
            }
            bool hers = line.Speaker == "Luma", his = line.Speaker == "Malik";
            // Under the law of Power she never looks at him.
            Vector3 herLook = hers && !_power ? p.HeadPosition : s.StarLook, hisLook = his || (hers && !_power) ? s.Star.HeadPosition : s.StarLook;
            s.Star.Anim.Direct04L(this, _power ? SagaEmotion04L.Concern : SagaEmotion04L.Warmth, hers, true, herLook, 12f);
            p.Anim.Direct04L(this, _power ? SagaEmotion04L.Resolve : SagaEmotion04L.Warmth, his, false, hisLook, 12f);
        }

        private void LateUpdate()
        {
            if (_film && _now >= 0 && Game.Cam != null && !GameTime.Paused) WriteCamera();
        }

        /// <summary>
        /// Writes the camera. The game's own cinematic camera flies between two places and steps in from walls, so the exact
        /// picture is set here after it has run; it still knows that a scene is on and where to focus.
        /// </summary>
        private void WriteCamera()
        {
            Vector3 way = _look - _eye;
            if (way.sqrMagnitude < 0.01f) return;
            way.Normalize();
            PlayerCamera cam = Game.Cam;
            cam.SetCinematic(_eye, _eye + way * _focus, _fov);
            cam.transform.SetPositionAndRotation(_eye, Quaternion.LookRotation(way, Vector3.up));
            if (cam.Cam == null) return;
            cam.Cam.fieldOfView = _fov;
            cam.Cam.nearClipPlane = 0.1f;
        }
    }
}
