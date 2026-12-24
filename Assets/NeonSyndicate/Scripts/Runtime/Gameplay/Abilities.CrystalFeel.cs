using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How a power feels and how it is earned. Feel: every power answers with the voice and the light of its family, a glow
    /// in the hands, a throw of the arm, a small push of the camera and a buzz in the controller. Earning: the five newer
    /// powers open by themselves from what a save already holds (story missions, Spell Stones, older powers of the family),
    /// all five at once in Free Roam, and a banner says so when nothing more important is on screen.
    /// </summary>
    public sealed partial class Abilities
    {
        private const float ThrowSeconds = 0.36f;

        private float _throw = -1f;
        private float _unlockCheckAt, _tellAt = -1f;
        private int _tellAbout;

        // ================================================================== feel

        /// <summary>The answer to a cast that worked: sound, light, hands, arm, camera and controller.</summary>
        private void CrystalCastFeel(int index, PlayerController p)
        {
            WarFamily f = CrystalPowerRules.FamilyOf(index);
            PowerKind kind = CrystalPowerRules.KindOf(index);
            bool heavy = kind == PowerKind.Heavy, quiet = kind == PowerKind.Help || kind == PowerKind.Guard;
            Color light = PowerFx.LightOf(f);
            if (!PowerSounds.Ready) PowerSounds.Init(transform);
            if (PowerSounds.Ready) PowerSounds.Cast(f, heavy, index == ShardGazeIndex ? 0.4f : quiet ? 0.45f : heavy ? 0.85f : 0.65f);
            else if (Game.Audio != null) Game.Audio.Play2D(SfxId.Power, 0.65f);
            // The ward and the older calm powers keep the sound people know them by.
            if (index == CrystalPowerRules.QuartzWard && Game.Audio != null) Game.Audio.Play2D(SfxId.Shield, 0.6f);
            PowerFx fx = Visuals;
            Vector3 hand = HandPoint(p);
            if (Game.Fx != null) Game.Fx.Flash(p.InVehicle ? p.ChestPosition : hand, light, heavy ? 5f : 3f, heavy ? 12f : 8f, heavy ? 0.35f : 0.22f);
            if (!p.InVehicle && p.Rig != null)
            {
                float size = heavy ? 0.62f : 0.42f, time = heavy ? 0.6f : 0.35f;
                fx.Hand(f, p.Rig.HandR, size, time);
                if (heavy || quiet || index == ShardGazeIndex) fx.Hand(f, p.Rig.HandL, size, time);
            }
            if (index == CrystalPowerRules.StaticLance)
            {
                // Real lightning around the older straight beam.
                Vector3 from = p.InVehicle ? ShotStart(p) : hand, to = from + Vector3.ClampMagnitude(p.AimPoint - from, 70f);
                fx.Bolt(from, to, 0.13f, 0.24f);
                fx.Bolt(from, to, 0.06f, 0.3f);
            }
            if (index == CrystalPowerRules.GravityWell)
            {
                fx.Orb(_gravityPoint + Vector3.up * 1.2f, 1.7f, _facet == 0 ? 1.2f : 0.3f);
                if (_ranks.DeepWell > 0)
                {
                    _crushIn = CrystalPowerRules.CrushDelay;
                    _crushDamage = CrystalPowerRules.CrushDamage * _ranks.DeepWell * PowerScale;
                }
            }
            if (index == CrystalPowerRules.CanalMend) fx.Glow(WarFamily.Glass, p.ChestPosition, 0.8f, 2.6f, 0.5f);
            if (Game.Cam != null && !quiet && index != ShardGazeIndex)
            {
                Game.Cam.Shake(heavy ? 0.13f : 0.045f);
                if (kind == PowerKind.Fast) Game.Cam.AddRecoil(0.9f);
            }
            if (heavy) Pad.Rumble(0.55f, 0.35f, 0.18f);
            else Pad.Rumble(0.12f, 0.35f, 0.08f);
            bool throws = (kind == PowerKind.Fast || heavy) && index != ShardGazeIndex && index != CrystalPowerRules.RocCall;
            if (throws && !p.InVehicle && p.Anim != null) _throw = 0f;
            Teach(index);
        }

        /// <summary>The right hand, or the chest when there is no rig to ask.</summary>
        private static Vector3 HandPoint(PlayerController p)
        {
            return p.Rig != null && p.Rig.HandR != null && !p.InVehicle ? p.Rig.HandR.position : p.ChestPosition + p.transform.forward * 0.4f;
        }

        /// <summary>Runs the throwing arm from the cast to the end (Sunbolt used to leave it in the air).</summary>
        private void TickFeel(PlayerController p)
        {
            if (_throw < 0f) return;
            bool free = p.Anim != null && !p.IsRagdolled && !p.IsDead && !p.InVehicle;
            _throw += Time.deltaTime / ThrowSeconds;
            if (free) p.Anim.ThrowT = _throw < 1f ? Mathf.Lerp(0.34f, 1f, _throw) : -1f;
            if (_throw >= 1f || !free) _throw = -1f;
        }

        private static readonly string[] MoveIds = { "power.cinderfall", "power.voltdash", "power.nulldart", "power.needles", "power.garden" };

        /// <summary>The book of moves: the card of a power goes away once it was used.</summary>
        private static void Teach(int index)
        {
            if (index >= CrystalPowerRules.First && index < CrystalPowerRules.Count) MoveBook.Used(MoveIds[index - CrystalPowerRules.First]);
        }

        /// <summary>Puts the power wheel and the five newer powers into the book of moves (from the wheel's boot step).</summary>
        public static void AddMoves()
        {
            const string group = "Crystal powers";
            MoveBook.Add("power.wheel", group, "Power wheel", "Hold O (or the back mouse button)", "Hold LB + D-pad left",
                "Time slows and all your crystal powers stand around you, sorted by family. Point at one with the mouse or the right stick and let go to choose it.");
            MoveBook.Add(MoveIds[0], group, "Cinderfall", "1 to 4, or B", "D-pad", "Ember, heavy. Aim at the street up to 35 m away: a burning crystal comes down there, throws foes apart and leaves crystals that burn for 4 seconds.");
            MoveBook.Add(MoveIds[1], group, "Volt Dash", "1 to 4, or B", "D-pad", "Storm, movement. You become a bolt for 12 m the way you walk, or straight ahead. Every foe on the line is struck.");
            MoveBook.Add(MoveIds[2], group, "Null Dart", "1 to 4, or B", "D-pad", "Void, fast. Three shards that turn toward the foe in front of you. The last one marks it and pulls it a step closer.");
            MoveBook.Add(MoveIds[3], group, "Glass Needles", "1 to 4, or B", "D-pad", "Glass, fast. Five splinters in a fan, strongest up close. Two in the same foe leave the Glassbound mark.");
            MoveBook.Add(MoveIds[4], group, "Shardfall Garden", "1 to 4, or B", "D-pad", "Glass, heavy. Blades of glass break out of the ground in a line of 14 m and lift whoever stands there.");
        }

        // ================================================================== unlocking

        /// <summary>What the running game knows about the player, for the unlock rule.</summary>
        private PowerUnlockFacts Facts()
        {
            PowerUnlockFacts f = new PowerUnlockFacts();
            f.FreeRoam = Game.Root != null && Game.Root.FreeRoam;
            f.Story = Game.Missions != null ? Game.Missions.StoryProgress : 0;
            f.Stones = Game.Collectibles != null && Game.Collectibles.Stones != null ? Game.Collectibles.Stones.Count : 0;
            f.KnowsStorm = Unlocked[CrystalPowerRules.StaticLance] || Unlocked[CrystalPowerRules.RocCall];
            f.KnowsVoid = Unlocked[CrystalPowerRules.MirageStep] || Unlocked[CrystalPowerRules.GravityWell] || Unlocked[CrystalPowerRules.GhostFrequency];
            f.KnowsGlass = Unlocked[CrystalPowerRules.GlassSight] || Unlocked[CrystalPowerRules.CanalMend];
            return f;
        }

        /// <summary>Opens what has been earned (twice a second) and says so when there is room on screen.</summary>
        private void SyncCrystalPowers(float dt)
        {
            _castIndex = -1;
            float now = Time.unscaledTime;
            if (now >= _ranksAt) ReadRanks();
            if (!Game.IsPlaying)
            {
                if (Game.State == GameState.Title || Game.State == GameState.Loading) ForgetRunning();
                return;
            }
            if (now >= _unlockCheckAt)
            {
                _unlockCheckAt = now + 0.5f;
                PowerUnlockFacts facts = Facts();
                for (int i = CrystalPowerRules.First; i < CrystalPowerRules.Count; i++)
                {
                    if (Unlocked[i] || !CrystalPowerRules.Open(i, facts)) continue;
                    Unlocked[i] = true;
                    _tellAbout |= 1 << i;
                    // Behind the welcome and the other unlocks, so each can be read.
                    if (_tellAt < 0f) _tellAt = 11f;
                }
            }
            if (_tellAbout == 0) return;
            bool busy = Game.Missions != null && Game.Missions.Active != null || Game.Cam != null && Game.Cam.InCinematic || Game.Hud == null || GInput.GameplayBlocked;
            if (busy)
            {
                _tellAt = Mathf.Max(_tellAt, 4f);
                return;
            }
            _tellAt -= dt;
            if (_tellAt > 0f) return;
            _tellAt = -1f;
            Announce(_tellAbout);
            _tellAbout = 0;
        }

        /// <summary>Back at the title screen or loading: nothing that was in the air belongs to the next session.</summary>
        private void ForgetRunning()
        {
            if (_dashing && Game.Player != null) EndDash(Game.Player, true);
            _tellAbout = 0;
            _tellAt = -1f;
            _throw = -1f;
            _dartsLeft = 0;
            _dartAim = null;
            _crushIn = 0f;
            _dashSpare = 0f;
            for (int i = 0; i < _cinders.Length; i++) _cinders[i].Live = false;
            for (int i = 0; i < _pulls.Length; i++) _pulls[i].Who = null;
            _bladeNext = _bladeAt.Count;
            _cut.Clear();
            _cutThings.Clear();
            ForgetFacets();
        }

        private static void Announce(int which)
        {
            // Free Roam opens everything at once and says so in one banner of its own (TravelPowers).
            if (Game.Root != null && Game.Root.FreeRoam) return;
            string names = "";
            int count = 0, last = CrystalPowerRules.First, said = 0;
            for (int i = CrystalPowerRules.First; i < CrystalPowerRules.Count; i++) if ((which & (1 << i)) != 0) { count++; last = i; }
            for (int i = CrystalPowerRules.First; i < CrystalPowerRules.Count; i++)
            {
                if ((which & (1 << i)) == 0) continue;
                names += (said == 0 ? "" : said == count - 1 ? " and " : ", ") + Spells[i].Name;
                said++;
            }
            string wheel = Pad.Connected && Pad.LastUsed ? "Hold " + Pad.Tag(PadButton.LB) + " + D-pad left to choose." : "Hold O to choose.";
            Color light = PowerFx.LightOf(CrystalPowerRules.FamilyOf(last));
            Game.Hud.Banner(count == 1 ? "NEW CRYSTAL POWER" : "NEW CRYSTAL POWERS", names + ". " + wheel, light, 5.5f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.Power, 0.6f);
            MoveBook.Teach("power.wheel");
            if (count == 1) MoveBook.Teach(MoveIds[last - CrystalPowerRules.First]);
        }

        // ================================================================== for testing in Play mode

        /// <summary>Opens a power, fills the energy and casts it at once. For trying things out.</summary>
        public static bool DebugCastPower(int index)
        {
            Abilities a = Game.Abilities;
            if (a == null || index < 0 || index >= Spells.Length) return false;
            a.Unlocked[index] = true;
            a.Energy = a.MaxEnergy;
            a._cooldown[index] = 0f;
            a.Selected = index;
            return a.Cast(index);
        }
    }
}
