// Adapted from DS4Windows Nexus by EmuCores and contributors (GPLv3).
// Modified for HyperEmu, 2026-12-17. Local VIIPER transport and connection lifecycle.
namespace Nexus.Viiper;

public static class ServerLaunch
{
    // Alia5's Windows GUI-launch init checks os.Args[1] before CLI parsing.
    // A leading option invokes its interactive wizard even when 'server' follows.
    public static string[] Arguments(string configPath, int apiPort, int usbPort, bool autoAttach = true, bool legacyAuth = false) =>
    [
        "server", "--config=" + configPath, "--update-notify=none", "--log.level=error", "--no-tray",
        "--api.addr=127.0.0.1:" + apiPort, "--usb.addr=127.0.0.1:" + usbPort,
        legacyAuth ? "--api.require-local-host-auth=true" : "--api.require-localhost-auth=true", "--api.auto-attach-local-client=" + (autoAttach ? "true" : "false")
    ];
}
