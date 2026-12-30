<#
.SYNOPSIS
    Installs the Kenshi commands (Update-KenshiMod, Publish-KenshiMod, Update-SteamWorkshop, Start-Kenshi) into your PowerShell profiles.

.DESCRIPTION
    The commands live in GutenStructure (tools\kenshi-commands, GutenStructure docs/kenshi-commands.md). This script clones GutenStructure
    beside this repo when that folder has none, then runs its installer, which adds one marked block to both shells' profiles. Open a new
    PowerShell window afterwards. -Uninstall removes the block again.

    Works in Windows PowerShell 5.1 and PowerShell 7. Needs git.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\Install-KenshiCommands.ps1
#>
[CmdletBinding()]
param(
    # The GutenStructure clone to load the commands from (default: a GutenStructure folder beside this repo).
    [string]$GutenStructure = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'GutenStructure'),

    # Remove the block from the profiles instead of adding it.
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$installer = Join-Path $GutenStructure 'tools\kenshi-commands\Install-KenshiCommands.ps1'

if (-not (Test-Path $GutenStructure)) {
    Write-Host "Cloning GutenStructure into $GutenStructure"
    git clone https://github.com/TheIvoryDisaster/GutenStructure.git $GutenStructure
    if ($LASTEXITCODE -ne 0) { throw "git clone failed ($LASTEXITCODE)" }
}

if (-not (Test-Path $installer)) {
    throw "$installer is missing: pull GutenStructure in $GutenStructure (git -C `"$GutenStructure`" pull) and run this again"
}

& $installer -Uninstall:$Uninstall
