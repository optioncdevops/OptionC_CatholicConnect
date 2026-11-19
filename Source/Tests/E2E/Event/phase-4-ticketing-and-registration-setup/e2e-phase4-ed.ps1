# End-to-end checks of Event phase 4 (ticketing and registration setup: tickets with codes, discounts and the price preview, registration settings, registration form,
# share links and invitations with mail off) against the Event API running on the legacy database optionccom_ed (script 110_Event_Ticketing_LegacyED.sql over 104 to 108).
# Ported from e2e-phase4.ps1 (the parish-keyed scratch schema), which must not be run against optionccom_ed.
# Usage (the Event API must be running; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase4-ed.ps1 [-BaseUrl https://localhost:5085] [-PortalUrl http://localhost:5187/] [-ShowActual]   (-ShowActual prints the actual value of passing cases too)
# -PortalUrl is the EventPortal:PublicBaseUrl the running API uses (read from appsettings.Development.json when not given); the share links are checked against it.
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD environment
# variable of this process. Nothing secret is printed or written. DDL is never run: only SELECT, INSERT, DELETE of fixture rows and one UPDATE (the licence end date
# DMSEndDate of the script's own fixture organisation A, dbo.Organizations has no trigger). dbo.UserDetails is only INSERTed into and DELETEd from (SSO triggers never fire on UPDATE).
# Fixtures: two fictional organisations "E2E Org P4 <tag> A/B" (current licence), fictional accounts <tag>.*@e2e.catholicconnect.local (random passwords), five events of
# organisation A and one of B inserted by SQL as script 107 defines dbo.Event. Tickets, discounts, forms and invitations are made through the API. Everything is removed by
# this run's own ids/tags in the finally block. Mail sending must be off (SMTPMailConfig:SendMailFlag = 0): every invitation is expected Not Sent ("would send" status only).
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403). Large bodies are built in memory and handed to curl through a
# temporary file that is deleted at once. Phase 4 has no upload: no file is written under Doc_BasePath (E4-198 checks that).
# Rights on optionccom_ed: Read/Write (an active organiser, EMSRoleId 2) or Deny only. Read Only (AccessRight 2) does not exist there: those rows are 'N/A by design'; every
# Deny case is real, with validly signed forged tokens (Development JWT key read into a variable, never printed) of fixture accounts that hold no organiser right.
param([string]$BaseUrl = 'https://localhost:5085', [string]$PortalUrl = '', [switch]$ShowActual)

$ErrorActionPreference = 'Stop'
$runStart = Get-Date
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
if (-not $PortalUrl) { $PortalUrl = $settings.EventPortal.PublicBaseUrl }
$DocBasePath = $settings.ApplicationFilePath.Doc_BasePath
$parts = @{}
foreach ($pair in (Get-EventConnectionString $repo).Split(';')) { if ($pair -match '^\s*([^=]+)=(.*)$') { $parts[$Matches[1].Trim().ToLower()] = $Matches[2].Trim() } }
$Server = $parts['server']; $Database = $parts['database']; $SqlUser = $parts['user id']; $env:SQLCMDPASSWORD = $parts['password']

function Invoke-Sql([string]$query)
{
    $output = & sqlcmd -S $Server -U $SqlUser -d $Database -C -I -b -W -h -1 -s '|' -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $output" }
    return $output
}
function Get-Scalar([string]$query) { $o = Invoke-Sql $query | Select-Object -Last 1; if ($null -eq $o) { return '' }; return "$o".Trim() }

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

# One HTTP call through curl.exe; a string body is sent as it is (raw JSON), any other body is converted to JSON
function Invoke-Api([string]$method, [string]$controller, [string]$action, [string]$query, $body, [string]$token)
{
    $uri = "$BaseUrl/api/v1/$controller/$action"
    if ($query) { $uri = "${uri}?$query" }
    $out = [IO.Path]::GetTempFileName(); $in = $null
    $curlArgs = @('-sk', '--max-time', '120', '-X', $method, '-o', $out, '-w', '%{http_code}')
    if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
    try
    {
        if ($null -ne $body)
        {
            $in = [IO.Path]::GetTempFileName()
            $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 8 }
            [IO.File]::WriteAllText($in, $json, (New-Object Text.UTF8Encoding($false)))
            $curlArgs += @('-H', 'Content-Type: application/json', '--data-binary', "@$in")
        }
        $curlArgs += $uri
        $code = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { return [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "transport error on $method $controller/${action}: curl exit $LASTEXITCODE"; Data = $null } }
        $status = [int]$code
        $raw = [IO.File]::ReadAllText($out)
    }
    finally
    {
        Remove-Item $out -ErrorAction SilentlyContinue
        if ($in) { Remove-Item $in -ErrorAction SilentlyContinue }
    }
    $parsed = $null
    if ($raw) { try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null } }
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }) }
}

function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
# A bearer token signed like the Event JwtTokenGenerator signs it (HS256, ASCII key, issuer, audience, claims UserId, UserName, Email, FirstName, LastName, RoleId, DioceseId, ParishId);
# the key is read from the Development settings into a variable and is never printed or written. $key can be replaced to forge a token with a wrong key.
function New-ForgedToken([int]$userId, [string]$email, [int]$roleId, [int]$orgId, [string]$key = $settings.JWTSetting.SecurityKey)
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $header = [ordered]@{ alg = 'HS256'; typ = 'JWT' }
    $payload = [ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now - 60; iat = $now - 60; exp = $now + 1800; iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience }
    $signingInput = (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($header | ConvertTo-Json -Compress)))) + '.' + (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($payload | ConvertTo-Json -Compress))))
    $hmac = New-Object System.Security.Cryptography.HMACSHA256(, [Text.Encoding]::ASCII.GetBytes($key))
    return $signingInput + '.' + (ConvertTo-Base64Url ($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($signingInput))))
}
function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Ticket-Body([int]$typeId, [bool]$paid, $price, [int]$quantity, [int]$min = 1, [int]$max = 5, [string]$endDate = $d2, [string]$endTime = '09:00')
{
    return @{ ticketTypeId = $typeId; isPaid = $paid; price = $price; quantity = $quantity; description = 'An e2e ticket.'; salesStartDate = $d1; salesStartTime = '09:00'; salesEndDate = $endDate; salesEndTime = $endTime; minPerOrder = $min; maxPerOrder = $max }
}
function Percent-Body([int]$ticketId, [string]$code, $value, [int]$appliesTo = 1, $numbers = $null) { return @{ ticketId = $ticketId; code = $code; offerType = 3; value = $value; appliesTo = $appliesTo; ticketNumbers = $numbers; validFrom = $null; validTo = $null; usageLimit = $null } }
function Amount-Body([int]$ticketId, [string]$code, $value, [int]$appliesTo = 1, $numbers = $null) { return @{ ticketId = $ticketId; code = $code; offerType = 2; value = $value; appliesTo = $appliesTo; ticketNumbers = $numbers; validFrom = $null; validTo = $null; usageLimit = $null } }
function Settings-Body([bool]$registration, [bool]$discounts) { return @{ checklistEnabled = $true; budgetEnabled = $true; donationEnabled = $true; inKindGiftsEnabled = $true; registrationFormEnabled = $registration; discountsEnabled = $discounts; sponsorsEnabled = $true; speakersEnabled = $true; photoGalleryEnabled = $true } }
function Statuses($list) { return ($list | ForEach-Object { "$($_[0])=$($_[1].Status)" }) }
function All-Are($list, [string]$status) { return (@((Statuses $list) | Where-Object { $_ -notlike "*=$status" }).Count -eq 0) }
function Snap-Sql([int]$eventId)
{
    $tables = 'Event.Ticket', 'Event.Discount', 'Event.RegistrationQuestion', 'Event.RegistrationSetting', 'Event.RegistrationForm', 'Event.Invitation', 'Event.InvitationRecipient'
    return 'SELECT ' + (($tables | ForEach-Object { "(SELECT CAST(COUNT(*) AS varchar(8)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0') FROM $_ WHERE EventId = $eventId)" }) -join " + '|' + ")
}
function Invoke-DenyCalls($calls)
{
    $out = New-Object System.Collections.Generic.List[string]
    foreach ($tk in $tokens.Keys) { foreach ($ck in $calls.Keys) { $out.Add("$tk/$ck=$((& ($calls[$ck]) $tokens[$tk]).Status)") } }
    return , $out
}
function Files-OnDisk { if (Test-Path $DocBasePath) { return @(Get-ChildItem $DocBasePath -Recurse -File).Count } else { return 0 } }
#endregion

$tag = "e2e$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2E$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passDeny = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.adminb$domain"; deny3 = "$tag.denythree$domain"; deny1 = "$tag.denyone$domain"; gone = "$tag.gone$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P4 $tag %'"
$evSel = "SELECT Id FROM dbo.Event WHERE OrgId IN ($orgSel)"
$utcNow = (Get-Date).ToUniversalTime()
$d0 = $utcNow.ToString('yyyy-MM-dd'); $d1 = $utcNow.AddDays(1).ToString('yyyy-MM-dd'); $d2 = $utcNow.AddDays(2).ToString('yyyy-MM-dd'); $d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd'); $d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd')
$yesterday = $utcNow.AddDays(-1).ToString('yyyy-MM-dd'); $lastWeek = $utcNow.AddDays(-7).ToString('yyyy-MM-dd')
$portal = $PortalUrl.TrimEnd('/')
$filesBefore = Files-OnDisk
$orgA = 0; $orgB = 0

try
{
    #region Pre-flight (read only): the objects the API needs exist on optionccom_ed and are the ED version
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'Event.Ticket'), (N'Event.Discount'), (N'Event.DiscountRange'), (N'Event.RegistrationSetting'), (N'Event.RegistrationForm'), (N'Event.RegistrationQuestion'), (N'Event.Invitation'), (N'Event.InvitationRecipient'), (N'Event.usp_Ticket_Manage'), (N'Event.usp_Discount_Manage'), (N'Event.usp_RegistrationSetting_Manage'), (N'Event.usp_RegistrationForm_Manage'), (N'Event.usp_Invitation_Manage'), (N'Event.fn_EventIsCompleted'), (N'Event.EventSetting'), (N'Event.SupportData'), (N'dbo.Event')) AS v(n) WHERE OBJECT_ID(n) IS NULL" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (script 110 not applied): $($missing -join ', ')" }
    $edVersion = Get-Scalar "SELECT CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Ticket_Manage')) LIKE N'%OrgId%' AND COL_LENGTH(N'dbo.Event', N'OrgId') IS NOT NULL AND (SELECT compatibility_level FROM sys.databases WHERE database_id = DB_ID()) >= 130 THEN 1 ELSE 0 END"
    if ($edVersion -ne '1') { throw 'STOP: Event.usp_Ticket_Manage is not the optionccom_ed version (script 110) or the compatibility level is below 130.' }
    #endregion

    #region Setup: two organisations, accounts, lookup rows, six events (SQL, as script 107 defines dbo.Event)
    $setup = @"
