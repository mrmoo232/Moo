# Void Raid

Void Raid is the first cabinet in a VR arcade. It is an original wave shooter: a grid of block-built craft marches on you, you shoot back, and bulkheads give you cover. The cabinet is built for **PCVR** with **Unity 6** and **OpenXR**. Tony's headset is a **Quest 3**, used as a PCVR display over **Quest Link** or **Air Link**. A Windows build can also go through **SteamVR** if that app is the active OpenXR runtime.

This slice does not include a Quest standalone (Android) build.

Nothing in here uses the name, sprites, or audio of any existing arcade game.

## Unity version

- **Authored for Unity `6000.6.12f1`** (Unity 6.6).
- A newer Unity 6 editor can open the project and upgrade it.
- Do not open it in Unity 2022 or in Unity 7. Unity 7 drops the built-in render pipeline this project uses.

Install that editor with **Windows Build Support (Mono)** if you will make a PC build. IL2CPP is not required to press Play.

The project uses the **built-in render pipeline** and two small unlit shaders (`VoidRaid/Unlit`, `VoidRaid/Particle`) so it can be checked in without a generated URP asset. Materials are unlit on purpose: one directional light, shadows off, no post-processing, 32 craft, a cap of 48 falling blocks, and firework bursts of 40 particles. That is the Quest Link budget for this slice. The PC renders the image and Link streams it.

## Open the project

1. Install Unity `6000.6.12f1` (or a newer 6.6/6.x editor) with the **Windows** build module.
2. Unity Hub → **Add** → **Add project from disk** → select this folder (the one that contains `Assets` and `Packages`).
3. If Hub offers to upgrade a newer 6.x editor, accept. If it asks for an editor older than 6000.6, install 6000.6.12f1 instead.
4. Wait until package import finishes. The first open pulls OpenXR, XR Plug-in Management, and Input System.
5. An editor script (`Void Raid/Enable OpenXR For Windows`) enables the **Windows** OpenXR loader, **Initialize XR on Startup**, single-pass instanced rendering, the **Oculus Touch Controller Profile**, and **Palm Pose**. Quest 3 Touch controllers over Link use the Oculus Touch profile.
6. Confirm it, do not skip this the first time:
   - **Edit → Project Settings → XR Plug-in Management**
   - Select the **Windows** tab (the monitor icon, not Android).
   - **OpenXR** is checked.
   - **Initialize XR on Startup** is checked.
   - Open **XR Plug-in Management → OpenXR**.
   - Under **Interaction Profiles**, **Oculus Touch Controller Profile** is enabled.
   - **Palm Pose** is enabled (this is the aim pose the gun barrel uses).
7. Open `Assets/VoidRaid/Scenes/VoidRaid.unity` if it is not already the open scene.
8. Press **Play**.

If the script did not run, use the menu **Void Raid → Enable OpenXR For Windows**, then check the steps above by hand.

## What you play

You stand behind a glowing defensive line. Four **bulkheads** (block walls) sit in front of you. A grid of 8 by 4 craft marches sideways and steps toward the line. You shoot them. They shoot back, slowly, at the line rather than at your exact position, so stepping behind a bulkhead blocks the shot and stepping into a gap does not.

- Clear the wave and the next one is faster.
- Three lives. A shot that reaches you, or a craft that reaches the line, costs a life.
- No lives left is game over. Fire or `R` starts again. The aim mode you picked stays for this session (until you stop Play, or quit a built player).

### Aim modes

Same rules. Only the sheet of craft moves.

| Mode | What you do |
| --- | --- |
| **Skyward** | The craft are overhead. Look up and shoot up. Their shots come down toward the line. |
| **Horizon** | The craft are a short sheet at eye level. Look forward and shoot with your arms down. Their shots travel flat toward the line. |

Pick one on the two plates before the first wave (point and pull the trigger, or press `1` / `2`). Change it during a run with the face buttons or `1` / `2` / `Tab`. The choice is kept for restarts inside the same Play session.

### Craft

Built from cubes, not sprites.

| Craft | How it looks | Score | When it dies |
| --- | --- | --- | --- |
| **Cinder** | Teal block hull, the usual craft. Most of the wave. | 100 | Breaks into blocks that fall and hit the floor. |
| **Prism** | Four per wave. A spire of blocks that cycles color. | 500 | Multicolor firework. Same burst in Skyward and Horizon. |

The HUD lists both scores.

## Controls

### Quest 3 on Link (either hand)

| Input | Action |
| --- | --- |
| Trigger | Fire. On the title plates, trigger selects that aim mode. |
| A (right) or X (left) | Toggle Skyward / Horizon. |
| Thumbstick left / right | Strafe along the line. You can also walk in your play space. |
| B or Y | Restart after game over. |
| Crouch | Physical. Duck behind a bulkhead. |

Point the controller where you want the shot to go. The barrel on the controller is the aim line. If the shot comes out of the grip instead of the barrel, Palm Pose is off. Turn it on under OpenXR interaction profiles and press Play again.

### Desktop, no headset

Used when Play starts and no OpenXR display is running. This is the fallback, not the target.

| Input | Action |
| --- | --- |
| Click the Game view | Capture the mouse. |
| Mouse | Look. |
| Left click or Space | Fire. On the plates, click selects the one you are looking at. |
| `1` | Skyward. |
| `2` | Horizon. |
| Tab | Toggle aim mode. |
| A / D or arrows | Strafe. |
| C | Crouch. |
| Enter | Start the highlighted plate. |
| R | Restart after game over. |
| Esc | Release the mouse. |

