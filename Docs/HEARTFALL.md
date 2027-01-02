# Heartfall: the twenty-minute battle
Design page for Run 9 (owner order in `Builds/LookTools/run9/ORDER.md`). The tables were written before the battle was built. Where
the game differs, a paragraph "As built (Run 9)" stands under them: those numbers are the ones in the code, tuned with a test player
that fights the whole battle with pretend keys (aim: a good plan wins in 18 to 22 minutes with one Second Wind left).
Rule for all code: it never asks for "the player", it asks for the fighters of this battle. The place is a setting, not built in.

## 1. Name, story, fun
The name stays **HEARTFALL**. It says what happens, it is one word, and "a Heartfall" works as a thing that comes again.

1. When the Veyari warred over the Heart, it broke, and the largest pieces were thrown into the Veil so nobody could own them.
2. The wall to the Veil is thin again. Now and then a piece falls back through it onto open land: a Heartfall.
3. The Veil wants it back and pours its hordes at it. The three anchors the Veyari left in the ground try to hold it here.
4. The Wardens come too: bonded pairs of the old oath, helmets never opened, who still keep the Heart from every hand.
5. Left alone for long enough, the shard grows a body to carry itself home: Ombral the Heartbound, the Titan.
6. Malik and his pet have twenty minutes to win a piece of the Heart before it walks back into the Veil.

**The one sentence of fun:** every tool you own is the only answer to something, and the worst moment is always the moment
for your biggest move.

Tools and where each is needed: riding or flying (Act 1, Titan phase 1), hands (everywhere, the seals, the first Wardens), guard
and perfect guard (first Wardens, Recall), dodge and jump (the Fall, floods, Footfall), marks and Fusions (waves, third pair), the
pet (anchors, Second Wind), the Link (second Wardens, Titan phase 2), being one and the great attack (the race).

## 2. The field
Everything is placed by angle (degrees, clockwise, 0 = north) and distance from the centre C. The hero arrives from 180.

```
                 M0 (0 deg, 60 m)
                    |
                 A0 (0 deg, 34 m)            radius of field 80 m
        s300 .             . s60             dome of the ward 30 m
               .    C    .                   C = the shard, 28 m high
   A240 (240, 34)   |   A120 (120, 34)       A = anchor   M = horde mouth
   M240 (240, 60)  s180  M120 (120, 60)      s = seal on the dome
                    ^
               he arrives (180 deg, from 500 m)
```

- Seals on the dome skin: s180 at 6 m high, s60 at 14 m, s300 at 22 m. All three can be hit from the ground with far moves.
- Each mouth sits 26 m behind its own anchor, so a wave out of M120 runs at A120. That makes "this wave is for that anchor" readable.
- Chest: lands at 180 deg, 12 m. Wind columns stand on the anchors (radius 4 m, 24 m high). Titan rises at C.

## 3. The four acts
Battle clock: Act 1 0:00 to 3:00, Act 2 3:00 to 8:00, Act 3 8:00 to 13:00, Act 4 13:00 to 20:00, plus about 40 s of title cards.

### Act 1, THE FALL (3 minutes)
| Time | What happens | What the fighter does | What threatens | Ends when |
|---|---|---|---|---|
| 0:00 | Beacon lit, pet offers its back, a crack of light runs over the sky | Mounts, rides or flies north | Nothing yet | He is 60 m on his way |
| 0:20 | Two wild wyverns dive from the crack | Rolls, bites, palms from the saddle | Bite and dive, one after the other | Both fall or he outruns them (they follow) |
| 0:25 to 0:35 | **The shard falls** (the moment, below) | Rolls through the shock ring | Shock ring: 10 percent health, bar emptied | The ring has passed |
| 0:50 | A griffin and two wyverns, then 18 flying swarmers in three rows | Breath through the rows, dive on the griffin | First time two press at once | He reaches 80 m from C |
| 1:30 | The ward: a dome of 30 m, three seals glow | Breaks s180 from the ground or air, s60 and s300 best from the air | Each broken seal wakes one more sky hunter, the dome throws lances at whoever hit it (sign 1.0 s) | Third seal breaks |
| about 2:50 | The dome splits into three petals and falls outward | Lands, pet folds or stays | Falling petals (shadow on the ground 1.5 s) | Title card of Act 2 |

- Numbers: seal health 900 each (alone). Sky hunters as built, one pressing at a time until 0:50, then two.
- **Slow:** from 3:00 on one more sky hunter every 20 s. At 4:30 the ward cracks by itself and the anchor A0 starts Act 2 at half health.
- **The moment, "the sky tears" (0:25 to 0:35):** 0:25 all sound drops to wind and a low hum. 0:26 a white line opens across the whole
  sky above him, the camera tilts up 15 degrees by itself for one second. 0:28 the shard, burning violet and gold, passes 40 m over his
  head from behind, its light sweeps his shadow round him, the pet cries out. 0:31 it strikes 400 m ahead: white frame, then silence for
  half a second. 0:32 a ring of dust and light races at him, 12 m high, with a closing ring sign and the dodge button. 0:33 he rolls
  through it (dodge): time slows for 0.5 s, the ring parts round him, a quarter of the Bond bar fills. Missed: thrown back, 10 percent.
  0:35 the music enters on the first drum.
