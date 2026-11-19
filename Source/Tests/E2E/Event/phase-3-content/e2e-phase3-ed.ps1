# End-to-end checks of Event phase 3 (content: speakers, sponsors, photo gallery) against the Event API running on the legacy database optionccom_ed
# (script 108_Event_Content_LegacyED.sql over 107). Ported from e2e-phase3.ps1 (the parish-keyed scratch schema), which must not be run against optionccom_ed.
# Usage (the Event API must be running; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase3-ed.ps1 [-BaseUrl https://localhost:5085] [-DocBasePath <the Doc_BasePath folder of the running API>]
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD
# environment variable of this process. Nothing secret is printed or written. DDL is never run: only SELECT, INSERT, DELETE and UPDATE of fixture rows.
# The script creates two fictional organisations (current EMS licence), fictional accounts (e-mail ending @e2e.catholicconnect.local, random passwords), their
# lookup rows and four events, runs the cases, and removes everything it created in the finally block (rows by this run's tag, uploaded files by the names this
# run read from its own rows). dbo.UserDetails is only inserted into and deleted from (the SSO update triggers are never fired).
# Uploads are tiny fictional PNG/JPEG bytes (a few dozen bytes) written by the API under its ApplicationFilePath:Doc_BasePath; the cases delete them through the API.
param([string]$BaseUrl = 'https://localhost:5085', [string]$DocBasePath = '')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
Add-Type -TypeDefinition @'
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
public static class LocalCert
{
    public static bool Accept(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors)
    {
        HttpWebRequest request = sender as HttpWebRequest;
        return errors == SslPolicyErrors.None || (request != null && request.RequestUri.IsLoopback);
    }
    public static RemoteCertificateValidationCallback Callback = Accept;
}
'@
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
[Net.ServicePointManager]::ServerCertificateValidationCallback = [LocalCert]::Callback

$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
if (-not $DocBasePath) { $DocBasePath = $settings.ApplicationFilePath.Doc_BasePath }
$parts = @{}
foreach ($pair in (Get-EventConnectionString $repo).Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$Server = $parts['server']; $Database = $parts['database']; $SqlUser = $parts['user id']; $env:SQLCMDPASSWORD = $parts['password']

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $Server -U $SqlUser -d $Database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}
function Get-Scalar([string]$query) { return (Invoke-Sql $query | Select-Object -Last 1).Trim() }

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
function Add-Case([string]$id, [string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
function Add-NA([string]$id, [string]$case, [string]$reason)
{
    $results.Add([pscustomobject]@{ Id = $id; Status = 'N/A'; Case = $case; Expected = '-'; Actual = $reason })
}

$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(120)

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
    try { $response = $http.SendAsync($request).GetAwaiter().GetResult() }
    catch { return [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "transport error on $method $controller/${action}: $($_.Exception.InnerException.Message) $($_.Exception.Message)"; Data = $null; Bytes = [byte[]]@(); ContentType = '' } }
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

# Bytes that start with the PNG or JPEG signature; the rest is a small pattern (tiny files only)
function New-ImageBytes([string]$kind, [int]$size = 64)
{
    $head = if ($kind -eq 'png') { [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) } else { [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10) }
    $bytes = New-Object byte[] $size
    [Array]::Copy($head, $bytes, [Math]::Min($head.Length, $size))
    for ($i = $head.Length; $i -lt $size; $i++) { $bytes[$i] = [byte]($i % 251) }
    return , $bytes
}

# A large image body made in memory only (valid signature first, zero bytes after it); used for the size-limit cases, never written to a temp file
function New-BigImageBytes([string]$kind, [int]$size)
{
    $head = if ($kind -eq 'png') { [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) } else { [byte[]](0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10) }
    $bytes = New-Object byte[] $size
    [Array]::Copy($head, $bytes, $head.Length)
    return , $bytes
}
function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
# A bearer token signed like the Event JwtTokenGenerator signs it (HS256, ASCII key, issuer, audience, claims UserId, UserName, Email, FirstName, LastName, RoleId, DioceseId, ParishId);
# the key is read from the Development settings into a variable and is never printed or written
function New-ForgedToken([int]$userId, [string]$email, [int]$roleId, [int]$orgId)
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $header = [ordered]@{ alg = 'HS256'; typ = 'JWT' }
    $payload = [ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now - 60; iat = $now - 60; exp = $now + 1800; iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience }
    $signingInput = (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($header | ConvertTo-Json -Compress)))) + '.' + (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($payload | ConvertTo-Json -Compress))))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256(, [Text.Encoding]::ASCII.GetBytes($settings.JWTSetting.SecurityKey))
    return $signingInput + '.' + (ConvertTo-Base64Url ($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($signingInput))))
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
function Speaker-Body($first, $last, $email) { return @{ userId = $null; firstName = $first; lastName = $last; email = $email; jobTitle = 'Speaker'; organization = 'E2E Org'; profile = 'A profile.' } }
function Sponsor-Amount($name, [decimal]$amount, [int]$type = 1) { return @{ name = $name; sponsorshipType = $type; donationType = 1; amount = $amount; itemName = $null; itemCount = $null } }
function Sponsor-InKind($name, $item, $count, [int]$type = 2) { return @{ name = $name; sponsorshipType = $type; donationType = 2; amount = $null; itemName = $item; itemCount = $count } }
function Files-OnDisk([string]$folder = '') { $path = if ($folder) { Join-Path $DocBasePath $folder } else { $DocBasePath }; if (Test-Path $path) { return @(Get-ChildItem $path -Recurse -File).Count } else { return 0 } }
function File-Exists([string]$folder, [string]$name) { if (-not $name) { return $false }; return (Test-Path (Join-Path (Join-Path $DocBasePath $folder) $name)) }
function Statuses($list) { return ($list | ForEach-Object { "$($_[0])=$($_[1].Status)" }) }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2E$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passStaff = New-Password
$mail = @{ admin = "$tag.admin$domain"; staff = "$tag.staff$domain"; off = "$tag.off$domain"; admin2 = "$tag.adminb$domain"; deny3 = "$tag.denythree$domain"; deny1 = "$tag.denyone$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org $tag %'"
$evSel = "SELECT Id FROM dbo.Event WHERE OrgId IN ($orgSel)"
$filesBefore = Files-OnDisk
$galleryBefore0 = Files-OnDisk 'Events/Gallery'; $speakersBefore0 = Files-OnDisk 'Events/Speakers'; $sponsorsBefore0 = Files-OnDisk 'Events/Sponsors'
$png = New-ImageBytes 'png'; $jpg = New-ImageBytes 'jpg'
$orgA = 0; $orgB = 0

try
{
    #region Pre-flight (read only): the objects the API needs exist on optionccom_ed and are the ED version
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'Event.Speaker'), (N'Event.Sponsor'), (N'Event.EventPhoto'), (N'Event.usp_Speaker_Manage'), (N'Event.usp_Sponsor_Manage'), (N'Event.usp_EventPhoto_Manage'), (N'Event.fn_EventIsCompleted'), (N'Event.EventSetting'), (N'Event.SupportData'), (N'dbo.Event')) AS v(n) WHERE OBJECT_ID(n) IS NULL" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (script 107 / 108 not applied): $($missing -join ', ')" }
    $edVersion = Get-Scalar "SELECT CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Speaker_Manage')) LIKE N'%OrgId = @ParishId%' AND COL_LENGTH(N'dbo.Event', N'OrgId') IS NOT NULL THEN 1 ELSE 0 END"
    if ($edVersion -ne '1') { throw 'STOP: Event.usp_Speaker_Manage is not the optionccom_ed version (script 108).' }
    #endregion

    #region Setup: two organisations, accounts, lookup rows, four events (SQL, as script 107 defines dbo.Event)
    $setup = @"
