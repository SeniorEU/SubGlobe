# Builds the unsigned MSIX package for Microsoft Store (Microsoft signs it after certification).
# Name, publisher and publisher display name come from Partner Center: Product identity.
param(
    [string]$Name = 'Local.SubtytryUA',
    [string]$Publisher = 'CN=Local',
    [string]$PublisherName = 'Local build',
    [string]$Dotnet = "$PSScriptRoot\.tools\dotnet\dotnet.exe",
    [string]$Kit = "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.0.26100.0\x64"
)
$ErrorActionPreference = 'Stop'
$source = "$PSScriptRoot\SubtytryUA-source\SubtytryUA-source"
$layout = "$PSScriptRoot\build\msix"
$pri = "$PSScriptRoot\build\msix-pri"
foreach ($d in $layout, $pri) { if (Test-Path $d) { Remove-Item -Recurse -Force $d } }
$version = ([xml](Get-Content "$source\SubtytryUA.csproj" -Encoding UTF8)).SelectSingleNode("//Version").InnerText + '.0'

& $Dotnet publish "$source\SubtytryUA.csproj" -c Release -r win-x64 --self-contained true -p:DebugType=none -o $layout
if ($LASTEXITCODE) { throw 'dotnet publish failed' }

# The translation engine host is part of the package: a Store app must not download programs.
$text = Get-Content "$source\Downloader.cs" -Raw -Encoding UTF8
$url = [regex]::Match($text, 'NodeUrl = "([^"]+)"').Groups[1].Value
$hash = [regex]::Match($text, 'NodeHash = "([^"]+)"').Groups[1].Value
$node = "$PSScriptRoot\.tools\node.exe"
if (-not (Test-Path $node)) {
    [Net.ServicePointManager]::SecurityProtocol = 'Tls12'
    Invoke-WebRequest $url -OutFile $node -UseBasicParsing
}
if ((Get-FileHash $node -Algorithm SHA256).Hash -ne $hash) { throw 'node.exe has a wrong hash' }
Copy-Item $node "$layout\engine\node.exe"

$manifest = (Get-Content "$PSScriptRoot\store\AppxManifest.template.xml" -Raw -Encoding UTF8).
    Replace('@NAME@', $Name).Replace('@PUBLISHER@', [Security.SecurityElement]::Escape($Publisher)).
    Replace('@PUBLISHERNAME@', [Security.SecurityElement]::Escape($PublisherName)).Replace('@VERSION@', $version)
[IO.File]::WriteAllText("$layout\AppxManifest.xml", $manifest)

& "$PSScriptRoot\store\make-logos.ps1" -OutDir "$pri\Assets"
Copy-Item "$layout\AppxManifest.xml" $pri
& "$Kit\makepri.exe" createconfig /cf "$PSScriptRoot\build\priconfig.xml" /dq en-US /pv 10.0.0 /o | Out-Null
$config = [xml](Get-Content "$PSScriptRoot\build\priconfig.xml")
$packaging = $config.SelectSingleNode('//packaging')
if ($packaging) { [void]$packaging.ParentNode.RemoveChild($packaging) }
$config.Save("$PSScriptRoot\build\priconfig.xml")
& "$Kit\makepri.exe" new /pr $pri /cf "$PSScriptRoot\build\priconfig.xml" /mn "$pri\AppxManifest.xml" /of "$layout\resources.pri" /o | Out-Null
if ($LASTEXITCODE) { throw 'makepri failed' }
Copy-Item -Recurse "$pri\Assets" $layout

New-Item -ItemType Directory -Force "$PSScriptRoot\dist" | Out-Null
$out = "$PSScriptRoot\dist\SubtytryUA-$version-x64.msix"
& "$Kit\makeappx.exe" pack /d $layout /p $out /o
if ($LASTEXITCODE) { throw 'makeappx failed' }
Get-Item $out
