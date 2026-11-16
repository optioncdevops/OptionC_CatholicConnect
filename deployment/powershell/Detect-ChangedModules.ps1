<#
.SYNOPSIS
    Works out which deployable components a set of commits changes, from the real project graph.

.DESCRIPTION
    1. Reads every .csproj under the backend source root and follows ProjectReference transitively, so a change in a
       shared library (CatholicConnect.Core, Unified, Persistence, DPCommon, EDCommon) marks every API (and the gateway)
       that compiles it. The dependencies declared in modules.json are checked against this graph; a difference fails
       the run, so the map cannot drift silently from the code.
    2. Solution-wide build files (Directory.Build.props, .editorconfig, the .slnx, global.json, NuGet config) mark every
       backend component.
    3. Each frontend app folder (Source/Frontend/{app}) marks its own app only; the apps share no package.
    4. Backend tests, database scripts, documentation and pipeline files deploy nothing; tests still trigger the backend
       CI build and database scripts are reported (they are applied by hand, never by the pipeline).
    5. A source fingerprint per component (SHA-256 of the git tree ids of every path it is built from) is written so the
       production deployment can tell which components differ from what is running.

    With no usable base (first push, unknown commit) every component is reported as changed.

.PARAMETER BaseRef
    Commit, tag or branch to compare with. Empty, all zeros or unknown = everything changed.

.PARAMETER HeadRef
    Commit to inspect (default HEAD).

.PARAMETER All
    Report every component as changed (release builds).

.PARAMETER OutputPath
    Where to write the JSON result.

.PARAMETER GitHubOutput
    Also write the step outputs (backend_changed, frontend_apps, changed_components, ...) to $env:GITHUB_OUTPUT.

.EXAMPLE
    ./Detect-ChangedModules.ps1 -BaseRef origin/master -HeadRef HEAD -OutputPath changes.json
