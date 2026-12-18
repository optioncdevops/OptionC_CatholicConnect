# AI data answers (scripts 021 to 023 with the tables of 001 to 006 and the functions of 010; earlier scripts 075 to 077): behaviour checks of the data tools against a SCRATCH database that holds the stand-in portal tables (db-fixture-portal-tables.sql).
# What it proves: the scope is forced (another diocese's or parish's rows are never returned), a role without the Read right gets Outcome 2 and no data, a person who is not an adult is counted and never named, the row cap and the real
# total, the time zone and period edges (Honolulu, the 29 February birthday, the week and the year wrap), the audit holds no free text, and every script can be applied twice with the same result.
# Prepare:  create an empty database whose name ends in _scratch (default aidata_scratch);  the harness applies the fixture and scripts 001 to 006, 010 and 021 to 023 TWICE itself (-SkipApply to leave that out).
# Run:      powershell -NoProfile -File db-test-datatools.ps1 [-Server .\SQLEXPRESS] [-Database aidata_scratch] [-SkipApply]
# SAFETY:   it refuses any database whose name does not end in "_scratch"; it empties the fixture tables and AIAssistant.DataToolExecution before it seeds, and leaves its seed in place afterwards (run it again: the result is the same).
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aidata_scratch', [switch]$SkipApply)
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$scriptFolder = Join-Path $here '..\..\..\..\Database\AIAssistant'

