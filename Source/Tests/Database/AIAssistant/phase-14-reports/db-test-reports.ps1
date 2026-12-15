<#
.SYNOPSIS
    Checks scripts 031 (the thumbs feed the question statistics: counters, the previous rating, the question behind a rated answer, the FAQ flag), 032 (usp_CustomerReport_Manage, usp_Feedback_Manage,
    IX_MessageFeedback_CreatedAt) and 033 (the AI Customer Report and AI Feedback menu rows, ids 30 and 31) on a scratch database that already holds scripts 001 to 030. It refuses a database whose name does not end
    in _scratch.
    The script applies 031, 032 and 033 twice, creates its own fixtures (a diocese and three parishes named "RPT ...", their AI accounts, requests, chats, ratings, question statistics and FAQ entries; every
    chat text starts with RPTCHATSECRET), checks every case of the brief (counters on a changed or removed rating, the four candidate rules of the automatic FAQ job read with the text of
    QueryText.AIQuestionAutoLearnCandidates, the FAQ flag, the customer report rows, filters, totals, paging and the sort whitelist, the feedback summary and lists, the retention job leaving the counters alone)
    and deletes its fixtures at the end. Nothing is sent to another server.
.EXAMPLE
    powershell -NoProfile -File db-test-reports.ps1 -Server .\SQLEXPRESS -Database ainew2_scratch
#>
param([Parameter(Mandatory)][string]$Server, [Parameter(Mandatory)][string]$Database)
$ErrorActionPreference = 'Stop'
if ($Database -notmatch '_scratch$') { throw "Refused: $Database does not end in _scratch." }
$dir = Join-Path $PSScriptRoot '..\..\..\..\Database\AIAssistant'
$scripts = '031_AIAssistant_Feedback_Learning.sql', '032_AIAssistant_Report_Procedures.sql', '033_AIAssistant_Menu_Reports.sql' | ForEach-Object { Join-Path $dir $_ }
$queryTextFile = Join-Path $PSScriptRoot '..\..\..\..\Backend\src\Services\AIAssistant\CatholicConnect.AIAssistant.Infrastructure\QueryText.cs'
$fail = 0
$tmp = Join-Path $env:TEMP ('rpttest-{0}.sql' -f [guid]::NewGuid().ToString('N'))

# runs a batch and returns the output lines; the field separator is a bar and the headers are off
function Invoke-Sql([string]$Sql) {
    Set-Content -Path $tmp -Value ("SET NOCOUNT ON;`r`n" + $Sql) -Encoding UTF8
    $out = & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -s '|' -W -h -1 -i $tmp 2>&1
    $script:lastCode = $LASTEXITCODE
    return @($out | ForEach-Object { "$_" })
}
function Get-Scalar([string]$Sql) { $o = Invoke-Sql $Sql; if ($script:lastCode -ne 0) { return "ERROR: " + ($o -join ' ') }; $first = $o | Where-Object { $_.Trim().Length -gt 0 } | Select-Object -First 1; if ($null -eq $first) { return '' } else { return "$first".Trim() } }
function Invoke-File([string]$File) { & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -i $File | Out-Null; return $LASTEXITCODE }
function Test-Eq([string]$Name, $Expected, $Actual) { if ("$Expected" -eq "$Actual") { Write-Host "[PASS] $Name" } else { Write-Host "[FAIL] $Name (expected $Expected, got $Actual)"; $script:fail++ } }
function Test-True([string]$Name, [bool]$Condition, $Detail = '') { if ($Condition) { Write-Host "[PASS] $Name" } else { Write-Host "[FAIL] $Name $Detail"; $script:fail++ } }
# splits the output lines into field arrays
function Get-Fields([string[]]$Lines) { return ,@($Lines | Where-Object { ($null -ne $_) -and $_.Trim().Length -gt 0 } | ForEach-Object { , ($_ -split '\|') }) }

# ---- the candidate query of the automatic FAQ job, read from the C# text so the test runs the real text
function Get-CandidateQuery {
    $text = Get-Content -Raw -Path $queryTextFile
    $consts = @{}
    foreach ($m in [regex]::Matches($text, 'const string (\w+)\s*=\s*((?:"(?:[^"\\]|\\.)*"|\w+|\s|\+)+);', 'Singleline')) { $consts[$m.Groups[1].Value] = $m.Groups[2].Value }
    $resolve = $null
    $resolve = {
        param([string]$expr)
        $sb = New-Object System.Text.StringBuilder
        foreach ($t in [regex]::Matches($expr, '"((?:[^"\\]|\\.)*)"|(\w+)')) {
            if ($t.Groups[2].Success) { [void]$sb.Append((& $resolve $consts[$t.Groups[2].Value])) } else { [void]$sb.Append(($t.Groups[1].Value -replace '\\"', '"')) }
        }
        return $sb.ToString()
    }
    return (& $resolve $consts['AIQuestionAutoLearnCandidates'])
}

function Clear-Fixtures {
    Invoke-Sql @"
DECLARE @d int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE Name = N'RPT Diocese');
IF @d IS NOT NULL
BEGIN
    DELETE f FROM AIAssistant.MessageFeedback AS f INNER JOIN AIAssistant.ConversationMessage AS m ON m.Id = f.MessageId INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = c.AccountId WHERE a.DioceseId = @d;
    DELETE m FROM AIAssistant.ConversationMessage AS m INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = c.AccountId WHERE a.DioceseId = @d;
    DELETE r FROM AIAssistant.AssistantRequest AS r INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = r.AccountId WHERE a.DioceseId = @d;
    DELETE c FROM AIAssistant.Conversation AS c INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = c.AccountId WHERE a.DioceseId = @d;
    DELETE u FROM AIAssistant.TenantAiUserAccess AS u INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = u.AccountId WHERE a.DioceseId = @d;
    DELETE FROM AIAssistant.TenantAiAccount WHERE DioceseId = @d;
    DELETE FROM dbo.Parish WHERE DioceseId = @d;
    DELETE FROM dbo.Diocese WHERE Id = @d;
END;
DELETE s FROM AIAssistant.QuestionStat AS s WHERE EXISTS (SELECT 1 FROM (SELECT TOP (60) ROW_NUMBER() OVER (ORDER BY object_id) AS i FROM sys.all_objects) AS n WHERE s.QuestionKey = HASHBYTES('SHA2_256', CONCAT(N'rptq-', n.i)));
DELETE p FROM AIAssistant.FaqPhrase AS p WHERE p.FaqId IN (SELECT Id FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'RPTQ%');
DELETE FROM AIAssistant.FaqEntry WHERE QuestionText LIKE N'RPTQ%';
"@ | Out-Null
}

# ---- scripts 031, 032 and 033 apply twice
foreach ($s in $scripts) { Test-Eq "$(Split-Path $s -Leaf) runs cleanly" 0 (Invoke-File $s); Test-Eq "$(Split-Path $s -Leaf) runs a second time cleanly" 0 (Invoke-File $s) }

