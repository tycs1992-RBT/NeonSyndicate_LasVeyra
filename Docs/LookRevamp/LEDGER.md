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

## NEXT

1. First Unity compile (Crystal War never compiled there), EditMode tests, raw numbers.
2. BEFORE picture run.

## Problems

(none yet)

## Checks updated or retired

(none yet)

## Hours worked

0.1
