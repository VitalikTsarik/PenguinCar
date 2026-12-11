# Milestone 8 — Playable prototype

[Roadmap](../ROADMAP.md) · [Previous milestone](07-online-multiplayer.md)

**Goal** — Give four players a short, repeatable journey that rewards communication and lets them recover from mistakes.

## 8.1 · Build the course

- [ ] Assemble a primitive course with a boarding area, straight road, sharp turn, narrow passage, ramp, collision obstacles and a marked finish. Reuse existing sandbox geometry where it fits.
- [ ] Give each section a purpose. Use the straight to learn acceleration, the turn to coordinate braking and steering, and the ramp to test passenger stability.
- [ ] Walk the route at character scale. Check boarding access, visibility from the wheel, recovery space and whether a stuck team can continue.

## 8.2 · Complete the loop

- [ ] Let the host start a run and detect the shared vehicle crossing the finish. Show the same run state to everyone.
- [ ] Add a shared reset that clears held controls, vehicle momentum and stale cabin attachments, then returns the car and characters to safe starting positions.
- [ ] Test reset during a jump, after overturning and while several controls are held. Complete a second run without reconnecting.

## 8.3 · Playtest and decide

- [ ] Observe a four-person team without assigning permanent roles. Record time to first movement, completion time, resets, control conflicts and moments when players switch jobs.
- [ ] Ask which mistakes were funny, which were confusing and whether every player had something useful to do. Repeat with two players to identify smaller-team blockers.
- [ ] Separate technical failures from design problems. Rank the next changes by how much they improve cooperation and replay the affected section after each fix.

## Exit check

A four-player online team can finish, reset and play again. Document whether the team needed to cooperate, enjoyed the drive and wanted another attempt. Use that evidence to choose the next development phase.
