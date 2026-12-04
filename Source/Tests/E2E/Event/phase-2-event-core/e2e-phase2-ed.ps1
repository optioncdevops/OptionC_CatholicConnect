# End-to-end checks of Event phase 2 (event core: events, tabs, status lifecycle and Completed locks, greetings, cover images and logo, event settings,
# organisation profile) against a running Event API on the LEGACY database optionccom_ed (scripts 104 to 107 applied). Port of e2e-phase2.ps1 (the old
# parish-keyed scratch schema): the tenant is dbo.Organizations (OrgId, carried in the ParishId slot), the users are the legacy dbo.UserDetails.
# Usage (the Event API must be running; Visual Studio https profile https://localhost:5085, gateway http://localhost:5080/event):
#   powershell -File e2e-phase2-ed.ps1 [-BaseUrl https://localhost:5085] [-DocBasePath <the Doc_BasePath folder of the running API>]
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password goes only through the
# SQLCMDPASSWORD environment variable and nothing secret is printed. No DDL and no script is run: the script only SELECTs, and INSERTs and DELETEs its own
# fictional rows (organisations 'E2E Org <tag> ...', accounts <tag>.xxx@e2e.catholicconnect.local with random passwords, events named E2E<tag> ...).
# The UserDetails triggers (AFTER UPDATE of Email, names, Password, OrgId, IsDeleted) are never fired: accounts are only inserted and deleted.
# Everything is removed in the finally block, by this run's own tag. Uploaded files: tiny fictional PNG/JPEG bytes under the API's Doc_BasePath; images are
# deleted through the API (DeleteEventImage); the organiser logos have no delete action, so the files this run created are removed by exact name at the end.
param([string]$BaseUrl = 'https://localhost:5085', [string]$DocBasePath = '')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
Add-Type -TypeDefinition 'using System.Net; using System.Net.Security; using System.Security.Cryptography.X509Certificates; public static class E2eTrust { public static bool Ok(object s, X509Certificate c, X509Chain ch, SslPolicyErrors e) { return true; } public static void Enable() { ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(Ok); } }' -ErrorAction SilentlyContinue
[E2eTrust]::Enable()
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$parts = @{}
foreach ($pair in (Get-EventConnectionString $repo).Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$Server = $parts['server']; $Database = $parts['database']; $SqlUser = $parts['user id']; $env:SQLCMDPASSWORD = $parts['password']
if (-not $DocBasePath) { $DocBasePath = $settings.ApplicationFilePath.Doc_BasePath }
$DocBasePath = $DocBasePath.TrimEnd('\')
$runStart = Get-Date

#region Helpers
function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $Server -U $SqlUser -d $Database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}

function Get-Scalar([string]$query) { return (Invoke-Sql $query | Where-Object { $_ -ne '' } | Select-Object -Last 1).Trim() }

$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
function Add-Na([string]$id, [string]$case, [string]$reason)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = 'N/A'; Case = $case; Expected = ''; Actual = $reason })
}

$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(60)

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
    $p = @($files | ForEach-Object { @{ Part = 'files'; Name = $_.Name; Bytes = $_.Bytes } })
    return Invoke-Api 'POST' 'EventFile' 'UploadEventImages' "eventId=$eventId" $null $token (New-Multipart $p)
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
function B64($bytes) { return [Convert]::ToBase64String([byte[]]$bytes) }
function Image-Path([string]$name) { return Join-Path $DocBasePath "Events\Images\$name" }
function Logo-Path([string]$name) { return Join-Path $DocBasePath "Events\Logos\$name" }
# Files created by this run in the images folder that no EventImage row names (a refused upload must leave none)
function Get-Strays
{
    $dir = Join-Path $DocBasePath 'Events\Images'
    if (-not (Test-Path $dir)) { return 0 }
    $known = @(Invoke-Sql 'SELECT FileName FROM Event.EventImage' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    return @(Get-ChildItem $dir -File | Where-Object { $_.CreationTime -ge $runStart -and $known -notcontains $_.Name }).Count
}
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2E$tag"
$domain = '@e2e.catholicconnect.local'
$passMgr = New-Password; $passOther = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; off = "$tag.off$domain"; admin2 = "$tag.adminb$domain"; mgrD = "$tag.mgrd$domain"; mgrE = "$tag.mgre$domain"; org = "$tag.orga$domain" }
$utcNow = (Get-Date).ToUniversalTime()
$d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd'); $d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd')
$yesterday = $utcNow.AddDays(-1).ToString('yyyy-MM-dd')
$docFolderExisted = Test-Path $DocBasePath
$trackedFiles = New-Object System.Collections.Generic.List[string]
$orgA = 0; $orgB = 0

try
{
    #region Setup: organisation A (organiser, plain staff, deleted account), B (organiser), D (organiser, licence ended later), E (licence already ended)
    $setup = @"
DECLARE @pm varbinary(512), @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passMgr', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passOther', @PasswordEncrypted = @po OUTPUT;
DECLARE @StateCode varchar(4) = (SELECT TOP (1) CAST(Code AS varchar(4)) FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 ORDER BY Id);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate, OrgAddress, OrgCity, OrgState, OrgCountry, OrgPostalCode, OrgMainPhone, SchoolEMail)
VALUES ('E2E Org $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)), '1 Test Street', 'Testville', @StateCode, 'United States', '00000', '0000000000', '$($mail.org)');
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org $tag D', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org $tag E', 1, 0, DATEADD(day, -60, CAST(GETDATE() AS date)), DATEADD(day, -10, CAST(GETDATE() AS date)));
DECLARE @E int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Admin',    '$($mail.admin)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'Staff',    '$($mail.staff)',  @po, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'Inactive', '$($mail.off)',    @po, GETDATE(), 0, 0, 0, 1),
 (@B, 0, 'E2E', 'AdminB',   '$($mail.admin2)', @pm, GETDATE(), 0, 1, 2, 0),
 (@D, 0, 'E2E', 'MgrD',     '$($mail.mgrD)',   @pm, GETDATE(), 0, 1, 2, 0),
 (@E, 0, 'E2E', 'MgrE',     '$($mail.mgrE)',   @po, GETDATE(), 0, 1, 2, 0);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12)) + '|' + CAST(@D AS varchar(12)) + '|' + CAST(@E AS varchar(12)) + '|' + ISNULL((SELECT CAST(Id AS varchar(12)) FROM dbo.State WHERE CountryId = 1 AND IsActive = 1 AND CAST(Code AS varchar(4)) = @StateCode), '0');
"@
    $ids = (Invoke-Sql $setup | Where-Object { $_ -ne '' } | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $orgD = [int]$ids[2]; $orgE = [int]$ids[3]; $fixtureStateId = [int]$ids[4]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passMgr } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passMgr } '').Data.token
    $mgrDToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.mgrD; password = $passMgr } '').Data.token
    Add-Case 'E2-00' 'Setup: three organiser sign-ins (organisations A, B, D) give tokens' 'three tokens' "A=$([bool]$adminToken) B=$([bool]$admin2Token) D=$([bool]$mgrDToken)" ($adminToken -and $admin2Token -and $mgrDToken)
    $adminId = [int](Get-Scalar "SELECT UserId FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'")
    $staffId = [int](Get-Scalar "SELECT UserId FROM dbo.UserDetails WHERE Email = N'$($mail.staff)'")
    $inactiveId = [int](Get-Scalar "SELECT UserId FROM dbo.UserDetails WHERE Email = N'$($mail.off)'")
    $admin2Id = [int](Get-Scalar "SELECT UserId FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'")
    #endregion

    #region Anonymous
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

    #region Options and coordinators
    $r = Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $adminToken
    $o = $r.Data
    $completedOpt = @($o.statuses | Where-Object { $_.isCompleted -eq $true })
    Add-Case 'E2-02' 'Form options: lists seeded for the organisation, the Completed status flagged, time zones' '200; 3 locations, 4 categories, 5 event types, 4 statuses with one Completed, UTC in the zones' "$($r.Status) loc=$(@($o.locations).Count) cat=$(@($o.categories).Count) type=$(@($o.eventTypes).Count) st=$(@($o.statuses).Count) completed=$($completedOpt.Count) zones=$(@($o.timeZones).Count)" ($r.Status -eq 200 -and @($o.locations).Count -eq 3 -and @($o.categories).Count -eq 4 -and @($o.eventTypes).Count -eq 5 -and @($o.statuses).Count -eq 4 -and $completedOpt.Count -eq 1 -and $completedOpt[0].name -eq 'Completed' -and $o.timeZones -contains 'UTC' -and $o.timeZones -contains 'Eastern Standard Time')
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
    $locB = [int]$o2.locations[0].id; $catB = [int]$o2.categories[0].id; $statusB = [int](@($o2.statuses | Where-Object { $_.name -eq 'Planned' })[0].id)
    Add-Case 'E2-04' 'Another organisation gets its own option rows' 'different ids' "$locB vs $locId" ($locB -ne $locId)
    $r = Invoke-Api 'DELETE' 'SupportData' 'DeleteSupportData' "nodeId=4&id=$completedId" $null $adminToken
    Add-Case 'E2-05' 'The Completed status cannot be deleted (phase 1 delete, -3)' '409 This status is required by the system and cannot be deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This status is required by the system and cannot be deleted.')
    $r = Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$completedId" @{ nodeId = 4; name = 'Closed' } $adminToken
    $keyedAfter = Get-Scalar "SELECT CAST(SystemKey AS varchar(5)) FROM Event.SupportData WHERE Id = $completedId"
    Add-Case 'E2-06' 'The Completed status can be renamed and keeps its key' '200 and SystemKey 1' "$($r.Status) key=$keyedAfter" ($r.Status -eq 200 -and $keyedAfter -eq '1')
    Invoke-Api 'PUT' 'SupportData' 'UpdateSupportData' "id=$completedId" @{ nodeId = 4; name = 'Completed' } $adminToken | Out-Null
    $r = Invoke-Api 'GET' 'Event' 'GetCoordinators' '' $null $adminToken
    $coordNames = @($r.Data.items | ForEach-Object { $_.email })
    Add-Case 'E2-07' 'Coordinators: live users of the organisation only (not the deleted one, not organisation B)' '200; admin and staff, total 2' "$($r.Status) $($coordNames -join ', ') total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $coordNames -contains $mail.admin -and $coordNames -contains $mail.staff -and $coordNames -notcontains $mail.off -and $coordNames -notcontains $mail.admin2 -and $r.Data.totalCount -eq 2)
    $r = Invoke-Api 'GET' 'Event' 'GetCoordinators' 'search=Sta&pageSize=1' $null $adminToken
    Add-Case 'E2-08' 'Coordinators: prefix search and paging' 'one row, E2E Staff' "$($r.Status) $(@($r.Data.items).Count) $($r.Data.items[0].name)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 1 -and $r.Data.items[0].name -like 'E2E Staff*')
    $r = Invoke-Api 'GET' 'Event' 'GetCoordinators' 'pageSize=0' $null $adminToken
    Add-Case 'E2-09' 'Coordinators: page size 0' '400' "$($r.Status)" ($r.Status -eq 400)
    #endregion

    #region Create
    $body = Event-Body "$prefix Created A" $locId $catId $plannedId $adminId $d3 $d3
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $body $adminToken
    $evA = [int]$r.Data
    Add-Case 'E2-10' 'Create an event' '201 Saved successfully., new id' "$($r.Status) $($r.Message) id=$evA" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $evA -gt 0)
    $row = Get-Scalar "SELECT CAST(CreatedBy AS varchar(12)) + '|' + CAST(OrgId AS varchar(12)) + '|' + CurrencyCode + '|' + CAST((SELECT COUNT(*) FROM Event.EventDetail WHERE EventId = $evA) AS varchar(3)) + '|' + CAST((SELECT COUNT(*) FROM Event.EventSetting WHERE EventId = $evA) AS varchar(3)) FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-11' 'CreatedBy and OrgId are the signed-in user''s; currency USD; detail and setting rows created' "$adminId|$orgA|USD|1|1" $row ($row -eq "$adminId|$orgA|USD|1|1")
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $body $adminToken
    Add-Case 'E2-12' 'Duplicate name (-1)' '409 An event with this name already exists.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'An event with this name already exists.')
    $dup = Event-Body "$($prefix.ToLower()) created a" $locId $catId $plannedId $adminId $d3 $d3
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' $dup $adminToken
    Add-Case 'E2-13' 'Duplicate name in another case' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Lookup Wrong" $locB $catId $plannedId $adminId $d3 $d3) $adminToken
    Add-Case 'E2-14' 'A location of another organisation (-2)' '422 The selected location, category, event type or status is not valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The selected location, category, event type or status is not valid.')
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Node Wrong" $catId $catId $plannedId $adminId $d3 $d3) $adminToken
    Add-Case 'E2-15' 'A category row used as the location (wrong node, -2)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Status Wrong" $locId $catId $statusB $adminId $d3 $d3) $adminToken
    Add-Case 'E2-16' 'A status of another organisation (-2)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Coord Other" $locId $catId $plannedId $admin2Id $d3 $d3) $adminToken
    Add-Case 'E2-17' 'A coordinator of another organisation (-3)' '422 The selected coordinator is not valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The selected coordinator is not valid.')
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Coord Off" $locId $catId $plannedId $inactiveId $d3 $d3) $adminToken
    Add-Case 'E2-18' 'A deleted legacy account (IsDeleted 1) as coordinator (-3)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Past Start" $locId $catId $plannedId $adminId $yesterday $yesterday) $adminToken
    Add-Case 'E2-19' 'A start in the past (-5)' '422 The start must not be in the past and the end must not be before the start.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The start must not be in the past and the end must not be before the start.')
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Bad Zone" $locId $catId $plannedId $adminId $d3 $d3 'Mars Standard Time') $adminToken
    Add-Case 'E2-20' 'An unknown time zone (-5)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Completed New" $locId $catId $completedId $adminId $d3 $d3) $adminToken
    Add-Case 'E2-21' 'Created as Completed before it started (-7)' '422 An event cannot be completed before it has started.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'An event cannot be completed before it has started.')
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
    # Adapted for the shared legacy database: a harmless SQL-looking name (the scratch run used a DROP TABLE text); the name must be stored literally
    $otherRowsBefore = Get-Scalar "SELECT COUNT(*) FROM dbo.Event WHERE OrgId NOT IN ($orgA, $orgB, $orgD, $orgE)"
    $injectName = "x'; SELECT 1; --"
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body $injectName $locId $catId $plannedId $adminId $d3 $d3) $adminToken
    $stored = Get-Scalar "SELECT Name FROM dbo.Event WHERE OrgId = $orgA AND Id = $([int]$r.Data)"
    $otherRowsAfter = Get-Scalar "SELECT COUNT(*) FROM dbo.Event WHERE OrgId NOT IN ($orgA, $orgB, $orgD, $orgE)"
    Add-Case 'E2-30' 'SQL text in the name is stored literally and harms nothing' "the name is stored as sent; rows of other organisations unchanged ($otherRowsBefore)" "$($r.Status) stored='$stored' other rows=$otherRowsAfter" ($stored -eq $injectName -and $otherRowsAfter -eq $otherRowsBefore)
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
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, StatusId, CoordinatorUserId, IsFundRaising, IsGlobalShare, CreatedBy)
SELECT $orgA, Name, N'fixture', 0, S, E, N'UTC', Loc, Cat, St, $adminId, 0, 0, $adminId FROM @t;
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, CreatedBy) SELECT e.Id, 10, $adminId FROM dbo.Event AS e INNER JOIN @t AS t ON t.Name = e.Name WHERE e.OrgId = $orgA;
INSERT INTO Event.EventSetting (EventId) SELECT e.Id FROM dbo.Event AS e INNER JOIN @t AS t ON t.Name = e.Name WHERE e.OrgId = $orgA;
SELECT 'ok';
"@
    Invoke-Sql $fixtures | Out-Null
    $pastC = [int](Get-Scalar "SELECT Id FROM dbo.Event WHERE OrgId = $orgA AND Name = N'$prefix Past C'")
    $ongoingA = [int](Get-Scalar "SELECT Id FROM dbo.Event WHERE OrgId = $orgA AND Name = N'$prefix Ongoing A'")
    #endregion

    #region Tabs, search, sort, paging
    $qs = "search=$([uri]::EscapeDataString($prefix))"
    $q = "$qs&pageSize=50"
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$q&tab=0" $null $adminToken
    Add-Case 'E2-40' 'Tab All: every live event of the organisation with the prefix' '200; fixtures 9 + created 3 (Created A, Fund, Json) = 12' "$($r.Status) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 12)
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
    Add-Case 'E2-45' 'Prefix search' 'Upcoming A to D' "$((Names $r) -join ', ')" ($r.Data.totalCount -eq 4)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' 'search=Upcoming&tab=0' $null $adminToken
    Add-Case 'E2-46' 'A word inside a name does not match (prefix only)' 'no row' "total=$($r.Data.totalCount)" ($r.Data.totalCount -eq 0)
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=0&sortBy=name&sortDescending=false&pageSize=3" $null $adminToken
    $nameAsc = Names $r
    $r = Invoke-Api 'GET' 'Event' 'GetEvents' "$qs&tab=0&sortBy=name&sortDescending=true&pageSize=3" $null $adminToken
    $nameDesc = Names $r
    Add-Case 'E2-47' 'Sort by name, both directions' 'Created A first / Upcoming D, Upcoming C, Upcoming B' "$($nameAsc -join ', ') / $($nameDesc -join ', ')" ($nameAsc[0] -eq "$prefix Created A" -and $nameDesc[0] -eq "$prefix Upcoming D" -and $nameDesc[2] -eq "$prefix Upcoming B")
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
    Add-Case 'E2-54' 'Another organisation sees none of these events' 'total 0' "$($r.Data.totalCount)" ($r.Data.totalCount -eq 0)
    #endregion

    #region Get, update, isolation
    $r = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $admin2Token
    Add-Case 'E2-60' 'Another organisation asks for the event by id' '404 No record found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No record found.')
    $r = Invoke-Api 'GET' 'Event' 'GetEventById' 'id=99999999' $null $adminToken
    Add-Case 'E2-61' 'An event that does not exist' '404' "$($r.Status)" ($r.Status -eq 404)
    $upd = Event-Body "$prefix Created A2" $loc2Id $cat2Id $plannedId $staffId $d4 $d4 'Eastern Standard Time' '08:30' '09:45'
    $upd.description = 'Changed'; $upd.eventTypeId = $typeId
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" $upd $adminToken
    Add-Case 'E2-62' 'Update an event' '200 Updated successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.')
    $g = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $adminToken).Data
    $updatedBy = Get-Scalar "SELECT CAST(UpdatedBy AS varchar(12)) FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-63' 'The change is stored and UpdatedBy is the user' "Created A2, Parish Hall, Eastern 08:30, UpdatedBy $adminId" "$($g.name), $($g.locationName), $($g.timeZoneId) $($g.startTime), UpdatedBy $updatedBy" ($g.name -eq "$prefix Created A2" -and $g.locationName -eq 'Parish Hall' -and $g.timeZoneId -eq 'Eastern Standard Time' -and $g.startTime -eq '08:30' -and $g.description -eq 'Changed' -and $updatedBy -eq "$adminId")
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" $upd $adminToken
    Add-Case 'E2-64' 'Update with its own name again' '200' "$($r.Status)" ($r.Status -eq 200)
    $clash = Event-Body "$prefix Upcoming A" $locId $catId $plannedId $adminId $d3 $d3
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" $clash $adminToken
    Add-Case 'E2-65' 'Update to the name of another event (-1)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" (Event-Body "$prefix Hijack" $locB $catB $statusB $admin2Id $d3 $d3) $admin2Token
    $nameNow = Get-Scalar "SELECT Name FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-66' 'Another organisation updates the event' '404 and the name is unchanged' "$($r.Status) $nameNow" ($r.Status -eq 404 -and $nameNow -eq "$prefix Created A2")
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" (Event-Body "$prefix Created A2" $locId $catId $plannedId $adminId $yesterday $yesterday) $adminToken
    Add-Case 'E2-67' 'Update moving the start into the past (-5)' '422' "$($r.Status)" ($r.Status -eq 422)
    $running = Event-Body "$prefix Ongoing A" $locId $catId $plannedId $adminId $utcNow.ToString('yyyy-MM-dd') $utcNow.ToString('yyyy-MM-dd')
    $runInfo = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$ongoingA" $null $adminToken
    $running.description = 'Edited while running'; $running.startDate = $runInfo.Data.startDate; $running.startTime = $runInfo.Data.startTime; $running.endDate = $runInfo.Data.endDate; $running.endTime = $runInfo.Data.endTime
    # $running holds the unchanged dates of an Ongoing event: the rule is Upcoming only, so the answer is 409.
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$ongoingA" $running $adminToken
    Add-Case 'E2-68' 'A running (Ongoing) event cannot be edited (owner decision 2026-11-19: only an Upcoming event)' '409 Only an upcoming event can be edited or deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'Only an upcoming event can be edited or deleted.')
    $greet = @{ greeting1 = 'Welcome all'; greeting2 = '' }
    $r = Invoke-Api 'PUT' 'Event' 'UpdateGreetings' "id=$evA" $greet $adminToken
    $g = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $adminToken).Data
    Add-Case 'E2-69' 'Update the greetings (an empty one is stored as none)' '200; Welcome all, no second' "$($r.Status) '$($g.greeting1)' '$($g.greeting2)'" ($r.Status -eq 200 -and $g.greeting1 -eq 'Welcome all' -and [string]::IsNullOrEmpty($g.greeting2))
    $r = Invoke-Api 'PUT' 'Event' 'UpdateGreetings' "id=$evA" @{ greeting1 = ('g' * 201); greeting2 = $null } $adminToken
    Add-Case 'E2-70' 'A greeting of 201 characters' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateGreetings' "id=$evA" $greet $admin2Token
    Add-Case 'E2-71' 'Another organisation updates the greetings' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion

    #region Status lifecycle and the Completed locks
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $completedId } $adminToken
    Add-Case 'E2-80' 'Complete an event that has not started (-7)' '422 An event cannot be completed before it has started.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'An event cannot be completed before it has started.')
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $statusB } $adminToken
    Add-Case 'E2-81' 'A status of another organisation (-2)' '422' "$($r.Status)" ($r.Status -eq 422)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = 0 } $adminToken
    Add-Case 'E2-82' 'A missing status' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $cancelledId } $adminToken
    Add-Case 'E2-83' 'Any other status change is free' '200 Updated successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200)
    Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $plannedId } $adminToken | Out-Null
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
    Add-Case 'E2-86' 'Update of a Completed event (-6)' '409 This event is completed and cannot be changed.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This event is completed and cannot be changed.')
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
    Add-Case 'E2-97' 'After the reopen a started event is still not editable (only an Upcoming event can be)' '409 Only an upcoming event can be edited or deleted.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'Only an upcoming event can be edited or deleted.')
    #endregion

    #region Soft delete and re-use of the name
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evFund" $null $adminToken
    Add-Case 'E2-100' 'Delete an event' '200 Deleted successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.')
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
    Add-Case 'E2-106' 'Another organisation deletes the event' '404 and the event stays' "$($r.Status) IsDeleted=$still" ($r.Status -eq 404 -and $still -eq '0')
    #endregion

    #region Images and logo (files under the API's Doc_BasePath; the images are deleted through the API at the end)
    $jpg = New-ImageBytes 'jpeg'
    $r = Upload-Images $evA @(@{ Name = '../../evil name.PNG'; Bytes = $png }, @{ Name = 'cover.jpg'; Bytes = $jpg }) $adminToken
    $ids = @($r.Data)
    Add-Case 'E2-110' 'Upload two images (a hostile client name is ignored)' '201 Saved successfully., two ids' "$($r.Status) $($r.Message) ids=$($ids -join ',')" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $ids.Count -eq 2)
    $names = @(Invoke-Sql "SELECT FileName FROM Event.EventImage WHERE EventId = $evA ORDER BY SortOrder" | Where-Object { $_ -ne '' })
    foreach ($n in $names) { $trackedFiles.Add("I|$($n.Trim())") }
    Add-Case 'E2-111' 'Files are named by the server: a GUID and the extension, no client name' '32 hex characters + .png / .jpg' "$($names -join ', ')" ($names.Count -eq 2 -and $names[0].Trim() -match '^[0-9a-f]{32}\.png$' -and $names[1].Trim() -match '^[0-9a-f]{32}\.jpg$')
    Add-Case 'E2-112' 'Both files are on disk under Events/Images of the Doc_BasePath' 'both exist' "first=$(Test-Path (Image-Path $names[0].Trim())) second=$(Test-Path (Image-Path $names[1].Trim()))" ((Test-Path (Image-Path $names[0].Trim())) -and (Test-Path (Image-Path $names[1].Trim())))
    $cover = Get-Scalar "SELECT CoverFileName FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-113' 'The first image is the cover' 'the first file name' "$cover" ($cover -eq $names[0].Trim())
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[0])" $null $adminToken
    Add-Case 'E2-114' 'Serve the image through the authenticated action' '200 image/png, the same bytes' "$($r.Status) $($r.ContentType) $($r.Bytes.Length) bytes" ($r.Status -eq 200 -and $r.ContentType -eq 'image/png' -and $r.Bytes.Length -eq $png.Length -and (B64 $r.Bytes) -eq (B64 $png))
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[1])" $null $adminToken
    Add-Case 'E2-115' 'The JPEG is served as image/jpeg' 'image/jpeg' "$($r.ContentType)" ($r.Status -eq 200 -and $r.ContentType -eq 'image/jpeg')
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[0])" $null $admin2Token
    Add-Case 'E2-116' 'Another organisation asks for the image' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evJ&imageId=$($ids[0])" $null $adminToken
    Add-Case 'E2-117' 'An image id asked through another event of the same organisation' '404' "$($r.Status)" ($r.Status -eq 404)
    $g = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $adminToken).Data
    Add-Case 'E2-118' 'GetEventById lists the images (id, fileName, sortOrder)' 'two images in order' "$(@($g.images).Count) $($g.images[0].sortOrder),$($g.images[1].sortOrder)" (@($g.images).Count -eq 2 -and $g.images[0].id -eq $ids[0] -and $g.images[0].fileName -eq $names[0].Trim() -and $g.images[0].sortOrder -lt $g.images[1].sortOrder)
    $r = Upload-Images $evA @(@{ Name = 'a.gif'; Bytes = $png }) $adminToken
    Add-Case 'E2-119' 'A .gif is refused' '400 Only PNG Or JPEG Images Are Allowed.' "$($r.Status) $($r.Message)" ($r.Status -eq 400)
    $r = Upload-Images $evA @(@{ Name = 'fake.png'; Bytes = [Text.Encoding]::UTF8.GetBytes('<html><script>alert(1)</script></html>') }) $adminToken
    Add-Case 'E2-120' 'A .png whose content is not a PNG (fake signature)' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Upload-Images $evA @(@{ Name = 'mismatch.jpg'; Bytes = $png }) $adminToken
    Add-Case 'E2-121' 'A PNG sent with a .jpg extension' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Upload-Images $evA @(@{ Name = 'big.png'; Bytes = (New-ImageBytes 'png' (2 * 1024 * 1024 + 1)) }) $adminToken
    Add-Case 'E2-122' 'An image over 2 MB' '400 Each image must be at most 2 MB.' "$($r.Status) $($r.Message)" ($r.Status -eq 400)
    $r = Upload-Images $evA @(@{ Name = ('n' * 97 + '.png'); Bytes = $png }) $adminToken
    Add-Case 'E2-123' 'A client file name over 100 characters' '400' "$($r.Status)" ($r.Status -eq 400)
    $eleven = @(1..11 | ForEach-Object { @{ Name = "i$_.png"; Bytes = $png } })
    $r = Upload-Images $evA $eleven $adminToken
    Add-Case 'E2-124' 'Eleven files in one request' '400 At most 10 images can be uploaded at once.' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'POST' 'EventFile' 'UploadEventImages' "eventId=$evA" $null $adminToken (New-Multipart @())
    Add-Case 'E2-125' 'An upload with no file' '400' "$($r.Status)" ($r.Status -eq 400)
    $count = [int](Get-Scalar "SELECT COUNT(*) FROM Event.EventImage WHERE EventId = $evA")
    $strays = Get-Strays
    Add-Case 'E2-126' 'The refused uploads left no row and no file' '2 rows, 0 stray files' "$count rows, $strays stray files" ($count -eq 2 -and $strays -eq 0)
    $r = Upload-Images $evA @(1..8 | ForEach-Object { @{ Name = "f$_.png"; Bytes = $png } }) $adminToken
    $count = [int](Get-Scalar "SELECT COUNT(*) FROM Event.EventImage WHERE EventId = $evA")
    Add-Case 'E2-127' 'Fill the event to 10 images' '201 and 10 rows' "$($r.Status) rows=$count" ($r.Status -eq 201 -and $count -eq 10)
    $r = Upload-Images $evA @(@{ Name = 'eleventh.png'; Bytes = $png }) $adminToken
    $count = [int](Get-Scalar "SELECT COUNT(*) FROM Event.EventImage WHERE EventId = $evA")
    $strays = Get-Strays
    Add-Case 'E2-128' 'The 11th image (-8)' '422 An event can have at most 10 images., still 10 rows, no stray file' "$($r.Status) $($r.Message) rows=$count strays=$strays" ($r.Status -eq 422 -and $r.Message -eq 'An event can have at most 10 images.' -and $count -eq 10 -and $strays -eq 0)
    $r = Upload-Images $evA @(@{ Name = 'x.png'; Bytes = $png }) $admin2Token
    Add-Case 'E2-129' 'Another organisation uploads to the event' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$evA&imageId=$($ids[0])" $null $adminToken
    $cover = Get-Scalar "SELECT CoverFileName FROM dbo.Event WHERE Id = $evA"
    Add-Case 'E2-130' 'Delete the cover image: the row goes, the file goes, the next image is the cover' '200; cover is the jpg; file gone' "$($r.Status) $($r.Message) cover=$cover file=$(Test-Path (Image-Path $names[0].Trim()))" ($r.Status -eq 200 -and $cover -eq $names[1].Trim() -and -not (Test-Path (Image-Path $names[0].Trim())))
    $r = Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$($ids[0])" $null $adminToken
    Add-Case 'E2-131' 'The deleted image is gone' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$evA&imageId=$($ids[0])" $null $adminToken
    Add-Case 'E2-132' 'Delete it again' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$evA&imageId=$($ids[1])" $null $admin2Token
    Add-Case 'E2-133' 'Another organisation deletes an image' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Upload-Images $evA @(@{ Name = 'again.png'; Bytes = $png }) $adminToken
    Add-Case 'E2-134' 'After a delete the event has room again' '201' "$($r.Status)" ($r.Status -eq 201)
    # logo
    $r = Invoke-Api 'GET' 'EventFile' 'GetOrganizerLogo' "eventId=$evJ" $null $adminToken
    Add-Case 'E2-140' 'An event without a logo' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Upload-Logo $evJ 'logo.png' $png $adminToken
    Add-Case 'E2-141' 'Upload the organizer logo' '200 Saved successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully.')
    $r = Invoke-Api 'GET' 'EventFile' 'GetOrganizerLogo' "eventId=$evJ" $null $adminToken
    Add-Case 'E2-142' 'Serve the logo' '200 image/png, the same bytes' "$($r.Status) $($r.ContentType) $($r.Bytes.Length)" ($r.Status -eq 200 -and $r.ContentType -eq 'image/png' -and $r.Bytes.Length -eq $png.Length)
    $logoOld = Get-Scalar "SELECT OrganizerLogoFileName FROM Event.EventDetail WHERE EventId = $evJ"
    $trackedFiles.Add("L|$logoOld")
    $r = Upload-Logo $evJ 'logo2.jpg' $jpg $adminToken
    $logoNew = Get-Scalar "SELECT OrganizerLogoFileName FROM Event.EventDetail WHERE EventId = $evJ"
    $trackedFiles.Add("L|$logoNew")
    Add-Case 'E2-143' 'A new logo replaces the old one and its file is removed' '200; new name, old file gone' "$($r.Status) old=$logoOld new=$logoNew oldExists=$(Test-Path (Logo-Path $logoOld)) newExists=$(Test-Path (Logo-Path $logoNew))" ($r.Status -eq 200 -and $logoNew -ne $logoOld -and $logoNew -match '\.jpg$' -and -not (Test-Path (Logo-Path $logoOld)) -and (Test-Path (Logo-Path $logoNew)))
    $g = (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evJ" $null $adminToken).Data
    Add-Case 'E2-144' 'GetEventById names the logo file' 'organizerLogoFileName set' "$($g.organizerLogoFileName)" ($g.organizerLogoFileName -eq $logoNew)
    $r = Upload-Logo $evJ 'big.png' (New-ImageBytes 'png' (1024 * 1024 + 1)) $adminToken
    Add-Case 'E2-145' 'A logo over 1 MB' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Upload-Logo $evJ 'logo.exe' $png $adminToken
    Add-Case 'E2-146' 'A logo with the wrong type' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'POST' 'EventFile' 'UploadOrganizerLogo' "eventId=$evJ" $null $adminToken (New-Multipart @())
    Add-Case 'E2-147' 'A logo upload with no file' '400' "$($r.Status)" ($r.Status -eq 400)
    $r = Invoke-Api 'GET' 'EventFile' 'GetOrganizerLogo' "eventId=$evJ" $null $admin2Token
    Add-Case 'E2-148' 'Another organisation reads the logo' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion

    #region Event settings
    $r = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evJ" $null $adminToken
    $sw = $r.Data
    Add-Case 'E2-150' 'The settings of a new event: nine switches on' '200; all true, eventName, isCompleted false, isFundRaising false, modeOfEvent 1' "$($r.Status) $($sw.eventName) completed=$($sw.isCompleted) fund=$($sw.isFundRaising) mode=$($sw.modeOfEvent)" ($r.Status -eq 200 -and $sw.checklistEnabled -and $sw.budgetEnabled -and $sw.donationEnabled -and $sw.inKindGiftsEnabled -and $sw.registrationFormEnabled -and $sw.discountsEnabled -and $sw.sponsorsEnabled -and $sw.speakersEnabled -and $sw.photoGalleryEnabled -and $sw.eventName -eq "$prefix Json" -and $sw.isCompleted -eq $false -and $sw.modeOfEvent -eq 1)
    $s9 = @{ checklistEnabled = $false; budgetEnabled = $true; donationEnabled = $false; inKindGiftsEnabled = $true; registrationFormEnabled = $true; discountsEnabled = $false; sponsorsEnabled = $true; speakersEnabled = $false; photoGalleryEnabled = $true }
    $r = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evJ" $s9 $adminToken
    Add-Case 'E2-151' 'Update the switches' '200 Updated successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.')
    $sw = (Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evJ" $null $adminToken).Data
    Add-Case 'E2-152' 'The switches are stored' 'checklist, donation, discounts, speakers off; budget on' "$($sw.checklistEnabled) $($sw.donationEnabled) $($sw.discountsEnabled) $($sw.speakersEnabled) $($sw.budgetEnabled)" (-not $sw.checklistEnabled -and -not $sw.donationEnabled -and -not $sw.discountsEnabled -and -not $sw.speakersEnabled -and $sw.budgetEnabled)
    $r = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evJ" $null $admin2Token
    Add-Case 'E2-153' 'Another organisation reads the settings' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evJ" $s9 $admin2Token
    Add-Case 'E2-154' 'Another organisation updates the settings' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' 'eventId=99999999' $null $adminToken
    Add-Case 'E2-155' 'The settings of an event that does not exist' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion

    #region Organisation profile (pre-filled from dbo.Organizations on the legacy database)
    $r = Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $adminToken
    $pr = $r.Data
    Add-Case 'E2-160' 'The first read is pre-filled from dbo.Organizations (name, address, city, state by code, country by name, phone, e-mail)' "200; name E2E Org $tag A, 1 Test Street, Testville, state $fixtureStateId, country 1, e-mail $($mail.org), isPrefilled" "$($r.Status) $($pr.organizationName) | $($pr.addressLine1) | $($pr.city) | state=$($pr.stateId) country=$($pr.countryId) | $($pr.phone) | $($pr.email) | prefilled=$($pr.isPrefilled)" ($r.Status -eq 200 -and $pr.organizationName -eq "E2E Org $tag A" -and $pr.addressLine1 -eq '1 Test Street' -and $pr.city -eq 'Testville' -and $pr.stateId -eq $fixtureStateId -and $pr.countryId -eq 1 -and $pr.phone -eq '0000000000' -and $pr.email -eq $mail.org -and $pr.isPrefilled -eq $true)
    $usState = [int](Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfileOptions' 'countryId=1' $null $adminToken).Data.states[0].id
    $profile = @{ organizationName = 'E2E Organization'; addressLine1 = '2 Main Street'; addressLine2 = 'Suite 4'; city = 'Springfield'; stateId = $usState; zipCode = '62704'; countryId = 1; phone = '(555) 123-4567'; email = "org$domain"; webAddress = 'https://org.example.org'; twitter = 'https://twitter.com/e2e'; facebook = 'https://facebook.com/e2e' }
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    Add-Case 'E2-161' 'Save the profile' '200 Saved successfully.' "$($r.Status) $($r.Message)" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully.')
    $pr = (Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $adminToken).Data
    Add-Case 'E2-162' 'The saved profile is read back, no longer pre-filled' 'E2E Organization, Springfield, state, not pre-filled' "$($pr.organizationName) $($pr.city) $($pr.stateId) prefilled=$($pr.isPrefilled)" ($pr.organizationName -eq 'E2E Organization' -and $pr.city -eq 'Springfield' -and $pr.stateId -eq $usState -and $pr.isPrefilled -eq $false -and $pr.twitter -eq 'https://twitter.com/e2e')
    $profile.organizationName = 'E2E Organization Two'
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    $rows = Get-Scalar "SELECT COUNT(*) FROM Event.OrganizationProfile WHERE OrgId = $orgA"
    Add-Case 'E2-163' 'Saving again updates the one row of the organisation' '200 and one row' "$($r.Status) rows=$rows" ($r.Status -eq 200 -and $rows -eq '1')
    $other = (Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $admin2Token).Data
    Add-Case 'E2-164' 'Another organisation has its own (pre-filled) profile; no country match gives 0' "name E2E Org $tag B, pre-filled, country 0" "$($other.organizationName) prefilled=$($other.isPrefilled) country=$($other.countryId)" ($other.organizationName -eq "E2E Org $tag B" -and $other.isPrefilled -eq $true -and $other.countryId -eq 0)
    $profile.stateId = 99999999
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    Add-Case 'E2-165' 'A state that is not a state of the country (-2)' '422 The state does not belong to the selected country.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The state does not belong to the selected country.')
    $profile.stateId = $null
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $adminToken
    Add-Case 'E2-166' 'No state for a country that has states (-3)' '422 State is required for this country.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'State is required for this country.')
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
    $profileBody = $profile.Clone(); $profileBody['parishId'] = $orgB; $profileBody['organizationId'] = $orgB
    $r = Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profileBody $adminToken
    $rowsB = Get-Scalar "SELECT COUNT(*) FROM Event.OrganizationProfile WHERE OrgId = $orgB"
    Add-Case 'E2-173' 'An organisation id in the body is ignored' 'saved for organisation A, none for B' "$($r.Status) organisation B rows=$rowsB" ($r.Status -eq 200 -and $rowsB -eq '0')
    #endregion

    #region Rights on optionccom_ed: Read/Write for an active organiser, otherwise Deny (script 104); there is no Event.ModuleRight table and no Read Only
    # Real Deny tests: the Event API re-reads the right from the database on every request (Event.usp_ModuleRight_GetAccess) and does not trust the token.
    # Fixture accounts (INSERT only, organisation A, deleted by the cleanup through their e-mail tag) that the database says have no right, and validly SIGNED
    # tokens forged for them with the claims shape of JwtTokenGenerator (HS256, the Development JWTSetting key read into a variable and never printed).
    $jwtKey = [string]$settings.JWTSetting.SecurityKey; $jwtIssuer = [string]$settings.JWTSetting.Issuer; $jwtAudience = [string]$settings.JWTSetting.Audience
    function New-ForgedToken([int]$userId, [string]$email, [int]$roleId, [int]$orgId, [bool]$breakSignature = $false)
    {
        $enc = { param([byte[]]$b) [Convert]::ToBase64String($b).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
        $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
        $header = & $enc ([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
        $claims = [ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now; iat = $now; exp = $now + 900; iss = $jwtIssuer; aud = $jwtAudience }
        $payload = & $enc ([Text.Encoding]::UTF8.GetBytes(($claims | ConvertTo-Json -Compress)))
        $hmac = New-Object System.Security.Cryptography.HMACSHA256(, [Text.Encoding]::ASCII.GetBytes($jwtKey))
        $signature = & $enc ($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes("$header.$payload")))
        $hmac.Dispose()
        if ($breakSignature) { $signature = $signature.Substring(0, $signature.Length - 2) + $(if ($signature.EndsWith('AA')) { 'BB' } else { 'AA' }) }
        return "$header.$payload.$signature"
    }

    $denySetup = @"
DECLARE @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passOther', @PasswordEncrypted = @po OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 ($orgA, 0, 'E2E', 'Role3',  '$tag.role3$domain', @po, GETDATE(), 0, 1, 3, 0),
 ($orgA, 0, 'E2E', 'NoEms',  '$tag.noems$domain', @po, GETDATE(), 0, 0, 2, 0),
 ($orgA, 0, 'E2E', 'Role1',  '$tag.role1$domain', @po, GETDATE(), 0, 1, 1, 0);
SELECT 'ok';
"@
    Invoke-Sql $denySetup | Out-Null
    $role3Id = [int](Get-Scalar "SELECT UserId FROM dbo.UserDetails WHERE Email = N'$tag.role3$domain'")
    $noEmsId = [int](Get-Scalar "SELECT UserId FROM dbo.UserDetails WHERE Email = N'$tag.noems$domain'")
    $role1Id = [int](Get-Scalar "SELECT UserId FROM dbo.UserDetails WHERE Email = N'$tag.role1$domain'")
    $dbRights = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.fn_UserMembership($role3Id, CAST(GETDATE() AS date))) AS varchar(3)) + '|' + CAST((SELECT COUNT(*) FROM Event.fn_UserMembership($noEmsId, CAST(GETDATE() AS date))) AS varchar(3)) + '|' + CAST((SELECT COUNT(*) FROM Event.fn_UserMembership($role1Id, CAST(GETDATE() AS date))) AS varchar(3))"
    $accessRows = (Invoke-Sql "EXEC Event.usp_ModuleRight_GetAccess @ParishId = $orgA, @UserId = $role3Id, @RoleId = 2, @FeatureId = 3" | Where-Object { $_ -ne '' } | Select-Object -Last 1).Trim()
    $accessNoEms = (Invoke-Sql "EXEC Event.usp_ModuleRight_GetAccess @ParishId = $orgA, @UserId = $noEmsId, @RoleId = 2, @FeatureId = 3" | Where-Object { $_ -ne '' } | Select-Object -Last 1).Trim()
    $accessAdmin = (Invoke-Sql "EXEC Event.usp_ModuleRight_GetAccess @ParishId = $orgA, @UserId = $adminId, @RoleId = 2, @FeatureId = 3" | Where-Object { $_ -ne '' } | Select-Object -Last 1).Trim()
    Add-Case 'E2-179' 'Setup: three fixture accounts of organisation A that the database gives no right (EMSRoleId 3, IsEMSAccess 0, EMSRoleId 1); the organiser has Read/Write' 'no membership for the three; access 0, 0 for the first two on the Events feature, 1 for the organiser' "memberships=$dbRights access role3=$accessRows noEms=$accessNoEms organiser=$accessAdmin" ($dbRights -eq '0|0|0' -and $accessRows -eq '0' -and $accessNoEms -eq '0' -and $accessAdmin -eq '1')

    $variants = @(
        @{ Name = 'EMSRoleId 3 account, token says RoleId 2'; Id = $role3Id; Mail = "$tag.role3$domain"; Claim = 2 },
        @{ Name = 'EMSRoleId 3 account, token says RoleId 3'; Id = $role3Id; Mail = "$tag.role3$domain"; Claim = 3 },
        @{ Name = 'IsEMSAccess 0 account, token says RoleId 2'; Id = $noEmsId; Mail = "$tag.noems$domain"; Claim = 2 },
        @{ Name = 'EMSRoleId 1 account, token says RoleId 2'; Id = $role1Id; Mail = "$tag.role1$domain"; Claim = 2 },
        @{ Name = 'EMSRoleId 1 account, token says RoleId 1'; Id = $role1Id; Mail = "$tag.role1$domain"; Claim = 1 }
    )
    # Control: a forged token for the organiser works (the forging is valid), a token with a damaged signature is refused with 401
    $ctrlToken = New-ForgedToken $adminId $mail.admin 2 $orgA
    $c1 = Invoke-Api 'GET' 'Event' 'GetEvents' 'pageSize=5' $null $ctrlToken
    $c2 = Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $ctrlToken
    $c3 = Invoke-Api 'GET' 'Event' 'GetEvents' 'pageSize=5' $null (New-ForgedToken $adminId $mail.admin 2 $orgA $true)
    Add-Case 'E2-189' 'Control: a token forged with the Development key for the organiser is accepted (list 200, profile 200); one with a damaged signature is refused (401)' 'forged valid 200 and 200; damaged signature 401' "valid=$($c1.Status)/$($c2.Status) damaged=$($c3.Status)" ($c1.Status -eq 200 -and $c2.Status -eq 200 -and $c3.Status -eq 401)

    $imgDenyId = [int](Get-Scalar "SELECT TOP (1) Id FROM Event.EventImage WHERE EventId = $evA ORDER BY Id")
    $snapSql = "SELECT CAST(ISNULL((SELECT CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM dbo.Event WHERE OrgId = $orgA), 0) AS varchar(20)) + '|' + CAST(ISNULL((SELECT CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM Event.EventDetail WHERE EventId IN (SELECT Id FROM dbo.Event WHERE OrgId = $orgA)), 0) AS varchar(20)) + '|' + CAST(ISNULL((SELECT CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM Event.EventSetting WHERE EventId IN (SELECT Id FROM dbo.Event WHERE OrgId = $orgA)), 0) AS varchar(20)) + '|' + CAST(ISNULL((SELECT CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM Event.EventImage WHERE EventId IN (SELECT Id FROM dbo.Event WHERE OrgId = $orgA)), 0) AS varchar(20)) + '|' + CAST(ISNULL((SELECT CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM Event.OrganizationProfile WHERE OrgId = $orgA), 0) AS varchar(20)) + '|' + CAST((SELECT COUNT(*) FROM dbo.Event WHERE OrgId = $orgA) AS varchar(10)) + '|' + CAST((SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE N'$prefix Deny%') AS varchar(10))"
    $snapBefore = Get-Scalar $snapSql
    $denyReads = @(); $denyWrites = @(); $denySettings = @(); $denyProfile = @(); $denyOptions = @()
    $denyAll = $true; $denyReadsOk = $true; $denyWritesOk = $true; $denySettingsOk = $true; $denyProfileOk = $true; $denyOptionsOk = $true
    $s9d = @{ checklistEnabled = $false; budgetEnabled = $false; donationEnabled = $false; inKindGiftsEnabled = $false; registrationFormEnabled = $false; discountsEnabled = $false; sponsorsEnabled = $false; speakersEnabled = $false; photoGalleryEnabled = $false }
    $pngD = New-ImageBytes 'png'
    foreach ($v in $variants)
    {
        $t = New-ForgedToken $v.Id $v.Mail $v.Claim $orgA
        $rd = @(
            (Invoke-Api 'GET' 'Event' 'GetEvents' 'pageSize=5' $null $t).Status, (Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $t).Status,
            (Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $t).Status, (Invoke-Api 'GET' 'Event' 'GetCoordinators' '' $null $t).Status,
            (Invoke-Api 'GET' 'EventFile' 'GetEventImage' "eventId=$evA&imageId=$imgDenyId" $null $t).Status, (Invoke-Api 'GET' 'EventFile' 'GetOrganizerLogo' "eventId=$evJ" $null $t).Status)
        $wr = @(
            (Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Deny Save" $locId $catId $plannedId $adminId $d3 $d3) $t).Status,
            (Invoke-Api 'PUT' 'Event' 'UpdateEvent' "id=$evA" (Event-Body "$prefix Deny Update" $loc2Id $cat2Id $plannedId $staffId $d4 $d4) $t).Status,
            (Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evA" $null $t).Status,
            (Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evA" @{ statusId = $cancelledId } $t).Status,
            (Invoke-Api 'PUT' 'Event' 'UpdateGreetings' "id=$evA" @{ greeting1 = 'Denied'; greeting2 = 'Denied' } $t).Status,
            (Upload-Images $evA @(@{ Name = 'deny.png'; Bytes = $pngD }) $t).Status, (Upload-Logo $evA 'deny.png' $pngD $t).Status,
            (Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$evA&imageId=$imgDenyId" $null $t).Status)
        $st = @((Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evJ" $null $t).Status, (Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evJ" $s9d $t).Status)
        $pf = @((Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $t).Status, (Invoke-Api 'PUT' 'OrganizationProfile' 'SaveOrganizationProfile' '' $profile $t).Status)
        $op = @((Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfileOptions' 'countryId=1' $null $t).Status)
        $denyReads += "[$($v.Claim)/$($v.Id)] $($rd -join ',')"; $denyWrites += "[$($v.Claim)/$($v.Id)] $($wr -join ',')"; $denySettings += "[$($v.Claim)/$($v.Id)] $($st -join ',')"; $denyProfile += "[$($v.Claim)/$($v.Id)] $($pf -join ',')"; $denyOptions += "[$($v.Claim)/$($v.Id)] $($op -join ',')"
        if (@($rd | Where-Object { $_ -ne 403 }).Count -gt 0) { $denyReadsOk = $false }
        if (@($wr | Where-Object { $_ -ne 403 }).Count -gt 0) { $denyWritesOk = $false }
        if (@($st | Where-Object { $_ -ne 403 }).Count -gt 0) { $denySettingsOk = $false }
        if (@($pf | Where-Object { $_ -ne 403 }).Count -gt 0) { $denyProfileOk = $false }
        if (@($op | Where-Object { $_ -ne 403 }).Count -gt 0) { $denyOptionsOk = $false }
    }
    $snapAfter = Get-Scalar $snapSql
    $denyStrays = Get-Strays
    $variantNames = ($variants | ForEach-Object { "[$($_.Claim)/$($_.Id)] $($_.Name)" }) -join '; '

    Add-Na 'E2-180' 'Read Only on Events: list' 'N/A by design on optionccom_ed: Read Only (2) does not exist in the legacy rights model (only Read/Write 1 or Deny 0, script 104; no Event.ModuleRight table). Covered by unit tests Security/EventAccessTests.ReadAction_ReadOnlyRole_RunsAndChecksItsOwnFeature and scratch-database e2e-phase2.ps1 E2-180. Real Deny counterpart: E2-180d'
    Add-Na 'E2-181' 'Read Only on Events: view' 'N/A by design on optionccom_ed: no Read Only right exists in the legacy model. Covered by EventAccessTests.ReadAction_ReadOnlyRole_RunsAndChecksItsOwnFeature and e2e-phase2.ps1 E2-181 (scratch database). Real Deny counterpart: E2-180d'
    Add-Na 'E2-182' 'Read Only on Events: options and coordinators' 'N/A by design on optionccom_ed: no Read Only right exists in the legacy model. Covered by EventAccessTests.ReadAction_ReadOnlyRole_RunsAndChecksItsOwnFeature and e2e-phase2.ps1 E2-182 (scratch database). Real Deny counterpart: E2-180d'
    Add-Na 'E2-183' 'Read Only on Events: read an image' 'N/A by design on optionccom_ed: no Read Only right exists in the legacy model. Covered by EventAccessTests.ReadAction_ReadOnlyRole_RunsAndChecksItsOwnFeature and e2e-phase2.ps1 E2-183 (scratch database). Real Deny counterpart: E2-180d'
    Add-Case 'E2-180d' 'Deny (no database right, validly signed forged token): list, view, options, coordinators, image read and logo read are refused' "all 403 for $($variants.Count) token variants ($variantNames)" ($denyReads -join ' ') $denyReadsOk
    Add-Case 'E2-184' 'Deny (forged tokens): every Events and EventFile write is refused (SaveEvent, UpdateEvent, DeleteEvent, UpdateEventStatus, UpdateGreetings, UploadEventImages, UploadOrganizerLogo, DeleteEventImage)' '8 x 403 for each variant' ($denyWrites -join ' ') $denyWritesOk
    Add-Case 'E2-185' 'The refused writes (and reads) changed nothing: checksums of events, details, settings, images and profile of organisation A, the event count and the Deny-named rows are the same; no stray file' 'identical snapshot, 0 stray files' "before=$snapBefore after=$snapAfter strays=$denyStrays" ($snapBefore -eq $snapAfter -and $denyStrays -eq 0)
    Add-Case 'E2-186' 'Deny on Event Settings (forged tokens): get and update are refused' '403 and 403 for each variant' ($denySettings -join ' ') $denySettingsOk
    Add-Na 'E2-187' 'Read Only on Organization Profile: read allowed, save refused' 'N/A by design on optionccom_ed: no Read Only right exists in the legacy model (the read-allowed half cannot be produced). Covered by EventAccessTests.ReadAction_ReadOnlyRole_RunsAndChecksItsOwnFeature + WriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun and e2e-phase2.ps1 E2-187 (scratch database). Real Deny counterpart: E2-187d'
    Add-Case 'E2-187d' 'Deny on Organization Profile (forged tokens): get and save are refused' '403 and 403 for each variant' ($denyProfile -join ' ') $denyProfileOk
    Add-Na 'E2-188' 'Read Only on Organization Profile: the options are readable' 'N/A by design on optionccom_ed: no Read Only right exists in the legacy model. Covered by EventAccessTests.ReadAction_ReadOnlyRole_RunsAndChecksItsOwnFeature and e2e-phase2.ps1 E2-188 (scratch database). Real Deny counterpart: E2-188d'
    Add-Case 'E2-188d' 'Deny on Organization Profile (forged tokens): the options are refused' '403 for each variant' ($denyOptions -join ' ') $denyOptionsOk
    #endregion

    #region ED-specific cases
    # ED-01: another organisation's event is invisible in every way (event B is created by organisation B's own manager)
    $lb = [int]$o2.locations[0].id
    $rB = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Org B Event" $lb $catB $statusB $admin2Id $d3 $d3) $admin2Token
    $evB = [int]$rB.Data
    $g1 = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evB" $null $adminToken
    $g2 = Invoke-Api 'GET' 'Event' 'GetEvents' "search=$([uri]::EscapeDataString("$prefix Org B"))&tab=0" $null $adminToken
    $g3 = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evB" $null $adminToken
    $g4 = Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evB" $null $adminToken
    $g5 = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $plannedId } $adminToken
    $g6 = Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evB" $null $admin2Token
    $flagB = Get-Scalar "SELECT CAST(IsDeleted AS varchar(2)) FROM dbo.Event WHERE Id = $evB"
    Add-Case 'ED-E1' 'An event of organisation B is invisible to organisation A (get, list, delete, settings, status) and visible to B' 'B creates 201; A: 404, total 0, 404, 404, 404; B reads 200; event stays IsDeleted 0' "create=$($rB.Status) get=$($g1.Status) list=$($g2.Data.totalCount) delete=$($g3.Status) settings=$($g4.Status) status=$($g5.Status) B reads=$($g6.Status) IsDeleted=$flagB" ($rB.Status -eq 201 -and $g1.Status -eq 404 -and $g2.Data.totalCount -eq 0 -and $g3.Status -eq 404 -and $g4.Status -eq 404 -and $g5.Status -eq 404 -and $g6.Status -eq 200 -and $flagB -eq '0')
    # ED-E2: an organiser whose licence has already ended cannot sign in
    $r = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.mgrE; password = $passOther } ''
    Add-Case 'ED-E2' 'Organiser of an organisation whose EMS licence ended is refused at sign-in' '403 Your account is disabled. Contact your administrator.' "$($r.Status) $($r.Message)" ($r.Status -eq 403 -and $r.Message -eq 'Your account is disabled. Contact your administrator.')
    # ED-E3: a token issued while the licence was valid stops working when the licence ends (only this run's organisation D row is changed)
    $r0 = Invoke-Api 'GET' 'Event' 'GetEvents' 'pageSize=5' $null $mgrDToken
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgD AND OrganizationName = 'E2E Org $tag D'" | Out-Null
    $r1 = Invoke-Api 'GET' 'Event' 'GetEvents' 'pageSize=5' $null $mgrDToken
    $r2 = Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $mgrDToken
    $r3 = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.mgrD; password = $passMgr } ''
    Add-Case 'ED-E3' 'A token issued while the licence was valid is refused after the licence ends (list and options); a new sign-in is refused too' 'before 200; after 403 and 403; sign-in 403' "before=$($r0.Status) after=$($r1.Status)/$($r2.Status) signin=$($r3.Status)" ($r0.Status -eq 200 -and $r1.Status -eq 403 -and $r2.Status -eq 403 -and $r3.Status -eq 403)
    # ED-E4 (replaced 2026-12-03, defect D41, script 675): only the staff of the organisation can be a coordinator; a live account without EMS access is refused
    $r = Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix Coord NoEms" $locId $catId $plannedId $noemsId $d3 $d3) $adminToken
    Add-Case 'ED-E4' 'A live legacy account without EMS access is not a valid coordinator (staff only)' '422 The selected coordinator is not valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The selected coordinator is not valid.')
    #endregion

    #region Final sweep: delete every remaining image of this run through the API (reopened event first is already done) and check the files
    $remaining = @(Invoke-Sql "SELECT CAST(i.EventId AS varchar(12)) + '|' + CAST(i.Id AS varchar(12)) + '|' + i.FileName FROM Event.EventImage AS i INNER JOIN dbo.Event AS e ON e.Id = i.EventId WHERE e.OrgId = $orgA" | Where-Object { $_ -ne '' })
    $delStatus = @()
    foreach ($row in $remaining)
    {
        $p = $row.Trim().Split('|')
        $trackedFiles.Add("I|$($p[2])")
        $delStatus += (Invoke-Api 'DELETE' 'EventFile' 'DeleteEventImage' "eventId=$($p[0])&imageId=$($p[1])" $null $adminToken).Status
    }
    $rowsLeft = [int](Get-Scalar "SELECT COUNT(*) FROM Event.EventImage AS i INNER JOIN dbo.Event AS e ON e.Id = i.EventId WHERE e.OrgId = $orgA")
    $imgFilesLeft = @($trackedFiles | Where-Object { $_ -like 'I|*' } | Sort-Object -Unique | Where-Object { Test-Path (Image-Path $_.Substring(2)) }).Count
    Add-Case 'E2-197' 'Every image of this run is deleted through DeleteEventImage; no row and no image file remain' "all 200; 0 rows; 0 image files" "images=$($remaining.Count) statuses=$(($delStatus | Sort-Object -Unique) -join ',') rows=$rowsLeft files=$imgFilesLeft" (@($delStatus | Where-Object { $_ -ne 200 }).Count -eq 0 -and $rowsLeft -eq 0 -and $imgFilesLeft -eq 0)
    #endregion
}
catch
{
    Add-Case 'E2-ERR' 'The run stopped with an error' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false
}
finally
{
    #region Cleanup (by this run's organisation ids; rows, then the files this run created)
    try
    {
        $logoRows = @(Invoke-Sql "SELECT d.OrganizerLogoFileName FROM Event.EventDetail AS d INNER JOIN dbo.Event AS e ON e.Id = d.EventId INNER JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId WHERE o.OrganizationName LIKE 'E2E Org $tag %' AND d.OrganizerLogoFileName IS NOT NULL" | Where-Object { $_ -ne '' })
        foreach ($l in $logoRows) { $trackedFiles.Add("L|$($l.Trim())") }
        $imageRows = @(Invoke-Sql "SELECT i.FileName FROM Event.EventImage AS i INNER JOIN dbo.Event AS e ON e.Id = i.EventId INNER JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId WHERE o.OrganizationName LIKE 'E2E Org $tag %'" | Where-Object { $_ -ne '' })
        foreach ($i in $imageRows) { $trackedFiles.Add("I|$($i.Trim())") }
        $cleanup = @"
DECLARE @o TABLE (Id int);
INSERT @o SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org $tag %';
DELETE FROM Event.EventImage WHERE EventId IN (SELECT Id FROM dbo.Event WHERE OrgId IN (SELECT Id FROM @o));
DELETE FROM Event.EventSetting WHERE EventId IN (SELECT Id FROM dbo.Event WHERE OrgId IN (SELECT Id FROM @o));
DELETE FROM Event.EventDetail WHERE EventId IN (SELECT Id FROM dbo.Event WHERE OrgId IN (SELECT Id FROM @o));
DELETE FROM dbo.Event WHERE OrgId IN (SELECT Id FROM @o);
DELETE FROM Event.OrganizationProfile WHERE OrgId IN (SELECT Id FROM @o);
DELETE FROM Event.SupportData WHERE OrgId IN (SELECT Id FROM @o);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN (SELECT Id FROM @o);
DELETE r FROM dbo.Ref_EventManagerDetails AS r WHERE r.OrgId IN (SELECT Id FROM @o) OR r.UserId IN (SELECT UserId FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain');
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationId IN (SELECT Id FROM @o);
SELECT CAST((SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org $tag %') + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain')
 + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE N'E2E$tag %') + (SELECT COUNT(*) FROM Event.SupportData WHERE OrgId IN (SELECT Id FROM @o)) + (SELECT COUNT(*) FROM Event.SupportDataSeed WHERE OrgId IN (SELECT Id FROM @o))
 + (SELECT COUNT(*) FROM Event.OrganizationProfile WHERE OrgId IN (SELECT Id FROM @o)) AS varchar(12));
"@
        $left = Get-Scalar $cleanup
        Add-Case 'E2-199' 'Cleanup: the test organisations, accounts, events, images, settings, profile and support data are removed' '0 rows left' "$left rows left" ($left -eq '0')
        # The files: the images should already be gone through the API; the logos have no delete action, so the files this run created are removed here by exact name
        $imgLeft = @($trackedFiles | Where-Object { $_ -like 'I|*' } | Sort-Object -Unique | Where-Object { Test-Path (Image-Path $_.Substring(2)) })
        $logoLeft = @($trackedFiles | Where-Object { $_ -like 'L|*' } | Sort-Object -Unique | Where-Object { Test-Path (Logo-Path $_.Substring(2)) })
        foreach ($f in $imgLeft) { Remove-Item -LiteralPath (Image-Path $f.Substring(2)) -Force }
        foreach ($f in $logoLeft) { Remove-Item -LiteralPath (Logo-Path $f.Substring(2)) -Force }
        $afterImg = @($trackedFiles | Where-Object { $_ -like 'I|*' } | Sort-Object -Unique | Where-Object { Test-Path (Image-Path $_.Substring(2)) }).Count
        $afterLogo = @($trackedFiles | Where-Object { $_ -like 'L|*' } | Sort-Object -Unique | Where-Object { Test-Path (Logo-Path $_.Substring(2)) }).Count
        $strays = Get-Strays
        Add-Case 'E2-198' 'Cleanup: no file this run uploaded remains (image files left after the API deletes: reported; logo files removed by name)' '0 files left' "images removed by script=$($imgLeft.Count) logos removed by script=$($logoLeft.Count); left: images=$afterImg logos=$afterLogo strays=$strays; Doc_BasePath existed before=$docFolderExisted" ($afterImg -eq 0 -and $afterLogo -eq 0 -and $strays -eq 0 -and $imgLeft.Count -eq 0)
    }
    catch
    {
        Add-Case 'E2-199' 'Cleanup' '0 rows left' "cleanup failed: $($_.Exception.Message)" $false
    }
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

foreach ($row in $results) { $line = "{0,-8} {1,-5} {2} => {3}" -f $row.Id, $row.Status, $row.Case, $row.Actual; if ($row.Status -eq 'Fail') { $line += "   [expected: $($row.Expected)]" }; $line }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed - $na)    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }
