# Together: a game for up to four (plan from 1 January 2027)

This page is the plan for Run 9 to Run 17 (owner order of 1 January 2027). It takes the place of the run list in `Docs/BOND.md`
from Run 9 on. Read `Docs/BUILD_02I_MULTIPLAYER_BOUNDARY.md` with it: that page says what a server must decide later.

## 1. Where this goes

- Sessions of up to four players. One of them hosts on their own PC and friends join with a code.
- Every player brings their own hero, pets and loot. The world and its story belong to the host.
- No big shared server world.
- The game becomes one in which up to four players fight great battles together, and later against each other.

## 2. The runs

| Run | What it brings |
|---|---|
| 9 | **Heartfall**, the battle of about twenty minutes, alone and with Echoes (`Docs/HEARTFALL.md`). Built on 1 and 2 January 2027. |
| 10 | The war for the lands: one war map of fourteen crystal lands, attacks of the Veil on towns, taking and holding land, calling a horde. |
| 11 | Shelter or Throne: keeping the law or breaking it, a Price on the head of whoever breaks it, towns that grow, which side rules the map. |
| 12 | Two players in one Heartfall over the network, as a proof before anything else is built on it. |
| 13 | Co-op whole: four players, everything of a fight the same for all, getting each other up, a player leaving. |
| 14 | Players against players: duels and two against two in the Proving Ring with even strength, an evening with two Houses in one world, and the Rival Heartfall, two teams in one battle for one shard. |
| 15 | The chase: the twelve Aspect Orbs and their Concords as rewards, the other Engines, ten tiers, conditions that change, three more Titans. |
| 16 | One map for everybody: a weekly tally of both sides, and raids on copies of other players' towns. |
| 17 | The Rite of the Crown, a new player's first hours, and a version ready for a store page. |

There is no networking before Run 12.

## 3. Rules for the code from Run 9 on

These hold for every line of a battle, so that Runs 10 and 12 can use it as it is.

1. **It never asks for "the player".** It asks for the fighters of this battle (`BattleParty`). A fighter is somebody with a body, a
   place, health, a pet and a state (up, down, out). Today one of them is the person at the keyboard and the others are Echoes. Later
   some of them sit at other PCs.
2. **The book decides, the views show.** What the battle is (act, clocks, anchors, Second Winds, gates of the Titan, chests) lives in
   one plain class without the engine, `HeartfallBook`. Everything that happens comes in as a request ("fighter 2 hit part 5 for 120")
   and the book says what it means. Bodies, light, sound and words only show what the book says. They never change it.
3. **Seeded dice.** Every choice of the battle (which anchor, which attack, what lies in the chest) is drawn from one seed and a
   counter, so that two PCs with the same book come to the same result.
4. **The place is a setting** (`BattleSite`: centre, radius, direction, ground). Nothing of the battle knows where it stands. Run 10
   starts the same battle at a town.
5. **Numbers for one to four fighters stand in one rules class with tests** (`HeartfallRules`).
6. **Rewards are paid once for each fighter and by a token**, never by "whoever opens the chest".

## 4. Where the battle of Run 9 lives (for Runs 10 and 12)
Everything stands in `Scripts/Runtime/Gameplay/Heartfall`.

| What | File |
|---|---|
| Start a battle anywhere: `HeartfallSystem.Instance.Call(tier, echoes, BattleSite.Around(centre, facing, name))`. `WhyNot()` says why it cannot be now. | `HeartfallSystem.cs`, `BattleSite.cs` |
| The book: who stands, acts, waves, parts, Second Winds, one seed. No engine, every change is a method, every event a word (`HeartNews`). This is what Run 12 sends over the network. | `HeartfallBook*.cs` |
| All numbers for tiers and for one to four fighters, with tests | `HeartfallRules.cs`, `EchoRules.cs`, `WardenRules.cs` |
| A fighter of the battle, whoever plays them: the hero, an Echo, later a friend. A new kind of fighter is a new class here. | `BattleFighter.cs`, `BattleParty.cs`, `EchoFighter.cs` |
| `MyBody()` is the one door to the hero of this PC (camera, rumble, screen). A test fails when other battle code asks for the player. | `HeartfallSystem.cs` |
| What fighters do together: shared Fusions, the Link between two gauntlets, two great attacks that join | `HeartTeam.cs` |
| The chest of each fighter and what a save keeps | `HeartfallSystem.Pay.cs`, `HeartChest.cs`, `HeartfallSave.cs` |
| The test player that fights a whole battle with pretend keys: `-heartWalk <folder> -heartOrders "tier=1 echoes=3 plan=good"` | `QA/HeartWalk*.cs` |

What Run 10 should know: the battle has only been played on tier 1 and near home, never at a town. Alone it took the test player 17:51,
with three Echoes about 20 minutes (in two parts). Act 1 is the shortest: 1:47 alone, 46 seconds with three Echoes. An Echo never takes the
last Second Wind and comes back by itself after 25 seconds (`HeartfallRules.EchoOutSeconds`).

Not ready for a second real player yet: enemies and the swarm run on one PC only, and damage is counted where it is struck. That is the
work of Run 12 (see `Docs/BUILD_02I_MULTIPLAYER_BOUNDARY.md`).