- **Light, sky, weather:** late gold afternoon, warm low sun (255, 196, 128), sky clear blue turning to a violet wound over the site,
  high wind, no rain. **Music:** one low horn and wind until the shard lands, then a fast riding drum, no melody yet.

**As built (Run 9).** Seals 900 each (alone), hung at 6, 14 and 22 m. The sky tears when he has gone 60 m or after 20 s, the shard strikes
3.7 s later, the wall of dust runs 460 m in 7 s: a dodge as it meets him goes through it and fills a quarter of the bar. The first hunter
comes after 16 s, another every 24 s, sooner when he is far ahead. Each struck seal answers with a lance. At 3:30 the ward begins to
thin by itself and is gone a minute later. All numbers of the battle stand in `HeartfallRules.cs`.

### Act 2, THE STORM (5 minutes)
Each wave is announced 4 s before: the mouth splits open, a line of light runs on the ground from mouth to its anchor, and the HUD
mark of that anchor pulses. Anchor health 1500 (alone). A swarmer at an anchor takes 4 health a second from it. An anchor charges 1
percent a second while nothing bites it. At 100 it sings once when a fighter presses use within 5 m: **Anchor Song**, a ring of 25 m
that breaks every swarmer in it, throws crew fighters down and heals the anchor by 30 percent.

