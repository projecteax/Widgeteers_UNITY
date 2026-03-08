# Van Pursuit MVP Setup (Beginner Step-by-Step)

This project now contains the MVP scripts for:
- tvOS host game (on TV / simulator)
- iOS phone controllers (join by IP + port)
- role select + ready
- auto start + AI fill for missing roles

## 1) Open project and install packages

1. Open this Unity project.
2. Wait until package import finishes.
3. Confirm these packages exist in Package Manager:
   - Netcode for GameObjects
   - Unity Transport

## 2) Generate all MVP scenes automatically

1. In Unity top menu, click `Van Pursuit > Generate MVP Scenes`.
2. This creates:
   - `Assets/Scenes/Bootstrap.unity`
   - `Assets/Scenes/TVLobby.unity`
   - `Assets/Scenes/PhoneController.unity`
   - `Assets/Scenes/Gameplay.unity`

## 3) Build Settings

1. Open `File > Build Profiles` (Unity 6) or `File > Build Settings` (older menu style).
2. Add scenes in this exact order:
   1. `Bootstrap`
   2. `TVLobby`
   3. `PhoneController`
   4. `Gameplay`

## 4) How host and phone mode are selected

- `NetworkBootstrap` uses `AppMode.Auto` by default:
  - `tvOS` build -> host mode
  - `iOS` build -> phone controller mode
- In Editor, Auto defaults to host mode.

## 5) First local test in Editor (fast sanity check)

1. Open `Assets/Scenes/Bootstrap.unity`.
2. Press Play.
3. Confirm it routes to TV lobby and shows IP + port label.

## 6) tvOS simulator workflow (important)

You can test TV host flow with simulator when Apple TV hardware is unavailable:

1. In Unity, switch platform to `tvOS`.
2. Build and open in Xcode.
3. In Xcode, choose an Apple TV simulator device and run.
4. Confirm TV lobby appears and IP/port text is visible.

Notes:
- Simulator networking works for many local flows, but physical-device LAN behavior is still final truth.
- Keep simulator and phone on the same Mac/Wi-Fi environment for join tests.

## 7) iPhone controller test

1. Switch Unity platform to `iOS`.
2. Build to Xcode and run on iPhone.
3. In phone scene:
   - Enter TV host IP + port
   - Tap Connect
   - Pick role
   - Tap Ready

## 8) Gameplay and AI fill behavior

- When all connected human players are Ready, host loads gameplay.
- Missing roles are auto-filled by AI.
- Match ends when:
  - timer expires (van escapes), or
  - Tango/Bravo catches van.

## 9) Replace placeholders with your assets

After networking flow is stable:
1. Replace primitive vehicle placeholders with your models.
2. Assign animations and rig controllers.
3. Wire your obstacle prefabs into `BanditThrowController`.
4. Tune speeds, cooldown, timer in Inspector.

## 10) Core scripts

- Networking:
  - `Assets/Scripts/Networking/NetworkBootstrap.cs`
  - `Assets/Scripts/Networking/LanHostInfo.cs`
  - `Assets/Scripts/Networking/SceneBootstrapRouter.cs`
- Lobby:
  - `Assets/Scripts/Lobby/PlayerSlotState.cs`
  - `Assets/Scripts/Lobby/LobbyCoordinator.cs`
  - `Assets/Scripts/Lobby/PhoneLobbyControllerUI.cs`
  - `Assets/Scripts/Lobby/TvLobbyStatusUI.cs`
- Gameplay:
  - `Assets/Scripts/Gameplay/RoleInputRouter.cs`
  - `Assets/Scripts/Gameplay/VehicleController.cs`
  - `Assets/Scripts/Gameplay/BanditThrowController.cs`
  - `Assets/Scripts/Gameplay/GadgetCooldown.cs`
  - `Assets/Scripts/Gameplay/AIFillController.cs`
  - `Assets/Scripts/Gameplay/MatchStateController.cs`

