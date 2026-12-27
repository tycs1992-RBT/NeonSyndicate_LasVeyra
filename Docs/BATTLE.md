# The crystal battle

How a fight works since Whole Game Run 3 (2026-12-24). The buttons are in `Docs/CONTROLS.md`, the lessons in Pause > MOVES.
Everything here is on by default in New Game and in Free Roam.

**Hands first (25 December 2026).** The star is what leaves his hands. Fists and palms do most of the work, and a form adds its flash.
On screen a form is called a *style*, the main hand is the *first pair*, the off hand the *second pair* and the swap is the *clap*. The
code, the saves and the rest of this page keep the older names.

## 1. Two pairs of gauntlets, ten hand moves

- At rest Malik wears two crystal gauntlets and nothing sticks out of them. Both hands show the shell of the first pair with its
  rarity; the second pair is a small glowing band on both wrists. The clap changes the pairs. They replace bare fists; the weapon id
  `Fists` is the gauntlets now.
- **One idea carries every picture:** each power has the shape of the hand that made it. Hands of crystal light (fist, open palm,
  spread fingers, claw, two hands together) leave his real hand, 0.4 to 3.5 m high, and break after 0.15 to 0.6 seconds.
- **The ten moves** (`HandMove`, numbers in `HandMoveRules`, words in `HandMoveWords`) are the same for all twelve styles, and each of the
  four families looks and works differently:

| Move | Ember | Storm | Void | Glass |
|---|---|---|---|---|
| Crystal Fists | Sets them on fire | Jumps to the next enemy | A fist pushes them back | Splinters hit those behind |
| Palm Blast | A burst that keeps burning | Jumps on to two more | An open hand pulls them in | A pane that stands and blocks for a moment |
| Charged Fist | An eruption along the ground | The shock jumps on | One great push | Pins everybody in its way |
| Ground Pound | Fire breaks out of the ground | Lightning all around | The ground drags them in | A ring of blades |
| Uppercut and Slam | A pillar of fire | A fork of lightning | Dark slabs | Spikes of glass |
| Dash Punch | Fire behind him | Jumps on to two more | Throws them out of the way | Splinters fly on |
| Shard Volley | Coals that stick, then blow up | Each finger's lightning jumps | Every shard pulls | Needles that pin |
| Crystal Clap | A wall of fire | A wave of lightning | The wave drags them to him | A fan of panes that cuts |
| Twin Beam | A stream of fire that gets wider | Lightning that runs on to three more | A dark ball that drags them in and bursts | A ray that splits behind the first |
| Giant Hand | Burns him | Strikes four more when it lets go | Heavy as stone | Leaves him pinned |

- **In a breach** (`HordeSystem.InBreach`) the clap, the beam and the ground pound are 1.6 times as wide.
- **Styles flash, then break.** The last light hit of a chain, the finisher, the counter, the far move and the special show the weapon of
  the style, made of crystal light, for the moment of the blow (`HandMoveRules.StyleBlow`, drawn by `HandLight`). Rules, mastery, trials
  and loot are as they were.
- **The powers** start with a hand shape of their own and leave a hand, a fist or both palms (`PowerHandLook`, `PowerHands`).
- Each pair holds one form. There are twelve forms, three for each crystal family (`ArmKind`, rules in `GauntletRules`):
  the family of a form is its number modulo 4.

| Family | Forms | Leaves the mark |
|---|---|---|
| Ember | Blade, claws, maul | Kindled |
| Storm | Cannon, whip, spear | Stormlit |
| Void | Fist, scythe, hook | Unmoored |
| Glass | Shield, bow, fans | Glassbound |

- **Main hand:** a light chain, a heavy ending for each count of light hits, a charged hit, a launcher, an air hit and a
  plunge, a dash hit. Every form has its own table of damage and timing (`GauntletMoves`); the hand moves use it.
- **Far move** (guard button held, then X; LT and RT): every form can hit at range or close the gap. It is never refused; without
  crystal energy it lands with 55 percent.
- **Off hand:** guards on the guard button (a Glass form guards for 40 percent less) and has one special (`SpecialRules`).
- **Swap:** the clap. Main and off hand change places and a wave runs through the crowd, also in the middle of a chain. The chain goes on.
- **Outside a fight** gauntlets and powers are keys: Ember melts and burns, Storm wakes dead machines, Void pulls and breaks, Glass
  grows a way. What they open, and the six hidden places, is in `Docs/PLACES.md`.

## 2. Marks, set offs, Fusions

- Hits of the main hand fill a mark: three small crystals over the enemy (`MarkRules`: light 1, heavy 2, three make a mark).
- A mark waits to be set off by another crystal: the special of the off hand, the first hit after a swap (3 seconds), a power,
  the pet or a gun. Another family makes a Fusion, the same family an Overtone (25 percent more).
- After a set off that enemy takes no new mark for 5 seconds, and the player waits at least 2.5 seconds between two of his own.
  That keeps a Fusion at about every third exchange.
- The Resonator's core makes every mark that goes off stronger: 10 percent from level 6, 20 percent at level 10. There is one
  number for it, `ResonanceSystem.MarkPower`, and it is counted once, where the damage lands: in the splash of a burst, in every
  hit of a Fusion, in the extra blow of a set off and in the gun hit that set the mark off. A mark set off by the pet counts too.

## 3. Four quick powers

Four powers sit on 1 to 4 (D-pad). A new save starts with one of each family. In the power wheel the same buttons put another
power there. A quick button whose power is not learned yet casts the best power of the same family that is.

## 4. Guns

A gun is one tool among others. It is drawn on purpose, goes away six seconds after the fight, and only while it is out the
cover prompts show. Picked-up guns go into the bag, not into the hand.

## 5. The exchange: crystal crews

Every armed person of a crew, every hunter and every warden fights with crystal now (`NpcController.Crystal`). The gun goes
away when the fight starts; about one in three leaves it behind when he falls. Snipers keep their distance and throw farther.

- **Family:** the crew decides it. Ember Court and Quartz Kings are Ember; Mirage Lotus and Brass Tower Union are Void; Static
  Saints and Roof Oni are Storm; Canal Choir and Glass Jury are Glass; wardens are Glass.
- **Kinds:** a striker (chains, slams and rushes, turns the fifth light hit in a row aside), a caster (bolts, a beam, a ground
  zone, a pulse), a warder (puts wards on friends) and a handler (fights beside a crystal beast that goes for the pet first).
  A squad mixes them (`CrewRules.Next`). Champions and captains use all of it and wear a crown of crystal.
- **Signs:** every attack shows its family colour, a shape on the ground and a sound at least 0.45 seconds before it lands, with
  a closing ring over the attacker and the letter of the best answer. The button is written beside it until you gave that
  answer five times.
- **Pace:** at most two press you at once (one on Story). An elite or captain who was thrown down stands firm for some seconds
  afterwards and answers with a pulse, so a fight goes back and forth.

| Answer | Button | What it gives |
|---|---|---|
| G Guard | Hold guard | Costs stamina, not health. Raised just in time it is free |
| P Parry | Guard as the blow lands | The enemy reels, your next hit is a counter |
| C Catch | Guard as a bolt or beam arrives | The off hand drinks it: the next heavy hit or power is free and 60 percent stronger |
| S Slip | Dodge as it lands | Time slows for a free counter |
| X Clash | Strike back as the bright ring closes on his fist, or answer a caster with the Twin Beam | Both push against each other. Up to three beats: press attack once as the ring touches the knot. Timing wins, not mashing (section 17) |

- **The wheel of four:** Ember beats Glass, Glass beats Storm, Storm beats Void, Void beats Ember. The better family breaks
  wards and balance much faster, the worse one much slower. A small arrow beside the enemy's crystal shows which it is.
- **Wards:** bullets do 12 percent against a ward and 40 percent against a crystal fighter. A broken ward leaves him open.
- **Bond:** good answers fill the Bond bar fast, a hit drains it.
- **How long they last** (measured with the test bot, `Builds/LookTools/run3/xchg.cs`): ordinary 3 to 9 seconds, an elite about
  16, a champion about 38 for the bot, which hits more often than a person does.

## 6. The pet is a partner

The pet fights the whole fight beside Malik with the crystal of its heart (`PetBattleRules`, `BondSystem.Fight`).

- **By itself** it leaps or throws a lance every few seconds. Its hits leave its mark, and it sets a mark off that you have left
  alone for a moment (you always come first). Every enemy who strikes at it goes for a real target: it takes hits, and a
  handler's beast hunts it first.
- **Tag move** (one press, also in the middle of a chain, 6 to 14 seconds apart):

| Pet | Tag move | What it does |
|---|---|---|
| Glint | Lance dance | Pins an enemy, lifts a light one into the air and juggles it with lances |
| Hob | Kiln taunt | Everyone near turns to Hob for 5 seconds, he takes 35 percent of it, and you share his armour |
| Skein | Storm chain | Lightning runs over the marked enemies, and you are pulled to your target |
| Neon Jackal | Pack run | It bites its way from one enemy to the next |
| Violet Wyvern | Talon lift | It takes a light enemy up and drops it on the others |

- **Stepping in:** it throws itself in front of a blow that would knock you down, or that would take most of what you have left.
  Then it rests 40 seconds, down to 22 with an Awakened bond.
- **A full Bond bar, tapped:** both strike together, as before. **Held:** the **Bond Form** for 15 seconds. The pet melts into the
  gauntlets, the bar runs down as the clock, and every blow is a quarter stronger.
  - Glint, Wings of Quartz: a dash through the air (dodge while you jump), slow falling, volleys of lances with your hits.
  - Hob, Kiln Armour: nothing shakes you, hits do less than half, and every heavy blow erupts.
  - Skein, Storm Coil: strike at somebody out of reach and you are there; every third hit sends lightning on.
- **Growing:** each pet earns its own experience in fights (levels 1 to 5: faster and stronger, more lances and bites). Each
  crystal heart has levels 1 to 5 as well: stronger, wider, longer burning, more hops of lightning. Pause > BONDS shows both.
