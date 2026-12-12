# AIAssistant token savings, stage 4: behaviour checks of script 035 (usp_Chat_Manage ActionId 6, the model calls of today for the per-day limits, and its two indexes) and script 036 (usp_Usage_Manage
# ActionId 5 and 6 with the savings columns: FaqAnswerCount, SavedTokens, CacheReadTokens, CacheWriteTokens, CacheHitRatio; UnpricedRequests counts model calls only; the widened date index), against a SCRATCH
# database: mixed Source rows (model calls of every outcome and FAQ answers), the appended column order, the ratio and its NULL, the totals row, the day boundary of the count, the old actions still working, and a plan
# and timing check at 120,000 usage rows. EVERYTHING runs inside one transaction that is rolled back at the end, so no row of this harness is left behind.
# Prepare once:  create the database, run ..\phase-1\db-stub-prerequisites.sql, then apply Source/Database/AIAssistant/001 to 028, 029, 031 to 036 (aiassistant_scratch) or 001 to 015, 016, 019 to 025, 029, 035, 036
#                (aiadmin_scratch) with   sqlcmd -S .\SQLEXPRESS -E -C -I -b -f 65001 -d <database> -i <script>   (run every script twice; scripts 035 and 036 only need 006, 012, 016 and 029 of the earlier ones; since script 045 ActionId 8 of usp_Chat_Manage is the model list, so the unknown-action check uses 9).
# Run:           powershell -NoProfile -File db-test-usage-savings.ps1 [-Server .\SQLEXPRESS] [-Database aiassistant_scratch]   (twice in a row is fine: it leaves nothing behind)
# SAFETY: it refuses any database whose name does not end in "_scratch". All data it invents is fake (user ids 880001 and above, usage rows dated in the years 1999 to 2001 or in the current UTC day, rolled back).
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aiassistant_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:tx = $connection.BeginTransaction()
# A second connection with no transaction: a procedure that ends in THROW has SET XACT_ABORT ON, which would roll back the transaction of this harness, so the "must throw" checks run here (they write nothing).
$plain = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$plain.Open()
$script:failures = 0
$script:checks = 0

function New-Command([string]$Text) {
    $command = $connection.CreateCommand()
    $command.Transaction = $script:tx
    $command.CommandText = $Text
    $command.CommandTimeout = 600
    return $command
}

function Invoke-Sql([string]$Text) {
    $command = New-Command $Text
    return $command.ExecuteScalar()
}

function Invoke-Rows([string]$Text) {
    $command = New-Command $Text
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $command
    $set = New-Object System.Data.DataSet
    [void]$adapter.Fill($set)
    return , $set.Tables
}

function Invoke-Proc([string]$Name, [hashtable]$Params) {
    $command = New-Command $Name
    $command.CommandType = [System.Data.CommandType]::StoredProcedure
    foreach ($key in $Params.Keys) {
        $value = $Params[$key]
        if ($null -eq $value) { $value = [DBNull]::Value }
        [void]$command.Parameters.AddWithValue('@' + $key, $value)
    }
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $command
    $set = New-Object System.Data.DataSet
    [void]$adapter.Fill($set)
    return , $set.Tables
}

# Runs a procedure with SET STATISTICS XML ON and returns the execution plans (XML text) of its statements.
function Get-Plans([string]$Name, [hashtable]$Params) {
    $plans = New-Object System.Collections.ArrayList
    $command = New-Command $Name
    $command.CommandType = [System.Data.CommandType]::StoredProcedure
    foreach ($key in $Params.Keys) {
        $value = $Params[$key]
        if ($null -eq $value) { $value = [DBNull]::Value }
        [void]$command.Parameters.AddWithValue('@' + $key, $value)
    }
    [void](Invoke-Sql 'SET STATISTICS XML ON')
    $reader = $command.ExecuteReader()
    do {
        while ($reader.Read()) {
            if ($reader.FieldCount -eq 1 -and $reader.GetName(0) -like 'Microsoft SQL Server*Showplan') { [void]$plans.Add($reader.GetString(0)) }
        }
    } while ($reader.NextResult())
    $reader.Close()
    [void](Invoke-Sql 'SET STATISTICS XML OFF')
    return $plans
}

function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red }
    else { Write-Host "ok    $Name" }
}

function Test-ProcThrows([string]$Name, [string]$Proc, [hashtable]$Params) {
    $script:checks++
    $command = $plain.CreateCommand()
    $command.CommandType = [System.Data.CommandType]::StoredProcedure
    $command.CommandText = $Proc
    foreach ($key in $Params.Keys) { [void]$command.Parameters.AddWithValue('@' + $key, $Params[$key]) }
    try { [void]$command.ExecuteNonQuery(); $script:failures++; Write-Host "FAIL  $Name  (no error)" -ForegroundColor Red }
    catch { Write-Host "ok    $Name" }
}

# One usage row. A model row (Source 1) or a FAQ row (Source 2: no key, provider or model, not billable, outcome OK, no tokens: the table constraint CK_AssistantRequest_Source).
function Add-Request([int]$Account, [int]$User, [int]$Source, [string]$CreatedAt, [long]$In = 0, [long]$Out = 0, [long]$CacheRead = 0, [long]$CacheWrite = 0, $Cost = $null, [int]$Outcome = 1, [long]$Saved = 0) {
    $costSql = if ($null -eq $Cost) { 'NULL' } else { [string]$Cost }
    [void](Invoke-Sql "INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, KeySource, IsBillable, InputTokens, OutputTokens, CacheReadTokens, CacheWriteTokens, WeightedTokens, Cost, Outcome, Source, SavedTokens, CreatedAt)
        VALUES ($Account, $User, $(if ($Source -eq 1) { 2 } else { 'NULL' }), 0, $In, $Out, $CacheRead, $CacheWrite, $($In + $Out), $costSql, $Outcome, $Source, $Saved, '$CreatedAt')")
}

try {
    # ---- the accounts: two existing ones, or two made here (rolled back with everything else) ----------------------------------------------------------------
    $accounts = @((Invoke-Rows 'SELECT TOP (2) Id FROM AIAssistant.TenantAiAccount ORDER BY Id')[0].Rows | ForEach-Object { [int]$_.Id })
    if ($accounts.Count -lt 2) {
        $diocese = Invoke-Sql 'SELECT TOP (1) Id FROM dbo.Diocese WHERE Id NOT IN (SELECT DioceseId FROM AIAssistant.TenantAiAccount WHERE TenantType = 1 AND DioceseId IS NOT NULL) ORDER BY Id'
        $accounts += [int](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 1; DioceseId = $diocese; IsEnabled = 1; ApplyToChildParishes = 1; KeyMode = 1; CreatedBy = 900 })[0].Rows[0].Id
    }
    if ($accounts.Count -lt 2) {
        $parish = Invoke-Rows 'SELECT TOP (1) p.Id, p.DioceseId FROM dbo.Parish AS p WHERE p.Id NOT IN (SELECT ParishId FROM AIAssistant.TenantAiAccount WHERE TenantType = 2 AND ParishId IS NOT NULL) ORDER BY p.Id'
        $accounts += [int](Invoke-Proc 'AIAssistant.usp_TenantAccount_Manage' @{ ActionId = 1; TenantType = 2; DioceseId = $parish[0].Rows[0].DioceseId; ParishId = $parish[0].Rows[0].Id; IsEnabled = 1; KeyMode = 1; CreatedBy = 900 })[0].Rows[0].Id
    }
    $a = $accounts[0]
    $b = $accounts[1]
    $u1 = 880001
    $u2 = 880002
    Test-Check 'setup: two accounts to count for' $accounts.Count 2

    # ---- scripts 035 and 036: the objects ----------------------------------------------------------------------------------------------------------------------
    Test-Check '035: the user index (UserId, CreatedAt) INCLUDE (Source) exists' (Invoke-Sql "SELECT COUNT(1) FROM sys.indexes WHERE name = N'IX_AssistantRequest_User_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.AssistantRequest')") 1
    Test-Check '035: the account index (AccountId, CreatedAt) INCLUDE (Source) exists' (Invoke-Sql "SELECT COUNT(1) FROM sys.indexes WHERE name = N'IX_AssistantRequest_Account_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.AssistantRequest')") 1
    Test-Check '035: the user index key columns are UserId, CreatedAt and the included column is Source' (Invoke-Sql "SELECT STRING_AGG(CONCAT(c.name, IIF(ic.is_included_column = 1, '(i)', '')), ',') WITHIN GROUP (ORDER BY ic.is_included_column, ic.key_ordinal) FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id WHERE i.name = N'IX_AssistantRequest_User_CreatedAt' AND i.object_id = OBJECT_ID(N'AIAssistant.AssistantRequest')") 'UserId,CreatedAt,Source(i)'
    Test-Check '035: the account index key columns are AccountId, CreatedAt and the included column is Source' (Invoke-Sql "SELECT STRING_AGG(CONCAT(c.name, IIF(ic.is_included_column = 1, '(i)', '')), ',') WITHIN GROUP (ORDER BY ic.is_included_column, ic.key_ordinal) FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id WHERE i.name = N'IX_AssistantRequest_Account_CreatedAt' AND i.object_id = OBJECT_ID(N'AIAssistant.AssistantRequest')") 'AccountId,CreatedAt,Source(i)'
    Test-Check '036: the date index IX_AssistantRequest_CreatedAt now also includes the savings columns' (Invoke-Sql "SELECT COUNT(1) FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id WHERE i.name = N'IX_AssistantRequest_CreatedAt' AND i.object_id = OBJECT_ID(N'AIAssistant.AssistantRequest') AND ic.is_included_column = 1 AND c.name IN (N'CacheReadTokens', N'CacheWriteTokens', N'SavedTokens', N'Source')") 4
    Test-Check '036: the date index key is CreatedAt only (the old key is unchanged)' (Invoke-Sql "SELECT COUNT(1) FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id WHERE i.name = N'IX_AssistantRequest_CreatedAt' AND i.object_id = OBJECT_ID(N'AIAssistant.AssistantRequest') AND ic.is_included_column = 0") 1

    # ---- the usage summary with mixed Source rows (March 2001, so nothing else is in the range) ------------------------------------------------------------------
    # account A: a priced model call with cache use, a model call with no price, a failed model call with no price, two FAQ answers; account B: one FAQ answer only
    Add-Request $a $u1 1 '2001-03-05 10:00:00' -In 1000 -Out 100 -CacheRead 4000 -CacheWrite 500 -Cost 0.5
    Add-Request $a $u1 1 '2001-03-06 10:00:00' -In 500 -Out 50
    Add-Request $a $u2 1 '2001-03-07 10:00:00' -Outcome 2
    Add-Request $a $u1 2 '2001-03-08 10:00:00' -Saved 600
    Add-Request $a $u2 2 '2001-03-09 10:00:00' -Saved 800
    Add-Request $b $u2 2 '2001-03-10 10:00:00' -Saved 700
    $summary = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; DateFrom = [datetime]'2001-03-01'; DateTo = [datetime]'2001-04-01'; PageNumber = 1; PageSize = 50; SortBy = 'AccountName'; SortDescending = 0 }
    $rowA = $summary[0].Rows | Where-Object { $_.AccountId -eq $a }
    $rowB = $summary[0].Rows | Where-Object { $_.AccountId -eq $b }
    $cols = @($summary[0].Columns | ForEach-Object { $_.ColumnName })
    Test-Check '036/056 summary: the first seven columns (Cost and UnpricedRequests are gone since script 056)' ($cols[0..6] -join ',') 'AccountId,TenantType,AccountName,Requests,WeightedTokens,InputTokens,OutputTokens'
    Test-Check '036 summary: the new columns are appended after them' ($cols[7..11] -join ',') 'FaqAnswerCount,SavedTokens,CacheReadTokens,CacheWriteTokens,CacheHitRatio'
    Test-Check '036/056 summary: exactly 12 columns' $cols.Count 12
    Test-Check '036 summary: two accounts in the range' $summary[0].Rows.Count 2
    Test-Check '036 summary: A requests count every request, FAQ answers included' $rowA.Requests 5
    Test-Check '036 summary: A FaqAnswerCount = the Source 2 rows' $rowA.FaqAnswerCount 2
    Test-Check '036 summary: A SavedTokens = 600 + 800' $rowA.SavedTokens 1400
    Test-Check '036 summary: A CacheReadTokens' $rowA.CacheReadTokens 4000
    Test-Check '036 summary: A CacheWriteTokens' $rowA.CacheWriteTokens 500
    Test-Check '036 summary: A InputTokens' $rowA.InputTokens 1500
    Test-Check '036 summary: A CacheHitRatio = 4000 / (1500 + 4000 + 500)' ([string]::Format([cultureinfo]::InvariantCulture, '{0:0.0000}', $rowA.CacheHitRatio)) '0.6667'
    Test-Check '036 summary: B has one FAQ answer, 700 saved tokens and no cache' "$($rowB.Requests)/$($rowB.FaqAnswerCount)/$($rowB.SavedTokens)/$($rowB.CacheReadTokens)/$($rowB.CacheWriteTokens)" '1/1/700/0/0'
    Test-Check '036 summary: B CacheHitRatio is NULL when no input was sent (no division by zero)' ($rowB.CacheHitRatio -is [DBNull]) $true
    Test-Check '036 summary: the total count of accounts' $summary[1].Rows[0].TotalCount 2
    $tcols = @($summary[2].Columns | ForEach-Object { $_.ColumnName })
    Test-Check '036 totals: the old six columns first, then the five new ones appended' ($tcols -join ',') 'Requests,WeightedTokens,InputTokens,OutputTokens,FaqAnswerCount,SavedTokens,CacheReadTokens,CacheWriteTokens,CacheHitRatio'
    $t = $summary[2].Rows[0]
    Test-Check '036 totals: requests, FAQ answers, saved tokens' "$($t.Requests)/$($t.FaqAnswerCount)/$($t.SavedTokens)" '6/3/2100'
    Test-Check '036 totals: cache tokens' "$($t.CacheReadTokens)/$($t.CacheWriteTokens)" '4000/500'
    Test-Check '036 totals: the ratio comes from the summed tokens' ([string]::Format([cultureinfo]::InvariantCulture, '{0:0.0000}', $t.CacheHitRatio)) '0.6667'
    $none = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; DateFrom = [datetime]'1990-01-01'; DateTo = [datetime]'1990-02-01'; PageNumber = 1; PageSize = 50 }
    Test-Check '036 totals: an empty range gives zeros and a NULL ratio' "$($none[2].Rows[0].Requests)/$($none[2].Rows[0].FaqAnswerCount)/$($none[2].Rows[0].SavedTokens)/$($none[2].Rows[0].CacheHitRatio -is [DBNull])" '0/0/0/True'
    $search = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; DateFrom = [datetime]'2001-03-01'; DateTo = [datetime]'2001-04-01'; PageNumber = 1; PageSize = 1; SortBy = 'Requests'; SortDescending = 1 }
    Test-Check '036 summary: paging and the Requests sort still work (A first, one row, two accounts in the count)' "$($search[0].Rows.Count)/$($search[0].Rows[0].AccountId)/$($search[1].Rows[0].TotalCount)" "1/$a/2"
    Test-Check '036 summary: the totals still cover every account, not only the page' $search[2].Rows[0].Requests 6

    # ---- the usage list ------------------------------------------------------------------------------------------------------------------------------------------
    $list = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 5; AccountId = $a; DateFrom = [datetime]'2001-03-01'; DateTo = [datetime]'2001-04-01'; PageNumber = 1; PageSize = 50 }
    $lcols = @($list[0].Columns | ForEach-Object { $_.ColumnName })
    Test-Check '036 list: Source and SavedTokens are the last two columns' ($lcols[($lcols.Count - 2)..($lcols.Count - 1)] -join ',') 'Source,SavedTokens'
    Test-Check '036 list: the old columns are still there (Id, AccountName, UserName, KeySource, ModelCode, CreatedAt)' (@('Id', 'AccountName', 'UserName', 'KeySource', 'ModelCode', 'CreatedAt') | Where-Object { $lcols -notcontains $_ }).Count 0
    Test-Check '036 list: five rows for account A, newest first' "$($list[0].Rows.Count)/$($list[0].Rows[0].Source)/$($list[0].Rows[0].SavedTokens)" '5/2/800'
    Test-Check '036 list: the Source of the five rows, newest first' (($list[0].Rows | ForEach-Object { $_.Source }) -join ',') '2,2,1,1,1'
    Test-Check '036 list: SavedTokens of a model call is 0 and of a FAQ answer is its estimate' (($list[0].Rows | ForEach-Object { $_.SavedTokens }) -join ',') '800,600,0,0,0'
    Test-Check '036 list: a FAQ row shows no provider and no model' "$($list[0].Rows[0].ProviderName -is [DBNull])/$($list[0].Rows[0].ModelCode -is [DBNull])" 'True/True'
    Test-Check '036 list: the total count' $list[1].Rows[0].TotalCount 5

    # ---- the old actions still work -------------------------------------------------------------------------------------------------------------------------------
    $model = Invoke-Sql 'SELECT TOP (1) Id FROM AIAssistant.Model ORDER BY Id'
    $provider = Invoke-Sql 'SELECT TOP (1) ProviderId FROM AIAssistant.Model ORDER BY Id'
    $rec = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 1; AccountId = $a; UserId = $u1; KeySource = 2; ProviderId = $provider; ModelId = $model; InputTokens = 10; OutputTokens = 5; CacheReadTokens = 0; CacheWriteTokens = 0; LatencyMs = 5; Outcome = 1 }
    $recId = $rec[0].Rows[0].RequestId
    Test-Check '036 ActionId 1: a recorded model call is Source 1 with SavedTokens 0 (the defaults)' "$(Invoke-Sql "SELECT CONCAT(Source, '/', SavedTokens) FROM AIAssistant.AssistantRequest WHERE Id = $recId")" '1/0'
    Test-Check '036 ActionId 4: get one still returns the row' (Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 4; RequestId = $recId })[0].Rows[0].InputTokens 10
    Test-ProcThrows '036 ActionId 2 is still reserved' 'AIAssistant.usp_Usage_Manage' @{ ActionId = 2 }
    Test-ProcThrows '036 ActionId 3 is still reserved' 'AIAssistant.usp_Usage_Manage' @{ ActionId = 3 }
    Test-ProcThrows '036 an unknown ActionId throws' 'AIAssistant.usp_Usage_Manage' @{ ActionId = 7 }

    # ---- script 035: the model calls of today -------------------------------------------------------------------------------------------------------------------
    $base1 = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $a; UserId = $u1 }
    Test-Check '035 ActionId 6: one row with the two counts' "$($base1[0].Rows.Count)/$($base1[0].Columns.Count)/$($base1[0].Columns[0].ColumnName)/$($base1[0].Columns[1].ColumnName)" '1/2/UserCalls/AccountCalls'
    $user0 = [int]$base1[0].Rows[0].UserCalls
    $acc0 = [int]$base1[0].Rows[0].AccountCalls
    $faqBase = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 7; UserId = $u1 }
    Test-Check '035 ActionId 7: one row with one column UserFaqAnswers' "$($faqBase[0].Rows.Count)/$($faqBase[0].Columns.Count)/$($faqBase[0].Columns[0].ColumnName)" '1/1/UserFaqAnswers'
    $faq0 = [int]$faqBase[0].Rows[0].UserFaqAnswers
    $dayStart = [datetime]::UtcNow.Date
    $stamp = { param($d) $d.ToString('yyyy-MM-dd HH:mm:ss.fffffff', [cultureinfo]::InvariantCulture) }
    # user U1 of account A: 3 model calls today (one exactly at the start of the UTC day, one failed), 2 FAQ answers today, 1 model call in the last second of yesterday
    # user U2 of account A: 2 model calls today; user U1 of account B: 1 model call today
    Add-Request $a $u1 1 (& $stamp $dayStart) -In 10
    Add-Request $a $u1 1 (& $stamp $dayStart.AddMinutes(1)) -In 10
    Add-Request $a $u1 1 (& $stamp $dayStart.AddMinutes(2)) -Outcome 2
    Add-Request $a $u1 2 (& $stamp $dayStart.AddMinutes(3)) -Saved 600
    Add-Request $a $u1 2 (& $stamp $dayStart.AddMinutes(4)) -Saved 600
    Add-Request $a $u1 1 (& $stamp $dayStart.AddTicks(-1)) -In 10
    Add-Request $a $u2 1 (& $stamp $dayStart.AddMinutes(5)) -In 10
    Add-Request $a $u2 1 (& $stamp $dayStart.AddMinutes(6)) -In 10
    Add-Request $b $u1 1 (& $stamp $dayStart.AddMinutes(7)) -In 10
    $now = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $a; UserId = $u1 }
    Test-Check '035 count: user U1 has 4 model calls today: 3 in account A and 1 in account B (the user count spans accounts; the FAQ answers and yesterday''s call are not counted; a call at the exact start of the day is)' ([int]$now[0].Rows[0].UserCalls - $user0) 4
    Test-Check '035 count: account A has 5 model calls today (U1 3 + U2 2; B''s call is another account)' ([int]$now[0].Rows[0].AccountCalls - $acc0) 5
    $faqNow = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 7; UserId = $u1 }
    Test-Check '035 ActionId 7: user U1 has 2 FAQ answers today (model calls, the other user and yesterday are not counted)' ([int]$faqNow[0].Rows[0].UserFaqAnswers - $faq0) 2
    Test-Check '035 ActionId 7: user U2 has no FAQ answer today and a NULL user counts 0' "$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 7; UserId = $u2 })[0].Rows[0].UserFaqAnswers)/$((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 7; UserId = $null })[0].Rows[0].UserFaqAnswers)" '0/0'
    $u2now = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $a; UserId = $u2 }
    Test-Check '035 count: user U2 has 2 model calls today' $u2now[0].Rows[0].UserCalls 2
    $other = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $b; UserId = 880999 }
    Test-Check '035 count: an unknown user has 0 and the account B has 1 (the same user id in another account is counted for the user, not for the account)' "$($other[0].Rows[0].UserCalls)/$($other[0].Rows[0].AccountCalls - 0)" "0/$([int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE AccountId = $b AND Source = 1 AND CreatedAt >= '$(& $stamp $dayStart)'"))"
    $nullUser = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $a; UserId = $null }
    Test-Check '035 count: a NULL user counts 0 for the user' $nullUser[0].Rows[0].UserCalls 0
    Test-Check '035 count: the day is the UTC day (the procedure and this harness agree on the start of the day)' (Invoke-Sql "SELECT CASE WHEN CAST(SYSUTCDATETIME() AS date) = CAST('$($dayStart.ToString('yyyy-MM-dd'))' AS date) THEN 1 ELSE 0 END") 1
    $yesterday = Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE UserId = $u1 AND CreatedAt < '$(& $stamp $dayStart)' AND CreatedAt >= '$(& $stamp $dayStart.AddDays(-1))'"
    Test-Check '035 count: the call of yesterday exists and is left out' $yesterday 1

    # ---- the old actions of usp_Chat_Manage still work --------------------------------------------------------------------------------------------------------------
    # the conversation tables have a foreign key to dbo.UserDetails, so these checks use the sample users 111 and 112 of db-stub-prerequisites.sql
    $c1 = 111
    $c2 = 112
    $conv = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 1; AccountId = $a; UserId = $c1; Language = 'en'; Title = 'savings test' })[0].Rows[0].Id
    Test-Check '012 kept: ActionId 1 starts a conversation' ($conv -gt 0) $true
    $msg = (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; AccountId = $a; UserId = $c1; Role = 1; Content = 'hello' })[0].Rows[0].Id
    Test-Check '012 kept: ActionId 2 adds a message to the own conversation' ($msg -gt 0) $true
    Test-Check '012 kept: ActionId 2 for another user adds nothing' ((Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 2; ConversationId = $conv; AccountId = $a; UserId = $c2; Role = 1; Content = 'no' })[0].Rows[0].Id -is [DBNull]) $true
    Test-ProcThrows '012 kept: ActionId 3 is reserved' 'AIAssistant.usp_Chat_Manage' @{ ActionId = 3 }
    Test-Check '012 kept: ActionId 4 reads the last messages' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 4; ConversationId = $conv; AccountId = $a; UserId = $c1; PageSize = 10 })[0].Rows[0].Content 'hello'
    Test-Check '012 kept: ActionId 5 lists the conversations and the total' (Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 5; UserId = $c1; AccountId = $a; PageNumber = 1; PageSize = 10 })[1].Rows[0].TotalCount ([int](Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.Conversation WHERE UserId = $c1 AND AccountId = $a"))
    Test-ProcThrows '035: an unknown ActionId (9; 8 is the model list of script 045) throws' 'AIAssistant.usp_Chat_Manage' @{ ActionId = 9 }

    # ---- plans and timing at 120,000 usage rows (rolled back) ---------------------------------------------------------------------------------------------------
    # 100,000 rows spread over March 1999 for the two accounts (about a fifth FAQ answers), then 20,000 rows today for one user, so the per-day count has real work to do.
    [void](Invoke-Sql "
        INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, KeySource, IsBillable, InputTokens, OutputTokens, CacheReadTokens, CacheWriteTokens, WeightedTokens, Cost, Outcome, Source, SavedTokens, CreatedAt)
        SELECT CASE WHEN n.k % 2 = 0 THEN $a ELSE $b END, 880100 + (n.k % 500), CASE WHEN n.k % 5 = 0 THEN NULL ELSE 2 END, 0,
               CASE WHEN n.k % 5 = 0 THEN 0 ELSE 100 END, CASE WHEN n.k % 5 = 0 THEN 0 ELSE 20 END, CASE WHEN n.k % 5 = 0 THEN 0 ELSE 300 END, CASE WHEN n.k % 5 = 0 THEN 0 ELSE 50 END,
               CASE WHEN n.k % 5 = 0 THEN 0 ELSE 120 END, CASE WHEN n.k % 5 = 0 THEN NULL ELSE 0.01 END, 1, CASE WHEN n.k % 5 = 0 THEN 2 ELSE 1 END, CASE WHEN n.k % 5 = 0 THEN 600 ELSE 0 END,
               DATEADD(SECOND, (n.k % 2592000), '1999-03-01')
        FROM (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS x CROSS JOIN sys.all_objects AS y) AS n")
    [void](Invoke-Sql "
        INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, KeySource, IsBillable, InputTokens, OutputTokens, CacheReadTokens, CacheWriteTokens, WeightedTokens, Cost, Outcome, Source, SavedTokens, CreatedAt)
        SELECT $a, 880777, 2, 0, 10, 5, 0, 0, 15, 0.001, 1, 1, 0, DATEADD(SECOND, n.k % 80000, CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2))
        FROM (SELECT TOP (20000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS x CROSS JOIN sys.all_objects AS y) AS n")
    Test-Check 'perf: 120,000 more usage rows are in the transaction' (Invoke-Sql "SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE UserId >= 880100 AND UserId <= 880777 AND (CreatedAt < '2001-01-01' OR UserId = 880777)") 120000
    [void](Invoke-Sql 'UPDATE STATISTICS AIAssistant.AssistantRequest')

    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $big = Invoke-Proc 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; DateFrom = [datetime]'1999-03-01'; DateTo = [datetime]'1999-04-01'; PageNumber = 1; PageSize = 50 }
    $watch.Stop()
    Write-Host "      summary over 100,000 rows: $($watch.ElapsedMilliseconds) ms"
    Test-Check 'perf: the summary over 100,000 rows takes under 1.5 seconds' ($watch.ElapsedMilliseconds -lt 1500) $true
    Test-Check 'perf: the summary counts every row of the range (2 accounts, 100,000 requests, 20,000 FAQ answers)' "$($big[0].Rows.Count)/$($big[2].Rows[0].Requests)/$($big[2].Rows[0].FaqAnswerCount)/$($big[2].Rows[0].SavedTokens)" '2/100000/20000/12000000'
    $plans = Get-Plans 'AIAssistant.usp_Usage_Manage' @{ ActionId = 6; DateFrom = [datetime]'1999-03-01'; DateTo = [datetime]'1999-04-01'; PageNumber = 1; PageSize = 50 }
    $planText = ($plans -join "`n")
    Test-Check 'perf plan: the summary reads the date range through IX_AssistantRequest_CreatedAt' ($planText -match 'IX_AssistantRequest_CreatedAt') $true
    Test-Check 'perf plan: the summary has no key lookup (the index covers the new columns)' ($planText -match 'Key Lookup') $false
    Test-Check 'perf plan: the summary never scans the clustered primary key' ($planText -match 'Index="\[PK_AssistantRequest\]"') $false

    $watch.Restart()
    $count = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $a; UserId = 880777 }
    $watch.Stop()
    Write-Host "      daily count over 120,000 rows: $($watch.ElapsedMilliseconds) ms"
    Test-Check 'perf: the daily count of the user with 20,000 rows today' ([int]$count[0].Rows[0].UserCalls) 20000
    Test-Check 'perf: the daily count takes under 200 ms' ($watch.ElapsedMilliseconds -lt 200) $true
    $countPlans = Get-Plans 'AIAssistant.usp_Chat_Manage' @{ ActionId = 6; AccountId = $a; UserId = 880777 }
    $countPlanText = ($countPlans -join "`n")
    Test-Check 'perf plan: the daily count seeks IX_AssistantRequest_User_CreatedAt' ($countPlanText -match 'IX_AssistantRequest_User_CreatedAt') $true
    Test-Check 'perf plan: the daily count seeks IX_AssistantRequest_Account_CreatedAt' ($countPlanText -match 'IX_AssistantRequest_Account_CreatedAt') $true
    Test-Check 'perf plan: the daily count has no key lookup' ($countPlanText -match 'Key Lookup') $false
    Test-Check 'perf plan: the daily count never scans the primary key' ($countPlanText -match 'Index="\[PK_AssistantRequest\]"') $false
    $watch.Restart()
    $faqCount = Invoke-Proc 'AIAssistant.usp_Chat_Manage' @{ ActionId = 7; UserId = 880777 }
    $watch.Stop()
    Write-Host "      daily FAQ answer count over 120,000 rows: $($watch.ElapsedMilliseconds) ms"
    Test-Check 'perf: the daily FAQ count of the user with 20,000 model rows and no FAQ row today is 0, under 200 ms' "$([int]$faqCount[0].Rows[0].UserFaqAnswers)/$($watch.ElapsedMilliseconds -lt 200)" '0/True'
    $faqPlans = Get-Plans 'AIAssistant.usp_Chat_Manage' @{ ActionId = 7; UserId = 880777 }
    $faqPlanText = ($faqPlans -join "`n")
    Test-Check 'perf plan: the daily FAQ count seeks IX_AssistantRequest_User_CreatedAt, no key lookup, no scan of the primary key' "$($faqPlanText -match 'IX_AssistantRequest_User_CreatedAt')/$($faqPlanText -match 'Key Lookup')/$($faqPlanText -match 'Index="[PK_AssistantRequest]"')" 'True/False/False'
}
finally {
    $script:tx.Rollback()
    $connection.Close()
    $plain.Close()
}

# nothing is left behind: a new connection looks for the harness rows
$check = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$check.Open()
$left = $check.CreateCommand()
$left.CommandText = 'SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE UserId BETWEEN 880001 AND 880999'
$leftCount = $left.ExecuteScalar()
$check.Close()
Test-Check 'rolled back: no usage row of this harness is left' $leftCount 0

Write-Host ""
Write-Host "$($script:checks - $script:failures) of $($script:checks) checks passed, $($script:failures) failed."
if ($script:failures -gt 0) { exit 1 }
