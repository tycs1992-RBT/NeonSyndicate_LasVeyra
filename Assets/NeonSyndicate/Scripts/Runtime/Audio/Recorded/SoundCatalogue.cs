using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>One sound the game can make by itself.</summary>
    public sealed class MadeSound
    {
        /// <summary>Its name in the game, the name a recording is asked for with.</summary>
        public string Name;
        /// <summary>The file of its bank under Scripts/Runtime.</summary>
        public string Bank;
        /// <summary>True when it is played in a loop.</summary>
        public bool Loop;
        /// <summary>Samples per second.</summary>
        public int Rate = AudioSynth.Rate;
        /// <summary>Works the samples out (plain maths).</summary>
        public Func<float[]> Make;

        /// <summary>The name of its file: Resources/Sound/Effects/(slug).ogg.</summary>
        public string Slug { get { return RecordedRules.Slug(Name); } }
    }

    /// <summary>
    /// Every effect the game makes, bank by bank, with the exact name it asks RecordedSounds with. The tests walk through it (every
    /// bank has a sound for every id), the list for the sound design is written from it, and the debug menu can play it. The
    /// music layers and the voices are not here: they have files of their own.
    /// </summary>
    public static class SoundCatalogue
    {
        /// <summary>The kinds of venue that have a room tone.</summary>
        private static readonly string[] Rooms = { "archive", "bondkeeper", "clinic", "depot", "dispatch", "forge", "garage", "inn", "lofts", "observatory", "office", "pressure" };

        /// <summary>All of them, in the order of the banks.</summary>
        public static List<MadeSound> All()
        {
            List<MadeSound> all = new List<MadeSound>(700);
            for (int i = 0; i < (int)SfxId.Count; i++)
            {
                SfxId id = (SfxId)i;
                Add(all, id.ToString(), "Audio/AudioSynth.cs", AudioSynth.IsLoop(id), () => AudioSynth.Make(id));
            }
            Add(all, SfxId.PhoneRing + " loop", "Audio/AudioSynth.cs", true, () => AudioSynth.Make(SfxId.PhoneRing));
            Add(all, "SnowStep", "Audio/SnowStepSound.cs", false, SnowStepSound.Make);
            Own(all);
            Fight(all);
            Guns(all);
            World(all);
            Under(all);
            return all;
        }

        /// <summary>The name of a clip of the hidden places. The chord of the Reliquary has one name for all its mixes.</summary>
        public static string PlaceName(PlaceClip c, int index) { return c == PlaceClip.RelicChord ? "Place " + c : "Place " + c + " " + index; }

        private static void Add(List<MadeSound> all, string name, string bank, bool loop, Func<float[]> make)
        {
            all.Add(new MadeSound { Name = name, Bank = bank, Loop = loop, Make = make });
        }

        private static void Own(List<MadeSound> all)
        {
            int steps = 27 * LookStepRules.Variations, extras = Enum.GetValues(typeof(StepExtra)).Length * LookStepRules.ExtraVariations;
            for (int i = 0; i < steps + extras; i++)
            {
                int n = i;
                Add(all, "Step " + n, "Audio/Foley/StepSounds.cs", false, () => StepSounds.MakeOne(n));
            }
            int blows = Enum.GetValues(typeof(BlowSet)).Length * LookBlowRules.Variations;
            for (int i = 0; i < blows; i++)
            {
                int n = i;
                Add(all, BlowSounds.NameOf(n), "Audio/Foley/BlowSounds.cs", false, () => BlowSounds.MakeOne(n));
            }
            foreach (HandSound s in Enum.GetValues(typeof(HandSound)))
                for (int f = 0; f < 4; f++)
                {
                    HandSound hand = s;
                    WarFamily family = (WarFamily)f;
                    Add(all, "Hand " + hand + " " + family, "Audio/HandSounds.cs", hand == HandSound.BeamLoop, () => HandSounds.Make(hand, family));
                }
            foreach (FamilySound s in Enum.GetValues(typeof(FamilySound)))
                for (int f = 0; f < 4; f++)
                    for (int v = 0; v < BattleSounds.Variants; v++)
                    {
                        FamilySound what = s;
                        WarFamily family = (WarFamily)f;
                        int take = v;
                        Add(all, "Battle " + what + " " + family + " " + take, "Audio/BattleSounds.FamilyPlay.cs", false, () => BattleSounds.MakeFamily(what, family, take));
                    }
            foreach (BattleSounds.Clip c in Enum.GetValues(typeof(BattleSounds.Clip)))
            {
                FamilySound first;
                if (c == BattleSounds.Clip.Count || BattleSounds.IsFamilyClip(c, out first)) continue;
                for (int f = 0; f < 4; f++)
                {
                    BattleSounds.Clip clip = c;
                    WarFamily family = (WarFamily)f;
                    Add(all, "Battle " + clip + " " + family, "Core/Look/BattleSounds.cs", false, () => BattleSounds.Make(clip, family));
                }
            }
            for (int i = 0; i < (int)PowerSounds.Clip.Count; i++) { PowerSounds.Clip c = (PowerSounds.Clip)i; Add(all, "Crystal power " + c, "Audio/PowerSounds.cs", false, () => PowerSounds.Make(c)); }
            for (int i = 0; i < (int)ArmSounds.Clip.Count; i++) { ArmSounds.Clip c = (ArmSounds.Clip)i; Add(all, "Arm " + c, "Gameplay/Arms/ArmSounds.cs", c == ArmSounds.Clip.Charge, () => ArmSounds.Make(c)); }
            for (int i = 0; i < (int)MarkFusionSounds.Clip.Count; i++) { MarkFusionSounds.Clip c = (MarkFusionSounds.Clip)i; Add(all, "Fusion " + c, "Combat/MarkFusionSounds.cs", false, () => MarkFusionSounds.Make(c)); }
            for (int i = 0; i < (int)TravelSounds.Clip.Count; i++) { TravelSounds.Clip c = (TravelSounds.Clip)i; Add(all, "Travel " + c, "Audio/TravelSounds.cs", c == TravelSounds.Clip.Wind, () => TravelSounds.Make(c)); }
        }

        private static void Fight(List<MadeSound> all)
        {
            for (int i = 0; i < (int)CombatSounds.Clip.Count; i++) { CombatSounds.Clip c = (CombatSounds.Clip)i; Add(all, "Combat " + c, "Audio/CombatSounds.cs", false, () => CombatSounds.Make(c)); }
            for (int i = 0; i < (int)SwarmSounds.Clip.Count; i++)
                for (int k = 0; k < 4; k++) { SwarmSounds.Clip c = (SwarmSounds.Clip)i; int kind = k; Add(all, "Swarm " + c + " " + (SwarmKind)kind, "Audio/SwarmSounds.cs", false, () => SwarmSounds.Make(c, kind)); }
            for (int i = 0; i < (int)HordeBossSounds.Clip.Count; i++)
                for (int k = 0; k < 4; k++) { HordeBossSounds.Clip c = (HordeBossSounds.Clip)i; int family = k; Add(all, "Horde boss " + c + " " + (WarFamily)family, "Audio/HordeBossSounds.cs", false, () => HordeBossSounds.Make(c, family)); }
            for (int i = 0; i < (int)BossShowSounds.Clip.Count; i++) { BossShowSounds.Clip c = (BossShowSounds.Clip)i; Add(all, "Boss Show " + c, "Creatures/BossShow/BossShowSounds.cs", false, () => BossShowSounds.Make(c)); }
            for (int i = 0; i < (int)StrainSounds.Clip.Count; i++) { StrainSounds.Clip c = (StrainSounds.Clip)i; Add(all, "Strain " + c, "Gameplay/CrystalWar/StrainSounds.cs", false, () => StrainSounds.Make(c)); }
            for (int i = 0; i < (int)CreatureSounds.Clip.Count; i++) { CreatureSounds.Clip c = (CreatureSounds.Clip)i; Add(all, "Creature " + c, "Audio/CreatureSounds.cs", false, () => CreatureSounds.Make(c)); }
            for (int i = 0; i < (int)PetSounds.Clip.Count; i++) { PetSounds.Clip c = (PetSounds.Clip)i; Add(all, "Pet " + c, "Gameplay/Bonds/PetSounds.cs", false, () => PetSounds.Make(c)); }
            for (int i = 0; i < (int)TamingSounds.Clip.Count; i++) { TamingSounds.Clip c = (TamingSounds.Clip)i; Add(all, "Taming " + c, "Gameplay/Bonds/TamingSounds.cs", false, () => TamingSounds.Make(c)); }
        }

        private static void Guns(List<MadeSound> all)
        {
            for (int i = 0; i < (int)LookGunSounds.Clip.Count; i++) { LookGunSounds.Clip c = (LookGunSounds.Clip)i; Add(all, "Gun " + c, "Audio/LookGunSounds.cs", false, () => LookGunSounds.Make(c)); }
            for (int i = 0; i < (int)GunFeelSounds.Clip.Count; i++) { GunFeelSounds.Clip c = (GunFeelSounds.Clip)i; Add(all, "Gun feel " + c, "Combat/GunFeelSounds.cs", false, () => GunFeelSounds.Make(c)); }
            for (int i = 0; i < (int)GunTraitSounds.Clip.Count; i++) { GunTraitSounds.Clip c = (GunTraitSounds.Clip)i; Add(all, "Gun trait " + c, "Combat/GunTraitSounds.cs", false, () => GunTraitSounds.Make(c)); }
            for (int i = 0; i < (int)CrystalSounds.Clip.Count; i++) { CrystalSounds.Clip c = (CrystalSounds.Clip)i; Add(all, "Crystal " + c, "Audio/CrystalSounds.cs", CrystalSounds.IsLoop(c), () => CrystalSounds.Make(c)); }
            for (int i = 0; i < (int)LootSounds.Clip.Count; i++) { LootSounds.Clip c = (LootSounds.Clip)i; Add(all, "Loot " + c, "Audio/LootSounds.cs", false, () => LootSounds.Make(c)); }
            for (int i = 0; i < (int)GadgetSounds.Clip.Count; i++) { GadgetSounds.Clip c = (GadgetSounds.Clip)i; Add(all, "Gadget " + c, "Audio/GadgetSounds.cs", false, () => GadgetSounds.Make(c)); }
        }

        private static void World(List<MadeSound> all)
        {
            for (int i = 0; i < (int)CrystalWarSounds.Clip.Count; i++) { CrystalWarSounds.Clip c = (CrystalWarSounds.Clip)i; Add(all, "Crystal War " + c, "Gameplay/CrystalWar/CrystalWarSounds.cs", c <= CrystalWarSounds.Clip.HumGlass || c == CrystalWarSounds.Clip.HorizonPull, () => CrystalWarSounds.Make(c)); }
            for (int i = 0; i < (int)HearthSounds.Clip.Count; i++) { HearthSounds.Clip c = (HearthSounds.Clip)i; Add(all, "Home " + c, "Gameplay/CrystalWar/HearthSounds.cs", false, () => HearthSounds.Make(c)); }
            for (int i = 0; i < (int)BreachSounds.Clip.Count; i++) { BreachSounds.Clip c = (BreachSounds.Clip)i; Add(all, "Breach " + c, "Audio/BreachSounds.cs", c == BreachSounds.Clip.Loop, () => BreachSounds.Make(c)); }
            for (int i = 0; i < (int)OutlandSounds.Clip.Count; i++) { OutlandSounds.Clip c = (OutlandSounds.Clip)i; Add(all, "Outland " + c, "World/Outlands/OutlandSounds.cs", c == OutlandSounds.Clip.Fire, () => OutlandSounds.Make(c)); }
            foreach (TownSound s in Enum.GetValues(typeof(TownSound))) { TownSound t = s; Add(all, "Town " + t, "Audio/Foley/TownSounds.cs", t == TownSound.RoofWind || t == TownSound.Insects, () => LookTownRules.Make(t)); }
            for (int i = 0; i < (int)LookRainSounds.Clip.Count; i++) { LookRainSounds.Clip c = (LookRainSounds.Clip)i; Add(all, "Rain " + c, "Core/Look/LookRainSounds.cs", c <= LookRainSounds.Clip.Trickle, () => LookRainSounds.Make(c)); }
            Add(all, "Veil whisper", "Core/Look/LookVeilSounds.cs", false, LookVeilSounds.Samples);
            Add(all, "Loot Chest Hum", "Gameplay/LootWorld.cs", true, LootWorld.HumSamples);
            Add(all, "Shardwood mineral canopy", "Audio/AudioManager.Frontier04OG.cs", true, () => FrontierSound04OG.Make(true));
            Add(all, "Oath Gallery stone resonance", "Audio/AudioManager.Frontier04OG.cs", true, () => FrontierSound04OG.Make(false));
            for (int i = 0; i < Rooms.Length; i++) { string kind = Rooms[i]; Add(all, "Original 04C " + kind + " room tone", "Gameplay/InhabitedCity/InhabitedResidents04C.cs", true, () => VenueRoomTones04E.For(kind, AudioSynth.Rate)); }
            for (int i = 0; i < (int)PlaceClip.Count; i++)
            {
                PlaceClip c = (PlaceClip)i;
                // The chord of the Reliquary is mixed from the tones he owns: thousands of mixes, one name.
                int count = c == PlaceClip.RelicChord ? 1 : PlaceSynth.Indices(c);
                for (int k = 0; k < count; k++)
                {
                    int index = c == PlaceClip.RelicChord ? 4095 : k;
                    all.Add(new MadeSound { Name = PlaceName(c, index), Bank = "Audio/PlaceSounds.Bank.cs", Loop = PlaceSynth.IsLoop(c), Rate = PlaceSynth.Rate, Make = () => PlaceSynth.Make(c, index) });
                }
            }
        }

        private static void Under(List<MadeSound> all)
        {
            for (int i = 0; i < UhAudioBank.Total; i++)
            {
                int n = i;
                if (!UhAudioBank.IsMusic(n)) Add(all, "Underheart 04E " + UhAudioBank.Name(n), "Audio/Underheart04ESounds.Runtime.cs", UhAudioBank.IsLooping(n), () => UhAudioBank.Make(n));
            }
        }
    }
}
