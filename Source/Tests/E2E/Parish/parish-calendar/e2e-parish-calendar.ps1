# End-to-end checks of the Parish Calendar (menu feature 58, script 753, ParishCalendarController) against a running Parish API and the development database.
# Usage (the API must be running; direct: http://localhost:5084, through the gateway: http://localhost:5080/parish):
#   powershell -File e2e-parish-calendar.ps1 [-BaseUrl http://localhost:5084] [-SqlServer 'np:\\host\pipe\MSSQL$INSTANCE\sql\query']
# The connection string is read from the user-secrets of the Parish API project (ConnectionStrings:ConnString); nothing secret is printed or written.
# -SqlServer replaces the server of the connection string for sqlcmd only (a named pipe where TCP to the instance is blocked).
# The script creates a fictional diocese with two parishes, a reader role with Read Only on Parish Calendar (58), a role with Mass Schedule (57) only, two
# administrators, a reader and a user without the right (e-mails ending @e2e.catholicconnect.local, random passwords generated here) and one reading of
# ParishAcutis.LiturgyReading in 2099; every calendar item it adds is in 2099. Everything it created is removed in the finally block. No existing row is changed.
param([string]$BaseUrl = 'http://localhost:5084', [string]$SqlServer = '')

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Parish\CatholicConnect.Parish.API'
#region Database access
$line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Parish API project.' }
$parts = @{}
foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
if ($SqlServer) { $server = $SqlServer }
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

function New-CalendarBody([hashtable]$changes)
{
    $item = @{ categoryId = 13; title = "Retreat $tag"; description = 'Lenten retreat'; location = "Hall $tag"; coordinator = 'Fr. Test'; targetAudience = 'Youth'
               isAllDay = $false; startsAt = '2099-01-12T09:00:00'; endsAt = '2099-01-12T12:00:00'; recurrence = 0; reminderMinutes = 60; status = 1 }
    foreach ($key in $changes.Keys) { $item[$key] = $changes[$key] }
    return $item
}

function Get-Calendar([string]$token, [string]$from, [string]$to) { return Invoke-Api $BaseUrl 'GET' 'ParishCalendar' 'GetParishCalendar' $null $token "?fromDate=$from&toDate=$to" }
#endregion

$tag = "epc$(Get-Random -Minimum 100000 -Maximum 999999)"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passReader = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.admin2$domain"; reader = "$tag.reader$domain"; none = "$tag.none$domain" }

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
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag-2', N'E2E Parish Two $tag', N'Saint Other', '2000-01-01', '2000-01-01', N'9 Other Street', N'Otherville', @StateId, N'12346', 1, N'5559876543', N'$tag.parish2$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E Reader $tag', 2, 0, @ParishId);
DECLARE @ReaderRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Role (Name, RoleType, IsSystem, ParishId) VALUES (N'E2E None $tag', 2, 0, @ParishId);
DECLARE @NoneRoleId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasParishPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin', 1, 1, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'Admin2', 1, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.reader)', @pr, N'E2E', N'Reader', @ReaderRoleId, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.none)',   @pr, N'E2E', N'None', @NoneRoleId, 1, 0, 0, 1);
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, @ReaderRoleId, 58, 2), (@ParishId, @NoneRoleId, 57, 1);
INSERT INTO ParishAcutis.LiturgyReading (LiturgyDate, LiturgyTitle, FirstReading, Psalms, SecondReading, Alleluia, Gospel, DayOfSpecial, Notes, IsDeleted, CreatedAt) VALUES
 ('2099-01-06', N'Epiphany $tag', N'Is 60', N'Ps 72', N'Eph 3', N'Mt 2:2', N'Mt 2', N'', N'', 0, SYSUTCDATETIME());
