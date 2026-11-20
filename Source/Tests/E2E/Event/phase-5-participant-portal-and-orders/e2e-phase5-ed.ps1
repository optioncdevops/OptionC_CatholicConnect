# End-to-end checks of Event phase 5 (participant portal and orders: the anonymous public event reads, the participant account with its own JWT scheme, the booking with
# server-side pricing, my bookings and edit my details, the notifications, the payment seam, the staff orders list) against the Event API running on the legacy
# database optionccom_ed (script 111_Event_Orders_LegacyED.sql over 104 to 110). There is no scratch-database e2e script for phase 5: the cases are written from
# PHASE.md (P5-1 to P5-17), the header and procedures of script 111, the controllers, services and validators of the Event API.
# Usage (the Event API must be running; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase5-ed.ps1 [-BaseUrl https://localhost:5085] [-ShowActual]   (-ShowActual prints the actual value of passing cases too)
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD environment
# variable of this process. Nothing secret is printed or written (no connection string, password, JWT key or token). DDL is never run: only SELECT, INSERT, DELETE of
# fixture rows and one UPDATE (the licence end date DMSEndDate of the script's own fixture organisation A; dbo.Organizations has no trigger). dbo.UserDetails is only
# INSERTed into and DELETEd from (its SSO triggers never fire on that).
# Fixtures: two fictional organisations "E2E Org P5 <tag> A/B", fictional staff accounts <tag>.*@e2e.catholicconnect.local, ten events of organisation A and B inserted by
# SQL as script 107 defines dbo.Event (names "E2EP5<tag> A" ...), tickets / discounts / settings / the registration form through the staff API, participant accounts through
# the participant API (all deleted by their own ids), a few rows inserted by SQL where the API cannot make the state (an inactive participant, an ended ticket, an ended
# registration period, a deleted event, speakers, sponsors, images, an expired verification code) and five tiny PNG files under Doc_BasePath (Events/Images, Logos, Speakers,
# Sponsors, Gallery) that are deleted in the finally block. Everything is removed by this run's own ids/tags. Mail sending must be off (SMTPMailConfig:SendMailFlag = 0).
# The verification code is stored only as SHA-256(id:code) (P5-3): the script finds it the way an attacker with the table could (it tries the 1,000,000 six-digit codes
# against the stored hash with the same function); the API is not weakened.
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403). Large bodies are built in memory and handed to curl through a
# temporary file that is deleted at once.
# Rights on optionccom_ed: Read/Write (an active organiser, EMSRoleId 2) or Deny only. Read Only (AccessRight 2) does not exist there: that row is 'N/A by design'.
param([string]$BaseUrl = 'https://localhost:5085', [switch]$ShowActual)

$ErrorActionPreference = 'Stop'
$runStart = Get-Date
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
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

Add-Type -TypeDefinition @"
using System;
using System.Security.Cryptography;
using System.Text;
public static class CodeFinder
{
    public static string Find(int id, string hashHex)
    {
        byte[] target = new byte[32];
        for (int i = 0; i < 32; i++) { target[i] = Convert.ToByte(hashHex.Substring(i * 2, 2), 16); }
        using (SHA256 sha = SHA256.Create())
        {
            for (int n = 0; n < 1000000; n++)
            {
                string code = n.ToString("D6");
                byte[] h = sha.ComputeHash(Encoding.Unicode.GetBytes(id.ToString() + ":" + code));
                bool same = true;
                for (int i = 0; i < 32; i++) { if (h[i] != target[i]) { same = false; break; } }
                if (same) { return code; }
            }
        }
        return null;
    }
    public static string Hash(int id, string code)
    {
        using (SHA256 sha = SHA256.Create())
        {
            return BitConverter.ToString(sha.ComputeHash(Encoding.Unicode.GetBytes(id.ToString() + ":" + code))).Replace("-", "");
        }
    }
}
"@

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
    $curlArgs = @('-sk', '--max-time', '180', '-X', $method, '-o', $out, '-w', '%{http_code}')
    if ($token) { $curlArgs += @('-H', "Authorization: Bearer $token") }
    try
    {
        if ($null -ne $body)
        {
            $in = [IO.Path]::GetTempFileName()
            $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Compress -Depth 10 }
            [IO.File]::WriteAllText($in, $json, (New-Object Text.UTF8Encoding($false)))
            $curlArgs += @('-H', 'Content-Type: application/json', '--data-binary', "@$in")
        }
        $curlArgs += $uri
        $code = & curl.exe @curlArgs
        if ($LASTEXITCODE -ne 0) { return [pscustomobject]@{ Status = 0; Raw = ''; Body = $null; Message = "transport error on $method $controller/${action}: curl exit $LASTEXITCODE"; Data = $null; Code = $null } }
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
    return [pscustomobject]@{ Status = $status; Raw = $raw; Body = $parsed; Message = $(if ($parsed) { $parsed.statusMessage } else { '' }); Data = $(if ($parsed) { $parsed.resultData } else { $null }); Code = $(if ($parsed) { $parsed.statusCode } else { $null }) }
}
# A binary download: status, content type, the bytes
function Invoke-File([string]$query)
{
    $uri = "$BaseUrl/api/v1/PublicEvent/GetEventFile?$query"
    $out = [IO.Path]::GetTempFileName()
    try
    {
        $info = & curl.exe -sk --max-time 60 -o $out -w '%{http_code}|%{content_type}' $uri
        $bytes = if (Test-Path $out) { [IO.File]::ReadAllBytes($out) } else { [byte[]]@() }
        $p = "$info".Split('|')
        return [pscustomobject]@{ Status = [int]$p[0]; ContentType = $p[1]; Bytes = $bytes }
    }
    finally { Remove-Item $out -ErrorAction SilentlyContinue }
}
# Several calls started at the same moment (a start barrier 4 seconds ahead): each call is @{ Method; Controller; Action; Query; Body; Token }; returns the statuses and messages
function Invoke-Parallel($calls)
{
    $startTicks = [DateTime]::UtcNow.AddSeconds(4).Ticks
    $jobs = @(); $files = @()
    foreach ($c in $calls)
    {
        $in = [IO.Path]::GetTempFileName(); $files += $in
        [IO.File]::WriteAllText($in, ($c.Body | ConvertTo-Json -Compress -Depth 10), (New-Object Text.UTF8Encoding($false)))
        $uri = "$BaseUrl/api/v1/$($c.Controller)/$($c.Action)"; if ($c.Query) { $uri = "${uri}?$($c.Query)" }
        $jobs += Start-Job -ScriptBlock {
            param($uri, $method, $token, $in, $startTicks)
            $out = [IO.Path]::GetTempFileName()
            while ([DateTime]::UtcNow.Ticks -lt $startTicks) { Start-Sleep -Milliseconds 2 }
            $code = & curl.exe -sk --max-time 120 -X $method -H "Authorization: Bearer $token" -H 'Content-Type: application/json' --data-binary "@$in" -o $out -w '%{http_code}' $uri
            $raw = [IO.File]::ReadAllText($out); Remove-Item $out -ErrorAction SilentlyContinue
            [pscustomobject]@{ Status = [int]$code; Raw = $raw }
        } -ArgumentList $uri, $c.Method, $c.Token, $in, $startTicks
    }
    $outcome = @($jobs | Wait-Job | Receive-Job)
    $jobs | Remove-Job -Force
    foreach ($f in $files) { Remove-Item $f -ErrorAction SilentlyContinue }
    return @($outcome | ForEach-Object { $m = ''; try { $m = ($_.Raw | ConvertFrom-Json).statusMessage } catch { }; [pscustomobject]@{ Status = $_.Status; Message = $m } })
}

