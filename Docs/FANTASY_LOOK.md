# The fantasy look (Run 3)

The game is about crystal gauntlets, crystal powers and a pet. This page says what still read as a modern crime city,
what replaced it, and which words to use from now on. Only what the player sees and hears changes: ids, save fields,
enum names and quest file names keep their old names.

## Ten things that said modern crime city

Worst first. The pictures are the 20 "before" pictures of normal play (Builds/Look/R3/before, on Tyler's PC only).

| No. | What it was | Pictures |
|---|---|---|
| 1 | The whole interface: flat black see-through boxes, thin flat bars, office letters. Health line, notes, pet card, compass card, event card, lead line | 01, 02, 03, 15, 18 |
| 2 | The map: a black rectangle with letter dots that flashed police red and blue in a chase | 05, 06, 08, 09, 10 |
| 3 | The law: a wanted level, "police", busts, helicopters, sirens and light bars, "put your gun away" | 08, 09, 13 |
| 4 | Money: a green dollar sign on the screen, in shops and in every reward | 13, 14, 15 |
| 5 | The road: asphalt with yellow dashes and white edge lines, bent lamp posts, red, amber and green signals | 04, 05, 06 |
| 6 | The phone: bars of signal, contacts, camera, messages, "bring my bike" | 15, 16 |
| 7 | The radio and the speed line: AM and FM stations, MPH, distances in feet | 05, 06 |
| 8 | The words of the pages: street races, rampages, payphones, taxi fares, suspects, stolen vehicles, gun shop, garage | 10, 12, 13 |
| 9 | The gun in the hand and the gun shop: "Loot guns", "Body armor", heat in percent (the main worker replaces the weapons themselves) | 07, 11, 14 |
| 10 | Chrome cars with tail lights, bins, dumpsters and a billboard | 04, 05, 06, 19 |

The streets, the people, the banners, the crystals and the near lanterns already read as fantasy (17, 18, 20).

## What replaced each (state of the look helper's patch)

None of this was seen in the game yet. The code compiles and the pure tests pass outside Unity; Tyler has to look at it.

| No. | What replaced it | Where | Still open |
|---|---|---|---|
| 1 | Dark glass panels with cut corners and a lit crystal edge, crystal bars, gems and sockets in family colours (CrystalUi, CrystalShapes). Health line, notes, pet card and chips, compass card, event line, lead line, boss bars, stealth, gadget, loot and war boxes | UI/CrystalUi.cs, UI/Hud.Crystal.cs and the HUD files of each system | F2 debug pages and the pause pages keep their plain boxes |
| 2 | A map in a crystal frame. The search ground breathes slowly between pale gold and blue, no red and blue flash. Warden dots are pale gold, the lantern construct is a blue L | UI/Minimap.cs | The big pause map keeps its legend letters |
| 3 | Crystal wardens. Five warden lanterns instead of stars, BOUND instead of busted, the Ward house, a low horn and a deep bell instead of sirens, lantern crystals in pale gold and blue on warden rides, a lantern construct with a light beam instead of the helicopter, a belt lantern on every warden | Vehicles/LookWardens.cs, Vehicles/Vehicle.cs, Vehicles/Helicopter.cs, Audio/AudioSynth.cs, AI/PoliceManager.cs, AI/WantedSystem.cs | Warden bodies still wear the old uniform shapes; ride names "Metro Response" stay |
| 4 | The city's coin, the vey: "5,000 vey". A gold coin with a violet stone is drawn beside every amount that stands alone. No dollar sign in code, quests or events. The pickup is a stack of brass coins | UI/LookWords.cs, UI/UIKit.cs, Core/Util.cs (MathUtil.Money), Gameplay/Pickups.cs | Inside a sentence the amount is words only, without the picture |
| 5 | Pale stone bands with a thin lit crystal seam instead of paint, a carved post with three crystals (ember, pale gold, storm) instead of signal lamps, stone posts with a hanging crystal lantern. Positions, light counts and collision are unchanged, no new lights | World/CityBuilder.cs, World/CityDressing.cs, Core/Mats.cs, Core/Look/LookMats.cs | The asphalt itself; scanned lamp models on the high look path were not changed |
| 6 | The speaking slate: a slab of dark stone with a pane of dark glass, three gold crystals instead of signal bars, glass rows lit gold when chosen, three rising chimes. Pages: Voices, Work, Bring my bike, Picture glass, My rides, Letters | UI/Phone.cs, UI/Phone.Pages.cs | The key is still P and the code still says Phone |
| 7 | Song crystals with names (Pulse Shard, Midnight Ember, Storm Break, Harbor Hum, Glass Chime, Old Mile Echo). The ride line says SPEED and FLARE. Leaps and heights are in metres | Audio/RadioSystem.cs, UI/Hud.cs, Gameplay/TravelPowers.Ui.cs | The speed number itself is unchanged |
| 8 | New words (table below) in code, quests, events and Docs/CONTROLS.md | many files | "Street race", "stolen" lines and the boot tips in Core/GameRoot.cs (see the note below) |
| 9 | Left to the main worker (gauntlets, forms, weapon panel) | | all of it |
| 10 | Brass instead of chrome, ember tail lights, clay urns, banded chests, notice stones, a stone and brass hydrant, a slate tablet with four crystals instead of the billboard | Core/Mats.cs, Core/Look/LookGear.cs, Core/Tex.cs, World/CityRuntime.cs | The car bodies themselves |

## Words to use

| Old | New |
|---|---|
| police, cops, officer | wardens, warden |
| wanted level, stars, heat | the warden hunt, warden lanterns |
| busted, arrested | BOUND, brought in |
| police station, LVPD | Ward house |
| police scanner | Warden Horn |
| helicopter | lantern construct |
| siren | warden call (horn and bell) |
| dollars, $ | vey (same word for one and many) |
| phone | speaking slate (short: slate) |
| contacts, jobs, camera, messages | Voices, Work, Picture glass, Letters |
| photo | picture |
| courier | runner |
| radio, station | song crystal |
| (radio), (phone) after a name | (far crystal), (slate) |
| taxi fare, fare | wayfarer ride, wayfarer |
| paramedic, hospital, ambulance | healer run, healers' house, healers' wagon |
| vigilante, suspects | ward watch, raiders |
| rampage | rout |
| payphone | calling stone |
| respray | colour glaze |
| gun shop | focus smith |
| garage (your own) | ride hall |
| Jax's garage | Jax's workshop |
| gang, gang member | crew, crew fighter |
| nitro | flare charge |
| MPH, feet | SPEED, metres |
| carjack | take |

Texts that code elsewhere compares or that sit in files this helper may not edit are changed only when they are
shown: UI/LookWords.cs holds that small table (LookWords.Shown), used by Hud.Notify, Hud.BigMessage, subtitles, service
blips and the slate rows. The boot tips are drawn by Core/GameRoot.cs directly; LookWords already holds their new
wording, GameRoot only has to pass each tip through LookWords.Shown.