# ---- objects
Test-Eq 'QuestionStat has the thumbs columns and the HasFeedback flag' 3 (Get-Scalar "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.QuestionStat') AND name IN (N'ThumbsUpCount', N'ThumbsDownCount', N'HasFeedback')")
Test-Eq 'FaqEntry has the thumbs columns and FeedbackFlaggedAt' 3 (Get-Scalar "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.FaqEntry') AND name IN (N'ThumbsUpCount', N'ThumbsDownCount', N'FeedbackFlaggedAt')")
Test-Eq 'ConversationMessage has RoutePath, FaqEntryId and QuestionTracked' 3 (Get-Scalar "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.ConversationMessage') AND name IN (N'RoutePath', N'FaqEntryId', N'QuestionTracked')")
Test-Eq 'the indexes of 031 and 032 exist' 4 (Get-Scalar "SELECT COUNT(1) FROM sys.indexes WHERE name IN (N'IX_QuestionStat_ThumbsUp', N'IX_QuestionStat_Feedback', N'IX_FaqEntry_FeedbackFlagged', N'IX_MessageFeedback_CreatedAt')")
Test-Eq 'the two report procedures exist' 2 (Get-Scalar "SELECT COUNT(1) FROM sys.procedures WHERE name IN (N'usp_CustomerReport_Manage', N'usp_Feedback_Manage') AND schema_id = SCHEMA_ID(N'AIAssistant')")
Test-Eq '39 tables in the AIAssistant schema' 39 (Get-Scalar "SELECT COUNT(1) FROM sys.tables WHERE schema_id = SCHEMA_ID(N'AIAssistant')")
Test-Eq '46 procedures in the AIAssistant schema' 46 (Get-Scalar "SELECT COUNT(1) FROM sys.procedures WHERE schema_id = SCHEMA_ID(N'AIAssistant')")
Test-Eq 'the menu rows 30 and 31 exist with their routes and icons' '/ai-customer-report|UsersRound|10;/ai-feedback|Activity|11' (Get-Scalar "SELECT STRING_AGG(CONCAT(RoutePath, '|', Icon, '|', SortOrder), ';') WITHIN GROUP (ORDER BY Id) FROM ParishAcutis.ModuleFeature WHERE Id IN (30, 31)")
Test-Eq 'both menu rows sit under the group 19 as pages' '19|2;19|2' (Get-Scalar "SELECT STRING_AGG(CONCAT(ParentId, '|', Kind), ';') WITHIN GROUP (ORDER BY Id) FROM ParishAcutis.ModuleFeature WHERE Id IN (30, 31)")
Test-Eq 'role 1 has the right on both pages' 2 (Get-Scalar "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE RoleId = 1 AND FeatureId IN (30, 31) AND AccessRight = 1")
Test-Eq 'no other role has a right on them' 0 (Get-Scalar "SELECT COUNT(1) FROM ParishAcutis.ModuleRight WHERE RoleId <> 1 AND FeatureId IN (30, 31)")

# ---- fixtures
Clear-Fixtures
$u1 = [int](Get-Scalar "SELECT MIN(Id) FROM dbo.UserDetails")
$u2 = [int](Get-Scalar "SELECT MIN(Id) FROM dbo.UserDetails WHERE Id > $u1")
Invoke-Sql @"
DECLARE @d int, @a1 int, @a2 int, @a3 int, @a4 int;
INSERT INTO dbo.Diocese (Name, IsDeleted, CustomersType) VALUES (N'RPT Diocese', 0, 1);
SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, City, StateId, Mobile, IsDeleted, CustomersType) VALUES (@d, N'RPTA', N'RPT Parish A', N'City', 1, N'1', 0, 1), (@d, N'RPTB', N'RPT Parish B', N'City', 1, N'1', 0, 1), (@d, N'RPTZ', N'RPT Zeta', N'City', 1, N'1', 0, 1);
INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId, IsEnabled) VALUES (1, @d, NULL, 1);
INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId, IsEnabled) SELECT 2, @d, p.Id, CASE WHEN p.Name = N'RPT Parish B' THEN 0 ELSE 1 END FROM dbo.Parish AS p WHERE p.DioceseId = @d;
"@ | Out-Null
$accD = [int](Get-Scalar "SELECT a.Id FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId WHERE a.TenantType = 1 AND d.Name = N'RPT Diocese'")
$accA = [int](Get-Scalar "SELECT a.Id FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.Name = N'RPT Parish A'")
$accB = [int](Get-Scalar "SELECT a.Id FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.Name = N'RPT Parish B'")
$accZ = [int](Get-Scalar "SELECT a.Id FROM AIAssistant.TenantAiAccount AS a INNER JOIN dbo.Parish AS p ON p.Id = a.ParishId WHERE p.Name = N'RPT Zeta'")
Test-True 'the four fixture accounts exist' (($accD -gt 0) -and ($accA -gt 0) -and ($accB -gt 0) -and ($accZ -gt 0))

# a FAQ entry (Active), one Retired and one Draft for the flag tests, and the question statistics of the learning tests
Invoke-Sql @"
INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status) VALUES
  ('diocese', NULL, 'en', N'RPTQ active entry', HASHBYTES('SHA2_256', N'rptq-faq-active'), N'An answer.', 2),
  ('diocese', NULL, 'en', N'RPTQ retired entry', HASHBYTES('SHA2_256', N'rptq-faq-retired'), N'An answer.', 4),
  ('diocese', NULL, 'en', N'RPTQ draft entry', HASHBYTES('SHA2_256', N'rptq-faq-draft'), N'An answer.', 1),
  ('parish', NULL, 'en', N'RPTQ promoted entry', HASHBYTES('SHA2_256', N'rptq-9'), N'An answer.', 2);
"@ | Out-Null
$faqActive = [int](Get-Scalar "SELECT Id FROM AIAssistant.FaqEntry WHERE QuestionText = N'RPTQ active entry'")
$faqRetired = [int](Get-Scalar "SELECT Id FROM AIAssistant.FaqEntry WHERE QuestionText = N'RPTQ retired entry'")
$faqDraft = [int](Get-Scalar "SELECT Id FROM AIAssistant.FaqEntry WHERE QuestionText = N'RPTQ draft entry'")

# baseline of the two current-state counters of the summary (the scratch database may hold other rows)
function Get-SummaryRow([string]$Extra = '') {
    $o = Invoke-Sql "EXEC AIAssistant.usp_Feedback_Manage @ActionId = 1, @DateFrom = '2026-03-10', @DateTo = '2026-03-13' $Extra;"
    $f = Get-Fields $o
    return [pscustomobject]@{ Totals = $f[0]; Portals = @($f | Select-Object -Skip 1) }
}
$base = Get-SummaryRow
$baseLearned = [int]$base.Totals[5]; $baseFlagged = [int]$base.Totals[6]

