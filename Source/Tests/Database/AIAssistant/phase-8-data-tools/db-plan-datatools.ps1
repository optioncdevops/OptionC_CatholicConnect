# AI data answers (scripts 075 to 077): plan check on realistic volume, against a SCRATCH database prepared by db-test-datatools.ps1 (the fixture tables and the seed of that harness are in place).
# It inserts, in ONE transaction that is ROLLED BACK at the end, a large diocese: 100,000 members and 20,000 families in parish 1, 5,000 clergy and staff and 5,000 religious people in diocese 1 (the birthdays spread over the whole
# year), 50,000 announcements with their audiences (half of them of the diocese, half of the parish), 100,000 church events (a third of them recurring), 300 parishes and 1,000 mass schedule rows, then calls every tool as the admin
# and prints the elapsed milliseconds (steady state: each call is made twice, the second is reported) and the logical reads of the call.
# Run:    powershell -NoProfile -File db-plan-datatools.ps1 [-Server .\SQLEXPRESS] [-Database aidata_scratch]
# SAFETY: it refuses any database whose name does not end in "_scratch" and never commits.
param([string]$Server = '.\SQLEXPRESS', [string]$Database = 'aidata_scratch')
$ErrorActionPreference = 'Stop'
if ($Database -notlike '*_scratch') { throw "Refusing to run on '$Database': the database name must end in _scratch." }
$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
$connection.Open()
$script:reads = 0
$connection.add_InfoMessage({ param($s, $e) foreach ($m in $e.Errors) { if ($m.Message -match 'logical reads (\d+)') { $script:reads += [int]$Matches[1] } } })
function Invoke-Batch([string]$Text, [int]$Timeout = 600) { $c = $connection.CreateCommand(); $c.CommandText = $Text; $c.CommandTimeout = $Timeout; [void]$c.ExecuteNonQuery() }

Invoke-Batch 'BEGIN TRANSACTION'
try {
    Invoke-Batch @"
DECLARE @n TABLE (n int PRIMARY KEY);
INSERT INTO @n SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) FROM sys.all_objects a CROSS JOIN sys.all_objects b;
INSERT INTO Parish.Family (ParishId, Name, IsActive) SELECT 1, CONCAT(N'Fam', n), 1 FROM @n WHERE n <= 20000;
INSERT INTO Parish.Member (ParishId, FamilyId, FirstName, LastName, DateOfBirth) SELECT 1, 1 + (n % 20000), CONCAT(N'First', n), CONCAT(N'Last', n % 5000), DATEADD(DAY, n % 365, '1950-01-01') FROM @n;
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess) SELECT 1, NULL, CONCAT(N'vol', n, N'@x'), CONCAT(N'Cl', n), CONCAT(N'Pr', n), 6, 0 FROM @n WHERE n <= 5000;
INSERT INTO Diocese.Person (UserId, DioceseId, BirthDate) SELECT u.Id, 1, DATEADD(DAY, u.Id % 365, '1940-01-01') FROM dbo.UserDetails AS u WHERE u.Email LIKE N'vol%@x';
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth) SELECT 8, 1, CONCAT(N'Re', n), CONCAT(N'Li', n), DATEADD(DAY, n % 365, '1945-01-01') FROM @n WHERE n <= 5000;
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, City, StateId, Mobile) SELECT 1, NULL, CONCAT(N'V', n), CONCAT(N'Saint Volume ', n), N'City', 1, N'555' FROM @n WHERE n <= 300;
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, CreatedBy)
SELECT 1, CASE WHEN n % 2 = 0 THEN 1 END, CONCAT(N'Vol announcement ', n), REPLICATE(N'Text ', 50), DATEADD(DAY, -(n % 400), '2026-12-10'), CASE WHEN n % 3 = 0 THEN DATEADD(DAY, 30 - (n % 400), '2026-12-10') END, 101 FROM @n WHERE n <= 50000;
INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId) SELECT a.Id, CASE a.Id % 4 WHEN 0 THEN -1 WHEN 1 THEN 6 WHEN 2 THEN 10 ELSE -3 END FROM dbo.Announcement AS a WHERE a.Title LIKE N'Vol announcement%';
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, IsAllDay, ShortDescription, Status, PublishAt, AllParishes, Recurrence, RecurrenceUntil)
SELECT 1, CASE WHEN n % 3 = 0 THEN 1 END, 1, CONCAT(N'Vol event ', n), DATEADD(DAY, (n % 800) - 400, '2026-12-10'), DATEADD(DAY, (n % 800) - 400, '2026-12-10'), 1, N'Volume event.', CASE WHEN n % 5 = 0 THEN 1 ELSE 2 END, '2020-01-01', 1,
       CASE WHEN n % 3 = 1 THEN 1 ELSE 0 END, CASE WHEN n % 3 = 1 THEN DATEADD(DAY, (n % 800) - 400 + 90, '2026-12-10') END FROM @n;
