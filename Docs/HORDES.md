# Breaches: hordes out of the tear

How the breaches work (sprint F2, 2026-12-24). The code compiles and its rules are covered by tests that run without Unity.
Nobody has played it yet: the list at the end says what to look at first. The gauntlets that breaches pay (loot gauntlets) are
Pause > GAUNTLETS, tab SHELLS. The marks and Fusions they are fought with are in `Docs/BATTLE.md`.

## 1. What the player meets

A pillar of crystal light far away, bent like a crack in the sky. The map shows a torn diamond in the colour of its family with one
to five pips for its tier. Under the pillar hangs a tear. He opens it with the use button, and swarmers pour out, twenty two a second and more in the higher tiers (nearly half of them break out of the ground around him),
until 40 to 60 of them are around him. Full crystal fighters step out among them. After the last wave the tear splits wide and a
horde boss climbs out. When it falls, the tear folds into a chest. A clock then says how long he has to open the next breach: the
streak.

## 2. Where they open

- Up to three marks stand at a time, each in another part of the map, 250 to 900 m from him when they open and at least 400 m apart.
  There are 14 parts (nine districts of the city, five lands around it). The part that waited longest is next.
- A place needs a free circle of 22 m (17 m in the streets of the city), at most 1.5 m difference in height, open sky, no road, no
  water, no house, no named place, 150 m to home, and 60 m to every door, keep, chest and standing mark of the map.
- `HordeSites` asks the plans of the city and the wilds first (free of the engine). `HordeSystem.Marks` then asks the real ground,
  one place each frame, and once more when he comes near, because far ground may not be there yet.
- A mark waits two days of the game. 90 seconds after a win a new one opens. Marks are saved (`HordeSave.Marks`).
- They begin after the prologue (in Free Roam at once) and are not shown inside the Veil.

## 3. The five tiers

| Tier | Waves | Swarmers in a wave | At once | Health of a swarmer | Bite | Full enemies from wave 2 on | Boss |
|---|---|---|---|---|---|---|---|
| 1 Trickle | 3 | 78 to 118 | 46 | 0.5 hits | 7 | 1 striker | Gleaner (Ember) |
| 2 Spill | 4 | 88 to 136 | 52 | 0.65 hits | 9 | 1 to 2, strikers and casters | Static Brood (Storm) |
| 3 Flood | 5 | 98 to 150 | 58 | 0.95 hits | 11 | 2, one of them an elite | Hollow Maw (Void) |
| 4 Torrent | 5 | 106 to 164 | 60 | 1.2 hits | 12.5 | 2 to 3, one of them an elite | Mirror Matron (Glass) |
| 5 Deluge | 6 | 114 to 180 | 60 | 1.5 hits | 14 | 3, one an elite, in the last two waves a captain | The Tear Itself (all four) |

- A hit is one light hit of a beginner's ember blade, times the health that enemies gain with his gear. A boss has the health of 420,
  440, 400, 335 and 320 swarmers of its tier (tier 1 to 5), so each boss fight lasts about as long.
- 70 percent of a wave are of the breach's own family, 30 percent of the family it beats, so the wheel of four matters.
- The tier comes from the part of the map (1 in the Core and Glass Heights, 2 in the other districts, 3 in the lands, 4 in Rimewood),
  one more beyond 1250 m, one more from city tier 4 on. When he could win none of the marks that stand, the new one is made easier.
- Never more than four full enemies stand at once. All four may press him (two on Story): `CrewRules.MostPressing`.

## 4. How a run goes

`HordeSystem.Stage` tells other systems where it is.

| Stage | What happens | Ends |
|---|---|---|
| Opening | The banner, the tear wakes, the ground gets quiet (`LocalQuiet`, 90 m), wardens stay away, people run | after 2.2 s |
| Wave | The tear pours. Full enemies step out once a quarter of the wave is there, one every four seconds | when 90 percent of the swarm and all full enemies fell, or after 75 s |
| Breath | The last ones break, crystals fly to him, 15 percent of his health comes back, the next family shows | after 4 s |
| BossComes | The tear pinches shut in silence | after 0.6 s |
| Boss | The boss of the tier, with twelve swarmers at first and packs of six after that | when it falls |
| Falling, Closing | Everything breaks, the tear folds | after 2.6 s and 1.7 s |