DECLARE @pm varbinary(512), @pd varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passDeny', @PasswordEncrypted = @pd OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P4 $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P4 $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Manager',       '$($mail.admin)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'ManagerB',      '$($mail.admin2)', @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'DenyRoleThree', '$($mail.deny3)',  @pd, GETDATE(), 0, 1, 3, 0),
 (@A, 0, 'E2E', 'DenyNoAccess',  '$($mail.deny1)',  @pd, GETDATE(), 0, 0, 1, 0),
 (@A, 0, 'E2E', 'Gone',          '$($mail.gone)',   @pm, GETDATE(), 0, 1, 2, 0);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) VALUES
 (@A, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@A, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1),
 (@B, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@B, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1);
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @MB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin2)');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey IS NULL), @XA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey = 1);
DECLARE @LB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 1), @CB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 2), @PB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @N datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0)), @D3 datetime2(0) = CONVERT(datetime2(0), '$d3 10:00:00', 120), @D4 datetime2(0) = CONVERT(datetime2(0), '$d4 10:00:00', 120);
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy) VALUES
 (@A, '$prefix A', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA),
 (@A, '$prefix B', 'An e2e event.', 0, DATEADD(hour, -2, @N), DATEADD(hour, 2, @N), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA),
 (@A, '$prefix C', 'An e2e event.', 0, @D4, DATEADD(hour, 2, @D4), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA),
 (@B, '$prefix D', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LB, @CB, NULL, @PB, @MB, @MB),
 (@A, '$prefix E', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, CreatedBy) SELECT Id, CASE WHEN Name = '$prefix E' THEN 99999 ELSE 25 END, CoordinatorUserId FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId IN (@A, @B);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12)) + '|' + CAST(@MA AS varchar(12)) + '|' + CAST(@MB AS varchar(12)) + '|' + CAST(@XA AS varchar(12)) + '|' + CAST(@PA AS varchar(12))
 + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix A') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix B') AS varchar(12))
 + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix C') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix D') AS varchar(12))
 + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix E') AS varchar(12))
 + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.deny3)') AS varchar(12)) + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.deny1)') AS varchar(12))
 + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.gone)') AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $adminId = [int]$ids[2]; $admin2Id = [int]$ids[3]; $completedId = [int]$ids[4]; $plannedId = [int]$ids[5]
    $evA = [int]$ids[6]; $evB = [int]$ids[7]; $evC = [int]$ids[8]; $evD = [int]$ids[9]; $evE = [int]$ids[10]; $deny3Id = [int]$ids[11]; $deny1Id = [int]$ids[12]; $goneId = [int]$ids[13]

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    $goneToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } '').Data.token
    Add-Case 'E4-00' 'Setup: three sign-ins (two organisers, one account to be deleted later), six events (SQL)' 'three tokens, six event ids' "admin=$([bool]$adminToken) adminB=$([bool]$admin2Token) gone=$([bool]$goneToken) org=$orgA,$orgB events=$evA,$evB,$evC,$evD,$evE" ($adminToken -and $admin2Token -and $goneToken -and $evA -gt 0 -and $evB -gt 0 -and $evC -gt 0 -and $evD -gt 0 -and $evE -gt 0)
    #endregion

    #region Anonymous: every endpoint refuses a request without a token
    $anon = @(
        @('GET', 'Ticket', 'GetTickets', 'eventId=1'), @('GET', 'Ticket', 'GetTicketById', 'eventId=1&id=1'), @('GET', 'Ticket', 'GetTicketTypes', ''), @('POST', 'Ticket', 'SaveTicket', 'eventId=1'),
        @('PUT', 'Ticket', 'UpdateTicket', 'eventId=1&id=1'), @('DELETE', 'Ticket', 'DeleteTicket', 'eventId=1&id=1'),
        @('GET', 'Discount', 'GetDiscounts', 'eventId=1'), @('GET', 'Discount', 'GetDiscountById', 'eventId=1&id=1'), @('GET', 'Discount', 'GetDiscountTickets', 'eventId=1'),
        @('GET', 'Discount', 'GetPricePreview', 'eventId=1&ticketId=1&quantity=1'), @('POST', 'Discount', 'SaveDiscount', 'eventId=1'), @('PUT', 'Discount', 'UpdateDiscount', 'eventId=1&id=1'),
        @('DELETE', 'Discount', 'DeleteDiscount', 'eventId=1&id=1'),
        @('GET', 'Registration', 'GetRegistrationSettings', 'eventId=1'), @('GET', 'Registration', 'GetRegistrationForm', 'eventId=1'), @('PUT', 'Registration', 'SaveRegistrationSettings', 'eventId=1'),
        @('PUT', 'Registration', 'SaveRegistrationForm', 'eventId=1'), @('DELETE', 'Registration', 'DeleteRegistrationQuestion', 'eventId=1&id=1'),
        @('GET', 'Invitation', 'GetInvitations', 'eventId=1'), @('GET', 'Invitation', 'GetShareLinks', 'eventId=1'), @('POST', 'Invitation', 'SendInvitation', 'eventId=1')
    )
    $anonStatus = @()
    foreach ($a in $anon)
    {
        $body = if ($a[0] -in 'POST', 'PUT') { @{ x = 1 } } else { $null }
        $anonStatus += "$($a[2])=$((Invoke-Api $a[0] $a[1] $a[2] $a[3] $body '').Status)"
    }
    Add-Case 'E4-01' 'All 21 endpoints without a token' 'all 401' ($anonStatus -join ' ') (@($anonStatus | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and $anonStatus.Count -eq 21)
    $wrongKey = New-ForgedToken $adminId $mail.admin 2 $orgA 'a-wrong-signing-key-of-more-than-thirty-two-characters-xx'
    $r = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $wrongKey
    Add-Case 'E4-01b' 'A token signed with another key is refused' '401' "$($r.Status)" ($r.Status -eq 401)
    #endregion

    #region Tickets
    $r = Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $adminToken
    $types = @{}; foreach ($t in @($r.Data)) { $types[$t.name] = [int]$t.id }
    Add-Case 'E4-10' 'Ticket types: the default set of the organisation is seeded on the first call' '200; Early Bird, General Admission, Student, VIP' "$($r.Status) $(@($r.Data | ForEach-Object { $_.name }) -join ', ')" ($r.Status -eq 200 -and $types.ContainsKey('General Admission') -and $types.ContainsKey('VIP') -and $types.ContainsKey('Early Bird') -and $types.ContainsKey('Student'))
    $typeGa = $types['General Admission']; $typeVip = $types['VIP']; $typeEb = $types['Early Bird']; $typeStu = $types['Student']
    $typeIdsA = @($r.Data | ForEach-Object { [int]$_.id })
    $rB = Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $admin2Token
    $type2 = [int](@($rB.Data)[0].id)
    $typeIdsB = @($rB.Data | ForEach-Object { [int]$_.id })
    $r = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $adminToken
    Add-Case 'E4-11' 'Tickets of a new event: empty page with the event header' "200; $prefix A, not completed, module on, 25 participants, ends $d3 12:00 UTC, total 0" "$($r.Status) $($r.Data.eventName) completed=$($r.Data.isCompleted) module=$($r.Data.isModuleEnabled) participants=$($r.Data.numberOfParticipants) end=$($r.Data.eventEndDate) $($r.Data.eventEndTime) $($r.Data.timeZoneId) total=$($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.isCompleted -eq $false -and $r.Data.isModuleEnabled -eq $true -and $r.Data.numberOfParticipants -eq 25 -and $r.Data.eventEndDate -eq $d3 -and $r.Data.eventEndTime -eq '12:00' -and $r.Data.timeZoneId -eq 'UTC' -and $r.Data.totalCount -eq 0)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeGa $true 25 10 1 10) $adminToken
    $tGa = [int]$r.Data
    $row = Get-Scalar "SELECT CAST(Price AS varchar(20)) + '|' + Barcode + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CONVERT(char(16), SalesEndUtc, 120) FROM Event.Ticket WHERE Id = $tGa"
    $barcodeGa = $row.Split('|')[1]
    Add-Case 'E4-12' 'Add a paid ticket: a server code TK + 10 characters, CreatedBy the signed-in user (legacy UserId), the sales end stored UTC' "201 Saved Successfully.; 25.00|TK..........|$adminId|$d2 09:00" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -match "^25\.00\|TK[0-9A-HJKMNP-TV-Z]{10}\|$adminId\|$d2 09:00$")
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeVip $false 99 10 1 4) $adminToken
    $tVip = [int]$r.Data
    $row = Get-Scalar "SELECT CAST(Price AS varchar(20)) + '|' + CAST(IsPaid AS varchar(1)) FROM Event.Ticket WHERE Id = $tVip"
    Add-Case 'E4-13' 'Add a free ticket: a price sent for it is not stored' '201; 0.00|0' "$($r.Status) $row" ($r.Status -eq 201 -and $row -match '^0?\.00\|0$')
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeGa $true 5 1 1 1) $adminToken
    Add-Case 'E4-14' 'A second ticket of the same type (-1)' '409 This Event Already Has A Ticket Of This Ticket Type.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'This Event Already Has A Ticket Of This Ticket Type.')
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeEb $true 10 6) $adminToken
    Add-Case 'E4-15' 'Quantities above the 25 participants: 10 + 10 + 6 (-10)' '422 The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event.')
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeEb $true 10 0 2 20) $adminToken
    $tEb = [int]$r.Data
    Add-Case 'E4-16' 'An unlimited ticket (quantity 0) is not counted in the capacity' '201' "$($r.Status)" ($r.Status -eq 201)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $type2 $false $null 1 1 1) $adminToken
    Add-Case 'E4-17' 'A ticket type of another organisation (-2)' '422 The Selected Ticket Type Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Ticket Type Is Not Valid.')
    $late = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $true 20 5 1 5 $d3 '12:01') $adminToken
    $pastBody = Ticket-Body $typeStu $true 20 5; $pastBody.salesStartDate = $lastWeek; $pastBody.salesEndDate = $yesterday
    $past = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" $pastBody $adminToken
    Add-Case 'E4-18' 'Sales ending after the event, or in the past (-5)' '422 and 422 The Sales Period Must End In The Future And No Later Than The End Of The Event.' "$($late.Status) $($past.Status) $($late.Message)" ($late.Status -eq 422 -and $past.Status -eq 422 -and $late.Message -eq 'The Sales Period Must End In The Future And No Later Than The End Of The Event.')
    $badEnd = Ticket-Body $typeStu $true 20 5; $badEnd.salesEndDate = $d1; $badEnd.salesEndTime = '08:00'
    $badDate = Ticket-Body $typeStu $true 20 5; $badDate.salesStartDate = '01/02/2030'
    $badDesc = Ticket-Body $typeStu $false $null 1 1 1; $badDesc.description = ('d' * 501)
    $bad = @(@('no type', (Ticket-Body 0 $false $null 1 1 1)), @('paid without price', (Ticket-Body $typeStu $true $null 5)), @('quantity 100000', (Ticket-Body $typeStu $false $null 100000 1 1)),
             @('end before start', $badEnd), @('min above max', (Ticket-Body $typeStu $false $null 5 4 3)), @('max above quantity', (Ticket-Body $typeStu $false $null 5 1 6)), @('bad date', $badDate),
             @('per order 101', (Ticket-Body $typeStu $false $null 0 1 101)), @('price 1000000', (Ticket-Body $typeStu $true 1000000 5)), @('description 501', $badDesc), @('quantity -1', (Ticket-Body $typeStu $false $null -1 1 1)))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-19' 'Invalid ticket forms (no type, paid without price, quantity 100000 and -1, end before start, min above max, max above quantity, bad date, per order 101, price 1000000, description 501)' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $badStatus.Count -eq 11)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evD" (Ticket-Body $typeGa $false $null 1 1 1) $adminToken
    Add-Case 'E4-20' 'Add a ticket to an event of another organisation' '404 No Record Found.' "$($r.Status) $($r.Message)" ($r.Status -eq 404 -and $r.Message -eq 'No Record Found.')
    $r = Invoke-Api 'GET' 'Ticket' 'GetTicketById' "eventId=$evA&id=$tGa" $null $adminToken
    $names = @($r.Data.PSObject.Properties | ForEach-Object { $_.Name })
    $want = 'id', 'name', 'isPaid', 'price', 'quantity', 'ticketTypeId', 'description', 'salesStartDate', 'salesStartTime', 'salesEndDate', 'salesEndTime', 'minPerOrder', 'maxPerOrder', 'barcode'
    $r2 = Invoke-Api 'GET' 'Ticket' 'GetTicketById' "eventId=$evA&id=$tGa" $null $admin2Token
    Add-Case 'E4-21' 'View a ticket: the fields the frontend reads; another organisation 404' "200 $($want -join ', '); 404" "$($r.Status) $($names -join ', ') $($r.Data.salesEndDate) $($r.Data.salesEndTime); $($r2.Status)" ($r.Status -eq 200 -and @($want | Where-Object { $names -notcontains $_ }).Count -eq 0 -and $r.Data.name -eq 'General Admission' -and $r.Data.salesEndDate -eq $d2 -and $r.Data.salesEndTime -eq '09:00' -and $r2.Status -eq 404)
    $r = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 30 10 1 10) $adminToken
    $row = Get-Scalar "SELECT CAST(Price AS varchar(20)) + '|' + Barcode + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.Ticket WHERE Id = $tGa"
    Add-Case 'E4-22' 'Update a ticket: the code does not change' "200 Updated Successfully.; 30.00|$barcodeGa|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $row -eq "30.00|$barcodeGa|$adminId")
    $u1 = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeVip $true 30 10 1 10) $adminToken
    $u2 = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=999999999" (Ticket-Body $typeGa $true 30 10 1 10) $adminToken
    $u3 = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 1 10 1 10) $admin2Token
    Add-Case 'E4-23' 'Update to a used type (409), an unknown ticket (404), from another organisation (404)' '409 404 404' "$($u1.Status) $($u2.Status) $($u3.Status)" ($u1.Status -eq 409 -and $u2.Status -eq 404 -and $u3.Status -eq 404)
    $l1 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $adminToken
    $l2 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA&sortBy=price&sortDescending=true" $null $adminToken
    $l3 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA&search=Ge" $null $adminToken
    $l4 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA&pageSize=1&pageNumber=2" $null $adminToken
    $o1 = @($l1.Data.items | ForEach-Object { $_.name }) -join ','; $o2s = @($l2.Data.items | ForEach-Object { $_.name }) -join ','
    Add-Case 'E4-24' 'Ticket list: name order, price descending, prefix search, page 2 of size 1' 'Early Bird,General Admission,VIP / General Admission,Early Bird,VIP / General Admission / General Admission, 3 pages' "$o1 / $o2s / $(@($l3.Data.items | ForEach-Object { $_.name }) -join ',') / $($l4.Data.items[0].name), $($l4.Data.totalPages) pages" ($o1 -eq 'Early Bird,General Admission,VIP' -and $o2s -eq 'General Admission,Early Bird,VIP' -and $l3.Data.totalCount -eq 1 -and $l4.Data.items[0].name -eq 'General Admission' -and $l4.Data.totalPages -eq 3)
    $badStatus = @(@('eventId 0', 'eventId=0'), @('page size 101', "eventId=$evA&pageSize=101"), @('sort with symbols', "eventId=$evA&sortBy=name;drop"), @('search 101', "eventId=$evA&search=$('s' * 101)")) | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'Ticket' 'GetTickets' $_[1] $null $adminToken).Status)" }
    $r = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $admin2Token
    Add-Case 'E4-25' 'Invalid list queries (400) and the list of another organisation (404)' 'all 400; 404' "$($badStatus -join ' '); $($r.Status)" (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $badStatus.Count -eq 4 -and $r.Status -eq 404)
    $r = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA&pageSize=100&search=$('s' * 100)" $null $adminToken
    Add-Case 'E4-25b' 'List boundaries: page size 100 and a search of exactly 100 characters are accepted' '200, no row' "$($r.Status) total=$($r.Data.totalCount) pageSize=$($r.Data.pageSize)" ($r.Status -eq 200 -and $r.Data.totalCount -eq 0 -and $r.Data.pageSize -eq 100)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $true 20 5) $adminToken
    $tStu = [int]$r.Data
    #endregion

    #region Ticket boundaries and the 50-ticket limit (event E: 99999 participants; 50 extra ticket types inserted by SQL into this run's organisation)
    Invoke-Sql "INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) SELECT $orgA, 8, N'E2E TT ' + RIGHT('00' + CAST(n AS varchar(3)), 2) + N' $tag', SYSUTCDATETIME(), NULL FROM (SELECT TOP (50) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS x;" | Out-Null
    $extraTypes = @((Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $adminToken).Data | Where-Object { $_.name -like "E2E TT * $tag" } | ForEach-Object { [int]$_.id })
    $big = Ticket-Body $typeGa $true 999999.99 99999 1 100; $big.description = ('d' * 500)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evE" $big $adminToken
    $tBig = [int]$r.Data
    $row = Get-Scalar "SELECT CAST(Price AS varchar(20)) + '|' + CAST(Quantity AS varchar(8)) + '|' + CAST(LEN(Description) AS varchar(8)) + '|' + CAST(MaxPerOrder AS varchar(8)) FROM Event.Ticket WHERE Id = $tBig"
    Add-Case 'E4-26' 'Ticket maximums are stored: price 999999.99, quantity 99999, description 500 characters, 100 per order' '201; 999999.99|99999|500|100' "$($r.Status) $row" ($r.Status -eq 201 -and $row -eq '999999.99|99999|500|100' -and $extraTypes.Count -eq 50)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evE" (Ticket-Body $typeVip $true 50 0 1 5) $adminToken
    $tPaidE = [int]$r.Data
    $fill = New-Object System.Collections.Generic.List[int]
    foreach ($typeId in @($extraTypes | Select-Object -First 48)) { $x = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evE" (Ticket-Body $typeId $false $null 0 1 5) $adminToken; $fill.Add($x.Status) }
    $liveE = Get-Scalar "SELECT COUNT(*) FROM Event.Ticket WHERE EventId = $evE AND IsDeleted = 0"
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evE" (Ticket-Body $extraTypes[48] $false $null 0 1 5) $adminToken
    $liveE2 = Get-Scalar "SELECT COUNT(*) FROM Event.Ticket WHERE EventId = $evE AND IsDeleted = 0"
    Add-Case 'E4-27' 'An event holds at most 50 tickets (-8): 50 are saved (the big one, a paid one and 48 free ones), the 51st is refused' "48 x 201, 50 live; 51st 422 An Event Can Have At Most 50 Tickets., still 50 live" "fill=$(@($fill | Select-Object -Unique) -join ',') x$($fill.Count) live=$liveE; $($r.Status) $($r.Message) live=$liveE2" (@($fill | Where-Object { $_ -ne 201 }).Count -eq 0 -and $fill.Count -eq 48 -and $liveE -eq '50' -and $r.Status -eq 422 -and $r.Message -eq 'An Event Can Have At Most 50 Tickets.' -and $liveE2 -eq '50' -and $tPaidE -gt 0)
    $l = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evE&pageSize=100" $null $adminToken
    $lp = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evE&pageSize=20&pageNumber=3" $null $adminToken
    Add-Case 'E4-28' 'A list of 50 tickets: page size 100 returns all 50; page 3 of size 20 returns 10 (server paging)' '200 total 50, 50 rows; 200 10 rows, 3 pages' "$($l.Status) total=$($l.Data.totalCount) rows=$(@($l.Data.items).Count); $($lp.Status) rows=$(@($lp.Data.items).Count) pages=$($lp.Data.totalPages)" ($l.Status -eq 200 -and $l.Data.totalCount -eq 50 -and @($l.Data.items).Count -eq 50 -and $lp.Status -eq 200 -and @($lp.Data.items).Count -eq 10 -and $lp.Data.totalPages -eq 3)
    #endregion

    #region Discounts and the price preview
    $r = Invoke-Api 'GET' 'Discount' 'GetDiscountTickets' "eventId=$evA" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Discount' 'GetDiscountTickets' "eventId=$evA" $null $admin2Token
    Add-Case 'E4-30' 'Tickets of the discount form; another organisation gets an empty list' '200 Early Bird,General Admission,Student,VIP; 200 empty' "$($r.Status) $(@($r.Data | ForEach-Object { $_.name }) -join ','); $($r2.Status) $(@($r2.Data).Count)" ($r.Status -eq 200 -and (@($r.Data | ForEach-Object { $_.name }) -join ',') -eq 'Early Bird,General Admission,Student,VIP' -and $r2.Status -eq 200 -and @($r2.Data).Count -eq 0)
    $r = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken
    Add-Case 'E4-31' 'Discounts of the event: empty page with the header' "200; $prefix A; module on; total 0" "$($r.Status) $($r.Data.eventName) $($r.Data.isModuleEnabled) $($r.Data.totalCount)" ($r.Status -eq 200 -and $r.Data.eventName -eq "$prefix A" -and $r.Data.isModuleEnabled -eq $true -and $r.Data.totalCount -eq 0)
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tGa 'EARLY' 10) $adminToken
    $dEarly = [int]$r.Data
    $row = Get-Scalar "SELECT d.Code + '|' + (SELECT STRING_AGG(CAST(x.FromNumber AS varchar(12)) + '-' + CAST(x.ToNumber AS varchar(12)), ',') FROM Event.DiscountRange AS x WHERE x.DiscountId = d.Id) + '|' + CAST(d.CreatedBy AS varchar(12)) FROM Event.Discount AS d WHERE d.Id = $dEarly"
    Add-Case 'E4-32' 'Add a percentage discount for all the tickets of a ticket' "201 Saved Successfully.; EARLY|1-2147483647|$adminId" "$($r.Status) $($r.Message) $row" ($r.Status -eq 201 -and $r.Message -eq 'Saved Successfully.' -and $row -eq "EARLY|1-2147483647|$adminId")
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tEb 'early' 10) $adminToken
    Add-Case 'E4-33' 'The same code in another case (-1)' '409 A Discount With This Code Already Exists For This Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'A Discount With This Code Already Exists For This Event.')
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tGa 'TWO' 5 2 '1,2') $adminToken
    Add-Case 'E4-34' 'Ticket numbers that already have a discount (-11)' '409 Some Of These Tickets Already Have Another Discount.' "$($r.Status) $($r.Message)" ($r.Status -eq 409 -and $r.Message -eq 'Some Of These Tickets Already Have Another Discount.')
    $f1 = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tVip 'FREE' 10) $adminToken
    $f2 = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tStu 'BIG' 20) $adminToken
    Add-Case 'E4-35' 'A discount on a free ticket, or a reduction not below the price (-12)' '422 and 422 The Discount Must Be Less Than The Ticket Price.' "$($f1.Status) $($f2.Status) $($f2.Message)" ($f1.Status -eq 422 -and $f2.Status -eq 422 -and $f2.Message -eq 'The Discount Must Be Less Than The Ticket Price.')
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tStu 'RANGE' 5 3 '4-6') $adminToken
    Add-Case 'E4-36' 'Ticket numbers above the ticket quantity of 5 (-13)' '422 The Ticket Numbers Cannot Exceed The Ticket Quantity.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Ticket Numbers Cannot Exceed The Ticket Quantity.')
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body 999999999 'NONE' 10) $adminToken
    Add-Case 'E4-37' 'A ticket that is not of the event (-2)' '422 The Selected Ticket Is Not Valid.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Selected Ticket Is Not Valid.')
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tStu 'STU' 5 3 '1-2') $adminToken
    $dStu = [int]$r.Data
    $r2 = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" @{ ticketId = $tEb; code = 'B2G1'; offerType = 1; buyQuantity = 2; getQuantity = 1; value = 99; appliesTo = 1; ticketNumbers = '1' } $adminToken
    $dB2g1 = [int]$r2.Data
    $row = Get-Scalar "SELECT ISNULL(CAST(Value AS varchar(20)), 'null') + '|' + ISNULL(CAST(AppliesTo AS varchar(4)), 'null') + '|' + ISNULL(TicketNumbers, 'null') FROM Event.Discount WHERE Id = $dB2g1"
    Add-Case 'E4-38' 'A reduction on ticket numbers 1-2, and a buy 2 get 1 free offer (its other fields are not stored)' '201 and 201; null|null|null' "$($r.Status) $($r2.Status) $row" ($r.Status -eq 201 -and $r2.Status -eq 201 -and $row -eq 'null|null|null')
    $bad = @(@('no code', (Percent-Body $tGa '' 10)), @('code with space', (Percent-Body $tGa 'A B' 10)), @('offer 4', @{ ticketId = $tGa; code = 'X'; offerType = 4 }), @('percent 101', (Percent-Body $tGa 'X' 101)),
             @('no applies to', @{ ticketId = $tGa; code = 'X'; offerType = 2; value = 1 }), @('numbers 0,1', (Amount-Body $tGa 'X' 1 2 '0,1')), @('range 5-1', (Amount-Body $tGa 'X' 1 3 '5-1')),
             @('buy 0', @{ ticketId = $tGa; code = 'X'; offerType = 1; buyQuantity = 0; getQuantity = 1 }), @('valid to before from', @{ ticketId = $tGa; code = 'X'; offerType = 3; value = 5; appliesTo = 1; validFrom = $d2; validTo = $d1 }),
             @('usage 0', @{ ticketId = $tGa; code = 'X'; offerType = 3; value = 5; appliesTo = 1; usageLimit = 0 }),
             @('code 31 characters', (Percent-Body $tGa ('C' * 31) 10)), @('numbers 31 characters', (Amount-Body $tGa 'X' 1 2 '1,2,3,4,5,6,7,8,9,10,11,12,1000')), @('usage 100000', @{ ticketId = $tGa; code = 'X'; offerType = 3; value = 5; appliesTo = 1; usageLimit = 100000 }),
             @('buy 100', @{ ticketId = $tGa; code = 'X'; offerType = 1; buyQuantity = 100; getQuantity = 1 }), @('amount 1000000', (Amount-Body $tGa 'X' 1000000)))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-39' 'Invalid discount forms (15 kinds, including a code and ticket numbers of 31 characters, usage 100000, buy 100, reduction 1000000)' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $badStatus.Count -eq 15)
    $r = Invoke-Api 'GET' 'Discount' 'GetDiscountById' "eventId=$evA&id=$dStu" $null $adminToken
    $names = @($r.Data.PSObject.Properties | ForEach-Object { $_.Name })
    $want = 'id', 'code', 'ticketId', 'ticketName', 'offerType', 'buyQuantity', 'getQuantity', 'value', 'appliesTo', 'ticketNumbers', 'validFrom', 'validTo', 'usageLimit'
    $r2 = Invoke-Api 'GET' 'Discount' 'GetDiscountById' "eventId=$evA&id=$dStu" $null $admin2Token
    Add-Case 'E4-40' 'View a discount: the fields the frontend reads; another organisation 404' "200 $($want -join ', '); 404" "$($r.Status) $($names -join ', ') $($r.Data.ticketName) $($r.Data.ticketNumbers); $($r2.Status)" ($r.Status -eq 200 -and @($want | Where-Object { $names -notcontains $_ }).Count -eq 0 -and $r.Data.ticketName -eq 'Student' -and $r.Data.ticketNumbers -eq '1-2' -and $r2.Status -eq 404)
    $r = Invoke-Api 'PUT' 'Discount' 'UpdateDiscount' "eventId=$evA&id=$dEarly" (Percent-Body $tGa 'EARLY' 50) $adminToken
    $r2 = Invoke-Api 'PUT' 'Discount' 'UpdateDiscount' "eventId=$evA&id=$dEarly" (Percent-Body $tGa 'HACK' 1) $admin2Token
    $row = Get-Scalar "SELECT Code + '|' + CAST(Value AS varchar(20)) + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.Discount WHERE Id = $dEarly"
    Add-Case 'E4-41' 'Update a discount; another organisation 404 and nothing changed' "200 Updated Successfully.; 404; EARLY|50.00|$adminId" "$($r.Status) $($r.Message); $($r2.Status); $row" ($r.Status -eq 200 -and $r.Message -eq 'Updated Successfully.' -and $r2.Status -eq 404 -and $row -eq "EARLY|50.00|$adminId")
    $l1 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken
    $l2 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA&sortDescending=true" $null $adminToken
    $l3 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA&search=ST" $null $adminToken
    $o1 = @($l1.Data.items | ForEach-Object { $_.code }) -join ','; $o2s = @($l2.Data.items | ForEach-Object { $_.code }) -join ','
    Add-Case 'E4-42' 'Discount list: code order, descending, prefix search' 'B2G1,EARLY,STU / STU,EARLY,B2G1 / STU' "$o1 / $o2s / $(@($l3.Data.items | ForEach-Object { $_.code }) -join ',')" ($o1 -eq 'B2G1,EARLY,STU' -and $o2s -eq 'STU,EARLY,B2G1' -and (@($l3.Data.items | ForEach-Object { $_.code }) -join ',') -eq 'STU')
    $p1 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=3" $null $adminToken
    $p2 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tEb&quantity=7" $null $adminToken
    $p3 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tStu&quantity=3" $null $adminToken
    $p4 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tVip&quantity=2" $null $adminToken
    $pv = "$($p1.Data.ticketAmount)/$($p1.Data.discountAmount)/$($p1.Data.totalAmount)/$($p1.Data.discountCodes) $($p2.Data.ticketAmount)/$($p2.Data.discountAmount)/$($p2.Data.totalAmount)/$($p2.Data.discountCodes) $($p3.Data.ticketAmount)/$($p3.Data.discountAmount)/$($p3.Data.totalAmount)/$($p3.Data.discountCodes) $($p4.Data.totalAmount)"
    Add-Case 'E4-43' 'Price preview: 50% x3 of 30; buy 2 get 1 free x7 of 10; reduction 5 on numbers 1-2 x3 of 20; free x2' '90.00/45.00/45.00/EARLY 70.00/20.00/50.00/B2G1 60.00/10.00/50.00/STU 0.00' $pv ("$($p1.Status)$($p2.Status)$($p3.Status)$($p4.Status)" -eq '200200200200' -and $pv -eq '90.00/45.00/45.00/EARLY 70.00/20.00/50.00/B2G1 60.00/10.00/50.00/STU 0.00')
    $q1 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=11" $null $adminToken
    $q2 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=2" $null $admin2Token
    $q3 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=101" $null $adminToken
    Add-Case 'E4-44' 'Preview above the tickets per order (-14), from another organisation, quantity 101' '422 The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.; 404; 400' "$($q1.Status) $($q1.Message); $($q2.Status); $($q3.Status)" ($q1.Status -eq 422 -and $q1.Message -eq 'The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.' -and $q2.Status -eq 404 -and $q3.Status -eq 400)
    $stuBody = Amount-Body $tStu 'STU' 5 3 '1-2'; $stuBody.validFrom = $lastWeek; $stuBody.validTo = $yesterday
    $r = Invoke-Api 'PUT' 'Discount' 'UpdateDiscount' "eventId=$evA&id=$dStu" $stuBody $adminToken
    $p3 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tStu&quantity=3" $null $adminToken
    Add-Case 'E4-45' 'A discount whose validity ended yesterday does not apply' '200; total 60, no code' "$($r.Status); $($p3.Data.totalAmount) $($p3.Data.discountCodes)" ($r.Status -eq 200 -and $p3.Data.totalAmount -eq 60 -and $null -eq $p3.Data.discountCodes)
    $r = Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evA&id=$dB2g1" $null $adminToken
    $flag = Get-Scalar "SELECT CAST(IsDeleted AS varchar(1)) FROM Event.Discount WHERE Id = $dB2g1"
    $r2 = Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evA&id=$dB2g1" $null $adminToken
    Add-Case 'E4-46' 'Delete a discount (soft), a second delete is not found' '200 Deleted Successfully.; 1; 404' "$($r.Status) $($r.Message); $flag; $($r2.Status)" ($r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $flag -eq '1' -and $r2.Status -eq 404)
    $r = Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tStu" $null $adminToken
    $flags = Get-Scalar "SELECT CAST(t.IsDeleted AS varchar(1)) + '|' + CAST(d.IsDeleted AS varchar(1)) FROM Event.Ticket AS t INNER JOIN Event.Discount AS d ON d.TicketId = t.Id WHERE t.Id = $tStu"
    $r2 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken
    Add-Case 'E4-47' 'Delete a ticket: its discounts go with it' '200 Deleted Successfully.; 1|1; the list has EARLY only' "$($r.Status) $($r.Message); $flags; $(@($r2.Data.items | ForEach-Object { $_.code }) -join ',')" ($r.Status -eq 200 -and $flags -eq '1|1' -and (@($r2.Data.items | ForEach-Object { $_.code }) -join ',') -eq 'EARLY')
    # Boundaries on event E: a 30-character code, 30 characters of ticket numbers, the largest reduction, 100 percent, usage 99999
    $nums30 = '1,2,3,4,5,6,7,8,9,10,11,12,100'
    $amtMax = Amount-Body $tBig 'REDUCTION' 999999.98 2 $nums30
    $r = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evE" $amtMax $adminToken
    $dAmtMax = [int]$r.Data
    $pctMax = Percent-Body $tPaidE ('A' * 30) 100; $pctMax.usageLimit = 99999; $pctMax.validFrom = $yesterday; $pctMax.validTo = $d3
    $r2 = Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evE" $pctMax $adminToken
    $dPctMax = [int]$r2.Data
    $row = Get-Scalar "SELECT CAST(LEN(Code) AS varchar(4)) + '|' + ISNULL(CAST(UsageLimit AS varchar(8)), 'null') + '|' + CAST(Value AS varchar(20)) FROM Event.Discount WHERE Id = $dPctMax"
    $row2 = Get-Scalar "SELECT CAST(LEN(TicketNumbers) AS varchar(4)) + '|' + CAST(Value AS varchar(20)) FROM Event.Discount WHERE Id = $dAmtMax"
    Add-Case 'E4-48' 'Discount maximums are stored: code of 30 characters, usage limit 99999, 100 percent; ticket numbers of 30 characters, a reduction of 999999.98 of a 999999.99 ticket' "201 and 201; 30|99999|100.00; 30|999999.98" "$($r.Status) $($r2.Status); $row; $row2" ($r.Status -eq 201 -and $r2.Status -eq 201 -and $row -eq '30|99999|100.00' -and $row2 -eq '30|999999.98')
    $p1 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evE&ticketId=$tBig&quantity=3" $null $adminToken
    $p2 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evE&ticketId=$tPaidE&quantity=2" $null $adminToken
    $p3 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evE&ticketId=$tBig&quantity=100" $null $adminToken
    $pv = "$($p1.Data.ticketAmount)/$($p1.Data.discountAmount)/$($p1.Data.totalAmount) $($p2.Data.ticketAmount)/$($p2.Data.discountAmount)/$($p2.Data.totalAmount) $($p3.Data.ticketAmount)/$($p3.Data.totalAmount)"
    Add-Case 'E4-49' 'Price preview with the largest amounts: 3 x 999999.99 less 3 x 999999.98; 100 percent off 2 x 50; quantity 100 of the big ticket (numbers 1-12 and 100 reduced)' '2999999.97/2999999.94/0.03 100.00/100.00/0.00 99999999.00/86999999.26' $pv ("$($p1.Status)$($p2.Status)$($p3.Status)" -eq '200200200' -and $pv -like '2999999.97/2999999.94/0.03 100.00/100.00/0.00 99999999.00/*' -and [Math]::Round([decimal]$p3.Data.totalAmount, 2) -eq [decimal]86999999.26)
    #endregion

    #region Registration settings
    $r = Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $adminToken
    Add-Case 'E4-50' 'Registration settings of a new event: off, no period, no limit, the event dates' "200; false null null 0; $d3 $d3" "$($r.Status); $($r.Data.isRegistrationEnabled) $($r.Data.startDate) $($r.Data.endDate) $($r.Data.maxRegistrations); $($r.Data.eventStartDate) $($r.Data.eventEndDate)" ($r.Status -eq 200 -and $r.Data.isRegistrationEnabled -eq $false -and $null -eq $r.Data.startDate -and $r.Data.maxRegistrations -eq 0 -and $r.Data.eventEndDate -eq $d3 -and $r.Data.eventName -eq "$prefix A")
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 20 } $adminToken
    $r2 = Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $adminToken
    Add-Case 'E4-51' 'Open registration from today to the event day, at most 20' "200 Saved Successfully.; true $d0 $d3 20" "$($r.Status) $($r.Message); $($r2.Data.isRegistrationEnabled) $($r2.Data.startDate) $($r2.Data.endDate) $($r2.Data.maxRegistrations)" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.' -and $r2.Data.isRegistrationEnabled -eq $true -and $r2.Data.startDate -eq $d0 -and $r2.Data.endDate -eq $d3 -and $r2.Data.maxRegistrations -eq 20)
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d4; maxRegistrations = 20 } $adminToken
    Add-Case 'E4-52' 'A registration period ending after the event (-5)' '422 The Registration Period Must End No Later Than The End Date Of The Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'The Registration Period Must End No Later Than The End Date Of The Event.')
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; startDate = $d0; endDate = $d4; maxRegistrations = 0 } $adminToken
    $row = Get-Scalar "SELECT CAST(IsRegistrationEnabled AS varchar(1)) + '|' + ISNULL(CONVERT(varchar(10), StartDate, 23), 'null') + '|' + ISNULL(CONVERT(varchar(10), EndDate, 23), 'null') + '|' + CAST(UpdatedBy AS varchar(12)) FROM Event.RegistrationSetting WHERE EventId = $evA"
    Add-Case 'E4-53' 'Closing registration clears the period' "200; 0|null|null|$adminId" "$($r.Status); $row" ($r.Status -eq 200 -and $row -eq "0|null|null|$adminId")
    $bad = @(@('open without dates', @{ isRegistrationEnabled = $true; maxRegistrations = 0 }), @('end before start', @{ isRegistrationEnabled = $true; startDate = $d2; endDate = $d1; maxRegistrations = 0 }), @('max -1', @{ isRegistrationEnabled = $false; maxRegistrations = -1 }), @('bad date', @{ isRegistrationEnabled = $true; startDate = '2030-13-01'; endDate = $d1; maxRegistrations = 0 }), @('max 100000', @{ isRegistrationEnabled = $false; maxRegistrations = 100000 }))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-54' 'Invalid registration settings (open without dates, end before start, max -1, bad date, max 100000)' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $badStatus.Count -eq 5)
    $r = Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $admin2Token
    $r2 = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $admin2Token
    Add-Case 'E4-55' 'Another organisation reads or saves the settings' '404 and 404' "$($r.Status) $($r2.Status)" ($r.Status -eq 404 -and $r2.Status -eq 404)
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evE" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 99999 } $adminToken
    $r2 = Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evE" $null $adminToken
    Add-Case 'E4-56' 'Boundary: a registration limit of 99999 is stored' '200; 99999' "$($r.Status); $($r2.Data.maxRegistrations)" ($r.Status -eq 200 -and $r2.Data.maxRegistrations -eq 99999)
    #endregion

    #region Registration form
    $r = Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken
    Add-Case 'E4-60' 'The form of a new event: no title, no question, module on' "200; null; 0; true; $prefix A" "$($r.Status); $($r.Data.title); $(@($r.Data.questions).Count); $($r.Data.isModuleEnabled); $($r.Data.eventName)" ($r.Status -eq 200 -and $null -eq $r.Data.title -and @($r.Data.questions).Count -eq 0 -and $r.Data.isModuleEnabled -eq $true -and $r.Data.eventName -eq "$prefix A")
    $form = @{ title = ' Sign Up '; description = 'Tell us more.'; questions = @(@{ id = 0; label = 'Shirt Size'; inputType = 3; options = 'S,M,L'; isRequired = $true }, @{ id = 0; label = 'Notes'; inputType = 1; options = 'ignored'; isRequired = $false }, @{ id = 0; label = 'Birthday'; inputType = 4; options = $null; isRequired = $false }) }
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" $form $adminToken
    $r2 = Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken
    $qs = @($r2.Data.questions)
    Add-Case 'E4-61' 'Save a form of three questions: title trimmed, order kept, the values of a text field not stored' '200 Saved Successfully.; Sign Up; Shirt Size(3,S,M,L),Notes(1,),Birthday(4,)' "$($r.Status) $($r.Message); $($r2.Data.title); $(@($qs | ForEach-Object { "$($_.label)($($_.inputType),$($_.options))" }) -join ',')" ($r.Status -eq 200 -and $r.Message -eq 'Saved Successfully.' -and $r2.Data.title -eq 'Sign Up' -and (@($qs | ForEach-Object { "$($_.label)($($_.inputType),$($_.options))" }) -join ',') -eq 'Shirt Size(3,S,M,L),Notes(1,),Birthday(4,)')
    $qShirt = [int]$qs[0].id; $qNotes = [int]$qs[1].id; $qBirth = [int]$qs[2].id
    $form2 = @{ title = 'Sign Up'; description = $null; questions = @(@{ id = $qBirth; label = 'Birth Date'; inputType = 4; isRequired = $true }, @{ id = $qShirt; label = 'Shirt Size'; inputType = 2; options = 'S,M'; isRequired = $true }, @{ id = 0; label = 'Diet'; inputType = 1; isRequired = $false }) }
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" $form2 $adminToken
    $qs = @((Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken).Data.questions)
    $notes = Get-Scalar "SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE Id = $qNotes"
    Add-Case 'E4-62' 'Save again: reordered, renamed, one removed, one added; the kept questions keep their ids' "200; Birth Date($qBirth),Shirt Size($qShirt),Diet(new); Notes gone" "$($r.Status); $(@($qs | ForEach-Object { "$($_.label)($($_.id))" }) -join ','); notes rows=$notes" ($r.Status -eq 200 -and $qs[0].id -eq $qBirth -and $qs[0].label -eq 'Birth Date' -and $qs[1].id -eq $qShirt -and $qs[1].options -eq 'S,M' -and $qs[2].label -eq 'Diet' -and $notes -eq '0')
    $qDiet = [int]$qs[2].id
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" @{ questions = @(@{ id = 999999999; label = 'X'; inputType = 1; isRequired = $false }) } $adminToken
    Add-Case 'E4-63' 'A question id that is not of the event (-2)' '422 A Question Of The Form Does Not Belong To This Event.' "$($r.Status) $($r.Message)" ($r.Status -eq 422 -and $r.Message -eq 'A Question Of The Form Does Not Belong To This Event.')
    $bad = @(@('same label twice', @{ questions = @(@{ label = 'A'; inputType = 1 }, @{ label = 'a'; inputType = 1 }) }), @('31 questions', @{ questions = @(1..31 | ForEach-Object { @{ label = "Q$_"; inputType = 1 } }) }),
             @('dropdown one value', @{ questions = @(@{ label = 'A'; inputType = 3; options = 'Only' }) }), @('input type 5', @{ questions = @(@{ label = 'A'; inputType = 5 }) }), @('title 101', @{ title = ('t' * 101); questions = @() }),
             @('description 151', @{ description = ('d' * 151); questions = @() }), @('label 101', @{ questions = @(@{ label = ('l' * 101); inputType = 1 }) }),
             @('21 values', @{ questions = @(@{ label = 'A'; inputType = 3; options = ((1..21 | ForEach-Object { "v$_" }) -join ',') }) }), @('value of 51 characters', @{ questions = @(@{ label = 'A'; inputType = 2; options = ('v' * 51) + ',w' }) }),
             @('negative question id', @{ questions = @(@{ id = -1; label = 'A'; inputType = 1 }) }), @('values of 1019 characters (20 x 50)', @{ questions = @(@{ label = 'A'; inputType = 3; options = ((1..20 | ForEach-Object { ('v' * 48) + ('{0:00}' -f $_) }) -join ',') }) }))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-64' 'Invalid forms (same label, 31 questions, one dropdown value, type 5, title 101, description 151, label 101, 21 values, a value of 51 characters, negative id, 20 values of 50 characters = 1019 characters, over the 1000-character column)' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $badStatus.Count -eq 11)
    $r0 = Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qDiet" $null $admin2Token
    $r = Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qDiet" $null $adminToken
    $r2 = Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qDiet" $null $adminToken
    Add-Case 'E4-65' 'Delete a question: another organisation 404, then 200, then 404' '404; 200 Deleted Successfully.; 404' "$($r0.Status); $($r.Status) $($r.Message); $($r2.Status)" ($r0.Status -eq 404 -and $r.Status -eq 200 -and $r.Message -eq 'Deleted Successfully.' -and $r2.Status -eq 404)
    # Boundary: the largest form (30 questions, a 100-character field name, 20 values of 50 characters, title 100, description 150)
    $bigQs = @(@{ id = 0; label = ('L' * 100); inputType = 3; options = ((1..20 | ForEach-Object { if ($_ -eq 1) { ('v' * 48) + '01' } else { ('v' * 47) + ('{0:00}' -f $_) } }) -join ','); isRequired = $true }) + @(2..30 | ForEach-Object { @{ id = 0; label = "Question $_"; inputType = 1; isRequired = $false } })
    $r = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evE" @{ title = ('T' * 100); description = ('D' * 150); questions = $bigQs } $adminToken
    $g = Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evE" $null $adminToken
    $q1 = @($g.Data.questions)[0]
    $optList = if ($q1 -and $q1.options) { @($q1.options.Split(',')) } else { @() }
    $optLen = if ($q1 -and $q1.options) { $q1.options.Length } else { 0 }
    $labelLen = if ($q1 -and $q1.label) { $q1.label.Length } else { 0 }
    $titleLen = if ($g.Data.title) { $g.Data.title.Length } else { 0 }
    $descLen = if ($g.Data.description) { $g.Data.description.Length } else { 0 }
    $firstLen = if ($optList.Count -gt 0) { $optList[0].Length } else { 0 }
    Add-Case 'E4-66' 'Boundary: the largest form is stored and read back (30 questions, field name of 100, 20 values and 1000 characters of values, title 100, description 150)' '200; 30 questions; 100; 20 values (the first of 50, the others of 49: 1000 characters in all, the column limit); 100; 150' "$($r.Status) $($r.Message) $(if ($r.Status -ne 200) { $r.Raw.Substring(0, [Math]::Min(300, $r.Raw.Length)) }); $(@($g.Data.questions).Count) questions; label=$labelLen; values=$($optList.Count) first=$firstLen total=$optLen; title=$titleLen description=$descLen" ($r.Status -eq 200 -and @($g.Data.questions).Count -eq 30 -and $labelLen -eq 100 -and $optList.Count -eq 20 -and $firstLen -eq 50 -and $optLen -eq 1000 -and $titleLen -eq 100 -and $descLen -eq 150)
    #endregion

    #region Marketing and invitations (mail off)
    $r = Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evA" $null $adminToken
    $reg = "$portal/registration?eventId=$evA"
    Add-Case 'E4-70' 'Share links built from EventPortal:PublicBaseUrl' "200; $reg; sharing; facebook and twitter of the escaped link" "$($r.Status); $($r.Data.registrationUrl); $($r.Data.invitationUrl); $($r.Data.facebookUrl)" ($r.Status -eq 200 -and $r.Data.registrationUrl -eq $reg -and $r.Data.invitationUrl -eq "$portal/sharing?eventId=$evA" -and $r.Data.facebookUrl -eq "https://www.facebook.com/sharer/sharer.php?u=$([Uri]::EscapeDataString($reg))" -and $r.Data.twitterUrl -like "https://twitter.com/intent/tweet?url=$([Uri]::EscapeDataString($reg))&text=*" -and $r.Data.eventName -eq "$prefix A")
    $r = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = ' Parish Feast '; message = "Hello <b>all</b>`nSee you."; recipients = @("one.$tag@example.org", "two.$tag@example.org") } $adminToken
    $rows = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(5)) + '|' + CAST(SUM(CASE WHEN r.Status = 1 AND r.SentAt IS NULL THEN 1 ELSE 0 END) AS varchar(5)) + '|' + MAX(i.Subject) + '|' + CAST(MAX(i.CreatedBy) AS varchar(12)) FROM Event.InvitationRecipient AS r INNER JOIN Event.Invitation AS i ON i.Id = r.InvitationId WHERE r.EventId = $evA"
    Add-Case 'E4-71' 'Send an invitation with mail off: saved, both recipients Not Sent (would send, not sent)' "201 The Invitation Is Saved But The Mails Were Not Sent.; 2 recipients, 0 sent; 2|2|Parish Feast|$adminId" "$($r.Status) $($r.Message); $($r.Data.recipientCount) $($r.Data.sentCount); $rows" ($r.Status -eq 201 -and $r.Message -eq 'The Invitation Is Saved But The Mails Were Not Sent.' -and $r.Data.recipientCount -eq 2 -and $r.Data.sentCount -eq 0 -and $r.Data.invitationId -gt 0 -and $rows -eq "2|2|Parish Feast|$adminId")
    $r = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'Again'; recipients = @("three.$tag@example.org", "ONE.$tag@EXAMPLE.ORG") } $adminToken
    $count = Get-Scalar "SELECT COUNT(*) FROM Event.InvitationRecipient WHERE EventId = $evA"
    Add-Case 'E4-72' 'A recipient already invited, in another case (-1): nothing saved' '409 Some Recipients Have Already Been Invited To This Event.; 2 rows' "$($r.Status) $($r.Message); $count rows" ($r.Status -eq 409 -and $r.Message -eq 'Some Recipients Have Already Been Invited To This Event.' -and $count -eq '2')
    $bad = @(@('no subject', @{ subject = ''; recipients = @('a@example.org') }), @('no recipient', @{ subject = 'S'; recipients = @() }), @('bad address', @{ subject = 'S'; recipients = @('a,b@example.org') }),
             @('duplicate', @{ subject = 'S'; recipients = @('a@example.org', 'A@example.org') }), @('51 recipients', @{ subject = 'S'; recipients = @(1..51 | ForEach-Object { "r$_@example.org" }) }), @('message 2001', @{ subject = 'S'; message = ('m' * 2001); recipients = @('a@example.org') }),
             @('subject 151', @{ subject = ('s' * 151); recipients = @('a@example.org') }), @('address 256 characters', @{ subject = 'S'; recipients = @(('a' * 64) + '@' + ('d' * 63) + '.' + ('d' * 63) + '.' + ('d' * 63)) }))
    $badStatus = @($bad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" $_[1] $adminToken).Status)" })
    Add-Case 'E4-73' 'Invalid invitations (no subject, no recipient, comma address, duplicate, 51 recipients, message 2001, subject 151, address of 256 characters)' 'all 400' ($badStatus -join ' ') (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $badStatus.Count -eq 8)
    Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'Later'; recipients = @("zed.$tag@example.org") } $adminToken | Out-Null
    $l1 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA" $null $adminToken
    $l2 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA&sortBy=email" $null $adminToken
    $l3 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA&search=two" $null $adminToken
    $first = $l1.Data.items[0]
    Add-Case 'E4-74' 'Invitation history: newest first with the subject and status, e-mail order, prefix search' "200; zed first (Later, status 1); one,two,zed; two" "$($l1.Status); $($first.email) $($first.subject) $($first.status) total=$($l1.Data.totalCount); $(@($l2.Data.items | ForEach-Object { $_.email.Split('.')[0] }) -join ','); $(@($l3.Data.items).Count)" ($l1.Status -eq 200 -and $first.email -eq "zed.$tag@example.org" -and $first.subject -eq 'Later' -and $first.status -eq 1 -and $l1.Data.totalCount -eq 3 -and (@($l2.Data.items | ForEach-Object { $_.email.Split('.')[0] }) -join ',') -eq 'one,two,zed' -and @($l3.Data.items).Count -eq 1)
    $x1 = Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evA" $null $admin2Token
    $x2 = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'X'; recipients = @("x.$tag@example.org") } $admin2Token
    $x3 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA" $null $admin2Token
    Add-Case 'E4-75' 'Another organisation: share links, send, history' '404 404 404' "$($x1.Status) $($x2.Status) $($x3.Status)" ($x1.Status -eq 404 -and $x2.Status -eq 404 -and $x3.Status -eq 404)
    # Boundaries on event E: 50 recipients, a subject of 150, a message of 2000, an address of 255 characters; an oversized body
    $r50 = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evE" @{ subject = ('s' * 150); message = ('m' * 2000); recipients = @(1..50 | ForEach-Object { "r$_.$tag@example.org" }) } $adminToken
    $addr255 = ('a' * 64) + '@' + ('d' * 63) + '.' + ('d' * 63) + '.' + ('d' * 62)
    $r255 = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evE" @{ subject = 'Long address'; recipients = @($addr255) } $adminToken
    $rowsE = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(5)) + '|' + CAST(SUM(CASE WHEN Status = 1 AND SentAt IS NULL THEN 1 ELSE 0 END) AS varchar(5)) + '|' + CAST(MAX(LEN(Email)) AS varchar(5)) FROM Event.InvitationRecipient WHERE EventId = $evE"
    Add-Case 'E4-76' 'Boundaries: 50 recipients with a subject of 150 and a message of 2000 (201, 50 Not Sent); one address of 255 characters (201)' '201 recipientCount 50 sentCount 0; 201; rows 51|51|255' "$($r50.Status) $($r50.Message) $($r50.Data.recipientCount)/$($r50.Data.sentCount); $($r255.Status) $($r255.Message); $rowsE" ($r50.Status -eq 201 -and $r50.Message -eq 'The Invitation Is Saved But The Mails Were Not Sent.' -and $r50.Data.recipientCount -eq 50 -and $r50.Data.sentCount -eq 0 -and $r255.Status -eq 201 -and $r255.Data.sentCount -eq 0 -and $rowsE -eq '51|51|255')
    $before = Get-Scalar "SELECT COUNT(*) FROM Event.Invitation WHERE EventId = $evE"
    $hugeBody = '{"subject":"Huge","message":"' + ('m' * 12000000) + '","recipients":["huge@example.org"]}'
    $r = Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evE" $hugeBody $adminToken
    $hugeBody = $null
    $after = Get-Scalar "SELECT COUNT(*) FROM Event.Invitation WHERE EventId = $evE"
    Add-Case 'E4-77' 'A 12 MB request body (message of 12,000,000 characters, built in memory): refused, nothing saved' '400 (validator, direct) or 413 (the gateway limit is 10 MB); invitation rows unchanged' "$($r.Status) $($r.Message); invitations $before -> $after" (($r.Status -eq 400 -or $r.Status -eq 413) -and $before -eq $after)
    #endregion

    #region Module switches (Event Settings): Registration Form and Discounts
    $s = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evA" (Settings-Body $false $false) $adminToken
    $writes = @(
        @('ticket add', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $false $null 1 1 1) $adminToken)),
        @('ticket update', (Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 30 10 1 10) $adminToken)),
        @('ticket delete', (Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tVip" $null $adminToken)),
        @('form save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" @{ questions = @() } $adminToken)),
        @('question delete', (Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qShirt" $null $adminToken)),
        @('discount add', (Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tEb 'OFF' 5) $adminToken)),
        @('discount delete', (Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evA&id=$dEarly" $null $adminToken))
    )
    $msgs = @($writes | ForEach-Object { $_[1].Message } | Select-Object -Unique)
    Add-Case 'E4-80' 'Registration Form and Discounts switched off: their writes are refused (-9)' 'settings 200; all 409 with the two module messages' "settings=$($s.Status) $((Statuses $writes) -join ' ') | $($msgs -join ' | ')" ($s.Status -eq 200 -and (All-Are $writes '409') -and $msgs.Count -eq 2 -and $msgs -contains 'The Registration Form Module Is Switched Off For This Event.' -and $msgs -contains 'The Discounts Module Is Switched Off For This Event.')
    $l1 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $adminToken
    $l2 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken
    $l3 = Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken
    $p1 = Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=3" $null $adminToken
    $rs = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; maxRegistrations = 5 } $adminToken
    Add-Case 'E4-81' 'Modules off: lists still read and say so, the preview applies no discount, the registration settings still save' '200 x3 module false x3; preview total 90; settings 200' "$($l1.Status) $($l1.Data.isModuleEnabled) $($l2.Status) $($l2.Data.isModuleEnabled) $($l3.Status) $($l3.Data.isModuleEnabled); $($p1.Data.totalAmount); $($rs.Status)" ($l1.Data.isModuleEnabled -eq $false -and $l2.Data.isModuleEnabled -eq $false -and $l3.Data.isModuleEnabled -eq $false -and $l1.Status -eq 200 -and $p1.Data.totalAmount -eq 90 -and $rs.Status -eq 200)
    $s = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evA" (Settings-Body $true $true) $adminToken
    $r = Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 30 10 1 10) $adminToken
    Add-Case 'E4-82' 'Modules on again: writes work' '200 and 200' "$($s.Status) $($r.Status)" ($s.Status -eq 200 -and $r.Status -eq 200)
    #endregion

    #region Completed event locks every write; reads stay allowed; reopen (event B was inserted as started, so the status API can complete it)
    $soonStamp = (Get-Date).ToUniversalTime().AddHours(1)
    $tkB = Ticket-Body $typeGa $true 10 5; $tkB.salesStartDate = $d0; $tkB.salesStartTime = '00:00'; $tkB.salesEndDate = $soonStamp.ToString('yyyy-MM-dd'); $tkB.salesEndTime = $soonStamp.ToString('HH:mm')
    $tB = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evB" $tkB $adminToken).Data
    $dB = [int](Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evB" (Percent-Body $tB 'BEFORE' 10) $adminToken).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evB" @{ questions = @(@{ label = 'Diet'; inputType = 1 }) } $adminToken | Out-Null
    $qB = [int](Get-Scalar "SELECT Id FROM Event.RegistrationQuestion WHERE EventId = $evB")
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $completedId } $adminToken
    Add-Case 'E4-90' 'Fixture: event B (with a ticket, a discount and a question) is Completed (status API)' '200' "$($r.Status) ticket=$tB discount=$dB question=$qB" ($r.Status -eq 200 -and $tB -gt 0 -and $dB -gt 0 -and $qB -gt 0)
    $writes = @(
        @('ticket add', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evB" (Ticket-Body $typeVip $false $null 1 1 1) $adminToken)),
        @('ticket update', (Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evB&id=$tB" $tkB $adminToken)),
        @('ticket delete', (Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evB&id=$tB" $null $adminToken)),
        @('discount add', (Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evB" (Percent-Body $tB 'LATE' 5) $adminToken)),
        @('discount delete', (Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evB&id=$dB" $null $adminToken)),
        @('settings save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evB" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $adminToken)),
        @('form save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evB" @{ questions = @() } $adminToken)),
        @('question delete', (Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evB&id=$qB" $null $adminToken)),
        @('invitation send', (Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evB" @{ subject = 'Late'; recipients = @("late.$tag@example.org") } $adminToken))
    )
    $msgs = @($writes | ForEach-Object { $_[1].Message } | Select-Object -Unique)
    Add-Case 'E4-91' 'Completed event: every write of phase 4 is refused (-6)' 'all 409 This Event Is Completed And Cannot Be Changed.' "$((Statuses $writes) -join ' ') | $($msgs -join ' | ')" ((All-Are $writes '409') -and $msgs.Count -eq 1 -and $msgs[0] -eq 'This Event Is Completed And Cannot Be Changed.')
    $reads = @(@('tickets', (Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evB" $null $adminToken)), @('discounts', (Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evB" $null $adminToken)),
               @('settings', (Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evB" $null $adminToken)), @('form', (Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evB" $null $adminToken)),
               @('share', (Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evB" $null $adminToken)))
    $completedFlags = @($reads | ForEach-Object { $_[1].Data.isCompleted }) -join ','
    Add-Case 'E4-92' 'Completed event: reads still work and say Completed' 'all 200; True x5' "$((Statuses $reads) -join ' ') | $completedFlags" ((All-Are $reads '200') -and $completedFlags -eq 'True,True,True,True,True')
    $r = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $plannedId } $adminToken
    $r2 = Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evB" @{ isRegistrationEnabled = $false; maxRegistrations = 3 } $adminToken
    Add-Case 'E4-93' 'Reopened event: writes work again' '200 and 200' "$($r.Status) $($r2.Status)" ($r.Status -eq 200 -and $r2.Status -eq 200)
    #endregion

    #region Rights on optionccom_ed: Read/Write (an active organiser, EMSRoleId 2) or Deny only. Deny is real: forged tokens of fixture accounts that hold no organiser right.
    $tokens = [ordered]@{
        'roleThree-claims-2' = (New-ForgedToken $deny3Id $mail.deny3 2 $orgA)
        'roleThree-claims-3' = (New-ForgedToken $deny3Id $mail.deny3 3 $orgA)
        'noAccess-claims-2'  = (New-ForgedToken $deny1Id $mail.deny1 2 $orgA)
    }
    $control2 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null (New-ForgedToken $adminId $mail.admin 2 $orgA)
    $control3 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null (New-ForgedToken $adminId $mail.admin 3 $orgA)
    Add-Case 'E4-99' 'Control: a forged token with the real shape and key of the ACTIVE organiser is accepted when it claims role 2 and refused when it claims role 3 (the claim grants nothing; the right is read from the account)' '200 and 403' "$($control2.Status) and $($control3.Status)" ($control2.Status -eq 200 -and $control3.Status -eq 403)
    $naWhy = 'N/A by design: the legacy rights model of optionccom_ed has Read/Write or Deny only (no Event.ModuleRight, AccessRight 2 does not exist), so a Read Only account cannot be built. Covered by Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests/Security/TicketingAccessTests.cs (the real FeatureAccessFilter: Read Only reads and cannot write) and by the scratch script e2e-phase4.ps1'
    $ticketCalls = [ordered]@{
        'types'  = { param($t) Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $t }
        'list'   = { param($t) Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $t }
        'view'   = { param($t) Invoke-Api 'GET' 'Ticket' 'GetTicketById' "eventId=$evA&id=$tGa" $null $t }
        'save'   = { param($t) Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $false $null 1 1 1) $t }
        'update' = { param($t) Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evA&id=$tGa" (Ticket-Body $typeGa $true 1 10 1 10) $t }
        'delete' = { param($t) Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tGa" $null $t }
    }
    $discountCalls = [ordered]@{
        'tickets' = { param($t) Invoke-Api 'GET' 'Discount' 'GetDiscountTickets' "eventId=$evA" $null $t }
        'list'    = { param($t) Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $t }
        'view'    = { param($t) Invoke-Api 'GET' 'Discount' 'GetDiscountById' "eventId=$evA&id=$dEarly" $null $t }
        'preview' = { param($t) Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=1" $null $t }
        'save'    = { param($t) Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tEb 'DENY' 5) $t }
        'update'  = { param($t) Invoke-Api 'PUT' 'Discount' 'UpdateDiscount' "eventId=$evA&id=$dEarly" (Percent-Body $tGa 'EARLY' 1) $t }
        'delete'  = { param($t) Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evA&id=$dEarly" $null $t }
    }
    $registrationCalls = [ordered]@{
        'settings'     = { param($t) Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $t }
        'form'         = { param($t) Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $t }
        'saveSettings' = { param($t) Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $t }
        'saveForm'     = { param($t) Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" @{ questions = @() } $t }
        'question'     = { param($t) Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qShirt" $null $t }
    }
    $invitationCalls = [ordered]@{
        'links'   = { param($t) Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evA" $null $t }
        'history' = { param($t) Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA" $null $t }
        'send'    = { param($t) Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'Deny'; recipients = @("deny.$tag@example.org") } $t }
    }
    $snapSql = Snap-Sql $evA
    $snapBefore = Get-Scalar $snapSql
    $dTicket = Invoke-DenyCalls $ticketCalls
    Add-NA 'E4-100' 'Read Only on Tickets: reads 200, writes 403 (original case)' $naWhy
    Add-Case 'E4-100d' 'Deny on Tickets (real): types, list, view, save, update and delete are all refused with 403 for the three fixture tokens' 'all 18 calls 403' ($dTicket -join ' ') (@($dTicket | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $dTicket.Count -eq 18)
    $dDiscount = Invoke-DenyCalls $discountCalls
    Add-Case 'E4-101' 'Deny on Discounts (real): tickets, list, view, preview, save, update and delete are all refused with 403 for the three fixture tokens' 'all 21 calls 403' ($dDiscount -join ' ') (@($dDiscount | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $dDiscount.Count -eq 21)
    $dRegistration = Invoke-DenyCalls $registrationCalls
    Add-NA 'E4-102' 'Read Only on Registration Form: reads 200, writes 403 (original case)' $naWhy
    Add-Case 'E4-102d' 'Deny on Registration (real): settings, form, save settings, save form and delete question are all refused with 403 for the three fixture tokens' 'all 15 calls 403' ($dRegistration -join ' ') (@($dRegistration | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $dRegistration.Count -eq 15)
    $dInvitation = Invoke-DenyCalls $invitationCalls
    Add-NA 'E4-103' 'Read Only on Events: share links and history 200, send 403 (original case)' $naWhy
    Add-Case 'E4-103d' 'Deny on Invitations (real): share links, history and send are all refused with 403 for the three fixture tokens' 'all 9 calls 403' ($dInvitation -join ' ') (@($dInvitation | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $dInvitation.Count -eq 9)
    $snapAfter = Get-Scalar $snapSql
    Add-Case 'E4-104' 'The refused writes changed nothing: tickets, discounts, questions, settings, form, invitations and recipients of event A unchanged (count and row checksum); the right is read from the database, not trusted from the token' 'same counts and checksums before and after' "before=$snapBefore after=$snapAfter" ($snapBefore -eq $snapAfter -and $snapBefore.Length -gt 10)
    $r = Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (@{ ticketTypeId = $typeStu; isPaid = $false; quantity = 1; salesStartDate = $d1; salesStartTime = '09:00'; salesEndDate = $d2; salesEndTime = '09:00'; minPerOrder = 1; maxPerOrder = 1; parishId = $orgB; orgId = $orgB; eventId = $evD; createdBy = $admin2Id; barcode = 'TK0000000000' }) $adminToken
    $row = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CASE WHEN Barcode = 'TK0000000000' THEN 'client' ELSE 'server' END FROM Event.Ticket WHERE Id = $([int]$r.Data)"
    Add-Case 'E4-105' 'An organisation, an event, a creator or a code in the body is ignored' "201; $evA|$adminId|server" "$($r.Status) $row" ($r.Status -eq 201 -and $row -eq "$evA|$adminId|server")
    #endregion

    #region An event with tickets can still be deleted
    $tC = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evC" (Ticket-Body $typeGa $true 10 5 1 5 $d4 '09:00') $adminToken).Data
    $r = Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evC" $null $adminToken
    $r2 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evC" $null $adminToken
    Add-Case 'E4-106' 'Delete an event that has a ticket; its ticket list is then not found' '200 and 404' "$($r.Status) $($r2.Status) ticket=$tC" ($tC -gt 0 -and $r.Status -eq 200 -and $r2.Status -eq 404)
    #endregion

    #region ED-specific: isolation between organisations, token claims, licence expiry, deleted account
    $tkD = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evD" (Ticket-Body $type2 $true 12 5 1 5) $admin2Token).Data
    $dD = [int](Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evD" (Percent-Body $tkD 'BEECODE' 20) $admin2Token).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evD" @{ title = 'Bee Form'; questions = @(@{ label = 'Bee Question'; inputType = 1 }) } $admin2Token | Out-Null
    $qD = [int](Get-Scalar "SELECT Id FROM Event.RegistrationQuestion WHERE EventId = $evD")
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evD" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 7 } $admin2Token | Out-Null
    Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evD" @{ subject = 'Bee Invitation'; recipients = @("bee.$tag@example.org") } $admin2Token | Out-Null
    $b1 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evD" $null $admin2Token
    $b2 = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evD" $null $admin2Token
    $b3 = Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evD" $null $admin2Token
    $b4 = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evD" $null $admin2Token
    Add-Case 'E4-120' 'Organisation B sees its own ticket, discount, form question and invitation' 'totals 1/1, 1 question titled Bee Form, 1 invitation' "tickets=$($b1.Data.totalCount) discounts=$($b2.Data.totalCount) questions=$(@($b3.Data.questions).Count) '$($b3.Data.title)' invitations=$($b4.Data.totalCount)" ($b1.Data.totalCount -eq 1 -and $b2.Data.totalCount -eq 1 -and @($b3.Data.questions).Count -eq 1 -and $b3.Data.title -eq 'Bee Form' -and $b4.Data.totalCount -eq 1)
    $a = @(
        @('tickets', (Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evD" $null $adminToken)), @('ticket', (Invoke-Api 'GET' 'Ticket' 'GetTicketById' "eventId=$evD&id=$tkD" $null $adminToken)),
        @('discount tickets', (Invoke-Api 'GET' 'Discount' 'GetDiscountTickets' "eventId=$evD" $null $adminToken)),
        @('discounts', (Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evD" $null $adminToken)), @('discount', (Invoke-Api 'GET' 'Discount' 'GetDiscountById' "eventId=$evD&id=$dD" $null $adminToken)),
        @('preview', (Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evD&ticketId=$tkD&quantity=1" $null $adminToken)),
        @('settings', (Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evD" $null $adminToken)), @('form', (Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evD" $null $adminToken)),
        @('links', (Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evD" $null $adminToken)), @('history', (Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evD" $null $adminToken))
    )
    $badReads = @($a | Where-Object { if ($_[0] -eq 'discount tickets') { $_[1].Status -ne 200 -or @($_[1].Data).Count -ne 0 } else { $_[1].Status -ne 404 } })
    Add-Case 'E4-121' 'Organisation A reads organisation B''s event: tickets, ticket, discounts, discount, preview, settings, form, share links and history are all 404 (the discount ticket picker is an empty 200)' 'nine 404 and one empty 200' ((Statuses $a) -join ' ') ($badReads.Count -eq 0)
    $w = @(
        @('ticket add', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evD" (Ticket-Body $typeGa $false $null 1 1 1) $adminToken)), @('ticket update', (Invoke-Api 'PUT' 'Ticket' 'UpdateTicket' "eventId=$evD&id=$tkD" (Ticket-Body $type2 $true 1 5 1 5) $adminToken)),
        @('ticket delete', (Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evD&id=$tkD" $null $adminToken)), @('discount add', (Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evD" (Percent-Body $tkD 'ALPHA' 5) $adminToken)),
        @('discount update', (Invoke-Api 'PUT' 'Discount' 'UpdateDiscount' "eventId=$evD&id=$dD" (Percent-Body $tkD 'BEECODE' 1) $adminToken)), @('discount delete', (Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evD&id=$dD" $null $adminToken)),
        @('settings save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evD" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $adminToken)), @('form save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evD" @{ questions = @() } $adminToken)),
        @('question delete', (Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evD&id=$qD" $null $adminToken)), @('send', (Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evD" @{ subject = 'Intruder'; recipients = @("intruder.$tag@example.org") } $adminToken))
    )
    $stateD = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.Ticket WHERE EventId = $evD AND IsDeleted = 0) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.Discount WHERE EventId = $evD AND IsDeleted = 0) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE EventId = $evD) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.InvitationRecipient WHERE EventId = $evD) AS varchar(5)) + '|' + (SELECT CAST(MaxRegistrations AS varchar(8)) FROM Event.RegistrationSetting WHERE EventId = $evD)"
    Add-Case 'E4-122' 'Organisation A writes on organisation B''s event: add, update, delete of tickets and discounts, save of settings and form, delete of a question and send are all 404 and B''s rows are unchanged' 'all 10 are 404; 1|1|1|1|7' "$((Statuses $w) -join ' ') | $stateD" ((All-Are $w '404') -and $w.Count -eq 10 -and $stateD -eq '1|1|1|1|7')
    $c = @(
        @('ticket of B on event A', (Invoke-Api 'GET' 'Ticket' 'GetTicketById' "eventId=$evA&id=$tkD" $null $adminToken)), @('discount of B on event A', (Invoke-Api 'GET' 'Discount' 'GetDiscountById' "eventId=$evA&id=$dD" $null $adminToken)),
        @('delete ticket of B on event A', (Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tkD" $null $adminToken)), @('delete discount of B on event A', (Invoke-Api 'DELETE' 'Discount' 'DeleteDiscount' "eventId=$evA&id=$dD" $null $adminToken)),
        @('delete question of B on event A', (Invoke-Api 'DELETE' 'Registration' 'DeleteRegistrationQuestion' "eventId=$evA&id=$qD" $null $adminToken)), @('preview ticket of B on event A', (Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tkD&quantity=1" $null $adminToken)),
        @('discount on ticket of B', (Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tkD 'STEAL' 5) $adminToken))
    )
    $stateD2 = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.Ticket WHERE EventId = $evD AND IsDeleted = 0) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.Discount WHERE EventId = $evD AND IsDeleted = 0) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE EventId = $evD) AS varchar(5))"
    Add-Case 'E4-123' 'A row id of organisation B used on an event of organisation A (view, delete, preview, a discount on B''s ticket) is 404 for the ticket, discount and question rows (the discount on B''s ticket is the 422 ticket-not-valid rule) and B''s rows are unchanged' 'six 404 and one 422; 1|1|1' "$((Statuses $c) -join ' ') | $stateD2" (@($c[0..5] | Where-Object { $_[1].Status -ne 404 }).Count -eq 0 -and $c[6][1].Status -eq 422 -and $stateD2 -eq '1|1|1')
    $la = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA&pageSize=100" $null $adminToken
    $da = Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA&pageSize=100" $null $adminToken
    $ia = Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA&pageSize=100" $null $adminToken
    $ta = Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $adminToken
    $tbT = Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $admin2Token
    $overlap = @(@($ta.Data | ForEach-Object { [int]$_.id }) | Where-Object { @($tbT.Data | ForEach-Object { [int]$_.id }) -contains $_ })
    $leak = @(@($la.Data.items | Where-Object { $_.id -eq $tkD }) + @($da.Data.items | Where-Object { $_.code -eq 'BEECODE' }) + @($ia.Data.items | Where-Object { $_.email -like 'bee.*' }))
    Add-Case 'E4-124' 'Organisation A''s own lists and ticket types hold nothing of organisation B (ticket, discount code, invitation address; the ticket-type id sets do not overlap)' '0 leaked rows, 0 shared ticket-type ids' "leaked=$($leak.Count) shared types=$($overlap.Count) (A $(@($ta.Data).Count) types, B $(@($tbT.Data).Count))" ($leak.Count -eq 0 -and $overlap.Count -eq 0 -and $la.Status -eq 200 -and @($tbT.Data).Count -gt 0)
    $claimTok = New-ForgedToken $admin2Id $mail.admin2 2 $orgA
    $cl = @(@('A tickets', (Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $claimTok)), @('A save ticket', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $false $null 1 1 1) $claimTok)), @('B tickets', (Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evD" $null $claimTok)))
    $stolen = Get-Scalar "SELECT COUNT(*) FROM Event.Ticket WHERE EventId = $evA AND CreatedBy = $admin2Id"
    Add-Case 'E4-125' 'A token of organiser B that claims organisation A in the ParishId slot cannot reach A''s event (the tenant is read from the account, not the claim): nothing of A is returned or written' 'A reads and writes are not 200/201 (403 or 404); 0 rows written by B on A' "$((Statuses $cl) -join ' ') | rows=$stolen" ($cl[0][1].Status -ne 200 -and $cl[1][1].Status -notin 200, 201 -and $stolen -eq '0')
    # Licence expiry: the access filter re-reads the organiser's licence on every call, so a token issued earlier stops working
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
    $snapExpBefore = Get-Scalar $snapSql
    $exp = @(
        @('tickets', (Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $adminToken)), @('ticket types', (Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $adminToken)),
        @('discounts', (Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $adminToken)), @('preview', (Invoke-Api 'GET' 'Discount' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=1" $null $adminToken)),
        @('settings', (Invoke-Api 'GET' 'Registration' 'GetRegistrationSettings' "eventId=$evA" $null $adminToken)), @('form', (Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken)),
        @('share links', (Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evA" $null $adminToken)), @('history', (Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA" $null $adminToken)),
        @('ticket add', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $false $null 1 1 1) $adminToken)), @('ticket delete', (Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tGa" $null $adminToken)),
        @('discount add', (Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tEb 'EXP' 5) $adminToken)), @('settings save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $adminToken)),
        @('form save', (Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" @{ questions = @() } $adminToken)), @('send', (Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'Exp'; recipients = @("exp.$tag@example.org") } $adminToken))
    )
    $signIn = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } ''
    $snapExpAfter = Get-Scalar $snapSql
    Add-Case 'E4-126' 'Expired licence (organisation A, set by SQL): a token issued before is refused on every read and write of the four controllers, and nothing changed' 'all 14 calls 403; unchanged' "$((Statuses $exp) -join ' ') | $(if ($snapExpBefore -eq $snapExpAfter) { 'unchanged' } else { 'CHANGED' })" ((All-Are $exp '403') -and $exp.Count -eq 14 -and $snapExpBefore -eq $snapExpAfter)
    Add-Case 'E4-127' 'Expired licence: a new sign-in is refused too' '403 Your Account Is Disabled. Contact Your Administrator.' "$($signIn.Status) $($signIn.Message)" ($signIn.Status -eq 403 -and $signIn.Message -eq 'Your Account Is Disabled. Contact Your Administrator.')
    $okB = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evD" $null $admin2Token
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, 30, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
    $again = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $adminToken
    Add-Case 'E4-128' 'Licence of organisation A renewed: the same token works again; organisation B was never affected' '200 and 200' "A=$($again.Status) B=$($okB.Status)" ($again.Status -eq 200 -and $okB.Status -eq 200)
    # An account deleted afterwards: its still-valid token is refused (rights are read fresh from the account)
    $g1 = Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $goneToken
    Invoke-Sql "DELETE FROM dbo.UserDetails WHERE Email = '$($mail.gone)';" | Out-Null
    $g2 = @(
        @('tickets', (Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $goneToken)), @('discounts', (Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $goneToken)),
        @('form', (Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $goneToken)), @('history', (Invoke-Api 'GET' 'Invitation' 'GetInvitations' "eventId=$evA" $null $goneToken)),
        @('ticket add', (Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $false $null 1 1 1) $goneToken)), @('send', (Invoke-Api 'POST' 'Invitation' 'SendInvitation' "eventId=$evA" @{ subject = 'Gone'; recipients = @("gone.$tag@example.org") } $goneToken))
    )
    $signGone = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } ''
    Add-Case 'E4-129' 'A valid token of an account deleted afterwards (fixture row DELETEd) is refused on reads and writes of the four controllers, and a new sign-in fails' 'before 200; after all 6 calls 403; sign-in not 200' "before=$($g1.Status); $((Statuses $g2) -join ' '); signIn=$($signGone.Status)" ($g1.Status -eq 200 -and (All-Are $g2 '403') -and $signGone.Status -ne 200)
    #endregion

    #region No file: phase 4 has no upload
    $newFiles = if (Test-Path $DocBasePath) { @(Get-ChildItem $DocBasePath -Recurse -File | Where-Object { $_.LastWriteTime -ge $runStart }).Count } else { 0 }
    Add-Case 'E4-198' 'Phase 4 has no upload: no file under Doc_BasePath was written or changed during this run (folder total now/before is shown for information: other scripts may use the folder at the same time)' '0 files written during this run' "new=$newFiles; folder files now/before: $(Files-OnDisk)/$filesBefore" ($newFiles -eq 0)
    #endregion
}
catch
{
    Add-Case 'E4-ERR' 'The script stopped on an error' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false
}
finally
{
    #region Cleanup: rows by this run's own organisations / events / tags
    $left = '?'
    try
    {
        $cleanup = @"
DELETE FROM Event.InvitationRecipient WHERE EventId IN ($evSel);
DELETE FROM Event.Invitation WHERE EventId IN ($evSel);
DELETE FROM Event.RegistrationQuestion WHERE EventId IN ($evSel);
DELETE FROM Event.RegistrationForm WHERE EventId IN ($evSel);
DELETE FROM Event.RegistrationSetting WHERE EventId IN ($evSel);
DELETE r FROM Event.DiscountRange AS r INNER JOIN Event.Discount AS d ON d.Id = r.DiscountId WHERE d.EventId IN ($evSel);
DELETE FROM Event.Discount WHERE EventId IN ($evSel);
DELETE FROM Event.Ticket WHERE EventId IN ($evSel);
DELETE FROM Event.EventImage WHERE EventId IN ($evSel);
DELETE FROM Event.EventSetting WHERE EventId IN ($evSel);
DELETE FROM Event.EventDetail WHERE EventId IN ($evSel);
DELETE FROM dbo.Event WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportData WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P4 $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P4 $tag %') + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE '$prefix %') + (SELECT COUNT(*) FROM Event.SupportData WHERE Name LIKE N'E2E % $tag') + (SELECT COUNT(*) FROM Event.Ticket WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Discount WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.InvitationRecipient WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Invitation WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.RegistrationSetting WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.RegistrationForm WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
        $left = Get-Scalar $cleanup
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'E4-199' 'Cleanup: the test organisations, accounts, lookup rows, ticket types, events, tickets, discounts, settings, forms, questions and invitations are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case; if ($ShowActual) { "           actual:   $($c.Actual)" } } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
"Base URL: $BaseUrl    Tag: $tag    Cases: $($results.Count)    Passed: $($results.Count - $failed - $na)    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }




