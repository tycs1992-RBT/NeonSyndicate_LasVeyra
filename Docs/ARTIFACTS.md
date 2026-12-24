# The twelve Artifacts

How the Artifacts work (sprint F3, 2026-12-24). The code compiles and its rules are covered by tests that run without Unity.
Nobody has played it yet: section 6 says what to look at first. Their models and the round hall are in `ArtifactLook` and
`Reliquary`. The fight they change is in `Docs/BATTLE.md`, the breaches in `Docs/HORDES.md`.

(The ten Echo Relics are something else: small finds in the streets that give gear.)

## 1. What the player meets

- Twelve Artifacts exist. He keeps every one he gets and wears **one**. It cannot be changed in a fight.
- **Getting one** puts its name and its line on the screen. The very first one is worn at once, and the line says where to change it.
- **Pause > GAUNTLETS:** the ARTIFACT socket is the strip under the core. It shows the one he wears and what it does. R (X on a
  controller) opens the shelf with all twelve: arrows or D-pad choose, Enter or A wears or takes off, Esc or B goes back. One he has
  not found stays dark. It says where it is said to lie, or how far he is.
- **At home, in the Reliquary:** within 2.2 m of a plinth a plate shows the name and the line, and E (Y) wears it. An empty plinth
  says where its Artifact is said to lie. The spark on the newest goes out once he has stood before it.
- **On his arm:** the small one floats behind the wrist of his main hand (about 8 cm). It swells and lights up when it does something.

## 2. The twelve

| No | Name | What it does | How he gets it |
|---|---|---|---|
| 0 | Kiln Heart | Every 3rd heavy blow (heavy, charged, launcher) bursts: fire 4 m around the one it hit, 40 percent of the blow, 1 point of an Ember mark | Cinderthroat Kiln |
| 1 | Choir Lens | A caught bolt flies home for 150 percent of its damage (14 at least, 90 at most, before his powers' bonus) | Hanging Choir |
| 2 | Tide Knot | A Slip pulls every foe within 7 m by 3 m to where he stood before it. They stop 1.4 m from the spot | Tidegrave |
| 3 | Stormcage Key | The first blow after a swap leaps on to 3 more within 8 m for 50 percent. The burst of the swap itself does not count | Stormcage Spire |
| 4 | Rime Mirror | A parried foe stands in glass for 2.5 s and takes 30 percent more, at most every 8 s. A boss is not held, but takes more | Rimehollow |
| 5 | Veil Compass | A Fusion leaves a tear for 3 s: foes within 4 m of it take 25 percent more. Hidden things within 40 m show on the map for 25 s | Veilwell |
| 6 | Brannoch's Knuckle | A won Clash gives 35 percent of the Bond bar (a pet must be out) | 6 gold medals in the Proving Ring |
| 7 | Horde Crown | Each kill within 4 s of the last: 4 percent more damage, up to 40. A blow ends the row; a swarmer's bite takes 2 kills off it | First won breach of tier 3 or more |
| 8 | Reader's Eye | The stone of what a foe fears stands over it up to 120 m, also before a fight. The better family breaks wards 20 percent faster | All 14 steles read |
| 9 | Harvest Sickle | Nodes and breach waves give 1 crystal more. A foe that falls to a Fusion drops 1 crystal, at most 6 a minute | 40 crystal nodes cut |
| 10 | Deepcoil Scale | The pet's tag move rests 30 percent less, stepping into the partner rests 10 s less (never under 8 s) | Behind a cracked wall near the stair to the Underheart |
| 11 | Keepbreaker Sigil | The far move keeps its full strength without energy (else 55 percent). A far kill gives 5 energy, 3 kills in a second at most | 4 keeps held |

Rules they share with the traits of loot gauntlets: what an Artifact deals fills no mark by itself (only Kiln Heart adds its one
point), sets no mark off, and a kill it makes starts no second throw (`RelicMods.Striking`). The gap of 2.5 s between two set offs
stays as it is.

## 3. How they are earned

The six of the hidden places and the Deepcoil Scale are handed over by whoever takes them from their pedestal:
`Artifacts.Grant(id)`. It is safe to call twice, the second call does nothing.

The other five come by themselves. `Artifacts.Earn` looks twice a second, never in a fight or a breach, and hands over one at a
time: medals from `BattleSave.TrialMedal`, breaches from `HordeSave.WinsByTier`, keeps from the war's book. Steles and nodes
belong to the hidden places, which say their whole number at load and whenever it changes:
`Artifacts.Told("Steles", n)` and `Artifacts.Told("NodesCut", n)`.

## 4. What other systems read

| What | Read by |
|---|---|
| `RelicMods.WardEdge` | `GauntletRules.WardFactor`, only when his family is the better one |
| `RelicMods.SeesFears` | `Hud.Answers` |
| `RelicMods.TagRest`, `StepSooner` | `BondSystem.TagWait`, `BondSystem.StepIn` |
| `RelicMods.FarFree` | `ArmWeapons.PayFar`, and how far bow and storm lance can be charged |
| `RelicMods.MoreCrystals` | `HordeSystem.PayWave`; whoever pays for a crystal node adds it too |
| `RelicMods.Worth` | `LootGauntlets.FightWorth`: the Horde Crown sits beside Reaper and Tide Caller |
| `ArtifactEffects.HitFactor(who)` | `CharacterHealth`: glass of the Mirror, tear of the Compass |
| `ArtifactEffects.Instance.Dot(at, colour)` | Whoever hides things adds them to both maps in `ShowHidden` (finds of the city do so already) |

Saved in `BattleSave`: `Artifacts` (a bit for each), `Artifact` (worn, -1 for none), `ArtifactNew` (the newest he has not looked at).

## 5. Trying it out

F2 > Artifacts, or one line of code each. Every call answers with words and writes a console line that starts with `[ARTIFACT]`.

| Call | What it does |
|---|---|
| `Artifacts.DebugGrant(id)` | Gives one as if he had taken it; -1 gives all twelve without the lines on the screen |
| `Artifacts.DebugWear(id)` | Puts one on, also in a fight, and gives it first; -1 takes it off |
| `Artifacts.DebugFire(id)` | Does its effect once on the nearest enemy within 25 m. 8, 10 and 11 only change numbers: they are on for 10 s |
| `Artifacts.DebugState()` | What he owns and wears, how far he is with the earned ones, every number that is on now |
| `Artifacts.DebugClear()` | Takes all of them away. What he has earned comes back by itself |
| `GauntletsPage.OpenArtifacts()` | Opens the shelf in the pause menu |
| `Reliquary.DebugFill(n)` | Fills the hall with the first n (only the look, nothing is owned) |

## 6. What to look at first (nothing of this was seen yet)

1. F2 > Artifacts > Give all twelve, then Pause > GAUNTLETS: does the strip under the core read well, are the powers below it still
   easy to read (each row is about 8 pixels lower than before), does R open the shelf and Esc close only the shelf?
2. With a controller: X, D-pad, A, B on the same page.
3. In the Reliquary: plate and prompt at a full and at an empty plinth, and E or Y wears it.
4. The small one behind the right wrist: is it large enough, does it touch the gauntlet of any form?
5. Fire each of the twelve on a crew: is it clear what happened and who did it? Too much or too little light?
6. Horde Crown in a breach: the number under the count of hits must not cover anything.

## Where the code is

| What | Files |
|---|---|
| Rules, words, numbers (free of the engine) | `Gameplay/Relics/ArtifactRules`, `RelicMods` |
| Owning, wearing, earning | `Gameplay/Relics/Artifacts`, `.Earn`, `.Debug` |
| The effects | `Gameplay/Relics/ArtifactEffects`, `.Blows`, `.Answers`, `.Hidden`, `.Debug`; `Gameplay/Arms/ArmWeapons.Artifact` |
| The small one on his arm, the plinths, the row of the Crown | `ArtifactEffects.Charm`, `ArtifactEffects.Hall` |
| The page | `UI/GauntletsPage.Artifact`, `UI/ArtifactShelfLayout`, `UI/GauntletsPageLayout` |
| Tests | `ArtifactTests` |
