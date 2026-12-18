# HyperEmu Portable 2.2.4

[Download the launcher](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/portable/HyperEmu.Launcher.exe) into an empty writable folder. Requires Windows x64 and the .NET 10 Desktop Runtime. Run the launcher and select Download HyperEmu. Close older copies from the tray first. Windows driver setup may require elevation and a restart.

Fix the white strip in the launcher menu. Overflow, settings and changelog now share the selected theme.

[Corresponding GPLv3 source and build instructions](https://github.com/nxtArnav-sharma/HyperEMU/tree/7bf04e240966d5e1f56c3425b605c4b64b3378a0) · [Credits](CREDITS.md)

The launcher checks the signed manifest on each start. The signature covers the SHA-256 digests below. These files do not use a Windows trusted publisher certificate.

- Launcher SHA-256 105BA04332B3122D245B0DFB4960C7D88DCF58C2A3208BAD4D79C9ED80B4B20E
- App archive SHA-256 8DDE2D9C66E0C27531224DCFB7026A787AA0DFF20483C60A96F1D65E967AADF8

The zip is an update payload. Let the launcher extract and verify it. Optional private controller models are excluded.
