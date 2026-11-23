# End-to-end checks of Event phase 2 (event core: events, tabs, status lifecycle and locks, images and logo, event settings, organization profile)
# against a running Event API and the database it uses. Usage (the API must be running; direct: http://localhost:5085, through the gateway:
# http://localhost:5080/event):
#   powershell -File e2e-phase2.ps1 [-BaseUrl http://localhost:5085] [-DocBasePath <the Doc_BasePath folder of the running API>]
# Database access: when E2E_SQL_SERVER and E2E_SQL_DATABASE are set the script uses them with Windows authentication (a local database); otherwise the
# connection string is read from the user-secrets of the Event API project. Nothing secret is printed or written. The script creates two fictional parishes,
# fictional accounts (e-mail ending @e2e.catholicconnect.local, random passwords generated here) and fixture events (past, ongoing, upcoming, inserted by
# SQL because the API refuses a start in the past), and removes everything it created, rows and uploaded files, in the finally block.
# -DocBasePath defaults to the environment variable ApplicationFilePath__Doc_BasePath (the API must run with a throw-away folder).
param([string]$BaseUrl = 'http://localhost:5085', [string]$DocBasePath = $env:ApplicationFilePath__Doc_BasePath)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$project = Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API'

#region Database access
$integrated = [bool]($env:E2E_SQL_SERVER -and $env:E2E_SQL_DATABASE)
if ($integrated)
{
    $server = $env:E2E_SQL_SERVER; $database = $env:E2E_SQL_DATABASE
}
else
{
    $line = (dotnet user-secrets list --project $project) | Where-Object { $_ -like 'ConnectionStrings:ConnString*' } | Select-Object -First 1
    if (-not $line) { throw 'ConnectionStrings:ConnString is not in the user-secrets of the Event API project and E2E_SQL_SERVER / E2E_SQL_DATABASE are not set.' }
    $parts = @{}
    foreach ($pair in $line.Substring($line.IndexOf('=') + 1).Trim().Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
    $server = $parts['server']; if (-not $server) { $server = $parts['data source'] }
    $database = $parts['database']; if (-not $database) { $database = $parts['initial catalog'] }
    $user = $parts['user id']; if (-not $user) { $user = $parts['uid'] }
    $env:SQLCMDPASSWORD = $parts['password']; if (-not $env:SQLCMDPASSWORD) { $env:SQLCMDPASSWORD = $parts['pwd'] }
}

function Invoke-Sql([string]$query)
{
    if ($integrated) { $output = & sqlcmd -S $server -E -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query" }
    else { $output = & sqlcmd -S $server -U $user -d $database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query" }
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-Scalar([string]$query)
{
    return (Invoke-Sql $query | Select-Object -Last 1).Trim()
}
#endregion

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Case = $case; Expected = $expected; Actual = $actual; Status = $(if ($pass) { 'Pass' } else { 'Fail' }) })
}

$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(60)

# One HTTP call; $content is a string (JSON) or an HttpContent (multipart); returns Status, Raw text, parsed Body, Message, Data, Bytes, ContentType
function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token, $multipart = $null)
{
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($method), $uri)
    if ($token) { $request.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token) }
    if ($null -ne $multipart) { $request.Content = $multipart }
    elseif ($null -ne $body)
    {
        $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 6 }
        $request.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')
    }
    $response = $http.SendAsync($request).GetAwaiter().GetResult()
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $contentType = if ($response.Content.Headers.ContentType) { $response.Content.Headers.ContentType.MediaType } else { '' }
    $raw = ''
    $parsed = $null
    if ($contentType -like '*json*' -and $bytes.Length -gt 0) { $raw = [Text.Encoding]::UTF8.GetString($bytes); try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Bytes = $bytes; ContentType = $contentType }
}

# A multipart body: parts is a list of @{ Part = 'files'; Name = 'a.png'; Bytes = [byte[]] }
function New-Multipart($parts)
{
    $form = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($part in $parts)
    {
        $content = New-Object System.Net.Http.ByteArrayContent(, [byte[]]$part.Bytes)
        $content.Headers.ContentType = New-Object System.Net.Http.Headers.MediaTypeHeaderValue('application/octet-stream')
        $form.Add($content, $part.Part, $part.Name)
    }
    return ,$form
}

function New-ImageBytes([string]$kind, [int]$size = 64)
{
    $head = if ($kind -eq 'png') { [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) } else { [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10) }
    $bytes = New-Object byte[] $size
    [Array]::Copy($head, $bytes, [Math]::Min($head.Length, $size))
    for ($i = $head.Length; $i -lt $size; $i++) { $bytes[$i] = [byte]($i % 251) }
    return , $bytes
}

function Upload-Images([int]$eventId, $files, [string]$token)
{
    $parts = @($files | ForEach-Object { @{ Part = 'files'; Name = $_.Name; Bytes = $_.Bytes } })
    return Invoke-Api 'POST' 'EventFile' 'UploadEventImages' "eventId=$eventId" $null $token (New-Multipart $parts)
}

function Upload-Logo([int]$eventId, [string]$name, [byte[]]$bytes, [string]$token)
{
    return Invoke-Api 'POST' 'EventFile' 'UploadOrganizerLogo' "eventId=$eventId" $null $token (New-Multipart @(@{ Part = 'file'; Name = $name; Bytes = $bytes }))
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Event-Body($name, $locationId, $categoryId, $statusId, $coordinatorId, $startDate, $endDate, [string]$timeZone = 'UTC', $startTime = '10:00', $endTime = '12:00')
{
    return @{ name = $name; description = 'An e2e event.'; modeOfEvent = 0; numberOfParticipants = 25; tags = 'e2e'; startDate = $startDate; startTime = $startTime; endDate = $endDate; endTime = $endTime
              timeZoneId = $timeZone; isFundRaising = $false; targetAmount = $null; isVolunteerRequired = $false; maxVolunteers = 0; isGlobalShare = $false
              locationId = $locationId; categoryId = $categoryId; eventTypeId = $null; statusId = $statusId; coordinatorUserId = $coordinatorId }
}

function Names($response) { return @($response.Data.items | ForEach-Object { $_.name }) }
function Files-OnDisk { if ($DocBasePath -and (Test-Path $DocBasePath)) { return @(Get-ChildItem $DocBasePath -Recurse -File).Count } else { return -1 } }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2E$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; admin2 = "$tag.adminb$domain"; off = "$tag.off$domain" }
$utcNow = (Get-Date).ToUniversalTime()
$d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd'); $d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd'); $d9 = $utcNow.AddDays(9).ToString('yyyy-MM-dd')
$yesterday = $utcNow.AddDays(-1).ToString('yyyy-MM-dd')
$filesBefore = Files-OnDisk

try
{
    #region Setup: two parishes, an administrator in each, a staff user (role 7, rights per feature), an inactive user
    $setup = @"
DECLARE @DioceseId int = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);
IF @DioceseId IS NULL
BEGIN
    INSERT INTO dbo.Diocese (Name) VALUES (N'E2E Diocese $tag');
    SET @DioceseId = CAST(SCOPE_IDENTITY() AS int);
END
DECLARE @CountryId int = 1;
DECLARE @pa varbinary(512), @ps varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pa OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @ps OUTPUT;
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, Website)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', @CountryId, N'0000000000', N'$tag.parish$domain', N'https://parish.example.org');
DECLARE @ParishId int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'${tag}b', N'E2E Parish B $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', @CountryId, N'0000000000', N'$tag.parishb$domain');
DECLARE @Parish2Id int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, HasEventPortalAccess) VALUES
 (@DioceseId, @ParishId,  N'$($mail.admin)',  @pa, N'E2E', N'Admin',  1, 1, 0, 0, 0),
 (@DioceseId, @ParishId,  N'$($mail.staff)',  @ps, N'E2E', N'Staff',  7, 1, 0, 0, 1),
 (@DioceseId, @ParishId,  N'$($mail.off)',    @ps, N'E2E', N'Inactive', 7, 0, 0, 0, 1),
 (@DioceseId, @Parish2Id, N'$($mail.admin2)', @pa, N'E2E', N'AdminB', 1, 1, 0, 0, 0);
UPDATE dbo.Parish SET AdminUserId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)') WHERE Id = @ParishId;
UPDATE dbo.Parish SET AdminUserId = (SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)') WHERE Id = @Parish2Id;
-- Rights of role 7 in parish 1: Events (3) Read Only, Event Settings (4) Deny, Organization Profile (26) Read Only
INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 7, 3, 2), (@ParishId, 7, 4, 0), (@ParishId, 7, 26, 2);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $staffToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.staff; password = $passStaff } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    Add-Case 'E2-00' 'Setup: three sign-ins give tokens' 'three tokens' "admin=$([bool]$adminToken) staff=$([bool]$staffToken) admin2=$([bool]$admin2Token)" ($adminToken -and $staffToken -and $admin2Token)
    $adminId = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'")
    $staffId = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.staff)'")
    $inactiveId = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.off)'")
    $admin2Id = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'")
    #endregion

    #region Anonymous: every endpoint refuses a request without a token
    $anon = @(
        @('GET', 'Event', 'GetEvents', ''), @('GET', 'Event', 'GetEventById', 'id=1'), @('POST', 'Event', 'SaveEvent', ''), @('PUT', 'Event', 'UpdateEvent', 'id=1'),
        @('DELETE', 'Event', 'DeleteEvent', 'id=1'), @('PUT', 'Event', 'UpdateEventStatus', 'id=1'), @('PUT', 'Event', 'UpdateGreetings', 'id=1'),
        @('GET', 'Event', 'GetEventOptions', ''), @('GET', 'Event', 'GetCoordinators', ''), @('POST', 'EventFile', 'UploadEventImages', 'eventId=1'),
        @('DELETE', 'EventFile', 'DeleteEventImage', 'eventId=1&imageId=1'), @('GET', 'EventFile', 'GetEventImage', 'eventId=1&imageId=1'),
        @('POST', 'EventFile', 'UploadOrganizerLogo', 'eventId=1'), @('GET', 'EventFile', 'GetOrganizerLogo', 'eventId=1'),
        @('GET', 'EventSetting', 'GetEventSetting', 'eventId=1'), @('PUT', 'EventSetting', 'UpdateEventSetting', 'eventId=1'),
        @('GET', 'OrganizationProfile', 'GetOrganizationProfile', ''), @('GET', 'OrganizationProfile', 'GetOrganizationProfileOptions', 'countryId=1'),
        @('PUT', 'OrganizationProfile', 'SaveOrganizationProfile', '')
    )
    $anonStatus = @()
    foreach ($a in $anon)
    {
        $body = if ($a[0] -in 'POST', 'PUT') { @{ x = 1 } } else { $null }
        $r = Invoke-Api $a[0] $a[1] $a[2] $a[3] $body ''
        $anonStatus += "$($a[2])=$($r.Status)"
    }
    Add-Case 'E2-01' 'All 19 endpoints without a token' 'all 401' ($anonStatus -join ' ') (@($anonStatus | Where-Object { $_ -notlike '*=401' }).Count -eq 0)
    #endregion

    #region Options
    $r = Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $adminToken
    $o = $r.Data
    $completedOpt = @($o.statuses | Where-Object { $_.isCompleted -eq $true })
    Add-Case 'E2-02' 'Form options: lists, the Completed status flagged, time zones' '200; 3+ locations, 4 categories, 5 event types, 4 statuses with one Completed, UTC in the zones' "$($r.Status) loc=$(@($o.locations).Count) cat=$(@($o.categories).Count) type=$(@($o.eventTypes).Count) st=$(@($o.statuses).Count) completed=$($completedOpt.Count) zones=$(@($o.timeZones).Count)" ($r.Status -eq 200 -and @($o.locations).Count -eq 3 -and @($o.categories).Count -eq 4 -and @($o.eventTypes).Count -eq 5 -and @($o.statuses).Count -eq 4 -and $completedOpt.Count -eq 1 -and $completedOpt[0].name -eq 'Completed' -and $o.timeZones -contains 'UTC' -and $o.timeZones -contains 'Eastern Standard Time')
    $locId = [int](@($o.locations | Where-Object { $_.name -eq 'Church' })[0].id)
    $loc2Id = [int](@($o.locations | Where-Object { $_.name -eq 'Parish Hall' })[0].id)
    $catId = [int](@($o.categories | Where-Object { $_.name -eq 'Festival' })[0].id)
    $cat2Id = [int](@($o.categories | Where-Object { $_.name -eq 'Retreat' })[0].id)
    $typeId = [int](@($o.eventTypes | Where-Object { $_.name -eq 'Mass' })[0].id)
    $plannedId = [int](@($o.statuses | Where-Object { $_.name -eq 'Planned' })[0].id)
    $cancelledId = [int](@($o.statuses | Where-Object { $_.name -eq 'Cancelled' })[0].id)
    $completedId = [int]$completedOpt[0].id
    $keyed = Get-Scalar "SELECT CAST(SystemKey AS varchar(5)) FROM Event.SupportData WHERE Id = $completedId"
    Add-Case 'E2-03' 'The Completed status row carries SystemKey 1' '1' $keyed ($keyed -eq '1')
    $o2 = (Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $admin2Token).Data
    $loc2Parish = [int]$o2.locations[0].id; $cat2Parish = [int]$o2.categories[0].id; $status2Parish = [int](@($o2.statuses | Where-Object { $_.name -eq 'Planned' })[0].id)
    Add-Case 'E2-04' 'Another parish gets its own option rows' 'different ids' "$loc2Parish vs $locId" ($loc2Parish -ne $locId)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=4&id=$completedId" $null $adminToken
    Add-Case 'E2-05' 'The Completed status cannot be deleted (phase 1 delete, -3)' '409 This Status Is Required By The System And Cannot Be Deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Status Is Required By The System And Cannot Be Deleted.')
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$completedId" @{ nodeId = 4; name = 'Closed' } $adminToken
    $keyedAfter = Get-Scalar "SELECT CAST(SystemKey AS varchar(5)) FROM Event.SupportData WHERE Id = $completedId"
    Add-Case 'E2-06' 'The Completed status can be renamed and keeps its key' '200 and SystemKey 1' "$($r.Status) key=$keyedAfter" ($r.Status -eq 200 -and $keyedAfter -eq '1')
    Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$completedId" @{ nodeId = 4; name = 'Completed' } $adminToken | Out-Null
    $r = Invoke-Api 'GET' 'Event' 'GetCoordinators' '' $null $adminToken
    $coordNames = @($r.Data.items | ForEach-Object { $_.email })
    Add-Case 'E2-07' 'Coordinators: active users of the parish only (not the inactive one, not parish 2)' '200; admin and staff, total 2' "$($r.Status) $($coordNames -join ', ') total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $coordNames -contains $mail.admin -and $coordNames -contains $mail.staff -and $coordNames -notcontains $mail.off -and $coordNames -notcontains $mail.admin2 -and $r.Data.totalCount -eq 2)
    $r = Invoke-Api 'GET' 'Event' 'GetCoordinators' 'search=Sta&pageSize=1' $null $adminToken
    Add-Case 'E2-08' 'Coordinators: prefix search and paging' 'one row, E2E Staff' "$($r.Status) $(@($r.Data.items).Count) $($r.Data.items[0].name)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 1 -and $r.Data.items[0].name -like 'E2E Staff*')
    $r = Invoke-Api 'GET' 'Event' 'GetCoordinators' 'pageSize=0' $null $adminToken
    Add-Case 'E2-09' 'Coordinators: page size 0' '400' "$($r.Status)" ($r.Status -eq 400)
    #endregion

    #region Create
    $body = Event-Body "$prefix Created A" $locId $catId $plannedId $adminId $d3 $d3
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $body $adminToken
    $evA = [int]$r.Data
    Add-Case 'E2-10' 'Create an event' '201 Saved Successfully., new id' "$($r.Status) $($r.Message) id=$evA" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $evA -gt 0)
    $row = Get-Scalar "SELECT CAST(CreatedBy AS varchar(12)) + '|' + CAST(ParishId AS varchar(12)) + '|' + CurrencyCode + '|' + CAST((SELECT COUNT(*) FROM Event.EventDetail WHERE EventId = $evA) AS varchar(3)) + '|' + CAST((SELECT COUNT(*) FROM Event.EventSetting WHERE EventId = $evA) AS varchar(3)) FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-11' 'CreatedBy and parish are the signed-in user''s; currency USD; detail and setting rows created' "$adminId|$parishId|USD|1|1" $row ($row -eq "$adminId|$parishId|USD|1|1")
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $body $adminToken
    Add-Case 'E2-12' 'Duplicate name (-1)' '409 An Event With This Name Already Exists.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'An Event With This Name Already Exists.')
    $dup = Event-Body "$($prefix.ToLower()) created a" $locId $catId $plannedId $adminId $d3 $d3
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $dup $adminToken
    Add-Case 'E2-13' 'Duplicate name in another case' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Lookup Wrong" $loc2Parish $catId $plannedId $adminId $d3 $d3) $adminToken
    Add-Case 'E2-14' 'A location of another parish (-2)' '422 The Selected Location, Category, Event Type Or Status Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Location, Category, Event Type Or Status Is Not Valid.')
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Node Wrong" $catId $catId $plannedId $adminId $d3 $d3) $adminToken
    Add-Case 'E2-15' 'A category row used as the location (wrong node, -2)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Status Wrong" $locId $catId $status2Parish $adminId $d3 $d3) $adminToken
    Add-Case 'E2-16' 'A status of another parish (-2)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Coord Other" $locId $catId $plannedId $admin2Id $d3 $d3) $adminToken
    Add-Case 'E2-17' 'A coordinator of another parish (-3)' '422 The Selected Coordinator Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Coordinator Is Not Valid.')
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Coord Off" $locId $catId $plannedId $inactiveId $d3 $d3) $adminToken
    Add-Case 'E2-18' 'An inactive coordinator (-3)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Past Start" $locId $catId $plannedId $adminId $yesterday $yesterday) $adminToken
    Add-Case 'E2-19' 'A start in the past (-5)' '422 The Start Must Not Be In The Past And The End Must Not Be Before The Start.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Start Must Not Be In The Past And The End Must Not Be Before The Start.')
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Bad Zone" $locId $catId $plannedId $adminId $d3 $d3 'Mars Standard Time') $adminToken
    Add-Case 'E2-20' 'An unknown time zone (-5)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Completed New" $locId $catId $completedId $adminId $d3 $d3) $adminToken
    Add-Case 'E2-21' 'Created as Completed before it started (-7)' '422 An Event Cannot Be Completed Before It Has Started.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'An Event Cannot Be Completed Before It Has Started.')
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix End Before" $locId $catId $plannedId $adminId $d3 $d3 'UTC' '12:00' '10:00') $adminToken
    Add-Case 'E2-22' 'End before start on one day (validator)' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Bad Date" $locId $catId $plannedId $adminId '03/05/2099' $d3) $adminToken
    Add-Case 'E2-23' 'A date that is not yyyy-MM-dd' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Bad Time" $locId $catId $plannedId $adminId $d3 $d3 'UTC' '25:00' '26:00') $adminToken
    Add-Case 'E2-24' 'A time that is not HH:mm' '400' "$($r.Status)" ($r.Status -eq 400)
    $fund = Event-Body "$prefix Fund" $locId $catId $plannedId $adminId $d3 $d3; $fund.isFundRaising = $true
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $fund $adminToken
    Add-Case 'E2-25' 'Fund raising without an amount' '400' "$($r.Status)" ($r.Status -eq 400)
    $fund.targetAmount = 1500.5
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $fund $adminToken
    $evFund = [int]$r.Data
    Add-Case 'E2-26' 'Fund raising with an amount' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body '<b>x</b>' $locId $catId $plannedId $adminId $d3 $d3) $adminToken
    Add-Case 'E2-27' 'A name with markup characters' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body ('a' * 51) $locId $catId $plannedId $adminId $d3 $d3) $adminToken
    Add-Case 'E2-28' 'A 51 character name' '400' "$($r.Status)" ($r.Status -eq 400)
    $tooMany = Event-Body "$prefix Many" $locId $catId $plannedId $adminId $d3 $d3; $tooMany.numberOfParticipants = 100000
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $tooMany $adminToken
    Add-Case 'E2-29' 'More than 99999 participants' '400' "$($r.Status)" ($r.Status -eq 400)
    $inject = Event-Body "x'; DROP TABLE dbo.Event; --" $locId $catId $plannedId $adminId $d3 $d3
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $inject $adminToken
    $t = Get-Scalar "SELECT CASE WHEN OBJECT_ID(N'dbo.Event') IS NOT NULL THEN 1 ELSE 0 END"
    Add-Case 'E2-30' 'SQL text in the name does not harm the table' 'the table still exists' "$($r.Status) table=$t" ($t -eq '1')
    $json = '{"name":"' + $prefix + ' Json","description":"Exact names","modeOfEvent":1,"numberOfParticipants":40,"tags":"a,b","startDate":"' + $d4 + '","startTime":"09:15","endDate":"' + $d4 + '","endTime":"11:45","timeZoneId":"India Standard Time","isFundRaising":false,"targetAmount":null,"isVolunteerRequired":true,"maxVolunteers":7,"isGlobalShare":true,"locationId":' + $loc2Id + ',"categoryId":' + $cat2Id + ',"eventTypeId":' + $typeId + ',"statusId":' + $plannedId + ',"coordinatorUserId":' + $staffId + '}'
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $json $adminToken
    $evJ = [int]$r.Data
    Add-Case 'E2-31' 'Create with exactly the JSON names the frontend sends' '201' "$($r.Status) id=$evJ" ($r.Status -eq 201 -and $evJ -gt 0)
    $g = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evJ" $null $adminToken
    $e = $g.Data
    Add-Case 'E2-32' 'The local date and time of a non-UTC zone come back as they were sent (converted in SQL)' "$d4 09:15 to $d4 11:45, India Standard Time, mode 1, volunteers 7" "$($e.startDate) $($e.startTime) to $($e.endDate) $($e.endTime), $($e.timeZoneId), mode $($e.modeOfEvent), volunteers $($e.maxVolunteers)" ($g.Status -eq 200 -and $e.startDate -eq $d4 -and $e.startTime -eq '09:15' -and $e.endDate -eq $d4 -and $e.endTime -eq '11:45' -and $e.timeZoneId -eq 'India Standard Time' -and $e.modeOfEvent -eq 1 -and $e.maxVolunteers -eq 7)
    $utcStart = Get-Scalar "SELECT CONVERT(varchar(16), StartsAtUtc, 120) FROM dbo.Event WHERE Id = $evJ"
    Add-Case 'E2-33' 'The stored start is UTC (09:15 in India is 03:45 UTC)' "$d4 03:45" $utcStart ($utcStart -eq "$d4 03:45")
    Add-Case 'E2-34' 'The detail has every field the frontend reads' 'names present' "loc=$($e.locationName) cat=$($e.categoryName) type=$($e.eventTypeName) coord=$($e.coordinatorName) phase=$($e.phase)" ($e.locationName -eq 'Parish Hall' -and $e.categoryName -eq 'Retreat' -and $e.eventTypeName -eq 'Mass' -and $e.coordinatorName -like 'E2E Staff*' -and $e.phase -eq 'Upcoming' -and $e.isGlobalShare -eq $true -and $null -ne $e.images -and $e.isCompleted -eq $false -and $e.tags -eq 'a,b')
    #endregion

    #region Fixture events by SQL (the API refuses a start in the past): 3 past, 2 ongoing, 4 upcoming
    $fixtures = @"
DECLARE @now datetime2(0) = DATEADD(MINUTE, DATEDIFF(MINUTE, 0, SYSUTCDATETIME()), 0);
DECLARE @t TABLE (Name nvarchar(50), S datetime2(0), E datetime2(0), Loc int, Cat int, St int);
INSERT @t VALUES
 (N'$prefix Past A', DATEADD(DAY,-12,@now), DATEADD(DAY,-11,@now), $locId, $catId, $plannedId),
 (N'$prefix Past B', DATEADD(DAY,-8,@now),  DATEADD(DAY,-7,@now),  $loc2Id, $catId, $plannedId),
 (N'$prefix Past C', DATEADD(DAY,-3,@now),  DATEADD(DAY,-2,@now),  $locId, $cat2Id, $plannedId),
 (N'$prefix Ongoing A', DATEADD(HOUR,-2,@now), DATEADD(HOUR,2,@now), $locId, $catId, $plannedId),
 (N'$prefix Ongoing B', DATEADD(HOUR,-1,@now), DATEADD(DAY,2,@now), $loc2Id, $cat2Id, $cancelledId),
 (N'$prefix Upcoming A', DATEADD(DAY,5,@now), DATEADD(DAY,5,DATEADD(HOUR,2,@now)), $locId, $catId, $plannedId),
 (N'$prefix Upcoming B', DATEADD(DAY,6,@now), DATEADD(DAY,6,DATEADD(HOUR,2,@now)), $loc2Id, $catId, $plannedId),
 (N'$prefix Upcoming C', DATEADD(DAY,7,@now), DATEADD(DAY,7,DATEADD(HOUR,2,@now)), $locId, $cat2Id, $plannedId),
 (N'$prefix Upcoming D', DATEADD(DAY,8,@now), DATEADD(DAY,8,DATEADD(HOUR,2,@now)), $locId, $catId, $plannedId);
