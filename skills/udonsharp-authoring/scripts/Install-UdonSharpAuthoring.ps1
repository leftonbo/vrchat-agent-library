#requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$ProjectPath,
    [switch]$Force,
    [switch]$SkipUnitySkills,
    [switch]$Uninstall
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$source = Split-Path -Parent $PSScriptRoot
if ($Uninstall) {
    & "$PSScriptRoot/Sync-SkillFiles.ps1" -ProjectPath $project -SkillSource $source -Uninstall
    return
}
if (!(Test-Path -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt'))) { throw 'Not a Unity project.' }
$unityVersion = Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Raw
if ($unityVersion -notmatch 'm_EditorVersion:\s*(\d+)\.(\d+)' -or [int]$Matches[1] -lt 2022 -or ([int]$Matches[1] -eq 2022 -and [int]$Matches[2] -lt 3)) { throw 'This tool requires Unity 2022.3 or newer.' }
function Find-Package([string]$name) {
    $embedded = Join-Path $project "Packages/$name"
    if (Test-Path -LiteralPath $embedded -PathType Container) { return $embedded }
    $cache = Join-Path $project 'Library/PackageCache'
    $candidates = @(Get-ChildItem -LiteralPath $cache -Directory -Filter "$name@*" -ErrorAction SilentlyContinue)
    $lockFile = Join-Path $project 'Packages/packages-lock.json'
    if (Test-Path -LiteralPath $lockFile) {
        $entry = (Get-Content -Raw -LiteralPath $lockFile | ConvertFrom-Json -AsHashtable).dependencies[$name]
        if ($entry) {
            $candidates = @($candidates | Where-Object {
                $suffix = $_.Name.Substring($name.Length + 1)
                $suffix -eq $entry.version -or ($entry.hash -and $entry.hash.StartsWith($suffix))
            })
        }
    }
    if ($candidates.Count -eq 1) { return $candidates[0].FullName }
    throw "Resolve $name in the target project before installing the Editor tools."
}
$worlds = Find-Package 'com.vrchat.worlds'
$runtimeSource = Join-Path $worlds 'Integrations/UdonSharp/Runtime/UdonSharpBehaviour.cs'
if (!(Test-Path -LiteralPath $runtimeSource) -or !([IO.File]::ReadAllText($runtimeSource).Contains('_udonSharpBackingUdonBehaviour'))) {
    throw 'Requires the modern integrated UdonSharp persistent C# proxy model. Upgrade a 0.x SDK/project with the official migration first; keep its original data.'
}
$manifest = Get-Content -LiteralPath (Join-Path $project 'Packages/manifest.json') -Raw | ConvertFrom-Json
$hasUnitySkills = !$SkipUnitySkills -and $null -ne $manifest.dependencies.'com.besty.unity-skills'
if ($hasUnitySkills) {
    $packagePath = Join-Path (Find-Package 'com.besty.unity-skills') 'package.json'
    $packageVersion = (Get-Content -LiteralPath $packagePath -Raw | ConvertFrom-Json).version
    if ([version]($packageVersion -replace '-.*$','') -lt [version]'2.9.1') { throw 'The optional adapter requires UnitySkills 2.9.1+. Update it, or use -SkipUnitySkills for the core/menu.' }
}
$editorFiles = @(Get-ChildItem -LiteralPath (Join-Path $source 'assets/Editor') -Filter '*.cs' | Select-Object -ExpandProperty FullName)
if ($hasUnitySkills) { $editorFiles += Join-Path $source 'assets/UnitySkills/UdonSharpAuthoringSkills.cs' }
& "$PSScriptRoot/Sync-SkillFiles.ps1" -ProjectPath $project -SkillSource $source -EditorFiles $editorFiles -ManageEditor -Force:$Force
