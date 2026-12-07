# End-to-end checks of Event phase 3 (content: speakers, sponsors, photo gallery) against a running Event API and the database it uses. Usage (the API must be
# running; direct: http://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase3.ps1 [-BaseUrl http://localhost:5085] [-DocBasePath <the Doc_BasePath folder of the running API>]
# Database access: when E2E_SQL_SERVER and E2E_SQL_DATABASE are set the script uses them with Windows authentication (a local database); otherwise the
# connection string is read from the user-secrets of the Event API project. Nothing secret is printed or written. The script creates two fictional parishes,
# fictional accounts (e-mail ending @e2e.catholicconnect.local, random passwords generated here) and events created through the API, and removes everything it
# created, rows and uploaded files, in the finally block.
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
$http.Timeout = [TimeSpan]::FromSeconds(120)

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

# Bytes that start with the PNG or JPEG signature; the rest is a pattern (small files) or zeros (large files, fast to build)
function New-ImageBytes([string]$kind, [int]$size = 64)
{
    $head = if ($kind -eq 'png') { [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) } else { [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10) }
    $bytes = New-Object byte[] $size
    [Array]::Copy($head, $bytes, [Math]::Min($head.Length, $size))
    if ($size -le 4096) { for ($i = $head.Length; $i -lt $size; $i++) { $bytes[$i] = [byte]($i % 251) } }
    return , $bytes
}

function Upload-Logo([string]$controller, [string]$action, [int]$eventId, [int]$id, [string]$name, [byte[]]$bytes, [string]$token)
{
    return Invoke-Api 'POST' $controller $action "eventId=$eventId&id=$id" $null $token (New-Multipart @(@{ Part = 'file'; Name = $name; Bytes = $bytes }))
}

function Upload-Photos([int]$eventId, $files, [string]$token)
{
    $parts = @($files | ForEach-Object { @{ Part = 'files'; Name = $_.Name; Bytes = $_.Bytes } })
    return Invoke-Api 'POST' 'PhotoGallery' 'UploadPhotos' "eventId=$eventId" $null $token (New-Multipart $parts)
}

function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Event-Body($name, $locationId, $categoryId, $statusId, $coordinatorId, $startDate, $endDate)
{
    return @{ name = $name; description = 'An e2e event.'; modeOfEvent = 0; numberOfParticipants = 25; tags = 'e2e'; startDate = $startDate; startTime = '10:00'; endDate = $endDate; endTime = '12:00'
              timeZoneId = 'UTC'; isFundRaising = $false; targetAmount = $null; isVolunteerRequired = $false; maxVolunteers = 0; isGlobalShare = $false
              locationId = $locationId; categoryId = $categoryId; eventTypeId = $null; statusId = $statusId; coordinatorUserId = $coordinatorId }
}

function Speaker-Body($first, $last, $email) { return @{ userId = $null; firstName = $first; lastName = $last; email = $email; jobTitle = 'Speaker'; organization = 'E2E Org'; profile = 'A profile.' } }
function Sponsor-Amount($name, [decimal]$amount, [int]$type = 1) { return @{ name = $name; sponsorshipType = $type; donationType = 1; amount = $amount; itemName = $null; itemCount = $null } }
function Sponsor-InKind($name, $item, $count, [int]$type = 2) { return @{ name = $name; sponsorshipType = $type; donationType = 2; amount = $null; itemName = $item; itemCount = $count } }
function Settings-Body([bool]$on) { return @{ checklistEnabled = $true; budgetEnabled = $true; donationEnabled = $true; inKindGiftsEnabled = $true; registrationFormEnabled = $true; discountsEnabled = $true; sponsorsEnabled = $on; speakersEnabled = $on; photoGalleryEnabled = $on } }
function Files-OnDisk([string]$folder = '') { $path = if ($folder) { Join-Path $DocBasePath $folder } else { $DocBasePath }; if ($DocBasePath -and (Test-Path $path)) { return @(Get-ChildItem $path -Recurse -File).Count } else { if ($DocBasePath) { return 0 } else { return -1 } } }
function File-Exists([string]$folder, [string]$name) { if (-not $DocBasePath -or -not $name) { return $false }; return (Test-Path (Join-Path (Join-Path $DocBasePath $folder) $name)) }
function Statuses($list) { return ($list | ForEach-Object { "$($_[0])=$($_[1].Status)" }) }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2E$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; admin2 = "$tag.adminb$domain"; off = "$tag.off$domain" }
$utcNow = (Get-Date).ToUniversalTime()
$d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd'); $d5 = $utcNow.AddDays(5).ToString('yyyy-MM-dd')
$filesBefore = Files-OnDisk
$png = New-ImageBytes 'png'; $jpg = New-ImageBytes 'jpg'

