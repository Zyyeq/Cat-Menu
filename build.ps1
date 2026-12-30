# Builds CatMenu.asi and its translations from Kerosene 0.15.5-alpha. Kerosene's own files are only read.
param([Parameter(Mandatory = $true)][string]$Kerosene)
$ErrorActionPreference = 'Stop'
$expected = 'B829E283186A5D10AF119DC0B3C52FF1F030C204FAE2B76675667CF26CC1F743'
$asi = Join-Path $Kerosene 'Kerosene.asi'
if ((Get-FileHash -LiteralPath $asi).Hash -ne $expected) { throw 'This is not the Kerosene.asi 0.15.5-alpha that Cat Menu is made from.' }

$out = Join-Path $PSScriptRoot 'build\mods'
$cat = Join-Path $out 'Cat Menu'
New-Item -ItemType Directory -Force "$cat\locales", "$cat\themes" | Out-Null
Get-ChildItem -LiteralPath (Join-Path $Kerosene 'Kerosene\locales') -Filter *.ini | Copy-Item -Destination "$cat\locales" -Force

Add-Type -Path (Join-Path $PSScriptRoot 'src\Renommer.cs')
[Renommer]::Programme($asi, "$out\CatMenu.asi", "$cat\locales", (Join-Path $PSScriptRoot 'src\icone-radio.bin'))

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'theme\Cat Menu Chat') -Destination "$cat\themes" -Recurse -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENCES.txt') -Destination $cat -Force
"CatMenu.asi SHA-256: $((Get-FileHash -LiteralPath "$out\CatMenu.asi").Hash)"
