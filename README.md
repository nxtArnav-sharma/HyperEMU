# HyperEmu

HyperEmu connects one Sony DualShock 4 to Windows games through a virtual DualSense, DualSense Edge or Xbox 360 controller. It supports USB and Bluetooth. The game decides which button prompts appear.

© 2026 Lesserkeyofsolomon/ArnavSharma. All rights reserved except as granted under [GNU GPLv3](LICENSE). See [Credits](CREDITS.md) for upstream authors and licenses.

## Portable edition

[Download HyperEmu Launcher](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/portable/HyperEmu.Launcher.exe) for Windows x64 with the .NET 10 Desktop Runtime. Save it in a dedicated writable folder. Exit older copies from the tray before starting. See [portable instructions](PORTABLE.md) and [package details](https://github.com/nxtArnav-sharma/HyperEMU/tree/portable).

The main branch holds source. The portable branch holds signed portable packages. The installer branch is reserved for a future installed edition.

## Build

Use the .NET 10 SDK on Windows x64. Run the following from the repository root.

```powershell
dotnet publish HyperEmu/HyperEmu.csproj -c Release -o App
```

Open `App/HyperEmu.exe` with the .NET 10 Desktop Runtime installed. The main branch is source-only. The optional high-detail controller models are not part of the GPL source distribution. The app works without them. The public build includes a simple procedural motion viewer.

## Controller

1. Exit DS4Windows and any other controller mapper. Close Playnite and the game before first setup.
2. For virtual output, use Settings to download the USBip and HidHide installers and open each in Explorer. Restart Windows, install VIIPER in Settings and refresh. HyperEmu checks the existing Nexus copy against the upstream digest before reuse.
3. Connect via USB data cable or pair in Windows Bluetooth. Select an output and click Start emulation. Restart Playnite after the first connection. If the game also uses Steam Input, avoid enabling a second mapper.
4. When optional models are installed, the model selector cycles through available views. This changes only the viewer. The lower selector changes what games detect. Games choose their own button prompts.
5. Start motion works without emulation. Drag to orbit, scroll to zoom and use the expand button for fullscreen. Escape returns to the regular view. Recenter with the controller level. The model shows relative rotation. Gyros may drift over time.
6. Stop motion releases the live scene, stops the preview timer and shows a still image. Emulation can keep running. Minimize, compact view, tray and other pages also suspend 3D rendering.

## Calibration

Opening Calibration reads the physical controller. Release both sticks before centering. Place it flat before gyro calibration. Adjust each radial deadzone just enough to cancel drift. Smoothing affects the preview. The rate and interval show input reports arriving at HyperEmu, not total game latency.

Test each motor with a 450 ms pulse. Lightbar colors apply while HyperEmu reads the device. The DualSense preview and PS4 strip follow the chosen color. Battery estimates are coarse. Bluetooth alerts use thresholds of 20%, 10% and 5%. The DS4 may skip the final threshold before discharge.

## Settings

- Close to tray keeps emulation running. Double-click the tray icon to reopen. Right-click for start, stop and exit. Optional Windows startup creates a shortcut only for the current user.
- Idle timeout stops HyperEmu's active controller session and switches off its lightbar. It does not unpair the DS4 or force Windows to disconnect Bluetooth. Leave it at Never for games with long cutscenes.
- Add game selects an executable. Click its assigned controller to cycle outputs. Match uses the full executable path. HyperEmu must be running for standalone game detection. Automatic sessions end after matched games exit. Manual sessions take precedence.
- Optional Playnite integration creates a HyperEmu PowerShell extension in the standard per-user Playnite Extensions folder. Restart Playnite after switching it on or off. The extension can start HyperEmu in the tray at game launch. An executable profile can override the selected output. Some games detect controllers only during startup. Start emulation first for those games.
- Driver checks use the official GitHub releases of nefarius/HidHide, vadimgrn/usbip-win2 and Alia5/VIIPER. SHA-256 is checked before staging updates. Driver installers still require manual Windows approval. Roll back VIIPER restores the previous verified copy after an update and pauses automatic VIIPER replacement until a manual update. Windows driver rollback is separate.
- Local diagnostics opens the per-user HyperEmu directory. The event log rotates at 128 KiB. A Windows job object closes the private VIIPER process after an app crash. The next launch reports an interrupted session. VIIPER uses loopback ports 32541 and 32542.

## HidHide

When installed, HidHide registers the current HyperEmu.exe path and hides the active DS4 instance. Enabling global hiding also affects existing device rules. USB and Bluetooth have separate IDs. Start once per connection type. Keep Playnite and games out of the HidHide exceptions list. Disable inverse mode. Stop emulation leaves hiding enabled. To use the DS4 directly after exit, uncheck that DS4 in HidHide Configuration Client and reconnect. Never hide virtual output.

## Build and assets

Local builds are unsigned unless you explicitly run SignLocal.ps1. That script uses a temporary self-signed certificate. Windows does not trust this certificate by default.

HyperEmu adapts parts of DS4Windows Nexus by EmuCores. The Credits tab and driver setup identify upstream contributors. See [CREDITS.md](CREDITS.md).

## Optional local models

If you have permission to use the corresponding assets, run the Blender 5.2 export scripts from the repository root with script auto-execution disabled. Open the corresponding Blendkit file for `export_model.py` or `export_xbox.py`. The PS4 exporter reads `assets/DS4.glb`. Keep generated meshes, textures and stills local. Rebuild after generating the assets. Keep all published files beside the executable.