Every way out goes through one method, `Release`. It gives back the quiet ground and the wardens' own setting, sends the fighters and
the boss away, clears the swarm, and folds the tear. Each step stands alone, so a fault in one cannot stop the others.

- **Too far away** (70 m, or in a ride) for 20 s: it folds without pay, the streak ends, the mark stays and opens again after 60 s.
- **He falls:** it folds without pay and the streak ends. He wakes as always.
- **He is in the air on his pet, near the tear:** a wave sends three rows of six swarmers up to him (`HordeSwarm.Sky`, 18 at most). They fly at
  him, a bite or a breath breaks many of them. On the ground they are swarmers like all others.
- **A mission, a Shatter Night, a great beast, the Veil, a load, a new game, the title:** it folds at once.
- **The boss is down already:** then it counts as won, whatever comes.

Nothing of a running breach is saved. The mark is, so he may try again after a load.

## 5. What it pays

| When | What |
|---|---|
| A swarmer falls to him, his pet or a chain | 12 percent: one crystal of its family |
| A full enemy falls | crystals of his family by rank, as everywhere |
| A wave | 3 x tier crystals of the breach's family, 1 x tier of each other one (less when time ended it) |
| The boss | 10 x tier crystals of its family (tier 5: of all four), 6 percent a named gauntlet of its family, 25 percent another loot gauntlet |
| The chest | 60 percent a loot gauntlet, 40 percent a piece of gear |
| The first win of each tier | a named gauntlet for a form he knows (it waits until he knows one that has none) |

