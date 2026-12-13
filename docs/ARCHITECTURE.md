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

## Vehicle collisions

WheelColliders provide suspension and tyre forces. Solid compound colliders cover the vehicle body, including the bumpers and fenders, and leave the passenger opening clear. Two box colliders per tyre follow suspension travel and steering and make contact with obstacles that miss the wheel's ground ray. Their lower edge clears the road during ordinary suspension travel. The vehicle uses Continuous Dynamic collision detection. In testing, speculative contacts at ramp seams could lift and roll the car. The exterior contact material gives impacts a small rebound while the Rigidbody solver controls the loss of speed and deflection.

## Moving cabin

The standard walker moves in `Update`. When `useMovingFrames` is enabled, it samples input in `Update` and moves in `FixedUpdate`. Ground contact with a collider attached to a Rigidbody that carries an active `MovingReferenceFrame` lets the unparented walker store its foot position relative to the cabin. Each physics step sweeps the cabin's carry displacement against other obstacles before stepping the character. Jumping or walking off the support carries the Rigidbody's point velocity into the airborne motion.

After each physics step, moving-frame walkers sweep relative to any moving cabin that isn't supporting them. They use the cabin's motion during that step to detect bodywork moving into the capsule and push the player clear. An overlap check also catches contacts that already intersect when the sweep starts. When another solid clips the push, the car backs out of the remaining overlap and cancels its closing speed at the contact point. The regular movement sweep handles player-driven contacts with the cabin, including ceiling hits. Car resets clear the previous pose used for sweeps.

In `LateUpdate`, the walker interpolates the eyes and visible penguin from the same two physics samples. While grounded in a moving frame, it converts the interpolated cabin-local position through the cabin's rendered pose. On a frame change it resets the interpolation endpoints to avoid blending positions from different coordinate systems.

## Physical controls

`IDriver` supplies independent accelerator, reverse, brake, steering, handbrake and reset inputs. The interior car reads `VehicleControlAggregator`, which selects the sandbox driver or the physical cabin controls. In physical mode it routes the accelerator pedal to either the forward or reverse input based on the gear selector. The standalone driving scene uses `KeyboardDriver`. Only `ArcadeCar` applies wheel forces, including braking when the requested direction opposes the car's motion.

`KeyboardInteractor` sends E presses, held E and A/D steering input to `PlayerInteractor`. The interactor casts from `FirstPersonWalker.InteractionPose` against simulation colliders for the wheel, handbrake and gear selector. It checks reach and obstruction while held. An E press toggles the wheel grip when the operator is supported by the cabin. `PhysicalVehicleControl` defines the steering stance as a cabin-relative offset from the wheel pivot. `FirstPersonWalker` checks the approach for clearance before offering the grab and eases the feet into position during fixed steps. A ledge descent can use a level step before dropping to the cushion. The walker can move away from existing cabin contacts and releases the grip if something blocks the step. The walker then preserves that position relative to the cabin. Look input, steering input and existing snapshot interpolation continue throughout the move. The handbrake uses held E. A selector press takes and immediately releases the grip while the gear stays selected. Vehicle reset returns it to Drive. The host includes the selected gear and physical pedal position in its snapshots so clients can render the lever and pedal.

The aggregator uses the walker's grounded cabin-local foot position to resolve pedal contact. Each pedal's stance area is derived from its trigger at rest, so its activation area stays fixed as the pedal animates. The areas overlap slightly, with brake contact taking priority. `PlayerInteractor` acquires and releases the pedal as the walker enters and leaves that area. `Interactable` tracks exclusive ownership for every control. The online host runs the same interaction and movement logic and releases controls when input is suspended or expires.

While idle on the same moving support, the walker retains its cabin-local horizontal position across floor sweeps. Jump integration uses average vertical velocity over each step.

## Local cooperation checks

`SandboxWalker` is an Editor-only input adapter on temporary player clones. Its `IFixedWalker` interface lets the walker consume one movement command per physics step, including when several steps run between rendered frames. Keyboard input still samples in Update. Scripted actors use the same CharacterController, interaction rays and moving reference frames as the local player.

`DistributedDriveChecks` runs a coroutine on the sandbox car in Play Mode. `ControlOwnershipChecks` uses an isolated duplicate cabin to exercise acquisition and release without moving the live vehicle. Neither check saves scene changes. See [Milestone 6](milestones/06-distributed-controls.md) for reproduction steps.