if (-not $SkipApply) {
    $files = @((Join-Path $here 'db-fixture-portal-tables.sql')) + @('001_AIAssistant_Schema.sql', '002_AIAssistant_ProviderModel.sql', '003_AIAssistant_Tenant.sql', '004_AIAssistant_Credential.sql', '005_AIAssistant_Token.sql', '006_AIAssistant_Chat.sql', '010_AIAssistant_Functions.sql', '034_AIAssistant_Period_Next7.sql','021_AIAssistant_DataTool_Core.sql', '022_AIAssistant_DataTool_Diocese.sql', '023_AIAssistant_DataTool_Parish.sql' | ForEach-Object { Join-Path $scriptFolder $_ })
    foreach ($pass in 1, 2) { foreach ($file in $files) { & sqlcmd -S $Server -E -C -I -b -f 65001 -d $Database -i $file; if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed for $file (pass $pass)" } } }
    Write-Host 'applied the fixture and the AIAssistant tables and scripts 010 and 021 to 023 twice without an error'
}

$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:failures = 0
$script:checks = 0

function Invoke-Sql([string]$Text) { $c = $connection.CreateCommand(); $c.CommandText = $Text; $c.CommandTimeout = 120; return $c.ExecuteScalar() }
function Invoke-Batch([string]$Text) { $c = $connection.CreateCommand(); $c.CommandText = $Text; $c.CommandTimeout = 120; [void]$c.ExecuteNonQuery() }

# one tool call: returns @{ Header = row; Rows = rows }
function Invoke-Tool([string]$Procedure, [hashtable]$Params) {
    $c = $connection.CreateCommand()
    $c.CommandType = [System.Data.CommandType]::StoredProcedure
    $c.CommandText = "AIAssistant.$Procedure"
    foreach ($key in $Params.Keys) { [void]$c.Parameters.AddWithValue("@$key", $(if ($null -eq $Params[$key]) { [DBNull]::Value } else { $Params[$key] })) }
    $set = New-Object System.Data.DataSet
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $c
    [void]$adapter.Fill($set)
    return @{ Header = $set.Tables[0].Rows[0]; Rows = @($set.Tables[1].Rows) }
}

function Test-Check([string]$Name, $Actual, $Expected) {
    $script:checks++
    if ("$Actual" -ne "$Expected") { $script:failures++; Write-Host "FAIL  $Name  expected [$Expected] got [$Actual]" -ForegroundColor Red } else { Write-Host "ok    $Name" }
}
function Test-Throws([string]$Name, [scriptblock]$Action, [string]$Fragment) {
    $script:checks++
    try { & $Action | Out-Null; $script:failures++; Write-Host "FAIL  $Name  expected an error, none was raised" -ForegroundColor Red }
    catch { $detail = "$($_.Exception.InnerException.Number) $($_.Exception)"; if ($detail -like "*$Fragment*") { Write-Host "ok    $Name" } else { $script:failures++; Write-Host "FAIL  $Name  expected [$Fragment] got [$($_.Exception.Message)]" -ForegroundColor Red } }
}
function Get-Labels($Result) { return (@($Result.Rows | ForEach-Object { $_['Label'] }) -join '|') }
function Get-AllText($Result) { return (@($Result.Rows | ForEach-Object { "$($_['Label']) $($_['Detail']) $($_['OnDate'])" }) -join ' || ') }

# ---- seed ----------------------------------------------------------------------------------------------------------------------------------------------------
foreach ($table in 'Parish.FamilyTransfer', 'dbo.ChurchEventRole', 'dbo.ChurchEventParish', 'dbo.ChurchEvent', 'dbo.AnnouncementAudience', 'dbo.Announcement', 'Parish.MassScheduleTime', 'Parish.MassScheduleDay', 'Parish.MassSchedule', 'Parish.MassPlace',
               'Parish.MassDay', 'Parish.MassType', 'dbo.Language', 'Parish.PastorMessage', 'Parish.Staff', 'Parish.Institution', 'Parish.Community', 'Parish.Association', 'Parish.Council', 'Parish.Member', 'Parish.Family',
               'Diocese.Program', 'Diocese.Ministry', 'Diocese.Institute', 'dbo.ReligiousPerson', 'Diocese.Staff', 'Diocese.Person', 'Diocese.BishopMessage', 'Parish.ModuleRight', 'Parish.ModuleFeature', 'Diocese.ModuleRight',
               'dbo.Vicariate', 'dbo.UserRole', 'dbo.UserDetails', 'dbo.Parish', 'dbo.Role', 'dbo.State', 'dbo.Diocese', 'AIAssistant.DataToolExecution') {
    # a table that an AIAssistant foreign key points at (the three below) cannot be truncated: it is emptied with DELETE (the seed gives these tables explicit ids)
    if ($table -in 'dbo.UserDetails', 'dbo.Parish', 'dbo.Diocese') { Invoke-Batch "DELETE FROM $table" } else { Invoke-Batch "TRUNCATE TABLE $table" }
}
Invoke-Batch @"
SET IDENTITY_INSERT dbo.Diocese ON;
INSERT INTO dbo.Diocese (Id, Name, TimeZoneId) VALUES (1, N'Diocese One', N'America/New_York'), (2, N'Diocese Two', NULL), (3, N'Diocese Hawaii', N'Pacific/Honolulu');
SET IDENTITY_INSERT dbo.Diocese OFF;
INSERT INTO dbo.State (Id, Name) VALUES (1, N'Ohio');
INSERT INTO dbo.Role (Id, Name) VALUES (1, N'Admin'), (2, N'Secretary'), (4, N'Bishop'), (6, N'Pastor'), (8, N'Religious Men'), (9, N'Religious Women'), (10, N'Member'), (11, N'Associate Pastor'), (12, N'Assistant Pastor'), (35, N'Seminarian');
SET IDENTITY_INSERT dbo.Parish ON;
INSERT INTO dbo.Parish (Id, DioceseId, MainParishId, Code, Name, PastorId, AdminUserId, City, StateId, Mobile) VALUES
 (1, 1, NULL, N'P1', N'St Mary Parish', 301, 201, N'Springfield', 1, N'555-0101'), (2, 1, NULL, N'P2', N'St Joseph Parish', NULL, 202, N'Columbus', 1, N'555-0102'),
 (3, 2, NULL, N'P3', N'St Mary Church', NULL, 203, N'Elsewhere', 1, N'555-0103'), (4, 1, 1, N'M1', N'St Anne Mission', NULL, NULL, N'Hamlet', 1, N''),
 (5, 3, NULL, N'P5', N'Aloha Parish', NULL, 205, N'Hilo', 1, N'555-0105');
SET IDENTITY_INSERT dbo.Parish OFF;
SET IDENTITY_INSERT dbo.UserDetails ON;
INSERT INTO dbo.UserDetails (Id, DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (101, 1, NULL, N'a@x', N'Ann', N'Admin', 1, 1, 0, 0, 1, 0), (102, 1, NULL, N'b@x', N'Sue', N'Secretary', 2, 1, 0, 0, 1, 0), (103, 2, NULL, N'c@x', N'Other', N'Admin', 1, 1, 0, 0, 1, 0),
 (104, 1, NULL, N'd@x', N'Locked', N'Admin', 1, 1, 1, 0, 1, 0), (105, 1, NULL, N'e@x', N'Inactive', N'Admin', 1, 0, 0, 0, 1, 0), (106, 1, NULL, N'f@x', N'NoPortal', N'Admin', 1, 1, 0, 0, 0, 0),
 (107, 1, NULL, N'g@x', N'Bishop', N'Bishop', 4, 1, 0, 0, 1, 0),
 (201, 1, 1, N'h@x', N'Pat', N'Parish', 1, 1, 0, 0, 0, 1), (202, 1, 2, N'i@x', N'Pia', N'Parish', 1, 1, 0, 0, 0, 1), (203, 2, 3, N'j@x', N'Paul', N'Parish', 1, 1, 0, 0, 0, 1),
 (204, 1, 1, N'k@x', N'Mia', N'Member', 10, 1, 0, 0, 0, 1), (205, 3, 5, N'l@x', N'Hana', N'Hawaii', 1, 1, 0, 0, 0, 1),
 (301, 1, 1, N'm@x', N'Peter', N'Pastor', 6, 1, 0, 0, 0, 0), (302, 1, NULL, N'n@x', N'Anna', N'Assoc', 11, 1, 0, 0, 0, 0), (303, 1, NULL, N'o@x', N'Sam', N'Staff', 2, 1, 0, 0, 0, 0),
 (304, 1, NULL, N'p@x', N'Old', N'Placeholder', 6, 1, 0, 0, 0, 0), (305, 2, NULL, N'q@x', N'Other', N'Pastor', 6, 1, 0, 0, 0, 0), (306, 1, NULL, N'r@x', N'Gone', N'Pastor', 6, 1, 0, 1, 0, 0),
 (307, 1, NULL, N's@x', N'Leap', N'Pastor', 6, 1, 0, 0, 0, 0),
 (401, 1, 1, N't@x', N'Stan', N'Staff', 2, 1, 0, 0, 0, 0), (402, 1, 1, N'u@x', N'Kid', N'Staff', 2, 1, 0, 0, 0, 0), (403, 1, 2, N'v@x', N'Other', N'ParishStaff', 2, 1, 0, 0, 0, 0), (404, 1, 1, N'w@x', N'Archived', N'Staff', 2, 1, 0, 0, 0, 0);
SET IDENTITY_INSERT dbo.UserDetails OFF;
INSERT INTO dbo.UserRole (UserId, RoleId) VALUES (102, 6);
INSERT INTO dbo.Vicariate (DioceseId, Name, IsDeleted) VALUES (1, N'V1', 0), (1, N'V2', 0), (1, N'V3', 1), (2, N'V4', 0);
-- Diocese rights: role 1 everything the tools use; role 4 the same; role 2 reads the dashboard and the parish list only (feature 5 is an explicit 0)
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT d.Id, r.RoleId, f.FeatureId, 1 FROM (VALUES (1), (2)) AS d (Id) CROSS JOIN (VALUES (1), (4)) AS r (RoleId) CROSS JOIN (VALUES (1), (5), (6), (10), (11), (14), (15), (16), (17), (43), (60)) AS f (FeatureId);
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (1, 2, 1, 2), (1, 2, 10, 2), (1, 2, 5, 0), (1, 2, 14, 0);
INSERT INTO Diocese.BishopMessage (DioceseId, Message, UpdatedAt) VALUES (1, N'<p>Dear friends of <strong>Diocese One</strong>, peace be with you.</p>', '2026-12-01T10:00:00'), (2, N'<p>Message of the OTHER diocese.</p>', '2026-12-02T10:00:00');
INSERT INTO Diocese.Person (UserId, DioceseId, BirthDate) VALUES (301, 1, '1970-12-15'), (302, 1, '2012-12-20'), (303, 1, '1985-12-02'), (304, 1, '1899-12-12'), (305, 2, '1970-12-16'), (306, 1, '1970-12-18'), (307, 1, '2000-02-29');
INSERT INTO Diocese.Staff (UserId, DioceseId, Code) VALUES (303, 1, N'S1');
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth) VALUES (9, 1, N'Rita', N'Religious', '1960-12-25'), (8, 1, N'Marco', N'Religious', '1955-12-30'), (35, 1, N'Tom', N'Seminarian', '2010-12-05'), (9, 2, N'Other', N'Sister', '1960-12-26');
INSERT INTO Diocese.Institute (DioceseId, IsDeleted) VALUES (1, 0), (1, 0), (1, 1), (2, 0);
INSERT INTO Diocese.Ministry (DioceseId, IsDeleted, IsActive) VALUES (1, 0, 1), (1, 0, 1), (1, 0, 0), (2, 0, 1);
INSERT INTO Diocese.Program (DioceseId, IsDeleted) VALUES (1, 0), (2, 0), (2, 0);
-- Parish features and rights: role 1 everything by the default row; role 10 (member) reads the dashboard, families and announcements; P1 overrides institutions (100) to deny for role 1
INSERT INTO Parish.ModuleFeature (Id, Title, IsActive) VALUES (1, N'Dashboard', 1), (5, N'Families', 1), (6, N'Members', 1), (7, N'Staff', 1), (21, N'Announcements', 1), (34, N'Mission Parishes', 1), (40, N'Councils', 1), (42, N'Associations', 1),
 (43, N'Communities', 1), (57, N'Mass Schedule', 1), (72, N'Birthday Report', 1), (73, N'Family Statistics', 1), (74, N'Member Statistics', 1), (91, N'Pastor Message', 1), (100, N'Institutions', 1), (115, N'Events', 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) SELECT NULL, 1, f.Id, 1 FROM Parish.ModuleFeature AS f;
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (NULL, 10, 1, 2), (NULL, 10, 5, 2), (NULL, 10, 21, 2), (1, 1, 100, 0);
INSERT INTO Parish.Family (ParishId, Name, IsActive, IsDeleted) VALUES (1, N'F1', 1, 0), (1, N'F2', 1, 0), (1, N'F3', 1, 0), (1, N'F4', 0, 0), (1, N'F5', 1, 1), (2, N'G1', 1, 0), (2, N'G2', 1, 0), (3, N'H1', 1, 0);
-- the dates the Family Statistics tool reads (today of the tests is 2026-12-10): F1 new in the last 30 days, F2 new this year, F3 old, F4 old and made inactive this year, F5 old and deleted this year
UPDATE Parish.Family SET RegisteredOn = '2026-12-05' WHERE Name = N'F1'; UPDATE Parish.Family SET RegisteredOn = '2026-03-01' WHERE Name = N'F2'; UPDATE Parish.Family SET RegisteredOn = '2020-01-01' WHERE Name IN (N'F3', N'G1', N'G2', N'H1');
UPDATE Parish.Family SET RegisteredOn = '2019-01-01', InactiveOn = '2026-06-01' WHERE Name = N'F4'; UPDATE Parish.Family SET RegisteredOn = '2018-01-01', DeletedAt = '2026-05-01T10:00:00' WHERE Name = N'F5';
INSERT INTO Parish.FamilyTransfer (FamilyId, FromParishId, ToParishId, TransferredAt) VALUES (1, 1, 2, '2026-08-01T10:00:00'), (2, 1, 2, '2025-08-01T10:00:00'), (6, 2, 1, '2026-08-01T10:00:00');
INSERT INTO Parish.Council (ParishId, IsDeleted) VALUES (1, 0), (1, 0), (2, 0); INSERT INTO Parish.Association (ParishId, IsDeleted) VALUES (1, 0); INSERT INTO Parish.Community (ParishId, IsDeleted) VALUES (1, 0), (1, 1);
INSERT INTO Parish.Institution (ParishId, IsDeleted) VALUES (1, 0), (1, 0);
-- P1 members (Dec 2026 world: today 2026-12-10): Adam 12-12 adult, Beth 12-31 adult, Carl 2015 child, Dan 2009 (17), Eve 2008-12-20 (turns 18 on the 20th: still 17 today), Fay 2008-12-10 (18 today); archived, inactive, deleted and another parish are not counted
INSERT INTO Parish.Member (ParishId, FamilyId, FirstName, LastName, DateOfBirth, IsActive, IsArchived, IsDeleted) VALUES
 (1, 1, N'Adam', N'Adult', '1980-12-12', 1, 0, 0), (1, 1, N'Beth', N'Adult', '1990-12-31', 1, 0, 0), (1, 2, N'Carl', N'Child', '2015-12-15', 1, 0, 0), (1, 2, N'Dan', N'Teen', '2009-12-10', 1, 0, 0),
 (1, 3, N'Eve', N'Eighteen', '2008-12-20', 1, 0, 0), (1, 3, N'Fay', N'Fresh', '2008-12-10', 1, 0, 0), (1, 1, N'Gus', N'Archived', '1970-12-11', 1, 1, 0), (1, 1, N'Hal', N'Inactive', '1970-12-12', 0, 0, 0),
 (1, 1, N'Ivy', N'Deleted', '1970-12-13', 1, 0, 1), (2, 6, N'Zed', N'Other', '1970-12-12', 1, 0, 0), (1, 1, N'Kay', N'January', '1970-01-05', 1, 0, 0), (1, 1, N'Lee', N'Leap', '2000-02-29', 1, 0, 0);
-- the columns the Member Statistics tool reads: women Beth, Carl and Eve; every member created in 2020 except Adam (2026-12-05, new in the last 30 days) and Beth (2026-06-01, new this year)
UPDATE Parish.Member SET Gender = 1 WHERE FirstName IN (N'Beth', N'Carl', N'Eve'); UPDATE Parish.Member SET CreatedAt = '2020-01-01'; UPDATE Parish.Member SET CreatedAt = '2026-12-05' WHERE FirstName = N'Adam'; UPDATE Parish.Member SET CreatedAt = '2026-06-01' WHERE FirstName = N'Beth';
INSERT INTO Parish.Staff (UserId, ParishId, Code, DateOfBirth, IsArchived, IsDeleted) VALUES (401, 1, N'A', '1980-01-01', 0, 0), (402, 1, N'B', '2012-06-01', 0, 0), (403, 2, N'C', '1980-01-01', 0, 0), (404, 1, N'D', '1980-01-01', 1, 0);
INSERT INTO Parish.PastorMessage (ParishId, Message, UpdatedAt) VALUES (1, N'<p>Welcome to <em>St Mary</em>.</p>', '2026-11-30T09:00:00'), (2, N'<p>Message of ANOTHER parish.</p>', '2026-11-30T09:00:00');
INSERT INTO dbo.Language (Id, Name) VALUES (1, N'English'), (2, N'Spanish');
INSERT INTO Parish.MassType (Id, Name) VALUES (1, N'Sunday Mass'), (4, N'Feast Day');
INSERT INTO Parish.MassDay (Id, Name, IsWeekly) VALUES (1, N'Sunday', 1), (7, N'Saturday', 1);
INSERT INTO Parish.MassPlace (ParishId, Name) VALUES (1, N'Main Church'), (4, N'Chapel'), (2, N'Hall');
INSERT INTO Parish.MassSchedule (ParishId, TypeId, ScheduleDate, Description) VALUES (1, 1, NULL, NULL), (1, 4, '2026-12-24', N'Christmas Vigil'), (4, 1, NULL, NULL), (2, 1, NULL, NULL);
INSERT INTO Parish.MassScheduleDay (ScheduleId, DayId) VALUES (1, 1), (3, 7), (4, 1);
INSERT INTO Parish.MassScheduleTime (ScheduleId, RowNo, StartsAt, PlaceId, LanguageId, Note) VALUES (1, 1, '08:00', 1, 1, NULL), (1, 2, '10:30', 1, 2, N'with choir'), (2, 1, '22:00', 1, 1, NULL), (3, 1, '17:00', 2, 1, NULL), (4, 1, '09:00', 3, 1, NULL);
"@
Invoke-Batch @"
-- Announcements (today 2026-12-10). Diocese level of diocese 1: all-readers, a role-2 one, a pastor one, a future, an ended, a deleted, a ministry-head-only, one written by the secretary
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, IsDeleted, CreatedBy) VALUES
 (1, NULL, N'D open to all', N'Text of the open announcement.', '2026-12-01', NULL, 0, 101), (1, NULL, N'D for secretaries', N'Secretary text.', '2026-12-05', NULL, 0, 101), (1, NULL, N'D for pastors', N'Pastor text.', '2026-12-03', '2026-12-31', 0, 101),
 (1, NULL, N'D future', N'Not yet.', '2026-12-20', NULL, 0, 101), (1, NULL, N'D ended', N'Over.', '2026-11-01', '2026-11-30', 0, 101), (1, NULL, N'D deleted', N'Gone.', '2026-12-01', NULL, 1, 101),
 (1, NULL, N'D ministries only', N'Heads only.', '2026-12-02', NULL, 0, 101), (1, NULL, N'D written by secretary', N'Mine.', '2026-12-04', NULL, 0, 102),
 (2, NULL, N'OTHER diocese open', N'Other diocese text.', '2026-12-01', NULL, 0, 103), (1, NULL, N'D parish level', N'For the parishes.', '2026-12-06', NULL, 0, 101), (1, NULL, N'D members', N'For members.', '2026-12-07', NULL, 0, 101);
INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId)
SELECT a.Id, x.AudienceId FROM dbo.Announcement AS a INNER JOIN (VALUES (N'D open to all', -1), (N'D for secretaries', 2), (N'D for pastors', 6), (N'D future', -1), (N'D ended', -1), (N'D deleted', -1), (N'D ministries only', -5),
 (N'D written by secretary', 6), (N'OTHER diocese open', -1), (N'D parish level', -3), (N'D members', 10)) AS x (Title, AudienceId) ON x.Title = a.Title;
