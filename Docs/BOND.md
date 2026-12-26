# The bond: six runs about the pet

This page is the plan for six runs (Run 6 to Run 11, owner order of 2026-12-25) and the guide to what is built. Read it before
any work on the pets. Hands first stays the rule in every run: power leaves his hands. Everything here builds on the bond system
that exists (`Gameplay/Bonds`, `Creatures/Companion*`): levels, hearts, ranks, tag moves, stepping in and the Bond Form stay.
There is never a second pet system.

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
| 7 | Riding the pet from Senior on, flying on it, fighting from its back, three aeries in the sky. |
| 8 | The Link: a held line of crystal light between his hand and the pet's heart on the ground. Synkrasis in three depths: Junior is today's Bond Form, Senior adds arms, back and a crest, Master the whole body. |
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
| Senior | back at 1.0 to 1.4 m, 2.1 to 2.6 m at the highest point | Big enough to carry him (seat, holds and foot places are built, riding comes in Run 7). Stronger, wider moves. |
| Master | back at 1.6 to 2.2 m, 3.8 to 5.1 m at the tip of its crown or wing | A great beast with a crown of grown crystal. Near it his blows of its crystal are stronger. Unleash. |

- **Growing:** by what the pet has done and by a rite. Junior at pet level 2. Senior at pet level 4 and heart level 3. Master at
  rank Awakened. The numbers live in one place: `Gameplay/Bonds/PetStageRules` (tests: `PetStageRulesTests`).
- **Pace, first guess:** Junior in the first hour of a new save, Senior after about five hours, Master after about twelve.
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
