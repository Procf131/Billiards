# To do

Roughly in the order that makes sense: each step uses what the one before it built.

## 1. Online play with a friend
- [x] Host and join with an address: same network, a virtual private network, or an open port (7787).
- [ ] **Join codes instead of addresses**, so that it works from any network. Needs the project linked to a Unity account and the package
      `com.unity.services.multiplayer`. In the code it is one new `IMatchLink`.
- [ ] Coming back into a match after the connection broke. Today it ends.
- [ ] Names and a short text chat.

## 2. Trick shot challenges
- [x] 15 levels with a goal and three stars, alone. `Tests/AI/ChallengeTests.cs` replays a solution of each one, so a physics change
      that makes a level impossible fails a test.
- [ ] Against each other: the same level, whoever needs fewer shots.
- [ ] A level editor: place the balls in the game, play the shot once, and it becomes a level.

## 3. Wild balls
- [x] Six special balls in every rack: bomb, iron, magnet, ghost, rubber (House rules > Wild balls).
- [ ] The computer plays wild balls by simulating them, but it never uses them on purpose, for example a bomb to open a cluster.
- [ ] More kinds: golden (worth double), splitter (becomes two), swapper (trades places with the white). They need the rules to know
      about them; the first five did not.
- [ ] Table events between racks: bigger pockets, tilted table, slow cloth, one pocket closed.

## 4. Roguelike run
- [ ] Working title "The Long Night": eight tables in a row, each with a target score and a limited number of shots. Points come from
      the trick scorer that already exists. Between tables pick one of three: a special ball, a cue, a house rule. Lose once and
      the night is over. 20-30 minutes per run, no grinding between runs.

## 5. Sandbox
- [ ] Pick a table and a zone, place balls anywhere, and shoot however you like: no rules, no turns, every help free.
      `TableSimulation.PlaceBall` and the free placing of the white are already there. This is also most of the level editor above.
- [ ] Decide first what a zone is: a different room, or a marked area of the table to practise in.

## 6. Later
- [ ] **Everybody shoots at once**: each player has a cue ball and nobody waits. Fun with friends, but needs its own rules.
- [ ] **Differently shaped tables**: L, hexagon, round, with obstacles. Needs an outline made of a list of corners instead of six
      mirrored cushions.
- [ ] **Over-the-shoulder view**: needs player characters with an aiming pose.
- [ ] **Things to do while waiting**, with a first-person controller: walk around, darts, jukebox, arcade machine.
- [ ] **Career**: opponents with their own style and table (the bank-shot wizard, the speed demon).

## What other games do (looked up on 1 January 2027, Steam store pages)
| Game | Idea worth learning from |
|---|---|
| [Ultrapool](https://store.steampowered.com/app/4195110/Ultrapool/), Aug 2026, 510 reviews | "Pool version of Balatro": a rack of odd balls, buy and improve them between 10 rounds |
| [Rack and Slay](https://store.steampowered.com/app/2311990/Rack_and_Slay/), 2024, 523 reviews | You are the cue ball in a dungeon; 100+ items that stack; 20-30 minutes, no grind |
| [Pool Shark](https://store.steampowered.com/app/4959800/Pool_Shark/), Sep 2026, free | 8-ball money matches with cards, chalk and cues, plus online 1v1. The closest to this game |
| [Pool 2](https://store.steampowered.com/app/2601390/Pool_2/), 2024 | Everybody shoots at the same time, matches of 2-3 minutes, ten odd tables |
| [Pool Ball Battle Royale](https://store.steampowered.com/app/2193040/), Sep 2026 | Potting a power-up ball gives you its ability |
| [8 Ball Kings](https://store.steampowered.com/app/3560410/), 2025 | Career against opponents with their own style and hall |
| [Pool Party](https://store.steampowered.com/app/1777790/), 2024 | Brawl and sports modes with pool balls |

## Known limits of the physics
- [ ] Push shots where the tip stays on the ball.
- [ ] Realistic cueing, full power across an empty table: the cue ball hops over the far rail in about one of four shots. Breaks are
      not affected (0 of 144).

## Known limits of the picture
- [ ] The bridge hand is the heaviest model (95,000 triangles, five poses). `Cell` in `Editor/Models/HandArt.cs` makes it lighter.
- [ ] Bar stools and lamps in the background are very simple shapes.

## Code
- [ ] `GameController` has about 520 lines. The next thing to move out is buying help and the trick cards.
