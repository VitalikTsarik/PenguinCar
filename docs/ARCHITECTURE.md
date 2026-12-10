# PenguinCar architecture

## Project layout

- `Assets/` contains runtime C# components, the shared player prefab, scenes, materials, and Universal Render Pipeline assets.
- `Assets/Editor/` contains editor-only tooling, including the interior sandbox resize and Play Mode verification helper in the current working tree.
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

## Scene entry points

Open `Assets/Scenes/VehicleSandbox.unity` for direct driving or `Assets/Scenes/VehicleInteriorSandbox.unity` for passenger testing. The interior scene and its supporting scripts are present in the current working tree. The build scene list currently contains only `Assets/Scenes/SampleScene.unity`.

The [game design document](GAME_DESIGN.md) defines scale, controls, and intended cooperative gameplay.