- **Falling:** a pet that falls gets up after 20 seconds, or after 2 when you stand beside it. It never ends a fight.
- **On the screen:** one block shows its face, its stage as four pips, its health, the Bond bar and what the pet button does now.
  The name of a tag move stands over the pet, and a small sign says when it took a blow, set a mark off or ended an enemy.
  A ring of light on the ground in the colour of its heart stands under it as long as the fight lasts (`PetFx.Foot`): friend, not
  foe, at one look.

### It grows up: baby, junior, senior, master

The numbers stand in `PetStageRules`, the bodies come from Blender (`Resources/Look/Beasts/pet_*_s0` to `s3`), the whole plan is in
`Docs/BOND.md`.

| Stage | Size | What it does | How it gets there |
|---|---|---|---|
| Baby | Sits on your left shoulder in a fight, runs at your heel | Small sparks by itself, a big one that leaves its mark on your button. Finds things. Nothing can hurt it | The start of the story |
| Junior | Up to your hip | Everything in the list above | Pet level 2 and the rite |
| Senior | Over your head | Moves 1.35 times as strong and 1.4 times as wide. Folds where there is no room | Pet level 4, heart level 3 and the rite |
| Master | A great beast with a crystal crown | Moves 1.7 times as strong and 1.8 times as wide. Within 12 m of it your blows of its crystal hit 20 percent harder. Can be unleashed | An Awakened bond (or 800 trust and pet level 5) and the rite |

- **The rite:** four Veyari stones stand in the wild lands, one for each crystal; any pet may use any stone. Pause > BONDS marks the
  nearest one. Lay your hand on it (E, on a controller Y): a cocoon of crystal closes, the camera goes round once, and after ten
  seconds the new shape stands there.
- **Folding:** a senior or a master becomes a light at your right shoulder in rooms, narrow lanes and vehicles, fights on from there
  with bolts and comes out where there is room, in a fight at once, or when you call it (hold N). Told to wait (tap N) it stands
  where it was told to and does not fold, however far he goes. As a light it cannot be told to wait, and it does no piece of work.
- **Free Roam:** Pause > BONDS lists all five pets. One that is not his yet comes with one click (CALL IT TO YOU), and SET puts any
  of them in any stage at once, with the levels that stage asks for. SET: MASTER fills the Bond bar as well.

### Unleash

Hold the right mouse button and tap C (hold LT, tap Y) with a master and a full Bond bar. `PetUnleashRules` holds the clock,
`BondSystem.Unleash` runs it, `PetSire` is the body, `PetUnleashFx` the light.

- Ten seconds: it bursts up to three times its size behind the enemies, roars (everyone within 20 m reels for a second), fills the
  field at 2.5 and at 6.5 seconds, strikes six great blows in between and bursts. Nothing can hurt it, and your own blows of its
  crystal hit 40 percent harder.
- While it stands there the light of the world sinks back (`PostGrade.Hush`, most by day), so that the crystal shines before it.
- Then it lies down a few steps from him and rests 45 seconds (10 in Free Roam): no attacks, no tag move, no Bond Form.
- A boss loses at most 12 percent of its whole health to one Unleash; two bosses have a share each.
- It needs open ground and open sky: not in rooms, not in the Underheart, not under a bridge. When nobody is left and no
  breach is open, the sire roars over the empty field and goes some seconds later, before its ten seconds are over.

| Pet | Its sire | The attack that fills the field |
|---|---|---|
| Glint | Aurel, the First Prism | Great lances fall over 18 m, everyone they hit is pinned for two seconds |
| Hob | Torrak, the Old Kiln | A quake runs out 16 m and throws everyone up |
| Skein | Maelis, the First Gale | A crown of lightning 14 m wide that strikes everyone twice |
| Neon Jackal | Vantor, the Long Howl | Three waves of a howl, 24 m far and 70 degrees wide, throw everyone back |
| Violet Wyvern | Ysmere, the Violet Dusk | It rises, draws everyone within 12 m together and falls on them |

Each of the five looks different in each of the four hearts. Ember burns whoever it hits, Glass slows them.

## 7. The eight newer forms

Each has its own far move and its own off hand special (`FormMoveRules`, `SpecialRules`, `ArmWeapons.Forms*`). A crowd form does
less to one enemy, a form for one enemy more.

| Form | Far move | Off hand special |
|---|---|---|
| Ember claws | Pounce: a leap at one enemy and two rakes | Rending turn: two burning turns around you |
| Storm whip | Long lash: 8 m through a line, drags the light ones a step closer | Lightning ring: ties up to three |
| Void scythe | Crescent: a wide low wave through everybody | Reaping pull: drags a crowd to you |
| Glass bow | Arrow of ice: hold to draw, a full draw pierces | Glass rain: five arrows on one place |
| Ember maul | Falling forge: a leap that ends in a slam | Fault line: the ground bursts in a line |
| Storm spear | Thrown spear: sticks, then returns through whoever stands between | Storm spear: planted, it shocks for 4 seconds |
| Void hook | Chain pull: brings an ordinary enemy to you, or you to a big one or a wall | Throw down: one enemy thrown on the others |
| Glass fans | Flying fans: two fans out in a curve and back | Mirror pair: turns bolts and beams back for 2.5 seconds |

