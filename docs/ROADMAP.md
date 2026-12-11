# PenguinCar prototype roadmap

**In progress — Milestone 7.** The listen-server sandbox supports direct host and join. The next check is a four-person drive with a remote driver at the wheel, followed by role swaps and a run on different networks.

The prototype succeeds when four online players can navigate a human-sized car, share its controls and finish a short obstacle course together.

## Progress

| Milestone | Current state | Remaining proof |
| --- | --- | --- |
| 1–3 · Environment, driving and character movement | Implemented | Keep both sandboxes working as the project grows. |
| 4 · Moving interior | Core traversal tested in Play Mode | Repeat with several occupants, including jumps, collisions and exits at speed. |
| 5 · Physical interactions | Wheel, accelerator, brake and handbrake working locally | Retain the sustained throttle and steering regression check. |
| [6 · Distributed controls](milestones/06-distributed-controls.md) | Local two- and four-character checks passed | Repeat with human players online. |
| [7 · Online multiplayer](milestones/07-online-multiplayer.md) | Four processes connected and remote throttle verified on loopback | Complete a human drive, role swaps and latency tests across machines. |
| [8 · Playable prototype](milestones/08-playable-prototype.md) | Ramps and slalom obstacles exist in test scenes | A team can start, finish, reset and replay a complete course. |

## How to use this plan

Start with the first unchecked task in the active milestone. Mark a check complete after observing its expected result. Record the scene or build, player count, test conditions and any failures alongside the checklist. Keep [game rules](GAME_DESIGN.md) and [implementation notes](ARCHITECTURE.md) current as decisions land.

Keep the prototype focused on cooperation. Art polish, progression, matchmaking, Steam integration and dedicated servers can wait until the driving loop has been playtested.
