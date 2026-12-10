# PenguinCar project instructions

## Permanent constraints

- Use 1 Unity unit per metre. Keep the world at realistic adult-human scale and playable animals approximately 0.25–0.45 m tall. Keep the environment at human scale when adjusting player reach, traversal, or interaction.
- Keep vehicle interiors and controls human-sized. Characters must physically navigate to reach different controls. Arrange essential controls so a single character cannot operate them all simultaneously and players have a reason to cooperate.
- Follow the [world scale and vehicle design rules](docs/GAME_DESIGN.md#world-scale-and-proportions) when changing geometry, colliders, character dimensions, or interactions.

## Development conventions

- Use the Unity Editor version pinned in `ProjectSettings/ProjectVersion.txt`. Preserve Unity asset GUIDs by moving assets with their matching `.meta` files.
- Keep input adapters separate from movement and vehicle physics. Reuse `IWalker` and `IDriver` when adding input sources.
- Keep Unity Editor tooling under `Assets/Editor/`. Keep generated caches, local editor state, and build outputs out of version control.
- For gameplay changes, verify the affected sandbox in Play Mode. For changes to cabin scale or moving-platform behavior, check standing, walking, jumping, boarding, and exiting, as well as standing in the cabin while the car turns and brakes.
- Update [game design](docs/GAME_DESIGN.md) when gameplay rules change and [architecture](docs/ARCHITECTURE.md) when implementation decisions change.