-- parish level of parish 1 and 2
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, IsDeleted, CreatedBy) VALUES
 (1, 1, N'P1 open to all', N'Parish open.', '2026-12-08', NULL, 0, 201), (1, 1, N'P1 members', N'Members only.', '2026-12-08', NULL, 0, 201), (1, 1, N'P1 pastors', N'Pastors only.', '2026-12-08', NULL, 0, 201),
 (1, 1, N'P1 deleted', N'Gone.', '2026-12-08', NULL, 1, 201), (1, 2, N'P2 open to all', N'Other parish.', '2026-12-08', NULL, 0, 202);
INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId)
SELECT a.Id, x.AudienceId FROM dbo.Announcement AS a INNER JOIN (VALUES (N'P1 open to all', -1), (N'P1 members', 10), (N'P1 pastors', 6), (N'P1 deleted', -1), (N'P2 open to all', -1)) AS x (Title, AudienceId) ON x.Title = a.Title;
-- Events: PublishAt in the past of any clock, today in the tests is 2026-12-10 (next30 = 12-10 to 01-08)
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, VenueName, Recurrence, RecurrenceUntil, ShortDescription, Status, PublishAt, ExpiresAt, AllParishes, IsDeleted) VALUES
 (1, NULL, 1, N'E diocesan mass', '2026-12-15', '2026-12-15', 0, '10:00', '11:30', N'Cathedral', 0, NULL, N'A mass for all parishes.', 2, '2020-01-01', NULL, 1, 0),
 (1, NULL, 1, N'E draft', '2026-12-16', '2026-12-16', 1, NULL, NULL, NULL, 0, NULL, N'Draft.', 1, '2020-01-01', NULL, 1, 0),
 (1, NULL, 1, N'E expired', '2026-12-17', '2026-12-17', 1, NULL, NULL, NULL, 0, NULL, N'Expired.', 2, '2020-01-01', '2021-01-01', 1, 0),
 (1, NULL, 1, N'E not yet published', '2026-12-18', '2026-12-18', 1, NULL, NULL, NULL, 0, NULL, N'Later.', 2, '2099-01-01', NULL, 1, 0),
 (1, NULL, 1, N'E deleted', '2026-12-19', '2026-12-19', 1, NULL, NULL, NULL, 0, NULL, N'Deleted.', 2, '2020-01-01', NULL, 1, 1),
 (1, NULL, 1, N'E pastors only', '2026-12-21', '2026-12-21', 1, NULL, NULL, NULL, 0, NULL, N'For pastors.', 2, '2020-01-01', NULL, 1, 0),
 (1, NULL, 1, N'E past', '2026-12-01', '2026-12-01', 1, NULL, NULL, NULL, 0, NULL, N'Past.', 2, '2020-01-01', NULL, 1, 0),
 (1, NULL, 1, N'E far', '2027-03-01', '2027-03-01', 1, NULL, NULL, NULL, 0, NULL, N'Far.', 2, '2020-01-01', NULL, 1, 0),
 (1, NULL, 1, N'E weekly', '2026-11-05', '2026-11-05', 0, '19:00', NULL, N'Hall', 1, '2027-02-04', N'Every Thursday.', 2, '2020-01-01', NULL, 1, 0),
 (2, NULL, 1, N'E OTHER diocese', '2026-12-15', '2026-12-15', 1, NULL, NULL, NULL, 0, NULL, N'Other.', 2, '2020-01-01', NULL, 1, 0),
 (1, NULL, 1, N'E for parish 2 only', '2026-12-22', '2026-12-22', 1, NULL, NULL, NULL, 0, NULL, N'Targeted.', 2, '2020-01-01', NULL, 0, 0),
 (1, 1, 1, N'E parish 1 own', '2026-12-20', '2026-12-20', 1, NULL, NULL, N'Parish hall', 0, NULL, N'Own event.', 2, '2020-01-01', NULL, 0, 0),
 (1, 2, 1, N'E parish 2 own', '2026-12-20', '2026-12-20', 1, NULL, NULL, NULL, 0, NULL, N'Other parish.', 2, '2020-01-01', NULL, 0, 0);
INSERT INTO dbo.ChurchEventRole (ChurchEventId, RoleId) SELECT e.Id, 6 FROM dbo.ChurchEvent AS e WHERE e.Title = N'E pastors only';
INSERT INTO dbo.ChurchEventParish (ChurchEventId, ParishId) SELECT e.Id, 2 FROM dbo.ChurchEvent AS e WHERE e.Title = N'E for parish 2 only';
"@
Write-Host '--- seeded'

