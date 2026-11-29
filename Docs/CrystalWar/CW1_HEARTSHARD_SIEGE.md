# Crystal War sprint CW1: Heartshard Siege

**Evidence:** SOURCE IMPLEMENTED. Written, compiles in the offline checks with no new errors, and the offline tests
pass. Nothing has been run in Unity: not compiled by Unity, not played, not looked at. The step ledger, the baseline and
the commit of every step are in `Docs/CrystalWar/STATUS.md`; the canon and the plan for later sprints are in
`Docs/CrystalWar/DESIGN.md`.

## What Tyler will see

Three syndicate keeps stand on the outskirts, each a walled court with a glowing Heartshard under a ward dome. Walking
up to one starts a siege: break the ward pylons, stand in the shard ring for 75 seconds while waves come, then Claim the
keep (tribute, and one announced counterattack later) or Shatter it (a loot burst). The first siphon at a keep gives a
Strain echo to infuse at Hearthspire's core, and that Strain visibly changes the Resonance Burst.

## The three keeps

| Keep | Syndicate | Family | Its power | Strain | Pylons | Level | Garrison and captain | Wall turrets | Wave creature | Tribute a day |
|---|---|---|---|---|---|---|---|---|---|---|
| Cinderhall | Ember Court | Ember | Ember Chain | Chainflare | 3 | 1 | 3 Riflemen, 2 Rushers, 1 Heavy; Ash Marshal | 2 | neon jackal | 450 and 2 ember crystal |
| Staticfane | Static Saints | Storm | Static Lance | Overclock | 4 | 2 | 2 Riflemen, 2 Marksmen, 1 Engineer, 1 Rusher; Dead Air Deacon | 3 | shard golem | 500 and 2 regulator cogs |
| Anchorhold | Brass Tower Union | Void | Gravity Well | Event Horizon | 4 | 2 | 2 Riflemen, 2 Heavies, 1 Rusher, 1 Engineer; Tower Steward | 2 | hollow | 550 and 1 void thread |

The keep ids (`keep_ember_court`, `keep_static_saints`, `keep_brass_union`) and the Strain ids are save contracts and
are never renamed. The data lives in `Assets/NeonSyndicate/Resources/CrystalWar/keeps_catalog.json`, read strictly and
checked against the faction, creature and material databases when the game starts.

**Where they stand:** each keep takes the outskirts plot nearest its syndicate's Turf, chosen from fixed candidate
plots around its catalog anchors (Cinderhall to the south west, Staticfane to the west, Anchorhold to the east), the way
strongholds find theirs. Loose wild scatter (rocks, shrubs, dead trees) inside the plot is cleared through the wilds'
own landmark lease; nothing else in the city moves. A keep that finds no safe plot is skipped and says why (F2 > War,
Console). Keeps stand only in the current world (Gothic Civic H5, revision 10).

## Triangles and colliders per keep

| Part | Triangles |
|---|---|
| Walls, towers, gate, court and plinth | 3,550 |
| Citadel kit pieces (arches, lancets, crystals, banners) | 4,352 |
| The Heartshard (two layers of shards) | up to 536 |
| Ward dome | 616 |
| Shard ring | 96 |
| Each pylon | 40 |
| **Cinderhall (three pylons)** | **about 9,270** |
| **Staticfane and Anchorhold (four pylons)** | **about 9,310** |

Small extras (the turning core gem, its orbit ring, the weak points, the beams, the beacon) are counted exactly in the
`[CW1] ... placed at` Console line. **Colliders:** 14 boxes (five wall runs, six towers, the gate lintel, the court
floor, the plinth), one sphere for the ward dome while the ward stands, one box per pylon: **18 for Cinderhall, 19 for
Staticfane and Anchorhold**, all on the World layer. The ruins and the rebuilding scaffold have no colliders.

## Controls

No new binding. The siege uses the existing controls: walking and shooting; **Interact (E, pad Y)** at the Heartshard
(Claim or Shatter, collect tribute) and at Hearthspire's core (infuse an echo); in the Claim or Shatter panel the mouse,
or the pad's D-pad and A; **Esc or B** closes it ("decide later"). The WAR pause tab uses the existing pause menu
navigation. `Docs/CONTROLS.md` is unchanged because no input changed.

