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
| Baby | 0.3 m high, on his shoulder or at his heel | Finds things, lights a trail, throws a small spark of its crystal in a fight. It cannot be hurt. |
| Junior | about 1 m, up to his hip | The full partner: own attacks, tag move, stepping in, striking together, the Bond Form. |
| Senior | back at 1.0 to 1.4 m, head at 1.5 to 2.2 m | Big enough to carry him (seat, holds and foot places are built, riding comes in Run 7). Stronger, wider moves. |
| Master | back at 1.6 to 2.2 m, head at 2.4 to 3.8 m | A great beast with a crown of grown crystal. Near it his blows of its crystal are stronger. Unleash. |

- **Growing:** by what the pet has done and by a rite. Junior at pet level 2. Senior at pet level 4 and heart level 3. Master at
  rank Awakened. The numbers live in one place: `Gameplay/Bonds/PetStageRules` (tests: `PetStageRulesTests`).
- **Pace, first guess:** Junior in the first hour of a new save, Senior after about five hours, Master after about twelve.
- **Folding:** a Senior or a Master is too big for doors and narrow lanes. It folds into a light the size of a lantern at his
  shoulder and unfolds where there is room, in a fight and when he calls it. It never blocks a door or the camera.
- **Saves:** fields are only added (`CompanionRecord.Stage`). A pet from an old save wakes as a Junior, or as a Senior if it was
  Awakened at level 5. No pet starts as a Master. A stage never goes back.
- **Free Roam:** Pause > BONDS sets any pet to any stage at once. The story keeps the real growth.