# usage, users and chats (the range of every test is 2026-03-10 to 2026-03-12, so the exclusive end is 2026-03-13)
Invoke-Sql @"
INSERT INTO AIAssistant.TenantAiUserAccess (AccountId, UserId, IsAllowed) VALUES ($accA, $u1, 1), ($accA, $u2, 1), ($accB, $u1, 0), ($accB, $u2, 1);
INSERT INTO AIAssistant.AssistantRequest (AccountId, UserId, InputTokens, OutputTokens, WeightedTokens, Outcome, Source, SavedTokens, CreatedAt) VALUES
  ($accD, $u1, 50, 50, 100, 1, 1, 0, '2026-03-10 12:00:00'),
  ($accD, $u1, 120, 80, 200, 1, 1, 0, '2026-03-12 23:59:59'),
  ($accD, $u1, 0, 0, 0, 1, 2, 300, '2026-03-11 08:00:00'),
  ($accD, $u1, 500, 499, 999, 1, 1, 0, '2026-03-13 00:00:00'),
  ($accD, $u1, 444, 444, 888, 1, 1, 0, '2026-03-09 23:59:59'),
  ($accA, $u1, 6, 4, 10, 1, 1, 0, '2026-03-11 10:00:00'),
  ($accA, $u2, 6, 4, 10, 1, 1, 0, '2026-03-11 11:00:00'),
  ($accB, $u1, 3, 2, 5, 1, 1, 0, '2026-03-10 09:00:00');
-- chats: the diocese account holds a model answer and a FAQ answer, parish A a model answer, parish B an answer rated out of the range
DECLARE @cD bigint, @cA bigint, @cB bigint;
INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES ($accD, $u1, N'en', NULL); SET @cD = SCOPE_IDENTITY();
INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES ($accA, $u2, N'en', NULL); SET @cA = SCOPE_IDENTITY();
INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES ($accB, $u1, N'en', NULL); SET @cB = SCOPE_IDENTITY();
INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content, FaqEntryId, QuestionTracked) VALUES
  (@cD, 1, N'RPTCHATSECRET question one', NULL, 0), (@cD, 2, N'RPTCHATSECRET answer one', NULL, 0),
  (@cD, 1, N'RPTCHATSECRET question two', NULL, 0), (@cD, 2, N'RPTCHATSECRET answer two', $faqActive, 0),
  (@cA, 1, N'RPTCHATSECRET question three', NULL, 0), (@cA, 2, N'RPTCHATSECRET answer three', NULL, 0),
  (@cB, 1, N'RPTCHATSECRET question four', NULL, 0), (@cB, 2, N'RPTCHATSECRET answer four', NULL, 0);
INSERT INTO AIAssistant.MessageFeedback (MessageId, UserId, Rating, Comment, CreatedAt)
SELECT m.Id, c.UserId, CASE m.Content WHEN N'RPTCHATSECRET answer three' THEN 2 ELSE 1 END, CASE m.Content WHEN N'RPTCHATSECRET answer three' THEN N'wrong page' END,
       CASE m.Content WHEN N'RPTCHATSECRET answer one' THEN '2026-03-10 10:00:00' WHEN N'RPTCHATSECRET answer three' THEN '2026-03-11 10:00:00' WHEN N'RPTCHATSECRET answer two' THEN '2026-03-12 10:00:00' ELSE '2026-03-20 10:00:00' END
