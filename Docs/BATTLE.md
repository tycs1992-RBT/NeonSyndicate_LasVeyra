# The crystal battle

How a fight works since Whole Game Run 3 (2026-12-24). The buttons are in `Docs/CONTROLS.md`, the lessons in Pause > MOVES.
Everything here is on by default in New Game and in Free Roam.

## 1. Two gauntlets

- Malik always wears two crystal gauntlets. The right arm is the main hand, the left arm the off hand. They glow at rest, grow
  in a fight and shrink to the roots of the crystal while a gun is out or he drives. They replace bare fists; the weapon id
  `Fists` is the gauntlets now.
- Each gauntlet holds one form. There are twelve forms, three for each crystal family (`ArmKind`, rules in `GauntletRules`):
  the family of a form is its number modulo 4.

| Family | Forms | Leaves the mark |
|---|---|---|
| Ember | Blade, claws, maul | Kindled |
| Storm | Cannon, whip, spear | Stormlit |
| Void | Fist, scythe, hook | Unmoored |
| Glass | Shield, bow, fans | Glassbound |

- **Main hand:** a light chain, a heavy ending for each count of light hits, a charged hit, a launcher, an air hit and a
  plunge, a dash hit. Every form has its own table (`GauntletMoves`).
- **Far move** (guard button held, then attack): every form can hit at range or close the gap. It is never refused; without
  crystal energy it lands with 55 percent.
- **Off hand:** guards on the guard button (a Glass form guards for 40 percent less) and has one special (`SpecialRules`).
- **Swap:** main and off hand change places with a small burst, also in the middle of a chain. The chain goes on.

## 2. Marks, set offs, Fusions

- Hits of the main hand fill a mark: three small crystals over the enemy (`MarkRules`: light 1, heavy 2, three make a mark).
- A mark waits to be set off by another crystal: the special of the off hand, the first hit after a swap (3 seconds), a power,
  the pet or a gun. Another family makes a Fusion, the same family an Overtone (25 percent more).
- After a set off that enemy takes no new mark for 5 seconds, and the player waits at least 2.5 seconds between two of his own.
  That keeps a Fusion at about every third exchange.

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
| X Clash | Hold the heavy attack into a great blow | Both push: press attack. The winner staggers the loser (elites, champions, bosses) |

- **The wheel of four:** Ember beats Glass, Glass beats Storm, Storm beats Void, Void beats Ember. The better family breaks
  wards and balance much faster, the worse one much slower. A small arrow beside the enemy's crystal shows which it is.
- **Wards:** bullets do 12 percent against a ward and 40 percent against a crystal fighter. A broken ward leaves him open.
- **Bond:** good answers fill the Bond bar fast, a hit drains it.
- **How long they last** (measured with the test bot, `Builds/LookTools/run3/xchg.cs`): ordinary 3 to 9 seconds, an elite about
  16, a champion about 38 for the bot, which hits more often than a person does.

## Where the code is

| What | Files |
|---|---|
| Pure rules | `Combat/Battle/GauntletRules`, `GauntletMoves`, `MarkRules`, `SpecialRules`, `QuickPowerRules` |
| Who owns what, main and off hand, mastery | `Gameplay/Arms/Gauntlets` (saved in `CrystalWarSave.Battle`, see `BattleSave`) |
| Moves on the body | `Characters/PlayerCombat.Gauntlet`, `Gameplay/Arms/ArmWeapons.*` |
| Buttons | `Core/Act.Battle` |
| Marks | `Combat/Battle/GauntletMarks`, `Combat/ResonanceSystem.Battle` |
| Crystal fighters: rules, wards, bolts, clash | `Combat/Battle/CrewRules`, `CrewWard`, `CrewBattle`, `AI/NpcController.Crystal` |
| The five answers and their signs | `Characters/PlayerCombat.Answers`, `UI/Hud.Answers` |
| Events other systems hear | `Combat/Battle/BattleHooks` (hit, swapped, answered, set off, pet tag, bond form) |
| The arms themselves | `Core/Look/LookArms`, `LookArmRules`, `LookArmFx` |
| Tests | `GauntletBattleTests`, `CrewRulesTests`, `LookArmTests` |