try
{
    #region Setup: two parishes, an administrator in each, a staff user (role 7: Speakers Read Only, Sponsors Deny, Photo Gallery Read Only), an inactive user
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
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
VALUES (@DioceseId, N'$tag', N'E2E Parish $tag', N'Saint Test', '2000-01-01', '2000-01-01', N'1 Test Street', N'Testville', N'00000', @CountryId, N'0000000000', N'$tag.parish$domain');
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
-- Rights of role 7 in parish 1: Speakers (8) Read Only, Sponsors (9) Deny, Photo Gallery (10) Read Only
INSERT INTO Event.ModuleRight (ParishId, RoleId, FeatureId, AccessRight) VALUES (@ParishId, 7, 8, 2), (@ParishId, 7, 9, 0), (@ParishId, 7, 10, 2);
SELECT CAST(@ParishId AS varchar(12)) + '|' + CAST(@Parish2Id AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $parishId = [int]$ids[0]; $parish2Id = [int]$ids[1]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $staffToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.staff; password = $passStaff } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    $adminId = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin)'")
    $staffId = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.staff)'")
    $inactiveId = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.off)'")
    $admin2Id = [int](Get-Scalar "SELECT Id FROM dbo.UserDetails WHERE Email = N'$($mail.admin2)'")

    # Events through the API: A (open), B (to be Completed), C (to be deleted with content), D (parish 2)
    $o = (Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $adminToken).Data
    $locId = [int]$o.locations[0].id; $catId = [int]$o.categories[0].id
    $plannedId = [int](@($o.statuses | Where-Object { $_.name -eq 'Planned' })[0].id); $completedId = [int](@($o.statuses | Where-Object { $_.isCompleted -eq $true })[0].id)
    $evA = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix A" $locId $catId $plannedId $adminId $d3 $d3) $adminToken).Data
    $evB = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix B" $locId $catId $plannedId $adminId $d3 $d3) $adminToken).Data
    $evC = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix C" $locId $catId $plannedId $adminId $d5 $d5) $adminToken).Data
    $o2 = (Invoke-Api 'GET' 'Event' 'GetEventOptions' '' $null $admin2Token).Data
    $evD = [int](Invoke-Api 'POST' 'Event' 'SaveEvent' '' (Event-Body "$prefix D" ([int]$o2.locations[0].id) ([int]$o2.categories[0].id) ([int](@($o2.statuses | Where-Object { $_.name -eq 'Planned' })[0].id)) $admin2Id $d3 $d3) $admin2Token).Data
    Add-Case 'E3-00' 'Setup: three sign-ins and four events through the API' 'three tokens, four event ids' "admin=$([bool]$adminToken) staff=$([bool]$staffToken) admin2=$([bool]$admin2Token) events=$evA,$evB,$evC,$evD" ($adminToken -and $staffToken -and $admin2Token -and $evA -gt 0 -and $evB -gt 0 -and $evC -gt 0 -and $evD -gt 0)
    #endregion

    #region Anonymous: every endpoint refuses a request without a token
    $anon = @(
        @('GET', 'Speaker', 'GetSpeakers', 'eventId=1'), @('GET', 'Speaker', 'GetSpeakerById', 'eventId=1&id=1'), @('GET', 'Speaker', 'GetExistingUsers', 'eventId=1'),
        @('GET', 'Speaker', 'GetSpeakerLogo', 'eventId=1&id=1'), @('POST', 'Speaker', 'SaveSpeaker', 'eventId=1'), @('POST', 'Speaker', 'UploadSpeakerLogo', 'eventId=1&id=1'),
        @('PUT', 'Speaker', 'UpdateSpeaker', 'eventId=1&id=1'), @('DELETE', 'Speaker', 'DeleteSpeaker', 'eventId=1&id=1'), @('DELETE', 'Speaker', 'DeleteSpeakerLogo', 'eventId=1&id=1'),
        @('GET', 'Sponsor', 'GetSponsors', 'eventId=1'), @('GET', 'Sponsor', 'GetSponsorById', 'eventId=1&id=1'), @('GET', 'Sponsor', 'GetSponsorLogo', 'eventId=1&id=1'),
        @('POST', 'Sponsor', 'SaveSponsor', 'eventId=1'), @('POST', 'Sponsor', 'UploadSponsorLogo', 'eventId=1&id=1'), @('PUT', 'Sponsor', 'UpdateSponsor', 'eventId=1&id=1'),
        @('DELETE', 'Sponsor', 'DeleteSponsor', 'eventId=1&id=1'), @('DELETE', 'Sponsor', 'DeleteSponsorLogo', 'eventId=1&id=1'),
        @('GET', 'PhotoGallery', 'GetPhotos', 'eventId=1'), @('GET', 'PhotoGallery', 'GetPhoto', 'eventId=1&id=1'), @('POST', 'PhotoGallery', 'UploadPhotos', 'eventId=1'),
        @('DELETE', 'PhotoGallery', 'DeletePhoto', 'eventId=1&id=1')
    )
    $anonStatus = @()
    foreach ($a in $anon)
    {
        $body = if ($a[0] -in 'POST', 'PUT') { @{ x = 1 } } else { $null }
        $r = Invoke-Api $a[0] $a[1] $a[2] $a[3] $body ''
        $anonStatus += "$($a[2])=$($r.Status)"
    }
    Add-Case 'E3-01' 'All 21 endpoints without a token' 'all 401' ($anonStatus -join ' ') (@($anonStatus | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and $anonStatus.Count -eq 21)
    #endregion

    #region Speakers: list, add (typed and existing user), rules, view, update
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $adminToken
    Add-Case 'E3-10' 'Speakers of a new event: empty page with the event header' "200; eventName $prefix A, not completed, module on, total 0" "$($r.Status) $($r.Data.eventName) completed=$($r.Data.isCompleted) module=$($r.Data.isModuleEnabled) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.isCompleted -eq $false -and $r.Data.isModuleEnabled -eq $true -and $r.Data.totalCount -eq 0)
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body '  Ann ' 'Alpha' "ann.$tag@example.org") $adminToken
    $spAnn = [int]$r.Data
    Add-Case 'E3-11' 'Add a typed speaker' '201 Saved successfully., new id' "$($r.Status) $($r.Message) id=$spAnn" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $spAnn -gt 0)
    $row = Get-Scalar "SELECT FirstName + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) + '|' + ISNULL(CAST(UserId AS varchar(12)), 'null') FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-12' 'The name is trimmed; CreatedBy is the signed-in user; no user link' "Ann|$adminId|$evA|null" $row ($row -eq "Ann|$adminId|$evA|null")
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Dup' 'Dup' "ANN.$tag@EXAMPLE.ORG") $adminToken
    Add-Case 'E3-13' 'The same e-mail again, in another case (-1)' '409 A speaker with this email or user already exists for this event.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A speaker with this email or user already exists for this event.')
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evB" (Speaker-Body 'Ann' 'Alpha' "ann.$tag@example.org") $adminToken
    $spAnnB = [int]$r.Data
    Add-Case 'E3-14' 'The same e-mail on another event of the parish is allowed' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ userId = $staffId; firstName = 'Ignored'; lastName = 'Ignored'; email = 'ignored@example.org'; profile = 'Staff talk.' } $adminToken
    $spStaff = [int]$r.Data
    $row = Get-Scalar "SELECT FirstName + '|' + LastName + '|' + Email + '|' + CAST(UserId AS varchar(12)) FROM Event.Speaker WHERE Id = $spStaff"
    Add-Case 'E3-15' 'Add an existing user: names and e-mail copied from the user, the typed ones ignored' "201; E2E|Staff|$($mail.staff)|$staffId" "$($r.Status) $row" ($r.Status -eq 201 -and $row -eq "E2E|Staff|$($mail.staff)|$staffId")
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ userId = $staffId } $adminToken
    Add-Case 'E3-16' 'The same user twice (-1)' '409' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A speaker with this email or user already exists for this event.')
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ userId = $inactiveId } $adminToken
    Add-Case 'E3-17' 'An inactive user (-3)' '422 The selected user is not valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The selected user is not valid.')
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ userId = $admin2Id } $adminToken
    Add-Case 'E3-18' 'A user of another parish (-3)' '422' "$($r.Status)" ($r.Status -eq 422)
    $bad = @(
        @('no first name', (Speaker-Body '' 'Alpha' "x1.$tag@example.org")), @('no e-mail', (Speaker-Body 'Bo' 'Beta' '')), @('bad e-mail', (Speaker-Body 'Bo' 'Beta' 'not-an-email')),
        @('digits in name', (Speaker-Body 'Bo2' 'Beta' "x2.$tag@example.org")), @('101 char name', (Speaker-Body ('a' * 101) 'Beta' "x3.$tag@example.org")),
        @('user id 0', @{ userId = 0 }), @('profile 501', @{ userId = $staffId; profile = ('p' * 501) }), @('job title 251', @{ userId = $staffId; jobTitle = ('j' * 251) })
    )
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E3-19' 'Invalid speaker forms' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ firstName = 'Sql'; lastName = 'Text'; email = "sql.$tag@example.org"; jobTitle = "x'); DROP TABLE Event.Speaker; --" } $adminToken
    $spSql = [int]$r.Data
    $still = Get-Scalar "SELECT CASE WHEN OBJECT_ID(N'Event.Speaker') IS NOT NULL THEN 1 ELSE 0 END"
    Add-Case 'E3-20' 'SQL text in a field is stored as text' '201 and the table exists' "$($r.Status) table=$still" ($r.Status -eq 201 -and $still -eq '1')
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evD" (Speaker-Body 'Cross' 'Parish' "cross.$tag@example.org") $adminToken
    Add-Case 'E3-21' 'Add a speaker to an event of another parish' '404 No record found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No record found.')
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$spAnn" $null $adminToken
    $names = @($r.Data.PSObject.Properties | ForEach-Object { $_.Name })
    $want = 'id', 'logoFileName', 'userId', 'isExistingUser', 'firstName', 'lastName', 'email', 'jobTitle', 'organization', 'profile'
    Add-Case 'E3-22' 'View a speaker: the fields the frontend reads' "200; $($want -join ', ')" "$($r.Status) $($names -join ', ')" ($r.Status -eq 200 -and @($want | Where-Object { $names -notcontains $_ }).Count -eq 0 -and $r.Data.firstName -eq 'Ann' -and $r.Data.isExistingUser -eq $false)
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$spAnn" $null $admin2Token
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evB&id=$spAnn" $null $adminToken
    Add-Case 'E3-23' 'View a speaker from another parish, or through another event' '404 and 404' "$($r.Status) $($r2.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404)
    $upd = Speaker-Body 'Ann' 'Alpha-Smith' "ann.$tag@example.org"; $upd.organization = 'New Org'
    $r = Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=$spAnn" $upd $adminToken
    $row = Get-Scalar "SELECT LastName + '|' + Organization + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-24' 'Update a speaker' "200 Updated successfully.; Alpha-Smith|New Org|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $row -eq "Alpha-Smith|New Org|$adminId")
    $r = Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=$spAnn" (Speaker-Body 'Ann' 'Alpha' $mail.staff) $adminToken
    Add-Case 'E3-25' 'Update to the e-mail of another speaker of the event (-1)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=$spAnn" (Speaker-Body 'Hacked' 'Name' "hack.$tag@example.org") $admin2Token
    $still = Get-Scalar "SELECT FirstName FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-26' 'Another parish updates the speaker' '404 and the name is unchanged' "$($r.Status) $still" ($r.Status -eq 404 -and $still -eq 'Ann')
    $r = Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=999999" (Speaker-Body 'Ann' 'Alpha' "nobody.$tag@example.org") $adminToken
    Add-Case 'E3-27' 'Update a speaker that does not exist' '404' "$($r.Status)" ($r.Status -eq 404)
    #endregion

    #region Speakers: list, sort, search, paging, existing users
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $adminToken
    $keys = @($r.Data.PSObject.Properties | ForEach-Object { $_.Name })
    $order = @($r.Data.items | ForEach-Object { $_.lastName }) -join ','
    Add-Case 'E3-30' 'List: page shape and the default order (last name, first name)' '200; eventName, isCompleted, isModuleEnabled, items, totalCount, pageNumber, pageSize, totalPages; Alpha-Smith,Staff,Text' "$($r.Status) $($keys -join ',') | $order total=$($r.Data.totalCount)" ($r.Status -eq 200 -and @('eventName', 'isCompleted', 'isModuleEnabled', 'items', 'totalCount', 'pageNumber', 'pageSize', 'totalPages' | Where-Object { $keys -notcontains $_ }).Count -eq 0 -and $order -eq 'Alpha-Smith,Staff,Text' -and $r.Data.totalCount -eq 3)
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&sortDescending=true" $null $adminToken
    $order = @($r.Data.items | ForEach-Object { $_.lastName }) -join ','
    Add-Case 'E3-31' 'List: name descending' 'Text,Staff,Alpha-Smith' $order ($order -eq 'Text,Staff,Alpha-Smith')
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&sortBy=email" $null $adminToken
    $order = @($r.Data.items | ForEach-Object { $_.email.Split('.')[0] }) -join ','
    Add-Case 'E3-32' 'List: e-mail ascending' 'ann, e2e (the staff address), sql' $order ($order -eq "ann,e2e$($tag.Substring(3)),sql")
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&search=Sta" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&search=Smith" $null $adminToken
    Add-Case 'E3-33' 'List: prefix search on the first or last name (not inside a name)' 'Staff; nothing for Smith' "$(@($r.Data.items | ForEach-Object { $_.lastName }) -join ',') / $($r2.Data.totalCount)" (@($r.Data.items).Count -eq 1 -and $r.Data.items[0].lastName -eq 'Staff' -and $r2.Data.totalCount -eq 0)
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&pageSize=2&pageNumber=2" $null $adminToken
    Add-Case 'E3-34' 'List: page 2 of size 2' 'one row (Text), total 3, 2 pages' "$(@($r.Data.items).Count) $($r.Data.items[0].lastName) total=$($r.Data.totalCount) pages=$($r.Data.totalPages)" (@($r.Data.items).Count -eq 1 -and $r.Data.items[0].lastName -eq 'Text' -and $r.Data.totalCount -eq 3 -and $r.Data.totalPages -eq 2)
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $admin2Token
    Add-Case 'E3-35' 'List of an event of another parish' '404 No record found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No record found.')
    $badStatus = @(@('eventId 0', 'eventId=0'), @('no event', ''), @('page size 0', "eventId=$evA&pageSize=0"), @('page size 101', "eventId=$evA&pageSize=101"), @('sort with symbols', "eventId=$evA&sortBy=name;drop")) | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'Speaker' 'GetSpeakers' $_[1] $null $adminToken).Status)" }
    Add-Case 'E3-36' 'Invalid list queries' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'GET' 'Speaker' 'GetExistingUsers' "eventId=$evA" $null $adminToken
    $emails = @($r.Data.items | ForEach-Object { $_.email })
    $staffRow = @($r.Data.items | Where-Object { $_.email -eq $mail.staff })[0]
    $adminRow = @($r.Data.items | Where-Object { $_.email -eq $mail.admin })[0]
    Add-Case 'E3-37' 'Existing users: active users of the parish only, flagged when already a speaker' '200; admin (not a speaker), staff (speaker), total 2' "$($r.Status) $($emails -join ', ') staff=$($staffRow.isSpeaker) admin=$($adminRow.isSpeaker) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 2 -and $emails -notcontains $mail.off -and $emails -notcontains $mail.admin2 -and $staffRow.isSpeaker -eq $true -and $adminRow.isSpeaker -eq $false -and $null -ne $staffRow.name -and $staffRow.id -eq $staffId)
    $r = Invoke-Api 'GET' 'Speaker' 'GetExistingUsers' "eventId=$evA&search=Adm&pageSize=1" $null $adminToken
    Add-Case 'E3-38' 'Existing users: prefix search and paging' 'one row, E2E Admin' "$($r.Status) $(@($r.Data.items).Count) $($r.Data.items[0].name)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 1 -and $r.Data.items[0].name -eq 'E2E Admin')
    #endregion

    #region Speaker logo
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakerLogo' "eventId=$evA&id=$spAnn" $null $adminToken
    Add-Case 'E3-40' 'A speaker without a logo' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn '../../evil.png' $png $adminToken
    $logo1 = Get-Scalar "SELECT LogoFileName FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-41' 'Upload a speaker logo: a server name, the file under Events/Speakers' '200 Saved successfully.; 32 hex + .png; on disk' "$($r.Status) $($r.Message) $logo1 disk=$(File-Exists 'Events/Speakers' $logo1)" ($r.Status -eq 200 -and $r.Message -eq 'Saved successfully.' -and $logo1 -match '^[0-9a-f]{32}\.png$' -and ($DocBasePath -eq '' -or (File-Exists 'Events/Speakers' $logo1)))
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakerLogo' "eventId=$evA&id=$spAnn" $null $adminToken
    Add-Case 'E3-42' 'Serve the speaker logo' '200 image/png, the same bytes' "$($r.Status) $($r.ContentType) $($r.Bytes.Length)" ($r.Status -eq 200 -and $r.ContentType -eq 'image/png' -and [Convert]::ToBase64String($r.Bytes) -eq [Convert]::ToBase64String($png))
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'logo.jpg' $jpg $adminToken
    $logo2 = Get-Scalar "SELECT LogoFileName FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-43' 'A new logo replaces the old one and the old file is removed' '200; new .jpg name; old file gone' "$($r.Status) $logo2 old=$(File-Exists 'Events/Speakers' $logo1)" ($r.Status -eq 200 -and $logo2 -ne $logo1 -and $logo2 -like '*.jpg' -and -not (File-Exists 'Events/Speakers' $logo1))
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&search=Ann" $null $adminToken
    Add-Case 'E3-44' 'The list names the logo file' $logo2 "$($r.Data.items[0].logoFileName)" ($r.Data.items[0].logoFileName -eq $logo2)
    $badStatus = @(
        "gif=$((Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'a.gif' ([byte[]](0x47, 0x49, 0x46, 0x38, 0x39, 0x61)) $adminToken).Status)",
        "fake=$((Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'a.png' ([Text.Encoding]::UTF8.GetBytes('<svg onload=alert(1)>')) $adminToken).Status)",
        "big=$((Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'a.png' (New-ImageBytes 'png' (1024 * 1024 + 1)) $adminToken).Status)",
        "none=$((Invoke-Api 'POST' 'Speaker' 'UploadSpeakerLogo' "eventId=$evA&id=$spAnn" $null $adminToken (New-Multipart @(@{ Part = 'other'; Name = 'x.png'; Bytes = $png }))).Status)"
    )
    Add-Case 'E3-45' 'Refused logos: gif, fake signature, over 1 MB, no file' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'x.png' $png $admin2Token
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakerLogo' "eventId=$evA&id=$spAnn" $null $admin2Token
    Add-Case 'E3-46' 'Another parish uploads or reads the logo' '404 and 404' "$($r.Status) $($r2.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeakerLogo' "eventId=$evA&id=$spAnn" $null $adminToken
    $logo3 = Get-Scalar "SELECT ISNULL(LogoFileName, 'null') FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-47' 'Remove the speaker logo: row cleared, file removed' '200 Deleted successfully.; null; file gone' "$($r.Status) $($r.Message) $logo3 file=$(File-Exists 'Events/Speakers' $logo2)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $logo3 -eq 'null' -and -not (File-Exists 'Events/Speakers' $logo2))
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spStaff 'staff.png' $png $adminToken
    Add-Case 'E3-48' 'An existing-user speaker may carry a logo too' '200' "$($r.Status)" ($r.Status -eq 200)
    #endregion

    #region Speaker delete
    $r = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spSql" $null $admin2Token
    Add-Case 'E3-49' 'Another parish deletes a speaker' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spSql" $null $adminToken
    $flag = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM Event.Speaker WHERE Id = $spSql"
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$spSql" $null $adminToken
    $r3 = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spSql" $null $adminToken
    Add-Case 'E3-50' 'Delete a speaker: soft, gone from reads, a second delete is not found' '200 Deleted successfully.; IsDeleted 1; 404; 404' "$($r.Status) $($r.Message) flag=$flag get=$($r2.Status) again=$($r3.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $flag -eq '1' -and $r2.Status -eq 404 -and $r3.Status -eq 404)
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Sql' 'Again' "sql.$tag@example.org") $adminToken
    Add-Case 'E3-51' 'The e-mail of a deleted speaker can be used again' '201' "$($r.Status)" ($r.Status -eq 201)
    #endregion

    #region Sponsors
    $r = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" @{ name = ' Acme '; sponsorshipType = 1; donationType = 1; amount = 1500.5; itemName = 'ignored'; itemCount = 9 } $adminToken
    $soAcme = [int]$r.Data
    $row = Get-Scalar "SELECT Name + '|' + CAST(Amount AS varchar(20)) + '|' + ISNULL(ItemName, 'null') + '|' + ISNULL(CAST(ItemCount AS varchar(12)), 'null') + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Sponsor WHERE Id = $soAcme"
    Add-Case 'E3-60' 'Add an amount sponsor: the item fields of the other type are not stored' "201 Saved successfully.; Acme|1500.50|null|null|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $row -eq "Acme|1500.50|null|null|$adminId")
    $r = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" (Sponsor-InKind 'Acme' 'Chairs' 40) $adminToken
    $soChairs = [int]$r.Data
    Add-Case 'E3-61' 'Add an in-kind sponsor with the same name (no duplicate rule, as the legacy)' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" (Sponsor-Amount 'Zenith' 250 2) $adminToken
    $soZenith = [int]$r.Data
    $bad = @(
        @('type 3', (Sponsor-Amount 'X' 10 3)), @('donation 0', @{ name = 'X'; sponsorshipType = 1; donationType = 0; amount = 10 }), @('amount 0', (Sponsor-Amount 'X' 0)),
        @('amount too big', (Sponsor-Amount 'X' 10000000)), @('no amount', @{ name = 'X'; sponsorshipType = 1; donationType = 1 }), @('no item', (Sponsor-InKind 'X' '' 3)),
        @('count 0', (Sponsor-InKind 'X' 'Desk' 0)), @('markup name', (Sponsor-Amount '<b>X</b>' 10)), @('101 char name', (Sponsor-Amount ('n' * 101) 10)), @('no name', (Sponsor-Amount '' 10))
    )
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E3-62' 'Invalid sponsor forms' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'GET' 'Sponsor' 'GetSponsorById' "eventId=$evA&id=$soAcme" $null $adminToken
    $names = @($r.Data.PSObject.Properties | ForEach-Object { $_.Name })
    $want = 'id', 'logoFileName', 'name', 'sponsorshipType', 'donationType', 'amount', 'itemName', 'itemCount'
    Add-Case 'E3-63' 'View a sponsor: the fields the frontend reads' "200; $($want -join ', ')" "$($r.Status) $($names -join ', ') amount=$($r.Data.amount)" ($r.Status -eq 200 -and @($want | Where-Object { $names -notcontains $_ }).Count -eq 0 -and $r.Data.amount -eq 1500.5 -and $r.Data.sponsorshipType -eq 1)
    $r = Invoke-Api 'PUT' 'Sponsor' 'UpdateSponsor' "eventId=$evA&id=$soAcme" (Sponsor-InKind 'Acme Ltd' 'Tables' 3 1) $adminToken
    $row = Get-Scalar "SELECT Name + '|' + ISNULL(CAST(Amount AS varchar(20)), 'null') + '|' + ItemName + '|' + CAST(ItemCount AS varchar(12)) + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.Sponsor WHERE Id = $soAcme"
    Add-Case 'E3-64' 'Update a sponsor from amount to in-kind: the amount is cleared' "200 Updated successfully.; Acme Ltd|null|Tables|3|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 200 -and $r.Message -eq 'Updated successfully.' -and $row -eq "Acme Ltd|null|Tables|3|$adminId")
    $r = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $adminToken
    $order = @($r.Data.items | ForEach-Object { $_.name }) -join ','
    Add-Case 'E3-65' 'Sponsor list: header and name order' "200; $prefix A; Acme,Acme Ltd,Zenith; total 3" "$($r.Status) $($r.Data.eventName) $order total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $order -eq 'Acme,Acme Ltd,Zenith' -and $r.Data.totalCount -eq 3)
    $r = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA&sortBy=sponsorshipType" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA&sortDescending=true" $null $adminToken
    $o1 = @($r.Data.items | ForEach-Object { "$($_.sponsorshipType)$($_.name)" }) -join ','; $o2s = @($r2.Data.items | ForEach-Object { $_.name }) -join ','
    Add-Case 'E3-66' 'Sponsor list: by type of sponsorship (Title first), and name descending' '1Acme Ltd,2Acme,2Zenith / Zenith,Acme Ltd,Acme' "$o1 / $o2s" ($o1 -eq '1Acme Ltd,2Acme,2Zenith' -and $o2s -eq 'Zenith,Acme Ltd,Acme')
    $r = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA&search=Zen" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA&pageSize=1&pageNumber=3" $null $adminToken
    Add-Case 'E3-67' 'Sponsor list: prefix search and paging' 'Zenith / page 3 of 3: Zenith' "$(@($r.Data.items | ForEach-Object { $_.name }) -join ',') / $($r2.Data.items[0].name) pages=$($r2.Data.totalPages)" (@($r.Data.items).Count -eq 1 -and $r.Data.items[0].name -eq 'Zenith' -and $r2.Data.items[0].name -eq 'Zenith' -and $r2.Data.totalPages -eq 3)
    $cross = @(
        @('list', (Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $admin2Token)), @('get', (Invoke-Api 'GET' 'Sponsor' 'GetSponsorById' "eventId=$evA&id=$soAcme" $null $admin2Token)),
        @('update', (Invoke-Api 'PUT' 'Sponsor' 'UpdateSponsor' "eventId=$evA&id=$soAcme" (Sponsor-Amount 'Hacked' 1) $admin2Token)), @('delete', (Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsor' "eventId=$evA&id=$soAcme" $null $admin2Token)),
        @('add', (Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" (Sponsor-Amount 'Cross' 1) $admin2Token))
    )
    $crossStatus = Statuses $cross
    $still = Get-Scalar "SELECT Name + '|' + CAST(IsDeleted AS varchar(1)) FROM Event.Sponsor WHERE Id = $soAcme"
    Add-Case 'E3-68' 'Another parish: list, view, update, delete, add on the event' "all 404; the sponsor unchanged (Acme Ltd|0)" "$($crossStatus -join ' ') $still" (@($crossStatus | Where-Object { $_ -notlike '*=404' }).Count -eq 0 -and $still -eq 'Acme Ltd|0')
    $r = Upload-Logo 'Sponsor' 'UploadSponsorLogo' $evA $soZenith 'z.png' $png $adminToken
    $slogo = Get-Scalar "SELECT LogoFileName FROM Event.Sponsor WHERE Id = $soZenith"
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorLogo' "eventId=$evA&id=$soZenith" $null $adminToken
    Add-Case 'E3-69' 'Sponsor logo: upload under Events/Sponsors and serve it' '200; server name on disk; 200 image/png same bytes' "$($r.Status) $slogo disk=$(File-Exists 'Events/Sponsors' $slogo) get=$($r2.Status) $($r2.ContentType)" ($r.Status -eq 200 -and $slogo -match '^[0-9a-f]{32}\.png$' -and ($DocBasePath -eq '' -or (File-Exists 'Events/Sponsors' $slogo)) -and $r2.Status -eq 200 -and [Convert]::ToBase64String($r2.Bytes) -eq [Convert]::ToBase64String($png))
    $r = Upload-Logo 'Sponsor' 'UploadSponsorLogo' $evA $soZenith 'z.jpeg' $jpg $adminToken
    $slogo2 = Get-Scalar "SELECT LogoFileName FROM Event.Sponsor WHERE Id = $soZenith"
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorLogo' "eventId=$evA&id=$soZenith" $null $admin2Token
    $r3 = Upload-Logo 'Sponsor' 'UploadSponsorLogo' $evA $soZenith 'z.bmp' $png $adminToken
    Add-Case 'E3-70' 'Sponsor logo: replace removes the old file; another parish 404; wrong type 400' "200 old gone; 404; 400" "$($r.Status) old=$(File-Exists 'Events/Sponsors' $slogo) $($r2.Status) $($r3.Status)" ($r.Status -eq 200 -and $slogo2 -like '*.jpeg' -and -not (File-Exists 'Events/Sponsors' $slogo) -and $r2.Status -eq 404 -and $r3.Status -eq 400)
    $r = Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsorLogo' "eventId=$evA&id=$soZenith" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorLogo' "eventId=$evA&id=$soZenith" $null $adminToken
    Add-Case 'E3-71' 'Remove the sponsor logo' '200 Deleted successfully.; file gone; then 404' "$($r.Status) $($r.Message) file=$(File-Exists 'Events/Sponsors' $slogo2) $($r2.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and -not (File-Exists 'Events/Sponsors' $slogo2) -and $r2.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsor' "eventId=$evA&id=$soChairs" $null $adminToken
    $flag = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM Event.Sponsor WHERE Id = $soChairs"
    $r2 = Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsor' "eventId=$evA&id=$soChairs" $null $adminToken
    $r3 = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $adminToken
    Add-Case 'E3-72' 'Delete a sponsor: soft, a second delete is not found, gone from the list' '200; IsDeleted 1; 404; total 2' "$($r.Status) flag=$flag $($r2.Status) total=$($r3.Data.totalCount)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $flag -eq '1' -and $r2.Status -eq 404 -and $r3.Data.totalCount -eq 2)
    #endregion

    #region Photo gallery
    $galleryBefore = Files-OnDisk 'Events/Gallery'
    $r = Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $adminToken
    Add-Case 'E3-80' 'Gallery of a new event: empty page with the header' "200; $prefix A; total 0" "$($r.Status) $($r.Data.eventName) total=$($r.Data.totalCount) module=$($r.Data.isModuleEnabled)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.totalCount -eq 0 -and $r.Data.isModuleEnabled -eq $true)
    $r = Upload-Photos $evA @(@{ Name = '../../evil.PNG'; Bytes = $png }, @{ Name = 'b.jpg'; Bytes = $jpg }) $adminToken
    $photoIds = @($r.Data | ForEach-Object { [int]$_ })
    $stored = @(Invoke-Sql "SELECT FileName FROM Event.EventPhoto WHERE EventId = $evA ORDER BY Id" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    Add-Case 'E3-81' 'Upload two photos: ids returned, server names, files under Events/Gallery' '201 Saved successfully.; 2 ids; 32 hex + .png / .jpg; 2 files' "$($r.Status) $($r.Message) ids=$($photoIds -join ',') $($stored -join ',') disk=$((Files-OnDisk 'Events/Gallery') - $galleryBefore)" ($r.Status -eq 201 -and $r.Message -eq 'Saved successfully.' -and $photoIds.Count -eq 2 -and @($stored | Where-Object { $_ -notmatch '^[0-9a-f]{32}\.(png|jpg)$' }).Count -eq 0 -and ($DocBasePath -eq '' -or ((Files-OnDisk 'Events/Gallery') - $galleryBefore) -eq 2))
    $r = Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA&sortBy=createdAt&sortDescending=false" $null $adminToken
    $names = @($r.Data.items[0].PSObject.Properties | ForEach-Object { $_.Name })
    Add-Case 'E3-82' 'Gallery list: newest first by default, oldest first on request; fields id, fileName, createdAt' "$($photoIds[1]),$($photoIds[0]) / $($photoIds[0]),$($photoIds[1])" "$(@($r.Data.items | ForEach-Object { $_.id }) -join ',') / $(@($r2.Data.items | ForEach-Object { $_.id }) -join ',') $($names -join ',')" ((@($r.Data.items | ForEach-Object { $_.id }) -join ',') -eq "$($photoIds[1]),$($photoIds[0])" -and (@($r2.Data.items | ForEach-Object { $_.id }) -join ',') -eq "$($photoIds[0]),$($photoIds[1])" -and $names -contains 'fileName' -and $names -contains 'createdAt')
    $r = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evA&id=$($photoIds[0])" $null $adminToken
    $r2 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evA&id=$($photoIds[1])" $null $adminToken
    Add-Case 'E3-83' 'Serve the photos through the authenticated action' '200 image/png same bytes; 200 image/jpeg' "$($r.Status) $($r.ContentType) $($r2.Status) $($r2.ContentType)" ($r.Status -eq 200 -and $r.ContentType -eq 'image/png' -and [Convert]::ToBase64String($r.Bytes) -eq [Convert]::ToBase64String($png) -and $r2.Status -eq 200 -and $r2.ContentType -eq 'image/jpeg')
    $r = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evA&id=$($photoIds[0])" $null $admin2Token
    $r2 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evB&id=$($photoIds[0])" $null $adminToken
    $r3 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $admin2Token
    Add-Case 'E3-84' 'Another parish, or another event, asks for a photo or the list' '404, 404, 404' "$($r.Status) $($r2.Status) $($r3.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404 -and $r3.Status -eq 404)
    $rowsBefore = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"; $diskBefore = Files-OnDisk 'Events/Gallery'
    $five = New-ImageBytes 'png' (5 * 1024 * 1024 + 1); $fourHalf = New-ImageBytes 'png' (4 * 1024 * 1024 + 512 * 1024); $fiveExact = New-ImageBytes 'png' (5 * 1024 * 1024)
    $badStatus = @(
        "gif=$((Upload-Photos $evA @(@{ Name = 'a.gif'; Bytes = [byte[]](0x47, 0x49, 0x46, 0x38, 0x39, 0x61) }) $adminToken).Status)",
        "fake=$((Upload-Photos $evA @(@{ Name = 'a.png'; Bytes = [Text.Encoding]::UTF8.GetBytes('<html>x</html>') }) $adminToken).Status)",
        "png-as-jpg=$((Upload-Photos $evA @(@{ Name = 'a.jpg'; Bytes = $png }) $adminToken).Status)",
        "over-5MB=$((Upload-Photos $evA @(@{ Name = 'big.png'; Bytes = $five }) $adminToken).Status)",
        "over-9MB-together=$((Upload-Photos $evA @(@{ Name = 'a.png'; Bytes = $fiveExact }, @{ Name = 'b.png'; Bytes = $fourHalf }) $adminToken).Status)",
        "eleven=$((Upload-Photos $evA @(1..11 | ForEach-Object { @{ Name = "$_.png"; Bytes = $png } }) $adminToken).Status)",
        "long-name=$((Upload-Photos $evA @(@{ Name = ('n' * 97) + '.png'; Bytes = $png }) $adminToken).Status)",
        "none=$((Invoke-Api 'POST' 'PhotoGallery' 'UploadPhotos' "eventId=$evA" $null $adminToken (New-Multipart @(@{ Part = 'other'; Name = 'x.png'; Bytes = $png }))).Status)"
    )
    $rowsAfter = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"; $diskAfter = Files-OnDisk 'Events/Gallery'
    Add-Case 'E3-85' 'Refused uploads: gif, fake signature, wrong extension, over 5 MB, over 9 MB together, 11 files, long name, no file; nothing stored' "all 400; rows $rowsBefore and files unchanged" "$($badStatus -join ' ') rows=$rowsAfter files=$diskAfter/$diskBefore" (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $rowsAfter -eq $rowsBefore -and $diskAfter -eq $diskBefore)
    $r = Upload-Photos $evA @(@{ Name = 'exact.png'; Bytes = $fiveExact }) $adminToken
    $bigId = [int]@($r.Data)[0]
    Add-Case 'E3-86' 'A photo of exactly 5 MB is accepted' '201' "$($r.Status)" ($r.Status -eq 201)
    Invoke-Sql "INSERT INTO Event.EventPhoto (EventId, FileName, CreatedBy) SELECT TOP (197) $evA, N'filler.jpg', $adminId FROM sys.all_objects;" | Out-Null
    $count200 = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"
    $r = Upload-Photos $evA @(@{ Name = 'one-too-many.png'; Bytes = $png }) $adminToken
    $countAfter = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"
    Add-Case 'E3-87' 'The 201st photo of an event (-8)' '422 An event can have at most 200 photos.; still 200 rows' "$($r.Status) $($r.Message) rows=$count200/$countAfter" ($count200 -eq '200' -and $r.Status -eq 422 -and $r.Message -eq 'An event can have at most 200 photos.' -and $countAfter -eq '200')
    Invoke-Sql "DELETE FROM Event.EventPhoto WHERE EventId = $evA AND FileName = N'filler.jpg';" | Out-Null
    $r = Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[0])" $null $admin2Token
    Add-Case 'E3-88' 'Another parish deletes a photo' '404' "$($r.Status)" ($r.Status -eq 404)
    $file0 = $stored[0]
    $r = Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[0])" $null $adminToken
    $left = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE Id = $($photoIds[0])"
    $r2 = Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[0])" $null $adminToken
    $r3 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evA&id=$($photoIds[0])" $null $adminToken
    Add-Case 'E3-89' 'Delete a photo: the row and the file go; again 404; reading it 404' '200 Deleted successfully.; 0 rows; file gone; 404; 404' "$($r.Status) $($r.Message) rows=$left file=$(File-Exists 'Events/Gallery' $file0) $($r2.Status) $($r3.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted successfully.' -and $left -eq '0' -and -not (File-Exists 'Events/Gallery' $file0) -and $r2.Status -eq 404 -and $r3.Status -eq 404)
    #endregion

    #region Module switches (Event Settings): writes refused when a module is off, reads allowed
    $r = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evA" (Settings-Body $false) $adminToken
    $writes = @(
        @('speaker add', (Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Off' 'Module' "off.$tag@example.org") $adminToken)),
        @('speaker delete', (Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spAnn" $null $adminToken)),
        @('speaker logo', (Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'l.png' $png $adminToken)),
        @('sponsor update', (Invoke-Api 'PUT' 'Sponsor' 'UpdateSponsor' "eventId=$evA&id=$soZenith" (Sponsor-Amount 'Zenith' 5) $adminToken)),
        @('photo upload', (Upload-Photos $evA @(@{ Name = 'p.png'; Bytes = $png }) $adminToken)),
        @('photo delete', (Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[1])" $null $adminToken))
    )
    $msgs = @($writes | ForEach-Object { $_[1].Message } | Select-Object -Unique)
    Add-Case 'E3-90' 'Modules switched off: every write of the three features is refused (-9)' "settings 200; all 409 with the module message" "settings=$($r.Status) $((Statuses $writes) -join ' ') | $($msgs -join ' | ')" ($r.Status -eq 200 -and @((Statuses $writes) | Where-Object { $_ -notlike '*=409' }).Count -eq 0 -and $msgs -contains 'The speakers module is switched off for this event.' -and $msgs -contains 'The sponsors module is switched off for this event.' -and $msgs -contains 'The photo gallery module is switched off for this event.')
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $adminToken
    $r3 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $adminToken
    Add-Case 'E3-91' 'Modules switched off: the lists still read and say the module is off' '200 x3, isModuleEnabled false x3' "$($r.Status) $($r.Data.isModuleEnabled) $($r2.Status) $($r2.Data.isModuleEnabled) $($r3.Status) $($r3.Data.isModuleEnabled)" ($r.Status -eq 200 -and $r.Data.isModuleEnabled -eq $false -and $r2.Status -eq 200 -and $r2.Data.isModuleEnabled -eq $false -and $r3.Status -eq 200 -and $r3.Data.isModuleEnabled -eq $false)
    $r = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evA" (Settings-Body $true) $adminToken
    $r2 = Invoke-Api 'PUT' 'Sponsor' 'UpdateSponsor' "eventId=$evA&id=$soZenith" (Sponsor-Amount 'Zenith' 300 2) $adminToken
    Add-Case 'E3-92' 'Modules switched on again: writes work' '200 and 200' "$($r.Status) $($r2.Status)" ($r.Status -eq 200 -and $r2.Status -eq 200)
    #endregion

    #region Completed event locks every write; reads stay allowed; reopen
    $r = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evB" (Sponsor-Amount 'Before Lock' 50) $adminToken
    $soB = [int]$r.Data
    $r = Upload-Photos $evB @(@{ Name = 'b.png'; Bytes = $png }) $adminToken
    $phB = [int]@($r.Data)[0]
    Invoke-Sql "UPDATE dbo.Event SET StartsAtUtc = DATEADD(HOUR, -2, SYSUTCDATETIME()), EndsAtUtc = DATEADD(HOUR, 2, SYSUTCDATETIME()) WHERE Id = $evB;" | Out-Null
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $completedId } $adminToken
    Add-Case 'E3-93' 'Fixture: event B (with a speaker, a sponsor and a photo) is Completed' '200' "$($r.Status) $($r.Message) sponsor=$soB photo=$phB" ($r.Status -eq 200 -and $soB -gt 0 -and $phB -gt 0)
    $writes = @(
        @('speaker add', (Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evB" (Speaker-Body 'Late' 'Speaker' "late.$tag@example.org") $adminToken)),
        @('speaker update', (Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evB&id=$spAnnB" (Speaker-Body 'Ann' 'Changed' "ann.$tag@example.org") $adminToken)),
        @('speaker delete', (Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evB&id=$spAnnB" $null $adminToken)),
        @('speaker logo', (Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evB $spAnnB 'l.png' $png $adminToken)),
        @('speaker logo delete', (Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeakerLogo' "eventId=$evB&id=$spAnnB" $null $adminToken)),
        @('sponsor add', (Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evB" (Sponsor-Amount 'Late' 1) $adminToken)),
        @('sponsor delete', (Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsor' "eventId=$evB&id=$soB" $null $adminToken)),
        @('photo upload', (Upload-Photos $evB @(@{ Name = 'late.png'; Bytes = $png }) $adminToken)),
        @('photo delete', (Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evB&id=$phB" $null $adminToken))
    )
    $msgs = @($writes | ForEach-Object { $_[1].Message } | Select-Object -Unique)
    Add-Case 'E3-94' 'Completed event: every write of the three features is refused (-6)' 'all 409 This event is completed and cannot be changed.' "$((Statuses $writes) -join ' ') | $($msgs -join ' | ')" (@((Statuses $writes) | Where-Object { $_ -notlike '*=409' }).Count -eq 0 -and $msgs.Count -eq 1 -and $msgs[0] -eq 'This event is completed and cannot be changed.')
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evB" $null $adminToken
    $r2 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evB&id=$phB" $null $adminToken
    $r3 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorById' "eventId=$evB&id=$soB" $null $adminToken
    Add-Case 'E3-95' 'Completed event: reads still work and the header says Completed' '200 isCompleted true; 200; 200' "$($r.Status) $($r.Data.isCompleted) $($r2.Status) $($r3.Status)" ($r.Status -eq 200 -and $r.Data.isCompleted -eq $true -and $r2.Status -eq 200 -and $r3.Status -eq 200)
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $plannedId } $adminToken
    $r2 = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evB" (Sponsor-Amount 'After Reopen' 10) $adminToken
    Add-Case 'E3-96' 'Reopened event: writes work again' '200 and 201' "$($r.Status) $($r2.Status)" ($r.Status -eq 200 -and $r2.Status -eq 201)
    #endregion

    #region Rights: staff has Speakers Read Only, Sponsors Deny, Photo Gallery Read Only
    $reads = @(
        @('list', (Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $staffToken)), @('view', (Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$spAnn" $null $staffToken)),
        @('users', (Invoke-Api 'GET' 'Speaker' 'GetExistingUsers' "eventId=$evA" $null $staffToken)), @('logo', (Invoke-Api 'GET' 'Speaker' 'GetSpeakerLogo' "eventId=$evA&id=$spStaff" $null $staffToken))
    )
    Add-Case 'E3-100' 'Read Only on Speakers: the four reads' 'all 200' ((Statuses $reads) -join ' ') (@((Statuses $reads) | Where-Object { $_ -notlike '*=200' }).Count -eq 0)
    $writes = @(
        @('save', (Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Ro' 'User' "ro.$tag@example.org") $staffToken)),
        @('update', (Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=$spAnn" (Speaker-Body 'Ro' 'User' "ann.$tag@example.org") $staffToken)),
        @('delete', (Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spAnn" $null $staffToken)),
        @('logo upload', (Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'l.png' $png $staffToken)),
        @('logo delete', (Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeakerLogo' "eventId=$evA&id=$spStaff" $null $staffToken))
    )
    Add-Case 'E3-101' 'Read Only on Speakers: every write is refused' 'all 403' ((Statuses $writes) -join ' ') (@((Statuses $writes) | Where-Object { $_ -notlike '*=403' }).Count -eq 0)
    $sp = @(
        @('list', (Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $staffToken)), @('view', (Invoke-Api 'GET' 'Sponsor' 'GetSponsorById' "eventId=$evA&id=$soZenith" $null $staffToken)),
        @('save', (Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" (Sponsor-Amount 'Deny' 1) $staffToken))
    )
    Add-Case 'E3-102' 'Deny on Sponsors: reads and writes refused' 'all 403' ((Statuses $sp) -join ' ') (@((Statuses $sp) | Where-Object { $_ -notlike '*=403' }).Count -eq 0)
    $ph = @(
        @('list', (Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $staffToken)), @('photo', (Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evA&id=$($photoIds[1])" $null $staffToken)),
        @('upload', (Upload-Photos $evA @(@{ Name = 'ro.png'; Bytes = $png }) $staffToken)), @('delete', (Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[1])" $null $staffToken))
    )
    $phs = Statuses $ph
    Add-Case 'E3-103' 'Read Only on Photo Gallery: list and photo allowed, upload and delete refused' 'list=200 photo=200 upload=403 delete=403' ($phs -join ' ') (($phs -join ' ') -eq 'list=200 photo=200 upload=403 delete=403')
    $state = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.Speaker WHERE EventId = $evA AND IsDeleted = 0) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA) AS varchar(5)) + '|' + (SELECT ISNULL(LogoFileName, 'null') FROM Event.Speaker WHERE Id = $spStaff) + '|' + (SELECT FirstName FROM Event.Speaker WHERE Id = $spAnn)"
    Add-Case 'E3-104' 'The refused writes changed nothing' '3 live speakers, 2 photos (b.jpg and the 5 MB one), the staff logo kept, Ann unchanged' $state ($state -match '^3\|2\|[0-9a-f]{32}\.png\|Ann$')
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ firstName = 'Body'; lastName = 'Fields'; email = "body.$tag@example.org"; parishId = $parish2Id; createdBy = $admin2Id; eventId = $evD } $adminToken
    $row = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Speaker WHERE Id = $([int]$r.Data)"
    Add-Case 'E3-105' 'A parish, an event or a creator in the body is ignored' "201; event $evA, created by $adminId" "$($r.Status) $row" ($r.Status -eq 201 -and $row -eq "$evA|$adminId")
    #endregion

    #region An event with content can still be deleted (decision P3-13)
    Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evC" (Speaker-Body 'On' 'Deleted' "c.$tag@example.org") $adminToken | Out-Null
    Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evC" (Sponsor-Amount 'On Deleted' 5) $adminToken | Out-Null
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evC" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evC" $null $adminToken
    Add-Case 'E3-106' 'Delete an event that has a speaker and a sponsor; its lists are then not found' '200 and 404' "$($r.Status) $($r2.Status)" ($r.Status -eq 200 -and $r2.Status -eq 404)
    #endregion
}
finally
{
    #region Cleanup
    $cleanup = @"
DECLARE @p TABLE (Id int); INSERT @p SELECT Id FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b');
DECLARE @e TABLE (Id int); INSERT @e SELECT Id FROM dbo.Event WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.EventPhoto WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.Sponsor WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.Speaker WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.EventImage WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.EventSetting WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM Event.EventDetail WHERE EventId IN (SELECT Id FROM @e);
DELETE FROM dbo.Event WHERE Id IN (SELECT Id FROM @e);
DELETE FROM Event.SupportData WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.SupportDataSeed WHERE ParishId IN (SELECT Id FROM @p);
DELETE FROM Event.ModuleRight WHERE ParishId IN (SELECT Id FROM @p);
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Code IN (N'$tag', N'${tag}b');
DELETE ur FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE u.Email LIKE N'$tag.%$domain';
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b');
DELETE FROM dbo.Diocese WHERE Name = N'E2E Diocese $tag';
SELECT CAST((SELECT COUNT(*) FROM dbo.Parish WHERE Code IN (N'$tag', N'${tag}b')) + (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Event WHERE ParishId NOT IN (SELECT Id FROM dbo.Parish)) + (SELECT COUNT(*) FROM Event.Speaker WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Sponsor WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'E3-199' 'Cleanup: the test parishes, accounts, events, speakers, sponsors and photos are removed' '0 rows left' "$left rows left" ($left -eq '0')
    # The uploaded files: the test rows are gone, so the files this run created are removed here (only those this run created)
    if ($DocBasePath -and (Test-Path $DocBasePath))
    {
        $created = @(Get-ChildItem $DocBasePath -Recurse -File)
        if ($filesBefore -ge 0 -and $created.Count -gt $filesBefore)
        {
            $created | Sort-Object LastWriteTime -Descending | Select-Object -First ($created.Count - $filesBefore) | Remove-Item -Force
        }
        Add-Case 'E3-198' 'Cleanup: the files this run uploaded are removed' "$filesBefore files like before" "$(Files-OnDisk) files" ((Files-OnDisk) -eq $filesBefore)
    }
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

$results | Format-Table Id, Status, Case, Expected, Actual -AutoSize -Wrap | Out-String -Width 280
$failed = @($results | Where-Object { $_.Status -ne 'Pass' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed)    Failed: $failed"
if ($failed -gt 0) { exit 1 }