SELECT CONCAT(@ParishId, '|', @Parish2Id);
"@
    $ids = (Get-Scalar $setup).Split('|')
    $parish = [int]$ids[0]; $parish2 = [int]$ids[1]

    $tokens = @{}
    $signIns = @()
    foreach ($who in @('admin', 'admin2', 'reader', 'none'))
    {
        $password = if ($who -eq 'admin' -or $who -eq 'admin2') { $passAdmin } else { $passReader }
        $s = Invoke-Api $BaseUrl 'POST' 'Authentication' 'SignIn' @{ email = $mail[$who]; password = $password } ''
        $tokens[$who] = $s.Data.token
        $signIns += $s.Status
    }
    Add-Case 'EPC-01' 'Setup: the two administrators, the reader (Read Only on 58) and the user without 58 sign in' '200 x4' ($signIns -join ', ') (@($signIns | Where-Object { $_ -ne 200 }).Count -eq 0)
    #endregion

    #region EPC-02 rights
    $r0 = Get-Calendar '' '2099-01-01' '2099-01-31'
    $r1 = Get-Calendar $tokens.reader '2099-01-01' '2099-01-31'
    $r2 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{}) $tokens.reader
    $r3 = Get-Calendar $tokens.none '2099-01-01' '2099-01-31'
    $r4 = Invoke-Api $BaseUrl 'GET' 'ParishCalendar' 'GetParishCalendarOptions' $null $tokens.none
    Add-Case 'EPC-02' 'Rights: no token; the reader reads (Read Only) and adds; the user without 58 reads the calendar and the categories' '401; 200; 403; 403; 403' "$($r0.Status); $($r1.Status); $($r2.Status); $($r3.Status); $($r4.Status)" ($r0.Status -eq 401 -and $r1.Status -eq 200 -and $r2.Status -eq 403 -and $r3.Status -eq 403 -and $r4.Status -eq 403)
    #endregion

    #region EPC-03 categories
    $o = Invoke-Api $BaseUrl 'GET' 'ParishCalendar' 'GetParishCalendarOptions' $null $tokens.admin
    $categories = @($o.Data)
    $hasParishEvents = @($categories | Where-Object { $_.id -eq 1 }).Count
    $withTone = @($categories | Where-Object { $_.tone }).Count
    $fromActivities = (@($categories | Where-Object { $_.isFromActivities } | ForEach-Object { $_.id }) | Sort-Object { [int]$_ }) -join ','
    Add-Case 'EPC-03' 'Categories: the active ones with a tone, Parish Events (1) left out, the activity categories flagged (script 754)' '200; 15 categories, 15 with a tone, no id 1; from Activities 2,7,9,10,11,12' "$($o.Status); $($categories.Count) categories, $withTone with a tone, $(if ($hasParishEvents) { 'id 1 present' } else { 'no id 1' }); from Activities $fromActivities" ($o.Status -eq 200 -and $categories.Count -eq 15 -and $withTone -eq 15 -and $hasParishEvents -eq 0 -and $fromActivities -eq '2,7,9,10,11,12')
    #endregion

    #region EPC-04 add and read
    $a = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{}) $tokens.admin
    $itemId = [int]$a.Data
    $g = Invoke-Api $BaseUrl 'GET' 'ParishCalendar' 'GetCalendarItem' $null $tokens.admin "?id=$itemId"
    Add-Case 'EPC-04' 'Add a single item, then read it' "201 Saved successfully. id > 0; 200 Retreat $tag, Retreats & Recollections, Hall $tag, reminder 60" "$($a.Status) $($a.Message) id $itemId; $($g.Status) $($g.Data.title), $($g.Data.categoryName), $($g.Data.location), reminder $($g.Data.reminderMinutes)" ($a.Status -eq 201 -and $a.Message -eq 'Saved successfully.' -and $itemId -gt 0 -and $g.Status -eq 200 -and $g.Data.title -eq "Retreat $tag" -and $g.Data.categoryName -eq 'Retreats & Recollections' -and $g.Data.location -eq "Hall $tag" -and $g.Data.reminderMinutes -eq 60)
    #endregion

    #region EPC-05 validation and business refusals
    $v1 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ title = '' }) $tokens.admin
    $v2 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ endsAt = '2099-01-12T08:00:00' }) $tokens.admin
    $v3 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ recurrence = 2; endsAt = '2099-01-13T12:00:00'; location = "Room $tag" }) $tokens.admin
    $v4 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ categoryId = 1; location = "Room $tag" }) $tokens.admin
    $v5 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ reminderMinutes = 30; location = "Room $tag" }) $tokens.admin
    $v6 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ categoryId = 2; location = "Room $tag" }) $tokens.admin
    $v7 = Invoke-Api $BaseUrl 'PUT' 'ParishCalendar' 'UpdateCalendarItem' ((New-CalendarBody @{ categoryId = 7 }) + @{ id = $itemId }) $tokens.admin
    Add-Case 'EPC-05' 'Refusals: no title; end before start; a weekly item over two days; the inactive Parish Events; an unknown reminder; an add and an update into an activity category' '400 Title Is Required.; 400 End Must Be After The Start.; 400 A Recurring Item Must Start And End On The Same Day.; 422 Choose An Active Category.; 400 Choose A Valid Reminder.; 422 Activities Are Added On The Activities Page. x2' `
        "$($v1.Status) $(if ($v1.Raw -like '*Title Is Required.*') { 'Title Is Required.' }); $($v2.Status) $(if ($v2.Raw -like '*End Must Be After The Start.*') { 'End Must Be After The Start.' }); $($v3.Status) $(if ($v3.Raw -like '*A Recurring Item Must Start And End On The Same Day.*') { 'A Recurring Item Must Start And End On The Same Day.' }); $($v4.Status) $($v4.Message); $($v5.Status) $(if ($v5.Raw -like '*Choose A Valid Reminder.*') { 'Choose A Valid Reminder.' }); $($v6.Status) $($v6.Message) / $($v7.Status) $($v7.Message)" `
        ($v1.Status -eq 400 -and $v1.Raw -like '*Title Is Required.*' -and $v2.Status -eq 400 -and $v2.Raw -like '*End Must Be After The Start.*' -and $v3.Status -eq 400 -and $v3.Raw -like '*A Recurring Item Must Start And End On The Same Day.*' -and $v4.Status -eq 422 -and $v4.Message -eq 'Choose An Active Category.' -and $v5.Status -eq 400 -and $v5.Raw -like '*Choose A Valid Reminder.*' -and $v6.Status -eq 422 -and $v6.Message -eq 'Activities Are Added On The Activities Page.' -and $v7.Status -eq 422 -and $v7.Message -eq 'Activities Are Added On The Activities Page.')
    #endregion

    #region EPC-06 schedule conflict
    $c1 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ title = "Choir $tag"; categoryId = 8; startsAt = '2099-01-12T11:00:00'; endsAt = '2099-01-12T13:00:00' }) $tokens.admin
    $c2 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ title = "Choir $tag"; categoryId = 8; startsAt = '2099-01-12T12:00:00'; endsAt = '2099-01-12T13:00:00' }) $tokens.admin
    $c3 = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ title = "Other Parish $tag" }) $tokens.admin2
    Add-Case 'EPC-06' 'Conflict: an item in the same hall overlapping 11:00-13:00; one right after the first ends; the same time and hall in another parish' '409 Another Calendar Item Uses This Location At The Same Time.; 201; 201' "$($c1.Status) $($c1.Message); $($c2.Status); $($c3.Status)" ($c1.Status -eq 409 -and $c1.Message -eq 'Another Calendar Item Uses This Location At The Same Time.' -and $c2.Status -eq 201 -and $c3.Status -eq 201)
    $otherItemId = [int]$c3.Data
    #endregion

    #region EPC-07 recurring and all-day items on the calendar
    $w = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ title = "Confession $tag"; categoryId = 16; location = "Chapel $tag"; startsAt = '2099-01-03T16:00:00'; endsAt = '2099-01-03T17:00:00'; recurrence = 2; recursUntil = '2099-01-24' }) $tokens.admin
    $d = Invoke-Api $BaseUrl 'POST' 'ParishCalendar' 'SaveCalendarItem' (New-CalendarBody @{ title = "Holiday $tag"; categoryId = 15; location = $null; isAllDay = $true; startsAt = '2099-01-19T00:00:00'; endsAt = '2099-01-21T00:00:00' }) $tokens.admin
    $cal = Get-Calendar $tokens.admin '2099-01-01' '2099-01-31'
    $rows = @($cal.Data)
    $confessions = @($rows | Where-Object { $_.title -eq "Confession $tag" -and $_.sourceKind -eq 1 -and $_.categoryId -eq 16 })
    $holiday = @($rows | Where-Object { $_.title -eq "Holiday $tag" })
    $reading = @($rows | Where-Object { $_.title -eq "Epiphany $tag" -and $_.sourceKind -eq 7 -and $_.categoryId -eq 3 })
    $foreign = @($rows | Where-Object { $_.title -eq "Other Parish $tag" })
    Add-Case 'EPC-07' 'Calendar of January 2099: a weekly confession from the 3rd to the 24th, an all-day holiday 19-21, the reading of the 6th, nothing of the other parish' '201; 201; 200; 4 confessions on 03, 10, 17, 24 at 16:00; 1 holiday 2099-01-19 to 2099-01-21 without a time; 1 reading (source 7, category 3); 0 foreign' `
        "$($w.Status); $($d.Status); $($cal.Status); $($confessions.Count) confessions on $((@($confessions | ForEach-Object { $_.startDate.Substring(8, 2) }) | Sort-Object) -join ', ') at $(if ($confessions.Count) { $confessions[0].startTime.Substring(0, 5) }); $($holiday.Count) holiday $(if ($holiday.Count) { "$($holiday[0].startDate.Substring(0, 10)) to $($holiday[0].endDate.Substring(0, 10)) $(if ($null -eq $holiday[0].startTime) { 'without a time' } else { 'with a time' })" }); $($reading.Count) reading; $($foreign.Count) foreign" `
        ($w.Status -eq 201 -and $d.Status -eq 201 -and $cal.Status -eq 200 -and $confessions.Count -eq 4 -and ((@($confessions | ForEach-Object { $_.startDate.Substring(8, 2) }) | Sort-Object) -join ',') -eq '03,10,17,24' -and $confessions[0].startTime -like '16:00*' -and $holiday.Count -eq 1 -and $holiday[0].startDate -like '2099-01-19*' -and $holiday[0].endDate -like '2099-01-21*' -and $null -eq $holiday[0].startTime -and $reading.Count -eq 1 -and $foreign.Count -eq 0)
    #endregion

    #region EPC-08 range
    $g1 = Get-Calendar $tokens.admin '2099-01-01' '2099-03-31'
    $g2 = Get-Calendar $tokens.admin '2099-02-01' '2099-01-01'
    Add-Case 'EPC-08' 'Range: three months; the last day before the first' '400 Choose A Date Range Of At Most 62 Days. x2' "$($g1.Status) $(if ($g1.Raw -like '*Choose A Date Range Of At Most 62 Days.*') { 'ok' }); $($g2.Status) $(if ($g2.Raw -like '*Choose A Date Range Of At Most 62 Days.*') { 'ok' })" ($g1.Status -eq 400 -and $g1.Raw -like '*Choose A Date Range Of At Most 62 Days.*' -and $g2.Status -eq 400 -and $g2.Raw -like '*Choose A Date Range Of At Most 62 Days.*')
    #endregion

    #region EPC-09 another parish's item
    $i1 = Invoke-Api $BaseUrl 'GET' 'ParishCalendar' 'GetCalendarItem' $null $tokens.admin "?id=$otherItemId"
    $i2 = Invoke-Api $BaseUrl 'PUT' 'ParishCalendar' 'UpdateCalendarItem' ((New-CalendarBody @{ title = "Taken $tag" }) + @{ id = $otherItemId }) $tokens.admin
    $i3 = Invoke-Api $BaseUrl 'DELETE' 'ParishCalendar' 'DeleteCalendarItem' $null $tokens.admin "?id=$otherItemId"
    $kept = Get-Scalar "SELECT CONCAT(Title, '|', IsDeleted) FROM Parish.CalendarItem WHERE Id = $otherItemId;"
    Add-Case 'EPC-09' 'Isolation: the first parish reads, updates and deletes the item of the second' "404 x3; the item unchanged (Other Parish $tag|0)" "$($i1.Status), $($i2.Status), $($i3.Status); $kept" ($i1.Status -eq 404 -and $i2.Status -eq 404 -and $i3.Status -eq 404 -and $kept -eq "Other Parish $tag|0")
    #endregion

    #region EPC-10 update and delete
    $u = Invoke-Api $BaseUrl 'PUT' 'ParishCalendar' 'UpdateCalendarItem' ((New-CalendarBody @{ title = "Retreat Moved $tag"; startsAt = '2099-01-14T09:00:00'; endsAt = '2099-01-14T12:00:00'; status = 5 }) + @{ id = $itemId }) $tokens.admin
    $ug = Invoke-Api $BaseUrl 'GET' 'ParishCalendar' 'GetCalendarItem' $null $tokens.admin "?id=$itemId"
    $x = Invoke-Api $BaseUrl 'DELETE' 'ParishCalendar' 'DeleteCalendarItem' $null $tokens.admin "?id=$itemId"
    $xg = Invoke-Api $BaseUrl 'GET' 'ParishCalendar' 'GetCalendarItem' $null $tokens.admin "?id=$itemId"
    $after = @((Get-Calendar $tokens.admin '2099-01-01' '2099-01-31').Data | Where-Object { $_.sourceKind -eq 1 -and $_.sourceId -eq $itemId }).Count
    Add-Case 'EPC-10' 'Update the retreat (moved to the 14th, postponed), then delete it' "200 Updated successfully.; Retreat Moved $tag on 2099-01-14 status 5; 200 Deleted successfully.; 404; 0 rows on the calendar" "$($u.Status) $($u.Message); $($ug.Data.title) on $($ug.Data.startsAt.Substring(0, 10)) status $($ug.Data.status); $($x.Status) $($x.Message); $($xg.Status); $after rows on the calendar" `
        ($u.Status -eq 200 -and $u.Message -eq 'Updated successfully.' -and $ug.Data.title -eq "Retreat Moved $tag" -and $ug.Data.startsAt -like '2099-01-14*' -and $ug.Data.status -eq 5 -and $x.Status -eq 200 -and $x.Message -eq 'Deleted successfully.' -and $xg.Status -eq 404 -and $after -eq 0)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @DioceseId int = (SELECT Id FROM dbo.Diocese WHERE Code = N'$tag');
DELETE ci FROM Parish.CalendarItem AS ci INNER JOIN dbo.Parish AS p ON p.Id = ci.ParishId WHERE p.DioceseId = @DioceseId;
DELETE FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'%$tag';
DELETE mr FROM Parish.ModuleRight AS mr INNER JOIN dbo.Parish AS p ON p.Id = mr.ParishId WHERE p.DioceseId = @DioceseId;
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Role WHERE ParishId IN (SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId);
DELETE FROM dbo.Parish WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Code = N'$tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'$tag%') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
     + (SELECT COUNT(*) FROM Parish.CalendarItem WHERE Title LIKE N'%$tag') + (SELECT COUNT(*) FROM ParishAcutis.LiturgyReading WHERE LiturgyTitle LIKE N'%$tag') AS varchar(12));
"@
    $left = Get-Scalar $cleanup
    Add-Case 'EPC-99' 'Cleanup: the test diocese, parishes, roles, rights, calendar items, reading and accounts are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

$results | Format-List Id, Status, Case, Expected, Actual | Out-String -Width 260
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
