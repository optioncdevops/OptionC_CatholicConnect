# End-to-end checks of Parish phase 8 steps B and C (the mass schedule of a parish and its mission parishes with its places; the liturgy calendar read of
# the Acutis readings) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-phase8-mass-liturgy.ps1 [-BaseUrl http://localhost:5084]
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# The script creates a fictional diocese with a parish, one of its mission parishes and a second parish, a reader role with Read Only on Mass Schedule (57)
# only, two administrators and a reader (e-mails ending @e2e.catholicconnect.local, random passwords generated here), a place of the second parish and two
# readings of ParishAcutis.LiturgyReading in 2099 (one deleted), and removes everything it created in the finally block. No existing row is changed.
param([string]$BaseUrl = 'http://localhost:5084')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Parish API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
$database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
$user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
$env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-Scalar([string]$query) { return (Invoke-Sql $query | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1).Trim() }
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

function ConvertTo-Answer([int]$status, [string]$raw)
{
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function Invoke-Api([string]$base, [string]$method, [string]$controller, [string]$action, $body, [string]$token, [string]$query = '')
{
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $arguments = @{ Uri = "$base/api/v1/$controller/$action$query"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($null -ne $body) { $arguments['Body'] = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Compress -Depth 8)); $arguments['ContentType'] = 'application/json; charset=utf-8' }
    try
    {
        $response = Invoke-WebRequest @arguments
        return ConvertTo-Answer ([int]$response.StatusCode) $response.Content
    }
    catch
    {
        $failure = $_.Exception.Response
        if (-not $failure) { throw }
        return ConvertTo-Answer ([int]$failure.StatusCode) ((New-Object System.IO.StreamReader($failure.GetResponseStream())).ReadToEnd())
    }
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}
#endregion

$tag = "e8b$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain" }

try
{
    #region Setup
    $setup = @"
DECLARE @StateId int = (SELECT TOP (1) Id FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
DECLARE @pa varbinary(512), @pr varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passReader', @PasswordEncrypted = @pr OUTPUT;
INSERT INTO dbo.Diocese (Code, Name, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Email, Mobile)
VALUES (N'$tag', N'E2E Diocese $tag', '1900-01-01', '1900-01-01', N'1 Cathedral Way', N'Testopolis', @StateId, N'10000', 1, N'$tag.diocese$domain', N'5550000000');
DECLARE @DioceseId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', @StateId, N'12345', 1, N'5551234567', N'$tag.parish$domain');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, @ParishId, N'$tag-M', N'E2E Mission $tag', N'Saint Mission', '2000-01-01', '2000-01-01', N'2 Test Street', N'Village', @StateId, N'12345', 1, N'5551234569', N'$tag.mission$domain');
DECLARE @Mission int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 57, 2);
INSERT INTO Parish.MassPlace (ParishId, Name) VALUES (@Parish2Id, N'Other $tag');
DECLARE @OtherPlace int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO ParishAcutis.LiturgyReading (LiturgyDate, LiturgyTitle, FirstReading, Psalms, SecondReading, Alleluia, Gospel, DayOfSpecial, Notes, IsDeleted, CreatedAt) VALUES
 ('2099-01-05', N'Epiphany $tag', N'Is 60', N'Ps 72', N'Eph 3', N'Mt 2:2', N'Mt 2', N'', N'', 0, SYSUTCDATETIME()),
 ('2099-01-06', N'Deleted $tag', N'Is 61', N'Ps 1', N'R 1', N'A', N'Mt 3', N'', N'', 1, SYSUTCDATETIME());
SELECT CONCAT(@ParishId, '|', @Mission, '|', @Parish2Id, '|', @OtherPlace);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parish = [int]$ids[0]; $mission = [int]$ids[1]; $parish2 = [int]$ids[2]; $otherPlace = [int]$ids[3]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader'))
    {
        $password = if ($who -eq 'reader') { $passReader } else { $passAdmin }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'E8B-01' 'Setup: the two administrators and the reader (Read Only on Mass Schedule only) sign in' '200 x3' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region E8B-02 rights
    $r0 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassChurches' $null ''
    $r1 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassChurches' $null $tokens.reader
    $r2 = Invoke-Api $BaseUrl 'GET' 'LiturgyCalendar' 'GetLiturgyCalendar' $null $tokens.reader '?fromDate=2099-01-01&toDate=2099-01-31'
    $r3 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassPlace' @{ id = 0; name = 'Nope' } $tokens.reader
    Add-Case 'E8B-02' 'Rights: no token; the reader lists the churches (Read Only), reads the liturgy calendar (no right), adds a place (Read Only)' '401; 200; 403; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403)
    #endregion

    #region E8B-03 places
    $p1 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassPlace' @{ id = 0; name = "Main Church $tag" } $tokens.admin
    $main = [int]$p1.Data
    $p2 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassPlace' @{ id = 0; name = "Main Church $tag" } $tokens.admin
    $p3 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassPlace' @{ id = 0; name = "Chapel $tag" } $tokens.admin
    $chapel = [int]$p3.Data
    $p4 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassPlace' @{ id = $chapel; name = "Side Chapel $tag" } $tokens.admin
    $p5 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassPlace' @{ id = $otherPlace; name = "Taken $tag" } $tokens.admin
    $p6 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassPlaces' $null $tokens.reader
    Add-Case 'E8B-03' 'Places: add; the same name; a second; rename it; rename a place of parish two; the list read by the reader' "201; 409 Place Name Already Exists.; 201; 200 Updated Successfully.; 404; 2 places, Side Chapel $tag" "$($p1.Status); $($p2.Status) $($p2.Message); $($p3.Status); $($p4.Status) $($p4.Message); $($p5.Status); $(@($p6.Data).Count) places, $(@($p6.Data | Where-Object { $_.id -eq $chapel })[0].name)" ($p1.Status -eq 201 -and $p2.Status -eq 409 -and $p2.Message -eq 'Place Name Already Exists.' -and $p3.Status -eq 201 -and $p4.Status -eq 200 -and $p4.Message -eq 'Updated Successfully.' -and $p5.Status -eq 404 -and @($p6.Data).Count -eq 2 -and @($p6.Data | Where-Object { $_.id -eq $chapel })[0].name -eq "Side Chapel $tag")
    #endregion

    #region E8B-04 schedules
    $times = @(@{ startsAt = '07:00:00'; placeId = $main; languageId = 1; note = 'Choir' }, @{ startsAt = '09:30:00'; placeId = $chapel; languageId = 3 })
    $o1 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassScheduleOptions' $null $tokens.admin
    $s1 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $parish; typeId = 1; dayIds = @(); times = $times } $tokens.admin
    $daily = [int]$s1.Data
    $s2 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $parish; typeId = 1; dayIds = @(); times = $times } $tokens.admin
    $s3 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $parish; typeId = 2; dayIds = @(6, 7); times = $times } $tokens.admin
    $weekly = [int]$s3.Data
    $s4 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $parish; typeId = 2; dayIds = @(7); times = $times } $tokens.admin
    $s5 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $parish; typeId = 2; dayIds = @(9); times = $times } $tokens.admin
    $s6 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $parish; typeId = 4; dayIds = @(); times = $times } $tokens.admin
    $s7 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $parish; typeId = 4; scheduleDate = '2025-08-15'; description = 'Assumption'; dayIds = @(); times = @(@{ startsAt = '07:00:00'; placeId = $otherPlace; languageId = 1 }) } $tokens.admin
    $s8 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $mission; typeId = 1; dayIds = @(); times = $times } $tokens.admin
    $s9 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassSchedule' @{ churchId = $parish2; typeId = 1; dayIds = @(); times = $times } $tokens.admin
    $c1 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassChurches' $null $tokens.admin
    $counts = (@($c1.Data) | ForEach-Object { "$($_.scheduleCount)" }) -join ','
    Add-Case 'E8B-04' 'Schedules: the options; a daily schedule; a second daily; weekly Saturday and Sunday; weekly Sunday again; weekly with First Friday; a feast without a date; a place of parish two; the mission parish daily; parish two as the church; the churches' "5 types, 10 days, 2 places, 8 languages; 201; 409 This Mass Schedule Already Exists.; 201; 409; 422 The Selected Days Do Not Fit The Schedule Type.; 400 Date Is Required.; 422 A Selected Place Is Not Valid.; 201; 404; counts 2,1" "$(@($o1.Data.types).Count) types, $(@($o1.Data.days).Count) days, $(@($o1.Data.places).Count) places, $(@($o1.Data.languages).Count) languages; $($s1.Status); $($s2.Status) $($s2.Message); $($s3.Status); $($s4.Status); $($s5.Status) $($s5.Message); $($s6.Status) $(if ($s6.Raw -like '*Date Is Required.*') { 'Date Is Required.' }); $($s7.Status) $($s7.Message); $($s8.Status); $($s9.Status); counts $counts" (@($o1.Data.types).Count -eq 5 -and @($o1.Data.days).Count -eq 10 -and @($o1.Data.places).Count -eq 2 -and @($o1.Data.languages).Count -ge 8 -and $s1.Status -eq 201 -and $s2.Status -eq 409 -and $s2.Message -eq 'This Mass Schedule Already Exists.' -and $s3.Status -eq 201 -and $s4.Status -eq 409 -and $s5.Status -eq 422 -and $s5.Message -eq 'The Selected Days Do Not Fit The Schedule Type.' -and $s6.Status -eq 400 -and $s6.Raw -like '*Date Is Required.*' -and $s7.Status -eq 422 -and $s7.Message -eq 'A Selected Place Is Not Valid.' -and $s8.Status -eq 201 -and $s9.Status -eq 404 -and $counts -eq '2,1')
    #endregion

    #region E8B-05 reads and update
    $g1 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassSchedule' $null $tokens.reader "?churchId=$parish"
    $g2 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassScheduleEntry' $null $tokens.admin "?id=$weekly"
    $u1 = Invoke-Api $BaseUrl 'PUT' 'MassSchedule' 'UpdateMassSchedule' @{ id = $weekly; dayIds = @(7); times = @(@{ startsAt = '10:00:00'; placeId = $main; languageId = 1 }) } $tokens.admin
    $g3 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassScheduleEntry' $null $tokens.admin "?id=$weekly"
    $g4 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassScheduleEntry' $null $tokens.admin2 "?id=$weekly"
    $g5 = Invoke-Api $BaseUrl 'GET' 'MassSchedule' 'GetMassSchedule' $null $tokens.admin2 "?churchId=$parish"
    Add-Case 'E8B-05' 'Reads: the schedule of the parish (reader); the weekly schedule; update it to Sunday at 10:00; read it again; read by parish two; the schedule of the parish read by parish two' "4 rows, first 07:00:00 Main Church $tag; days 6,7 with 2 times; 200; days 7, 10:00:00; 404; 0 rows" "$(@($g1.Data).Count) rows, first $(@($g1.Data)[0].startsAt) $(@($g1.Data)[0].placeName); days $((@($g2.Data.dayIds)) -join ',') with $(@($g2.Data.times).Count) times; $($u1.Status); days $((@($g3.Data.dayIds)) -join ','), $(@($g3.Data.times)[0].startsAt); $($g4.Status); $(@($g5.Data).Count) rows" (@($g1.Data).Count -eq 4 -and @($g1.Data)[0].startsAt -eq '07:00:00' -and (@($g2.Data.dayIds) -join ',') -eq '6,7' -and @($g2.Data.times).Count -eq 2 -and $u1.Status -eq 200 -and (@($g3.Data.dayIds) -join ',') -eq '7' -and @($g3.Data.times)[0].startsAt -eq '10:00:00' -and $g4.Status -eq 404 -and @($g5.Data).Count -eq 0)
    #endregion

    #region E8B-06 deletes
    $d1 = Invoke-Api $BaseUrl 'DELETE' 'MassSchedule' 'DeleteMassPlace' $null $tokens.admin "?id=$main"
    $d2 = Invoke-Api $BaseUrl 'DELETE' 'MassSchedule' 'DeleteMassSchedule' $null $tokens.admin2 "?id=$daily"
    $d3 = Invoke-Api $BaseUrl 'DELETE' 'MassSchedule' 'DeleteMassSchedule' $null $tokens.admin "?id=$daily"
    $p7 = Invoke-Api $BaseUrl 'POST' 'MassSchedule' 'SaveMassPlace' @{ id = 0; name = "Hall $tag" } $tokens.admin
    $d4 = Invoke-Api $BaseUrl 'DELETE' 'MassSchedule' 'DeleteMassPlace' $null $tokens.admin "?id=$([int]$p7.Data)"
    Add-Case 'E8B-06' 'Deletes: a place in use; the daily schedule by parish two; by the admin; an unused place' '409 This Place Is Used By A Mass Schedule And Cannot Be Deleted.; 404; 200 Deleted Successfully.; 200' "$($d1.Status) $($d1.Message); $($d2.Status); $($d3.Status) $($d3.Message); $($d4.Status)" ($d1.Status -eq 409 -and $d1.Message -eq 'This Place Is Used By A Mass Schedule And Cannot Be Deleted.' -and $d2.Status -eq 404 -and $d3.Status -eq 200 -and $d3.Message -eq 'Deleted Successfully.' -and $d4.Status -eq 200)
    #endregion

    #region E8C-07 liturgy calendar
    $l1 = Invoke-Api $BaseUrl 'GET' 'LiturgyCalendar' 'GetLiturgyCalendar' $null $tokens.admin '?fromDate=2099-01-01&toDate=2099-01-31'
    $l2 = Invoke-Api $BaseUrl 'GET' 'LiturgyCalendar' 'GetLiturgyCalendar' $null $tokens.admin '?fromDate=2099-01-01&toDate=2099-03-31'
    $mine = @($l1.Data | Where-Object { $_.title -like "*$tag" })
    Add-Case 'E8C-07' 'Liturgy calendar: January 2099 (one live reading of the test, one deleted); three months' "1 reading Epiphany $tag with the gospel Mt 2; 400 Choose A Date Range Of At Most 62 Days." "$($mine.Count) reading $($mine[0].title) with the gospel $($mine[0].gospel); $($l2.Status) $(if ($l2.Raw -like '*Choose A Date Range Of At Most 62 Days.*') { 'Choose A Date Range Of At Most 62 Days.' })" ($mine.Count -eq 1 -and $mine[0].title -eq "Epiphany $tag" -and $mine[0].gospel -eq 'Mt 2' -and $l2.Status -eq 400 -and $l2.Raw -like '*Choose A Date Range Of At Most 62 Days.*')
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE t FROM Parish.MassScheduleTime AS t INNER JOIN Parish.MassSchedule AS s ON s.Id = t.ScheduleId INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE d FROM Parish.MassScheduleDay AS d INNER JOIN Parish.MassSchedule AS s ON s.Id = d.ScheduleId INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE s FROM Parish.MassSchedule AS s INNER JOIN dbo.Parish AS p ON p.Id = s.ParishId WHERE p.DioceseId = @DioceseId;
DELETE mp FROM Parish.MassPlace AS mp INNER JOIN dbo.Parish AS p ON p.Id = mp.ParishId WHERE p.DioceseId = @DioceseId;
DELETE FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'%$tag';
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId AND MainParishId IS NOT NULL;
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.MassPlace WHERE Name LIKE N'%$tag') + (SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'E8B-99' 'Cleanup: the test diocese, parishes, role, rights, places, schedules, readings and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }