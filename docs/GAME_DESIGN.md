# PenguinCar game design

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
| Steering wheel diameter | 0.38 m |
| Road wheel diameter | 0.65 m |

- Characters must physically navigate the interior to reach different controls.
- A single character should be unable to operate all essential vehicle controls simultaneously.
- Cooperation must emerge naturally from physical limitations and the spatial separation of controls.

## Current sandboxes

- **Vehicle Sandbox** exercises arcade driving around slalom obstacles and ramps. Use W/S for throttle and brake or reverse, A/D to steer, Space for the handbrake, and R to reset the car.
- **Vehicle Interior Sandbox** exercises first-person movement in and around a moving cabin. Use WASD to walk, the mouse to look, and Space to jump. Escape releases the cursor and left click locks it again. The car follows a route with turns, ramps, and braking stops. F6 toggles manual driving, with arrow keys for the car and Right Shift for its handbrake. R resets the car and route.

The sandbox driving inputs let a developer test the car and passenger independently. Physically operated controls and cooperative vehicle operation are design targets. Specific control assignments and player counts are open decisions.
