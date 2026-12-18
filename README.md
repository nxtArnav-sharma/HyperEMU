# HyperEmu Portable 2.2.1

[Download the launcher](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/portable/HyperEmu.Launcher.exe) into an empty writable folder. Requires Windows x64 and the .NET 10 Desktop Runtime. Run the launcher and select Download HyperEmu. Close older copies from the tray first. Windows driver setup may require elevation and a restart.

Improved GitHub connection fallback for launcher, app and driver updates. Includes the new maximized dashboard and animated portable launcher.

[Corresponding GPLv3 source and build instructions](https://github.com/nxtArnav-sharma/HyperEMU/tree/f72561e8ea71c092e50c6b474f07a80a9e80c7d2) · [Credits](CREDITS.md)

The launcher checks the signed manifest on each start. The signature covers the SHA-256 digests below. These files do not use a Windows trusted publisher certificate.

- Launcher SHA-256 94869E57A09E91000E87158F81A0A4285AAFD50B018B4FD929D6B9DAEE0DD458
- App archive SHA-256 C9568F322A07CF83309B958DE002BCF282308B25D1EC3A881165D0C1515937F3

The zip is an update payload. Let the launcher extract and verify it. Optional private controller models are excluded.
