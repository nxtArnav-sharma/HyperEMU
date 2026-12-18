#requires -Version 7
param([Parameter(Mandatory)][string]$Out,[string]$Dotnet='dotnet',[Parameter(Mandatory)][string]$Notes)
$ErrorActionPreference='Stop'
$repo=$PSScriptRoot
if(Test-Path -LiteralPath $Out){throw 'Choose a new staging folder.'}
if((git -C $repo status --porcelain)){throw 'Commit the source first.'}
$commit=git -C $repo rev-parse HEAD
if($LASTEXITCODE -ne 0){throw 'Git revision unavailable.'}
$key=[Security.Cryptography.CngKey]::Open('HyperEmu.Portable.Signing.v1')
$signer=[Security.Cryptography.ECDsaCng]::new($key)
try{
 if([Convert]::ToBase64String($signer.ExportSubjectPublicKeyInfo()) -cne (Get-Content -LiteralPath "$repo/Launcher/public.key.txt" -Raw).Trim()){throw 'Key mismatch.'}
 $stage=(New-Item -ItemType Directory -Path $Out).FullName
 $feed=(New-Item -ItemType Directory -Path "$stage/feed").FullName
 & $Dotnet publish "$repo/Launcher" -c Release -o "$stage/launcher"
 if($LASTEXITCODE){throw 'Launcher build failed.'}
 & $Dotnet publish "$repo/HyperEmu" -c Release -p:Portable=true -p:DebugType=None -o "$stage/app"
 if($LASTEXITCODE){throw 'Application build failed.'}
 if(Get-ChildItem "$stage/app" -Include *.mesh,*.png,*.pdb -Recurse){throw 'Unexpected optional assets or debug files.'}
 Set-Content "$stage/app/portable.flag" 'HyperEmu Portable'
 Copy-Item -LiteralPath "$stage/launcher/HyperEmu Launcher.exe" -Destination "$feed/HyperEmu.Launcher.exe"
 $version=(Get-Item "$feed/HyperEmu.Launcher.exe").VersionInfo.ProductVersion.Split('+')[0]
 if((Get-Item "$stage/app/HyperEmu.exe").VersionInfo.ProductVersion.Split('+')[0] -ne $version){throw 'Version mismatch.'}
 [IO.Compression.ZipFile]::CreateFromDirectory("$stage/app","$feed/HyperEmu.zip")
 $json=[ordered]@{Version=$version;Launcher=(Get-FileHash "$feed/HyperEmu.Launcher.exe").Hash;App=(Get-FileHash "$feed/HyperEmu.zip").Hash;Source=$commit;Notes=$Notes}|ConvertTo-Json -Compress
 $bytes=[Text.Encoding]::UTF8.GetBytes($json)
 $signature=$signer.SignData($bytes,[Security.Cryptography.HashAlgorithmName]::SHA256)
 [ordered]@{Data=[Convert]::ToBase64String($bytes);Signature=[Convert]::ToBase64String($signature)}|ConvertTo-Json|Set-Content -Encoding utf8 "$feed/manifest.json"
 Copy-Item -LiteralPath "$repo/LICENSE","$repo/CREDITS.md" -Destination $feed
 @"
# HyperEmu Portable $version

[Download the launcher](https://raw.githubusercontent.com/nxtArnav-sharma/HyperEMU/portable/HyperEmu.Launcher.exe) into an empty writable folder. Requires Windows x64 and the .NET 10 Desktop Runtime. Run the launcher and select Download HyperEmu. Close older copies from the tray first. Windows driver setup may require elevation and a restart.

$Notes

[Corresponding GPLv3 source and build instructions](https://github.com/nxtArnav-sharma/HyperEMU/tree/$commit) · [Credits](CREDITS.md)

The launcher checks the signed manifest on each start. The signature covers the SHA-256 digests below. These files do not use a Windows trusted publisher certificate.

- Launcher SHA-256 $((Get-FileHash "$feed/HyperEmu.Launcher.exe").Hash)
- App archive SHA-256 $((Get-FileHash "$feed/HyperEmu.zip").Hash)

The zip is an update payload. Let the launcher extract and verify it. Optional private controller models are excluded.
"@ | Set-Content -Encoding utf8 "$feed/README.md"
}finally{$signer.Dispose();$key.Dispose()}
