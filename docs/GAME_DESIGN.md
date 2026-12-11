# PenguinCar game design

See the [prototype roadmap](ROADMAP.md) for milestone status, planned work and playtest checklists.

## Vision

Small playable animals navigate a world built for adult humans. Ordinary objects become traversal challenges because of the size difference. Inside a vehicle, reaching a control is part of operating it. Players cooperate by moving to and working different controls.

## World Scale and Proportions

- 1 Unity unit equals 1 metre.
- The world is designed for normal-sized adult humans.
- Playable characters are small animals, approximately 0.25–0.45 m tall. The current player is 0.45 m tall.
- Vehicles, furniture, buildings, tools, and interactive objects retain realistic human-sized proportions.
- Keep the environment at human scale even when it makes something harder for a player to reach.
- The size difference between characters and the environment is a fundamental gameplay mechanic.

### Vehicle Design

Vehicles must have human-sized interiors and controls. Use the following dimensions as references for a typical passenger car and adjust them to suit each vehicle type.

| Dimension | Reference |
| --- | ---: |
| Length | 4.5 m |
| Width | 1.8 m |
| Height | 1.5 m |
| Interior cabin width | 1.45 m |
| Seat cushion height above the cabin floor | 0.4 m |
| Steering wheel diameter | 0.38 m |
| Road wheel diameter | 0.65 m |

- Characters must physically navigate the interior to reach different controls.
- A single character should be unable to operate all essential vehicle controls simultaneously.
- Cooperation must emerge naturally from physical limitations and the spatial separation of controls.

## Current sandboxes

- **Vehicle Sandbox** exercises arcade driving around slalom obstacles and ramps. Use W/S for throttle and brake or reverse, A/D to steer, Space for the handbrake, and R to reset the car.
- **Vehicle Interior Sandbox** exercises first-person movement in and around a moving cabin. Use WASD to walk, the mouse to look, and Space to jump. Escape releases the cursor and left click locks it again. The car follows a route with turns, ramps, and braking stops. F6 toggles manual driving, with arrow keys for the car and Right Shift for its handbrake. R resets the car and route.

### Cabin traversal and physical controls

The 0.45 m character can jump 0.50 m. From the centre aisle, move alongside the driver's cushion and jump left to clear its 0.40 m height. Use the gap behind the passenger seat to exit on the right. Jump back over the low sill to board.

F7 switches between sandbox driving and physical controls. Switch while stopped to explore the cabin. In physical mode the car can coast. F6 selects which sandbox driver resumes when leaving physical mode.

Aim at a control within 0.36 m of the eyes and hold E. Use the left and right arrows while holding the wheel. The orange brake is left of the narrower accelerator in the driver's footwell. The orange lever between the seats operates the rear handbrake. Release E to return the control to neutral. Losing reach or line of sight also releases it.

Each player can hold one control, and each control accepts one operator. Grip the wheel from its driver-facing side. Reaching the underside from the footwell does not allow steering. Braking cuts motor torque. The physical brake holds the car without selecting reverse. Resetting the car or switching driving modes releases all controls. Reverse remains available through sandbox driving. Simultaneous online play is pending.

The [distributed controls checklist](milestones/06-distributed-controls.md) explains how to replay the scripted multiplayer scenarios locally.
