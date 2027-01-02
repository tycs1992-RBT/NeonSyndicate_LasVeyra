using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // Act 1, the Fall: the ride to the field with hunters in the sky, the shard that strikes ahead, the ring of dust to roll
    // through, and the ward with its three seals.
    public sealed partial class HeartfallSystem
    {
        private const float TornBefore = 1.1f, FallsFor = 2.6f, DustFrom = 12f, DustTo = 460f, DustSeconds = 7f, DustHigh = 26f, TearBehind = 260f, TearHigh = 210f, LanceWarn = 1f, LanceEvery = 3.2f;
        private static readonly string[] HunterKinds = { "violet_wyvern", "rime_griffin", "sun_griffin" };

        private bool _torn, _struck;
        private float _tornAt, _dustAt, _hunterAt, _lanceAt;
        private int _hunters, _dusted;
        private Vector3 _rideFrom;
        private HeartDome _dome;
        private SphereCollider _wardWall;
        private readonly Creature[] _seals = new Creature[HeartfallRules.Seals];
        private readonly GameObject[] _sealLook = new GameObject[HeartfallRules.Seals];
        private readonly Blip[] _sealBlip = new Blip[HeartfallRules.Seals];

        private void BeginFall()
        {
            _torn = _struck = false;
            _dustAt = -1f;
            _dusted = 0;
            _hunters = 0;
            _hunterAt = Time.time + 16f;
            _rideFrom = _run.Party.Mine.Feet;
            HeartSky.Act(1, 5f);
            Card("HEARTFALL", "Tier " + _run.Tier, HeartParts.Gold);
            Goal("Ride to the falling shard", 999f);
            BattleSounds.Play(BattleSounds.Clip.Hush, WarFamily.Glass, _run.Party.Mine.Middle, 0.9f, 0.8f);
        }

        private void TickFall(float dt)
        {
            HeartRun r = _run;
            Vector3 c = r.Site.Centre;
            if (!_struck)
            {
                if (!_torn && (r.Book.ActTime > 20f || MathUtil.FlatDistance(r.Party.Mine.Feet, _rideFrom) > 60f)) Tear();
                if (_torn && Time.time >= _tornAt + TornBefore + FallsFor) Strike();
                return;
            }
            TickDust(c);
            TickHunters();
            TickSeals(dt);
        }

        /// <summary>The sky tears open and the shard comes down over their heads.</summary>
        private void Tear()
        {
            _torn = true;
            _tornAt = Time.time;
            Vector3 c = _run.Site.Centre, from = c + _run.Site.Way(180f) * 900f + Vector3.up * 150f;
            // The crack runs over his head and over the field to the far edge of the land, so he sees it from the saddle.
            HeartFx.TearSky(c + _run.Site.Way(180f) * TearBehind + Vector3.up * TearHigh, _run.Site.Way(0f), 3.4f);
            if (Game.Cam != null) Game.Cam.Shake(0.3f);
            StartCoroutine(After(TornBefore, () => HeartFx.FallingShard(from, c, FallsFor)));
        }

        private System.Collections.IEnumerator After(float seconds, System.Action step)
        {
            yield return new WaitForSeconds(seconds);
            if (_run != null) step();
        }

        private void Strike()
        {
            _struck = true;
            HeartRun r = _run;
            Vector3 c = r.Site.Centre;
            _field.Land();
            _dustAt = Time.time;
            HeartFx.ShockWall(c, DustFrom, DustTo, DustSeconds);
            if (Game.Cam != null) Game.Cam.Shake(0.9f);
            Pad.Rumble(0.9f, 0.6f, 0.9f);
            _dome = HeartFx.Dome(c, HeartfallRules.WardRadius, r.Site.Facing);
            GameObject wall = new GameObject("Ward wall") { layer = Layers.World };
            wall.transform.SetParent(r.Home, false);
            wall.transform.position = c;
            _wardWall = wall.AddComponent<SphereCollider>();
            _wardWall.radius = HeartfallRules.WardRadius - 0.6f;
            for (int i = 0; i < HeartfallRules.Seals; i++)
            {
                int index = i;
                Vector3 at = r.Site.Centre + r.Site.Way(HeartfallRules.SealAngle(i)) * HeartfallRules.SealRing(i) + Vector3.up * HeartfallRules.SealHeight(i);
                Vector3 outward = (at - c).normalized;
                at += outward * 1.2f;
                _seals[i] = Creature.MakeTarget(r.Home, "Seal of the ward", at, 1.7f, HeartRun.Tag, info => SealHit(index, info));
                _seals[i].TargetShows(r.Book.SealFull, r.Book.SealFull);
                GameObject look = new GameObject("Seal " + i);
                look.transform.SetParent(r.Home, false);
                look.transform.SetPositionAndRotation(at, Quaternion.LookRotation(outward));
                HeartParts.Make("heart_seal", look.transform, "glass", HeartParts.White, false);
                HeartParts.Make("heart_seal_knot", look.transform, "glass", HeartParts.White, false);
                _sealLook[i] = look;
                if (r.Book.Act == HeartAct.Fall) _sealBlip[i] = Blip.Add(BlipKind.Objective, look.transform, at, CrystalUi.Gold, (i + 1).ToString(), "Seal of the ward", true);
                if (_dome != null) _dome.Seam(i, true);
            }
            WakeSwarm(false);
            BringEchoes();
            Goal("Break the three seals of the ward", 20f);
            if (r.Book.Act == HeartAct.Fall) Say("A shock wave comes. Roll through it, or fly high over it.", 4f);
            MoveBook.Teach("heart.seals");
        }

        /// <summary>The wall of dust runs outward over everybody. Who rolls through it gains by it.</summary>
        private void TickDust(Vector3 c)
        {
            if (_dustAt < 0f) return;
            float u = (Time.time - _dustAt) / DustSeconds, edge = HeartFxRules.RingRadius(DustFrom, DustTo, u);
            for (int i = 0; i < _run.Party.Count; i++)
            {
                BattleFighter f = _run.Party[i];
                if ((_dusted & (1 << i)) != 0 || !f.Here || MathUtil.FlatDistance(f.Feet, c) > edge) continue;
                _dusted |= 1 << i;
                if (f.Feet.y > c.y + DustHigh) continue;
                if (f.Slips)
                {
                    f.FillBar(0.25f);
                    _tally.Best(f.Index, 40f, "rolled through the dust");
                    if (!f.Mine) continue;
                    CombatDirector.Slow(0.5f, 0.35f);
                    Game.Hud.CombatText("THROUGH THE WAVE", HeartParts.White);
                }
                else
                {
                    f.Struck(_run.Harm(0.1f), c, null, WarFamily.Glass, BattleAnswer.Slip, false, true);
                    if (!f.Rides) f.Throw((MathUtil.Flat(f.Feet - c).normalized * 6f + Vector3.up * 3f), 0.8f);
                    if (f.Mine && Game.Cam != null) Game.Cam.Shake(0.7f);
                }
            }
            if (u >= 1f) _dustAt = -1f;
        }

        /// <summary>Hunters of the sky come one after the other, and one more for every seal that breaks.</summary>
        private void TickHunters()
        {
            if (Time.time < _hunterAt || SkyHunters.Instance == null || _run.Quiet) return;
            int most = HeartfallRules.Hunters(_run.Book.Fighters, _run.Tier) + (HeartfallRules.Seals - _run.Book.SealsLeft);
            if (_hunters >= most && _run.Book.ActTime < HeartfallRules.FallSlow) return;
            _hunterAt = Time.time + 24f * _run.Press;
            if (SkyHunters.Instance.CallNow(HunterKinds[_hunters % HunterKinds.Length])) _hunters++;
            else _hunterAt = Time.time + 5f;
        }

        private float SealHit(int i, DamageInfo info)
        {
            BattleFighter f = _run != null ? _run.Party.Of(info.Source) : null;
            if (f == null) return 0f;
            float took = _run.Book.SealStruck(i, info.Amount);
            if (took <= 0f) return 0f;
            _run.Book.Dealt(f.Index, took);
            if (_dome != null) _dome.Struck(_seals[i].ChestPosition);
            if (_lanceAt < Time.time)
            {
                // The ward answers whoever struck it.
                _lanceAt = Time.time + LanceEvery * _run.Press;
                Vector3 from = _seals[i].ChestPosition, at = f.Middle + f.Velocity * 0.35f;
                if (_dome != null) _dome.Lance(from, at, LanceWarn);
                _run.Comes(at, 2.1f, LanceWarn, BattleAnswer.Slip, false);
                StartCoroutine(After(LanceWarn, () => _run.Ball(at, 2.1f, 0.07f, null, WarFamily.Glass, BattleAnswer.Slip, true, false)));
            }
            return took;
        }

        private void TickSeals(float dt)
        {
            for (int i = 0; i < _seals.Length; i++)
            {
                if (_seals[i] == null) continue;
                float left = _run.Book.Seals[i];
                if (left > 0f) _seals[i].TargetShows(left, _run.Book.SealFull);
                if (_sealLook[i] != null) _sealLook[i].transform.Rotate(0f, 0f, dt * (18f + 60f * (1f - left / _run.Book.SealFull)), Space.Self);
            }
        }

        private void SealMarkOff(int i)
        {
            if (_sealBlip[i] != null) Blip.Remove(_sealBlip[i]);
            _sealBlip[i] = null;
        }

        private void SealBroke(int i, int left)
        {
            SealMarkOff(i);
            if (_dome != null) _dome.Seam(i, false);
            if (_seals[i] != null)
            {
                Vector3 at = _seals[i].ChestPosition;
                BattleFx.Glint(at, WarFamily.Glass, 9f, 30f, 0.5f);
                HeartFx.PlateBursts(at, (at - _run.Site.Centre).normalized);
                BattleSounds.Play(BattleSounds.Clip.Shatter, WarFamily.Glass, at, 1f, 0.8f);
                Destroy(_seals[i].gameObject);
                _seals[i] = null;
            }
            if (_sealLook[i] != null)
            {
                GameObject dead = HeartParts.Make("heart_seal_dead", _run.Home, "glass", HeartParts.White, false);
                dead.transform.SetPositionAndRotation(_sealLook[i].transform.position, _sealLook[i].transform.rotation);
                Rigidbody b = dead.AddComponent<Rigidbody>();
                b.linearVelocity = dead.transform.forward * 4f + Vector3.up * 2f;
                b.angularVelocity = new Vector3(1.4f, 0.6f, 2f);
                Destroy(dead, 4f);
                Destroy(_sealLook[i]);
                _sealLook[i] = null;
            }
            if (Game.Cam != null) Game.Cam.Shake(0.45f);
            _hunterAt = Mathf.Min(_hunterAt, Time.time + 1.5f);
            if (left > 0) Say(left == 1 ? "One seal left." : "Two seals left.", 2.5f);
        }

        private void WardFell()
        {
            if (_dome != null) _dome.Open();
            if (_wardWall != null) Destroy(_wardWall.gameObject);
            _wardWall = null;
            if (Game.Cam != null) Game.Cam.Shake(0.9f);
            Pad.Rumble(0.8f, 0.5f, 0.7f);
        }

        private void EndFall()
        {
            if (_dome != null) _dome.End();
            _dome = null;
            for (int i = 0; i < _seals.Length; i++) { _seals[i] = null; _sealLook[i] = null; SealMarkOff(i); }
            if (SkyHunters.Instance != null) SkyHunters.Instance.Clear();
        }
    }
}
