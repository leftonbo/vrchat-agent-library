#requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$ProjectPath,
    [Parameter(Mandatory)][string]$Name,
    [switch]$Uninstall,
    [switch]$Force
)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath "$PSScriptRoot/../..").FullName
$manifest = Get-Content -Raw -LiteralPath "$root/distribution/manifest.json" | ConvertFrom-Json
$entry = $manifest.skills | Where-Object name -CEQ $Name
if (!$entry) { throw "Unknown skill '$Name'. Choose one of: $($manifest.skills.name -join ', ')." }
& "$root/skills/udonsharp-authoring/scripts/Sync-SkillFiles.ps1" -ProjectPath $ProjectPath -SkillSource "$root/$($entry.source)" -Uninstall:$Uninstall -Force:$Force
