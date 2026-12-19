#requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param([Parameter(Mandatory)][string]$ProjectPath, [switch]$Uninstall)

$ErrorActionPreference = 'Stop'
$source = Split-Path -Parent $PSScriptRoot
$sync = Join-Path (Split-Path -Parent $source) 'udonsharp-authoring/scripts/Sync-SkillFiles.ps1'
if (!(Test-Path -LiteralPath $sync -PathType Leaf)) {
    throw 'Run from the full library checkout or the template snapshot containing udonsharp-authoring.'
}
if ($Uninstall) {
    & $sync -ProjectPath $ProjectPath -SkillSource $source -Uninstall
    return
}

$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$version = Get-Content -LiteralPath "$project/ProjectSettings/ProjectVersion.txt" -Raw
if ($version -notmatch '(?m)^m_EditorVersion: 2022\.3\.') { throw 'World verification requires Unity 2022.3.' }
$sdk = "$project/Packages/com.vrchat.worlds"
if (!(Test-Path -LiteralPath "$sdk/Integrations/ClientSim/Runtime/System/ClientSimMain.cs" -PathType Leaf)) {
    throw 'Resolve the Worlds SDK with ClientSim through VPM before installing World Verification.'
}
$files = foreach ($file in 'ClientSimRun.cs','WorldUiAudit.cs') {
    (Get-Item -LiteralPath "$source/assets/Editor/$file").FullName
}
& $sync -ProjectPath $project -SkillSource $source -EditorFiles $files -ManageEditor
