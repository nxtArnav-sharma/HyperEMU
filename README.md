# HyperEmu Portable · 2.2.6

**Keep your controller profiles and app together in one folder.** HyperEmu turns one USB or Bluetooth DualShock 4 into a virtual DualSense, DualSense Edge or Xbox 360 controller on Windows x64.

[**Download HyperEmu.Launcher.exe**](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/portable/HyperEmu.Launcher.exe) · [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) · [Prefer a Windows installer?](https://github.com/nxtArnav-sharma/HyperEMU/tree/installer)

![Portable launcher in light mode with the Launch HyperEmu button](docs/portable.png)

## Get started

1. Install the **.NET 10 Desktop Runtime for Windows x64** if it is missing. The [installed edition](https://github.com/nxtArnav-sharma/HyperEMU/tree/installer) includes its own runtime.
2. Create a dedicated writable folder such as `D:\Apps\HyperEmu`. Save **HyperEmu.Launcher.exe** there. Keep the filename unchanged.
3. Exit any existing HyperEmu session from the tray, then start the launcher. Choose **Download HyperEmu**. The launcher checks the signed manifest, downloads the app and verifies it before extraction.
4. Select **Launch HyperEmu**. The launcher exits once the app opens. Enable **Quick launch** in the launcher settings to open the app automatically when the local build is verified and up to date.

You only need the launcher to begin. `HyperEmu.zip` is an update package that the launcher manages. Leave the retained ZIP and manifest in place for offline verification.

## Connect a controller

**Portable still requires Windows drivers.** Set up each PC separately. Close other mappers and your game before first use.

1. In **Settings → Drivers & updates**, download the missing **USBip** and **HidHide** installers. Open the selected files in Explorer and approve Windows setup. Restart if prompted.
2. Install **VIIPER** in HyperEmu and select **Refresh**. Connect the DS4 with a USB data cable or pair it over Bluetooth.
3. Pick **DualSense** or **DualSense Edge** for a game that supports that device. Try **Xbox 360** for XInput games. Select **Start emulation** before starting the game.

The game decides which button icons to show. Changing the motion preview leaves the virtual output unchanged.

> [!IMPORTANT]
> HidHide keeps the physical controller hidden after exit. Start emulation once for USB and once for Bluetooth if you use both. To use the DS4 directly again, clear its entry in HidHide Configuration Client and reconnect it. Keep the virtual output visible.

## What you can do

- **Tune the pad.** Center sticks, set independent deadzones, calibrate the gyro, test both vibration motors and adjust the lightbar.
- **See motion.** Start the live 3D preview without emulation. Stop it to release the scene while continuing to play. The public build uses the built-in controller model.
- **Remember games.** Assign an output to each game executable under **Settings → Games**. Keep HyperEmu running in the tray or enable Playnite integration and restart Playnite.
- **Make it quieter.** Choose light, dark or Windows appearance, reduce launcher motion, use compact view and set an idle timeout.

[Full controller guide](https://github.com/nxtArnav-sharma/HyperEMU/tree/main#first-session) · [Troubleshooting](https://github.com/nxtArnav-sharma/HyperEMU/tree/main#troubleshooting)

## What travels with the folder?

| Path | Purpose |
|---|---|
| `HyperEmu.Launcher.exe` | Opens HyperEmu and checks this branch for updates |
| `App\` | Verified application files, local package and signed manifest. Keep extra files out of this folder. |
| `Config\` | Preferences, game profiles, diagnostics, component downloads and local VIIPER data. Keep this folder private. |
| `Updates\` | Downloads, staging files and the previous app when available |
| `Assets\` | Optional local artwork and models, if supplied separately |

**Moving to another folder or PC**

1. Turn off **Start minimized with Windows** and **Playnite integration** if enabled. Restart Playnite and exit HyperEmu from the tray.
2. Copy the entire folder. Keep the original until you have verified the new copy. For a settings-only backup, save `Config\options.json` and `Config\output.txt`.
3. Launch from the new path. Check drivers, refresh any game profiles whose executable paths changed, then re-enable the integrations you use. HidHide registers the app by path, so check its application list after a move.

**Switching from the installed edition?** Use **Import previous settings** in the portable launcher's settings menu. It copies missing `options.json` and `output.txt` from `%LOCALAPPDATA%\HyperEmu` and preserves existing portable files.

**Removing the portable copy?** Disable the integrations above, exit the app and back up any settings you want. Removing the folder leaves Windows drivers and HidHide rules in place.

## Updates, offline use and recovery

The launcher checks this branch at startup. If the launcher itself needs updating, it updates first and checks again after restarting. Exit HyperEmu through its tray menu before replacing files.

| Situation | What to do |
|---|---|
| No internet | Use the previously verified local installation. First launch, repairs and new downloads require a connection. |
| Unsure which copy is open | Choose **••• → Copy portable folder path**. |
| A file is missing or damaged | Choose **Verify files and check updates**, then **Repair app** while online. |
| Want to defer a new build | Choose **Launch current version** if local verification passed. |
| A new app build causes problems | Choose **Roll back app** when a previous verified app is available. This restores the app only. |
| A VIIPER update causes problems | Use **Settings → Roll back VIIPER** in the app if a previous verified server exists. |

## Verify this download

The [signed manifest](manifest.json) covers the launcher and app archive hashes. The initial executable has no Windows-trusted Authenticode publisher certificate. To check the initial download, open PowerShell in the launcher folder.

```powershell
(Get-FileHash -Algorithm SHA256 -LiteralPath '.\HyperEmu.Launcher.exe').Hash
```

Compare the result with the first line below. If it differs, stop and download the matching version again.

```text
70E1296A27772E694FF7CA5C2DED0440E375D8F5F8B60D28B2BF003CA4F9DD40  HyperEmu.Launcher.exe
32426D7024FF41464D7AE8C8500798A308512FE477C652F719CB2A764BA1BAE3  HyperEmu.zip
```

## Project links

[Exact 2.2.6 source](https://github.com/nxtArnav-sharma/HyperEMU/tree/7d095a98a2c48c4ae1e304c5ef900e3a7a2636fe) · [Build instructions](https://github.com/nxtArnav-sharma/HyperEMU/blob/7d095a98a2c48c4ae1e304c5ef900e3a7a2636fe/PORTABLE.md) · [Report a problem](https://github.com/nxtArnav-sharma/HyperEMU/issues) · [Credits](CREDITS.md)

HyperEmu builds on DS4Windows Nexus by EmuCores and uses VIIPER, USBip, HidHide and HIDSharp. © 2026 Lesserkeyofsolomon/ArnavSharma. All rights reserved except as granted under the [GNU GPLv3](LICENSE).