$D = @{ DioceseId = 1; ParishId = $null; Today = '2026-12-10' }
function Diocese([int]$User, [int]$Role, [hashtable]$Extra = @{}) { $p = @{ DioceseId = 1; ParishId = $null; UserId = $User; RoleId = $Role; Today = '2026-12-10' }; foreach ($k in $Extra.Keys) { $p[$k] = $Extra[$k] }; return $p }
function Parish([int]$Parish, [int]$User, [int]$Role, [hashtable]$Extra = @{}) { $p = @{ DioceseId = $null; ParishId = $Parish; UserId = $User; RoleId = $Role; Today = '2026-12-10' }; foreach ($k in $Extra.Keys) { $p[$k] = $Extra[$k] }; return $p }

# ---- core: audit, today, period, right ------------------------------------------------------------------------------------------------------------------------
Write-Host '--- core'
Test-Check 'audit table: no column can hold returned data (only ids, codes, counts, time)' (Invoke-Sql "SELECT STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY c.column_id) FROM sys.columns AS c WHERE c.object_id = OBJECT_ID(N'AIAssistant.DataToolExecution')") 'Id,AccountId,UserId,PortalCode,ToolCode,Outcome,ResultRows,DurationMs,ConversationId,CreatedAt'
$audit = { param($tool) $c = $connection.CreateCommand(); $c.CommandType = 'StoredProcedure'; $c.CommandText = 'AIAssistant.usp_DataToolAudit_Manage'; [void]$c.Parameters.AddWithValue('@ActionId', 1); [void]$c.Parameters.AddWithValue('@AccountId', 5); [void]$c.Parameters.AddWithValue('@UserId', 101)
           [void]$c.Parameters.AddWithValue('@PortalCode', 'diocese'); [void]$c.Parameters.AddWithValue('@ToolCode', $tool); [void]$c.Parameters.AddWithValue('@Outcome', 1); [void]$c.Parameters.AddWithValue('@ResultRows', 3); [void]$c.Parameters.AddWithValue('@DurationMs', 12); return $c.ExecuteScalar() }
Test-Check 'audit: a plain tool code is stored' ([bool](& $audit 'GetBirthdays')) 'True'
Test-Check 'audit: the row holds the values given' (Invoke-Sql "SELECT CONCAT(ToolCode, ':', Outcome, ':', ResultRows, ':', DurationMs, ':', PortalCode) FROM AIAssistant.DataToolExecution") 'GetBirthdays:1:3:12:diocese'
Test-Throws 'audit: a tool code with a space or a name is refused (50003)' { & $audit 'Get Birthdays of John Smith' } '50003'
Test-Throws 'audit: a tool code with punctuation is refused (50003)' { & $audit "x'; DROP TABLE a;--" } '50003'
Test-Throws 'audit: an unknown ActionId is refused (50001)' { Invoke-Sql "EXEC AIAssistant.usp_DataToolAudit_Manage @ActionId = 2" } '50001'
Test-Check 'audit: only the one good row exists' (Invoke-Sql 'SELECT COUNT(1) FROM AIAssistant.DataToolExecution') 1

Test-Check 'today: New York 03:00 UTC on 10 Dec is still 9 Dec (EST)' (Invoke-Sql "SELECT CONVERT(char(10), Today, 23) FROM AIAssistant.fn_DataTool_Today(1, NULL, '2026-12-10T03:00:00')") '2026-12-09'
Test-Check 'today: New York 05:00 UTC on 10 Dec is 10 Dec' (Invoke-Sql "SELECT CONVERT(char(10), Today, 23) FROM AIAssistant.fn_DataTool_Today(1, NULL, '2026-12-10T05:00:00')") '2026-12-10'
Test-Check 'today: Honolulu 09:59 UTC on 10 Dec is 9 Dec (HST, UTC-10)' (Invoke-Sql "SELECT CONVERT(char(10), Today, 23) FROM AIAssistant.fn_DataTool_Today(3, NULL, '2026-12-10T09:59:00')") '2026-12-09'
Test-Check 'today: Honolulu 10:00 UTC on 10 Dec is 10 Dec' (Invoke-Sql "SELECT CONVERT(char(10), Today, 23) FROM AIAssistant.fn_DataTool_Today(3, NULL, '2026-12-10T10:00:00')") '2026-12-10'
Test-Check 'today: no zone set falls back to the UTC day and says UTC' (Invoke-Sql "SELECT CONCAT(CONVERT(char(10), Today, 23), ' ', TimeZoneId) FROM AIAssistant.fn_DataTool_Today(2, NULL, '2026-12-10T03:00:00')") '2026-12-10 UTC'
Test-Check 'today: the parish uses the zone of its diocese (parish 5 is in Honolulu)' (Invoke-Sql "SELECT CONCAT(CONVERT(char(10), Today, 23), ' ', TimeZoneId) FROM AIAssistant.fn_DataTool_Today(0, 5, '2026-12-10T09:00:00')") '2026-12-09 Pacific/Honolulu'
Test-Check 'today: daylight saving, New York 06:59 UTC on 8 Mar 2026 is 1:59 EST on 8 Mar; 07:00 UTC is 3:00 EDT' (Invoke-Sql "SELECT CONCAT(CONVERT(char(10), a.Today, 23), ' ', CONVERT(char(10), b.Today, 23)) FROM AIAssistant.fn_DataTool_Today(1, NULL, '2026-03-08T06:59:00') AS a CROSS JOIN AIAssistant.fn_DataTool_Today(1, NULL, '2026-03-08T07:00:00') AS b") '2026-03-08 2026-03-08'
Test-Check 'today: 1 Nov 2026 04:30 UTC in New York is still 1 Nov (00:30 EDT), 31 Oct 23:59 UTC is 31 Oct' (Invoke-Sql "SELECT CONCAT(CONVERT(char(10), a.Today, 23), ' ', CONVERT(char(10), b.Today, 23)) FROM AIAssistant.fn_DataTool_Today(1, NULL, '2026-11-01T04:30:00') AS a CROSS JOIN AIAssistant.fn_DataTool_Today(1, NULL, '2026-10-31T23:59:00') AS b") '2026-11-01 2026-10-31'

$period = { param($day, $code, $default) Invoke-Sql "SELECT CONCAT(PeriodCode, ' ', CONVERT(char(10), PeriodStart, 23), ' ', CONVERT(char(10), PeriodEnd, 23)) FROM AIAssistant.fn_DataTool_Period('$day', $code, $default)" }
Test-Check 'period: today' (& $period '2026-12-10' "'today'" 'NULL') 'today 2026-12-10 2026-12-10'
Test-Check 'period: week of a Thursday is Monday to Sunday' (& $period '2026-12-10' "'week'" 'NULL') 'week 2026-12-07 2026-12-13'
Test-Check 'period: week of a Monday' (& $period '2026-12-07' "'week'" 'NULL') 'week 2026-12-07 2026-12-13'
Test-Check 'period: week of a Sunday' (& $period '2026-12-13' "'week'" 'NULL') 'week 2026-12-07 2026-12-13'
Test-Check 'period: week across the new year' (& $period '2027-01-01' "'week'" 'NULL') 'week 2026-12-28 2027-01-03'
Test-Check 'period: month' (& $period '2026-12-10' "'month'" 'NULL') 'month 2026-12-01 2026-12-31'
Test-Check 'period: month of a leap February' (& $period '2028-02-15' "'month'" 'NULL') 'month 2028-02-01 2028-02-29'
Test-Check 'period: month of a short February' (& $period '2027-02-15' "'month'" 'NULL') 'month 2027-02-01 2027-02-28'
Test-Check 'period: next30 is today and 29 days after, over the year end' (& $period '2026-12-20' "'next30'" 'NULL') 'next30 2026-12-20 2027-01-18'
Test-Check 'period: next7 is today and the 6 days after (script 034)' (& $period '2026-12-16' "'next7'" 'NULL') 'next7 2026-12-16 2026-12-22'
Test-Check 'period: next7 over the year end' (& $period '2026-12-28' "'next7'" 'NULL') 'next7 2026-12-28 2027-01-03'
Test-Check 'period: on Wednesday 16 Dec the week starts on the 14th (it holds days that have passed) and next7 does not (QC IMP-63)' (& $period '2026-12-16' "'week'" 'NULL') 'week 2026-12-14 2026-12-20'
Test-Check 'period: next7 as the default of a tool' (& $period '2026-12-16' 'NULL' "'next7'") 'next7 2026-12-16 2026-12-22'
Test-Check 'period: an unknown code uses the default' (& $period '2026-12-10' "'year'" "'week'") 'week 2026-12-07 2026-12-13'
Test-Check 'period: no code and no default is next30' (& $period '2026-12-10' 'NULL' 'NULL') 'next30 2026-12-10 2027-01-08'

$right = { param($portal, $dio, $par, $user, $role, $feature) Invoke-Sql "SELECT AIAssistant.fn_DataTool_Right('$portal', $dio, $par, $user, $role, $feature)" }
Test-Check 'right diocese: the admin has Read/Write on 6' (& $right 'diocese' 1 0 101 1 6) 1
Test-Check 'right diocese: the secretary has Read Only on 1' (& $right 'diocese' 1 0 102 2 1) 2
Test-Check 'right diocese: an explicit Deny row is 0' (& $right 'diocese' 1 0 102 2 5) 0
Test-Check 'right diocese: no row is 0' (& $right 'diocese' 1 0 102 2 6) 0
Test-Check 'right diocese: a user of ANOTHER diocese is 0 on this diocese' (& $right 'diocese' 1 0 103 1 6) 0
Test-Check 'right diocese: a locked account is 0' (& $right 'diocese' 1 0 104 1 6) 0
Test-Check 'right diocese: an inactive account is 0' (& $right 'diocese' 1 0 105 1 6) 0
Test-Check 'right diocese: an account without Diocese portal access is 0' (& $right 'diocese' 1 0 106 1 6) 0
Test-Check 'right diocese: a role the user does not hold is 0' (& $right 'diocese' 1 0 102 1 6) 0
Test-Check 'right diocese: a held extra role (dbo.UserRole) is accepted, and has its own rights (none yet)' (& $right 'diocese' 1 0 102 6 6) 0
Test-Check 'right diocese: an unknown user is 0' (& $right 'diocese' 1 0 9999 1 6) 0
Test-Check 'right: an unknown portal is 0' (& $right 'event' 1 1 101 1 6) 0
Test-Check 'right parish: the default row gives Read/Write' (& $right 'parish' 0 1 201 1 72) 1
Test-Check 'right parish: the parish own row (Deny) wins over the default' (& $right 'parish' 0 1 201 1 100) 0
Test-Check 'right parish: another parish keeps the default' (& $right 'parish' 0 2 202 1 100) 1
Test-Check 'right parish: a user of ANOTHER parish is 0' (& $right 'parish' 0 1 202 1 72) 0
Test-Check 'right parish: the member role reads announcements (default row)' (& $right 'parish' 0 1 204 10 21) 2
Test-Check 'right parish: the member role has no right on staff' (& $right 'parish' 0 1 204 10 7) 0
Invoke-Batch 'UPDATE Parish.ModuleFeature SET IsActive = 0 WHERE Id = 57'
Test-Check 'right parish: an inactive feature is 0' (& $right 'parish' 0 1 201 1 57) 0
Invoke-Batch 'UPDATE Parish.ModuleFeature SET IsActive = 1 WHERE Id = 57'
Test-Check 'right parish: the feature is back' (& $right 'parish' 0 1 201 1 57) 1
$rights = { param($portal, $dio, $par, $user, $role, $ids) @(Invoke-Tool 'usp_DataTool_Rights' @{ PortalCode = $portal; DioceseId = $dio; ParishId = $par; UserId = $user; RoleId = $role; FeatureIds = $ids }) }
$c = $connection.CreateCommand(); $c.CommandType = 'StoredProcedure'; $c.CommandText = 'AIAssistant.usp_DataTool_Rights'
foreach ($pair in @{ PortalCode = 'diocese'; DioceseId = 1; ParishId = 0; UserId = 102; RoleId = 2; FeatureIds = '1,5,6,10,14,abc,,60' }.GetEnumerator()) { [void]$c.Parameters.AddWithValue("@$($pair.Key)", $pair.Value) }
$t = New-Object System.Data.DataTable; [void](New-Object System.Data.SqlClient.SqlDataAdapter $c).Fill($t)
Test-Check 'usp_DataTool_Rights: the secretary reads features 1 and 10 only (14 is an explicit Deny row, 5 and 6 and 60 have no row, the list may hold junk)' ((@($t.Rows | ForEach-Object { $_['FeatureId'] }) -join ',')) '1,10'

# ---- diocese tools ---------------------------------------------------------------------------------------------------------------------------------------------
Write-Host '--- diocese tools'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBishopMessage' (Diocese 101 1)
Test-Check 'bishop message: the admin gets outcome 1, one row' "$($r.Header['Outcome']) $($r.Header['TotalCount']) $($r.Rows.Count)" '1 1 1'
Test-Check 'bishop message: the text of THIS diocese, with its date' "$($r.Rows[0]['Detail'].Contains('Diocese One')) $($r.Rows[0]['Detail'].Contains('OTHER')) $(([datetime]$r.Rows[0]['OnDate']).ToString('yyyy-MM-dd'))" 'True False 2026-12-01'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBishopMessage' (Diocese 102 2)
Test-Check 'bishop message: the secretary (Dashboard Read Only) may read it' "$($r.Header['Outcome']) $($r.Rows.Count)" '1 1'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBishopMessage' (Diocese 103 1)
Test-Check 'bishop message: a user of ANOTHER diocese asking for diocese 1 is denied, no data' "$($r.Header['Outcome']) $($r.Header['TotalCount']) $($r.Rows.Count)" '2 0 0'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBishopMessage' (Diocese 104 1)
Test-Check 'bishop message: a locked account is denied' $r.Header['Outcome'] 2
$r = Invoke-Tool 'usp_DataTool_DioceseGetBishopMessage' @{ DioceseId = 2; ParishId = $null; UserId = 103; RoleId = 1 }
Test-Check 'bishop message: diocese 2 gets its own message, never diocese 1 text' "$($r.Rows[0]['Detail'].Contains('OTHER')) $($r.Rows[0]['Detail'].Contains('Diocese One'))" 'True False'
Invoke-Batch 'DELETE FROM Diocese.BishopMessage WHERE DioceseId = 1'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBishopMessage' (Diocese 101 1)
Test-Check 'bishop message: none saved is outcome 1 with a total of 0' "$($r.Header['Outcome']) $($r.Header['TotalCount'])" '1 0'
Invoke-Batch "INSERT INTO Diocese.BishopMessage (DioceseId, Message, UpdatedAt) VALUES (1, N'<p>Dear friends of <strong>Diocese One</strong>, peace be with you.</p>', '2026-12-01T10:00:00')"

$r = Invoke-Tool 'usp_DataTool_DioceseGetDioceseOverview' (Diocese 101 1)
$o = @{}; foreach ($row in $r.Rows) { $o[$row['Label']] = $row['Number'] }
Test-Check 'overview: outcome 1' $r.Header['Outcome'] 1
Test-Check 'overview: parishes 2, missions 1, vicariates 2 (deleted and other diocese left out)' "$($o['Parishes']) $($o['Mission parishes']) $($o['Vicariates'])" '2 1 2'
Test-Check 'overview: pastors 5 (the bishop role included, the deleted and other diocese left out), staff 1' "$($o['Pastors']) $($o['Staff'])" '5 1'
Test-Check 'overview: religious men 1, women 1, seminarians 1' "$($o['Religious men']) $($o['Religious women']) $($o['Seminarians'])" '1 1 1'
Test-Check 'overview: institutes 2, ministries 2, programs 1' "$($o['Institutes']) $($o['Ministry bodies']) $($o['Programs'])" '2 2 1'
Test-Check 'overview: families 5 and members 9 across the diocese parishes (not other dioceses, archived or deleted)' "$($o['Families in the parishes']) $($o['Members in the parishes'])" '5 9'
Test-Check 'overview: no congregation row while that table does not exist' $o.ContainsKey('Congregations present') 'False'
$r = Invoke-Tool 'usp_DataTool_DioceseGetDioceseOverview' (Diocese 103 1)
Test-Check 'overview: another diocese user is denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'

$r = Invoke-Tool 'usp_DataTool_DioceseGetRecentAnnouncements' (Diocese 101 1)
Test-Check 'announcements: the admin sees every current announcement of the diocese level (7), newest first, total 7' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '7 | D members|D parish level|D for secretaries|D written by secretary|D for pastors|D ministries only|D open to all'
Test-Check 'announcements: nothing future, ended, deleted, parish-level or of another diocese' ((Get-AllText $r) -match 'future|ended|deleted|OTHER|P1 ') 'False'
Test-Check 'announcements: the text is given (first 2000 characters) with its first and last day' "$($r.Rows[5]['Detail']) $(([datetime]$r.Rows[2]['OnDate']).ToString('yyyy-MM-dd'))" 'Heads only. 2026-12-05'
$r = Invoke-Tool 'usp_DataTool_DioceseGetRecentAnnouncements' (Diocese 102 2)
Test-Check 'announcements: the secretary has no Announcements right (Deny row): denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'
Invoke-Batch 'UPDATE Diocese.ModuleRight SET AccessRight = 2 WHERE DioceseId = 1 AND RoleId = 2 AND FeatureId = 5'
$r = Invoke-Tool 'usp_DataTool_DioceseGetRecentAnnouncements' (Diocese 102 2)
Test-Check 'announcements: with Read Only the secretary (roles 2 and the held role 6) sees the All one, the role-2 one, the pastor one and the one it wrote (4), not the ministry-head one' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '4 | D for secretaries|D written by secretary|D for pastors|D open to all'
Invoke-Batch 'UPDATE Diocese.ModuleRight SET AccessRight = 0 WHERE DioceseId = 1 AND RoleId = 2 AND FeatureId = 5'
$r = Invoke-Tool 'usp_DataTool_DioceseGetRecentAnnouncements' (Diocese 107 4 @{ Limit = 2 })
Test-Check 'announcements: the Bishop sees all (7); the row cap gives 2 rows and the real total 7' "$($r.Header['TotalCount']) $($r.Rows.Count)" '7 2'
$r = Invoke-Tool 'usp_DataTool_DioceseGetRecentAnnouncements' (Diocese 101 1 @{ Limit = 0 })
Test-Check 'announcements: a limit of 0 means the default 20 (all 7 rows)' $r.Rows.Count 7
$r = Invoke-Tool 'usp_DataTool_DioceseGetRecentAnnouncements' (Diocese 101 1 @{ Limit = 5000 })
Test-Check 'announcements: a limit above 50 is capped at 50 (all 7 rows)' $r.Rows.Count 7

