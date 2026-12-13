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
- **Online Cabin Sandbox** opens the host and join lobby, then puts the crew beside the open passenger door. Jump over the sill behind the passenger seat.

### Cabin traversal and physical controls

The 0.45 m character can jump 0.50 m. From the centre aisle, move alongside the driver's cushion and jump left to clear its 0.40 m height. Use the gap behind the passenger seat to exit on the right. Jump back over the low sill to board.

The roof stops a jump from inside the cabin. The moving car pushes a player it contacts outside and yields when an obstacle leaves the player no room to move. Solid obstacles slow or deflect the car on impact.

F7 switches between sandbox driving and physical controls. Switch while stopped to explore the cabin. In physical mode the car can coast. F6 selects which sandbox driver resumes when leaving physical mode.

Stand in the cabin and aim at the steering wheel within 0.36 m of the eyes. Press E to grip it and use A/D to steer left or right. The penguin eases into a fixed stance on the driver’s cushion, including when grabbing from beside the left window or stepping down from its ledge. A nearby step takes about a quarter of a second. The grab prompt appears when there is a clear path to the stance. Steering and looking around are available during the move. Press E again to center the wheel and resume walking and jumping.

Step up to a pedal in the driver's footwell to press it. Stay there to keep it down and step away to release it. The wider orange brake is to the left of the accelerator. Side-step between them to switch pedals. The brake takes priority where their contact areas meet.

Aim at the orange lever between the seats and hold E to apply the rear handbrake. The lever is within reach from the driver's seat after releasing the wheel. Release E to let go. Losing reach or an unobstructed path to the lever also releases it.

Aim at the gear selector just to the driver's side of center, ahead of the handbrake, and press E to switch between D and R. The lever position shows the gear beside its markings. Any player with a free grip can shift, so the steering player must let go of the wheel first. The crew can shift while the car is moving and while someone stands on the accelerator.

The same accelerator requests forward power in D and reverse power in R. If the car is rolling against the selected direction, pressing the accelerator brakes it before driving the other way. Stepping off cuts motor power. Reverse power cuts off at 10 m/s (36 km/h). The car starts and resets in D.

Each player can hold one control, and each control accepts one operator. Grip the wheel from its driver-facing side. Reaching the underside from the footwell does not allow steering. The brake pedal cuts motor torque and holds the car. Resetting the car or switching driving modes releases all controls.

The [distributed controls checklist](milestones/06-distributed-controls.md) explains how to replay the scripted multiplayer scenarios locally.

## Online course

The car can drive as soon as a player steps onto the accelerator. Drive through five marked gates in order. Accelerate along the straight, brake for the right turn, line up for the narrow passage, cross the ramp, and steer around the slalom blocks to the chequered finish. The HUD shows the next gate and confirms completion when the car crosses the finish in the driving direction. There is room beyond it to brake.

Gate posts, bases, and the finish beam are solid obstacles for the car and players.

The host can press **R** at any point to return everyone to the boarding bay and prepare another attempt. Joining during a run puts the new player at the boarding bay. Reset to regroup there if the car has already left.
