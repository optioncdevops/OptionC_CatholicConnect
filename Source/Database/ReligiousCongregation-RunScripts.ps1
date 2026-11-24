<#
.SYNOPSIS
    Applies the Religious Congregations scripts of 2.Script in their run order (not number order), stopping at the first error.

.DESCRIPTION
    The congregation scripts were numbered in parallel worktrees, so their numbers do not follow the order they must run in.
    A later version of a procedure has a lower number in some cases (for example 370 to 378 re-create procedures of 390 to 405),
    so re-running an older script after a newer one would put the old procedure version back. Always run the whole list in
    this order:

        460-478  RC0 to RC2 (renamed from 142-160 at the merge of dev, 2026-11-23)
        300-307  RC3, RC4
        330-336  RC5
        350-355  RC6
        390-405  RC7
        420-423  RC9
        370-378  RC8 (depends on the RC7 columns of 390 / 403)
        440-454  RC10 (454 drops the old dbo portal procedures)
        480-484  QA pass 2026-11-23 (480-481: portal accounts block a delete and the type change), 482 (2026-11-24: Acutis menus moved to ids 12 / 13), 483-484 (2026-11-24: the request states the canonical right, form and Clerical Or Lay)

    Every script is re-runnable. Each one runs with "sqlcmd -C -I -b -i" (Source/Database/README.md rule 8). With -User the
    password is read by sqlcmd from the environment variable SQLCMDPASSWORD, never from a parameter; without -User the
    connection uses integrated security (-E). Nothing is written anywhere but the target database.

.PARAMETER Server
    The SQL Server instance (required unless -ListOnly).

.PARAMETER Database
    The database (required unless -ListOnly), normally optionccom_parish.

.PARAMETER User
    A SQL login. Set SQLCMDPASSWORD in the session first. Leave it out for integrated security.

.PARAMETER ListOnly
    Prints the ordered list, checks that every file exists exactly once and stops; no database is contacted.

.EXAMPLE
    .\ReligiousCongregation-RunScripts.ps1 -ListOnly

.EXAMPLE
    $env:SQLCMDPASSWORD = '<from the vault>'; .\ReligiousCongregation-RunScripts.ps1 -Server myserver -Database optionccom_parish -User myuser
#>
[CmdletBinding()]
param(
    [string]$Server,
    [string]$Database,
    [string]$User,
    [switch]$ListOnly
)

$ErrorActionPreference = 'Stop'

# The run order: inclusive number ranges, applied top to bottom.
$ranges = @(
    @(460, 478),
    @(300, 307),
    @(330, 336),
    @(350, 355),
    @(390, 405),
    @(420, 423),
    @(370, 378),
    @(440, 454),
    @(480, 484)
)

$scriptFolder = Join-Path $PSScriptRoot '2.Script'

# Resolve every number to exactly one file "{NNN}_*.sql".
$plan = New-Object System.Collections.Generic.List[object]
$problems = New-Object System.Collections.Generic.List[string]
foreach ($range in $ranges) {
    for ($n = $range[0]; $n -le $range[1]; $n++) {
        $found = @(Get-ChildItem -Path $scriptFolder -Filter ('{0:D3}_*.sql' -f $n) -File)
        if ($found.Count -eq 1) {
            $plan.Add($found[0])
        }
        elseif ($found.Count -eq 0) {
            $problems.Add(('{0:D3}: no file' -f $n))
        }
        else {
            $problems.Add(('{0:D3}: {1} files ({2})' -f $n, $found.Count, (($found | ForEach-Object { $_.Name }) -join ', ')))
        }
    }
}

$total = $plan.Count
for ($i = 0; $i -lt $total; $i++) {
    Write-Output ('{0,3}/{1}  {2}' -f ($i + 1), $total, $plan[$i].Name)
}

if ($problems.Count -gt 0) {
    Write-Output ''
    Write-Output 'Missing or ambiguous script numbers:'
    $problems | ForEach-Object { Write-Output "  $_" }
    exit 1
}

if ($ListOnly) {
    Write-Output ''
    Write-Output "All $total files found. List only: nothing was run."
    exit 0
}

if ([string]::IsNullOrWhiteSpace($Server) -or [string]::IsNullOrWhiteSpace($Database)) {
    Write-Output 'Give -Server and -Database (or -ListOnly).'
    exit 2
}

if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
    Write-Output 'sqlcmd was not found on the PATH.'
    exit 2
}

$auth = @('-E')
if (-not [string]::IsNullOrWhiteSpace($User)) {
    if ([string]::IsNullOrEmpty($env:SQLCMDPASSWORD)) {
        Write-Output 'Set the environment variable SQLCMDPASSWORD before running with -User.'
        exit 2
    }
    $auth = @('-U', $User)
}

Write-Output ''
Write-Output "Applying $total scripts to $Database on $Server, stopping at the first error."
for ($i = 0; $i -lt $total; $i++) {
    $file = $plan[$i]
    Write-Output ''
    Write-Output ('[{0}/{1}] {2}' -f ($i + 1), $total, $file.Name)
    & sqlcmd -S $Server -d $Database @auth -C -I -b -i $file.FullName
    if ($LASTEXITCODE -ne 0) {
        Write-Output ('FAILED: {0} (sqlcmd exit code {1}). Stopped; the scripts after it were not run.' -f $file.Name, $LASTEXITCODE)
        exit $LASTEXITCODE
    }
    Write-Output ('OK: {0}' -f $file.Name)
}

Write-Output ''
Write-Output "Done: $total of $total scripts applied."
exit 0
