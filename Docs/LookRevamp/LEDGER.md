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

## NEXT

1. People: the player first, then enemies, civilians, story people; then creatures, weapons, vehicles, effects.
2. Far mountains, sky colour, night, rain, snow, Veil and rooms; then tests, old save copy, build and autopilot.

## Problems

- **GitHub refuses new large files (15:36): the repository is over its Git LFS budget.** Only the owner can raise it (GitHub,
  Settings, Billing). So code, shaders, scripts and notes are pushed as always, and the new art stays in the work folder
  and goes into one commit at the end that can be pushed once the budget is raised. The code falls back to the old look
  when an art file is missing. The surfaces can also be made again with `tools/look/fetch_surfaces.py`.

- `com.unity.pipeline` 1.2.0 (drives the open editor) and URP are copied from the lab's package cache when Unity cannot rename
  its own download folder.

## Checks updated or retired

(none yet)

## Hours worked

2.2
