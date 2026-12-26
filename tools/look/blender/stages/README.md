# The bodies of the five pets in four stages (Look Revamp, Run 6)

Each pet has five sculpted bodies: baby, junior, senior, master and the ancient sire of its Unleash. They are made in Blender by
one script per animal and stored as `Assets/NeonSyndicate/Resources/Look/Beasts/pet_<archetype>_s0..s3.bytes` and `_sire.bytes`.

| Folder | Archetype | Sire |
|---|---|---|
| glint | quartz_guide | Aurel, the First Prism |
| hob | ash_warden | Torrak, the Old Kiln |
| skein | storm_skimmer | Maelis, the First Gale |
| jackal | neon_jackal | Vantor, the Long Howl |
| wyvern | violet_wyvern | Ysmere, the Violet Dusk |

How to make a body again:

1. `raw.sh` builds `PetRaw.exe` from `PetRaw.cs` and writes the plain body and the skeleton of every stage (from the game's own
   code, `PetStageLooks`) as `raw_<archetype>_<stage>.bin`. It reads the last offline compile of the runtime.
2. `blender -b --factory-startup -t 4 -P <folder>/pet_<folder>.py -- <raw folder> <out folder> <picture folder> [0 1 2 3 sire pics]`
   sculpts the body over that skeleton, takes the bone weights from the plain body and writes the `.bytes` file.

The numbers of the skeletons in `Creatures/PetStageLooks.cs` are frozen: the bodies are built on them. Triangle budgets: baby 8,000,
junior 14,000, senior 24,000, master 32,000, sire 20,000.

`anchors.json` in each folder holds the riding points of the senior (2) and the master (3) for Run 7: `seat`, `hold_l`, `hold_r`,
`foot_l`, `foot_r`, each as bone name and a position in metres in the rest pose (x to the side, y up, z forward).
