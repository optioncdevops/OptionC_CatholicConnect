<#
.SYNOPSIS
    Checks, applies and verifies the AIAssistant SQL scripts (Source/Database/AIAssistant, 001 to the last) on a SQL Server database.

.DESCRIPTION
    Three modes:
      Check   (default) read only. Connects, shows who you are and what you may do, checks the tables the AI scripts read, shows the AIAssistant objects
              already there and the Acutis menu rows 18 to 31 (so you can see whether an old version of the AI menu script (013 of the earlier history, 025 now) was ever applied), and says whether it is safe to apply.
      Apply   runs Check, asks you to type APPLY, then runs every script in number order (001 .. last) with sqlcmd and stops at the first error, then runs
              them a second time (all scripts are re-runnable; skip with -SkipSecondRun), then runs Verify.
      Verify  read only. Compares the database with what the scripts must have created (tables, procedures, triggers, seed rows, menu rows, new columns) and prints a CONFIRMATION block.

    The login and the password are asked in YOUR terminal (the password is not echoed, not written to any file, not printed). Set SQLCMDPASSWORD yourself to skip the prompt.
    The result of every run is also written to a text file (default: your temp folder) that you can send as the confirmation. The script never reads user secrets.

.PARAMETER Server    SQL Server instance. Default: 192.168.1.7\MSSQL2022 (the shared development server).
.PARAMETER Database  Database. Default: optionccom_parish.
.PARAMETER User      SQL login (asked when missing).
.PARAMETER FromNumber  Apply: run only the scripts numbered FromNumber and higher (for example 20 to run only 020 and later). Default 1 = every script.
.PARAMETER WindowsAuth  Use the Windows sign-in of this machine (-E) instead of a SQL login; for a local SQL Server.
.PARAMETER Mode      Check | Apply | Verify.
.PARAMETER SkipSecondRun  Apply: run each script once only.
.PARAMETER Yes       Apply: do not ask to type APPLY (for a scripted run; the Check must still pass).
.PARAMETER ResultFile  Where the result text is written.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Apply-AIAssistantScripts.ps1 -Mode Check
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Apply-AIAssistantScripts.ps1 -Mode Apply
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Apply-AIAssistantScripts.ps1 -Mode Verify
#>
[CmdletBinding()]
param(
    [string]$Server = '192.168.1.7\MSSQL2022',
    [string]$Database = 'optionccom_parish',
    [string]$User,
    [switch]$WindowsAuth,
    [int]$FromNumber = 1,
    [ValidateSet('Check', 'Apply', 'Verify')][string]$Mode = 'Check',
    [switch]$SkipSecondRun,
    [switch]$Yes,
    [string]$ResultFile
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$sqlDir = Join-Path $repoRoot 'Source\Database\AIAssistant'
if (-not $ResultFile) { $ResultFile = Join-Path $env:TEMP ('AIAssistant-apply-{0}-{1}.txt' -f $Mode.ToLowerInvariant(), (Get-Date -Format 'yyyyMMdd-HHmmss')) }

# What a complete installation must contain (taken from the scratch database where every script was proved).
$expectedTables = 39   # the retired Message table is dropped by script 026; MessageFeedback (script 006) holds the thumbs up and down; SecurityEvent (script 029) holds the refused chat messages
$expectedProcedures = 46   # script 032 adds usp_CustomerReport_Manage and usp_Feedback_Manage
$expectedTriggers = 3
$expectedProcedureNames = @(
    'usp_Access_Resolve', 'usp_Access_ResolveAccount', 'usp_ApiCredential_Manage', 'usp_ApiCredentialLimit_Apply', 'usp_ApiCredentialModel_Apply', 'usp_Chat_Manage', 'usp_CustomerKey_Add', 'usp_Faq_Lookup', 'usp_Faq_Manage',
    'usp_Guardrail_Manage', 'usp_Knowledge_Freshness', 'usp_Knowledge_Manage', 'usp_Knowledge_RenderPacks', 'usp_Model_Manage',
    'usp_Provider_Manage', 'usp_QuestionStat_Manage', 'usp_Retention_Manage', 'usp_SettingOverride_Manage', 'usp_StaffAccess_Check', 'usp_TenantAccount_Manage', 'usp_TenantUser_Manage',
    'usp_TokenBudget_Manage', 'usp_TokenWeight_Manage', 'usp_Usage_Manage',
    # script 029: the security events of the chat and the AI Security report
    'usp_SecurityEvent_Manage',
    # scripts 021 to 023: the data tools of the chat (13 tools, the right check and the audit)
    'usp_DataTool_Rights', 'usp_DataToolAudit_Manage', 'usp_DataTool_DioceseGetBishopMessage', 'usp_DataTool_DioceseGetDioceseOverview', 'usp_DataTool_DioceseGetRecentAnnouncements', 'usp_DataTool_DioceseGetBirthdays',
    'usp_DataTool_DioceseFindParish', 'usp_DataTool_DioceseGetUpcomingEvents', 'usp_DataTool_ParishGetPastorMessage', 'usp_DataTool_ParishGetParishOverview', 'usp_DataTool_ParishGetMemberBirthdays',
    'usp_DataTool_ParishGetRecentAnnouncements', 'usp_DataTool_ParishGetUpcomingEvents', 'usp_DataTool_ParishGetMassSchedule', 'usp_DataTool_ParishGetStaffList', 'usp_DataTool_ParishGetFamilyStatistics', 'usp_DataTool_ParishGetMemberStatistics',
    # script 024: the changes the chat proposes and the user approves (the pending-action store and the write-right read)
    'usp_PendingAction_Manage', 'usp_Action_Rights')
# Tables the AI scripts read (2.Script must have created them).
$prerequisites = @('dbo.UserDetails', 'dbo.Role', 'dbo.Diocese', 'dbo.Parish', 'dbo.Congregation', 'dbo.CongregationProvince', 'Seminary.Seminary',
    'ParishAcutis.UserDetails', 'ParishAcutis.ModuleFeature', 'ParishAcutis.ModuleRight', 'ParishAcutis.Role', 'Diocese.ModuleFeature', 'Parish.ModuleFeature',
    # read by the data tools (scripts 021 to 023)
    'dbo.UserRole', 'dbo.Vicariate', 'dbo.State', 'dbo.Announcement', 'dbo.AnnouncementAudience', 'dbo.ChurchEvent', 'dbo.ChurchEventRole', 'dbo.ChurchEventParish', 'dbo.ReligiousPerson', 'Diocese.ModuleRight', 'Parish.ModuleRight',
    'Diocese.BishopMessage', 'Diocese.Person', 'Diocese.Staff', 'Parish.Member', 'Parish.Family', 'Parish.Staff', 'Parish.PastorMessage', 'Parish.MassSchedule')
# The Acutis menu rows scripts 025, 030 and 033 create (id -> route; 19 is the group; 29 is the AI Security page of script 030; 30 and 31 are the AI Customer Report and AI Feedback pages of script 033).
$menuExpected = @{ 19 = ''; 20 = '/ai-customers'; 21 = '/ai-usage'; 22 = '/ai-keys'; 24 = '/ai-knowledge'; 25 = '/ai-rules'; 26 = '/ai-faq'; 27 = '/ai-settings'; 28 = '/ai-providers'; 29 = '/ai-security'; 30 = '/ai-customer-report'; 31 = '/ai-feedback' }
# an earlier build put the AI Providers & Models page on id 23 (the Institutions id): script 025 moves it to 28, so it is not a blocking conflict
$menuLegacy = @{ 23 = '/ai-providers' }

$authArgs = @()
$script:lines = New-Object System.Collections.Generic.List[string]
$script:failed = 0
$script:blocking = 0

function Write-AiLine([string]$Text) { Write-Host $Text; $script:lines.Add($Text) }
function Write-AiResult([string]$Status, [string]$Text) {
    if ($Status -eq 'FAIL') { $script:failed++ }
    Write-AiLine ('  [{0}] {1}' -f $Status, $Text)
}

function Invoke-AiSql([string]$Query) {
    $out = & sqlcmd -S $Server @authArgs -d $Database -C -b -h -1 -W -s '|' -l 20 -Q $Query 2>&1
    if ($LASTEXITCODE -ne 0) { throw ('sqlcmd failed: ' + (($out | Out-String).Trim())) }
    return @($out | ForEach-Object { "$_".Trim() } | Where-Object { $_ -ne '' })
}

function Get-AiScalar([string]$Query) { return (Invoke-AiSql ("SET NOCOUNT ON; " + $Query) | Select-Object -First 1) }

function Invoke-AiCheck {
    Write-AiLine ''
    Write-AiLine '== CHECK (read only) =='
    $who = (Invoke-AiSql "SET NOCOUNT ON; SELECT @@SERVERNAME, DB_NAME(), SUSER_SNAME(), IS_MEMBER('db_owner'), IS_SRVROLEMEMBER('sysadmin'), HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE TABLE'), HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'ALTER ANY SCHEMA'), HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE PROCEDURE')" | Select-Object -First 1).Split('|')
    Write-AiLine ('  Connected: server {0}, database {1}, login {2}' -f $who[0], $who[1], $who[2])
    $canCreate = ($who[5] -eq '1' -and $who[6] -eq '1' -and $who[7] -eq '1') -or $who[3] -eq '1' -or $who[4] -eq '1'
    if ($canCreate) { Write-AiResult 'PASS' 'the login may create schemas, tables and procedures here' } else { Write-AiResult 'FAIL' 'the login lacks permission to create a schema, tables or procedures (ask for db_owner or ddl_admin on this database)'; $script:blocking++ }

    $missing = @(Invoke-AiSql ("SET NOCOUNT ON; SELECT v.n FROM (VALUES " + (($prerequisites | ForEach-Object { "(N'$_')" }) -join ',') + ") AS v(n) WHERE OBJECT_ID(v.n, N'U') IS NULL"))
    if ($missing.Count -eq 0) { Write-AiResult 'PASS' ('all {0} tables the AI scripts read exist' -f $prerequisites.Count) }
    else { Write-AiResult 'FAIL' ('missing tables (apply Source/Database/2.Script first; 460_dbo_Congregation and 614_Seminary_Setup are needed): ' + ($missing -join ', ')); $script:blocking++ }

    $noSelect = @(Invoke-AiSql "SET NOCOUNT ON; SELECT v.n FROM (VALUES (N'Diocese.ModuleFeature'), (N'Parish.ModuleFeature')) AS v(n) WHERE OBJECT_ID(v.n, N'U') IS NOT NULL AND ISNULL(HAS_PERMS_BY_NAME(v.n, N'OBJECT', N'SELECT'), 0) = 0")
    if ($noSelect.Count -eq 0) { Write-AiResult 'PASS' 'the login can read Diocese.ModuleFeature and Parish.ModuleFeature (the knowledge freshness view needs it)' } else { Write-AiResult 'FAIL' ('no SELECT on: ' + ($noSelect -join ', ')) }

    $state = (Get-AiScalar "SELECT CASE WHEN SCHEMA_ID(N'AIAssistant') IS NULL THEN '0|0|0' ELSE CONCAT('1|', (SELECT COUNT(*) FROM sys.tables WHERE schema_id = SCHEMA_ID(N'AIAssistant')), '|', (SELECT COUNT(*) FROM sys.procedures WHERE schema_id = SCHEMA_ID(N'AIAssistant'))) END").Split('|')
    if ($state[0] -eq '0') { Write-AiLine '  AIAssistant schema: not there yet (a first installation).' }
    else { Write-AiLine ('  AIAssistant schema: already there with {0} tables and {1} procedures (the scripts are re-runnable: running them again completes or refreshes it).' -f $state[1], $state[2]) }

    Write-AiLine '  Acutis menu rows 18 to 31 now (Id | ParentId | Title | Route):'
    $rows = @(Invoke-AiSql "SET NOCOUNT ON; SELECT Id, ISNULL(ParentId, 0), Title, ISNULL(RoutePath, N'') FROM ParishAcutis.ModuleFeature WHERE Id BETWEEN 18 AND 31 ORDER BY Id")
    foreach ($r in $rows) { Write-AiLine ('    ' + $r) }
    $byId = @{}
    foreach ($r in $rows) { $p = $r.Split('|'); $byId[[int]$p[0]] = @{ Title = $p[2]; Route = $p[3] } }
    $aiRoutes = @($menuExpected.Values | Where-Object { $_ -ne '' })
    $oldIds = @()
    foreach ($id in $byId.Keys) { if ($aiRoutes -contains $byId[$id].Route -and -not ($menuExpected.Contains($id) -and $menuExpected[$id] -eq $byId[$id].Route) -and -not ($menuLegacy.Contains($id) -and $menuLegacy[$id] -eq $byId[$id].Route)) { $oldIds += $id } }
    foreach ($id in $menuLegacy.Keys) { if ($byId.ContainsKey($id) -and $byId[$id].Route -eq $menuLegacy[$id]) { Write-AiLine ('  Note: the AI Providers & Models page is on id ' + $id + ' (the Institutions id); script 025 moves it, with its rights, to id 28.') } }
    if ($byId.ContainsKey(18) -and $byId[18].Title -eq 'AI Integration') { $oldIds += 18 }
    if ($oldIds.Count -gt 0) { Write-AiResult 'FAIL' ('an OLD version of the AI menu script (013 of the earlier history) was applied here (AI menu rows at ids ' + ($oldIds -join ', ') + '). Stop: restore it from the committed text and move the ids with a new script before anything else.'); $script:blocking++ }
    else {
        $conflict = @(); foreach ($id in $menuExpected.Keys) { if ($byId.ContainsKey($id)) { $isAi = ($menuExpected[$id] -eq $byId[$id].Route) -and (($id -ne 19) -or $byId[$id].Title -eq 'AI Integration'); if (-not $isAi) { $conflict += $id } } }
        if ($conflict.Count -gt 0) { Write-AiResult 'FAIL' ('menu ids ' + ($conflict -join ', ') + ' are already used by another menu (script 025, 030 or 033 would stop). Pick other ids first.'); $script:blocking++ }
        else { Write-AiResult 'PASS' 'no id conflict: menu ids 19 to 22 and 24 to 31 are free or already the AI rows (the AI page of an earlier build on id 23 is moved to 28 by script 025)' }
    }
    if ($script:blocking -eq 0) { Write-AiLine '  CHECK RESULT: safe to apply.' } else { Write-AiLine ('  CHECK RESULT: NOT safe to apply ({0} blocking problem(s)).' -f $script:blocking) }
}

function Invoke-AiVerify {
    Write-AiLine ''
    Write-AiLine '== CONFIRMATION (what is in the database now) =='
    $c = (Get-AiScalar "SELECT CONCAT((SELECT COUNT(*) FROM sys.tables WHERE schema_id = SCHEMA_ID(N'AIAssistant')), '|', (SELECT COUNT(*) FROM sys.procedures WHERE schema_id = SCHEMA_ID(N'AIAssistant')), '|', (SELECT COUNT(*) FROM sys.triggers AS t INNER JOIN sys.tables AS tb ON tb.object_id = t.parent_id WHERE tb.schema_id = SCHEMA_ID(N'AIAssistant')))")
    $n = $c.Split('|')
    if ([int]$n[0] -eq $expectedTables) { Write-AiResult 'PASS' ('{0} tables in schema AIAssistant' -f $n[0]) } else { Write-AiResult 'FAIL' ('{0} tables, expected {1}' -f $n[0], $expectedTables) }
    if ([int]$n[1] -eq $expectedProcedures) { Write-AiResult 'PASS' ('{0} stored procedures' -f $n[1]) } else { Write-AiResult 'FAIL' ('{0} procedures, expected {1}' -f $n[1], $expectedProcedures) }
    if ([int]$n[2] -eq $expectedTriggers) { Write-AiResult 'PASS' ('{0} triggers (the guardrail protection)' -f $n[2]) } else { Write-AiResult 'FAIL' ('{0} triggers, expected {1}' -f $n[2], $expectedTriggers) }
    $have = @(Invoke-AiSql "SET NOCOUNT ON; SELECT name FROM sys.procedures WHERE schema_id = SCHEMA_ID(N'AIAssistant')")
    $lack = @($expectedProcedureNames | Where-Object { $have -notcontains $_ })
    if ($lack.Count -eq 0) { Write-AiResult 'PASS' 'every expected procedure name exists' } else { Write-AiResult 'FAIL' ('missing procedures: ' + ($lack -join ', ')) }

    $seed = (Get-AiScalar "SELECT CONCAT((SELECT COUNT(*) FROM AIAssistant.GuardrailRule WHERE IsLocked = 1), '|', (SELECT COUNT(*) FROM AIAssistant.Provider), '|', (SELECT COUNT(*) FROM AIAssistant.Model), '|', (SELECT COUNT(*) FROM AIAssistant.Setting), '|', (SELECT COUNT(*) FROM AIAssistant.KnowledgePortal), '|', (SELECT COUNT(*) FROM AIAssistant.Setting WHERE SettingKey = N'QuestionStatSingletonPurgeDays'), '|', (SELECT COUNT(*) FROM AIAssistant.Setting WHERE SettingKey = N'SecurityEventRetentionDays'))").Split('|')
    if ([int]$seed[0] -eq 9) { Write-AiResult 'PASS' '9 locked guardrail rules' } else { Write-AiResult 'FAIL' ('{0} locked rules, expected 9' -f $seed[0]) }
    if ([int]$seed[1] -ge 6) { Write-AiResult 'PASS' ('{0} providers (Anthropic, OpenAI, Gemini, OpenAI Compatible, xAI Grok, Groq)' -f $seed[1]) } else { Write-AiResult 'FAIL' ('{0} providers, expected at least 6' -f $seed[1]) }
    if ([int]$seed[2] -ge 17) { Write-AiResult 'PASS' ('{0} models (the 3 Claude models and the 14 default models seeded by script 002)' -f $seed[2]) } else { Write-AiResult 'FAIL' ('{0} models, expected at least 17 (script 072 seeds the default models)' -f $seed[2]) }
    if ([int]$seed[3] -ge 9 -and [int]$seed[5] -eq 1 -and [int]$seed[6] -eq 1) { Write-AiResult 'PASS' ('{0} settings (including QuestionStatSingletonPurgeDays and SecurityEventRetentionDays)' -f $seed[3]) } else { Write-AiResult 'FAIL' ('{0} settings, QuestionStatSingletonPurgeDays rows {1}, SecurityEventRetentionDays rows {2} (script 029)' -f $seed[3], $seed[5], $seed[6]) }
    if ([int]$seed[4] -ge 2) { Write-AiResult 'PASS' ('{0} knowledge portals (diocese and parish active)' -f $seed[4]) } else { Write-AiResult 'FAIL' ('{0} knowledge portals' -f $seed[4]) }

    $cols = (Get-AiScalar "SELECT CONCAT(CASE WHEN COL_LENGTH(N'AIAssistant.AssistantRequest', N'Source') IS NULL THEN 0 ELSE 1 END, '|', CASE WHEN COL_LENGTH(N'AIAssistant.AssistantRequest', N'SavedTokens') IS NULL THEN 0 ELSE 1 END, '|', CASE WHEN OBJECT_ID(N'AIAssistant.FaqEntry', N'U') IS NULL THEN 0 ELSE 1 END, '|', CASE WHEN OBJECT_ID(N'AIAssistant.QuestionStat', N'U') IS NULL THEN 0 ELSE 1 END)").Split('|')
    if (($cols -join '') -eq '1111') { Write-AiResult 'PASS' 'FAQ tables and the AssistantRequest.Source / SavedTokens columns exist' } else { Write-AiResult 'FAIL' ('FAQ objects incomplete (Source, SavedTokens, FaqEntry, QuestionStat flags: ' + ($cols -join ',') + ')') }

    $mod = (Get-AiScalar "SELECT CONCAT(CASE WHEN COL_LENGTH(N'AIAssistant.Model', N'SizeTier') IS NULL THEN 0 ELSE 1 END, '|', CASE WHEN OBJECT_ID(N'AIAssistant.TenantAiAccountModel', N'U') IS NULL THEN 0 ELSE 1 END, '|', CASE WHEN OBJECT_ID(N'AIAssistant.fn_AccountModel_AllowedAll') IS NULL THEN 0 ELSE 1 END, '|', (SELECT COUNT(*) FROM AIAssistant.Provider WHERE Code IN (N'xai', N'groq') AND HasAdapter = 1), '|', (SELECT COUNT(*) FROM AIAssistant.Provider WHERE Kind IN (1, 2, 3, 4) AND HasAdapter = 0))").Split('|')
    if (($mod[0] + $mod[1] + $mod[2]) -eq '111' -and $mod[3] -eq '2') { Write-AiResult 'PASS' 'model size (SizeTier), the per-customer model table, the allowed-model function (fn_AccountModel_AllowedAll) and the xAI Grok / Groq providers exist' } else { Write-AiResult 'FAIL' ('model objects incomplete (SizeTier, TenantAiAccountModel, fn_AccountModel_AllowedAll, xai+groq with adapter: ' + ($mod[0..3] -join ',') + ')') }
    if ([int]$mod[4] -eq 0) { Write-AiResult 'PASS' 'every provider kind has an adapter' } else { Write-AiResult 'FAIL' ('{0} provider row(s) still marked HasAdapter = 0' -f $mod[4]) }

    # script 031: the thumbs feed the question statistics (counters on QuestionStat and FaqEntry, the answer-to-FAQ link on ConversationMessage); script 032: the rating date index
    $learn = (Get-AiScalar "SELECT CONCAT((SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.QuestionStat') AND name IN (N'ThumbsUpCount', N'ThumbsDownCount', N'HasFeedback')), '|', (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.FaqEntry') AND name IN (N'ThumbsUpCount', N'ThumbsDownCount', N'FeedbackFlaggedAt')), '|', (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'AIAssistant.ConversationMessage') AND name IN (N'RoutePath', N'FaqEntryId', N'QuestionTracked')), '|', (SELECT COUNT(*) FROM sys.indexes WHERE name = N'IX_MessageFeedback_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.MessageFeedback')))").Split('|')
    if (($learn -join '') -eq '3331') { Write-AiResult 'PASS' 'feedback learning (script 031) and the report index (script 032): the thumbs counters, the answer link and IX_MessageFeedback_CreatedAt exist' } else { Write-AiResult 'FAIL' ('feedback learning objects incomplete (QuestionStat columns, FaqEntry columns, ConversationMessage columns, index: ' + ($learn -join ',') + ')') }

    $keys = (Get-AiScalar "SELECT CONCAT(CASE WHEN OBJECT_ID(N'AIAssistant.TenantAiAccountKey', N'U') IS NULL THEN 0 ELSE 1 END, '|', (SELECT COUNT(*) FROM sys.objects WHERE schema_id = SCHEMA_ID(N'AIAssistant') AND type = 'IF' AND name IN (N'fn_AccountKey_Usable', N'fn_AccountModel_AllowedAll', N'fn_AccountKey_List')))").Split('|')
    if ($keys[0] -eq '1' -and $keys[1] -eq '3') { Write-AiResult 'PASS' 'many keys per customer: the account key table and its 3 functions exist' } else { Write-AiResult 'FAIL' ('account key objects incomplete (TenantAiAccountKey ' + $keys[0] + ', functions ' + $keys[1] + ' of 3)') }

    # script 026 drops what the earlier design left behind: none of these may exist any more
    $retired = (Get-AiScalar "SELECT COUNT(*) FROM (VALUES (N'AIAssistant.ModelPrice'), (N'AIAssistant.usp_ModelPrice_Manage'), (N'AIAssistant.Message'), (N'AIAssistant.fn_AccountModel_Allowed')) AS v(n) WHERE OBJECT_ID(v.n) IS NOT NULL")
    if ([int]$retired -eq 0) { Write-AiResult 'PASS' 'the retired objects are gone (ModelPrice, usp_ModelPrice_Manage, Message, fn_AccountModel_Allowed)' } else { Write-AiResult 'FAIL' ('{0} retired object(s) still exist: apply script 026' -f $retired) }

    $menu = @(Invoke-AiSql "SET NOCOUNT ON; SELECT Id, ISNULL(RoutePath, N'') FROM ParishAcutis.ModuleFeature WHERE Id BETWEEN 19 AND 31 ORDER BY Id")
    $menuBad = @(); foreach ($id in ($menuExpected.Keys | Sort-Object)) { $hit = $menu | Where-Object { $_ -like ("$id|*") }; if (-not $hit -or ($hit.Split('|')[1] -ne $menuExpected[$id])) { $menuBad += $id } }
    if ($menuBad.Count -eq 0) { Write-AiResult 'PASS' 'Acutis menu rows 19 (AI Integration group), 20 to 22, 24 to 28, 29 (AI Security), 30 (AI Customer Report) and 31 (AI Feedback) exist with the right routes' } else { Write-AiResult 'FAIL' ('menu rows wrong or missing: ' + ($menuBad -join ', ')) }

    # script 027: every ACTIVE-CUSTOMER diocese and parish (CustomersType 1) is an AI customer (active by default); one made or changed to active later is added by running 027 again
    $noAccount = (Get-AiScalar "SELECT (SELECT COUNT(1) FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND d.CustomersType = 1 AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount AS a WHERE a.TenantType = 1 AND a.DioceseId = d.Id)) + (SELECT COUNT(1) FROM dbo.Parish AS p INNER JOIN dbo.Diocese AS dd ON dd.Id = p.DioceseId AND dd.IsDeleted = 0 WHERE p.IsDeleted = 0 AND p.CustomersType = 1 AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount AS a WHERE a.TenantType = 2 AND a.ParishId = p.Id))")
    if ([int]$noAccount -eq 0) { Write-AiResult 'PASS' 'every active-customer diocese and parish has an AI customer account (script 027)' } else { Write-AiResult 'FAIL' ('{0} active-customer diocese(s) or parish(es) have no AI customer account: run script 027 (-FromNumber 27)' -f $noAccount) }

    Write-AiLine ''
    if ($script:failed -eq 0) { Write-AiLine 'CONFIRMATION: PASS - the AIAssistant installation is complete.' } else { Write-AiLine ('CONFIRMATION: FAIL - {0} check(s) failed, see above.' -f $script:failed) }
}

function Invoke-AiApply {
    $files = @(Get-ChildItem -Path $sqlDir -Filter '*.sql' | Where-Object { $_.Name -match '^\d{3}_' -and [int]$_.Name.Substring(0, 3) -ge $FromNumber } | Sort-Object Name)
    if ($files.Count -eq 0) { throw "No scripts found in $sqlDir" }
    Write-AiLine ''
    Write-AiLine ('== APPLY: {0} scripts, {1} .. {2}, to {3} / {4} ==' -f $files.Count, $files[0].Name.Substring(0, 3), $files[-1].Name.Substring(0, 3), $Server, $Database)
    $passes = if ($SkipSecondRun) { 1 } else { 2 }
    for ($pass = 1; $pass -le $passes; $pass++) {
        Write-AiLine ('  -- pass {0} of {1}' -f $pass, $passes)
        foreach ($f in $files) {
            $out = & sqlcmd -S $Server @authArgs -d $Database -C -I -b -f 65001 -l 20 -i $f.FullName 2>&1
            $code = $LASTEXITCODE
            if ($code -ne 0) {
                Write-AiLine ('  [FAIL] {0} (pass {1}), sqlcmd exit code {2}. Nothing after this script was run.' -f $f.Name, $pass, $code)
                foreach ($l in (($out | Out-String).Trim() -split "`r?`n" | Select-Object -Last 12)) { Write-AiLine ('         ' + $l) }
                $script:failed++
                return $false
            }
            $warn = @($out | Where-Object { "$_" -match '(?i)^Msg \d+, Level (1[1-9]|2\d)' })
            Write-AiLine ('  [ ok ] {0}{1}' -f $f.Name, $(if ($warn.Count -gt 0) { '  (messages printed, see the sqlcmd log)' } else { '' }))
        }
    }
    return $true
}

# ----- main -----
Write-AiLine ('AIAssistant scripts: mode {0}, {1}' -f $Mode, (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
Write-AiLine ('Target: server {0}, database {1}' -f $Server, $Database)
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd was not found on this machine.' }
if (-not (Test-Path $sqlDir)) { throw "Script folder not found: $sqlDir" }
if ($WindowsAuth) { $authArgs = @('-E') }
else {
    if (-not $User) { $User = Read-Host 'SQL login' }
    $authArgs = @('-U', $User)
}
$plain = $null
if (-not $WindowsAuth -and -not $env:SQLCMDPASSWORD) {
    $secure = Read-Host 'SQL password (not shown)' -AsSecureString
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { $plain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
    $env:SQLCMDPASSWORD = $plain
}
$exit = 0
try {
    switch ($Mode) {
        'Check' { Invoke-AiCheck; if ($script:blocking -gt 0) { $exit = 1 } }
        'Verify' { Invoke-AiVerify; if ($script:failed -gt 0) { $exit = 1 } }
        'Apply' {
            Invoke-AiCheck
            if ($script:blocking -gt 0) { Write-AiLine '  Apply cancelled: fix the blocking problems above first. Nothing was changed.'; $exit = 1 }
            else {
                $go = $Yes.IsPresent
                if (-not $go) { $answer = Read-Host ("Type APPLY to run the scripts on {0} / {1}" -f $Server, $Database); $go = ($answer -ceq 'APPLY') }
                if (-not $go) { Write-AiLine '  Apply cancelled by you. Nothing was changed.'; $exit = 1 }
                else {
                    $script:failed = 0
                    $done = Invoke-AiApply
                    if ($done) { Invoke-AiVerify }
                    if (-not $done -or $script:failed -gt 0) { $exit = 1 }
                }
            }
        }
    }
}
catch {
    Write-AiLine ('ERROR: ' + $_.Exception.Message)
    $exit = 2
}
finally {
    if ($plain) { $env:SQLCMDPASSWORD = $null; Remove-Item Env:\SQLCMDPASSWORD -ErrorAction SilentlyContinue }
}
[System.IO.File]::WriteAllLines($ResultFile, $script:lines.ToArray(), (New-Object System.Text.UTF8Encoding($false)))
Write-Host ''
Write-Host ('Result written to: ' + $ResultFile)
exit $exit
