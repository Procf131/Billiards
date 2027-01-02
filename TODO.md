# To do

Roughly in the order that makes sense: each step uses what the one before it built.

## First next time: from playing v0.17 (written, 2 January 2027)
**Quick ones**
- [ ] **Miscue sounds made by the owner**: two sounds in one file, `Miscues.wav`. Cut them apart and offer them as the choices instead of the current three.
- [ ] Main menu, "House rules" and "Extras": room between the text and the edge of the row (padding left and right), because the hover colour shows
      how the words stick to both ends.
- [ ] Custom: "You set everything yourself, under House rules below." must go away while the House rules page is open (`MenuText.cs`).
- [ ] The prompts at the top (Take the white, Pull back to shoot...) are pushed to the right by the sandbox panel. Always centre them on the screen.
- [ ] Bought help (Long lines, Trick play...) lies over Power / Backspin / Topspin... at the bottom left. Give each a place of its own.
- [ ] A foul and a potted ball in one message: same font, same line (the foul is bold, the rest is not).

**Less clutter**
- [ ] Sandbox panel: smaller and more to the side. The kinds of wild balls in a drop-down instead of a row.
- [ ] A key that hides most of the interface.
- [ ] Key hints: show walking, bending and the like only until the player has used them a few times. Keep the useful ones. Holding the left button
      speeds up the rolling balls, but that hint is gone after six shots, and then nobody finds it: decide which hints stay.

**Sandbox**
- [ ] Click a ball **on the table** to turn it into a wild ball, not only its picture in the panel.

**Turns and time**
- [ ] With "Walk there", after the computer's turn the game sometimes puts the player behind the white, aimed at a ball. Not reproduced every time, try:
      (a) watching the computer from the cue view instead of standing, because `StandBesideTable` then begins behind the white and faces the next
      legal ball; (b) Ctrl pressed during the computer's shot, which is remembered (`WantsToCue`). Wanted: stay where you are, aim when you want to.
- [ ] Time limits as an option for serious matches: seconds per shot, or a clock per player, so that nobody can win by not playing. Off by default.
- [ ] Walking: a click ("Aim where you look") and Ctrl ("To the cue") do nearly the same. Keep both only if the difference is clear: the click aims at
      the exact spot, Ctrl goes down along the view.

**Opponents**
- [ ] Difficulty for the computer, to be discussed: Beginner misses simple shots, Advanced is a regular player who rarely makes hard ones, Pro clears
      the table when it is easy, Trick shooter makes crazy shots but is not good at everything else.
- [ ] A real model for the other player (arm and cue are already there).

**To explain better**
- [ ] Safety when only the eight is called: it is for potting a ball of your own on purpose and still passing the turn. Otherwise it changes nothing, so
      maybe hide the key until it matters.

## Next: from playing v0.16 (written, 2 January 2027)
**Basic display settings** (a tab "Display" in the settings)
- [ ] Window mode: full screen, borderless, window. Which monitor. Resolution.
- [ ] Refresh rate or a frame limit, and VSync.
- [ ] Graphics quality: low, medium, high (shadows, reflections, edge smoothing), so that it runs on weaker computers.

**Bugs**
- [ ] High hand with a raised cue: the cue goes through the thumb (screenshot, cue over a ball). `HandPlacement` may lift the cue only so far, and the
      steep hand is made for 46 degrees: check every angle from 20 to 50 for cue against thumb, not only for the height.
- [ ] The row of bought help lies over the values of the bridge hand (power, backspin...) at the bottom left.

**Extra realistic: no teleporting at the cue either** (an option of its own, or part of "Walk there")
- [ ] At the cue the player can turn all the way around the white, and standing up then puts them on the other side of the table. Allow only as much
      turning as the body could reach from where it stands (lean over a little, then stop). For more: stand up, walk there, Ctrl again.
      `StanceJudge.ReachStrain` already knows how far a place is from the table edge; what is missing is where the player stands (`Walker.Position`).
- [ ] Reach counts from where the player stands, not from the best place at the table. Close: the hand. Further: the rest (the long stick with the
      holder). From the far short side: not at all, walk around first. Today a ball at the other end is played with the hand.

**Visual rework**
- [ ] One look for everything first: a few pictures as a goal, then room, table, light and balls one after the other.
- [ ] Effects: potting, hard hits, chalk dust, the wild balls (bomb, magnet, ghost), winning a rack.
- [ ] Interface: same spacing and sizes everywhere, calmer prompts at the top.

**Sound**
- [ ] A miscue from a real recording. There is none for free on freesound.org: record about ten of them with a phone at a pool table.

**Done in v0.17**
- [x] Settings: one line per setting, in the tabs Camera, Cue, Sound and Look. The Esc hint sits quietly at the edge of its button.
- [x] The message about potted balls shows them.
- [x] Sandbox: the player picks which ball is a bomb, a magnet..., nothing is random unless asked for. Help is free there.

## From playing v0.15 (recording of 1 January 2027, 23:37, 12 minutes, in English)
- [x] 5:31, 6:06, 7:15, 9:17, 10:10 **The view teleports.** After a shot you stand where you played from and walk to the white yourself
      (extra "After a shot: Walk there", agreed by both players). Ctrl goes down to the cue from where you stand and look.
- [x] 8:45, 10:25 Ctrl in the middle of a shot looked into the air. Now it waits until the balls rest.
- [x] 4:46 Going back to the table always means the view down the cue, never the one from above.
- [x] 4:03 The V key did nothing useful while walking. It shows the table from above and brings you back to the same spot.
- [x] 0:20 High jump shot: one finger inside the table, others over it. 0:39 Nails sit too far back.
- [x] 1:11 The miscue sounds like two balls knocking together. It should sound like hollow wood.
- [x] 11:07 Extras in the sandbox.
- [ ] 2:38 While the view glides to the cue, the hand and arm look cut off: the arm should belong to a body, or fade in late.
- [ ] 5:00 A setting for the view you start in, if going back to the cue turns out to be annoying.

## Next round: from playing v0.10 (recording of 1 January 2027, 21:11, 20 minutes, in English)
**Hands: shape from the reel "Best Bridges For These Situations" by Cal B (Instagram DhdllZSBuci),** measured with a hand tracker (MediaPipe). The
same tracker judges ours: it finds the joints of the open, high and rail hand about 12-14 mm from where they are. It does **not** recognise the
closed one (nor the real one in the reel), so that one needs a human eye. Steep cues: measured on the jump and masse videos by Dr. Dave (hand on
spread, nearly straight fingers) and by Florian Kohler (open hand in the air, palm up).
- [x] 1:13, 3:19, 7:00 Fingers point **forward along the cue**, nearly straight, one or two finger widths apart. Ours fan out to the left by up to
      54 degrees and curl, so it looks like a spider. (`dirs` and `reach` in `Tools/hand_poses.py`)
- [x] 15:26 Closed: the index finger lies **tight around the cue** and touches the thumb. Ours leaves a big ring of air.
- [x] 0:40, 9:28 Fingernails are on top and visible. Ours are turned to the side.
- [x] The back of the hand is long, flat and broad, with the wrist in the picture. High is the same hand with the knuckles raised.
- [x] 13:05, 13:35 Steep cue: the thumb is a stub and the cue doesn't lie on it. Above about 45 degrees the hand needs another hold.
- [x] 11:07 The open hand should not cost so much power.

**Sound**
- [x] 10:41, 13:58, 14:26 A ball that **lands** still sounds like a drum: 75-90% bass, like the cushions before. (`ball_land`, still generated)
- [x] Miscues sound like a drum or a tennis racket. Three new ones to choose from, with the tone of four real miscues (1.8-3.3 kHz, no bass).
- [ ] 9:02 More hit sounds to choose from. Liked: cue on ball, ball on ball (17:57). Cushions are fine (18:27).

**Walking**
- [x] 4:44, 5:08 Feels like a giant: the view starts tilted 30 degrees down. Start looking straight ahead, and make the height adjustable.
- [x] 6:03 The player can walk into the table. Stop at its edge; leaning over it only while bending down.
- [x] 5:25 Bending is an elevator. Lean forward towards the table instead.
- [ ] 6:09 In first person no top view, except as an option for placing the white. Looking from above with Tab is still possible.
- [x] 7:43, 16:03, 17:22 Ball in hand in first person: no jump to the top view. The white is in your hand, you walk, look at a spot and put it down.
- [ ] 5:44, 14:55 See the other player walk and shoot, and watch through their eyes. Needs a character, so this is the next big step.

**Extras**
- [x] Put the white down without going to the cue, and take it again. Move any ball, as an extra for matches with friends.
- [ ] Ideas: take a ball while the other player is at the table (needs the order of decisions to be safe online).

**When there is a version to keep**
- [ ] A guide for rebuilding the game alone: in which order, what each part teaches, and how code, models and online play are made.

## 00. From playing alone (recording of 1 January 2027, 18:48, 22 minutes, in English)
Everything here is built. What still needs a human: **do the hands look right, and which hit sound is best?** Both can't be tested by a
program. If the hands still look wrong, the next step is a ready-made hand model with bones, not another round of numbers.

**1. Hands (the biggest complaint in BOTH recordings)**
- [x] 3:19, 4:45, 14:48, 18:17 Every shape looks wrong: fingers too long, closed bridge silly, "alien fingers".
- [x] 6:57, 9:02, 11:58 The hand hangs in the air at the rail. It is attached to the cue instead of standing on the table: fingertips have to touch
      wood or cloth, like a tent (`HandPlacement` ignores the height of the rail, `BridgeHandView` hangs the hand on the cue).
- [x] 3:28, 16:01 Cue and fingers go through each other; with the view turned all the way to the side it gets worse.
- [x] 17:35 No hand at all with relaxed cueing.

**2. Bridges have to mean something**
- [x] 5:34 "High bridge" looks and works like the rail bridge there. Only offer a choice where there is one.
- [x] 6:05, 10:00 No wobble on a hand that lies firmly. Only on fingertips, at full stretch or with a steep cue.
- [x] 9:35, 13:10 Show what each one does in numbers (spin, power, steadiness). Today the closed one is simply always best.

**3. Sounds**
- [x] 2:51, 11:09, 14:12 Cue and cushion still sound like a drum. Softer, and a few versions to choose from. Cushions are still generated.

**4. Small things**
- [x] 8:01 Call the ball as well as the pocket, also for combinations (green hits yellow, yellow drops), like ShootersPool.
- [x] 7:42 The table feels tiny: it is a 7-foot one. Offer 9 feet.
- [x] 2:38 The guide while playing, not only in the menus. 1:19 More detail in the menu explanations.
- [x] 0:13 The shade of the menu does not reach far enough, text sticks out. 0:28 Balls flicker in the menu.
- [x] 0:30 "8-ball, 9-ball and snooker" under the logo is useless. 0:45 The table in the menu should change with the game.
- [x] 9:14, 9:23 "What is safety?" is still not clear.

**5. Next big ones**
- [x] 14:20 **Sandbox**: place balls, try every spin and angle, and use it to test the game.
- [x] 15:25, 18:37, 19:15, 20:55 **First-person controller**: walk around the table and look from behind any ball, then come back to the shot.
- [x] 14:52 Learn trick shots: pick a ball, and the help shows how it could go.
- [ ] The sandbox only has the two pool tables. Snooker needs its own balls in the panel. A "zone" is not decided yet.
- [ ] Walking: the other player sees nobody walk. Sitting down on a stool to watch would be a small next step.

## 0. From the first match with a friend (recording of 1 January 2027, 36 minutes)
Times are minutes in the recording. Played with the version before the guide and the arching hand.

**Annoying, and small to fix**
- [x] 3:52, 18:33, 18:50 The hand vanishes at the rail. It is switched off together with the cue when that fades (`BridgeHandView`, CueVisibility).
- [x] 3:05, 11:09 Balls fly off the table too easily. A cue that the rail forces up makes a hard shot hop, although nobody wanted a jump.
- [x] 24:22, 26:36 Every hand except the closed one shakes too much. Calm it down a lot, and add a switch. (`CueSway`, `StanceJudge.LimitsOf`)
- [x] 10:11 No frame limit (vSyncCount is 0): 270 frames per second and a graphics card at 100%, also in the menu. Add a limit and a counter for
      frames and ping.
- [x] 23:44, 27:09 Nobody notices which ball dropped, or why. Say it: "Yellow 1 potted", "pulled in by the magnet".
- [x] 36:05 "The connection was lost" although the friend left on purpose. Say goodbye before closing.
- [x] 14:24 In Fast, a soft shot starts slowly and then speeds up. Keep one speed for the whole shot.
- [x] 2:49, 6:58 Thumb and index finger still bend strangely.

**Bigger**
- [ ] 12:24, 14:44, 15:06, 30:17 Trick play: find really crazy paths, and find something far more often. (Picking the ball works: call it first.)
- [ ] 25:30 More special balls than normal ones if you like: a setting for how many.
- [ ] 17:16 The host changes the mode without a new code. (House rules of a custom match can change while it runs: pause menu.)
- [ ] 27:40 Help for each player separately, for example lines only for the beginner.
- [x] 8:50 Recorded sounds instead of generated ones. Only ball on ball is good as it is.
- [ ] 11:24 The HUD is fine but has no style of its own. 15:36 Light and camera movement look generated too: pick one art style (comic?) and
      build light, colours, HUD and camera around it.

**Ideas**
- [ ] 9:34 Random events that nobody expects: a tiger shows up and every ball rolls into a pocket.
- [ ] 9:45 A mode where the eight on the break sets off something big.
- [ ] 5:58, 17:45 Something to do while the other one plays: walk around, darts, or look through their eyes.

**Liked, don't touch:** the dots on the cushions (14:02), ball on ball (8:58), the magnet (21:05), cameras to choose from (23:16), fast forward (17:54).

## 1. Online play with a friend
- [x] Host and join with an address: same network, a virtual private network, or an open port (7787).
- [x] Join codes through Unity's servers, so that it works from any network.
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
- [x] Place balls anywhere and shoot however you like: no rules, no turns, free trick cards, and every shot again from the same position.
- [ ] Save a position under a name. This is also most of the level editor above.
- [ ] Decide what a zone is: a different room, or a marked area of the table to practise in.

## 6. Later
- [ ] **Everybody shoots at once**: each player has a cue ball and nobody waits. Fun with friends, but needs its own rules.
- [ ] **Differently shaped tables**: L, hexagon, round, with obstacles. Needs an outline made of a list of corners instead of six
      mirrored cushions.
- [ ] **Over-the-shoulder view**: needs player characters with an aiming pose.
- [ ] **Things to do while waiting**: walking around works (`Game/Walker.cs`), so next darts, a jukebox or an arcade machine.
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
- [ ] The bridge hand is the heaviest model (about 95,000 triangles, six poses). `Cell` in `Editor/Models/HandArt.cs` makes it lighter.
- [ ] Bar stools and lamps in the background are very simple shapes.

## Code
- [ ] `GameController` has about 850 lines, which is too much. Move out first: buying help and the trick cards, then walking and the sandbox.
