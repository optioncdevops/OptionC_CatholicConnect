# One-time copy of the files of the migrated Parish newsletters (Diocese phase 11 / Parish phase 15 step C; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT-NEWSLETTER.md
# section 2). Script 163 (dbo.usp_Newsletter_MigrateLegacy) copies every live Parish.Newsletter row into dbo.Newsletter with one dbo.NewsletterFile row that keeps the stored file
# name, but SQL does not move bytes: the files stay in the Parish service's Doc_BasePath folder Newsletters. This script copies them into the Newsletters folder of the shared
# DPCommon Doc_BasePath, where the Newsletter module reads them.
# It copies, never deletes; it skips a file that is already in the target folder (it never overwrites); it reports every migrated file that is missing from the source folder.
# The list of files is read from the database (the dbo.NewsletterFile rows of the migrated newsletters, dbo.Newsletter.LegacyNewsletterId IS NOT NULL), so only the migrated
# files are copied and a stray file of the folder is left alone.
# Usage (once per environment, after script 163, by hand like the go-live scripts):
#   powershell -File copy-legacy-newsletters.ps1 [-SourceFolder <Parish Doc_BasePath>\Newsletters] [-TargetFolder <DPCommon Doc_BasePath>\Newsletters] [-WhatIf]
# Defaults: the Doc_BasePath of the Parish API and of the Diocese API (the shared DPCommon root) in their appsettings.Development.json, each plus "Newsletters". On the
# development machine both point at the same DPCommon folder, so source and target are the same folder and the script only checks that the files are there.
# The connection string is read from the user-secrets of the Diocese API project (ConnectionStrings:ConnString), or, when they hold none, from its appsettings.Development.json;
# nothing secret is printed or written. Exit code 1 when a migrated file is missing from both folders.
param([string]$SourceFolder, [string]$TargetFolder, [switch]$WhatIf)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$dioceseProject = Join-Path $repo 'Source\Backend\src\Services\Diocese\CatholicConnect.Diocese.API'
$parishProject = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
$dioceseSettings = Get-Content (Join-Path $dioceseProject 'appsettings.Development.json') -Raw | ConvertFrom-Json
$parishSettings = Get-Content (Join-Path $parishProject 'appsettings.Development.json') -Raw | ConvertFrom-Json
if (-not $SourceFolder) { $SourceFolder = Join-Path ([string]$parishSettings.ApplicationFilePath.Doc_BasePath) 'Newsletters' }
if (-not $TargetFolder) { $TargetFolder = Join-Path ([string]$dioceseSettings.ApplicationFilePath.Doc_BasePath) 'Newsletters' }
# Outside Development the settings hold no Doc_BasePath: refuse a relative folder instead of reporting on the wrong one (pass -SourceFolder and -TargetFolder there).
foreach ($folder in @($SourceFolder, $TargetFolder)) { if (-not [IO.Path]::IsPathRooted($folder)) { throw "The folder '$folder' is not an absolute path: pass -SourceFolder and -TargetFolder for this environment." } }

#region Database access
$line = (dotnet user-secrets list --project $dioceseProject 2>$null) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
$connection = if ($line) { $line.Substring($line.IndexOf('=') + 1).Trim() } else { $dioceseSettings.ConnectionStrings.ConnString }
if (-not $connection) { throw 'No ConnectionStrings:ConnString in the user-secrets or the Development settings of the Diocese API project.' }
$builder = New-Object System.Data.Common.DbConnectionStringBuilder
$builder.set_ConnectionString($connection)
function Get-Part([string[]]$names) { foreach ($n in $names) { if ($builder.ContainsKey($n)) { return [string]$builder[$n] } }; return $null }
$server = Get-Part @('Data Source', 'Server', 'Address')
$database = Get-Part @('Initial Catalog', 'Database')
$user = Get-Part @('User ID', 'UID', 'User')
$env:SQLCMDPASSWORD = Get-Part @('Password', 'PWD')
$connection = $null; $builder = $null
try
{
    $query = 'SET NOCOUNT ON; SELECT f.StoredName FROM dbo.NewsletterFile AS f INNER JOIN dbo.Newsletter AS n ON n.Id = f.NewsletterId WHERE n.LegacyNewsletterId IS NOT NULL ORDER BY f.StoredName;'
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -Q $query
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
}
finally
{
    $env:SQLCMDPASSWORD = $null
}
$storedNames = @($output | Where-Object { $_ -and $_.Trim() } | ForEach-Object { $_.Trim() })
#endregion

$sameFolder = [IO.Path]::GetFullPath($SourceFolder).TrimEnd('\') -ieq [IO.Path]::GetFullPath($TargetFolder).TrimEnd('\')
if (-not $sameFolder -and -not (Test-Path $TargetFolder) -and -not $WhatIf) { New-Item -ItemType Directory -Path $TargetFolder | Out-Null }

$copied = New-Object System.Collections.Generic.List[string]
$present = New-Object System.Collections.Generic.List[string]
$missing = New-Object System.Collections.Generic.List[string]
foreach ($name in $storedNames)
{
    if ($name -ne [IO.Path]::GetFileName($name)) { throw "Unexpected stored name '$name' (a folder in the name): nothing is copied for it." }
    $target = Join-Path $TargetFolder $name
    $source = Join-Path $SourceFolder $name
    if (Test-Path -LiteralPath $target) { $present.Add($name); continue }
    if (-not $sameFolder -and (Test-Path -LiteralPath $source))
    {
        if (-not $WhatIf) { Copy-Item -LiteralPath $source -Destination $target }
        $copied.Add($name)
        continue
    }
    $missing.Add($name)
}

"Source folder:  $SourceFolder"
"Target folder:  $TargetFolder$(if ($sameFolder) { '  (the same folder: nothing to copy, presence checked only)' })"
"Migrated files: $($storedNames.Count)"
"Copied:         $($copied.Count)$(if ($WhatIf) { ' (WhatIf: nothing written)' })"
"Already there:  $($present.Count)"
"Missing:        $($missing.Count)"
foreach ($name in $missing) { "  missing: $name" }
if ($missing.Count -gt 0) { exit 1 }