DECLARE @pm varbinary(512), @po varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @po OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Manager',  '$($mail.admin)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'Staff',    '$($mail.staff)',  @po, GETDATE(), 0, 0, 0, 0),
 (@A, 0, 'E2E', 'Inactive', '$($mail.off)',    @po, GETDATE(), 0, 0, 0, 1),
 (@B, 0, 'E2E', 'ManagerB', '$($mail.admin2)', @pm, GETDATE(), 0, 1, 2, 0);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) VALUES
 (@A, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@A, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1),
 (@B, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@B, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1);
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @MB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin2)');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey IS NULL), @XA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey = 1);
DECLARE @LB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 1), @CB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 2), @PB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @S1 datetime2(0) = DATEADD(day, 3, CAST(SYSUTCDATETIME() AS datetime2(0))), @S2 datetime2(0) = DATEADD(day, 5, CAST(SYSUTCDATETIME() AS datetime2(0)));
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy) VALUES
 (@A, '$prefix A', 'An e2e event.', 0, @S1, DATEADD(hour, 2, @S1), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA),
 (@A, '$prefix B', 'An e2e event.', 0, @S1, DATEADD(hour, 2, @S1), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA),
 (@A, '$prefix C', 'An e2e event.', 0, @S2, DATEADD(hour, 2, @S2), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA),
 (@B, '$prefix D', 'An e2e event.', 0, @S1, DATEADD(hour, 2, @S1), 'UTC', @LB, @CB, NULL, @PB, @MB, @MB);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, CreatedBy) SELECT Id, 25, CoordinatorUserId FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId IN (@A, @B);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12)) + '|' + CAST(@MA AS varchar(12)) + '|' + CAST(@MB AS varchar(12)) + '|' + CAST(@XA AS varchar(12)) + '|' + CAST(@PA AS varchar(12))
 + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix A') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix B') AS varchar(12))
 + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix C') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix D') AS varchar(12))
 + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.staff)') AS varchar(12)) + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.off)') AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $adminId = [int]$ids[2]; $admin2Id = [int]$ids[3]; $completedStatus = [int]$ids[4]; $plannedStatus = [int]$ids[5]
    $evA = [int]$ids[6]; $evB = [int]$ids[7]; $evC = [int]$ids[8]; $evD = [int]$ids[9]; $staffId = [int]$ids[10]; $inactiveId = [int]$ids[11]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    Add-Case 'E3-00' 'Setup: two organisations, two organiser sign-ins, four events (SQL)' 'two tokens, four event ids' "admin=$([bool]$adminToken) adminB=$([bool]$admin2Token) org=$orgA,$orgB events=$evA,$evB,$evC,$evD" ($adminToken -and $admin2Token -and $evA -gt 0 -and $evB -gt 0 -and $evC -gt 0 -and $evD -gt 0)
    #endregion

    #region Anonymous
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

    #region Speakers: add, rules, view, update
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $adminToken
    Add-Case 'E3-10' 'Speakers of a new event: empty page with the event header' "200; eventName $prefix A, not completed, module on, total 0" "$($r.Status) $($r.Data.eventName) completed=$($r.Data.isCompleted) module=$($r.Data.isModuleEnabled) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.isCompleted -eq $false -and $r.Data.isModuleEnabled -eq $true -and $r.Data.totalCount -eq 0)
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body '  Ann ' 'Alpha' "ann.$tag@example.org") $adminToken
    $spAnn = [int]$r.Data
    Add-Case 'E3-11' 'Add a typed speaker' '201 Saved Successfully., new id' "$($r.Status) $($r.Message) id=$spAnn" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $spAnn -gt 0)
    $row = Get-Scalar "SELECT FirstName + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) + '|' + ISNULL(CAST(UserId AS varchar(12)), 'null') FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-12' 'The name is trimmed; CreatedBy is the signed-in user (legacy UserId); no user link' "Ann|$adminId|$evA|null" $row ($row -eq "Ann|$adminId|$evA|null")
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Dup' 'Dup' "ANN.$tag@EXAMPLE.ORG") $adminToken
    Add-Case 'E3-13' 'The same e-mail again, in another case (-1)' '409 A Speaker With This Email Or User Already Exists For This Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Speaker With This Email Or User Already Exists For This Event.')
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evB" (Speaker-Body 'Ann' 'Alpha' "ann.$tag@example.org") $adminToken
    $spAnnB = [int]$r.Data
    Add-Case 'E3-14' 'The same e-mail on another event of the organisation is allowed' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ userId = $staffId; firstName = 'Ignored'; lastName = 'Ignored'; email = 'ignored@example.org'; profile = 'Staff talk.' } $adminToken
    $spStaff = [int]$r.Data
    $row = Get-Scalar "SELECT FirstName + '|' + LastName + '|' + Email + '|' + CAST(UserId AS varchar(12)) FROM Event.Speaker WHERE Id = $spStaff"
    Add-Case 'E3-15' 'Add an existing user (legacy dbo.UserDetails): names and e-mail copied from the user, the typed ones ignored' "201; E2E|Staff|$($mail.staff)|$staffId" "$($r.Status) $row" ($r.Status -eq 201 -and $row -eq "E2E|Staff|$($mail.staff)|$staffId")
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ userId = $staffId } $adminToken
    Add-Case 'E3-16' 'The same user twice (-1)' '409' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Speaker With This Email Or User Already Exists For This Event.')
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ userId = $inactiveId } $adminToken
    Add-Case 'E3-17' 'A deleted user (IsDeleted = 1) (-3)' '422 The Selected User Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected User Is Not Valid.')
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ userId = $admin2Id } $adminToken
    Add-Case 'E3-18' 'A user of another organisation (-3)' '422' "$($r.Status)" ($r.Status -eq 422)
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
    Add-Case 'E3-21' 'Add a speaker to an event of another organisation' '404 No Record Found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No Record Found.')
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$spAnn" $null $adminToken
    $names = @($r.Data.PSObject.Properties | ForEach-Object { $_.Name })
    $want = 'id', 'logoFileName', 'userId', 'isExistingUser', 'firstName', 'lastName', 'email', 'jobTitle', 'organization', 'profile'
    Add-Case 'E3-22' 'View a speaker: the fields the frontend reads' "200; $($want -join ', ')" "$($r.Status) $($names -join ', ')" ($r.Status -eq 200 -and @($want | Where-Object { $names -notcontains $_ }).Count -eq 0 -and $r.Data.firstName -eq 'Ann' -and $r.Data.isExistingUser -eq $false)
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$spAnn" $null $admin2Token
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evB&id=$spAnn" $null $adminToken
    Add-Case 'E3-23' 'View a speaker from another organisation, or through another event' '404 and 404' "$($r.Status) $($r2.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404)
    $upd = Speaker-Body 'Ann' 'Alpha-Smith' "ann.$tag@example.org"; $upd.organization = 'New Org'
    $r = Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=$spAnn" $upd $adminToken
    $row = Get-Scalar "SELECT LastName + '|' + Organization + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-24' 'Update a speaker' "200 Updated Successfully.; Alpha-Smith|New Org|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $row -eq "Alpha-Smith|New Org|$adminId")
    $r = Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=$spAnn" (Speaker-Body 'Ann' 'Alpha' $mail.staff) $adminToken
    Add-Case 'E3-25' 'Update to the e-mail of another speaker of the event (-1)' '409' "$($r.Status)" ($r.Status -eq 409)
    $r = Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=$spAnn" (Speaker-Body 'Hacked' 'Name' "hack.$tag@example.org") $admin2Token
    $still = Get-Scalar "SELECT FirstName FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-26' 'Another organisation updates the speaker' '404 and the name is unchanged' "$($r.Status) $still" ($r.Status -eq 404 -and $still -eq 'Ann')
    $r = Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=999999999" (Speaker-Body 'Ann' 'Alpha' "nobody.$tag@example.org") $adminToken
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
    Add-Case 'E3-32' 'List: e-mail ascending' "ann, $tag (the staff address), sql" $order ($order -eq "ann,$tag,sql")
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&search=Sta" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&search=Smith" $null $adminToken
    Add-Case 'E3-33' 'List: prefix search on the first or last name (not inside a name)' 'Staff; nothing for Smith' "$(@($r.Data.items | ForEach-Object { $_.lastName }) -join ',') / $($r2.Data.totalCount)" (@($r.Data.items).Count -eq 1 -and $r.Data.items[0].lastName -eq 'Staff' -and $r2.Data.totalCount -eq 0)
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&pageSize=2&pageNumber=2" $null $adminToken
    Add-Case 'E3-34' 'List: page 2 of size 2' 'one row (Text), total 3, 2 pages' "$(@($r.Data.items).Count) $($r.Data.items[0].lastName) total=$($r.Data.totalCount) pages=$($r.Data.totalPages)" (@($r.Data.items).Count -eq 1 -and $r.Data.items[0].lastName -eq 'Text' -and $r.Data.totalCount -eq 3 -and $r.Data.totalPages -eq 2)
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $admin2Token
    Add-Case 'E3-35' 'List of an event of another organisation' '404 No Record Found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No Record Found.')
    $badStatus = @(@('eventId 0', 'eventId=0'), @('no event', ''), @('page size 0', "eventId=$evA&pageSize=0"), @('page size 101', "eventId=$evA&pageSize=101"), @('sort with symbols', "eventId=$evA&sortBy=name;drop")) | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'Speaker' 'GetSpeakers' $_[1] $null $adminToken).Status)" }
    Add-Case 'E3-36' 'Invalid list queries' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $r = Invoke-Api 'GET' 'Speaker' 'GetExistingUsers' "eventId=$evA" $null $adminToken
    $emails = @($r.Data.items | ForEach-Object { $_.email })
    $staffRow = @($r.Data.items | Where-Object { $_.email -eq $mail.staff })[0]
    $adminRow = @($r.Data.items | Where-Object { $_.email -eq $mail.admin })[0]
    Add-Case 'E3-37' 'Existing users: undeleted users of the organisation only, flagged when already a speaker' '200; manager (not a speaker), staff (speaker), total 2' "$($r.Status) $($emails -join ', ') staff=$($staffRow.isSpeaker) manager=$($adminRow.isSpeaker) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 2 -and $emails -notcontains $mail.off -and $emails -notcontains $mail.admin2 -and $staffRow.isSpeaker -eq $true -and $adminRow.isSpeaker -eq $false -and $null -ne $staffRow.name -and $staffRow.id -eq $staffId)
    $r = Invoke-Api 'GET' 'Speaker' 'GetExistingUsers' "eventId=$evA&search=Man&pageSize=1" $null $adminToken
    Add-Case 'E3-38' 'Existing users: prefix search and paging' 'one row, E2E Manager' "$($r.Status) $(@($r.Data.items).Count) $($r.Data.items[0].name)" ($r.Status -eq 200 -and @($r.Data.items).Count -eq 1 -and $r.Data.items[0].name -eq 'E2E Manager')
    #endregion

    #region Speaker logo
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakerLogo' "eventId=$evA&id=$spAnn" $null $adminToken
    Add-Case 'E3-40' 'A speaker without a logo' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn '../../evil.png' $png $adminToken
    $logo1 = Get-Scalar "SELECT LogoFileName FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-41' 'Upload a speaker logo: a server name, the file under Events/Speakers' '200 Saved Successfully.; 32 hex + .png; on disk' "$($r.Status) $($r.Message) $logo1 disk=$(File-Exists 'Events/Speakers' $logo1)" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.' -and $logo1 -match '^[0-9a-f]{32}\.png$' -and (File-Exists 'Events/Speakers' $logo1))
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakerLogo' "eventId=$evA&id=$spAnn" $null $adminToken
    Add-Case 'E3-42' 'Serve the speaker logo' '200 image/png, the same bytes' "$($r.Status) $($r.ContentType) $($r.Bytes.Length)" ($r.Status -eq 200 -and $r.ContentType -eq 'image/png' -and [Convert]::ToBase64String($r.Bytes) -eq [Convert]::ToBase64String($png))
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'logo.jpg' $jpg $adminToken
    $logo2 = Get-Scalar "SELECT LogoFileName FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-43' 'A new logo replaces the old one and the old file is removed' '200; new .jpg name; old file gone' "$($r.Status) $logo2 old=$(File-Exists 'Events/Speakers' $logo1)" ($r.Status -eq 200 -and $logo2 -ne $logo1 -and $logo2 -like '*.jpg' -and -not (File-Exists 'Events/Speakers' $logo1))
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA&search=Ann" $null $adminToken
    Add-Case 'E3-44' 'The list names the logo file' $logo2 "$($r.Data.items[0].logoFileName)" ($r.Data.items[0].logoFileName -eq $logo2)
    $badStatus = @(
        "bmp=$((Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'a.bmp' ([byte[]](0x42, 0x4D, 0x00, 0x00, 0x00, 0x00)) $adminToken).Status)",
        "fake=$((Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'a.png' ([Text.Encoding]::UTF8.GetBytes('<svg onload=alert(1)>')) $adminToken).Status)",
        "none=$((Invoke-Api 'POST' 'Speaker' 'UploadSpeakerLogo' "eventId=$evA&id=$spAnn" $null $adminToken (New-Multipart @(@{ Part = 'other'; Name = 'x.png'; Bytes = $png }))).Status)"
    )
    Add-Case 'E3-45' 'Refused logos: bmp (GIF is accepted since 2026-11-19), fake signature, no file (the over-1-MB logo is N/A, see E3-45b)' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $speakerRowsBig = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(8)) + '|' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(LogoFileName)) AS varchar(20)), 'null') FROM Event.Speaker WHERE EventId = $evA"
    $speakersDiskBig = Files-OnDisk 'Events/Speakers'
    $big = New-BigImageBytes 'png' (1024 * 1024 + 1)
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'big.png' $big $adminToken
    $speakerRowsBig2 = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(8)) + '|' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(LogoFileName)) AS varchar(20)), 'null') FROM Event.Speaker WHERE EventId = $evA"
    Add-Case 'E3-45b' 'Refused logo over 1 MB (1 MB + 1 byte, valid PNG signature, built in memory): refused before anything is stored' '400 Invalid Request. with the error The Logo Must Be At Most 1 MB.; speaker rows and logo names unchanged' "$($r.Status) $($r.Message) / $($r.Raw) rows=$speakerRowsBig2/$speakerRowsBig speakerFiles=$(Files-OnDisk 'Events/Speakers')/$speakersDiskBig" ($r.Status -eq 400 -and $r.Raw -like '*The Logo Must Be At Most 1 MB.*' -and $speakerRowsBig2 -eq $speakerRowsBig)
    $big = $null
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'x.png' $png $admin2Token
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakerLogo' "eventId=$evA&id=$spAnn" $null $admin2Token
    Add-Case 'E3-46' 'Another organisation uploads or reads the logo' '404 and 404' "$($r.Status) $($r2.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeakerLogo' "eventId=$evA&id=$spAnn" $null $adminToken
    $logo3 = Get-Scalar "SELECT ISNULL(LogoFileName, 'null') FROM Event.Speaker WHERE Id = $spAnn"
    Add-Case 'E3-47' 'Remove the speaker logo: row cleared, file removed' '200 Deleted Successfully.; null; file gone' "$($r.Status) $($r.Message) $logo3 file=$(File-Exists 'Events/Speakers' $logo2)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $logo3 -eq 'null' -and -not (File-Exists 'Events/Speakers' $logo2))
    $r = Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spStaff 'staff.png' $png $adminToken
    Add-Case 'E3-48' 'An existing-user speaker may carry a logo too (removed again in the cleanup, so no file stays)' '200' "$($r.Status)" ($r.Status -eq 200)
    #endregion

    #region Speaker delete
    $r = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spSql" $null $admin2Token
    Add-Case 'E3-49' 'Another organisation deletes a speaker' '404' "$($r.Status)" ($r.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spSql" $null $adminToken
    $flag = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM Event.Speaker WHERE Id = $spSql"
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$spSql" $null $adminToken
    $r3 = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spSql" $null $adminToken
    Add-Case 'E3-50' 'Delete a speaker: soft, gone from reads, a second delete is not found' '200 Deleted Successfully.; IsDeleted 1; 404; 404' "$($r.Status) $($r.Message) flag=$flag get=$($r2.Status) again=$($r3.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $flag -eq '1' -and $r2.Status -eq 404 -and $r3.Status -eq 404)
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Sql' 'Again' "sql.$tag@example.org") $adminToken
    Add-Case 'E3-51' 'The e-mail of a deleted speaker can be used again' '201' "$($r.Status)" ($r.Status -eq 201)
    #endregion

    #region Sponsors
    $r = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" @{ name = ' Acme '; sponsorshipType = 1; donationType = 1; amount = 1500.5; itemName = 'ignored'; itemCount = 9 } $adminToken
    $soAcme = [int]$r.Data
    $row = Get-Scalar "SELECT Name + '|' + CAST(Amount AS varchar(20)) + '|' + ISNULL(ItemName, 'null') + '|' + ISNULL(CAST(ItemCount AS varchar(12)), 'null') + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Sponsor WHERE Id = $soAcme"
    Add-Case 'E3-60' 'Add an amount sponsor: the item fields of the other type are not stored' "201 Saved Successfully.; Acme|1500.50|null|null|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -eq "Acme|1500.50|null|null|$adminId")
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
    Add-Case 'E3-64' 'Update a sponsor from amount to in-kind: the amount is cleared' "200 Updated Successfully.; Acme Ltd|null|Tables|3|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $row -eq "Acme Ltd|null|Tables|3|$adminId")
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
    Add-Case 'E3-68' 'Another organisation: list, view, update, delete, add on the event' 'all 404; the sponsor unchanged (Acme Ltd|0)' "$($crossStatus -join ' ') $still" (@($crossStatus | Where-Object { $_ -notlike '*=404' }).Count -eq 0 -and $still -eq 'Acme Ltd|0')
    $r = Upload-Logo 'Sponsor' 'UploadSponsorLogo' $evA $soZenith 'z.png' $png $adminToken
    $slogo = Get-Scalar "SELECT LogoFileName FROM Event.Sponsor WHERE Id = $soZenith"
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorLogo' "eventId=$evA&id=$soZenith" $null $adminToken
    Add-Case 'E3-69' 'Sponsor logo: upload under Events/Sponsors and serve it' '200; server name on disk; 200 image/png same bytes' "$($r.Status) $slogo disk=$(File-Exists 'Events/Sponsors' $slogo) get=$($r2.Status) $($r2.ContentType)" ($r.Status -eq 200 -and $slogo -match '^[0-9a-f]{32}\.png$' -and (File-Exists 'Events/Sponsors' $slogo) -and $r2.Status -eq 200 -and [Convert]::ToBase64String($r2.Bytes) -eq [Convert]::ToBase64String($png))
    $r = Upload-Logo 'Sponsor' 'UploadSponsorLogo' $evA $soZenith 'z.jpeg' $jpg $adminToken
    $slogo2 = Get-Scalar "SELECT LogoFileName FROM Event.Sponsor WHERE Id = $soZenith"
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorLogo' "eventId=$evA&id=$soZenith" $null $admin2Token
    $r3 = Upload-Logo 'Sponsor' 'UploadSponsorLogo' $evA $soZenith 'z.bmp' $png $adminToken
    Add-Case 'E3-70' 'Sponsor logo: replace removes the old file; another organisation 404; wrong type 400' '200 old gone; 404; 400' "$($r.Status) old=$(File-Exists 'Events/Sponsors' $slogo) $($r2.Status) $($r3.Status)" ($r.Status -eq 200 -and $slogo2 -like '*.jpeg' -and -not (File-Exists 'Events/Sponsors' $slogo) -and $r2.Status -eq 404 -and $r3.Status -eq 400)
    $r = Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsorLogo' "eventId=$evA&id=$soZenith" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorLogo' "eventId=$evA&id=$soZenith" $null $adminToken
    Add-Case 'E3-71' 'Remove the sponsor logo' '200 Deleted Successfully.; file gone; then 404' "$($r.Status) $($r.Message) file=$(File-Exists 'Events/Sponsors' $slogo2) $($r2.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and -not (File-Exists 'Events/Sponsors' $slogo2) -and $r2.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsor' "eventId=$evA&id=$soChairs" $null $adminToken
    $flag = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM Event.Sponsor WHERE Id = $soChairs"
    $r2 = Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsor' "eventId=$evA&id=$soChairs" $null $adminToken
    $r3 = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $adminToken
    Add-Case 'E3-72' 'Delete a sponsor: soft, a second delete is not found, gone from the list' '200; IsDeleted 1; 404; total 2' "$($r.Status) flag=$flag $($r2.Status) total=$($r3.Data.totalCount)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $flag -eq '1' -and $r2.Status -eq 404 -and $r3.Data.totalCount -eq 2)
    #endregion

    #region Photo gallery
    $galleryBefore = Files-OnDisk 'Events/Gallery'
    $r = Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $adminToken
    Add-Case 'E3-80' 'Gallery of a new event: empty page with the header' "200; $prefix A; total 0" "$($r.Status) $($r.Data.eventName) total=$($r.Data.totalCount) module=$($r.Data.isModuleEnabled)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.totalCount -eq 0 -and $r.Data.isModuleEnabled -eq $true)
    $r = Upload-Photos $evA @(@{ Name = '../../evil.PNG'; Bytes = $png }, @{ Name = 'b.jpg'; Bytes = $jpg }) $adminToken
    $photoIds = @($r.Data | ForEach-Object { [int]$_ })
    $stored = @(Invoke-Sql "SELECT FileName FROM Event.EventPhoto WHERE EventId = $evA ORDER BY Id" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    Add-Case 'E3-81' 'Upload two photos: ids returned, server names, files under Events/Gallery' '201 Saved Successfully.; 2 ids; 32 hex + .png / .jpg; 2 files' "$($r.Status) $($r.Message) ids=$($photoIds -join ',') $($stored -join ',') disk=$((Files-OnDisk 'Events/Gallery') - $galleryBefore)" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $photoIds.Count -eq 2 -and @($stored | Where-Object { $_ -notmatch '^[0-9a-f]{32}\.(png|jpg)$' }).Count -eq 0 -and ((Files-OnDisk 'Events/Gallery') - $galleryBefore) -eq 2)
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
    Add-Case 'E3-84' 'Another organisation, or another event, asks for a photo or the list' '404, 404, 404' "$($r.Status) $($r2.Status) $($r3.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404 -and $r3.Status -eq 404)
    $rowsBefore = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"; $diskBefore = Files-OnDisk 'Events/Gallery'
    $badStatus = @(
        "bmp=$((Upload-Photos $evA @(@{ Name = 'a.bmp'; Bytes = [byte[]](0x42, 0x4D, 0x00, 0x00, 0x00, 0x00) }) $adminToken).Status)",
        "fake=$((Upload-Photos $evA @(@{ Name = 'a.png'; Bytes = [Text.Encoding]::UTF8.GetBytes('<html>x</html>') }) $adminToken).Status)",
        "png-as-jpg=$((Upload-Photos $evA @(@{ Name = 'a.jpg'; Bytes = $png }) $adminToken).Status)",
        "eleven=$((Upload-Photos $evA @(1..11 | ForEach-Object { @{ Name = "$_.png"; Bytes = $png } }) $adminToken).Status)",
        "long-name=$((Upload-Photos $evA @(@{ Name = ('n' * 97) + '.png'; Bytes = $png }) $adminToken).Status)",
        "none=$((Invoke-Api 'POST' 'PhotoGallery' 'UploadPhotos' "eventId=$evA" $null $adminToken (New-Multipart @(@{ Part = 'other'; Name = 'x.png'; Bytes = $png }))).Status)"
    )
    $rowsAfter = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"; $diskAfter = Files-OnDisk 'Events/Gallery'
    Add-Case 'E3-85' 'Refused uploads: bmp (GIF is accepted since 2026-11-19), fake signature, wrong extension, 11 files, long name, no file; nothing stored (the size cases are N/A, see E3-85b)' "all 400; rows $rowsBefore and files unchanged" "$($badStatus -join ' ') rows=$rowsAfter files=$diskAfter/$diskBefore" (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $rowsAfter -eq $rowsBefore -and $diskAfter -eq $diskBefore)
    $rowsBeforeBig = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"; $diskBeforeBig = Files-OnDisk 'Events/Gallery'
    $over5 = New-BigImageBytes 'png' (5 * 1024 * 1024 + 1)
    $rA = Upload-Photos $evA @(@{ Name = 'big.png'; Bytes = $over5 }) $adminToken
    $over5 = $null
    $half = New-BigImageBytes 'png' ([int](4.6 * 1024 * 1024))
    $rB = Upload-Photos $evA @(@{ Name = 'a.png'; Bytes = $half }, @{ Name = 'b.png'; Bytes = $half }) $adminToken
    $half = $null
    $rowsAfterBig = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"; $diskAfterBig = Files-OnDisk 'Events/Gallery'
    Add-Case 'E3-85b' 'Refused uploads: one photo of 5 MB + 1 byte, and two photos of 4.6 MB (9.2 MB together); built in memory, refused before anything is stored' '400 Invalid Request. with the errors Each Photo Must Be At Most 5 MB. and The Photos Of One Upload Must Be At Most 9 MB Together.; rows and files unchanged' "$($rA.Status) $($rA.Raw) | $($rB.Status) $($rB.Raw) | rows=$rowsAfterBig/$rowsBeforeBig files=$diskAfterBig/$diskBeforeBig" ($rA.Status -eq 400 -and $rA.Raw -like '*Each Photo Must Be At Most 5 MB.*' -and $rB.Status -eq 400 -and $rB.Raw -like '*The Photos Of One Upload Must Be At Most 9 MB Together.*' -and $rowsAfterBig -eq $rowsBeforeBig -and $diskAfterBig -eq $diskBeforeBig)
    $five = New-BigImageBytes 'png' (5 * 1024 * 1024)
    $r = Upload-Photos $evA @(@{ Name = 'exact.png'; Bytes = $five }) $adminToken
    $five = $null
    $bigId = [int]@($r.Data)[0]
    $bigName = if ($bigId -gt 0) { Get-Scalar "SELECT FileName FROM Event.EventPhoto WHERE Id = $bigId" } else { '' }
    $bigSize = if ($bigName -and (File-Exists 'Events/Gallery' $bigName)) { (Get-Item -LiteralPath (Join-Path (Join-Path $DocBasePath 'Events/Gallery') $bigName)).Length } else { -1 }
    $rDel = if ($bigId -gt 0) { Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$bigId" $null $adminToken } else { [pscustomobject]@{ Status = 0; Message = '' } }
    $bigLeft = if ($bigId -gt 0) { Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE Id = $bigId" } else { '-' }
    Add-Case 'E3-86' 'A photo of exactly 5 MB is accepted (stored, 5242880 bytes on disk), then deleted through the API in the same case' '201 Saved Successfully.; file of 5242880 bytes; 200 Deleted Successfully.; row and file gone' "$($r.Status) $($r.Message) id=$bigId size=$bigSize | delete $($rDel.Status) $($rDel.Message) rows=$bigLeft file=$(File-Exists 'Events/Gallery' $bigName)" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $bigId -gt 0 -and $bigSize -eq 5242880 -and $rDel.Status -eq 200 -and $rDel.Message -eq 'Deleted Successfully.' -and $bigLeft -eq '0' -and -not (File-Exists 'Events/Gallery' $bigName))
    Invoke-Sql "INSERT INTO Event.EventPhoto (EventId, FileName, CreatedBy) SELECT TOP (198) $evA, N'filler.jpg', $adminId FROM sys.all_objects;" | Out-Null
    $count200 = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"
    $r = Upload-Photos $evA @(@{ Name = 'one-too-many.png'; Bytes = $png }) $adminToken
    $countAfter = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA"
    Add-Case 'E3-87' 'The 201st photo of an event (-8; 198 filler rows inserted by SQL, no files)' '422 An Event Can Have At Most 200 Photos.; still 200 rows' "$($r.Status) $($r.Message) rows=$count200/$countAfter" ($count200 -eq '200' -and $r.Status -eq 422 -and $r.Message -eq 'An Event Can Have At Most 200 Photos.' -and $countAfter -eq '200')
    Invoke-Sql "DELETE FROM Event.EventPhoto WHERE EventId = $evA AND FileName = N'filler.jpg';" | Out-Null
    $r = Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[0])" $null $admin2Token
    Add-Case 'E3-88' 'Another organisation deletes a photo' '404' "$($r.Status)" ($r.Status -eq 404)
    $file0 = $stored[0]
    $r = Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[0])" $null $adminToken
    $left = Get-Scalar "SELECT COUNT(*) FROM Event.EventPhoto WHERE Id = $($photoIds[0])"
    $r2 = Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[0])" $null $adminToken
    $r3 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evA&id=$($photoIds[0])" $null $adminToken
    Add-Case 'E3-89' 'Delete a photo: the row and the file go; again 404; reading it 404' '200 Deleted Successfully.; 0 rows; file gone; 404; 404' "$($r.Status) $($r.Message) rows=$left file=$(File-Exists 'Events/Gallery' $file0) $($r2.Status) $($r3.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $left -eq '0' -and -not (File-Exists 'Events/Gallery' $file0) -and $r2.Status -eq 404 -and $r3.Status -eq 404)
    #endregion

    #region Module switches (Event.EventSetting changed by SQL on the fixture event; the settings API is phase 2): writes refused when a module is off, reads allowed
    Invoke-Sql "UPDATE Event.EventSetting SET SponsorsEnabled = 0, SpeakersEnabled = 0, PhotoGalleryEnabled = 0 WHERE EventId = $evA;" | Out-Null
    $writes = @(
        @('speaker add', (Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Off' 'Module' "off.$tag@example.org") $adminToken)),
        @('speaker delete', (Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spAnn" $null $adminToken)),
        @('speaker logo', (Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'l.png' $png $adminToken)),
        @('sponsor update', (Invoke-Api 'PUT' 'Sponsor' 'UpdateSponsor' "eventId=$evA&id=$soZenith" (Sponsor-Amount 'Zenith' 5) $adminToken)),
        @('photo upload', (Upload-Photos $evA @(@{ Name = 'p.png'; Bytes = $png }) $adminToken)),
        @('photo delete', (Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$($photoIds[1])" $null $adminToken))
    )
    $msgs = @($writes | ForEach-Object { $_[1].Message } | Select-Object -Unique)
    Add-Case 'E3-90' 'Modules switched off: every write of the three features is refused (-9)' 'all 409 with the module message' "$((Statuses $writes) -join ' ') | $($msgs -join ' | ')" (@((Statuses $writes) | Where-Object { $_ -notlike '*=409' }).Count -eq 0 -and $msgs -contains 'The Speakers Module Is Switched Off For This Event.' -and $msgs -contains 'The Sponsors Module Is Switched Off For This Event.' -and $msgs -contains 'The Photo Gallery Module Is Switched Off For This Event.')
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $adminToken
    $r3 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $adminToken
    Add-Case 'E3-91' 'Modules switched off: the lists still read and say the module is off' '200 x3, isModuleEnabled false x3' "$($r.Status) $($r.Data.isModuleEnabled) $($r2.Status) $($r2.Data.isModuleEnabled) $($r3.Status) $($r3.Data.isModuleEnabled)" ($r.Status -eq 200 -and $r.Data.isModuleEnabled -eq $false -and $r2.Status -eq 200 -and $r2.Data.isModuleEnabled -eq $false -and $r3.Status -eq 200 -and $r3.Data.isModuleEnabled -eq $false)
    Invoke-Sql "UPDATE Event.EventSetting SET SponsorsEnabled = 1, SpeakersEnabled = 1, PhotoGalleryEnabled = 1 WHERE EventId = $evA;" | Out-Null
    $r2 = Invoke-Api 'PUT' 'Sponsor' 'UpdateSponsor' "eventId=$evA&id=$soZenith" (Sponsor-Amount 'Zenith' 300 2) $adminToken
    Add-Case 'E3-92' 'Modules switched on again: writes work' '200' "$($r2.Status)" ($r2.Status -eq 200)
    #endregion

    #region Completed event locks every write; reads stay allowed; reopen (the status is changed by SQL on the fixture event: the status API is phase 2)
    $r = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evB" (Sponsor-Amount 'Before Lock' 50) $adminToken
    $soB = [int]$r.Data
    $r = Upload-Photos $evB @(@{ Name = 'b.png'; Bytes = $png }) $adminToken
    $phB = [int]@($r.Data)[0]
    Invoke-Sql "UPDATE dbo.Event SET StatusId = $completedStatus WHERE Id = $evB;" | Out-Null
    Add-Case 'E3-93' 'Fixture: event B (with a speaker, a sponsor and a photo) is Completed (SystemKey 1 status, set by SQL)' 'sponsor and photo ids' "sponsor=$soB photo=$phB completed=$(Get-Scalar "SELECT Event.fn_EventIsCompleted($evB)")" ($soB -gt 0 -and $phB -gt 0 -and (Get-Scalar "SELECT Event.fn_EventIsCompleted($evB)") -eq '1')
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
    Add-Case 'E3-94' 'Completed event: every write of the three features is refused (-6)' 'all 409 This Event Is Completed And Cannot Be Changed.' "$((Statuses $writes) -join ' ') | $($msgs -join ' | ')" (@((Statuses $writes) | Where-Object { $_ -notlike '*=409' }).Count -eq 0 -and $msgs.Count -eq 1 -and $msgs[0] -eq 'This Event Is Completed And Cannot Be Changed.')
    $r = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evB" $null $adminToken
    $r2 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evB&id=$phB" $null $adminToken
    $r3 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorById' "eventId=$evB&id=$soB" $null $adminToken
    Add-Case 'E3-95' 'Completed event: reads still work and the header says Completed' '200 isCompleted true; 200; 200' "$($r.Status) $($r.Data.isCompleted) $($r2.Status) $($r3.Status)" ($r.Status -eq 200 -and $r.Data.isCompleted -eq $true -and $r2.Status -eq 200 -and $r3.Status -eq 200)
    Invoke-Sql "UPDATE dbo.Event SET StatusId = $plannedStatus WHERE Id = $evB;" | Out-Null
    $r2 = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evB" (Sponsor-Amount 'After Reopen' 10) $adminToken
    Add-Case 'E3-96' 'Reopened event (status set back by SQL): writes work again' '201' "$($r2.Status)" ($r2.Status -eq 201)
    #endregion

    #region Rights on optionccom_ed: Read/Write (an active organiser, EMSRoleId 2) or Deny only; Deny is tested for real with fixture accounts that hold no organiser right
    # Two fictional accounts are INSERTed in organisation A: one with EMSRoleId 3 (IsEMSAccess 1) and one with IsEMSAccess 0 (EMSRoleId 1). Tokens are signed like the Event
    # JwtTokenGenerator signs them and claim RoleId 2 or 3: the API must still refuse, because Event.usp_ModuleRight_GetAccess re-reads the account on every request.
    $denySetup = @"
DECLARE @pd varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passStaff', @PasswordEncrypted = @pd OUTPUT;
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 ($orgA, 0, 'E2E', 'DenyRoleThree', '$($mail.deny3)', @pd, GETDATE(), 0, 1, 3, 0),
 ($orgA, 0, 'E2E', 'DenyNoAccess',  '$($mail.deny1)', @pd, GETDATE(), 0, 0, 1, 0);
SELECT CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.deny3)') AS varchar(12)) + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.deny1)') AS varchar(12));
"@
    $denyIds = (Invoke-Sql $denySetup | Select-Object -Last 1).Split('|')
    $deny3Id = [int]$denyIds[0]; $deny1Id = [int]$denyIds[1]
    $tokens = [ordered]@{
        'roleThree-claims-2' = (New-ForgedToken $deny3Id $mail.deny3 2 $orgA)
        'roleThree-claims-3' = (New-ForgedToken $deny3Id $mail.deny3 3 $orgA)
        'noAccess-claims-2'  = (New-ForgedToken $deny1Id $mail.deny1 2 $orgA)
    }
    $control2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null (New-ForgedToken $adminId $mail.admin 2 $orgA)
    $control3 = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null (New-ForgedToken $adminId $mail.admin 3 $orgA)
    $snapSql = "SELECT (SELECT CAST(COUNT(*) AS varchar(8)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0') FROM Event.Speaker WHERE EventId = $evA) + '|' + (SELECT CAST(COUNT(*) AS varchar(8)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0') FROM Event.Sponsor WHERE EventId = $evA) + '|' + (SELECT CAST(COUNT(*) AS varchar(8)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0') FROM Event.EventPhoto WHERE EventId = $evA)"
    $denyFilesBefore = Files-OnDisk 'Events'
    $snapBefore = Get-Scalar $snapSql
    $photoKeep = $photoIds[1]
    $speakerReads = [ordered]@{
        'list'    = { param($t) Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $t }
        'view'    = { param($t) Invoke-Api 'GET' 'Speaker' 'GetSpeakerById' "eventId=$evA&id=$spAnn" $null $t }
        'users'   = { param($t) Invoke-Api 'GET' 'Speaker' 'GetExistingUsers' "eventId=$evA" $null $t }
        'logo'    = { param($t) Invoke-Api 'GET' 'Speaker' 'GetSpeakerLogo' "eventId=$evA&id=$spAnn" $null $t }
    }
    $speakerWrites = [ordered]@{
        'save'        = { param($t) Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Deny' 'Probe' "deny.$tag@example.org") $t }
        'update'      = { param($t) Invoke-Api 'PUT' 'Speaker' 'UpdateSpeaker' "eventId=$evA&id=$spAnn" (Speaker-Body 'Ann' 'Alpha-Smith' "ann.$tag@example.org") $t }
        'delete'      = { param($t) Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spAnn" $null $t }
        'upload logo' = { param($t) Upload-Logo 'Speaker' 'UploadSpeakerLogo' $evA $spAnn 'deny.png' $png $t }
        'delete logo' = { param($t) Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeakerLogo' "eventId=$evA&id=$spAnn" $null $t }
    }
    $sponsorCalls = [ordered]@{
        'list'        = { param($t) Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $t }
        'view'        = { param($t) Invoke-Api 'GET' 'Sponsor' 'GetSponsorById' "eventId=$evA&id=$soAcme" $null $t }
        'logo'        = { param($t) Invoke-Api 'GET' 'Sponsor' 'GetSponsorLogo' "eventId=$evA&id=$soAcme" $null $t }
        'save'        = { param($t) Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" (Sponsor-Amount 'Deny Probe' 1) $t }
        'update'      = { param($t) Invoke-Api 'PUT' 'Sponsor' 'UpdateSponsor' "eventId=$evA&id=$soAcme" (Sponsor-InKind 'Acme Ltd' 'Tables' 3 1) $t }
        'delete'      = { param($t) Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsor' "eventId=$evA&id=$soAcme" $null $t }
        'upload logo' = { param($t) Upload-Logo 'Sponsor' 'UploadSponsorLogo' $evA $soAcme 'deny.png' $png $t }
        'delete logo' = { param($t) Invoke-Api 'DELETE' 'Sponsor' 'DeleteSponsorLogo' "eventId=$evA&id=$soAcme" $null $t }
    }
    $photoCalls = [ordered]@{
        'list'   = { param($t) Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $t }
        'photo'  = { param($t) Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evA&id=$photoKeep" $null $t }
        'upload' = { param($t) Upload-Photos $evA @(@{ Name = 'deny.png'; Bytes = $png }) $t }
        'delete' = { param($t) Invoke-Api 'DELETE' 'PhotoGallery' 'DeletePhoto' "eventId=$evA&id=$photoKeep" $null $t }
    }
    function Invoke-DenyCalls($calls)
    {
        $out = New-Object System.Collections.Generic.List[string]
        foreach ($tk in $tokens.Keys) { foreach ($ck in $calls.Keys) { $out.Add("$tk/$ck=$((& ($calls[$ck]) $tokens[$tk]).Status)") } }
        return , $out
    }
    $d100 = Invoke-DenyCalls $speakerReads
    Add-Case 'E3-100' 'Deny on Speakers (real): the four reads are refused for an account with EMSRoleId 3 (token claims RoleId 2 and 3) and for an account without EMS access; a token for the real organiser works' 'all 12 reads 403; control with RoleId 2 200, with RoleId 3 403' "$($d100 -join ' ') | control2=$($control2.Status) control3=$($control3.Status)" (@($d100 | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $d100.Count -eq 12 -and $control2.Status -eq 200 -and $control3.Status -eq 403)
    Add-NA 'E3-100b' 'Read Only on Speakers and Photo Gallery: the reads are allowed (the Read Only halves of the original E3-100 and E3-103)' 'N/A by design: the legacy rights model has Read/Write or Deny only. Read Only is covered by the unit tests in Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests/Security and by the scratch e2e-phase3.ps1 cases E3-100 to E3-104.'
    $d101 = Invoke-DenyCalls $speakerWrites
    Add-Case 'E3-101' 'Deny on Speakers (real): every write (save, update, delete, upload logo, delete logo) is refused with 403, with valid bodies, for the three fixture tokens' 'all 15 writes 403' ($d101 -join ' ') (@($d101 | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $d101.Count -eq 15)
    $d102 = Invoke-DenyCalls $sponsorCalls
    Add-Case 'E3-102' 'Deny on Sponsors (real): reads and writes refused with 403 for the three fixture tokens' 'all 24 calls 403' ($d102 -join ' ') (@($d102 | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $d102.Count -eq 24)
    $d103 = Invoke-DenyCalls $photoCalls
    Add-Case 'E3-103' 'Deny on Photo Gallery (real): list, photo, upload and delete refused with 403 for the three fixture tokens' 'all 12 calls 403' ($d103 -join ' ') (@($d103 | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $d103.Count -eq 12)
    $snapAfter = Get-Scalar $snapSql
    Add-Case 'E3-104' 'The refused rights calls changed nothing: speaker, sponsor and photo rows of the event unchanged (count and row checksum); the right is re-read from the database, not trusted from the token' 'same counts and checksums before and after; no new file in Events (this run)' "before=$snapBefore after=$snapAfter files(Events)=$(Files-OnDisk 'Events')/$denyFilesBefore" ($snapBefore -eq $snapAfter)
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" @{ firstName = 'Body'; lastName = 'Fields'; email = "body.$tag@example.org"; parishId = $orgB; orgId = $orgB; createdBy = $admin2Id; eventId = $evD } $adminToken
    $row = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Speaker WHERE Id = $([int]$r.Data)"
    Add-Case 'E3-105' 'An organisation, an event or a creator in the body is ignored' "201; event $evA, created by $adminId" "$($r.Status) $row" ($r.Status -eq 201 -and $row -eq "$evA|$adminId")
    #endregion

    #region An event with content can still be deleted (decision P3-13)
    Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evC" (Speaker-Body 'On' 'Deleted' "c.$tag@example.org") $adminToken | Out-Null
    Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evC" (Sponsor-Amount 'On Deleted' 5) $adminToken | Out-Null
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evC" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evC" $null $adminToken
    Add-Case 'E3-106' 'Delete an event that has a speaker and a sponsor (event API of phase 2); its lists are then not found' '200 and 404' "$($r.Status) $($r2.Status)" ($r.Status -eq 200 -and $r2.Status -eq 404)
    #endregion

    #region ED-specific: isolation between organisations, licence expiry
    $r = Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evD" (Speaker-Body 'Bee' 'Beta' "bee.$tag@example.org") $admin2Token
    $spBee = [int]$r.Data
    $r = Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evD" (Sponsor-Amount 'Bee Sponsor' 7) $admin2Token
    $soBee = [int]$r.Data
    $r = Upload-Photos $evD @(@{ Name = 'd.png'; Bytes = $png }) $admin2Token
    $phBee = [int]@($r.Data)[0]
    $a1 = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evD" $null $admin2Token
    $a2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evD" $null $admin2Token
    $a3 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evD" $null $admin2Token
    $b1 = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evD" $null $adminToken
    $b2 = Invoke-Api 'GET' 'Sponsor' 'GetSponsorById' "eventId=$evD&id=$soBee" $null $adminToken
    $b3 = Invoke-Api 'GET' 'PhotoGallery' 'GetPhoto' "eventId=$evD&id=$phBee" $null $adminToken
    $b4 = Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evD&id=$spBee" $null $adminToken
    $ownA = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $adminToken
    $ownEmails = @($ownA.Data.items | ForEach-Object { $_.email })
    $stillBee = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM Event.Speaker WHERE Id = $spBee"
    Add-Case 'E3-110' 'Organisation isolation: B sees only its own content; A gets 404 on B''s event (list, view, photo, delete) and A''s own list holds no B row' 'B totals 1/1/1; A: 404 x4; B speaker still live (0); A list without bee' "B=$($a1.Data.totalCount)/$($a2.Data.totalCount)/$($a3.Data.totalCount) A=$($b1.Status)/$($b2.Status)/$($b3.Status)/$($b4.Status) beeFlag=$stillBee leak=$(@($ownEmails | Where-Object { $_ -like 'bee.*' }).Count)" ($a1.Data.totalCount -eq 1 -and $a2.Data.totalCount -eq 1 -and $a3.Data.totalCount -eq 1 -and $b1.Status -eq 404 -and $b2.Status -eq 404 -and $b3.Status -eq 404 -and $b4.Status -eq 404 -and $stillBee -eq '0' -and @($ownEmails | Where-Object { $_ -like 'bee.*' }).Count -eq 0)
    $u = Invoke-Api 'GET' 'Speaker' 'GetExistingUsers' "eventId=$evD" $null $admin2Token
    $uEmails = @($u.Data.items | ForEach-Object { $_.email })
    Add-Case 'E3-111' 'Existing users of organisation B: only B''s account, none of A''s' "200; total 1 ($($mail.admin2))" "$($u.Status) total=$($u.Data.totalCount) $($uEmails -join ', ')" ($u.Status -eq 200 -and $u.Data.totalCount -eq 1 -and $uEmails -contains $mail.admin2 -and $uEmails -notcontains $mail.admin -and $uEmails -notcontains $mail.staff)

    # Licence expiry: the access filter re-reads the organiser's licence on every call, so a token issued earlier stops working
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
    $rowsBeforeExp = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.Speaker WHERE EventId = $evA AND IsDeleted = 0) AS varchar(8)) + '|' + CAST((SELECT COUNT(*) FROM Event.Sponsor WHERE EventId = $evA AND IsDeleted = 0) AS varchar(8)) + '|' + CAST((SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA) AS varchar(8))"
    $exp = @(
        @('speakers', (Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $adminToken)), @('sponsors', (Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $adminToken)),
        @('photos', (Invoke-Api 'GET' 'PhotoGallery' 'GetPhotos' "eventId=$evA" $null $adminToken)),
        @('speaker add', (Invoke-Api 'POST' 'Speaker' 'SaveSpeaker' "eventId=$evA" (Speaker-Body 'Exp' 'Ired' "exp.$tag@example.org") $adminToken)),
        @('sponsor add', (Invoke-Api 'POST' 'Sponsor' 'SaveSponsor' "eventId=$evA" (Sponsor-Amount 'Expired' 1) $adminToken)),
        @('photo upload', (Upload-Photos $evA @(@{ Name = 'e.png'; Bytes = $png }) $adminToken)),
        @('speaker delete', (Invoke-Api 'DELETE' 'Speaker' 'DeleteSpeaker' "eventId=$evA&id=$spAnn" $null $adminToken))
    )
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } ''
    $rowsAfterExp = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.Speaker WHERE EventId = $evA AND IsDeleted = 0) AS varchar(8)) + '|' + CAST((SELECT COUNT(*) FROM Event.Sponsor WHERE EventId = $evA AND IsDeleted = 0) AS varchar(8)) + '|' + CAST((SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId = $evA) AS varchar(8))"
    Add-Case 'E3-112' 'Expired licence (organisation A, set by SQL): a token issued before is refused on every read and write, and nothing changed' 'all 403; counts unchanged' "$((Statuses $exp) -join ' ') | $rowsBeforeExp -> $rowsAfterExp" (@((Statuses $exp) | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $rowsBeforeExp -eq $rowsAfterExp)
    Add-Case 'E3-113' 'Expired licence: a new sign-in is refused too' '403 Your Account Is Disabled. Contact Your Administrator.' "$($signIn.Status) $($signIn.Message)" ($signIn.Status -eq 403 -and $signIn.Message -eq 'Your Account Is Disabled. Contact Your Administrator.')
    $okB = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evD" $null $admin2Token
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, 30, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
    $again = Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $adminToken
    Add-Case 'E3-114' 'Licence of organisation A renewed: the same token works again; organisation B was never affected' '200 and 200' "A=$($again.Status) B=$($okB.Status)" ($again.Status -eq 200 -and $okB.Status -eq 200)
    #endregion
}
finally
{
    #region Cleanup: rows by this run's tag, files by the names this run's rows hold
    $owned = @()
    try
    {
        $owned = @(Invoke-Sql "SELECT 'Events/Speakers|' + LogoFileName FROM Event.Speaker WHERE LogoFileName IS NOT NULL AND EventId IN ($evSel) UNION ALL SELECT 'Events/Sponsors|' + LogoFileName FROM Event.Sponsor WHERE LogoFileName IS NOT NULL AND EventId IN ($evSel) UNION ALL SELECT 'Events/Gallery|' + FileName FROM Event.EventPhoto WHERE FileName <> N'filler.jpg' AND EventId IN ($evSel)" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    }
    catch { }
    $cleanup = @"
DELETE FROM Event.EventPhoto WHERE EventId IN ($evSel);
DELETE FROM Event.Sponsor WHERE EventId IN ($evSel);
DELETE FROM Event.Speaker WHERE EventId IN ($evSel);
DELETE FROM Event.EventImage WHERE EventId IN ($evSel);
DELETE FROM Event.EventSetting WHERE EventId IN ($evSel);
DELETE FROM Event.EventDetail WHERE EventId IN ($evSel);
DELETE FROM dbo.Event WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportData WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org $tag %') + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE '$prefix %') + (SELECT COUNT(*) FROM Event.SupportData WHERE Name LIKE N'E2E % $tag') + (SELECT COUNT(*) FROM Event.Speaker WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Sponsor WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.EventPhoto WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
    $left = (Invoke-Sql $cleanup | Select-Object -Last 1).Trim()
    Add-Case 'E3-199' 'Cleanup: the test organisations, accounts, lookup rows, events, speakers, sponsors and photos are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $removed = 0
    foreach ($entry in $owned)
    {
        $p = $entry.Split('|')
        if ($p[1] -match '^[0-9a-f]{32}\.(png|jpg|jpeg)$' -and (File-Exists $p[0] $p[1])) { Remove-Item -LiteralPath (Join-Path (Join-Path $DocBasePath $p[0]) $p[1]) -Force; $removed++ }
    }
    $remaining = @($owned | Where-Object { $q = $_.Split('|'); File-Exists $q[0] $q[1] }).Count
    $afterAll = Files-OnDisk; $afterG = Files-OnDisk 'Events/Gallery'; $afterSp = Files-OnDisk 'Events/Speakers'; $afterSo = Files-OnDisk 'Events/Sponsors'
    Add-Case 'E3-198' 'Cleanup: no file uploaded by this run remains (files the API had not already removed by its own deletes: removed here by name)' "0 of this run's files remain (folder counts are shown for information: other runs may use the same folder at the same time)" "own files left=$remaining (removed here by name: $removed); folder files now/before: all=$afterAll/$filesBefore speakers=$afterSp/$speakersBefore0 sponsors=$afterSo/$sponsorsBefore0 gallery=$afterG/$galleryBefore0" ($remaining -eq 0)
    $env:SQLCMDPASSWORD = $null
    $http.Dispose()
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
"Base URL: $BaseUrl    Cases: $($results.Count)    Passed: $($results.Count - $failed - $na)    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }



