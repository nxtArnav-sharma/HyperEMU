# HyperEmu Portable 2.2.3

[Download the launcher](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/portable/HyperEmu.Launcher.exe) into an empty writable folder. Requires Windows x64 and the .NET 10 Desktop Runtime. Run the launcher and select Download HyperEmu. Close older copies from the tray first. Windows driver setup may require elevation and a restart.

Fix Bluetooth DS4 motion drift and repeated VIIPER disconnections. Keep the controller still for half a second when starting motion.

[Corresponding GPLv3 source and build instructions](https://github.com/nxtArnav-sharma/HyperEMU/tree/fcd4608a86fc95cb724d8dbe9e8d20d457bde1de) · [Credits](CREDITS.md)

The launcher checks the signed manifest on each start. The signature covers the SHA-256 digests below. These files do not use a Windows trusted publisher certificate.

- Launcher SHA-256 FB0F1CD8F42BB0D0631FA4764AB17F333891FE83C8117B0E226128296A1FEC97
- App archive SHA-256 1F50E670F6C97075C6CE3E1BA44FD5A8BB872CE2AF78CDCBA991A0037826C148

The zip is an update payload. Let the launcher extract and verify it. Optional private controller models are excluded.
