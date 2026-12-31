<#
.SYNOPSIS
    Writes how Meitou dresses a race with items as look.json, for Blendshi's Import from Kenshi.

.DESCRIPTION
    Runs tools/LookExport (docs/look-export.md): it loads the game and its mods the way a session does, code mods' data phases included (so
    records a code mod makes exist), dresses -Race with -Item, asks Meitou where each part goes, and writes every mesh drawn, the bone and offset
    of each attached part, the textures and the hidden body parts into -Out. The first weapon is held in hand unless -Sheathed.

    Without -Mods the game's own mods.cfg is loaded; -Mods names the mods instead (folder names or code mod ids, in load order); -NoMods loads
    the base game only.

    Works in Windows PowerShell 5.1 and PowerShell 7. Needs the .NET SDK this repo builds with, and Kenshi installed.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\Export-Look.ps1 -Race Greenlander -Sex male -Item "Holy Redeemer Cuirass","Katana" -Mods chocolate.robotics -Out look.json
#>
[CmdletBinding()]
param(
    # The RACE (or CHARACTER) record, by name or string id.
    [Parameter(Mandatory)] [string]$Race,

    # The body: male or female.
    [ValidateSet('male', 'female')] [string]$Sex = 'male',

    # The items worn and carried, by name or string id. powershell -File passes "a","b" as one "a,b", so commas also separate names.
    [string[]]$Item = @(),

    # The mods to load, by folder name or code mod id, in load order; the game's mods.cfg when left out.
    [string[]]$Mods = @(),

    # Load the base game only, no mods.
    [switch]$NoMods,

    # Weapons stay in their sheaths and on the back.
    [switch]$Sheathed,

    # The Kenshi folder, when KENSHI_PATH, meitou.local.json and Steam don't find it.
    [string]$Kenshi = '',

    # The look.json to write.
    [Parameter(Mandatory)] [string]$Out,

    # Print the command line and run nothing.
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'

function Split-List([string[]]$Values) {
    return @($Values | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}

function Get-LookArgs {
    $list = @('--race', $Race, '--sex', $Sex, '--out', [IO.Path]::GetFullPath($Out))
    foreach ($name in (Split-List $Item)) { $list += @('--item', $name) }
    if ($NoMods) { $list += @('--mods', '') }
    elseif ($Mods.Count) { $list += @('--mods', ((Split-List $Mods) -join ',')) }
    if ($Sheathed) { $list += '--sheathed' }
    if ($Kenshi) { $list += @('--kenshi', [IO.Path]::GetFullPath($Kenshi)) }
    return $list
}

if ($NoMods -and $Mods.Count) { throw 'Pass -Mods or -NoMods, not both' }

$project = Join-Path $PSScriptRoot 'LookExport'
$arguments = @('run', '--project', $project, '-c', 'Release', '--') + (Get-LookArgs)
if ($DryRun) {
    Write-Output ((@('dotnet') + $arguments | ForEach-Object { if ($_ -match '\s' -or $_ -eq '') { "`"$_`"" } else { $_ } }) -join ' ')
    return
}

& dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw "LookExport failed (exit $LASTEXITCODE): see its output above" }
