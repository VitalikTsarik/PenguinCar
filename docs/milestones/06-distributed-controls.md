# Milestone 6 — Distributed controls

[Roadmap](../ROADMAP.md) · [Next milestone](07-online-multiplayer.md)

**Goal** — Prove that characters at different positions can control one car at the same time. Keep the existing human-scale cabin and the 0.45 m player.

## 6.1 · First two-character drive

- [x] In `VehicleInteriorSandbox`, add a repeatable Play Mode test with two instances of `Player.prefab`. Give the second character scripted input. Keep one camera and audio listener active. Disable keyboard input during the scripted run.
- [x] Use the existing walker and interaction paths to reach the driver's seat and footwell. Use F7 physical mode. Keep the automatic driver out of the test.
- [x] Hold the accelerator for four seconds while the other character steers. Confirm positive rear torque, a change in heading and uninterrupted ownership of both controls.
- [x] Release the accelerator while holding the wheel. Confirm motor torque drops to zero and steering still responds. Swap operators by physically moving to the other control.

## 6.2 · Shared controls and failure cases

- [x] Add brake and handbrake operators. Confirm four characters fit and can reach their assigned controls together. Check that the aisle and exit remain usable.
- [x] Hold accelerator and brake together. Confirm braking cuts motor torque, stops the car and never selects reverse. Check the handbrake independently.
- [x] Have two characters grab the same control. Only one should succeed. Release, move out of reach, obstruct the view, disable the operator and reset in separate trials. Verify another character can take over each time.
- [x] Try operating the wheel and pedals alone from one spot. Check physical separation as well as the one-control-per-player rule. Adjust placement if necessary while preserving [world scale](../GAME_DESIGN.md#world-scale-and-proportions).
- [x] Repeat standing, walking, jumping, boarding and exiting. Include turns, braking, ramps and a low-speed collision with passengers aboard.

## Replay in Unity

1. Open `Assets/Scenes/VehicleInteriorSandbox.unity` in Unity 6000.7.0f1 and enter Play Mode.
2. Select **PenguinCar → Run control ownership checks**. This uses a temporary car and two simulated eye positions. Look for six successful handbrake takeovers and the pedal button checks in the Console.
3. Select **PenguinCar → Run distributed drive**. Let it finish without pressing the driving, mode or reset keys. The test switches to physical mode automatically and replaces keyboard input with scripted players for this session.
4. Look for **PASS** in the Console. The drive verifies that stepping away releases the accelerator and side-stepping switches to the brake. A failure reports the phase and cabin-local foot positions. Exit Play Mode to remove the temporary actors and restore normal input. Start a fresh Play session before repeating the drive.

## Recorded results · 11 December 2026

| Trial | Observed result |
| --- | --- |
| Two players | Four seconds of sustained throttle with steering, 4.65 m/s at release and a 23.6° heading change. Both characters walked or jumped into their new positions and reacquired the other control. |
| Four players | Simultaneous steering, accelerator, service brake and handbrake. The service brake stopped the car against throttle. The handbrake alone kept motor torque at zero. |
| Ownership | All six takeover cases passed, including switching driving modes. Neither pedal was within 0.36 m of the seated eyes. The underside of the wheel was inaccessible from the footwell. |
| Traversal | The lever operator used the aisle, exited and jumped back in with three others aboard. The four occupants crossed the first ramp and stayed within 8 cm of their initial cabin positions after a 2.82 m/s barrier impact. |

The drive starts the extra passengers at their stations while stopped. The ramp and barrier trials reset the car separately. The ramp uses a 12 m longer approach after an earlier run from spawn fell short of the crossing deadline. These tests cover local scripted cooperation. Human play and network latency remain open.

## Exit check

Record a successful simultaneous drive and role swap, plus the four-character clearance and braking results. Keep the sustained pedal test as a regression check. Scripted operators establish technical feasibility. Assess how cooperation feels with human players in Milestones 7 and 8.

**Open decision** — Reverse currently works through sandbox driving. Decide during course testing whether teams need a physical reverse selector to recover from mistakes.