INSERT INTO dbo.ChurchEventRole (ChurchEventId, RoleId) SELECT e.Id, 7 FROM dbo.ChurchEvent AS e WHERE e.Title LIKE N'Vol event%' AND e.Id % 3 = 0;
INSERT INTO Parish.MassSchedule (ParishId, TypeId, ScheduleDate, Description) SELECT 1, 1, NULL, NULL FROM @n WHERE n <= 40;
INSERT INTO Parish.MassScheduleDay (ScheduleId, DayId) SELECT s.Id, 1 FROM Parish.MassSchedule AS s WHERE s.Id > 4;
INSERT INTO Parish.MassScheduleTime (ScheduleId, RowNo, StartsAt, PlaceId, LanguageId) SELECT s.Id, 1, '08:00', 1, 1 FROM Parish.MassSchedule AS s WHERE s.Id > 4;
UPDATE STATISTICS Parish.Member; UPDATE STATISTICS dbo.Announcement; UPDATE STATISTICS dbo.ChurchEvent; UPDATE STATISTICS Diocese.Person; UPDATE STATISTICS dbo.ReligiousPerson;
"@
}
catch { Invoke-Batch 'ROLLBACK TRANSACTION'; throw }

function Measure-Tool([string]$Name, [hashtable]$Params) {
    for ($i = 1; $i -le 2; $i++) {
        $c = $connection.CreateCommand(); $c.CommandType = [System.Data.CommandType]::StoredProcedure; $c.CommandText = "AIAssistant.$(($Name -split ' ')[0])"; $c.CommandTimeout = 120
        foreach ($k in $Params.Keys) { [void]$c.Parameters.AddWithValue("@$k", $(if ($null -eq $Params[$k]) { [DBNull]::Value } else { $Params[$k] })) }
        Invoke-Batch 'SET STATISTICS IO ON'
        $script:reads = 0
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        $set = New-Object System.Data.DataSet; [void](New-Object System.Data.SqlClient.SqlDataAdapter $c).Fill($set)
        $watch.Stop()
        Invoke-Batch 'SET STATISTICS IO OFF'
    }
    '{0,-44} {1,6} ms {2,9} logical reads  total {3,6} rows {4}' -f $Name, $watch.ElapsedMilliseconds, $script:reads, $set.Tables[0].Rows[0]['TotalCount'], $set.Tables[1].Rows.Count
}

try {
    $d = @{ DioceseId = 1; ParishId = $null; UserId = 101; RoleId = 1; Today = '2026-12-10'; Limit = 20 }
    $p = @{ DioceseId = $null; ParishId = 1; UserId = 201; RoleId = 1; Today = '2026-12-10'; Limit = 20 }
    Measure-Tool 'usp_DataTool_DioceseGetBishopMessage' $d
    Measure-Tool 'usp_DataTool_DioceseGetDioceseOverview' $d
    Measure-Tool 'usp_DataTool_DioceseGetRecentAnnouncements' $d
    Measure-Tool 'usp_DataTool_DioceseGetBirthdays (month)' ($d + @{ Period = 'month' })
    Measure-Tool 'usp_DataTool_DioceseGetBirthdays (next30)' ($d + @{ Period = 'next30' })
    Measure-Tool 'usp_DataTool_DioceseFindParish (Saint Vol)' ($d + @{ Search = 'Saint Vol' })
    Measure-Tool 'usp_DataTool_DioceseGetUpcomingEvents' $d
    Measure-Tool 'usp_DataTool_ParishGetPastorMessage' $p
    Measure-Tool 'usp_DataTool_ParishGetParishOverview' $p
    Measure-Tool 'usp_DataTool_ParishGetMemberBirthdays (month)' ($p + @{ Period = 'month' })
    Measure-Tool 'usp_DataTool_ParishGetMemberBirthdays (next30)' ($p + @{ Period = 'next30' })
    Measure-Tool 'usp_DataTool_ParishGetRecentAnnouncements' $p
    Measure-Tool 'usp_DataTool_ParishGetUpcomingEvents' $p
    Measure-Tool 'usp_DataTool_ParishGetMassSchedule' $p
    Measure-Tool 'usp_DataTool_ParishGetStaffList' $p
}
finally { Invoke-Batch 'ROLLBACK TRANSACTION'; $connection.Close(); Write-Host 'rolled back' }