function ConvertTo-Base64Url([byte[]]$bytes) { return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
function ConvertFrom-Base64Url([string]$text) { $t = $text.Replace('-', '+').Replace('_', '/'); while ($t.Length % 4 -ne 0) { $t += '=' }; return [Convert]::FromBase64String($t) }
# A bearer token signed like the Event token generators sign it (HS256, ASCII key); the key is read from the Development settings into a variable and is never printed or written.
function New-Jwt($payload, [string]$key = $settings.JWTSetting.SecurityKey, [string]$alg = 'HS256')
{
    $header = [ordered]@{ alg = $alg; typ = 'JWT' }
    $signingInput = (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($header | ConvertTo-Json -Compress)))) + '.' + (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes(($payload | ConvertTo-Json -Compress))))
    if ($alg -eq 'none') { return $signingInput + '.' }
    $hmac = New-Object System.Security.Cryptography.HMACSHA256(, [Text.Encoding]::ASCII.GetBytes($key))
    return $signingInput + '.' + (ConvertTo-Base64Url ($hmac.ComputeHash([Text.Encoding]::ASCII.GetBytes($signingInput))))
}
function New-ForgedToken([int]$userId, [string]$email, [int]$roleId, [int]$orgId, [string]$key = $settings.JWTSetting.SecurityKey)
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    return New-Jwt ([ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now - 60; iat = $now - 60; exp = $now + 1800; iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience }) $key
}
function New-ForgedParticipantToken([int]$participantId, [string]$email, [string]$key = $settings.JWTSetting.SecurityKey, [int]$expireIn = 1800, [string]$audience = ($settings.JWTSetting.Audience + '.Participant'), [string]$issuer = $settings.JWTSetting.Issuer, [string]$alg = 'HS256')
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    return New-Jwt ([ordered]@{ UserId = "$participantId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; nbf = $now - 60; iat = $now - 60; exp = $now + $expireIn; iss = $issuer; aud = $audience }) $key $alg
}
function Get-TokenClaims([string]$token) { return [Text.Encoding]::UTF8.GetString((ConvertFrom-Base64Url $token.Split('.')[1])) | ConvertFrom-Json }
function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function Ticket-Body([int]$typeId, [bool]$paid, $price, [int]$quantity, [int]$min = 1, [int]$max = 5, [string]$startDate = $d0, [string]$startTime = '00:00', [string]$endDate = $d3, [string]$endTime = '09:00')
{
    return @{ ticketTypeId = $typeId; isPaid = $paid; price = $price; quantity = $quantity; description = 'An e2e ticket.'; salesStartDate = $startDate; salesStartTime = $startTime; salesEndDate = $endDate; salesEndTime = $endTime; minPerOrder = $min; maxPerOrder = $max }
}
function Percent-Body([int]$ticketId, [string]$code, $value, [int]$appliesTo = 1, $numbers = $null, $usage = $null) { return @{ ticketId = $ticketId; code = $code; offerType = 3; value = $value; appliesTo = $appliesTo; ticketNumbers = $numbers; validFrom = $null; validTo = $null; usageLimit = $usage } }
function Amount-Body([int]$ticketId, [string]$code, $value, [int]$appliesTo = 1, $numbers = $null) { return @{ ticketId = $ticketId; code = $code; offerType = 2; value = $value; appliesTo = $appliesTo; ticketNumbers = $numbers; validFrom = $null; validTo = $null; usageLimit = $null } }
function Settings-Body([bool]$speakers) { return @{ checklistEnabled = $true; budgetEnabled = $true; donationEnabled = $true; inKindGiftsEnabled = $true; registrationFormEnabled = $true; discountsEnabled = $true; sponsorsEnabled = $true; speakersEnabled = $speakers; photoGalleryEnabled = $true } }
function Statuses($list) { return ($list | ForEach-Object { "$($_[0])=$($_[1].Status)" }) }
function All-Are($list, [string]$status) { return (@((Statuses $list) | Where-Object { $_ -notlike "*=$status" }).Count -eq 0) }
function Money($x) { return [Math]::Round([decimal]$x, 2) }
function Files-OnDisk { if (Test-Path $DocBasePath) { return @(Get-ChildItem $DocBasePath -Recurse -File).Count } else { return 0 } }
function Signup-Body([string]$email, [string]$password) { return @{ email = $email; password = $password; confirmPassword = $password; firstName = 'Tester'; lastName = 'Joiner'; phone = '5551234567'; addressLine1 = '1 Test Street'; city = 'Testville'; zipCode = '12345' } }
function With($base, [string]$name, $value) { $c = $base.Clone(); $c[$name] = $value; return $c }
function Line($ticketId, [int]$quantity) { return @{ ticketId = [int]$ticketId; quantity = $quantity } }
# A name holds letters only (the booking name rule), so the guest number is written as letters: 1 = a, 27 = aa.
function Letters([int]$n) { $s = ''; while ($n -gt 0) { $n--; $s = [string][char](97 + ($n % 26)) + $s; $n = [math]::Floor($n / 26) }; return $s }
function Guests([int]$ticketId, [int]$quantity, [string]$first, $answers = @())
{
    $list = New-Object System.Collections.Generic.List[object]
    for ($i = 1; $i -le $quantity; $i++) { $list.Add(@{ ticketId = [int]$ticketId; firstName = (($first -replace '[0-9]', '') + (Letters $i)); lastName = 'Guest'; email = "$tag.guest$first$i$domain"; answers = $answers }) }
    return , $list.ToArray()
}
function Book([string]$token, [int]$eventId, $items, $attendees) { return Invoke-Api 'POST' 'ParticipantBooking' 'SaveBooking' "eventId=$eventId" @{ items = @($items); attendees = @($attendees) } $token }
function Count-Bookings([int]$eventId) { return [int](Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE EventId = $eventId") }
# security review M3: sign-up answers 201 with no token (the same for a new and a used e-mail), so the account signs in next; the answer keeps the sign-up status and message, its Data is the sign-in data
function SignUp-And-In($body) { $r = Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' $body ''; $in = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = "$($body.email)".Trim(); password = $body.password } ''; return [pscustomobject]@{ Status = $r.Status; Message = $r.Message; Data = $in.Data; Raw = $r.Raw; SignUpData = $r.Data; SignInStatus = $in.Status } }
#endregion

$tag = "$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2EP5$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passDeny = New-Password; $pass1 = New-Password; $pass2 = New-Password; $pass3 = New-Password
$mail = @{ admin = "$tag.admin$domain"; admin2 = "$tag.adminb$domain"; deny3 = "$tag.denythree$domain"; deny1 = "$tag.denyone$domain"; gone = "$tag.gone$domain" }
$pmail = @{ p1 = "$tag.p1$domain"; p2 = "$tag.p2$domain"; p3 = "$tag.p3$domain"; gone = "$tag.pgone$domain"; inactive = "$tag.pinactive$domain"; max = ("m$tag" + ('a' * 62)).Substring(0, 64) + '@' + ('d' * 63) + '.' + ('d' * 63) + '.' + ('d' * 62); dup = "$tag.pdup$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P5 $tag %'"
$evSel = "SELECT Id FROM dbo.Event WHERE OrgId IN ($orgSel)"
$utcNow = (Get-Date).ToUniversalTime()
$d0 = $utcNow.ToString('yyyy-MM-dd'); $d1 = $utcNow.AddDays(1).ToString('yyyy-MM-dd'); $d2 = $utcNow.AddDays(2).ToString('yyyy-MM-dd'); $d3 = $utcNow.AddDays(3).ToString('yyyy-MM-dd')
$yesterday = $utcNow.AddDays(-1).ToString('yyyy-MM-dd'); $lastWeek = $utcNow.AddDays(-7).ToString('yyyy-MM-dd')
$soon = $utcNow.AddHours(1)
$filesBefore = Files-OnDisk
$orgA = 0; $orgB = 0
$pIds = New-Object System.Collections.Generic.List[int]
$createdDirs = New-Object System.Collections.Generic.List[string]
$fileNames = @{ image = "p5$tag-img.png"; logo = "p5$tag-logo.png"; speaker = "p5$tag-speaker.png"; sponsor = "p5$tag-sponsor.png"; photo = "p5$tag-photo.png" }
$fileDirs = @{ image = 'Events\Images'; logo = 'Events\Logos'; speaker = 'Events\Speakers'; sponsor = 'Events\Sponsors'; photo = 'Events\Gallery' }
$png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==')
$utcNowSql = $utcNow.ToString('yyyy-MM-dd HH:mm:ss')

try
{
    #region Pre-flight (read only): every Event object the API needs exists on optionccom_ed and is the ED version
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'Event.Participant'), (N'Event.ParticipantCode'), (N'Event.ParticipantNotification'), (N'Event.Booking'), (N'Event.BookingItem'), (N'Event.BookingDiscount'), (N'Event.Attendee'), (N'Event.AttendeeAnswer'), (N'Event.fn_TicketOrderDiscount'), (N'Event.usp_Participant_Manage'), (N'Event.usp_ParticipantNotification_Manage'), (N'Event.usp_Booking_Manage'), (N'Event.usp_PublicEvent_Manage'), (N'Event.usp_Discount_Manage'), (N'Event.usp_Ticket_Manage'), (N'Event.RegistrationSetting'), (N'Event.RegistrationQuestion'), (N'Event.EventImage'), (N'Event.EventPhoto'), (N'Event.Speaker'), (N'Event.Sponsor'), (N'Event.EventSetting'), (N'Event.fn_EventIsCompleted'), (N'dbo.Country'), (N'dbo.State'), (N'dbo.fn_PasswordMatches'), (N'dbo.usp_Password_Encrypt'), (N'dbo.Event')) AS v(n) WHERE OBJECT_ID(n) IS NULL" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (script 111 not applied): $($missing -join ', ')" }
    $edVersion = Get-Scalar "SELECT CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Booking_Manage')) LIKE N'%OrgId%' AND COL_LENGTH(N'dbo.Event', N'OrgId') IS NOT NULL AND (SELECT compatibility_level FROM sys.databases WHERE database_id = DB_ID()) >= 130 THEN 1 ELSE 0 END"
    if ($edVersion -ne '1') { throw 'STOP: Event.usp_Booking_Manage is not the optionccom_ed version (script 111) or the compatibility level is below 130.' }
    #endregion

    #region Setup: two organisations, staff accounts, lookup rows, ten events (SQL, as script 107 defines dbo.Event), speakers, sponsors, images (SQL) and five small files
    $setup = @"
DECLARE @pm varbinary(512), @pd varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passDeny', @PasswordEncrypted = @pd OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P5 $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P5 $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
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
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) SELECT @A, 8, N'E2E TT ' + RIGHT('00' + CAST(n AS varchar(3)), 2) + N' $tag', SYSUTCDATETIME(), NULL FROM (SELECT TOP (50) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS x;
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @MB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin2)');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey IS NULL), @XA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey = 1);
DECLARE @LB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 1), @CB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 2), @PB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @N datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0)), @D3 datetime2(0) = CONVERT(datetime2(0), '$d3 10:00:00', 120);
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy, IsDeleted) VALUES
 (@A, '$prefix A', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix B', 'An e2e event.', 0, DATEADD(hour, -2, @N), DATEADD(hour, 2, @N), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix C', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@B, '$prefix D', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LB, @CB, NULL, @PB, @MB, @MB, 0),
 (@A, '$prefix E', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix F', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix G', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix H', 'An e2e event.', 0, DATEADD(hour, -2, @N), DATEADD(hour, 2, @N), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix L', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix X', 'An e2e event.', 0, @D3, DATEADD(hour, 2, @D3), 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 1);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, Greeting1, Greeting2, OrganizerLogoFileName, CreatedBy)
SELECT Id, CASE WHEN Name = '$prefix A' OR Name = '$prefix F' THEN 500 WHEN Name = '$prefix E' THEN 3 WHEN Name = '$prefix L' THEN 99999 ELSE 25 END, N'e2e,p5', 1, 5, N'Welcome E2E', N'Thanks E2E', CASE WHEN Name = '$prefix A' THEN N'$($fileNames.logo)' END, CoordinatorUserId FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId IN (@A, @B);
DECLARE @EA int = (SELECT Id FROM dbo.Event WHERE Name = '$prefix A'), @EC int = (SELECT Id FROM dbo.Event WHERE Name = '$prefix C'), @EH int = (SELECT Id FROM dbo.Event WHERE Name = '$prefix H'), @EX int = (SELECT Id FROM dbo.Event WHERE Name = '$prefix X');
INSERT INTO Event.RegistrationSetting (EventId, IsRegistrationEnabled, StartDate, EndDate, MaxRegistrations, CreatedBy) VALUES (@EH, 1, '$lastWeek', '$yesterday', 0, @MA), (@EX, 1, '$d0', '$d3', 0, @MA);
INSERT INTO Event.EventImage (EventId, FileName, SortOrder, CreatedBy) VALUES (@EA, N'$($fileNames.image)', 1, @MA), (@EA, N'p5$tag-missing.png', 2, @MA), (@EC, N'$($fileNames.image)', 1, @MA);
INSERT INTO Event.EventPhoto (EventId, FileName, CreatedBy) VALUES (@EA, N'$($fileNames.photo)', @MA);
INSERT INTO Event.Speaker (EventId, FirstName, LastName, Email, JobTitle, Organization, Profile, LogoFileName, IsDeleted, CreatedBy) VALUES (@EA, N'Sam', N'Speaker $tag', N'speaker.$tag@secret-e2e.local', N'Teacher', N'E2E School', N'A profile.', N'$($fileNames.speaker)', 0, @MA);
INSERT INTO Event.Sponsor (EventId, Name, SponsorshipType, DonationType, Amount, LogoFileName, IsDeleted, CreatedBy) VALUES (@EA, N'Sponsor $tag', 1, 1, 1234.50, N'$($fileNames.sponsor)', 0, @MA);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12)) + '|' + CAST(@MA AS varchar(12)) + '|' + CAST(@MB AS varchar(12)) + '|' + CAST(@XA AS varchar(12)) + '|' + CAST(@PA AS varchar(12))
 + '|' + CAST(@EA AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix B') AS varchar(12)) + '|' + CAST(@EC AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix D') AS varchar(12))
 + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix E') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix F') AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix G') AS varchar(12))
 + '|' + CAST(@EH AS varchar(12)) + '|' + CAST((SELECT Id FROM dbo.Event WHERE Name = '$prefix L') AS varchar(12)) + '|' + CAST(@EX AS varchar(12))
 + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.deny3)') AS varchar(12)) + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.deny1)') AS varchar(12))
 + '|' + CAST((SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.gone)') AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Speaker WHERE EventId = @EA) AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.Sponsor WHERE EventId = @EA) AS varchar(12))
 + '|' + CAST((SELECT MIN(Id) FROM Event.EventImage WHERE EventId = @EA) AS varchar(12)) + '|' + CAST((SELECT MAX(Id) FROM Event.EventImage WHERE EventId = @EA) AS varchar(12)) + '|' + CAST((SELECT Id FROM Event.EventPhoto WHERE EventId = @EA) AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]; $adminId = [int]$ids[2]; $admin2Id = [int]$ids[3]; $completedId = [int]$ids[4]; $plannedId = [int]$ids[5]
    $evA = [int]$ids[6]; $evB = [int]$ids[7]; $evC = [int]$ids[8]; $evD = [int]$ids[9]; $evE = [int]$ids[10]; $evF = [int]$ids[11]; $evG = [int]$ids[12]; $evH = [int]$ids[13]; $evL = [int]$ids[14]; $evX = [int]$ids[15]
    $deny3Id = [int]$ids[16]; $deny1Id = [int]$ids[17]; $goneId = [int]$ids[18]; $speakerId = [int]$ids[19]; $sponsorId = [int]$ids[20]; $imageId = [int]$ids[21]; $missingImageId = [int]$ids[22]; $photoId = [int]$ids[23]
    foreach ($k in $fileNames.Keys)
    {
        $dir = Join-Path $DocBasePath $fileDirs[$k]
        if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null; $createdDirs.Add($dir) }
        [IO.File]::WriteAllBytes((Join-Path $dir $fileNames[$k]), $png)
    }

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $admin2Token = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin2; password = $passAdmin } '').Data.token
    $goneToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } '').Data.token
    Add-Case 'E5-00' 'Setup: three staff sign-ins (two organisers of two organisations, one account to be deleted later), ten events and the public rows (SQL), five small PNG files' 'three tokens, ten event ids, five files' "admin=$([bool]$adminToken) adminB=$([bool]$admin2Token) gone=$([bool]$goneToken) org=$orgA,$orgB events=$evA,$evB,$evC,$evD,$evE,$evF,$evG,$evH,$evL,$evX files=$((Files-OnDisk) - $filesBefore)" ($adminToken -and $admin2Token -and $goneToken -and $evA -gt 0 -and $evX -gt 0 -and ((Files-OnDisk) - $filesBefore) -eq 5)

    # staff fixtures through the API: ticket types, tickets, discounts, settings, the form
    $types = @{}; foreach ($t in @((Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $adminToken).Data)) { $types[$t.name] = [int]$t.id }
    $typeGa = $types['General Admission']; $typeVip = $types['VIP']; $typeEb = $types['Early Bird']; $typeStu = $types['Student']
    $extra = @((Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $adminToken).Data | Where-Object { $_.name -like "E2E TT * $tag" } | Sort-Object name | ForEach-Object { [int]$_.id })
    $typeB = [int]@((Invoke-Api 'GET' 'Ticket' 'GetTicketTypes' '' $null $admin2Token).Data)[0].id
    $soonDate = $soon.ToString('yyyy-MM-dd'); $soonTime = $soon.ToString('HH:mm')
    $tGa = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeGa $true 25 100 1 10) $adminToken).Data
    $tVip = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeVip $true 50 3 1 3) $adminToken).Data
    $tEb = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeEb $true 10 0 2 20) $adminToken).Data
    $tStu = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $true 20 0 1 5) $adminToken).Data
    $tFree = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $extra[0] $false $null 0 1 5) $adminToken).Data
    $tFuture = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $extra[1] $false $null 0 1 5 $d1 '09:00' $d2 '09:00') $adminToken).Data
    $tToDelete = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $extra[3] $false $null 0 1 5) $adminToken).Data
    Invoke-Sql "INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, Description, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode, IsDeleted, CreatedBy) VALUES ($evA, $($extra[2]), 0, 0, 0, N'An ended ticket.', DATEADD(day, -3, SYSUTCDATETIME()), DATEADD(day, -1, SYSUTCDATETIME()), 1, 5, 'TK' + RIGHT(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''), 10), 0, $adminId);" | Out-Null
    $tEnded = [int](Get-Scalar "SELECT Id FROM Event.Ticket WHERE EventId = $evA AND TicketTypeId = $($extra[2])")
    $dEarly = [int](Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Percent-Body $tGa 'EARLY' 10 1 $null 4) $adminToken).Data
    $dStu = [int](Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" (Amount-Body $tStu 'STU' 5 3 '1-2') $adminToken).Data
    $dB2g1 = [int](Invoke-Api 'POST' 'Discount' 'SaveDiscount' "eventId=$evA" @{ ticketId = $tEb; code = 'B2G1'; offerType = 1; buyQuantity = 2; getQuantity = 1; appliesTo = 1; ticketNumbers = '1' } $adminToken).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evA" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 0 } $adminToken | Out-Null
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evA" @{ title = 'E2E Sign Up'; description = 'Tell us more.'; questions = @(@{ id = 0; label = 'Shirt Size'; inputType = 3; options = 'S,M,L'; isRequired = $true }, @{ id = 0; label = 'Notes'; inputType = 1; isRequired = $false }, @{ id = 0; label = 'Birthday'; inputType = 4; isRequired = $false }) } $adminToken | Out-Null
    $qs = @((Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $adminToken).Data.questions)
    $qShirt = [int]$qs[0].id; $qNotes = [int]$qs[1].id; $qBirth = [int]$qs[2].id
    $shirt = @(@{ questionId = $qShirt; answer = 'M' })
    # event B (started, to be Completed later), H (period ended), G (period not open yet), E (3 participants), F (at most 2 registrations), D (organisation B), L (the largest bookings)
    $tB = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evB" (Ticket-Body $typeGa $true 10 0 1 5 $d0 '00:00' $soonDate $soonTime) $adminToken).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evB" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d0; maxRegistrations = 0 } $adminToken | Out-Null
    $tH = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evH" (Ticket-Body $typeGa $true 10 0 1 5 $d0 '00:00' $soonDate $soonTime) $adminToken).Data
    $tG = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evG" (Ticket-Body $typeGa $true 10 0 1 5) $adminToken).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evG" @{ isRegistrationEnabled = $true; startDate = $d3; endDate = $d3; maxRegistrations = 0 } $adminToken | Out-Null
    $tC = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evC" (Ticket-Body $typeGa $true 10 0 1 5) $adminToken).Data
    $tE = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evE" (Ticket-Body $typeGa $true 10 0 1 5) $adminToken).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evE" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 0 } $adminToken | Out-Null
    $tF = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evF" (Ticket-Body $typeGa $true 10 0 1 5) $adminToken).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evF" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 2 } $adminToken | Out-Null
    $tD = [int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evD" (Ticket-Body $typeB $true 12 0 1 5) $admin2Token).Data
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evD" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 0 } $admin2Token | Out-Null
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evD" @{ title = 'Bee Form'; questions = @(@{ id = 0; label = 'Bee Question'; inputType = 1; isRequired = $false }) } $admin2Token | Out-Null
    $qD = [int](Get-Scalar "SELECT Id FROM Event.RegistrationQuestion WHERE EventId = $evD")
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evL" @{ isRegistrationEnabled = $true; startDate = $d0; endDate = $d3; maxRegistrations = 0 } $adminToken | Out-Null
    Invoke-Api 'PUT' 'Registration' 'SaveRegistrationForm' "eventId=$evL" @{ questions = @(@{ id = 0; label = 'Long Answer'; inputType = 1; isRequired = $false }) } $adminToken | Out-Null
    $qLong = [int](Get-Scalar "SELECT Id FROM Event.RegistrationQuestion WHERE EventId = $evL")
    $lTickets = New-Object System.Collections.Generic.List[int]
    for ($i = 0; $i -lt 50; $i++) { $lTickets.Add([int](Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evL" (Ticket-Body $extra[$i] $false $null 0 1 $(if ($i -eq 0) { 100 } else { 5 })) $adminToken).Data) }
    $okTickets = @($tGa, $tVip, $tEb, $tStu, $tFree, $tFuture, $tToDelete, $tEnded, $tB, $tH, $tG, $tC, $tE, $tF, $tD, $qD, $qLong, $dEarly, $dStu, $dB2g1) | Where-Object { $_ -le 0 }
    Add-Case 'E5-01' 'Staff fixtures through the API: seven tickets and three discounts on event A, the form (3 questions), tickets and settings of events B, C, D, E, F, G, H and L (50 tickets), a form on D and L' 'every id > 0; 50 L tickets' "bad ids=$($okTickets.Count) L tickets=$($lTickets.Count) questions=$qShirt,$qNotes,$qBirth" ($okTickets.Count -eq 0 -and $lTickets.Count -eq 50 -and @($lTickets | Where-Object { $_ -le 0 }).Count -eq 0 -and $qShirt -gt 0)
    #endregion

    #region Public reads (anonymous): the event list, the landing, tickets with offers, the price preview, the form, files, countries and states
    $eventPage = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$prefix&pageSize=50" $null ''
    $listed = @($eventPage.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) })
    Add-Case 'E5-10' 'Anonymous find-events list (no token): only public events (registration enabled, not deleted, not ended, not Completed), by start then id: B and H (started), A, D, E, F, G, L (P5-6, 111 usp_PublicEvent_Manage 1); C (no registration) and X (deleted) are absent' '200; B,H,A,D,E,F,G,L' "$($eventPage.Status) $($listed -join ',') total=$($eventPage.Data.totalCount)" ($eventPage.Status -eq 200 -and ($listed -join ',') -eq 'B,H,A,D,E,F,G,L' -and $eventPage.Data.totalCount -eq 8)
    $row = @($eventPage.Data.items | Where-Object { $_.name -eq "$prefix A" })[0]
    $names = @($row.PSObject.Properties | ForEach-Object { $_.Name })
    Add-Case 'E5-11' 'The list row is minimal: id, name, mode, start, end, time zone, location, organiser name (the organisation) and the cover image id; no coordinator, volunteer, e-mail or description fields' 'only the 10 public fields' "$(($names | Sort-Object) -join ',') organiser=$($row.parishName)" ((($names | Sort-Object) -join ',') -eq ((@('id','name','modeOfEvent','startDate','startTime','endDate','timeZoneId','locationName','parishName','coverImageId') | Sort-Object) -join ',') -and $row.parishName -eq "E2E Org P5 $tag A" -and $row.coverImageId -eq $imageId)
    $p1 = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$prefix&pageSize=2&pageNumber=2" $null ''
    $p2 = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$($prefix.ToLower())%20e" $null ''
    $p3 = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$prefix&sortDescending=true&pageSize=3" $null ''
    Add-Case 'E5-12' 'Find-events paging and search in SQL: page 2 of size 2 = A... (H, then A?) by start order; a lower-case prefix plus " e" finds event E only (default collation); descending sort is accepted' '200; page 2 holds the 3rd and 4th events A and D; search finds E' "$($p1.Status) page2=$(@($p1.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) }) -join ',') pages=$($p1.Data.totalPages); search $($p2.Status) $(@($p2.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) }) -join ','); desc $($p3.Status) n=$(@($p3.Data.items).Count)" ($p1.Status -eq 200 -and (@($p1.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) }) -join ',') -eq 'A,D' -and $p1.Data.totalPages -eq 4 -and $p2.Status -eq 200 -and (@($p2.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) }) -join ',') -eq 'E' -and $p3.Status -eq 200 -and @($p3.Data.items).Count -eq 3)
    $bad = @(@('page size 101', "pageSize=101"), @('page size 0', 'pageSize=0'), @('page number 0', 'pageNumber=0'), @('search 101', "search=$('s' * 101)"), @('sort with symbols', 'sortBy=name;drop'), @('page size text', 'pageSize=abc')) | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'PublicEvent' 'GetEvents' $_[1] $null '').Status)" }
    $ok = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "pageSize=100&search=$('s' * 100)" $null ''
    Add-Case 'E5-13' 'Find-events invalid queries are 400; the boundaries (page size 100, search of 100 characters) are 200 with no row' 'six 400; 200 total 0' "$($bad -join ' '); $($ok.Status) total=$($ok.Data.totalCount) size=$($ok.Data.pageSize)" (@($bad | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $bad.Count -eq 6 -and $ok.Status -eq 200 -and $ok.Data.totalCount -eq 0 -and $ok.Data.pageSize -eq 100)
    $ev = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evA" $null ''
    $d = $ev.Data
    $secret = @('coordinator', 'volunteer', 'maxVolunteers', 'tags', $mail.admin, "speaker.$tag@secret-e2e.local", 'createdBy', 'numberOfParticipants', 'orgId', 'logoFileName', 'amount', '1234.5') | Where-Object { $ev.Raw -match [regex]::Escape($_) }
    Add-Case 'E5-14' 'Public event landing (A): name, dates, greetings, currency, organiser logo flag, registration open, 2 images, 1 speaker (no e-mail), 1 sponsor (no amount), 1 photo; NO coordinator, volunteer, participant-count, e-mail or amount data anywhere in the answer (P5-6, P5-15, 111 ActionId 2)' '200; Welcome E2E; registrationOpen true; counts 2/1/1/1; no private field in the JSON' "$($ev.Status) $($d.name) $($d.greeting1) open=$($d.registrationOpen) completed=$($d.isCompleted) logo=$($d.hasOrganizerLogo) images=$(@($d.images).Count) speakers=$(@($d.speakers).Count) sponsors=$(@($d.sponsors).Count) photos=$(@($d.photos).Count) leaked=[$($secret -join ',')]" ($ev.Status -eq 200 -and $d.name -eq "$prefix A" -and $d.greeting1 -eq 'Welcome E2E' -and $d.registrationOpen -eq $true -and $d.isCompleted -eq $false -and $d.hasOrganizerLogo -eq $true -and @($d.images).Count -eq 2 -and @($d.speakers).Count -eq 1 -and @($d.sponsors).Count -eq 1 -and @($d.photos).Count -eq 1 -and $secret.Count -eq 0)
    $r1 = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evC" $null ''
    $r2 = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evX" $null ''
    $r3 = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' 'eventId=999999999' $null ''
    $r4 = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' 'eventId=0' $null ''
    $r5 = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' 'eventId=-5' $null ''
    $r6 = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' 'eventId=abc' $null ''
    Add-Case 'E5-15' 'A non-public event answers 404 and no data: no registration setting (C), deleted (X), unknown id, 0 and -5; a non-number is 400' '404 x5 No Record Found.; 400' "$($r1.Status) $($r2.Status) $($r3.Status) $($r4.Status) $($r5.Status) $($r1.Message); $($r6.Status); data=$($null -ne $r1.Data)" (($r1.Status, $r2.Status, $r3.Status, $r4.Status, $r5.Status | Where-Object { $_ -ne 404 }).Count -eq 0 -and $r1.Message -eq 'No Record Found.' -and $null -eq $r1.Data -and $r6.Status -eq 400)
    $t = Invoke-Api 'GET' 'PublicEvent' 'GetTickets' "eventId=$evA" $null ''
    $tk = @{}; foreach ($x in @($t.Data.tickets)) { $tk[$x.name] = $x }
    $offers = @($tk['General Admission'].offers | ForEach-Object { $_.code }) -join ','
    Add-Case 'E5-16' 'Public tickets of A: header (name, currency, registration open) and the live tickets with what is left (VIP 3 of 3, unlimited = null), on-sale flag (future and ended tickets are shown as not on sale), and the offers of today (EARLY on General Admission, STU on Student, B2G1 on Early Bird) (111 ActionId 3)' '200; 8 live tickets; VIP remaining 3; GA remaining 100; Free null; Future/Ended not on sale; offers EARLY / STU / B2G1' "$($t.Status) $($t.Data.eventName) open=$($t.Data.registrationOpen) n=$(@($t.Data.tickets).Count) vip=$($tk['VIP'].remaining)/$($tk['VIP'].isOnSale) ga=$($tk['General Admission'].remaining) offers=$offers stu=$(@($tk['Student'].offers | ForEach-Object { $_.code }) -join ',') eb=$(@($tk['Early Bird'].offers | ForEach-Object { $_.code }) -join ',')" ($t.Status -eq 200 -and $t.Data.registrationOpen -eq $true -and @($t.Data.tickets).Count -eq 8 -and $tk['VIP'].remaining -eq 3 -and $tk['VIP'].isOnSale -eq $true -and $tk['General Admission'].remaining -eq 100 -and $offers -eq 'EARLY' -and (@($tk['Student'].offers | ForEach-Object { $_.code }) -join ',') -eq 'STU' -and (@($tk['Early Bird'].offers | ForEach-Object { $_.code }) -join ',') -eq 'B2G1')
    $notOn = @($t.Data.tickets | Where-Object { -not $_.isOnSale } | ForEach-Object { $_.description }) -join ','
    $c1 = Invoke-Api 'GET' 'PublicEvent' 'GetTickets' "eventId=$evC" $null ''
    $c2 = Invoke-Api 'GET' 'PublicEvent' 'GetTickets' "eventId=$evX" $null ''
    $c3 = Invoke-Api 'GET' 'PublicEvent' 'GetTickets' "eventId=$evH" $null ''
    $c4 = Invoke-Api 'GET' 'PublicEvent' 'GetTickets' "eventId=$evG" $null ''
    Add-Case 'E5-17' 'Public tickets: not-public events (C no registration, X deleted) are 404; an event whose registration period ended (H) or has not started (G) is shown with registrationOpen false' '404, 404; 200 false; 200 false' "$($c1.Status), $($c2.Status); H $($c3.Status) $($c3.Data.registrationOpen); G $($c4.Status) $($c4.Data.registrationOpen); not on sale: $(@($t.Data.tickets | Where-Object { -not $_.isOnSale }).Count)" ($c1.Status -eq 404 -and $c2.Status -eq 404 -and $c3.Status -eq 200 -and $c3.Data.registrationOpen -eq $false -and $c4.Status -eq 200 -and $c4.Data.registrationOpen -eq $false -and @($t.Data.tickets | Where-Object { -not $_.isOnSale }).Count -eq 2)
    $pv = @{}
    foreach ($case in @(@('ga3', $tGa, 3), @('eb7', $tEb, 7), @('stu3', $tStu, 3), @('vip2', $tVip, 2), @('free2', $tFree, 2))) { $x = Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$($case[1])&quantity=$($case[2])" $null ''; $pv[$case[0]] = $x }
    $fmt = { param($x) "$(Money $x.Data.ticketAmount)/$(Money $x.Data.discountAmount)/$(Money $x.Data.totalAmount)/$($x.Data.discountCodes)" }
    $got = "$(& $fmt $pv['ga3']) $(& $fmt $pv['eb7']) $(& $fmt $pv['stu3']) $(& $fmt $pv['vip2']) $(& $fmt $pv['free2'])"
    Add-Case 'E5-18' 'Anonymous live price preview with the live discounts (rules of 089/111 fn_TicketOrderDiscount): GA 3 x 25 less 10 percent = 75/7.50/67.50 EARLY; Early Bird 7 x 10 with buy 2 get 1 free = 70/20/50 B2G1; Student 3 x 20 with reduction 5 on numbers 1-2 = 60/10/50 STU; VIP 2 = 100; free 2 = 0' '75.00/7.50/67.50/EARLY 70.00/20.00/50.00/B2G1 60.00/10.00/50.00/STU 100.00/0.00/100.00/ 0.00/0.00/0.00/' $got (($pv.Values | Where-Object { $_.Status -ne 200 }).Count -eq 0 -and $got -eq '75.00/7.50/67.50/EARLY 70.00/20.00/50.00/B2G1 60.00/10.00/50.00/STU 100.00/0.00/100.00/ 0.00/0.00/0.00/')
    $q = @(
        @('GA 11 above max 10', (Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=11" $null '')),
        @('Early Bird 1 below min 2', (Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tEb&quantity=1" $null '')),
        @('quantity 0', (Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=0" $null '')),
        @('quantity 101', (Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=101" $null '')),
        @('unknown ticket', (Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=999999999&quantity=1" $null '')),
        @('ticket of another event', (Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tD&quantity=1" $null '')),
        @('event C not public', (Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evC&ticketId=$tC&quantity=1" $null '')),
        @('event X deleted', (Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evX&ticketId=$tGa&quantity=1" $null ''))
    )
    Add-Case 'E5-19' 'Price preview refusals: above the tickets per order and below the minimum 422 The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket. (-14); quantity 0 and 101 are 400; unknown ticket, ticket of another event, non-public and deleted events 404' '422 422 400 400 404 404 404 404' ((Statuses $q) -join ' ') ($q[0][1].Status -eq 422 -and $q[0][1].Message -eq 'The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.' -and $q[1][1].Status -eq 422 -and $q[2][1].Status -eq 400 -and $q[3][1].Status -eq 400 -and (@($q[4..7] | Where-Object { $_[1].Status -ne 404 }).Count -eq 0))
    $f = Invoke-Api 'GET' 'PublicEvent' 'GetRegistrationForm' "eventId=$evA" $null ''
    $f2 = Invoke-Api 'GET' 'PublicEvent' 'GetRegistrationForm' "eventId=$evC" $null ''
    Add-Case 'E5-20' 'Public registration form of A (title, 3 questions in order, required flag); event C 404' '200 E2E Sign Up; Shirt Size(required), Notes, Birthday; 404' "$($f.Status) $($f.Data.title) $(@($f.Data.questions | ForEach-Object { "$($_.label)=$($_.isRequired)" }) -join ','); $($f2.Status)" ($f.Status -eq 200 -and $f.Data.title -eq 'E2E Sign Up' -and (@($f.Data.questions | ForEach-Object { "$($_.label)=$($_.isRequired)" }) -join ',') -eq 'Shirt Size=True,Notes=False,Birthday=False' -and $f2.Status -eq 404)
    $co = Invoke-Api 'GET' 'PublicEvent' 'GetCountries' 'pageSize=100' $null ''
    $countryId = [int]@($co.Data.items)[0].id
    $st = Invoke-Api 'GET' 'PublicEvent' 'GetStates' "countryId=$countryId&pageSize=100" $null ''
    $stateId = if (@($st.Data.items).Count -gt 0) { [int]@($st.Data.items)[0].id } else { 0 }
    Add-Case 'E5-21' 'Anonymous country and state lists for the sign-up form (dbo.Country, dbo.State)' '200 with countries; 200 states of the first country' "$($co.Status) countries=$(@($co.Data.items).Count) first=$countryId; $($st.Status) states=$(@($st.Data.items).Count)" ($co.Status -eq 200 -and $countryId -gt 0 -and $st.Status -eq 200)
    # files: served for a public event only
    $fl = @(
        @('image', (Invoke-File "eventId=$evA&kind=1&id=$imageId")), @('logo', (Invoke-File "eventId=$evA&kind=2&id=0")), @('speaker', (Invoke-File "eventId=$evA&kind=3&id=$speakerId")),
        @('sponsor', (Invoke-File "eventId=$evA&kind=4&id=$sponsorId")), @('photo', (Invoke-File "eventId=$evA&kind=5&id=$photoId"))
    )
    $same = @($fl | Where-Object { $_[1].Status -eq 200 -and $_[1].ContentType -eq 'image/png' -and ([Convert]::ToBase64String($_[1].Bytes) -eq [Convert]::ToBase64String($png)) })
    Add-Case 'E5-22' 'Public files of A (kinds image, organiser logo, speaker, sponsor, photo) are served without a token with the PNG content type and the bytes of the file (P5-15)' 'five 200 image/png with the same bytes' "$(($fl | ForEach-Object { "$($_[0])=$($_[1].Status)/$($_[1].ContentType)" }) -join ' ') same=$($same.Count)" ($same.Count -eq 5)
    $fb = @(
        @('image of C (not public)', (Invoke-File "eventId=$evC&kind=1&id=$imageId")), @('image id of A on event D', (Invoke-File "eventId=$evD&kind=1&id=$imageId")), @('file missing on disk', (Invoke-File "eventId=$evA&kind=1&id=$missingImageId")),
        @('kind 99', (Invoke-File "eventId=$evA&kind=99&id=$imageId")), @('kind 0', (Invoke-File "eventId=$evA&kind=0&id=$imageId")), @('unknown id', (Invoke-File "eventId=$evA&kind=1&id=999999999")),
        @('speaker id on kind sponsor', (Invoke-File "eventId=$evA&kind=4&id=$speakerId")), @('deleted event X', (Invoke-File "eventId=$evX&kind=1&id=$imageId")), @('kind text', (Invoke-File "eventId=$evA&kind=abc&id=1"))
    )
    $fbBad = @($fb | Where-Object { $_[0] -notin 'kind text', 'kind 99', 'kind 0' -and ($_[1].Status -ne 404 -or $_[1].Bytes.Length -gt 400) })
    Add-Case 'E5-23' 'Public file refusals are 404 without a file: image of a non-public event, id of another event, a row whose file is missing on disk, unknown id, a speaker id on the sponsor kind, deleted event; a kind that is not a defined kind (99, 0) or not a number is 400' 'six 404 (small JSON); three 400' (($fb | ForEach-Object { "$($_[0])=$($_[1].Status)" }) -join '; ') ($fbBad.Count -eq 0 -and @($fb | Where-Object { $_[0] -in 'kind text', 'kind 99', 'kind 0' } | Where-Object { $_[1].Status -ne 400 }).Count -eq 0)
    $sw = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evA" (Settings-Body $false) $adminToken
    $ev2 = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evA" $null ''
    $sf = Invoke-File "eventId=$evA&kind=3&id=$speakerId"
    $sw2 = Invoke-Api 'PUT' 'EventSetting' 'UpdateEventSetting' "eventId=$evA" (Settings-Body $true) $adminToken
    $ev3 = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evA" $null ''
    Add-Case 'E5-24' 'Module switch: Speakers switched off in the event settings hides the speakers of the public landing and their logo file (404); switched on again they are back (P5-15)' 'off: 0 speakers, file 404; on: 1 speaker' "settings $($sw.Status); off speakers=$(@($ev2.Data.speakers).Count) file=$($sf.Status); on $($sw2.Status) speakers=$(@($ev3.Data.speakers).Count)" ($sw.Status -eq 200 -and @($ev2.Data.speakers).Count -eq 0 -and $sf.Status -eq 404 -and $sw2.Status -eq 200 -and @($ev3.Data.speakers).Count -eq 1)
    $burst = New-Object System.Collections.Generic.List[int]
    1..60 | ForEach-Object { $burst.Add((Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$prefix&pageSize=1" $null '').Status) }
    $dist = ($burst | Group-Object | ForEach-Object { "$($_.Name)x$($_.Count)" }) -join ' '
    Add-Case 'E5-25' 'Burst of 60 anonymous find-events calls in a row: the code has NO rate limiter on the anonymous endpoints (no AddRateLimiter in the Event API or the gateway), so all are 200; a gateway that limits would answer 429, which is accepted and shown' 'all 200 (or 429 from a limiting gateway)' $dist (@($burst | Where-Object { $_ -ne 200 -and $_ -ne 429 }).Count -eq 0)
    $huge = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$('x' * 20000)" $null ''
    Add-Case 'E5-26' 'A 20,000-character query string on an anonymous endpoint is refused (never 200 or 500)' '400, 404, 414 or 431' "$($huge.Status)" ($huge.Status -in 400, 404, 414, 431)
    #endregion

    #region Participant account: sign-up, validation, duplicates, sign-in, token, profile, change password, e-mail verification (mail off)
    $su = Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' @{ email = $pmail.p1; password = $pass1; confirmPassword = $pass1; firstName = ' Pat '; middleName = 'Q'; lastName = 'Joiner'; dateOfBirth = '1990-01-31'; gender = 2; phone = '5551234567'; addressLine1 = '1 Test Street'; addressLine2 = 'Apt 2'; city = 'Testville'; stateId = $(if ($stateId -gt 0) { $stateId } else { $null }); zipCode = '12345'; countryId = $countryId } ''
    $si1 = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $pass1 } ''
    $t1 = $si1.Data.token; $id1 = [int]$si1.Data.participant.id; if ($id1 -gt 0) { $pIds.Add($id1) }
    $row = Get-Scalar "SELECT Email + '|' + FirstName + '|' + CAST(IsEmailVerified AS varchar(1)) + '|' + CAST(IsActive AS varchar(1)) + '|' + CAST(DATALENGTH(PasswordEncrypted) AS varchar(8)) + '|' + CASE WHEN PasswordEncrypted = CAST(N'$pass1' AS varbinary(512)) THEN 'plain' ELSE 'enc' END FROM Event.Participant WHERE Id = $id1"
    $leak = @($pass1, $passAdmin) | Where-Object { $su.Raw.Contains($_) }
    Add-Case 'E5-30' 'Participant sign-up (anonymous): 201 Registration Received. Please Sign In To Continue., no token and no data in the answer, the account signs in next (token + account), name trimmed, unverified and active, the password stored encrypted (never plain) and in no answer (P5-2, P5-3, 111 usp_Participant_Manage 1)' "201 Registration Received. Please Sign In To Continue.; $($pmail.p1)|Pat|0|1|<enc>" "$($su.Status) $($su.Message); $row; token=$([bool]$t1) leak=$($leak.Count)" ($su.Status -eq 201 -and $su.Message -eq 'Registration Received. Please Sign In To Continue.' -and $null -eq $su.Data -and [bool]$t1 -and $id1 -gt 0 -and $row -match "^$([regex]::Escape($pmail.p1))\|Pat\|0\|1\|\d+\|enc$" -and $leak.Count -eq 0 -and $su.Raw -notmatch '(?i)password')
    $claims = Get-TokenClaims $t1
    $cn = @($claims.PSObject.Properties | ForEach-Object { $_.Name }) | Sort-Object
    Add-Case 'E5-31' 'The participant token (P5-1, security review L2): audience <Audience>.Participant, valid for exactly the configured JWTSetting:AccessTokenMinutes (480), claims UserId (= the participant id), UserName, Email, FirstName, LastName only; NO RoleId, ParishId or DioceseId; it expires in the configured minutes' 'aud CatholicConnect.Clients.Participant; claims without RoleId/ParishId/DioceseId' "aud=$($claims.aud) iss=$($claims.iss) claims=$($cn -join ',') user=$($claims.UserId -eq "$id1")" (([int]($claims.exp - $claims.nbf) -eq (60 * [int]$settings.JWTSetting.AccessTokenMinutes)) -and $claims.aud -eq ($settings.JWTSetting.Audience + '.Participant') -and $claims.iss -eq $settings.JWTSetting.Issuer -and $claims.UserId -eq "$id1" -and $cn -notcontains 'RoleId' -and $cn -notcontains 'ParishId' -and $cn -notcontains 'DioceseId' -and $cn -contains 'Email' -and $cn -contains 'exp')
    $dup1 = Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' (Signup-Body $pmail.p1 $pass1) ''
    $dup2 = Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' (Signup-Body $pmail.p1.ToUpper() $pass1) ''
    $dup3 = Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' (Signup-Body "  $($pmail.p1)" $pass1) ''
    $cnt = Get-Scalar "SELECT COUNT(*) FROM Event.Participant WHERE Email LIKE '$tag.p1%'"
    Add-Case 'E5-32' 'Duplicate e-mail (same, upper case) is answered exactly like a new one, 201 Registration Received. Please Sign In To Continue. with no data (-1 is not told, security review M3); the same with leading spaces is refused 400 by the e-mail pattern; nothing is created' '201 201 400, same message and no data; one row' "$($dup1.Status) $($dup2.Status) $($dup3.Status) $($dup1.Message); rows=$cnt" ($dup1.Status -eq 201 -and $dup2.Status -eq 201 -and $dup3.Status -eq 400 -and $dup1.Message -eq $su.Message -and $dup2.Message -eq $su.Message -and $null -eq $dup1.Data -and $null -eq $dup2.Data -and $cnt -eq '1')
    $base = Signup-Body "$tag.v@e2e.catholicconnect.local" (New-Password)
    $badSignups = @(
        @('no email', (With $base 'email' '')), @('bad email', (With $base 'email' 'not-an-email')), @('email 256', (With $base 'email' (('a' * 64) + '@' + ('d' * 63) + '.' + ('d' * 63) + '.' + ('d' * 63)))),
        @('no password', (With (With $base 'password' '') 'confirmPassword' '')), @('password 7', (With (With $base 'password' 'Aa1!aaa') 'confirmPassword' 'Aa1!aaa')), @('no upper', (With (With $base 'password' 'aa1!aaaa') 'confirmPassword' 'aa1!aaaa')),
        @('no digit', (With (With $base 'password' 'Aaa!aaaa') 'confirmPassword' 'Aaa!aaaa')), @('no symbol', (With (With $base 'password' 'Aa1aaaaa') 'confirmPassword' 'Aa1aaaaa')), @('password 41', (With (With $base 'password' ('Aa1!' + ('a' * 37))) 'confirmPassword' ('Aa1!' + ('a' * 37)))),
        @('confirm differs', (With $base 'confirmPassword' 'Different1!')), @('no first name', (With $base 'firstName' '')), @('first name 51', (With $base 'firstName' ('f' * 51))), @('middle 51', (With $base 'middleName' ('m' * 51))),
        @('no last name', (With $base 'lastName' '')), @('last name 51', (With $base 'lastName' ('l' * 51))), @('birth date today', (With $base 'dateOfBirth' $d0)), @('birth date future', (With $base 'dateOfBirth' $d3)), @('gender 4', (With $base 'gender' 4)), @('gender 0', (With $base 'gender' 0)),
        @('no phone', (With $base 'phone' '')), @('phone 21', (With $base 'phone' ('1' * 21))), @('no address', (With $base 'addressLine1' '')), @('address 101', (With $base 'addressLine1' ('a' * 101))), @('address2 101', (With $base 'addressLine2' ('a' * 101))),
        @('no city', (With $base 'city' '')), @('city 51', (With $base 'city' ('c' * 51))), @('no zip', (With $base 'zipCode' '')), @('zip 11', (With $base 'zipCode' ('1' * 11))), @('state 0', (With $base 'stateId' 0)), @('country -1', (With $base 'countryId' -1))
    )
    $badStatus = @($badSignups | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' $_[1] '').Status)" })
    $noneCreated = Get-Scalar "SELECT COUNT(*) FROM Event.Participant WHERE Email LIKE '$tag.v@%'"
    Add-Case 'E5-33' 'Sign-up validation (FluentValidation 400 before the action): 30 invalid forms (e-mail, password rules and limits, confirm, every name / phone / address / city / zip limit, birth date today and future, gender, ids)' 'all 400; no row created' "$($badStatus -join ' '); created=$noneCreated" (@($badStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $badStatus.Count -eq 30 -and $noneCreated -eq '0')
    $okFields = (@{ email = $pmail.max; password = ('Aa1!' + ('x' * 36)); confirmPassword = ('Aa1!' + ('x' * 36)); firstName = ('F' * 50); middleName = ('M' * 50); lastName = ('L' * 50); dateOfBirth = '1990-01-31'; gender = 3; phone = ('1' * 20); addressLine1 = ('A' * 100); addressLine2 = ('B' * 100); city = ('C' * 50); zipCode = ('9' * 10); countryId = $countryId })
    $mx = Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' $okFields ''
    $idMax = [int](Get-Scalar "SELECT Id FROM Event.Participant WHERE Email = '$($pmail.max)'"); if ($idMax -gt 0) { $pIds.Add($idMax) }
    $row = Get-Scalar "SELECT CAST(LEN(Email) AS varchar(4)) + '|' + CAST(LEN(FirstName) AS varchar(4)) + '|' + CAST(LEN(MiddleName) AS varchar(4)) + '|' + CAST(LEN(LastName) AS varchar(4)) + '|' + CAST(LEN(Phone) AS varchar(4)) + '|' + CAST(LEN(AddressLine1) AS varchar(4)) + '|' + CAST(LEN(AddressLine2) AS varchar(4)) + '|' + CAST(LEN(City) AS varchar(4)) + '|' + CAST(LEN(ZipCode) AS varchar(4)) FROM Event.Participant WHERE Id = $idMax"
    $siMax = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.max; password = ('Aa1!' + ('x' * 36)) } ''
    Add-Case 'E5-34' 'Sign-up maximums are stored and the account signs in: e-mail 255, password 40, names 50, phone 20, addresses 100, city 50, zip 10' '201; 255|50|50|50|20|100|100|50|10; sign-in 200' "$($mx.Status) $($mx.Message); $row; sign-in $($siMax.Status) $($siMax.Message)" ($mx.Status -eq 201 -and $row -eq '255|50|50|50|20|100|100|50|10' -and $siMax.Status -eq 200)
    $mn = Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' (With (With (Signup-Body "$tag.min@e2e.catholicconnect.local" 'Aa1!aaaa') 'phone' '1') 'zipCode' '1') ''
    $idMin = [int](Get-Scalar "SELECT Id FROM Event.Participant WHERE Email = '$tag.min@e2e.catholicconnect.local'"); if ($idMin -gt 0) { $pIds.Add($idMin) }
    Add-Case 'E5-35' 'Sign-up minimums: a password of exactly 8 characters, one-character phone and zip, no state, no country, no birth date, no gender are accepted' '201' "$($mn.Status) $($mn.Message)" ($mn.Status -eq 201)
    $race = Invoke-Parallel @(
        @{ Method = 'POST'; Controller = 'ParticipantAccount'; Action = 'SignUp'; Query = ''; Body = (Signup-Body $pmail.dup 'Aa1!aaaa'); Token = '' },
        @{ Method = 'POST'; Controller = 'ParticipantAccount'; Action = 'SignUp'; Query = ''; Body = (Signup-Body $pmail.dup 'Aa1!aaaa'); Token = '' },
        @{ Method = 'POST'; Controller = 'ParticipantAccount'; Action = 'SignUp'; Query = ''; Body = (Signup-Body $pmail.dup 'Aa1!aaaa'); Token = '' })
    $dupRows = Get-Scalar "SELECT COUNT(*) FROM Event.Participant WHERE Email = '$($pmail.dup)'"
    foreach ($x in @(Get-Scalar "SELECT Id FROM Event.Participant WHERE Email = '$($pmail.dup)'")) { if ($x) { $pIds.Add([int]$x) } }
    Add-Case 'E5-36' 'Three sign-ups of the same new e-mail started at the same moment: all three are answered 201 with the same neutral text, and exactly one account row is made (UPDLOCK/HOLDLOCK and the unique index; 111 usp_Participant_Manage 1)' 'three 201; 1 row' "$(($race | ForEach-Object { $_.Status }) -join ',') rows=$dupRows" ((@($race | Where-Object { $_.Status -eq 201 }).Count -eq 3) -and $dupRows -eq '1')
    $si = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $pass1 } ''
    $siCase = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1.ToUpper(); password = $pass1 } ''
    $siWrong = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = 'Wrong!Pass1' } ''
    $siUnknown = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = "$tag.nobody$domain"; password = $pass1 } ''
    $siPwCase = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $pass1.ToLower() } ''
    Add-Case 'E5-37' 'Sign-in: right password 200 Signed In Successfully. with a token and the account; e-mail in another letter case works; wrong password (also the right one in lower case) and unknown e-mail give the SAME 401 Invalid Email Or Password. (no user enumeration, P5-4)' '200; 200; 401 x3 same text' "$($si.Status) $($si.Message) token=$([bool]$si.Data.token); $($siCase.Status); $($siWrong.Status) $($siWrong.Message); $($siUnknown.Status) $($siUnknown.Message); $($siPwCase.Status)" ($si.Status -eq 200 -and $si.Message -eq 'Signed In Successfully.' -and [bool]$si.Data.token -and $siCase.Status -eq 200 -and $siWrong.Status -eq 401 -and $siUnknown.Status -eq 401 -and $siPwCase.Status -eq 401 -and $siWrong.Message -eq 'Invalid Email Or Password.' -and $siUnknown.Message -eq $siWrong.Message)
    $siBad = @(@('no email', @{ email = ''; password = 'x' }), @('no password', @{ email = $pmail.p1; password = '' }), @('bad email', @{ email = 'nope'; password = 'x' }), @('password 41', @{ email = $pmail.p1; password = ('p' * 41) }), @('email 256', @{ email = (('a' * 64) + '@' + ('d' * 63) + '.' + ('d' * 63) + '.' + ('d' * 63)); password = 'x' })) | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' $_[1] '').Status)" }
    $inj = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = "x' OR '1'='1@e2e.local"; password = "' OR 1=1 --" } ''
    Add-Case 'E5-38' 'Sign-in validation 400 (no e-mail, no password, bad e-mail, password 41, e-mail 256); a SQL-injection style e-mail and password are refused as data (never 200 or 500)' 'five 400; 400 or 401' "$($siBad -join ' '); inject=$($inj.Status)" (@($siBad | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $siBad.Count -eq 5 -and $inj.Status -in 400, 401)
    $pe = Invoke-Sql "DECLARE @pe varbinary(512); EXEC dbo.usp_Password_Encrypt @Password = N'$pass3', @PasswordEncrypted = @pe OUTPUT; INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, LastName, Phone, AddressLine1, City, ZipCode, IsActive) VALUES (N'$($pmail.inactive)', @pe, N'E2E', N'Inactive', N'5551234567', N'1 Test Street', N'Testville', N'12345', 0); SELECT CAST(SCOPE_IDENTITY() AS varchar(12));" | Select-Object -Last 1
    $idInactive = [int]$pe; $pIds.Add($idInactive)
    $inRight = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.inactive; password = $pass3 } ''
    $inWrong = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.inactive; password = 'Wrong!Pass1' } ''
    $forgedInactive = Invoke-Api 'GET' 'ParticipantAccount' 'GetProfile' '' $null (New-ForgedParticipantToken $idInactive $pmail.inactive)
    Add-Case 'E5-39' 'An inactive participant (row inserted by SQL with IsActive 0): the right password gives 403 Your Account Is Disabled., a wrong password the same 401 as everyone (no hint); a validly signed token of that account cannot read the profile (401)' '403 Your Account Is Disabled.; 401; 401' "$($inRight.Status) $($inRight.Message); $($inWrong.Status); profile $($forgedInactive.Status)" ($inRight.Status -eq 403 -and $inRight.Message -eq 'Your Account Is Disabled.' -and $inWrong.Status -eq 401 -and $forgedInactive.Status -eq 401)
    $sx1 = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $pmail.p1; password = $pass1 } ''
    $sx2 = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } ''
    Add-Case 'E5-40' 'Two identity stores: the participant credentials do not sign in on the staff sign-in, and the staff credentials do not sign in on the participant sign-in (EV3)' '401 (or 403) and 401' "staff sign-in with participant account $($sx1.Status) $($sx1.Message); participant sign-in with staff account $($sx2.Status) $($sx2.Message)" ($sx1.Status -in 401, 403 -and $null -eq $sx1.Data.token -and $sx2.Status -eq 401)
    $pr = Invoke-Api 'GET' 'ParticipantAccount' 'GetProfile' '' $null $t1
    $prNames = @($pr.Data.PSObject.Properties | ForEach-Object { $_.Name })
    Add-Case 'E5-41' 'Profile of the signed-in participant: all fields with the state and country names, no password; no token 401' '200 Pat/Q/Joiner, Apt 2, country name; no password field; 401 without a token' "$($pr.Status) $($pr.Data.firstName)/$($pr.Data.middleName)/$($pr.Data.lastName) $($pr.Data.addressLine2) $($pr.Data.countryName) verified=$($pr.Data.isEmailVerified) fields=$($prNames.Count); anonymous $((Invoke-Api 'GET' 'ParticipantAccount' 'GetProfile' '' $null '').Status)" ($pr.Status -eq 200 -and $pr.Data.firstName -eq 'Pat' -and $pr.Data.middleName -eq 'Q' -and $pr.Data.addressLine2 -eq 'Apt 2' -and [bool]$pr.Data.countryName -and $pr.Data.isEmailVerified -eq $false -and ($prNames -join ',') -notmatch '(?i)password' -and (Invoke-Api 'GET' 'ParticipantAccount' 'GetProfile' '' $null '').Status -eq 401)
    # change password
    $cpWrong = Invoke-Api 'POST' 'ParticipantAccount' 'ChangePassword' '' @{ currentPassword = 'Wrong!Pass1'; newPassword = 'New!Pass1aa'; confirmPassword = 'New!Pass1aa' } $t1
    $cpBad = @(@('no current', @{ currentPassword = ''; newPassword = 'New!Pass1aa'; confirmPassword = 'New!Pass1aa' }), @('new 7', @{ currentPassword = $pass1; newPassword = 'Aa1!aaa'; confirmPassword = 'Aa1!aaa' }), @('new weak', @{ currentPassword = $pass1; newPassword = 'alllowercase1!'; confirmPassword = 'alllowercase1!' }),
               @('new 41', @{ currentPassword = $pass1; newPassword = ('Aa1!' + ('a' * 37)); confirmPassword = ('Aa1!' + ('a' * 37)) }), @('confirm differs', @{ currentPassword = $pass1; newPassword = 'New!Pass1aa'; confirmPassword = 'Other!Pass1aa' }), @('current 41', @{ currentPassword = ('p' * 41); newPassword = 'New!Pass1aa'; confirmPassword = 'New!Pass1aa' })) | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'ParticipantAccount' 'ChangePassword' '' $_[1] $t1).Status)" }
    $stillOld = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $pass1 } ''
    Add-Case 'E5-42' 'Change password refusals: the wrong current password is 422 The Current Password Is Incorrect. (P5-5, -3); invalid new passwords and a missing current one are 400; nothing changed (the old password still signs in)' '422; six 400; old password 200' "$($cpWrong.Status) $($cpWrong.Message); $($cpBad -join ' '); old $($stillOld.Status)" ($cpWrong.Status -eq 422 -and $cpWrong.Message -eq 'The Current Password Is Incorrect.' -and @($cpBad | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $cpBad.Count -eq 6 -and $stillOld.Status -eq 200)
    $newPass = 'New!' + (New-Password).Substring(4)
    $cp = Invoke-Api 'POST' 'ParticipantAccount' 'ChangePassword' '' @{ currentPassword = $pass1; newPassword = $newPass; confirmPassword = $newPass } $t1
    $oldNow = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $pass1 } ''
    $newNow = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $newPass } ''
    $cp8 = Invoke-Api 'POST' 'ParticipantAccount' 'ChangePassword' '' @{ currentPassword = $newPass; newPassword = 'Aa1!aaaa'; confirmPassword = 'Aa1!aaaa' } $t1
    $cp40 = Invoke-Api 'POST' 'ParticipantAccount' 'ChangePassword' '' @{ currentPassword = 'Aa1!aaaa'; newPassword = ('Aa1!' + ('y' * 36)); confirmPassword = ('Aa1!' + ('y' * 36)) } $t1
    $back = Invoke-Api 'POST' 'ParticipantAccount' 'ChangePassword' '' @{ currentPassword = ('Aa1!' + ('y' * 36)); newPassword = $pass1; confirmPassword = $pass1 } $t1
    $final = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.p1; password = $pass1 } ''
    Add-Case 'E5-43' 'Change password works: 200 Password Changed Successfully., the old password stops signing in, the new one signs in; boundaries 8 and 40 characters are accepted; the password is restored' '200 Password Changed Successfully.; old 401, new 200; 200; 200; 200; sign-in 200' "$($cp.Status) $($cp.Message); old $($oldNow.Status) new $($newNow.Status); 8: $($cp8.Status); 40: $($cp40.Status); back $($back.Status) $($final.Status)" ($cp.Status -eq 200 -and $cp.Message -eq 'Password Changed Successfully.' -and $oldNow.Status -eq 401 -and $newNow.Status -eq 200 -and $cp8.Status -eq 200 -and $cp40.Status -eq 200 -and $back.Status -eq 200 -and $final.Status -eq 200)
    # e-mail verification with mail off, on participant p3
    $s3 = SignUp-And-In (Signup-Body $pmail.p3 $pass3)
    $t3 = $s3.Data.token; $id3 = [int]$s3.Data.participant.id; if ($id3 -gt 0) { $pIds.Add($id3) }
    $codeRows0 = Get-Scalar "SELECT COUNT(*) FROM Event.ParticipantCode WHERE ParticipantId = $id3"
    $vc = Invoke-Api 'POST' 'ParticipantAccount' 'SendVerificationCode' '' $null $t3
    $codeInfo = Get-Scalar "SELECT CAST(DATALENGTH(CodeHash) AS varchar(4)) + '|' + CAST(Attempts AS varchar(3)) + '|' + CAST(DATEDIFF(minute, SYSUTCDATETIME(), ExpiresAtUtc) AS varchar(4)) FROM Event.ParticipantCode WHERE ParticipantId = $id3"
    $hash1 = Get-Scalar "SELECT CONVERT(varchar(64), CodeHash, 2) FROM Event.ParticipantCode WHERE ParticipantId = $id3"
    $code1 = [CodeFinder]::Find($id3, $hash1)
    $codeInRaw = if ($code1) { $vc.Raw.Contains($code1) } else { $false }
    Add-Case 'E5-44' 'Send verification code with mail OFF: the code is generated and stored only as a 32-byte hash with 0 tries and about 15 minutes of life; the mail is not sent, so the API says so (statusCode 102 The Verification Code Could Not Be Sent. Please Try Again Later.) and the code is in no answer (P5-3, EV8)' "no row before; hash 32|0|14-15; message not sent; code not in the answer" "rows before=$codeRows0; HTTP $($vc.Status) code=$($vc.Code) '$($vc.Message)'; $codeInfo; found=$([bool]$code1) inAnswer=$codeInRaw" ($codeRows0 -eq '0' -and $vc.Code -eq 102 -and $vc.Message -eq 'The Verification Code Could Not Be Sent. Please Try Again Later.' -and $codeInfo -match '^32\|0\|1[45]$' -and [bool]$code1 -and -not $codeInRaw)
    $vBad = @(@('empty', ''), @('5 digits', '12345'), @('7 digits', '1234567'), @('letters', 'abcdef'), @('space', '12 456')) | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = $_[1] } $t3).Status)" }
    $triesAfterBad = Get-Scalar "SELECT Attempts FROM Event.ParticipantCode WHERE ParticipantId = $id3"
    $wrongCode = if ($code1 -eq '000000') { '111111' } else { '000000' }
    $w = New-Object System.Collections.Generic.List[object]
    1..5 | ForEach-Object { $w.Add((Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = $wrongCode } $t3)) }
    $rightLocked = Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = $code1 } $t3
    Add-Case 'E5-45' 'Verify e-mail: a code that is not six digits is 400 and counts no try; four wrong codes are 422 The Verification Code Is Not Correct. (-5), the fifth is 422 Too Many Wrong Codes. Please Try Again Later. (-7), and then even the right code is refused (-7)' 'five 400, tries 0; 422 x4 not correct; 5th too many; right code 422 too many' "$($vBad -join ' ') tries=$triesAfterBad; $(($w | ForEach-Object { $_.Status }) -join ',') '$($w[0].Message)' '$($w[4].Message)'; right $($rightLocked.Status) '$($rightLocked.Message)'" (@($vBad | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $triesAfterBad -eq '0' -and (@($w[0..3] | Where-Object { $_.Status -ne 422 -or $_.Message -ne 'The Verification Code Is Not Correct.' }).Count -eq 0) -and $w[4].Status -eq 422 -and $w[4].Message -eq 'Too Many Wrong Codes. Please Try Again Later.' -and $rightLocked.Status -eq 422 -and $rightLocked.Message -eq 'Too Many Wrong Codes. Please Try Again Later.')
    $vcL = Invoke-Api 'POST' 'ParticipantAccount' 'SendVerificationCode' '' $null $t3
    $hashL = Get-Scalar "SELECT CONVERT(varchar(64), CodeHash, 2) FROM Event.ParticipantCode WHERE ParticipantId = $id3"
    $stillLocked = Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = [CodeFinder]::Find($id3, $hashL) } $t3
    $triesLocked = Get-Scalar "SELECT Attempts FROM Event.ParticipantCode WHERE ParticipantId = $id3"
    Invoke-Sql "UPDATE Event.ParticipantCode SET CreatedAt = DATEADD(minute, -61, SYSUTCDATETIME()) WHERE ParticipantId = $id3" | Out-Null
    $vc2 = Invoke-Api 'POST' 'ParticipantAccount' 'SendVerificationCode' '' $null $t3
    $hash2 = Get-Scalar "SELECT CONVERT(varchar(64), CodeHash, 2) FROM Event.ParticipantCode WHERE ParticipantId = $id3"
    $triesNew = Get-Scalar "SELECT Attempts FROM Event.ParticipantCode WHERE ParticipantId = $id3"
    $code2 = [CodeFinder]::Find($id3, $hash2)
    $ver = Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = $code2 } $t3
    $flag = Get-Scalar "SELECT CAST(IsEmailVerified AS varchar(1)) + '|' + CAST((SELECT COUNT(*) FROM Event.ParticipantCode WHERE ParticipantId = $id3) AS varchar(3)) FROM Event.Participant WHERE Id = $id3"
    $again = Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = $code2 } $t3
    $resend = Invoke-Api 'POST' 'ParticipantAccount' 'SendVerificationCode' '' $null $t3
    Add-Case 'E5-46' 'Asking for a new code while locked does not clear the lock (5 tries kept, the new right code is still 422 Too Many Wrong Codes. Please Try Again Later.); once the one-hour window is over (backdated by SQL) a new code replaces the old one and resets the tries (new hash, 0 tries); the right code verifies (200 Email Address Verified Successfully., flag 1, code row deleted); a second verify has no live code (422 The Verification Code Has Expired. Please Request A New One., -4); asking for a code of a verified account is 409 Your Email Address Is Already Verified.' 'hash changed, 0 tries; 200; 1|0; 422 expired; 409' "hash changed=$($hash1 -ne $hash2) tries=$triesNew; $($ver.Status) $($ver.Message); $flag; $($again.Status) $($again.Message); $($resend.Status) $($resend.Message)" ($hash1 -ne $hash2 -and $triesNew -eq '0' -and $triesLocked -eq '5' -and $stillLocked.Status -eq 422 -and $stillLocked.Message -eq 'Too Many Wrong Codes. Please Try Again Later.' -and $ver.Status -eq 200 -and $ver.Message -eq 'Email Address Verified Successfully.' -and $flag -eq '1|0' -and $again.Status -eq 422 -and $again.Message -eq 'The Verification Code Has Expired. Please Request A New One.' -and $resend.Status -eq 409 -and $resend.Message -eq 'Your Email Address Is Already Verified.')
    # an expired code: a code row inserted by SQL for p2-style account (the second participant, unverified)
    $s2 = SignUp-And-In (Signup-Body $pmail.p2 $pass2)
    $t2 = $s2.Data.token; $id2 = [int]$s2.Data.participant.id; if ($id2 -gt 0) { $pIds.Add($id2) }
    $h = [CodeFinder]::Hash($id2, '424242')
    Invoke-Sql "INSERT INTO Event.ParticipantCode (ParticipantId, CodeHash, ExpiresAtUtc, Attempts) VALUES ($id2, 0x$h, DATEADD(minute, -1, SYSUTCDATETIME()), 0);" | Out-Null
    $exp = Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = '424242' } $t2
    $flag2 = Get-Scalar "SELECT CAST(IsEmailVerified AS varchar(1)) FROM Event.Participant WHERE Id = $id2"
    Invoke-Sql "DELETE FROM Event.ParticipantCode WHERE ParticipantId = $id2;" | Out-Null
    Add-Case 'E5-47' 'An expired code (row inserted by SQL with the right hash, expiry one minute ago): the right code is 422 The Verification Code Has Expired. Please Request A New One. (-4) and the account stays unverified' '422 expired; flag 0' "$($exp.Status) $($exp.Message); flag=$flag2" ($exp.Status -eq 422 -and $exp.Message -eq 'The Verification Code Has Expired. Please Request A New One.' -and $flag2 -eq '0')
    $noCode = Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = '123456' } $t2
    Add-Case 'E5-48' 'Verify with no code requested at all is 422 The Verification Code Has Expired. Please Request A New One. (-4: no live code)' '422' "$($noCode.Status) $($noCode.Message)" ($noCode.Status -eq 422 -and $noCode.Message -eq 'The Verification Code Has Expired. Please Request A New One.')
    #endregion

    #region Token separation in BOTH directions, forged and malformed tokens
    $participantCalls = [ordered]@{
        'profile'   = { param($t) Invoke-Api 'GET' 'ParticipantAccount' 'GetProfile' '' $null $t }
        'changePw'  = { param($t) Invoke-Api 'POST' 'ParticipantAccount' 'ChangePassword' '' @{ currentPassword = 'x'; newPassword = 'New!Pass1aa'; confirmPassword = 'New!Pass1aa' } $t }
        'sendCode'  = { param($t) Invoke-Api 'POST' 'ParticipantAccount' 'SendVerificationCode' '' $null $t }
        'verify'    = { param($t) Invoke-Api 'POST' 'ParticipantAccount' 'VerifyEmail' '' @{ code = '123456' } $t }
        'myList'    = { param($t) Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookings' '' $null $t }
        'myOne'     = { param($t) Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookingById' 'id=1' $null $t }
        'save'      = { param($t) Invoke-Api 'POST' 'ParticipantBooking' 'SaveBooking' "eventId=$evA" @{ items = @(Line $tFree 1); attendees = @((Guests $tFree 1 'Sep')) } $t }
        'update'    = { param($t) Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' 'id=1' @{ attendees = @(@{ attendeeId = 1; firstName = 'A'; lastName = 'B'; answers = @() }) } $t }
        'pay'       = { param($t) Invoke-Api 'POST' 'ParticipantBooking' 'StartPayment' 'id=1' $null $t }
        'notes'     = { param($t) Invoke-Api 'GET' 'ParticipantNotification' 'GetNotifications' '' $null $t }
        'summary'   = { param($t) Invoke-Api 'GET' 'ParticipantNotification' 'GetNotificationSummary' '' $null $t }
        'markRead'  = { param($t) Invoke-Api 'PUT' 'ParticipantNotification' 'MarkNotificationRead' 'id=1' $null $t }
    }
    $before = Count-Bookings $evA
    $viaStaff = New-Object System.Collections.Generic.List[string]; foreach ($k in $participantCalls.Keys) { $viaStaff.Add("$k=$((& ($participantCalls[$k]) $adminToken).Status)") }
    $viaForgedStaff = New-Object System.Collections.Generic.List[string]; $forgedStaff = New-ForgedToken $adminId $mail.admin 2 $orgA; foreach ($k in $participantCalls.Keys) { $viaForgedStaff.Add("$k=$((& ($participantCalls[$k]) $forgedStaff).Status)") }
    $viaNone = New-Object System.Collections.Generic.List[string]; foreach ($k in $participantCalls.Keys) { $viaNone.Add("$k=$((& ($participantCalls[$k]) '').Status)") }
    Add-Case 'E5-50' 'A STAFF token (real sign-in token of an organiser) on every participant endpoint (12 calls of the four participant controllers) is refused 401: the Participant scheme checks the audience <Audience>.Participant (P5-1)' 'all 12 are 401; no booking written' "$($viaStaff -join ' '); bookings $before -> $(Count-Bookings $evA)" (@($viaStaff | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and $viaStaff.Count -eq 12 -and $before -eq (Count-Bookings $evA))
    Add-Case 'E5-51' 'A validly signed forged staff token (staff audience, role 2) and no token at all on every participant endpoint are 401' 'all 24 are 401' "forged: $($viaForgedStaff -join ' ') | none: $($viaNone -join ' ')" (@($viaForgedStaff + $viaNone | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and ($viaForgedStaff.Count + $viaNone.Count) -eq 24)
    $staffCalls = [ordered]@{
        'events'      = { param($t) Invoke-Api 'GET' 'Event' 'GetEvents' '' $null $t }
        'eventById'   = { param($t) Invoke-Api 'GET' 'Event' 'GetEventById' "id=$evA" $null $t }
        'eventDelete' = { param($t) Invoke-Api 'DELETE' 'Event' 'DeleteEvent' "id=$evX" $null $t }
        'tickets'     = { param($t) Invoke-Api 'GET' 'Ticket' 'GetTickets' "eventId=$evA" $null $t }
        'ticketSave'  = { param($t) Invoke-Api 'POST' 'Ticket' 'SaveTicket' "eventId=$evA" (Ticket-Body $typeStu $false $null 1 1 1) $t }
        'discounts'   = { param($t) Invoke-Api 'GET' 'Discount' 'GetDiscounts' "eventId=$evA" $null $t }
        'regForm'     = { param($t) Invoke-Api 'GET' 'Registration' 'GetRegistrationForm' "eventId=$evA" $null $t }
        'regSave'     = { param($t) Invoke-Api 'PUT' 'Registration' 'SaveRegistrationSettings' "eventId=$evC" @{ isRegistrationEnabled = $false; maxRegistrations = 0 } $t }
        'share'       = { param($t) Invoke-Api 'GET' 'Invitation' 'GetShareLinks' "eventId=$evA" $null $t }
        'orders'      = { param($t) Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null $t }
        'attendees'   = { param($t) Invoke-Api 'GET' 'Attendee' 'GetAttendees' "eventId=$evA" $null $t }
        'speakers'    = { param($t) Invoke-Api 'GET' 'Speaker' 'GetSpeakers' "eventId=$evA" $null $t }
        'sponsors'    = { param($t) Invoke-Api 'GET' 'Sponsor' 'GetSponsors' "eventId=$evA" $null $t }
        'budgets'     = { param($t) Invoke-Api 'GET' 'Budget' 'GetBudgets' "eventId=$evA" $null $t }
        'eventSetting' = { param($t) Invoke-Api 'GET' 'EventSetting' 'GetEventSetting' "eventId=$evA" $null $t }
        'orgProfile'  = { param($t) Invoke-Api 'GET' 'OrganizationProfile' 'GetOrganizationProfile' '' $null $t }
    }
    $viaParticipant = New-Object System.Collections.Generic.List[string]; foreach ($k in $staffCalls.Keys) { $viaParticipant.Add("$k=$((& ($staffCalls[$k]) $t1).Status)") }
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $roleClaims = New-Jwt ([ordered]@{ UserId = "$adminId"; UserName = $mail.admin; Email = $mail.admin; FirstName = 'E2E'; LastName = 'Forged'; RoleId = '2'; DioceseId = '0'; ParishId = "$orgA"; nbf = $now - 60; iat = $now - 60; exp = $now + 1800; iss = $settings.JWTSetting.Issuer; aud = ($settings.JWTSetting.Audience + '.Participant') })
    $viaRoleParticipant = New-Object System.Collections.Generic.List[string]; foreach ($k in 'tickets', 'orders', 'eventDelete', 'ticketSave') { $viaRoleParticipant.Add("$k=$((& ($staffCalls[$k]) $roleClaims).Status)") }
    $evStill = Get-Scalar "SELECT COUNT(*) FROM dbo.Event WHERE Id = $evA AND IsDeleted = 0"
    Add-Case 'E5-52' 'A PARTICIPANT token (real sign-in token) on 16 staff endpoints of 13 controllers (events, tickets, discounts, registration, share links, orders, attendees, speakers, sponsors, budgets, event settings, organisation profile; reads, saves and a delete) is refused 401; a participant-audience token that also claims RoleId 2 / ParishId of organisation A is refused on four staff endpoints as well; nothing was changed (P5-1, legacy defect C5)' 'all 16 and all 4 are 401; event A still exists' "$($viaParticipant -join ' ') | role claims: $($viaRoleParticipant -join ' ') | event live=$evStill" (@($viaParticipant | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and $viaParticipant.Count -eq 16 -and @($viaRoleParticipant | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and $evStill -eq '1')
    $now2 = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $badTokens = [ordered]@{
        'wrong key'        = (New-ForgedParticipantToken $id1 $pmail.p1 'a-wrong-signing-key-of-more-than-thirty-two-characters-xx')
        'expired'          = (New-ForgedParticipantToken $id1 $pmail.p1 $settings.JWTSetting.SecurityKey -120)
        'wrong audience'   = (New-ForgedParticipantToken $id1 $pmail.p1 $settings.JWTSetting.SecurityKey 1800 'SomeoneElse.Participant')
        'staff audience'   = (New-ForgedParticipantToken $id1 $pmail.p1 $settings.JWTSetting.SecurityKey 1800 $settings.JWTSetting.Audience)
        'wrong issuer'     = (New-ForgedParticipantToken $id1 $pmail.p1 $settings.JWTSetting.SecurityKey 1800 ($settings.JWTSetting.Audience + '.Participant') 'Somebody')
        'alg none'         = (New-ForgedParticipantToken $id1 $pmail.p1 $settings.JWTSetting.SecurityKey 1800 ($settings.JWTSetting.Audience + '.Participant') $settings.JWTSetting.Issuer 'none')
        'garbage'          = 'not.a.token'
        'tampered payload' = ($t1.Split('.')[0] + '.' + (ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes('{"UserId":"1","aud":"x"}'))) + '.' + $t1.Split('.')[2])
    }
    $badOut = @($badTokens.Keys | ForEach-Object { "$_=$((Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookings' '' $null $badTokens[$_]).Status)" })
    $good = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookings' '' $null (New-ForgedParticipantToken $id1 $pmail.p1)
    Add-Case 'E5-53' 'Malformed participant tokens are 401: wrong key, expired (zero clock skew), wrong audience, the staff audience, wrong issuer, alg none, garbage, a tampered payload; the control (right key, audience, issuer) is accepted' 'eight 401; control 200' "$($badOut -join ' '); control $($good.Status)" (@($badOut | Where-Object { $_ -notlike '*=401' }).Count -eq 0 -and $badOut.Count -eq 8 -and $good.Status -eq 200)
    #endregion

    #region Booking: pricing, numbering, statuses, notifications; server-side prices; refusals write nothing
    $b1 = Book $t1 $evA @((Line $tGa 3), (Line $tStu 3), (Line $tFree 1)) ((Guests $tGa 3 'Ga' $shirt) + (Guests $tStu 3 'Stu' $shirt) + (Guests $tFree 1 'Free' $shirt))
    $bk1 = [int]$b1.Data.id
    $dbk1 = Get-Scalar "SELECT b.BookingCode + '|' + CAST(b.Status AS varchar(2)) + '|' + CAST(b.ParticipantId AS varchar(12)) + '|' + CAST(b.EventId AS varchar(12)) + '|' + CAST(b.TicketAmount AS varchar(20)) + '|' + CAST(b.DiscountAmount AS varchar(20)) + '|' + CAST(b.TotalAmount AS varchar(20)) + '|' + CAST((SELECT COUNT(*) FROM Event.BookingItem WHERE BookingId = b.Id) AS varchar(3)) + '|' + CAST((SELECT COUNT(*) FROM Event.Attendee WHERE BookingId = b.Id) AS varchar(3)) + '|' + CAST((SELECT COUNT(*) FROM Event.AttendeeAnswer x INNER JOIN Event.Attendee a ON a.Id = x.AttendeeId WHERE a.BookingId = b.Id) AS varchar(3)) + '|' + CAST((SELECT COUNT(*) FROM Event.BookingDiscount d INNER JOIN Event.BookingItem i ON i.Id = d.BookingItemId WHERE i.BookingId = b.Id) AS varchar(3)) FROM Event.Booking b WHERE b.Id = $bk1"
    $nums1 = Get-Scalar "SELECT STRING_AGG(CAST(t.TicketTypeId AS varchar(12)) + ':' + CAST(a.TicketNumber AS varchar(4)), ',') WITHIN GROUP (ORDER BY a.TicketId, a.TicketNumber) FROM Event.Attendee a INNER JOIN Event.Ticket t ON t.Id = a.TicketId WHERE a.BookingId = $bk1"
    $codes = @($b1.Data.attendees | ForEach-Object { $_.attendeeCode })
    Add-Case 'E5-60' 'Booking 1 of participant 1 on A: Grand total priced by the SERVER: GA 3 x 25 less EARLY 10 percent (7.50), Student 3 x 20 less STU reduction 5 on numbers 1-2 (10), 1 free ticket = ticket 135.00, discount 17.50, total 117.50; status Pending Payment (1) because paid; 201 Your Booking Is Saved And Waits For Payment.; BK + 10 Crockford characters; 7 attendees AT + 10 characters; 3 items, 7 attendees, 7 answers, 2 discount rows; owner = the token' '201; BK..|1|<p1>|<A>|135.00|17.50|117.50|3|7|7|2' "$($b1.Status) $($b1.Message); $dbk1; codes=$($codes.Count)" ($b1.Status -eq 201 -and $b1.Message -eq 'Your Booking Is Saved And Waits For Payment.' -and $dbk1 -match "^BK[0-9A-HJKMNP-TV-Z]{10}\|1\|$id1\|$evA\|135\.00\|17\.50\|117\.50\|3\|7\|7\|2$" -and $codes.Count -eq 7 -and @($codes | Where-Object { $_ -notmatch '^AT[0-9A-HJKMNP-TV-Z]{10}$' }).Count -eq 0 -and $b1.Data.status -eq 1)
    Add-Case 'E5-61' 'Ticket numbering: the numbers of a ticket start at 1 and continue; booking 1 holds GA 1-3, Student 1-3, Free 1' '<type>:1..3 for GA and Student, <type>:1 for Free' $nums1 ($nums1 -eq "${typeGa}:1,${typeGa}:2,${typeGa}:3,${typeStu}:1,${typeStu}:2,${typeStu}:3,$($extra[0]):1")
    $b2 = Book $t1 $evA @((Line $tGa 3)) (Guests $tGa 3 'Ga2' $shirt)
    $bk2 = [int]$b2.Data.id
    $row2 = Get-Scalar "SELECT CAST(TicketAmount AS varchar(20)) + '|' + CAST(DiscountAmount AS varchar(20)) + '|' + CAST(TotalAmount AS varchar(20)) + '|' + (SELECT STRING_AGG(CAST(TicketNumber AS varchar(4)), ',') WITHIN GROUP (ORDER BY TicketNumber) FROM Event.Attendee WHERE BookingId = $bk2) FROM Event.Booking WHERE Id = $bk2"
    $pAfter = Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tGa&quantity=3" $null ''
    $pStu = Invoke-Api 'GET' 'PublicEvent' 'GetPricePreview' "eventId=$evA&ticketId=$tStu&quantity=3" $null ''
    Add-Case 'E5-62' 'Usage limit and numbering across bookings (P5-9): the second GA x3 order gets numbers 4-6 and EARLY (limit 4) has 1 use left, so one ticket is discounted: 75.00|2.50|72.50|4,5,6; afterwards the public preview shows no EARLY (75/0/75) and Student numbers 4-6 no longer get the reduction (60/0/60)' '201; 75.00|2.50|72.50|4,5,6; 75/0/75; 60/0/60' "$($b2.Status); $row2; GA $(Money $pAfter.Data.ticketAmount)/$(Money $pAfter.Data.discountAmount)/$(Money $pAfter.Data.totalAmount); STU $(Money $pStu.Data.ticketAmount)/$(Money $pStu.Data.discountAmount)/$(Money $pStu.Data.totalAmount)" ($b2.Status -eq 201 -and $row2 -eq '75.00|2.50|72.50|4,5,6' -and (Money $pAfter.Data.discountAmount) -eq 0 -and (Money $pAfter.Data.totalAmount) -eq 75 -and (Money $pStu.Data.discountAmount) -eq 0 -and (Money $pStu.Data.totalAmount) -eq 60)
    $b3 = Book $t1 $evA @((Line $tFree 2)) (Guests $tFree 2 'Fr' $shirt)
    $bk3 = [int]$b3.Data.id
    $st3 = Get-Scalar "SELECT CAST(Status AS varchar(2)) + '|' + CAST(TotalAmount AS varchar(20)) FROM Event.Booking WHERE Id = $bk3"
    Add-Case 'E5-63' 'A free booking (total 0) is Confirmed at once (status 2) with 201 Your Booking Is Confirmed. (P5-11)' '201; 2|0.00' "$($b3.Status) $($b3.Message); $st3" ($b3.Status -eq 201 -and $b3.Message -eq 'Your Booking Is Confirmed.' -and $st3 -eq '2|0.00' -and $b3.Data.status -eq 2)
    $spoof = Invoke-Api 'POST' 'ParticipantBooking' 'SaveBooking' "eventId=$evA" @{ items = @(@{ ticketId = $tVip; quantity = 1; price = 0; unitPrice = 0; totalAmount = 0; ticketNumber = 99 }); attendees = @(@{ ticketId = $tVip; firstName = 'Vera'; lastName = 'Vip'; answers = $shirt; ticketNumber = 99; attendeeCode = 'AT0000000000' }); totalAmount = 0; ticketAmount = 0; discountAmount = 99; status = 2; participantId = $id2; eventId = $evD; createdBy = $admin2Id; source = 2; bookingCode = 'BK0000000000' } $t1
    $bk4 = [int]$spoof.Data.id
    $row4 = Get-Scalar "SELECT BookingCode + '|' + CAST(Status AS varchar(2)) + '|' + CAST(ParticipantId AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) + '|' + CAST(TotalAmount AS varchar(20)) + '|' + CAST(Source AS varchar(2)) + '|' + ISNULL(CAST(CreatedBy AS varchar(12)), 'null') + '|' + (SELECT CAST(MIN(TicketNumber) AS varchar(4)) + ',' + MIN(AttendeeCode) FROM Event.Attendee WHERE BookingId = $bk4) FROM Event.Booking WHERE Id = $bk4"
    Add-Case 'E5-64' 'Nothing from the browser is trusted (P5-7, legacy C3): extra fields for the price, total, status, participant (another account), event, source, creator, booking code, ticket number and attendee code are ignored; the booking is VIP 1 x 50.00 Pending, of the signed-in participant, on event A, code and numbers made by the server' '201; BK..|1|<p1>|<A>|50.00|<source 1 or its default>|null|1,AT..' "$($spoof.Status) $row4" ($spoof.Status -eq 201 -and $row4 -match "^BK(?!0000000000)[0-9A-HJKMNP-TV-Z]{10}\|1\|$id1\|$evA\|50\.00\|\d\|null\|1,AT(?!0000000000)[0-9A-HJKMNP-TV-Z]{10}$")
    $b5 = Book $t2 $evA @((Line $tEb 3)) (Guests $tEb 3 'Eb' $shirt)
    $bk5 = [int]$b5.Data.id
    Add-Case 'E5-65' 'Participant 2 (unverified, mail off) books Early Bird 3 x 10 with buy 2 get 1 free: 30.00 / 10.00 / 20.00 Pending; the booking is of participant 2 (RequireVerifiedEmail is false: an unverified account may book, owner answer of P5-3)' '201; 30.00|10.00|20.00|1|<p2>' "$($b5.Status) $($b5.Message); $(Get-Scalar "SELECT CAST(TicketAmount AS varchar(20)) + '|' + CAST(DiscountAmount AS varchar(20)) + '|' + CAST(TotalAmount AS varchar(20)) + '|' + CAST(Status AS varchar(2)) + '|' + CAST(ParticipantId AS varchar(12)) FROM Event.Booking WHERE Id = $bk5")" ($b5.Status -eq 201 -and (Get-Scalar "SELECT CAST(TicketAmount AS varchar(20)) + '|' + CAST(DiscountAmount AS varchar(20)) + '|' + CAST(TotalAmount AS varchar(20)) + '|' + CAST(Status AS varchar(2)) + '|' + CAST(ParticipantId AS varchar(12)) FROM Event.Booking WHERE Id = $bk5") -eq "30.00|10.00|20.00|1|$id2")
    $nB = Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE EventId = $evA"
    # refusals write nothing
    $cB = Count-Bookings $evA; $cAtt = Get-Scalar "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $evA"; $cN = Get-Scalar "SELECT COUNT(*) FROM Event.ParticipantNotification WHERE ParticipantId = $id1"
    $ans = @(@{ questionId = $qShirt; answer = 'M' })
    $ref = @(
        @('GA 11 above the max 10 (-14)', 422, 'The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.', (Book $t1 $evA @((Line $tGa 11)) (Guests $tGa 11 'X' $ans))),
        @('Early Bird 1 below the min 2 (-14)', 422, 'The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.', (Book $t1 $evA @((Line $tEb 1)) (Guests $tEb 1 'X' $ans))),
        @('ticket not yet on sale (-16)', 422, 'A Selected Ticket Is Not On Sale.', (Book $t1 $evA @((Line $tFuture 1)) (Guests $tFuture 1 'X' $ans))),
        @('ticket whose sales ended (-16)', 422, 'A Selected Ticket Is Not On Sale.', (Book $t1 $evA @((Line $tEnded 1)) (Guests $tEnded 1 'X' $ans))),
        @('deleted ticket (-16)', 0, 'A Selected Ticket Is Not On Sale.', $null),
        @('ticket of another event (-16)', 422, 'A Selected Ticket Is Not On Sale.', (Book $t1 $evA @((Line $tD 1)) (Guests $tD 1 'X' $ans))),
        @('unknown ticket (-16)', 422, 'A Selected Ticket Is Not On Sale.', (Book $t1 $evA @((Line 999999999 1)) (Guests 999999999 1 'X' $ans))),
        @('2 attendees for 3 tickets (-20)', 422, 'Enter One Attendee For Each Ticket Of The Booking.', (Book $t1 $evA @((Line $tGa 3)) (Guests $tGa 2 'X' $ans))),
        @('4 attendees for 3 tickets (-20)', 422, 'Enter One Attendee For Each Ticket Of The Booking.', (Book $t1 $evA @((Line $tGa 3)) (Guests $tGa 4 'X' $ans))),
        @('attendee of a ticket not ordered (-20)', 422, 'Enter One Attendee For Each Ticket Of The Booking.', (Book $t1 $evA @((Line $tGa 1)) (Guests $tFree 1 'X' $ans))),
        @('required answer missing (-18)', 422, 'Please Answer Every Required Question For Each Attendee.', (Book $t1 $evA @((Line $tGa 1)) (Guests $tGa 1 'X' @()))),
        @('required answer blank (-18)', 422, 'Please Answer Every Required Question For Each Attendee.', (Book $t1 $evA @((Line $tGa 1)) (Guests $tGa 1 'X' @(@{ questionId = $qShirt; answer = '   ' })))),
        @('dropdown value not in the list (-19)', 422, 'An Answer Is Not Valid For Its Question.', (Book $t1 $evA @((Line $tGa 1)) (Guests $tGa 1 'X' @(@{ questionId = $qShirt; answer = 'XL' })))),
        @('date 2000-02-30 (-19)', 422, 'An Answer Is Not Valid For Its Question.', (Book $t1 $evA @((Line $tGa 1)) (Guests $tGa 1 'X' @(@{ questionId = $qShirt; answer = 'M' }, @{ questionId = $qBirth; answer = '2000-02-30' })))),
        @('date 2000-1-1 (-19)', 422, 'An Answer Is Not Valid For Its Question.', (Book $t1 $evA @((Line $tGa 1)) (Guests $tGa 1 'X' @(@{ questionId = $qShirt; answer = 'M' }, @{ questionId = $qBirth; answer = '2000-1-1' })))),
        @('question of another event (-19)', 422, 'An Answer Is Not Valid For Its Question.', (Book $t1 $evA @((Line $tGa 1)) (Guests $tGa 1 'X' @(@{ questionId = $qShirt; answer = 'M' }, @{ questionId = $qD; answer = 'x' })))),
        @('unknown question (-19)', 422, 'An Answer Is Not Valid For Its Question.', (Book $t1 $evA @((Line $tGa 1)) (Guests $tGa 1 'X' @(@{ questionId = $qShirt; answer = 'M' }, @{ questionId = 999999999; answer = 'x' }))))
    )
    $tmp = Invoke-Api 'DELETE' 'Ticket' 'DeleteTicket' "eventId=$evA&id=$tToDelete" $null $adminToken
    $ref[4][3] = Book $t1 $evA @((Line $tToDelete 1)) (Guests $tToDelete 1 'X' $ans)
    $ref[4][1] = 422
    $refBad = @($ref | Where-Object { $_[3].Status -ne $_[1] -or $_[3].Message -ne $_[2] })
    Add-Case 'E5-66' 'Booking refusals (111 usp_Booking_Manage 1): 17 refused orders answer the catalogue message with the right status (quantity outside the ticket limits 422, ticket not on sale 422 for future / ended / deleted / foreign / unknown, attendees not matching 422, required answer missing or blank 422, answer not valid 422 for a value outside the list, bad dates, a question of another event and an unknown question)' 'all 17 refused with the stated message' "bad=$($refBad.Count): $(($refBad | ForEach-Object { "$($_[0]) -> $($_[3].Status) $($_[3].Message)" }) -join '; ')" ($refBad.Count -eq 0 -and $ref.Count -eq 17)
    Add-Case 'E5-67' 'The refused orders wrote nothing: bookings, attendees and notifications unchanged' 'same counts' "bookings $cB -> $(Count-Bookings $evA); attendees $cAtt -> $(Get-Scalar "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $evA"); notifications $cN -> $(Get-Scalar "SELECT COUNT(*) FROM Event.ParticipantNotification WHERE ParticipantId = $id1")" ($cB -eq (Count-Bookings $evA) -and $cAtt -eq (Get-Scalar "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $evA") -and $cN -eq (Get-Scalar "SELECT COUNT(*) FROM Event.ParticipantNotification WHERE ParticipantId = $id1"))
    $okTrim = Book $t1 $evA @((Line $tFree 1)) (Guests $tFree 1 'Trim' @(@{ questionId = $qShirt; answer = ' L ' }, @{ questionId = $qBirth; answer = '2000-02-29' }, @{ questionId = $qNotes; answer = ('n' * 1000) }))
    $bkTrim = [int]$okTrim.Data.id
    $ansRow = Get-Scalar "SELECT STRING_AGG(CAST(LEN(Answer) AS varchar(6)) + ':' + LEFT(Answer, 10), ',') WITHIN GROUP (ORDER BY QuestionId) FROM Event.AttendeeAnswer WHERE AttendeeId IN (SELECT Id FROM Event.Attendee WHERE BookingId = $bkTrim)"
    Add-Case 'E5-68' 'Answer boundaries are accepted: a dropdown value with spaces around it (trimmed to L), the leap day 2000-02-29, a text answer of exactly 1000 characters' '201; 1:L,1000:nnnnnnnnnn,10:2000-02-29 (by question id: Shirt Size, Notes, Birthday)' "$($okTrim.Status) $ansRow" ($okTrim.Status -eq 201 -and $ansRow -eq '1:L,1000:nnnnnnnnnn,10:2000-02-29')
    $vbad = @(
        @('no items', @{ items = @(); attendees = @(Guests $tGa 1 'X' $ans) }), @('no attendees', @{ items = @((Line $tGa 1)); attendees = @() }), @('same ticket twice', @{ items = @((Line $tGa 1), (Line $tGa 1)); attendees = @((Guests $tGa 2 'X' $ans)) }),
        @('quantity 0', @{ items = @((Line $tGa 0)); attendees = @((Guests $tGa 1 'X' $ans)) }), @('quantity 101', @{ items = @((Line $tGa 101)); attendees = @((Guests $tGa 1 'X' $ans)) }), @('ticket 0', @{ items = @((Line 0 1)); attendees = @((Guests $tGa 1 'X' $ans)) }),
        @('blank first name', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = $tGa; firstName = '  '; lastName = 'L'; answers = $ans }) }), @('first name 51', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = $tGa; firstName = ('f' * 51); lastName = 'L'; answers = $ans }) }),
        @('last name 51', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = $tGa; firstName = 'F'; lastName = ('l' * 51); answers = $ans }) }), @('bad attendee e-mail', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = $tGa; firstName = 'F'; lastName = 'L'; email = 'nope'; answers = $ans }) }),
        @('attendee e-mail 256', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = $tGa; firstName = 'F'; lastName = 'L'; email = (('a' * 64) + '@' + ('d' * 63) + '.' + ('d' * 63) + '.' + ('d' * 63)); answers = $ans }) }),
        @('answer 1001', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = $tGa; firstName = 'F'; lastName = 'L'; answers = @(@{ questionId = $qShirt; answer = 'M' }, @{ questionId = $qNotes; answer = ('n' * 1001) }) }) }),
        @('question twice', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = $tGa; firstName = 'F'; lastName = 'L'; answers = @(@{ questionId = $qShirt; answer = 'M' }, @{ questionId = $qShirt; answer = 'L' }) }) }),
        @('question 0', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = $tGa; firstName = 'F'; lastName = 'L'; answers = @(@{ questionId = 0; answer = 'M' }) }) }),
        @('attendee without ticket', @{ items = @((Line $tGa 1)); attendees = @(@{ ticketId = 0; firstName = 'F'; lastName = 'L'; answers = $ans }) }), @('51 ticket lines', @{ items = @(1..51 | ForEach-Object { Line $_ 1 }); attendees = @(1..51 | ForEach-Object { @{ ticketId = $_; firstName = 'F'; lastName = 'L'; answers = @() } }) }),
        @('101 attendees', @{ items = @((Line $tGa 10)); attendees = @(1..101 | ForEach-Object { @{ ticketId = $tGa; firstName = 'F'; lastName = 'L'; answers = $ans } }) }), @('empty body object', @{}), @('body is null literal', 'null')
    )
    $vStatus = @($vbad | ForEach-Object { "$($_[0])=$((Invoke-Api 'POST' 'ParticipantBooking' 'SaveBooking' "eventId=$evA" $_[1] $t1).Status)" })
    Add-Case 'E5-69' 'Booking validation (400 before the action, 19 bodies): no or duplicate lines, quantity 0 and 101, ticket 0, blank / 51-character names, bad and 256-character e-mails, an answer of 1001 characters, the same question twice, question 0, 51 ticket lines, 101 attendees, an empty object and a null body' 'all 19 are 400; nothing written' "$($vStatus -join ' '); bookings now $(Count-Bookings $evA)" (@($vStatus | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $vStatus.Count -eq 19 -and (Count-Bookings $evA) -eq ($cB + 1))
    # sold out, last ticket, concurrency (VIP quantity 3, 1 sold)
    $vip3 = Book $t2 $evA @((Line $tVip 3)) (Guests $tVip 3 'V3' $shirt)
    $vip1 = Book $t2 $evA @((Line $tVip 1)) (Guests $tVip 1 'V1' $shirt)
    $raceBooks = Invoke-Parallel @(
        @{ Method = 'POST'; Controller = 'ParticipantBooking'; Action = 'SaveBooking'; Query = "eventId=$evA"; Body = @{ items = @((Line $tVip 1)); attendees = @((Guests $tVip 1 'Race1' $shirt)) }; Token = $t1 },
        @{ Method = 'POST'; Controller = 'ParticipantBooking'; Action = 'SaveBooking'; Query = "eventId=$evA"; Body = @{ items = @((Line $tVip 1)); attendees = @((Guests $tVip 1 'Race2' $shirt)) }; Token = $t2 })
    $vip0 = Book $t1 $evA @((Line $tVip 1)) (Guests $tVip 1 'V0' $shirt)
    $soldVip = Get-Scalar "SELECT COUNT(*) FROM Event.Attendee a INNER JOIN Event.Booking b ON b.Id = a.BookingId WHERE a.TicketId = $tVip AND b.Status <> 3"
    $nums = Get-Scalar "SELECT STRING_AGG(CAST(TicketNumber AS varchar(4)), ',') WITHIN GROUP (ORDER BY TicketNumber) FROM Event.Attendee WHERE TicketId = $tVip"
    $tAfter = Invoke-Api 'GET' 'PublicEvent' 'GetTickets' "eventId=$evA" $null ''
    $vipRem = @($tAfter.Data.tickets | Where-Object { $_.id -eq $tVip })[0].remaining
    Add-Case 'E5-70' 'Ticket quantity 3 (VIP, 1 sold): 3 more are refused 409 Not Enough Tickets Are Left For This Order. (-17); 1 more is accepted (the second sale); two participants then book the LAST ticket at the same moment: exactly one 201 and one 409 (event row locked), the sold count never exceeds 3, numbers 1,2,3 are unique, a further ticket is 409, and the public ticket list shows 0 left' '409 sold-out; 201; one 201 + one 409; 3 sold, numbers 1,2,3; 409; remaining 0' "$($vip3.Status) $($vip3.Message); $($vip1.Status); race=$(($raceBooks | ForEach-Object { $_.Status }) -join ',') ($(($raceBooks | ForEach-Object { $_.Message }) -join ' / ')); sold=$soldVip numbers=$nums; next $($vip0.Status) $($vip0.Message); remaining=$vipRem" ($vip3.Status -eq 409 -and $vip3.Message -eq 'Not Enough Tickets Are Left For This Order.' -and $vip1.Status -eq 201 -and @($raceBooks | Where-Object { $_.Status -eq 201 }).Count -eq 1 -and @($raceBooks | Where-Object { $_.Status -eq 409 }).Count -eq 1 -and $soldVip -eq '3' -and $nums -eq '1,2,3' -and $vip0.Status -eq 409 -and $vipRem -eq 0)
    # event capacity (3 participants) and max registrations (2)
    $e1 = Book $t1 $evE @((Line $tE 2)) (Guests $tE 2 'E1')
    $e2 = Book $t1 $evE @((Line $tE 2)) (Guests $tE 2 'E2')
    $e3 = Book $t1 $evE @((Line $tE 1)) (Guests $tE 1 'E3')
    $e4 = Book $t1 $evE @((Line $tE 1)) (Guests $tE 1 'E4')
    $f1 = Book $t1 $evF @((Line $tF 2)) (Guests $tF 2 'F1')
    $f2 = Book $t1 $evF @((Line $tF 1)) (Guests $tF 1 'F2')
    Add-Case 'E5-71' 'Event capacity: event E has 3 participants and an unlimited ticket: 2 ok, +2 refused 409 Not Enough Tickets Are Left For This Order. (-17), +1 ok (the last seat), +1 refused; event F with at most 2 registrations (counted in attendees): 2 ok, +1 refused' '201, 409, 201, 409; 201, 409' "E: $($e1.Status) $($e2.Status) $($e3.Status) $($e4.Status) ($($e2.Message)); F: $($f1.Status) $($f2.Status) ($($f2.Message)); attendees E=$(Get-Scalar "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $evE") F=$(Get-Scalar "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $evF")" ($e1.Status -eq 201 -and $e2.Status -eq 409 -and $e3.Status -eq 201 -and $e4.Status -eq 409 -and $f1.Status -eq 201 -and $f2.Status -eq 409 -and $e2.Message -eq 'Not Enough Tickets Are Left For This Order.' -and (Get-Scalar "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $evE") -eq '3' -and (Get-Scalar "SELECT COUNT(*) FROM Event.Attendee WHERE EventId = $evF") -eq '2')
    # registration windows, unknown / not public events
    $g1 = Book $t1 $evG @((Line $tG 1)) (Guests $tG 1 'G')
    $h1 = Book $t1 $evH @((Line $tH 1)) (Guests $tH 1 'H')
    $c1 = Book $t1 $evC @((Line $tC 1)) (Guests $tC 1 'C')
    $x1 = Book $t1 $evX @((Line $tGa 1)) (Guests $tGa 1 'X' $ans)
    $u1 = Book $t1 999999999 @((Line $tGa 1)) (Guests $tGa 1 'X' $ans)
    $z1 = Book $t1 0 @((Line $tGa 1)) (Guests $tGa 1 'X' $ans)
    Add-Case 'E5-72' 'Registration window: event G (period starts in 3 days) and event H (period ended yesterday) and event C (registration never enabled) are 409 Registration For This Event Is Closed. (-15); a deleted event X, an unknown event and event 0 are 404 No Record Found. (0); nothing booked' '409 x3; 404 x3' "G $($g1.Status) H $($h1.Status) C $($c1.Status) '$($g1.Message)'; X $($x1.Status) unknown $($u1.Status) zero $($z1.Status) '$($x1.Message)'; bookings of G/H/C=$((Count-Bookings $evG) + (Count-Bookings $evH) + (Count-Bookings $evC))" ($g1.Status -eq 409 -and $h1.Status -eq 409 -and $c1.Status -eq 409 -and $g1.Message -eq 'Registration For This Event Is Closed.' -and $x1.Status -eq 404 -and $u1.Status -eq 404 -and $z1.Status -eq 404 -and $x1.Message -eq 'No Record Found.' -and ((Count-Bookings $evG) + (Count-Bookings $evH) + (Count-Bookings $evC)) -eq 0)
    $eh = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evH" $null ''
    $eg = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evG" $null ''
    Add-Case 'E5-73' 'The public landing says the registration is not open for H (ended) and G (not started) while still showing the event' '200 registrationOpen false x2' "H $($eh.Status) $($eh.Data.registrationOpen); G $($eg.Status) $($eg.Data.registrationOpen)" ($eh.Status -eq 200 -and $eh.Data.registrationOpen -eq $false -and $eg.Status -eq 200 -and $eg.Data.registrationOpen -eq $false)
    # largest bookings on event L
    $bigAnswer = @(@{ questionId = $qLong; answer = ('L' * 1000) })
    $bigPeople = New-Object System.Collections.Generic.List[object]
    for ($i = 1; $i -le 100; $i++) { $bigPeople.Add(@{ ticketId = $lTickets[0]; firstName = ('N' * 49) + [string][char](97 + ($i % 10)); lastName = ('M' * 50); email = (('e' * 40) + "$i@" + ('d' * 50) + '.org'); answers = $bigAnswer }) }
    $big = Book $t1 $evL @((Line $lTickets[0] 100)) $bigPeople.ToArray()
    $bigRow = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.Attendee WHERE BookingId = $([int]$big.Data.id)) AS varchar(5)) + '|' + CAST((SELECT MIN(TicketNumber) FROM Event.Attendee WHERE BookingId = $([int]$big.Data.id)) AS varchar(5)) + '|' + CAST((SELECT MAX(TicketNumber) FROM Event.Attendee WHERE BookingId = $([int]$big.Data.id)) AS varchar(5)) + '|' + CAST((SELECT COUNT(DISTINCT AttendeeCode) FROM Event.Attendee WHERE BookingId = $([int]$big.Data.id)) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.AttendeeAnswer x INNER JOIN Event.Attendee a ON a.Id = x.AttendeeId WHERE a.BookingId = $([int]$big.Data.id) AND LEN(x.Answer) = 1000) AS varchar(5)) + '|' + CAST((SELECT MAX(LEN(FirstName)) FROM Event.Attendee WHERE BookingId = $([int]$big.Data.id)) AS varchar(3))"
    $lines50 = New-Object System.Collections.Generic.List[object]; $people50 = New-Object System.Collections.Generic.List[object]
    for ($i = 1; $i -le 50; $i++) { $lines50.Add((Line $lTickets[$i - 1] 1)); $people50.Add(@{ ticketId = $lTickets[$i - 1]; firstName = ("Line" + (Letters $i)); lastName = 'Fifty'; answers = @() }) }
    $fifty = Book $t1 $evL $lines50.ToArray() $people50.ToArray()
    $fiftyRow = Get-Scalar "SELECT CAST((SELECT COUNT(*) FROM Event.BookingItem WHERE BookingId = $([int]$fifty.Data.id)) AS varchar(5)) + '|' + CAST((SELECT COUNT(*) FROM Event.Attendee WHERE BookingId = $([int]$fifty.Data.id)) AS varchar(5))"
    $over = Book $t1 $evL @((Line $lTickets[0] 100)) $bigPeople.ToArray()
    Add-Case 'E5-74' 'The largest bookings run: 100 attendees on one ticket (max per order 100; names 50, e-mails 255-bounded, a 1000-character answer each) = 201 Confirmed, numbers 1-100, 100 distinct attendee codes, 100 answers of 1000 characters; a booking of 50 ticket lines with 50 attendees = 201 with 50 items; 100 more on the same ticket (sold 150 of an unlimited ticket) is still accepted because the ticket is unlimited and the event has 99999 places' '201 100|1|100|100|100|50; 201 50|50; 201' "$($big.Status) $($big.Message); $bigRow; $($fifty.Status) $($fifty.Message); $fiftyRow; over $($over.Status)" ($big.Status -eq 201 -and $bigRow -eq '100|1|100|100|100|50' -and $fifty.Status -eq 201 -and $fiftyRow -eq '50|50' -and $over.Status -eq 201)
    $hugeBefore = Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE ParticipantId = $id1"
    $hugeBody = '{"items":[{"ticketId":' + $tFree + ',"quantity":1}],"attendees":[{"ticketId":' + $tFree + ',"firstName":"Huge","lastName":"Body","answers":[{"questionId":' + $qNotes + ',"answer":"' + ('h' * 12000000) + '"}]}]}'
    $hugeRes = Invoke-Api 'POST' 'ParticipantBooking' 'SaveBooking' "eventId=$evA" $hugeBody $t1
    $hugeBody = $null
    $hugeSign = '{"email":"' + "$tag.huge$domain" + '","password":"Aa1!aaaa","confirmPassword":"Aa1!aaaa","firstName":"' + ('h' * 12000000) + '","lastName":"L","phone":"1","addressLine1":"a","city":"c","zipCode":"1"}'
    $hugeSignRes = Invoke-Api 'POST' 'ParticipantAccount' 'SignUp' '' $hugeSign ''
    $hugeSign = $null
    Add-Case 'E5-75' 'Two 12 MB request bodies built in memory (an answer of 12,000,000 characters on a booking, a first name of 12,000,000 characters on a sign-up) are refused and nothing is saved' '400 (validator, direct) or 413 (a 10 MB gateway limit); no booking, no account' "booking $($hugeRes.Status); sign-up $($hugeSignRes.Status); bookings $hugeBefore -> $(Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE ParticipantId = $id1"); account rows=$(Get-Scalar "SELECT COUNT(*) FROM Event.Participant WHERE Email = '$tag.huge$domain'")" (($hugeRes.Status -in 400, 413) -and ($hugeSignRes.Status -in 400, 413) -and $hugeBefore -eq (Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE ParticipantId = $id1") -and (Get-Scalar "SELECT COUNT(*) FROM Event.Participant WHERE Email = '$tag.huge$domain'") -eq '0')
    # event D (organisation B): participant 1 books an event of another organisation (participants belong to no organisation)
    $dbk = Book $t1 $evD @((Line $tD 2)) (Guests $tD 2 'Bee' @(@{ questionId = $qD; answer = 'buzz' }))
    $bkD = [int]$dbk.Data.id
    Add-Case 'E5-76' 'A participant is not tied to an organisation (P5-2): participant 1 also books event D of organisation B (2 x 12.00 = 24.00 Pending)' '201; 24.00|1' "$($dbk.Status); $(Get-Scalar "SELECT CAST(TotalAmount AS varchar(20)) + '|' + CAST(Status AS varchar(2)) FROM Event.Booking WHERE Id = $bkD")" ($dbk.Status -eq 201 -and (Get-Scalar "SELECT CAST(TotalAmount AS varchar(20)) + '|' + CAST(Status AS varchar(2)) FROM Event.Booking WHERE Id = $bkD") -eq '24.00|1')
    # security review L6: buy 2 get 1 free (B2G1) and a 100 percent discount on the SAME ticket together give more than the line amount; the server caps them at the line amount
    # the API refuses a second discount on a ticket number (-11, an offer 1 covers all numbers), so the second discount is inserted by SQL: the cap is a safety net behind that rule
    $dCap = [int](Get-Scalar "INSERT INTO Event.Discount (EventId, TicketId, Code, OfferType, Value, AppliesTo) VALUES ($evA, $tEb, N'CAP100', 3, 100, 1); DECLARE @d int = CAST(SCOPE_IDENTITY() AS int); INSERT INTO Event.DiscountRange (DiscountId, FromNumber, ToNumber) VALUES (@d, 1, 2147483647); SELECT @d")
    $capBook = Book $t1 $evA @((Line $tEb 3)) (Guests $tEb 3 'Cap' $shirt)
    $capId = [int]$capBook.Data.id
    $capRow = Get-Scalar "SELECT CAST(TicketAmount AS varchar(20)) + '|' + CAST(DiscountAmount AS varchar(20)) + '|' + CAST(TotalAmount AS varchar(20)) + '|' + CAST(Status AS varchar(2)) + '|' + CAST((SELECT SUM(bi.DiscountAmount) FROM Event.BookingItem AS bi WHERE bi.BookingId = $capId) AS varchar(20)) + '|' + CAST((SELECT SUM(bd.Amount) FROM Event.BookingDiscount AS bd INNER JOIN Event.BookingItem AS bi ON bi.Id = bd.BookingItemId WHERE bi.BookingId = $capId) AS varchar(20)) FROM Event.Booking WHERE Id = $capId"
    if ($dCap -gt 0) { Invoke-Sql "UPDATE Event.Discount SET IsDeleted = 1 WHERE Id = $dCap" | Out-Null }
    Add-Case 'E5-76a' 'Discount cap (security review L6; the second discount is inserted by SQL because the API refuses it): Early Bird 3 x 10.00 with buy 2 get 1 free (10.00) AND a 100 percent discount (30.00) on the same ticket: the discounts are capped at the line amount, so ticket 30.00, discount 30.00, total 0.00, the booking is Confirmed (2), and the item and discount rows add up to 30.00 (never a negative total)' '201; 30.00|30.00|0.00|2|30.00|30.00' "discount saved=$($dCap -gt 0); $($capBook.Status); $capRow" ($dCap -gt 0 -and $capBook.Status -eq 201 -and $capRow -eq '30.00|30.00|0.00|2|30.00|30.00')
    # security review L5: an event that has ended but is not Completed is hidden from the find list and can no longer be booked by an id built by hand
    $evTimes = Get-Scalar "SELECT CONVERT(varchar(33), StartsAtUtc, 126) + '|' + CONVERT(varchar(33), EndsAtUtc, 126) FROM dbo.Event WHERE Id = $evA"
    $evStart, $evEnd = $evTimes.Split('|')
    $cntBefore = Count-Bookings $evA
    Invoke-Sql "UPDATE dbo.Event SET StartsAtUtc = DATEADD(day, -3, SYSUTCDATETIME()), EndsAtUtc = DATEADD(hour, -1, SYSUTCDATETIME()) WHERE Id = $evA" | Out-Null
    $endedBook = Book $t1 $evA @((Line $tVip 1)) (Guests $tVip 1 'Late' $shirt)
    $cntAfter = Count-Bookings $evA
    Invoke-Sql "UPDATE dbo.Event SET StartsAtUtc = '$evStart', EndsAtUtc = '$evEnd' WHERE Id = $evA" | Out-Null
    Add-Case 'E5-76b' 'Ended event (security review L5): event A with its end in the past (status not Completed) is refused 409 This Event Is Completed And Cannot Be Changed. (-6) and nothing is written; its times are restored afterwards' '409 completed; bookings unchanged' "$($endedBook.Status) '$($endedBook.Message)'; bookings $cntBefore -> $cntAfter" ($endedBook.Status -eq 409 -and $endedBook.Message -eq 'This Event Is Completed And Cannot Be Changed.' -and $cntBefore -eq $cntAfter)
    #endregion

    #region My bookings, my booking, edit my details, payment seam, notifications
    $m1 = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookings' '' $null $t1
    $own1 = Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE ParticipantId = $id1"
    $codes1 = @($m1.Data.items | ForEach-Object { $_.bookingCode })
    $dbCodes = @(Invoke-Sql "SELECT BookingCode FROM Event.Booking WHERE ParticipantId = $id1 ORDER BY Id DESC") | ForEach-Object { $_.Trim() }
    $m2 = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookings' '' $null $t2
    $foreign = @($m2.Data.items | Where-Object { $codes1 -contains $_.bookingCode })
    $pg = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookings' 'pageSize=2&pageNumber=2' $null $t1
    $pgBad = @(@('page size 101', 'pageSize=101'), @('page 0', 'pageNumber=0'), @('page size 0', 'pageSize=0')) | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookings' $_[1] $null $t1).Status)" }
    Add-Case 'E5-80' 'My bookings: only the signed-in participant''s own, newest first, with the ticket count; participant 2 sees none of participant 1''s; paged in SQL (page 2 of size 2 = the 3rd and 4th newest); bad paging 400' "200; $own1 total, newest first = DB order; none foreign; page 2 = DB rows 3-4; 400 x3" "$($m1.Status) total=$($m1.Data.totalCount) first=$($codes1[0] -eq $dbCodes[0]); p2 total=$($m2.Data.totalCount) foreign=$($foreign.Count); page2=$(@($pg.Data.items | ForEach-Object { $_.bookingCode }) -join ',' -eq (($dbCodes[2..3]) -join ',')) $($pg.Status); $($pgBad -join ' ')" ($m1.Status -eq 200 -and "$($m1.Data.totalCount)" -eq $own1 -and $codes1[0] -eq $dbCodes[0] -and $foreign.Count -eq 0 -and (@($pg.Data.items | ForEach-Object { $_.bookingCode }) -join ',') -eq (($dbCodes[2..3]) -join ',') -and @($pgBad | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    $one = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookingById' "id=$bk1" $null $t1
    $oneNames = @($one.Data.PSObject.Properties | ForEach-Object { $_.Name })
    Add-Case 'E5-81' 'My booking (own): header (code, event, status, total, completed flag), 3 items with prices and discount codes, 7 attendees with codes, numbers and answers, the event''s questions' '200; BK1 117.50 Pending; 3 items; 7 attendees; 3 questions; EARLY and STU on the items' "$($one.Status) $($one.Data.bookingCode) $(Money $one.Data.totalAmount) status=$($one.Data.status) items=$(@($one.Data.items).Count) attendees=$(@($one.Data.attendees).Count) questions=$(@($one.Data.questions).Count) codes=$(@($one.Data.items | ForEach-Object { $_.discountCodes }) -join ',') answers=$(@($one.Data.attendees[0].answers).Count)" ($one.Status -eq 200 -and (Money $one.Data.totalAmount) -eq 117.5 -and $one.Data.status -eq 1 -and @($one.Data.items).Count -eq 3 -and @($one.Data.attendees).Count -eq 7 -and @($one.Data.questions).Count -eq 3 -and (@($one.Data.items | ForEach-Object { $_.discountCodes }) -join ',') -match 'EARLY' -and (@($one.Data.items | ForEach-Object { $_.discountCodes }) -join ',') -match 'STU' -and @($one.Data.attendees[0].answers).Count -eq 1)
    $foreignOne = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookingById' "id=$bk1" $null $t2
    $unk = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookingById' 'id=999999999' $null $t1
    $zero = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookingById' 'id=0' $null $t1
    $neg = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookingById' 'id=-3' $null $t1
    $txt = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookingById' 'id=abc' $null $t1
    Add-Case 'E5-82' 'Another participant''s booking, an unknown id, 0 and -3 are 404 No Record Found. with no data (legacy C4: no booking by id for anyone); a non-number is 400' '404 x4 no data; 400' "$($foreignOne.Status) $($unk.Status) $($zero.Status) $($neg.Status) data=$($null -ne $foreignOne.Data); $($txt.Status)" ($foreignOne.Status -eq 404 -and $unk.Status -eq 404 -and $zero.Status -eq 404 -and $neg.Status -eq 404 -and $null -eq $foreignOne.Data -and $foreignOne.Message -eq 'No Record Found.' -and $txt.Status -eq 400)
    $att = @($one.Data.attendees)
    $upd = @($att | ForEach-Object { @{ attendeeId = $_.id; firstName = $_.firstName; lastName = $_.lastName; email = $_.email; answers = @($_.answers | ForEach-Object { @{ questionId = $_.questionId; answer = $_.answer } }) } })
    $upd[0].firstName = 'Changed'; $upd[0].lastName = 'Name'; $upd[0].email = "$tag.changed$domain"; $upd[0].answers = @(@{ questionId = $qShirt; answer = 'S' }, @{ questionId = $qNotes; answer = 'A note.' })
    $beforeTot = Get-Scalar "SELECT CAST(TicketAmount AS varchar(20)) + '|' + CAST(DiscountAmount AS varchar(20)) + '|' + CAST(TotalAmount AS varchar(20)) + '|' + CAST(Status AS varchar(2)) + '|' + (SELECT STRING_AGG(CAST(TicketNumber AS varchar(4)) + AttendeeCode, ',') WITHIN GROUP (ORDER BY Id) FROM Event.Attendee WHERE BookingId = $bk1) FROM Event.Booking WHERE Id = $bk1"
    $u = Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' "id=$bk1" @{ attendees = $upd } $t1
    $afterTot = Get-Scalar "SELECT CAST(TicketAmount AS varchar(20)) + '|' + CAST(DiscountAmount AS varchar(20)) + '|' + CAST(TotalAmount AS varchar(20)) + '|' + CAST(Status AS varchar(2)) + '|' + (SELECT STRING_AGG(CAST(TicketNumber AS varchar(4)) + AttendeeCode, ',') WITHIN GROUP (ORDER BY Id) FROM Event.Attendee WHERE BookingId = $bk1) FROM Event.Booking WHERE Id = $bk1"
    $first = Get-Scalar "SELECT FirstName + '|' + LastName + '|' + Email + '|' + (SELECT STRING_AGG(Answer, ',') WITHIN GROUP (ORDER BY QuestionId) FROM Event.AttendeeAnswer WHERE AttendeeId = $($att[0].id)) FROM Event.Attendee WHERE Id = $($att[0].id)"
    Add-Case 'E5-83' 'Edit my details (P5-12): attendee 1 gets a new name, e-mail and answers (Shirt Size S, a note) -> 200 Updated Successfully.; tickets, numbers, attendee codes, totals and status never change' '200; Changed|Name|<mail>|S,A note.; the booking row and numbers unchanged' "$($u.Status) $($u.Message); $first; unchanged=$($beforeTot -eq $afterTot)" ($u.Status -eq 200 -and $u.Message -eq 'Updated Successfully.' -and $first -eq "Changed|Name|$tag.changed$domain|S,A note." -and $beforeTot -eq $afterTot)
    $up = @(
        @('attendee left out (-20)', 422, 'Enter One Attendee For Each Ticket Of The Booking.', (Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' "id=$bk1" @{ attendees = @($upd[0..5]) } $t1)),
        @('attendee of another booking (-20)', 422, 'Enter One Attendee For Each Ticket Of The Booking.', (Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' "id=$bk1" @{ attendees = @($upd[0..5]) + @(@{ attendeeId = [int](Get-Scalar "SELECT MIN(Id) FROM Event.Attendee WHERE BookingId = $bk2"); firstName = 'X'; lastName = 'Y'; answers = $shirt }) } $t1)),
        @('required answer cleared (-18)', 422, 'Please Answer Every Required Question For Each Attendee.', (Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' "id=$bk1" @{ attendees = @(@(@{ attendeeId = $upd[0].attendeeId; firstName = 'A'; lastName = 'B'; answers = @() }) + @($upd[1..6])) } $t1)),
        @('value not in the list (-19)', 422, 'An Answer Is Not Valid For Its Question.', (Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' "id=$bk1" @{ attendees = @(@(@{ attendeeId = $upd[0].attendeeId; firstName = 'A'; lastName = 'B'; answers = @(@{ questionId = $qShirt; answer = 'XXL' }) }) + @($upd[1..6])) } $t1)),
        @('participant 2 on booking 1 (404)', 404, 'No Record Found.', (Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' "id=$bk1" @{ attendees = $upd } $t2)),
        @('unknown booking (404)', 404, 'No Record Found.', (Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' 'id=999999999' @{ attendees = $upd } $t1)),
        @('booking id 0 (404)', 404, 'No Record Found.', (Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' 'id=0' @{ attendees = $upd } $t1))
    )
    $upBad = @($up | Where-Object { $_[3].Status -ne $_[1] -or $_[3].Message -ne $_[2] })
    $stillFirst = Get-Scalar "SELECT FirstName FROM Event.Attendee WHERE Id = $($att[0].id)"
    $uv = @(
        @('no attendees', @{ attendees = @() }), @('duplicate attendee', @{ attendees = @(@{ attendeeId = $att[0].id; firstName = 'A'; lastName = 'B'; answers = @() }, @{ attendeeId = $att[0].id; firstName = 'A'; lastName = 'B'; answers = @() }) }),
        @('attendee 0', @{ attendees = @(@{ attendeeId = 0; firstName = 'A'; lastName = 'B'; answers = @() }) }), @('name 51', @{ attendees = @(@{ attendeeId = $att[0].id; firstName = ('a' * 51); lastName = 'B'; answers = @() }) }),
        @('blank last name', @{ attendees = @(@{ attendeeId = $att[0].id; firstName = 'A'; lastName = ' '; answers = @() }) }), @('bad e-mail', @{ attendees = @(@{ attendeeId = $att[0].id; firstName = 'A'; lastName = 'B'; email = 'nope'; answers = @() }) }),
        @('101 attendees', @{ attendees = @(1..101 | ForEach-Object { @{ attendeeId = $_; firstName = 'A'; lastName = 'B'; answers = @() } }) }), @('answer 1001', @{ attendees = @(@{ attendeeId = $att[0].id; firstName = 'A'; lastName = 'B'; answers = @(@{ questionId = $qNotes; answer = ('n' * 1001) }) }) })
    ) | ForEach-Object { "$($_[0])=$((Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' "id=$bk1" $_[1] $t1).Status)" }
    Add-Case 'E5-84' 'Edit my details refusals: attendees not exactly those of the booking (one left out, one of another booking) 422 (-20), a required answer cleared 422 (-18), a value outside the list 422 (-19), another participant / unknown / id 0 are 404; eight invalid bodies are 400; the stored attendee is unchanged' 'seven refused as stated; eight 400; first name still Changed' "bad=$($upBad.Count) $(($upBad | ForEach-Object { "$($_[0]) -> $($_[3].Status) $($_[3].Message)" }) -join '; '); $($uv -join ' '); first=$stillFirst" ($upBad.Count -eq 0 -and @($uv | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $uv.Count -eq 8 -and $stillFirst -eq 'Changed')
    # payment seam (stub): pending stays pending; a confirmed booking needs no payment
    $pay1 = Invoke-Api 'POST' 'ParticipantBooking' 'StartPayment' "id=$bk1" $null $t1
    $pay3 = Invoke-Api 'POST' 'ParticipantBooking' 'StartPayment' "id=$bk3" $null $t1
    $payF = Invoke-Api 'POST' 'ParticipantBooking' 'StartPayment' "id=$bk1" $null $t2
    $payU = Invoke-Api 'POST' 'ParticipantBooking' 'StartPayment' 'id=999999999' $null $t1
    $still = Get-Scalar "SELECT CAST(Status AS varchar(2)) FROM Event.Booking WHERE Id = $bk1"
    Add-Case 'E5-85' 'Payment seam (EV6, P5-14): Start payment on the Pending booking is 409 Online Payment Is Not Available Yet. The Booking Stays Pending Payment., writes nothing and no payment URL is returned; on the Confirmed free booking, on another participant''s booking and on an unknown booking the same 409 (the provider check comes first; no provider is configured here)' '409 not available x4; booking still 1' "$($pay1.Status) $($pay1.Message) url=$($null -ne $pay1.Data); $($pay3.Status) $($pay3.Message); $($payF.Status); $($payU.Status); status=$still" ($pay1.Status -eq 409 -and $pay1.Message -eq 'Online Payment Is Not Available Yet. The Booking Stays Pending Payment.' -and $null -eq $pay1.Data -and $pay3.Status -eq 409 -and $pay3.Message -eq 'Online Payment Is Not Available Yet. The Booking Stays Pending Payment.' -and $payF.Status -eq 409 -and $payU.Status -eq 409 -and $still -eq '1')
    Add-NA 'E5-85b' 'Start payment on a booking with a configured provider: another participant''s or unknown booking 404, a Confirmed free booking 409 This Booking Does Not Wait For Payment., a Pending one returns the payment page address' 'needs MattMoney test credentials: no provider is configured on this environment, so the provider check answers first (E5-85)'
    $guess = @(@('Order', 'MarkPaid', 'POST'), @('Order', 'ConfirmOrder', 'POST'), @('Order', 'CancelOrder', 'POST'), @('Order', 'RefundOrder', 'POST'), @('Order', 'UpdateOrderStatus', 'PUT'), @('ParticipantBooking', 'CancelBooking', 'POST'), @('ParticipantBooking', 'PayManually', 'POST'), @('ParticipantBooking', 'ConfirmPayment', 'POST')) | ForEach-Object { "$($_[0])/$($_[1])=$((Invoke-Api $_[2] $_[0] $_[1] "id=$bk1&eventId=$evA" @{ status = 2 } $adminToken).Status)" }
    Add-Case 'E5-86' 'There is no confirm / cancel / refund / mark-paid / manual-payment action in the API (P5-11: Cancelled is reserved; the payment provider and its signed callback are deferred, EV6): eight guessed action names on the Order and booking controllers are 404/405 and the booking stays Pending Payment' 'all 404 or 405; status 1' "$($guess -join ' '); status=$(Get-Scalar "SELECT CAST(Status AS varchar(2)) FROM Event.Booking WHERE Id = $bk1")" (@($guess | Where-Object { $_ -notmatch '=(404|405)$' }).Count -eq 0 -and (Get-Scalar "SELECT CAST(Status AS varchar(2)) FROM Event.Booking WHERE Id = $bk1") -eq '1')
    # notifications
    $nList = Invoke-Api 'GET' 'ParticipantNotification' 'GetNotifications' '' $null $t1
    $nDb = Get-Scalar "SELECT COUNT(*) FROM Event.ParticipantNotification WHERE ParticipantId = $id1"
    $nSum = Invoke-Api 'GET' 'ParticipantNotification' 'GetNotificationSummary' '' $null $t1
    $titles = @($nList.Data.items | ForEach-Object { $_.title } | Select-Object -Unique) | Sort-Object
    $n2 = Invoke-Api 'GET' 'ParticipantNotification' 'GetNotifications' '' $null $t2
    $firstN = @($nList.Data.items)[0]
    Add-Case 'E5-90' 'Notifications (P5-13): one per booking written by the booking itself (titles Booking Confirmed / Booking Pending Payment), newest first, own only; the summary has the unread count and at most the latest 5; participant 2 sees none of participant 1''s' "200; total = bookings of p1 ($nDb); titles; unread = $nDb; latest 5; p2 total = its own" "$($nList.Status) total=$($nList.Data.totalCount) titles=$($titles -join '/') first=$($firstN.title) event=$($firstN.eventName -like "$prefix*"); summary unread=$($nSum.Data.unreadCount) latest=$(@($nSum.Data.latest).Count); p2 total=$($n2.Data.totalCount) foreign=$(@($n2.Data.items | Where-Object { $nList.Data.items.id -contains $_.id }).Count)" ($nList.Status -eq 200 -and "$($nList.Data.totalCount)" -eq $nDb -and ($titles -join '/') -eq 'Booking Confirmed/Booking Pending Payment' -and $nSum.Data.unreadCount -eq [int]$nDb -and @($nSum.Data.latest).Count -eq 5 -and @($n2.Data.items | Where-Object { $nList.Data.items.id -contains $_.id }).Count -eq 0)
    $mark = Invoke-Api 'PUT' 'ParticipantNotification' 'MarkNotificationRead' "id=$($firstN.id)" $null $t1
    $sum2 = Invoke-Api 'GET' 'ParticipantNotification' 'GetNotificationSummary' '' $null $t1
    $markAgain = Invoke-Api 'PUT' 'ParticipantNotification' 'MarkNotificationRead' "id=$($firstN.id)" $null $t1
    $markForeign = Invoke-Api 'PUT' 'ParticipantNotification' 'MarkNotificationRead' "id=$($firstN.id)" $null $t2
    $markUnknown = Invoke-Api 'PUT' 'ParticipantNotification' 'MarkNotificationRead' 'id=999999999' $null $t1
    $markZero = Invoke-Api 'PUT' 'ParticipantNotification' 'MarkNotificationRead' 'id=0' $null $t1
    $readFlag = Get-Scalar "SELECT CAST(IsRead AS varchar(1)) FROM Event.ParticipantNotification WHERE Id = $($firstN.id)"
    $mf = @(@('page size 101', 'pageSize=101'), @('page 0', 'pageNumber=0')) | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'ParticipantNotification' 'GetNotifications' $_[1] $null $t1).Status)" }
    Add-Case 'E5-91' 'Mark read: own notification 200 Updated Successfully. (unread count drops by one, flag 1; again is still 200 and the count stays); another participant''s, an unknown id and 0 are 404 and change nothing; bad paging 400' '200; unread n-1; 200; 404 x3; flag 1; 400 x2' "$($mark.Status) $($mark.Message); unread $($nSum.Data.unreadCount) -> $($sum2.Data.unreadCount); again $($markAgain.Status); foreign $($markForeign.Status) unknown $($markUnknown.Status) zero $($markZero.Status); flag=$readFlag; $($mf -join ' ')" ($mark.Status -eq 200 -and $mark.Message -eq 'Updated Successfully.' -and $sum2.Data.unreadCount -eq ($nSum.Data.unreadCount - 1) -and $markAgain.Status -eq 200 -and $markForeign.Status -eq 404 -and $markUnknown.Status -eq 404 -and $markZero.Status -eq 404 -and $readFlag -eq '1' -and @($mf | Where-Object { $_ -notlike '*=400' }).Count -eq 0)
    #endregion

    #region Staff orders (Order controller): list, paging, search, sort, other organisation, rights
    $o = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&pageSize=100" $null $adminToken
    $dbA = Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE EventId = $evA"
    $onames = @($o.Data.items[0].PSObject.Properties | ForEach-Object { $_.Name })
    $o1 = @($o.Data.items | Where-Object { $_.id -eq $bk1 })[0]
    Add-Case 'E5-100' 'Staff orders of event A (organiser, EMSRoleId 2): header (event name, completed flag), every booking of the event newest first with code, buyer name and e-mail, tickets text, ticket count, booked time, amount, discount codes and status (P5-16)' "200; $prefix A; total = bookings of A; newest first; BK1 117.50 Pending, 7 tickets, EARLY/STU; fields as the legacy grid plus code and status" "$($o.Status) $($o.Data.eventName) completed=$($o.Data.isCompleted) total=$($o.Data.totalCount) db=$dbA first=$($o.Data.items[0].id -eq (Get-Scalar "SELECT MAX(Id) FROM Event.Booking WHERE EventId = $evA")) fields=$($onames -join ',') bk1: $($o1.bookingCode) $($o1.buyerName) $($o1.buyerEmail) tickets='$($o1.tickets)' n=$($o1.ticketCount) amount=$(Money $o1.totalAmount) codes=$($o1.discountCodes) status=$($o1.status)" ($o.Status -eq 200 -and $o.Data.eventName -eq "$prefix A" -and $o.Data.isCompleted -eq $false -and "$($o.Data.totalCount)" -eq $dbA -and $o.Data.items[0].id -eq [int](Get-Scalar "SELECT MAX(Id) FROM Event.Booking WHERE EventId = $evA") -and $o1.ticketCount -eq 7 -and (Money $o1.totalAmount) -eq 117.5 -and $o1.status -eq 1 -and $o1.buyerEmail -eq $pmail.p1 -and $o1.discountCodes -match 'EARLY' -and $o1.discountCodes -match 'STU' -and $o1.bookingCode -eq $b1.Data.bookingCode)
    $sa = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&sortBy=amount&sortDescending=false&pageSize=100" $null $adminToken
    $sd = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&sortBy=amount&sortDescending=true&pageSize=100" $null $adminToken
    $sb = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&sortBy=buyer&pageSize=100" $null $adminToken
    $sc = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&sortBy=createdAt&sortDescending=false&pageSize=100" $null $adminToken
    $amtA = @($sa.Data.items | ForEach-Object { Money $_.totalAmount }); $amtD = @($sd.Data.items | ForEach-Object { Money $_.totalAmount })
    $sortedA = (($amtA -join ',') -eq ((@($amtA) | Sort-Object) -join ',')); $sortedD = (($amtD -join ',') -eq ((@($amtD) | Sort-Object -Descending) -join ','))
    $ids = @($sc.Data.items | ForEach-Object { $_.id })
    Add-Case 'E5-101' 'Orders sort in SQL: amount ascending and descending, buyer, booked time ascending (oldest first)' 'amounts non-decreasing / non-increasing; booked-time ids ascending' "asc=$sortedA ($($amtA -join ',')); desc=$sortedD; buyer $($sb.Status) n=$(@($sb.Data.items).Count); created ids asc=$(($ids -join ',') -eq ((@($ids) | Sort-Object) -join ','))" ($sa.Status -eq 200 -and $sortedA -and $sortedD -and $sb.Status -eq 200 -and @($sb.Data.items).Count -eq [int]$dbA -and (($ids -join ',') -eq ((@($ids) | Sort-Object) -join ',')))
    $codePrefix = $b1.Data.bookingCode.Substring(0, 8)
    $s1 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&search=$codePrefix" $null $adminToken
    $s2 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&search=$tag.p2&pageSize=100" $null $adminToken
    $s3 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&search=$($b1.Data.bookingCode.ToLower())" $null $adminToken
    $s4 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&search=zzz$tag" $null $adminToken
    $pg2 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&pageSize=2&pageNumber=2" $null $adminToken
    $p2Db = Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE EventId = $evA AND ParticipantId = $id2"
    Add-Case 'E5-102' 'Orders search and paging in SQL: prefix of the booking code finds that booking, the e-mail prefix of participant 2 finds its bookings, the code in lower case also (collation), no match is an empty page; page 2 of size 2 holds 2 rows and the right page count' '1 row; p2 rows = DB; 1 row; 0; page 2 has 2 rows' "code $($s1.Data.totalCount); p2 $($s2.Data.totalCount) (db $p2Db); lower $($s3.Data.totalCount); none $($s4.Data.totalCount); page2=$(@($pg2.Data.items).Count) pages=$($pg2.Data.totalPages)" ($s1.Data.totalCount -eq 1 -and "$($s2.Data.totalCount)" -eq $p2Db -and $s3.Data.totalCount -eq 1 -and $s4.Data.totalCount -eq 0 -and @($pg2.Data.items).Count -eq 2 -and $pg2.Data.totalPages -eq [Math]::Ceiling([int]$dbA / 2))
    $ov = @(@('event 0', 'eventId=0'), @('no event id', ''), @('page size 101', "eventId=$evA&pageSize=101"), @('search 101', "eventId=$evA&search=$('s' * 101)"), @('sort with symbols', "eventId=$evA&sortBy=a;b"), @('page 0', "eventId=$evA&pageNumber=0")) | ForEach-Object { "$($_[0])=$((Invoke-Api 'GET' 'Order' 'GetOrders' $_[1] $null $adminToken).Status)" }
    $ob = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&pageSize=100&search=$('s' * 100)" $null $adminToken
    Add-Case 'E5-103' 'Orders query validation: event 0 and no event, page size 101, search 101, a sort with symbols and page 0 are 400; the boundaries (page size 100, search of 100 characters) are 200' 'six 400; 200 total 0' "$($ov -join ' '); $($ob.Status) $($ob.Data.totalCount)" (@($ov | Where-Object { $_ -notlike '*=400' }).Count -eq 0 -and $ov.Count -eq 6 -and $ob.Status -eq 200 -and $ob.Data.totalCount -eq 0)
    $ux = Invoke-Api 'GET' 'Order' 'GetOrders' 'eventId=999999999' $null $adminToken
    $ux2 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evX" $null $adminToken
    $oC = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evC" $null $adminToken
    Add-Case 'E5-104' 'Orders of an unknown event and of a deleted event are 404 No Record Found.; of an event without any booking (C) is 200 with an empty page' '404, 404, 200 total 0' "$($ux.Status) $($ux.Message); $($ux2.Status); C $($oC.Status) $($oC.Data.totalCount)" ($ux.Status -eq 404 -and $ux.Message -eq 'No Record Found.' -and $ux2.Status -eq 404 -and $oC.Status -eq 200 -and $oC.Data.totalCount -eq 0)
    $oB = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evD" $null $admin2Token
    $oAonB = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evD" $null $adminToken
    $oBonA = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null $admin2Token
    $claimTok = New-ForgedToken $admin2Id $mail.admin2 2 $orgA
    $oClaim = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null $claimTok
    $leakCodes = @($o.Data.items | Where-Object { $_.bookingCode -eq $dbk.Data.bookingCode })
    Add-Case 'E5-105' 'Organisation isolation of orders (ED): organiser B sees its own order of event D (24.00); organiser A gets 404 for event D, organiser B 404 for event A, a token of B that claims organisation A in the ParishId slot cannot read A''s orders (the tenant is read from the account); A''s own list does not hold B''s booking' 'B 200 1 row 24.00; 404; 404; not 200; no leak' "B $($oB.Status) rows=$($oB.Data.totalCount) amount=$(Money (@($oB.Data.items)[0]).totalAmount); A on D $($oAonB.Status); B on A $($oBonA.Status); claim $($oClaim.Status); leak=$($leakCodes.Count)" ($oB.Status -eq 200 -and $oB.Data.totalCount -eq 1 -and (Money (@($oB.Data.items)[0]).totalAmount) -eq 24 -and $oAonB.Status -eq 404 -and $oBonA.Status -eq 404 -and $oClaim.Status -ne 200 -and $leakCodes.Count -eq 0)
    #endregion

    #region Event Completed: the booking of a started event (B), then Completed
    $bkb = Book $t1 $evB @((Line $tB 1)) (Guests $tB 1 'Bb')
    $bkBId = [int]$bkb.Data.id
    $bBefore = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$prefix&pageSize=50" $null ''
    $listedBefore = @($bBefore.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) }) -contains 'B'
    $comp = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $completedId } $adminToken
    $bAfter = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$prefix&pageSize=50" $null ''
    $listedAfter = @($bAfter.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) }) -contains 'B'
    $detailB = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evB" $null ''
    $newB = Book $t1 $evB @((Line $tB 1)) (Guests $tB 1 'Bc')
    $myB = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookingById' "id=$bkBId" $null $t1
    $updB = Invoke-Api 'PUT' 'ParticipantBooking' 'UpdateAttendees' "id=$bkBId" @{ attendees = @(@{ attendeeId = @($myB.Data.attendees)[0].id; firstName = 'Late'; lastName = 'Edit'; answers = @() }) } $t1
    $ordB = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evB" $null $adminToken
    $nameB = Get-Scalar "SELECT FirstName FROM Event.Attendee WHERE BookingId = $bkBId"
    Add-Case 'E5-110' 'Event Completed (status API): before, event B is in the public list and booked; after, it is gone from the find list but its landing is still readable with isCompleted true; a new booking is 409 This Event Is Completed And Cannot Be Changed. (-6); my booking shows isCompleted true; edit my details is 409 the same (-6, P5-12) and changes nothing; the staff orders list still reads (completed flag true)' 'listed before, not after; 200 completed; 409; true; 409 unchanged; orders 200 completed' "booked $($bkb.Status); listed $listedBefore -> $listedAfter; status $($comp.Status); landing $($detailB.Status) completed=$($detailB.Data.isCompleted) open=$($detailB.Data.registrationOpen); new $($newB.Status) $($newB.Message); mine completed=$($myB.Data.isCompleted); edit $($updB.Status) $($updB.Message) name=$nameB; orders $($ordB.Status) completed=$($ordB.Data.isCompleted) total=$($ordB.Data.totalCount)" ($bkb.Status -eq 201 -and $listedBefore -and -not $listedAfter -and $comp.Status -eq 200 -and $detailB.Status -eq 200 -and $detailB.Data.isCompleted -eq $true -and $newB.Status -eq 409 -and $newB.Message -eq 'This Event Is Completed And Cannot Be Changed.' -and $myB.Data.isCompleted -eq $true -and $updB.Status -eq 409 -and $updB.Message -eq 'This Event Is Completed And Cannot Be Changed.' -and $nameB -eq 'Bba' -and $ordB.Status -eq 200 -and $ordB.Data.isCompleted -eq $true -and $ordB.Data.totalCount -eq 1)
    $reopen = Invoke-Api 'PUT' 'Event' 'UpdateEventStatus' "id=$evB" @{ statusId = $plannedId } $adminToken
    $newB2 = Book $t1 $evB @((Line $tB 1)) (Guests $tB 1 'Bd')
    Add-Case 'E5-111' 'A reopened event (status Planned again) takes bookings again' '200; 201' "$($reopen.Status); $($newB2.Status)" ($reopen.Status -eq 200 -and $newB2.Status -eq 201)
    #endregion

    #region ED-specific: licence of the event's organisation, deleted accounts, rights (Deny)
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
    $lPub = Invoke-Api 'GET' 'PublicEvent' 'GetEvent' "eventId=$evA" $null ''
    $lList = Invoke-Api 'GET' 'PublicEvent' 'GetEvents' "search=$prefix&pageSize=50" $null ''
    $lBook = Book $t1 $evA @((Line $tFree 1)) (Guests $tFree 1 'Lic' $shirt)
    $lMine = Invoke-Api 'GET' 'ParticipantBooking' 'GetMyBookings' '' $null $t1
    $lOrders = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null $adminToken
    $lStaffSignIn = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } ''
    $lOtherOrg = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evD" $null $admin2Token
    Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, 30, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
    $lBack = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null $adminToken
    Add-Case 'E5-120' 'Expired licence of the event''s organisation (organisation A, DMSEndDate set to yesterday by SQL): the STAFF side is refused (a token issued before: orders 403; a new staff sign-in 403 Your Account Is Disabled. Contact Your Administrator.; organisation B unaffected). The PARTICIPANT side does NOT check the licence (no such check in the Event procedures of 111, owner question in its header): the public event and the find list still show A''s events and a participant can still book (201). After the licence is renewed the same staff token works again' 'orders 403; sign-in 403; B 200; public 200; list shows A; booking 201; my bookings 200; renewed 200' "orders $($lOrders.Status); staff sign-in $($lStaffSignIn.Status) $($lStaffSignIn.Message); B $($lOtherOrg.Status); public $($lPub.Status) open=$($lPub.Data.registrationOpen); list A=$((@($lList.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) }) -contains 'A')); booking $($lBook.Status); mine $($lMine.Status); renewed $($lBack.Status)" ($lOrders.Status -eq 403 -and $lStaffSignIn.Status -eq 403 -and $lStaffSignIn.Message -eq 'Your Account Is Disabled. Contact Your Administrator.' -and $lOtherOrg.Status -eq 200 -and $lPub.Status -eq 200 -and (@($lList.Data.items | ForEach-Object { $_.name.Substring($prefix.Length + 1) }) -contains 'A') -and $lBook.Status -eq 201 -and $lMine.Status -eq 200 -and $lBack.Status -eq 200)
    # participant deleted afterwards (row DELETEd by SQL while the token is still valid)
    $sg = SignUp-And-In (Signup-Body $pmail.gone $pass3)
    $tg = $sg.Data.token; $idg = [int]$sg.Data.participant.id; if ($idg -gt 0) { $pIds.Add($idg) }
    $beforeG = Invoke-Api 'GET' 'ParticipantAccount' 'GetProfile' '' $null $tg
    Invoke-Sql "DELETE FROM Event.ParticipantNotification WHERE ParticipantId = $idg; DELETE FROM Event.ParticipantCode WHERE ParticipantId = $idg; DELETE FROM Event.Participant WHERE Id = $idg;" | Out-Null
    $bookRowsBefore = Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE EventId = $evA"
    $gone = [ordered]@{}
    foreach ($k in $participantCalls.Keys) { $gone[$k] = (& ($participantCalls[$k]) $tg) }
    $gone['saveReal'] = Book $tg $evA @((Line $tFree 1)) (Guests $tFree 1 'Gone' $shirt)
    $signGone = Invoke-Api 'POST' 'ParticipantAccount' 'SignIn' '' @{ email = $pmail.gone; password = $pass3 } ''
    $bookRowsAfter = Get-Scalar "SELECT COUNT(*) FROM Event.Booking WHERE EventId = $evA"
    $goneTxt = ($gone.Keys | ForEach-Object { "$_=$($gone[$_].Status)" }) -join ' '
    $goneBad = @($gone.Keys | Where-Object { $gone[$_].Status -ge 500 })
    Add-Case 'E5-121' 'A participant deleted afterwards (row DELETEd by SQL) with a still-valid token: profile, change password, send code and verify are 401, a new sign-in is 401, no call is a 5xx, and no booking is written for the missing account (a booking is refused, not an FK error)' 'profile 401, changePw 401, sendCode 401, verify 401; sign-in 401; no 5xx; no booking written' "before=$($beforeG.Status); $goneTxt; sign-in $($signGone.Status); 5xx: [$($goneBad -join ',')]; bookings $bookRowsBefore -> $bookRowsAfter" ($beforeG.Status -eq 200 -and $gone['profile'].Status -eq 401 -and $gone['changePw'].Status -eq 401 -and $gone['sendCode'].Status -eq 401 -and $gone['verify'].Status -eq 401 -and $signGone.Status -eq 401 -and $goneBad.Count -eq 0 -and $bookRowsBefore -eq $bookRowsAfter)
    $gone2 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null $goneToken
    Invoke-Sql "DELETE FROM dbo.UserDetails WHERE Email = '$($mail.gone)';" | Out-Null
    $gone3 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null $goneToken
    $gone4 = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } ''
    Add-Case 'E5-122' 'A staff account deleted afterwards (fixture row DELETEd): its still-valid token is refused on the orders list (403) and a new sign-in fails' 'before 200; after 403; sign-in not 200' "before=$($gone2.Status); after=$($gone3.Status); sign-in=$($gone4.Status)" ($gone2.Status -eq 200 -and $gone3.Status -eq 403 -and $gone4.Status -ne 200)
    $tokens = [ordered]@{
        'roleThree-claims-2' = (New-ForgedToken $deny3Id $mail.deny3 2 $orgA)
        'roleThree-claims-3' = (New-ForgedToken $deny3Id $mail.deny3 3 $orgA)
        'noAccess-claims-2'  = (New-ForgedToken $deny1Id $mail.deny1 2 $orgA)
    }
    $control2 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null (New-ForgedToken $adminId $mail.admin 2 $orgA)
    $control3 = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null (New-ForgedToken $adminId $mail.admin 3 $orgA)
    Add-Case 'E5-130' 'Control: a forged token with the real shape and key of the ACTIVE organiser is accepted on the orders list when it claims role 2 and refused when it claims role 3 (the claim grants nothing; the right is read from the account)' '200 and 403' "$($control2.Status) and $($control3.Status)" ($control2.Status -eq 200 -and $control3.Status -eq 403)
    $orderCalls = [ordered]@{
        'list'       = { param($t) Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null $t }
        'sorted'     = { param($t) Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA&sortBy=amount&search=BK" $null $t }
        'otherEvent' = { param($t) Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evD" $null $t }
    }
    $ordersBefore = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(8)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0') FROM Event.Booking WHERE EventId = $evA"
    $dOrders = New-Object System.Collections.Generic.List[string]
    foreach ($tk in $tokens.Keys) { foreach ($ck in $orderCalls.Keys) { $dOrders.Add("$tk/$ck=$((& ($orderCalls[$ck]) $tokens[$tk]).Status)") } }
    Add-NA 'E5-131' 'Read Only on Orders (AccessRight 2): reads 200, writes 403 (original case; the Order controller has only the read GetOrders)' "N/A by design: the legacy rights model of optionccom_ed has Read/Write or Deny only (no Event.ModuleRight, AccessRight 2 does not exist), so a Read Only account cannot be built. Covering unit tests under Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests: Security/SecurityTests.cs (FeatureAccessFilter: Filter_Verb_DecidesWhetherWriteIsChecked, Filter_Refused_AnswersWithTheRefusalAndDoesNotRunTheAction, generic over every feature). FINDING: no test names OrderController or EventFeature.RegistrationForm on it (there is no Security/OrderAccessTests.cs and no Controllers/Order test); the real Deny counterpart is E5-132"
    Add-Case 'E5-132' 'Deny on Orders (real): the orders list, a sorted+search list and the list of another event are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2)' 'all 9 calls 403' ($dOrders -join ' ') (@($dOrders | Where-Object { $_ -notlike '*=403' }).Count -eq 0 -and $dOrders.Count -eq 9)
    $ordersAfter = Get-Scalar "SELECT CAST(COUNT(*) AS varchar(8)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0') FROM Event.Booking WHERE EventId = $evA"
    $anonOrders = Invoke-Api 'GET' 'Order' 'GetOrders' "eventId=$evA" $null ''
    Add-Case 'E5-133' 'Orders without a token are 401; the refused calls changed no booking row (count and checksum of event A''s bookings)' '401; unchanged' "$($anonOrders.Status); $ordersBefore -> $ordersAfter" ($anonOrders.Status -eq 401 -and $ordersBefore -eq $ordersAfter)
    #endregion

    #region Files: nothing of this run remains (the five PNGs are deleted in the finally block; checked there)
    $newFiles = if (Test-Path $DocBasePath) { @(Get-ChildItem $DocBasePath -Recurse -File | Where-Object { $_.LastWriteTime -ge $runStart }).Count } else { 0 }
    Add-Case 'E5-197' 'The public image reads wrote no file: the only files under Doc_BasePath changed during this run are the five fixture PNGs of this script (deleted in the finally block, see E5-198)' '5 files so far' "new=$newFiles" ($newFiles -eq 5)
    #endregion
}
catch
{
    Add-Case 'E5-ERR' 'The script stopped on an error' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false
}
finally
{
    #region Cleanup: rows by this run's own organisations / events / participant ids; the five files
    $left = '?'; $filesLeft = '?'
    try
    {
        foreach ($k in $fileNames.Keys) { $f = Join-Path (Join-Path $DocBasePath $fileDirs[$k]) $fileNames[$k]; if (Test-Path $f) { Remove-Item $f -Force } }
        foreach ($dir in $createdDirs) { if ((Test-Path $dir) -and @(Get-ChildItem $dir -Recurse -File).Count -eq 0) { Remove-Item $dir -Force -ErrorAction SilentlyContinue } }
        $filesLeft = (Files-OnDisk) - $filesBefore
        $pidList = if ($pIds.Count -gt 0) { ($pIds | ForEach-Object { "$_" }) -join ',' } else { '0' }
        $partSel = "SELECT Id FROM Event.Participant WHERE Id IN ($pidList) OR Email LIKE N'$tag.%$domain'"
        $cleanup = @"
DELETE x FROM Event.AttendeeAnswer AS x INNER JOIN Event.Attendee AS a ON a.Id = x.AttendeeId WHERE a.EventId IN ($evSel);
DELETE FROM Event.Attendee WHERE EventId IN ($evSel);
DELETE d FROM Event.BookingDiscount AS d INNER JOIN Event.BookingItem AS i ON i.Id = d.BookingItemId INNER JOIN Event.Booking AS b ON b.Id = i.BookingId WHERE b.EventId IN ($evSel) OR b.ParticipantId IN ($partSel);
DELETE i FROM Event.BookingItem AS i INNER JOIN Event.Booking AS b ON b.Id = i.BookingId WHERE b.EventId IN ($evSel) OR b.ParticipantId IN ($partSel);
DELETE FROM Event.Booking WHERE EventId IN ($evSel) OR ParticipantId IN ($partSel);
DELETE FROM Event.ParticipantNotification WHERE ParticipantId IN ($partSel) OR EventId IN ($evSel);
DELETE FROM Event.ParticipantCode WHERE ParticipantId IN ($partSel);
DELETE FROM Event.Participant WHERE Id IN ($partSel);
DELETE FROM Event.Speaker WHERE EventId IN ($evSel);
DELETE FROM Event.Sponsor WHERE EventId IN ($evSel);
DELETE FROM Event.EventPhoto WHERE EventId IN ($evSel);
DELETE FROM Event.EventImage WHERE EventId IN ($evSel);
DELETE FROM Event.InvitationRecipient WHERE EventId IN ($evSel);
DELETE FROM Event.Invitation WHERE EventId IN ($evSel);
DELETE FROM Event.RegistrationQuestion WHERE EventId IN ($evSel);
DELETE FROM Event.RegistrationForm WHERE EventId IN ($evSel);
DELETE FROM Event.RegistrationSetting WHERE EventId IN ($evSel);
DELETE r FROM Event.DiscountRange AS r INNER JOIN Event.Discount AS d ON d.Id = r.DiscountId WHERE d.EventId IN ($evSel);
DELETE FROM Event.Discount WHERE EventId IN ($evSel);
DELETE FROM Event.Ticket WHERE EventId IN ($evSel);
DELETE FROM Event.EventSetting WHERE EventId IN ($evSel);
DELETE FROM Event.EventDetail WHERE EventId IN ($evSel);
DELETE FROM dbo.Event WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportData WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P5 $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P5 $tag %') + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE '$prefix %') + (SELECT COUNT(*) FROM Event.SupportData WHERE Name LIKE N'E2E % $tag') + (SELECT COUNT(*) FROM Event.Participant WHERE Id IN ($pidList) OR Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM Event.ParticipantCode WHERE ParticipantId IN ($pidList)) + (SELECT COUNT(*) FROM Event.ParticipantNotification WHERE ParticipantId IN ($pidList)) + (SELECT COUNT(*) FROM Event.Booking WHERE ParticipantId IN ($pidList)) + (SELECT COUNT(*) FROM Event.Booking WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.BookingItem WHERE BookingId NOT IN (SELECT Id FROM Event.Booking)) + (SELECT COUNT(*) FROM Event.BookingDiscount WHERE BookingItemId NOT IN (SELECT Id FROM Event.BookingItem)) + (SELECT COUNT(*) FROM Event.Attendee WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.AttendeeAnswer WHERE AttendeeId NOT IN (SELECT Id FROM Event.Attendee)) + (SELECT COUNT(*) FROM Event.Ticket WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Discount WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.RegistrationQuestion WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.RegistrationSetting WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.EventImage WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.Speaker WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
        $left = Get-Scalar $cleanup
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'E5-198' 'Cleanup of files: the five fixture PNGs under Doc_BasePath (Events/Images, Logos, Speakers, Sponsors, Gallery) are deleted and the number of files in the folder is what it was before the run' '0 files of this run remain' "files now minus before = $filesLeft" ($filesLeft -eq 0)
    Add-Case 'E5-199' 'Cleanup: the test organisations, staff accounts, participants (own ids), their bookings, items, discounts, attendees, answers, notifications and codes, the events and every row they own are removed' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case; if ($ShowActual) { "           actual:   $($c.Actual)" } } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
"Base URL: $BaseUrl    Tag: $tag    Cases: $($results.Count)    Passed: $($results.Count - $failed - $na)    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }



