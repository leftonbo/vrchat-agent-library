#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = (Get-Item "$PSScriptRoot/../..").FullName
$installer = "$root/distribution/scripts/Install-Skill.ps1"
$project = Join-Path ([IO.Path]::GetTempPath()) ('skill-lifecycle-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($project) | Out-Null
$agents = Join-Path $project 'AGENTS.md'
[IO.File]::WriteAllText($agents, "Personal rules  `r`n<!-- udonsharp-authoring:start -->`r`nUnfinished block", [Text.Encoding]::UTF8)
$hash = (Get-FileHash -LiteralPath $agents).Hash
$names = (Get-Content -Raw "$root/distribution/manifest.json" | ConvertFrom-Json).skills.name
foreach ($name in $names) {
    & $installer -ProjectPath $project -Name $name -WhatIf | Out-Null
    $folder = Join-Path $project ".agents/skills/$name"
    if (Test-Path -LiteralPath $folder) { throw 'Preview wrote a skill.' }
    & $installer -ProjectPath $project -Name $name | Out-Null
    $entry = Join-Path $folder 'SKILL.md'
    $statePath = Join-Path $folder 'install-state.json'
    $saved = (Get-FileHash -LiteralPath $entry).Hash
    $stamp = [IO.File]::GetLastWriteTimeUtc($statePath)
    & $installer -ProjectPath $project -Name $name | Out-Null
    if ([IO.File]::GetLastWriteTimeUtc($statePath) -ne $stamp) { throw 'Reinstall rewrote the ledger.' }

    # Emulate a deployed v1 with a previous entry point and a since-retired reference.
    $old = Join-Path $folder 'retired.md'
    Set-Content -LiteralPath $old -Value 'old reference'
    Set-Content -LiteralPath $entry -Value 'previous release'
    $state = Get-Content -Raw -LiteralPath $statePath | ConvertFrom-Json -AsHashtable
    $state.files[".agents/skills/$name/retired.md"] = (Get-FileHash -LiteralPath $old).Hash
    $state.files[".agents/skills/$name/SKILL.md"] = (Get-FileHash -LiteralPath $entry).Hash
    $state | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $statePath
    $note = Join-Path $folder 'personal.md'
    Set-Content -LiteralPath $note -Value 'personal'
    & $installer -ProjectPath $project -Name $name | Out-Null
    if ((Get-FileHash -LiteralPath $entry).Hash -ne $saved -or (Test-Path -LiteralPath $old)) { throw 'Update failed.' }

    Add-Content -LiteralPath $entry -Value 'local edit'
    if ($IsWindows -and $name -eq 'vrchat-ui-authoring-guidelines') {
        # A denied final ledger replacement must restore the already replaced entry.
        $localHash = (Get-FileHash -LiteralPath $entry).Hash
        $stateHash = (Get-FileHash -LiteralPath $statePath).Hash
        $stream = [IO.File]::Open($statePath, 'Open', 'Read', 'Read')
        try {
            $failed = $false
            try { & $installer -ProjectPath $project -Name $name -Force } catch {
                $cause = $_.Exception.GetBaseException()
                if ($cause -isnot [IO.IOException] -and $cause -isnot [UnauthorizedAccessException]) { throw }
                $failed = $true
            }
        } finally { $stream.Dispose() }
        if (!$failed -or (Get-FileHash -LiteralPath $entry).Hash -ne $localHash -or (Get-FileHash -LiteralPath $statePath).Hash -ne $stateHash) {
            throw 'Failed ledger commit did not restore the original files.'
        }
    }
    $rejected = $false
    try { & $installer -ProjectPath $project -Name $name -Uninstall -Force } catch { $rejected = $_.Exception.Message -like 'Local changes detected:*' }
    if (!$rejected -or !(Test-Path -LiteralPath $statePath)) { throw 'Edited file was not protected.' }
    & $installer -ProjectPath $project -Name $name -Force | Out-Null
    $state = Get-Content -Raw -LiteralPath $statePath | ConvertFrom-Json -AsHashtable
    $state.files[".agents/skills/$name/../../../AGENTS.md"] = $hash
    $safeState = [IO.File]::ReadAllBytes($statePath)
    $state | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $statePath
    $rejected = $false
    try { & $installer -ProjectPath $project -Name $name -Uninstall } catch { $rejected = $_.Exception.Message -like 'Invalid destination:*' }
    if (!$rejected) { throw 'Escaping state entry accepted.' }
    [IO.File]::WriteAllBytes($statePath, $safeState)
    & $installer -ProjectPath $project -Name $name -Uninstall | Out-Null
    if ((Test-Path -LiteralPath $statePath) -or (Test-Path -LiteralPath $entry) -or !(Test-Path -LiteralPath $note)) {
        throw "Uninstall ownership failure: $name"
    }
}
if ((Get-FileHash -LiteralPath $agents).Hash -ne $hash -or (Test-Path -LiteralPath "$project/Assets")) {
    throw 'Skill-only lifecycle changed project configuration or installed Unity assets.'
}
[pscustomobject]@{ passed=$true; skills=$names.Count; fixture=$project }