Rarity of the chest: tier 1 Uncommon to Rare, tier 2 and 3 Rare to Epic, tier 4 Epic to Legendary, tier 5 Epic to Legendary with 4
percent Mythic. The chest wears the colour of the best thing in it (a first win's named gauntlet makes it gold). When it opens, a beam
of 20 m stands over it and the best gauntlet turns in the light for five seconds. A chest that he leaves behind (160 m, five minutes, a mission, the next breach) opens by itself, and he gets what was in it.

Three gear traits come only from these chests, on three of ten gear pieces: more damage to swarmers, more crystals from breaches, and
longer chains in a swarm (one hop for every ten percent).

**The streak.** Each breach won within four minutes of the last one adds a step, up to five. Each step gives 15 percent more crystals
and 8 percent chance of a rarer chest. From the third on the chest holds two things, the fifth is Epic at least. Home, a shop, the
Forge, a fast travel, sleep and a defeat end it. The clock stands still while a mission or another greater thing goes on.

## 6. The endless breach

Proving Ring, button ENDLESS BREACH. It uses the forms, powers and pet that the panel shows, lent for the bout. Wave n has 36 + 8 x n
swarmers. The family turns with every wave, the tier rises every five waves, every third wave brings a full echo (an elite from wave 12
on), every tenth ends with a boss, the five of them in turn. It ends when the ring catches him, when he leaves the floor, or with
Backspace or a held View button. Nothing there can harm him or be lost. The best wave is kept (`HordeSave.EndlessBest`). Every fifth
wave that is a new best pays two crystals of each family.

## 7. Breach rooms, for the hidden places

```
bool begun = HordeSystem.BeginRoom(centre, radius, tier, family, waves, boss, won => { ... });
HordeSystem.RoomRunning; HordeSystem.AbortRoom();
```

The same run without a mark, a streak or a chest. The tear stands at the far side of the room, seen from him, when the way there is
free. `done` hears once whether he won. When `BeginRoom` gives false (a mission, a running breach, the wardens after him, a ride), `done` is
never called. He may go 14 m beyond the radius before it counts as leaving.

## 8. On the screen

- One panel of crystal at the top: wave, what comes, a bar, bodies left (swarmers and full enemies, those still in the tear too), the
  five stones of the streak. With the boss the bar shows its health; the big boss bar at the bottom shows it too.
- After a win a small panel: the stones, the clock, the way to the chest or to the next breach. The light on the map leads there.
- Lessons in Pause > MOVES: "Open a breach" and "Against a swarm", shown once each. Pause > NEXT has the line "A breach is open",
  Pause > EXPLORE lists the marks, Pause > STATS counts wins, best streak and best endless wave.
- The camera stands 1.2 m farther back and sees 8 degrees more for the whole breach (not the wider view with reduced effects).

## 9. Names

"Breach" means only this. The older encounter near the Veyra Lofts is called Resonance Patrol on the screen now; its ids, tokens and
saves are unchanged. The armour slot on the arms is called Bracers on the screen, because the crystal gauntlets are something else.
`GearSlot.Gauntlets` keeps its name and number in code and saves.

## 10. Speed

All swarmers are moved by one brain (`HordeSwarm`) and drawn in a few calls (`SwarmDraw`). Every four seconds of a crowded wave the
length of the frames is looked at. Over 20 ms there are fewer at once from then on (60, 52, 46, 40, 32), under 17.4 ms more again. The
size of a wave stays, only the number at once changes. Pillars are always drawn; a tear, its sound and its prompt are made only near.

## 11. Test calls

F2 > Hordes has a button for each. The Console lines begin with `[HORDE]`.

| Call | What it does |
|---|---|
| `HordeSystem.DebugOpen(tier, family)` | a breach 20 m in front of him, opens at once (family 0 Ember, 1 Storm, 2 Void, 3 Glass) |
| `DebugWave()`, `DebugWin()`, `DebugFold()` | break this wave or end the pause; win now with pay and chest; fold it (or take a debug boss away) |
| `DebugSwarm(n)`, `DebugCap(n)` | n more swarmers; the most at once (0: by the frame time) |
| `DebugBoss(tier)` | the boss alone with twelve swarmers |
| `DebugEndless()` | the endless breach in the Proving Ring |
| `DebugStreak(n)` | sets the streak, with a full clock |
| `DebugState()` | everything in one line |
| `DebugMarks()`, `DebugGo()`, `DebugNewMarks()` | the marks and why other places were refused; go to the nearest; look for new ones |

## 12. Where the code is

| What | Files |
|---|---|
| Rules (tiers, pay, regions, endless), free of the engine | `Gameplay/Horde/HordeRules`, `HordeSites`, `SwarmRules` |
| The run | `Gameplay/Horde/HordeSystem` and its parts `Run`, `Foes`, `Pay`, `Marks`, `Rooms`, `Hud`, `Page`, `Debug` |
| The swarm | `Gameplay/Horde/HordeSwarm.*`, `SwarmTypes`, `Creatures/Creature.Swarm`, `Core/Look/SwarmKit`, `SwarmDraw`, `SwarmFx` |
| The bosses | `Creatures/Horde/HordeBoss.*`, `HordeBossRules` |
| Tear, pillar, chest, map sign | `Core/Look/BreachLook.*` |
| Save | `Gameplay/Horde/HordeSave` in `CrystalWarSave.Horde` |
| The ring's side of the endless breach | `Gameplay/Ring/RingSystem.*`, `RingPanel` |
| Tests | `HordeRulesTests`, `SwarmRulesTests` |

## 13. To look at in the game first

1. `DebugOpen(1, 0)`, then `DebugOpen(4, 3)`: does the first wave feel like a flood, does it surround him, does it stay smooth?
2. After a win, a fold, a death, a load and the title: is anything left (swarmers, fighters, a tear, quiet streets, silent wardens)?
   `DebugState()` must say `quiet False`, and wardens off only when that was his own setting.
3. The marks: do they stand on good ground in the city and outside? `DebugMarks()` says why places were refused.
4. The endless breach: do 60 swarmers fit on the floor of the ring?
5. The panel at the top against the other pieces of the HUD, at a large HUD scale too.

## 14. Played on 2026-12-24 (Unity editor, difficulty Story, by the fight tester)

With the numbers of section 4 as they are now (bigger waves), open ground, day, a tester that answers seven signs in ten:

| Breach | End | Kills | Most alive | Damage taken | Frames with 50 and more alive |
|---|---|---|---|---|---|
| Tier 1, Ember | won after 90 s | 323 | 46 | 81 | 13.7 ms (40 to 49 alive) |
| Tier 3, Void | won after 124 s | 650 | 58 | 116 | 14.6 ms, 95 of 100 under 18.9 |
| Tier 4, Glass | won after 189 s with five tonics | 749 | 60 | 827 | 13.0 ms, 95 of 100 under 16.7 |
| Tier 4, Glass, no tonic drunk | lost in wave 5 after 80 s | 639 | 60 | 307 | 15.5 ms, 95 of 100 under 20.5 |
| Tier 5, Storm | won after 206 s, no tonic needed | 944 | 60 | 250 | 15.5 ms, 95 of 100 under 19.9 |
| Tier 5, Storm, a first try | lost in wave 6 after 147 s | 872 | 60 | 377 | 14.3 ms, 95 of 100 under 18.4 |

A tonic gives 65 percent of the health back on Story and he carries five, so tier 4 and 5 can be won with the plain gear of a new Free Roam, but not by everyone at the first try.

Before the waves grew (kept to compare):

| Breach | Won | Kills | Most alive | Damage taken | Boss stood |
|---|---|---|---|---|---|
| Tier 1, open ground | 48 s | 140 | 34 | 8 | |
| Tier 1, straight to the boss | 35 s | 35 | 12 | 6 | 29 s |
| Tier 2, open ground, day | 62 s | 215 | | 24 | |
| Tier 2, straight to the boss | yes | | | | 20.5 s |
| Tier 3, opened at its own mark on the map, day | 118 s | 351 | 50 | 183 | about 30 s |
| Tier 4, Glass, straight to the boss | 57 s | 69 | 12 | 61 | about 52 s |
| Tier 4, Glass, open desert, night | 161 s | 409 | 60 | 315 | |
| Tier 4, Glass, a second night | lost in wave 5 after 76 s | | | | |
| Endless, Proving Ring, night | 10 waves in 110 s | 537 | 38 | 34 | |

A horde boss stands 320 to 420 swarmers of its tier (`BossWorth`). One hit takes at most 4 percent of it, a mark that is set
off 2.5 percent more. A bot that never misses needs 20 to 30 seconds; a player who watches and answers will need longer.
Swarm brain and drawing together cost at most 0.32 ms a frame. With 50 and more on screen the editor needed 15.8 ms a frame
while other programs worked beside it. The built game is measured in the closing checks.

## Swarm bodies, round two (sizes, weight, the throw, the chain bolt)

- Sizes (`SwarmMesh`): Cinder Mite 0.85 m, Spark Hound 1.15 m, Grasp 1.0 m, Glass Eye a 0.9 m prism whose middle floats
  at 1.4 m (`EyeFloats` 0.95). Hit heights and radii follow these numbers. Bodies are baked as `SWM2` files with their
  own normals (rounded on dark shells and flanks, flat on crystal); a blue of exactly 1 on crystal marks the hottest
  light (belly, iris rim, palm light, eyes). Part 5 is the soft shade that stays on the ground under the Glass Eye.
- Weight: the shader drops the body at every footfall, leans it into its turn and forward with its speed (the brain
  writes the speed into `SwarmAgent.Push` while the swarmer lives), crouches deeper before the bite and reaches with
  the front limbs in the leap (`SwarmRules.LeapHeight` is higher).
- The throw: a killing blow throws the body whole at 6 to 9 m a second for 0.35 s (`SwarmFeelRules.Throw`, `Flying`,
  `ThrowLift`), then it breaks for 0.35 s (`Breaking`). `SwarmFx.Thrown` holds the burst of pieces until it lands.
- The chain: every jump is a covering sheath in the strong colour of the family with a dark edge, 0.22 m wide, and a
  bright core, standing 0.3 s, with a ring and splinters on the body it reaches (`SwarmFx.Bolt.cs`). `SwarmFx.Pack`
  lets a thin arc jump between two close Spark Hounds about once a second.
- `SwarmFx.DebugRow()` also shows eight mites killed by one sweep every 3.2 s and one chain through eight bodies.

## Ground and bodies, second round (25 December)

- Round every tear lies a floor of its family: Ember a cracked crust with glowing seams, Storm glassy sand with
  branching burn marks, Void dark slabs, Glass frozen puddles (`BreachFloor`, `BreachFloorRules`, shader
  `NeonBreachFloorURP`). It is a picture on the ground only: nothing to bump into.
- The Glass Eye has a pupil and lids that shut when it is hit, the Grasp runs on five fingers, thrown bodies keep their
  own colours, and up to eight pairs of Spark Hounds are joined by short bolts (`SwarmArcRules`).
- Scripts: `tools/look/blender/swarm_eye.py`, `swarm_grasp.py`, `swarm_common.py`.
