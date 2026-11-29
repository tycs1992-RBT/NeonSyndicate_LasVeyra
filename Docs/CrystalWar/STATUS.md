# Crystal War: sprint ledger

The ledger for the Crystal War sprints. A new build session reads this first and continues from the first unfinished
step; a finished step is never rebuilt.

**Evidence ladder** (the highest rung a result has reached): SOURCE IMPLEMENTED (written, compiles in the offline
checks, offline tests pass) < UNITY COMPILED < UNITY PLAYED < OWNER ACCEPTED. A build session without Unity can reach
SOURCE IMPLEMENTED only. Nothing in this sprint has been run in Unity.

## Sprint CW1: Heartshard Siege

Branch `feature/04oh-ascension-art-foundation`. Started 2026-11-29 from commit `9affc809` (2026-11-03).

| Step | What | State | Commit | Evidence |
|---|---|---|---|---|
| 1 | Design page `Docs/CrystalWar/DESIGN.md` and this ledger | Done | (this commit) | Docs only |
| 2 | Pure rules: KeepCatalog, SiegeBook, OnslaughtRules, StrainRules, WarClockRules, tests | Not started | | |
| 3 | Save block CrystalWarSave (owner decision A) | Not started | | |
| 4 | Keep placement and the keep built in code | Not started | | |
| 5 | Garrison | Not started | | |
| 6 | The siege runtime | Not started | | |
| 7 | Strains, Hearthspire infusion, WAR pause tab | Not started | | |
| 8 | Claim and Shatter outcomes, War Clock | Not started | | |
| 9 | Proof route (NOT RUN) | Not started | | |
| 10 | F2 War page, `[CW1]` log lines, docs | Not started | | |

## Baseline (before any CW1 change)

Measured on the fetched head `9affc809` in a Linux build container (no Unity, no GPU). Every later result is judged
against these numbers.

- **CI on GitHub for `9affc809`:** both workflows that run on this branch passed: "04OH art-proof source validation"
  (runs 362 and 363) and "WR02-C route source checks" (runs 75 and 76).
- **Local copy of both CI workflows:** all 60 commands passed (exit code 0), including every FBX parser step.
- **The "Original owners, intake and metadata" step**, command by command: check_ascension_04oh 28 of 28,
  check_living_frontier_04og 15 of 15, check_art_revolution_h2 110 of 110, check_gothic_heart_h3 78 of 78,
  test_fbx_skin_h5 OK, check_real_malik_h5 48 of 48, check_production_malik_h6 52 of 52, check_living_malik_h7 58 of
  58, check_living_hero_h8 26 of 26, test_art_drop_04oh OK, check_unity_metadata_04c passed (2843 metadata files),
  the twelve configuration syntax check 0 syntax errors in 12 configurations, `git diff --check` clean,
  `git lfs fsck` OK.
- **check_living_cast_h8s.py** (not part of CI): 45 of 51. Six inherited failures, all from work before CW1: the frozen
  owners Game.cs, PlayerCamera.cs, HumanoidPose.cs, ImportedVisual04OD.cs and SaveSystem.cs differ from its baseline
  `ae5003fc`, and "Every added or changed binary is stored in Git LFS" fails for earlier art commits.
- **Managed reference compile** (as wr02c-route-source.yml runs it, older Unity 2021.3 references, classic input,
  Built-in): baseline commit `5ba215f9` 48 errors, working tree 48 errors, 0 introduced, 1299 source files. The 48 are
  Unity 6 APIs the older references do not have; they are not a Unity compile.

## What already exists (checked in the code before building)

- **StrongholdSystem and StrongholdBook** (`Gameplay/Strongholds`): three sites (Hearthspire Keep, the home; Galehook
  Redoubt and Sunscar Bastion, rival forts), a five second capture at the core, one-time echoes infused at the
  Hearthspire core (the Resonance counter, capped at two). **StrongholdPlacement** probes outskirts plots. The
  **Citadel kit** (CitadelKit03A2, CitadelGeometry03A2) builds arches, columns, banners, crystals and lancets in code.
- **TerritorySystem** with its relay defense; the **Holdout, Swarm and Crystal Muster** event kinds; the **Defend and
  Survive** quest steps. All are separate systems tied to their own events and quests; CW1 does not reuse their state.
- **CreatureDirector** spawning (`Spawn`, `SpawnGroup`, `DespawnTag`) and its quality caps
  (`CreatureEcology.Caps`: 8, 12, 18 and 22 bodies for Low, Medium, High and Ultra).
- **NpcController** roles (`ForceRole`: Rifleman, Rusher, Heavy, Marksman, Engineer), tactics, champions
  (`MakeChampion`, `LootArmory.Promote`) and armour plates (`EquipArmor`). **TacticalTurret.Deploy** builds a turret
  that folds away after 34 seconds.
- **ResonanceSystem.BurstFired** is an event with the target and its mark (ResonanceState).
- **Gangs**: eight gangs, each with a Turf district. Ember Court holds the Ash Underpass, Static Saints the Grave
  Frequency, Brass Tower Union the Brass Projects. **FactionSystem** reputation (`AddRep`), faction ids
  `ember_court`, `static_saints`, `brass_union`; the rivals are Brass Tower Union, the Hollow Cult and Ember Court.
- **LootArmory** grants (`NewGun`, `AddToBackpack`, `SpawnDrop`), **GearScoreRules** and **GearScore** (city tier,
  enemy scaling that applies to every fighter met).
- **The Fantasy acceptance proof** (FantasyAcceptanceV1 in the Editor, FantasyProofV1 at runtime,
  `tools/verify_fantasy_world.ps1`, `VerifyFantasyWorld.cmd`).
- **Names that differ from the prompt:** the Brass Tower Union's faction id is `brass_union`; the creature body caps
  live in `CreatureEcology.Caps` (CreatureLogic.cs); there is no `Game.X` field for the war (Game.cs is byte-frozen),
  the system keeps its own static `CrystalWarSystem.Instance` like `StarterHabitat.Instance`.
