<#
.SYNOPSIS
    One-time file move for "one signature per account" and "one logo per organisation" (owner decision 2026-12-02, database scripts 691 to 695).

.DESCRIPTION
    Every app uses one common document folder (ApplicationFilePath:Doc_BasePath, the same value in every service of an environment), and each service keeps
    its files in its own portal folder under it (FilePortalFolder: ParishAcutis, DPCommon for Diocese and Parish, Event, Donor, Congregation, EventAcutis).
    Run once per environment, after scripts 691 to 695 have been applied. It copies, under that common folder:
      1. the pastor signatures      DPCommon\Priests\Signatures\*   ->  DPCommon\Users\Signatures\
         (script 691 moved their names from Diocese.Person.SignatureFileName to dbo.UserDetails.SignatureFileName; the APIs now read Users\Signatures)
      2. the Parish Acutis logos    ParishAcutis\Dioceses\Logos\*   ->  DPCommon\Dioceses\Logos\
                                    ParishAcutis\Parishes\Logos\*   ->  DPCommon\Parishes\Logos\
         (Parish Acutis now keeps the diocese and parish logos in the DPCommon portal folder)
    The file names are server-chosen GUIDs, so nothing collides; a file that already exists at the target is left alone. Safe to run more than once.
    The sources are kept unless -RemoveSource is given.

.EXAMPLE
    .\scripts\migrate-logo-signature-files.ps1 -CommonRoot 'C:\Inetpub\vhosts\newoptionc.com\dev_MicroService\dev_chms_docs' -WhatIf
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true)][string] $CommonRoot,
    [switch] $RemoveSource
)

$ErrorActionPreference = 'Stop'

$moves = @(
    @{ From = Join-Path $CommonRoot 'DPCommon\Priests\Signatures';   To = Join-Path $CommonRoot 'DPCommon\Users\Signatures' },
    @{ From = Join-Path $CommonRoot 'ParishAcutis\Dioceses\Logos';   To = Join-Path $CommonRoot 'DPCommon\Dioceses\Logos' },
    @{ From = Join-Path $CommonRoot 'ParishAcutis\Parishes\Logos';   To = Join-Path $CommonRoot 'DPCommon\Parishes\Logos' }
)

foreach ($move in $moves) {
    if (-not (Test-Path -LiteralPath $move.From)) {
        Write-Host "Skipped (no folder): $($move.From)"
        continue
    }

    if (-not (Test-Path -LiteralPath $move.To) -and $PSCmdlet.ShouldProcess($move.To, 'Create folder')) {
        New-Item -ItemType Directory -Path $move.To | Out-Null
    }

    $copied = 0
    $kept = 0
    foreach ($file in Get-ChildItem -LiteralPath $move.From -File) {
        $target = Join-Path $move.To $file.Name
        if (Test-Path -LiteralPath $target) {
            $kept++
        }
        elseif ($PSCmdlet.ShouldProcess($target, "Copy $($file.FullName)")) {
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $copied++
        }

        if ($RemoveSource -and (Test-Path -LiteralPath $target) -and $PSCmdlet.ShouldProcess($file.FullName, 'Remove source')) {
            Remove-Item -LiteralPath $file.FullName
        }
    }

    Write-Host "$($move.From) -> $($move.To): $copied copied, $kept already there"
}
