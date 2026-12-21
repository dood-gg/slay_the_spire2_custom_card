<#
.SYNOPSIS
  slay_the_spire2_original_card_maker mod をビルドし、dist\mods\slay_the_spire2_original_card_maker に配置する。-Install でゲームの mods\ にもコピーする。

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

& $Dotnet build (Join-Path $root "slay_the_spire2_original_card_maker.csproj") -c Release "-p:GameDir=$GameDir" -nologo
if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }

$dll = Join-Path $root "bin\Release\slay_the_spire2_original_card_maker.dll"
if (-not (Test-Path $dll)) { throw "DLL not found: $dll" }

# **dist\mods ごと作り直す。** $stage だけ消すと、改名したときに旧名の staging が隣に残り、
# そこから zip を作ると「id の違う同じ mod」が 2 本入って同じ札が二重登録される（2026-12-21 に
# spire_dood_custom_card の残骸で踏みかけた）。
$modsRoot = Join-Path $root "dist\mods"
if (Test-Path $modsRoot) { Remove-Item -Recurse -Force $modsRoot }
$stage = Join-Path $modsRoot "slay_the_spire2_original_card_maker"
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item $dll $stage
Copy-Item (Join-Path $root "slay_the_spire2_original_card_maker.json") $stage

Write-Host "staged:"
Get-ChildItem $stage | ForEach-Object { Write-Host ("  {0,10} bytes  {1}" -f $_.Length, $_.Name) }

if ($Install) {
    $dest = Join-Path $GameDir "mods\slay_the_spire2_original_card_maker"
    New-Item -ItemType Directory -Force $dest | Out-Null
    Copy-Item (Join-Path $stage "*") $dest -Force
    Write-Host "installed to: $dest"
}
