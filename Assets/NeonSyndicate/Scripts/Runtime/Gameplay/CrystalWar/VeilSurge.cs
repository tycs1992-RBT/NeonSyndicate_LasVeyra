using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A Veil surge: every other day three small rifts open in one part of the city for ten minutes. Shooting a rift's
    /// heart closes it (the same rift the quests and world events use). All three closed pays money and rift materials;
    /// if nobody comes they fade without a loss. A mission closes them at once.
    /// </summary>
    public sealed class VeilSurge
    {
        private const string Tag = "veil_surge";
        private const int Points = 3;
        private const float Seconds = 600f, ShowRange = 260f;

        private readonly List<RiftTear> _rifts = new List<RiftTear>();
        private readonly List<Blip> _blips = new List<Blip>();
        private readonly Action<string> _record;
        private readonly string _place;
        private float _left = Seconds;
        private int _closed, _spawned;

        /// <summary>True when it is finished and may be forgotten.</summary>
        public bool Over { get; private set; }

        private VeilSurge(IList<Vector3> at, Transform parent, Action<string> record)
        {
            _record = record;
            _place = CityLayout.DistrictName(CityLayout.DistrictAt(at[0]));
            Color violet = LookPower.Light("void");
            float heart = 420f + 110f * GearScore.Tier;
            for (int i = 0; i < at.Count; i++)
            {
                RiftTear r = RiftTear.Create(at[i], MathUtil.YawOf(MathUtil.Flat(Game.PlayerPosition - at[i])), heart, parent);
                r.MaxAlive = GearScore.Tier >= 4 ? 3 : 2;
                r.Interval = 8f;
                r.ActiveRange = 60f;
                r.Spawner = Beast;
                r.OnClosed = Shut;
                _rifts.Add(r);
                _blips.Add(Blip.Add(BlipKind.Activity, r.transform, Vector3.zero, violet, "V", "Veil surge: close the rift", true));
            }
            if (Game.Hud != null) Game.Hud.Banner("VEIL SURGE", "Three rifts open at " + _place + ". Shoot their hearts within ten minutes.", violet, 6f);
            HearthSounds.Play(HearthSounds.Clip.Bell, Game.PlayerPosition + Vector3.up * 8f, 0.6f, 0.7f, 200f);
            Log.Info(HearthSystem.LogPrefix + "Veil surge at " + _place + ".");
        }

        /// <summary>Opens today's surge, or says why there is none. Forced (debug): closer to the player.</summary>
        public static VeilSurge Begin(int day, bool forced, Transform parent, Action<string> record, out string why)
        {
            why = null;
            WarRandom dice = WarRandom.For(Game.Seed, 9800, day + (forced ? Time.frameCount : 0));
            List<Vector3> at = new List<Vector3>();
            Vector3 p;
            if (Game.Player != null && Game.Creatures != null && HearthStreets.Find(dice, Game.PlayerPosition, forced ? 45f : 130f, forced ? 130f : 340f, at, 0f, out p)) at.Add(p);
            while (at.Count > 0 && at.Count < Points && HearthStreets.Find(dice, at[0], 48f, 180f, at, 48f, out p)) at.Add(p);
            if (at.Count == Points) return new VeilSurge(at, parent, record);
            why = "no three free places in reach.";
            return null;
        }

        private CharacterBase Beast(Vector3 at)
        {
            if (Game.Creatures == null || Over) return null;
            _spawned++;
            CreatureSpawnOptions o = new CreatureSpawnOptions { Tag = Tag, Hostile = true, Persistent = false, HealthScale = 0.8f + 0.12f * GearScore.Tier, NoRewards = _spawned > 12 };
            return Game.Creatures.Spawn(_spawned % 3 == 0 ? "hollow" : "glass_mite", at, 0f, o);
        }

        private void Shut(RiftTear r)
        {
            _closed++;
            int i = _rifts.IndexOf(r);
            if (i >= 0 && _blips[i] != null)
            {
                Blip.Remove(_blips[i]);
                _blips[i] = null;
            }
            if (_closed < _rifts.Count)
            {
                if (Game.Hud != null) Game.Hud.Notify("Rift closed: " + _closed + " of " + _rifts.Count + ".", 4f);
                return;
            }
            int money = 350 + 120 * GearScore.Tier;
            if (Game.Economy != null) Game.Economy.Earn(money, "Veil surge");
            if (Game.Materials != null)
            {
                Game.Materials.Add("void_thread", 2, false);
                Game.Materials.Add("rift_shard", 1, false);
            }
            if (Game.Hud != null) Game.Hud.Banner("SURGE CLOSED", MathUtil.Money(money) + ", 2 " + MaterialDb.NameOf("void_thread") + ", 1 " + MaterialDb.NameOf("rift_shard") + ".", KeepLook.Malik, 6f);
            if (_record != null) _record("Closed a Veil surge at " + _place + ": " + MathUtil.Money(money));
            End(true);
        }

        /// <summary>One frame. Stop: a mission or a night at home runs, so the rifts close at once.</summary>
        public void Tick(float dt, bool stop)
        {
            if (Over) return;
            _left -= dt;
            if (!stop && _left > 0f) return;
            if (!stop && _record != null) _record("A Veil surge at " + _place + " faded, " + _closed + " of " + _rifts.Count + " rifts closed");
            if (!stop && Game.Hud != null && Near() < ShowRange) Game.Hud.Notify("The surge fades.", 4f);
            End(false);
        }

        private float Near()
        {
            float best = float.MaxValue;
            for (int i = 0; i < _rifts.Count; i++) if (_rifts[i] != null) best = Mathf.Min(best, MathUtil.FlatDistance(Game.PlayerPosition, _rifts[i].transform.position));
            return best;
        }

        /// <summary>Ends it. Won: what came out may stay and be fought; otherwise everything is taken away.</summary>
        public void End(bool won)
        {
            if (Over) return;
            Over = true;
            for (int i = 0; i < _rifts.Count; i++)
            {
                RiftTear r = _rifts[i];
                if (r == null) continue;
                r.OnClosed = null;
                r.Spawner = null;
                if (!r.Closed) r.Close();
                UnityEngine.Object.Destroy(r.gameObject, 2.5f);
            }
            for (int i = 0; i < _blips.Count; i++) if (_blips[i] != null) Blip.Remove(_blips[i]);
            _blips.Clear();
            if (!won && Game.Creatures != null) Game.Creatures.DespawnTag(Tag);
        }

        /// <summary>One slim line at the top while a rift is near: how many are closed and the time left.</summary>
        public void Draw(float W, float H)
        {
            if (Over || Near() > ShowRange) return;
            Rect r = HearthSystem.Strip(W, H, 40f);
            Color c = LookPower.Light("void");
            UIKit.Rect(r, UIKit.Panel);
            UIKit.Text(new Rect(r.x + 12f, r.y, r.width - 24f, r.height), "VEIL SURGE", 18, c, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 12f, r.y, r.width - 24f, r.height), _closed + " of " + _rifts.Count + " closed", 17, Color.white, TextAnchor.MiddleCenter);
            int s = Mathf.Max(0, Mathf.CeilToInt(_left));
            UIKit.Text(new Rect(r.x + 12f, r.y, r.width - 24f, r.height), s / 60 + ":" + (s % 60).ToString("00"), 18, _left < 60f ? UIKit.Pink : Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
        }
    }
}
