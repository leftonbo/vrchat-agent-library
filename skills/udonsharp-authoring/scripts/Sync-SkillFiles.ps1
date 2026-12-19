#requires -Version 7.0
# Shared by the library entry point and the independently distributed authoring tool.
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$ProjectPath,
    [Parameter(Mandatory)][string]$SkillSource,
    [string[]]$EditorFiles,
    [switch]$ManageEditor,
    [switch]$Uninstall,
    [switch]$Force
)
$ErrorActionPreference = 'Stop'
$projectFolder = Get-Item -LiteralPath $ProjectPath
if (!$projectFolder.PSIsContainer) { throw "Expected a project directory: $ProjectPath" }
$project = $projectFolder.FullName
$source = (Get-Item -LiteralPath $SkillSource).FullName
$name = Split-Path $source -Leaf
if ($name -notmatch '^[a-z0-9-]+$' -or !(Test-Path -LiteralPath "$source/SKILL.md" -PathType Leaf)) {
    throw "Invalid skill directory: $source"
}
$skillPrefix = ".agents/skills/$name/"
$stateKey = $skillPrefix + 'install-state.json'
# Keep the write and uninstall boundaries independent of caller-supplied paths.
$editorKeys = @()
switch -CaseSensitive ($name) {
    'udonsharp-authoring' {
        $editorPrefix = 'Assets/TonboWorkshop/Editor/UdonSharpAuthoring/'
        $editorKeys = 'UdonSharpAuthoring.cs','UdonSharpAuthoringWindow.cs','UdonSharpAuthoringSkills.cs' |
            ForEach-Object { $editorPrefix + $_ }
    }
    'vrchat-world-verification' {
        $editorPrefix = 'Assets/TonboWorkshop/Editor/WorldVerification/'
        $editorKeys = 'ClientSimRun.cs','WorldUiAudit.cs' | ForEach-Object { $editorPrefix + $_ }
    }
}

function Get-ProjectFile([string]$key) {
    $path = $project
    foreach ($part in $key.Split('/')) {
        if (!$part -or $part -in '.', '..' -or $part -match '[<>:"\\|?*\x00-\x1f]|[. ]$|^(con|prn|aux|nul|com[1-9]|lpt[1-9])(\.|$)') {
            throw "Invalid destination: $key"
        }
        $path = [IO.Path]::Combine($path, $part)
        $item = Get-Item -Force -LiteralPath $path -ErrorAction SilentlyContinue
        if ($item -and $item.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) { throw "Linked destination: $path" }
    }
    return $path
}

function Set-FileBytes([string]$path, [byte[]]$bytes) {
    $parent = Split-Path $path -Parent
    [IO.Directory]::CreateDirectory($parent) | Out-Null
    $temp = Join-Path $parent ([guid]::NewGuid().ToString('N') + '.tmp')
    try {
        [IO.File]::WriteAllBytes($temp, $bytes)
        [IO.File]::Move($temp, $path, $true)
    } finally {
        [IO.File]::Delete($temp)
    }
}