To try them in the running game: `ArmWeapons.DebugForm(kind, off)`, `ArmWeapons.DebugFar()`, `ArmWeapons.DebugSpecial()`.

## 8. Forms and how they are earned

Pause > GAUNTLETS (the first tab after GEAR) shows both arms, all twelve forms with their mastery, the core, the sockets and the
powers. A form that is not owned yet shows a lock and the place below. Each earned form gets one short moment after the fight:
the crystal grows, its name, one line, and the buttons WEAR IT, OFF HAND and LATER. A save that already shows the win gets the
form when it is loaded. In Free Roam the first four are owned from the start and the others are earned the same way.

| Form | Family | How it is earned |
|---|---|---|
| Ember blade | Ember | The story (mission by mission) |
| Storm cannon | Storm | The story |
| Void fist | Void | The story |
| Glass shield | Glass | The story |
| Ember claws | Ember | Its trial in the Proving Ring in front of Veyra Lofts |
| Storm whip | Storm | The first win against a keep captain (the first one: the Ash Marshal at Cinderhall) |
| Void scythe | Void | The first win against the Shard Golem Foreman, on the quarry floor |
| Glass bow | Glass | Its trial in the Proving Ring in front of Veyra Lofts |
| Ember maul | Ember | A Forge, tab GAUNTLETS: 30 Ember Crystals, 6 Shard Chunks, 4 Jackal Fangs |
| Storm spear | Storm | A Forge: 30 Storm Crystals, 6 Shard Chunks, 5 Glass Chitin |
| Void hook | Void | A Forge: 30 Void Crystals, 5 Hollow Essence, 6 Mite Dust |
| Glass fans | Glass | The first win against the Mirage Djinn, on the Mirage Flats at night |

An hour of fighting one crew leaves about 65 crystals of its family (`FormEarnRules.HourOfOneCrew`). The Forge's GAUNTLETS tab
also raises the Resonator's core for its usual price. Facets are shown on the page and changed at a shrine.

