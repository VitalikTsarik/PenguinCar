# Milestone 8 — Playable prototype

[Roadmap](../ROADMAP.md) · [Previous milestone](07-online-multiplayer.md)

**Goal** — Give four players a short, repeatable journey that rewards communication and lets them recover from mistakes.

## 8.1 · Build the course

- [x] Assemble a primitive course with a boarding area, straight road, sharp turn, narrow passage, ramp, collision obstacles and a marked finish. Reuse existing sandbox geometry where it fits.
- [x] Give each section a purpose. Use the straight to learn acceleration, the turn to coordinate braking and steering, and the ramp to test passenger stability.
- [x] Walk the route at character scale. Check boarding access, visibility from the wheel, recovery space and whether a stuck team can continue.

## 8.2 · Complete the loop

- [x] Let the crew drive from spawn and detect the shared vehicle crossing the finish. Show the same gate progress to everyone.
- [x] Add a shared reset that clears held controls, vehicle momentum and stale cabin attachments, then returns the car and characters to safe starting positions.
- [x] Test reset during a jump, after overturning and while several controls are held. Complete a second run without reconnecting.

## Run the course

1. Follow the [online connection steps](07-online-multiplayer.md#run-the-online-sandbox) from the standalone build or `OnlineCabinSandbox` in the Editor. Every player starts at the marked passenger-side bay.
2. Select **Enter Course**, walk to the sill behind the passenger seat, and jump into the cabin. Take the wheel and assign the brakes as players become available. Step onto the accelerator when the crew is ready to drive.
3. Follow the arrows and pass between the gate posts. The HUD names the next gate. Brake before the right turn, line up between the rails, cross the ramp, and go around the orange blocks to the chequered finish.
4. Brake in the runoff. The host can press **R** to return the crew to the bay for another run. Use the same reset if the car gets stuck or rolls over.

## Play Mode verification

| Test | Result |
| --- | --- |
| `OnlineCabinSandbox` with one scripted host in Unity 6000.7.0f1 | The 0.45 m character boarded and exited over the passenger sill and walked from the straight to the finish runoff. The turn posts and objective were visible from the driver's seat. |
| Two runs with a scripted physics driver in the same host session | Both laps cleared all five gates in 25.4 and 25.6 seconds. A cabin passenger stayed aboard over the turn, ramp and braking. The gate checks rejected a shortcut, a backward crossing and a crossing outside the posts. |
| Reset after the first lap | An airborne character and a car in a simulated overturn returned to the boarding positions. The reset cleared car momentum and rejected an input packet from the previous run. |
| Host and three scripted FishNet clients over Tugboat loopback in one Editor process | Late joiners received the completed lap, car pose and four occupants. All three guests received the next lap's start and gate progress. Two guests acquired steering and accelerator simultaneously, then all peers received neutral controls after reset. |
| Immediate driving in `OnlineCabinSandbox` with a scripted loopback host | The physical accelerator moved the car immediately after spawn and after reset. FishNet snapshots carried all five checkpoint updates and the reset. |
| Windows x64 release in Unity 6000.7.0f1 | The build reported zero errors and warnings and the player started locally. |

The first drive high-centered on the original ramp crest. The revised ramp rises 0.34 m over a 5 m approach and cleared both scripted laps. The human playtests below are still open.

## 8.3 · Playtest and decide

- [ ] Observe a four-person team without assigning permanent roles. Record time to first movement, completion time, resets, control conflicts and moments when players switch jobs.
- [ ] Ask which mistakes were funny, which were confusing and whether every player had something useful to do. Repeat with two players to identify smaller-team blockers.
- [ ] Separate technical failures from design problems. Rank the next changes by how much they improve cooperation and replay the affected section after each fix.

## Exit check

A four-player online team can finish, reset and play again. Document whether the team needed to cooperate, enjoyed the drive and wanted another attempt. Use that evidence to choose the next development phase.
