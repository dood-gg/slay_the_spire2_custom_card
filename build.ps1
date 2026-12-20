<#
.SYNOPSIS
  dood Custom Cards mod をビルドし、dist\mods\DoodCustomCards に配置する。-Install でゲームの mods\ にもコピーする。

.EXAMPLE
  .\build.ps1 -Dotnet C:\path\to\dotnet\dotnet.exe
  .\build.ps1 -Dotnet C:\path\to\dotnet\dotnet.exe -Install
#>
param(
    [string]$Dotnet = "dotnet",
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2",
    [switch]$Install
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

& $Dotnet build (Join-Path $root "DoodCustomCards.csproj") -c Release "-p:GameDir=$GameDir" -nologo
if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }

$dll = Join-Path $root "bin\Release\DoodCustomCards.dll"
if (-not (Test-Path $dll)) { throw "DLL not found: $dll" }

$stage = Join-Path $root "dist\mods\DoodCustomCards"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item $dll $stage
Copy-Item (Join-Path $root "DoodCustomCards.json") $stage

Write-Host "staged:"
Get-ChildItem $stage | ForEach-Object { Write-Host ("  {0,10} bytes  {1}" -f $_.Length, $_.Name) }

if ($Install) {
    $dest = Join-Path $GameDir "mods\DoodCustomCards"
    New-Item -ItemType Directory -Force $dest | Out-Null
    Copy-Item (Join-Path $stage "*") $dest -Force
    Write-Host "installed to: $dest"
}
