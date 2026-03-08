# Device Test Pass Checklist (tvOS + iOS)

Use this checklist to validate the MVP from cold start to match end.

## Test Matrix

- Host target:
  - tvOS simulator (daily)
  - physical Apple TV (when available)
- Controllers:
  - 1 iPhone
  - 2 iPhones
  - 5 iPhones
  - 1 iPhone + AI fill

## Preconditions

- Host and phones on same Wi-Fi.
- Build includes scenes:
  - Bootstrap
  - TVLobby
  - PhoneController
  - Gameplay

## Case 1: TV host lobby boots correctly

1. Start tvOS build.
2. Confirm TV lobby appears.
3. Confirm IP:port is visible in corner.

Expected:
- No errors on scene load.
- IP:port text readable from distance.

## Case 2: Phone joins by IP:port

1. Start iOS controller build.
2. Enter TV IP + port.
3. Tap Connect.

Expected:
- Client enters lobby.
- TV lobby player list updates.

## Case 3: Role select + ready sync

1. On each phone, choose unique role.
2. Tap Ready.
3. Verify TV lobby shows role and ready state.

Expected:
- Duplicate role selection should be avoided by players during MVP.
- Match starts once all connected humans are ready.

## Case 4: AI fill when players are missing

1. Join with fewer than 5 human players.
2. Ready all humans.

Expected:
- Missing roles are filled with AI.
- Gameplay starts with all 5 roles represented.

## Case 5: Gameplay core loop

1. Percy steers left/right.
2. Tango/Bravo steer and trigger gadget.
3. Bandit throws obstacle.
4. Let timer expire without catch.

Expected:
- Van steering responsive.
- Gadget applies temporary van slow.
- Obstacle spawns and moves forward arc.
- Timer expiry ends match as van escape.

## Case 6: Catch condition

1. Move Tango/Bravo close to van.

Expected:
- Match ends when catch distance threshold is reached.

## First tuning values to adjust

In Inspector, start with:
- `VehicleController.forwardSpeed`: 16-22
- `VehicleController.steerSpeed`: 6-9
- `GadgetCooldown.cooldownSeconds`: 5-8
- `GadgetCooldown.slowDurationSeconds`: 2-3
- `GadgetCooldown.slowMultiplier`: 0.55-0.75
- `MatchStateController.matchDurationSeconds`: 90-150
- `MatchStateController.catchDistance`: 4-6

## Known MVP limitations (expected)

- No authoritative anti-cheat or relay.
- UI is placeholder and not production quality.
- LAN-only by IP:port.
- Simulator is not a full substitute for physical Apple TV latency behavior.

