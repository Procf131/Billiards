# To do

Ideas for later, roughly from cheap to expensive. Each one says what it needs, so the size is clear before starting.

## Fun around the table
- [ ] **Differently shaped tables** (L, hexagon, round, with obstacles). The simulation, the aim line and the 3D model already
      read the outline from `TableGeometry`. Needs: an outline built from a list of corners instead of six mirrored cushions,
      and ball-in-hand limits that follow it.
- [ ] **Easter eggs**, for example a one-shot like the "Chinese tiger" clips: a hidden rack that a single perfect shot clears.
      Needs: a fixed rack, a search for a strike that works, and a secret way to start it.
- [ ] **Trick shot challenges**: set layouts with a goal and three stars. Needs: layouts saved as data and a small select screen.
      Trick points and the trick spotter already exist and can be reused.

## Bigger steps
- [ ] **Over-the-shoulder and other views**: needs player characters with an aiming pose and cue animation.
- [ ] **Things to do while the other player shoots**, with a first-person controller: darts, jukebox, bar, arcade machine. Start
      with walking around the room and one activity; the room needs collision and a way back to the table.
- [ ] **Roguelike mode**: a run of short racks with rule-bending rewards between them (extra ball in hand, bigger pocket, heavier
      cue ball). The perks from trick points are the natural first building block.
- [ ] **Online play**: the simulation always gives the same result for the same shot, so it is enough to send the strikes.

## Known limits of the physics
- [ ] Jump shots: balls never leave the cloth.
- [ ] Balls driven off the table, push shots and double hits.
