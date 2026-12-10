# AIAssistant token savings, stage 2: behaviour checks of script 030 (the AI FAQ menu row, ParishAcutis.ModuleFeature id 26 and its Read/Write right for role 1), against a SCRATCH database.
# Prepare once:  create the database, run ..\phase-1\db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/013, 027 and 030 with
#                sqlcmd -S .\SQLEXPRESS -E -C -I -b -f 65001 -d aiassistant_scratch -i <script>   (run every script twice; this harness proves the second run changed nothing).
# Run:           powershell -NoProfile -File db-test-faq-menu.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]
# SAFETY: the script only reads, except the guard check, which sets the route of row 26 to another value, runs script 030 (it must refuse) and puts the route back; it refuses any database whose name does not end in "_scratch".
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0

function Invoke-Sql([string]$Text) {
    $command = $connection.CreateCommand()
    $command.CommandText = $Text
    $command.CommandTimeout = 120
    return $command.ExecuteScalar()
}

function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red }
    else { Write-Host "ok    $Name" }
}

# ---- script 030: the AI FAQ menu row -----------------------------------------------------------------------------------------------------------------------
Test-Check '030: AI FAQ row under the AI Integration group (parent, kind, route, icon, sort order)' (Invoke-Sql "SELECT CONCAT(ParentId, '|', Kind, '|', RoutePath, '|', Icon, '|', SortOrder, '|', Title) FROM ParishAcutis.ModuleFeature WHERE Id = 26") '19|2|/ai-faq|BookMarked|7|AI FAQ'
Test-Check '030: exactly one row for the route (a second run adds none)' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleFeature WHERE RoutePath = N'/ai-faq'") 1
Test-Check '030: role 1 has Read/Write on 26' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE RoleId = 1 AND FeatureId = 26 AND AccessRight = 1") 1
Test-Check '030: exactly one right row for the feature (a second run adds none)' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE FeatureId = 26") 1
Test-Check '030: the rows of 013 and 027 are untouched (ids 20 to 25 still there)' (Invoke-Sql "SELECT COUNT(1) FROM ParishAcutis.ModuleFeature WHERE ParentId = 19 AND Id BETWEEN 20 AND 25") 6

# ---- the guard: a different menu already on id 26 stops the script and changes nothing ------------------------------------------------------------------------
[void](Invoke-Sql "UPDATE ParishAcutis.ModuleFeature SET RoutePath = N'/other-page' WHERE Id = 26")
$scriptPath = Join-Path $PSScriptRoot '..\..\..\..\Database\AIAssistant\030_ParishAcutis_ModuleFeature_AIFaq.sql'
$output = & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -i $scriptPath 2>&1 | Out-String
Test-Check '030 guard: a script run over another route on id 26 fails (exit code 1) with the message' ($LASTEXITCODE -ne 0 -and $output -like '*already holds another menu*') $true
Test-Check '030 guard: the other route is left as it was' (Invoke-Sql "SELECT RoutePath FROM ParishAcutis.ModuleFeature WHERE Id = 26") '/other-page'
[void](Invoke-Sql "UPDATE ParishAcutis.ModuleFeature SET RoutePath = N'/ai-faq' WHERE Id = 26")
Test-Check 'restored: the AI FAQ route is back' (Invoke-Sql "SELECT RoutePath FROM ParishAcutis.ModuleFeature WHERE Id = 26") '/ai-faq'

$connection.Close()
Write-Host ""
Write-Host "$($script:checks - $script:failures) of $($script:checks) checks passed, $($script:failures) failed."
if ($script:failures -gt 0) { exit 1 }
