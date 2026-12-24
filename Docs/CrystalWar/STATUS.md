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
| 1 | Design page `Docs/CrystalWar/DESIGN.md` and this ledger | Done | ea3ea2d5 | Docs only |
| 2 | Pure rules: KeepCatalog, SiegeBook, OnslaughtRules, StrainRules, WarClockRules, tests | Done | 41b5ec46 | SOURCE IMPLEMENTED: 51 offline tests pass, 0 new compile errors |
| 3 | Save block CrystalWarSave (owner decision A), boot step and reset hub (decision B) | Done | f6f79f32, 502e63a7 | SOURCE IMPLEMENTED: 0 new compile errors, every CI command passes on the committed tree |
| 4 | Keep placement and the keep built in code | Done | ad6adaa2 | SOURCE IMPLEMENTED: 56 offline tests pass, 0 new compile errors; placement and looks NOT RUN in Unity |
| 5 | Garrison: the syndicate's crew, a champion captain, wall turrets | Done | e4221561 | SOURCE IMPLEMENTED: 0 new compile errors; one new data test (Unity only); fights NOT RUN in Unity |
| 6 | The siege: alert, pause, HUD, markers, shard ring, siphon, waves, Claim or Shatter panel | Done | ce8931bc | SOURCE IMPLEMENTED: 59 offline tests pass, 0 new compile errors; play NOT RUN in Unity |
| 7 | Strains (Chainflare, Overclock, Event Horizon), Hearthspire infusion, WAR pause tab | Done | 4d996cf3 | SOURCE IMPLEMENTED: 0 new compile errors; one new trigger test (Unity only); effects NOT RUN in Unity |
| 8 | After the choice: Claim (tribute, the counterattack), Shatter (loot burst, reputation, rebuild) | Done | be681650 | SOURCE IMPLEMENTED: 0 new compile errors; the clock's rules are covered by the step 2 tests; play NOT RUN in Unity |
| 9 | Proof route: Verify Crystal War window, `VerifyCrystalWar.cmd`, `tools/verify_crystal_war.ps1` | Done | 5fb9128f | SOURCE IMPLEMENTED, the route itself NOT RUN (no Unity here); runtime 0 new compile errors, the window checked against editor stand-ins |
| 10 | F2 War page, `[CW1]` log lines, sprint page, CLAUDE.md, RESUME_NEXT.md | Done | 65d94b2d | SOURCE IMPLEMENTED: 0 new compile errors; docs only otherwise |
| Review | Fixes from an independent read of the runtime code (below) | Done | 14d99720 | SOURCE IMPLEMENTED: 60 offline tests pass, 0 new compile errors |

## Checks at the end of the sprint

- **Local copy of both CI workflows** on the committed tree of every step: every command passed (62 of 62, the CW1
  guard added to the 60 of the baseline, plus its regression tests).