| Time in act | What happens | What the fighter does | What threatens | Ends when |
|---|---|---|---|---|
| 0:00 | Wave 1 for A120: 40 swarmers | Clap, ground pound, beam through the crowd, learns to stand at the anchor | The anchor being eaten | 90 percent fell or 45 s |
| 0:55 | Wave 2 for A240: 50 swarmers, 2 crew fighters | Crosses 59 m fast (pet's back), sets marks off for Fusions | Crew pull him off the anchor | as above |
| 1:50 | Wave 3 for A0: 60 swarmers, 2 crew, and 12 flying swarmers | Sends the pet to the anchor (tag move), fights the crew himself | Two places at once for the first time | as above |
| 2:45 | Wave 4 for the weakest anchor: 60 swarmers, 3 crew, one elite | First Anchor Song is ready about now | The elite goes for him, not the anchor | as above |
| 3:40 | **The Tide:** all three mouths, 60 at once and refilled to 140 in all, led by the horde boss of the tier | Chooses which anchors to hold, spends Songs, Unleash | Losing one anchor to save two | Boss falls or 5:00 |

- No anchor left: every mouth pours at the fighters themselves. (Built like this.)
- A lost anchor: it cracks, goes dark and stays as a stump. Titan gains 12 percent health, one more string in phase 2, and there is no
  wind column at that angle. The battle never ends here.
- An unused Anchor Song is kept: in Act 4 it fires by itself at the start of the race and takes 5 percent of the heart.
- **Slow:** waves come by the clock, so a slow fighter has two waves at once. At 5:00 the mouths shut whatever stands.
- **The moment, "the Song" (first Anchor Song, usually in wave 4 or the Tide):** the crowd closes on the anchor, its health bar is red.
  He presses use. 0.0 s every sound cuts to one held note of glass, the camera pulls back 6 m and up. 0.3 s the anchor's rings spin up
  and throw a flat disc of pale gold light outward. 0.3 to 1.0 s up to sixty beasts lift off the ground together, hang, and burst into
  splinters from the centre outward like a wave. 1.2 s the splinters rain as crystals flying to him, the wind hits the grass, the
  music comes back a step higher. Controller rumble follows the wave.
- **Light, sky, weather:** the sun goes behind a wall of cloud turning round the site, light drops to steel blue (120, 150, 190) with
  the shard as key light (190, 120, 255). Gusts, sheet lightning inside the cloud, dust but no rain. **Music:** the drum doubles, low
  strings join with each wave, a choir note sounds for each anchor that still stands (a lost anchor takes its voice away).

**As built (Run 9).** Five waves of 200, 270, 320, 360 and 460 swarmers, at most sixty of them at once, three of four run at the anchor.
Each is called 6 s before, ends when it is beaten or after 52 s, and leaves 5 s to breathe. Full fighters step out of a wave one after
the other. **When half of waves 2, 3 and 4 is out, the wave turns to another anchor**: he has to cross the field or let it bleed. Wave 3
has twelve flyers, wave 5 runs at every anchor that stands (the Tide, without a boss of its own). An anchor has 900 health and is full of
light after 85 s without a bite. The song breaks every swarmer within 26 m and takes almost half the health of a full enemy. A lost
anchor gives the Titan a tenth more health, eight percent harder blows and one more string. In this battle a beaten swarmer gives only
a fifth of the usual back to the Bond bar, otherwise the Link would feed on the crowd for ever.

### Act 3, THE WARDENS (5 minutes)
| Time in act | What happens | What the fighter does | What threatens | Ends when |
|---|---|---|---|---|
| 0:00 | The cloud opens, the first pair walks out of M0, unhurried | Watches two signs, tries a hit: it rings dull and does nothing | Slow, very heavy blows | He understands the answer (10 s) |
| 0:10 to 1:50 | Pair 1 as two bodies, line of light between them | Perfect guards crack their plates (six plates in all) | The beast's charge while the fighter swings | Four plates are gone |
| 1:50 to 2:30 | Pair 1 becomes one body: THE SHUT GATE | Two more perfect guards, then everything he has | Wide sweeps, a slam | It falls |
| 2:30 | The second pair drops out of the sky on its beast at 180 deg | Sees the thread glow, sees his hits heal back | Fast, many small cuts | He understands the answer (10 s) |
| 2:40 to 4:10 | Pair 2 as two bodies with the Long Thread | Cuts the thread with the Link or a dash through it, then hurts them in the 8 s it is down | The thread itself cuts him when it sweeps over him | Each is under 40 percent |
| 4:10 to 5:00 | Pair 2 becomes one body: THE LONG HUNT OF THRENN, thread now from its hand up to the shard over the field | One last cut, then the finish | Dives from the air | It falls |

- **Slow:** at 5:30 the pairs that stand take the Oath (30 percent faster). At 7:00 the pairs that still stand walk into the shard: the
  Titan rises with 10 percent more health for each. The battle goes on. (Built like this.)
- Standing anchors matter here too: within 8 m of one, a fighter's perfect guard window is a quarter wider.
- **The moment, "the thread snaps" (first cut of the Long Thread):** he holds the Link, the two lines cross. 0.0 s time slows to a
  quarter for 0.4 s, the camera drops low beside the crossing point. 0.1 s the two lights grind, white sparks, a rising whine. 0.4 s
  their thread parts with the sound of a great harp string breaking, both Wardens are thrown apart 4 m and hang open, every cloud above
  flashes once in his pet's colour. 0.6 s the music drops out for one bar except one drum. Pressed: Link held, then trade places to
  drag the line through, or dodge straight through the thread.
- **Light, sky, weather:** a round eye of clear dusk sky opens over the field, the cloud wall stands all round. Cold violet rim light
  (150, 110, 230), long shadows, still air, ash drifting down. **Music:** the choir leaves, two solo voices (a low horn for pair 1, a
  bowed high string for pair 2) duel with the drum, and join into one line when a pair becomes one.

**As built (Run 9).** A Warden has 2200 health, a beast 1300, the two as one 3700. Closed they take a quarter of a blow, answered they stand
open for 7 s and take half more than the blow. Nothing takes more than 22 percent of one of them in six seconds, so no great attack skips a
pair. The shard hangs 13 m over the crater while they fight and falls back when the last pair has fallen. A fallen pair heals every fighter by a quarter. With two fighters or more the next pair
comes as soon as the one before has become one. The third pair must fall within 10 s of each other. At 5:30 those that stand take the
Oath and strike faster. Small stragglers keep coming, so there is always somebody to rise by.

### Act 4, THE TITAN (7 minutes)
| Time in act | What happens | What the fighter does | What threatens | Ends when |
|---|---|---|---|---|
| 0:00 to 0:20 | The shard splits along its cracks and stands up as Ombral, 18 m | Runs clear, mounts | Falling slabs (shadows 1.5 s) | It stands |
| 0:20 to 2:40 | Phase 1, THE CROWN: flood pulses over the ground | Fights from the pet's back or the wind columns, breaks crown and shoulders | Tide Pulse, Crown Lances, Grasp, Backhand | Three of those four parts are gone (floor) |
| 2:40 to 5:10 | Phase 2, THE STRINGS: six strings of light tie it to the earth | Opens the Link and sweeps it through each string, breaks forearms and the chest plate | Heart Beam, Shard Rain, Footfall, ground Backhand | All strings cut and the chest plate gone (floor) |
| 5:10 to 6:50 | Phase 3, THE RECALL: it kneels, lifts the heart toward a tear in the sky, clock 100 s | Becomes one, great attack, everything | Recall, Heart Beam, Crown Lances | Heart at zero, or the clock at zero |
| 6:50 | It falls (section 5) or the Heart is gone | | | Chest or loss |

- **Slow:** phase 1 after 3:00: pulses come every 9 s instead of 14. Phase 2 after 3:00: one string grows back every 25 s.
  Phase 3: the clock is the rule. At zero the Heart goes home and the battle is lost (a chest of ash: crystals only, no facet).
- **The moment, "the kneeling" (last string cut):** 0.0 s the last string parts, all six stumps flare. 0.3 s Ombral's weight shifts,
  a groan like a bridge. 0.8 s it tips forward, the camera swings to look up from the ground at the chest coming down. 1.6 s both hands
  hit the earth 14 m apart: a ground wave with a jump sign (jump, or be thrown 6 m and lose 15 percent). 2.0 s dust, then the cracked
  chest plate hangs 5 m over the ground in front of him, the heart's gold light pouring through the cracks onto his face, and the
  music holds one chord. 8 s of free hits before it pushes up.
- **Light, sky, weather:** phase 1 black storm, rain at last, the flood lights the field from below in cyan (90, 220, 230). Phase 2
  the rain stops, the strings are the light: hard white gold lines (255, 230, 170) in darkness. Phase 3 the sky tears open over the
  crown in burning gold and violet, everything is rim lit, ash and sparks rise upward. **Music:** full orchestra of the battle at last:
  phase 1 the riding drum and brass, phase 2 drops to strings that lose one voice with each string cut, phase 3 everything plus the
  choir of the standing anchors, and the tempo follows the clock in the last 20 s.

**As built (Run 9).** Phase 1 ends when its floor is reached and at most one of crown and shoulders is left. Phase 2 begins with four
strings (one more for each lost anchor, one less after each fall). When the last is cut it lies on its hands for 14 s with its heart open,
then it ties itself again, until the chest plate is broken and the floor is reached. Phase 3 is a race of 105 s. What he takes from the
heart pushes the clock back, and **only one being, a great attack or a joined one strikes the heart at full worth**: hands alone are worth
well under half of that, so a race without becoming one is lost. Being one lasts twice as long there. A lost race costs a Second Wind and
begins again nearly half run. Each song that was kept takes 5 percent of the heart.

## 4. The Wardens
Common: health as a guardian of an aerie (first guess 3000 for each body, one body 3500), closed helmets, old bronze over bone stone.
While a pair holds its line, both share damage. Becoming one: the beast leaps into the fighter's back, 0.5 s of light, as the rival does.

### Pair 1: KAERD, Warden of the Shut Gate, and his beast BRALL (Glass)
- **Silhouette:** a broad square man behind a tower shield as tall as he is, and a low wide ram beast with a wall of glass for a brow.
- **Attacks (sign, answer):** Gate Slam, shield raised high for 1.1 s, ring closing on it: perfect guard (cracks a plate), plain guard
  holds but costs most of the stamina. Brall's Charge, a straight lane on the ground 14 m long for 1.0 s: dodge sideways, or perfect
  guard (cracks a plate of Brall). Pane Wall, both plant and a wall of glass 8 m wide slides forward for 0.9 s: jump it.
- **One body, THE SHUT GATE:** 3.4 m, the shield becomes two door leaves on its forearms, ram horns over the helmet. It closes the
  doors (nothing hurts it) and opens them to strike: Door Slam, 1.2 s: perfect guard breaks a leaf. Two leaves gone: it is open.
- **The answer:** a perfect guard cracks the armour. Nothing else does more than a tenth.
- **Taught in ten seconds:** the first hit on a plate rings dull, shows a grey shield sign and the plate flashes its hinge. The first
  Gate Slam is slow (1.6 s) and shows the closing ring with the guard button. One perfect guard: a plate flies off with a bang, the
  body under it glows, and the line reads PERFECT GUARD BREAKS THE GATE. Six small plate pips sit over the pair.

### Pair 2: NHALIA THRENN, Warden of the Long Thread, and her beast SIV (Storm)
- **Silhouette:** a tall thin figure with two long needle blades and a trailing mantle, and a lean long-legged hunter with a whip tail
  and narrow wings, always on opposite sides of you.
- **Attacks:** Stitch, she crosses the field in a straight flash, line shown 0.6 s: dodge, or hit first. Thread Sweep, both run so the
  thread sweeps the ground at knee height, thread turns white for 0.8 s: jump. Siv's Dive from the air, a shadow circle 4 m for 1.0 s:
  dodge out, or guard.
- **One body, THE LONG HUNT OF THRENN:** 3.2 m, winged, the needles become long claws, the thread runs from its right hand up to the
  shard that hangs over the field and heals it (from hand to tail, as first built, it was too short to be seen or cut). It dives and circles.
- **The answer:** cut the thread, with his own Link swept through it or by a dash straight through it. The thread is down 8 s.
  While it holds, they heal (as built: 2 percent of a first tier pair each second) and take a third of the damage.
- **Taught in ten seconds:** damage numbers on them turn green and run backward along the thread as beads of light. The thread's
  middle carries a bright knot with a small cut sign. The pet looks at the knot and whines. The first time his Link is ready the line
  reads CUT THEIR THREAD. A dash through it works for players who have not opened the Link, so nobody is stuck.

### Pair 3 (three or four fighters): ORRUN DASK, Warden of the Low Vault, and his beast MAEL (Void)
- **Silhouette:** a hunched giant with one huge hook arm, and a heavy eyeless crawler with a maw in its chest. One body: THE LOW VAULT.
- **Attacks:** Hook Pull (1.0 s, a dark line to the target: dodge), Vault Drop (jumps, shadow 5 m, 1.2 s: dodge out), Mael's Maw
  (a cone of 8 m pulling in, 1.0 s: guard or hit first).
- **The answer:** bring both to the floor within 6 seconds of each other (as built: 10). One alone stands up again at 60 percent when the other pulls
  it up by the line. Taught by a shared bar with two halves and a ring that starts when the first one drops: DOWN BOTH AT ONCE.

## 5. The Titan: OMBRAL THE HEARTBOUND
- **Silhouette:** a whole body on two legs, 18 m, built like a kneeling statue that stood up: huge shoulders, long forearms that reach
  its knees, a small head sunk between two crown horns, a hollow chest with a door in it. Hunched, never athletic.
- **Materials:** body of raw heart crystal, dark and cloudy, grown in long facets; armour parts of old bronze plate over pale bone
  stone, riveted by Veyari hands long ago; obsidian at the joints.
- **Colours by phase:** phase 1 cracks glow cold cyan (90, 220, 230). Phase 2 white gold (255, 230, 170), the colour of the strings.
  Phase 3 the whole inside burns violet to gold (190, 120, 255) to (255, 190, 90) and the light pulses like a heartbeat, faster with the clock.
- **Health (alone, tier 1, as built):** 40000 in all. Phase 1 ends at 72 percent, phase 2 at 42 percent, the rest is the heart. Damage over
  a floor is thrown away. One blow takes at most 3 percent, one great attack 7.5, and nobody takes more than 16 percent in ten seconds.
  Parts in shares of the whole: horns 5.5 percent each, shoulders 6.5, forearms and knees 5, chest plate 8. A part that still stands lets a
  third of the blow through, a broken one a little more than all of it, the open heart nearly twice.

| Part | Health | What breaking it does |
|---|---|---|
| Crown left, crown right | 2200 each | One horn gone: Crown Lances throws 3 lances, not 5. Both gone: no lances in phase 1 |
| Shoulder left, shoulder right | 2200 each | That arm's Backhand is 0.4 s slower. A broken shoulder is a place to land and strike from |
| Forearm left, forearm right | 2500 each | That hand's Grasp is gone and its ground Backhand reaches 16 m, not 22 m |
| Chest plate | 4000 | The heart lies open. Needed to end phase 2 |
| Knee left, knee right | 1800 each | Any phase: it drops to that knee for 6 s, everything it was doing stops. Each knee once |

| Attack | Sign and how long | Area | Answer | Phase | Opens afterwards |
|---|---|---|---|---|---|
| Tide Pulse | Ground glows from its feet outward, low roar, 2.5 s | Whole ground to 70 m, 1.2 m deep, 4 s | Be on the pet, in the air or in a wind column | 1 | Nothing (it is the rule of the phase) |
| Crown Lances | Thin lines from the horns to each target, 1.2 s | 5 lances, 3 m each | Roll in the air, dodge on the ground | 1, 3 | Crown takes half more for 5 s |
| Grasp | Open hand, ring closing on the palm, 1.3 s | Ball of 5 m round a flyer | Roll away, or hit the palm first (800 in the sign time) | 1 | That forearm for 4 s |
| Backhand | Arm drawn back, cracks of the forearm flare, 1.5 s | Half circle, reach 22 m, in phase 1 at 10 to 16 m height, in phase 2 at 0 to 3 m | Phase 1 dive under or climb over. Phase 2 jump, or stand within 6 m of its feet | 1, 2 | That shoulder for 4 s |
| Footfall | Shadow circle under the lifted foot, 1.0 s | Ring of 9 m round the foot | Jump, or perfect guard (fills the bar) | all | That knee for 3 s |
| Heart Beam | A slit opens in the chest plate, gold light builds, 2.0 s | 40 m long, 4 m wide, sweeps 60 degrees a second for 3 s | One guard for both with the Link held, perfect guard, or stand behind an anchor or a shard stump | 2, 3 | Chest or heart takes half more for 5 s |
| Shard Rain | Crown throws sparks up, eight circles on the ground, 1.8 s | 8 circles of 4 m | Dodge out. Each leaves a stump 3 m high for 20 s that blocks the Heart Beam | 2, 3 | Nothing, but it gives cover |
| Recall | A dark ring at 60 m closes on the centre, deep bell, 2.5 s, then a slam | Pull over 60 m, slam of 14 m | Perfect guard the slam, or dodge out at the last moment. As one he is not pulled | 3 | Perfect guard: heart takes 2.5 times for 6 s |

**One more blow as built, the Crown Flare (phase 1):** whoever hangs still over its head or behind it is answered with a ball of light of 12 m
round the crown, 2.3 s from the sign to the blow. Roll out of it or fly clear. It turns toward him at up to 40 degrees a second.

**Phase 1, the Crown (about 140 s).** Beat 1: it stands, first Tide Pulse with a long sign (4 s the first time) and the line GET OFF
THE GROUND. Beat 2: he circles at crown height, Lances and Grasp alternate every 7 s, Backhand when he is close. Beat 3: first part
breaks, it roars, pulses every 14 s. Beat 4: third part breaks, floor reached, the flood drains. Whoever has no flying pet rides the
wind column of a standing anchor (step in, lifted 16 m in 2 s, glide off it). With no anchor and no flyer: its lowered hand after a
Backhand can be run up (a ramp for 4 s). That is the hard way, on purpose.

**Phase 2, the Strings (about 150 s).** Beat 1: six strings (plus one for each lost anchor) shoot from its wrists, hips and back into
the ground at 25 to 40 m, and the line reads ONLY THE LINK CUTS THEM. Beat 2: he opens the Link and sweeps it through a string (0.6 s
of contact), trade places drags the line across a far one. Hands, bites and the great attack do nothing to a string. Between cuts:
Heart Beam and Shard Rain, and the Bond bar is refilled by good answers, so guarding well is how he gets the next Link. Beat 3: at
half the strings it stamps (Footfall twice). Beat 4: last string, the kneeling, 8 s of free hits on the chest plate. If the plate
still stands, it pushes up onto its knees and fights on with the ground Backhand until the plate breaks.

**Phase 3, the Recall (100 s on the clock).** It kneels upright, arms raised, the heart at 7 m. Kept Anchor Songs fire now (5 percent
each). Beat 1 (100 to 75): first Recall, slow sign. Beat 2 (75 to 40): Heart Beam and Lances between Recalls every 20 s, the right
moment to become one: 24 s as one and the great attack are worth about 7000 of the 12000. Beat 3 (40 to 10): Rally is likely, the
light pulses faster. Without a Master: four perfect guards on Recall give four windows of 2.5 times, which is enough for very good play.

**The last ten seconds and the fall.** From 10 the clock is large in the middle top of the screen and each second is a drum hit. All
other music stops, the tear in the sky widens, ash rushes upward. If the heart breaks: 0.0 s white frame and no sound for 0.6 s. 0.6 s
the heart cracks with one clear bell note, gold light shoots out of every joint. 1.5 s the crown horns drop off first, then the arms
sag, and the body goes dark from the head down. 3.0 s it falls forward slowly, the camera moves behind the fighters so they stand
small before it, and it breaks into slabs on the ground with three heavy impacts. 6.0 s the tear in the sky closes like an eye, the
cloud wall dissolves into the first stars, and one piece of the heart drifts down and becomes the chest. The final blow is shown
again once in slow motion only if it was a great attack or a joined great attack.

## 6. The close calls
- **Down (8 s):** at zero health he falls to one knee and one hand, not flat. The picture loses colour except his pet, enemies'
  signs and the gauntlets. Sound is muffled to his heartbeat and the pet's voice. A ring round him empties over 8 s, and the three
  Second Wind marks at the top show one cracking. The pet jumps over him, stands across his body, guards the front and strikes what comes
  near, with hits a half stronger. Enemies go for the pet first.
- **Winning the kill from the ground:** he can still aim and fire a palm blast from one hand. His pet snaps at whoever comes near once he
  has lain there for three and a half seconds. Any enemy that he, his pet or an ally beats, or 260 damage to a Warden or the Titan (more at
  a higher tier), lifts him: he rises with 45 percent health, a half Bond bar and 2.5 s in which nothing hits him. An ally can also pull him
  up with the use button. Nobody beaten in those eight seconds, or no Second Wind left: he is out. All
  fighters out: the battle is lost. Weak swarmers are sent near him, so there is always somebody to beat. Whoever is out while others still
  stand comes back with the next wave, the next phase of the Titan, a fallen pair or a new act, so nobody only watches for long.
- **Rally:** under a quarter of his health his blows and good answers fill the Bond bar twice as fast, the gauntlets burn brighter,
  a thin gold edge frames the screen and a high pulse joins the music. It ends at 40 percent health.
- **Far ahead** (no Second Wind used, over 70 percent health, an act running 20 percent faster than planned): the director presses.
  One more elite in the next wave, a third sky hunter, Wardens' signs a tenth shorter (never under 0.45 s), the Titan's attacks 1 s closer together.
- **Nearly lost** (no Second Wind left and under half of the health, or under 20 percent health for 7 s): one breath, once in each act, and
  only for whoever still stands. For 5 s no new attack starts and no mouth pours. No health, no bar, no kills given. Never a gift.

## 7. The Echoes and the team
Echoes are old Veyari pairs that the anchors remember, made of light. They call at the beacon (0 to 3). They fight with the hand
moves, can go down, and use the party's Second Winds, never the last one: then they are out and come back by themselves after 25 seconds.
Their pets reuse the built pet bodies with the light material.

| Echo | Family | As light | Gauntlets | Pet | How it fights | Two lines |
|---|---|---|---|---|---|---|
| ASHKA | Ember | Broad, warm amber glass (255, 170, 80), a short cloak of sparks | Heavy, blunt, glowing knuckles | A kiln beast of Hob's build | Stands at an anchor and breaks whatever comes there with slams and ground pounds | "I hold here. Go." / "On your feet. It is not done." |
| VIREL | Storm | Thin, quick, pale blue white (150, 210, 255), hair of light streaming | Slim with long finger blades | A flyer of Skein's build | Hunts the far targets and the flyers with volleys and beams, never stands still | "Mine. The one in the air." / "Now, while it looks at me!" |
| ONN | Void | Tall, still, deep violet with dark core (150, 100, 240) | Large open palms with a dark stone in each | A wyvern of the violet one's build | Pulls crowds together and sets off other fighters' marks | "Together. Strike where I strike." / "The thread. Cut it." |

- **A mark of mine set off by an ally:** always a Fusion (or an Overtone for the same family), worth a fifth more than my own set off,
  and both get Bond bar. A thin line of light flashes between the two of us. Onn looks for this.
- **A Link between two fighters:** two fighters within 12 m who both hold the Link button join their gauntlets with one line up to 20 m
  long. It cuts like his own, cuts Warden threads and Titan strings, and needs no pet on the ground.
- **Two Masters unleashed within three seconds:** their great attacks join into one greater attack, 2.4 times one, and the cap on a
  boss rises from a tenth to 16 percent. It still cannot pass a floor.

| Fighters | Threat marks | Enemies | Titan and Warden health | The new thing |
|---|---|---|---|---|
| 1 | 1 | 1.0 | 1.0, 1.0 | |
| 2 | 2 | 1.25 | 1.7, 1.5 | Two anchors are attacked at once in every wave |
| 3 | 3 | 1.5 | 2.45, 1.95 | The third pair of Wardens comes (Orrun Dask and Mael) |
| 4 | 4 | 1.7 | 3.2, 2.4 | At the end of the race the heart splits in two halves, which two fighters must strike within 6 s of each other |

Anchor health and seal health rise with the enemies' number. Three Second Winds for the whole party at every size. The last one is never spent on
an Echo: it is out and comes back by itself after 25 seconds (or sooner, with the next wave or phase). An Echo also feels every blow
without the measure of the act, because it cannot read one, and the Titan's only two thirds.

**As built (Run 9).** An Echo's plain blows come to about 24 health a second. What the act asks it to strike takes more from it (a seal half
more, a Warden twice, a part of the Titan three times), because those grow with every fighter: an Echo is worth most of a fighter there, and
he stays the one who breaks it. It slips six of ten blows it sees coming, breaks a move off for that, and only one of them cuts strings at a
time. An Echo that only rolls through the Long Thread does not cut it: that answer stays his.

## 8. The Heartshard chest
Each fighter gets a chest of their own with their own rolls. The chest wears the colour of the best thing in it.

| Tier | Loot gauntlets | The best of them, alone: Rare, Epic, Legendary, Mythic in percent | Crystals of each family | Heartglass |
|---|---|---|---|---|
| 1 | 2, with company 3 | 45, 45, 10, 0 | 18 | Facet 1 on the first win |
| 2 | 2, with company 3 | 31, 45, 24, 0 | 28 | Facet 2 |
| 3 | 2, with company 3 | 17, 45, 38, 0 | 38 | Facet 3 |
| 4 | 2, with company 3 | 3, 45, 42, 10 | 48 | Facet 4 |
| 5 | 2, with company 3 | 0, 34, 42, 24 | 58 | Facet 5 |

The other gauntlets are one step plainer. Their level is the tier.

**What a tier changes (as built):** every blow of the battle is 1, 1.15, 1.3, 1.45 and 1.6 times as hard, health is 1, 1.06, 1.12, 1.19 and 1.27
times as much, the swarm is of a tougher kind, anchors hold a quarter more for each tier, and from tier 3 on one more crystal fighter steps out
with every wave. So a higher tier is a harder battle, not a longer one. Each act has its own measure on top: 1.2, 2, 1.4 and 1.5 times in acts 1 to 4
(set with the test player, which then won alone after 17:51 with one of the three Second Winds left).

Two, three and four fighters get 1.25, 1.5 and 1.8 times the crystals, a better chance of the rarer steps (7 percent for each), and one
more loot gauntlet. Each standing anchor at the end adds a tenth more crystals. A won tier opens the next and is saved in one new field.

**The one thing only a Heartfall gives: HEARTGLASS.** The proposal is kept, with one change: the facets sit as five petals round a
small heart on the back of each gauntlet, so the count can be read across a field. Each is cut from the heart of that win.

| Facet | Name | Small real effect |
|---|---|---|
| 1 | First Light | Rally begins at 30 percent health, not 25 |
| 2 | Vigil | The pet stands over him 9 s, not 8 |
| 3 | Long Line | The Link reaches 2 m farther before it warns |
| 4 | High Wind | Carried by the pet a twentieth faster, wind columns lift twice as fast |
| 5 | One Heart | Being one lasts 2 s longer in a fight |

All five: **HEART WHOLE**. The five petals close into one burning heart on each gauntlet, and once in each Heartfall his first fall
costs the party no Second Wind.

## 9. Words on the screen
- **Title cards:** `HEARTFALL` / `Tier 2` then `I  THE FALL`, `II  THE STORM`, `III  THE WARDENS`, `IV  THE TITAN`. Under the fourth, when
  it stands: `OMBRAL THE HEARTBOUND`. Warden cards are name and title only.