# Serialize invocations that share the same installed state, including the two entry points.
$identity = [Text.Encoding]::UTF8.GetBytes((Join-Path $project $stateKey).ToUpperInvariant())
$sha = [Security.Cryptography.SHA256]::Create()
$mutexName = 'VRChatSkill-' + [BitConverter]::ToString($sha.ComputeHash($identity))
$mutex = [Threading.Mutex]::new($false, $mutexName)
try {
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (!$locked) { throw "Another installer is managing $name in $project." }
    $statePath = Get-ProjectFile $stateKey
    $prior = @{}
    if ([IO.File]::Exists($statePath)) {
        $state = Get-Content -Raw -LiteralPath $statePath | ConvertFrom-Json -AsHashtable
        if ($state.version -ne 1 -or $state.files -isnot [System.Collections.IDictionary]) { throw "Unsupported state: $statePath" }
        foreach ($key in $state.files.Keys) {
            if ((!$key.StartsWith($skillPrefix, [StringComparison]::Ordinal) -and $key -cnotin $editorKeys) -or $key -eq $stateKey -or $state.files[$key] -notmatch '^[a-f0-9]{64}$') {
                throw "Invalid managed file: $key"
            }
            $prior[$key] = $state.files[$key]
        }
    }
    $files = @{}
    $skillPath = Split-Path $statePath -Parent
    if (!$Uninstall) {
        if ($source -eq $skillPath -and !$prior.Count) {
            # Fresh layouts deliberately exclude installation state. Adopt only an exact snapshot.
            $lock = Get-Content -LiteralPath (Get-ProjectFile '.agents/vrchat-library.lock.json') -Raw | ConvertFrom-Json
            if ($lock.schema_version -ne 1 -or $lock.library -cne 'vrchat-agent-library' -or
                $lock.state -cne 'fresh-project-snapshot' -or $lock.hash_policy -cne 'sha256-bytes' -or
                $name -cnotin $lock.skills) { throw "Invalid library snapshot for $name" }
            foreach ($entry in $lock.files) {
                $key = [string]$entry.target
                if (!$key.StartsWith($skillPrefix, [StringComparison]::Ordinal)) { continue }
                if ($key -eq $stateKey -or $prior.ContainsKey($key) -or $entry.sha256 -notmatch '^[a-f0-9]{64}$' -or
                    $entry.source -cne $key.Substring('.agents/'.Length)) { throw "Invalid snapshot entry: $key" }
                $prior[$key] = $entry.sha256
            }
            if (!$prior.ContainsKey($skillPrefix + 'SKILL.md')) { throw "Missing snapshot for $name" }
        }
        if ($source -eq $skillPath) {
            foreach ($key in $prior.Keys | Where-Object { $_.StartsWith($skillPrefix) }) {
                $path = Get-ProjectFile $key
                if (![IO.File]::Exists($path) -or (Get-FileHash -LiteralPath $path).Hash -ne $prior[$key]) {
                    throw "Local changes detected: $key. Update from a separate library source."
                }
            }
        }
        foreach ($file in Get-ChildItem -Recurse -File -Force -LiteralPath $source) {
            if ($file.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) { throw "Linked source: $($file.FullName)" }
            $relative = [IO.Path]::GetRelativePath($source, $file.FullName).Replace('\','/')
            $key = $skillPrefix + $relative
            if ($relative -eq 'install-state.json' -or $relative -match '(^|/)__pycache__/|\.(meta|pyc)$') { continue }
            if ($source -eq $skillPath -and !$prior.ContainsKey($key)) { throw "Untracked local skill file: $key" }
            $files[$key] = $file.FullName
        }
        foreach ($file in $EditorFiles) {
            $key = $editorPrefix + [IO.Path]::GetFileName($file)
            if ($key -cnotin $editorKeys -or ($source -eq $skillPath -and
                !$files.ContainsValue([IO.Path]::GetFullPath($file)))) { throw "Unknown Editor tool: $key" }
            $files[$key] = $file
        }
    }

    $next = [ordered]@{}
    $changes = [ordered]@{}
    $keys = @($prior.Keys) + @($files.Keys) | Sort-Object -Unique
    foreach ($key in $keys) {
        $path = Get-ProjectFile $key
        if (!$ManageEditor -and !$Uninstall -and $key -in $editorKeys) {
            $next[$key] = $prior[$key]
            continue
        }
        if ([IO.Directory]::Exists($path)) { throw "Expected a file: $path" }
        $current = if ([IO.File]::Exists($path)) { (Get-FileHash -LiteralPath $path).Hash }
        $bytes = $null
        $wanted = $null
        if ($files.ContainsKey($key)) {
            $bytes = [IO.File]::ReadAllBytes($files[$key])
            $wanted = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '')
            $next[$key] = $wanted
        }
        if ($current -eq $wanted) { continue }
        if ($current -and $current -ne $prior[$key] -and (!$Force -or $Uninstall)) {
            throw "Local changes detected: $key. Merge or back up the file before retrying."
        }
        $changes[$key] = $bytes
        if (!$wanted -and $key -in $editorKeys -and [IO.File]::Exists((Get-ProjectFile ($key + '.meta')))) {
            $changes[$key + '.meta'] = $null
        }
    }
    if ([IO.File]::Exists($statePath) -and !$changes.Count -and $next.Count -eq $prior.Count -and !@($next.Keys | Where-Object { $next[$_] -ne $prior[$_] }).Count) {
        return
    }
    $action = if ($Uninstall) { 'Remove' } else { 'Install/update' }
    $targets = @($changes.Keys) + $stateKey
    if (!$PSCmdlet.ShouldProcess($project, "$action $name ($($targets -join ', '))")) { return }

    $backupKey = 'LocalOnly/UdonSharpAuthoringInstall/' + [guid]::NewGuid().ToString('N')
    $originals = @{}
    $applied = [Collections.Generic.List[string]]::new()
    try {
        foreach ($key in $changes.Keys) {
            $path = Get-ProjectFile $key
            if ([IO.File]::Exists($path)) {
                $originals[$key] = [IO.File]::ReadAllBytes($path)
                Set-FileBytes (Get-ProjectFile "$backupKey/$key") $originals[$key]
            }
            if ($null -ne $changes[$key]) { Set-FileBytes $path $changes[$key] }
            else { [IO.File]::Delete($path) }
            $applied.Add($key)
        }
        if ($Uninstall) { [IO.File]::Delete($statePath) }
        else {
            $json = [ordered]@{version=1; files=$next} | ConvertTo-Json -Depth 4
            Set-FileBytes $statePath ([Text.Encoding]::UTF8.GetBytes($json + [Environment]::NewLine))
        }
    } catch {
        $applied.Reverse()
        foreach ($key in $applied) {
            $path = Get-ProjectFile $key
            if ($originals.ContainsKey($key)) { Set-FileBytes $path $originals[$key] }
            else { [IO.File]::Delete($path) }
        }
        throw
    }
    [pscustomobject]@{ skill=$name; filesChanged=$changes.Count; installedFiles=$next.Count }
} finally {
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
    $sha.Dispose()
}
