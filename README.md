# HyperEmu

**Use one DualShock 4 as a DualSense, DualSense Edge or Xbox 360 controller on Windows.** Connect over USB or Bluetooth, pick an output and save a different choice for each game.

[**Download Windows setup**](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/main/downloads/HyperEmuSetup.exe) · [**Download portable ZIP**](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/main/downloads/HyperEmu-Portable-2.2.6-win-x64.zip) · [Troubleshooting](#troubleshooting) · [Build from source](#build-from-source)

**Windows x64** � Installer 2.2.7 � Portable 2.2.6 � [Checksums and instructions](downloads/) � [GitHub Releases](https://github.com/nxtArnav-sharma/HyperEMU/releases)

![HyperEmu in dark mode with the controller viewer, virtual output selector and emulation controls](docs/controller.png)

## Choose an edition

Both editions support Windows x64 and the same controller features. Close the other edition from the system tray before switching.

| | [Installed edition](https://github.com/nxtArnav-sharma/HyperEMU/tree/installer) | [Portable edition](https://github.com/nxtArnav-sharma/HyperEMU/tree/portable) |
|---|---|---|
| Best for | A regular setup on one PC | A folder you manage yourself |
| First download | `HyperEmuSetup.exe` includes the launcher, app and .NET runtime | `HyperEmu.Launcher.exe` and the app are bundled in the ZIP |
| Prerequisites | Setup can run offline | [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) |
| Open the app | Start menu or desktop → launcher → **Launch HyperEmu** | Extract the ZIP and open the launcher → **Launch HyperEmu** |
| Settings and profiles | `%LOCALAPPDATA%\HyperEmu` | `Config` beside the launcher |
| Maintenance | Rerun setup to repair or uninstall | Launcher menu for verification, repair and app rollback |

**New to HyperEmu?** Choose the installer. Both editions need separate Windows components for virtual output. Portable users still install system drivers on each PC.

## From controller to game

HyperEmu reads your physical DualShock 4, sends input to a virtual controller through VIIPER and USBip, and uses HidHide to keep games from receiving the same input twice. Only one virtual output runs at a time.

| Choose | When to use it |
|---|---|
| **DualSense** | Start here if a game supports a PS5 controller on PC and you want PlayStation prompts. |
| **DualSense Edge** | Use this when a game explicitly recognizes the Edge device. The physical controls are still those of your DS4. |
| **Xbox 360** | Choose this for XInput games or when a game ignores both Sony outputs. Expect Xbox prompts in many titles. |

**The game chooses the button icons.** A game that only reads XInput may ignore both PlayStation outputs. Changing the 3D viewer does not change the virtual controller. HyperEmu does not replace game textures or patch game files.

## First session

1. Close the game, Playnite and other controller mappers. If Steam Input is also mapping this controller, disable it for the game.
2. Launch HyperEmu and open **Settings → Drivers & updates**. Download any missing **USBip** and **HidHide** installers. Run the verified files selected in Explorer and approve the Windows prompts. Restart Windows if requested.
3. Return to Settings, install **VIIPER** and select **Refresh**. Confirm that all three components are detected.
4. Plug in a USB data cable or pair the DS4 through Windows Bluetooth. To enter pairing mode, hold **SHARE + PS** until the lightbar flashes.
5. In **Controller**, choose the virtual output and select **Start emulation**. Once connected, open the game. Restart Playnite after the first setup so it refreshes its controller list.

> [!IMPORTANT]
> HidHide keeps the physical DS4 hidden after you stop emulation or exit. USB and Bluetooth use different device IDs, so start emulation once for each connection you use. To play directly with the physical pad again, clear that DS4 in HidHide Configuration Client and reconnect it. Leave the virtual controller visible.

## Tune the controller

![Light mode calibration page with separate stick deadzones, gyro calibration, motor tests and lightbar controls](docs/calibration.png)

| Goal | Controls |
|---|---|
| Stop a character walking on its own | Release both sticks and select **Center sticks**. Raise the affected stick's deadzone only until the movement stops. |
| Steady the motion preview | Lay the pad flat, select **Calibrate gyro**, then use **Recenter** while level. Gyro smoothing affects the preview. Relative rotation can drift over time. |
| Check vibration | Use **Test heavy** and **Test light** to pulse each motor for 450 ms. Adjust the strengths independently. |
| Adjust the lightbar | Choose a color, battery mode or off, then set brightness. Bluetooth battery readings are approximate. |
| Reduce rendering work | **Stop motion** releases the live scene while emulation continues. Compact view, minimizing, tray mode and leaving the page also suspend the 3D preview. |

**Start motion** works without emulation. Drag to orbit, scroll to zoom and expand the viewer for a larger view. Press **Esc** to return. The public build includes a procedural 3D controller. The input report interval shown in Calibration measures reports reaching the app, not end-to-end game latency.

## Automate a game setup

Suppose one game supports DualSense and another only accepts Xbox input. In **Settings → Games**, select **Add game** for each game executable. Click the assigned output to cycle through the three choices. Use the executable that stays running during play. Profiles match the full path.

- **Standalone games.** Keep HyperEmu running in the tray. An automatic session ends when the matched game exits. Manual sessions take precedence. For games that only scan controllers at startup, start emulation before opening the game.
- **Playnite.** Enable the integration and restart Playnite. HyperEmu adds a PowerShell extension to the per-user Playnite Extensions folder. It can start HyperEmu minimized when a game launches. Restart Playnite again after disabling the integration.
- **Desktop.** Choose light, dark or Windows appearance. Enable automatic reconnection, low battery alerts, minimized startup or close to tray. Double-click the tray icon to reopen the window. Right-click it to exit.
- **Inactivity.** The idle timeout ends the controller session and switches off its lightbar without unpairing Bluetooth. Choose **Never** for long cutscenes.

## Troubleshooting

| Symptom | First checks |
|---|---|
| Two controllers or double input | Close other mappers. In HidHide, turn off inverse mode, keep games and Playnite out of exceptions, and leave the virtual output visible. Restart the game. |
| Controller works in HyperEmu but the game ignores it | Try Xbox 360 output and restart the game after emulation connects. |
| DS4 missing after exit | Clear its physical device entry in HidHide and reconnect. Check the entry for the connection type in use. |
| Driver update did not apply | Run the downloaded Windows installer, restart if prompted, then select **Refresh**. **Roll back VIIPER** restores a previous verified server when available. Windows driver rollback is separate. |
| Launcher says HyperEmu is running | Exit from the tray, including any other edition, before updating or repairing. |

**Settings → Local diagnostics** opens the active data folder. For a [bug report](https://github.com/nxtArnav-sharma/HyperEMU/issues), include the edition, version, USB or Bluetooth, chosen output and steps to reproduce. Review `events.log` before sharing. Remove personal paths and device identifiers. Keep `server.json` private.

## Updates and system changes

The launcher checks its own branch for a signed manifest and verifies the downloaded files against SHA-256 digests. The initial Windows executables do not carry a trusted Authenticode publisher certificate. See the [installer](https://github.com/nxtArnav-sharma/HyperEMU/tree/installer) and [portable](https://github.com/nxtArnav-sharma/HyperEMU/tree/portable) pages for current hashes and exact source revisions.

The app separately checks upstream GitHub releases for installed components. Downloads are checked against upstream SHA-256 digests. Windows driver changes require approval. VIIPER runs locally on loopback ports `32541` and `32542`. Rolling back VIIPER pauses automatic replacement until a manual update.

## Build from source

Use Windows x64 and the .NET 10 SDK. From the repository root, build the standalone development app with PowerShell.

```powershell
dotnet publish HyperEmu/HyperEmu.csproj -c Release -o out/App
.\out\App\HyperEmu.exe
```

The development app requires the .NET 10 Desktop Runtime. To build a complete distribution, follow the [installed build and verification guide](Installer/README.md) or [portable build and signing guide](PORTABLE.md).

| Source | What lives here |
|---|---|
| [HyperEmu](HyperEmu/) | DS4 input, output sessions, calibration, game profiles and the WPF interface |
| [Launcher](Launcher/) | Controller showcase, launch controls and update verification |
| [Installer](Installer/) | Setup, shortcuts, installed launcher, repair, removal and screenshot tests |
| [Brand](Brand/) | Shared artwork, styling and GitHub transport |

The `main` branch holds source and [packaged downloads](downloads/). The `installer` and `portable` branches publish separate packages. Each package links to its matching source commit.

<details>
<summary>Optional local models and development signing</summary>

Only use models you have permission to use. The public packages exclude the separately licensed high-detail meshes. For local builds, run the export scripts from the repository root in Blender 5.2 with script auto-execution disabled. Open the corresponding Blendkit file for `export_model.py` or `export_xbox.py`. The PS4 exporter reads `assets/DS4.glb`. Keep generated meshes, textures and stills local and rebuild after exporting.

Local builds are unsigned by default. `SignLocal.ps1` uses a temporary self-signed certificate that Windows does not trust by default.

</details>

## Credits and license

HyperEmu adapts DS4Windows Nexus code by **EmuCores and contributors**. It uses **VIIPER** by Alia5, **HidHide** by nefarius and Eric Korff de Gidts, **USBip for Windows** by vadimgrn and **HIDSharp** by James F. Bellinger. [Full credits, upstream repositories and artwork terms](CREDITS.md).

© 2026 Lesserkeyofsolomon/ArnavSharma. All rights reserved except as granted under the [GNU GPLv3](LICENSE). HyperEmu is independent of Sony and Microsoft.
