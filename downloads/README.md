# Windows x64 downloads

| Edition | Download | Getting started |
|---|---|---|
| Installed 2.2.7 | [HyperEmuSetup.exe](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/main/downloads/HyperEmuSetup.exe) | Run setup, choose **Open launcher**, then **Launch HyperEmu**. The .NET runtime is included. |
| Portable 2.2.6 | [Portable ZIP](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/main/downloads/HyperEmu-Portable-2.2.6-win-x64.zip) | Extract the entire ZIP to a writable folder and run **HyperEmu.Launcher.exe**. Requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). |

Both editions include the app and launcher. They use separate update channels. Exit other copies from the tray before switching editions. Controller drivers are managed in **Settings → Drivers & updates** and may require administrator approval and a restart.

The portable folder includes a verified copy of the app and its original update archive. Keep the App folder intact. The launcher-only download is also available on the [portable branch](https://github.com/nxtArnav-sharma/HyperEMU/tree/portable).

## Verify the download

Compare the SHA-256 hash of the downloaded file with [SHA256SUMS.txt](SHA256SUMS.txt). The initial Windows executables have no trusted Authenticode publisher certificate. The launchers verify signed update manifests.

[Installer source](https://github.com/nxtArnav-sharma/HyperEMU/tree/caa009baba3c2518bef620a043c2ce1e4c70239c) · [Portable source](https://github.com/nxtArnav-sharma/HyperEMU/tree/7d095a98a2c48c4ae1e304c5ef900e3a7a2636fe) · [GPLv3](../LICENSE) · [Credits](../CREDITS.md)