- **New things (at most seven words):** `Roll through the ring.` `Break the three seals.` `Hold the anchors.` `The anchor sings. Press
  use.` `An anchor fell. The Titan grows.` `Perfect guard breaks the Gate.` `Cut their thread.` `Down both at once.` `Get off the ground.`
  `Ride the wind.` `Only the Link cuts them.` `Become one. Break the heart.` `Down. Win a kill to rise.` `Rally. Strike now.`
  `Second Wind. Two left.` `One breath.`
- **End page, won:** `THE HEART IS HELD` / `Time 19:42` / `Second Winds left: 1` / `Anchors standing: 2 of 3` / `Best moment: cut the
  Long Thread at 9 percent health` / `Heartglass: facet 2 of 5` / `Next: Tier 3. The Wardens take the Oath sooner.`
- **End page, lost:** `THE HEART WENT HOME` / how far he came / `Closest call:` one line / `Try again at the beacon.`

## 10. List for the artists
Style for all: dark fantasy of grown crystal, obsidian, old bronze and pale bone stone. Strong clean silhouettes. Light only in
cracks, hearts and edges. Never plastic, never neon tubes, never a human face (helmets and masks only). Base colours: obsidian
(18, 16, 24), old bronze (120, 84, 44) with green wear (70, 110, 90), bone stone (214, 204, 184), dark heart crystal (46, 30, 70).

