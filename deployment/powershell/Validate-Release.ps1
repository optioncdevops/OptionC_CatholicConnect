<#
.SYNOPSIS
    Verifies a release bundle before it is published or deployed: manifest, checksums, contents and provenance fields.

.DESCRIPTION
    Read-only. Fails (exit 1) when any of these is not true:
      - release-manifest.json exists, has schemaVersion 1, a version, a 40-character commit SHA and components
      - the commit and version match the expected values when they are given (the release tag / the CI run)
      - SHA256SUMS.txt lists exactly the manifest artifacts with the same checksums
      - every artifact that is required (all, or the -Components list) is present, its SHA-256 and size match the
        manifest, it is a readable zip with no absolute or '..' path, and it contains the required files of modules.json
      - no component in the manifest is unknown to modules.json

.EXAMPLE
    ./Validate-Release.ps1 -ReleaseDirectory ./release -ExpectedCommitSha $sha -ExpectedVersion 20261116.42
    ./Validate-Release.ps1 -ReleaseDirectory D:\OptionC\Incoming\20261116.42 -Components api-parish,gateway
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $ReleaseDirectory,
    [string] $ExpectedCommitSha,
    [string] $ExpectedVersion,
    [string[]] $Components,
    [string] $ModulesConfig = (Join-Path $PSScriptRoot '../config/modules.json'),
    [switch] $PassThru
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OptionC.Common.ps1')

$errors = New-Object System.Collections.Generic.List[string]
$checked = @()
$manifest = $null
try {
    $Components = @($Components | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if (-not (Test-Path -LiteralPath $ReleaseDirectory -PathType Container)) { throw "Release directory not found: $ReleaseDirectory" }
    $modules = Get-OptionCModules -Path $ModulesConfig
    $manifestPath = Join-Path $ReleaseDirectory 'release-manifest.json'
    $manifest = Read-OptionCJson -Path $manifestPath

    if ($manifest.schemaVersion -ne 1) { $errors.Add("Manifest schemaVersion '$($manifest.schemaVersion)' is not 1.") }
    if ([string]$manifest.version -notmatch '^\d{8}\.\d+$') { $errors.Add("Manifest version '$($manifest.version)' is not in the form yyyyMMdd.N.") }
    if ([string]$manifest.commitSha -notmatch '^[0-9a-f]{40}$') { $errors.Add('Manifest commitSha is not a full 40-character SHA.') }
    if ($ExpectedCommitSha -and $manifest.commitSha -ne $ExpectedCommitSha) { $errors.Add("Manifest commit $($manifest.commitSha) is not the expected commit $ExpectedCommitSha.") }
    if ($ExpectedVersion -and $manifest.version -ne $ExpectedVersion) { $errors.Add("Manifest version $($manifest.version) is not the expected version $ExpectedVersion.") }
    if (@($manifest.components).Count -eq 0) { $errors.Add('Manifest lists no component.') }

    # SHA256SUMS.txt must agree with the manifest
    $sumsPath = Join-Path $ReleaseDirectory 'SHA256SUMS.txt'
    $sums = @{}
    if (Test-Path -LiteralPath $sumsPath) {
        foreach ($line in (Get-Content -LiteralPath $sumsPath)) {
            if ($line -match '^([0-9a-f]{64})\s+\*?(.+)$') { $sums[$Matches[2].Trim()] = $Matches[1] }
            elseif ($line.Trim()) { $errors.Add("SHA256SUMS.txt has an unreadable line: $line") }
        }
    }
    else { $errors.Add('SHA256SUMS.txt is missing.') }

    $known = @($modules.components | ForEach-Object { $_.name })
    $required = if ($Components.Count) { @($Components) } else { @($manifest.components | ForEach-Object { $_.name }) }
    foreach ($name in $required) {
        if ($name -notin @($manifest.components | ForEach-Object { $_.name })) { $errors.Add("Component '$name' is not in this release.") }
    }

    foreach ($entry in $manifest.components) {
        if ($entry.name -notin $known) { $errors.Add("Manifest component '$($entry.name)' is unknown to modules.json."); continue }
        if ($sums.Count -and $sums[$entry.artifact] -ne $entry.sha256) { $errors.Add("$($entry.artifact): SHA256SUMS.txt and the manifest disagree.") }
        if ($entry.name -notin $required) { continue }

        $path = Join-Path $ReleaseDirectory $entry.artifact
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { $errors.Add("$($entry.artifact) is missing."); continue }
        $actual = Get-OptionCFileSha256 -Path $path
        if ($actual -ne $entry.sha256) { $errors.Add("$($entry.artifact): checksum mismatch (manifest $($entry.sha256), file $actual)."); continue }
        if ((Get-Item -LiteralPath $path).Length -ne [long]$entry.sizeBytes) { $errors.Add("$($entry.artifact): size differs from the manifest.") }

        try { $zipEntries = Get-OptionCZipEntries -Path $path }
        catch { $errors.Add("$($entry.artifact) is not a readable zip: $($_.Exception.Message)"); continue }
        foreach ($e in $zipEntries) { if (-not (Test-OptionCZipEntrySafe -EntryName $e)) { $errors.Add("$($entry.artifact): unsafe entry '$e'.") } }
        $definition = Get-OptionCComponent -Modules $modules -Name $entry.name
        $missing = Test-OptionCRequiredFiles -ZipEntries $zipEntries -Required @($definition.artifact.requiredFiles)
        if ($missing.Count) { $errors.Add("$($entry.artifact): missing required file(s) $($missing -join ', ').") }
        $checked += $entry.name
    }
}
catch {
    $errors.Add($_.Exception.Message)
}

$result = [pscustomobject]@{
    success    = ($errors.Count -eq 0)
    version    = if ($manifest) { $manifest.version } else { $null }
    commitSha  = if ($manifest) { $manifest.commitSha } else { $null }
    validated  = $checked
    errors     = $errors.ToArray()
}
if ($result.success) {
    Write-DeploymentLog ("Release {0} ({1}) valid: {2} artifact(s) verified." -f $result.version, $result.commitSha, $checked.Count) -Level SUCCESS
}
else {
    foreach ($e in $errors) { Write-DeploymentLog $e -Level ERROR }
}
if ($PassThru) { $result }
if (-not $result.success) { exit 1 }
exit 0
