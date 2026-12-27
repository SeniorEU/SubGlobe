# Builds the app and the installer. Defaults point to local copies of the tools in .tools.
param(
    [string]$Dotnet = "$PSScriptRoot\.tools\dotnet\dotnet.exe",
    [string]$Iscc = "$PSScriptRoot\.tools\inno\ISCC.exe"
)
$ErrorActionPreference = 'Stop'
$out = Join-Path $PSScriptRoot 'build\app'
if (Test-Path $out) { Remove-Item -Recurse -Force $out }
& $Dotnet publish "$PSScriptRoot\SubtytryUA-source\SubtytryUA-source\SubtytryUA.csproj" -c Release -r win-x64 --self-contained true -p:DebugType=none -o $out
if ($LASTEXITCODE) { throw 'dotnet publish failed' }
& $Iscc /Q "$PSScriptRoot\SubtytryUA-source\installer\SubtytryUA.iss"
if ($LASTEXITCODE) { throw 'Inno Setup failed' }
Get-Item "$PSScriptRoot\dist\SubtytryUA-Setup.exe"
