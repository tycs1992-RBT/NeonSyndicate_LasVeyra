# Hidden places, and the things a gauntlet opens

How the six hidden places and the 588 things of the open world work (sprint F3, 2026-12-24). The code compiles and its rules are
covered by tests that run without Unity on the real map. Nobody has played it yet: section 14 says what to look at first. The twelve
Artifacts that lie at the end are in `Docs/ARTIFACTS.md`, the breaches in `Docs/HORDES.md`, the fight itself in `Docs/BATTLE.md`.

(Breach rooms are fought in the places. The marks with a torn diamond on the map are the open breaches, something else.)

## 1. What the player meets

- A light far away that no map explains. From 600 m on the map shows a grey question mark, "A strange light". Pause > NEXT has one
  line about the first of them: "A light in the west".
- Around it turns a storm of shards. It takes his wings: no flight, no super leap. Gliding, climbing and wall runs stay.
- Then one way in, a riddle for the crystals, a room full of swarmers, a keeper, and an Artifact on a pedestal. No text explains any
  of it: the first object at the gate shows the crystal it wants.
- Everywhere else in the lands, the streets and the canal stand smaller things of the same kind: doors of glass, dead lifts, cracked
  walls, bridge seeds. **Any gauntlet hit and any crystal power of the right family opens them.** Four crystals, four keys.

## 2. The six places

| Place | Land | Crystal | Gate (x, height, z), way in | Nearest named place, keep, other place | Built by |
|---|---|---|---|---|---|
| Cinderthroat Kiln | Redspire | Ember | (-1170, 4.8, -38), 285 degrees | Sunken Temple of Vey 376 m, 518 m, 1117 m | `PlaceKiln` |
| The Hanging Choir | City, over the canal | Glass | (-150, 95, -560), 90 degrees | Mirrorwell Oasis 707 m, 564 m, 989 m | `PlaceChoir` |
| The Tidegrave | Dune Sea | Void | (-770, 0, -1330), 180 degrees | Caravan Rest 301 m, 261 m, 989 m | `PlaceTide` |
| Stormcage Spire | Glasslight | Storm | (1141, 4.7, 284), 90 degrees | Shardwatch Obelisks 174 m, 349 m, 999 m | `PlaceCage` |
| Rimehollow | Rimewood | Ember | (-1041, 0.6, 1072), 75 degrees | The Icebound Barge 181 m, 593 m, 1117 m | `PlaceRime` |
| The Veilwell | Saltbrush Steppe | all four | (802, 5.3, 1224), 75 degrees | Old Wind Relay 186 m, 586 m, 999 m | `PlaceWell` |

- `PlacePlanner` finds these spots while the world is built. It is free of the engine and seeded. Nothing that exists is moved: not the
  17 wild places, the territories, chests, forts, roads or the giant crystals. Only small open scatter makes room (177 of 16741 pieces).
- A spot needs the whole ground of the place (76 by 164 m for the Kiln with its ramps), 150 m to every named wild place and every keep
  point, 420 m to the next place, and land that is not too rough. If a wished spot is taken, the search goes round it up to 700 m.
- A place stands on its own plinth: 0.6 m over the highest ground under it.
- The Tidegrave lies under the sand. Its opening is cut while the city lays its ground, long before the wilds are planned, so it has one
  fixed spot. A lid of the same sand covers the opening whenever the place does not stand.

**Help.** Whoever makes no step for 45 seconds reads one line that says where the way goes or which crystal the next thing wants
(`PlaceHints`, then every 75 seconds, four at the most for each step). Every lit stone or open door starts the time again. Nothing is said
in a fight.

**Plain rooms.** Every place now has its own rooms. If a maker gives no gate (`PlaceParts.Doors[0]`), the place falls back to a floor,
a ramp, a wheel hall, two round rooms and a shrine out of plain boxes, with real objects, a real breach and a real keeper, so that
a trip can never end in nothing.

## 3. A visit, beat by beat

| Beat | What happens | It counts when | What opens |
|---|---|---|---|
| Found | The mark on the map | he is within 600 m | |
| Entered | The name, the storm, the lesson at the gate | he is in the storm | the gate, if it does not wait |
| Gate | The Kiln and Rimehollow open from inside, for whoever climbed round. The Tidegrave opens when its five slabs lie in the pit | he stands behind it, or all slabs are in | the gate, for good |
| Wheel | Every glass door and wheel lock that does not hold a chest. The Choir: six bells. The Tidegrave: four tide stones | all are open | the way to the breach room |
| Breach | `HordeSystem.BeginRoom`: 3 waves in the crystal of the place, one tier over the city's (5 at most). It begins when he is well inside | it is won | the way to the keeper |
| Halls | The Kiln, the Choir, the Tidegrave and the Rimehollow wear a dressing of arches, ribs, niches and painted light (`PlaceDress`, one kit part `place_NAME_halls`, at most six draw calls, no collision). The panes are glass in lead, ice with cracks or a slow haze (`LookLight.shader`, `_Pane`) | | |
| Keeper | He stands in a crystal seal. The lesson of the place, used once more in his hall, breaks it (`GuardianBrain.Unward`) | he falls | the shrine |
| Artifact | It rises in 2.6 seconds. E or Y takes it (`Artifacts.Grant`) | it is taken | the short cut |

- The doors before and behind a round room are shut **only while its fight runs**. They are worked out anew from the saved marks and
  the fight, so no fault can leave one shut.
- **Nobody dies here.** A blow that would kill him sets him beside the last lamp instead (gate, way out of the wheel, door of the keeper)
  with full health. The breach or the keeper begins again when he comes back in.
- **Pits.** A fall of 20 m below his last ledge puts him back on it for 10 health. It never kills. The Choir takes nothing, and the
  Tidegrave gives him back out of its own sand for nothing. Whoever glides is left alone.
- A fight ends kindly (the foes go, the doors open, the beat starts again) when he leaves the storm, falls, takes a task, begins a test
  run, a Shatter Night or a great beast begins, or a game is loaded.
- A done place loses its storm, keeps its light, and shows a gold mark with "(done)". Its nodes grow back.
- `LocalQuiet` keeps ordinary trouble 105 m away while he is near, except at the Choir, which hangs over the city.

## 4. The storm (`PlaceStorm`)

- A long dome of 75 m round the axis of the place, so nobody flies in from the back either.
- `PlaceStorm.NoFlight(point)` is asked by the flight and the super leap in `PlayerController.Travel`. The Glide has a gate of its own and
  stays open.
- Whoever comes in flying goes over into a glide for 4 seconds without holding the button, and is pressed down and outwards until his
  feet touch the ground. The screen says "The storm grounds you."
- The ring is 144 turning shards of two shapes, drawn from 720 m on without an object for each. When the place is done it dies down in
  5 seconds.

## 5. The things a gauntlet opens

Numbers for the default city. The order of the lands is Redspire, Dune Sea, Glasslight, Steppe, Rimewood, canal, city.

| Kind | Opens with | What it does | How many | In each land |
|---|---|---|---|---|
| Glass door | Ember | melts; the chest behind it is free | 22 | 3, 1, 2, 7, 1, 0, 8 |
| Cold brazier | Ember | burns for good, 2 crystals | 30 | 4, 4, 6, 7, 2, 0, 7 |
| Ice plug | Ember | the ice round a chest runs off | 18 | Rimewood 12, canal 6 |
| Thorn hedge | Ember | burns to stubs, the room behind it is free | 16 | Steppe 9, city 7 |
| Wax seal | Ember | drips away, 1 Shard Chunk | 14 | 1, 1, 3, 1, 1, 0, 7 |
| Dead lift | Storm | carries him up to a rock tower, 7 m a second, and comes when he waits at the other end | 16 | 3, 2, 3, 2, 2, 0, 4 |
| Dead gate | Storm | winds up, the room behind it is free | 14 | 1, 1, 2, 3, 1, 6, 0 |
| Dead beacon | Storm | lights up and marks every thing within 150 m on the pause map | 12 | 1, 1, 1, 1, 1, 0, 7 |
| Chained posts | Storm | all three within 6 seconds open the chest between them | 12 | 1, 1, 5, 0, 0, 0, 5 |
| Cracked wall | Void | bursts inward, the room behind it is free | 27 | 5, 5, 4, 3, 3, 0, 7 |
| Pull slab | Void | comes from 46 m away and carries him over the gap between two towers | 12 | 3, 1, 2, 2, 2, 0, 2 |
| Keystone | Void | the loose stone of an arch falls into a ramp, 6 m up | 12 | 4, 3, 2, 3, 0, 0, 0 |
| Hollow boulder | Void | shatters, a crystal node stands inside | 24 | 6, 5, 5, 5, 3, 0, 0 |
| Anchor ring | Void | pulls him up over the edge it hangs under, from 30 m | 20 | 6, 3, 4, 5, 0, 0, 2 |
| Bridge seed | Glass | grows a bridge of 12 m for a minute; the third time it stays. It never wilts under his feet | 18 | 4, 3, 4, 5, 1, 0, 1 |
| Prism | Glass | each hit turns it 45 degrees; its beam opens the lock it rests on for 2 seconds | 12 | 2 in each land and the city |
| Beam lock | the beam of its prism | an eye that opens under the beam and frees its chest | 12 | beside its prism |
| Mirror stair | Glass | steps grow 9 m up the wall of a tower | 14 | 3, 2, 2, 3, 2, 0, 2 |
| Light cage | Glass | the bars round a chest fold away | 14 | 2, 1, 1, 1, 1, 0, 8 (six only in the Veil) |
| Wheel lock | the crystal that beats the one it shows | a chest | 16 | 2, 2, 1, 4, 1, 1, 5 |
| Crystal node | any 3 hits, bullets too | 4 to 6 crystals of its family, 8 when the last hit is of the one that beats it. Grows back each day of the game | 84 (24 in boulders) | 21, 18, 12, 18, 7, 1, 7 |
| Stele | E or Y | one of 14 texts. All read: Artifact 8 | 14 | 2 in each land, 4 in the city |
| Urn, shard pile, cask | any hit | 1 to 3 crystals or 40 to 120 coins | 60 | 8, 7, 8, 14, 5, 5, 13 |
| Echo chest | E or Y, once its lock is open | a piece of gear (6 of 10) or 10 crystals; out of ice or light always 6 | 95 | 10, 7, 11, 14, 17, 7, 29 |

The wheel of four: Ember beats Glass, Glass beats Storm, Storm beats Void, Void beats Ember. The kind "dead pump" exists in code and
looks, but stands nowhere in the open world: it needs a pit cut into the ground.

**How a strike reaches a thing** (`WorldObjects.Strike`, `BattleHooks.Swung` and `Cast`):

- A swing takes the nearest thing of its family within its reach. A far move, a special of the off hand and an attack power (up to
  30 m) fly along a line and take the first one on it, when the shot arrives. Walls count.
- The wrong crystal gives a dull knock, and the right one shows over the thing for 1.5 seconds. Something that is held (a chest in
  ice) shows the crystal of its lock.
- Within 7 m a shut thing shows its crystal small and quiet, until he has opened three of that kind. The button stands beside it until
  he has opened two of that family.
- A power that finds no enemy still goes when a thing on its way wants it, and costs what it costs. So nobody is locked out before he
  owns a gauntlet form of every family.
- Bullets break urns and dig nodes, nothing else.

Nothing pays twice: an opened thing keeps its bit in the save. Pause > MOVES has one row for each family, "Hidden ways".

## 6. Where the things stand (`WorldObjectPlanner`)

- Pure and seeded: the same city always gives the same things. An id is a slot of its own ("number so and so of this kind"), with its
  own order of tries, so a slot that finds no ground takes nothing from the others.
- Never two of a kind within 80 m, never within 30 m of a quest point, a chest or a named spot (558 of them), never within 95 m of
  home and the Proving Ring, never on a road, in a territory, in a hidden place or within 22 m of a giant crystal.
- Whatever a glass door, a hedge, a grate or a cracked wall shuts is a stone room (79 of them, 4.6 m wide). Behind each glass door
  stands a chest, in the others an urn or, in every seventh, a node. Everything high up stands on rock towers of its own (78, in 36 groups
  and 12 arches). No house roof is used: the roofs of the city are vaults and spires where nothing stands well.