FROM AIAssistant.ConversationMessage AS m INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId WHERE m.Role = 2 AND c.AccountId IN ($accD, $accA, $accB);
"@ | Out-Null
Test-Eq 'the fixture requests are in' 8 (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE AccountId IN ($accD, $accA, $accB, $accZ)")

# ============================ the customer report
$R = @{ AccountId = 0; TenantType = 1; CustomerName = 2; DioceseName = 3; IsEnabled = 4; AllowAllUsers = 5; AllowedUserCount = 6; ActiveUserCount = 7; Requests = 8; WeightedTokens = 9; InputTokens = 10; OutputTokens = 11; FaqAnswerCount = 12; SavedTokens = 13; ThumbsUp = 14; ThumbsDown = 15; HasKey = 16; TokenLimit = 17; LimitPeriod = 18; TokensUsed = 19; TokensRemaining = 20; LastUsedAt = 21 }
function Get-Report([string]$Extra = '', [string]$From = '2026-03-10', [string]$To = '2026-03-13', [string]$Search = 'RPT') {
    $o = Invoke-Sql "EXEC AIAssistant.usp_CustomerReport_Manage @ActionId = 1, @DateFrom = '$From', @DateTo = '$To', @Search = N'$Search'$(if ($Extra) { ', ' + $Extra });"
    if ($script:lastCode -ne 0) { return [pscustomobject]@{ Ok = $false; Rows = @(); Total = -1; Totals = @(); Raw = $o } }
    $f = Get-Fields $o
    $rows = @($f | Where-Object { $_.Count -eq 22 })
    $total = ($f | Where-Object { $_.Count -eq 1 } | Select-Object -First 1)
    $totals = ($f | Where-Object { $_.Count -eq 10 } | Select-Object -First 1)
    return [pscustomobject]@{ Ok = $true; Rows = $rows; Total = [int]$total[0]; Totals = $totals; Raw = $o }
}
function Find-Row($Report, [int]$Account) { return $Report.Rows | Where-Object { $_[$R.AccountId] -eq "$Account" } | Select-Object -First 1 }

$all = Get-Report
Test-True 'the report runs' $all.Ok
Test-Eq 'every account is listed, also the one with no usage (4 rows)' 4 $all.Rows.Count
Test-Eq 'the total count is 4' 4 $all.Total
$rd = Find-Row $all $accD; $ra = Find-Row $all $accA; $rb = Find-Row $all $accB; $rz = Find-Row $all $accZ
Test-Eq 'the diocese row: kind, customer and diocese name' '1|RPT Diocese|RPT Diocese' ($rd[$R.TenantType] + '|' + $rd[$R.CustomerName] + '|' + $rd[$R.DioceseName])
Test-Eq 'a parish row: kind, customer and its diocese' '2|RPT Parish A|RPT Diocese' ($ra[$R.TenantType] + '|' + $ra[$R.CustomerName] + '|' + $ra[$R.DioceseName])
Test-Eq 'the diocese usage counts the first and the last day and not the day after or before (requests, weighted, in, out)' '3|300|170|130' ($rd[$R.Requests] + '|' + $rd[$R.WeightedTokens] + '|' + $rd[$R.InputTokens] + '|' + $rd[$R.OutputTokens])
Test-Eq 'the diocese FAQ answers and saved tokens' '1|300' ($rd[$R.FaqAnswerCount] + '|' + $rd[$R.SavedTokens])
Test-Eq 'the diocese has one active user' 1 $rd[$R.ActiveUserCount]
Test-Eq 'parish A: requests, weighted tokens and two active users' '2|20|2' ($ra[$R.Requests] + '|' + $ra[$R.WeightedTokens] + '|' + $ra[$R.ActiveUserCount])
Test-Eq 'parish A has two allowed users; parish B counts only the allowed one' '2|1' ($ra[$R.AllowedUserCount] + '|' + $rb[$R.AllowedUserCount])
Test-Eq 'parish B is switched off' '0' $rb[$R.IsEnabled]
Test-Eq 'the account with no usage shows zeros, no users and no last use' '0|0|0|0|NULL' ($rz[$R.Requests] + '|' + $rz[$R.WeightedTokens] + '|' + $rz[$R.ActiveUserCount] + '|' + $rz[$R.FaqAnswerCount] + '|' + $rz[$R.LastUsedAt])
Test-True 'the last use is the latest request of all time (the one on the day after the range)' ($rd[$R.LastUsedAt] -like '2026-03-13 00:00:00*') $rd[$R.LastUsedAt]
Test-Eq 'the thumbs of the range: diocese 2 up, parish A 1 down, parish B none (its rating is out of the range)' '2|0;0|1;0|0' ($rd[$R.ThumbsUp] + '|' + $rd[$R.ThumbsDown] + ';' + $ra[$R.ThumbsUp] + '|' + $ra[$R.ThumbsDown] + ';' + $rb[$R.ThumbsUp] + '|' + $rb[$R.ThumbsDown])
Test-Eq 'no key: HasKey 0, no limit, nothing used' '0|NULL|NULL|0|NULL' ($rz[$R.HasKey] + '|' + $rz[$R.TokenLimit] + '|' + $rz[$R.LimitPeriod] + '|' + $rz[$R.TokensUsed] + '|' + $rz[$R.TokensRemaining])
Test-Eq 'the totals row: customers, enabled, disabled, with usage' '4|3|1|3' ($all.Totals[0..3] -join '|')
Test-Eq 'the totals row: requests, weighted, input, output, FAQ answers, saved' '6|325|185|140|1|300' ($all.Totals[4..9] -join '|')

$withUsage = Get-Report '@UsageFilter = 1'
Test-Eq 'usage 1: the three accounts with usage' 3 $withUsage.Total
$noUsage = Get-Report '@UsageFilter = 2'
Test-Eq 'usage 2: only the account with no usage' "1|$accZ" ("$($noUsage.Total)|" + $noUsage.Rows[0][$R.AccountId])
Test-Eq 'usage 2: customer, enabled, disabled, with usage, requests' '1|1|0|0|0' ($noUsage.Totals[0..4] -join '|')
$disabled = Get-Report '@IsEnabled = 0'
Test-Eq 'IsEnabled 0: only parish B' "1|$accB" ("$($disabled.Total)|" + $disabled.Rows[0][$R.AccountId])
Test-Eq 'IsEnabled 1: three accounts' 3 (Get-Report '@IsEnabled = 1').Total
Test-Eq 'kind 1: only the diocese' "1|$accD" ("$((Get-Report '@TenantType = 1').Total)|" + (Get-Report '@TenantType = 1').Rows[0][$R.AccountId])
Test-Eq 'kind 2: three parishes' 3 (Get-Report '@TenantType = 2').Total
Test-Eq 'a name prefix finds the parish' "1|$accA" ("$((Get-Report '' '2026-03-10' '2026-03-13' 'RPT Parish A').Total)|" + (Get-Report '' '2026-03-10' '2026-03-13' 'RPT Parish A').Rows[0][$R.AccountId])
Test-Eq 'LIKE wildcards in the search text are plain characters (RPT% finds nothing)' 0 (Get-Report '' '2026-03-10' '2026-03-13' 'RPT%').Total
Test-Eq 'a name that is not a prefix finds nothing' 0 (Get-Report '' '2026-03-10' '2026-03-13' 'Parish A').Total

# the default sort is the weighted tokens, highest first, with the account id as the tie-breaker (parish B 5, parish A 20, the diocese 300, Zeta 0)
Test-Eq 'default sort: weighted tokens highest first' "$accD,$accA,$accB,$accZ" (($all.Rows | ForEach-Object { $_[$R.AccountId] }) -join ',')
Test-Eq 'sort by CustomerName ascending' "$accD,$accA,$accB,$accZ" (((Get-Report "@SortBy = N'CustomerName', @SortDescending = 0").Rows | ForEach-Object { $_[$R.AccountId] }) -join ',')
Test-Eq 'sort by CustomerName descending' "$accZ,$accB,$accA,$accD" (((Get-Report "@SortBy = N'CustomerName', @SortDescending = 1").Rows | ForEach-Object { $_[$R.AccountId] }) -join ',')
Test-Eq 'sort by Requests ascending (ties by the account id)' "$accZ,$accB,$accA,$accD" (((Get-Report "@SortBy = N'Requests', @SortDescending = 0").Rows | ForEach-Object { $_[$R.AccountId] }) -join ',')
Test-Eq 'sort by IsEnabled ascending puts the disabled one first' $accB ((Get-Report "@SortBy = N'IsEnabled', @SortDescending = 0").Rows[0][$R.AccountId])
Test-Eq 'sort by LastUsedAt descending: the account that was used last first, the unused one last' "$accD" ((Get-Report "@SortBy = N'LastUsedAt', @SortDescending = 1").Rows[0][$R.AccountId])
$injected = Get-Report "@SortBy = N'CustomerName; DROP TABLE AIAssistant.Setting', @SortDescending = 0"
Test-True 'a sort value that is not on the whitelist is the default sort, not an error' ($injected.Ok -and (($injected.Rows | ForEach-Object { $_[$R.AccountId] }) -join ',') -eq "$accD,$accA,$accB,$accZ")
Test-Eq 'the table the injected text named still exists' 1 (Get-Scalar "SELECT CASE WHEN OBJECT_ID(N'AIAssistant.Setting', N'U') IS NULL THEN 0 ELSE 1 END")

# stable paging: two pages of two rows give the four accounts once each, the total count and the totals do not change
$p1 = Get-Report '@PageNumber = 1, @PageSize = 2'; $p2 = Get-Report '@PageNumber = 2, @PageSize = 2'; $p3 = Get-Report '@PageNumber = 3, @PageSize = 2'
Test-Eq 'paging: page 1 and 2 hold two rows each, page 3 is empty' '2,2,0' ("$($p1.Rows.Count),$($p2.Rows.Count),$($p3.Rows.Count)")
Test-Eq 'paging: the two pages together are the four accounts, none twice' ((@($accD, $accA, $accB, $accZ) | Sort-Object) -join ',') ((@($p1.Rows + $p2.Rows) | ForEach-Object { [int]$_[$R.AccountId] } | Sort-Object) -join ',')
Test-Eq 'paging: the total count is the same on every page' '4,4,4' ("$($p1.Total),$($p2.Total),$($p3.Total)")
Test-Eq 'paging: the totals cover every matching account, not the page' (($all.Totals) -join '|') (($p2.Totals) -join '|')
# a date range with no usage lists every account with zeros
$empty = Get-Report '' '2026-02-01' '2026-02-02'
Test-Eq 'a range with no usage still lists the four accounts, all with 0 requests' '4|0' ("$($empty.Total)|" + (($empty.Rows | ForEach-Object { [int]$_[$R.Requests] } | Measure-Object -Sum).Sum))
Test-Eq 'a range with no usage: the totals say 0 with usage' '4|0' (($empty.Totals[0]) + '|' + $empty.Totals[3])
$null = Invoke-Sql "EXEC AIAssistant.usp_CustomerReport_Manage @ActionId = 1, @DateFrom = '2026-03-13', @DateTo = '2026-03-10';"
Test-True 'a reversed range is refused' ($script:lastCode -ne 0)
$null = Invoke-Sql "EXEC AIAssistant.usp_CustomerReport_Manage @ActionId = 1;"
Test-True 'a missing range is refused' ($script:lastCode -ne 0)
$null = Invoke-Sql "EXEC AIAssistant.usp_CustomerReport_Manage @ActionId = 2, @DateFrom = '2026-03-10', @DateTo = '2026-03-13';"
Test-True 'an unknown ActionId ends in THROW' ($script:lastCode -ne 0)

# ============================ the feedback report
$sum = Get-SummaryRow
Test-Eq 'summary: total ratings, thumbs up, thumbs down in the range (3 ratings of the fixtures, the 2026-03-20 one is out)' '3|2|1' ($sum.Totals[0..2] -join '|')
Test-Eq 'summary: helpful ratio and the ratings with a reason' '.6667|1' ($sum.Totals[3] + '|' + $sum.Totals[4])
Test-Eq 'summary: the thumbs of each portal' 'diocese|2|0;parish|0|1' ((@($sum.Portals) | ForEach-Object { $_ -join '|' }) -join ';')
$parishOnly = Get-SummaryRow ", @PortalCode = 'parish'"
Test-Eq 'summary: the parish portal only' '1|0|1' ($parishOnly.Totals[0..2] -join '|')
$typed = Get-SummaryRow ', @TenantType = 1'
Test-Eq 'summary: the diocese kind only' '2|2|0' ($typed.Totals[0..2] -join '|')
$noMatch = Get-SummaryRow ", @TenantType = 1, @PortalCode = 'parish'"
Test-Eq 'summary: a kind and a portal that disagree match nothing' '0|0|0|NULL' ($noMatch.Totals[0..3] -join '|')
$none = Invoke-Sql "EXEC AIAssistant.usp_Feedback_Manage @ActionId = 1, @DateFrom = '2026-02-01', @DateTo = '2026-02-02';"
Test-Eq 'summary: no rating gives a NULL helpful ratio' '0|0|0|NULL' ((Get-Fields $none)[0][0..3] -join '|')
$null = Invoke-Sql "EXEC AIAssistant.usp_Feedback_Manage @ActionId = 1, @DateFrom = '2026-03-13', @DateTo = '2026-03-10';"
Test-True 'summary: a reversed range is refused' ($script:lastCode -ne 0)

$F = @{ Id = 0; CreatedAt = 1; Rating = 2; Comment = 3; Portal = 4; RoutePath = 5; TenantType = 6; CustomerName = 7; UserName = 8; AnswerSource = 9; FaqEntryId = 10 }
function Get-FeedbackList([string]$Extra = '') {
    $o = Invoke-Sql "EXEC AIAssistant.usp_Feedback_Manage @ActionId = 2, @DateFrom = '2026-03-10', @DateTo = '2026-03-13'$(if ($Extra) { ', ' + $Extra });"
    if ($script:lastCode -ne 0) { return [pscustomobject]@{ Ok = $false; Rows = @(); Total = -1; Raw = $o } }
    $f = Get-Fields $o
    $total = ($f | Where-Object { $_.Count -eq 1 } | Select-Object -First 1)
    return [pscustomobject]@{ Ok = $true; Rows = @($f | Where-Object { $_.Count -eq 11 }); Total = [int]$total[0]; Raw = $o }
}
$list = Get-FeedbackList
Test-Eq 'list: three ratings, newest first' '3|up,down,up' ("$($list.Total)|" + (($list.Rows | ForEach-Object { if ($_[$F.Rating] -eq '2') { 'down' } else { 'up' } }) -join ','))
$downRow = @($list.Rows | Where-Object { $_[$F.Rating] -eq '2' })[0]
Test-Eq 'list: the thumbs down of parish A shows the portal, the customer, the reason, the kind' 'parish|RPT Parish A|wrong page|2' ($downRow[$F.Portal] + '|' + $downRow[$F.CustomerName] + '|' + $downRow[$F.Comment] + '|' + $downRow[$F.TenantType])
Test-Eq 'list: a model answer says source 1 and no FAQ entry; the FAQ answer says source 2 and its entry' "1|NULL;2|$faqActive" (((@($list.Rows | Where-Object { $_[$F.CustomerName] -eq 'RPT Diocese' } | Sort-Object { $_[$F.CreatedAt] }) | ForEach-Object { $_[$F.AnswerSource] + '|' + $_[$F.FaqEntryId] }) -join ';'))
Test-True 'list: no row holds the question or the answer of the chat' (-not (($list.Raw -join ' ') -match 'RPTCHATSECRET'))
Test-Eq 'list: the rating filter' '1' (Get-FeedbackList '@Rating = 2').Total
Test-Eq 'list: with a reason only' '1' (Get-FeedbackList '@WithComment = 1').Total
Test-Eq 'list: without a reason only' '2' (Get-FeedbackList '@WithComment = 0').Total
Test-Eq 'list: the portal filter' '2' (Get-FeedbackList "@PortalCode = 'diocese'").Total
Test-Eq 'list: the customer name prefix' '1' (Get-FeedbackList "@Search = N'RPT Parish'").Total
Test-Eq 'list: sort by the customer name ascending starts with the diocese' 'RPT Diocese' ((Get-FeedbackList "@SortBy = N'CustomerName', @SortDescending = 0").Rows[0][$F.CustomerName])
Test-Eq 'list: sort by the rating descending starts with the thumbs down' '2' ((Get-FeedbackList "@SortBy = N'Rating', @SortDescending = 1").Rows[0][$F.Rating])
$injectedList = Get-FeedbackList "@SortBy = N'Rating; DROP TABLE AIAssistant.Setting'"
Test-True 'list: a sort value that is not on the whitelist is the default sort (newest first)' ($injectedList.Ok -and $injectedList.Rows[0][$F.Id] -eq $list.Rows[0][$F.Id])
$l1 = Get-FeedbackList '@PageNumber = 1, @PageSize = 2'; $l2 = Get-FeedbackList '@PageNumber = 2, @PageSize = 2'
Test-Eq 'list: paging gives 2 then 1 rows and the same total' '2,1,3,3' ("$($l1.Rows.Count),$($l2.Rows.Count),$($l1.Total),$($l2.Total)")
Test-Eq 'list: the pages together are the three ratings once each' 3 (@($l1.Rows + $l2.Rows | ForEach-Object { $_[$F.Id] } | Sort-Object -Unique).Count)

# ============================ the learning counters (usp_Chat_Manage 11 and 13, usp_QuestionStat_Manage 7)
Invoke-Sql @"
DECLARE @c bigint;
INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES ($accD, $u1, N'en', NULL); SET @c = SCOPE_IDENTITY();
INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content, RoutePath, FaqEntryId, QuestionTracked) VALUES
  (@c, 1, N'RPTCHATSECRET learning question', NULL, NULL, 0), (@c, 2, N'RPTCHATSECRET learning answer', NULL, NULL, 1),
  (@c, 1, N'RPTCHATSECRET second question', NULL, NULL, 0), (@c, 2, N'RPTCHATSECRET faq active answer', NULL, $faqActive, 1),
  (@c, 2, N'RPTCHATSECRET faq retired answer', NULL, $faqRetired, 1), (@c, 2, N'RPTCHATSECRET faq draft answer', NULL, $faqDraft, 1);
INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, SampleQuestion, SampleAnswer, AskCount)
VALUES ('diocese', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-1'), N'RPTQ learning question', N'RPTQ learning answer', 1);
"@ | Out-Null
$msgModel = [long](Get-Scalar "SELECT Id FROM AIAssistant.ConversationMessage WHERE Content = N'RPTCHATSECRET learning answer'")
$msgFaq = [long](Get-Scalar "SELECT Id FROM AIAssistant.ConversationMessage WHERE Content = N'RPTCHATSECRET faq active answer'")
$msgRetired = [long](Get-Scalar "SELECT Id FROM AIAssistant.ConversationMessage WHERE Content = N'RPTCHATSECRET faq retired answer'")
$msgDraft = [long](Get-Scalar "SELECT Id FROM AIAssistant.ConversationMessage WHERE Content = N'RPTCHATSECRET faq draft answer'")
$keyHex = Get-Scalar "SELECT CONVERT(char(64), HASHBYTES('SHA2_256', N'rptq-1'), 2)"
function Save-Rating([long]$Message, [int]$User, [int]$Account, [int]$Rating) { return Get-Scalar "EXEC AIAssistant.usp_Chat_Manage @ActionId = 11, @MessageId = $Message, @UserId = $User, @AccountId = $Account, @Rating = $Rating, @Title = N'because';" }
function Add-Stat([int]$Previous, [int]$Rating, $FaqId = $null) {
    $faqArg = if ($null -eq $FaqId) { 'NULL' } else { "$FaqId" }
    $keyArg = "'$keyHex'"
    return Get-Scalar "EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 7, @PortalCode = 'diocese', @Language = 'en', @QuestionKeyHex = $keyArg, @FeedbackFaqId = $faqArg, @PreviousRating = $Previous, @Rating = $Rating;"
}
function Get-StatCounts { return Get-Scalar "SELECT CONCAT(ThumbsUpCount, '|', ThumbsDownCount, '|', HasFeedback) FROM AIAssistant.QuestionStat WHERE QuestionKey = HASHBYTES('SHA2_256', N'rptq-1')" }

Test-Eq 'a new statistic row holds no thumbs' '0|0|0' (Get-StatCounts)
Test-Eq 'saving a thumbs up returns Affected 1 and no previous rating' '1|0' (Save-Rating $msgModel $u1 $accD 1)
$q = Get-Fields (Invoke-Sql "EXEC AIAssistant.usp_Chat_Manage @ActionId = 13, @MessageId = $msgModel, @UserId = $u1, @AccountId = $accD;")
Test-Eq 'ActionId 13 gives the question before the answer, the language, the tracked flag and the first turn' 'RPTCHATSECRET learning question|en|1|1' ($q[0][2] + '|' + $q[0][1] + '|' + $q[0][5] + '|' + $q[0][6])
Test-Eq 'a thumbs up adds one to the up counter and sets HasFeedback' '1|0|1' ((Add-Stat 0 1 | Out-Null), (Get-StatCounts))[1]
Test-Eq 'the same rating again changes nothing (counted once per user per answer)' '1|0|1' ((Add-Stat 1 1 | Out-Null), (Get-StatCounts))[1]
Test-Eq 'changing the rating to a thumbs down returns the previous rating 1' '1|1' (Save-Rating $msgModel $u1 $accD 2)
Test-Eq 'a changed rating moves the count from up to down' '0|1|1' ((Add-Stat 1 2 | Out-Null), (Get-StatCounts))[1]
Test-Eq 'removing the rating returns the previous rating 2' '1|2' (Save-Rating $msgModel $u1 $accD 0)
Test-Eq 'a removed rating takes its count back and clears HasFeedback' '0|0|0' ((Add-Stat 2 0 | Out-Null), (Get-StatCounts))[1]
Test-Eq 'a counter never goes below 0' '0|0|0' ((Add-Stat 2 0 | Out-Null), (Get-StatCounts))[1]
Test-Eq 'another user cannot rate the answer (Affected 0)' '0|0' (Save-Rating $msgModel $u2 $accD 1)
Test-Eq 'another account cannot rate the answer (Affected 0)' '0|0' (Save-Rating $msgModel $u1 $accA 1)
Test-Eq 'ActionId 13 gives no row for another user' 0 (Get-Fields (Invoke-Sql "EXEC AIAssistant.usp_Chat_Manage @ActionId = 13, @MessageId = $msgModel, @UserId = $u2, @AccountId = $accD;")).Count
Test-Eq 'one rating row remains for the answer after the removal: none' 0 (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.MessageFeedback WHERE MessageId = $msgModel")
$noQuestion = Get-Scalar "SELECT TOP (1) m.Id FROM AIAssistant.ConversationMessage AS m INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId WHERE c.AccountId = $accD AND m.Role = 2 AND NOT EXISTS (SELECT 1 FROM AIAssistant.ConversationMessage AS x WHERE x.ConversationId = m.ConversationId AND x.Role = 1 AND x.Id < m.Id)"
Test-Eq 'an answer with no user message before it has no question row (nothing to resolve)' '' $noQuestion
Test-Eq 'the statistic row is never created by a rating (a key with no row changes nothing)' '0|0' ((Get-Scalar "EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 7, @PortalCode = 'diocese', @Language = 'en', @QuestionKeyHex = '$(('0' * 64))', @PreviousRating = 0, @Rating = 1;") -replace '\|\d+$', '')

# the FAQ entry: a thumbs down on an Active entry flags it (Status 3), the entry is never retired, other statuses stay
Test-Eq 'the FAQ entry starts Active with no thumbs and no flag' '2|0|0|NULL' (Get-Scalar "SELECT CONCAT(Status, '|', ThumbsUpCount, '|', ThumbsDownCount, '|', ISNULL(CAST(FeedbackFlaggedAt AS varchar(30)), 'NULL')) FROM AIAssistant.FaqEntry WHERE Id = $faqActive")
$flag = Get-Scalar "EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 7, @FeedbackFaqId = $faqActive, @PreviousRating = 0, @Rating = 2;"
Test-Eq 'a thumbs down on an Active FAQ answer changes only the entry (stat 0, faq 1, flagged 1)' '0|1|1' $flag
$state = Get-Scalar "SELECT CONCAT(Status, '|', ThumbsUpCount, '|', ThumbsDownCount, '|', CASE WHEN FeedbackFlaggedAt IS NULL THEN 0 ELSE 1 END) FROM AIAssistant.FaqEntry WHERE Id = $faqActive"
Test-Eq 'the entry is now Needs Review (3), counted once down and flagged, not retired' '3|0|1|1' $state
$flag2 = Get-Scalar "EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 7, @FeedbackFaqId = $faqActive, @PreviousRating = 2, @Rating = 1;"
Test-Eq 'changing the thumbs down to up moves the entry counts and does not flag again' '0|1|0' $flag2
Test-Eq 'the entry counts: one up, no down, still Needs Review until staff decide' '3|1|0' (Get-Scalar "SELECT CONCAT(Status, '|', ThumbsUpCount, '|', ThumbsDownCount) FROM AIAssistant.FaqEntry WHERE Id = $faqActive")
$null = Get-Scalar "EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 7, @FeedbackFaqId = $faqRetired, @PreviousRating = 0, @Rating = 2;"
Test-Eq 'a thumbs down on a Retired entry keeps it Retired and counts' '4|0|1|0' (Get-Scalar "SELECT CONCAT(Status, '|', ThumbsUpCount, '|', ThumbsDownCount, '|', CASE WHEN FeedbackFlaggedAt IS NULL THEN 0 ELSE 1 END) FROM AIAssistant.FaqEntry WHERE Id = $faqRetired")
$null = Get-Scalar "EXEC AIAssistant.usp_QuestionStat_Manage @ActionId = 7, @FeedbackFaqId = $faqDraft, @PreviousRating = 0, @Rating = 2;"
Test-Eq 'a thumbs down on a Draft entry keeps it Draft and counts' '1|0|1|0' (Get-Scalar "SELECT CONCAT(Status, '|', ThumbsUpCount, '|', ThumbsDownCount, '|', CASE WHEN FeedbackFlaggedAt IS NULL THEN 0 ELSE 1 END) FROM AIAssistant.FaqEntry WHERE Id = $faqDraft")
# the flagged entry and the learned question now show in the summary (the two counters are the current state, so the test reads the difference from the baseline)
$after = Get-SummaryRow
Test-Eq 'summary: one more flagged FAQ entry than at the start (the flag stays until staff decide)' ($baseFlagged + 1) ([int]$after.Totals[6])

# ============================ the candidate rules of the automatic FAQ job (the text of QueryText.AIQuestionAutoLearnCandidates)
$candidateSql = Get-CandidateQuery
Test-True 'the candidate query text was read from QueryText.cs and holds both branches' (($candidateSql -match 'UNION ALL') -and ($candidateSql -match '@MinThumbsUp') -and ($candidateSql -match '@MinAskCount'))
Invoke-Sql @"
INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, SampleQuestion, SampleAnswer, AskCount, ThumbsUpCount, ThumbsDownCount, HasFeedback) VALUES
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-11'), N'RPTQ c1 asked often, no thumbs', N'a', 5, 0, 0, 0),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-12'), N'RPTQ c2 asked often, more down', N'a', 5, 1, 3, 1),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-13'), N'RPTQ c3 asked once, two up', N'a', 1, 2, 0, 1),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-14'), N'RPTQ c4 asked once, two up two down', N'a', 1, 2, 2, 1),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-15'), N'RPTQ c5 asked often, equal thumbs', N'a', 5, 2, 2, 1),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-16'), N'RPTQ c6 asked once, one up', N'a', 1, 1, 0, 1),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-17'), N'RPTQ c7 asked once, three up one down', N'a', 1, 3, 1, 1),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-18'), N'RPTQ c8 asked often, one up one down', N'a', 5, 1, 1, 1),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-9'), N'RPTQ c9 already a FAQ entry', N'a', 5, 0, 0, 0),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-19'), N'RPTQ c10 two up but dismissed', N'a', 1, 2, 0, 1),
  ('parish', NULL, 'en', HASHBYTES('SHA2_256', N'rptq-20'), N'RPTQ c11 asked often, no sample answer', NULL, 5, 0, 0, 0);
