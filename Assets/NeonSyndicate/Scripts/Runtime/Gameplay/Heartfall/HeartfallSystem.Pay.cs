using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What one Heartfall came to, for the chest and the end page.</summary>
    public sealed class HeartResult
    {
        public bool Won, Paid, FirstWin;
        public int Tier, Fighters, Winds, Anchors, Kills, Crystals, Facet = -1;
        public float Time, BestTime;
        public HeartAct Reached;
        public string Moment = "", Closest = "";
        public Rarity Rarity = Rarity.Rare;
        public readonly List<string> Things = new List<string>();
        public readonly List<Color> Inks = new List<Color>();
        public string[] Names = new string[0];
        public int[] KillsOf = new int[0];
        public float[] HarmOf = new float[0];
        public string[] MomentOf = new string[0];
    }

    // What a Heartfall pays and what stays of it: the tier that opens, the best time, loot gauntlets, crystals of all families, and
    // Heartglass, the one thing only a Heartfall gives.
    public sealed partial class HeartfallSystem
    {
        /// <summary>The names of the five facets of Heartglass, and what each does.</summary>
        internal static readonly string[] GlassNames = { "First Light", "Vigil", "Long Line", "High Wind", "One Heart" };
        internal static readonly string[] GlassDoes =
        {
            "Rally begins at 30 percent health", "Your pet stands over you one second longer", "The Link reaches two metres farther",
            "You ride a little faster, and the wind of the anchors lifts you twice as fast", "Being one lasts two seconds longer in a fight"
        };
        internal static readonly string[] ActNames = { "", "the Fall", "the Storm", "the Wardens", "the Titan", "the end", "the end" };

        private static HeartfallSave _save = new HeartfallSave();
        /// <summary>What this playthrough keeps of its Heartfalls.</summary>
        internal static HeartfallSave Save { get { return _save; } }

        /// <summary>True when a facet of the Heartglass (0 to 4) is his. It helps him everywhere, not only in a Heartfall.</summary>
        internal static bool Facet(int i) { return _save != null && _save.Has(i); }

        /// <summary>The highest tier he may call.</summary>
        public static int OpenTier { get { return Mathf.Clamp(_save.Highest + 1, 1, HeartfallRules.Tiers); } }

        public void ResetAll()
        {
            if (Running) End(true);
            Forget();
            _save = new HeartfallSave();
        }

        private void Forget()
        {
            _keep = false;
            _lostPage = null;
            _stays = false;
        }

        public void Capture(SaveData d)
        {
            if (d == null) return;
            if (d.CrystalWar == null) d.CrystalWar = new CrystalWarSave();
            d.CrystalWar.Heartfall = HeartfallSave.Fixed(_save);
            _written = true;
            try { AsBefore(d); }
            catch (Exception e) { Log.Exception(LogPrefix + "A save in the battle", e); }
        }

        /// <summary>
        /// A save that is made in the middle of a battle holds the world as it was before it: the hour and the weather, his place at home
        /// and health to stand on. The battle itself is not saved.
        /// </summary>
        private void AsBefore(SaveData d)
        {
            float hours;
            Weather weather;
            if (HeartSky.Before(out hours, out weather))
            {
                d.Hours = hours;
                d.Weather = (int)weather;
            }
            if (!Running) return;
            PlayerController p = MyBody();
            if (p != null) d.Health = Mathf.Max(d.Health, p.Health.MaxHealth * 0.6f);
            d.PosX = _cameFrom.x;
            d.PosY = _cameFrom.y;
            d.PosZ = _cameFrom.z;
            d.Yaw = _cameYaw;
            d.AtSafehouse = false;
        }

        // A win is written to the disk as soon as the chest stands there, and again with what was in it. An autosave can be refused (two
        // within four seconds, a page on the screen): then it is asked again until it was written.
        private bool _keep, _written;
        private float _keepAt;

        private void KeepIt()
        {
            if (_result == null || !_result.Won) return;
            _keep = true;
            _keepAt = 0f;
        }

        private void TickKeep()
        {
            if (!_keep || Time.unscaledTime < _keepAt || !Game.IsPlaying || Game.Root == null) return;
            _keepAt = Time.unscaledTime + 4.2f;
            _written = false;
            Game.Root.Autosave();
            if (_written) _keep = false;
        }

        public void Restore(SaveData d)
        {
            if (Running) End(true);
            Forget();
            _save = HeartfallSave.Fixed(d != null && d.CrystalWar != null ? d.CrystalWar.Heartfall : null);
        }

        /// <summary>The book is closed: what it came to, and the tier that is won is saved at once.</summary>
        private HeartResult Settle(bool won)
        {
            HeartRun r = _run;
            HeartfallBook b = r.Book;
            int me = r.Party.Mine.Index;
            HeartResult res = new HeartResult
            {
                Won = won, Tier = r.Tier, Fighters = r.Party.Count, Winds = b.Winds, Anchors = _tally.Anchors, Time = b.Clock,
                Moment = _tally.Moment[me], Closest = _tally.Closest, Reached = won ? HeartAct.Titan : LastAct(b), Kills = 0
            };
            int n = r.Party.Count;
            res.Names = new string[n];
            res.KillsOf = new int[n];
            res.HarmOf = new float[n];
            res.MomentOf = new string[n];
            for (int i = 0; i < n; i++)
            {
                res.Names[i] = r.Party[i].Name;
                res.KillsOf[i] = _tally.Kills[i];
                res.HarmOf[i] = _tally.Harm[i];
                res.MomentOf[i] = _tally.Moment[i];
                res.Kills += _tally.Kills[i];
            }
            _save.Begun++;
            _save.Echoes = _echoes;
            int t = r.Tier - 1;
            if (!won)
            {
                _save.Lost++;
                res.BestTime = _save.Best[t];
                return res;
            }
            res.FirstWin = _save.Wins[t] == 0;
            _save.Wins[t]++;
            int seconds = Mathf.RoundToInt(b.Clock);
            if (_save.Best[t] == 0 || seconds < _save.Best[t]) _save.Best[t] = seconds;
            res.BestTime = _save.Best[t];
            res.Rarity = (Rarity)Mathf.Clamp(HeartfallRules.ChestRarity(r.Tier, r.Party.Count, Roll()), (int)Rarity.Rare, (int)Rarity.Mythic);
            return res;
        }

        private static HeartAct LastAct(HeartfallBook b)
        {
            for (int a = (int)HeartAct.Titan; a > 0; a--) if (b.Took[a] > 0f) return (HeartAct)a;
            return HeartAct.Fall;
        }

        /// <summary>The things of his chest. Everybody has a chest of their own; an Echo's goes back into the light with it.</summary>
        private void PayThings(HeartResult res, Vector3 at)
        {
            if (res == null || res.Paid || !res.Won) return;
            res.Paid = true;
            int each = Mathf.RoundToInt(HeartfallRules.Crystals(res.Tier, res.Fighters) * (1f + 0.1f * res.Anchors));
            for (int f = 0; f < FamilyCrystals.Families; f++) FamilyCrystals.Give((WarFamily)f, each, false);
            res.Crystals = each;
            int things = HeartfallRules.Pieces(res.Fighters);
            for (int i = 0; i < things; i++)
            {
                try
                {
                    Rarity rarity = i == 0 ? res.Rarity : (Rarity)Mathf.Clamp(HeartfallRules.ChestRarity(res.Tier, res.Fighters, Roll()) - 1, (int)Rarity.Uncommon, (int)Rarity.Mythic);
                    LootGauntletSave g = LootGauntlets.Give(_dice.Next(1, int.MaxValue), res.Tier, rarity);
                    if (g == null) continue;
                    res.Things.Add(LootGauntletRules.NameOf(g));
                    res.Inks.Add(GearSystem.RarityColor(rarity));
                }
                catch (Exception e) { Log.Exception(LogPrefix + "A thing of the chest", e); }
            }
            // The facet of this tier, or the first one still missing below it.
            for (int k = 0; k < res.Tier && res.Facet < 0; k++) if (!_save.Has(k)) res.Facet = k;
            if (res.Facet < 0) return;
            _save.Glass |= 1 << res.Facet;
            HeartGlass.Refresh();
            MoveBook.Teach("heart.glass");
        }
    }
}