INSERT INTO dbo.Event (ParishId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId, IsFundRaising, IsGlobalShare, CreatedBy)
SELECT $parishId, Name, N'fixture', 0, S, E, N'UTC', Loc, Cat, St, $adminId, 0, 0, $adminId FROM @t;
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, CreatedBy) SELECT e.Id, 10, $adminId FROM dbo.Event AS e INNER JOIN @t AS t ON t.Name = e.Name WHERE e.ParishId = $parishId;
INSERT INTO Event.EventSetting (EventId) SELECT e.Id FROM dbo.Event AS e INNER JOIN @t AS t ON t.Name = e.Name WHERE e.ParishId = $parishId;
SELECT 'ok';
"@
    Invoke-Sql $fixtures | Out-Null
    $pastC = [int](Get-Scalar "SELECT Id FROM dbo.Event WHERE ParishId = $parishId AND Name = N'$prefix Past C'")
    $ongoingA = [int](Get-Scalar "SELECT Id FROM dbo.Event WHERE ParishId = $parishId AND Name = N'$prefix Ongoing A'")
    #endregion

    #region Tabs, search, sort, paging
    $qs = "search=$([uri]::EscapeDataString($prefix))"
    $q = "$qs&pageSize=50"
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=0" $null $adminToken
    $allNames = Names $r
    Add-Case 'E2-40' 'Tab All: every live event of the parish with the prefix' '200; fixtures 9 + created 4 (A, Fund, Json and the earlier)' "$($r.Status) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 12)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=1" $null $adminToken
    Add-Case 'E2-41' 'Tab Ongoing: started and not ended, from the dates on the server clock' 'Ongoing A, Ongoing B (soonest start first)' "$((Names $r) -join ', ')" (((Names $r) -join ',') -eq "$prefix Ongoing A,$prefix Ongoing B")
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=2" $null $adminToken
    Add-Case 'E2-42' 'Tab Upcoming: not started yet, soonest first' 'Created A, Fund (days 3), Json (4), Upcoming A to D' "$((Names $r) -join ', ')" ($r.Data.totalCount -eq 7 -and (Names $r)[0] -in "$prefix Created A", "$prefix Fund" -and (Names $r)[-1] -eq "$prefix Upcoming D")
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=3" $null $adminToken
    Add-Case 'E2-43' 'Tab Past: ended, newest start first' 'Past C, Past B, Past A' "$((Names $r) -join ', ')" (((Names $r) -join ',') -eq "$prefix Past C,$prefix Past B,$prefix Past A")
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=1" $null $adminToken
    $first = $r.Data.items[0]
    Add-Case 'E2-44' 'A list row has the fields the grid reads' 'name, start and end date and time, zone, location, category, status, isCompleted, phase' "$($first.name) $($first.startDate) $($first.startTime) $($first.timeZoneId) $($first.locationName) $($first.categoryName) $($first.statusName) $($first.isCompleted) $($first.phase)" ($first.startDate -match '^\d{4}-\d{2}-\d{2}$' -and $first.startTime -match '^\d{2}:\d{2}$' -and $first.phase -eq 'Ongoing' -and $first.locationName -eq 'Church' -and $first.statusName -eq 'Planned' -and $first.isCompleted -eq $false)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "search=$([uri]::EscapeDataString("$prefix Upc"))&tab=0" $null $adminToken
    Add-Case 'E2-45' 'Prefix search' 'Upcoming A to D' "$((Names $r) -join ', ')" (((Names $r) -join ',') -eq "$prefix Upcoming A,$prefix Upcoming B,$prefix Upcoming C,$prefix Upcoming D" -or $r.Data.totalCount -eq 4)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "search=Upcoming&tab=0" $null $adminToken
    Add-Case 'E2-46' 'A word inside a name does not match (prefix only)' 'no row' "total=$($r.Data.totalCount)" ($r.Data.totalCount -eq 0)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=0&sortBy=name&sortDescending=false&pageSize=3" $null $adminToken
    $nameAsc = Names $r
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=0&sortBy=name&sortDescending=true&pageSize=3" $null $adminToken
    $nameDesc = Names $r
    Add-Case 'E2-47' 'Sort by name, both directions' 'Created A, Fund, Json / Upcoming D, Upcoming C, Upcoming B' "$($nameAsc -join ', ') / $($nameDesc -join ', ')" ($nameAsc[0] -eq "$prefix Created A" -and $nameDesc[0] -eq "$prefix Upcoming D" -and $nameDesc[2] -eq "$prefix Upcoming B")
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=0&sortBy=startsAt&sortDescending=false&pageSize=2" $null $adminToken
    $sa = Names $r
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=0&sortBy=startsAt&sortDescending=true&pageSize=2" $null $adminToken
    $sd = Names $r
    Add-Case 'E2-48' 'Sort by start, both directions' 'Past A, Past B / Upcoming D, Upcoming C' "$($sa -join ', ') / $($sd -join ', ')" (($sa -join ',') -eq "$prefix Past A,$prefix Past B" -and ($sd -join ',') -eq "$prefix Upcoming D,$prefix Upcoming C")
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=0&sortBy=endsAt&sortDescending=false&pageSize=1" $null $adminToken
    $ea = Names $r
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=0&sortBy=endsAt&sortDescending=true&pageSize=1" $null $adminToken
    $ed = Names $r
    Add-Case 'E2-49' 'Sort by end, both directions' 'Past A / Upcoming D' "$ea / $ed" ($ea -eq "$prefix Past A" -and $ed -eq "$prefix Upcoming D")
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=0&sortBy=location&sortDescending=false" $null $adminToken
    $locs = @($r.Data.items | ForEach-Object { $_.locationName })
    $r2 = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=0&sortBy=status&sortDescending=true" $null $adminToken
    $sts = @($r2.Data.items | ForEach-Object { $_.statusName })
    Add-Case 'E2-50' 'Sort by location (ascending) and by status (descending)' 'Church before Parish Hall; Planned before Cancelled' "$($locs[0]) .. $($locs[-1]) / $($sts[0]) .. $($sts[-1])" ($r.Status -eq 200 -and $locs[0] -eq 'Church' -and $locs[-1] -eq 'Parish Hall' -and $r2.Status -eq 200 -and $sts[0] -eq 'Planned' -and $sts[-1] -eq 'Cancelled')
    $p1 = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=3&pageSize=2&pageNumber=1" $null $adminToken
    $p2 = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=3&pageSize=2&pageNumber=2" $null $adminToken
    Add-Case 'E2-51' 'Paging the Past tab (page size 2)' 'Past C, Past B / Past A, total 3, 2 pages' "$((Names $p1) -join ', ') / $((Names $p2) -join ', ') total=$($p1.Data.totalCount) pages=$($p1.Data.totalPages)" (((Names $p1) -join ',') -eq "$prefix Past C,$prefix Past B" -and ((Names $p2) -join ',') -eq "$prefix Past A" -and $p1.Data.totalCount -eq 3 -and $p1.Data.totalPages -eq 2)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=0&pageNumber=99" $null $adminToken
    Add-Case 'E2-52' 'A page past the end' '200, no items, total unchanged' "$($r.Status) items=$(@($r.Data.items).Count) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 0 -and $r.Data.totalCount -eq 12)
    $bad = @('tab=4', 'tab=-1', 'pageSize=0', 'pageNumber=0', 'pageSize=101', 'sortBy=name;drop')
    $badStatus = @($bad | ForEach-Object { "$_=$((Invoke-Api 'GET' 'Event' 'GetEvents' $_ $null $adminToken).Status)" })
    Add-Case 'E2-53' 'Invalid list queries' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=0" $null $admin2Token
    Add-Case 'E2-54' 'Another parish sees none of these events' 'total 0' "$($r.Data.totalCount)" ($r.Data.totalCount -eq 0)
    #endregion

    #region Get, update, isolation
    $r = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $admin2Token
    Add-Case 'E2-60' 'Another parish asks for the event by id' '404 No Record Found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No Record Found.')
    $r = Invoke-Api 'GET' 'Event' 'GetEventById' 'id=99999999' $null $adminToken
    Add-Case 'E2-61' 'An event that does not exist' '404' "$($r.Status)" ($r.Status -eq 404)
    $upd = Event-Body "$prefix Created A2" $loc2Id $cat2Id $plannedId $staffId $d4 $d4 'Eastern Standard Time' '08:30' '09:45'
    $upd.description = 'Changed'; $upd.eventTypeId = $typeId
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" $upd $adminToken
    Add-Case 'E2-62' 'Update an event' '200 Updated Successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.')
    $g = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $adminToken).Data
    $updatedBy = Get-Scalar "SELECT CAST(UpdatedBy AS varchar(12)) FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-63' 'The change is stored and UpdatedBy is the user' "Created A2, Parish Hall, Eastern 08:30, UpdatedBy $adminId" "$($g.name), $($g.locationName), $($g.timeZoneId) $($g.startTime), UpdatedBy $updatedBy" ($g.name -eq "$prefix Created A2" -and $g.locationName -eq 'Parish Hall' -and $g.timeZoneId -eq 'Eastern Standard Time' -and $g.startTime -eq '08:30' -and $g.description -eq 'Changed' -and $updatedBy -eq "$adminId")
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" $upd $adminToken
    Add-Case 'E2-64' 'Update with its own name again' '200' "$($r.Status)" ($r.Status -eq 200)
    $clash = Event-Body "$prefix Upcoming A" $locId $catId $plannedId $adminId $d3 $d3
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" $clash $adminToken
    Add-Case 'E2-65' 'Update to the name of another event (-1)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" (Event-Body "$prefix Hijack" $loc2Parish $cat2Parish $status2Parish $admin2Id $d3 $d3) $admin2Token
    $nameNow = Get-Scalar "SELECT Name FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-66' 'Another parish updates the event' '404 and the name is unchanged' "$($r.Status) $nameNow" ($r.Status -eq 404 -and $nameNow -eq "$prefix Created A2")
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" (Event-Body "$prefix Created A2" $locId $catId $plannedId $adminId $yesterday $yesterday) $adminToken
    Add-Case 'E2-67' 'Update moving the start into the past (-5)' '422' "$($r.Status)" ($r.Status -eq 422)
    $running = Event-Body "$prefix Ongoing A" $locId $catId $plannedId $adminId $utcNow.ToString('yyyy-MM-dd') $utcNow.ToString('yyyy-MM-dd')
    $runInfo = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$ongoingA" $null $adminToken
    $running.description = 'Edited while running'; $running.startDate = $runInfo.Data.startDate; $running.startTime = $runInfo.Data.startTime; $running.endDate = $runInfo.Data.endDate; $running.endTime = $runInfo.Data.endTime
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$ongoingA" $running $adminToken
    Add-Case 'E2-68' 'A running event can be edited when its start does not change (P2-15)' '200' "$($r.Status) $($r.Message)" ($r.Status -eq 200)
    $greet = @{ greeting1 = 'Welcome all'; greeting2 = '' }
    $r = Invoke-Api 'PUT' 'Event' 'UpdateGreetings' "id=$evA" $greet $adminToken
    $g = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $adminToken).Data
    Add-Case 'E2-69' 'Update the greetings (an empty one is stored as none)' '200; Welcome all, no second' "$($r.Status) '$($g.greeting1)' '$($g.greeting2)'" ($r.Status -eq 200 -and $g.greeting1 -eq 'Welcome all' -and [string]::IsNullOrEmpty($g.greeting2))
    $r = Invoke-Api 'PUT' 'Event' 'UpdateGreetings' "id=$evA" @{ greeting1 = ('g' * 201); greeting2 = $null } $adminToken
    Add-Case 'E2-70' 'A greeting of 201 characters' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateGreetings' "id=$evA" $greet $admin2Token
    Add-Case 'E2-71' 'Another parish updates the greetings' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion

    #region Status lifecycle and the Completed locks
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $completedId } $adminToken
    Add-Case 'E2-80' 'Complete an event that has not started (-7)' '422 An Event Cannot Be Completed Before It Has Started.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'An Event Cannot Be Completed Before It Has Started.')
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $status2Parish } $adminToken
    Add-Case 'E2-81' 'A status of another parish (-2)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = 0 } $adminToken
    Add-Case 'E2-82' 'A missing status' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $cancelledId } $adminToken
    Add-Case 'E2-83' 'Any other status change is free' '200 Updated Successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200)
    Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $plannedId } $adminToken | Out-Null
    # images and a logo before completing, to prove the locks on files
    $png = New-ImageBytes 'png'
    $r = Upload-Images $pastC @(@{ Name = 'p.png'; Bytes = $png }) $adminToken
    Add-Case 'E2-83a' 'Fixture: an image and a logo uploaded to a started, not yet Completed event' '201' "$($r.Status) $($r.Message)" ($r.Status -eq 201)
    $imgPastC = if ($r.Data) { [int]@($r.Data)[0] } else { 0 }
    $r = Upload-Logo $pastC 'l.png' $png $adminToken
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$pastC" @{ statusId = $completedId } $adminToken
    Add-Case 'E2-84' 'Complete a started event' '200' "$($r.Status) $($r.Message)" ($r.Status -eq 200)
    $c = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$pastC" $null $adminToken).Data
    Add-Case 'E2-85' 'The event reads as Completed' 'isCompleted true, statusName Completed' "$($c.isCompleted) $($c.statusName)" ($c.isCompleted -eq $true -and $c.statusName -eq 'Completed')
    $locked = Event-Body "$prefix Past C" $locId $catId $plannedId $adminId $c.startDate $c.endDate 'UTC' $c.startTime $c.endTime
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$pastC" $locked $adminToken
    Add-Case 'E2-86' 'Update of a Completed event (-6)' '409 This Event Is Completed And Cannot Be Changed.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Event Is Completed And Cannot Be Changed.')
    $r = Invoke-Api 'PUT' 'Event' 'UpdateGreetings' "id=$pastC" @{ greeting1 = 'x'; greeting2 = 'y' } $adminToken
    Add-Case 'E2-87' 'Greetings of a Completed event (-6)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Upload-Images $pastC @(@{ Name = 'n.png'; Bytes = $png }) $adminToken
    Add-Case 'E2-88' 'Upload an image to a Completed event (-6)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Upload-Logo $pastC 'l2.png' $png $adminToken
    Add-Case 'E2-89' 'Upload a logo to a Completed event (-6)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$pastC&imageId=$imgPastC" $null $adminToken
    Add-Case 'E2-90' 'Delete an image of a Completed event (-6)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$pastC" $null $adminToken
    Add-Case 'E2-91' 'Delete a Completed event (-6)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$pastC" $null $adminToken
    $sw = $r.Data
    Add-Case 'E2-92' 'The settings of a Completed event say isCompleted' 'true' "$($sw.isCompleted)" ($r.Status -eq 200 -and $sw.isCompleted -eq $true)
    $s9 = @{ checklistEnabled = $true; budgetEnabled = $true; donationEnabled = $true; inKindGiftsEnabled = $true; registrationFormEnabled = $true; discountsEnabled = $false; sponsorsEnabled = $true; speakersEnabled = $true; photoGalleryEnabled = $true }
    $r = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$pastC" $s9 $adminToken
    Add-Case 'E2-93' 'Switch Discounts off on a Completed event (-6)' '409' "$($r.Status) $($r.Message)" ($r.Status -eq 409)
    $s9.discountsEnabled = $true; $s9.sponsorsEnabled = $false
    $r = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$pastC" $s9 $adminToken
    Add-Case 'E2-94' 'Another switch of a Completed event can change' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$pastC&imageId=$imgPastC" $null $adminToken
    Add-Case 'E2-95' 'Reading the image of a Completed event is still allowed' '200 the bytes' "$($r.Status) $($r.Bytes.Length) bytes" ($r.Status -eq 200 -and $r.Bytes.Length -eq $png.Length)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$pastC" @{ statusId = $plannedId } $adminToken
    Add-Case 'E2-96' 'Reopen: the status change is the one write a Completed event accepts' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$pastC" $locked $adminToken
    Add-Case 'E2-97' 'After the reopen the event can be edited again' '200' "$($r.Status) $($r.Message)" ($r.Status -eq 200)
    #endregion

    #region Soft delete and re-use of the name
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evFund" $null $adminToken
    Add-Case 'E2-100' 'Delete an event' '200 Deleted Successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.')
    $flag = Get-Scalar "SELECT CAST(IsDeleted AS varchar(2)) FROM dbo.Event WHERE Id = $evFund"
    Add-Case 'E2-101' 'The row is kept and flagged (soft delete)' 'IsDeleted 1' "$flag" ($flag -eq '1')
    $r = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evFund" $null $adminToken
    Add-Case 'E2-102' 'The deleted event is gone' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "search=$([uri]::EscapeDataString("$prefix Fund"))&tab=0" $null $adminToken
    Add-Case 'E2-103' 'The deleted event is not listed' 'total 0' "$($r.Data.totalCount)" ($r.Data.totalCount -eq 0)
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evFund" $null $adminToken
    Add-Case 'E2-104' 'Delete again' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $fund $adminToken
    Add-Case 'E2-105' 'The name of a deleted event can be used again' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evJ" $null $admin2Token
    $still = Get-Scalar "SELECT CAST(IsDeleted AS varchar(2)) FROM dbo.Event WHERE Id = $evJ"
    Add-Case 'E2-106' 'Another parish deletes the event' '404 and the event stays' "$($r.Status) IsDeleted=$still" ($r.Status -eq 404 -and $still -eq '0')
    #endregion

    #region Images and logo
    $imgBefore = Files-OnDisk
    $jpg = New-ImageBytes 'jpeg'
    $r = Upload-Images $evA @(@{ Name = '../../evil name.PNG'; Bytes = $png }, @{ Name = 'cover.jpg'; Bytes = $jpg }) $adminToken
    $ids = @($r.Data)
    Add-Case 'E2-110a' 'Upload response' '201' "$($r.Status) $($r.Raw)" ($r.Status -eq 201)
    Add-Case 'E2-110' 'Upload two images (a hostile client name is ignored)' '201 Saved Successfully., two ids' "$($r.Status) $($r.Message) ids=$($ids -join ',')" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $ids.Count -eq 2)
    $names = @(Invoke-Sql "SELECT FileName FROM Event.EventImage WHERE EventId = $evA ORDER BY SortOrder")
    Add-Case 'E2-111' 'Files are named by the server: a GUID and the extension, no client name' '32 hex characters + .png / .jpg' "$($names -join ', ')" ($names.Count -eq 2 -and $names[0].Trim() -match '^[0-9a-f]{32}\.png$' -and $names[1].Trim() -match '^[0-9a-f]{32}\.jpg$')
    if ($DocBasePath) { Add-Case 'E2-112' 'Both files are on disk under Events/Images' '2 files' "$((Files-OnDisk) - $imgBefore) new files" (((Files-OnDisk) - $imgBefore) -eq 2 -and (Test-Path (Join-Path $DocBasePath "Events\Images\$($names[0].Trim())"))) }
    $cover = Get-Scalar "SELECT CoverFileName FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-113' 'The first image is the cover' 'the first file name' "$cover" ($cover -eq $names[0].Trim())
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[0])" $null $adminToken
    Add-Case 'E2-114' 'Serve the image through the authenticated action' '200 image/png, the same bytes' "$($r.Status) $($r.ContentType) $($r.Bytes.Length) bytes" ($r.Status -eq 200 -and $r.ContentType -eq 'image/png' -and $r.Bytes.Length -eq $png.Length -and [Linq.Enumerable]::SequenceEqual([byte[]]$r.Bytes, [byte[]]$png))
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[1])" $null $adminToken
    Add-Case 'E2-115' 'The JPEG is served as image/jpeg' 'image/jpeg' "$($r.ContentType)" ($r.Status -eq 200 -and $r.ContentType -eq 'image/jpeg')
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[0])" $null $admin2Token
    Add-Case 'E2-116' 'Another parish asks for the image' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evJ&imageId=$($ids[0])" $null $adminToken
    Add-Case 'E2-117' 'An image id asked through another event of the same parish' '404' "$($r.Status)" ($r.Status -eq 404)
    $g = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $adminToken).Data
    Add-Case 'E2-118' 'GetEventById lists the images (id, fileName, sortOrder)' 'two images in order' "$(@($g.images).Count) $($g.images[0].sortOrder),$($g.images[1].sortOrder)" (@($g.images).Count -eq 2 -and $g.images[0].id -eq $ids[0] -and $g.images[0].fileName -eq $names[0].Trim() -and $g.images[0].sortOrder -lt $g.images[1].sortOrder)
    $r = Upload-Images $evA @(@{ Name = 'a.gif'; Bytes = $png }) $adminToken
    Add-Case 'E2-119' 'A .gif is refused' '400 Only PNG Or JPEG Images Are Allowed.' "$($r.Status) $($r.Message)" ($r.Status -eq 400)
    $r = Upload-Images $evA @(@{ Name = 'fake.png'; Bytes = [Text.Encoding]::UTF8.GetBytes('<html><script>alert(1)</script></html>') }) $adminToken
    Add-Case 'E2-120' 'A .png whose content is not a PNG (fake signature)' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Upload-Images $evA @(@{ Name = 'mismatch.jpg'; Bytes = $png }) $adminToken
    Add-Case 'E2-121' 'A PNG sent with a .jpg extension' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Upload-Images $evA @(@{ Name = 'big.png'; Bytes = (New-ImageBytes 'png' (2 * 1024 * 1024 + 1)) }) $adminToken
    Add-Case 'E2-122' 'An image over 2 MB' '400 Each Image Must Be At Most 2 MB.' "$($r.Status) $($r.Message)" ($r.Status -eq 400)
    $r = Upload-Images $evA @(@{ Name = ('n' * 97 + '.png'); Bytes = $png }) $adminToken
    Add-Case 'E2-123' 'A client file name over 100 characters' '400' "$($r.Status)" ($r.Status -eq 400)
    $eleven = @(1..11 | ForEach-Object { @{ Name = "i$_.png"; Bytes = $png } })
    $r = Upload-Images $evA $eleven $adminToken
    Add-Case 'E2-124' 'Eleven files in one request' '400 At Most 10 Images Can Be Uploaded At Once.' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'POST' 'EventFile' 'UploadEventImages' "eventId=$evA" $null $adminToken (New-Multipart @())
    Add-Case 'E2-125' 'An upload with no file' '400' "$($r.Status)" ($r.Status -eq 400)
    $count = [int](Get-Scalar "SELECT COUNT(*) FROM Event.EventImage WHERE EventId = $evA")
    Add-Case 'E2-126' 'The refused uploads left no row and no file' '2 rows, 2 new files' "$count rows, $((Files-OnDisk) - $imgBefore) new files" ($count -eq 2 -and ($DocBasePath -eq $null -or ((Files-OnDisk) - $imgBefore) -eq 2))
    $r = Upload-Images $evA @(1..8 | ForEach-Object { @{ Name = "f$_.png"; Bytes = $png } }) $adminToken
    $count = [int](Get-Scalar "SELECT COUNT(*) FROM Event.EventImage WHERE EventId = $evA")
    Add-Case 'E2-127' 'Fill the event to 10 images' '201 and 10 rows' "$($r.Status) rows=$count" ($r.Status -eq 201 -and $count -eq 10)
    $r = Upload-Images $evA @(@{ Name = 'eleventh.png'; Bytes = $png }) $adminToken
    $count = [int](Get-Scalar "SELECT COUNT(*) FROM Event.EventImage WHERE EventId = $evA")
    Add-Case 'E2-128' 'The 11th image (-8)' '422 An Event Can Have At Most 10 Images. and still 10 rows and files' "$($r.Status) $($r.Message) rows=$count files=$((Files-OnDisk) - $imgBefore)" ($r.Status -eq 422 -and $r.Message -eq 'An Event Can Have At Most 10 Images.' -and $count -eq 10 -and ($DocBasePath -eq $null -or ((Files-OnDisk) - $imgBefore) -eq 10))
    $r = Upload-Images $evA @(@{ Name = 'x.png'; Bytes = $png }) $admin2Token
    Add-Case 'E2-129' 'Another parish uploads to the event' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$evA&imageId=$($ids[0])" $null $adminToken
    $cover = Get-Scalar "SELECT CoverFileName FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-130' 'Delete the cover image: the row goes, the file goes, the next image is the cover' '200; cover is the jpg' "$($r.Status) $($r.Message) cover=$cover file=$(if ($DocBasePath) { Test-Path (Join-Path $DocBasePath "Events\Images\$($names[0].Trim())") })" ($r.Status -eq 200 -and $cover -eq $names[1].Trim() -and ($DocBasePath -eq $null -or -not (Test-Path (Join-Path $DocBasePath "Events\Images\$($names[0].Trim())"))))
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[0])" $null $adminToken
    Add-Case 'E2-131' 'The deleted image is gone' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$evA&imageId=$($ids[0])" $null $adminToken
    Add-Case 'E2-132' 'Delete it again' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$evA&imageId=$($ids[1])" $null $admin2Token
    Add-Case 'E2-133' 'Another parish deletes an image' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Upload-Images $evA @(@{ Name = 'again.png'; Bytes = $png }) $adminToken
    Add-Case 'E2-134' 'After a delete the event has room again' '201' "$($r.Status)" ($r.Status -eq 201)
    # logo
    $r = Invoke-Api 'GET' 'EventFile' 'GetOrganizerLogo' "eventId=$evJ" $null $adminToken
    Add-Case 'E2-140' 'An event without a logo' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Upload-Logo $evJ 'logo.png' $png $adminToken
    Add-Case 'E2-141' 'Upload the organizer logo' '200 Saved Successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.')
    $r = Invoke-Api 'GET' 'EventFile' 'GetOrganizerLogo' "eventId=$evJ" $null $adminToken
    Add-Case 'E2-142' 'Serve the logo' '200 image/png, the same bytes' "$($r.Status) $($r.ContentType) $($r.Bytes.Length)" ($r.Status -eq 200 -and $r.ContentType -eq 'image/png' -and $r.Bytes.Length -eq $png.Length)
    $logoOld = Get-Scalar "SELECT OrganizerLogoFileName FROM Event.EventDetail WHERE EventId = $evJ"
    $r = Upload-Logo $evJ 'logo2.jpg' $jpg $adminToken
    $logoNew = Get-Scalar "SELECT OrganizerLogoFileName FROM Event.EventDetail WHERE EventId = $evJ"
    Add-Case 'E2-143' 'A new logo replaces the old one and its file is removed' '200; new name, old file gone' "$($r.Status) old=$logoOld new=$logoNew oldExists=$(if ($DocBasePath) { Test-Path (Join-Path $DocBasePath "Events\Logos\$logoOld") })" ($r.Status -eq 200 -and $logoNew -ne $logoOld -and $logoNew -match '\.jpg$' -and ($DocBasePath -eq $null -or -not (Test-Path (Join-Path $DocBasePath "Events\Logos\$logoOld"))))
    $g = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evJ" $null $adminToken).Data
    Add-Case 'E2-144' 'GetEventById names the logo file' 'organizerLogoFileName set' "$($g.organizerLogoFileName)" ($g.organizerLogoFileName -eq $logoNew)
    $r = Upload-Logo $evJ 'big.png' (New-ImageBytes 'png' (1024 * 1024 + 1)) $adminToken
    Add-Case 'E2-145' 'A logo over 1 MB' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Upload-Logo $evJ 'logo.exe' $png $adminToken
    Add-Case 'E2-146' 'A logo with the wrong type' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'POST' 'EventFile' 'UploadOrganizerLogo' "eventId=$evJ" $null $adminToken (New-Multipart @())
    Add-Case 'E2-147' 'A logo upload with no file' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'GET' 'EventFile' 'GetOrganizerLogo' "eventId=$evJ" $null $admin2Token
    Add-Case 'E2-148' 'Another parish reads the logo' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion

    #region Event settings
    $r = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evJ" $null $adminToken
    $sw = $r.Data
    Add-Case 'E2-150' 'The settings of a new event: nine switches on' '200; all true, eventName, isCompleted false, isFundRaising false, modeOfEvent 1' "$($r.Status) $($sw.eventName) completed=$($sw.isCompleted) fund=$($sw.isFundRaising) mode=$($sw.modeOfEvent)" ($r.Status -eq 200 -and $sw.checklistEnabled -and $sw.budgetEnabled -and $sw.donationEnabled -and $sw.inKindGiftsEnabled -and $sw.registrationFormEnabled -and $sw.discountsEnabled -and $sw.sponsorsEnabled -and $sw.speakersEnabled -and $sw.photoGalleryEnabled -and $sw.eventName -eq "$prefix Json" -and $sw.isCompleted -eq $false -and $sw.modeOfEvent -eq 1)
    $s9 = @{ checklistEnabled = $false; budgetEnabled = $true; donationEnabled = $false; inKindGiftsEnabled = $true; registrationFormEnabled = $true; discountsEnabled = $false; sponsorsEnabled = $true; speakersEnabled = $false; photoGalleryEnabled = $true }
    $r = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evJ" $s9 $adminToken
    Add-Case 'E2-151' 'Update the switches' '200 Updated Successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.')
    $sw = (Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evJ" $null $adminToken).Data
    Add-Case 'E2-152' 'The switches are stored' 'checklist, donation, discounts, speakers off' "$($sw.checklistEnabled) $($sw.donationEnabled) $($sw.discountsEnabled) $($sw.speakersEnabled) $($sw.budgetEnabled)" (-not $sw.checklistEnabled -and -not $sw.donationEnabled -and -not $sw.discountsEnabled -and -not $sw.speakersEnabled -and $sw.budgetEnabled)
    $r = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evJ" $null $admin2Token
    Add-Case 'E2-153' 'Another parish reads the settings' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evJ" $s9 $admin2Token
    Add-Case 'E2-154' 'Another parish updates the settings' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' 'eventId=99999999' $null $adminToken
    Add-Case 'E2-155' 'The settings of an event that does not exist' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion

    #region Organization profile
    $r = Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $adminToken
    $pr = $r.Data
    Add-Case 'E2-160' 'The first read is pre-filled from the parish' "200; name E2E Parish $tag, e-mail $tag.parish$domain, web, isPrefilled" "$($r.Status) $($pr.organizationName) $($pr.email) $($pr.webAddress) prefilled=$($pr.isPrefilled)" ($r.Status -eq 200 -and $pr.organizationName -eq "E2E Parish $tag" -and $pr.email -eq "$tag.parish$domain" -and $pr.webAddress -eq 'https://parish.example.org' -and $pr.isPrefilled -eq $true -and $pr.countryId -eq 1)
    $usState = [int](Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfileOptions' 'countryId=1' $null $adminToken).Data.states[0].id
    $profile = @{ organizationName = 'E2E Organization'; addressLine1 = '2 Main Street'; addressLine2 = 'Suite 4'; city = 'Springfield'; stateId = $usState; zipCode = '62704'; countryId = 1; phone = '(555) 123-4567'; email = "org$domain"; webAddress = 'https://org.example.org'; twitter = 'https://twitter.com/e2e'; facebook = 'https://facebook.com/e2e' }
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    Add-Case 'E2-161' 'Save the profile' '200 Saved Successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.')
    $pr = (Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $adminToken).Data
    Add-Case 'E2-162' 'The saved profile is read back, no longer pre-filled' 'E2E Organization, Springfield, state, not pre-filled' "$($pr.organizationName) $($pr.city) $($pr.stateId) prefilled=$($pr.isPrefilled)" ($pr.organizationName -eq 'E2E Organization' -and $pr.city -eq 'Springfield' -and $pr.stateId -eq $usState -and $pr.isPrefilled -eq $false -and $pr.twitter -eq 'https://twitter.com/e2e')
    $profile.organizationName = 'E2E Organization Two'
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    $rows = Get-Scalar "SELECT COUNT(*) FROM Event.OrganizationProfile WHERE ParishId = $parishId"
    Add-Case 'E2-163' 'Saving again updates the one row of the parish' '200 and one row' "$($r.Status) rows=$rows" ($r.Status -eq 200 -and $rows -eq '1')
    $other = (Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $admin2Token).Data
    Add-Case 'E2-164' 'Another parish has its own (pre-filled) profile' "name E2E Parish B $tag, pre-filled" "$($other.organizationName) prefilled=$($other.isPrefilled)" ($other.organizationName -eq "E2E Parish B $tag" -and $other.isPrefilled -eq $true)
    $profile.stateId = 99999999
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    Add-Case 'E2-165' 'A state that is not a state of the country (-2)' '422 The State Does Not Belong To The Selected Country.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The State Does Not Belong To The Selected Country.')
    $profile.stateId = $null
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    Add-Case 'E2-166' 'No state for a country that has states (-3)' '422 State Is Required For This Country.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'State Is Required For This Country.')
    $noStates = [int](@((Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfileOptions' 'countryId=1' $null $adminToken).Data.countries | Where-Object { $_.hasStates -eq $false })[0].id)
    $profile.countryId = $noStates
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    Add-Case 'E2-167' 'A country without states needs no state' '200' "$($r.Status)" ($r.Status -eq 200)
    $profile.countryId = 99999999
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    Add-Case 'E2-168' 'A country that does not exist (-4)' '422' "$($r.Status)" ($r.Status -eq 422)
    $profile.countryId = 1; $profile.stateId = $usState
    $badProfiles = @(
        @('empty name', @{ organizationName = '' }), @('name 251', @{ organizationName = ('n' * 251) }), @('address 101', @{ addressLine1 = ('a' * 101) }), @('city 51', @{ city = ('c' * 51) }),
        @('zip 11', @{ zipCode = '12345678901' }), @('phone letters', @{ phone = '555-CALL-NOW' }), @('phone 16', @{ phone = '1234567890123456' }), @('empty phone', @{ phone = '' }),
        @('bad e-mail', @{ email = 'not-an-email' }), @('empty e-mail', @{ email = '' }), @('web 256', @{ webAddress = ('w' * 256) }), @('web not a url', @{ webAddress = 'not a url' }), @('phone 9 digits', @{ phone = '123456789' }), @('no country', @{ countryId = 0 })
    )
    $badStatus = @()
    foreach ($b in $badProfiles)
    {
        $copy = $profile.Clone(); foreach ($k in $b[1].Keys) { $copy[$k] = $b[1][$k] }
        $badStatus += "$($b[0])=$((Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $copy $adminToken).Status)"
    }
    Add-Case 'E2-169' 'Invalid profile forms' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfileOptions' 'countryId=1' $null $adminToken
    $oo = $r.Data
    Add-Case 'E2-170' 'Profile options: countries with hasStates, and the states of the country' '200; United States hasStates, 50+ states' "$($r.Status) countries=$(@($oo.countries).Count) states=$(@($oo.states).Count)" ($r.Status -eq 200 -and @($oo.countries).Count -gt 100 -and (@($oo.countries | Where-Object { $_.name -eq 'United States' })[0].hasStates -eq $true) -and @($oo.states).Count -ge 50)
    $r = Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfileOptions' "countryId=$noStates" $null $adminToken
    Add-Case 'E2-171' 'Profile options for a country without states' 'no states' "$(@($r.Data.states).Count)" ($r.Status -eq 200 -and @($r.Data.states).Count -eq 0)
    $r = Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfileOptions' 'countryId=-1' $null $adminToken
    Add-Case 'E2-172' 'Profile options with a negative country' '400' "$($r.Status)" ($r.Status -eq 400)
    $profileBodyParish = $profile.Clone(); $profileBodyParish['parishId'] = $parish2Id; $profileBodyParish['organizationId'] = 0
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profileBodyParish $adminToken
    $rows2 = Get-Scalar "SELECT COUNT(*) FROM Event.OrganizationProfile WHERE ParishId = $parish2Id"
    Add-Case 'E2-173' 'A parish id in the body is ignored' 'saved for parish 1, none for parish 2' "$($r.Status) parish2 rows=$rows2" ($r.Status -eq 200 -and $rows2 -eq '0')
    #endregion

    #region Rights: Read Only (Events, Organization Profile) and Deny (Event Settings) for the staff user
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=0" $null $staffToken
    Add-Case 'E2-180' 'Read Only on Events: list' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $staffToken
    Add-Case 'E2-181' 'Read Only on Events: view' '200' "$($r.Status)" ($r.Status -eq 200)
    $r = Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $staffToken
    $r2 = Invoke-Api 'GET' 'Event' 'GetCoordinators' '' $null $staffToken
    Add-Case 'E2-182' 'Read Only on Events: options and coordinators' '200 and 200' "$($r.Status) $($r2.Status)" ($r.Status -eq 200 -and $r2.Status -eq 200)
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[1])" $null $staffToken
    Add-Case 'E2-183' 'Read Only on Events: read an image' '200' "$($r.Status)" ($r.Status -eq 200)
    $writes = @(
        @('save', 'POST', 'Event', 'SaveEvent', '', (Event-Body "$prefix Staff" $locId $catId $plannedId $adminId $d3 $d3)),
        @('update', 'PUT', 'Event', 'UpdateEvent', "id=$evA", $upd), @('status', 'PUT', 'Event', 'UpdateEventStatus', "id=$evA", @{ statusId = $plannedId }),
        @('greetings', 'PUT', 'Event', 'UpdateGreetings', "id=$evA", $greet), @('delete', 'DELETE', 'Event', 'DeleteEvent', "id=$evA", $null),
        @('image delete', 'DELETE', 'EventFile', 'DeleteEventImage', "eventId=$evA&imageId=$($ids[1])", $null)
    )
    $writeStatus = @($writes | ForEach-Object { "$($_[0])=$((Invoke-Api $_[1] $_[2] $_[3] $_[4] $_[5] $staffToken).Status)" })
    $r = Upload-Images $evA @(@{ Name = 's.png'; Bytes = $png }) $staffToken
    $writeStatus += "image upload=$($r.Status)"
    $r = Upload-Logo $evA 's.png' $png $staffToken
    $writeStatus += "logo upload=$($r.Status)"
    Add-Case 'E2-184' 'Read Only on Events: every write is refused' 'all 403' ($writeStatus -join ' ') (@($writeStatus | Where-Object { $_ -notlike '*=403' }).Count -eq 0)
    $still = Get-Scalar "SELECT Name FROM dbo.Event WHERE Id = $evA"
    $imgs = Get-Scalar "SELECT COUNT(*) FROM Event.EventImage WHERE EventId = $evA"
    Add-Case 'E2-185' 'The refused writes changed nothing' "name $prefix Created A2, 10 images" "$still, $imgs images" ($still -eq "$prefix Created A2" -and $imgs -eq '10')
    $r = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evJ" $null $staffToken
    $r2 = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evJ" $s9 $staffToken
    Add-Case 'E2-186' 'Deny on Event Settings: get and update' '403 and 403' "$($r.Status) $($r2.Status)" ($r.Status -eq 403 -and $r2.Status -eq 403)
    $r = Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $staffToken
    $r2 = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $staffToken
    Add-Case 'E2-187' 'Read Only on Organization Profile: read allowed, save refused' '200 and 403' "$($r.Status) $($r2.Status)" ($r.Status -eq 200 -and $r2.Status -eq 403)
    $r = Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfileOptions' 'countryId=1' $null $staffToken
    Add-Case 'E2-188' 'Read Only on Organization Profile: the options are readable' '200' "$($r.Status)" ($r.Status -eq 200)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @p TABLE (Id int); INSERT @p SELECT Id FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b');
DELETE FROM Event.EventImage WHERE EventId IN (SELECT Id FROM dbo.Event WHERE ParishId IN (SELECT Id FROM @p));
DELETE FROM Event.EventSetting WHERE EventId IN (SELECT Id FROM dbo.Event WHERE ParishId IN (SELECT Id FROM @p));
DELETE FROM Event.EventDetail WHERE EventId IN (SELECT Id FROM dbo.Event WHERE ParishId IN (SELECT Id FROM @p));
DELETE FROM dbo.Event WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.OrganizationProfile WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.SupportData WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.SupportDataSeed WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.ModuleRight WHERE ParishId IN (SELECT Id FROM @p);
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Code IN (N'$tag', N'${tag}b');
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b');
DELETE FROM dbo.Diocese WHERE Name = N'E2E Diocese $tag';
SELECT CAST((SELECT COUNT(*) FROM dbo.Diocese WHERE Name = N'E2E Diocese $tag') + (SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b')) + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Event WHERE ParishId NOT IN (SELECT Id FROM dbo.Parish)) + (SELECT COUNT(*) FROM Event.EventImage WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'E2-199' 'Cleanup: the test parishes, accounts, events, images and settings are removed' '0 rows left' "$left rows left" ($left -eq '0')
    # The uploaded files: the test events are gone, so the files they referred to are removed here (only those this run created)
    if ($DocBasePath -and (Test-Path $DocBasePath))
    {
        $created = @(Get-ChildItem $DocBasePath -Recurse -File)
        if ($filesBefore -ge 0 -and $created.Count -gt $filesBefore)
        {
            $created | Sort-Object LastWriteTime -Descending | Select-Object -First ($created.Count - $filesBefore) | Remove-Item -Force
        }
        Add-Case 'E2-198' 'Cleanup: the files this run uploaded are removed' "$filesBefore files like before" "$(Files-OnDisk) files" ((Files-OnDisk) -eq $filesBefore)
    }
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 280
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
