# HyperEmu for Windows · 2.2.7

**Install the launcher and controller app in one step.** Use one DualShock 4 over USB or Bluetooth and choose the virtual controller each game sees. Setup includes the .NET runtime and installs for your Windows account.

[**Download HyperEmuSetup.exe**](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/installer/HyperEmuSetup.exe) · [SHA-256](HyperEmuSetup.sha256) · [Portable edition](https://github.com/nxtArnav-sharma/HyperEMU/tree/portable) · [Full project guide](https://github.com/nxtArnav-sharma/HyperEMU/tree/main)

![HyperEmu Setup with Quick Installation and Custom Installation](docs/welcome.png)

| Before you install | What to expect |
|---|---|
| System | Windows x64, one Sony DualShock 4 and a USB data cable or Bluetooth |
| Space | About 77 MB to download and 156 MB for a fresh installation. Allow extra room for updates and driver downloads. |
| Internet | Setup runs offline. Downloading missing drivers and checking for updates require a connection. |
| Permissions | The default installation is per user. Windows driver setup may require administrator approval and a restart. |

## Choose where HyperEmu goes

Exit any running HyperEmu copy from the system tray. Open `HyperEmuSetup.exe` and choose one of the two paths.

- **Quick Installation** uses `%LOCALAPPDATA%\Programs\HyperEmu`. The Start menu shortcut is included. You can clear **Create a desktop shortcut** before starting.
- **Custom Installation** lets you select another local drive or folder, review available space and choose whether to start minimized when you sign in. Startup is off by default.

![Custom installation showing the example destination, space check and optional shortcuts](docs/custom.png)

Setup creates a `HyperEmu` subfolder unless the chosen folder already has that name. Use an empty destination for a fresh install. Keep any existing portable copy in its own folder.

## Open the launcher first

Select **Open launcher** when setup finishes. On subsequent launches, use the Start menu or desktop shortcut. Choose **Launch HyperEmu** to start the controller app. The launcher checks the app files and exits after the handoff.

![Installed edition launcher in dark mode with the Launch HyperEmu button](docs/launcher.png)

| If you want to… | Choose |
|---|---|
| Open the app automatically when up to date | Launcher settings → **Quick launch** |
| Start quietly when you sign in | HyperEmu → **Settings → Start minimized with Windows** |
| Keep emulation running after closing the window | HyperEmu → **Settings → Close to tray** |
| Change the launcher appearance | Launcher settings → **Follow Windows theme**, **Obsidian dark** or **Porcelain light** |

Opening `HyperEmu.exe` directly also routes through `HyperEmu Launcher.exe`. Both files are required. They share a self-contained build, so matching file sizes are expected.

## Set up your DualShock 4

The installer includes HyperEmu and its launcher. Controller components are managed separately under **Settings → Drivers & updates**.

| Component | Purpose | First setup |
|---|---|---|
| [USBip for Windows](https://github.com/vadimgrn/usbip-win2) | Connects the virtual USB device to Windows | Download and run the installer selected in Explorer |
| [HidHide](https://github.com/nefarius/HidHide) | Hides the physical controller from games to prevent double input | Download and run the installer, then restart if requested |
| [VIIPER](https://github.com/Alia5/VIIPER) | Provides the virtual controller server | Select **Install** in HyperEmu, then **Refresh** |

1. Close other controller mappers and the game. Connect your DS4 over USB or pair it in Windows Bluetooth settings.
2. Choose **DualSense** or **DualSense Edge** for games that recognize them. Use **Xbox 360** for XInput games. The game chooses its own button prompts.
3. Select **Start emulation**, wait for the connection and launch your game. If a game scans for controllers only at startup, restart it after the virtual controller connects.

> [!IMPORTANT]
> HidHide remains active after HyperEmu exits. To use the physical controller directly, clear that DS4 in HidHide Configuration Client and reconnect it. USB and Bluetooth have separate device entries. Leave the virtual controller visible.

Next, try [stick and gyro calibration](https://github.com/nxtArnav-sharma/HyperEMU/tree/main#tune-the-controller), [per-game outputs and Playnite](https://github.com/nxtArnav-sharma/HyperEMU/tree/main#automate-a-game-setup) or the live 3D preview. **Stop motion** releases the scene without stopping emulation. The public build uses the built-in model.

## Update, repair or uninstall

The installed launcher checks the **installer** branch independently of portable updates. An already verified app can run offline.

| Task | Steps |
|---|---|
| Update both components | Select **Update HyperEmu** when offered. The launcher verifies the download and opens setup. Choose **Update or repair**. |
| Repair missing files | Use **••• → Repair installation** while online, or close the app and launcher and rerun this setup file. |
| Find settings and logs | Open **Settings → Local diagnostics** or browse to `%LOCALAPPDATA%\HyperEmu`. Keep `server.json` private. |
| Uninstall | Disable Playnite integration if enabled. Exit HyperEmu from the tray, close the launcher and use **Windows Settings → Apps → Installed apps → HyperEmu → Uninstall**. You can also rerun setup and select **Uninstall HyperEmu**. |

Uninstall removes the installed launcher, app, managed shortcuts and Windows registration. It keeps profiles, settings, separately installed drivers and your portable copy. Review HidHide rules if you plan to stop using emulation.

## Verify the installer

The [signed update manifest](manifest.json) identifies this edition, source revision and setup checksum. The Windows executable has no trusted Authenticode certificate, so Windows may show an unknown publisher warning. Check the initial download from PowerShell in the download folder.

```powershell
(Get-FileHash -Algorithm SHA256 -LiteralPath '.\HyperEmuSetup.exe').Hash
```

Expected SHA-256 for 2.2.7

```text
A32168E656BE2DCC3D19313D3957B695AD0833DB3CDAD6A06616ED6159C1D7C3
```

If the hash differs, do not run the file. Download a fresh copy and confirm the version.

## Project links

[Exact 2.2.7 source](https://github.com/nxtArnav-sharma/HyperEMU/tree/caa009baba3c2518bef620a043c2ce1e4c70239c) · [Build and verification instructions](https://github.com/nxtArnav-sharma/HyperEMU/blob/caa009baba3c2518bef620a043c2ce1e4c70239c/Installer/README.md) · [Troubleshooting](https://github.com/nxtArnav-sharma/HyperEMU/tree/main#troubleshooting) · [Report a problem](https://github.com/nxtArnav-sharma/HyperEMU/issues) · [Credits](CREDITS.md)

HyperEmu builds on DS4Windows Nexus by EmuCores and uses VIIPER, USBip, HidHide and HIDSharp. © 2026 Lesserkeyofsolomon/ArnavSharma. All rights reserved except as granted under the [GNU GPLv3](LICENSE).
