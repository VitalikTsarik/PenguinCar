# Milestone 7 — Online multiplayer

[Roadmap](../ROADMAP.md) · [Previous milestone](06-distributed-controls.md) · [Next milestone](08-playable-prototype.md)

**Goal** — Support 2–4 online players in one shared car. Start with a host and one client, then test a host and three clients as soon as the first shared drive works.

## 7.1 · Connect and spawn

- [x] Pin FishNet 4.7.5 for the listen-server prototype. The [architecture notes](../ARCHITECTURE.md#online-prototype) record the choice and simulation budget.
- [x] Put `OnlineCabinSandbox` first in the standalone build scene list. The local sandboxes still open independently in the Editor.
- [x] Add direct host and join controls. Allocate one cabin slot per authenticated connection and enable the local player's camera and audio.
- [x] Add an online host and join-code flow using Unity Relay for friends on different networks.

## 7.2 · Share one simulation

- [x] Run vehicle physics on the host. Send player input and interaction requests to the host. Reuse the local reach, obstruction and ownership checks on the host.
- [ ] Finish movement verification across machines. The implementation sends car and occupant snapshots in a common frame. Test jumping and exiting at speed on a client.
- [ ] Resolve simultaneous grabs consistently. Release controls on disconnect, reset or lost eligibility. Confirm late joiners see the current car and occupants.

## 7.3 · Prove it works online

- [ ] Repeat the Milestone 6 drive with the host at the wheel, then with a remote player steering. Test two, three and four participants.
- [ ] Run a four-player drive on a local network and under simulated delay, jitter and packet loss. Record actual test settings, input delay, visible drift, unexpected releases and recovery after collisions.
- [ ] Disconnect the accelerator operator mid-drive. Verify the throttle returns to neutral on every peer and another player can take over.

## Exit check

Four people can board, drive, swap jobs, brake and exit while agreeing on the car's position and who holds each control. Record any remaining jitter or corrections and whether they interfere with play.

## Run the online sandbox

1. Launch the same desktop build on both machines. Share the full build folder, including its executable, data folder and DLLs.
2. Select **Host Online** on one copy. Click **Copy code** when the host loads in, then send the code privately. Your friend enters it and selects **Join by Code**. Press Escape during play to see the code again.
3. Select **Enter Course**. Walk with WASD, look with the mouse, and jump over the passenger sill with Space. Press E at the wheel to stay in place and steer with A/D, then press E again to let go. Step up to a pedal to press it and step away to release it. Hold E to operate the handbrake. The host presses T to start driving and can press R to reset.
4. Press Escape to return to the panel. A client can disconnect independently. Ending the host session disconnects everyone and closes the code. Start a new session for a fresh code.

### Direct IP for development

The Editor exposes **Direct IP / LAN** in `Assets/Scenes/OnlineCabinSandbox.unity`. To show it in a standalone player, make a Windows **Development Build**, then launch it from its folder in PowerShell.

```powershell
.\PenguinCar.exe -penguin-dev
```

Expand **Direct IP / LAN** and choose **Host by IP** or **Join by IP**. Use `127.0.0.1` for two processes on one computer, or the host's LAN IP on the same network. Both players use the same UDP port. The default is 7770.

Production builds use the Release managed code variant with **Development Build** unchecked. They omit the direct connection controls and the Tugboat scene component. The flag has no effect in those builds.

## Verification on one computer

| Test | Result |
| --- | --- |
| Editor host and three standalone clients | Four actors spawned. The pedal client saw four players, walked to the accelerator and engaged it. The host reached 2.94 m/s and cleared throttle when the operator disconnected. |
| Standalone host and one Editor client with the FishNet simulator on the client | At a 90 ms latency setting, 3.5% unreliable packet loss and 6% packet reordering, a scripted movement pulse reached the pedal and the client saw speed reach 6.90 m/s. |
| Four-process latency trial | Four players connected. The pedal script overshot its intended footwell position while moving from delayed snapshots and missed its grab. |
| Live Unity Relay, Editor host and Windows guest | The guest used the in-game code and appeared as the second occupant. Ending the host returned the guest to the menu. Reusing the expired code produced an error with instructions to get a new code. Both processes ran on one PC and used the public Relay service. |
| Milestone 8 host and three scripted Tugboat clients in one Editor process | Guests joining after the finish received the car pose, all occupants and the finished run state. Two guests held steering and accelerator together. Reset cleared both controls across the connected peers. |

The four-person drive, role swaps, remote steering during a drive, late joins during travel and a playtest across different networks remain open. Local prediction is absent, so remote movement and look reflect the delay to receive host state.