$bd = Diocese 101 1
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' $bd
Test-Check 'birthdays: month of Dec 2026, period dates and zone are given' "$(([datetime]$r.Header['PeriodStart']).ToString('yyyy-MM-dd')) $(([datetime]$r.Header['PeriodEnd']).ToString('yyyy-MM-dd')) $($r.Header['TimeZoneId'])" '2026-12-01 2026-12-31 America/New_York'
Test-Check 'birthdays: total 7 (adults 301, 303, Rita, Marco; the minor clergy 302, the placeholder date 304 and the seminarian child Tom)' "$($r.Header['TotalCount']) withheld $($r.Header['WithheldCount']) rows $($r.Rows.Count)" '7 withheld 3 rows 4'
Test-Check 'birthdays: the adults, in day order' (Get-Labels $r) 'Sam Staff|Peter Pastor|Rita Religious|Marco Religious'
$text = Get-AllText $r
Test-Check 'birthdays: a person who is not an adult is NEVER named (Anna Assoc, Old Placeholder, Tom Seminarian)' ($text -match 'Anna|Assoc|Placeholder|Tom|Seminarian') 'False'
Test-Check 'birthdays: no other diocese, no deleted person (Other, Gone)' ($text -match 'Other|Gone') 'False'
Test-Check 'birthdays: no year of birth in any row (1970, 1985, 1960, 1955, 1899, 2012, 2010)' ($text -match '1970|1985|1960|1955|1899|2012|2010') 'False'
Test-Check 'birthdays: the role is the detail, the day is in the period' "$($r.Rows[1]['Detail']) $(([datetime]$r.Rows[1]['OnDate']).ToString('yyyy-MM-dd'))" 'Pastor 2026-12-15'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 101 1 @{ Limit = 2 })
Test-Check 'birthdays: the row cap gives 2 rows and the real total 7' "$($r.Header['TotalCount']) $($r.Rows.Count)" '7 2'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 101 1 @{ Period = 'week' })
Test-Check 'birthdays: week 7 to 13 Dec has only the placeholder date of 12 Dec (counted, withheld, not named)' "$($r.Header['TotalCount']) $($r.Rows.Count)" '1 0'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 101 1 @{ Period = 'today' })
Test-Check 'birthdays: today (10 Dec) has nobody' $r.Header['TotalCount'] 0
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 101 1 @{ Period = 'next30'; Today = '2026-12-20' })
Test-Check 'birthdays: next30 from 20 Dec runs over the year end (Rita 25 Dec, Marco 30 Dec; Anna 20 Dec is a minor)' "$($r.Header['TotalCount']) $($r.Header['WithheldCount']) | $(Get-Labels $r)" '3 1 | Rita Religious|Marco Religious'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 101 1 @{ Period = 'month'; Today = '2027-02-10' })
Test-Check 'birthdays: a 29 February birthday is celebrated on 28 February in a year that is not a leap year' "$(Get-Labels $r) $(([datetime]$r.Rows[0]['OnDate']).ToString('yyyy-MM-dd'))" 'Leap Pastor 2027-02-28'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 101 1 @{ Period = 'month'; Today = '2028-02-10' })
Test-Check 'birthdays: and on 29 February in a leap year' "$(Get-Labels $r) $(([datetime]$r.Rows[0]['OnDate']).ToString('yyyy-MM-dd'))" 'Leap Pastor 2028-02-29'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 102 2)
Test-Check 'birthdays: the secretary has none of the people pages: denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'
Invoke-Batch 'UPDATE Diocese.ModuleRight SET AccessRight = 2 WHERE DioceseId = 1 AND RoleId = 2 AND FeatureId = 14'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 102 2)
Test-Check 'birthdays: Read Only on the Pastors page is enough (as the Dashboard)' $r.Header['Outcome'] 1
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' (Diocese 103 1)
Test-Check 'birthdays: a user of another diocese is denied for diocese 1' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'
$r = Invoke-Tool 'usp_DataTool_DioceseGetBirthdays' @{ DioceseId = 2; ParishId = $null; UserId = 103; RoleId = 1; Today = '2026-12-10' }
Test-Check 'birthdays: diocese 2 sees only its own people (pastor 305 on 16 Dec, sister on 26 Dec)' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '2 | Other Pastor|Other Sister'

$r = Invoke-Tool 'usp_DataTool_DioceseFindParish' (Diocese 101 1 @{ Search = 'St' })
Test-Check 'find parish: St gives St Mary Parish, St Joseph Parish and the mission only with the mission right (all three: admin holds 11)' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '3 | St Anne Mission (mission parish)|St Joseph Parish|St Mary Parish'
Test-Check 'find parish: another diocese St Mary Church is never returned' ((Get-AllText $r) -match 'Church|Elsewhere') 'False'
Test-Check 'find parish: city, state, pastor and parish office phone' ($r.Rows | Where-Object { $_['Label'] -eq 'St Mary Parish' } | ForEach-Object { $_['Detail'] }) 'Springfield, Ohio; Pastor: Peter Pastor; Phone: 555-0101'
$r = Invoke-Tool 'usp_DataTool_DioceseFindParish' (Diocese 101 1 @{ Search = 'joseph' })
Test-Check 'find parish: a word of the name matches, any case' (Get-Labels $r) 'St Joseph Parish'
$r = Invoke-Tool 'usp_DataTool_DioceseFindParish' (Diocese 102 2 @{ Search = 'St' })
Test-Check 'find parish: the secretary (parish page Read Only, no mission right) gets no mission' "$($r.Header['Outcome']) $($r.Header['TotalCount']) | $(Get-Labels $r)" '1 2 | St Joseph Parish|St Mary Parish'
$r = Invoke-Tool 'usp_DataTool_DioceseFindParish' (Diocese 101 1 @{ Search = '%%' })
Test-Check 'find parish: a wildcard in the text is a plain character, not "everything"' $r.Header['TotalCount'] 0
$r = Invoke-Tool 'usp_DataTool_DioceseFindParish' (Diocese 101 1 @{ Search = 'S' })
Test-Check 'find parish: one character is too short, no rows' $r.Header['TotalCount'] 0
$r = Invoke-Tool 'usp_DataTool_DioceseFindParish' (Diocese 101 1 @{ Search = 'St'; Limit = 1 })
Test-Check 'find parish: the row cap gives 1 row, the real total 3' "$($r.Header['TotalCount']) $($r.Rows.Count)" '3 1'
$r = Invoke-Tool 'usp_DataTool_DioceseFindParish' (Diocese 103 1 @{ Search = 'St' })
Test-Check 'find parish: another diocese user is denied for diocese 1' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'

$r = Invoke-Tool 'usp_DataTool_DioceseGetUpcomingEvents' (Diocese 101 1)
Test-Check 'events: next30 from 10 Dec: the live diocese events whose audience includes the admin (mass, weekly, the parish-2-only one)' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '3 | E weekly|E diocesan mass|E for parish 2 only'
Test-Check 'events: no draft, expired, not yet published, deleted, past, far, pastors-only, other diocese or parish-level event' ((Get-AllText $r) -match 'draft|expired|not yet|deleted|past|far|pastors|OTHER|parish 1|parish 2 own') 'False'
Test-Check 'events: time, venue and text; the weekly one says it repeats' "$($r.Rows[0]['Detail']) | $($r.Rows[1]['Detail'])" 'Time 19:00; Hall; Repeats weekly until 2027-02-04; Every Thursday. | Time 10:00 to 11:30; Cathedral; A mass for all parishes.'
$r = Invoke-Tool 'usp_DataTool_DioceseGetUpcomingEvents' (Diocese 101 1 @{ Period = 'today' })
Test-Check 'events: today only has the weekly event whose range touches today (a repeating event is given once)' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '1 | E weekly'
$r = Invoke-Tool 'usp_DataTool_DioceseGetUpcomingEvents' (Diocese 101 6 @{})
Test-Check 'events: a role the user does not hold (6 for user 101) is denied' $r.Header['Outcome'] 2
Invoke-Batch 'INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight) VALUES (1, 6, 60, 2)'
$r = Invoke-Tool 'usp_DataTool_DioceseGetUpcomingEvents' (Diocese 102 6 @{})
Test-Check 'events: held role 6 now sees the pastors-only event too (4)' "$($r.Header['Outcome']) $($r.Header['TotalCount'])" '1 4'
Invoke-Batch 'DELETE FROM Diocese.ModuleRight WHERE DioceseId = 1 AND RoleId = 6 AND FeatureId = 60'
$r = Invoke-Tool 'usp_DataTool_DioceseGetUpcomingEvents' (Diocese 103 1)
Test-Check 'events: another diocese user is denied for diocese 1' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'
$r = Invoke-Tool 'usp_DataTool_DioceseGetUpcomingEvents' (Diocese 101 1 @{ Period = 'next30'; Today = '2027-03-01'; Limit = 1 })
Test-Check 'events: a window with the far event (1 Mar 2027) and the row cap' "$($r.Header['TotalCount']) $($r.Rows.Count) $(Get-Labels $r)" '1 1 E far'

