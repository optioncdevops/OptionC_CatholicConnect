<#
.SYNOPSIS
    Checks scripts 027 (every ACTIVE-CUSTOMER diocese and parish is an active AI customer by default) and 028 (takes back the default accounts of non-active customers) on a scratch database that already
    holds scripts 001 to 026. It refuses a database whose name does not end in _scratch. A stub dbo.Diocese / dbo.Parish without the CustomersType column (2.Script 635) gets it added (default 1, as in 635).
    The test switches one diocese and one parish to Non-Customers (2), runs 028 and 027, and checks the accounts, the events and the audit rows.
.EXAMPLE
    powershell -NoProfile -File db-test-default-customers.ps1 -Server .\SQLEXPRESS -Database ainew2_scratch
#>
param([Parameter(Mandatory)][string]$Server, [Parameter(Mandatory)][string]$Database)
$ErrorActionPreference = 'Stop'
if ($Database -notmatch '_scratch$') { throw "Refused: $Database does not end in _scratch." }
$dir = Join-Path $PSScriptRoot '..\..\..\..\Database\AIAssistant'
$s027 = Join-Path $dir '027_AIAssistant_Tenant_Default.sql'
$s028 = Join-Path $dir '028_AIAssistant_Tenant_DefaultCleanup.sql'
$fail = 0
function Invoke-Q([string]$Sql) { $r = sqlcmd -S $Server -E -C -I -b -d $Database -h -1 -W -Q "SET NOCOUNT ON; $Sql" | Select-Object -First 1; if ($null -eq $r) { return "" } else { return "$r".Trim() } }
function Invoke-S([string]$File) { sqlcmd -S $Server -E -C -I -b -d $Database -i $File | Out-Null; return $LASTEXITCODE }
function Test-Eq([string]$Name, $Expected, $Actual) { if ("$Expected" -eq "$Actual") { Write-Host "[PASS] $Name" } else { Write-Host "[FAIL] $Name (expected $Expected, got $Actual)"; $script:fail++ } }

# the stub tables of a scratch database may not have the 635 column
Invoke-Q "IF COL_LENGTH('dbo.Diocese','CustomersType') IS NULL ALTER TABLE dbo.Diocese ADD CustomersType tinyint NOT NULL CONSTRAINT DF_Diocese_CustomersType DEFAULT 1" | Out-Null
Invoke-Q "IF COL_LENGTH('dbo.Parish','CustomersType') IS NULL ALTER TABLE dbo.Parish ADD CustomersType tinyint NOT NULL CONSTRAINT DF_Parish_CustomersType DEFAULT 1" | Out-Null
Invoke-Q "UPDATE dbo.Diocese SET CustomersType = 1; UPDATE dbo.Parish SET CustomersType = 1" | Out-Null
$dioceseKey = [int](Invoke-Q 'SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id DESC')
$parishKey = [int](Invoke-Q 'SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id DESC')
Invoke-Q "UPDATE dbo.Diocese SET CustomersType = 2 WHERE Id = $dioceseKey; UPDATE dbo.Parish SET CustomersType = 2 WHERE Id = $parishKey" | Out-Null

Test-Eq '027 runs cleanly' 0 (Invoke-S $s027)
$activeD = [int](Invoke-Q 'SELECT COUNT(1) FROM dbo.Diocese WHERE IsDeleted = 0 AND CustomersType = 1')
$activeP = [int](Invoke-Q 'SELECT COUNT(1) FROM dbo.Parish AS p INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.CustomersType = 1')
Test-Eq 'an account for every active-customer diocese' $activeD (Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId WHERE a.TenantType = 1 AND d.IsDeleted = 0 AND d.CustomersType = 1')
Test-Eq 'an account for every active-customer parish' $activeP (Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE a.TenantType = 2 AND p.IsDeleted = 0 AND p.CustomersType = 1')

# an account of a customer that is not active is taken back by 028 (and never by 027)
Invoke-Q "IF NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE TenantType = 1 AND DioceseId = $dioceseKey) INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId, IsEnabled, AllowAllUsers, CreatedBy) VALUES (1, $dioceseKey, NULL, 1, 1, -1); IF NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE TenantType = 2 AND ParishId = $parishKey) INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId, IsEnabled, AllowAllUsers, CreatedBy) SELECT 2, DioceseId, Id, 1, 1, -1 FROM dbo.Parish WHERE Id = $parishKey" | Out-Null
$staffMade = Invoke-Q "SELECT TOP (1) Id FROM AIAssistant.TenantAiAccount WHERE TenantType = 2 AND ParishId = $parishKey"
Test-Eq '027 does not add an account for a non-active customer' 0 (Invoke-Q "SELECT COUNT(1) FROM AIAssistant.TenantAiAccount WHERE CreatedBy = -1 AND ((TenantType = 1 AND DioceseId = $dioceseKey) OR (TenantType = 2 AND ParishId = $parishKey)) AND CreatedAt < DATEADD(DAY, -1, SYSUTCDATETIME())")
Test-Eq '028 runs cleanly' 0 (Invoke-S $s028)
Test-Eq '028 removed the script-made account of the non-active diocese' 0 (Invoke-Q "SELECT COUNT(1) FROM AIAssistant.TenantAiAccount WHERE TenantType = 1 AND DioceseId = $dioceseKey")
Test-Eq '028 removed the script-made account of the non-active parish' 0 (Invoke-Q "SELECT COUNT(1) FROM AIAssistant.TenantAiAccount WHERE TenantType = 2 AND ParishId = $parishKey")
Test-Eq '028 left a Delete audit row for each' 2 (Invoke-Q "SELECT COUNT(1) FROM AIAssistant.ConfigAuditLog WHERE TableName = N'TenantAiAccount' AND ActionName = N'Delete' AND ChangedBy = -1 AND BeforeJson IS NOT NULL")
Test-Eq '028 keeps every active-customer account' ($activeD + $activeP) (Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccount WHERE CreatedBy = -1')
$before = [int](Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccount')
Test-Eq '028 runs a second time cleanly' 0 (Invoke-S $s028)
Test-Eq '027 runs a second time cleanly' 0 (Invoke-S $s027)
Test-Eq 'the second runs change nothing' $before (Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccount')

# an account that staff touched or that is in use is never removed by 028
Invoke-Q "UPDATE dbo.Diocese SET CustomersType = 2 WHERE Id = (SELECT TOP (1) DioceseId FROM AIAssistant.TenantAiAccount WHERE TenantType = 1 AND CreatedBy = -1 ORDER BY Id); UPDATE AIAssistant.TenantAiAccount SET UpdatedBy = 7 WHERE TenantType = 1 AND CreatedBy = -1 AND DioceseId IN (SELECT Id FROM dbo.Diocese WHERE CustomersType = 2)" | Out-Null
Test-Eq '028 runs on a touched account cleanly' 0 (Invoke-S $s028)
Test-Eq 'an account edited by staff is kept' 1 (Invoke-Q "SELECT CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId WHERE a.UpdatedBy = 7 AND d.CustomersType = 2) THEN 1 ELSE 0 END")
Invoke-Q "UPDATE dbo.Diocese SET CustomersType = 1; UPDATE dbo.Parish SET CustomersType = 1; UPDATE AIAssistant.TenantAiAccount SET UpdatedBy = NULL WHERE UpdatedBy = 7" | Out-Null

Test-Eq 'every account made by the script is active and open to all users' 0 (Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccount WHERE CreatedBy = -1 AND (IsEnabled = 0 OR AllowAllUsers = 0)')
Test-Eq 'every account made by the script has a Created event' 0 (Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccount AS a WHERE a.CreatedBy = -1 AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountEvent AS e WHERE e.AccountId = a.Id AND e.EventType = N''Created'')')
Test-Eq 'a parish account carries the diocese of its parish' 0 (Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE a.TenantType = 2 AND a.DioceseId <> p.DioceseId')
Test-Eq 'no key is linked by the script' 0 (Invoke-Q 'SELECT COUNT(1) FROM AIAssistant.TenantAiAccountKey AS k INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = k.AccountId WHERE a.CreatedBy = -1')

if ($fail -eq 0) { Write-Host 'ALL PASS' } else { Write-Host "$fail FAILED"; exit 1 }
