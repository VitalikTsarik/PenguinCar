# PenguinCar architecture

## Project layout

- `Assets/` contains runtime C# components, the shared player prefab, scenes, materials, and Universal Render Pipeline assets.
- `Assets/Editor/` is the location for editor-only tooling.
- `Packages/manifest.json` declares Unity packages, including the Input System and Universal Render Pipeline. `ProjectSettings/ProjectVersion.txt` pins the Editor version.

## Runtime components

| Component | Responsibility |
| --- | --- |
| `IDriver`, `KeyboardDriver` | Define and supply pedal, steering, handbrake, and reset input for the driving sandbox. |
| `InteriorSandboxDriver` | Supplies the same input contract from a looping waypoint route or separate manual keys. Route markers can request service-brake or handbrake stops. |
| `ArcadeCar` | Applies steering to front WheelColliders, drive torque to rear WheelColliders, and braking in `FixedUpdate`. Captures the spawn pose for reset and syncs wheel meshes in `LateUpdate`. |
| `IWalker`, `KeyboardWalker` | Define and supply first-person movement, look, and jump input. The keyboard adapter also manages cursor locking. |
| `FirstPersonWalker` | Uses a CharacterController for movement and collisions. `Assets/Player.prefab` provides the walker, its keyboard adapter, and its body and eye transforms. |
| `MovingReferenceFrame` | Exposes a support Rigidbody's simulation pose, rendered pose, and velocity at a world-space point. Resolves the moving frame through the support collider's attached Rigidbody. |
| `ChaseCamera` | Follows the driving sandbox car in `LateUpdate`, using the car's yaw to rotate the chase offset. |

## Moving cabin

The standard walker moves in `Update`. When `useMovingFrames` is enabled, it samples input in `Update` and moves in `FixedUpdate`. Ground contact with a collider attached to a Rigidbody that carries an active `MovingReferenceFrame` lets the unparented walker store its foot position relative to the cabin. Each physics step places that foot position in the cabin's latest simulation pose before sweeping the character. Jumping or walking off the support carries the Rigidbody's point velocity into the airborne motion.

In `LateUpdate`, the walker interpolates the eye position from the last two physics samples. While grounded in a moving frame, it converts the interpolated cabin-local position through the cabin's rendered pose. On a frame change it resets the interpolation endpoints so positions from different coordinate systems are never blended together.

## Physical controls

`IDriver` supplies independent accelerator, reverse, brake, steering, handbrake and reset inputs. The interior car reads `VehicleControlAggregator`, which selects the sandbox driver or the values of four child `PhysicalVehicleControl` components by kind. The standalone driving scene still uses `KeyboardDriver`. Only `ArcadeCar` applies wheel forces.

`KeyboardInteractor` sends grab, hold and steering input to `PlayerInteractor`. The latter casts from `FirstPersonWalker.InteractionPose` against simulation colliders, checks reach and obstruction while held, and releases on loss of eligibility. `Interactable` tracks exclusive local ownership. Control triggers move with their visual pivots. These local checks will need host validation for multiplayer.

While idle on the same moving support, the walker retains its cabin-local horizontal position across floor sweeps. Jump integration uses average vertical velocity over each step.

## Local cooperation checks

`SandboxWalker` is an Editor-only input adapter on temporary player clones. Its `IFixedWalker` interface lets the walker consume one movement command per physics step, including when several steps run between rendered frames. Keyboard input still samples in Update. Scripted actors use the same CharacterController, interaction rays and moving reference frames as the local player.

`DistributedDriveChecks` runs a coroutine on the sandbox car in Play Mode. `ControlOwnershipChecks` uses an isolated duplicate cabin to exercise acquisition and release without moving the live vehicle. Neither check saves scene changes. See [Milestone 6](milestones/06-distributed-controls.md) for reproduction steps.

`ArcadeCar.ResetVehicle` calls `IDriver.OnVehicleReset` before restoring the spawn pose. The aggregator releases each operator and forwards the reset to the route driver. Changing physical mode also releases held controls.

## Online prototype

The online cabin uses FishNet 4.7.5. Multipass selects one transport per session. **Host Online** uses FishyUnityTransport with Unity Relay over DTLS. **Direct IP / LAN** uses Tugboat. Both paths use the same host for car physics, character collisions and control ownership. Clients send inputs and render host snapshots.

`CabinRelay` uses Multiplayer Services 2.5.1 to sign in anonymously and create or join Relay allocations through the linked Unity Cloud project. The host reserves three guest slots and copies the allocation's join code. The Relay allocation handles connectivity. FishNet continues to assign players and manage game state. Unity 6000.7.0f1 resolves its built-in Unity Transport 6.7.0. See the [Unity Relay setup guide](https://docs.unity.com/en-us/mps-sdk/tutorials/relay-and-ngo) and [FishyUnityTransport](https://github.com/ooonush/FishyUnityTransport).

The project embeds a [patched FishyUnityTransport package](../Packages/com.alven.fishnet.unitytransport/PenguinCar.md) so pending data is discarded during disconnect. The Windows build and Editor used the patched package for the live Relay check.

The initial budget is four players, one car, four controls, 50 physics steps and 25 snapshot sends per second. Occupant positions use the cabin frame while grounded on the car and world space otherwise. The client interpolates host state. Local prediction can be evaluated after measuring latency. The host ends the session when it leaves.

`OnlineLobbyView` handles layout, keyboard focus and lobby actions. `OnlineCabinSession` owns the connection state and switches the lobby camera off when the player view is ready. The camera frames the scene car while the game waits for a connection.

Use `PenguinDevelopment.Enabled` for future developer-only features. The Editor enables it by default. Windows development players require the exact `-penguin-dev` flag. Guard standalone developer implementations with `UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION` so the code stays out of the Release managed-code variant. The online scene's build processor also removes the Tugboat component from production builds.

## Scene entry points

Desktop builds open `Assets/Scenes/OnlineCabinSandbox.unity`. Open `Assets/Scenes/VehicleSandbox.unity` in the Editor for direct driving or `Assets/Scenes/VehicleInteriorSandbox.unity` for offline passenger testing. The interior uses a full-size passenger car with a low side-door sill for the 0.45 m player.

The [game design document](GAME_DESIGN.md) defines scale, controls, and intended cooperative gameplay.