`ArcadeCar.ResetVehicle` calls `IDriver.OnVehicleReset` before restoring the spawn pose. The aggregator releases each operator and forwards the reset to the route driver. Changing physical mode also releases held controls.

## Online prototype

The online cabin uses FishNet 4.7.5. Multipass selects one transport per session. **Host Online** uses FishyUnityTransport with Unity Relay over DTLS. **Direct IP / LAN** uses Tugboat. Both paths use the same host for car physics, character collisions and control ownership. Clients send inputs and render host snapshots.

`CabinRelay` uses Multiplayer Services 2.5.1 to sign in anonymously and create or join Relay allocations through the linked Unity Cloud project. The host reserves three guest slots and copies the allocation's join code. The Relay allocation handles connectivity. FishNet continues to assign players and manage game state. Unity 6000.7.0f1 resolves its built-in Unity Transport 6.7.0. See the [Unity Relay setup guide](https://docs.unity.com/en-us/mps-sdk/tutorials/relay-and-ngo) and [FishyUnityTransport](https://github.com/ooonush/FishyUnityTransport).

The project embeds a [patched FishyUnityTransport package](../Packages/com.alven.fishnet.unitytransport/PenguinCar.md) so pending data is discarded during disconnect. The Windows build and Editor used the patched package for the live Relay check.

The initial budget is four players, one car, four controls, 50 physics steps and 25 snapshot sends per second. Occupant positions use the cabin frame while grounded on the car and world space otherwise. The client interpolates host state. Position prediction can be evaluated after measuring latency. The host ends the session when it leaves.

Mouse-look updates the local view each rendered frame. The host applies its own mouse input directly to its walker. A guest sends accumulated yaw and clamped pitch with its regular inputs. The host uses the received aim for movement and interaction checks. Each snapshot carries the player's base world yaw with the applied mouse yaw subtracted. The guest adds its current mouse yaw to that base, follows the rendered cabin heading when supported, and takes pitch directly from local input.

The shared player prefab has a render-only penguin model rooted at the character's feet. The host includes each player's boarding slot in snapshots so hosts and guests use the same scarf color. The model turns with view yaw and is hidden from the player who owns the first-person camera.

`OnlineLobbyView` handles layout, keyboard focus and lobby actions. `OnlineCabinSession` owns the connection state and switches the lobby camera off when the player view is ready. The camera frames the scene car while the game waits for a connection.

The lobby and pause menu share a Settings screen. `PenguinPreferences` saves local display, graphics, audio and mouse preferences in PlayerPrefs. It owns the frame-rate policy, so FishNet leaves the application's frame cap to that policy. The lower graphics presets adjust a runtime URP copy and a scene volume, with High using the saved project assets. Mouse preferences scale the local look input before it enters the host or guest camera path.

### Online course state

`CabinCourse` stores the scene's boarding spots and ordered gate planes. The host samples the car's simulation position each physics tick from spawn and checks the segment against the next gate in the forward direction. Each snapshot carries the number of gates cleared. The HUD uses that count to show the next gate or course completion for everyone, including guests who join during a run.

A host reset releases controls, returns the car to its spawn, and resets gate tracking from that position. All actors return to their boarding spots. `FirstPersonWalker.ResetPosition` clears the old support frame, motion and camera interpolation. Reset increments the version on both the input and snapshot paths. The host drops inputs from an earlier version, and guests snap the car and players together when they receive the new version. Gate progress and pose travel in the same snapshot.

Use `PenguinDevelopment.Enabled` for future developer-only features. The Editor enables it by default. Windows development players require the exact `-penguin-dev` flag. Guard standalone developer implementations with `UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION` so the code stays out of the Release managed-code variant. The online scene's build processor also removes the Tugboat component from production builds.

## Scene entry points

Desktop builds open `Assets/Scenes/OnlineCabinSandbox.unity`. Open `Assets/Scenes/VehicleSandbox.unity` in the Editor for direct driving or `Assets/Scenes/VehicleInteriorSandbox.unity` for offline passenger testing. The interior uses a full-size passenger car with a low side-door sill for the 0.45 m player.

Both cabin scenes render their wheel arches with `Assets/CabinBodyShell.asset`. The original panels and lids provide the cabin's box colliders.

The [game design document](GAME_DESIGN.md) defines scale, controls, and intended cooperative gameplay.
