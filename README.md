# HyperEmu Portable 2.2.6

[Download the launcher](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/portable/HyperEmu.Launcher.exe) into an empty writable folder. Requires Windows x64 and the .NET 10 Desktop Runtime. Run the launcher and select Download HyperEmu. Close older copies from the tray first. Windows driver setup may require elevation and a restart.

Controller-only build. Includes the launcher menu fix, Bluetooth motion calibration and connection fixes. Update both the launcher and app.

[Corresponding GPLv3 source and build instructions](https://github.com/nxtArnav-sharma/HyperEMU/tree/7d095a98a2c48c4ae1e304c5ef900e3a7a2636fe) · [Credits](CREDITS.md)

The launcher checks the signed manifest on each start. The signature covers the SHA-256 digests below. These files do not use a Windows trusted publisher certificate.

- Launcher SHA-256 70E1296A27772E694FF7CA5C2DED0440E375D8F5F8B60D28B2BF003CA4F9DD40
- App archive SHA-256 32426D7024FF41464D7AE8C8500798A308512FE477C652F719CB2A764BA1BAE3

The zip is an update payload. Let the launcher extract and verify it. Optional private controller models are excluded.