# ---- parish tools ----------------------------------------------------------------------------------------------------------------------------------------------
Write-Host '--- parish tools'
$r = Invoke-Tool 'usp_DataTool_ParishGetPastorMessage' (Parish 1 201 1)
Test-Check 'pastor message: the message of THIS parish' "$($r.Header['Outcome']) $($r.Rows[0]['Detail'].Contains('St Mary')) $($r.Rows[0]['Detail'].Contains('ANOTHER'))" '1 True False'
$r = Invoke-Tool 'usp_DataTool_ParishGetPastorMessage' (Parish 1 202 1)
Test-Check 'pastor message: a user of parish 2 asking for parish 1 is denied, no data' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'
$r = Invoke-Tool 'usp_DataTool_ParishGetPastorMessage' (Parish 1 204 10)
Test-Check 'pastor message: the member role has no right on the Pastor Message page: denied' $r.Header['Outcome'] 2
$r = Invoke-Tool 'usp_DataTool_ParishGetPastorMessage' (Parish 2 202 1)
Test-Check 'pastor message: parish 2 gets only its own message' "$($r.Rows[0]['Detail'].Contains('ANOTHER')) $($r.Rows[0]['Detail'].Contains('St Mary'))" 'True False'

$r = Invoke-Tool 'usp_DataTool_ParishGetParishOverview' (Parish 1 201 1)
$o = @{}; foreach ($row in $r.Rows) { $o[$row['Label']] = $row['Number'] }
Test-Check 'parish overview: missions 1, families 4 (live), members 9 (not archived, not deleted; the inactive one counts as the Dashboard does), councils 2, associations 1, communities 1' "$($o['Mission parishes']) $($o['Families']) $($o['Members']) $($o['Councils']) $($o['Associations']) $($o['Communities'])" '1 4 9 2 1 1'
Test-Check 'parish overview: the institutions tile is left out (the parish row denies feature 100)' $o.ContainsKey('Institutions') 'False'
$r = Invoke-Tool 'usp_DataTool_ParishGetParishOverview' (Parish 2 202 1)
Test-Check 'parish overview: parish 2 has the institutions tile (0) and its own counts only (families 2, members 1)' "$(@($r.Rows | Where-Object { $_['Label'] -eq 'Institutions' }).Count) $(@($r.Rows | Where-Object { $_['Label'] -eq 'Families' } | ForEach-Object { $_['Number'] })) $(@($r.Rows | Where-Object { $_['Label'] -eq 'Members' } | ForEach-Object { $_['Number'] }))" '1 2 1'
$r = Invoke-Tool 'usp_DataTool_ParishGetParishOverview' (Parish 1 204 10)
Test-Check 'parish overview: the member role sees only the Families tile (its own page right)' "$($r.Header['Outcome']) | $(Get-Labels $r)" '1 | Families'

$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 201 1)
Test-Check 'member birthdays: December 2026 total 6, withheld 3 (Carl 11, Dan 17, Eve 17 today), 3 named' "$($r.Header['TotalCount']) $($r.Header['WithheldCount']) $($r.Rows.Count)" '6 3 3'
Test-Check 'member birthdays: adults in day order (Fay is 18 today, 10 Dec)' (Get-Labels $r) 'Fay Fresh|Adam Adult|Beth Adult'
$text = Get-AllText $r
Test-Check 'member birthdays: no minor is named (Carl, Dan, Eve)' ($text -match 'Carl|Child|Dan|Teen|Eve|Eighteen') 'False'
Test-Check 'member birthdays: no archived, inactive, deleted member and no other parish (Gus, Hal, Ivy, Zed)' ($text -match 'Gus|Hal|Ivy|Zed|Archived|Inactive|Deleted|Other') 'False'
Test-Check 'member birthdays: no birth year in any row' ($text -match '1980|1990|2008|2009|2015') 'False'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 201 1 @{ Period = 'week' })
Test-Check 'member birthdays: the week 7 to 13 Dec has Fay (10 Dec, 18 today) and Dan the teen (withheld), and Adam (12 Dec)' "$($r.Header['TotalCount']) $($r.Header['WithheldCount']) | $(Get-Labels $r)" '3 1 | Fay Fresh|Adam Adult'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 201 1 @{ Period = 'today' })
Test-Check 'member birthdays: today (10 Dec): Fay is named, Dan is withheld' "$($r.Header['TotalCount']) $($r.Header['WithheldCount']) | $(Get-Labels $r)" '2 1 | Fay Fresh'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 201 1 @{ Period = 'next30'; Today = '2026-12-20' })
Test-Check 'member birthdays: next30 from 20 Dec runs into January (Kay 5 Jan; Eve 20 Dec is 18 on that day, she is an adult then)' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '3 | Eve Eighteen|Beth Adult|Kay January'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 201 1 @{ Period = 'next7'; Today = '2026-12-20' })
Test-Check 'member birthdays: next7 from 20 Dec is 20 to 26 Dec (script 034): Eve only, not Beth (31 Dec) or Kay (5 Jan)' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '1 | Eve Eighteen'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 201 1 @{ Period = 'next7'; Today = '2026-12-25' })
Test-Check 'member birthdays: next7 from 25 Dec ends on 31 Dec, the seventh day counts: Beth' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '1 | Beth Adult'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 201 1 @{ Period = 'month'; Today = '2027-02-10' })
Test-Check 'member birthdays: 29 February is celebrated on 28 February in 2027' "$(Get-Labels $r) $(([datetime]$r.Rows[0]['OnDate']).ToString('yyyy-MM-dd'))" 'Lee Leap 2027-02-28'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 202 1)
Test-Check 'member birthdays: a user of parish 2 asking for parish 1 is denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 1 204 10)
Test-Check 'member birthdays: the member role has no Birthday Report right: denied' $r.Header['Outcome'] 2
Invoke-Batch "INSERT INTO Parish.Member (ParishId, FamilyId, FirstName, LastName, DateOfBirth) SELECT 2, 6, N'M', CONCAT(N'Cap', n.n), DATEADD(DAY, n.n % 25, '1980-12-01') FROM (SELECT TOP (60) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS n"
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 2 202 1 @{ Limit = 100 })
Test-Check 'member birthdays: 61 in December for parish 2, a limit of 100 is capped at 50 rows (the hard cap), the real total is given' "$($r.Header['TotalCount']) $($r.Rows.Count)" '61 50'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 2 202 1 @{ Limit = 50 })
Test-Check 'member birthdays: a limit of 50 gives 50 rows' "$($r.Header['TotalCount']) $($r.Rows.Count)" '61 50'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' (Parish 2 202 1 @{ Limit = 7 })
Test-Check 'member birthdays: a limit of 7 gives 7 rows' $r.Rows.Count 7
Invoke-Batch "DELETE FROM Parish.Member WHERE ParishId = 2 AND LastName LIKE N'Cap%'"
$tz = Invoke-Tool 'usp_DataTool_ParishGetMemberBirthdays' @{ DioceseId = $null; ParishId = 5; UserId = 205; RoleId = 1 }
$expected = Invoke-Sql "SELECT CONVERT(char(10), Today, 23) FROM AIAssistant.fn_DataTool_Today(0, 5, NULL)"
Test-Check 'member birthdays: with no @Today the period starts from the parish-local day (Honolulu zone) and says so' "$(([datetime]$tz.Header['PeriodStart']).ToString('yyyy-MM-dd').Substring(0, 8)) $($tz.Header['TimeZoneId'])" "$($expected.Substring(0, 8)) Pacific/Honolulu"