UPDATE AIAssistant.QuestionStat SET IsDismissed = 1 WHERE QuestionKey = HASHBYTES('SHA2_256', N'rptq-19');
"@ | Out-Null
$cand = Get-Fields (Invoke-Sql ("DECLARE @BatchSize int = 1000, @MinAskCount bigint = 3, @MinThumbsUp bigint = 2;`r`n" + $candidateSql))
$mine = @($cand | Where-Object { $_.Count -ge 5 -and $_[4] -like 'RPTQ c*' } | ForEach-Object { ($_[4] -split ' ')[1] } | Sort-Object { [int]($_ -replace 'c', '') })
Test-Eq 'candidates: asked often with thumbs down not above up (c1, c5, c8), or two up that outnumber the down (c3, c7); never more down than up, never already a FAQ entry, never dismissed' 'c1,c3,c5,c7,c8' ($mine -join ',')
$candHigh = Get-Fields (Invoke-Sql ("DECLARE @BatchSize int = 1000, @MinAskCount bigint = 3, @MinThumbsUp bigint = 3;`r`n" + $candidateSql))
Test-Eq 'candidates: with three thumbs up required only c7 and the asked-often ones stay' 'c1,c5,c7,c8' ((@($candHigh | Where-Object { $_.Count -ge 5 -and $_[4] -like 'RPTQ c*' } | ForEach-Object { ($_[4] -split ' ')[1] } | Sort-Object { [int]($_ -replace 'c', '') })) -join ',')
Test-Eq 'candidates: the rows carry the thumbs counters (the two columns after FaqHitCount)' '2|0' ((@($cand | Where-Object { $_.Count -ge 11 -and $_[4] -like 'RPTQ c3*' })[0])[9] + '|' + (@($cand | Where-Object { $_.Count -ge 11 -and $_[4] -like 'RPTQ c3*' })[0])[10])
$cand1 = Get-Fields (Invoke-Sql ("DECLARE @BatchSize int = 1, @MinAskCount bigint = 3, @MinThumbsUp bigint = 2;`r`n" + $candidateSql))
Test-Eq 'candidates: the batch size bounds the read' 1 $cand1.Count
# the question list of the feedback report
$QC = @{ Id = 0; Portal = 1; RoutePath = 2; Language = 3; SampleQuestion = 4; SampleAnswer = 5; AskCount = 6; ThumbsUpCount = 7; ThumbsDownCount = 8; Status = 9; PromotedFaqId = 10; LastAskedAt = 11 }
function Get-QuestionList([string]$Extra = '') {
    $o = Invoke-Sql "EXEC AIAssistant.usp_Feedback_Manage @ActionId = 3, @Search = N'RPTQ c'$(if ($Extra) { ', ' + $Extra });"
    if ($script:lastCode -ne 0) { return [pscustomobject]@{ Ok = $false; Rows = @(); Total = -1; Raw = $o } }
    $f = Get-Fields $o
    return [pscustomobject]@{ Ok = $true; Rows = @($f | Where-Object { $_.Count -eq 12 }); Total = [int]($f | Where-Object { $_.Count -eq 1 } | Select-Object -First 1)[0]; Raw = $o }
}
$ql = Get-QuestionList
Test-Eq 'question list: only rows with a thumb (c1, c9, c11 hold none): 8 rows of the fixtures' 8 $ql.Total
Test-Eq 'question list: Blocked (more down than up) holds c2 only, Waiting the others, Learned none yet' '1|7|0' ("$((Get-QuestionList '@Status = 2').Total)|$((Get-QuestionList '@Status = 3').Total)|$((Get-QuestionList '@Status = 1').Total)")
Test-Eq 'question list: the status of c2 is 2 (Blocked) and of c3 is 3 (Waiting)' '2|3' ((@($ql.Rows | Where-Object { $_[$QC.SampleQuestion] -like 'RPTQ c2*' })[0][$QC.Status]) + '|' + (@($ql.Rows | Where-Object { $_[$QC.SampleQuestion] -like 'RPTQ c3*' })[0][$QC.Status]))
Test-Eq 'question list: sort by thumbs down, highest first, starts with c2 (3 down)' 'RPTQ c2' ((Get-QuestionList "@SortBy = N'ThumbsDownCount', @SortDescending = 1").Rows[0][$QC.SampleQuestion] -replace '^(RPTQ c\d+).*$', '$1')
Test-Eq 'question list: sort by thumbs up, highest first, starts with c7 (3 up)' 'RPTQ c7' ((Get-QuestionList "@SortBy = N'ThumbsUpCount', @SortDescending = 1").Rows[0][$QC.SampleQuestion] -replace '^(RPTQ c\d+).*$', '$1')
Test-True 'question list: a sort value that is not on the whitelist is the default sort' (Get-QuestionList "@SortBy = N'SampleAnswer; DROP TABLE AIAssistant.Setting'").Ok
Test-Eq 'question list: the portal filter' 0 (Get-QuestionList "@PortalCode = 'diocese'").Total
Test-Eq 'question list: paging' '3,8' ("$((Get-QuestionList '@PageSize = 3').Rows.Count),$((Get-QuestionList '@PageSize = 3').Total)")
Test-True 'question list: it returns the screened sample texts of the statistic and the chat text never' (-not (($ql.Raw -join ' ') -match 'RPTCHATSECRET'))
# a promoted question is Learned
Invoke-Sql "UPDATE AIAssistant.QuestionStat SET PromotedFaqId = (SELECT Id FROM AIAssistant.FaqEntry WHERE QuestionText = N'RPTQ promoted entry') WHERE QuestionKey = HASHBYTES('SHA2_256', N'rptq-13');" | Out-Null
Test-Eq 'question list: a promoted question is Learned (status 1)' '1|1' ("$((Get-QuestionList '@Status = 1').Total)|" + (Get-QuestionList '@Status = 1').Rows[0][$QC.Status])
$afterLearn = Get-SummaryRow
Test-Eq 'summary: one more learned question that holds a thumbs up than at the start' ($baseLearned + 1) ([int]$afterLearn.Totals[5])