#>
[CmdletBinding()]
param(
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [string] $RepositoryRoot = (Join-Path $PSScriptRoot '../..'),
    [string] $BaseRef,
    [string] $HeadRef = 'HEAD',
    [switch] $All,
    [string] $OutputPath,
    [switch] $GitHubOutput
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

function Invoke-Git {
    param([string[]] $Arguments, [switch] $AllowFailure)
    $output = & git -C $script:Root @Arguments 2>$null
    if ($LASTEXITCODE -ne 0) {
        if ($AllowFailure) { return $null }
        throw "git $($Arguments -join ' ') failed (exit $LASTEXITCODE)."
    }
    return $output
}

function ConvertTo-RepoPath {
    param([string] $FullPath)
    $relative = $FullPath.Substring($script:Root.Length).TrimStart('\', '/')
    return $relative.Replace('\', '/')
}

function Get-ProjectGraph {
    <# Map: repo-relative csproj path -> @{ name; directory; references = repo-relative csproj paths } #>
    param([string] $SourceRoot)
    $graph = @{}
    $projects = Get-ChildItem -LiteralPath (Join-Path $script:Root $SourceRoot) -Filter '*.csproj' -Recurse -File |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
    foreach ($project in $projects) {
        $xml = [xml](Get-Content -LiteralPath $project.FullName -Raw)
        $references = @()
        foreach ($node in @($xml.SelectNodes('//*[local-name()="ProjectReference"]'))) {
            $include = $node.GetAttribute('Include').Replace('\', [IO.Path]::DirectorySeparatorChar)
            $full = [IO.Path]::GetFullPath((Join-Path $project.DirectoryName $include))
            $references += (ConvertTo-RepoPath $full)
        }
        $key = ConvertTo-RepoPath $project.FullName
        $graph[$key] = [pscustomobject]@{
            name       = [IO.Path]::GetFileNameWithoutExtension($project.Name)
            directory  = (ConvertTo-RepoPath $project.DirectoryName) + '/'
            references = $references
        }
    }
    return $graph
}

function Get-Closure {
    param([hashtable] $Graph, [string] $Project)
    $seen = New-Object System.Collections.Generic.HashSet[string]
    $stack = New-Object System.Collections.Stack
    $stack.Push($Project)
    while ($stack.Count -gt 0) {
        $current = $stack.Pop()
        if (-not $seen.Add($current)) { continue }
        if (-not $Graph.ContainsKey($current)) { throw "Project reference not found in the repository: $current" }
        foreach ($reference in $Graph[$current].references) { $stack.Push($reference) }
    }
    return @($seen)
}

function Test-PathMatch {
    param([string] $File, [string] $Pattern)
    if ($Pattern.EndsWith('/')) { return $File.StartsWith($Pattern, [StringComparison]::OrdinalIgnoreCase) }
    return [string]::Equals($File, $Pattern, [StringComparison]::OrdinalIgnoreCase)
}

function Get-Fingerprint {
    param([string[]] $Paths)
    $lines = foreach ($path in ($Paths | Sort-Object -Unique)) {
        $spec = '{0}:{1}' -f $HeadRef, $path.TrimEnd('/')
        $id = Invoke-Git -Arguments @('rev-parse', '--verify', '--quiet', $spec) -AllowFailure
        if (-not $id) { $id = 'absent' }
        '{0} {1}' -f $path, (@($id)[0])
    }
    return Get-OptionCStringSha256 -Text ($lines -join "`n")
}

$result = $null
try {
    $script:Root = (Resolve-Path $RepositoryRoot).Path.TrimEnd('\', '/')
    $modules = Get-OptionCModules -Path $ModulesConfig
    $rules = $modules.changeRules
    $backendRoot = [string]$modules.repository.backendSourceRoot

    $headSha = @(Invoke-Git -Arguments @('rev-parse', $HeadRef))[0]

    # ---- changed files ------------------------------------------------------------------------------------------
    $compareAll = [bool]$All
    $baseSha = $null
    $reason = if ($All) { 'All components requested' } else { $null }
    if (-not $compareAll) {
        if ([string]::IsNullOrWhiteSpace($BaseRef) -or $BaseRef -match '^0+$') {
            $compareAll = $true; $reason = 'No base commit (first push or new branch): every component is treated as changed'
        }
        else {
            $baseSha = @(Invoke-Git -Arguments @('rev-parse', '--verify', '--quiet', "$BaseRef^{commit}") -AllowFailure)[0]
            if (-not $baseSha) { $compareAll = $true; $reason = "Base '$BaseRef' is not in the clone: every component is treated as changed" }
        }
    }
    $changedFiles = @()
    if (-not $compareAll) {
        $mergeBase = @(Invoke-Git -Arguments @('merge-base', $baseSha, $headSha) -AllowFailure)[0]
        $from = if ($mergeBase) { $mergeBase } else { $baseSha }
        $changedFiles = @(Invoke-Git -Arguments @('diff', '--name-only', '--no-renames', $from, $headSha) | Where-Object { $_ })
        # a rename shows the old and the new path because of --no-renames: both sides are considered
    }

    # ---- project graph and dependency check ----------------------------------------------------------------------
    $graph = Get-ProjectGraph -SourceRoot $backendRoot
    $nameToPath = @{}
    foreach ($key in $graph.Keys) { $nameToPath[$graph[$key].name] = $key }

    $components = [ordered]@{}
    $mapErrors = @()
    foreach ($component in $modules.components) {
        $watch = @()
        $computedDeps = @()
        if ($component.type -eq 'frontend') {
            $watch += ($component.source.appPath.TrimEnd('/') + '/')
        }
        else {
            $project = [string]$component.source.projectPath
            if (-not $graph.ContainsKey($project)) { $mapErrors += "$($component.name): project $project not found"; continue }
            $closure = Get-Closure -Graph $graph -Project $project
            foreach ($p in $closure) { $watch += $graph[$p].directory }
            $computedDeps = @($closure | Where-Object { $_ -ne $project } | ForEach-Object { $graph[$_].name } | Sort-Object)
            $declared = @($component.dependencies | Sort-Object)
            $diff = Compare-Object -ReferenceObject $declared -DifferenceObject $computedDeps
            if ($diff) {
                $mapErrors += "$($component.name): modules.json dependencies [$($declared -join ', ')] differ from the project graph [$($computedDeps -join ', ')]"
            }
            $watch += @($rules.backendGlobalPaths)
        }

        $reasons = @()
        if ($compareAll) { $reasons += $reason }
        else {
            foreach ($file in $changedFiles) {
                foreach ($pattern in $watch) {
                    if (Test-PathMatch -File $file -Pattern $pattern) { $reasons += "$file"; break }
                }
            }
        }
        $components[$component.name] = [pscustomobject]@{
            name         = $component.name
            type         = $component.type
            changed      = ($reasons.Count -gt 0)
            reasons      = @($reasons | Select-Object -First 25)
            dependencies = $computedDeps
            watchPaths   = @($watch | Sort-Object -Unique)
            fingerprint  = Get-Fingerprint -Paths $watch
        }
    }
    if ($mapErrors.Count -gt 0) {
        throw ("deployment/config/modules.json does not match the code:`n  " + ($mapErrors -join "`n  "))
    }

    # ---- non-deployable changes ---------------------------------------------------------------------------------
    $matchAny = {
        param($patterns)
        if ($compareAll) { return $true }
        foreach ($file in $changedFiles) { foreach ($p in @($patterns)) { if (Test-PathMatch -File $file -Pattern $p) { return $true } } }
        return $false
    }
    $testsChanged = & $matchAny $rules.backendTestOnlyPaths
    $databaseChanged = if ($compareAll) { $false } else { & $matchAny $rules.databasePaths }
    $toolingChanged = & $matchAny $rules.toolingPaths

    $changed = @($components.Values | Where-Object { $_.changed })
    $affectedConsumers = @()
    foreach ($c in $changed) {
        $def = Get-OptionCComponent -Modules $modules -Name $c.name
        if ($def.PSObject.Properties['consumers']) {
            foreach ($consumer in @($def.consumers)) {
                if (-not $components[$consumer].changed -and -not ($affectedConsumers | Where-Object { $_.component -eq $consumer })) {
                    $affectedConsumers += [pscustomobject]@{ component = $consumer; becauseOf = $c.name }
                }
            }
        }
    }

    $backendChanged = $testsChanged -or $toolingChanged -or (@($changed | Where-Object { $_.type -ne 'frontend' }).Count -gt 0)
    $frontendApps = @($changed | Where-Object { $_.type -eq 'frontend' } | ForEach-Object {
            (Get-OptionCComponent -Modules $modules -Name $_.name).source.appPath.TrimEnd('/').Split('/')[-1] })
    if ($toolingChanged -and -not $compareAll) {
        # a pipeline change is validated by building every frontend app once
        $frontendApps = @($modules.components | Where-Object { $_.type -eq 'frontend' } | ForEach-Object { $_.source.appPath.TrimEnd('/').Split('/')[-1] })
    }

    $result = [pscustomobject]@{
        schemaVersion      = 1
        baseRef            = $BaseRef
        baseSha            = $baseSha
        headSha            = $headSha
        compareAll         = $compareAll
        changedFileCount   = $changedFiles.Count
        changedComponents  = @($changed | ForEach-Object { $_.name })
        affectedConsumers  = $affectedConsumers
        backendChanged     = [bool]$backendChanged
        backendTestsChanged = [bool]$testsChanged
        frontendApps       = $frontendApps
        databaseChanged    = [bool]$databaseChanged
        toolingChanged     = [bool]$toolingChanged
        components         = $components
    }

    Write-DeploymentLog ("Compared {0} -> {1}: {2} changed file(s)" -f ($(if ($compareAll) { '(all)' } else { $baseSha.Substring(0, 12) })), $headSha.Substring(0, 12), $changedFiles.Count)
    Write-DeploymentLog ("Changed components: {0}" -f ($(if ($result.changedComponents.Count) { $result.changedComponents -join ', ' } else { 'none' })))
    foreach ($a in $affectedConsumers) { Write-DeploymentLog "Review: $($a.component) consumes $($a.becauseOf), which changed (its own artifact is unchanged)." -Level WARN }
    if ($databaseChanged) { Write-DeploymentLog 'Database scripts changed. They are NOT applied by the pipeline: follow the manual, approved database process (Doc/Deployment/DATABASE-POLICY.md).' -Level WARN }

    if ($OutputPath) { Write-OptionCJson -Object $result -Path $OutputPath }
    if ($GitHubOutput -and $env:GITHUB_OUTPUT) {
        $lines = @(
            "backend_changed=$(([bool]$backendChanged).ToString().ToLowerInvariant())",
            "frontend_apps=$(ConvertTo-Json -InputObject @($frontendApps) -Compress)",
            "changed_components=$(ConvertTo-Json -InputObject @($result.changedComponents) -Compress)",
            "database_changed=$(([bool]$databaseChanged).ToString().ToLowerInvariant())",
            "tooling_changed=$(([bool]$toolingChanged).ToString().ToLowerInvariant())",
            "head_sha=$headSha"
        )
        Add-Content -LiteralPath $env:GITHUB_OUTPUT -Value $lines -Encoding UTF8
    }
    if ($env:GITHUB_STEP_SUMMARY) {
        $summary = @('### Change detection', '', "| Component | Changed | First reason |", '|---|---|---|')
        foreach ($c in $components.Values) { $summary += "| $($c.name) | $(if ($c.changed) { 'yes' } else { 'no' }) | $(if ($c.reasons.Count) { $c.reasons[0] } else { '' }) |" }
        if ($databaseChanged) { $summary += ''; $summary += '> Database scripts changed: apply them through the manual database process, never through this pipeline.' }
        Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value $summary -Encoding UTF8
    }
    $result
    exit 0
}
catch {
    Write-DeploymentLog "Change detection failed: $($_.Exception.Message)" -Level ERROR
    exit 1
}
