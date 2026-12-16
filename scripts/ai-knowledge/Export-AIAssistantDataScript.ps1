<#
.SYNOPSIS
    Writes ONE plain SQL script that fills an AIAssistant database with the data the chat needs: the knowledge catalog of the Diocese and Parish portals (published), the default FAQ, and the link of a
    platform key to the AI customers. The script is generated from a database where the catalog was built with Build-AIKnowledge.ps1 and Build-AIDefaultFaq.ps1 and published; it needs no PowerShell to run.

.DESCRIPTION
    Source (read only): the Published version of each portal in -Database (pages with their fields, actions, file rules and related pages, endpoints, glossary terms) and every Active FAQ entry made by
    Build-AIDefaultFaq.ps1 (CreatedBy -1) with its phrases. Nothing else is read, no secret, no personal data, no organization row.

    The generated file (Source/Database/AIAssistant/Combined/AIAssistant_Data_Setup.sql) is run on the TARGET database, after AIAssistant_AllInOne_001-033.sql:
        sqlcmd -S <server> -d <database> -U <login> -C -I -b -f 65001 -i AIAssistant_Data_Setup.sql
    It loads the catalog through the same procedures the staff screen uses (usp_Knowledge_Manage: create the Draft, load pages, endpoints and terms, publish), writes the FAQ the way
    Build-AIDefaultFaq.ps1 does (Active, CreatedBy -1, no entry that holds the name of an organization of the target database), and links the platform key named at the top of the Keys section.
    It is re-runnable: a portal that already has a Published version is not loaded again, an FAQ entry that exists is not written again, a customer that already has a usable key is not linked again.

    Regenerate it whenever the knowledge changes (the procedure in Doc/Backend/AIKnowledgeExtractor.md, "Keeping the catalog current"), after the new version is published on the build database.

.PARAMETER Server      SQL Server of the BUILD database (the one that holds the published catalog and the FAQ).
.PARAMETER Database    The build database.
.PARAMETER SqlUser     A SQL login (password only from SQLCMDPASSWORD); default Windows sign-in.
.PARAMETER OutFile     Default Source/Database/AIAssistant/Combined/AIAssistant_Data_Setup.sql.
.PARAMETER ChunkChars  The largest JSON text of one statement (default 250000).

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\ai-knowledge\Export-AIAssistantDataScript.ps1 -Server .\SQLEXPRESS -Database ainew2_scratch
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Server,
    [Parameter(Mandatory = $true)][string]$Database,
    [string]$SqlUser,
    [string]$OutFile,
    [int]$ChunkChars = 250000
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $OutFile) { $OutFile = Join-Path $repoRoot 'Source\Database\AIAssistant\Combined\AIAssistant_Data_Setup.sql' }

$auth = 'Integrated Security=True'
if ($SqlUser) {
    if ([string]::IsNullOrEmpty($env:SQLCMDPASSWORD)) { throw '-SqlUser needs the password in the environment variable SQLCMDPASSWORD.' }
    $auth = "User Id=$SqlUser;Password=$($env:SQLCMDPASSWORD)"
}
$cn = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;$auth;TrustServerCertificate=True;Encrypt=True;Application Name=AIDataExport"
$cn.Open()

function Get-Rows([string]$Sql, [hashtable]$P = @{}) {
    $cmd = $cn.CreateCommand(); $cmd.CommandText = $Sql; $cmd.CommandTimeout = 300
    foreach ($k in $P.Keys) { [void]$cmd.Parameters.AddWithValue($k, $P[$k]) }
    $rd = $cmd.ExecuteReader(); $rows = New-Object System.Collections.Generic.List[string]
    while ($rd.Read()) { $rows.Add([string]$rd.GetValue(0)) }
    $rd.Close()
    return , $rows
}
function ConvertTo-Literal([string]$Json) { return "N'" + $Json.Replace("'", "''") + "'" }
# a list of JSON objects cut into arrays of at most ChunkChars characters
function Split-Chunks($Items) {
    $chunks = New-Object System.Collections.Generic.List[string]; $cur = New-Object System.Collections.Generic.List[string]; $len = 0
    foreach ($i in $Items) {
        if ($cur.Count -gt 0 -and ($len + $i.Length) -gt $ChunkChars) { $chunks.Add('[' + ($cur -join ',') + ']'); $cur.Clear(); $len = 0 }
        $cur.Add($i); $len += $i.Length + 1
    }
    if ($cur.Count -gt 0) { $chunks.Add('[' + ($cur -join ',') + ']') }
    return , $chunks
}