## How the files fit

| File (in `Scripts/Runtime/Gameplay/CrystalWar` unless named) | What it does |
|---|---|
| `SiegeBook.cs`, `WarTypes.cs`, `WarRandom.cs` | The deterministic state machine: every rule of the siege, the choice and the War Clock (pure, tested) |
| `OnslaughtRules.cs` | The wave pacing director (pure, tested) |
| `StrainRules.cs`, `WarClockRules.cs`, `WarOutcomeRules.cs` | Strain ids and numbers, clock numbers, Shatter payouts (pure, tested) |
| `KeepCatalog.cs`, `KeepPlacementRules.cs`, `KeepGeometry.cs` | The catalog reader, plot candidates, the keep's meshes (pure, tested) |
| `CrystalWarSave.cs` | The save block (`SaveData.CrystalWar`, owner decision A) |
| `CrystalWarSystem.cs` and its partials `.Loop`, `.Keeps`, `.Garrison`, `.Siege`, `.Waves`, `.Outcomes`, `.Strains`, `.Home`, `.Hud`, `.Page`, `.DebugPage`, `.Debug` | The live war: it forwards requests to the book and shows what the book says |
| `KeepPlacement.cs`, `KeepView.cs`, `KeepLook.cs`, `WardPylon.cs`, `CrystalWarSounds.cs` | Placing and drawing a keep, its pylons, its materials and its synthesized sounds |
| `KeepGarrison.cs` | The crew, the champion captain, the wall turrets and the wave bodies at the keep being fought |
| `HorizonSingularity.cs` | The Event Horizon Strain's singularity |
| `CrystalWarChoicePanel.cs` | The Claim or Shatter panel (pauses like a shop) |
| `CrystalWarProof.cs`, `Scripts/Editor/CrystalWarProofWindow.cs` | The proof route |
| `Gameplay/Strongholds/StrongholdSystem.CrystalWar.cs` | A read-only partial: Hearthspire's core point and whether it is free |
| `CrystalWarStatics.cs` | The reset hub for every static the war adds |

**Owner decisions used:** A (the `CrystalWar` field in `SaveSystem.cs` and its freeze list entry in
`SaveDataTests.cs`, recorded in `tools/preservation_lineage_04oh.py`, `tools/saved_schema_lineage_l2.py` and pinned in
`tools/check_living_cast_h8s.py`) and B (the boot step "Crystal war" in `GameRoot.cs` and one reset line in the
existing `CrystalEncounterStatics` hub in `CrystalEncounters.cs`). **Decision C: none of the six hooks was needed**:
every connection uses an existing event, registry or partial. Every edit is the literal text in
`tools/crystal_war_hooks.json`, checked by `tools/check_crystal_war_cw1.py` in CI.

## What to check in Unity

1. **Compile:** open the project in Unity 6000.3.16f1. The Console must show no red error. Run the EditMode tests
   (Window > General > Test Runner, or `tools\test.ps1`); the `CrystalWar*` tests must pass.
2. **Boot:** start Free Roam. The Console must list three lines `[CW1] <keep> (...) placed at x, z ...` and `[CW1]
   Keeps ready: 3 of 3 placed`. If a keep says "was not placed", send the line: it says why.
3. **Find a keep:** open the pause menu, WAR tab, pick Cinderhall, MARK ON THE GPS, and follow the route. Check the keep
   looks like a fortified court in warm ember stone with Ember Court banners, the glowing Heartshard turning under a
   faint dome, and three pylons with bright weak points. Walk around it: no floating pieces, no holes, you cannot walk
   through the walls, and the hum rises as you come close.
4. **Start the siege:** walk toward the gate. Inside about 48 m a banner "CINDERHALL ALERTED" should appear with an
   alarm, the HUD panel at the top shows the pylon pips, guards fire from the court, a champion (Ash Marshal, purple
   aura) stands before the dome, and turrets unfold on the front towers.
5. **Break the ward:** shoot the pylons (the glowing weak point takes much more damage). Each break shatters the
   crystal; the last one drops the dome with a loud crack and a banner "THE WARD IS DOWN".
6. **Siphon:** stand in the glowing ring around the Heartshard. The HUD says SIPHONING with a bar; step out and it says
   STEP INTO THE SHARD RING and the bar stops (it never goes back). Waves come in rhythm (WAVE 1, a short PEAK, then a
   LULL of about half a minute). Walk about 100 m away: the siege pauses with a note and the fighters vanish; come back
   and it resumes with the pylons still broken and only the guards you did not kill (no second captain).
7. **Choose:** when the bar fills, the Claim or Shatter panel opens and the game pauses. Check both columns read
   clearly, then Claim. The banners and beacon turn cyan, the map marker turns cyan, and a gun was added to your
   backpack (first siphon only). Repeat at Anchorhold and choose Shatter: guns, money and material burst out, the
   reputation notes show the loss and the rival's gain, and the keep turns to ruins.
8. **Strain:** go to Hearthspire (claimed) and use its core: "Infuse the Crystal War echo" should give "STRAIN INFUSED:
   CHAINFLARE". In the WAR tab, check a socket holds it. Mark an enemy with an Ember power and shoot it: the burst must
   throw orange flame arcs to two nearby enemies and "STRAIN: CHAINFLARE" flashes under the crosshair. With F2 > War,
   grant Overclock and Event Horizon and check each looks and sounds different (blue surge into you, energy bar jumps;
   a black and violet singularity that drags enemies in for three seconds, then throws them).
9. **Counterattack and saves:** at the claimed keep, F2 > War > Start counterattack: hold for two minutes against waves
   from outside the walls; "KEEP HELD" should follow. Step far out briefly: the HUD counts down COME BACK from ten
   seconds and the defense goes on if you return in time. Save, quit to the title, load: the keep is still yours, the Strain
   still socketed. An old save (from before this sprint) must load with every keep fresh.
10. **Proof route:** with Unity closed, double-click `VerifyCrystalWar.cmd`. Unity should open, enter Play Mode, visit
    each keep and leave pictures and `proof.json` in `UserCaptures/CrystalWarProof/<time>/`. Send the folder (or the
    pictures that look wrong) and the first red Console line, if any.

## Current limits, honestly

- **Nothing has run in Unity.** Placement, looks, collision, the fights, the HUD, the sounds, the Strains' effects, the
  save round trip in the real game, the proof route and frame rate are all unchecked. The managed compile uses older
  Unity references (Unity 6 APIs it lacks are the 48 inherited errors); it is not a Unity compile.
- **The Editor proof window** is outside the offline compile (no editor library here); it was compiled against
  stand-ins for the editor calls it uses, so a real mismatch can still show up in Unity.
- **Keep placement** depends on the real ground of the current world. If a plot near the anchors is not flat and clear
  the keep is skipped (never forced); the anchors may need moving in the catalog after the first Unity run.
- **The war waits during any mission or quest** run by the mission system (guild quests and contracts too), not only
  during story missions: no siege begins and a running one pauses, at no cost.
- **The garrison** fights as hostile crew in the syndicate's colours. Gunfire near civilians can still be reported by a
  witness as usual; keeps stand on the outskirts, so this should be rare.
- **The Event Horizon pull** uses the game's knockdowns (enemies are thrown down and dragged); how strong it feels, and
  whether every creature type reacts well, needs a look in play.
- **Waves and difficulty** use first numbers (a threat budget of 6 bodies a cycle at city tier 1 and keep level 1,
  pylons of 600 health times the keep level and city tier). Expect tuning after the first play.
- **Five keeps and five Strains** (Glass Jury, Quartz Kings, Roof Oni, Mirage Lotus, Canal Choir; Mirrorskin,
  Flarequartz, Twin Roc, Afterimage, Tidemend) are reserved ids only, for CW2. One counterattack per claim; the War
  Clock with syndicates fighting each other is CW6. Nothing in this arc is networked.
- **Nothing was cut** from the build order.