- What stands in the canal stands on its bed along the walls, so the car of story mission 4 passes.
- The open scatter of the wilds makes room (111 pieces). Nothing else moves.
- Chest 639 holds the Deepcoil Scale. It stands behind cracked wall 203 at (-81, 0, -31), 141 m from the stair to the Underheart, the
  nearest ground there is.

**Later planners must keep off.** `WorldObjects.Reserve(list)` adds the 686 circles they stand on. It has to be called by
`Avenues.Places`, `LookWildDetail.Reserve`, `LookRoadLife.Plan`, `OutlandSystem.Keep` and `LookLandmarks.Place`, and
`PlaceSystem.OpenGround(layout)` is the first line of `CityBuilder.BuildGround`.

## 7. Ids and saves

All of it lives in the battle block of the war's save (`BattleSave`). Fields are only ever added.

| Field | What it holds |
|---|---|
| `PlaceState[6]` | the marks of each place: Found 1, Entered 2, Wheel 4, Breach 8, Guardian 16, Artifact 32, ShortCut 64, Gate 128, Regrow 256 |
| `PlaceTaught` | how often he opened something of each family, two bits each |
| `ObjOpen[32]` | 1024 bits, one for each opened thing (`WorldObjectTable.Bit`) |
| `Steles`, `NodesCut` | a bit for each text he read; how many nodes he cut |
| `NodeDay` | the day of the game on which the nodes were cut last |

- Ids 1 to 639 belong to the open world. The first id of each kind is a row in `WorldObjectPlanner`, and **that row never changes**.
- Each place has 63 ids: 1001 to 1063, 2001 to 2063 and so on. Their bit is 640 + 64 x place + n. Any other id works but is shut again
  after a load.
- The Choir's bells and the Tidegrave's slabs and stones are kept by the marks Gate and Wheel, not one by one.

## 8. For whoever builds a place

`Build(site, root)` or `BuildSteps(site, root, parts)` (one step a frame) gives a `PlaceParts`, `Far(site)` the shape from far away.

- Doors: 0 gate, 1 out of the wheel, 2 keeper's hall, 3 shrine, 4 short cut. `SetDoor(door, open)` and `SetDone(done)` are called from here.
- Lamps: 0 at the gate, 1 behind the wheel, 2 before the keeper. Missing ones are left out.
- `Objects` are world objects with ids of the place. `Link` names the id that a thing holds shut or leads to.
- A lock that leads to an echo chest is a treat beside the way and does not count for the wheel. Whatever stands in the keeper's hall and
  answers to a family is the lesson that breaks his seal. Without one he wakes when he is approached.
- A place of its own (bells, stones) gets every strike near it through a `Strike(family, at, reach)`, see `PlaceSystem.StrikePlace`.

## 9. When what stands (speed)

- A place: marked from 600 m, a far shape to 1200 m, built from 260 m one step a frame, taken down beyond 340 m.
- Things: 48 bodies within 60 m (one a frame is dressed), far shapes to 220 m in at most 25 draws. They lie in cells of 64 m and are
  looked at twice a second. No thing has an Update of its own.
- Wanted: under 0.25 ms a frame together. `DebugCost()` shows the real number. Planning costs 130 to 300 ms once at the start (offline).

## 10. Test calls

F2 > Places has a button for each but the last, and writes the state under them. The Console lines begin with `[PLACE]`. Every call
answers in words.

| Call | What it does |
|---|---|
| `PlaceSystem.DebugGo(PlaceId.Kiln)` | stands him 60 m before the gate |
| `PlaceSystem.DebugBeat(PlaceId.Kiln, n)` | builds the place anew at a beat: 0 gate, 1 way in, 2 wheel, 3 breach, 4 keeper, 5 shrine, 6 done |
| `PlaceSystem.DebugState()` | marks, doors, wheel, fight, keeper and cost |
| `PlaceSystem.DebugPlan()` | the six spots, why a wished one was refused, how far everything is |
| `WorldObjects.DebugRow()` | one of each kind in three rows before him (not saved) |
| `WorldObjects.DebugOpenNear(40f)` | opens everything within 40 m |
| `WorldObjects.DebugShutAll()` | shuts everything again |
| `WorldObjects.DebugCount()` | how many of each kind stand in each land, and how many are open |
| `WorldObjects.DebugCost()` | milliseconds a frame, bodies, far shapes and draws |
| `WorldObjects.DebugGo(ObjKind.DeadLift, n)` | stands him before the n-th thing of a kind, a slab from the tower across its gap |

