#requires -Version 7.0
param([Parameter(Mandatory)][string]$TestProjectPath)
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $TestProjectPath) { throw 'Use a new empty test directory.' }
$skill = Split-Path -Parent $PSScriptRoot
$installer = Join-Path $skill 'scripts/Install-UdonSharpAuthoring.ps1'
$project = [IO.Path]::GetFullPath($TestProjectPath)
New-Item -ItemType Directory -Path (Join-Path $project 'ProjectSettings'),(Join-Path $project 'Packages/com.vrchat.worlds') -Force | Out-Null
[IO.File]::WriteAllText((Join-Path $project 'ProjectSettings/ProjectVersion.txt'), 'm_EditorVersion: 2022.3.22f1')
[IO.File]::WriteAllText((Join-Path $project 'Packages/manifest.json'), '{"dependencies":{}}')
$runtimeFolder = Join-Path $project 'Packages/com.vrchat.worlds/Integrations/UdonSharp/Runtime'
New-Item -ItemType Directory -Path $runtimeFolder -Force | Out-Null
[IO.File]::WriteAllText((Join-Path $runtimeFolder 'UdonSharpBehaviour.cs'), '// installer API fixture: _udonSharpBackingUdonBehaviour')
& $installer -ProjectPath $project -WhatIf | Out-Null
if (Test-Path -LiteralPath (Join-Path $project 'Assets')) { throw 'WhatIf wrote assets.' }
& $installer -ProjectPath $project | Out-Null
$core = Join-Path $project 'Assets/TonboWorkshop/Editor/UdonSharpAuthoring/UdonSharpAuthoring.cs'
$adapter = Join-Path $project 'Assets/TonboWorkshop/Editor/UdonSharpAuthoring/UdonSharpAuthoringSkills.cs'
if (!(Test-Path -LiteralPath $core) -or (Test-Path -LiteralPath $adapter)) { throw 'Core-only install failed.' }
$hash = (Get-FileHash -LiteralPath $core).Hash
& $installer -ProjectPath $project | Out-Null
$agents = [IO.File]::ReadAllText((Join-Path $project 'AGENTS.md'))
if (([regex]::Matches($agents, 'udonsharp-authoring:start')).Count -ne 1 -or (Get-FileHash -LiteralPath $core).Hash -ne $hash) { throw 'Idempotence failed.' }
Add-Content -LiteralPath $core -Value '// local edit'
$rejected = $false
try { & $installer -ProjectPath $project | Out-Null } catch { $rejected = $_.Exception.Message -like 'Local changes detected:*' }
if (!$rejected -or !(Get-Content -LiteralPath $core -Tail 1).Contains('local edit')) { throw 'Local edit protection failed.' }
& $installer -ProjectPath $project -Force | Out-Null
if ((Get-FileHash -LiteralPath $core).Hash -ne $hash -or !(Test-Path -LiteralPath (Join-Path $project 'LocalOnly/UdonSharpAuthoringInstall'))) { throw 'Force backup/update failed.' }
[IO.File]::WriteAllText((Join-Path $project 'Packages/manifest.json'), '{"dependencies":{"com.besty.unity-skills":"test-fixture"}}')
New-Item -ItemType Directory -Path (Join-Path $project 'Packages/com.besty.unity-skills') -Force | Out-Null
[IO.File]::WriteAllText((Join-Path $project 'Packages/com.besty.unity-skills/package.json'), '{"version":"2.9.1"}')
& $installer -ProjectPath $project | Out-Null
if (!(Test-Path -LiteralPath $adapter)) { throw 'Optional adapter install failed.' }
[IO.File]::WriteAllText((Join-Path $project 'Packages/com.besty.unity-skills/package.json'), '{"version":"2.8.4"}')
$rejected = $false
try { & $installer -ProjectPath $project | Out-Null } catch { $rejected = $_.Exception.Message -like '*requires UnitySkills 2.9.1*' }
if (!$rejected) { throw 'Old adapter API dependency was not rejected.' }
& $installer -ProjectPath $project -SkipUnitySkills | Out-Null
if (Test-Path -LiteralPath $adapter) { throw 'Optional adapter was not safely disabled.' }
[pscustomobject]@{ passed = @('whatif_no_writes','core_without_unityskills','idempotence','local_edit_rejected','force_backup','optional_adapter','old_adapter_dependency_rejected','adapter_disable'); project = $project }