- **check_living_cast_h8s.py** (not part of CI): 46 of 51, one better than the baseline's 45. The five failures are the
  same inherited ones (Game.cs, PlayerCamera.cs, HumanoidPose.cs, ImportedVisual04OD.cs differ from `ae5003fc`, and the
  earlier art commits' Git LFS check); SaveSystem.cs now passes as a pinned owner decision.
- **Managed reference compile:** 48 errors in the baseline commit and 48 in the working tree, 0 introduced.
- **Offline tests:** 60 of 60 pass (the Unity-only data and trigger tests and the JsonUtility test wait for Unity's
  Test Runner).
- **GitHub CI:** both workflows passed on every CW1 push from step 3 to step 10 (`65d94b2d`); the step 2 push failed (a
  guard saw the new files before they were wired in) and was fixed in step 3. The results for the review-fix commit and
  this ledger commit are in the sprint's final report.

## Keep budget (step 4)

Every keep is the same frame, built in code (KeepGeometry, pure, tested): a 40 m square court with crenellated walls,
four corner towers, a gate with two gate towers, banners in the syndicate's colour, the Heartshard on its plinth, the
ward dome, three or four pylons and the shard ring.

| Part | Triangles |
|---|---|
| Walls, towers, gate, court and plinth (one mesh per surface) | 3,550 |
| Citadel kit pieces (arches, lancets, crystals, banners) | 4,352 |
| The Heartshard (two layers of shards) | up to 536 |
| Ward dome | 616 |
| Shard ring | 96 |
| Each pylon | 40 |
| **A keep with four pylons (Staticfane, Anchorhold)** | **about 9,310** |
| **A keep with three pylons (Cinderhall)** | **about 9,270** |

Small extra pieces (the turning core gem, its orbit ring, the weak points, the beams and the beacon) are counted exactly
in the `[CW1] ... placed at` Console line when the keep is built. **Colliders per keep:** 14 boxes (five wall runs, six
towers, the gate lintel, the court floor and the plinth), one sphere for the ward dome while the ward stands, and one
box per pylon: 18 for Cinderhall, 19 for Staticfane and Anchorhold. All are on the World layer. The rubble and the
rebuilding scaffold carry no colliders. Nothing of the city moves: a keep that finds no safe plot is skipped and says why
(F2 page, Console).

## Garrison (step 5)

When a keep's siege begins (or resumes) its garrison is raised in the court: the syndicate's own fighters (the game's
NpcController in the gang's colours, as hostile crew so a keep fight is a private war and not a street crime), each
with the squad role from the catalog (`ForceRole`: Rifleman, Rusher, Heavy, Marksman, Engineer, with their cover
tactics and guns), armour plates by keep level (`EquipArmor`), and health raised by the keep level. The captain is a
champion (`MakeChampion` with rolled affixes and the catalog name: Ash Marshal, Dead Air Deacon, Tower Steward), added
to the loot armory's champion list so its affixes, name plate and champion loot work as for every champion, with its
own "C" marker. TacticalTurrets stand on the corner towers (2, 3 and 2) and are rebuilt 4 seconds after one folds away
(25 seconds after one is broken). The gear score and city tier scale all of them through the game's own pass
(`GearScore.ScaleNewEnemies`, which scales every fighter the first time it is seen). The garrison never exceeds the
quality level's body cap (8, 12, 18, 22). Every body, living or fallen, and every turret (the wall turrets and any an
Engineer dropped) is removed the moment the fight stops (the player left, the siphon filled, the ward returned, the war
was reset); a fallen body otherwise lies 30 seconds. Fighters who fell, and a fallen captain, stay fallen when the same
siege resumes; a fresh siege (after the ward returned or a choice) raises the full garrison.

## The siege (step 6)

- **Alert on approach:** inside 48 m of a dormant keep (its walls stand 20 m out) the siege begins: banner, alarm, the
  garrison. The war is open at once in Free Roam and after the prologue in the story; it never starts during a story
  mission or a counterattack.
- **Pause, never punish:** beyond 70 m, after a fall, in the Veil or when a story mission begins, the siege pauses (the
  book's Abandon): the garrison goes, every broken pylon stays broken and the siphon keeps its progress. Back within ten
  minutes (thirty seconds if nothing was broken yet) it resumes; otherwise the ward returns at no cost.
- **Pylons:** only the player's own hits (a companion's count as the player's) and only at the keep break them; a shot
  from afar, the keep's own defenders, the police or a passing explosion just spark off and never start a siege.
- **Presence:** the keep being fought keeps the player present out to 95 m and at any height a jump or flight reaches,
  so chasing an attacker or flying over the walls does not end the fight.
- **Siphon:** 75 seconds of standing in the shard ring (5.4 m around the Heartshard); it waits outside the ring and
  never resets. The HUD says SIPHONING or STEP INTO THE SHARD RING.
- **Waves:** while the ward is down and the siphon runs, OnslaughtRules paces them (build up, a 3 to 5 second peak,
  fade, a 30 to 45 second lull) from the damage the player takes and the kills near him, spending a threat budget
  (base 6 x city tier x keep level x party 1). Bodies come through the game's own spawners at the court's doors:
  syndicate reinforcements and the keep's wave creature, never past the quality level's body cap. Only one wave body in
  four drops loot (reinforcements carry 15 in cash), so the siphon cannot be farmed.
- **Quiet:** while a fight runs, a local quiet lease (95 m) keeps the ambient spawners, world events and roaming
  champions out of the keep.
- **HUD:** one panel in the free strip at the top (between the health bars and the money block): the keep, what to do,
  pylon pips, the siphon bar, the wave, a claimed keep's tribute, a counterattack's timer; away from the keeps only an
  announced counterattack. The keep's "H" marker flashes on the minimap and map while it is fought.
- **Claim or Shatter:** a full siphon opens the panel, which pauses the game like a shop (mouse, keyboard and pad; Esc or
  B decides later and the Heartshard waits, its prompt reopens the panel). The first siphon at a keep also gives one
  guaranteed loot gun (Epic or better, straight into the backpack, or dropped by the ring if it is full); the book adds
  the Strain echo.

## Strains and the WAR tab (step 7)

- **Driven by `ResonanceSystem.BurstFired`** (the target and its mark). A Strain in one of the two sockets fires when a
  burst consumes a mark of its own family. Each has its own colour, shape and sound, and its name flashes under the
  crosshair for a moment:
  - **Chainflare** (Ember, on Kindled): arcs of flame leap from the target to the two nearest enemies within 12 m and
    leave them Kindled (orange, crackling chain sound).
  - **Overclock** (Storm, on Stormlit): 30 percent of the crystal bar (the energy bar, `Abilities.AddEnergy`) comes
    back in a blue electric surge from the target into the player (rising whine).
  - **Event Horizon** (Void, on Unmoored): a black core with a violet accretion ring opens for three seconds where the
    burst hit, throws down and drags every enemy within 10 m toward it (strongest at the edge, through the game's own
    knockdowns), then collapses with a violet boom that throws them outward and upward and hurts each by 35 percent of
    a burst hit. Bosses and great beasts are not moved. At most two at once.
- **Carrying an echo home:** the first siphon at a keep gives its echo (the book keeps it as carried). At Hearthspire's
  core the war adds its own prompt, "Infuse the Crystal War echo", through a new partial `StrongholdSystem.CrystalWar.cs`
  that only reads the stronghold (core point, claimed, no stronghold echo waiting, the core's own safety rule). The
  stronghold Resonance counter, echoes, tiers and sockets are untouched. If a world has no Hearthspire, Pause > WAR
  offers the infusion instead, so an echo is never stranded.
- **WAR pause tab** (Order 36, beside STRONGHOLDS at 37): the keeps with their syndicate, family, state and level, the
  selected keep's details and MARK ON THE GPS (the player waypoint). The core, its sockets (now up to six) and all sixteen
  Strains moved to Pause > CRYSTALS (Order 8, `UI/CrystalPage*.cs`), beside the two hands and the facets of the powers.

## After the choice (step 8)

- **Claim:** the keep's banners, beacon and "H" marker turn Malik's colour (cyan). Tribute builds up for every in-game
  day (Cinderhall 450 and 2 ember crystal, Staticfane 500 and 2 regulator cogs, Anchorhold 550 and 1 void thread),
  stored for up to three days; the Heartshard's prompt collects it in the game's own money (`Economy.Earn`) and
  materials (`MaterialStore.Add`). No new currency.
- **The counterattack (one per claim in CW1):** planned 8 to 14 in-game hours after the claim, announced with a banner and
  a HUD line at least two in-game hours ahead, postponed while a story mission or another fight runs. A player at the
  keep fights it for two minutes with the same wave director, the attackers coming from outside the walls; holding it
  adds half a day of tribute. A short step away is forgiven: the hold timer waits and the HUD counts down ten seconds
  (COME BACK). A player who stays away longer, or falls, loses at most a quarter of the stored tribute (the book's loss
  cap). Either way an aftershock ward of one in-game day follows. Strains, levels and Bonds are never taken.
- **Shatter:** one large loot burst at the plinth (two guns, three from keep level 3, Rare or better and raised by the
  gear score; four piles of money worth the daily tribute times two plus the level; the same of the keep's material),
  -35 reputation with the keep's syndicate and +20 with its rival. The keep lies in ruins for a day, then shows a
  rebuilding scaffold, and stands again after seven in-game days, a level stronger.

## Proof route (step 9, NOT RUN)

- **How to run it:** double-click `VerifyCrystalWar.cmd` at the repository root (it runs `tools/verify_crystal_war.ps1`,
  which finds Unity 6000.3.16f1 the same way the Fantasy launcher does and opens the project with
  `-executeMethod NeonSyndicate.Editor.CrystalWarProofWindow.OpenFromCommandLine`), or in an open editor choose
  Neon Syndicate > Acceptance > Verify Crystal War and press Run.
- **What it does:** backs up every save file to `UserBackups/CrystalWarProof/<timestamp>/`, opens the game scene,
  enters Play Mode, starts Free Roam, and runs `CrystalWarProof`: for each keep that stands in this world, four Game
  view pictures from a fixed spot outside the walls (before, ward down, siphon with the HUD bar, claimed), driving the
  siege with the war's debug requests while the player is kept unharmed. Then it writes `proof.json` (keeps, positions,
  triangles, colliders, the book's state after each step, every picture, observed Console errors) and stops Play Mode.
  Output: `UserCaptures/CrystalWarProof/<timestamp>/` (git-ignored). The route never saves the game.
- **Evidence:** NOT RUN. The runtime part compiles offline with 0 new errors; the Editor window is outside the offline
  compile (it needs the Unity editor library), so it was compiled against small stand-ins for the editor calls it uses:
  no errors in its file. A finished route is evidence to look at, not acceptance.

## Review fixes (after step 10)

An independent read of the new runtime code (no Unity run) found no crash or soft-lock and these gameplay holes, all
fixed in one commit:

1. A paused and resumed siege raised the whole garrison and a new champion again (farmable): now only the survivors
   come back (`GarrisonRecord`), and the record is forgotten when the ward returns, the choice is made or the war is
   replaced.
2. Pylons took anyone's damage: now only the player's hits count (`DamageInfo.FromPlayer`).
3. A counterattack was lost the first frame the player stepped out of range: the book now forgives ten seconds away
   (`WarClockRules.CounterattackGraceSeconds`, tested), and the keep being fought keeps the player present farther out
   and higher up.
4. The proof window could resume an abandoned route in a later Play session: it now forgets the route when Play Mode
   ends early.
5. The proof route restored the camera and the player's health only on success: every step is now guarded and an
   interrupted route restores everything and writes a BLOCKED receipt.
6. The wall turrets' rebuild pauses were swapped (a broken one came back fast): fixed.
7. The "tribute raided" banner showed a wrong percentage: it now says the in-game hours lost.
8. Turrets an Engineer dropped outlived the garrison: they are cleared with it.
9. The ward dome's collider could close around a player standing at the plinth (after a rebuild or an F2 reset): it now
   only becomes solid once nobody is inside.
10. The Claim or Shatter panel could open over the phone: it now waits (the Heartshard's prompt opens it later).
11. Smaller: a fighter is owned the moment it spawns (no stray hostile if its setup failed); the quiet lease is taken
    again if something else released it; during any mission or quest the HUD says the war waits.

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

## How the offline checks run

The build container has no Unity. The pure classes and their EditMode tests are compiled with the real Roslyn C# 9
compiler against small managed stand-ins for the Unity value types (Vector3, Mathf; anything that is native in Unity
throws), and run with NUnit under the Mono runtime. Tests marked `NeedsEngine` (JsonUtility) and
`CrystalWarCatalogDataTests` (it needs the full game databases) are left for Unity's Test Runner. This proves the rules
compute what the tests expect; it does not prove Unity compiles or plays them.

## Guards that know about CW1

- `tools/crystal_war_lineage.py` pins every new CW1 file under Assets by the SHA256 of its exact bytes, and replays the
  owner edits in `tools/crystal_war_hooks.json` (decisions A, B and C, each the complete literal edit from `9affc809`).
- `tools/check_world_rewrite_wr01.py`, `tools/check_foundry_wr02a.py` and `tools/check_kingdom_wr02b.py` accept exactly
  those pinned paths as new files (the surface guard reads the world rewrite guard's list). Their token rules for the
  visual arcs still cover only their own files.
- `tools/check_crystal_war_cw1.py` (with `tools/test_crystal_war_lineage.py`) runs in CI: exact additions, exact owner
  edits, Game.cs, packages, project settings, quests and events byte-frozen since `9affc809`, no new world revision, no
  dash characters, and the keep catalog's references read from the C# databases.