**Where family crystals come from** (they pay for the Resonator's core, the Strains and the three Forge forms):

| Who | How many |
|---|---|
| A crystal fighter | Ordinary: one, every second time. Elite 2, champion or captain 4 |
| A creature with crystal in it (`CreatureCrystals`: 21 species, the family is the light it wears) | Ordinary: one, now and then. Elite 2, great beast 4 |
| Every boss, also the four of the Underheart and the boss of a Shatter Night | 10, of the family on its card |
| A held Shatter Night | 3 to 6 of all four (4 to 8 when it was called early) |
| A keep: full siphon, counterattack held | 10 and 2 more per keep level, 4 and 1 more per keep level, of its family |
| The Proving Ring | Medals, see below |
| Things of the world (`Docs/PLACES.md`) | A crystal node 4 to 6, or 8 when the last hit is of the crystal that beats it (they grow back each day); a cold brazier 2, an urn up to 3, an echo chest 6 or 10 |

Echoes of the Ring, practice targets, pets and everything that is spawned without rewards leave nothing. The first crystal
shows a short lesson about what they are for (`battle.crystals` in Pause > MOVES). From level 7 the core also gives the player
15 more crystal energy, 30 at level 10.

## 9. The Proving Ring

A round floor in the home court, right in front of Veyra Lofts, with its keeper Ser Brannoch (an old crystal knight with one arm of grown glass). It
stands as soon as home is Malik's, and from the start in Free Roam. Pause > NEXT shows "Try the new fighting" until the first
bout is done; the button sets the way marker there. The keeper also calls once.

- **The first bout:** the first use of the prompt "Proving Ring" starts a guided minute and a half. A deep bell, the floor and the
  gates light up from the keeper's side, the camera goes once around him. Then five lessons, each met only by its own answer:
  PARRY a slow Ember striker, CATCH a Storm bolt, SWAP HANDS so that the other family sets the mark off, PARTNER (one press and
  the pet, his own or a lent Glint, breaks the echo), CLASH with a Void captain, after which the full Bond bar asks for the Bond
  Form. An echo keeps a third of its health until its lesson is met; after 12 to 15 seconds of fighting the keeper lets it pass.
  Nobody is punished: at low health Malik is healed. It ends with the card PROVEN, its five stones, 3 crystals of each family,
  and the panel. Backspace (or holding View) skips. Code: `RingSystem.First`, `RingSystem.Minute`, `RingCard`, `RingRules`.
- **The panel** (three columns): opponents (kind, crystal, 1 to 10, ordinary, elite or captain, slower signs), Malik (main and
  off hand out of all twelve forms, four quick powers out of all 17), pet (his own or one of the five lent ones with a chosen
  heart, Bond bar full or empty). BEGIN is the first button, so a bout is one press away. Things he does not own carry a small
  crystal and the word "lent". The choice is remembered while the game runs.
- **A bout:** the opponents are echoes of crystal. They step out of the gates one after the other (at most four on the floor),
  bow and fight like the real crews, and break into shards when they fall: no body, no drop, no coin, no wardens, no faction
  change, no quest count. A small line at the top shows count, time and answers. The ring catches Malik before death (the light
  goes red, he stands up healed, no penalty). More than 3 seconds off the floor, or 20 m from its middle, ends the bout kindly.
  A mission, a Shatter Night, a boss, the Veil, a load or leaving to the title end it at once and clean up.
- **Lending:** during a bout every form may be worn, every power cast and a pet borrowed. Afterwards exactly his own things come
  back: main and off hand, quick powers, facets, pet, energy. A save made in the middle of a bout holds his own things, never
  the lent ones. Mastery counts only for forms he owns, at half rate.
- **The twelve trials** (medals by time; each medal pays family crystals once, some gold medals a facet stone):

| Trial | What to do | Gives |
|---|---|---|
| Trial of Claws | Beat five Glass echoes with the Ember claws | The Ember claws for good |
| Trial of the Bow | Beat five Storm echoes with the Glass bow | The Glass bow for good |
| Guard, Parry, Catch, Slip, Clash | Give that answer 6, 5, 5, 5 and 2 times | Crystals; Catch and Clash a facet stone for gold |
| Trial of Fusion | Three different Fusions | Crystals of all four, a facet stone for gold |
| Trial of the Bond | A Link Strike and the Bond Form | Crystals of all four |
| Ten at Once | Ten echoes together | Crystals of all four |
| The Captain | A Void captain and two guards | Void crystals, a facet stone for gold |
| The Long Proof | Five waves, health comes back between them | Crystals of all four, a facet stone for gold |

Wins are bits in `BattleSave.Trials` by id (ids never change), best times in `BattleSave.TrialBest`, the best medal in
`BattleSave.TrialMedal`, and `BattleSave.Ring` remembers the first bout and the keeper's call.

For testing: F2 > Proving Ring, or `RingSystem.DebugFirstBout()`, `DebugBout("5 ember striker elite")`, `DebugBout("trial:claws")`,
`DebugWin()`, `DebugEnd()`, `DebugPanel()`, `DebugState()`, and the readouts `RingSystem.LastWon`, `LastSeconds`, `LastAnswers`,
`LastDamage`, `LastFallen`, `LastEnd`, `BoutRunning`, `FoesAlive`. Console prefix `[RING]`.

## 10. The camera and the feel of a fight

- **Fight camera** (`PlayerCamera.Fight`, numbers in `FightCamRules`): with the gauntlets out it eases 1.2 to 1.8 m further back
  (more with up to five enemies within 14 m), 0.28 m up and 3 to 5 degrees wider, and home about 2.5 seconds after the fight has
  ended. With a locked target of man size it keeps Malik and the target in the picture: beside the line between them when the
  target is near, never further round than the picture allows, tilted (and up to 3.75 m further back) when the target is in the
  air. Stick and mouse still turn it at 60 percent inside those limits; a flick still changes the target. Great beasts, a gun,
  aiming, cover, travel powers, free running, vehicles and cutscenes keep their own camera.
- **Scenery that is only drawn** (a stall's cloth roof) has no collider: its builder calls `CameraScenery.Note(renderer)` and the
  fight camera looks over it (up to 40 degrees more tilt) or stops in front of it.
- **Feel rules** (`FightFeelRules`): a press is remembered 0.25 s (light, heavy, dodge, swap, special, far move); every attack
  breaks off into a dodge or a guard as soon as its hit is out; a hit pauses 0.05 to 0.12 s by weight; one short slow moment
  for a big move (a won Clash, a charged hit or the end of a chain that kills, a finisher that kills, a Fusion on an elite, captain
  or boss, the Bond Form, striking together), at most one every 2.5 s and 0.6 s long, except the Slip, which is earned; at most
  three flashes of the whole screen in ten seconds, counted together (`ScreenFlashes`: the red hit picture, the Veil's pulse, strong
  wide lights near the camera).

## 11. The first duel
In New Game the first fight is with gauntlets. At the cyan light, before the Third Eye wakes, an echo of crystal steps out and
teaches five things one after the other: three light hits, a guard or parry, a slip or catch, swapping hands, and breaking it.
A lesson he does not take is passed over after 8 to 12 seconds, the whole duel is over after about a minute, and he cannot die in
it. The first gunfight comes after it. Code: `Gameplay/PrologueDuel` and the pure `PrologueDuelRules`.

## 12. Twelve bodies, one light for each family, crystal that breaks
- **Bodies:** each of the twelve forms has its own stance and its own movement for every hit (`FormPoseBook`, one file for each
  form, posed by `HumanoidPose.Forms`). A held heavy sinks into the held pose of its form, a spin is a real turn. Crews stand
  and strike like the first form of their family, captains like the third. Times, reach and damage stay in `GauntletMoves`.
- **Light:** `BattleFx.Family` draws a swing, a hit and a trace for Ember, Storm, Void and Glass, for Malik and the crews alike,
  in two draw calls. Rings, lines and zones on the ground belong to enemy signs only.
- **Weight:** `FeelRules` gives each blow its pause (0.05 to 0.12 s), shake, rumble and how far head and chest of the enemy are
  thrown (14, 25, 40, 55 degrees). Elites and captains only turn the head until their balance breaks.
- **Answers:** the Catch winds the bolt into the left arm, which hums and carries three shards that count its eight seconds;
  the Slip leaves a ghost of glass that takes the blow; the Clash is one bar of two lights (`BattleFx.Answer`, `Moments`,
  `Flash`, numbers in `AnswerFeel`). Every family has six voices of its own (`BattleSounds.FamilyPlay`).
- **Shatter:** a beaten crystal fighter freezes, crystals grow out of him, he breaks away from the blow and leaves a stump of his
  family; his crystals fly into Malik's hand (`BattleFx.Shatter`, `ShatterQuick`, `Stump`, pure `ShatterRules`: the whole show
  for elites, captains and the last one, a quick one in a crowd, a pop far away).

## 13. Breaches: many against one
Tears open across the map and pour out waves of small swarmers, 40 to 60 at once, with up to four full crystal fighters among them, a
horde boss and a chest at the end. The whole page is `Docs/HORDES.md`. What it changes in a fight:
- **Swarmers** fall to one or two light hits and never wait for their turn like a fighter does. Wide hits, thrown bodies and powers
  break many at once. The wheel of four holds for them too.
- **Marks:** every third one that the main hand breaks marks the five nearest. Setting one off runs a chain from body to body.
- **Pressure:** all four full enemies of a breach may press him at once (two on Story). Everywhere else it stays at two and one.
- **Camera:** 1.2 m farther back and 8 degrees wider for the whole breach.
- **The endless breach** is a button at the Proving Ring: waves until the ring catches him.
- **In the air:** while he flies near the tear a wave can send three rows of six swarmers up to him (`HordeSwarm.Sky`).

## 14. The Artifacts
Twelve Artifacts, one worn at a time, never changed in a fight. Each changes how a fight is played: a heavy blow that bursts, a
caught bolt that flies home, a Slip that drags them in, a parry that ends in glass. Six lie in hidden places, one behind a cracked
wall, five are earned (medals, a great breach, steles, nodes, keeps). The whole page is `Docs/ARTIFACTS.md`. They stand beside the
traits of loot gauntlets and never set anything off by themselves.

## 15. Far moves one can see, enemies one can see
- **Far bodies** (`BattleFx.Far`, pure `FarBodyRules`): what a far move throws is a body of crystal with a dark core and a bright
  edge (Glass the other way round), 0.36 to 0.7 m thick, up to 1.6 times larger the farther it flies. Nine shards trail behind it
  and where it lands a 1.5 m crown of its family snaps up for half a second. They are drawn for the cannon, whip, shield, bow, spear,
  fans, scythe and hook; blade, fist, claws and maul strike at arm's length or carry Malik there.
- **Enemy outline** (`LookFoes`, pure `LookFoeRules`, `LookFoeRim` in `LookCommon.hlsl`): at night, in halls and in the Veil hostile
  bodies wear a thin line of light in the colour of their family, stronger on the locked target and while a great blow winds up. By
  day in the open there is none. It weakens close to the eye, so a body two metres away keeps its own colours, and it is gone at 80 m.
- **Danger signs on the ground** are calm in the middle and bright at the rim, so the fighters standing in them stay readable.

## Where the code is

| What | Files |
|---|---|
| Pure rules | `Combat/Battle/GauntletRules`, `GauntletMoves`, `MarkRules`, `SpecialRules`, `FormMoveRules`, `QuickPowerRules` |
| Who owns what, main and off hand, mastery | `Gameplay/Arms/Gauntlets` (saved in `CrystalWarSave.Battle`, see `BattleSave`) |
| Moves on the body | `Characters/PlayerCombat.Gauntlet`, `Gameplay/Arms/ArmWeapons.*` |
| The ten hand moves | `Combat/Battle/HandMoveRules`, `HandMoveWords`, `Gameplay/Arms/ArmWeapons.Hands`, `.HandHits`, `.HandBlows`, `Characters/PlayerCombat.Hands`, `.Giant` |
| What leaves the hands | `Combat/HandFx.*` (fists and palms), `Core/Look/HandLight.*` (hands and weapons of light), `Audio/HandSounds` |
| Hand shapes and gauntlets | `Characters/HandShapes`, `FormPose.Hands`, `PowerHands`, `Core/Look/LookGlove`, `LookGloveRules`, `LookArms`; Blender: `tools/look/blender/hand_echo.py`, `hand_gloves.py` |
| How the powers leave the hands | `Gameplay/PowerHandLook`, `Abilities.Hands` |
| The practice at the ring | `Gameplay/Ring/RingSystem.Hands`, `RingPanel.Hands` |
| Buttons | `Core/Act.Battle` |
| Marks | `Combat/Battle/GauntletMarks`, `Combat/ResonanceSystem.Battle` |
| Crystal fighters: rules, wards, bolts, clash | `Combat/Battle/CrewRules`, `CrewWard`, `CrewBattle`, `AI/NpcController.Crystal` |
| The five answers and their signs | `Characters/PlayerCombat.Answers`, `UI/Hud.Answers` |
| The pet: rules, own attacks, tag moves, stepping in, Bond Form, levels, loan | `Gameplay/Bonds/PetBattleRules`, `BondSystem.Fight`, `.Tag`, `.StepIn`, `.Form`, `.Growth`, `.Loan`, `Creatures/PetStandIn`, `Core/Look/BondFormParts` |
| Family crystals: names, drops, what keeps pay, which creature leaves which | `Gameplay/CrystalWar/FamilyCrystals`, `CreatureCrystals`, given in `CreatureDirector.ReportDeath`, `UnderBossFight.CompleteVictory`, `HearthSystem.EndNight`, `CrystalWarSystem.SiphonFilled` |
| Where forms are earned, the GAUNTLETS page | `Combat/Battle/FormEarnRules`, `Gameplay/Arms/FormRewards`, `UI/GauntletsPage.*`, `UI/GauntletsPageLayout`, `UI/ForgeScreen.Gauntlets` |
| The Proving Ring | `Gameplay/Ring/RingSystem.*` (bout, first bout, loan, HUD, debug), `RingPanel`, `RingRules`, `RingTrials`, `RingNext`, `RingPlace`, `RingLayout`, `AI/NpcController.Ring`, `Gameplay/Abilities.Loan` |
| Breaches: marks, waves, boss, chest, streak, endless | `Gameplay/Horde/HordeSystem.*`, `HordeRules`, `HordeSites`, `HordeSwarm.*`, `Creatures/Horde/*`, `Core/Look/BreachLook.*` |
| Artifacts: rules, owning, effects, page | `Gameplay/Relics/ArtifactRules`, `Artifacts.*`, `ArtifactEffects.*`, `RelicMods`, `UI/GauntletsPage.Artifact` |
| Events other systems hear | `Combat/Battle/BattleHooks` (hit, swapped, answered, set off, pet tag, bond form) |
| The arms themselves | `Core/Look/LookArms`, `LookArmRules`, `LookArmFx` |
| Hidden places, their storm, the things a gauntlet opens | `Gameplay/Places/*`, page `Docs/PLACES.md` (saved in `BattleSave` too: `PlaceState`, `PlaceTaught`, `ObjOpen`, `NodeDay`, `Steles`, `NodesCut`). `BattleHooks.Swung` and `Cast` tell every strike and power, also when nobody was hit |
| Fight camera, feel rules | `Characters/PlayerCamera.Fight`, `FightCamRules`, `CameraScenery`, `Combat/Battle/FightFeelRules` |
| Tests | `FightCamTests`, `FightFeelTests`, `GauntletBattleTests`, `CrewRulesTests`, `PetBattleRulesTests`, `FormMovesTests`, `GauntletsPageTests`, `RingRulesTests`, `RingLayoutTests`, `LookArmTests`, `CreatureCrystalTests`, `PrologueDuelRulesTests`, `BattleFxSignTests`, `HordeRulesTests`, `SwarmRulesTests`, `ArtifactTests` |

## 16. Wards, Clash and Parry as shapes (25 December)

- **Enemy ward**: six to nine curved plates of the family turn slowly round the fighter, with gaps between them, so one
  sees who stands inside. A hit lights and cracks the plate on that side, at half strength two plates are gone, at the end
  the rest fly outwards (`WardShellRules`, `BattleFx.WardShell`).
- **Clash**: where the two streams meet stands a crown of splinters, half his family and half the enemy's. It walks towards
  the one who is losing, the winner's half is larger, and arrow shapes in the winner's colour point the same way.
- **Parry**: a flat fan of eight thin shards in both colours snaps open away from the enemy and is gone after 0.35 seconds
  (`FightMomentRules`). Tests: `Fight3RulesTests`.

## 17. Fights that fight back (Run 5, 25 December)

- **Clash**: an enemy's fist glints shortly before his crystal blow lands. A blow of your own in that moment and the two fists meet
  and push. A caster answers your Twin Beam with his own and the two beams push. Beats come at 0.7, 1.4 and 2.1 seconds: a ring
  closes on the knot of light, press attack once as it touches. The window is 0.17 seconds to each side on Story, 0.13 on
  Balanced, 0.09 on Veteran. Won: he reels and is wide open. Lost: you slide back three metres and take 8, 12 or 15 damage. Every
  blow of a chain can be met. The others stand back meanwhile. One Clash in nine seconds with an ordinary enemy, captains always. Numbers: `Combat/Battle/ClashRules`.
- **Catch and throw**: with open palms (hold right mouse | LT) a crystal bolt from the front stays in your hand. Attack, or let the
  palms go, and it flies back with 1.7 times its damage. Two bolts at most, three seconds. The caught bolt burns as a ball in the
  raised palm beside his head, thrown it wears the colour of his hands and bursts four metres wide. Numbers: `CatchThrowRules`. Opening the
  palms breaks a punch off right after its hit, on both controls. In a clash nothing else is started until it is over.
- **Enemies learn**: after the same hand move twice a crystal plate with the shape of that hand grows on their arms. The third time
  they block it or step aside. Any other move breaks the plates and leaves them open for 1.4 seconds. They forget after eight
  seconds. On Story nobody strikes back after a block. The sign: a fighter who knows your move holds both forearms before the chest,
  each with its crystal plate; broken open, the plates burst and a light beats in the chest as long as he is open. Numbers:
  `ReadRules`, code `CrewBattle.Read`, picture `BattleFx.ReadSign`.
- **Links**: three pairs of moves flow into each other. The second one is open for a moment and hits harder; a link is never "the
  same move again".

| Link | Keyboard and mouse | Controller | What happens | The pet joins with |
|---|---|---|---|---|
| Uppercut into Giant Hand | left, left, hold left, then E | RB, RB, RT, then Y | He hangs in the air, the Giant Hand takes him there | Void and Glass hands |
| Clap into Ground Pound | R, then hold left (he hops up by himself) | X, then RT | The clap leaves seeds in the ground, the pound bursts them | Ember hands (either pair of the clap) |
| Palm Blast into Dash Punch | hold right, tap left, then Shift, left | hold LT, tap RB, then B, RB | He glows, you fly after him up to nine metres | Storm hands |

- **A crew stands together**: while several stand, a plain blow is worth less on each (one alone 1, two 0.65, three 0.48, four 0.38,
  five or more 0.31) and pushes his balance less. Answers, broken plates and thrown bolts keep their worth. An ordinary fighter whose attack was broken
  off stands firm in the next one. From three on, one caster may throw while somebody else presses you close. Numbers:
  `CrewStandRules`, code `CrewBattle.Stand`, `CombatDirector.FarTurn`.
- **They last long enough to answer**: an ordinary striker has 4.1 times the health of a plain fighter, a caster 2.9, a warder 2,
  a handler 1.9; an elite 3.1, a captain 8.8. Ordinary fighters also keep their balance longer (striker 2 times, warder 1.8, the
  others 1.5), so the first uppercut of a fight no longer throws everybody. Numbers: `CrewRules.Health`, `CrewRules.Firm`.
- **The gauntlets**: forged in Blender (`tools/look/blender/hand_forge.py`, `hand_named.py`, `hand_named_big.py`). Ember broad with
  coals, Storm two tall prongs, Void a round crescent, Glass flat panes. Lit studs show the mastery (0 to 5), the heart stone on
  the back of the hand and the big stone on the cuff show the core. The twelve named pairs have their own metal and their own big
  sign. The light goes in five steps: rest, fight, half charge, full charge, flare on a hit (`GloveGlowRules`, `HandLight.Glow`).
  The charge climbs the seams of the cuff like a gauge: dark at rest, half way up at half charge, to the elbow when it is full.
- **The big hand hangs on his arm**: while one big hand of light is out, his own arm reaches for it (`HandLight.ReachOut`,
  `HumanoidPose.HandGoal`) and an arm of crystal pieces grows out of his cuff into its wrist, close together at the cuff
  (`HandLightRules.ArmPlace`). Two hands (the Twin Beam) keep their own pose, a Clash has the last word.

## 18. The rival (Run 8, 26 December)

Ilven Sarrow, the Pale Heir, is the last of a Veyari house that was shut out when the Crystal Manor became a lock. He wears a long coat of bone
white and a gauntlet of white glass. His beast Vesk is a Senior on the body of the jackal, white, with a red crest. Together they are the
White Accord. He waits at the Proving Ring; the keeper calls once for each of his three fights and marks the way. In Free Roam all three
are open at once: E | Y at the keeper, RIVAL. The ring catches him as always, nothing is lost.

| Fight | When | What the two do together |
|---|---|---|
| Side by side | The first pet is a Senior | Two against one, and every few seconds both throw glass at once. Vesk falls and is back after 20 seconds with half its strength |
| The held line | The first is won and you held the Link once | Vesk leaps to your far side, the red line hangs between them. It sweeps a quarter circle: jump it, roll through it or guard it. Panes from both sides: catch them. They trade places: leave the two rings |
| The White Accord | The second is won and you were one with a pet once | They become one. Four claws (parry the fourth), a rush along a lane, a howl to jump over. From half its health on every 25 seconds Last Inheritance, a lane 22 m long: leave it, or meet it with your own great attack |

- **Signs:** every one of these has a mark on the floor and a sound first, 0.7 to 1.8 seconds, a fifth longer on Story. Between them he fights like
  a captain of the Glass family. A guarded line makes both reel for a second, a great attack against Last Inheritance for 2.4.
- **Your pet:** your own, when it is out and old enough for this fight, else the ring lends one that is. The Bond bar is half full in the first
  fight and full in the other two.
- **Pay**, once for each fight: 6 Glass crystals and a facet stone; 8 crystals of each family; two facet stones.
- **Numbers:** `RivalRules` (test `RivalRulesTests`). Code: `RivalDuel` (the bout), `.Moves` (what the two do), `.One` (the change and how they
  leave), `NpcController.Rival` (the hold on his body), `Creature.Led` (a beast led step by step), `LookRivalBody` (the white body), `RivalFx`
  (the light), `LookWardrobe.DressRival` (his coat). Voice `ilven_sarrow` in `tools/sound/speech_voices.json`.
- **For testing:** F2 > Proving Ring > Rival, or `RingSystem.DebugBout("rival1")` to `"rival3"`, `RingSystem.RivalState()`.
