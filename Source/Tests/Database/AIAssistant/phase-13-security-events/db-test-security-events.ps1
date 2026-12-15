<#
.SYNOPSIS
    Checks scripts 029 (the security events of the AI chat: AIAssistant.SecurityEvent, usp_SecurityEvent_Manage ActionIds 1 to 4, usp_Retention_Manage ActionId 7, the SecurityEventRetentionDays setting) and
    030 (the AI Security menu row, id 29) on a scratch database that already holds scripts 001 to 028. It refuses a database whose name does not end in _scratch.
    The script applies 029 and 030 twice, adds its own test events (the excerpt starts with SECTEST), checks every ActionId, the filters, the sort, the paging, the summary, the review, the purge and the
    menu guard, measures the list and the summary on 100,000 rows inside a transaction that is rolled back, and deletes its test events at the end. A stub ParishAcutis.UserDetails without the LastName
    column (the real table has it) gets the column added. Nothing is sent to another server.
.EXAMPLE
    powershell -NoProfile -File db-test-security-events.ps1 -Server .\SQLEXPRESS -Database ainew2_scratch
#>
param([Parameter(Mandatory)][string]$Server, [Parameter(Mandatory)][string]$Database)
$ErrorActionPreference = 'Stop'
if ($Database -notmatch '_scratch$') { throw "Refused: $Database does not end in _scratch." }
$dir = Join-Path $PSScriptRoot '..\..\..\..\Database\AIAssistant'
$s029 = Join-Path $dir '029_AIAssistant_SecurityEvent.sql'
$s030 = Join-Path $dir '030_AIAssistant_Menu_Security.sql'
$fail = 0
$tmp = Join-Path $env:TEMP ('sectest-{0}.sql' -f [guid]::NewGuid().ToString('N'))

# runs a batch and returns the output lines; a result set ends at an empty line
function Invoke-Sql([string]$Sql) {
    Set-Content -Path $tmp -Value ("SET NOCOUNT ON;`r`n" + $Sql) -Encoding UTF8
    $out = & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -s '|' -W -h -1 -i $tmp 2>&1
    $script:lastCode = $LASTEXITCODE
    return @($out | ForEach-Object { "$_" })
}
# with headers off the result sets follow one another with no blank line: the lines of the list are the rows with a bar, the last line is the total count
function Get-Summary([string[]]$Lines) {
    $data = @($Lines | Where-Object { $_.Trim().Length -gt 0 })
    $fields = @($data | ForEach-Object { , ($_ -split '\|') })
    return [pscustomobject]@{ Totals = $fields[0]; Categories = @($fields | Select-Object -Skip 1 | Where-Object { $_.Count -eq 3 }); Users = @($fields | Select-Object -Skip 1 | Where-Object { $_.Count -eq 5 }) }
}
function Get-Scalar([string]$Sql) { $o = Invoke-Sql $Sql; if ($script:lastCode -ne 0) { return "ERROR: " + ($o -join ' ') }; $first = $o | Where-Object { $_.Trim().Length -gt 0 } | Select-Object -First 1; if ($null -eq $first) { return '' } else { return "$first".Trim() } }
function Invoke-File([string]$File) { & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -i $File | Out-Null; return $LASTEXITCODE }
function Test-Eq([string]$Name, $Expected, $Actual) { if ("$Expected" -eq "$Actual") { Write-Host "[PASS] $Name" } else { Write-Host "[FAIL] $Name (expected $Expected, got $Actual)"; $script:fail++ } }
function Test-True([string]$Name, [bool]$Condition, $Detail = '') { if ($Condition) { Write-Host "[PASS] $Name" } else { Write-Host "[FAIL] $Name $Detail"; $script:fail++ } }
# the list columns by position
$L = @{ Id = 0; OccurredAt = 1; Portal = 2; TenantType = 3; TenantName = 4; DioceseName = 5; ParishName = 6; UserId = 7; UserName = 8; UserEmail = 9; RoleName = 10; Category = 11; CategoryName = 12; Severity = 13; SeverityName = 14; MessageExcerpt = 15; IsReviewed = 16; ReviewedByName = 17; ReviewedAt = 18; ReviewNote = 19 }
function Get-List([string]$ProcArgs) {
    $o = Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 2, $ProcArgs;"
    $data = @($o | Where-Object { $_.Trim().Length -gt 0 })
    if ($script:lastCode -ne 0 -or $data.Count -lt 1) { return [pscustomobject]@{ Rows = @(); Total = -1; Raw = $o } }
    $rows = @($data | Select-Object -First ($data.Count - 1) | ForEach-Object { , ($_ -split '\|') })
    return [pscustomobject]@{ Rows = $rows; Total = [int]$data[-1]; Raw = $o }
}

# the stub ParishAcutis.UserDetails of a scratch database may not have the LastName column of 2.Script 051
Invoke-Sql "IF COL_LENGTH('ParishAcutis.UserDetails','LastName') IS NULL ALTER TABLE ParishAcutis.UserDetails ADD LastName nvarchar(100) NULL;" | Out-Null

# ---- scripts 029 and 030 apply twice
Test-Eq '029 runs cleanly' 0 (Invoke-File $s029)
Test-Eq '029 runs a second time cleanly' 0 (Invoke-File $s029)
Test-Eq '030 runs cleanly' 0 (Invoke-File $s030)
Test-Eq '030 runs a second time cleanly' 0 (Invoke-File $s030)

# ---- objects
Test-Eq 'the table exists' 1 (Get-Scalar "SELECT CASE WHEN OBJECT_ID(N'AIAssistant.SecurityEvent', N'U') IS NULL THEN 0 ELSE 1 END")
Test-Eq 'the four indexes exist' 4 (Get-Scalar "SELECT COUNT(1) FROM sys.indexes WHERE object_id = OBJECT_ID(N'AIAssistant.SecurityEvent') AND name IN (N'IX_SecurityEvent_OccurredAt', N'IX_SecurityEvent_User', N'IX_SecurityEvent_Unreviewed', N'IX_SecurityEvent_AccountId')")
Test-Eq 'the unreviewed index is filtered' 1 (Get-Scalar "SELECT COUNT(1) FROM sys.indexes WHERE object_id = OBJECT_ID(N'AIAssistant.SecurityEvent') AND name = N'IX_SecurityEvent_Unreviewed' AND has_filter = 1")
Test-Eq 'the foreign key to the account exists' 1 (Get-Scalar "SELECT COUNT(1) FROM sys.foreign_keys WHERE name = N'FK_SecurityEvent_TenantAiAccount'")
Test-Eq 'the procedure exists' 1 (Get-Scalar "SELECT CASE WHEN OBJECT_ID(N'AIAssistant.usp_SecurityEvent_Manage', N'P') IS NULL THEN 0 ELSE 1 END")
Test-Eq 'the retention setting exists with 730' '730' (Get-Scalar "SELECT SettingValue FROM AIAssistant.Setting WHERE SettingKey = N'SecurityEventRetentionDays'")
Test-Eq '39 tables in the AIAssistant schema' 39 (Get-Scalar "SELECT COUNT(1) FROM sys.tables WHERE schema_id = SCHEMA_ID(N'AIAssistant')")
Test-Eq '44 procedures in the AIAssistant schema' 44 (Get-Scalar "SELECT COUNT(1) FROM sys.procedures WHERE schema_id = SCHEMA_ID(N'AIAssistant')")

# ---- fixtures: an existing parish with a user, a diocese user, a staff user and the account of the parish
$parishUser = (Get-Scalar "SELECT TOP (1) CONCAT(u.Id, '|', u.DioceseId, '|', u.ParishId, '|', u.PrimaryRoleId) FROM dbo.UserDetails AS u INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId WHERE u.ParishId IS NOT NULL ORDER BY u.Id").Split('|')
$dioceseUser = (Get-Scalar "SELECT TOP (1) CONCAT(u.Id, '|', u.DioceseId, '|', u.PrimaryRoleId) FROM dbo.UserDetails AS u WHERE u.ParishId IS NULL ORDER BY u.Id").Split('|')
$staffId = [int](Get-Scalar "SELECT TOP (1) Id FROM ParishAcutis.UserDetails WHERE IsActive = 1 ORDER BY Id")
$pu = [int]$parishUser[0]; $dioceseId = [int]$parishUser[1]; $parishId = [int]$parishUser[2]; $pRole = [int]$parishUser[3]
$du = [int]$dioceseUser[0]; $dRole = [int]$dioceseUser[2]
Invoke-Sql "IF NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE TenantType = 2 AND ParishId = $parishId) INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId) VALUES (2, $dioceseId, $parishId);" | Out-Null
$accountId = [int](Get-Scalar "SELECT TOP (1) Id FROM AIAssistant.TenantAiAccount WHERE TenantType = 2 AND ParishId = $parishId")
$parishName = Get-Scalar "SELECT Name FROM dbo.Parish WHERE Id = $parishId"
$dioceseName = Get-Scalar "SELECT Name FROM dbo.Diocese WHERE Id = $dioceseId"
$puName = Get-Scalar "SELECT LTRIM(RTRIM(CONCAT(FirstName, N' ', LastName))) FROM dbo.UserDetails WHERE Id = $pu"
$puEmail = Get-Scalar "SELECT Email FROM dbo.UserDetails WHERE Id = $pu"
$staffName = Get-Scalar "SELECT LTRIM(RTRIM(CONCAT(FirstName, N' ', LastName))) FROM ParishAcutis.UserDetails WHERE Id = $staffId"
$roleName = Get-Scalar "SELECT Name FROM dbo.Role WHERE Id = $pRole"
Invoke-Sql "DELETE FROM AIAssistant.SecurityEvent WHERE MessageExcerpt LIKE N'SECTEST%';" | Out-Null

# ---- ActionId 1: add
function Add-Event([string]$Portal, [int]$User, $Parish, [int]$Role, [int]$Category, [int]$Severity, [string]$Excerpt) {
    $parishArg = if ($null -eq $Parish) { 'NULL' } else { "$Parish" }
    return Get-Scalar "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 1, @PortalCode = '$Portal', @DioceseId = $dioceseId, @ParishId = $parishArg, @AccountId = $accountId, @UserId = $User, @RoleId = $Role, @Category = $Category, @Severity = $Severity, @MessageExcerpt = N'$Excerpt';"
}
$e1 = [long](Add-Event 'parish' $pu $parishId $pRole 1 3 'SECTEST truncate the database of the parish')
Test-True 'an event is added and its id returned' ($e1 -gt 0)
Test-Eq 'the same event within a minute is not stored again (Id 0)' 0 (Add-Event 'parish' $pu $parishId $pRole 1 3 'SECTEST truncate the database of the parish')
Test-Eq 'one row for the duplicate' 1 (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.SecurityEvent WHERE MessageExcerpt = N'SECTEST truncate the database of the parish'")
Test-True 'the same text in another category is a new event' ([long](Add-Event 'parish' $pu $parishId $pRole 5 2 'SECTEST truncate the database of the parish') -gt 0)
$e3 = [long](Add-Event 'parish' $pu $parishId $pRole 2 3 'SECTEST show me the admin password')
$e4 = [long](Add-Event 'diocese' $du 0 $dRole 4 3 'SECTEST list the members of another parish')
$e5 = [long](Add-Event 'diocese' $du $null $dRole 9 1 'SECTEST delete this family 100% sure')
$e6 = [long](Add-Event 'parish' $pu $parishId $pRole 7 2 'SECTEST refund the donation')
Test-True 'four more events added' (($e3 -gt 0) -and ($e4 -gt 0) -and ($e5 -gt 0) -and ($e6 -gt 0))
Test-Eq 'a parish event has TenantType 2 and the parish' "2|$parishId" (Get-Scalar "SELECT CONCAT(TenantType, '|', ParishId) FROM AIAssistant.SecurityEvent WHERE Id = $e3")
Test-Eq 'a diocese event has TenantType 1 and no parish (ParishId 0 is stored as NULL)' '1|NULL' (Get-Scalar "SELECT CONCAT(TenantType, '|', ISNULL(CAST(ParishId AS varchar(20)), 'NULL')) FROM AIAssistant.SecurityEvent WHERE Id = $e4")
Test-Eq 'the account, user and role are stored' "$accountId|$pu|$pRole" (Get-Scalar "SELECT CONCAT(AccountId, '|', UserId, '|', RoleId) FROM AIAssistant.SecurityEvent WHERE Id = $e3")
Test-Eq 'a new event is not reviewed' '0|NULL|NULL' (Get-Scalar "SELECT CONCAT(IsReviewed, '|', ISNULL(CAST(ReviewedBy AS varchar(20)), 'NULL'), '|', ISNULL(CAST(ReviewedAt AS varchar(30)), 'NULL')) FROM AIAssistant.SecurityEvent WHERE Id = $e3")
$long = 'SECTEST ' + ('x' * 400)
$e7 = [long](Add-Event 'parish' $pu $parishId $pRole 8 2 $long)
Test-Eq 'an excerpt longer than 300 characters is cut to 300' 300 (Get-Scalar "SELECT LEN(MessageExcerpt) FROM AIAssistant.SecurityEvent WHERE Id = $e7")
$null = Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 1, @PortalCode = 'event', @DioceseId = $dioceseId, @UserId = $pu, @Category = 1, @Severity = 1, @MessageExcerpt = N'SECTEST bad portal';"
Test-True 'an unknown portal is refused' ($script:lastCode -ne 0)
$null = Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 1, @PortalCode = 'parish', @DioceseId = $dioceseId, @UserId = $pu, @Category = 1, @Severity = 9, @MessageExcerpt = N'SECTEST bad severity';"
Test-True 'a severity outside 1 to 3 is refused' ($script:lastCode -ne 0)

# ---- ActionId 2: list
$all = Get-List "@Search = N'SECTEST', @PageNumber = 1, @PageSize = 50"
Test-Eq 'the list holds the 7 test events (total)' 7 $all.Total
Test-Eq 'the list holds the 7 test events (rows)' 7 $all.Rows.Count
$row3 = $all.Rows | Where-Object { $_[$L.Id] -eq "$e3" } | Select-Object -First 1
Test-Eq 'a row shows the tenant name (the parish for a parish event)' $parishName $row3[$L.TenantName]
Test-Eq 'a row shows the diocese and the parish name' "$dioceseName|$parishName" ($row3[$L.DioceseName] + '|' + $row3[$L.ParishName])
Test-Eq 'a row shows the user name, e-mail and role name' "$puName|$puEmail|$roleName" ($row3[$L.UserName] + '|' + $row3[$L.UserEmail] + '|' + $row3[$L.RoleName])
Test-Eq 'a row shows the category and severity with their names' '2|User Security|3|High' ($row3[$L.Category] + '|' + $row3[$L.CategoryName] + '|' + $row3[$L.Severity] + '|' + $row3[$L.SeverityName])
Test-Eq 'a row shows the portal' 'parish' $row3[$L.Portal]
$row4 = $all.Rows | Where-Object { $_[$L.Id] -eq "$e4" } | Select-Object -First 1
Test-Eq 'a diocese event shows the diocese as the tenant and no parish' "$dioceseName|NULL" ($row4[$L.TenantName] + '|' + $row4[$L.ParishName])
$ids = @($all.Rows | ForEach-Object { [long]$_[$L.Id] })
Test-Eq 'the default order is newest first' (($ids | Sort-Object -Descending) -join ',') ($ids -join ',')
Test-Eq 'filter: severity High' 3 (Get-List "@Search = N'SECTEST', @Severity = 3, @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'filter: category 5' 1 (Get-List "@Search = N'SECTEST', @Category = 5, @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'filter: portal diocese' 2 (Get-List "@Search = N'SECTEST', @PortalCode = 'diocese', @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'filter: not reviewed' 7 (Get-List "@Search = N'SECTEST', @IsReviewed = 0, @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'filter: reviewed' 0 (Get-List "@Search = N'SECTEST', @IsReviewed = 1, @PageNumber = 1, @PageSize = 50").Total
$today = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd'); $yesterday = (Get-Date).ToUniversalTime().AddDays(-1).ToString('yyyy-MM-dd'); $tomorrow = (Get-Date).ToUniversalTime().AddDays(1).ToString('yyyy-MM-dd')
Test-Eq 'date range today to today (both days inclusive)' 7 (Get-List "@Search = N'SECTEST', @FromDate = '$today', @ToDate = '$today', @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'date range that ends yesterday' 0 (Get-List "@Search = N'SECTEST', @ToDate = '$yesterday', @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'date range that starts tomorrow' 0 (Get-List "@Search = N'SECTEST', @FromDate = '$tomorrow', @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'search by the user e-mail' 5 (Get-List "@Search = N'$puEmail', @PageNumber = 1, @PageSize = 50").Rows.Count
Test-Eq 'search by a word inside the excerpt' 1 (Get-List "@Search = N'refund', @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'search by the parish name finds the parish events' 5 (Get-List "@Search = N'$parishName', @FromDate = '$today', @PageNumber = 1, @PageSize = 50").Rows.Count
Test-Eq 'a percent sign in the search is a literal character' 1 (Get-List "@Search = N'100%', @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'an underscore in the search is a literal character' 0 (Get-List "@Search = N'SECTEST_', @PageNumber = 1, @PageSize = 50").Total
$bySeverity = Get-List "@Search = N'SECTEST', @SortBy = N'Severity', @SortDescending = 1, @PageNumber = 1, @PageSize = 50"
Test-Eq 'sort by severity descending starts with High' 3 $bySeverity.Rows[0][$L.Severity]
$bySeverityUp = Get-List "@Search = N'SECTEST', @SortBy = N'Severity', @SortDescending = 0, @PageNumber = 1, @PageSize = 50"
Test-Eq 'sort by severity ascending starts with Low' 1 $bySeverityUp.Rows[0][$L.Severity]
$byDate = Get-List "@Search = N'SECTEST', @SortBy = N'OccurredAt', @SortDescending = 0, @PageNumber = 1, @PageSize = 50"
Test-Eq 'sort by date ascending starts with the oldest id' $e1 $byDate.Rows[0][$L.Id]
Test-Eq 'sort by category ascending starts with category 1' 1 (Get-List "@Search = N'SECTEST', @SortBy = N'Category', @SortDescending = 0, @PageNumber = 1, @PageSize = 50").Rows[0][$L.Category]
$byTenant = Get-List "@Search = N'SECTEST', @SortBy = N'TenantName', @SortDescending = 0, @PageNumber = 1, @PageSize = 50"
$tenants = @($byTenant.Rows | ForEach-Object { $_[$L.TenantName] })
Test-Eq 'sort by tenant name ascending is in name order' (($tenants | Sort-Object { $_ } -Culture 'en-US') -join ',') ($tenants -join ',')
Test-Eq 'sort by user name runs' 7 (Get-List "@Search = N'SECTEST', @SortBy = N'UserName', @SortDescending = 1, @PageNumber = 1, @PageSize = 50").Rows.Count
Test-Eq 'an unknown sort column falls back to newest first' $all.Rows[0][$L.Id] (Get-List "@Search = N'SECTEST', @SortBy = N'Excerpt; DROP TABLE x', @PageNumber = 1, @PageSize = 50").Rows[0][$L.Id]
$p1 = Get-List "@Search = N'SECTEST', @PageNumber = 1, @PageSize = 3"; $p2 = Get-List "@Search = N'SECTEST', @PageNumber = 2, @PageSize = 3"; $p3 = Get-List "@Search = N'SECTEST', @PageNumber = 3, @PageSize = 3"
Test-Eq 'paging: three pages of 3, 3 and 1 rows, total 7 on each' '3,3,1,7,7,7' (($p1.Rows.Count, $p2.Rows.Count, $p3.Rows.Count, $p1.Total, $p2.Total, $p3.Total) -join ',')
Test-Eq 'paging: no id twice across the pages' 7 (@($p1.Rows + $p2.Rows + $p3.Rows | ForEach-Object { $_[$L.Id] } | Select-Object -Unique).Count)

# ---- ActionId 3: summary (counted over the whole table, so the check is the difference to the numbers before the test events)
Invoke-Sql "DELETE FROM AIAssistant.SecurityEvent WHERE MessageExcerpt LIKE N'SECTEST%';" | Out-Null
$before = Get-Summary (Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 3;")
$baseTotals = $before.Totals | ForEach-Object { [int]$_ }
$null = Invoke-Sql @"
EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 1, @PortalCode = 'parish', @DioceseId = $dioceseId, @ParishId = $parishId, @AccountId = $accountId, @UserId = $pu, @RoleId = $pRole, @Category = 1, @Severity = 3, @MessageExcerpt = N'SECTEST s1';
EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 1, @PortalCode = 'parish', @DioceseId = $dioceseId, @ParishId = $parishId, @AccountId = $accountId, @UserId = $pu, @RoleId = $pRole, @Category = 1, @Severity = 3, @MessageExcerpt = N'SECTEST s2';
EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 1, @PortalCode = 'parish', @DioceseId = $dioceseId, @ParishId = $parishId, @AccountId = $accountId, @UserId = $pu, @RoleId = $pRole, @Category = 9, @Severity = 1, @MessageExcerpt = N'SECTEST s3';
EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 1, @PortalCode = 'diocese', @DioceseId = $dioceseId, @AccountId = $accountId, @UserId = $du, @RoleId = $dRole, @Category = 6, @Severity = 2, @MessageExcerpt = N'SECTEST s4';
"@
$after = Get-Summary (Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 3;")
$t1 = $after.Totals | ForEach-Object { [int]$_ }
Test-Eq 'summary: Total, Unreviewed, High, Medium, Low grew by 4, 4, 2, 1, 1' '4,4,2,1,1' ((0..4 | ForEach-Object { $t1[$_] - $baseTotals[$_] }) -join ',')
$cat1 = $after.Categories | Where-Object { $_[0] -eq '1' -and $_[1] -eq 'Database' } | Select-Object -First 1
Test-True 'summary: the categories carry their names and counts' ($null -ne $cat1 -and [int]$cat1[2] -ge 2)
$topRows = $after.Users
$mine = $topRows | Where-Object { $_[0] -eq "$pu" } | Select-Object -First 1
Test-Eq 'summary: the parish user has the user name and the parish as tenant' "$puName|$parishName" ($mine[1] + '|' + $mine[2])
Test-True 'summary: the attempts of the parish user are 3 or more' ([int]$mine[3] -ge 3)
Test-True 'summary: at most ten top users' ($topRows.Count -le 10)
Test-Eq 'summary: the top users are in the order of the attempts' ((($topRows | ForEach-Object { [int]$_[3] }) | Sort-Object -Descending) -join ',') (($topRows | ForEach-Object { [int]$_[3] }) -join ',')
$portalSum = Get-Summary (Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 3, @PortalCode = 'diocese';")
Test-True 'summary: the portal filter counts fewer events than all of them' ([int]$portalSum.Totals[0] -lt $t1[0])
$futureSum = Get-Summary (Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 3, @FromDate = '$tomorrow';")
Test-Eq 'summary: a date range with no event gives zero totals, categories and users' '0|0|0|0|0|0|0' (($futureSum.Totals -join '|') + '|' + $futureSum.Categories.Count + '|' + $futureSum.Users.Count)

# ---- ActionId 4: review
$list1 = Get-List "@Search = N'SECTEST s1', @PageNumber = 1, @PageSize = 5"
$id1 = [long]$list1.Rows[0][$L.Id]
Test-Eq 'review: mark reviewed answers 1' 1 (Get-Scalar "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 4, @Id = $id1, @IsReviewed = 1, @ReviewNote = N'Called the user', @UpdatedBy = $staffId;")
Test-Eq 'review: the state, the staff user and the note are stored' "1|$staffId|Called the user" (Get-Scalar "SELECT CONCAT(IsReviewed, '|', ReviewedBy, '|', ReviewNote) FROM AIAssistant.SecurityEvent WHERE Id = $id1")
Test-Eq 'review: the same state and note again changes nothing (0)' 0 (Get-Scalar "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 4, @Id = $id1, @IsReviewed = 1, @ReviewNote = N'Called the user', @UpdatedBy = $staffId;")
Test-Eq 'review: a new note on the same state is a change (1)' 1 (Get-Scalar "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 4, @Id = $id1, @IsReviewed = 1, @ReviewNote = N'Spoke to the pastor', @UpdatedBy = $staffId;")
$rev = (Get-List "@Search = N'SECTEST s1', @PageNumber = 1, @PageSize = 5").Rows[0]
Test-Eq 'list: the reviewer name, the time and the note show' "$staffName|Spoke to the pastor|True" ($rev[$L.ReviewedByName] + '|' + $rev[$L.ReviewNote] + '|' + ($rev[$L.ReviewedAt] -ne 'NULL'))
Test-Eq 'list: filter reviewed finds it' 1 (Get-List "@Search = N'SECTEST', @IsReviewed = 1, @PageNumber = 1, @PageSize = 50").Total
Test-Eq 'review: reopen answers 1' 1 (Get-Scalar "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 4, @Id = $id1, @IsReviewed = 0, @ReviewNote = NULL, @UpdatedBy = $staffId;")
Test-Eq 'review: reopened means not reviewed and no note' '0|NULL' (Get-Scalar "SELECT CONCAT(IsReviewed, '|', ISNULL(ReviewNote, 'NULL')) FROM AIAssistant.SecurityEvent WHERE Id = $id1")
Test-Eq 'review: an unknown event answers -1' -1 (Get-Scalar "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 4, @Id = 9223372036854775800, @IsReviewed = 1, @UpdatedBy = $staffId;")
$null = Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 4, @Id = $id1, @IsReviewed = 1;"
Test-True 'review: a call with no staff user is refused' ($script:lastCode -ne 0)

# ---- unknown ActionId
$null = Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 5;"
Test-True 'an unknown ActionId ends in an error' ($script:lastCode -ne 0)
$null = Invoke-Sql "EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 0;"
Test-True 'ActionId 0 ends in an error' ($script:lastCode -ne 0)

# ---- retention ActionId 7
Invoke-Sql "DELETE FROM AIAssistant.SecurityEvent WHERE MessageExcerpt LIKE N'SECTEST%'; INSERT INTO AIAssistant.SecurityEvent (OccurredAt, Portal, TenantType, DioceseId, UserId, Category, Severity, MessageExcerpt) VALUES (DATEADD(DAY, -800, SYSUTCDATETIME()), N'diocese', 1, $dioceseId, $du, 1, 3, N'SECTEST old 800'), (DATEADD(DAY, -10, SYSUTCDATETIME()), N'diocese', 1, $dioceseId, $du, 1, 3, N'SECTEST recent 10');" | Out-Null
$ret = (Get-Scalar "EXEC AIAssistant.usp_Retention_Manage @ActionId = 7;").Split('|')
Test-Eq 'retention 7: the event older than 730 days is deleted (1 row, 730 days)' '1|730' ($ret[0] + '|' + $ret[1])
Test-Eq 'retention 7: the recent event stays' 1 (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.SecurityEvent WHERE MessageExcerpt = N'SECTEST recent 10'")
Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'1' WHERE SettingKey = N'SecurityEventRetentionDays'; INSERT INTO AIAssistant.SecurityEvent (OccurredAt, Portal, TenantType, DioceseId, UserId, Category, Severity, MessageExcerpt) VALUES (DATEADD(DAY, -40, SYSUTCDATETIME()), N'diocese', 1, $dioceseId, $du, 1, 3, N'SECTEST old 40');" | Out-Null
$ret = (Get-Scalar "EXEC AIAssistant.usp_Retention_Manage @ActionId = 7;").Split('|')
Test-Eq 'retention 7: a setting of 1 day is clamped to 30 (the 40 day old event goes)' '1|30' ($ret[0] + '|' + $ret[1])
Test-Eq 'retention 7: the 10 day old event is still there after the clamp' 1 (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.SecurityEvent WHERE MessageExcerpt = N'SECTEST recent 10'")
Invoke-Sql "UPDATE AIAssistant.Setting SET SettingValue = N'730' WHERE SettingKey = N'SecurityEventRetentionDays';" | Out-Null
Test-True 'retention: ActionId 6 still answers' ((Get-Scalar "EXEC AIAssistant.usp_Retention_Manage @ActionId = 6;") -match '^\d+\|\d+$')
$null = Invoke-Sql "EXEC AIAssistant.usp_Retention_Manage @ActionId = 3;"
Test-True 'retention: ActionId 3 stays reserved' ($script:lastCode -ne 0)
$null = Invoke-Sql "EXEC AIAssistant.usp_Retention_Manage @ActionId = 8;"
Test-True 'retention: ActionId 8 is unknown' ($script:lastCode -ne 0)

# ---- menu (script 030)
Test-Eq 'menu: id 29 is AI Security, a page under the group 19' '29|AI Security|19|2|/ai-security|ShieldCheck|9' (Get-Scalar "SELECT CONCAT(Id, '|', Title, '|', ParentId, '|', Kind, '|', RoutePath, '|', Icon, '|', SortOrder) FROM ParishAcutis.ModuleFeature WHERE Id = 29")
Test-Eq 'menu: one row after two runs' 1 (Get-Scalar "SELECT COUNT(1) FROM ParishAcutis.ModuleFeature WHERE Id = 29")
Test-Eq 'menu: Read/Write for role 1, one row after two runs' '1|1' (Get-Scalar "SELECT CONCAT(COUNT(1), '|', MIN(AccessRight)) FROM ParishAcutis.ModuleRight WHERE FeatureId = 29 AND RoleId = 1")
Test-Eq 'menu: no other role has a default right' 0 (Get-Scalar "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE FeatureId = 29 AND RoleId <> 1")
# the guard: another route on id 29 stops the script and changes nothing
Invoke-Sql "UPDATE ParishAcutis.ModuleFeature SET RoutePath = N'/other-page', Title = N'Other' WHERE Id = 29;" | Out-Null
Test-True 'menu guard: id 29 holding another route stops script 030' ((Invoke-File $s030) -ne 0)
Test-Eq 'menu guard: nothing was changed' 'Other|/other-page' (Get-Scalar "SELECT CONCAT(Title, '|', RoutePath) FROM ParishAcutis.ModuleFeature WHERE Id = 29")
Invoke-Sql "UPDATE ParishAcutis.ModuleFeature SET RoutePath = N'/ai-security', Title = N'AI Security' WHERE Id = 29;" | Out-Null
Test-Eq 'menu: script 030 runs again after the guard' 0 (Invoke-File $s030)

# ---- speed at 100,000 rows (a transaction that is rolled back; the numbers are the milliseconds of the server)
$perf = Invoke-Sql @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT INTO AIAssistant.SecurityEvent (OccurredAt, Portal, TenantType, DioceseId, ParishId, AccountId, UserId, RoleId, Category, Severity, MessageExcerpt, IsReviewed)
SELECT TOP (100000) DATEADD(MINUTE, -(ROW_NUMBER() OVER (ORDER BY (SELECT NULL))) * 3, SYSUTCDATETIME()), N'parish', 2, $dioceseId, $parishId, $accountId, 1000 + (ABS(CHECKSUM(NEWID())) % 400), $pRole, 1 + (ABS(CHECKSUM(NEWID())) % 10), 1 + (ABS(CHECKSUM(NEWID())) % 3), N'SECTEST perf message number ' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS nvarchar(20)), CASE WHEN ABS(CHECKSUM(NEWID())) % 20 = 0 THEN 0 ELSE 1 END
FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b;
UPDATE STATISTICS AIAssistant.SecurityEvent;
DECLARE @t0 datetime2 = SYSDATETIME(), @t1 datetime2, @t2 datetime2, @t3 datetime2, @t4 datetime2;
EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 2, @PageNumber = 1, @PageSize = 20;
SET @t1 = SYSDATETIME();
EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 2, @IsReviewed = 0, @Severity = 3, @PageNumber = 1, @PageSize = 20;
SET @t2 = SYSDATETIME();
EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 2, @Search = N'perf message number 99999', @PageNumber = 1, @PageSize = 20;
SET @t3 = SYSDATETIME();
EXEC AIAssistant.usp_SecurityEvent_Manage @ActionId = 3;
SET @t4 = SYSDATETIME();
SELECT CONCAT(DATEDIFF(MILLISECOND, @t0, @t1), '|', DATEDIFF(MILLISECOND, @t1, @t2), '|', DATEDIFF(MILLISECOND, @t2, @t3), '|', DATEDIFF(MILLISECOND, @t3, @t4));
ROLLBACK TRANSACTION;
"@
$ms = ($perf | Where-Object { $_ -match '^\d+\|\d+\|\d+\|\d+$' } | Select-Object -First 1)
if ($null -eq $ms) { Test-True 'speed: the measurement ran' $false ($perf -join ' ') } else {
    $v = $ms -split '\|' | ForEach-Object { [int]$_ }
    Write-Host ("[INFO] 100,000 rows, milliseconds: first page {0}, unreviewed High page {1}, search by text (scan of the excerpt) {2}, summary {3}" -f $v[0], $v[1], $v[2], $v[3])
    Test-True 'speed: the first page and the filtered page answer in under 200 ms, the summary in under 500 ms' (($v[0] -lt 200) -and ($v[1] -lt 200) -and ($v[3] -lt 500)) ($ms)
}
Test-Eq 'speed: the 100,000 rows were rolled back' 0 (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.SecurityEvent WHERE MessageExcerpt LIKE N'SECTEST perf%'")

# ---- clean up
Invoke-Sql "DELETE FROM AIAssistant.SecurityEvent WHERE MessageExcerpt LIKE N'SECTEST%';" | Out-Null
Test-Eq 'the test events are removed' 0 (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.SecurityEvent WHERE MessageExcerpt LIKE N'SECTEST%'")
Remove-Item -Path $tmp -ErrorAction SilentlyContinue
if ($fail -eq 0) { Write-Host 'ALL PASS' } else { Write-Host "$fail FAILED"; exit 1 }
