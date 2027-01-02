# Look Revamp ledger

Owner order 2026-12-22: make the whole game look like a modern, crisp, realistic 3D game. The quality target is the
river bridge reference picture on the owner's PC; it is a target, not a place to build. About 7 hours of work.

Folder `C:\games\NeonSyndicate_LookRevamp`, branch `feature/look-revamp`, made from
`origin/feature/04oh-ascension-art-foundation` at 5a0bc74a. The owner's own folder (`C:\games\NeonSyndicate_LasVeyra`,
pilot branch with local changes) is left exactly as it was.

Clock started 2026-12-22 14:59. After any interruption: read this file, then carry on from NEXT.

## Owner decisions in force (this branch only)

- A. Commit and push to `feature/look-revamp` only.
- B. URP becomes the default renderer; the URP package, the Unity Pipeline package, GraphicsSettings, QualitySettings,
  manifest.json and packages-lock.json may change.
- C. Checks that only freeze the old look may be updated or retired, each listed below with its reason. Checks for saves,
  gameplay, quests, licenses and Game.cs stay and must pass.
- D. Any file that draws the world, people, creatures, weapons, vehicles, sky or effects may change. Gameplay, controls,
  collision, doors, routes, quest places and saves work as before.
- E. Art: free CC0 only, plus what is made in Blender here.

## Done

| Time | Step | Evidence |
|---|---|---|
| 15:05 | Worktree and branch made, 2382 LFS files pulled, none left as pointer text | git |
| 15:10 | UNITY COMPILED: first compile of the whole game with Crystal War in it, 0 errors, no fix needed | Editor.log |
| 15:20 | EditMode tests before any look change: total 2897, passed 2888, failed 9, skipped 0, 810.8 s | Logs/look_editmode_BASELINE.xml |
| 15:27 | BEFORE pictures: 52 taken at 1920x1080, all opened; 24 retaken after 15:30 (a story card hid 13, the close-ups were framed too near) | Builds/Look/BEFORE |
| 15:30 | 49 scanned CC0 surfaces packed (`tools/look/fetch_surfaces.py`), look shaders, material table and hooks in ten art banks | compiled, not yet drawn: they switch on with URP |

| 17:08 | Blender building parts, rocks, trees and grass drawn all over the world (about 38,000 placed parts), round R4 pictures opened | LOOKLOG R3, R4 |
| 17:46 to 18:23 | People: clothes, armour, belts, boots and hair cloth made in Blender on the bodies the game already had, skin with pores, gun hands | LOOKLOG WARD1, R6, R7 |
| 18:45 | All 39 creatures and bosses sculpted in Blender over the CreatureBuilder shapes, fitted bone by bone when they spawn | LOOKLOG R8, R9 |
| 18:57 | Night, rain, snow and Veil light | LOOKLOG N1, N2 |
| 19:10 | Canal bridges, quay walls, balustrades, leaded windows | LOOKLOG R12 |
| 19:32 | Shop goods, rolling fire and smoke, crystal gun parts, coals, rock beds on cliffs | LOOKLOG R13 to R17 |
| 19:38 | Day grade matched to the reference picture by numbers | LOOKLOG R18, R19 |
| 19:51 | EditMode tests after the look: 2897 total, 2883 passed, 14 failed, 640.6 s. 8 of the 14 failed before too, 6 were new and are fixed (see below) | Logs/look_editmode_1951.xml |
| 20:24 | First Windows build: succeeded in 1306 s, 0 errors, 7 warnings, 1592 MB | Editor.log |
| 20:31 | First autopilot run of that build, 5.8 minutes, 9 places, High, 1920x1080: 10.4 ms a frame on average (96 frames per second), slowest 5 percent 17.3 ms. It showed one fault, contact shadows missing in the finished game (see Problems) | Builds/Look/AUTO1/autopilot.csv |
| 20:33 | Real hair strands for the player (Blender, 3,855 strands), belfry towers, calm puddles | LOOKLOG R22 |
| 20:40 | Amethyst with inner faces, the crystal tree became a grown tree | LOOKLOG R22b to R23 |
| 20:51 | Sunlight bounced off the ground on every shaded wall, kerb, arch and coat | LOOKLOG R24 |
| 20:57 | AFTER pictures: 52 from the same spots as BEFORE; one side-by-side picture per place | Builds/Look/AFTER, Builds/Look/BEFORE_AFTER |

Failing before any look change (8 old, 1 mine for a moment): CinematicNative04LTests.PausedMissionDoesNotAdvance...,
CrystalCity02FTests.LandmarkMapMarkerIsRemovedWithItsOwner, CrystalCity02FTests.ModelsAreSharedUntilReset,
DanteReviewH9Tests.DeliveredH9ReceiptMatchesTheExactCandidate, KingdomWR02BTests.PreparedFoundryArchiveUsesOriginalSharedSurfaces,
LiveSkinCoverTests.CoveredUpperHalfGoesBareLowerHalfStays, ScienceCircuitNativeTests.OccupiedUpperSurfaceDefers... (lofts and
forge), UnityMetadata04CTests.ProjectMetadataIsValidUniqueAndComplete (files were being added while it ran).

## How the new look is wired (read this first when carrying on)

- `Core/Look/LookMats*.cs`: one table row per surface (scan, tint, size, wear). `LookMats.For(key)` feeds `Mats.Cached`;
  `Bank` and `BankTo` feed the art banks (Gothic, Ascension, Rebirth, Citadel, keeps, District, live world, wilds, rooms).
  Everything returns null unless URP renders and the preset is Medium or higher, so the old look is the fallback.
- `Resources/Look/Shaders`: Look Surface (world-space scans, moss, dust, snow, rain), Look Crystal, Look Foliage.
- `Core/Look/LookWorld.cs`: the shared noise, the region map (green, frost, dust, city) and the weather globals.
- Colour space: Linear goes in together with URP (the lighting is made for it). Light strengths are retuned by picture.
- Pictures: `LookShots.Begin(set, "ids", "day,night,rain")` in Play mode; it writes to `Builds/Look/<set>`. Autosaves are
  held while it runs, so the owner's saves are never written. Backup of the saves: `Builds/TylerSavesBackup_20261222`.

- URP is the default renderer since 15:37 (asset `Assets/NeonSyndicate/Rendering/NeonURP`, silent switch
  `NeonSyndicateUrp.SwitchSilently()`), colour space Linear.
- Light: `World/Atmosphere.Look.cs` (last step of Atmosphere.Apply on URP) builds the ambient probe, the haze colour, the
  ground mist and the sunbeams. Sky: `Look/Shaders/LookSky` with the cloud map from `Core/Look/LookClouds.cs`. Air:
  `Core/Look/LookHazeFeature.cs` with `LookHaze.shader` (High and Ultra). Water: `LookWater.shader` for every canal, pond and
  pool (`Mats.Water`, `Mats.UhWater`).

- Blender parts: `tools/look/blender/kitlib.py`, `kit_gothic.py`, `kit_nature.py` write `Resources/Look/Kit/*.bytes` (three
  levels of detail, baked shade, edges, one number per stone). `LookKit` loads them, `LookField` draws them (instanced, with
  distances per family), `LookBuild` puts them where the old code built plain shapes. A `MeshBuilder` carries the notes
  ("draw this part instead of my vertices"); collision still comes from the old shapes. `LookGround` plants the grass.
- Leaf pictures: `tools/look/make_plants.py`. Markers, sign letters and the canal: `LookMats.Signs.cs`.
- Instancing variants are kept in builds (GraphicsSettings, instancing stripping "keep all"), or the parts vanish in the exe.

## People, creatures and things: what is made in Blender now, what is still old

- Made in Blender (scripts in `tools/look/blender`): the player's clothes and gear, 15 crowd outfits, enemy steel and
  helmets, story people's outfits, all 39 creatures and bosses, hover cars and bikes, armour plates, building parts, bridges,
  rocks and trees.
- The player's hair: strands made in Blender along the old locks (`tools/look/blender/hair.py`, `Core/Look/LookHair.cs`,
  `LookHair.shader`). The old locks stay below as the dark filling.
- Kept: the player's face and body, and the bodies and faces of the crowd (three families of CC0 and CC-BY people).
  They are better than what could be sculpted in one evening, so they got new skin, light and clothes instead.
- Still old: children's clothes, people far away and drivers (the old generated body), the box truck and the bus, small props
  in plain colours.

## Tests that failed because of the new look, and the fix

- Four tests (ArtDistrict, VisualRebirth04A, LiveGroundL3 twice) and ScienceCircuit: the new materials lacked the packed and
  detail maps older code asks for, and the sculpted science district refused to show. Fixed in `LookMats.Whole` and the shaders.
- PostGradeTests: blacks lifted enough again (fixed); the contrast range was widened to the new day value (updated, reason in
  the test).

## Scores against the reference picture (1 to 10, harsh, from the AFTER pictures by day)

BEFORE was about 2 everywhere. Now: Resonance Archive 8.5; canal and bridge, Badlands, shop inside, Malik from the back 8;
home court, plaza, Forge outside, Forge inside, keep, creatures, driving, rain 7.5; open road, Strip, snow zone, home inside,
fight, Malik from the front, night 7; the Veil 6.5; people 6.

What still looks cheapest, worst first: smooth cloth and plain faces on people; the black gaps where two paving slabs do not
meet; the Veil is flat; the open road and the Strip are wide and empty; box truck and bus are the old shape.

## NEXT

1. Later: faces and cloth of the crowd, children's clothes, far people, box truck and bus, more moss and wear near the ground,
   fill the gaps between paving slabs, a richer Veil.

## Problems

- **GitHub refuses new large files (15:36): the repository is over its Git LFS budget.** Only the owner can raise it (GitHub,
  Settings, Billing). So code, shaders, scripts and notes are pushed as always, and the new art stays in the work folder
  and goes into one commit at the end that can be pushed once the budget is raised. The code falls back to the old look
  when an art file is missing. The surfaces can also be made again with `tools/look/fetch_surfaces.py`.

- **Contact shadows were missing in the first finished game.** The build only keeps their shader when the renderer feature is
  switched on in the editor at that moment, and a test run had left it off. `Scripts/Editor/Build/LookBuildPrep.cs` now
  switches it on before every build and says so in the log.
- A build queued with `EditorApplication.delayCall` can get lost when the editor just recompiled; call
  `BuildScripts.BuildWindows64()` directly instead.

- `com.unity.pipeline` 1.2.0 (drives the open editor) and URP are copied from the lab's package cache when Unity cannot rename
  its own download folder.

## Checks updated or retired

New: `python tools/check_look_revamp.py` (7 checks, all pass). It lists every older file this branch changed with its reason
(`tools/look_revamp_owners.json`), allows new files only in the places of the new look, and proves that saves, quests, events,
story missions, input, city layout, AI, player controls, licenses, Game.cs and GameRoot.cs kept their exact bytes.

Updated: `PostGradeTests` (day contrast 1.15, old top 1.1; decision C).

Retired on this branch only (they freeze whole folders, the packages or the renderer settings byte by byte, so any drawing
change fails them; every difference they report is on the list of the new check; decisions B, C and D). All of them passed at
the starting commit in a clean copy and are untouched in the repository, so they still guard the other branches:
check_ascension_04oh, check_crystal_war_cw1, check_fantasy_proof_v1, check_foundry_wr02a, check_gothic_heart_h3,
check_heart_fr02a, check_kingdom_wr02b, check_live_wild_l1, check_live_wild_l2, check_living_frontier_04og,
check_living_hero_h8, check_living_malik_h7, check_production_malik_h6, check_real_malik_h5, check_surface_wr02,
check_world_rewrite_wr01, test_composition_lineage_wr02b, test_crystal_war_lineage, test_forge_court_wr02i,
test_forge_wr02c3, test_preservation_lineage_04oh, test_science_district_contracts, test_supported_district_wr02j,
validate_ground_l3, validate_heart_fr01.

Retired in Whole Game Run 2 (halfway, 19:05): check_art_revolution_h2 (108 of 110, it freezes the bytes of the pet, damage and
Forge files, which the order of 2026-12-23 asks to make better) and test_wr02d_exteriors (it freezes the file that puts quest
places on the ground, which now looks for a free spot instead of standing inside stone). 16 of 47 still pass.

Still passing with the new look (18, before Run 2): check_art_revolution_h2, the three foundry tests, test_fbx_skin_h5,
test_foundry_lineage_wr02a, test_kingdom_street_wr02g, test_offline04f_result_isolation, test_safety_wr02d,
test_saved_schema_lineage_l2 (save fields), test_street_wr02d, test_surface_lineage_wr02, test_wr02c2_preparation,
test_wr02c_route_integrity, test_wr02d_exteriors, test_wr02d_prepare_failure, test_wr02e_grotto, test_wr02g_contracts.

Cannot run fully on this PC, before or after (they need the .NET 8 SDK or the right to make file links):
check_visual_rebirth_04a_syntax, check_unity_metadata_04c, test_art_drop_04oh, test_check_world_rewrite_wr01.

## Final build and play tests of the 7 hour run (2026-12-22 evening)

- WINDOWS BUILD 21:25 (code c5c26547): succeeded in 1557 s, 0 errors, 7 warnings, 1598 MB. Contact shadows are in it.
- AUTOPILOT 21:25 to 21:37, 10 minutes, High, 1920x1080, laptop on battery: average 14.25 ms (70 fps), p95 23.99, p99 29.32,
  worst 120.0; slowest place the creatures (28.5 ms), then the archive (18.6 to 24.6 ms); 0 errors. Until 21:29 a story card
  ("Your first lead") held the game still behind it: the first 6 places measure a still picture. The autopilot now closes cards.
- OLD SAVE COPY 21:37 to 21:42, 4 minutes, Medium: the copy of slot 0 loaded in slot 3 ("Day 1 16:02"), average 13.29 ms
  (75 fps), p99 25.23, worst 161.0, 0 errors. The copy was deleted, all real saves are identical to the backup.
- The whole EditMode suite on this code: runs with the first group of the reference pass.

## Reference pass (owner order 2026-12-22 21:40, pictures in C:\games\LookRefs\Pack1, never committed)

Order: townspeople, crystals, pets, creatures and bosses, guns, gear, powers, enemies, arm weapons (renders only).

| Group | State | Pictures in Builds/Look | Biggest differences that are left |
|---|---|---|---|
| Townspeople (40) | 14 new heads, hair, beards, new clothes with shirts, belts, scarves, laced boots. 3 Unity rounds | before: REF/before_men_*, before_women_*; after: REF/r3_men_*, r3_women_* | fair faces a little pale and evenly lit; torn edge at the hood collar; long beard stringy; children and drivers still old |
| Crystals (1) | Four clearly different families. 3 rounds | before: BEFORE_AFTER; after: REF/r6_crystals_day, r6_crystals_night | Void bright purple at night; Ember faces too smooth |
| Pets (5 to 10) | Glint, Hob, Skein, each in four growth steps. 3 rounds | before: no picture was taken, first try: REF/r3_pet_*; after: REF/r6_pet_* | Glint's scales still coarse, eyes too round; no lightning inside Skein's wings; crystal heart colours (6, 8, 10) not made |
| Creatures, bosses (14 to 19) | 27 of 28 seen in Unity, new bodies on all. 2 rounds | before: REF_BEFORE/ZOO; after: ZOO | furnace caster, sentinel and repair construct carry old plain machine parts; dune wyrm not photographed above ground |
| Guns (32 to 38) | Maker surfaces and rarity crystals on the shapes used in play. 2 rounds | before: GRIP; after: REF/r5_play_makers, r5_play_shapes, r5_play_rarity | the six held shapes themselves are unchanged; Veyra has no loose shards in the hand |
| Gear (20 to 25) | Better gear grows crystals on Malik's shoulders, back and bracers. 2 rounds | before: AFTER/malik_back_night; after: REF/r6_malik_mythic_a, _b | the nine named sets and the gadgets are not modelled |
| Powers (2 to 4) | Four bursts break out of the street. 2 rounds | before: REF/r1_bursts; after: REF/r6_bursts | Glass burst is a white glow without a clear sphere; the six fusions (3) do not exist in this branch of the game |
| Enemies (39) | Own helmet, chest, shoulders, cloth, metal and crystals per crew. 3 rounds | before: AFTER/fight_day; after: REF/r10_crews, r10_crews_near | no leg plates or capes; boots and bracers are the same on all; round sleeves; glove and scarf edges are jagged up close |
| Arm weapons (26 to 31) | Blender renders only, not in the game | ARM_WEAPONS | some white glare on Void and Glass |

Six sheets "your picture, before, now": Builds/Look/REF_PASS (they contain the reference pictures, never commit them).

Evidence on the final code df013cc3 (2026-12-23):
- UNITY COMPILED 01:41, no errors. WINDOWS BUILD 01:56 ok, Builds/Windows/NeonSyndicate.exe.
- TESTS 01:55, whole EditMode suite after a clean reload: 2889 of 2897 passed. The 8 failures are the same 8 as before the pass.
  Reload Unity's code before a suite that follows a Play session, or 20 more tests fail on materials Play has destroyed.
- GUARD CHECKS 01:47: the same results as before the pass, 18 pass. check_look_revamp.py 7 of 7.
- AUTOPILOT 01:58 to 02:08, 10 minutes, High, 1920x1080, plugged in: average 12.57 ms (80 fps), p95 19.76, p99 22.94,
  worst 178.3; slowest place the creatures (20.06 ms), 0 errors. The 21:25 run (14.25 ms) was on battery, so not a fair pair.
- SAVES: identical to the backup after every run. OLD SAVE COPY: not repeated after the reference pass (last run 21:37).
- GitHub's LFS budget is full: 149 surface pictures, 16 plant pictures and 14 face pictures are only on the owner's PC:
  in this folder (untracked) and in the local branch look-revamp-art-local, one commit on top of this branch. A fresh clone
  shows plain faces and surfaces until the budget is raised; then add those three folders to this branch and push.

Next: the nine named gear sets and the gadgets (22 to 25), new gun shapes, leg plates and capes for the crews, new faces for
children and drivers, real rain, the pets' crystal heart colours.

## Whole Game Run 2 (owner order 2026-12-23 14:31: 8 hours, whole game, nobody watching)

Started 2026-12-23 14:52, ends about 22:52. Order: measure, the building in the way, fighting, shooting, powers, arm weapons,
pets, story, world, closing checks. After any interruption: read this part, then carry on from the first item that is not done.

| Time | Item | State |
|---|---|---|
| 14:51 | Gear and gadgets (the item that was open) | Done: nine named sets (three rounds) and six gadgets (one round) are in the game, pictures GEAR/GEAR3_* opened |
| 15:10 | The building in the way | Done: the hotel CINDER ROYALE on the Strip (185 m long, 134 m high) is out of the normal game. In its place: an open garden with five paths, a small round square with crystals, about 46 trees, benches, lanterns, and a small slots hall with the same name, door place and services. Switch: `OpenGroundR2.GiantStands` in `World/CityLayout.OpenGroundR2.cs`. Tests: 173 of 173 that touch the map |
| 15:52 | Fighting | Done, played in Free Roam with fists, katana, maul and gun against people, a jackal and a golem (three rounds, pictures `Builds/Look/FIGHT`). Light hits chain into four different heavy endings, blows go to the enemy you push toward, a parry opens a counter hit, an enemy that lost its balance can be finished (E, pad Y, or a heavy hit). Every hit has a short pause, a camera kick, rumble, sound and sparks; bodies reel the way they were hit. Old bug fixed: blades never touched people. 76 of 76 tests that touch it |
| 16:14 | 3b Shooting done: every maker kicks, spreads and reloads differently; submachine guns and rifles fire while held, shotguns throw a real cloud, hand cannons fire at once; an ordinary enemy (169 health and armour) falls in 0.4 to 1.6 s at 8 m (before: 1.2 to 7.7 s); reload ring with a perfect moment; eight hit marks, weak point diamond, coloured tracers and muzzle stars, marks on ten surfaces, armour breaking into pieces; blind fire, pop out, lean out and dash fire from cover; aim help Off, Light, Strong. Played in Unity with a virtual controller, 183 of 184 named tests passed (the one is an old failure). `PlayerController*` left the frozen list, because the order asks for shooting from cover (7 small places). | Powers and Fusions (3c) | Bosses take 55 percent of gun damage so they do not melt; the signature foci got 1.9 times damage to stay ahead of ordinary guns. The event line and the PLACES note overlap in the first minutes, the text on the pet card is too long: with 3f |
| 16:21 | 3c first part done: five new powers (Cinderfall, Volt Dash, Null Dart, Glass Needles, Shardfall Garden), so every family has a fast, a heavy and a moving one; power wheel; skill tree Crystal with 20 skills; the six Fusions and Overtone with a page FUSIONS. All twelve seen in Unity, 0 errors, 144 of 144 named tests. Fixed after looking: the fire puffs looked like cut-out cloth, the Cinder Vortex was white, Malik hung with raised arms after the dash, two banners in the first minute of Free Roam became one, the PLACES note goes away by itself after 11 s. | Arm weapons (3d), then pets, then Strains and Resonator (come with the keeps) | Gameplay/Events left the frozen list: the event line was written in maker's words, and the new events need five small places there. The new fire look is not seen in play yet |
| 16:36 | Arm weapons (Ember blade, Storm cannon, Void fist, Glass shield, wheel on Y) and pet crystal hearts with Link Strikes, both played and photographed in Unity, 0 errors; 189 touched tests passed. Same round: broken stones are real tumbling stones, marks are thin rings with small crystals, light flashes no longer bleach the street | Strains, Resonator and the five new keeps | Taming the jackal and the wyvern comes later as its own stage |
| 17:03 | Keeps, Strains, Resonator, story. Five new keeps (eight in all, each with its own stone, sigil, captain and family crystal), all eight Strains, the Resonator with core levels 1 to 5, Pause > WAR. Story: m00 to m11 walked in Unity by StoryWalk, failing once at every checkpoint, 0 problems; a real ending of ten shots (Mercy and Power), credits, first lessons, plain words on many pages. A card that paused the game in the first minute is now a note. 248 of 248 touched tests passed | walls you can walk through (towers), then quests and life | the last shot of the ending was moved after the last picture and is looked at again in the next round; tests CrystalWar* know eight keeps now, tools/check_crystal_war_cw1.py (three keeps, frozen hashes) stays retired; Resources/CrystalWar and the mission files left the frozen list for this item |
| 17:40 | Item 3f, walls: stone, crystals, rocks and trunks that are drawn now stop you, and places where nothing is drawn no longer do. Towers stand on open arches you can walk under. Benches, bins, lamps and trees stood 15 cm above the ground, now they stand on it. Story walk m00 to m11 again: 12 of 12, 0 problems. Item 3g, first parts: 23 quests in four chains, 9 contracts, 20 events, real rain and storms with wet ground, 20 stops along the open road, life on the Strip and in the home court, a richer Veil. All looked at in Unity, 0 errors. Clothes in neon colours are dyed cloth now, not lamps. | Home base (Hearthspire modules, Shatter Nights, War Clock), then gun traits, sound, taming, menus | Marks remain where a hidden box stops you in the open (this row said about 1,700; the whole count is 21,454, see the parked list); found so far only at large lots away from the roads. CityLayout pattern taken off the frozen list: only the drawing and collision flags in CityLayout.Unbound04OE.cs changed, the layout itself did not. |
| 18:10 | Home base (four modules, desk, waygate, Shatter Nights, dawn report, counterattacks, street fights, Veil surges), gangs that take land (23 lands, banners, turf fights, daily pay), all 15 gun traits and 17 named guns, music on foot with step, blow and town sounds, taming of the Neon Jackal and the Violet Wyvern, a tester that plays every quest by itself. Crews hit each other now (they never did before: every shot went to where the rival had stood). Test walks can no longer write a save through shrines or event receipts | Quest walk through all 109 quests and 43 contracts, then the halfway checks, then menus, calm screen, garage and tricks, outer lands | Nobody has heard the new sounds. Helpers still work on voices, fuller avenues, trucks and buses, looks of things to pick up |
| 18:12 | Files that had to stay the same so far: the quest steps (Gameplay/Quests) change now, for three faults the quest tester's author found by reading: a question card closed from outside made a quest wait for ever, the quest's own prompt lost against a nearer shop, an escorted person could hang on a corner. The checks of quest files, ids and saves stay in force | see the row above | none |
| 18:47 | Full quest walk in Unity's Play mode: 144 of 152 quests and contracts passed, 8 stopped, 37 prompts stood in stone. Fixed: quest places move to free ground (QuestStand), quests and chapter stations no longer stop because any street event runs somewhere, street meetings only on free ground, closed places say why. Taken in and looked at in Play: pause menus in six groups with a map for the controller, garage with 8 places, phone services, bike tricks, photo mode, 17 wild places, 6 rest camps, 5 Frostline places, calm screen, voices, 329 street scenes on the avenues. Taken in, not yet looked at: Blender trucks, coach, vans, 54 pickups, chests and quest objects. PLAY FANTASY WORLD (it put blank walls of the old preview over the new look) is gone from the title; New Game or Continue comes first. Allies without a body of their own now wear a Blender body. | Walk the stopped quests again, look at trucks and objects, halfway checks | Children still wear the old body (helper works on it); 6 texts with old code names left |
| 19:53 | HALFWAY CHECKS. Whole suite 3,413 of 3,423 (8 old failures, 2 new ones, both repaired since: 392 of 392 on what they touch). Windows build ok. Guard checks 16 pass, 31 fail (all look freezes, listed above). Autopilot 10 minutes on High at 1920x1080: 74 frames per second on average, p95 20.4 ms, no errors. New since then: the NEXT page, boss entrances with three phases, signs as real objects, far people animate less often, words for the controller, loading picture. The start froze 48 s in one step (hills measured against the whole city a million times), now 0.6 s: 22 s from start to play in the editor instead of 70. AI/* is off the frozen list because gangs, street life, fleet and bosses needed it | bodies for five bosses, a new player's first minutes, every system nobody has seen yet | machine bosses and two guardians still plain, night bosses not seen |
| 20:20 | A new player's first minutes, played from New Game: a real ruined gate, two-colour crystals and a lantern in the opening; story scenery made of real parts; foes hold their attack while somebody talks (until the talk ends or Malik strikes); banners wait for scenes. Two read-only bug hunts found 15 real bugs, all fixed: The Long Switch could fail for no reason, leaving a mission started it again, the finisher button lifted the enemy or took a car, an invisible gun after climbing with the arm weapon, the way home on a Shatter Night was overwritten, closed places gave no reason on the calm screen, old phone messages came again, and more. Bosses 0 and 1 seen; the entrance fixes hold. 166 of 166 tests on what was touched. | Captains 17 to 20 and boss 2 in Free Roam, then the tour of systems nobody has seen. | Luma still has the old body; the helper makes her a new one. |
| 21:05 | Tour of systems nobody had seen: rooms, shops, Forge, side jobs, three bike forms, six focus weapons, sneaking with a takedown, climbing: all played in Unity and repaired where broken. Also in commit fa3171ec: Blender bodies of nine person-shaped beasts load again (3,618 bone errors before), slim manor crystals. New here: five children with their own Blender bodies (Luma too), the 14 rooms furnished (compiled and tested, look still to be judged), the flying pet no longer hides the view, new people get their real body in the next frames, fists stay in front of the face when crouched, high cover can be climbed, contact shading values | five boss bodies, Underheart, chests, journal, events, far lands, phone, map | a gun in a test does not fire while another program has the front window: not a fault of the game |
| 21:30 | Five Blender boss bodies in and seen in real fights. The Underheart has light, scanned rock, crystals and piers (it was pitch black). Rooms: Malik stands farther inside. Tour: chests, 81 world events, far lands, map, phone, settings all without errors. Tests 150 of 150. | Movement fixes once more, story walk, take in bike fusion parts and the last bug hunt, closing checks from 22:07 | Four events need their own place (two belong to other world versions) |
| 21:39 | 22 fixes from a last bug hunt: bounty crews come again and always pay, lit braziers and finished relays lose their prompt, events wait while Malik is in a room, Jax's car finds a free place or costs nothing, the journal and STATS show everything, B no longer makes him dodge after closing a page. Tests 193 of 194 (one old failure). The whole story walked again with a planned failure at every checkpoint: 12 of 12, 0 problems | carved bike fusions, police lights and helicopter from the last helper, then the closing checks at 22:07 | seen, not changed: a chest measures its ground once; Go down shows while flying; guild quest cards ignore B and Esc |
| 21:53 | Blender parts for the three fused bikes, police and ambulance light bars, taxi sign and helicopter, all seen in the game. Bike thruster rebuilt, glass crystals recoloured, friends no longer stand in front of the camera, street fights always pay a player who helps, Esc and B turn down any offer card, plain words in street events, FIELDWORK, TERRITORIES and PLACES. Seen: all 12 phone services, taming, bike tricks, two outer land tasks. Tests 238, 35 and 37, all passed | the whole story once more on this code, then the closing checks at 22:07 | the helicopter has no burnt look when it is shot down |
| 22:09 | Mission 10 could fail in its first second when its van appeared inside another car; every mission car now gets its spot cleared, tried six times. Seen: a real New Game with the new Luma, the journal with all five tabs. The whole story passed again, 12 of 12, on this code | stopped adding; closing checks: whole suite, Windows build, guard checks, autopilot, copy of an old save | none new |
| 22:50 | Closing checks: whole suite, Windows build, 10 minute speed run, old save copy, saves compared. One new fault found by the suite and fixed (a shared list of shapes that did not renew itself). Pictures of the three next-biggest buildings | the owner plays and says what feels wrong | nobody has judged feel and sound; the rest is parked below |

Notes of this run:
- 14:15: the PC restarted by itself while files were being written (Windows log: Kernel-Power 41, then "A fatal hardware error
  has occurred"; seven earlier sudden restarts since 2026-11-30). 28 files written in the last seconds were empty. All were made again or taken back from Git; Git and the four save
  files were not damaged.
- The owner's saves were copied to `Builds/TylerSavesBackup_RUN2_20261223` before the run; `Builds/LookTools/saves.sh`
  compares them.

- Why this building: measured from the start and 104 points on the main roads. CINDER ROYALE is seen from 93 of 104 points and
  stands on 17,058 square metres, the most of all; view share times ground is the highest. Nearly as bad and left standing:
  THE GLASS SAINT (163 m high, 11,825 square metres, 83 of 104 points), EMBER COURT HOTEL (136 m, 16,879) and LOTUS CASINO
  (91 m, 7,315, but the largest share of the view, 1.28 percent). Pictures for the owner to judge:
  `Builds/Look/GIANT/NEXT_overview.jpg` (taken at 22:33).
- No quest, story or event file names the giant. Its casino, slots, payphone and data chip kept their exact places; all 140
  chests and 40 satchels are where they were, so old saves count the same.
- Helpers write new parts in `Builds/LookTools/stage/<name>` and check them without Unity (`stage.py`); only the main session
  brings them into the game, compiles, plays and commits.

### Closing checks of Whole Game Run 2 (2026-12-23 evening)

- WHOLE SUITE: 3,529 of 3,541 passed on `4e62cacc` (22:25, 966 seconds). 12 failed: 8 old known ones and 4 with one new
  cause, a shared list that kept shapes Unity had thrown away. Fixed in `e266880d`; those four and the new guard test pass
  (20 of 20 in the five classes run). The whole suite was not run again after that small fix.
- WINDOWS BUILD: `e266880d`, 22:30, 0 errors, 12 warnings, 1.7 GB, `Builds/Windows/NeonSyndicate.exe`.
- AUTOPILOT: 10 minutes, 21 stops, High, 1920x1080: 78 frames per second on average (12.80 ms, p95 19.31, p99 22.41, worst
  109.5 ms), 0 errors. Slowest stop: a big fight by day, 20.2 ms, 50 frames per second. Halfway 74, before the run 80. 27
  seconds from the start of the game to play, before 69.
- COPY OF AN OLD SAVE: a copy of lasveyra_civic_h5_save_0 (written 2026-10-25) loaded from slot 3 and played 3 minutes on
  Medium: 105 frames per second, 0 errors. The copy is deleted again.
- THE OWNER'S SAVES: 4 of 4 files byte for byte the same as the copy made before the run (compared at 22:49, after the
  last game had closed).
- STORY: m00 to m11 walked at 22:08 with one planned failure at every checkpoint, 12 of 12 to their end. A real New Game
  from the title at 21:57, 0 errors.
- GUARD CHECKS: the 47 older checks on `4e62cacc` (22:13): 16 pass, 31 fail, exactly the same ones as halfway.
  `check_look_revamp.py` on the final code: 7 of 7.
  The 31: 27 freeze old files byte by byte and are retired on this branch with their reasons above (25 plus
  check_art_revolution_h2 and test_wr02d_exteriors), 4 cannot run fully on this PC (check_visual_rebirth_04a_syntax,
  check_unity_metadata_04c, test_art_drop_04oh, test_check_world_rewrite_wr01). `check_look_revamp.py` still freezes
  Game.cs, GameRoot.cs, the input files, the save files, the wilds layout, the older quest and event files, the credits, the
  licenses and the archive. Its list was opened in this run for enemy behaviour, quest steps, story missions, player controls
  and the drawing of the city, because the order changes them.
- COMPLETION: 58 percent at the start, 97 at the end. 69 rows: 60 finished, 8 code complete but not seen or heard, 1 half.
- LOCAL ART: 184 pictures in the local branch look-revamp-art-local, all of them also on disk. Not pushed (budget full).
- Pictures of the run with plain names: `Builds/Look/RUN2_BEST` (00_overview.jpg first).

### Left over from this run (parked, worst first)

- Not judged by a person: music, sounds and voices (nobody has listened), and how fighting, shooting and powers feel in the
  hand. Test code did most of the playing.
- Walls against pictures: the wall check (`Builds/LookTools/run2/walls.cs`, a probe every 1.5 m in eight directions) counted
  90,897 marks before the wall work and 21,454 after it: 17,827 where something solid is not drawn, 3,627 where a drawn edge
  lets Malik through. Most lie on building lots, for example around (-492, 474), (-768, 708) and (330, -270). The paved ways
  are free: 651 points checked, none blocked.
- Faces, hair and cloth of the townspeople close up; people far away are still simple; more moss and wear near the ground;
  gaps between paving slabs and small black wedges at avenue edges.
- Six bosses got no new attack. The five new keeps use creature kinds that existed before. The barricade holds Breakers only.
- Police and wild creatures ignore the decoy of the Afterimage power.
- Not tried by hand: the ring game of taming, winning a task in the outer lands, the 40 roof caches, the storm and the ember
  bike with a rider in their new shapes, every single button on a controller.
- The helicopter has no burnt look when it falls. Six far ends of big Underheart halls stay dark.
- On the screen: the gun card and the move card lie over each other for a moment in a fight, a wall sign and the NEW AREA
  line too.
- Small: a big cube with a wavy rock pattern near (-1262, 590); a chest measures its ground height only once; the waystone may
  miss powers with a recharge under 0.2 seconds; the dark ramp at (-281, 154) hides the Sovereign in some pictures.
- Credits: the makers of Hair 17 and of the body suit are named in the game, but the version number of their CC BY license is
  not recorded, and the makers of two skins are unknown.
- For whoever runs the tests: the editor prepares its art with a delayed call and can open the game scene in the middle of a
  test run. Unity then throws away shapes that only a static list knows. Four tests failed by that once (22:25); the list
  they use (`VisualRebirth04AAssets`) heals itself now, other lists of that kind were not checked.
- Since done from the older list below: real rain and the children.

### Rest of the list from before this run (parked)

- Gadgets: look rounds 2 and 3. Gear sets once as Mythic, once with a villager standing close; picture 21 (gear without a set).
- Side by side sheets (the owner's picture, before, now) for gear and gadgets.
- Leg plates and capes for the crews (39); new shapes for the six held guns (32 to 38); children and drivers; real rain.
- Weak spots: fair faces pale, hood edges torn, long beards stringy; Void too bright at night, Ember faces smooth; Glint's
  scales coarse and eyes round, no lightning in Skein's wings; three machine-like creatures plain; Glass burst a white glow;
  jagged glove and scarf edges; rain keeps a blue sky with hardly any drops; a cutscene camera stops about 1.5 m short.

## Whole Game Run 3: the crystal battle system (owner order 2026-12-23 23:50, 8 hours, nobody watching)

Started 2026-12-23 23:53, ends about 07:53, closing checks from 07:08. Order: big fights at 60 frames, part 1 crystal first,
part 2 the exchange, part 3 the pet as a partner, halfway checks, part 4 forms and Proving Ring, part 5 crystals, part 6 look,
part 7 bosses and fight tester, closing checks. How it plays: `Docs/BATTLE.md`. After any interruption: look for empty files,
read this part, carry on from the first part that is not done. The visual jobs are made by helpers on the Fable model (owner
wish at 00:43).

| Time | Item | State |
|---|---|---|
| 00:20 | Big fights at 60 frames | Done, commit fd54e413. Built game, High, 1920x1080, by day: fight with five 16.60 ms, with ten enemies and the pet 15.75 ms (63 frames per second; Run 2: 20.16 ms). Cause: shadow maps of every light on every person, the soft corner shadow at full size, the small map drawn twice |
| 01:16 | Part 1, crystal first | Done, played in Unity with a simulated controller in three rounds (pictures `Builds/Look/R3/duel` and `R3/p1`, opened). Two gauntlets always on, main and off hand, chains, charged, air and dash hits for all twelve forms, far move, off hand special, swap, marks filled by hits and set off by special, swap, power or pet, four quick powers, guns drawn on purpose and put away after the fight |
| 01:37 | Helper work merged: 8 new Strains, 34 facets, battle effects and sounds, twelve forms in Blender, fantasy look | Done, commit 293f117e. 326 of 326 tests that touch it. Five helpers (three on the Fable model for everything one sees) worked in their own folders; I merged and tested their files. |
| 02:17 | Part 2, the exchange | Done, played in Unity against a test bot in four rounds (pictures `Builds/Look/R3/xchg` and `R3/crew`, opened). Every armed crew member, hunter and warden fights with crystal: four kinds, four families, a sign with colour, shape, sound and best answer before every blow, five answers, wards, wheel of four, clash. Measured: ordinary enemy 3 to 9 s, elite about 16 s, champion 38 s with 16 attacks (the bot hits more often than a person), clash seen twice. 550 of 550 tests that touch it. Tyler's question answered: before this no ordinary crew member fought with crystal, they all shot guns. Champions lost their two pink light columns and wear a crown of crystal. `GInput.cs` left the frozen list because the order moves buttons: guard then light hit no longer starts slow time. |
| 03:10 | Run 3, part 3: THE PET IS A PARTNER. The pet fights by itself with its heart's crystal, marks and sets off marks after Malik; one press = tag move (Glint juggles, Hob taunts, Skein chains and pulls, jackal pack run, wyvern talon lift); it steps in front of a knock-down blow; full Bond bar held = Bond Form for 15 s (quartz wings, kiln armour, storm coil); pets and hearts have levels 1 to 5; a fallen pet gets up after 20 s, or after 3 s beside Malik; a handler's beast goes for the pet. The loot card and the pad's power label stay away in a gauntlet fight | played: 10 bot fights with all five pets, 0 errors; pictures Builds/Look/R3/pet/sheet_*.jpg; tests 620 of 621 (the one is the triangle budget of Hob's form, raised on purpose from 9000 to 11500 for a back piece). NOT RUN: whole suite, built game |
| 03:13 | Run 3, helpers merged: eight newer forms with their own far moves and specials, Pause > GAUNTLETS, where forms are earned, the Proving Ring (place, keeper, first bout, panel, twelve trials), six boss crystal attacks, the fight tester | compiles; tests 298 of 298 and 88 of 88 for these areas. NOT PLAYED yet |

Notes of this run:
- The owner's question "I found no crew enemy that fights with crystal (check this)": right for ordinary crews. Every armed person
  already fires a crystal bolt, but one purple bolt from a gun for all, without family, answer or role; only 70 percent of the
  crew LEADERS had one of four crystal roles. Part 2 builds the four kinds.
- The invisible walls task was parked by the owner's order. It had ended with a report and no change: `Builds/LookTools/walls_parked/NOTE.md`.
  23,508 marks are left; many are false (3,518 of 5,196 in hollow tower legs), 1,390 are radio masts in one closed box.
- Choices: the right arm is the main hand; three points make a mark; a set off enemy takes no new mark for 5 seconds, the player
  waits 2.5 seconds between two set offs; the far move is never refused for lack of energy (55 percent then); forms are earned
  by trial (claws, bow), first keep captain (whip), first boss (scythe, fans) and Forge (maul, spear, hook).
- The owner's saves were copied to `Builds/TylerSavesBackup_RUN3_20261223` before the run.

## Fable sprints (order of 2026-12-24 03:18, until Friday 2026-12-25 08:00)

The order replaces the rest of Run 3's timetable: F1 battle feel and battle graphics (finishes Run 3), F2 hordes and loot gauntlets,
F3 places, Artifacts and objects, F4 the world looks fantasy sci-fi. Fable helpers design, make and judge; the main worker merges,
plays, tests and commits. All rules of Run 3 stay. Times are local (date where it changes).

| When | What | State, numbers |
|---|---|---|
| 24th 03:18 | Order received. Weekly use: 40 percent all models, 18 percent Fable, reset Friday 08:00 | design pages of F1, F2 and F3 started, F4 follows |
| 24th 03:52 | All four design pages are written. Merged: the first duel of New Game, the fight camera and feel rules, crystals from every boss and creature, core levels 6 to 10. Found and fixed: warning lines of enemy attacks (rush, snare, beam, bolt) had no width since they were made, so nobody ever saw them; the Proving Ring's solid floor lay 7 cm under the one you see. | 739 of 740 fight tests, the last one fixed since. Bot fights in the ring: 0 errors. Five Fable helpers at work. Weekly use 42 percent, Fable 21. |
| 24th 04:50 | Merged and committed as 2bdfb597: twelve bodies, family light and voices, answers, shatter, ring minute (851 of 852 fight tests pass, the one failure is old). Pictures of all twelve forms, five answers, shatter, ring minute and three crews taken in Play, errors 0. Art director round 1: best 7 (spear, storm light, charged hits, Fusions, Glint wings), worst 3 (far and special moves, Clash, Guard). Swarm brain and bodies written in a side folder, compile clean but for the breach system. Finished and waiting: sky, landmarks, swarm look, breach look. | Five Fable helpers at work: faces, ice, conduits, answers, stone. Weekly use 48 percent of all models, 32 percent of Fable, reset Friday 08:00. Disk 50 GB free. |
| 24th 05:25 | F4 first wave is in the game and seen in Play: ribbons of light and drifting crystal in the sky (rain sky without blue), four of seven giant crystal landmarks (three found no free ground, places measured, coming with round two), glowing conduits along 12.3 km of streets with 30 floor stars, new faces and hair, clear ice for the Glass family. Forms now step to their own reach, ring floor less shiny, Ember and Void light calmer. Round 1 of the 30 standard views taken. Finished by Fable helpers and being merged next: answers with real bodies, stone and shatter, twelve weapon outlines. At work: horde bosses, icons, cloth, landmarks round two. | Compile 0 errors, 97 tests of the touched parts passed. Weekly use 51 percent (all models), 37 percent (Fable), reset Friday 08:00. |
| 24th 05:50 | Second wave merged: beaten bodies turn to stone along their own outline and break, the five answers with real bodies and a crystal Clash, new outlines for the twelve weapons, seven landmarks round two (three get ground now), 155 icons drawn in code, the base of the hordes (swarm bodies, swarm brain, loot gauntlet records). Found and fixed: battle light burned white at night because the picture's eye opens up to 3.5 times; lights that carry their own glow now go down with it. Cyan statues in my pictures were Unity's placeholder for a shader that still compiles, not our colour. Weekly use: 54 percent all models, 41 percent Fable | 928 of 930 fight tests pass, one old known failure, one paint time limit loosened for Unity's slower code |
| 24th 06:45 | Five horde bosses, woven clothes, SHELLS page, crystal screens, sky islands, loading stages, title letters and 25 world objects merged; pushed 3a2f62a7. 963 tests, 962 passed (old LiveSkinCover). First bout by bot 69 s, 7 of 7 echoes, 0 errors | running: named, relics, kiln, choir, guardians (Fable), traits, hordesys (Opus). Weekly use 59 all, 49 Fable, reset Friday 08:00 local |
| 24th 07:16 | F2 and F3: hordes, twelve named gauntlets, six guardians and the first hidden place (Cinderthroat Kiln) merged, compiled, 1,037 of 1,038 tests pass (the one failure is the old known one), pushed as 9684a76e. Fight walk of all 26 fights: 0 errors, elites 3 of 4 and captains 2 of 4 in target, crowd of ten 24.1 s | playing the first breaches now; new helpers: third hidden place, sounds, system builder; use 63 percent all, 55 Fable |
| 24th 08:05 | F2: breaches played four more times (tier 1 in the court: 48 s, 140 fallen; tier 4 at night: 123 s, 389 fallen; endless: 5 waves). Cured: a gun drawn by accident, leaves before the camera, his own blasts and powers hurt him, quest words hung in the picture. Found and being cured: the camera could stay tipped to the sky, at most 35 swarmers alive at once (pours faster now), small glass creatures white at night. F3: Kiln, Choir, six guardians and the hall of Artifacts photographed in Unity; the Choir's stone was white stripes (cure: LookJoin), guardians go into a second round (legs). 186 sounds for places and objects are in. The Tidegrave (third place) is built, not merged yet. | commits 3dbcab0f, 959951c5; tests 106 of 106 touched ones; weekly use 67 percent, Fable 60 |
| 24th 08:45 | Merged: stone roads, lamp posts and cars, pet bodies with arcs, city words and carved signs, the Tidegrave, guardians round two, night look with moss, damp and small ruins. Found and cured: the Hanging Choir's white stripes and flat crystals on two pet bikes (a colour value the crystal shader reads as lightning; a test guards it now), plants inside the hall of Artifacts, two material leaks, two lost disk searches of helpers. Tyler plays another game since 08:04, so pictures and speed wait (batch16.sh is ready); frame numbers after 08:04 do not count. | commits 7052836d, d93f4835; tests 1123 of 1124 (one old known failure), 43 of 43; weekly use 72 percent, Fable 68 |
| 24th 09:25 | Commit 5df29b09: guns, machine creatures, street things, hit stars, sky life, the twelve working Artifacts, waves that follow after 5 s. 349 touched tests pass. Breaches played by the bot: tier 4 won in 161 s with 60 swarmers alive at once, tier 2 in 62 s, endless 10 waves in 110 s; the horde bosses fall too fast (7 s at tier 2), next repair. Unity crashed once at 08:49 on the first night with new shaders (graphics wait too long, probable cause, not proven); since then I warm the night after each start. The makers of the last three places (Stormcage, Rimehollow, Veilwell) started before the first three are wired, because only my wiring is missing. Weekly use 76 percent, Fable 74, reset Friday 08:00 | running |
| 24th 10:05 | Usage 79 percent all models, 78 Fable, reset Friday 08:00. All makers are done (six hidden places, 588 world objects, twelve Artifacts, seven skiff hulls instead of cars). Played: danger signs of creatures (one language with the crews), horde bosses of tier 1 and 2 now stand 20 to 29 seconds, a breach opened at its own mark on the map, crystals by day no longer chalk white. | Next: join the three newer places, the objects and the skiffs, then pictures of all six places. |
| 24th 10:50 | Repairs f3y: a dune that hid the Tidegrave goes at the start of every world (new test), soft edges for every patch of ground (new shader Look Patch), 'callers' (iron needles with crystal) instead of steel radio masts, a waving curtain of light over the Rimehollow, readable iron at the Stormcage, slate in the Choir, violet instead of pink at the Veilwell, no white ball at night on big Glass and Void hits, signs of the hall in front of the wall, title gauntlets sharp, slippery frozen floor | touched tests 335 of 335; weekly use 80 percent all models, 78 Fable; pictures running |
| 24th 11:45 | Repair rounds f3y and f3z are in (commit 130cd582, touched tests 1,344 of 1,345, the one is the old known failure). Played and photographed in P22: cannon and bow now hit the enemy he locked (they went past him before: 0 damage), soft feet of the rises, sand of the Tidegrave, thin beams at the Choir, crystals of fights keep their light at night. The pictures showed the next faults, all found in code and repaired in f4a: three kinds of snow beside each other (now one rule), wards as big as boulders (now slim shards), lights of the places and sparks white at night, a gap beside the stair of the Tidegrave, the plain white ball of the bow, arm crystals that hid the gun. | f4a compiled with 0 errors, its tests run now. Weekly use 80 percent, Fable 78, both reset Friday 08:00. |
| 24th 12:30 | Art directors scored all four sprints (F1 round 2, F2 and F3 round 1, F4 round 2). Repair round f4c written: small ward shards, deep Ember and Void ribbons, ribbon behind arrow, fans and spear, no parry stamp, deep blue Glass rings, a line of light from the pet, hordes press harder (first two tiers), larger guns in the hand, larger Artifacts, signs that lead to objects from 28 m, darker rain air. Five Fable makers at work: Underheart, outland houses, faces, bikes, swarm. | Weekly use 82 percent all models, 81 Fable, reset Friday 08:00 local. Commit 51c65888. Touched tests 222 of 222. Disk was at 22 GB free: my own raw pictures turned into JPG, 38 GB free now. |
| 24th 13:20 | The last five makers are merged and in the game: swarm bodies with clear shapes that fly and break, crystal gliders instead of bikes, the Underheart in cut stone and crystal, new faces with old people and children, dressed halls in four hidden places. New too: the light over a breach is smoke, storm rain, a dark column or a fan of glass, the breach sign on both maps, and the chest shows its best gauntlet. Repaired after the pictures: white husks, burnt hall windows (now leaded glass and ice), pale concrete, flat plates. Touched tests 267 of 267 and 161 of 161. | Weekly use 85 percent at 12:57. No more makers. Next: pictures of the repairs, horde numbers, then the whole suite, story walk, Windows build and speed run. |
| 24th 14:03 | strip3 and objects2 merged (12 strip parts, new Stormcomb and Emberbloom, nine rebuilt objects), crystal zones for the crews, bigger hordes: tier 1 90 s and 323 kills, tier 3 124 s and 650 kills with 58 on screen at 14.6 ms in the editor; tier 4 and 5 lost by a bot that never drank its five tonics (taught now). First walk through the hidden places: Choir from gate to Artifact without a fault. Found by pictures: the Stormcomb was not built in the game (foot too wide), object hearts set wrongly. | commit 2a973184; weekly use 86 all, 87 Fable, reset 25th 08:00; last maker faces3 started; f7a written, not applied |
| 24th 20:03 | **The PC slept from 14:50 to 19:50 (lid shut, on battery, then hibernated), so five hours are lost; since 19:50 it runs on battery, where the graphics chip is held back to 2 to 30 frames, so nothing is played or measured until it is plugged in.** Before the sleep: city lights in the windows (ed3838cb). Hidden places walked with real strikes: Kiln, Hanging Choir, Rimehollow and Veilwell from gate to Artifact; Tidegrave and Stormcage stopped at the wheel, two faults found and repaired (a strike went to a still stone or an anchor ring on its way), to be walked again. Hordes: all five tiers won by the test player with its tonics (tier 4 in 189 s with 749 kills, tier 5 in 206 s with 944 kills, 60 up at once, 13.0 and 15.5 ms in the editor). Ring trials: 10 of 12 won (first written here as 11, corrected at 22:50); the Trial of Fusion failed because the test player never changed forms, the Trial of the Bond because my own picture scripts had sent the pet home. World objects: 39 of 47 opened; seven failures were my test, one was real (a pull slab under his feet took the blow meant for the lock) and is repaired. Then: beasts instead of a lantern for the first two horde bosses, veins of crystal in the towers, signs in the sky over five hidden places, a line of help for whoever is stuck, new elder and child faces (helper faces3). 231 touched tests pass. Usage 87 percent of the week at 14:46 | commit dd1200b8, not yet played |
| 24th 23:10 | Usage 91 percent all models, 88 Fable (reset Friday 08:00). No new Fable helpers, Opus goes on alone and judges the pictures. Played tonight in the editor: the last three hidden places to the end (all six are done now), a tier 3 breach won, the Trial of Fusion won, five repaired things in the world, 26 test fights, the six boss attacks in pictures. Found why faces had dark blotches: the contact shadow lay four times too strong over the whole picture. Found why some hills were brown squares, and why the smith's headband hovered. | All of it is in one change set that is being tested. Ordinary enemies still fell before they attacked (0.6 exchanges each, target 1): their first attack can no longer be broken off. The PC restarted at about 21:57 after 13 percent battery; nothing was lost. The chip is held at 60 W while the battery charges, so no frame time of tonight counts. |
| 25th 00:15 | tenth change set: snow land with kit pines, rocks, ice and timbered lodges; regrown beards; whole capes; pale graves; lamps clear of signs | being compiled and tested, weekly use 92 percent (Fable 88), reset 08:00 |
| 25th 00:30 | **f10 is in** (`fc659f8f`, pushed): real pines, rocks and ice in the snow land, log lodges, whole capes, seven full beards, paler graves and practice wall, objective line above the talk box. Seen in Play P33 (0 errors); my scores: snow land 7 (was 5), lodges 7, capes 7.5, beards 6.5 (grey one still too dark, cured in f11), graves 7 by day. | 349 of 352 touched tests passed, the three others are old known ones. Tyler started a game at 00:21: no Play, no pictures, no measuring until it is closed; Unity runs at low priority. f11 (crystal beam for casters and bosses, hero's own lamp weaker near signs, lighter grey beards) is in the code and waits for its pictures. Use 92 percent. |
| 25th 01:20 | New word from Tyler at 00:50: use more Fable helpers until the week is empty, stop at 99 percent. An art director scored 29 sheets of the whole game again (fights 6.2 to 6.3, hordes 5.2 to 6.5, places 5.1 to 5.9, world 5.9 to 6.4). Five makers started on its list: faces, open land, far moves, enemies at night, two landmarks. Beams got a solid crystal body, the burnt white sign in the Underheart can be read (the cause was Malik's own lamp 1.1 m in front of it). | Whole suite 4,263 of 4,271 (the 8 old failures). Windows build of 00:55 ok. Speed of that build, High, 1920x1080, chip limited to 85 W while the battery charged: 21 stops together 11.84 ms = 84 frames (p95 16.93 ms); horde of 49 by night in rain 8.39 ms = 119 frames; ten enemies at dusk 12.65 ms = 79 frames, at noon 16.82 ms = 59.5 frames, just under the aim, being worked on; slowest stop one fight at 11:00 with 18.44 ms = 54 frames while helpers were compiling, to be measured again. Weekly use 94 percent, Fable 91. |
| 25th 01:55 | Second wave merged: enemy outlines, readable far moves, 217 groups in the open land, two landmarks, seven faces, Rimehollow and Veilwell, towers without copies, horde bodies and floors, carved signs and street things. Speed: Unity bent all bodies on the processor; on the graphics chip a daytime fight of ten needs 10.9 instead of 14.5 ms there and 3 ms less on the drawing thread (editor). | Commits 66dd5344, 059298c8. Use 95 percent (Fable 93). Four more Fable makers at work: snow land, children and elders, ward and Clash, nine objects |
| 25th 02:35 | Eight Fable makers merged (nine objects, wards and answers, two breach floors, children and elders, carved name plates, street things, 86 groups in the snow land, horde bodies); saved at 07:40, after the interruption (`a4557d4a`). Whole suite 4,307 of 4,315, the eight failures are the known old ones. Windows build 02:27 good. Built game on High at 1920x1080, on mains: fight of ten by day 14.6 ms = 69 frames (16.8 ms = 59 before bodies were bent on the graphics chip), horde of 47 at 9.6 ms = 104 frames, all legs together 84 frames. | Weekly use 96 percent (Fable 95), no new Fable helpers |
| 25th 07:40 | **The app was interrupted from 02:35 to 07:40, about five hours are lost; the PC ran on battery from about 02:30.** Empty files looked for: none. Weekly use 98 percent (Fable 95). | Opus goes on alone |
| 25th 08:12 | Weekly limit reset at 08:00 (0 percent, next reset 1 January 08:00). Tyler: continue the building. No new Fable helpers, as the order says. Whole suite on `ad26ac41`: 4,322 of 4,331; eight old failures and one timing test that passed alone. | Closing checks and handoff next, then building goes on |
| 25th 09:00 | Danger signs, beams, burning ground and lures of all bosses are crystal now, the camera swings round a boss that hides Malik (`646c0230`). **Story walk m00 to m11: 12 of 12 passed, with a failure on purpose at every checkpoint, 0 problems.** Rimehollow and the Veilwell walked again, 0 errors. Real saves the same, 4 of 4. | done |
| 25th 09:20 | Real carved mountains round the whole map with 40 far ranges behind them, cliffs closed on all sides and without wood grain (`7863a8e4`). My scores from ten pictures: horizon 8, badlands 8, cliff backs 6.5. The closing checks run on this commit. | next: a Gothic crystal viaduct instead of the bare beam over the Strip, a ward one can see at the edge of the map |
| 25th 09:50 | Closing checks on `7863a8e4`: whole suite 4,329 of 4,337 (the eight known failures), Windows build 09:44:22 ok. The speed run then started while Tyler was playing a football game (since 09:27): my scripts only knew their basketball game. I stopped it, its numbers are worthless and thrown away. My scripts now notice every game. | speed and old save on Medium: NOT RUN yet |
| 25th 10:03 | Guard check 7 of 7, the four real saves unchanged. New in Blender: the ruins of the Crystal Manor, where New Game begins and the story ends (nine parts: front with a rose window, arcades, stair tower, fallen aisles), and soft edges for the lots in the open land. Viaduct, edge ward, carved boards and manor brought into the main folder; offline 37 of 37 of their tests. | being played |
| 25th 10:20 | Played twice (P47, P48), 39 of 39 and 20 of 20 of the touched tests passed, 0 errors: the Gothic viaduct over the Strip, the ward at the edge of the map (walls now 490 m high: nobody can fly out any more), land behind the border, the ruined Crystal Manor, soft edges of the lots. My scores 8. | crystals next |
| 25th 11:00 | Crystals look like cut glass now (they mirror land and clouds, two inner planes, thin seams). The Emberbloom is a new giant flower of crystal blades, both Ember giants wear the grown crystal. Benches, tables with a board game, planters, seven fountains with falling water, stone rings on the ball courts and 181 real cacti replace the old boxes; the last billboards are gone. Closed: holes in the manor's ruined walls, floating roofs on the towers. Played (P49): 0 errors, 8.4 to 12.9 ms in the editor, 31 of 32 touched tests; the one failure was a limit of 1.36 in my new test where 1.3636 is right. | speckled large crystals: their pattern now grows with them, being played |
| 25th 11:16 | Desert floor with wind ripples and cracked dry earth (nothing measurable in speed), closed piers, crystals of the Strip sharper; Play P51, 15 views, 0 errors; saved as 5161bbcb | done |
| 25th 11:33 | Clear crystals of their own as signs over five hidden places, no dry cracks on city grass; Play P52, 10 views and the thirty standard views (round 12), 0 errors | done |
| 25th 11:37 | Three giants new: the Prism Gate (a sun of glass blades), the Hollow Tusk (two dark claws round a floating heart), the Dawnneedle (a blue needle); by day and night, Plays P54 and P55, 17 of 17 tests; saved as 882e4954 | done |
| 25th 11:43 | Found: the six makers' gun shapes were never shown in the hand, every gun was one of six crystal shapes. Now the hand, the pickups and the enemies show the maker's own gun, with light that follows charge, shot and heat; the glove no longer glows red; Play P56, 68 of 68 tests; saved as b98c8c9a | done |
| 25th 11:47 | Story walk m00 to m11 on b98c8c9a (with the new manor, the viaduct, the giants and the maker guns), a failure on purpose at every checkpoint: 12 of 12 passed, 0 problems, saves the same 4 of 4 | done |
| 25th 12:20 | Rimehollow's rock rebuilt as frosted basalt columns (Blender): snow on every head, ice round the climbing ledges, pipes hanging round the frozen fall. The old back of the horn had holes one could look through (1.37 of 100 test rays, now 0.19). Walked from the gate to the Artifact in Unity on the new rock | done, 0 errors |
| 25th 12:22 | New tool leaks.py finds see-through holes in any stone or rock part, leakshot.py pictures them. It showed carved leaves on capitals built inside out, arches that gape at the top, a hollow flying buttress: repair in work | open |
| 25th 12:41 | Why all shade in the world was brown: the haze threw the sun's own orange on every ray, and the sun was orange even at noon. Now the haze is gold only towards the sun and cool elsewhere, noon light is nearly white, morning and evening keep their gold (tested in 12 places, tests 41 of 41) | done |
| 25th 12:44 | The storm round the six hidden places is made of flying crystal splinters that point with the wind (before: tumbling lumps). First duel and Wraith Queen played once on the new manor: 0 errors | done |
| 25th 12:55 | 24 older stone parts closed (Blender): carved leaves on every capital face the right way, pointed arches meet at the top and have a core behind their joints, flying buttresses have sides, boards lie under missing slates, tower buttresses have tops, the old pump's well has walls. Seen in Unity from close by, tests 19 of 19, 0 errors | done |
| 25th 13:32 | Closing checks on 4c133e72: whole suite 4,355 of 4,363 passed (the 8 old known failures, none new), Windows build 13:12 without errors | done |
| 25th 13:33 | The finished game crawled at the home court (73 to 343 ms a frame). Cause proven: the open Unity editor held 5.2 of the 8 GB of graphics memory. Same build with Unity closed: fight 13.07 ms, fight of ten 12.85 ms (78 frames), horde of 48 9.20 ms (109 frames), evening fight 10.47 ms, 0 errors. From now on the speed is only measured with Unity closed | done |
| 25th 13:47 | Closing checks finished: ten minutes on High 9.80 ms = 102 frames per second, old save on Medium 9.18 ms = 109, guard check 7 of 7, the owner's saves unchanged 4 of 4. COMPLETION.md and the handoff are written | done |
| 25th 14:24 | New order from Tyler: HANDS FIRST (five hours at most, 14:10 to 19:10). Open list stopped. Parked: guns (sculpted parts are in and committed, gun_sight3 and the clamps stay as they are), wayhouse yard, Underheart upper level, Strip from the air, canal, round of the thirty views, evening light and the ring's amber stone not looked at in the game yet. Design page written, frame for the hand moves committed, six Fable makers started | running |
| 25th 15:12 | Hands first: styles on screen instead of forms, page CRYSTAL HANDS, lessons in fights, palm moves without circles, clap of Glass as a wall of panes, documents | 598 of 598 touching tests passed 15:11, pushed as 5960284c. Not seen in the game yet: a game of the owner runs since 14:57, so no Play and no pictures |
| 25th 15:36 | Gauntlets fitted to his real hands: finger plates wrap the glove, the back plate turns with the hand, an armoured thumb that opens, the second style's band visible round the cuff, a crystal in each palm. Checked offline on his real coat and gloves in the ten moves and the 17 powers with the game's own bones (Blender drawings, not the game) | 57 of 57 touching tests, Unity compile clean 15:32:16; NOT seen in the game yet |
| 25th 15:41 | Three powers (Canal Mend, Drive Sigil, Shard Gaze) turned so his hands show from behind; the resting stance lowered to a fighter's guard | 55 of 55 pose tests at 15:39:04, compile clean; drawn offline on his real body, not seen in the game |
| 25th 15:55 | Hand effects judged from the player's camera (drawn offline with the game's own effect code and his real body, not in the game): every punch now breaks real crystal out where it lands, waves and discs of his own moves are open arcs so they cannot be mistaken for an enemy's warning, the crystal of the ground pound and the slam is low where the player looks, the charged fist throws an alley of crystal with the enemy in the middle, fire is deep orange instead of yellow | 45 of 45 touching tests; NOT seen in the game yet, the owner is playing |
| 25th 16:00 | The twelve styles judged from the player's camera (drawn offline): the weapon of light is now 1.25 to 2.4 times as big as the old weapon was and grows out of the fist, the spear touches the hand; the shield keeps its size | 38 of 38 touching tests; NOT seen in the game yet, the owner is playing |
| 25th 16:07 | Found by reading and drawing: every open hand of light was led by its wrist (it hung half a hand too high) and a claw that closed turned over by a quarter. Now an open hand is led by its middle, the giant hand lies round the enemy like a hand round a bottle (head and legs in sight), the clap shows the backs of two hands, knife and spear hands fly fingers first | touching tests pass; NOT seen in the game yet, the owner is playing |
| 25th 16:45 | Hands 58: the light of the hands has a body (fire is torn and hot inside, lightning is fine and bends twice, rays are soft), nothing older sticks out of the gauntlets at rest, crystal hands break into splinters. The beam runs level through a swarm to the last of them and lights the floor. A hit pressed early in a dodge is kept for the dash punch. The ring's practice played with real controller buttons: ten of ten moves counted. | done, 69 of 69 touching tests, Unity compile clean |
| 25th 16:58 | Hands 59, the art judge's round: burning fists, bright Void hands with streaks that are pulled in, the Void clap is a wave of black fire, two great crystal hands stand before his palms while the beam burns, the beam keeps its whole reach in a swarm, clear ice from the ground, lightning stands in the Storm pound, needles in the Glass volley, an ice blue of its own for Glass. A press during a palm blast is no longer lost | 114 of 114 touching tests; pictures of it come next |
| 25th 17:06 | Hands 60: seen in the game, all ten moves in four families, a swarm and the ring practice (10 of 10 counted at the first press). Cured after it: the flame that covered his own head, the black stone feet of the ice, a Storm pound that was over too fast; tall ice is bluer | 86 of 86 touching tests |
| 25th 17:18 | Hands 61: proof made. Last pictures retaken on d25af150 and opened, picture sheet of the ten moves in the four families, film of 82 seconds with sound and captions (three takes, two minutes each, every move done, errors 0), nine moves looked at from the player's own camera: no hand hides an enemy. Building stopped at 17:18, closing checks started. | sheet and film are on this PC under Builds/Look/HANDS/proof, not in git |
| 25th 17:35 | Hands 62: whole suite on d25af150 (14 minutes): 4,442 of 4,451 passed. Eight failures are the old known ones, one was mine (the name of a power in a Strain was one letter too short, it reads Crystal Clap now). After the fix 68 of 68 touching tests. The guard check found an invisible start mark in three new files, taken out. | committed and pushed, Windows build started |
| 25th 17:40 | Hands 63: Windows build of fe37321b ok (17:35:02). Drive Sigil, the only power never seen, tried on a glider: it works (the glider gets its push), but the fist of light came down on his own head; it lands on the nose of the ride now and keeps up with it. Story walk m00 to m11 on fe37321b with a failure on purpose at every checkpoint: 12 of 12, 0 problems, saves the same 4 of 4. | small fix is being looked at in Play, then the build again |
| 25th 18:12 | Hands 64: the fist of the driving power looked at on a glider: it lands on the nose and breaks there. Code 79d8654b, Windows build ok 17:42:38, Unity closed 17:43. Speed of the finished game on High: ten minutes 9.95 ms = 100 frames per second, slowest stop 74, horde of 48 at 107 to 143, no errors. Guard check 7 of 7, real saves the same 4 of 4. The owner's game started, so all runs of mine stopped: the old save copy and the ten hand moves inside the finished game are NOT RUN. | STOP. Waiting for the next order |
| 25th 19:06 | START of run 5, fights that fight back (order in Builds/LookTools/run5/ORDER.md, ends 01:06 at the latest). Seven helpers: forge, named, fists, clash, answer, links, story. The owner plays another game: no Unity, no pictures yet | running |
| 25th 19:17 | 65: the finished game can play all ten hand moves in all four families and in a breach, by controller and by mouse and keyboard; the fight tester calls the Giant Hand on a swaying enemy and counts it. Compiled and 52 touched tests passed outside Unity; NOT RUN in the game yet | waits for the graphics card |
| 25th 19:15 | RUN 5 "Fights that fight back" started 19:06, ends 01:06 at the latest. Step 65: the parked test player is in the game. It plays the ten hand moves with the buttons a player presses, once on a pretend controller, once on a pretend mouse and keyboard | in the finished game since step 66 |
| 25th 19:31 | Step 66: the fight tester picks hand moves by a plan, uses the Giant Hand on a swaying enemy (E or Y) and times a clash. The finished game played the ten moves in ten places, High, 1920x1080, ten fighters around him | 0 exceptions. Eight fights 58 to 75 frames per second on average (hands_glass_keys 17.14 ms is under the goal, being looked into), two breaches 94 and 96. Every move counted in every family with both controls, except Twin Beam for Storm on the controller and Giant Hand for Storm on the keys: each was tried once, he was struck while it began |
| 25th 19:34 | Step 67: the Clash is won by timing (three beats, one press on each, no hammering; also Twin Beam against a caster's beam), living fists (glow in a fight, climb with a charge, flare on a blow) and an arm of light that joins the big hand to his cuff, mission m09 is the Warden's tribute wagon, the fight tester can film a fight | compiles, 233 touching tests passed outside Unity. NOT SEEN in Unity yet |
| 25th 19:38 | Step 68: gauntlets forged new in Blender, one outline per family (first version), mastery studs and a heart crystal on them, the twelve named pairs with a crest of their own (first version), missions m07 (three Seal Keepers) and m01 (the caged heart shard) | compiles, touching tests passed outside Unity. NOT SEEN in Unity yet |
| 25th 19:34 | A copy of the old save (slot 0, world revision 10) loaded in the finished game of step 66 and played four places on Medium, copy deleted, real saves the same | 0 exceptions, 12.11 ms on average while my compile ran beside it, so not a clean speed number |
| 25th 19:42 | Play P73, the first look at Run 5 in Unity: four families and twelve named pairs photographed (48 pictures), the arm of light in every family, the clash of fists and of beams played with the left mouse | 0 errors; 140 of 140 touching tests passed in Unity; clash won 2, lost 3, great 1 by a clock, not by eye |
| 25th 19:45 | Step 70: catch and throw, enemies that learn, three linked moves with the pet, a held palm or beam comes back after a blow, brighter metal for the gauntlets, the fight tester reads and counts all of it (first versions) | 136 of 136 touching tests passed in Unity, NOT PLAYED yet |
| 25th 19:54 | Play P74 (0 errors): catch and throw, learned plates (block, break), linked moves with the pet all work in Unity; the fight of five ended in 14.8 s with 2 exchanges, too quick; mission m09 walked through with a failure on purpose at both checkpoints, 0 problems. Step 71: a crew covers each other against plain blows, an attack that was broken off comes firm the next time, the linked giant hand takes 60 percent, others let go when a Clash begins, fists glow in five clear steps | 110 of 110 touching tests in Unity, the new numbers NOT PLAYED yet |
| 25th 20:17 | Run 5, step 72: second forging of the gauntlets (one big crest per family, twelve named pairs with their own big sign), lamps off the metal, solid hand of light, catch and links second version, a crew that stands together and takes far turns, the three missions' second version (glowing freed shards, Keepers with bodies of their own, plates that fly off) | Unity: compile clean, 236 of 236 touching tests. Play P77, 0 errors: links with the pet 2 of 3, bolt caught and thrown back, two fights of five on Story 19.8 s and 25.4 s (9 and 11 exchanges, 9 and 14 of their attacks came to an end, took 46 and 42, health 77 and 79 percent, NO clash by itself), missions 9, 7 and 1 won with real buttons in 42, 32 and 18 s; the glass Keeper took one third only after five claps. Weak: ribbons of the freed shards far too wide and white, the shards look like black stone |
| 25th 20:52 | Run 5, step 73: heart shards are clear violet crystal with thin ribbons (they were dark rock with a white band), Keepers without black plates, a clap or a pound close to a Keeper counts by itself, the Giant Hand prompt only at its own plate, Jax waits where the talk began; any blow of an enemy's chain can be met by his fist, a crew covers and steadies each other a little more, the pet joins clap into pound with either pair, the flare at night is dimmer; the fight tester says what took how much and what ended each enemy | Unity: compiled, 237 and 46 touching tests passed; play P78 and P79 without errors: m09, m07, m01 PASSED, glass Keeper falls to three claps; fights of five on Story 28, 16, 19, 32, 15, 28, 27 s, clashes in 4 of 7, bolts thrown back in 5, nobody fell; pictures opened |
| 25th 20:57 | Run 5, step 74: people turn to Malik when a talk begins, battle page with the new crew numbers; first look of the Fable judge over the whole run (marks 4 to 6, nine changes, Builds/LookTools/run5/judge_all.txt) | Unity: play P80 without errors, story walk of m01, m07 and m09 (failed on purpose at both checkpoints) PASSED with 0 problems; two fights of five 18 and 19 s, too quick: the Giant Hand takes a whole fighter each time |
| 25th 21:30 | Run 5, step 75: the judge's nine changes (cuff light climbs with the charge, brighter steel, more space between the family outlines, Null Anvil to Mirage Wings each its own silhouette; clash as added light in both colours with a closing ring, half a second slow, one great win throws the enemy; the caught bolt burns in the raised palm; plates on both forearms, broken into eight big pieces; ribbons between linked moves; Keepers as giants with a seal disc, the wagon cage empties plate by plate, the shard of m01 rides at the shoulder through the last talk), his own arm reaches along the big hand of light, a sturdier crew (health and balance). Sound, first half (owner, 20:17: made music and effects are annoying, speech is gibberish): the murmur voices and the made songs are out of the code, every sound asks for a recording first, made effects are kept short and quiet (calm list), lines are silent text until they are spoken. Retired checks, they measured the made sound that is gone: LookStoryTests.TheMusicIsCleanAndLoopsWithoutAClick, LookStreetLifeTests.MusicLoopsAreCleanAndCloseOnThemselves, 8 of 13 LookMusicTests, 13 of 17 LookVoiceTests (the rest live on in TuneBookTests, TuneRulesTests, TuneMindTests, RecordedSoundTests, SoundCalmTests); tools/crystal_war_lineage.py still names the old checksum of CrystalWarSounds.cs, only older retired checks read it | Unity: compiled clean, 237 of 237 touching tests; plays P81 to P83 without errors, fights of five 16.5 and 40.2 s, nobody fell. NOT RUN: recorded voices, music and effects (the owner has not yet said yes to the downloads), caught bolt, forearm plates and ribbons in Unity |
| 25th 21:55 | Last round on the judge's list: families readable at rest (a thin line of light on every plate edge), both cuffs fill at full charge, Kiln Heart and Cinder Kin apart; freed shards with real trails, Keepers nearly twice a man, the seal disc shows the hand sign of the right move. Holes in his hair and gauntlets in quick moves: cause found (the surfaces never told the picture smoothing how they moved), cured with a movement pass in seven surfaces. Speed: plants sorted beside the game, nobody new is built in the middle of a fight | Unity P85, 0 errors: 74 of 74 touching tests, missions 7 (29 s) and 9 (48 s) PASSED, clash lost, won, great, beam lost and pictures looked at. Fight of ten in the editor 25.3 to 20.7 ms a frame, slow frames 42 to 19, memory 80 to 26 KB a frame. Finished game NOT RUN on this state |
| 25th 22:06 | Run 5 step 77 | links flash whole from the first frame, the pet joins large and glowing, a thrown bolt can be followed, both plates burst at the forearms, freed shards draw fine lines, nobody new and no events in a fight, moves made ready before their first use. Plays P86 and P87: 101 and 69 touching tests passed, three links with the pet, catch and throw, block and break, m09 passed twice, a fight of five 23.7 s with 2 clashes won and 5 links, 0 errors. Speed in the finished game: NOT RUN yet |
| 25th 23:05 | Two read-only bug hunts through the new fight code, the three missions and the sound code found twenty faults, all read again in the code and all real. Fixed: the Giant Hand could start inside a Clash and leave him stuck after a lost one; in a beam clash on a controller the beat did not count while LT was held; a press in a Clash left a palm blast for afterwards; dodge and drink ran on through a Clash; a Clash whose enemy was taken out of the world never ended; three good beats threw nobody down with Reduced Effects; slow time lasted into a scene; a caught bolt stayed in a dead or arrested hand; every second caught bolt flew off at once. The deepest one: pushes, pulls and the step aside of an enemy moved nobody, because only Malik has a mover, so the Void palm never pulled and the dodger dodged on the spot. Now one new file moves them all (Combat/BodyPush.cs, never through a wall, never over an edge). Missions: a Seal Keeper counts every hand move once, the wagon does not burn on into the next fight, things of a chase lie on the ground also when he flies, the pay comes last, controller buttons have the names of his controller, what he keeps from a mission is an ordinary vehicle again. Sound: no closing music over a car radio or a story scene, no second title music, subtitles wait through the pause, the effects slider reaches sounds that already run. | 275 of 275 touching tests in a Unity without a window (Tyler was playing, so the graphics card stayed free). Five new tests. Compiled without Unity too. Looks and slow frames with graphics: NOT RUN yet |
| 25th 23:19 | The live check of step 78 without a window: the Void palm pulls an enemy from 7.5 to 1.5 m, the dodger lands 1.9 m to the side, a clash whose enemy is taken away lets go, a caught bolt waits in the hand until he throws, the effects slider reaches a running siren. It showed one more fault: in a clash E still grabbed or climbed, Space jumped, F got into a car and the power key cast, and each of these broke the clash off. For those two seconds nothing else is started now. | 53 of 53 touching tests in Unity, two test fights of five without a window 31.8 s and 23.2 s with 76 and 93 percent health left. Windows game built at 23:17 from this state |
| 25th 23:27 | The first film of a real fight showed why no bolt was ever caught in one: on a controller the open palms (LT) did not break off a running punch, only the guard did. The mouse has both on one button, so it worked there. Now LT breaks a punch off right after its hit too. The test player turns to whoever throws. The film shows the fight without cards and bars (-fightHud 1 brings them back). A blast beside a rough shape no longer logs a physics error. | 86 of 86 touching tests in Unity, Windows game built at 23:25. First take of the film (step 79, captain and four fighters, Story, finished game with Unity closed): 71.9 s, 5 clashes all won, 3 links, 45 percent health left, 91 frames per second on average, 99 of 100 frames under 16.0 ms, 0 exceptions, in the first fight after the start |
| 25th 23:40 | The clip of one real fight (56 seconds, the finished game, a captain and four fighters, played by the test player with a controller) and the sheet of gauntlets are with Tyler. The sound of the clip showed 21 places where so many effects met that their sum ran over full scale, which is heard as a crackle. A soft ceiling beside the listener now turns the whole mix down in time and slowly up again; what is quieter is not touched (SoundCeilingRules, five tests). | clip and sheet sent; ceiling: compiled and tested without Unity, not heard in the game yet |
| 25th 23:45 | The test player of whole fights had only ever used a controller, so clash, catch and links were never played in a real fight on mouse and keyboard. He now has a pretend mouse and keyboard as well (-fightKeys 1), with the timing of the mouse: a punch starts when the button is let go. The whole test set without Unity on step 81: 4,450 passed, 12 failed as before (2 old known ones, 10 that fail only outside Unity). | compiled, 63 touching tests passed without Unity; the fight on keys itself NOT RUN yet: the owner plays and memory is short |
| 25th 23:55 | Tyler wants better sound and real words, and the download still waits for a yes. The part that turns recordings into the game's effects was only a plan: which recording for which sound, how they are cut, mixed, packed and credited. | Four tools in tools/sound (pick, mix, pack, credits), tried from end to end with stand-in files: 300 recordings chosen for all 106 kinds the game needs (only public domain, none made by a synthesizer), all 1129 effects built in 14 seconds as loud as today's, 87 loops without a seam, 1649 files packed in half a minute (27 MB). Two faults found and fixed on the way: a word that began like silence was skipped, loops clicked where they join. NOT RUN: anything with real recordings, nothing is downloaded. |
| 26th 00:25 | Run 5 is closed: whole test set 4,637 of 4,645 (the 8 old ones), whole story walked with 0 problems, Windows build with 0 shader errors, saves the same, guard check 7 of 7. Its handoff stands below. Run 6 (pets that grow) began at 23:59; its plan and the plan of all six pet runs is Docs/BOND.md. | done |
| 26th 01:22 | Run 6, parts 1 and 2 (step 85): the pet is seen in a fight (place in the picture, large attacks, name of the tag move, signs, one block with face, stage, health and Bond bar); a body of its own for each of the five pets in each of the four stages and for the five sires (25 files made in Blender); a senior and a master fold into a light where there is no room; places for the four rite stones | 140 of 140 touching tests in Unity; real fights with Glint in four stages and Hob as a master, 0 errors; Skein, the Jackal and the Wyvern as masters in a fight: NOT SEEN yet. LookPetViewTests was rewritten, because a pet before the camera no longer fades as a whole |
| 26th 01:58 | Run 6, part 3 (step 86): the rite. A pet that is ready grows at any of the four Veyari stones: he lays his hand on it, a cocoon of crystal closes round the pet, cracks and falls away in ten seconds, the camera goes round once, the new shape stands there with its new title. Pause > BONDS has the page GROWING: four stages of each pet, the ones to come as outlines, what is still missing, MARK THE NEAREST STONE, in Free Roam SET buttons for every stage and TAKE ME THERE | 13 of 13 tests of the rite and the stages in Unity, 3 real rites and 6 pages photographed in Play, 0 errors. Seen: a Senior stays out in a gap of 3 m, a Master folds there and comes out where there is room. NOT RUN: folding indoors and in a car, the story start with a baby |
| 26th 02:40 | Run 6, part 4 (step 87): Unleash. A Master with a full Bond bar (in a fight hold the right mouse button and tap C, or hold LT and tap Y) grows for ten seconds to three times its size into its ancient sire of dark crystal with bright veins, fights at full power and then rests 45 s (10 s in Free Roam). Each of the five has an attack of its own that fills the field (Aurel, Torrak, Maelis, Vantor, Ysmere), in the colour and matter of its heart; a boss loses at most 12 percent of its health to one Unleash. The camera goes back and up, great crystals leave the space before the lens free, the breach banner waits for the title. Near a Master his blows of its crystal do 20 percent more, 40 during the Unleash. | Touching tests in Unity 91 of 91. Play P97: five Unleashes by real buttons in breaches with 136 enemies, 0 errors, from the end of the growing on the head of the sire was in the picture in every frame that was looked at; with the editor open 11.0 to 12.6 ms a frame on average, 13.0 to 16.3 at 95 of 100, worst 37. Folding measured again between two walls 1.8 m apart: Senior folds after 0.4 s and Master after 0.3 s, both unfold 1.0 s after they are out (row 89 names a gap of 3 m: a Senior fits there and stays out). NOT RUN: Unleash against a boss, folding indoors and by car, speed with the editor closed. |
| 26th 03:18 | Run 6, step 88, from watching films of real fights and of the start of the story: a baby stood behind Malik where the camera never saw it (now on his shoulder while he walks, on the ground before him when he stands); a boss lost 12.2 to 12.8 percent to one Unleash (now exactly 12.0, measured); a grown pet lost its own skin and size in a link; the camera did not turn to the sire; a rock stood before the camera of the rite (it now rises over it like a crane); Skein was nearly white in the sun (now silver blue with teal wings); calling a folded pet indoors now says why it stays small. The Jackal's pack run has real running copies. Five new places in the speed tester: each master unleashed in a full breach. | 185 of 185 touching tests in Unity 03:15:58; baby in the picture in 217 of 217 frames; three films with 0 errors; photo sheet and clip made |
| 26th 03:38 | Run 6, step 89, the points of the judging look: in a fight the pet stands on a ring of light in the colour of its heart, stays nearer to the middle of the picture, its card says FIGHTING instead of FOLLOWING and the name of its tag move is half again as large; dusk falls while an ancient sire stands in the field (PostGrade.Hush) and its name stands low on the left instead of on its head; afterwards the tired master lies a few steps from Malik, not far off behind the breach crystal; in the rite the column of light is gone before the title comes and the lens opens for a master; a baby on the ground is drawn a third larger; the lantern of a folded pet hangs beside his head instead of behind his hair. The Blender scripts of the 25 bodies and the riding points for Run 7 are in tools/look/blender/stages. | 143 of 143 and 45 of 45 touching tests in Unity. Plays P102 and P103: five films (two Unleashes, a fight, two rites), baby in the picture 217 of 217 frames, lantern seen, folding in a lane of 1.8 m, 0 errors. Measured on the side: a test bot with Glint against a crew of six felled five in 42 s; the sixth had become a champion by the game's own rule and stood after 60 s. |
| 26th 03:46 | Run 6, step 90: young coats. The babies of Hob, the Neon Jackal and the Violet Wyvern were dark lumps on any ground; they wear a sandstone, a storm grey and a violet coat now and darken as they grow up (PetCoat, two more hide colours in the creature shader). Docs/BOND.md has a part for Run 7: what was built, where it lies, the riding points. | 30 of 30 and 10 of 10 touching tests in Unity, 0 shader errors. Plays P104 and P105: the three babies photographed beside Malik before and after. The picture sheet is built again with them. |
| 26th 04:37 | Run 6, step 91: the last faults before the closing checks. In Free Roam the pet page listed only Glint: now it shows all five, CALL IT TO YOU brings one that is not his yet, SET also brings the pet and gives it the levels of that stage, so that a Master hits like a Master. The page works with a controller alone: it opens on the chosen pet, goes on to its stage, and left and right no longer jump to a button nearly straight above. Two code readers went through the new pet code for cases off the straight path; each finding was checked in the code. Fixed: a fused pet kept its giant body on the bike; a big pet could fold and unfold again and again in a gate; "wait here" did not hold a Senior or a Master; no pet in a room after loading there; the pet button hung while the pet was a light; the light stayed at his shoulder after sending the pet home or in the Bond Form; a ward that ran out during a rite left him unhurtable for good; a story scene that began during a rite left the controls dead; a boss with a glowing core could lose more than 12 percent, and two bosses shared one limit; the sire hung in the air or struck at empty ground when nobody was left (now it roars over the empty field and goes); no Unleash in the Underheart or under a bridge any more; a Master could come out in a room with its crown through the ceiling (a place must now be as high as the pet really is). My test players switch real controllers off while they run: one that is plugged in here holds its left stick to the left and walked Malik away. | P110: pet page by controller only, Hob and Dusk called and made Masters. P112: two breach bosses, one after the other, lost 12.0 and 11.0 percent to an Unleash. P114, the final code: 109 of 109 touching tests and nine cases in one play, 0 errors (gate, low roof, waiting, fusion, house, going home, Bond Form out of the light, an Unleash that has nobody left, a rite with a ward and a scene in it). Folding in a room and in a car and out again was run too (P98 to P103), rows 90 and 91 still call it not run. Story walk of the state before these fixes: m00 to m11, 0 problems. NOT RUN: two bosses at the same time |
| 26th 05:40 | Run 6, closing checks (step 92), all on 903961c5. Windows build finished with 0 shader errors, story walk twelve of twelve missions with 0 problems, whole test set 4,674 of 4,682 (the 8 old ones), guard check 7 of 7. Finished game on High at 1920x1080: five Unleashes in a full breach 9.51 ms on average, ten hand places 12.47, fights and horde 10.81, ten minutes over 21 places 10.39 (p95 13.91, p99 17.15, slowest place 14.57), 0 errors. A copy of an old save on Medium 8.91 ms, 0 errors, removed again. Real saves the same, 4 of 4. Pet buttons on a pretend controller (Unleash, tag move, call) tried in P116: all three work. Handoff written. | done, Unity closed |
| 26th 11:45 | Real sound (steps 93 to 95), after Tyler's yes to the three downloads. The computed music, effects and murmured speech are gone: 1,132 of 1,133 effects are recordings (FSD50K, only makers who gave them to the public domain, and VSCO orchestra notes; 1,652 files), 22 pieces of music (FreePD), and all 1,451 lines are spoken in English by 94 voices (Kokoro). Every piece stands in Resources/Sound/CREDITS.txt. New: Settings, page Sounds (what was just heard, HEAR, ON and OFF for good); nobody is cut off by the next line; every sound ends at its distance (the engine kept far battles at a floor for ever, 18 dB over the world around him); a crowd of blows makes room; effects step back under a voice and voices call louder in a fight; the four crystal families are about equally loud (tools/sound/sound_even.py); wind, rain and rooms are loops of 12 to 24 seconds and engines of 9 (the truck 2), so they do not come round like a clock; a small text on the screen rings at most once in 12 seconds. | Whole suite on 9fed4c31: 4,711 of 4,719 passed, the 8 failures are the old known ones; after the long loops 136 of 136 sound tests, and all 3,582 recordings load with the right length. Windows build on 25061daf: 0 shader errors, starts in 20.3 s, finds 1,908 spoken lines and 22 pieces of music. Story walk twelve of twelve missions, 0 problems. Finished game on High at 1920x1080, Unity closed (average, 95 of 100, worst): fights and horde 10.75, 14.27, 373 ms; ten minutes over 21 places 10.17, 14.12, 473 ms, the slowest place a fight with 14.06 ms on average (71 fps); a copy of an old save on Medium 8.79, 11.07, 139 ms; 0 errors in all of them. Another program was at work on one core meanwhile. Guard check 7 of 7, the real saves are the same 4 of 4. Heard by a speech recognizer (76 of 100 words of the clean lines), measured in a recording of the running game: in a fight a voice stands a median 4 dB over everything else (before: 7 dB under it). NOT RUN: nobody has listened. |
| 26th 12:30 | Tyler's verdict on the recorded sound: "Sounds good". (Sent before it: a minute of the game's own sound, Builds/Look/SOUND/listen.wav, and the finished game. Which of the two Tyler listened to is not known.) | The sound work is closed. Next in the plan is Run 7 (riding the pet), only after Tyler's yes. |
| 26th 15:32 | Run 7 (steps 98 and 99), Tyler's order: ride a Senior, become ONE with a Master and reach it before the middle of the story, stop at 80 percent of the weekly limit. Built: riding on all five pets (gallop, leap or flight, bite, breath, dive, ram, tag move, hands free while aiming; numbers in PetRideRules, seats from the bodies' own anchors), five new merged bodies made in Blender on his own skeleton plus jaw, wings and tail (OneBodyRig, LookOneBody, OneRules), three aeries 132 m up with one gift each (AerieRules), and the pace: ready at the latest after 1, 3 and 5 of the twelve missions. One save field is new (BondSave.Aeries). Found by playing and mended: he sat inside the pet instead of on it; the merged crystals were dull grey; a car took him out of the saddle but left him riding; E or Y got him off and in the same frame back on; with a Master ready a held Y in a fight made them one instead of letting him off; the Crown of Dusk was black at night (it wears glowing cracks now). The stop of half a second right after the start had two causes: one reading of the whole ground in LookWildDetail (it runs on a worker now) and the places of the 140 chests, which ten parts of the game each worked out anew, two of them while he already played (LootWorldLayout works them out once per city now). In the finished game the worst frame after the first seconds was 473 and 384 ms before and is 67 ms now, and the start takes 18.4 seconds instead of 20.9. | Plays P127 to P136 in Unity with pictures of every pet ridden, of every merged body and of all three aeries, 0 errors in all of them; 14 edges (car, room, last blow, save while one, falling off in the air) and 5 lines of the growth in a new story all good; getting on and off with E, F and Y; strength measured on five crew fighters (health a second): fists 33 to 55, a ridden Senior 58, a ridden Master 100 to 200, as one with a Master 140, with the strikes of the pet 210 to 240. |
| 26th 17:03 | Run 7 (step 100): last look at riding with fresh eyes. The pet bit people only: wards of a keep, turrets, targets, braziers, crates and hostile cars take its bite, breath and landing now (one helper for his powers, the ridden pet, the rings of the one being and the giants of Unleash), and a gallop scatters street props. An arrest or a fall out of the world while they are one parts the two first, the new body was squeezed into his own bones otherwise. As one with a gun raised the wings lie down and the camera stands further off (a wing covered half the picture). The line of his flight stands above the power row in a fight, it lay under the icons. The nest offers its gift from 8 m. Closing checks of Run 7. | P138: 18 edges of riding and being one, 18 good (put somewhere new, stage or pet changed in the middle, sent home, the Veil, a gun from the saddle and as one, urn, turret, three street props at a gallop, both landings, a ward stone from 525 to 0 by bites), 0 errors. The gift of the nest taken with a real press of E. A film of 71 seconds from the running game (Builds/Look/RUN7/riding_and_one.mp4). Whole suite on the last code 16:18 to 16:32: 4,747 tests, 4,739 passed, the same 8 old failures, none new. Story walk P139: twelve of twelve, 0 problems. Windows build 16:34 of exactly this code, 0 shader errors, 0 code errors. Finished game on High (average / 95 of 100 / 99 of 100 / worst, ms): fights and horde 10.80 / 14.45 / 15.88 / 62.4 (worst before 373), ten minutes over all places 10.18 / 13.85 / 16.36 / 110.6 (worst before 473), riding and being one in a breach three times: 8.62 / 11.29 / 12.61, 8.66 / 11.58 / 13.05, 8.65 / 11.56 / 12.90, worst 3461, 73.3, 39.6 (the one stop of 3.5 s came once in three runs, every step of the game before it took under 4 ms, so most likely the picture waited for Windows or the graphics card, graphics memory at most 3.5 of 8 GB; cause NOT proven). A copy of the old save on Medium 8.72 / 11.21 / 13.59 / 87.9. 0 errors, 0 exceptions in all. Guard check 7 of 7. Real saves the same, 4 of 4. |
| 26th 18:05 | Run 7 (step 101, interim): the first seconds of play. My sentence "the start of the game no longer freezes" was too strong, the raw numbers of the finished game said otherwise: a frame of 0.9 s behind the black, then stops of 0.12 to 0.29 s until 2.5 s after play began, while the picture was already there. Markers round every step named the main cause: the six pictures of the hair were painted one after the other in the first frame of play, 314 ms. Other cores paint them during the loading now, a frame makes new live bodies only until it has spent 6 ms on them, and after a loading the black waits until the world is set out, with the quiet line "The world wakes ...". | In the editor the first frame went from 487 to 112 ms, pictures of the first seconds opened. Story walk P140: twelve of twelve, 0 problems. Whole suite 17:36 to 17:58: 4,755 tests, 4,747 passed, the same 8 old failures, none new. NOT RUN YET on this code: Windows build, first seconds and speed of the finished game (the owner plays). The finished game on the PC is still the build of 16:34 (step 100). |
| 26th 23:34 | Run 8 (step 102), Tyler's order "The Link, and fights worth a giant" (18:14, 5 hours at most, stop at 80 percent of the weekly limit). Part 1, I want to see us: the seat is higher and the camera looks over his shoulder, Malik is seen from head to hips on all five pets, on the ground and in the air; the merged being is 1.78 to 2.0 times his size and the fight camera stands nearer, it fills 46 to 52 percent of the picture height. Part 2, the Link (BondLineRules, MirrorRules, BondSystem.Line, .Trade, .Mirror): from Junior on a held line cuts and marks whoever it sweeps through, one press trades places, one guard covers both, the pet repeats his blows; it lives only in a fight, a full bar lasts 20 seconds, it breaks at 16 m. Seen with all five pets, in a tier 2 breach a Master's line cut 44 times. Part 3, the sky fights back (Creatures/Sky, PlayerCombat.Sky): wyverns and griffins hunt a flying pair, a breach sends a flying wave, lock, roll, breath and dive in the air, a guardian before the gift of each aerie (new save field Guardians, gifts already owned stay), a Senior flies through the storm of its heart, a Master through all. Part 4: a great attack for each of the five beings (GreatRules, BondSystem.Great) and the rival Ilven Sarrow with his beast Vesk (RivalRules, RivalDuel), three fights at the Proving Ring, in the last one the two become one, 15 new spoken lines. Found on the way and repaired: the pet answered only bare fist blows of the Link, a guardian that rests kept a full boss bar. Plays P141 to P145, 0 errors in every scene; 109 of 109 tests of the touched parts in Unity at 23:15. Choices: line hits fill no Bond bar, the flying wave is made of the known swarm kinds, one being passes every storm, the white banner of the rival at the ring was left out. Fable passed its mark early, the last judging looks are my own. The PC was asleep from 19:58 to 23:08, only working time counts for the 5 hours. From 23:28 to 23:32 my own idle Unity stood open beside Tyler's game: memory ran out and the swap file grew by about 18 GB on C: until I closed Unity, then the space came back. Rule from it: after a chain has ended my Unity never stays open idle. | Play the corrections (rival, the controller that is switched on in the middle of play, the gift of a won nest), the film, closing checks, handoff. |
| 27th 06:20 | Wrap up (step 103), Tyler's order "Wrap up and stand by" (05:18, 90 minutes at most, not past 95 percent of the weekly limit; nothing new is built). The last corrections of Run 8 played once in the editor, with a pretend controller and a test player: the rival on Story difficulty, fight 1 won in 14.7 s (26 health lost), fight 2 in 29.7 s (39), fight 3 in 68.2 s (133) and once more in 60.3 s (114), a sign 0.85 to 2.20 s before every attack. The gift of a nest: refused while its guardian lives, given after it fell, a gift already owned stays. A controller switched on in the middle of play is noticed by itself. One guard covers both through the Link (the pet lost nothing under LB). In the air with the controller: take off 29 m, lock, roll, breath (73 damage at 7 m). The pet's answers: in two running fights only 4 of 5 and 1 of 5 presses were answered, which looked like a fault. Counted one by one it answers every blow that goes out, and against enemies that stand still palm, clap and volley went out 18 of 18 times and were answered 12 of 12 times under the Link, by controller and by keyboard. The missing ones came while enemies were hitting him, most likely his blow was broken off; nothing was changed. One small fault found and fixed (2e137dba): a press on the trade in the first second of the Link, while the pet still leaps to its place, was lost; it is now kept for up to 1.6 s. The three rival fights at 05:24 had single stops of 1.4, 4.0 and 5.9 s just after the Unity of another project had started beside mine; fight 3 again at 05:33: worst frame 141 ms. Most likely the load of the PC, not proven. Closing checks on 2e137dba: story walk twelve of twelve missions with 0 problems; whole test set 4,778 of 4,786 (the 8 old known failures, the same names as before Run 8); Windows build at 06:08 with 0 shader errors and 0 code errors; the finished game started once with a copy of the old save on Medium: 28 s to play (24 to 28 before), average 8.76 ms, 95 of 100 frames under 11.00, 99 under 13.25, worst 94.0 (the build of the 26th: 8.72, 11.21, 13.59, 87.9), 0 errors. Its stops in the first seconds, 0.52 s the longest, now lie behind the black and the picture is clear 4.3 s after play begins. Guard check 7 of 7, real saves 4 of 4 the same. The version before stays as a spare in Builds/Windows_lastgood_26Dec. |
| 27th 06:22 | Wrap up (step 104): the film of Run 8, 48 seconds, 1280 x 720, no sound, `Builds/Look/RUN8/run8_the_link_and_your_rival.mp4`, and the picture sheet `Builds/Look/RUN8/all_five_ridden.jpg`. Four scenes recorded in the running game with 0 errors: the Link and the trade with Skein, a fight in the air on Glint, KILN FALL, the third fight against the rival. One second is cut out, there a big crystal of the breach stood right before the camera. After this: stand by. Unity and Blender are closed, nothing is scheduled, nothing starts by itself. |
| 1st 22:25 | Run 9 (step 105), Tyler's order "Heartfall, the twenty-minute battle" (19:34 on 1 January 2027, 6 hours at most, at most 30 percent of the weekly limit, which stood at 5 percent). The plan for a game of up to four players is in `Docs/TOGETHER.md`, the design of the battle in `Docs/HEARTFALL.md`. Built in part 1: the beacon in the home court, the place as a setting, the ward with its seals, five waves at three anchors, two Warden pairs (three with three fighters) that become one, Ombral the Heartbound (18 m, nine parts, three phases), three Echoes with gauntlets and pets, down and up again, the chest and its page, music, sky and light for each act. All code asks for the fighters of the battle, a test holds that. Test player `HeartWalk` fights with pretend keys. Trials of one act each in the editor at double speed, 0 errors: act 2 alone 4:01, act 3 alone 2:20, act 4 alone 4:42 and won, act 3 with three Echoes 2:33 with 16 shared Fusions. After them the Titan got 40,000 health and the Wardens a third more, no great attack can skip a pair, the shard hangs over the field while the Wardens fight, the fallen Titan goes up in light so that it no longer lies on the chest. The laptop was on battery from 21:19 to 21:55: no play, no build, only writing and offline tests. | Part 1 stands, weekly use 12 percent. Next: two whole battles. |
| 2nd 00:55 | Run 9 (step 106), parts 2, 3 and 4 of Heartfall. A whole battle alone, played by the test player in the editor (pretend keys, tier 1, Street): the first one (b1, double speed) was lost after 18:48. The main cause was mine: once the second Warden pair was one body, its thread ran from hand to tail, too short to cut, so nobody could open it and it healed until the time limit of the act. Now the thread hangs from the shard over the field. Also the Wardens and seals are a little softer and the harm is set per act. The second one (b2, triple speed) was WON after 18:51: act 1 2:05, act 2 4:16 (1,724 of 1,869 enemies, two anchors lost), act 3 3:54 (both pairs opened by their own answer), act 4 8:37 (strings cut by the Link, the race won as one being after 70 of 105 seconds), 30 Links, 3 songs, 9 tonics, 0 falls, 0 errors, the chest was opened and its page read. All three Second Winds were left, so the enemies' harm went up by a sixth to a fifth in acts 2 to 4. Badly played from act 3 on (p1: no answers, no Link, no Unleash): LOST after 6:11 with all three Second Winds spent, as it should be. After that the enemies were a sixth to a fifth stronger (b3, triple speed): WON after 17:51 with exactly one Second Wind left, two falls in the Titan's first phase, 1 percent health at the closest moment, act 1 1:47, act 2 3:54, act 3 3:04, act 4 9:05, 1,589 enemies, 27 Links, 3 great attacks, 11 tonics, 0 errors, the page of the chest seen in a picture. That is nine seconds under the 18 minutes asked for, so the three seals of the ward now hold 900 instead of 600 (not played alone again). With three Echoes (pretend keys, triple speed, normal speed in the great moments): the first try (w4) was stopped by me after 6:15, because falls of the Echoes in act 2 had already spent all three Second Winds. Now the last Second Wind is never spent on an Echo, and an Echo feels the plain blow without the act's measure (two new tests). The second try (w5): acts 1 to 3 in 11:09 (act 1 0:46, act 2 4:32 with one anchor lost, act 3 5:51 with three pairs), no fall of Malik, two of Virel, one Second Wind left, 63 shared Fusions, one great attack that joined, 6 hands taken, 0 errors. Then all three Echoes went out in the first phase of the Titan, and the rule kept them out until its next phase, so its life, grown for four fighters, went down far too slowly; the run ended by its time limit after 15:45. Now an Echo that is out comes back by itself after 25 seconds and feels the Titan's blows by a third less (one new test). The Titan alone was then played again with three Echoes (w6): WON after 9:01 with exactly one Second Wind left, no fall of Malik (two of Ashka), two Echoes went out in the race and the first came back by itself after 25 seconds (the battle was won before the second could), 11 Links, eleven strings cut, three attacks of two that joined into one, 37 shared Fusions, the race won after 122 seconds as one being, chest opened, page read, 0 errors, 10.5 ms average in the editor. The round flashes of the battle were flat discs, now they are soft glows. A pretend controller found a real fault: with a full Bond bar a held Y neither let the anchor sing nor put him in the saddle, because a hold answers only the first who asks and his moves asked before the prompt did. Fixed in GInput and proven in a scene (pad4: the song, into the saddle, out of it, one being, all four by held Y). Eleven findings of a first-time player fixed (hold Y in a fight for the anchor, a fallen Echo and the pet, prompts with their button, short answers on the screen, quieter Echoes). Found in the pictures and fixed: the white discs of the ward stood beside the real seals, the Titan's fall showed a white ball and an orange dome, round lights were corners, a battle lost by walking away could lose the next one at once, his powers moved him while he rode (16 errors in b1). A win is saved at once, and the hour, weather, place and health from before the battle are what is saved. | 81 of 81 tests in Unity, twelve compile setups fine, real saves 4 of 4 after a won battle, weekly use 14 percent |

## HANDOFF, Heartfall, the twenty-minute battle (Run 9, 1 January 2027)

### Five things you can do now that you could not do before

| What | Keyboard and mouse | Controller |
|---|---|---|
| **1. Call down a Heartfall.** The golden splinter in your home court (mark H on the map) opens the great battle at once in Free Roam, and in the story from the day your pet is a Senior. Pick a tier and how many Echoes come along, then CALL IT DOWN | E at the splinter | Y at the splinter |
| **2. Fight a Titan of eighteen metres.** First from your pet's back: | E beside your pet, Space to take off, left mouse bites, hold it for the breath | hold Y beside your pet, A to take off, RB bites, RT for the breath |
| then cut the strings that hold it with the Link, | hold right mouse, press C, walk so that the line lies across a string | hold LT, hold Y |
| then win the race for its heart as one being | hold C | hold Y on foot, LB and D-pad up in the saddle |
| **3. Go down and get up again.** At zero health you are down, not out: beat one enemy in eight seconds and you rise. Three times for the whole battle | left mouse, your palm still fires, hold it for the beam | RB, hold it for the beam |
| **4. Fight beside up to three Echoes**, heroes of light with a pet each. Set off a mark that one of them left, take a hand, | hold right mouse, press C near one of them | hold LT, hold Y |
| or strike together while READY stands over one of them. Get one up that is down with | hold right mouse, tap C; E | hold LT, tap Y; hold Y |
| **5. Win a Heartshard chest and your first petal of Heartglass**, and open the next of five tiers | E at the chest | Y at the chest |

### NOT RUN

- **A person playing it.** Every time and result above comes from the test player. You will look around and read, so expect to be slower.
- **Tiers 2 to 5** have never been played, only their rules are tested.
- **One or two Echoes** for a whole battle. Three were played.
- **The battle inside the story.** Only the opening rule was checked.
- **A real controller in a hand.** I used a pretend one.
- **Sound by ear.** My runs are muted, so nobody has heard the music of the four acts in the battle.
- **The battle at another place** than near home (Run 10 needs that).
- **The whole battle alone with the tougher seals** of act 1.
- **A whole battle with three Echoes in one go** after the last rule change. I played it in two parts, together about 20 minutes.

### The battle in short

- **Where:** open land near home, about 1.4 km south of the court. The place is a setting of the battle, so Run 10 can start it at a town.
- **Act 1, the Fall:** ride or fly to the site while hunters of the sky come, roll through the shock ring, break the three seals of the ward.
- **Act 2, the Storm:** five waves, 1,589 enemies beaten in the whole battle played alone. Three anchors: leave one in peace and it fills with light, then its song (E beside it, on the controller hold Y) breaks the crowd. A lost anchor makes the Titan stronger.
- **Act 3, the Wardens:** Kaerd and Brall open to a perfect guard (right mouse, LB, just as the blow lands). Nhalia Threnn and Siv are bound by a thread of light: cut it with the Link or roll through it. As one body the thread hangs from the shard over the field. Each pair becomes one.
- **Act 4, Ombral the Heartbound:** 18 metres, nine parts that break, three phases. No great attack can skip a phase or a pair.
- **Echoes:** they can go down and use a Second Wind like you, but the last one is always kept for you. An Echo that is out comes back after 25 seconds.
- **Tiers 1 to 5:** a win opens the next. A higher tier hits harder and holds a little more, it is not a longer battle.

### Checked on the last version

- **The whole battle alone**, played by the test player (tier 1, Street, pretend keys): won after 18:51 with all three Second Winds left, which was too easy. With stronger enemies: **won after 17:51 with exactly one Second Wind left**, two falls, 1 percent health at the closest moment, no errors. Played badly on purpose from act 3 on: **lost** after 6:11. After that the seals of act 1 got half as much health again, because 17:51 is a little under your 18 minutes.
- **The battle with three Echoes, in two parts:** acts 1 to 3 in 11:09 without a fall of yours. Then all three Echoes dropped out at the Titan and the rule kept them out too long, so I changed the rule and played the Titan again with three Echoes: **won after 9:01 with exactly one Second Wind left and four seconds on the clock**, no errors.
- **Controller:** with a pretend controller a held Y lets the anchor sing, puts you in the saddle, takes you off again and makes you one being. Until tonight a held Y at an anchor or beside your pet did nothing while the Bond bar was full.
- **Looks, judged harshly from pictures by a second pair of eyes (0 to 10, first look in brackets):** battlefield 6 (5), Titan 6 (5), Wardens 6 (4), Echoes 4 (3), easy to read 5 (4).
- **The chest and its page:** seen in pictures, with the time, the Second Winds left, the best moment and what tier 2 asks.
- **The story:** the splinter stays closed while your pet is a Baby or a Junior and opens for a Senior and a Master, checked in the running game.
- **Whole suite in Unity:** 4,841 of 4,849 passed. The 8 that fail are the same old ones as after Run 8, none of them is about the battle.
- **Story walk:** twelve of twelve missions, with a failure on purpose at every checkpoint, 0 problems.
- **Windows build:** made on 2 January 2027 at 01:17 from the tested version, no errors: `Builds\Windows\NeonSyndicate.exe`. All twelve compile setups are fine.
- **Speed of the finished game, High, 1920x1080, Unity closed:** the Titan with three Echoes ran at about 137 pictures a second on average, 99 of 100 were faster than 90, the slowest single one took 28 thousandths of a second, no errors. That was the Titan's first phase, about two minutes. You asked for 60.
- **Saves:** a copy of your old save loads and plays in the new version, a won battle is saved, and your real saves are unchanged (4 of 4).

### Known flaws, for next time

- **Act 1 is short.** You asked for about three minutes. The test player needs 1:47 alone and 46 seconds with three Echoes.
- **The one to fix first: crowded pictures.** In busy moments numbers, labels and words lie on top of each other and hide you and the Titan. That comes first next time.
- When you go down close to the Titan, the red picture and a camera inside its body can hide you.
- The pet can cover you or your target, and as one being its wings can fill the picture.
- Of the three Echoes only Virel (pale blue) is easy to see as a person. Ashka and Onn look like a flame and a dot from far away, and their pets are hard to tell from enemies.
- Act 1 is plain daylight, the torn sky is hard to notice. In act 4 the sand near the Titan is too bright, and up close it still looks like many flat plates.
- Siv, the flying beast of the second pair, hovers without beating its wings.
- Of the third pair (three fighters or more) one idea is not built: that the line between them shares the damage.
- If you fall out of the world during the battle you wake up on a road far away.
- If you leave the battle in its first seconds, the falling shard stays in the sky until its flight ends.

## HANDOFF, the Link and fights worth a giant (Run 8, 27 December 2026)

### Every new button of Run 8

| What | Keyboard and mouse | Controller |
|---|---|---|
| **The Link**: a line of light from your hand to your pet that cuts everyone it sweeps through. Junior or older, on the ground, in a fight, a quarter of the Bond bar | hold right mouse, press C | hold LT, press Y |
| The Link with a Master and a full Bond bar (a tap is Unleash) | hold right mouse, hold C a moment | hold LT, hold Y a moment |
| Linked: trade places with your pet | C | Y |
| Linked: one guard covers both of you | right mouse | LB |
| Linked: let the line go | hold right mouse, hold C | hold LT, hold Y |
| **In the air on your pet**: roll out of the way | tap Shift with A or D | tap B with the left stick to a side |
| In the air: lock on the nearest flyer | Z or middle mouse | R3 |
| In the air: its breath at a flyer in front of you, a dive on one far below | hold left mouse | RT |
| **As one with a Master: the great attack**, it needs a fifth of the Bond bar | hold right mouse, tap C | hold LT, tap Y |
| **Call your rival** at the ring keeper in front of Veyra Lofts | E, then RIVAL | Y, then RIVAL |
| The gift of an aerie, after you beat its guardian | E in the nest | Y in the nest |

While the Link holds, your pet repeats the blows of your hands by itself. To see all of it at once: Free Roam, Pause > BONDS, choose a
pet, SET: MASTER. Then go to the keeper, RIVAL, The White Accord.

### New without a button

- You always see Malik on the back of all five pets, and the merged being is nearly twice his size.
- Wild wyverns and griffins hunt you in the air, a breach sends a flying wave when you fly near it, and a guardian holds each of the
  three nests. Gifts you already had stay yours.
- A Senior flies through the storm of the crystal its heart wears, a Master through every storm.
- A controller that you switch on in the middle of the game is noticed at once.

### Checked on the last version

- Story walk: all twelve missions from start to end, with a failure on purpose at every checkpoint, 0 problems.
- Whole test set: 4,778 of 4,786 passed. The 8 that fail are the old known ones, the same names as before Run 8.
- New Windows version, `Builds/Windows/NeonSyndicate.exe` of 27 December, 06:08: built without an error, started once with a copy of your
  old save on Medium. 28 seconds to play, about 114 pictures a second, no error. The stops of the first seconds now lie behind the black.
- The version before it is kept as a spare: `Builds/Windows_lastgood_26Dec/NeonSyndicate.exe`.
- Your real saves are unchanged, 4 of 4. The check of the protected files passes, 7 of 7.
- The film of Run 8, 48 seconds from the running game, without sound: `Builds/Look/RUN8/run8_the_link_and_your_rival.mp4`.
- In the editor, with a pretend controller: the rival (three fights won on Story), the gift of a nest, one guard for both, the pet's
  answers, take off, lock, roll and breath in the air.

### Not run

- A real controller in a hand. A pretend controller inside the game pressed the buttons of the Link, of the air and of the great attack.
  Three new ones were not pressed with it: the Link of a Master with a full bar (hold LT, hold Y), RIVAL at the keeper, and Y in the nest.
- The rival on a harder setting than Story.
- The speed over all places with Run 8 in it. Only the checks above were measured.
- Sound: it plays, but I cannot hear it. How fast the pets grow and how the fights feel is for you to judge.

### Left for later

- Run 9: the twelve Aspect Orbs. Run 10: the eight Engines and five missions. Run 11: the Rite of the Crown, balance and the last proof
  (Docs/BOND.md).
- Small flaws that I saw and left: as a winged being with a gun raised, a wing can cover a quarter of the picture; the wings hang like a
  cape when you stand; a big crystal of the landscape can stand before the camera; the words OPEN: STRIKE IT can lie over the crown of
  Glint's being; "Back to the breach, or it folds" flickers when you circle wide; your pet can stand large at the edge of the picture while the rival talks.
- The white banner of the rival was planned and left out.

## HANDOFF, riding and becoming one (26 December 2026)

### Five things you can do now that you could not do before

| What | Keyboard and mouse | Controller |
|---|---|---|
| 1. Ride your pet, from Senior on. To see it at once: Free Roam, Pause > BONDS, SET: SENIOR | E beside it, Shift gallops, E or F gets off | Y beside it, hold B gallops, Y gets off (hold it in a fight) |
| 2. Take off from its back. Glint, Skein and the wyvern fly, Hob and the jackal leap far | Space, hold it to climb, Ctrl sinks, Shift races | A, hold it to climb, L3 sinks, B races |
| 3. Fight from its back: it bites, breathes its crystal, dives out of the air, throws whoever stands in its way, and your palms still work | left mouse bites, hold it for the breath, hold right mouse for your palms, C for its big move | RB bites, RT for the breath, hold LT for your palms, LB and D-pad up for its big move |
| 4. Become ONE with a Master: your whole body changes into Prism Lord, Kiln Colossus, Tempest Herald, Stormfang or Dusk Reaver. SET: MASTER in Pause > BONDS | hold C, tap C and the pet strikes out of you, Space in the air for wings, hold C to part | hold LB and D-pad up (in a fight hold Y), tap Y strikes, A in the air for wings |
| 5. Find three aeries, islands in the sky with a nest. Each gives you a gift for good. Windrest is seen from home, Pause > BONDS marks the nearest | land on it, get off, E in the nest | land on it, get off, Y in the nest |

Try it like this: Free Roam, Pause > BONDS, take the Violet Wyvern, SET: MASTER, close the menu. Get on with E (Y), Space (A) and fly over
the city. Land, get off, hold C (LB and D-pad up) and you two are the Dusk Reaver.

### When you get it in the story

Junior after the first mission at the latest, Senior after the third, Master after the fifth of twelve. So you ride from about a quarter
of the story on and become one before the middle, as you wished. Playing with the pet still makes it grow faster. The rite stays: stand
at one of the four stones and press E (Y).

### The start of the game no longer freezes

CORRECTION, 18:05: this heading was too strong. In the finished game of 16:34 the first two and a half seconds of play still stutter.
That is changed in the code of step 101, the finished game with it is not built and not measured yet.
27 December: since the Windows version of 06:08 the stops of the first seconds lie behind the black (0.52 s the longest), the picture is clear 4.3 s after play begins.

Right after the start the game stood still for half a second. Two things did that. The first was one reading of the whole ground of the
world, it runs beside the game now. The second I found only in the finished game: the places of the 140 chests were worked out ten
times by ten parts of the game, a third of a second each, two of them while you already played. They are worked out once now. The
longest stop in ten minutes over all places was 473 ms and is 111 ms, and the game starts in 18.3 seconds instead of 20.9.

### Not run, and not known

- NOT KNOWN: how the pace feels. That you are ready after missions 1, 3 and 5 was played by a script in a new story, not by a person
  over hours.
- NOT RUN: a real controller in a hand. Every button of this run was pressed on a pretend one in the running game.
- NOT RUN: a development build.
- NOT CHECKED: sound. Riding, the change and the aeries use the recordings that were already there. I cannot hear.

### What changed

- A Senior and a Master carry you, all five of them. The seat, the grip of your hands and your feet come from the body of each pet.
  Nothing throws you out of the saddle, and the pet takes a part of every hit. A car, a bike, a room or a mission takes you down first.
- From its back and as one your blows also break things: crates, turrets, hostile cars and the ward stones of a keep. At a gallop what
  stands in the street flies out of the way.
- Guns work from the saddle and as one. While you fly in a fight your speed and height now stand above the row of powers, they lay
  under the icons before.
- A Master becomes one with you whenever you like. Outside a fight it lasts as long as you want. In a fight a full Bond bar lasts 24
  seconds, every enemy you beat with your hands gives some back. A blow that would kill you parts you instead, you keep a quarter of your health.
- A Senior already gives you arms, shoulders and head of the same body in the Bond Form.
- Five new bodies and three islands, all made in Blender. Your saves got one new field, the gifts of the aeries. Nothing was removed.
- How strong it is (health that five fighters lose a second): your fists 33 to 55, a ridden Senior 58, a ridden Master 100 to 200, as
  one with a Master 140, with the strikes of the pet 210 to 240.

### What I decided for you (say so if you want it another way)

- With a Master beside you the wheel of hearts is on hold U, because hold C makes you one. On a controller it is LB and D-pad up in a
  fight.
- On a controller in a fight Y belongs to becoming one. So get on your pet before the fight starts, or use E on the keyboard.
- Old saves: a pet that is a Junior or Senior by its level can be ready to grow at once, when your story is far enough. The rite at a
  stone stays the door.

### Proof (in Builds/Look/RUN7, on this PC only)

- `riding_and_one.mp4`: the film. `riding_and_one.jpg`: all five pets ridden and all five merged beings on one page.
- `aerie0_big.jpg` and `aerie12_big.jpg`: the three islands.

### Checks

- All tests on the last code: 4,747, of them 4,739 pass. The other 8 are the old ones known since before this run, no new one.
- The story: a script walked all twelve missions, 0 problems.
- The finished game on High at 1920x1080: ten minutes over all places 98 frames a second on average, fights and the horde 93, riding
  and being one in a full breach 116. The slowest one of a hundred frames still makes 60.
- A copy of your old save loads and plays, 115 frames a second on Medium. Your real saves are untouched, 4 of 4.
- 0 errors in every play. The guard check says 7 of 7.
- One thing stays open: in the first of three riding runs the picture stood still once for 3.5 seconds, 142 seconds in. No part of
  the game was busy just before it, so most likely the picture waited for Windows or the graphics card. That is not proven. It did not
  come back in the other two runs (worst 73 and 40 ms). If you ever see such a stop, tell me where you were.

### Small flaws I know

- In the first two seconds after the start the game still stutters a little while it sets out far places.
- As a winged one with a gun raised a wing still covers about the left quarter of the picture. The aim itself is free.
- A big crystal of the landscape can stand between the camera and you for a moment, most of all as one, the camera is further off then.
- The wings of the one being hang like a cape when it stands still. The feet are plain, and the fur of Stormfang is short on arms and
  legs.

### Next

Run 8 of the plan in `Docs/BOND.md`: the Link, a line of crystal light between your hand and the heart of your pet that you hold. The
deepest part of Run 8, becoming one with the whole body, is done already.

## HANDOFF, real sound (26 December 2026)

### What you can hear now that you could not hear before

| What | How to hear it |
|---|---|
| 1. People speak English. Everybody who talks says the words on the screen, 94 different voices | Start the story, or walk up to anybody and press E (Y) |
| 2. Recorded music on foot: at home, by day, by night, on the Strip, in the wilds, the Frostline, the Veil and the Underheart, with rests of quiet in between | Just walk. The title has its own piece |
| 3. Fight music that comes with a real fight and goes with it, other pieces for a great fight, a boss and a breach | Open a breach and fight |
| 4. Recorded blows, steps, doors, glass, fire, thunder, wind, creatures and weapons in place of the computed ones | Everywhere |
| 5. The song crystal in every ride: five stations with recorded music | In a car or on a bike: the keys , and . (D-pad left and right) |

**Something annoys you?** Pause (Esc or Start), SYSTEM, SETTINGS, page Sounds. It lists what you just heard, in plain words. HEAR
plays it again. Switch it from ON to OFF and it stays quiet for good. It works for music too. The name in brackets is what to tell me, then
I put a better recording in its place. The four sliders (Master, Music, Effects, Voices) are on the same page.

**Battles far away are silent now.** I found this only by measuring: the engine let every sound fade with the distance, but only down
to a floor, and then kept it there for ever. Street battles more than a kilometre away were played beside you all the time, about
18 decibels louder than the birds, steps and wind around you. That was very likely a large part of what annoyed you. Now every
sound ends where it should.

**In a fight you can follow what people say.** Before, blows and music stood about 7 decibels over every voice there. Now a crowd of
blows makes room for itself, effects step back while somebody speaks to you, and people call louder. The voice stands about 4
decibels over everything else.

**Nothing comes round like a clock.** Wind, rain and rooms take the longest calm part of their recording (12 to 24 seconds), engines 9
(only the truck stays at 2, its recording is short), and the small sound of a text on the screen rings at most once in 12 seconds. The text itself always shows.

Nobody cuts anybody off any more: a new line of the story waits until the one before it is out. In the prologue Luma was never
heard, because Mara called in the same moment.

### Not known, and silent on purpose

- Tyler's verdict on 26 December: "Sounds good". It is one answer to the whole; no single sound was named. I cannot hear. The effects
  were chosen by title, by the votes of listeners and by pictures of the sound, the music by title and length. A speech recognizer wrote down what it heard of every spoken line: 76 of 100 words were right.
- The street musician and the player at the court are silent, and the song crystal skips its station Storm Break. The pieces
  meant for them carried another licence in their own labels, so I left them out, like three more.
- One sound of 1,133 is still computed: the heartbeat.
- The people who made the FSD50K collection of recordings ask to be written to when somebody uses it commercially. Each single
  recording in the game is public domain. Write to them before you sell the game.

### Where it lies

- `Assets/NeonSyndicate/Resources/Sound/CREDITS.txt` names every piece, its maker and its source.
- The recordings (183 MB) are only on this PC, in the local branch look-revamp-art-local. GitHub has the lists and the tools.
- `Docs/SOUND.md` says how to exchange a single sound, a piece of music or a voice.

## HANDOFF, pets that grow (26 December 2026, 05:40)

### Five things that were not possible yesterday

| What | Keyboard and mouse | Controller |
|---|---|---|
| 1. See every pet at every size today: in Free Roam open Pause > BONDS. The list on the left shows all five. CALL IT TO YOU brings one you do not have yet, SET: BABY, JUNIOR, SENIOR or MASTER changes it at once | Esc, 5, then click | Start, RT to BONDS, D-pad and A |
| 2. Unleash a Master in a fight: ten seconds as its ancient sire, three times its size. SET: MASTER fills the Bond bar for you, otherwise fights fill it | hold right mouse, tap C | hold LT, tap Y |
| 3. The rite: let your pet grow up at one of the four Veyari stones. Pause > BONDS marks the nearest one, in Free Roam TAKE ME THERE brings you to it | E at the stone | Y at the stone |
| 4. Send a Senior or a Master in: its tag move is a showpiece with its name on the screen | C | Y |
| 5. Call your giant out of its light. A Senior or a Master folds into a lantern at your shoulder in rooms, narrow lanes and cars, and comes out where there is room | hold N | hold LB, hold D-pad down |

Try it like this: Free Roam, Pause > BONDS, call Hob, SET: MASTER, close the menu. The map shows a torn diamond, below it stands a
pillar of light: go there, open the breach with E (Y), let the swarm come close, then hold right mouse and tap C (hold LT, tap Y).

### Not run, and not known

- NOT RUN: the pace of growing on a new save. Junior after about an hour, Senior after five, Master after twelve is the first guess of
  your order. Nobody has played twelve hours to check it.
- NOT RUN: the rite inside the story with a pet that earned it by itself. The rites I played were in Free Roam, where a stone grows a
  pet without conditions. The conditions themselves are tested.
- NOT CHECKED: sound. Nobody has listened to the new pet sounds. They are made sounds, short and quiet, until your yes to the recordings.
- NOT RUN: a real controller in a hand. The pet buttons were pressed on a pretend one in the running game, and all of them worked:
  Unleash (LT and Y), the tag move (Y) and calling the giant out of its light (LB and D-pad down).
- NOT RUN: a development build.
- NOT RUN: two bosses at the same time under one Unleash. One after the other was measured.
- NOT RUN: walking into an open venue, being taken by the wardens or going back to the title in the middle of an Unleash.

### What changed

- The pet is seen. In a fight it stands where the camera looks, on a ring of light in the colour of its heart. Its attacks are larger,
  the name of its tag move stands over it, and a short sign says when it took a blow for you, set off a mark or ended an enemy. One block
  shows its face, its stage, its health, the Bond bar and what its button does now.
- Twenty bodies made in Blender: Glint, Hob, Skein, the Neon Jackal and the Violet Wyvern as Baby, Junior, Senior and Master, and five
  ancient sires. It is the same animal growing up. All five have all four stages, nothing had to wait for Run 7.
- Baby: on your shoulder while you walk, before your feet when you stand. It finds things, throws a spark and cannot be hurt.
  Junior: the partner you know. Senior: moves 1.35 times as strong and 1.4 times as wide, the seat for riding is part of its body.
  Master: 1.7 and 1.8 times, with a crown of crystal. Within 12 metres of it your blows of its crystal hit 20 percent harder.
- The rite takes ten seconds: hand on the stone, a cocoon of crystal, once round with the camera, the new shape with its new title.
- Unleash: each of the five has an attack of its own that fills the field, and it looks different in each of the four hearts. Dusk
  falls while the sire stands there. Afterwards the Master lies beside you and rests 45 seconds (10 in Free Roam).
- `Docs/BOND.md` holds the plan of all six runs and, for Run 7, what was built and where it lies.

### What I decided for you (say so if you want it another way)

- Free Roam starts with Glint at your side as before. The page there calls any of the other four to you, each as a Junior. The story
  starts with Glint as a Baby, and the others are won as before.
- A wild Jackal or Wyvern that you tame is grown already and joins as a Junior.
- A pet from an old save wakes as a Junior, or as a Senior if it was Awakened at level 5. No pet starts as a Master, no stage goes back.
- Master in the story: the rank Awakened, or 800 trust and pet level 5. Then the rite itself awakens it.
- A boss loses at most 12 percent of its health to one Unleash, so that a boss fight stays a fight.
- An Unleash needs open ground and open sky: not in houses and not in the Underheart. When nobody is left to fight, the sire
  roars over the empty field and goes some seconds later.
- Told to wait (tap N), a Senior or a Master stands where you left it. As a light at your shoulder it cannot be told to wait.
- A pet that you set to a stage in Free Roam gets the levels of one that grew there, so that a Master hits like a Master.
- Any pet may use any of the four stones. The nearest one is the Ember stone in the Steppe, 829 metres from Veyra Lofts.

### Proof (in Builds/Look/RUN6/proof, on this PC only)

- `pets_sheet.jpg`: the five pets in their four stages, each beside Malik, photographed in the game.
- `pets_that_grow.mp4`, 58 seconds, from the player's own camera: the rite of Glint from Junior to Senior, a fight with Glint as a
  Senior, and two Unleashes in a breach (Hob in the evening, Skein at night). It has no sound. In the clip the buttons are pressed by
  my test player, and Malik cannot be hurt.

### Checks

- Whole test set in Unity, 05:00: 4,674 of 4,682 passed. The other 8 are the same ones that failed before this run (an old art receipt, two map models, a paused
  scene, a skin cover, an art catalog, two lift floors). None is about pets, fights, the story or saves.
- The whole story from the first night to Sunrise Debt walked once by my test player in the running game, 04:42: 0 problems, twelve of twelve missions.
- Windows build, 04:39: finished, 0 shader errors.
- Speed of the finished game (High, 1920x1080, Unity closed), pictures a second on average: the five Unleashes in a full breach 105,
  the ten hand places 80, fights 92, the fight with ten enemies 76, ten minutes through 21 places 96. The slowest place is the court at
  home with 69. In the long round one picture in a hundred was slower than 58 a second. 0 errors.
- A copy of your save from 25 October loaded in the finished game and was played for two minutes on Medium: 112 pictures a second, 0 errors.
  Its Glint got the new stage field. By the tested rule that is a Junior. The copy is gone again.
- Your four real save files are byte for byte the same as before the run. Guard check of the project, 05:27: 7 of 7.
- A test that froze the old look was rewritten: LookPetViewTests. Before, a pet before the camera faded as a whole; now a window opens in
  it exactly where it covers you.

### Small flaws I know

- The raised wing tip of a Master leaves the picture at the top for a moment in its rite.
- At night the wings of a sire look a little like a flat net.
- In a crew one enemy sometimes becomes a champion by the game's own rule. That one takes about forty seconds, the others three to nine.
- When you call a giant out of its light, it takes the first place with room. That can be behind you, where you do not see it at once.
- Once after every start the game stands still for about 0.4 seconds, in the first place it shows. It has done so since 25 December. I
  have not found the reason. It should be the first thing to look at in the next run.
- Not the game: a controller on this PC reports its left stick pushed fully to the left all the time. With it Malik would walk by
  himself. It is probably lying on its stick.

## HANDOFF, fights that fight back (26 December 2026, 00:25)

### Five things that were not possible yesterday

| What | Keyboard and mouse | Controller |
|---|---|---|
| 1. Win a Clash: his fist meets an enemy's crystal blow, or his Twin Beam meets a caster's beam. A ring closes three times, press as it closes. No mashing. | left mouse | RB (or RT) |
| 2. Catch a crystal bolt in the open palm and throw it back | hold right mouse, then left mouse | hold LT, then RB |
| 3. Take a flying enemy out of the air with the Giant Hand (uppercut first) | left, left, hold it; then E while he hangs | RB, RB, RT; then Y while he hangs |
| 4. Break open an enemy who has learned: when plates with the shape of your move grow on their forearms, use any other move. They stand open for a moment and take half as much again. | any other hand move | any other hand move |
| 5. Three missions that are fantasy now: rip open the Warden's tribute wagon (Crownless Mile), fell three giant Seal Keepers, each with a different hand move (Glass Saints), break the cage of a captive heart shard on a skyride (The Caged Shard) | the hand moves, E for the Giant Hand | the hand moves, Y for the Giant Hand |

Two more links: Crystal Clap, then hold left mouse (RT): he hops up and pounds the frozen crowd. Palm Blast, then Left Shift and left mouse (B and RB): he flies after it with his fist first.
The pet joins one link for each family: with Ember hands the clap and pound, with Storm the palm and dash, with Void and Glass the uppercut and Giant Hand.

Where: the Proving Ring in the court where Free Roam starts, E or Y at the ring, HAND MOVES (the links are parts 11 to 13). Everything stands in Pause > MOVES, and every new move shows a hint the first time.

### What changed

- Gauntlets: overlapping forged plates, knuckles, crystal that grows out of the metal, a shape that follows the forearm. Four outlines, one for each family. The twelve named pairs each have their own big sign. Mastery and core show on the cuff.
- His fists live: a glow while he fights, the light climbs up the cuff as he charges, a flare on a hit. The big hand of light grows out of his real hand.
- Enemies: a crew stands together, takes far turns, blocks or dodges the third same move, clashes, strikes back on Balanced and Hard (never on Story).
- Three missions with new places, goals, enemies, lines and rewards; the lines later in the story that spoke of the old events are changed too. Mission ids, checkpoints and saves are as they were.
- Twenty faults found by two readers of the new code are fixed. The ones you would notice: the Void palm really pulls now (from 7.5 to 1.5 metres), enemies that dodge really step aside (almost two metres), and nobody was moved by a push before. In a clash no other key can break it off. On a controller, opening the palms (LT) breaks a punch off, so a bolt can be caught in the middle of a fight.
- Sound, your message: the made music and the murmur are out of the game. The made effects are fewer, shorter and quieter, and a ceiling over the whole mix keeps big fights from crackling. Real voices, music and recorded sounds: not in the game yet. They wait for your yes to one download of free material (the question stands at the end of my last message).

### Proof

- `Builds/Look/RUN5/proof/one_real_fight.mp4`, 56 seconds: one real fight in the finished game, a captain and four fighters, on Story, from the player's own camera, played by my test player with a pretend controller. Three bolts caught and thrown back, four clashes won, six links, one with the pet. Bars and cards are hidden for the film. Its sound is today's calm made sound, without music and speech, recorded before the ceiling was built, so it still crackles in places.
- `Builds/Look/RUN5/proof/gauntlets_first.jpg`: the four families from behind and the twelve named pairs.

### Checks

- Whole test set in Unity, 00:24: 4,637 of 4,645 passed. The other 8 are the same ones that failed before this run (one old art receipt, two map models, one paused scene, one skin cover, one art catalog, two lift floors). None is about fights, the story or saves.
- The whole story from the first night to Sunrise Debt walked once with pictures on, 00:06: 0 problems. Missions 9, 7 and 1 also passed one by one on the evening before.
- Windows build, 00:02: finished, 0 shader errors.
- Speed in real fights of the finished game (High, 1920x1080, while it was being filmed): 91 and 96 pictures a second on average, the slowest one in a hundred at 60 to 62. The long speed run on this last state: NOT RUN here, it comes with the closing of Run 6.
- A copy of your old save loaded and played on step 66. On the last state: NOT RUN here, it comes with the closing of Run 6.
- Your real saves: the same, 4 of 4 files. Guard check of the project: passed.

### Not checked, and what is parked

- Nobody has listened to the sounds. Tests cannot hear.
- NOT RUN: a whole real fight on keyboard and mouse in the finished game (the ten moves and the links are tested on keys one by one), the new ceiling over the sound in the running game, a development build.

## HANDOFF, hands first (25 December 2026, evening)

### Five things that were not possible yesterday

| What | Keyboard and mouse | Controller |
|---|---|---|
| 1. Crystal Fists: every punch bursts with crystal | left mouse, again and again | RB, again and again |
| 2. Palm Blast, and the Twin Beam from both palms as long as the bar lasts | hold right mouse, tap left; keep left held for the beam | hold LT, tap RB; keep RB held for the beam |
| 3. Crystal Clap: a wave through a whole crowd, and it changes the pair in front | R | tap X |
| 4. Ground Pound: crystal grows out of the ground | jump, then hold left mouse | A, then RT |
| 5. Giant Hand: grabs a swaying enemy and throws him | E when GIANT HAND shows | Y when GIANT HAND shows |

The other four moves: Charged Fist (hold left, let go / hold RT, let go), Uppercut and Slam (left twice, hold it, hold it again / RB, RB, RT, RT),
Dash Punch (left in a sprint or after a dodge / RB), Shard Volley (hold right, tap R / hold LT, tap X). At the end of the punch chain the
weapon of his style flashes out of the fist.

Where: the Proving Ring in the court where Free Roam starts, E or Y at the ring, HAND MOVES. All ten stand in Pause > MOVES.

This replaces rows 1, 2, 3 and 8 of the older list below: the tap on R or X is the clap now, and the hold of right mouse or LT opens the palms.

### What changed

- At rest two crystal gauntlets, nothing sticks out. The loot shell shows on both hands, its rarity is the rim at the wrist, and it colours the hand powers.
- Real finger shapes: fist, open palm, spread fingers, grab, two hands together, and one shape of its own for each of the 17 powers.
- The twelve forms are called styles on screen. Their weapon is made of light, flashes out of the hand for the moment of the move and breaks.
- Ember burns and erupts, Storm jumps from enemy to enemy, Void pulls and pushes and its beam is a dark ball that drags them in, Glass throws panes, needles and splinters.
- In a breach the clap, the beam, the pound and the charged fist reach further.

### Checks

- Whole test suite on d25af150 (17:18): 4,442 of 4,451 passed. Eight failures are the old known ones. One was mine (the name of a power one letter too short), cured, and after it 68 of 68 and 34 of 34 touching tests passed.
- Story walk m00 to m11 on fe37321b, with one failure on purpose at every checkpoint: 12 of 12, 0 problems.
- Windows build of 17:42 from 79d8654b, the last code: no errors.
- Speed of that finished game, High, 1920x1080, Unity closed, ten minutes over 21 stops: 9.95 ms on average = 100 frames per second (95 of 100 frames under 13.6 ms), no errors. Slowest stop: a fight at home by day, 13.6 ms = 74. Fight of ten 11.5 to 13.1 ms (76 to 87). Horde of 48 7.0 to 9.4 ms (107 to 143). Before the hands it was 102 on average and 76 at the slowest stop.
- In these runs the test player holds a gun in the fights and strikes heavy blows of the gauntlets in the horde. The speed of all ten hand moves in the finished game: NOT RUN.
- The ten moves by presses of a pretend controller, in Unity: ring practice 10 of 10 counted at the first press, film of all ten without an error.
- The ten moves by mouse and keyboard: the code reads them beside the controller, but nobody has pressed them. NOT RUN.
- A copy of the old save on this build: NOT RUN (at 13:45, on the build before the hands, it ran at 109 frames per second on Medium without an error).
- Real saves: unchanged, 4 of 4. Guard check of the project rules: 7 of 7.
- What is marked NOT RUN was to come last, then the owner's own game started at 18:01 and everything of mine stopped.

### Not checked, and what is parked

- The finished game plays the ten hand moves by itself, on a pretend controller and on a pretend mouse and keyboard, with speed and a count of every move: written, compiled outside Unity, never run, not in the game. It lies in Builds/LookTools/hands/testplayer with a note how to put it in. First thing for the next run.
- Never looked at in the game: the evening light, the amber landmark and the pictures of the newest gun models (that Play was cut short).
- Stopped by this order: gun models and the list of lowest scores (wayhouse yard, thirty views round, Underheart upper level, Strip from the air, canal, wards, chest pool, floor of Titan Hollow, plain tower buttresses, one gun sight).
- Small flaws of the hands: from far behind and at rest the four families look alike, the Ember volley seen from the side looks like one bar of fire, mastery and core do not show in the cuff yet, the twelve named gauntlets are only slimmer versions of their old models, the whip and the hook of light swing on a fixed curve.
- The fight tester still presses the use button on a swaying enemy, which is the Giant Hand now. Read, not run.
- Nobody has listened to the new sounds. Tests cannot hear.
- Pictures (this PC only, Builds/Look/HANDS/proof): ten_moves_four_families.jpg, ten_moves_film.mp4, before_and_now.jpg.

## HANDOFF of the Fable sprints (25 December 2026)

### Ten things to try in ten minutes at the Proving Ring

Pause > NEXT > "Try the new fighting" leads there. The ring stands in the court where Free Roam starts, right in front of you.

| What | Keyboard and mouse | Controller |
|---|---|---|
| 1. Light chain, heavy, charged | left button: click, hold, hold longer | RB, RT, hold RT |
| 2. Swap hands in the middle of a chain | R | tap X |
| 3. Off hand special (sets off the mark: a Fusion) | X or the front mouse button | LB + RT |
| 4. Guard, and Parry when you raise it as the blow lands | hold right button | hold LB |
| 5. Catch a bolt: guard as it arrives, the next heavy is free and stronger | right button | LB |
| 6. Slip: dodge as a blow lands, time slows | Shift | B |
| 7. Clash: hold heavy into a captain's great blow, then press attack | left button | RT |
| 8. Far move | right + left button | LT + RB or LT + RT |
| 9. Pet: tag move, with a full bar hold for the Bond Form | C or U | Y |
| 10. Form wheel; trials and the endless breach stand on the ring's list | hold Y | hold LB + D-pad right |

### What each crew does and how to answer it

| Crew | Their crystal | What beats it |
|---|---|---|
| Ember Court, Quartz Kings | Ember | Void |
| Mirage Lotus, Brass Tower Union | Void | Storm |
| Static Saints, Roof Oni | Storm | Glass |
| Canal Choir, Glass Jury, wardens of the law | Glass | Ember |

Striker: chains and rushes, so Parry the blows and Slip the rush. Caster: bolts and a beam, so Catch them, and walk out of the burning ground. Warder: puts wards on friends, so break the ward with the crystal that beats it. Handler: the handler's beast hunts your pet first, so help the pet. The letter over an enemy names the best answer: G guard, P parry, C catch, S slip, X clash.

### Where to find things

- **Breaches:** two or three marks on the map (M) at any time, five tiers, up to 60 enemies, then a boss, then a chest with a loot gauntlet. The endless one stands on the ring's list.
- **Hidden places** (map position x, z): Cinderthroat Kiln (-1170, -38), The Hanging Choir (-150, -560, high over the canal), The Tidegrave (-770, -1330), Stormcage Spire (1141, 284), Rimehollow (-1041, 1072), The Veilwell (802, 1224). A turning crystal sign hangs in the sky over each.
- **Home:** the core at Hearthspire (1120, -737), the hall of Artifacts beside it (1145, -772).
- **Pages:** Pause > GAUNTLETS holds FORMS, CRYSTALS, SHELLS (loot gauntlets) and ARTIFACTS.

### What each sprint added

- **F1, battle feel:** twelve forms that all move differently, one language of light, shape and sound for each family, clear pictures for Catch, Slip, Clash and Parry, enemies that turn to crystal and burst, a first minute at the ring, a gauntlet duel in New Game before the first gunfight.
- **F2, hordes and loot gauntlets:** breaches, five horde bosses, 24 traits, twelve named gauntlets, a streak bonus, the endless breach.
- **F3, places and Artifacts:** six hidden places, 588 crystal things of 25 kinds that the gauntlets open, twelve Artifacts and their hall.
- **F4, fantasy look:** veins and crowns on the towers, a giant landmark in every region, a sky with drifting crystal and ribbons, flying life, glowing lines in the streets, new faces, clothes, gliders, bikes, machines, signs, icons and title picture.
- **After the reset, built without Fable:** carved mountains round the whole map with a far horizon, a crystal ward at its edge, a Gothic viaduct over the Strip in place of the monorail, the Crystal Manor as a ruined hall, crystals that look like cut glass, fountains, benches and real cacti, desert floor with ripples and cracks, grown crystal giants, Rimehollow in basalt columns, clear daylight without the brown shade, 24 stone parts closed, every gun held in the shape of its maker.

### Far move and off hand special of the newer forms

Claws: Pounce, Rending turn. Whip: Long lash, Lightning ring. Scythe: Crescent, Reaping pull. Bow: Arrow of ice, Glass rain. Maul: Falling forge, Fault line. Spear: Thrown spear, Storm spear planted. Hook: Chain pull, Throw down. Fans: Flying fans, Mirror pair (turns bolts back for 2.5 seconds).

### Art directors' scores (1 to 10), first look and last look

| What | First | Last |
|---|---|---|
| F1 fight, all rows | 4.9 | 6.3 |
| F2 hordes, all rows | 5.2 | 6.5 |
| F3 places, all rows | 5.1 | 5.9 |
| F4 world, all rows | 5.0 | 6.4 |
| Light of Ember, Storm, Void, Glass | 5, 7, 4, 4 | 6, 7, 6, 7 |
| Off hand specials, far moves | 3, 3 | 6.5, 5.5 |
| Catch, Slip, Clash, Parry, Guard | 5, 6, 3, 4, 3 | 6, 7, 6, 5, 6 |
| Horde crowd, tear from close, chest | 5, 6.5, 3 | 7.5, 7.5, 6 |
| Home court by day, by night | 6, 3.5 | 7.5, 7 |
| Busy street by day, wet by night | 3.5, 3.5 | 6.5, 6 |
| Strip by day, by night | 5, 3.5 | 6.5, 6.5 |
| Driving, faces close, held guns | 3.5, 3, 4 | 6, 5, 4.5 |
| Barrens, manor, Underheart | 3, 3.5, 2 | 5.5, 5, 5 |

The last look came before the work after the reset. My own view of what changed since: mountains 7.5 to 8, manor 7, snow land and Rimehollow 8 (its old paper pines 4, new firs in work), crystal giants 7.5 to 8, desert floor 8, guns 6 to 6.5.

### Numbers

- Tests: 4,355 of 4,363 passed. The 8 that fail are the same ones as in every run before.
- Story walk m00 to m11: 12 of 12 passed (11:46 today), with one failure on purpose at every checkpoint.
- Proving Ring: 12 of 12 trials won by the test player. Hidden places walked to the end: 6 of 6. Breaches won: tiers 1, 3, 4 and 5 in 90 to 206 seconds with 323 to 944 kills.
- Fight tester, 26 fights on Story: ordinary enemy 4.7 s and one exchange, elite 13.7 s, captain 61 s, crowd of ten 27 s, nobody fell, 13 of 25 single fights inside the time window (7 before). Answers used: guard 31, parry 10, catch 12, slip 4, clash 1.
- Windows build of 13:12: no errors.
- Speed of the built game, High, 1920x1080, Unity closed: ten minutes over 21 stops, 9.80 ms on average = 102 frames per second (95 of 100 frames under 13.4 ms). Slowest stop: a fight at home by day, 13.2 ms = 76. Fight of ten 10.9 to 12.9 ms (78 to 92), horde of 48 6.9 to 9.2 ms (109 to 144). Start to play 28 s, no errors. With the Unity editor open beside it the same build crawls (73 to 343 ms at the home court), because the editor holds 5.2 of the 8 GB of graphics memory: close Unity before playing the finished game.
- Old save on Medium: a copy of the old save loads and runs at 9.18 ms = 109 frames per second, no errors.
- Saves: the real ones are unchanged (4 of 4 the same as the backup), the test slot is empty again. Guard check 7 of 7.
- Weekly use: 98 percent (Fable 95) shortly before the reset at 08:00. At 13:46, after the reset: 8 percent (Fable 3).

### Before and after pictures (Builds/Look, on this PC only)

Before: R3/before (20 views), F4/round0. After: F5/round12_all.jpg (30 views), F5/giants_r3.jpg, F5/mounts_r3a.jpg, F5/manor_r1.jpg, F5/rime_r1.jpg, F5/ground_r1.jpg, F5/court_r1.jpg, F5/guns_g11.jpg, F5/haze/sheet_a1.jpg (old and new daylight side by side).

### Parked, and why

- "Walls match what you see": parked by the owner's order, nothing fixed. Notes in Builds/LookTools/walls_parked/NOTE.md.
- Sounds: all built, nobody has listened to them. Tests cannot hear.
- Three next-biggest buildings from Run 2: left standing, the question was not answered.
- The fans' special does no damage on purpose. The horde design was changed in small things: city breaches are 17 m wide, two full enemies press at once on Story, no choice of three at tier 5.
- GitHub's large file budget is full: the pictures live only on this PC, in the local branch look-revamp-art-local.

### Missions that read most like a crime game, each with a fantasy version

1. m09 Crownless Mile (rob a money wagon): intercept the Warden's tribute wagon full of bound heart shards and free them at Jax's workshop.
2. m07 Glass Saints (paid hits on three advocates): Warden Valez opens a six minute breach in the ward so you can shatter three Seal Keepers, crystal thralls that protect the Warden's hunters.
3. m01 A Car for Jax (steal a car for money): take back a skyride with a captive heart shard inside before the Glass Jury feeds it to the Warden.
4. m03 False Kings (tail and kill a crime boss): follow a usurper with a corrupted crown shard to his coronation rite, then break him and his guard.
5. m06 Night Market (a thief's errand): smugglers of memories trade a song crystal that holds Luma's voice. Chase the runner and win it back.
6. m05 June Pyre's treaty (gang talks): guard June while two crystal houses swear a truce, until the Ember envoy breaks the oath.
7. m02 Ghost Lanes (illegal street race): ride the Trial of Ghost Lanes and chase the lights under the road.
8. m08 The Signal War (blow up pirate transmitters): shatter three listening spires that steal Luma's voice for the Warden.

Fine as they are: m00, m04, m10, m11. Seven side quests need new words too: or_fair_price, loot_gs_under_seal, loot_gs_makers_marks, loot_gs_masterwork, ds_lucky_seat, ds_run_it_clean, c_fo_polite_machines.

### What waits for Opus

Gun models in Blender and firs for the snow land (both in work now), a closer look at faces and cars, the mission rewrites after the owner's yes, the wall check when the owner lifts the parking.

### What I would build next

1. m09, m07 and m01 as fantasy missions. 2. The three next-biggest buildings. 3. An hour with the owner to judge the sounds by ear. 4. Faces close up and the cars. 5. A second set of three hidden places.

## Hours worked

6.7 at 21:42 on 2026-12-22, reference pass after that until 02:15 (the PC slept from 23:07 to 23:52), about 10.5 in all.
Gear and gadgets on 2026-12-23 before the PC restart. Whole Game Run 2: 14:52 to 22:55, about 8 hours.
Run 3 and the Fable sprints: 2026-12-23 23:50 to 2026-12-25 08:00, about 20 hours (seven more were lost on the 24th: lid shut, battery, restart; five on the 25th: the app was interrupted). After the reset without Fable: from 08:05, closing checks done at 13:47, building goes on.
Hands first: 2026-12-25 14:10 to 18:12, about 4 hours. Weekly use at the end: 15 percent, Fable 9.
Run 5, fights that fight back: 2026-12-25 19:06 to 23:59, closing checks until 00:25, about 5.5 hours.
Run 6, pets that grow: 2026-12-25 23:59 to 05:45 on the 26th.
Run 7, riding and becoming one: 2026-12-26 13:05 to 18:05, about 5 hours.
Run 8, the Link and fights worth a giant: 2026-12-26 18:14 to 19:57 and 23:08 to 23:59, about 2.5 hours (the PC slept from 19:57 to 23:08, its lid was shut on battery).
Wrap up of Run 8: 2026-12-27 05:18 to 06:25. Weekly use at the end: 87 percent.

Run 9 (Heartfall): 2027-01-01 19:34 to 2027-01-02 01:27, about 6 hours. Weekly use: 5 percent of all models at the start, 14 at the end (Fable 7 and 20).