# ============================ retention leaves the counters alone
Invoke-Sql @"
UPDATE AIAssistant.QuestionStat SET SampleSetAt = DATEADD(DAY, -400, SYSUTCDATETIME()) WHERE QuestionKey = HASHBYTES('SHA2_256', N'rptq-17');
UPDATE AIAssistant.ConversationMessage SET CreatedAt = DATEADD(DAY, -400, SYSUTCDATETIME()) WHERE Content = N'RPTCHATSECRET answer four';
"@ | Out-Null
$null = Get-Scalar "EXEC AIAssistant.usp_Retention_Manage @ActionId = 4;"
Test-Eq 'retention clears the sample text of an old statistic and keeps its thumbs counters' 'NULL|3|1' (Get-Scalar "SELECT CONCAT(ISNULL(SampleQuestion, 'NULL'), '|', ThumbsUpCount, '|', ThumbsDownCount) FROM AIAssistant.QuestionStat WHERE QuestionKey = HASHBYTES('SHA2_256', N'rptq-17')")
$msgFour = [long](Get-Scalar "SELECT Id FROM AIAssistant.ConversationMessage WHERE Content = N'RPTCHATSECRET answer four'")
$ratingBefore = [int](Get-Scalar "SELECT COUNT(1) FROM AIAssistant.MessageFeedback WHERE MessageId = $msgFour")
$null = Get-Scalar "EXEC AIAssistant.usp_Retention_Manage @ActionId = 1;"
Test-Eq 'the old message is gone after the retention job' 0 (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.ConversationMessage WHERE Id = $msgFour")
Test-Eq 'its rating went with the message (1 before, 0 after)' '1|0' ("$ratingBefore|" + (Get-Scalar "SELECT COUNT(1) FROM AIAssistant.MessageFeedback WHERE MessageId = $msgFour"))
Test-Eq 'the counters of the statistics are untouched by the chat text retention' '3|1' (Get-Scalar "SELECT CONCAT(ThumbsUpCount, '|', ThumbsDownCount) FROM AIAssistant.QuestionStat WHERE QuestionKey = HASHBYTES('SHA2_256', N'rptq-17')")

# ============================ speed: the explain of the customer report at volume is db-plan-reports.sql; here only that the reports answer
Clear-Fixtures
Test-Eq 'the fixtures are removed' 0 (Get-Scalar "SELECT COUNT(1) FROM dbo.Diocese WHERE Name = N'RPT Diocese'")
Remove-Item -Path $tmp -ErrorAction SilentlyContinue
if ($fail -gt 0) { Write-Host "$fail check(s) FAILED"; exit 1 } else { Write-Host 'All checks passed'; exit 0 }
