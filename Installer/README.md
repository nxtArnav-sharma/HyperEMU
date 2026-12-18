# HyperEmu installed edition

Build on Windows x64 with the .NET 10.0.405 SDK and runtime packs 10.0.16. From the repository root run

    dotnet publish Installer/Installer.csproj -c Release -o out/setup

HyperEmuSetup.exe includes the .NET runtime, launcher, app, GPLv3 license and third-party notices. It uses the built-in motion preview. Private controller meshes and third-party drivers are excluded.

## How it works

Quick installation uses %LOCALAPPDATA%\Programs\HyperEmu. Custom installation creates a HyperEmu subfolder under the chosen local folder unless it already has that name. Installation is per user. Desktop shortcuts are optional and sign-in startup is off by default.

Setup installs two identical self-contained binaries with different entry points selected by their filenames. This keeps both components on the same build. The Start menu, desktop, sign-in startup, optional Playnite integration and setup completion all invoke HyperEmu Launcher.exe. Opening HyperEmu.exe manually redirects to the launcher. The launcher verifies the app against its own binary and starts HyperEmu.exe in a separate process. The launcher exits after handoff.

The installed launcher checks the installer branch on startup. Its signed manifest identifies the installed edition, version, source and setup SHA-256. The user chooses when to download and run setup. The portable feed is independent. A verified local app can launch offline. To repair offline run the current setup again.

Exit the app from the system tray and close the launcher before repair or removal. Use setup or Windows Installed apps to uninstall. Profiles and diagnostics in %LOCALAPPDATA%\HyperEmu and separately installed drivers are retained.

## Verification

From an empty writable output directory run HyperEmuSetup.exe --gallery and wait for exit code 0. The test writes setup screenshots, an Installed subfolder of launcher and application previews and verification.txt. It uses a temporary installation, isolated shortcut folders and a temporary current-user registry key. The custom path in the screenshot uses an example account. Run HyperEmuSetup.exe --verify-installer-feed after publication to verify the signed manifest and the downloaded setup against the local binary.
