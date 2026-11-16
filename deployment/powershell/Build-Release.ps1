<#
.SYNOPSIS
    Packages CI build output into versioned, checksummed release artifacts and writes the release manifest.

.DESCRIPTION
    Runs in CI only (GitHub-hosted runners); production never builds. Three modes:

    -Mode Backend   dotnet publish (Release, --no-build: the solution was built and tested by the previous CI step)
                    of the gateway and every backend API from modules.json, checks the required files, and zips each
                    publish folder into {OutputDirectory}/{artifact}.zip. web.config and appsettings.json are not
                    published (each .csproj sets CopyToPublishDirectory=Never): the server keeps its own.
    -Mode Frontend  checks the Vite dist folder of one app (index.html, the /assets files it references, no placeholder
                    or localhost API URL left in the bundle) and zips it into {OutputDirectory}/frontend-{app}.zip.
    -Mode Manifest  computes SHA-256 and size of every artifact and writes release-manifest.json and SHA256SUMS.txt:
                    commit, build number, run id, timestamp, version, changed components (from Detect-ChangedModules
                    output), and per component its artifact, checksum and source fingerprint.

.EXAMPLE
    ./Build-Release.ps1 -Mode Backend -Version 20261116.42 -CommitSha $env:GITHUB_SHA -OutputDirectory out/packages
    ./Build-Release.ps1 -Mode Frontend -FrontendApp parish -Version 20261116.42 -CommitSha $env:GITHUB_SHA -OutputDirectory out/packages
    ./Build-Release.ps1 -Mode Manifest -Version 20261116.42 -CommitSha $env:GITHUB_SHA -OutputDirectory out/release -DetectionJson changes.json -RequireAllComponents
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][ValidateSet('Backend', 'Frontend', 'Manifest')][string] $Mode,
    [Parameter(Mandatory = $true)][ValidatePattern('^\d{8}\.\d+$')][string] $Version,
    [Parameter(Mandatory = $true)][ValidatePattern('^[0-9a-f]{40}$')][string] $CommitSha,
    [Parameter(Mandatory = $true)][string] $OutputDirectory,
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [string] $RepositoryRoot = (Join-Path $PSScriptRoot '../..'),
    [string] $FrontendApp,
    [string] $DetectionJson,
    [string] $BuildNumber = $env:GITHUB_RUN_NUMBER,
    [string] $RunId = $env:GITHUB_RUN_ID,
    [string] $RunAttempt = $env:GITHUB_RUN_ATTEMPT,
    [string] $Branch = $env:GITHUB_REF_NAME,
    [string] $Repository = $env:GITHUB_REPOSITORY,
    [string] $Configuration = 'Release',
    [switch] $RequireAllComponents
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

function New-ZipFromFolder {
    param([string] $Source, [string] $Destination)
    Initialize-OptionCZip
    if (Test-Path -LiteralPath $Destination) { Remove-Item -LiteralPath $Destination -Force }
    [System.IO.Compression.ZipFile]::CreateFromDirectory($Source, $Destination, [System.IO.Compression.CompressionLevel]::Optimal, $false)
}

try {
    $root = (Resolve-Path $RepositoryRoot).Path
    $modules = Get-OptionCModules -Path $ModulesConfig
    if (-not (Test-Path -LiteralPath $OutputDirectory)) { New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null }
    $OutputDirectory = (Resolve-Path $OutputDirectory).Path

    switch ($Mode) {
        'Backend' {
            $staging = Join-Path ([IO.Path]::GetTempPath()) ("optionc-publish-" + [guid]::NewGuid().ToString('N'))
            New-Item -ItemType Directory -Path $staging | Out-Null
            try {
                foreach ($component in ($modules.components | Where-Object { $_.type -ne 'frontend' })) {
                    $project = Join-Path $root $component.source.projectPath
                    $target = Join-Path $staging $component.artifact.name
                    Write-DeploymentLog "Publishing $($component.source.projectPath)" -Component $component.name
                    & dotnet publish $project -c $Configuration --no-build --nologo -o $target "-p:InformationalVersion=$Version+$CommitSha" "-p:SourceRevisionId=$CommitSha"
                    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $($component.name) (exit $LASTEXITCODE)." }

                    $missing = Test-OptionCRequiredFiles -Root $target -Required @($component.artifact.requiredFiles)
                    if ($missing.Count) { throw "$($component.name): publish output is missing $($missing -join ', ')." }
                    foreach ($serverOwned in @('web.config', 'appsettings.json')) {
                        if (Test-Path -LiteralPath (Join-Path $target $serverOwned)) {
                            throw "$($component.name): $serverOwned is in the publish output, but it is server-owned (CopyToPublishDirectory=Never). Check the .csproj."
                        }
                    }
                    $zip = Join-Path $OutputDirectory "$($component.artifact.name).zip"
                    New-ZipFromFolder -Source $target -Destination $zip
                    Write-DeploymentLog ("Packaged {0} ({1:N1} MB)" -f (Split-Path -Leaf $zip), ((Get-Item -LiteralPath $zip).Length / 1MB)) -Level SUCCESS -Component $component.name
                }
            }
            finally { Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue }
        }

        'Frontend' {
            if (-not $FrontendApp) { throw '-FrontendApp is required in Frontend mode.' }
            $component = $modules.components | Where-Object { $_.type -eq 'frontend' -and $_.source.appPath.TrimEnd('/').Split('/')[-1] -eq $FrontendApp } | Select-Object -First 1
            if (-not $component) { throw "No frontend component for app '$FrontendApp' in modules.json." }
            $dist = Join-Path (Join-Path $root $component.source.appPath) $component.build.distPath
            if (-not (Test-Path -LiteralPath $dist -PathType Container)) { throw "$($component.name): dist folder not found at $dist (did the Vite build run?)." }

            $missing = Test-OptionCRequiredFiles -Root $dist -Required @($component.artifact.requiredFiles)
            if ($missing.Count) { throw "$($component.name): dist is missing $($missing -join ', ')." }

            $index = Get-Content -LiteralPath (Join-Path $dist 'index.html') -Raw
            if ($index -notmatch '<div id="root"') { throw "$($component.name): dist/index.html has no <div id=""root"">." }
            $assetRefs = @([regex]::Matches($index, '(?:src|href)="/(assets/[^"]+)"') | ForEach-Object { $_.Groups[1].Value })
            if ($assetRefs.Count -eq 0) { throw "$($component.name): dist/index.html references no /assets file." }
            foreach ($ref in $assetRefs) {
                if (-not (Test-Path -LiteralPath (Join-Path $dist $ref) -PathType Leaf)) { throw "$($component.name): index.html references $ref, which is not in dist." }
            }
            $forbidden = @($component.artifact.forbiddenContent)
            if ($forbidden.Count) {
                foreach ($file in (Get-ChildItem -LiteralPath $dist -Recurse -File -Include *.js, *.html)) {
                    $text = Get-Content -LiteralPath $file.FullName -Raw
                    foreach ($value in $forbidden) {
                        if ($value -and $text.Contains($value)) {
                            throw "$($component.name): $($file.Name) contains '$value'. The production build must use the real gateway URL (GitHub variable PROD_VITE_API_BASE_URL)."
                        }
                    }
                }
            }
            $zip = Join-Path $OutputDirectory "$($component.artifact.name).zip"
            New-ZipFromFolder -Source $dist -Destination $zip
            Write-DeploymentLog ("Packaged {0} ({1} files, {2:N1} MB)" -f (Split-Path -Leaf $zip), @(Get-ChildItem -LiteralPath $dist -Recurse -File).Count, ((Get-Item -LiteralPath $zip).Length / 1MB)) -Level SUCCESS -Component $component.name
        }

        'Manifest' {
            $detection = $null
            if ($DetectionJson) { $detection = Read-OptionCJson -Path $DetectionJson }
            if ($detection -and $detection.headSha -ne $CommitSha) { throw "Change detection was run for $($detection.headSha), not for $CommitSha." }

            $entries = @()
            $sums = @()
            foreach ($component in $modules.components) {
                $file = "$($component.artifact.name).zip"
                $path = Join-Path $OutputDirectory $file
                if (-not (Test-Path -LiteralPath $path)) {
                    if ($RequireAllComponents) { throw "Artifact $file is missing; a release build must package every component." }
                    continue
                }
                $entries_ = Get-OptionCZipEntries -Path $path
                foreach ($e in $entries_) { if (-not (Test-OptionCZipEntrySafe -EntryName $e)) { throw "${file}: unsafe entry $e" } }
                $missing = Test-OptionCRequiredFiles -ZipEntries $entries_ -Required @($component.artifact.requiredFiles)
                if ($missing.Count) { throw "${file}: missing $($missing -join ', ')." }

                $sha = Get-OptionCFileSha256 -Path $path
                $info = $null
                if ($detection) { $info = $detection.components.($component.name) }
                $entries += [pscustomobject]@{
                    name        = $component.name
                    type        = $component.type
                    artifact    = $file
                    sha256      = $sha
                    sizeBytes   = (Get-Item -LiteralPath $path).Length
                    fileCount   = @($entries_ | Where-Object { -not $_.EndsWith('/') }).Count
                    changed     = if ($info) { [bool]$info.changed } else { $true }
                    fingerprint = if ($info) { [string]$info.fingerprint } else { $null }
                }
                $sums += "$sha  $file"
            }
            if ($entries.Count -eq 0) { throw "No artifact found in $OutputDirectory." }

            $manifest = [pscustomobject]@{
                schemaVersion     = 1
                application       = $modules.application
                version           = $Version
                releaseTag        = "v$Version"
                commitSha         = $CommitSha
                branch            = $Branch
                repository        = $Repository
                buildNumber       = $BuildNumber
                runId             = $RunId
                runAttempt        = $RunAttempt
                buildTimestampUtc = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
                comparedWith      = if ($detection) { $detection.baseSha } else { $null }
                changedComponents = @($entries | Where-Object { $_.changed } | ForEach-Object { $_.name })
                databaseChanged   = if ($detection) { [bool]$detection.databaseChanged } else { $false }
                databasePolicy    = 'Database scripts are never applied by this pipeline (Doc/Deployment/DATABASE-POLICY.md).'
                components        = $entries
            }
            Write-OptionCJson -Object $manifest -Path (Join-Path $OutputDirectory 'release-manifest.json')
            Set-Content -LiteralPath (Join-Path $OutputDirectory 'SHA256SUMS.txt') -Value $sums -Encoding ASCII
            Write-DeploymentLog ("Manifest v{0}: {1} artifact(s), changed: {2}" -f $Version, $entries.Count, ($(if ($manifest.changedComponents.Count) { $manifest.changedComponents -join ', ' } else { 'none' }))) -Level SUCCESS
            if ($env:GITHUB_STEP_SUMMARY) {
                $lines = @("### Release v$Version", '', "Commit ``$CommitSha``", '', '| Component | Changed | Artifact | SHA-256 |', '|---|---|---|---|')
                foreach ($e in $entries) { $lines += "| $($e.name) | $(if ($e.changed) { 'yes' } else { 'no' }) | $($e.artifact) | ``$($e.sha256.Substring(0, 16))…`` |" }
                Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value $lines -Encoding UTF8
            }
        }
    }
    exit 0
}
catch {
    Write-DeploymentLog "Build-Release ($Mode) failed: $($_.Exception.Message)" -Level ERROR
    exit 1
}
