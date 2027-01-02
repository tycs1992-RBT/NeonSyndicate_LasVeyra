# The bond: six runs about the pet

This page is the plan for six runs (Run 6 to Run 11, owner order of 2026-12-25) and the guide to what is built. Read it before
any work on the pets. Hands first stays the rule in every run: power leaves his hands. Everything here builds on the bond system
that exists (`Gameplay/Bonds`, `Creatures/Companion*`): levels, hearts, ranks, tag moves, stepping in and the Bond Form stay.
There is never a second pet system.

**Since 1 January 2027 the runs after Run 8 follow a new plan, `Docs/TOGETHER.md`**: a game for up to four players who fight great battles
together. Run 9 is Heartfall, the battle of twenty minutes (`Docs/HEARTFALL.md`). The orbs, the other Engines and the Rite of the Crown in the
table below move to Runs 15 and 17 of that plan. What this page says about the pet itself stays true.

## 1. The story under it

- The **Veyari** lived here long before Las Veyra. The city and the Veyr family carry their name.
- They grew crystal, built singing machines called **Engines**, and each of them was bonded to a heart-born beast.
- A bonded pair could blend into one being. Their word for it was **Synkrasis**, an old Greek word for a blending of two things
  that can part again.
- They built the **Crystal Manor** as a lock when their war over the Heart tore the wall to the Veil thin.
- The pets are heart-born beasts, the gauntlets are Veyari work, and today's war over crystal repeats the old one.

## 2. The six runs

| Run | What it brings |
|---|---|
| 6 | The pet is seen in every fight. Four stages (Baby, Junior, Senior, Master), the rite at four Veyari stones, Unleash. |
| 7 | Riding the pet from Senior on, flying on it, fighting from its back. Synkrasis, becoming ONE with a Master (moved here from Run 8 by the owner's order of 26 December 2026, and reached before the middle of the story). Three aeries in the sky. |
| 8 | The Link: a held line of crystal light between his hand and the pet's heart on the ground. Fights in the air, guardians at the three aeries. One great attack for each of the five beings. The rival Ilven Sarrow and his beast Vesk. |
| 9 | Twelve Aspect Orbs won in quests at vaults of the Veyari, sockets in the pet's crest by stage, Concords (an Artifact and an orb that answer each other), steles and visions that tell the history, crews that race for the orbs. |
| 10 | Eight Engines restored, each changing its district in sight, and the five missions that still read like a crime game told as fantasy. |
| 11 | The Rite of the Crown for each pet, pace and balance from a new save, lessons, sounds, closing proof. |

## 3. The four stages

It is the same animal growing up, never one model made bigger: every stage has its own proportions (`Creatures/PetStageLooks`)
and its own body made in Blender (`Resources/Look/Beasts/pet_<archetype>_s<stage>.bytes`).

| Stage | Size | What it does |
|---|---|---|
| Baby | 0.3 to 0.4 m high, on his left shoulder or before his feet | Finds things, lights a trail, throws a small spark of its crystal in a fight. It cannot be hurt. |
| Junior | 1.1 to 1.3 m at the top of its head, back at his hip | The full partner: own attacks, tag move, stepping in, striking together, the Bond Form. |
| Senior | back at 1.0 to 1.4 m, 2.1 to 2.6 m at the highest point | **Carries him:** at a gallop, in the air (Glint, Skein, the wyvern) or in long leaps (Hob, the jackal). Stronger, wider moves. In the Bond Form his arms, shoulders and head already turn into the pet's. |
| Master | back at 1.6 to 2.2 m, 3.8 to 5.1 m at the tip of its crown or wing | A great beast with a crown of grown crystal. Near it his blows of its crystal are stronger. **The two become one** whenever he likes: his whole body changes. Unleash. |

- **Growing:** by what the pet has done and by a rite. Junior at pet level 2. Senior at pet level 4 and heart level 3. Master at
  rank Awakened, or at trust 800 and pet level 5. In the story each stage is ready at the latest after 1, 3 and 5 of the twelve
  missions, so that becoming one comes before the middle. The numbers live in one place: `Gameplay/Bonds/PetStageRules` (tests:
  `PetStageRulesTests`).
- **Folding:** a Senior or a Master is too big for doors and narrow lanes. It folds into a light the size of a lantern at his
  shoulder and unfolds where there is room, in a fight and when he calls it. It never blocks a door or the camera.
- **Saves:** fields are only added (`CompanionRecord.Stage`). A pet from an old save wakes as a Junior, or as a Senior if it was
  Awakened at level 5. No pet starts as a Master. A stage never goes back.
- **Free Roam:** Pause > BONDS lists all five pets, calls one that is not his yet with one click (`BondSystem.CallPet`) and sets any
  of them to any stage at once. The story keeps the real growth.

### As built in Run 6 (read this before Run 7)

- **Who starts where:** the story starts with a Baby Glint. Hob and Skein join as Babies. A tamed Neon Jackal or Violet Wyvern comes
  grown and joins as a Junior. Free Roam starts every pet as a Junior, so that it is seen at once.
- **Master in the story:** the rank Awakened, or 800 trust and pet level 5: then the rite itself awakens the pet.
- **The four stones** (`WorldObjectPlanner.Stones`, any pet may use any stone): Ember in the Steppe, the nearest one, 829 m from Veyra
  Lofts; Storm in the Dune Sea beside a road; Void in Redspire below the fire tower; Glass in the Glasslight beside a crossroad.
  Pause > BONDS > GROWING marks the nearest one, and in Free Roam TAKE ME THERE brings him to it.
- **The rite:** `BondSystem.Rite`, clock and camera in the pure `RiteRules`, light in `PetRiteFx`, the stone in `RiteStoneLook`.
- **Bodies:** 25 files (four stages and the sire for each pet), made by `tools/look/blender/stages`. The skeleton numbers in
  `Creatures/PetStageLooks` are frozen, because the bodies are built on them. The dark babies wear a lighter young coat (`PetCoat`).
- **For riding:** `tools/look/blender/stages/<pet>/anchors.json` holds the seat, two holds and two foot places of the Senior and the
  Master, each as bone name and position in the rest pose (x to the side, y up, z forward, in metres).
- **Folding:** `BondSystem.Fold`. `Fits` asks whether a body of that stage has room, `HeadRoom` whether its crown fits under the roof, `PetFx.Lantern` is the light at his shoulder.
  Whatever takes the body away (home, a fusion, the Bond Form, another pet) goes through `Unfolded`, so that no light stays behind.
- **Place in a fight:** `PetFightPlace` keeps it where the camera sees it, `PetFx.Foot` is the ring of light under it.
- **Unleash:** `BondSystem.Unleash`, numbers in the pure `PetUnleashRules`, the body in `PetSire`, light in `PetUnleashFx`. Ten seconds,
  then 45 seconds of rest (10 in Free Roam). A boss loses at most 12 percent of its whole health to one Unleash. Not in rooms and not
  in the Underheart, because it needs open sky.
- **Not measured:** the pace of growing on a new save. The steps above are the first guess of the order.

### As built in Run 7 (read this before Run 8)

- **Riding** (`PetRideRules` numbers, `PlayerController.Mount`, `PlayerCamera.Mount`, `CompanionController.Ride`, `BondSystem.Ride`): from
  Senior on, E | Y beside the pet. The seat, holds and foot places come from `anchors.json` of each body. Glint, Skein and the wyvern
  fly, Hob and the jackal leap. From the saddle: bite, breath, a dive onto the ground, the ram of a gallop, the tag move, and his own
  palms with aim held. Bite, breath and landings strike things too (`Abilities.HurtThings`: wards, turrets, targets, hostile cars, a
  brazier of its family), and a gallop scatters what stands in the street, except barrels that would burst.
  Nothing throws him out of the saddle, the pet's body takes a part of every hit. A car, a bike or a mission takes
  him down first, and out of the one body too (`PlayerController.EnterVehicleImmediate`). On a controller Y in a fight belongs to
  becoming one as soon as a Master is ready, so the pet offers its back only outside a fight (`RideOffered`). The door for tests is
  `BondSystem.RideNow`.
- **Becoming one** (`OneRules` numbers and words, `OneBodyRig` the pure skeleton of 62 bones, `LookOneBody` the body on him,
  `BondSystem.One`, `PlayerController.One`): five bodies made in Blender (`tools/look/blender/stages/one`,
  `Resources/Look/Beasts/one_<archetype>.bytes`) on his own skeleton plus jaw, wings and tail: PRISM LORD, KILN COLOSSUS, TEMPEST
  HERALD, STORMFANG, DUSK REAVER. His skeleton numbers are frozen now too, because the bodies are built on them. A Master does it
  whenever he likes; outside a fight it lasts, in a fight a full Bond bar lasts 24 seconds. A blow that would kill him parts them
  instead. A Senior gives him arms, shoulders and head of the same body in the Bond Form. The door for tests is `BondSystem.OneNow`.
- **The three aeries** (`AerieRules`, `BondSystem.Aeries`, shapes in `tools/look/blender/kit_aerie.py`): Windrest (Storm, two crystal
  wings), Cinderperch (Ember, five claws) and Crown of Dusk (Void). They hang 132 m high, so that the search for the ground 120 m over
  a point on the land passes under them. In each nest E | Y gives one gift to all his pets, saved as a bit in `BondSave.Aeries`: LONG
  WING (carried a sixth faster), DEEP BREATH (a third harder from the saddle and as one), ONE HEART (one half longer as one in a fight).
  The crystals of the Crown wear the glowing crust of the ember stone in violet (`DuskSkin`), or it would be a black shape against the
  night.
- **Measured** (five crew fighters, pet level 1, health they lose a second): his fists 33 to 55, bite and breath of a ridden Senior 58,
  of a ridden Master 100 to 200 (200 with the gift of Cinderperch), as one with a Master 140, with the strikes of the pet 210 to 240.

### As built in Run 8 (read this before Run 9)

- **He is always seen on its back** (`PetRideRules.CameraBack/Over/Side/Tilt`, `PlayerController.Mount.MountSeat`): the seat is higher and
  the camera looks over his shoulder, so no crown and no wing stands before him for long. The one being is 1.78 to 2 times his size
  (`OneRules.Size`), the change takes half a second (`Growing`), and the camera of a fight stands nearer (`FightBack`).
- **The Link** (`BondLineRules`, `MirrorRules`, pure; `BondSystem.Line`, `.Trade`, `.Mirror`; light `BondLineFx`, `BondMirrorFx`): from Junior
  on, only in a fight (somebody who means him within 25 m) and on the ground. A quarter of the Bond bar opens it, a full bar lasts
  20 seconds. The line hits by the way it swept between two frames, at most twelve at once and each of them again after 0.8 s; a
  point of the pet's mark comes with it. It warns from 13 m, breaks at 16 m or after 1.5 s behind a wall, and rests 3 s. Line hits
  give no Bond bar, a kill gives 0.02. While it holds the pet repeats each of his hand moves in its own crystal, a guard of one of
  them guards both, and one press trades their places (0.4 s nothing hits them). `CrewStandRules` does not weaken the line.
- **The sky fights back** (`SkyFightRules` pure, `Creatures/Sky/SkyHunter*`, `Creature.Sky`): the wild wyverns and griffins hunt a flying pair,
  one after the other on Story, with a sign before each bite, breath and dive. Rolling, the lock on a flyer, bite, breath, dive and palms
  are in `PlayerCombat.Sky` and `PlayerController.Sky`. A flyer has a balance of its own and hangs open when it is gone. Missions, the Veil,
  quiet places, the hidden places and the sky over a guarded nest keep them away. A breach can send three rows of six flying
  swarmers at a pair in the air (`HordeSwarm.Sky`).
- **The storms** round the hidden places let a Senior through whose heart is of their crystal, and every Master (`SkyFightRules.StormOpens`).
  The storm shows it beforehand: it parts into an arch or shuts into a wall.
- **The guardians of the aeries** (`SkyHunters.Guards`): Oriss the Gale Keeper at Windrest, Karth the Cinder Talon at Cinderperch, Nyvael the Dusk
  Mother at the Crown of Dusk. 3000 health for a Senior, 5200 for a Master, a fifth less on Story. Whoever breaks the fight off finds
  it as he left it for 90 seconds. A won nest is a bit in `BondSave.Guardians`; a gift he already had counts as won.
- **One great attack for each being** (`GreatRules` pure, `BondSystem.Great`, `PlayerCamera.Great`, light `GreatFx`): THOUSAND FACETS, KILN FALL,
  EYE OF THE GALE, THE LONG HUNT, NIGHTFALL. It needs a fifth of the bar, spends all of it and is worth more with a fuller one. A boss
  loses at most a tenth of its whole health. The ancient sire is the living body of `PetSire`, on the far side of the camera.
- **The rival** (`RivalRules` pure, `Gameplay/Ring/RivalDuel*`, `RingSystem.Rival`, `RingPanel.Rival`, body `LookRivalBody`): see `Docs/BATTLE.md`
  section 18. His wins and the keeper's three calls are bits in `BattleSave.Ring`.
