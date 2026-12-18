# Portable edition

Use an empty writable folder for the launcher. The app opens maximized. Use the square in its title bar to restore the window. The shared appearance setting offers Obsidian, Porcelain and Windows mode. Select the gear to enable quick launch, reduce motion, pause the seven-second carousel or import missing settings from a previous local copy. Navigate slides by dragging, scrolling or using arrow keys. Hover over the artwork to pause.

The launcher checks the portable branch on each start, asks before updating and exits after opening the app. The app and launcher share a version. The launcher replaces itself first if needed and rechecks on restart. Keep the launcher filename and its App, Updates, Config and optional Assets folders together. Use the overflow menu for verification, repair, launch of the current build and rollback to the previous app. Offline launch requires a previously verified local package. Exit running copies via the tray before updating.

The controller carousel uses rendered artwork on animated WPF 3D planes. The motion viewer uses an actual live mesh. Optional licensed assets belong in Assets. The ZIP retains a local copy for integrity checks. User options, driver receipts and profiles live in Config. Windows driver installation, optional startup shortcuts and optional Playnite integration still affect the host. Disable those integrations before moving a portable folder.

## Building from source

Use the .NET 10 SDK on Windows x64. Run these from the source root.

~~~powershell
dotnet publish Launcher -c Release -o out/launcher
dotnet publish HyperEmu -c Release -p:Portable=true -o out/App
Set-Content out/App/portable.flag 'HyperEmu Portable'
~~~

Run out/App/HyperEmu.exe directly for a development build. Official launcher updates expect signed packages. Each update contains both files and the manifest signed with ECDSA P-256. The launcher embeds the public key in Launcher/public.key.txt. The local publishing key is stored by Windows CNG for the original publishing account under HyperEmu.Portable.Signing.v1. It is non-exportable. Retain access to this Windows profile and machine. Loss of the key requires distributing a new trusted launcher. Forks need their own key and update URL.

After testing, increment both project versions together and commit on main. With a clean checkout, PowerShell 7 and the matching key run the following command.

~~~powershell
./Publish-Portable.ps1 -Out ../staging-2.3.0 -Notes 'Describe this version here.'
~~~

Inspect and test the feed directory. Push only its contents to the portable branch after publishing the corresponding source. Reserve installer for the installed edition. Keep optional models out of both published packages and source control. No GitHub Releases are needed.
