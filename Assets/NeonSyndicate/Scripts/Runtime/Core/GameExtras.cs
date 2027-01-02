using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Starts and resets the systems that came after the original boot list, so Game.cs and GameRoot.cs stay as they are.
    /// Boot runs once, inside the "Crystal war" boot step: every step is wrapped, so one failure cannot stop the game.
    /// A system must not use other systems before its first Update; menus, HUD and phone do not exist yet at boot.
    /// </summary>
    public static partial class GameExtras
    {
        /// <summary>Called by CrystalWarSystem.Init, the last gameplay step of the boot.</summary>
        public static void Boot(Transform systems, CityLayout layout)
        {
            Step("Hair strands", LiveHairMaterials.Begin);
            Step("Solid stone", () => LookSolid.Build(true));
            Step("Move book", MoveBook.Init);
            Step("First steps", () => Add<FirstSteps>(systems, "First steps").Init());
            Step("Melee impact", () => Add<MeleeImpact>(systems, "Melee impact").Init());
            Step("Gun feel", () => Add<GunFeelSystem>(systems, "Gun feel").Init());
            Step("Gun looks", () => LookGunFx.Init(systems));
            Step("Power sounds", () => PowerSounds.Init(systems));
            Step("Power wheel", () => Add<PowerWheel>(systems, "Power wheel").Init());
            Step("Mark fusions", () => Add<MarkFusionSystem>(systems, "Mark fusions").Init());
            Step("Arm weapons", () => Add<ArmWeapons>(systems, "Arm weapons").Init());
            Step("Loot gauntlet card", LootGauntletCard.Init);
            Step("Rain", () => Add<LookRain>(systems, "Rain").Init());
            Step("Landmarks", () => LookLandmarks.Build(layout, null));
            Step("Night look", () => LookNight.Begin(layout));
            Step("Far lights", () => LookFarLights.Begin(layout));
            Step("Wild detail", () => LookWildDetail.Build(layout));
            Step("Open land", () => LookLand2.Build(layout));
            Step("Snow land", () => LookSnow2.Build(layout));
            Step("Conduits", () => LookConduits.Build(layout));
            Step("Road life", () => Add<LookRoadLife>(systems, "Road life").Init());
            Step("Sky drift", () => { LookSkyDrift.Build(systems); LookSkyDrift.Show(Settings.SkySights); });
            Step("Sky life", () => LookSkyLife.Init(systems));
            Step("Street life", () => Add<LookStreetLife>(systems, "Street life").Init());
            Step("Richer Veil", () => Add<LookVeil>(systems, "Richer Veil").Init());
            Step("Home base", () => Add<HearthSystem>(systems, "Home base").Init());
            Step("Proving Ring", () => Add<RingSystem>(systems, "Proving Ring").Init());
            Step("Hordes", () => Add<HordeSystem>(systems, "Hordes").Init());
            Step("Sky hunters", () => Add<SkyHunters>(systems, "Sky hunters").Init());
            Step("Heartfall", () => Add<HeartfallSystem>(systems, "Heartfall").Init());
            Step("Artifacts", () => Add<ArtifactEffects>(systems, "Artifacts").Init());
            Step("Gun traits", () => Add<GunTraitSystem>(systems, "Gun traits").Init());
            Step("Turf", () => Add<TurfSystem>(systems, "Turf").Init());
            Step("Music on foot", () => Add<FootMusic>(systems, "Music on foot").Init());
            Step("Step sounds", () => Add<StepSounds>(systems, "Step sounds").Init());
            Step("Blow sounds", () => Add<BlowSounds>(systems, "Blow sounds").Init());
            Step("Town sounds", () => Add<TownSounds>(systems, "Town sounds").Init());
            Step("Garage doors", () => Add<GarageDoors>(systems, "Garage doors").Init());
            Step("Bike tricks", () => Add<BikeTricks>(systems, "Bike tricks").Init());
            Step("Outer lands", () => Add<OutlandSystem>(systems, "Outer lands").Init());
            Step("World objects", () => Add<WorldObjects>(systems, "World objects").Init());
            Step("Places", () => Add<PlaceSystem>(systems, "Places").Init());
            Step("Voices", () => Add<VoicePlayer>(systems, "Voices").Init());
            Step("Avenues", () => Add<Avenues>(systems, "Avenues").Init(layout));
            Step("Boss show", () => Add<BossShow>(systems, "Boss show").Init());
            Step("Next steps", () => Add<NextStepSystem>(systems, "Next steps").Init());
            Step("Foe rim", () => LookFoes.Begin());
            Step("Far details", () => Add<LookThrift>(systems, "Far details").Init());
            Step("Edge ward", () => Add<LookEdgeWard>(systems, "Edge ward").Init());
            Step("Hair", () => LiveHairMaterials.HairSet());
        }

        /// <summary>Called by CombatDirector.ResetStatics (Enter Play Mode without a domain reload starts clean).</summary>
        public static void ResetStatics()
        {
            MoveBook.ResetStatics();
            LookLand2.ResetStatics(); LookSnow2.ResetStatics();
            LootWorldLayout.ResetStatics();
            LookThrift.ResetStatics();
            MeleeImpact.ResetStatics();
            MeleeHud.ResetStatics();
            GunFeelSystem.ResetStatics();
            LookGunFx.ResetStatics();
            PowerSounds.ResetStatics();
            PowerWheel.ResetStatics();
            MarkFusionSystem.ResetStatics();
            ArmWeapons.ResetStatics();
            WorldObjectLook.ResetStatics();
            Reliquary.ResetStatics();
            ArtifactLook.ResetStatics();
            Artifacts.ResetStatics();
            RelicMods.ResetStatics();
            ArtifactEffects.ResetStatics();
            GuardianBrain.ResetStatics();
            PlaceKiln.ResetStatics();
            PlaceChoir.ResetStatics();
            PlaceTide.ResetStatics();
            PlaceCage.ResetStatics();
            PlaceRime.ResetStatics();
            PlaceWell.ResetStatics();
            LookGround.ResetStatics();
            LookPowerBurst.ResetStatics();
            PlaceSounds.ResetStatics();
            ObjectSounds.ResetStatics();
            StoryWalk.ResetStatics();
            PrologueDuel.ResetStatics();
            HeartWalk.ResetStatics();
            FightWalk.ResetStatics();
            StoryEnding.ResetStatics();
            StoryTune.ResetStatics();
            CreditsRoll.ResetStatics();
            FirstSteps.ResetStatics();
            LookRain.ResetStatics();
            LookRoadLife.ResetStatics();
            LookPeople.ResetStatics();
            LookLifeProps.ResetStatics();
            LookStreetLife.ResetStatics();
            LookStreetMusic.ResetStatics();
            LookVeil.ResetStatics();
            HearthSystem.ResetStatics();
            RingSystem.ResetStatics();
            RingPlace.ResetStatics();
            HordeSystem.ResetStatics();
            SkyHunters.ResetStatics();
            HeartfallSystem.ResetStatics();
            EchoLooks.ResetStatics();
            GunTraitSystem.ResetStatics();
            TurfSystem.ResetStatics();
            FootMusic.ResetStatics();
            RecordedSounds.ResetStatics();
            StepSounds.ResetStatics();
            BlowSounds.ResetStatics();
            TownSounds.ResetStatics();
            QuestWalk.ResetStatics();
            MenuDebug.ResetStatics();
            GarageDoors.ResetStatics();
            BikeTricks.ResetStatics();
            PhoneNews.ResetStatics();
            OutlandSystem.ResetStatics();
            WorldObjects.ResetStatics();
            PlaceSystem.ResetStatics();
            PlaceStorm.ResetStatics();
            CalmHud.ResetStatics();
            VoicePlayer.ResetStatics();
            Avenues.ResetStatics();
            LookProps.ResetStatics();
            BossShow.ResetStatics();
            NextStepSystem.ResetStatics();
            NewPlayerGate.ResetStatics();
            UIHead.ResetStatics();
            LookKids.ResetStatics();
            InteriorPalette.ResetStatics();
            LookBossBodies.ResetStatics();
        }

        /// <summary>Adds a system component on its own object under the game's systems.</summary>
        public static T Add<T>(Transform systems, string name) where T : Component
        {
            GameObject go = new GameObject(name);
            if (systems != null) go.transform.SetParent(systems, false);
            return go.AddComponent<T>();
        }

        private static void Step(string what, Action a)
        {
            float from = Time.realtimeSinceStartup;
            try { a(); }
            catch (Exception e) { Log.Exception("Extra system: " + what, e); }
            from = Time.realtimeSinceStartup - from;
            if (from >= 0.15f) Log.Info("[LOAD] extra system " + what + " took " + from.ToString("0.00") + " s.");
        }
    }
}