$pageSql = @"
SELECT (SELECT p.Code AS code, p.ParentCode AS parent, p.Kind AS kind, p.RoutePath AS route, p.TitleEn AS titleEn, p.TitleEs AS titleEs, p.PurposeEn AS purposeEn, p.PurposeEs AS purposeEs,
               p.SourceFeatureId AS sourceFeatureId, p.SortOrder AS sortOrder,
               (SELECT f.Code AS code, f.LabelEn AS labelEn, f.LabelEs AS labelEs, f.DataType AS [type], f.IsRequired AS [required], f.MaxLength AS maxLength, f.PatternText AS pattern, f.Sensitivity AS sensitivity, f.SortOrder AS sortOrder
                FROM AIAssistant.KnowledgeField AS f WHERE f.PageId = p.Id ORDER BY f.SortOrder, f.Code FOR JSON PATH) AS fields,
               (SELECT a.Code AS code, a.TitleEn AS titleEn, a.TitleEs AS titleEs, a.DescriptionEn AS descriptionEn, a.Verb AS verb, a.RequiredRight AS [right], a.RiskLevel AS risk, a.RequiresConfirmation AS confirm,
                       a.IsDestructive AS destructive, a.EndpointCode AS endpoint, a.SortOrder AS sortOrder
                FROM AIAssistant.KnowledgeAction AS a WHERE a.PageId = p.Id ORDER BY a.SortOrder, a.Code FOR JSON PATH) AS actions,
               (SELECT fr.Code AS code, ac.Code AS action, fr.FileKind AS kind, fr.AllowedExtensions AS extensions, fr.MaxSizeMb AS maxMb, fr.IsRequired AS [required], fr.MaxCount AS maxCount
                FROM AIAssistant.KnowledgeFileRule AS fr LEFT JOIN AIAssistant.KnowledgeAction AS ac ON ac.Id = fr.ActionId WHERE fr.PageId = p.Id ORDER BY fr.Code FOR JSON PATH) AS files,
               JSON_QUERY((SELECT '[' + STRING_AGG('"' + STRING_ESCAPE(r.RelatedPageCode, 'json') + '"', ',') WITHIN GROUP (ORDER BY r.SortOrder, r.RelatedPageCode) + ']' FROM AIAssistant.KnowledgeRelation AS r WHERE r.PageId = p.Id)) AS related
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
FROM AIAssistant.KnowledgePage AS p
WHERE p.VersionId = @v
ORDER BY p.SortOrder, p.Id
"@
$endpointSql = @"
SELECT (SELECT e.Code AS code, e.ServiceName AS service, e.ControllerName AS controller, e.ActionName AS action, e.HttpMethod AS method, e.Route AS route, e.Summary AS summary, e.ProcedureName AS [procedure], e.ProcedureActionId AS procedureActionId
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
FROM AIAssistant.KnowledgeEndpoint AS e WHERE e.VersionId = @v ORDER BY e.Code
"@
$termSql = @"
SELECT (SELECT t.TermEn AS termEn, t.TermEs AS termEs, t.MeaningEn AS meaningEn, t.MeaningEs AS meaningEs, t.Synonyms AS synonyms FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
FROM AIAssistant.KnowledgeTerm AS t WHERE t.VersionId = @v ORDER BY t.TermEn
"@
$faqSql = @"
SELECT (SELECT e.PortalCode AS p, e.RoutePath AS r, e.Language AS l, e.QuestionText AS q, CONVERT(char(64), e.QuestionKey, 2) AS k, e.AnswerText AS a, e.EstimatedTokensSaved AS e,
               (SELECT x.PhraseText AS t, CONVERT(char(64), x.PhraseKey, 2) AS k, x.TokenSet AS s FROM AIAssistant.FaqPhrase AS x WHERE x.FaqId = e.Id ORDER BY x.Id FOR JSON PATH) AS ph
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
FROM AIAssistant.FaqEntry AS e
WHERE e.Status = 2 AND e.CreatedBy = -1 AND LEN(e.AnswerText) > 0
ORDER BY e.PortalCode, e.Language, e.RoutePath, e.Id
"@

$sb = New-Object System.Text.StringBuilder
function Add([string]$Text) { [void]$sb.AppendLine($Text) }
$summary = New-Object System.Collections.Generic.List[string]

Add @"
-- ======================================================================================================================================================
-- AIAssistant DATA SETUP (generated $(Get-Date -Format 'yyyy-MM-dd') by scripts/ai-knowledge/Export-AIAssistantDataScript.ps1 from the build database; do not edit this file, regenerate it).
--
-- WHAT IT DOES: AIAssistant_AllInOne_001-033.sql creates the structure only. This script fills it with the data the chat needs:
--   1. the KNOWLEDGE CATALOG of the Diocese and Parish portals (pages, fields, actions, file rules, endpoints, glossary), loaded as a Draft and PUBLISHED through usp_Knowledge_Manage (what the AI Knowledge page does);
--   2. the DEFAULT FAQ (page-scoped entries in English and Spanish and the curated task entries), written Active (CreatedBy -1) so the chat answers them with zero model tokens;
--   3. the link of ONE PLATFORM KEY to every enabled AI customer that has no usable key (see the Keys section: set @PlatformKeyLabel there).
--   4. the setting ActionsEnabled = true (the chat may propose a change, for example an in-chat form to create an announcement, that the user approves; section 4 at the end; off by default in code).
--   A platform key VALUE is a secret: it can never be in a script. Add it first on the Acutis portal: AI Integration > AI Keys > Add (platform key). This script only links it.
--
-- HOW TO RUN (after AIAssistant_AllInOne_001-033.sql, on the same database, one run, SSMS in normal mode or):
--     sqlcmd -S <server> -d <database> -U <login> -C -I -b -f 65001 -i AIAssistant_Data_Setup.sql
--   (-I is required, -f 65001 keeps the Spanish text). It takes a few minutes. The last result sets are a CONFIRMATION.
-- RE-RUNNABLE: a portal that already has a Published version is not loaded again; an FAQ entry that exists is not written again; a customer that has a usable key is not linked again.
-- To load a NEWER catalog over a Published one, use the AI Knowledge page (Create Draft, review, Publish): this script never replaces a Published version.
-- ======================================================================================================================================================
SET NOCOUNT ON;
GO
-- WHERE IS THIS RUNNING? The AI service reads ONE database (the connection string of its appsettings). This script must run on that same database.
SELECT @@SERVERNAME AS RunningOnServer, DB_NAME() AS RunningOnDatabase;
PRINT CONCAT(N'Running on server ', @@SERVERNAME, N', database ', DB_NAME(), N'. It must be the database the AI service uses.');
GO
IF OBJECT_ID(N'AIAssistant.usp_Knowledge_Manage', N'P') IS NULL OR OBJECT_ID(N'AIAssistant.usp_Faq_Manage', N'P') IS NULL OR OBJECT_ID(N'AIAssistant.QuestionStat', N'U') IS NULL
BEGIN
    DECLARE @Wrong nvarchar(400) = CONCAT(N'THIS SCRIPT DID NOTHING: the AIAssistant objects are missing in database ', DB_NAME(), N'. Select the right database (the one the AI service uses, where AIAssistant_AllInOne_001-033.sql was run) and run it again.');
    RAISERROR (@Wrong, 16, 1);
    SET NOEXEC ON;
END
GO
IF OBJECT_ID(N'tempdb..#Skip') IS NULL CREATE TABLE #Skip (Portal varchar(30) NOT NULL PRIMARY KEY);
IF OBJECT_ID(N'tempdb..#FaqStage') IS NULL
    CREATE TABLE #FaqStage (Portal varchar(30) NOT NULL, Route nvarchar(200) NULL, Lang varchar(10) NOT NULL, Question nvarchar(300) NOT NULL, QKey char(64) NOT NULL, Answer nvarchar(4000) NOT NULL, Est int NULL, Phrases nvarchar(max) NULL);
GO
"@

foreach ($portal in 'diocese', 'parish') {
    $title = (Get-Culture).TextInfo.ToTitleCase($portal)
    $vc = $cn.CreateCommand(); $vc.CommandText = "SELECT TOP (1) Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = @p AND Status = 2 ORDER BY VersionNumber DESC"
    [void]$vc.Parameters.AddWithValue('@p', $portal)
    $vid = $vc.ExecuteScalar()
    if ($null -eq $vid) { throw "The build database has no Published version for ${portal}: build and publish it first." }
    $pages = Split-Chunks (Get-Rows $pageSql @{ '@v' = $vid })
    $eps = Split-Chunks (Get-Rows $endpointSql @{ '@v' = $vid })
    $terms = Split-Chunks (Get-Rows $termSql @{ '@v' = $vid })
    $pcmd = $cn.CreateCommand(); $pcmd.CommandText = "SELECT COUNT(1) FROM AIAssistant.KnowledgePage WHERE VersionId = $vid"; $pageCount = [int]$pcmd.ExecuteScalar()
    $summary.Add("${portal}: version id $vid, $pageCount pages in $($pages.Count) statement(s), endpoints in $($eps.Count), glossary in $($terms.Count)")

    Add "-- ====================================================================================================================================================="
    Add "-- 1. KNOWLEDGE CATALOG: $title portal ($pageCount pages)"
    Add "-- ====================================================================================================================================================="
    Add @"
IF EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$portal' AND Status = 2)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM #Skip WHERE Portal = '$portal') INSERT INTO #Skip (Portal) VALUES ('$portal');
    PRINT '$portal : already has a Published version, the knowledge catalog is not loaded again.';
END
ELSE IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$portal' AND Status = 1)
BEGIN
    DECLARE @u int = ISNULL((SELECT TOP (1) Id FROM ParishAcutis.UserDetails WHERE RoleId = 1 AND IsActive = 1 ORDER BY Id), 1);
    EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 1, @PortalCode = '$portal', @BuildLabel = N'Data setup script', @UserId = @u;
END
GO
"@
    $n = 0
    foreach ($c in $eps) {
        $n++
        Add "IF EXISTS (SELECT 1 FROM #Skip WHERE Portal = '$portal') RETURN;"
        Add "DECLARE @v int = (SELECT TOP (1) Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$portal' AND Status = 1);"
        Add "EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 4, @VersionId = @v, @ReplaceAll = $(if ($n -eq 1) { 1 } else { 0 }), @Json = $(ConvertTo-Literal $c);"
        Add 'GO'
    }
    $n = 0
    foreach ($c in $terms) {
        $n++
        Add "IF EXISTS (SELECT 1 FROM #Skip WHERE Portal = '$portal') RETURN;"
        Add "DECLARE @v int = (SELECT TOP (1) Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$portal' AND Status = 1);"
        Add "EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 5, @VersionId = @v, @ReplaceAll = $(if ($n -eq 1) { 1 } else { 0 }), @Json = $(ConvertTo-Literal $c);"
        Add 'GO'
    }
    $n = 0
    foreach ($c in $pages) {
        $n++
        Add "IF EXISTS (SELECT 1 FROM #Skip WHERE Portal = '$portal') RETURN;"
        Add "DECLARE @v int = (SELECT TOP (1) Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$portal' AND Status = 1);"
        Add "EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 2, @VersionId = @v, @ReplaceAll = $(if ($n -eq 1) { 1 } else { 0 }), @Json = $(ConvertTo-Literal $c);"
        Add 'GO'
    }
    Add @"
IF EXISTS (SELECT 1 FROM #Skip WHERE Portal = '$portal') RETURN;
DECLARE @v int = (SELECT TOP (1) Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$portal' AND Status = 1);
DECLARE @u int = ISNULL((SELECT TOP (1) Id FROM ParishAcutis.UserDetails WHERE RoleId = 1 AND IsActive = 1 ORDER BY Id), 1);
-- publish: Id is the version when it worked; -3 means the Draft has problems (the next result set lists them), -4 means it is identical to the Published version
EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 8, @VersionId = @v, @UserId = @u;
GO
IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$portal' AND Status = 2)
    PRINT '*** WARNING: $portal is NOT published. Read the result grid of the publish step above (Id -3 = the Draft has problems, listed in the next grid; Id -2 = no page loaded).';
ELSE
BEGIN
    DECLARE @pv int, @pp int;
    SELECT TOP (1) @pv = VersionNumber, @pp = PageCount FROM AIAssistant.KnowledgeVersion WHERE PortalCode = '$portal' AND Status = 2;
    PRINT CONCAT('$portal : published, version ', @pv, ', ', @pp, ' pages.');
END
GO
"@
}

# ---- FAQ ----
$faqItems = Get-Rows $faqSql
$faqChunks = Split-Chunks $faqItems
$summary.Add("faq    : $($faqItems.Count) entries in $($faqChunks.Count) statement(s)")
Add "-- ====================================================================================================================================================="
Add "-- 2. DEFAULT FAQ ($($faqItems.Count) entries, English and Spanish)"
Add "-- ====================================================================================================================================================="
Add "DELETE FROM #FaqStage;"
Add 'GO'
foreach ($c in $faqChunks) {
    Add "INSERT INTO #FaqStage (Portal, Route, Lang, Question, QKey, Answer, Est, Phrases)"
    Add "SELECT j.p, j.r, j.l, j.q, j.k, j.a, j.e, j.ph FROM OPENJSON($(ConvertTo-Literal $c)) WITH (p varchar(30) '`$.p', r nvarchar(200) '`$.r', l varchar(10) '`$.l', q nvarchar(300) '`$.q', k char(64) '`$.k', a nvarchar(4000) '`$.a', e int '`$.e', ph nvarchar(max) '`$.ph' AS JSON) AS j;"
    Add 'GO'
}
Add @"
DECLARE @Staged int = (SELECT COUNT(1) FROM #FaqStage);
PRINT CONCAT('FAQ: ', @Staged, ' entries staged from the script (expected $($faqItems.Count)).');
-- 2b. the safety screen of Build-AIDefaultFaq.ps1 that depends on the database: an entry that holds the NAME of an organization of THIS database (a diocese, parish, congregation, province or seminary of 4 or
--     more characters, as whole words) is not written. The other screens (personal data, secrets, links, routes) were applied when the entries were built.
DECLARE @Names TABLE (Name nvarchar(300) NOT NULL PRIMARY KEY);
INSERT INTO @Names (Name)
SELECT DISTINCT LOWER(x.Name) FROM (SELECT d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 UNION SELECT p.Name FROM dbo.Parish AS p WHERE p.IsDeleted = 0
    UNION SELECT c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 UNION SELECT cp.Name FROM dbo.CongregationProvince AS cp WHERE cp.IsDeleted = 0 UNION SELECT s.Name FROM Seminary.Seminary AS s WHERE s.IsDeleted = 0) AS x
WHERE LEN(x.Name) >= 4 AND x.Name NOT LIKE '%[%_[]%' ;
DECLARE @Dropped int;
DELETE s FROM #FaqStage AS s
WHERE EXISTS (SELECT 1 FROM @Names AS n WHERE LOWER(N' ' + s.Question + N' ' + s.Answer + N' ') LIKE N'%[^a-z0-9]' + n.Name + N'[^a-z0-9]%');
SET @Dropped = @@ROWCOUNT;
PRINT CONCAT('FAQ: ', @Dropped, ' entry(ies) not written because they hold the name of an organization of this database.');

-- 2c. write the entries: Active, CreatedBy -1, stamped with the Published knowledge version of the portal; a portal without a Published version gets none
DECLARE @New TABLE (Id int NOT NULL PRIMARY KEY, Portal varchar(30) NOT NULL, Route nvarchar(200) NULL, Lang varchar(10) NOT NULL, QKey binary(32) NOT NULL);
INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status, KnowledgeVersionNumber, EstimatedTokensSaved, CreatedBy)
OUTPUT inserted.Id, inserted.PortalCode, inserted.RoutePath, inserted.Language, inserted.QuestionKey INTO @New (Id, Portal, Route, Lang, QKey)
SELECT s.Portal, s.Route, s.Lang, s.Question, CONVERT(binary(32), s.QKey, 2), s.Answer, 2, v.VersionNumber, s.Est, -1
FROM #FaqStage AS s
INNER JOIN AIAssistant.KnowledgeVersion AS v ON v.PortalCode = s.Portal AND v.Status = 2
WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.FaqEntry AS e WHERE e.PortalCode = s.Portal AND e.Language = s.Lang AND e.QuestionKey = CONVERT(binary(32), s.QKey, 2) AND (e.RoutePath = s.Route OR (e.RoutePath IS NULL AND s.Route IS NULL)));
DECLARE @Written int = @@ROWCOUNT;

INSERT INTO AIAssistant.FaqPhrase (FaqId, PhraseText, PhraseKey, TokenSet)
SELECT x.Id, x.t, x.k, x.s
FROM (SELECT n.Id, j.t, CONVERT(binary(32), j.k, 2) AS k, ISNULL(j.s, N'') AS s, ROW_NUMBER() OVER (PARTITION BY n.Id, j.k ORDER BY (SELECT NULL)) AS rn
      FROM @New AS n
      INNER JOIN #FaqStage AS s ON s.Portal = n.Portal AND s.Lang = n.Lang AND CONVERT(binary(32), s.QKey, 2) = n.QKey AND (s.Route = n.Route OR (s.Route IS NULL AND n.Route IS NULL))
      CROSS APPLY OPENJSON(s.Phrases) WITH (t nvarchar(300) '`$.t', k char(64) '`$.k', s nvarchar(400) '`$.s') AS j) AS x
WHERE x.rn = 1;
DECLARE @ActiveFaq int = (SELECT COUNT(1) FROM AIAssistant.FaqEntry WHERE Status = 2);
PRINT CONCAT('FAQ: ', @Written, ' entry(ies) written; Active entries now: ', @ActiveFaq, '.');
IF @Written = 0 AND @ActiveFaq = 0
    PRINT '*** WARNING: no FAQ entry exists. Either no portal is published (see above) or every entry was dropped by the organization-name screen: run AIAssistant_Data_Check.sql, part 3.';
GO
"@

# ---- Keys ----
Add @"
-- ====================================================================================================================================================
-- 3. KEYS: link ONE platform key to every enabled AI customer that has no usable key (what usp_TenantAccount_Manage ActionId 8 does, for many accounts at once, with the same history and audit rows)
--    The key must exist: Acutis portal > AI Integration > AI Keys > Add (platform key). Its value is a secret and is never part of a script.
--    EDIT HERE: set the label of the platform key below ('Anthropic main'). Leave NULL and the script uses the key when exactly one active platform key exists; with none or several it links nothing and says why.
-- ====================================================================================================================================================
DECLARE @PlatformKeyLabel nvarchar(100) = NULL;   -- <<< EDIT HERE, for example N'Anthropic main'

SET XACT_ABORT ON;
DECLARE @Cred int, @KeyCount int;
SELECT @KeyCount = COUNT(1) FROM AIAssistant.ApiCredential AS k INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
WHERE k.Source = 1 AND k.AccountId IS NULL AND k.Status = 1 AND p.IsActive = 1 AND (@PlatformKeyLabel IS NULL OR k.Label = @PlatformKeyLabel);
IF @KeyCount = 1
    SELECT @Cred = k.Id FROM AIAssistant.ApiCredential AS k INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
    WHERE k.Source = 1 AND k.AccountId IS NULL AND k.Status = 1 AND p.IsActive = 1 AND (@PlatformKeyLabel IS NULL OR k.Label = @PlatformKeyLabel);

IF @Cred IS NULL
    PRINT CASE WHEN @KeyCount = 0 THEN N'KEYS: no active platform key (with that label) exists. Add it on the AI Keys page of the Acutis portal, set @PlatformKeyLabel above, and run this script again: nothing is linked now.'
               ELSE N'KEYS: several active platform keys exist. Set @PlatformKeyLabel above to the label of the one to link and run this script again: nothing is linked now.' END;
ELSE
BEGIN
    DECLARE @Linked TABLE (AccountId int NOT NULL PRIMARY KEY);
    BEGIN TRANSACTION;
    INSERT INTO AIAssistant.TenantAiAccountKey (AccountId, CredentialId, IsActive, CreatedBy)
    OUTPUT inserted.AccountId INTO @Linked (AccountId)
    SELECT a.Id, @Cred, 1, -1
    FROM AIAssistant.TenantAiAccount AS a
    WHERE a.IsEnabled = 1
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountKey AS l WHERE l.AccountId = a.Id AND l.CredentialId = @Cred)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredential AS k WHERE k.AccountId = a.Id AND k.Source = 2 AND k.Status = 1)
      AND NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountKey AS l INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = l.CredentialId WHERE l.AccountId = a.Id AND l.IsActive = 1 AND k.Status = 1);
    INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
    SELECT AccountId, N'Key linked', CONCAT(N'Platform key ', @Cred, N' linked.'), -1 FROM @Linked;
    INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
    SELECT N'TenantAiAccountKey', CONCAT(AccountId, N'-', @Cred), N'Insert', NULL, (SELECT AccountId, @Cred AS CredentialId, CAST(1 AS bit) AS IsActive FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), -1 FROM @Linked;
    IF EXISTS (SELECT 1 FROM @Linked) UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
    COMMIT TRANSACTION;
    DECLARE @LinkedCount int = (SELECT COUNT(1) FROM @Linked);
    PRINT CONCAT(N'KEYS: platform key ', @Cred, N' linked to ', @LinkedCount, N' enabled customer(s) that had no usable key.');
END
GO

-- ====================================================================================================================================================
-- 4. SETTINGS the chat needs (the rows the AI Settings page of the Acutis portal saves; a setting that already has a row is never changed)
--    ActionsEnabled = true: the chat may PROPOSE a change (an in-chat form for "create an announcement", "add a vicariate" ...) that the user fills, checks and approves; it is off by default in code, and without it the
--    chat only explains how to do the task by hand. The change itself is made through the Diocese or Parish API with the user's OWN token and rights (the AIPortalApi addresses of the AI service settings must be set).
--    Switch it off again on Acutis > AI Integration > AI Settings > Actions > Let The Chat Propose Changes. Live within about 30 seconds, no restart.
-- ====================================================================================================================================================
IF NOT EXISTS (SELECT 1 FROM AIAssistant.SettingOverride WHERE Code = 'ActionsEnabled')
BEGIN
    EXEC AIAssistant.usp_SettingOverride_Manage @ActionId = 2, @SettingsJson = N'[{"code":"ActionsEnabled","value":"true"}]', @UserId = -1;
    PRINT 'SETTINGS: ActionsEnabled set to true (the chat may propose changes).';
END
ELSE
    PRINT 'SETTINGS: ActionsEnabled already has a value; it was not changed.';
GO

-- ====================================================================================================================================================
-- CONFIRMATION (read only)
-- ====================================================================================================================================================
SET NOEXEC OFF;
GO
SET NOCOUNT ON;
SELECT DB_NAME() AS Database_, CASE WHEN OBJECT_ID(N'AIAssistant.usp_Knowledge_Manage', N'P') IS NULL THEN 'NOT RUN: the AIAssistant objects are missing in this database' ELSE 'AIAssistant objects found' END AS Status_;
GO
IF OBJECT_ID(N'AIAssistant.usp_Knowledge_Manage', N'P') IS NULL RETURN;
SELECT p.Code AS Portal,
       ISNULL((SELECT TOP (1) CONCAT('v', v.VersionNumber, ' published, ', v.PageCount, ' pages, ', v.TermCount, ' terms') FROM AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = p.Code AND v.Status = 2), 'NOT PUBLISHED (see the messages above)') AS Knowledge,
       (SELECT COUNT(1) FROM AIAssistant.FaqEntry AS e WHERE e.PortalCode = p.Code AND e.Status = 2) AS ActiveFaqEntries,
       (SELECT COUNT(1) FROM AIAssistant.KnowledgeEndpoint AS ep INNER JOIN AIAssistant.KnowledgeVersion AS v ON v.Id = ep.VersionId AND v.Status = 2 WHERE v.PortalCode = p.Code) AS Endpoints
FROM AIAssistant.KnowledgePortal AS p WHERE p.Code IN ('diocese', 'parish') ORDER BY p.Code;
SELECT (SELECT COUNT(1) FROM AIAssistant.TenantAiAccount) AS AiCustomers,
       (SELECT COUNT(1) FROM AIAssistant.TenantAiAccount WHERE IsEnabled = 1) AS Enabled,
       (SELECT COUNT(1) FROM AIAssistant.ApiCredential WHERE Source = 1 AND Status = 1) AS ActivePlatformKeys,
       (SELECT COUNT(1) FROM AIAssistant.TenantAiAccount AS t WHERE t.IsEnabled = 1 AND (EXISTS (SELECT 1 FROM AIAssistant.ApiCredential AS k WHERE k.AccountId = t.Id AND k.Source = 2 AND k.Status = 1)
              OR EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountKey AS l INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = l.CredentialId WHERE l.AccountId = t.Id AND l.IsActive = 1 AND k.Status = 1))) AS EnabledWithUsableKey;
GO
"@
$cn.Close()
$dir = Split-Path -Parent $OutFile
if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
[System.IO.File]::WriteAllText($OutFile, $sb.ToString(), (New-Object System.Text.UTF8Encoding($true)))
$summary | ForEach-Object { Write-Host $_ }
Write-Host ('Written: {0} ({1:N0} bytes)' -f $OutFile, (Get-Item $OutFile).Length)
