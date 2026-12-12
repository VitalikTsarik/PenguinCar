<!--
Sync Impact Report
Version change from the upstream placeholder to 1.0.0.
Initial principles cover world scale, cooperation, input boundaries, Unity
project conventions, and Play Mode verification.
Added project references, development workflow, and governance.
No deferred items.
-->

# PenguinCar Constitution

## Core Principles

### I. Human-Scale World

Use 1 Unity unit per metre. Keep the environment at realistic adult-human
scale and playable animals approximately 0.25–0.45 m tall. Changes to geometry,
colliders, reach, traversal, or interaction must follow the
[world scale and vehicle design rules](../../docs/GAME_DESIGN.md#world-scale-and-proportions).

### II. Cooperation Through Physical Controls

Keep vehicle interiors and controls human-sized. Characters must physically
navigate to reach different controls. Arrange essential controls so a single
character cannot operate them all simultaneously and players have a reason to cooperate.

### III. Input Adapters and Simulation

Keep input adapters separate from movement and vehicle physics. New input
sources must reuse `IWalker` and `IDriver` where applicable. Use the existing
input, movement, and vehicle simulation paths in feature plans.

### IV. Unity Project Conventions

Use the Unity Editor version pinned in
[ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt). Move assets with
their matching `.meta` files to preserve GUIDs. Put Editor tooling under
`Assets/Editor/`. Keep generated caches, local Editor state, and build outputs
out of version control.

### V. Play Mode Verification

Verify gameplay changes in the affected Unity sandbox in Play Mode. Changes to
cabin scale or moving-platform behavior must cover standing, walking, jumping,
boarding, and exiting, including standing in the cabin while the car turns and
brakes. For milestone checks, record the scene or build, player count, test
conditions, and observed outcomes.

## Project References

[AGENTS.md](../../AGENTS.md) defines permanent constraints and development
conventions. The [game design](../../docs/GAME_DESIGN.md) records gameplay
rules. The [architecture](../../docs/ARCHITECTURE.md) records implementation
decisions. Use the [roadmap](../../docs/ROADMAP.md) and its milestones to choose
the next prototype outcome and find its verification checklist.

## Development Workflow

A feature spec should describe the player outcome and observable acceptance
criteria. Plans should identify the affected sandbox and preserve the applicable
principles above. Record verification in the existing milestone checklist when
the feature contributes to that milestone. Update the game design when gameplay
rules change and the architecture when implementation decisions change.

## Governance

Check the applicable principles when planning and reviewing a feature. Amend this
constitution alongside the owning project document when a rule changes. Record the
reason and review any active plans affected by the amendment.

Use semantic versioning for amendments. Increase the major version for
incompatible rule changes, the minor version for new or expanded rules, and the
patch version for wording corrections.

**Version**: 1.0.0 | **Ratified**: 2026-12-11 | **Last Amended**: 2026-12-11