$r = Invoke-Tool 'usp_DataTool_ParishGetRecentAnnouncements' (Parish 1 201 1)
Test-Check 'parish announcements: the parish admin sees its 3 current own ones and the diocese ones addressed to the parish level (the ministry-head-only one is left out)' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '9 | P1 pastors|P1 members|P1 open to all|D members|D parish level|D for secretaries|D written by secretary|D for pastors|D open to all'
Test-Check 'parish announcements: no other parish, no deleted, no other diocese, no ministry-head one' ((Get-AllText $r) -match 'P2|deleted|OTHER|ministries') 'False'
Test-Check 'parish announcements: a diocese one starts with "Diocese announcement."' ($r.Rows | Where-Object { $_['Label'] -eq 'D parish level' } | ForEach-Object { $_['Detail'] }) 'Diocese announcement. For the parishes.'
$r = Invoke-Tool 'usp_DataTool_ParishGetRecentAnnouncements' (Parish 1 204 10)
Test-Check 'parish announcements: a member sees the open and the member ones of the parish and the diocese ones for All, Parish and its role' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '5 | P1 members|P1 open to all|D members|D parish level|D open to all'
$r = Invoke-Tool 'usp_DataTool_ParishGetRecentAnnouncements' (Parish 2 202 1)
Test-Check 'parish announcements: parish 2 has its own one and the diocese ones, never the announcements of parish 1' ((Get-AllText $r) -match 'P1') 'False'
$r = Invoke-Tool 'usp_DataTool_ParishGetRecentAnnouncements' (Parish 1 202 1)
Test-Check 'parish announcements: a user of parish 2 asking for parish 1 is denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'

$r = Invoke-Tool 'usp_DataTool_ParishGetUpcomingEvents' (Parish 1 201 1)
Test-Check 'parish events: parish 1 sees its own event and the diocese events for all parishes (mass, weekly); not the one aimed at parish 2, not other parishes' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '3 | E weekly|E diocesan mass|E parish 1 own'
Test-Check 'parish events: a diocese event starts with "Diocese event"' ($r.Rows | Where-Object { $_['Label'] -eq 'E diocesan mass' } | ForEach-Object { $_['Detail'] }) 'Diocese event; Time 10:00 to 11:30; Cathedral; A mass for all parishes.'
$r = Invoke-Tool 'usp_DataTool_ParishGetUpcomingEvents' (Parish 2 202 1)
Test-Check 'parish events: parish 2 sees the one aimed at it, its own, and the all-parish ones' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '4 | E weekly|E diocesan mass|E parish 2 own|E for parish 2 only'
$r = Invoke-Tool 'usp_DataTool_ParishGetUpcomingEvents' (Parish 1 202 1)
Test-Check 'parish events: a user of parish 2 asking for parish 1 is denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'

$r = Invoke-Tool 'usp_DataTool_ParishGetMassSchedule' (Parish 1 201 1)
Test-Check 'mass schedule: the parish and its mission, not parish 2' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '3 | Sunday Mass Sunday|Feast Day - Christmas Vigil|St Anne Mission: Sunday Mass Saturday'
Test-Check 'mass schedule: the times with place, language and note' "$($r.Rows[0]['Detail'])" '08:00 Main Church (English); 10:30 Main Church (Spanish) with choir'
Test-Check 'mass schedule: a feast has its date' (([datetime]$r.Rows[1]['OnDate']).ToString('yyyy-MM-dd')) '2026-12-24'
Test-Check 'mass schedule: nothing of parish 2 (Hall, 09:00)' ((Get-AllText $r) -match 'Hall|09:00') 'False'
Invoke-Batch 'UPDATE Parish.ModuleFeature SET IsActive = 0 WHERE Id = 57'
$r = Invoke-Tool 'usp_DataTool_ParishGetMassSchedule' (Parish 1 201 1)
Test-Check 'mass schedule: an inactive feature is denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'
Invoke-Batch 'UPDATE Parish.ModuleFeature SET IsActive = 1 WHERE Id = 57'
$r = Invoke-Tool 'usp_DataTool_ParishGetMassSchedule' (Parish 1 202 1)
Test-Check 'mass schedule: a user of parish 2 asking for parish 1 is denied' $r.Header['Outcome'] 2

$r = Invoke-Tool 'usp_DataTool_ParishGetStaffList' (Parish 1 201 1)
Test-Check 'staff list: names and roles of the adults; the minor is counted and not named; archived and other parish left out' "$($r.Header['TotalCount']) $($r.Header['WithheldCount']) | $(Get-Labels $r) | $($r.Rows[0]['Detail'])" '2 1 | Stan Staff | Secretary'
Test-Check 'staff list: nothing about Kid, Archived or the other parish' ((Get-AllText $r) -match 'Kid|Archived|ParishStaff') 'False'
$r = Invoke-Tool 'usp_DataTool_ParishGetStaffList' (Parish 1 201 1 @{ Search = 'sta' })
Test-Check 'staff list: a name prefix filters (Kid Staff matches by last name, is counted and not named)' "$($r.Header['TotalCount']) | $(Get-Labels $r)" '2 | Stan Staff'
$r = Invoke-Tool 'usp_DataTool_ParishGetStaffList' (Parish 1 201 1 @{ Search = '%' })
Test-Check 'staff list: a wildcard is a plain character' $r.Header['TotalCount'] 0
$r = Invoke-Tool 'usp_DataTool_ParishGetStaffList' (Parish 1 204 10)
Test-Check 'staff list: the member role has no Staff right: denied' $r.Header['Outcome'] 2
$r = Invoke-Tool 'usp_DataTool_ParishGetStaffList' (Parish 1 202 1)
Test-Check 'staff list: a user of parish 2 asking for parish 1 is denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'

$r = Invoke-Tool 'usp_DataTool_ParishGetFamilyStatistics' (Parish 1 201 1 @{ Today = '2026-12-10' })
Test-Check 'family statistics: the year of the parish (active 3, inactive 1, new 2, last 30 days 1, made inactive 1, transferred out 1, deleted 1)' ((@($r.Rows | ForEach-Object { $_['Number'] }) -join ' ') + ' | ' + $r.Header['TotalCount']) '3 1 2 1 1 1 1 | 7'
$r = Invoke-Tool 'usp_DataTool_ParishGetFamilyStatistics' (Parish 1 204 10 @{ Today = '2026-12-10' })
Test-Check 'family statistics: the member role has no right: denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'
$r = Invoke-Tool 'usp_DataTool_ParishGetFamilyStatistics' (Parish 1 202 1 @{ Today = '2026-12-10' })
Test-Check 'family statistics: a user of parish 2 asking for parish 1 is denied' "$($r.Header['Outcome']) $($r.Rows.Count)"  '2 0'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberStatistics' (Parish 1 201 1 @{ Today = '2026-12-10' })
Test-Check 'member statistics: counts only (members 9, active 8, inactive 1, men 6, women 3, children 3, adults 6, seniors 0, new this year 2, last 30 days 1)' ((@($r.Rows | ForEach-Object { $_['Number'] }) -join ' ') + ' | ' + $r.Header['TotalCount']) '9 8 1 6 3 3 6 0 2 1 | 10'
Test-Check 'member statistics: no name and no date of birth in the answer' ((Get-AllText $r) -match 'Adam|Beth|Carl|1980|2015') 'False'
$r = Invoke-Tool 'usp_DataTool_ParishGetMemberStatistics' (Parish 1 204 10 @{ Today = '2026-12-10' })
Test-Check 'member statistics: the member role has no right: denied' "$($r.Header['Outcome']) $($r.Rows.Count)" '2 0'

# ---- idempotent scripts -----------------------------------------------------------------------------------------------------------------------------------------
Write-Host '--- objects'
Test-Check 'objects: 17 procedures in the schema AIAssistant (15 tools, Rights and Audit)' (Invoke-Sql "SELECT COUNT(1) FROM sys.procedures WHERE schema_id = SCHEMA_ID('AIAssistant')") 17
Test-Check 'objects: 3 functions (Today, Period, Right)' (Invoke-Sql "SELECT COUNT(1) FROM sys.objects WHERE schema_id = SCHEMA_ID('AIAssistant') AND type IN ('FN', 'IF', 'TF') AND name LIKE N'fn[_]DataTool[_]%'") 3
Test-Check 'objects: every tool procedure has the same parameters' (Invoke-Sql "SELECT COUNT(DISTINCT x.sig) FROM (SELECT p.object_id, STRING_AGG(CASE WHEN a.name = '@DioceseId' THEN '@DioceseId' ELSE a.name END, ',') WITHIN GROUP (ORDER BY a.parameter_id) AS sig FROM sys.procedures AS p INNER JOIN sys.parameters AS a ON a.object_id = p.object_id WHERE p.name LIKE 'usp_DataTool[_]%' AND p.name NOT IN ('usp_DataTool_Rights') GROUP BY p.object_id) AS x") 1

$connection.Close()
Write-Host ''
if ($script:failures -eq 0) { Write-Host "PASS  $script:checks checks" -ForegroundColor Green; exit 0 } else { Write-Host "FAILED  $script:failures of $script:checks checks" -ForegroundColor Red; exit 1 }