## Quest 3 over Link — play from the Unity Editor

Do this on the Windows PC that will render the game. The Quest 3 is only the display and the controllers.

### One-time PC setup

1. Install the **Meta Quest** PC software (the app Meta ships for Quest Link) from [meta.com/quest/setup](https://www.meta.com/quest/setup/).
2. In that PC app, open **Settings** (gear) → **General** → **OpenXR Runtime**.
3. Click **Set Meta Quest Link as active**. Older builds of the app label that same button **Set Oculus as active**. Leave Link as the OpenXR runtime unless you are using the SteamVR path below.

### Cable

1. Put on the Quest 3.
2. Plug a USB-C cable from the headset into the PC. Prefer a cable Meta lists as Link-capable.
3. In the headset, accept the USB prompt (**Allow** / enable Quest Link).
4. When the headset asks to launch Link, choose **Launch**.
5. You should leave the standalone Quest home and see the Link PC home (a windowed PC environment), not a flat 2D panel of the desktop only.

### Air Link

1. Put the Quest 3 and the PC on the same 5 GHz (or 6 GHz) network. The PC should be on Ethernet if you can.
2. In the headset: **Settings → System → Quest Link** and turn **Air Link** on. (If that page is not there, open **Quick Settings** from the clock / menu bar and choose **Quest Link**.)
3. **Quick Settings → Quest Link → your PC → Launch**.
4. Pair the PC if this is the first time. You should arrive in the Link PC home.

### Press Play

1. Headset is inside Link. You can see the Link environment.
2. On the PC, Unity is open on this project, scene `Assets/VoidRaid/Scenes/VoidRaid.unity`.
3. Click **Play**.
4. Put the headset back on. Void Raid should be in the headset, with a flat mirror in Unity's Game view.
5. Point at **SKYWARD** or **HORIZON** and pull the trigger.

If the Game view runs and the headset stays in the Link home:

- The active OpenXR runtime is not Quest Link. Repeat the runtime button in the Meta PC app.
- OpenXR is not checked on the **Windows** tab of XR Plug-in Management.
- The headset is still in the standalone home. Launch Link again.
- Close SteamVR if it has taken the OpenXR runtime and you meant to use Link directly.

Stop Play from the Unity editor. Taking the headset off does not always stop the editor.

## Quest 3 over Link — Windows build

1. Link is working (the steps above) and OpenXR is enabled for Windows.
2. **File → Build Profiles**.
3. Select **Windows**. If it is not the active profile, click **Switch Platform** and wait.
4. The scene list includes `Assets/VoidRaid/Scenes/VoidRaid.unity`. If it does not, click **Add Open Scenes** or run **Void Raid → Enable OpenXR For Windows**.
5. Click **Build**. Choose a folder **outside** `Assets`, for example `Builds/Windows`.
6. Start **Quest Link** (cable or Air Link) so the headset is in the Link home.
7. Run `Void Raid.exe`.
8. The headset should enter the game. Close the PC window to quit.

The player is windowed so the PC mirror is a normal window. The game keeps running when that window is not focused, which Link needs.

## Optional: SteamVR instead of Link's own runtime

Still Quest 3, still Link or Air Link, but SteamVR is the OpenXR runtime Unity talks to.

1. Install Steam and **SteamVR**.
2. Start Quest Link first, so the PC already has the headset.
3. Start SteamVR.
4. In SteamVR: **Settings → OpenXR → Set SteamVR as the OpenXR runtime**.
5. SteamVR's status window should list the Quest, not "headset not found".
6. Press Play in Unity, or run the Windows exe.
7. To go back to Link without SteamVR, open the Meta PC app and click **Set Meta Quest Link as active** again.

## Later: Quest standalone

Not this slice. A later Android port would need:

- Android Build Support, IL2CPP, ARM64, minimum API 32.
- OpenXR enabled on the **Android** tab, plus the OpenXR **Meta Quest** feature group (Meta Quest Support). That feature group is only for a headset build, which is why it is off here.
- Interaction profiles: Oculus Touch, and Quest Touch Plus if you want the extra buttons.
- A VR-only manifest entry so the apk launches in immersive mode, then sideload with Meta Quest Developer Hub or `adb install`.
- A mobile pass (URP, foveation, ASTC) if the PC unlit scene is heavier than a Quest GPU should draw itself. Link does not need that, because the PC draws it.

## Layout

`CabinetHost` is the arcade front door. It mounts one cabinet. This slice registers **Void Raid** (`void-raid`) only. Another cabinet later implements `IArcadeCabinet` and gets its own scene or id. `ArcadeSession` holds the aim mode for the play session.

| Path | Role |
| --- | --- |
| `Assets/VoidRaid/Scenes/VoidRaid.unity` | The one playable scene. A host object boots the match. |
| `Assets/VoidRaid/Scripts/Runtime` | Game code (`VoidRaid.Runtime`). |
| `Assets/VoidRaid/Scripts/Editor/OpenXrWindowsSetup.cs` | Enables Windows OpenXR on import. |
| `Assets/VoidRaid/Shaders` | Unlit color and additive particles, both single-pass instanced. |

## What was not verified

Unity Editor is not installed on the machine that assembled this project. **The scripts were not compiled. Play mode was not run. No headset was connected.** Do not treat this as a tested Quest 3 build until you press Play on a Windows PC with Link active.

The desktop path is there so the match can be tried with a mouse when the headset is off. That path was not run either.
