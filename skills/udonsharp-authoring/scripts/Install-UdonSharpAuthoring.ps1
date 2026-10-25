#requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$ProjectPath,
    [switch]$Force,
    [switch]$SkipUnitySkills
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$source = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt'))) { throw 'Not a Unity project.' }
$unityVersion = Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Raw
if ($unityVersion -notmatch 'm_EditorVersion:\s*(\d+)\.(\d+)' -or [int]$Matches[1] -lt 2022 -or ([int]$Matches[1] -eq 2022 -and [int]$Matches[2] -lt 3)) { throw 'This tool requires Unity 2022.3 or newer.' }
$worlds = Join-Path $project 'Packages/com.vrchat.worlds'
if (!(Test-Path -LiteralPath $worlds)) {
    $cached = Get-ChildItem -LiteralPath (Join-Path $project 'Library/PackageCache') -Directory -Filter 'com.vrchat.worlds@*' -ErrorAction SilentlyContinue
    if (!$cached) { throw 'Install/resolve the VRChat Worlds SDK with UdonSharp before installing this tool.' }
    $worlds = ($cached | Select-Object -First 1).FullName
}
$runtimeSource = Join-Path $worlds 'Integrations/UdonSharp/Runtime/UdonSharpBehaviour.cs'
if (!(Test-Path -LiteralPath $runtimeSource) -or !([IO.File]::ReadAllText($runtimeSource).Contains('_udonSharpBackingUdonBehaviour'))) {
    throw 'Requires the modern integrated UdonSharp persistent C# proxy model. Upgrade a 0.x SDK/project with the official migration first; keep its original data.'
}
$localSkill = Join-Path $project '.agents/skills/udonsharp-authoring'
$editor = Join-Path $project 'Assets/TonboWorkshop/Editor/UdonSharpAuthoring'
$statePath = Join-Path $localSkill 'install-state.json'
$prior = @{}
if (Test-Path -LiteralPath $statePath) { $prior = (Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json -AsHashtable).files }
$manifest = Get-Content -LiteralPath (Join-Path $project 'Packages/manifest.json') -Raw | ConvertFrom-Json
$hasUnitySkills = !$SkipUnitySkills -and $null -ne $manifest.dependencies.'com.besty.unity-skills'
if ($hasUnitySkills) {
    $packagePath = Join-Path $project 'Packages/com.besty.unity-skills/package.json'
    if (!(Test-Path -LiteralPath $packagePath)) {
        $packageFolder = Get-ChildItem -LiteralPath (Join-Path $project 'Library/PackageCache') -Directory -Filter 'com.besty.unity-skills@*' -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($packageFolder) { $packagePath = Join-Path $packageFolder.FullName 'package.json' }
    }
    if (!(Test-Path -LiteralPath $packagePath)) { throw 'Resolve UnitySkills first, or install core-only with -SkipUnitySkills.' }
    $packageVersion = (Get-Content -LiteralPath $packagePath -Raw | ConvertFrom-Json).version
    if ([version]($packageVersion -replace '-.*$','') -lt [version]'2.9.1') { throw 'The optional adapter requires UnitySkills 2.9.1+. Update it, or use -SkipUnitySkills for the core/menu.' }
}
$operations = @()
foreach ($file in Get-ChildItem -LiteralPath $source -Recurse -File) {
    $relative = [IO.Path]::GetRelativePath($source, $file.FullName).Replace('\','/')
    if ($relative -eq 'install-state.json' -or $relative.EndsWith('.meta') -or $relative.Contains('__pycache__/') -or $relative.EndsWith('.pyc')) { continue }
    $operations += @{ Source = $file.FullName; Target = Join-Path $localSkill $relative }
}
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $source 'assets/Editor') -Filter '*.cs') {
    $operations += @{ Source = $file.FullName; Target = Join-Path $editor $file.Name }
}
if ($hasUnitySkills) {
    $operations += @{ Source = Join-Path $source 'assets/UnitySkills/UdonSharpAuthoringSkills.cs'; Target = Join-Path $editor 'UdonSharpAuthoringSkills.cs' }
}
# Check all conflicts before writing anything. Explicit Force backs up local edits.
foreach ($op in $operations) {
    $key = [IO.Path]::GetRelativePath($project, $op.Target).Replace('\','/')
    $op.Key = $key
    $op.Hash = (Get-FileHash -LiteralPath $op.Source -Algorithm SHA256).Hash
    if (!(Test-Path -LiteralPath $op.Target)) { continue }
    $current = (Get-FileHash -LiteralPath $op.Target -Algorithm SHA256).Hash
    if ($current -ne $op.Hash -and (!$prior.ContainsKey($key) -or $current -ne $prior[$key]) -and !$Force) {
        throw "Local changes detected: $key. Review/merge them, or use -Force to back up and replace this installation."
    }
}
$disabledAdapter = Join-Path $editor 'UdonSharpAuthoringSkills.cs'
if (!$hasUnitySkills -and (Test-Path -LiteralPath $disabledAdapter)) {
    $adapterKey = [IO.Path]::GetRelativePath($project, $disabledAdapter).Replace('\','/')
    if ((!$prior.ContainsKey($adapterKey) -or (Get-FileHash -LiteralPath $disabledAdapter).Hash -ne $prior[$adapterKey]) -and !$Force) {
        throw 'The installed adapter was edited or is unmanaged. Review it before disabling UnitySkills integration.'
    }
}
$newState = @{}
$backupRoot = Join-Path $project ('LocalOnly/UdonSharpAuthoringInstall/' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
foreach ($op in $operations) {
    $newState[$op.Key] = $op.Hash
    if ((Test-Path -LiteralPath $op.Target) -and (Get-FileHash -LiteralPath $op.Target).Hash -eq $op.Hash) { continue }
    if (!$PSCmdlet.ShouldProcess($op.Target, 'Install UdonSharp authoring file')) { continue }
    if (Test-Path -LiteralPath $op.Target) {
        $backup = Join-Path $backupRoot $op.Key
        New-Item -ItemType Directory -Path (Split-Path -Parent $backup) -Force | Out-Null
        Copy-Item -LiteralPath $op.Target -Destination $backup
    }
    New-Item -ItemType Directory -Path (Split-Path -Parent $op.Target) -Force | Out-Null
    Copy-Item -LiteralPath $op.Source -Destination $op.Target -Force
}
if (!$hasUnitySkills -and (Test-Path -LiteralPath $disabledAdapter) -and $PSCmdlet.ShouldProcess($disabledAdapter, 'Back up and remove optional UnitySkills adapter')) {
    foreach ($path in @($disabledAdapter, ($disabledAdapter + '.meta'))) {
        if (!(Test-Path -LiteralPath $path)) { continue }
        $key = [IO.Path]::GetRelativePath($project, $path)
        $backup = Join-Path $backupRoot $key
        New-Item -ItemType Directory -Path (Split-Path -Parent $backup) -Force | Out-Null
        Copy-Item -LiteralPath $path -Destination $backup
        Remove-Item -LiteralPath $path
    }
}
$agents = Join-Path $project 'AGENTS.md'
$block = @'
<!-- udonsharp-authoring:start -->
## UdonSharp の追加・編集と保存データの整理

UdonSharpBehaviour の追加・編集、関連 Editor ツール作成、旧データや Prefab 差分の調査では、`.agents/skills/udonsharp-authoring/SKILL.md` を読み、現行 SDK の保存方式に従ってください。編集モードでは C# 側が設定値の正本です。古い資料の「編集後は常に CopyProxyToUdon」を適用しないでください。追加・編集は `tonbo_udon_add` / `tonbo_udon_edit`、Editor コードでは `UdonSharpAuthoring.Add` / `Edit` を使います。整理は audit → token 付き cleanup の順に実行し、旧 0.x の移行元・移行マーカー・C# 側 serializationData を一括削除しないでください。

同期モードは None / Manual / Continuous を用途に合わせて明示し、NoVariableSync は基本使いません。Any の追加には明示指定が必要で、Continuous を既定値やフォールバックとして割り当てません。Prefab Mode で SDK の UpdateSyncModes が自動実行されると仮定せず、監査で属性と保存値を比較し、必要なら元 Prefab 上で `tonbo_udon_apply_declared_sync` を明示実行して保存・再読込します。既存の NoVariableSync を None へ一括置換しません。
<!-- udonsharp-authoring:end -->
'@
$text = if (Test-Path -LiteralPath $agents) { [IO.File]::ReadAllText($agents) } else { '' }
$pattern = '(?s)<!-- udonsharp-authoring:start -->.*?<!-- udonsharp-authoring:end -->'
$updated = if ($text -match $pattern) { [regex]::Replace($text, $pattern, [Text.RegularExpressions.MatchEvaluator]{ param($m) $block }) } else { $text.TrimEnd() + "`n`n" + $block + "`n" }
if ($updated -ne $text -and $PSCmdlet.ShouldProcess($agents, 'Register UdonSharp authoring guidance')) { [IO.File]::WriteAllText($agents, $updated, [Text.UTF8Encoding]::new($false)) }
if ($PSCmdlet.ShouldProcess($statePath, 'Record installed file hashes')) {
    New-Item -ItemType Directory -Path $localSkill -Force | Out-Null
    [IO.File]::WriteAllText($statePath, (@{ version = 1; files = $newState } | ConvertTo-Json -Depth 5) + "`n", [Text.UTF8Encoding]::new($false))
}
[pscustomobject]@{ project = $project; editorPath = $editor; unitySkillsAdapter = $hasUnitySkills; whatIf = [bool]$WhatIfPreference; files = $operations.Count }