## 11. Where the code is

All in `Gameplay/Places`.

| What | Files |
|---|---|
| Rules of a visit, free of the engine | `PlaceRules` |
| The six spots, frames, the opening in the sand | `PlacePlanner` |
| The living places | `PlaceSystem` and its parts `Beats` (fights, Artifact), `Care` (falls, lamps, camera), `Shell` (plain rooms), `Ground`, `Debug` |
| The storm | `PlaceStorm` |
| Kinds, pay, reach, saved bits | `WorldObjectTable` |
| Where the things stand | `WorldObjectPlanner` and its parts `Lands`, `Ground`, `Sets`, `Towers` |
| The living things | `WorldObject`, `WorldObjects` and its parts `Plan`, `Strike`, `Live`, `View`, `Read`, `Debug` |
| Stone rooms, towers and arches | `WorldObjectRock` |
| The fourteen texts | `SteleText` |
| Looks and sounds (other makers) | `WorldObjectLook`, `Audio/ObjectSounds`, `Audio/PlaceSounds` |

## 12. What others can ask

- `WorldObjects.Opened` and `WorldObjects.Struck`: a thing was opened, or struck by the right crystal.
- `WorldObjects.Instance.IsOpen(id)`, `SetOpen(id, open)`, `Add(spot)`.
- `WorldObjects.Instance.EachHidden(at, radius, show)`: shut chests, nodes in boulders and Veil things near a point (for the Veil Compass).
- `PlaceSystem.SiteOf(id)`, `PlaceSystem.State(id)`, `PlaceStorm.NoFlight(point)`.
- `BattleHooks.Swung` and `BattleHooks.Cast`: every gauntlet move and every power, also when nobody was hit.

## 13. Tests

`PlaceTests` (spots, frames, marks, doors, lamps, falls, storm) and `WorldObjectTests` (ids and bits, ground, towers, rooms, pay, texts,
and that the outer lands, road stops, avenues and giant crystals still find their ground). The save fields are frozen in `CrystalWarSaveTests`.

## 14. What only Unity can show

1. **The first look:** F2 > Places, Cinderthroat Kiln, "Go there". Does the light pull him, does the storm look dangerous and not cheap?
2. **Coming in by air:** fly at a storm. Is it clear why he comes down, and is the landing soft?
3. **The Kiln from gate to Artifact**, then the Choir and the Tidegrave. Watch the doors, the lamps after a defeat, and the falls.
4. **The row:** "Row of objects". Hit each with the right and with a wrong crystal. Are sign and knock clear without a text?
5. **Things on the land:** `DebugGo(kind, n)` for lifts, slabs, stairs, rings and bridges. Do they stand on the ground, not in it or over it?
6. **The Tidegrave from outside:** before he comes near, the desert must be whole. No hole, no seam at the lid.
7. **Frame time:** "Cost" in the middle of the city and inside the Kiln.
8. **A save in the middle of a visit,** loaded again: doors, marks and opened things as before.

## Second look at two places (25 December)

- **Rimehollow**: a skirt of snow round its foot, icicles and torn banners at the gate, a red window above, ribs of ice
  with frozen figures inside, a frozen waterfall beside the breach hall and burning hearths.
- **The Veilwell**: a great eye over the gate with a needle of light, a well mouth in the yard, carved reliefs and a ring
  of water.
- **All six places**: the Artifact at the end stands three times as large in its own beam, and the keeper's hall has a
  floor disc with two windows. Rules `PlaceMore.Rules.cs`, parts `place_rime_more` and `place_well_more`, script
  `tools/look/blender/place_two.py`, test `PlaceMoreRulesTests`.