| Thing | Size | Silhouette | Materials and colours | What glows | What breaks off, and the inside | Never |
|---|---|---|---|---|---|---|
| **Ombral, the Titan** | 18 m high, shoulders 9 m wide, forearms 7 m long, head 1.6 m, horns 3 m each, feet 3.5 m long | A statue that stood up: hunched, giant shoulders, small sunk head between two horns, arms to the knees, chest with a door | Body dark heart crystal in long facets. Nine separate armour parts of bronze over bone stone, 0.4 m thick, with rivets the size of a head. Obsidian joints | Cracks between facets, the seams under each armour part, the heart (a faceted ball of 2.2 m behind the chest plate). Colour by phase, section 5 | Each of the nine parts is its own object and breaks into 5 to 8 slabs. Under it: raw bright crystal like a fresh wound, lighter (120, 90, 170), glowing at the edge. Behind the chest plate a hollow with ribs of bone stone holding the heart | A robot, a knight in a suit, a rock man of round boulders, a face with eyes and mouth |
| **Kaerd** | 2.3 m, shield 2.4 x 1.3 m | A square block behind a tower shield, flat topped helmet with one slit | Bronze plates over bone stone, six plates that come off (two chest, two shoulders, shield face, helmet brow). Glass family edge light (170, 235, 255) | Hinges of the plates, the slit, the shield's rim | Plates fly off whole. Under them smooth pale crystal with the light behind it | A medieval knight with heraldry |
| **Brall** | 1.6 m at the shoulder, 3.2 m long | A low ram with a flat wall of glass as brow, 1.8 m wide, short legs | Bone stone hide in slabs, brow of clear thick glass crystal | The inside of the brow, the hooves | Two brow plates. Inside: cracked glass with light | A cute sheep, a real animal's fur |
| **The Shut Gate** (one body) | 3.4 m | Kaerd's block with two door leaves (2.2 x 0.9 m) on the forearms and ram horns round the helmet | As both | The gap between the doors when closed | Each door leaf, in three slabs | Wings, spikes everywhere |
| **Nhalia Threnn** | 2.2 m, very thin, blades 1.5 m | A needle: narrow helmet drawn up to a point, long mantle in strips, two thin blades | Dark bronze wire and obsidian, mantle of thin bone stone scales. Storm light (150, 200, 255) | Blade edges, a line down the helmet, the thread point on her left wrist | Mantle strips tear off as she is hurt | A dancer, bare skin |
| **Siv** | 1.3 m at the shoulder, 3.6 m with tail, wings 3 m span | A lean hunter on long legs, whip tail with a barb, narrow folded wings, no visible eyes | Obsidian body, bronze ribs outside, wing skin of thin crystal | Ribs, tail barb (the thread's other end) | Nothing | A dragon, a dog |
| **The Long Hunt of Threnn** | 3.2 m, wings 6 m span | The needle with wings, claws of 0.8 m, tail of 3 m | As both | Thread from right hand to tail tip, wing veins | Nothing | An angel |
| **Orrun Dask, Mael, the Low Vault** | 2.6 m, crawler 3 m long, one body 3.6 m | A hunchback with one hook arm of 2 m. A flat eyeless crawler with a round maw in its chest | Obsidian and black bronze, Void light (150, 100, 240) | The hook's inside, the maw's throat | The hook tip | Tentacles |
| **The Echoes** (3) | 1.85 m, as the hero's skeleton | The hero's build with a smooth mask of crystal, no features, each with its own outline: Ashka broad with a short cloak, Virel thin with streaming hair of light, Onn tall with wide open hands | One material: clear crystal light with a brighter core and a thin bright edge, colours in section 7. Slightly see through, never solid | All of it softly, gauntlets and heart strongest | When down they dim to an outline | Ghost sheets, holograms with scan lines, faces |
| **The shard** | 28 m high, 11 m at the base, leaning 12 degrees | One great splinter with two smaller ones at its foot, sunk in a crater of 40 m with raised rim | Dark heart crystal, bands of bronze and bone stone grown into it (these are the Titan's armour, folded). Must split along the Titan's outline | Deep cracks in violet and gold, brighter toward the core | It unfolds into the Titan: model the Titan first, then fold it | A gem with clean jewellery cuts |
| **The seals and the dome** | Dome radius 30 m, seals 3 m across | The dome is three thin petals meeting at the top. Each seal is a ring of bronze with a knot of crystal in it | Dome of pale glass light, nearly clear with a slow hex free grain like ice. Seals bronze and bone stone | Seal knots (255, 200, 110), seams of the petals | Seal knots burst, petals fall outward and break on the ground | A bubble shield with hexagons |
| **The anchors** (3) | 9 m high, base 3 m | An obelisk of bone stone with three bronze rings floating round its upper third and a crystal in the tip | Bone stone with carved Veyari lines, bronze rings with green wear | The carved lines fill from the base as it charges, the tip, the rings when it sings (pale gold 255, 225, 160) | Lost: it cracks at the middle, the rings drop, the top third lies beside the stump, all light out | A modern pylon, an antenna |
| **The Heartshard chest** | 1.6 m long, 1.1 m high | A piece of the Titan's heart held by four bronze claws on a bone stone foot, opening like a flower in four shells | Bright heart crystal, bronze, bone stone | The crystal, in the colour of the best thing inside | Opens, never breaks. Inside a hollow of gold light | A wooden box, a treasure chest with a curved lid |
| **Heartglass** | 2.5 cm petals on the gauntlet back | Five narrow petals round a small heart | Clear gold to violet crystal set in bronze | Each facet owned. All five: the heart between them burns | | A badge, a logo |
