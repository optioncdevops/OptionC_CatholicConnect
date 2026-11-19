# End-to-end checks of Event phase 8 (Donations and In-kind Items, Event side: donations with a total, in-kind gift items with donor gifts, activate / deactivate;
# 16 endpoints in the Donation and InKindItem controllers) against the Event API running on the legacy database optionccom_ed (script 118_Event_Donation_LegacyED.sql over
# 104 to 116). The phase uses the Event service's OWN tables (owner decision 2026-11-17, decision P8-1): no Donor table is read or written. There is no scratch-database e2e
# script for phase 8: the cases are written from PHASE.md (P8-1 to P8-13), API-CONTRACT.md, the header and procedures of scripts 117 / 118, the controllers, services and
# validators of the Event API. Layout and helpers as e2e-phase7-ed.ps1.
# Usage (the Event API must be running with the phase 8 build; direct: https://localhost:5085, through the gateway: http://localhost:5080/event):
#   powershell -File e2e-phase8-ed.ps1 [-BaseUrl https://localhost:5085] [-ShowActual]   (-ShowActual prints the actual value of passing cases too)
# Database access: ConnectionStrings:ConnString from the environment or the Event API user-secrets (SQL login, Get-EventConnectionString.ps1; no longer in appsettings.Development.json); the password travels only in the SQLCMDPASSWORD environment
# variable of this process. Nothing secret is printed or written (no connection string, password, JWT key or token). DDL is never run: only SELECT, INSERT, DELETE of
# fixture rows and one UPDATE (the licence end date DMSEndDate of the script's own fixture organisation A; dbo.Organizations has no trigger). dbo.UserDetails is only
# INSERTed into and DELETEd from (its SSO triggers never fire on that). The module switches and the Completed status go through the Event API (EventSetting, Event).
# Fixtures: two fictional organisations "E2E Org P8 <tag> A/B", fictional staff accounts <tag>.*@e2e.catholicconnect.local, nine events ("E2EP8<tag> A" ...) inserted by SQL
# as script 107 defines dbo.Event, and rows inserted by SQL where the API cannot make the state (25 donations, 25 gifts of one item, 199 items). Everything is removed by this
# run's own ids / tag; no file is created (phase 8 has no upload).
# Transport: curl.exe (Windows PowerShell 5.1 stops connecting to the https dev server after the first 403).
# Rights on optionccom_ed: Read/Write (an active organiser, EMSRoleId 2) or Deny only. Read Only (AccessRight 2) does not exist there: those rows are 'N/A by design'.
param([string]$BaseUrl = 'https://localhost:5085', [switch]$ShowActual)

$ErrorActionPreference = 'Stop'
$runStart = Get-Date
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..\..')
$settings = Get-Content (Join-Path $repo 'Source\Backend\src\Services\Event\CatholicConnect.Event.API\appsettings.Development.json') -Raw | ConvertFrom-Json
. (Join-Path $PSScriptRoot '..\Get-EventConnectionString.ps1')
$DocBasePath = $settings.ApplicationFilePath.Doc_BasePath
$ExpenseDir = Join-Path $DocBasePath 'Events\Expenses'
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
function Cnt([string]$query) { return [int](Get-Scalar $query) }

#region Helpers
$results = New-Object System.Collections.Generic.List[object]
$script:caseNo = 0
function Add-Case([string]$case, [string]$expected, [string]$actual, [bool]$pass)
{
    $script:caseNo++
    $results.Add([pscustomobject]@{ Id = ('E8-{0:00}' -f $script:caseNo); Status = $(if ($pass) { 'Pass' } else { 'Fail' }); Case = $case; Expected = $expected; Actual = $actual })
}
function Add-NA([string]$case, [string]$reason)
{
    $script:caseNo++
    $results.Add([pscustomobject]@{ Id = ('E8-{0:00}' -f $script:caseNo); Status = 'N/A'; Case = $case; Expected = '-'; Actual = $reason })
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
function Api([string]$method, [string]$path, [string]$query, $body, [string]$token)
{
    $p = $path.Split('/')
    return Invoke-Api $method $p[0] $p[1] $query $body $token
}
function Invoke-Parallel($calls)
{
    $startTicks = [DateTime]::UtcNow.AddSeconds(4).Ticks
    $jobs = @(); $files = @()
    foreach ($c in $calls)
    {
        $in = [IO.Path]::GetTempFileName(); $files += $in
        [IO.File]::WriteAllText($in, ($c.Body | ConvertTo-Json -Compress -Depth 10), (New-Object Text.UTF8Encoding($false)))
        $uri = "$BaseUrl/api/v1/$($c.Path)"; if ($c.Query) { $uri = "${uri}?$($c.Query)" }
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
function New-ForgedToken([int]$userId, [string]$email, [int]$roleId, [int]$orgId, [string]$key = $settings.JWTSetting.SecurityKey, [int]$expireIn = 1800, [string]$alg = 'HS256')
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    return New-Jwt ([ordered]@{ UserId = "$userId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; RoleId = "$roleId"; DioceseId = '0'; ParishId = "$orgId"; nbf = $now - 60; iat = $now - 60; exp = $now + $expireIn; iss = $settings.JWTSetting.Issuer; aud = $settings.JWTSetting.Audience }) $key $alg
}
function New-ForgedParticipantToken([int]$participantId, [string]$email, [string]$key = $settings.JWTSetting.SecurityKey, [int]$expireIn = 1800, [string]$audience = ($settings.JWTSetting.Audience + '.Participant'), [string]$alg = 'HS256')
{
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    return New-Jwt ([ordered]@{ UserId = "$participantId"; UserName = $email; Email = $email; FirstName = 'E2E'; LastName = 'Forged'; nbf = $now - 60; iat = $now - 60; exp = $now + $expireIn; iss = $settings.JWTSetting.Issuer; aud = $audience }) $key $alg
}
function New-Password
{
    $letters = -join ((1..10) | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    return "E2e!$letters$(Get-Random -Minimum 100 -Maximum 999)Aa"
}

function S($r) { return "$($r.Status) $($r.Message)" }
# status and the exact message
function E($r, [int]$status, [string]$msg) { return ($r.Status -eq $status -and $r.Message -ceq $msg) }
# a 400 whose errors list holds the message
function V($r, [string]$msg) { return ($r.Status -eq 400 -and (@($r.Body.errors | ForEach-Object { $_.message }) -ccontains $msg)) }
function VS($r) { return "$($r.Status) [$((@($r.Body.errors | ForEach-Object { $_.message })) -join '; ')]" }
function Money($x) { return [Math]::Round([decimal]$x, 2) }
function Q([string]$s) { return $s.Replace("'", "''") }
function Esc([string]$s) { return [uri]::EscapeDataString($s) }
function Rep([string]$s, [int]$n) { return ($s * $n) }

# raw JSON bodies (so a number keeps the digits that are sent)
function DonationJson([string]$name, $pt, [string]$amount, $date)
{
    $d = if ($null -eq $date) { 'null' } else { "`"$date`"" }
    return "{""name"":$($name | ConvertTo-Json -Compress),""paymentTypeId"":$pt,""amount"":$amount,""donationDate"":$d}"
}
function ItemJson([string]$name, [string]$qty) { return "{""name"":$($name | ConvertTo-Json -Compress),""requiredQuantity"":$qty}" }
function GiftJson([string]$donor, $role, [string]$qty, $date)
{
    $r = if ($null -eq $role) { 'null' } else { ($role | ConvertTo-Json -Compress) }
    $d = if ($null -eq $date) { 'null' } else { "`"$date`"" }
    return "{""donorName"":$($donor | ConvertTo-Json -Compress),""donorRole"":$r,""quantity"":$qty,""giftDate"":$d}"
}
function Settings-Body([bool]$donation, [bool]$inKind) { return @{ checklistEnabled = $true; budgetEnabled = $true; donationEnabled = $donation; inKindGiftsEnabled = $inKind; registrationFormEnabled = $true; discountsEnabled = $true; sponsorsEnabled = $true; speakersEnabled = $true; photoGalleryEnabled = $true } }
function Rows([string]$sql) { return @(Invoke-Sql $sql | Where-Object { $_ -and "$_".Trim() }) }
#endregion

$tag = "$(Get-Random -Minimum 100000 -Maximum 999999)"
$prefix = "E2EP8$tag"
$domain = '@e2e.catholicconnect.local'
$passAdmin = New-Password; $passDeny = New-Password
$mail = @{ admin = "$tag.admin$domain"; adminB = "$tag.adminb$domain"; deny3 = "$tag.denythree$domain"; deny1 = "$tag.denyone$domain"; gone = "$tag.gone$domain" }
$orgSel = "SELECT OrganizationId FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P8 $tag %'"
$evSel = "SELECT Id FROM dbo.Event WHERE OrgId IN ($orgSel)"
$utcNow = (Get-Date).ToUniversalTime()
$d0 = $utcNow.ToString('yyyy-MM-dd'); $d1 = $utcNow.AddDays(1).ToString('yyyy-MM-dd'); $d2 = $utcNow.AddDays(2).ToString('yyyy-MM-dd'); $d4 = $utcNow.AddDays(4).ToString('yyyy-MM-dd')
$dm1 = $utcNow.AddDays(-1).ToString('yyyy-MM-dd'); $dm2 = $utcNow.AddDays(-2).ToString('yyyy-MM-dd'); $dm400 = $utcNow.AddDays(-400).ToString('yyyy-MM-dd'); $dFar = '2099-01-01'
$tokyo = [TimeZoneInfo]::FindSystemTimeZoneById('Tokyo Standard Time')
$tokyoToday = [TimeZoneInfo]::ConvertTimeFromUtc($utcNow, $tokyo)
$tk0 = $tokyoToday.ToString('yyyy-MM-dd'); $tk1 = $tokyoToday.AddDays(1).ToString('yyyy-MM-dd')
$orgA = 0; $orgB = 0

try
{
    #region Pre-flight (read only): every phase 8 object exists on optionccom_ed and is the ED version
    $missing = @(Invoke-Sql "SELECT n FROM (VALUES (N'Event.Donation'), (N'Event.InKindItem'), (N'Event.InKindGift'), (N'Event.usp_Donation_Manage'), (N'Event.usp_InKindItem_Manage'), (N'Event.EventSetting'), (N'Event.fn_EventIsCompleted'), (N'dbo.Roles'), (N'dbo.UserDetails'), (N'dbo.Event'), (N'dbo.usp_Password_Encrypt')) AS v(n) WHERE OBJECT_ID(n) IS NULL" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($missing.Count -gt 0) { throw "STOP: objects missing on $Database (script 118 not applied): $($missing -join ', ')" }
    $edVersion = Get-Scalar "SELECT CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Donation_Manage')) LIKE N'%e.OrgId = @ParishId%' AND OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_InKindItem_Manage')) LIKE N'%OrgId%' THEN 1 ELSE 0 END"
    if ($edVersion -ne '1') { throw 'STOP: the phase 8 procedures are not the optionccom_ed version (script 118).' }
    $apiUp = Invoke-Api 'GET' 'Donation' 'GetDonations' '' $null ''
    if ($apiUp.Status -ne 401) { throw "STOP: the API at $BaseUrl does not answer 401 to an anonymous call (got $($apiUp.Status))" }
    #endregion

    #region Setup: two organisations, accounts, lookup rows, events (SQL, as scripts 107 and 118 define the tables)
    $setup = @"
DECLARE @pm varbinary(512), @pd varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'$passAdmin', @PasswordEncrypted = @pm OUTPUT;
EXEC dbo.usp_Password_Encrypt @Password = N'$passDeny', @PasswordEncrypted = @pd OUTPUT;
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P8 $tag A', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @A int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Organizations (OrganizationName, IsEMSAccess, IsDMSAccess, DMSStartDate, DMSEndDate) VALUES ('E2E Org P8 $tag B', 1, 0, DATEADD(day, -1, CAST(GETDATE() AS date)), DATEADD(day, 30, CAST(GETDATE() AS date)));
DECLARE @B int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, IsEMSAccess, EMSRoleId, IsDeleted) VALUES
 (@A, 0, 'E2E', 'Manager',       '$($mail.admin)',  @pm, GETDATE(), 0, 1, 2, 0),
 (@B, 0, 'E2E', 'ManagerB',      '$($mail.adminB)', @pm, GETDATE(), 0, 1, 2, 0),
 (@A, 0, 'E2E', 'DenyRoleThree', '$($mail.deny3)',  @pd, GETDATE(), 0, 1, 3, 0),
 (@A, 0, 'E2E', 'DenyNoAccess',  '$($mail.deny1)',  @pd, GETDATE(), 0, 0, 1, 0),
 (@A, 0, 'E2E', 'Gone',          '$($mail.gone)',   @pm, GETDATE(), 0, 1, 2, 0);
INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedAt, SystemKey) VALUES
 (@A, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@A, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@A, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1),
 (@B, 1, N'E2E Location $tag', SYSUTCDATETIME(), NULL), (@B, 2, N'E2E Category $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Planned $tag', SYSUTCDATETIME(), NULL), (@B, 4, N'E2E Completed $tag', SYSUTCDATETIME(), 1);
DECLARE @MA int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.admin)'), @MB int = (SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail.adminB)');
DECLARE @LA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 1), @CA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 2), @PA int = (SELECT Id FROM Event.SupportData WHERE OrgId = @A AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @LB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 1), @CB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 2), @PB int = (SELECT Id FROM Event.SupportData WHERE OrgId = @B AND NodeId = 4 AND SystemKey IS NULL);
DECLARE @S datetime2(0) = CONVERT(datetime2(0), '$d2 10:00:00', 120), @E datetime2(0) = CONVERT(datetime2(0), '$d4 18:00:00', 120);
INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, CreatedBy, IsDeleted) VALUES
 (@A, '$prefix A', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix C', 'An e2e event.', 0, DATEADD(hour, -2, CAST(SYSUTCDATETIME() AS datetime2(0))), @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@B, '$prefix D', 'An e2e event.', 0, @S, @E, 'UTC', @LB, @CB, NULL, @PB, @MB, @MB, 0),
 (@A, '$prefix E', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix F', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix G', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix T', 'An e2e event.', 0, @S, @E, 'Tokyo Standard Time', @LA, @CA, NULL, @PA, @MA, @MA, 0),
 (@A, '$prefix X', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 1),
 (@A, '$prefix H', 'An e2e event.', 0, @S, @E, 'UTC', @LA, @CA, NULL, @PA, @MA, @MA, 0);
INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, IsVolunteerRequired, MaxVolunteers, Greeting1, Greeting2, OrganizerLogoFileName, CreatedBy)
SELECT Id, 25, N'e2e,p8', 1, 5, N'Welcome E2E', N'Thanks E2E', NULL, CoordinatorUserId FROM dbo.Event WHERE OrgId IN (@A, @B);
INSERT INTO Event.EventSetting (EventId) SELECT Id FROM dbo.Event WHERE OrgId IN (@A, @B);
SELECT CAST(@A AS varchar(12)) + '|' + CAST(@B AS varchar(12));
"@
    $ids = (Invoke-Sql $setup | Select-Object -Last 1).Split('|')
    $orgA = [int]$ids[0]; $orgB = [int]$ids[1]
    $uid = @{}; foreach ($k in $mail.Keys) { $uid[$k] = Cnt "SELECT UserId FROM dbo.UserDetails WHERE Email = '$($mail[$k])'" }
    $ev = @{}; foreach ($k in 'A', 'C', 'D', 'E', 'F', 'G', 'H', 'T', 'X') { $ev[$k] = Cnt "SELECT Id FROM dbo.Event WHERE Name = '$prefix $k'" }
    $catA = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 2 AND Name = N'E2E Category $tag'"
    $node4A = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 4 AND SystemKey IS NULL"
    $completedStatusId = Cnt "SELECT Id FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 4 AND SystemKey = 1"; $plannedStatusId = $node4A

    $adminToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } '').Data.token
    $adminBToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.adminB; password = $passAdmin } '').Data.token
    $goneToken = (Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } '').Data.token
    Add-Case 'Setup: staff sign-ins (organisers of A and B, the account to be deleted later), nine events (A main, C Completed, D of organisation B, E module switches, F 200 items, G bulk lists, T Tokyo time zone, H spare, X deleted), a category of node 2 (SQL)' 'three tokens, nine event ids' "admin=$([bool]$adminToken) adminB=$([bool]$adminBToken) gone=$([bool]$goneToken) org=$orgA,$orgB events=$(($ev.Values | Sort-Object) -join ',')" ($adminToken -and $adminBToken -and $goneToken -and $ev.X -gt 0 -and $ev.T -gt 0 -and $catA -gt 0 -and $completedStatusId -gt 0)
    #endregion

    $tables = "SELECT CAST(COUNT(*) AS varchar(10)) + '/' + ISNULL(CAST(CHECKSUM_AGG(CHECKSUM(*)) AS varchar(20)), '0')"
    function Snap { return (Get-Scalar "SELECT ($tables FROM Event.Donation WHERE EventId IN ($evSel)) + ' ' + ($tables FROM Event.InKindItem WHERE EventId IN ($evSel)) + ' ' + ($tables FROM Event.InKindGift WHERE EventId IN ($evSel))") }

    #region DONATIONS (event A): blank form, payment types, create, boundaries, never trust the client
    try
    {
        $blank = Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.A)&id=0" $null $adminToken
        $ptNames = @($blank.Data.paymentTypes | ForEach-Object { $_.name })
        $seeded = Cnt "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 6"
        Add-Case 'GetDonationById id=0 is the blank form: 200, no donation, the payment types of the organisation (node 6, the four defaults Cash, Cheque, Credit Card, Online seeded once by script 118), isCompleted false, isModuleEnabled true, a currency code, today (UTC date of the event) and the event name' '200; donation null; 4 types; flags; today' "$($blank.Status); donation=$($blank.Data.donation); types=$($ptNames -join ','); seededRows=$seeded; completed=$($blank.Data.isCompleted) enabled=$($blank.Data.isModuleEnabled) currency=$($blank.Data.currencyCode) today=$($blank.Data.today) event=$($blank.Data.eventName)" ($blank.Status -eq 200 -and $null -eq $blank.Data.donation -and $ptNames.Count -eq 4 -and $seeded -eq 4 -and $ptNames -contains 'Cash' -and $ptNames -contains 'Cheque' -and $ptNames -contains 'Credit Card' -and $ptNames -contains 'Online' -and $blank.Data.isCompleted -eq $false -and $blank.Data.isModuleEnabled -eq $true -and $blank.Data.currencyCode -and "$($blank.Data.today)".StartsWith($d0) -and $blank.Data.eventName -eq "$prefix A")
        $blank2 = Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.A)&id=0" $null $adminToken
        Add-Case 'The payment types are seeded once: a second blank-form read adds no payment type row' 'same 4 rows' "rows $(Cnt "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 6"), types $(@($blank2.Data.paymentTypes).Count)" ((Cnt "SELECT COUNT(*) FROM Event.SupportData WHERE OrgId = $orgA AND NodeId = 6") -eq 4 -and @($blank2.Data.paymentTypes).Count -eq 4)
        $ptCash = [int](@($blank.Data.paymentTypes | Where-Object { $_.name -eq 'Cash' })[0].id); $ptChq = [int](@($blank.Data.paymentTypes | Where-Object { $_.name -eq 'Cheque' })[0].id); $ptCard = [int](@($blank.Data.paymentTypes | Where-Object { $_.name -eq 'Credit Card' })[0].id)
        $blankB = Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.D)&id=0" $null $adminBToken
        $ptB = [int](@($blankB.Data.paymentTypes | Where-Object { $_.name -eq 'Cash' })[0].id)
        Add-Case 'The payment types of organisation B are its own rows (different ids, 4 seeded for B)' 'B has 4 types, ids differ from A' "B types=$(@($blankB.Data.paymentTypes).Count); cashA=$ptCash cashB=$ptB" (@($blankB.Data.paymentTypes).Count -eq 4 -and $ptB -gt 0 -and $ptB -ne $ptCash -and (@($blankB.Data.paymentTypes | ForEach-Object { $_.id }) -notcontains $ptCash))

        $dn1 = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson '  Mary Jones  ' $ptCash '25.50' $dm1) $adminToken
        $dn1Id = [int]$dn1.Data
        $row = Get-Scalar "SELECT Name + '|' + CAST(PaymentTypeId AS varchar(12)) + '|' + CAST(Amount AS varchar(20)) + '|' + CONVERT(varchar(10), DonationDate, 23) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) FROM Event.Donation WHERE Id = $dn1Id"
        Add-Case 'SaveDonation: 201 Saved Successfully. with the new id; the row holds the trimmed name, payment type, amount, donation date, CreatedBy = the signed-in user (from the token) and the event of the query' '201 Saved Successfully.; row' "$(S $dn1); $row" ($dn1.Status -eq 201 -and $dn1.Message -ceq 'Saved Successfully.' -and $dn1Id -gt 0 -and $row -eq "Mary Jones|$ptCash|25.50|$dm1|$($uid.admin)|$($ev.A)")
        $g1 = Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.A)&id=$dn1Id" $null $adminToken
        $dd = $g1.Data.donation
        Add-Case 'GetDonationById returns the donation with the payment type name and the payment types for the form (the type that the legacy page lost is saved and shown)' '200 row with Cash' "$($g1.Status) $($dd.name) type=$($dd.paymentTypeId)/$($dd.paymentTypeName) amount=$($dd.amount) date=$($dd.donationDate)" ($g1.Status -eq 200 -and $dd.name -ceq 'Mary Jones' -and $dd.paymentTypeId -eq $ptCash -and $dd.paymentTypeName -ceq 'Cash' -and (Money $dd.amount) -eq 25.50 -and "$($dd.donationDate)".StartsWith($dm1) -and @($g1.Data.paymentTypes).Count -eq 4)
        $nf = Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        Add-Case 'GetDonationById of an unknown donation is 404 No Record Found.' '404 No Record Found.' (S $nf) (E $nf 404 'No Record Found.')

        $n100 = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson (Rep 'n' 100) $ptCash '1' $dm1) $adminToken
        $n101 = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson (Rep 'n' 101) $ptCash '1' $dm1) $adminToken
        $n0 = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson '   ' $ptCash '1' $dm1) $adminToken
        $nm = 'Donor Name Is Required And Must Be At Most 100 Characters.'
        Add-Case 'Donor name boundary: 100 characters is 201; 101 characters and a blank name are 400 Donor Name Is Required And Must Be At Most 100 Characters.' '201; 400; 400' "$($n100.Status); $(VS $n101); $(VS $n0)" ($n100.Status -eq 201 -and (V $n101 $nm) -and (V $n0 $nm))

        $mn = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Min Amount' $ptCash '0.01' $dm1) $adminToken
        $mx = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Max Amount' $ptCash '99999999.99' $dm1) $adminToken
        $stored = Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Donation WHERE Id = $([int]$mx.Data)"
        $am = 'Amount Must Be Between 0.01 And 99,999,999.99.'
        $bad = foreach ($a in '0', '0.009', '-1', '100000000', '12.345', '99999999.991') { $r = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson "Bad $a" $ptCash $a $dm1) $adminToken; [pscustomobject]@{ a = $a; ok = (V $r $am) } }
        Add-Case 'Amount boundaries (0.01 to 99,999,999.99, two decimals; the legacy accepted digits only, so no cents): 0.01 and 99999999.99 are 201 and stored exactly; 0, 0.009, -1, 100000000, 12.345 and 99999999.991 are each 400 Amount Must Be Between 0.01 And 99,999,999.99.' '201 x2 stored; 400 x6' "$($mn.Status) $($mx.Status) stored=$stored; bad: $(($bad | ForEach-Object { "$($_.a)=$($_.ok)" }) -join ' ')" ($mn.Status -eq 201 -and $mx.Status -eq 201 -and $stored -eq '99999999.99' -and @($bad | Where-Object { -not $_.ok }).Count -eq 0)
        $dec = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Cents' $ptCard '1250.75' $dm1) $adminToken
        Add-Case 'An amount with cents (1250.75, impossible in the legacy digits-only field) is saved exactly' '201; 1250.75' "$($dec.Status) $(Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Donation WHERE Id = $([int]$dec.Data)")" ($dec.Status -eq 201 -and (Get-Scalar "SELECT CAST(Amount AS varchar(20)) FROM Event.Donation WHERE Id = $([int]$dec.Data)") -eq '1250.75')

        $p0 = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Pt0' 0 '1' $dm1) $adminToken
        $pB = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'PtOtherOrg' $ptB '1' $dm1) $adminToken
        $pN4 = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'PtWrongNode' $node4A '1' $dm1) $adminToken
        $pU = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'PtUnknown' 999999999 '1' $dm1) $adminToken
        $ptRows = Cnt "SELECT COUNT(*) FROM Event.Donation WHERE EventId = $($ev.A) AND Name IN ('Pt0','PtOtherOrg','PtWrongNode','PtUnknown')"
        Add-Case 'Payment type rules: 0 is 400 Payment Type Is Required.; a payment type of ANOTHER organisation, a row of another node (status) and an unknown id are 422 The Selected Payment Type Is Not Valid. (-2); nothing is written' '400; 422 x3; 0 rows' "$(VS $p0); $(S $pB); $(S $pN4); $(S $pU); rows=$ptRows" ((V $p0 'Payment Type Is Required.') -and (E $pB 422 'The Selected Payment Type Is Not Valid.') -and (E $pN4 422 'The Selected Payment Type Is Not Valid.') -and (E $pU 422 'The Selected Payment Type Is Not Valid.') -and $ptRows -eq 0)

        $dtm = 'Donation Date Is Required And Cannot Be In The Future.'
        $dToday = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Dated today' $ptCash '2' $d0) $adminToken
        $dOld = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Dated old' $ptCash '2' $dm400) $adminToken
        $dTom = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Dated tomorrow' $ptCash '2' $d1) $adminToken
        $dFut = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Dated far' $ptCash '2' $dFar) $adminToken
        Add-Case 'Donation date: today and a date 400 days ago are 201; tomorrow and 2099-01-01 are 422 Donation Date Is Required And Cannot Be In The Future. (-5); nothing is written for them' '201; 201; 422; 422' "$($dToday.Status); $($dOld.Status); $(S $dTom); $(S $dFut); rows=$(Cnt "SELECT COUNT(*) FROM Event.Donation WHERE EventId = $($ev.A) AND Name IN ('Dated tomorrow','Dated far')")" ($dToday.Status -eq 201 -and $dOld.Status -eq 201 -and (E $dTom 422 $dtm) -and (E $dFut 422 $dtm) -and (Cnt "SELECT COUNT(*) FROM Event.Donation WHERE EventId = $($ev.A) AND Name IN ('Dated tomorrow','Dated far')") -eq 0)
        $fmt = foreach ($f in '', '11/01/2026', '2026-13-01', '2026-02-30', 'not a date') { $r = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson "Fmt $f" $ptCash '2' $f) $adminToken; [pscustomobject]@{ f = $f; ok = (V $r $dtm) } }
        $fmtNull = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Fmt null' $ptCash '2' $null) $adminToken
        Add-Case 'Donation date format: an empty text, 11/01/2026 (the legacy text format), month 13, 30 February, and a word are each 400 Donation Date Is Required And Cannot Be In The Future.; null is 400 too (the field is required: ASP.NET says "The DonationDate field is required.")' '400 x6' "$(($fmt | ForEach-Object { "'$($_.f)'=$($_.ok)" }) -join ' ') null=$(VS $fmtNull)" (@($fmt | Where-Object { -not $_.ok }).Count -eq 0 -and $fmtNull.Status -eq 400)

        # the date is judged in the time zone of the event: event T is Tokyo (UTC+9)
        $tOk = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.T)" (DonationJson 'Tokyo today' $ptCash '3' $tk0) $adminToken
        $tNo = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.T)" (DonationJson 'Tokyo tomorrow' $ptCash '3' $tk1) $adminToken
        $tHdr = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.T)" $null $adminToken
        Add-Case 'The not-in-the-future rule uses the time zone of the event: on the Tokyo event the Tokyo date of today is 201 and the Tokyo date of tomorrow is 422; the list header "today" is the Tokyo date' "201; 422; today=$tk0" "$($tOk.Status); $(S $tNo); today=$($tHdr.Data.today)" ($tOk.Status -eq 201 -and (E $tNo 422 $dtm) -and "$($tHdr.Data.today)".StartsWith($tk0))

        $trust = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" "{""name"":""Trust"",""paymentTypeId"":$ptCash,""amount"":10,""donationDate"":""$dm1"",""parishId"":$orgB,""orgId"":$orgB,""createdBy"":999999,""eventId"":$($ev.D),""totalAmount"":5}" $adminToken
        $trustRow = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Donation WHERE Id = $([int]$trust.Data)"
        Add-Case 'The client cannot set the parish, the audit user, the event or a total: a body with parishId, orgId, createdBy, eventId and totalAmount is accepted (201) and the row belongs to the query event with CreatedBy = the token user' '201; EventId = A, CreatedBy = admin' "$($trust.Status) $trustRow" ($trust.Status -eq 201 -and $trustRow -eq "$($ev.A)|$($uid.admin)")
        $emptyBody = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" '{}' $adminToken
        Add-Case 'An empty JSON body is 400 (name, payment type, amount and date are required) and writes nothing' '400' (VS $emptyBody) ($emptyBody.Status -eq 400)
        $noEvent = Api 'POST' 'Donation/SaveDonation' '' (DonationJson 'No event' $ptCash '1' $dm1) $adminToken
        Add-Case 'SaveDonation without the eventId query value is not a write: the event 0 is 404 No Record Found. and nothing is written' '404' (S $noEvent) (E $noEvent 404 'No Record Found.')
    }
    catch { Add-Case 'Donations: create and boundaries (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region DONATIONS: update and delete
    try
    {
        $u1 = Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.A)&id=$dn1Id" (DonationJson 'Mary J Jones' $ptChq '30.00' $dm2) $adminToken
        $urow = Get-Scalar "SELECT Name + '|' + CAST(PaymentTypeId AS varchar(12)) + '|' + CAST(Amount AS varchar(20)) + '|' + CONVERT(varchar(10), DonationDate, 23) + '|' + CAST(UpdatedBy AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.Donation WHERE Id = $dn1Id"
        Add-Case 'UpdateDonation: 200 Updated Successfully.; the row holds the new name, type, amount, date, UpdatedBy = the token user and CreatedBy unchanged' '200 Updated Successfully.; row' "$(S $u1); $urow" ($u1.Status -eq 200 -and $u1.Message -ceq 'Updated Successfully.' -and $urow -eq "Mary J Jones|$ptChq|30.00|$dm2|$($uid.admin)|$($uid.admin)")
        $before = Get-Scalar "SELECT Name + '|' + CAST(Amount AS varchar(20)) FROM Event.Donation WHERE Id = $dn1Id"
        $uNf = Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.A)&id=999999999" (DonationJson 'X' $ptCash '1' $dm1) $adminToken
        $uPt = Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.A)&id=$dn1Id" (DonationJson 'Changed' $ptB '1' $dm1) $adminToken
        $uDt = Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.A)&id=$dn1Id" (DonationJson 'Changed' $ptCash '1' $d1) $adminToken
        $uInv = Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.A)&id=$dn1Id" (DonationJson '' $ptCash '0' 'x') $adminToken
        $uOther = Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.E)&id=$dn1Id" (DonationJson 'Moved' $ptCash '1' $dm1) $adminToken
        Add-Case 'UpdateDonation refusals: an unknown id 404; a payment type of another organisation 422; a future date 422; an invalid body 400; the id of a donation of ANOTHER event 404 (a donation cannot be moved or edited through another event); the row is unchanged by all of them' '404; 422; 422; 400; 404; unchanged' "$(S $uNf); $(S $uPt); $(S $uDt); $(VS $uInv); $(S $uOther); row=$(Get-Scalar "SELECT Name + '|' + CAST(Amount AS varchar(20)) FROM Event.Donation WHERE Id = $dn1Id")" ((E $uNf 404 'No Record Found.') -and (E $uPt 422 'The Selected Payment Type Is Not Valid.') -and (E $uDt 422 'Donation Date Is Required And Cannot Be In The Future.') -and $uInv.Status -eq 400 -and (E $uOther 404 'No Record Found.') -and (Get-Scalar "SELECT Name + '|' + CAST(Amount AS varchar(20)) FROM Event.Donation WHERE Id = $dn1Id") -eq $before)
        $totalSql = Get-Scalar "SELECT CAST(ISNULL(SUM(Amount), 0) AS varchar(30)) FROM Event.Donation WHERE EventId = $($ev.A)"
        $list0 = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)&pageSize=100" $null $adminToken
        Add-Case 'The list header carries the total amount of every donation of the event (equal to the SQL sum), the event, the flags, the currency and today; every row carries the payment type name' 'totalAmount = SQL sum' "$($list0.Status); header total=$($list0.Data.totalAmount) sql=$totalSql; count=$($list0.Data.totalCount); event=$($list0.Data.eventName) currency=$($list0.Data.currencyCode) enabled=$($list0.Data.isModuleEnabled) completed=$($list0.Data.isCompleted); typeNames=$((@($list0.Data.items | ForEach-Object { $_.paymentTypeName } | Sort-Object -Unique)) -join ',')" ($list0.Status -eq 200 -and (Money $list0.Data.totalAmount) -eq (Money $totalSql) -and $list0.Data.totalCount -eq (Cnt "SELECT COUNT(*) FROM Event.Donation WHERE EventId = $($ev.A)") -and $list0.Data.eventName -eq "$prefix A" -and $list0.Data.currencyCode -and $list0.Data.isModuleEnabled -eq $true -and $list0.Data.isCompleted -eq $false -and @($list0.Data.items | Where-Object { -not $_.paymentTypeName }).Count -eq 0)

        $x1 = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'To Delete' $ptCash '7' $dm1) $adminToken; $x1Id = [int]$x1.Data
        $delOther = Api 'DELETE' 'Donation/DeleteDonation' "eventId=$($ev.E)&id=$x1Id" $null $adminToken
        $del1 = Api 'DELETE' 'Donation/DeleteDonation' "eventId=$($ev.A)&id=$x1Id" $null $adminToken
        $del2 = Api 'DELETE' 'Donation/DeleteDonation' "eventId=$($ev.A)&id=$x1Id" $null $adminToken
        Add-Case 'DeleteDonation: through another event 404 and the row stays; 200 Deleted Successfully. removes it; a second delete is 404 No Record Found.' '404; 200; 404; 0 rows' "$(S $delOther); $(S $del1); $(S $del2); rows=$(Cnt "SELECT COUNT(*) FROM Event.Donation WHERE Id = $x1Id")" ((E $delOther 404 'No Record Found.') -and (E $del1 200 'Deleted Successfully.') -and (E $del2 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.Donation WHERE Id = $x1Id") -eq 0)
        $afterDel = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)&pageSize=100" $null $adminToken
        Add-Case 'After the delete the header total no longer counts the deleted donation: a 7.00 donation was added and deleted, so the total is the one read before it' 'total unchanged' "before=$($list0.Data.totalAmount) after=$($afterDel.Data.totalAmount)" ((Money $afterDel.Data.totalAmount) -eq (Money $list0.Data.totalAmount))
    }
    catch { Add-Case 'Donations: update and delete (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region DONATIONS: sort, paging, search in SQL (event G with 25 donations by SQL)
    try
    {
        Invoke-Sql "INSERT INTO Event.Donation (EventId, Name, PaymentTypeId, Amount, DonationDate, CreatedBy) SELECT $($ev.G), CONCAT(N'Donor ', RIGHT(CONCAT(N'00', n), 2)), CASE WHEN n % 2 = 0 THEN $ptChq ELSE $ptCash END, n * 10 + 0.5, DATEADD(day, -n, CAST(SYSUTCDATETIME() AS date)), $($uid.admin) FROM (SELECT TOP (25) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS n FROM sys.all_objects) x;" | Out-Null
        function Names($r) { return @($r.Data.items | ForEach-Object { $_.name }) }
        $q = "eventId=$($ev.G)"
        $l1 = Api 'GET' 'Donation/GetDonations' "$q&pageNumber=1&pageSize=10" $null $adminToken
        $l3 = Api 'GET' 'Donation/GetDonations' "$q&pageNumber=3&pageSize=10" $null $adminToken
        $l4 = Api 'GET' 'Donation/GetDonations' "$q&pageNumber=4&pageSize=10" $null $adminToken
        Add-Case 'Paging in SQL on 25 donations: page 1 holds 10 rows (the default sort is the date, newest first: Donor 01 to Donor 10), page 3 holds the last 5 (Donor 21 to Donor 25), page 4 is empty; every page says totalCount 25, totalPages 3 and its own pageNumber and pageSize; the header total (3262.50) is the same on every page' '10 / 5 / 0 rows; 25; 3 pages; 3262.50' "p1=$((Names $l1) -join ',') count=$($l1.Data.totalCount) pages=$($l1.Data.totalPages); p3=$((Names $l3) -join ','); p4=$(@($l4.Data.items).Count) count=$($l4.Data.totalCount); totals $($l1.Data.totalAmount)/$($l3.Data.totalAmount)/$($l4.Data.totalAmount)" ((Names $l1) -join ',' -ceq 'Donor 01,Donor 02,Donor 03,Donor 04,Donor 05,Donor 06,Donor 07,Donor 08,Donor 09,Donor 10' -and (Names $l3) -join ',' -ceq 'Donor 21,Donor 22,Donor 23,Donor 24,Donor 25' -and @($l4.Data.items).Count -eq 0 -and $l1.Data.totalCount -eq 25 -and $l4.Data.totalCount -eq 25 -and $l1.Data.totalPages -eq 3 -and $l3.Data.pageNumber -eq 3 -and $l1.Data.pageSize -eq 10 -and (Money $l1.Data.totalAmount) -eq 3262.50 -and (Money $l3.Data.totalAmount) -eq 3262.50 -and (Money $l4.Data.totalAmount) -eq 3262.50)
        $sorts = [ordered]@{
            'date ascending'   = @('sortBy=date&sortDescending=false', 'Donor 25')
            'date descending'  = @('sortBy=date&sortDescending=true', 'Donor 01')
            'name ascending'   = @('sortBy=name&sortDescending=false', 'Donor 01')
            'name descending'  = @('sortBy=name&sortDescending=true', 'Donor 25')
            'amount ascending' = @('sortBy=amount&sortDescending=false', 'Donor 01')
            'amount descending' = @('sortBy=amount&sortDescending=true', 'Donor 25')
            'unknown column (default)' = @('sortBy=bogus&sortDescending=false', 'Donor 01')
            'no sort (default)' = @('', 'Donor 01')
        }
        $sres = foreach ($k in $sorts.Keys) { $r = Api 'GET' 'Donation/GetDonations' "$q&pageSize=5&$($sorts[$k][0])" $null $adminToken; [pscustomobject]@{ k = $k; first = (Names $r)[0]; ok = ($r.Status -eq 200 -and (Names $r)[0] -ceq $sorts[$k][1]) } }
        Add-Case 'Sorting in SQL (whitelist, ascending and descending): date, name and amount give the expected first row; an unknown column and no sort fall back to the date, newest first' '8 sorts as expected' (($sres | ForEach-Object { "$($_.k)=$($_.first)" }) -join '; ') (@($sres | Where-Object { -not $_.ok }).Count -eq 0)
        $s1 = Api 'GET' 'Donation/GetDonations' "$q&search=$(Esc 'donor 2')&pageSize=100" $null $adminToken
        $s2 = Api 'GET' 'Donation/GetDonations' "$q&search=onor&pageSize=100" $null $adminToken
        $s3 = Api 'GET' 'Donation/GetDonations' "$q&search=&pageSize=100" $null $adminToken
        $s4 = Api 'GET' 'Donation/GetDonations' "$q&search=$(Esc "'; DROP TABLE Event.Donation;--")&pageSize=100" $null $adminToken
        $s5 = Api 'GET' 'Donation/GetDonations' "$q&search=$(Esc 'Donor 2')&sortBy=amount&sortDescending=true&pageSize=2&pageNumber=2" $null $adminToken
        Add-Case 'Search is a case-insensitive PREFIX of the donor name in SQL: "donor 2" finds Donor 20 to 25 (6 rows, count 6), "onor" (not a prefix) finds none, an empty search finds all 25, a SQL-injection text is a plain search that finds nothing and drops nothing, and search + sort + page combine (page 2 of size 2 by amount descending of the six: Donor 23 and Donor 22)' '6; 0; 25; 0 and table exists; Donor 23,Donor 22' "$($s1.Data.totalCount) [$((Names $s1) -join ',')]; $($s2.Data.totalCount); $($s3.Data.totalCount); injection $($s4.Status)/$($s4.Data.totalCount) table=$(Cnt "SELECT COUNT(*) FROM sys.tables WHERE name = 'Donation' AND schema_id = SCHEMA_ID('Event')"); combined=[$((Names $s5) -join ',')] count=$($s5.Data.totalCount)" ($s1.Data.totalCount -eq 6 -and @($s1.Data.items).Count -eq 6 -and $s2.Data.totalCount -eq 0 -and $s3.Data.totalCount -eq 25 -and $s4.Status -eq 200 -and $s4.Data.totalCount -eq 0 -and (Cnt "SELECT COUNT(*) FROM sys.tables WHERE name = 'Donation' AND schema_id = SCHEMA_ID('Event')") -eq 1 -and ((Names $s5) -join ',') -ceq 'Donor 23,Donor 22' -and $s5.Data.totalCount -eq 6)
        $v1 = Api 'GET' 'Donation/GetDonations' "$q&pageSize=0" $null $adminToken
        $v2 = Api 'GET' 'Donation/GetDonations' "$q&pageSize=101" $null $adminToken
        $v3 = Api 'GET' 'Donation/GetDonations' "$q&pageNumber=0" $null $adminToken
        $v4 = Api 'GET' 'Donation/GetDonations' "$q&sortBy=$(Esc 'name; DROP')" $null $adminToken
        $v5 = Api 'GET' 'Donation/GetDonations' "$q&search=$(Rep 'x' 101)" $null $adminToken
        $v6 = Api 'GET' 'Donation/GetDonations' 'eventId=0' $null $adminToken
        $v7 = Api 'GET' 'Donation/GetDonations' "$q&pageSize=100" $null $adminToken
        Add-Case 'List query validation: page size 0 and 101, page number 0, a sort column with a space and a semicolon, a search of 101 characters and event 0 are each 400; page size 100 (the maximum) is 200' '400 x6; 200' "$($v1.Status) $($v2.Status) $($v3.Status) $($v4.Status) $($v5.Status) $($v6.Status); max=$($v7.Status)" ($v1.Status -eq 400 -and $v2.Status -eq 400 -and $v3.Status -eq 400 -and $v4.Status -eq 400 -and $v5.Status -eq 400 -and $v6.Status -eq 400 -and $v7.Status -eq 200)
        $lA = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)&pageSize=100&search=Mary" $null $adminToken
        Add-Case 'The list of event A does not show the donations of event G (rows are per event): search "Mary" finds only the donation of event A; the donations of the two events have different totals' '1 row Mary J Jones in A' "A: $((Names $lA) -join ',') count=$($lA.Data.totalCount)" ($lA.Data.totalCount -eq 1 -and @(Names $lA)[0] -ceq 'Mary J Jones')
    }
    catch { Add-Case 'Donations: sort and paging (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region IN-KIND ITEMS (event A): create, duplicates, boundaries, never trust the client, item form, update
    try
    {
        $i1 = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson '  Folding Chairs ' '50') $adminToken
        $i1Id = [int]$i1.Data
        $irow = Get-Scalar "SELECT Name + '|' + CAST(RequiredQuantity AS varchar(12)) + '|' + CAST(IsActive AS varchar(2)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) FROM Event.InKindItem WHERE Id = $i1Id"
        Add-Case 'SaveInKindItem: 201 Saved Successfully. with the new id; the row holds the trimmed name, the required quantity, IsActive = 1 (a new item is active), CreatedBy = the token user and the event of the query' '201 Saved Successfully.; row' "$(S $i1); $irow" ($i1.Status -eq 201 -and $i1.Message -ceq 'Saved Successfully.' -and $i1Id -gt 0 -and $irow -eq "Folding Chairs|50|1|$($uid.admin)|$($ev.A)")
        $ig = Api 'GET' 'InKindItem/GetInKindItemById' "eventId=$($ev.A)&id=$i1Id" $null $adminToken
        $it = $ig.Data.item
        Add-Case 'GetInKindItemById returns the item with the computed quantities (received 0, gift count 0), the flags and the event name' '200 row' "$($ig.Status) $($it.name) req=$($it.requiredQuantity) recv=$($it.receivedQuantity) gifts=$($it.giftCount) active=$($it.isActive); completed=$($ig.Data.isCompleted) enabled=$($ig.Data.isModuleEnabled) event=$($ig.Data.eventName)" ($ig.Status -eq 200 -and $it.name -ceq 'Folding Chairs' -and $it.requiredQuantity -eq 50 -and $it.receivedQuantity -eq 0 -and $it.giftCount -eq 0 -and $it.isActive -eq $true -and $ig.Data.isCompleted -eq $false -and $ig.Data.isModuleEnabled -eq $true -and $ig.Data.eventName -eq "$prefix A")
        $i0 = Api 'GET' 'InKindItem/GetInKindItemById' "eventId=$($ev.A)&id=0" $null $adminToken
        $iNf = Api 'GET' 'InKindItem/GetInKindItemById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        Add-Case 'GetInKindItemById of id 0 and of an unknown item are 404 No Record Found. (there is no blank form for an item)' '404; 404' "$(S $i0) | $(S $iNf)" ((E $i0 404 'No Record Found.') -and (E $iNf 404 'No Record Found.'))

        $d1r = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson 'Folding Chairs' '1') $adminToken
        $d2r = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson 'FOLDING CHAIRS' '1') $adminToken
        $d3r = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson '  Folding Chairs  ' '1') $adminToken
        $dRows = Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE EventId = $($ev.A) AND Name = 'Folding Chairs'"
        $oth = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.E)" (ItemJson 'Folding Chairs' '1') $adminToken
        $dm = 'An Item With This Name Already Exists For This Event.'
        Add-Case 'Duplicate item name in the event (exact, other letter case, padded with spaces) is 409 An Item With This Name Already Exists For This Event. and writes nothing; the same name in another event is allowed (201)' '409 x3, 1 row; other event 201' "$(S $d1r) | $(S $d2r) | $(S $d3r); rows=$dRows; other event $($oth.Status)" ((E $d1r 409 $dm) -and (E $d2r 409 $dm) -and (E $d3r 409 $dm) -and $dRows -eq 1 -and $oth.Status -eq 201)

        $n50 = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson (Rep 'n' 50) '0') $adminToken
        $n51 = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson (Rep 'n' 51) '0') $adminToken
        $nb = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson '   ' '0') $adminToken
        $nm = 'Item Name Is Required And Must Be At Most 50 Characters.'
        Add-Case 'Item name boundary: 50 characters is 201 (a required quantity of 0 is allowed: no fixed target); 51 characters and a blank name are 400 Item Name Is Required And Must Be At Most 50 Characters.' '201; 400; 400' "$($n50.Status); $(VS $n51); $(VS $nb)" ($n50.Status -eq 201 -and (V $n51 $nm) -and (V $nb $nm))
        $q0 = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson 'Qty zero' '0') $adminToken
        $q99 = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson 'Qty max' '99999') $adminToken
        $qm = 'Required Quantity Must Be A Whole Number Between 0 And 99,999.'
        $qbad = foreach ($a in '-1', '100000') { $r = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson "Qty $a" $a) $adminToken; [pscustomobject]@{ a = $a; ok = (V $r $qm) } }
        $qdec = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson 'Qty decimal' '1.5') $adminToken
        Add-Case 'Required quantity boundary (0 to 99,999, whole numbers): 0 and 99999 are 201 and stored; -1 and 100000 are 400 Required Quantity Must Be A Whole Number Between 0 And 99,999.; 1.5 is 400' '201 x2; 400 x3' "$($q0.Status) $($q99.Status) stored=$(Get-Scalar "SELECT CAST(RequiredQuantity AS varchar(12)) FROM Event.InKindItem WHERE Id = $([int]$q99.Data)"); bad: $(($qbad | ForEach-Object { "$($_.a)=$($_.ok)" }) -join ' ') decimal=$($qdec.Status)" ($q0.Status -eq 201 -and $q99.Status -eq 201 -and (Get-Scalar "SELECT CAST(RequiredQuantity AS varchar(12)) FROM Event.InKindItem WHERE Id = $([int]$q99.Data)") -eq '99999' -and @($qbad | Where-Object { -not $_.ok }).Count -eq 0 -and $qdec.Status -eq 400)
        $trust = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" "{""name"":""Trust item"",""requiredQuantity"":5,""isActive"":false,""receivedQuantity"":77,""giftCount"":9,""parishId"":$orgB,""createdBy"":999999,""eventId"":$($ev.D)}" $adminToken
        $trustRow = Get-Scalar "SELECT CAST(EventId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(IsActive AS varchar(2)) FROM Event.InKindItem WHERE Id = $([int]$trust.Data)"
        Add-Case 'The client cannot set the active flag, a received quantity, the parish, the audit user or the event: such a body is accepted (201) and the item belongs to the query event, is active, and CreatedBy is the token user' '201; EventId = A, CreatedBy = admin, active' "$($trust.Status) $trustRow" ($trust.Status -eq 201 -and $trustRow -eq "$($ev.A)|$($uid.admin)|1")
        $emptyBody = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" '{}' $adminToken
        Add-Case 'An empty JSON body for an item is 400 and writes nothing' '400' (VS $emptyBody) ($emptyBody.Status -eq 400)

        $up1 = Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.A)&id=$i1Id" (ItemJson 'Folding Chairs XL' '60') $adminToken
        $urow = Get-Scalar "SELECT Name + '|' + CAST(RequiredQuantity AS varchar(12)) + '|' + CAST(UpdatedBy AS varchar(12)) + '|' + CAST(IsActive AS varchar(2)) FROM Event.InKindItem WHERE Id = $i1Id"
        $upSame = Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.A)&id=$i1Id" (ItemJson 'FOLDING CHAIRS XL' '61') $adminToken
        $upDup = Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.A)&id=$([int]$n50.Data)" (ItemJson 'folding chairs xl' '1') $adminToken
        $upNf = Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.A)&id=999999999" (ItemJson 'Nothing' '1') $adminToken
        $upOther = Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.E)&id=$i1Id" (ItemJson 'Moved' '1') $adminToken
        $upInv = Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.A)&id=$i1Id" (ItemJson '' '-4') $adminToken
        Add-Case 'UpdateInKindItem: 200 Updated Successfully. (name, quantity, UpdatedBy; the active flag is unchanged); the same item may change the letter case of its own name (200); a name used by ANOTHER item is 409; an unknown id 404; the id of an item of ANOTHER event 404; an invalid body 400' '200; 200; 409; 404; 404; 400' "$(S $up1); row=$urow; $(S $upSame); $(S $upDup); $(S $upNf); $(S $upOther); $(VS $upInv)" ((E $up1 200 'Updated Successfully.') -and $urow -eq "Folding Chairs XL|60|$($uid.admin)|1" -and $upSame.Status -eq 200 -and (E $upDup 409 $dm) -and (E $upNf 404 'No Record Found.') -and (E $upOther 404 'No Record Found.') -and $upInv.Status -eq 400)
    }
    catch { Add-Case 'In-kind items: create and update (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region IN-KIND GIFTS (donor gifts of an item): create, boundaries, totals, update, delete
    try
    {
        $gm = 'Gift Date Is Required And Cannot Be In The Future.'
        $g1 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson ' Ann Lee ' ' Parishioner ' '10' $dm2) $adminToken
        $g1Id = [int]$g1.Data
        $grow = Get-Scalar "SELECT DonorName + '|' + ISNULL(DonorRole, 'NULL') + '|' + CAST(Quantity AS varchar(12)) + '|' + CONVERT(varchar(10), GiftDate, 23) + '|' + CAST(CreatedBy AS varchar(12)) + '|' + CAST(ItemId AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) FROM Event.InKindGift WHERE Id = $g1Id"
        Add-Case 'SaveInKindGift: 201 Saved Successfully. with the new id; the row holds the trimmed donor name and role, the quantity, the gift date, CreatedBy = the token user, the item and the event' '201 Saved Successfully.; row' "$(S $g1); $grow" ($g1.Status -eq 201 -and $g1.Message -ceq 'Saved Successfully.' -and $g1Id -gt 0 -and $grow -eq "Ann Lee|Parishioner|10|$dm2|$($uid.admin)|$i1Id|$($ev.A)")
        $g2 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Bob Ray' '   ' '25' $d0) $adminToken
        $g3 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Cy Day' $null '1' $dm400) $adminToken
        $roles = Get-Scalar "SELECT ISNULL(DonorRole, 'NULL') FROM Event.InKindGift WHERE Id = $([int]$g2.Data)"
        Add-Case 'A gift dated today and one dated 400 days ago are 201; a blank role is stored as NULL' '201; 201; NULL' "$($g2.Status); $($g3.Status); role=$roles" ($g2.Status -eq 201 -and $g3.Status -eq 201 -and $roles -eq 'NULL')
        $l = Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.A)" $null $adminToken
        $row1 = @($l.Data.items | Where-Object { $_.id -eq $i1Id })[0]
        Add-Case 'The item list computes the received quantity (10 + 25 + 1 = 36) and the gift count (3) from the gifts; the header counts the items and totals the received quantity of the event; the list is by name' '36 / 3; header counts' "item recv=$($row1.receivedQuantity) gifts=$($row1.giftCount) req=$($row1.requiredQuantity); itemCount=$($l.Data.itemCount) totalReceived=$($l.Data.totalReceived); names=$((@($l.Data.items | ForEach-Object { $_.name })) -join ',')" ($l.Status -eq 200 -and $row1.receivedQuantity -eq 36 -and $row1.giftCount -eq 3 -and $l.Data.itemCount -eq @($l.Data.items).Count -and $l.Data.totalReceived -eq 36 -and (@($l.Data.items | ForEach-Object { $_.name }) -join '|') -ceq ((@($l.Data.items | ForEach-Object { $_.name }) | Sort-Object { $_.ToLowerInvariant() }) -join '|'))

        $dn = 'Donor Name Is Required And Must Be At Most 100 Characters.'
        $dn100 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson (Rep 'd' 100) $null '1' $dm1) $adminToken
        $dn101 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson (Rep 'd' 101) $null '1' $dm1) $adminToken
        $dnb = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson '  ' $null '1' $dm1) $adminToken
        $r50 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Role50' (Rep 'r' 50) '1' $dm1) $adminToken
        $r51 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Role51' (Rep 'r' 51) '1' $dm1) $adminToken
        Add-Case 'Donor name and role boundaries: a 100-character donor and a 50-character role are 201; a 101-character donor and a blank donor are 400 Donor Name Is Required And Must Be At Most 100 Characters.; a 51-character role is 400 Role Must Be At Most 50 Characters.' '201; 400; 400; 201; 400' "$($dn100.Status); $(VS $dn101); $(VS $dnb); $($r50.Status); $(VS $r51)" ($dn100.Status -eq 201 -and (V $dn101 $dn) -and (V $dnb $dn) -and $r50.Status -eq 201 -and (V $r51 'Role Must Be At Most 50 Characters.'))
        $qm = 'Quantity Must Be A Whole Number Between 1 And 99,999.'
        $qok = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Qty max' $null '99999' $dm1) $adminToken
        $qbad = foreach ($a in '0', '-1', '100000') { $r = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson "Qty $a" $null $a $dm1) $adminToken; [pscustomobject]@{ a = $a; ok = (V $r $qm) } }
        $qdec = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Qty decimal' $null '2.5' $dm1) $adminToken
        Add-Case 'Gift quantity boundary (1 to 99,999, whole numbers): 99999 is 201 (the received total is a 64-bit sum); 0, -1 and 100000 are 400 Quantity Must Be A Whole Number Between 1 And 99,999.; 2.5 is 400' '201; 400 x3; 400' "$($qok.Status); $(($qbad | ForEach-Object { "$($_.a)=$($_.ok)" }) -join ' '); decimal=$($qdec.Status)" ($qok.Status -eq 201 -and @($qbad | Where-Object { -not $_.ok }).Count -eq 0 -and $qdec.Status -eq 400)
        $fmt = foreach ($f in '', '11/01/2026', '2026-13-01') { $r = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson "Fmt$f" $null '1' $f) $adminToken; [pscustomobject]@{ f = $f; ok = (V $r $gm) } }
        $gTom = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Future' $null '1' $d1) $adminToken
        $gFar = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Far' $null '1' $dFar) $adminToken
        $tItem = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.T)" (ItemJson 'Tokyo item' '5') $adminToken
        $tOk = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.T)&itemId=$([int]$tItem.Data)" (GiftJson 'Tokyo today' $null '1' $tk0) $adminToken
        $tNo = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.T)&itemId=$([int]$tItem.Data)" (GiftJson 'Tokyo tomorrow' $null '1' $tk1) $adminToken
        Add-Case 'Gift date: an empty text, 11/01/2026 and month 13 are 400 Gift Date Is Required And Cannot Be In The Future.; tomorrow and 2099-01-01 are 422 with the same text and write nothing; on the Tokyo event the Tokyo date of today is 201 and the Tokyo date of tomorrow is 422 (the event time zone decides)' '400 x3; 422 x2; 201; 422' "$(($fmt | ForEach-Object { "'$($_.f)'=$($_.ok)" }) -join ' '); $(S $gTom) | $(S $gFar); tokyo $($tOk.Status) | $(S $tNo)" (@($fmt | Where-Object { -not $_.ok }).Count -eq 0 -and (E $gTom 422 $gm) -and (E $gFar 422 $gm) -and (Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE EventId = $($ev.A) AND DonorName IN ('Future','Far')") -eq 0 -and $tOk.Status -eq 201 -and (E $tNo 422 $gm))
        $gOtherEv = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.E)&itemId=$i1Id" (GiftJson 'Wrong event' $null '1' $dm1) $adminToken
        $gNoItem = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=999999999" (GiftJson 'No item' $null '1' $dm1) $adminToken
        $gItem0 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=0" (GiftJson 'Item zero' $null '1' $dm1) $adminToken
        Add-Case 'A gift cannot be added to an item through another event (404) or to an unknown item (404, item 0 is 404): nothing is written' '404; 404; 404' "$(S $gOtherEv) | $(S $gNoItem) | $(S $gItem0); rows=$(Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE DonorName IN ('Wrong event','No item','Item zero')")" ((E $gOtherEv 404 'No Record Found.') -and (E $gNoItem 404 'No Record Found.') -and (E $gItem0 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE DonorName IN ('Wrong event','No item','Item zero')") -eq 0)
        $trust = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" "{""donorName"":""Trust gift"",""donorRole"":null,""quantity"":2,""giftDate"":""$dm1"",""itemId"":999,""eventId"":$($ev.D),""createdBy"":999999,""parishId"":$orgB}" $adminToken
        $trustRow = Get-Scalar "SELECT CAST(ItemId AS varchar(12)) + '|' + CAST(EventId AS varchar(12)) + '|' + CAST(CreatedBy AS varchar(12)) FROM Event.InKindGift WHERE Id = $([int]$trust.Data)"
        Add-Case 'The client cannot set the item, the event, the audit user or the parish of a gift in the body: the gift belongs to the query item and event and CreatedBy is the token user' "201; $i1Id|$($ev.A)|$($uid.admin)" "$($trust.Status) $trustRow" ($trust.Status -eq 201 -and $trustRow -eq "$i1Id|$($ev.A)|$($uid.admin)")

        $gg = Api 'GET' 'InKindItem/GetInKindGiftById' "eventId=$($ev.A)&id=$g1Id" $null $adminToken
        $ggNf = Api 'GET' 'InKindItem/GetInKindGiftById' "eventId=$($ev.A)&id=999999999" $null $adminToken
        $ggOther = Api 'GET' 'InKindItem/GetInKindGiftById' "eventId=$($ev.E)&id=$g1Id" $null $adminToken
        Add-Case 'GetInKindGiftById returns the gift (200); an unknown id and the id of a gift of ANOTHER event are 404 No Record Found.' '200 row; 404; 404' "$($gg.Status) $($gg.Data.donorName)/$($gg.Data.donorRole)/$($gg.Data.quantity)/$($gg.Data.giftDate)/item $($gg.Data.itemId); $(S $ggNf); $(S $ggOther)" ($gg.Status -eq 200 -and $gg.Data.donorName -ceq 'Ann Lee' -and $gg.Data.donorRole -ceq 'Parishioner' -and $gg.Data.quantity -eq 10 -and $gg.Data.itemId -eq $i1Id -and (E $ggNf 404 'No Record Found.') -and (E $ggOther 404 'No Record Found.'))

        $ug = Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.A)&id=$g1Id" (GiftJson 'Ann Lee-Smith' $null '12' $dm1) $adminToken
        $ugRow = Get-Scalar "SELECT DonorName + '|' + ISNULL(DonorRole, 'NULL') + '|' + CAST(Quantity AS varchar(12)) + '|' + CONVERT(varchar(10), GiftDate, 23) + '|' + CAST(UpdatedBy AS varchar(12)) + '|' + CAST(ItemId AS varchar(12)) FROM Event.InKindGift WHERE Id = $g1Id"
        $ugNf = Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.A)&id=999999999" (GiftJson 'X' $null '1' $dm1) $adminToken
        $ugOther = Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.E)&id=$g1Id" (GiftJson 'X' $null '1' $dm1) $adminToken
        $ugFut = Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.A)&id=$g1Id" (GiftJson 'X' $null '1' $d1) $adminToken
        $ugInv = Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.A)&id=$g1Id" (GiftJson '' $null '0' 'x') $adminToken
        Add-Case 'UpdateInKindGift: 200 Updated Successfully. (donor, role, quantity, date, UpdatedBy; the item does not change); an unknown id 404; the id of a gift of another event 404; a future date 422; an invalid body 400; the row is unchanged by the refusals' '200; row; 404; 404; 422; 400' "$(S $ug); $ugRow; $(S $ugNf); $(S $ugOther); $(S $ugFut); $(VS $ugInv); after=$(Get-Scalar "SELECT DonorName FROM Event.InKindGift WHERE Id = $g1Id")" ((E $ug 200 'Updated Successfully.') -and $ugRow -eq "Ann Lee-Smith|NULL|12|$dm1|$($uid.admin)|$i1Id" -and (E $ugNf 404 'No Record Found.') -and (E $ugOther 404 'No Record Found.') -and (E $ugFut 422 $gm) -and $ugInv.Status -eq 400 -and (Get-Scalar "SELECT DonorName FROM Event.InKindGift WHERE Id = $g1Id") -eq 'Ann Lee-Smith')
        $dg1 = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'To delete' $null '3' $dm1) $adminToken; $dg1Id = [int]$dg1.Data
        $dgOther = Api 'DELETE' 'InKindItem/DeleteInKindGift' "eventId=$($ev.E)&id=$dg1Id" $null $adminToken
        $dgA = Api 'DELETE' 'InKindItem/DeleteInKindGift' "eventId=$($ev.A)&id=$dg1Id" $null $adminToken
        $dgB = Api 'DELETE' 'InKindItem/DeleteInKindGift' "eventId=$($ev.A)&id=$dg1Id" $null $adminToken
        Add-Case 'DeleteInKindGift: through another event 404 and the row stays; 200 Deleted Successfully. removes it; a second delete is 404' '404; 200; 404; 0 rows' "$(S $dgOther); $(S $dgA); $(S $dgB); rows=$(Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE Id = $dg1Id")" ((E $dgOther 404 'No Record Found.') -and (E $dgA 200 'Deleted Successfully.') -and (E $dgB 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE Id = $dg1Id") -eq 0)
        $recv = Get-Scalar "SELECT CAST(SUM(CAST(Quantity AS bigint)) AS varchar(20)) FROM Event.InKindGift WHERE ItemId = $i1Id"
        $l2 = Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.A)" $null $adminToken
        $row1 = @($l2.Data.items | Where-Object { $_.id -eq $i1Id })[0]
        Add-Case 'The received quantity of the item list equals the SQL sum of its gifts after the edits and deletes (a 64-bit sum: 99999 and more gifts do not overflow), and the event total is the sum over every item' 'list = SQL' "list recv=$($row1.receivedQuantity) gifts=$($row1.giftCount); sql=$recv; totalReceived=$($l2.Data.totalReceived) sqlTotal=$(Get-Scalar "SELECT CAST(SUM(CAST(Quantity AS bigint)) AS varchar(20)) FROM Event.InKindGift WHERE EventId = $($ev.A)")" ("$($row1.receivedQuantity)" -eq $recv -and "$($l2.Data.totalReceived)" -eq (Get-Scalar "SELECT CAST(SUM(CAST(Quantity AS bigint)) AS varchar(20)) FROM Event.InKindGift WHERE EventId = $($ev.A)"))
    }
    catch { Add-Case 'In-kind gifts: create and update (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region IN-KIND GIFTS: the gift list of an item (paged, sorted, searched in SQL; item G with 25 gifts by SQL)
    try
    {
        $bulkItem = [int](Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.G)" (ItemJson 'Bulk item' '500') $adminToken).Data
        Invoke-Sql "INSERT INTO Event.InKindGift (ItemId, EventId, DonorName, DonorRole, Quantity, GiftDate, CreatedBy) SELECT $bulkItem, $($ev.G), CONCAT(N'Giver ', RIGHT(CONCAT(N'00', n), 2)), N'Role', n, DATEADD(day, -n, CAST(SYSUTCDATETIME() AS date)), $($uid.admin) FROM (SELECT TOP (25) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS n FROM sys.all_objects) x;" | Out-Null
        function GNames($r) { return @($r.Data.items | ForEach-Object { $_.donorName }) }
        $q = "eventId=$($ev.G)&itemId=$bulkItem"
        $p1 = Api 'GET' 'InKindItem/GetInKindGifts' "$q&pageNumber=1&pageSize=10" $null $adminToken
        $p3 = Api 'GET' 'InKindItem/GetInKindGifts' "$q&pageNumber=3&pageSize=10" $null $adminToken
        $p4 = Api 'GET' 'InKindItem/GetInKindGifts' "$q&pageNumber=4&pageSize=10" $null $adminToken
        Add-Case 'The gift list of an item pages in SQL: 25 gifts, page 1 holds 10 (default: the gift date, newest first, Giver 01 to Giver 10), page 3 holds 5, page 4 is empty; the header names the item, its required quantity (500), its received total (325 = 1 + 2 + ... + 25), the active flag, the event flags and today' '10 / 5 / 0 rows; count 25; header' "p1=$((GNames $p1) -join ',') count=$($p1.Data.totalCount) pages=$($p1.Data.totalPages); p3=$((GNames $p3) -join ','); p4=$(@($p4.Data.items).Count); item=$($p1.Data.itemName) req=$($p1.Data.requiredQuantity) recv=$($p1.Data.receivedQuantity) active=$($p1.Data.isActive) itemId=$($p1.Data.itemId) enabled=$($p1.Data.isModuleEnabled) completed=$($p1.Data.isCompleted) today=$($p1.Data.today)" ((GNames $p1) -join ',' -ceq 'Giver 01,Giver 02,Giver 03,Giver 04,Giver 05,Giver 06,Giver 07,Giver 08,Giver 09,Giver 10' -and (GNames $p3) -join ',' -ceq 'Giver 21,Giver 22,Giver 23,Giver 24,Giver 25' -and @($p4.Data.items).Count -eq 0 -and $p1.Data.totalCount -eq 25 -and $p4.Data.totalCount -eq 25 -and $p1.Data.totalPages -eq 3 -and $p1.Data.itemName -ceq 'Bulk item' -and $p1.Data.requiredQuantity -eq 500 -and $p1.Data.receivedQuantity -eq 325 -and $p1.Data.isActive -eq $true -and $p1.Data.itemId -eq $bulkItem -and $p1.Data.isModuleEnabled -eq $true -and $p1.Data.isCompleted -eq $false -and "$($p1.Data.today)".StartsWith($d0))
        $sorts = [ordered]@{
            'date ascending'      = @('sortBy=date&sortDescending=false', 'Giver 25')
            'date descending'     = @('sortBy=date&sortDescending=true', 'Giver 01')
            'name ascending'      = @('sortBy=name&sortDescending=false', 'Giver 01')
            'name descending'     = @('sortBy=name&sortDescending=true', 'Giver 25')
            'quantity ascending'  = @('sortBy=quantity&sortDescending=false', 'Giver 01')
            'quantity descending' = @('sortBy=quantity&sortDescending=true', 'Giver 25')
            'unknown column'      = @('sortBy=bogus', 'Giver 01')
        }
        $sres = foreach ($k in $sorts.Keys) { $r = Api 'GET' 'InKindItem/GetInKindGifts' "$q&pageSize=5&$($sorts[$k][0])" $null $adminToken; [pscustomobject]@{ k = $k; first = (GNames $r)[0]; ok = ($r.Status -eq 200 -and (GNames $r)[0] -ceq $sorts[$k][1]) } }
        $s1 = Api 'GET' 'InKindItem/GetInKindGifts' "$q&search=$(Esc 'giver 1')&pageSize=100" $null $adminToken
        $s2 = Api 'GET' 'InKindItem/GetInKindGifts' "$q&search=iver&pageSize=100" $null $adminToken
        $s3 = Api 'GET' 'InKindItem/GetInKindGifts' "$q&search=$(Esc "'; DROP TABLE Event.InKindGift;--")" $null $adminToken
        Add-Case 'Gift list sorts (date, name, quantity, ascending and descending; an unknown column falls back to the date, newest first) and a case-insensitive prefix search ("giver 1" finds Giver 10 to 19: 10 rows; "iver" finds none; an injection text finds nothing and drops nothing; the header received total stays 325)' '7 sorts; 10; 0; 0 + table' "$(($sres | ForEach-Object { "$($_.k)=$($_.first)" }) -join '; '); search $($s1.Data.totalCount)/$($s2.Data.totalCount)/$($s3.Status)-$($s3.Data.totalCount) recv=$($s1.Data.receivedQuantity); table=$(Cnt "SELECT COUNT(*) FROM sys.tables WHERE name = 'InKindGift' AND schema_id = SCHEMA_ID('Event')")" (@($sres | Where-Object { -not $_.ok }).Count -eq 0 -and $s1.Data.totalCount -eq 10 -and $s2.Data.totalCount -eq 0 -and $s3.Status -eq 200 -and $s3.Data.totalCount -eq 0 -and $s1.Data.receivedQuantity -eq 325 -and (Cnt "SELECT COUNT(*) FROM sys.tables WHERE name = 'InKindGift' AND schema_id = SCHEMA_ID('Event')") -eq 1)
        $v1 = Api 'GET' 'InKindItem/GetInKindGifts' "$q&pageSize=101" $null $adminToken
        $v2 = Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.G)&itemId=0" $null $adminToken
        $v3 = Api 'GET' 'InKindItem/GetInKindGifts' "eventId=0&itemId=$bulkItem" $null $adminToken
        $v4 = Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.A)&itemId=$bulkItem" $null $adminToken
        $v5 = Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.G)&itemId=999999999" $null $adminToken
        Add-Case 'Gift list query validation and scope: page size 101, item 0 and event 0 are 400; the item of event G read through event A is 404 No Record Found. (an item is only found in its own event); an unknown item is 404' '400 x3; 404 x2' "$($v1.Status) $($v2.Status) $($v3.Status); $(S $v4); $(S $v5)" ($v1.Status -eq 400 -and $v2.Status -eq 400 -and $v3.Status -eq 400 -and (E $v4 404 'No Record Found.') -and (E $v5 404 'No Record Found.'))
    }
    catch { Add-Case 'In-kind gifts: list (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region IN-KIND ITEMS: activate / deactivate, delete rules, the 200-item limit, concurrency
    try
    {
        $off = Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.A)&id=$i1Id&isActive=false" $null $adminToken
        $ia = Api 'GET' 'InKindItem/GetInKindItemById' "eventId=$($ev.A)&id=$i1Id" $null $adminToken
        $gOff = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Late donor' $null '1' $dm1) $adminToken
        $gh = Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.A)&itemId=$i1Id" $null $adminToken
        Add-Case 'Deactivate (the legacy "Type 1"): 200 Updated Successfully.; the item reads inactive in the form, the list and the gift header; the gifts stay; a NEW gift for it is 409 This Item Is Inactive And Takes No New Gifts. and writes nothing' '200; inactive; 409' "$(S $off); form active=$($ia.Data.item.isActive); gift header active=$($gh.Data.isActive) rows=$(@($gh.Data.items).Count); $(S $gOff); rows=$(Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE DonorName = 'Late donor'")" ((E $off 200 'Updated Successfully.') -and $ia.Data.item.isActive -eq $false -and $gh.Data.isActive -eq $false -and @($gh.Data.items).Count -gt 0 -and (E $gOff 409 'This Item Is Inactive And Takes No New Gifts.') -and (Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE DonorName = 'Late donor'") -eq 0)
        $ugOff = Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.A)&id=$g1Id" (GiftJson 'Ann Lee-Smith' $null '13' $dm1) $adminToken
        $uiOff = Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.A)&id=$i1Id" (ItemJson 'Folding Chairs XL' '61') $adminToken
        $dgOff = Api 'DELETE' 'InKindItem/DeleteInKindGift' "eventId=$($ev.A)&id=$([int]$trust.Data)" $null $adminToken
        Add-Case 'An inactive item can still be edited (200), its gifts can still be edited (200) and deleted (200): inactive only closes it to NEW gifts' '200; 200; 200' "$(S $ugOff) | $(S $uiOff) | $(S $dgOff)" ($ugOff.Status -eq 200 -and $uiOff.Status -eq 200 -and $dgOff.Status -eq 200)
        $on = Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.A)&id=$i1Id&isActive=true" $null $adminToken
        $gOn = Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.A)&itemId=$i1Id" (GiftJson 'Back again' $null '1' $dm1) $adminToken
        $onTwice = Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.A)&id=$i1Id&isActive=true" $null $adminToken
        $actNf = Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.A)&id=999999999&isActive=false" $null $adminToken
        $actOther = Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.E)&id=$i1Id&isActive=false" $null $adminToken
        Add-Case 'Activate (the legacy "Type 0"): 200 and the item takes gifts again (201); activating an active item is a harmless 200; an unknown id and an item of another event are 404; the item stays active' '200; 201; 200; 404; 404; active' "$(S $on); gift $($gOn.Status); $($onTwice.Status); $(S $actNf); $(S $actOther); active=$(Get-Scalar "SELECT CAST(IsActive AS varchar(2)) FROM Event.InKindItem WHERE Id = $i1Id")" ((E $on 200 'Updated Successfully.') -and $gOn.Status -eq 201 -and $onTwice.Status -eq 200 -and (E $actNf 404 'No Record Found.') -and (E $actOther 404 'No Record Found.') -and (Get-Scalar "SELECT CAST(IsActive AS varchar(2)) FROM Event.InKindItem WHERE Id = $i1Id") -eq '1')

        $delWith = Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.A)&id=$i1Id" $null $adminToken
        $stay = Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE Id = $i1Id"
        $nGifts = Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE ItemId = $i1Id"
        Add-Case 'Delete an item that has gifts: 409 This Item Has Donor Gifts And Cannot Be Deleted. Deactivate It Instead.; the item and its gifts stay' '409; item stays; gifts stay' "$(S $delWith); item rows=$stay gifts=$nGifts" ((E $delWith 409 'This Item Has Donor Gifts And Cannot Be Deleted. Deactivate It Instead.') -and $stay -eq 1 -and $nGifts -gt 0)
        Invoke-Sql "DELETE FROM Event.InKindGift WHERE ItemId = $i1Id;" | Out-Null
        $delOther = Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.E)&id=$i1Id" $null $adminToken
        $delOk = Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.A)&id=$i1Id" $null $adminToken
        $delAgain = Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.A)&id=$i1Id" $null $adminToken
        Add-Case 'Delete an item without gifts (the gifts removed by SQL): through another event 404 and the item stays; 200 Deleted Successfully. removes it; a second delete is 404' '404; 200; 404; 0 rows' "$(S $delOther); $(S $delOk); $(S $delAgain); rows=$(Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE Id = $i1Id")" ((E $delOther 404 'No Record Found.') -and (E $delOk 200 'Deleted Successfully.') -and (E $delAgain 404 'No Record Found.') -and (Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE Id = $i1Id") -eq 0)

        # 200-item limit on event F: 199 by SQL, the 200th by the API, the 201st refused
        Invoke-Sql "INSERT INTO Event.InKindItem (EventId, Name, RequiredQuantity, IsActive, CreatedBy) SELECT $($ev.F), CONCAT(N'F Item ', RIGHT(CONCAT(N'000', n), 3)), 1, 1, $($uid.admin) FROM (SELECT TOP (199) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS n FROM sys.all_objects) x;" | Out-Null
        $lim200 = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.F)" (ItemJson 'The 200th' '1') $adminToken
        $lim201 = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.F)" (ItemJson 'The 201st' '1') $adminToken
        $limList = Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.F)" $null $adminToken
        $limDel = Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.F)&id=$([int]$lim200.Data)" $null $adminToken
        $limAgain = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.F)" (ItemJson 'After a delete' '1') $adminToken
        $limEdit = Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.F)&id=$([int]$limAgain.Data)" (ItemJson 'Edited at the limit' '2') $adminToken
        Add-Case 'The 200-item limit (decision P8-6): with 199 items the 200th is 201, the 201st is 409 An Event Can Have At Most 200 In-Kind Items. and writes nothing; the list returns all 200 (itemCount 200, by name); after a delete one more fits (201); editing an item at the limit is allowed (200)' '201; 409; 200 items; 200; 201; 200' "$($lim200.Status); $(S $lim201); items=$(@($limList.Data.items).Count) count=$($limList.Data.itemCount); delete $($limDel.Status); $($limAgain.Status); edit $($limEdit.Status); rows=$(Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE EventId = $($ev.F)")" ($lim200.Status -eq 201 -and (E $lim201 409 'An Event Can Have At Most 200 In-Kind Items.') -and @($limList.Data.items).Count -eq 200 -and $limList.Data.itemCount -eq 200 -and $limDel.Status -eq 200 -and $limAgain.Status -eq 201 -and $limEdit.Status -eq 200 -and (Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE EventId = $($ev.F)") -eq 200)

        # concurrency: two simultaneous adds of the same item name give exactly one 201 and one 409; a delete and a gift at the same moment never both succeed
        $race1 = Invoke-Parallel @(@{ Method = 'POST'; Path = 'InKindItem/SaveInKindItem'; Query = "eventId=$($ev.H)"; Body = @{ name = 'Race item'; requiredQuantity = 1 }; Token = $adminToken }, @{ Method = 'POST'; Path = 'InKindItem/SaveInKindItem'; Query = "eventId=$($ev.H)"; Body = @{ name = 'RACE ITEM'; requiredQuantity = 1 }; Token = $adminToken })
        $rt = @($race1 | ForEach-Object { $_.Status } | Sort-Object)
        Add-Case 'Two simultaneous adds of the same item name (other letter case) give exactly one 201 and one 409, and one row (the unique index and the lock)' '201 and 409; 1 row' "$($rt -join ',') rows=$(Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE EventId = $($ev.H) AND Name = 'Race item'")" ($rt.Count -eq 2 -and $rt[0] -eq 201 -and $rt[1] -eq 409 -and (Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE EventId = $($ev.H) AND Name = 'Race item'") -eq 1)
        $okAll = $true; $seen = @()
        foreach ($round in 1..3)
        {
            $ri = [int](Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.H)" (ItemJson "Race delete $round" '1') $adminToken).Data
            $race2 = Invoke-Parallel @(@{ Method = 'DELETE'; Path = 'InKindItem/DeleteInKindItem'; Query = "eventId=$($ev.H)&id=$ri"; Body = @{}; Token = $adminToken }, @{ Method = 'POST'; Path = 'InKindItem/SaveInKindGift'; Query = "eventId=$($ev.H)&itemId=$ri"; Body = @{ donorName = 'Racer'; donorRole = $null; quantity = 1; giftDate = $dm1 }; Token = $adminToken })
            $seen += "$($race2[0].Status)/$($race2[1].Status)"
            $items = Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE Id = $ri"; $gifts = Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE ItemId = $ri"
            $consistent = (($race2[0].Status -eq 200 -and $race2[1].Status -eq 404 -and $items -eq 0 -and $gifts -eq 0) -or ($race2[0].Status -eq 409 -and $race2[1].Status -eq 201 -and $items -eq 1 -and $gifts -eq 1))
            if (-not $consistent) { $okAll = $false }
        }
        Add-Case 'A delete of an item and a gift for it at the same moment (3 rounds) never both succeed: either the delete wins (200, the gift 404, nothing left) or the gift wins (201, the delete 409, the item and its gift stay); no orphan gift' 'consistent in 3 rounds' "delete/gift statuses: $($seen -join ' ')" $okAll
    }
    catch { Add-Case 'In-kind items: activate, delete, limit, concurrency (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region COMPLETED EVENT LOCK (event C: data made while Planned, then the Completed status through the Event API)
    try
    {
        $ptC = $ptCash
        $cD = [int](Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.C)" (DonationJson 'Locked donation' $ptC '10' $dm1) $adminToken).Data
        $cI = [int](Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.C)" (ItemJson 'Locked item' '5') $adminToken).Data
        $cI2 = [int](Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.C)" (ItemJson 'Locked empty item' '5') $adminToken).Data
        $cG = [int](Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.C)&itemId=$cI" (GiftJson 'Locked donor' $null '2' $dm1) $adminToken).Data
        $comp = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $completedStatusId } $adminToken
        $snapC = Snap
        $emc = 'This Event Is Completed And Cannot Be Changed.'
        $lock = [ordered]@{
            'SaveDonation'        = (Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.C)" (DonationJson 'New in completed' $ptC '1' $dm1) $adminToken)
            'UpdateDonation'      = (Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.C)&id=$cD" (DonationJson 'Changed' $ptC '1' $dm1) $adminToken)
            'DeleteDonation'      = (Api 'DELETE' 'Donation/DeleteDonation' "eventId=$($ev.C)&id=$cD" $null $adminToken)
            'SaveInKindItem'      = (Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.C)" (ItemJson 'New item' '1') $adminToken)
            'UpdateInKindItem'    = (Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.C)&id=$cI" (ItemJson 'Changed' '1') $adminToken)
            'DeleteInKindItem'    = (Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.C)&id=$cI2" $null $adminToken)
            'SetInKindItemActive' = (Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.C)&id=$cI&isActive=false" $null $adminToken)
            'SaveInKindGift'      = (Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.C)&itemId=$cI" (GiftJson 'New donor' $null '1' $dm1) $adminToken)
            'UpdateInKindGift'    = (Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.C)&id=$cG" (GiftJson 'Changed' $null '1' $dm1) $adminToken)
            'DeleteInKindGift'    = (Api 'DELETE' 'InKindItem/DeleteInKindGift' "eventId=$($ev.C)&id=$cG" $null $adminToken)
        }
        Add-Case 'Completed event lock (status Completed through the Event API): all 10 write actions of donations, items (including activate / deactivate) and gifts are 409 This Event Is Completed And Cannot Be Changed. (-6); no row changed (snapshot of the three tables)' '409 x10; snapshot same' "status $(S $comp); $(($lock.Keys | ForEach-Object { "$_=$($lock[$_].Status)" }) -join ' '); snapshot same=$($snapC -eq (Snap))" ($comp.Status -eq 200 -and @($lock.Keys | Where-Object { -not (E $lock[$_] 409 $emc) }).Count -eq 0 -and $snapC -eq (Snap))
        $r1 = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.C)" $null $adminToken; $r2 = Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.C)&id=$cD" $null $adminToken
        $r3 = Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.C)" $null $adminToken; $r4 = Api 'GET' 'InKindItem/GetInKindItemById' "eventId=$($ev.C)&id=$cI" $null $adminToken
        $r5 = Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.C)&itemId=$cI" $null $adminToken; $r6 = Api 'GET' 'InKindItem/GetInKindGiftById' "eventId=$($ev.C)&id=$cG" $null $adminToken
        Add-Case 'On the Completed event every READ still works and says so: donation list and form (isCompleted true), item list, item form and gift list (isCompleted true), gift form: all 200' '200 x6; isCompleted true x5' "$($r1.Status)/$($r1.Data.isCompleted) $($r2.Status)/$($r2.Data.isCompleted) $($r3.Status)/$($r3.Data.isCompleted) $($r4.Status)/$($r4.Data.isCompleted) $($r5.Status)/$($r5.Data.isCompleted) $($r6.Status)" ($r1.Status -eq 200 -and $r1.Data.isCompleted -eq $true -and $r2.Status -eq 200 -and $r2.Data.isCompleted -eq $true -and $r3.Status -eq 200 -and $r3.Data.isCompleted -eq $true -and $r4.Status -eq 200 -and $r4.Data.isCompleted -eq $true -and $r5.Status -eq 200 -and $r5.Data.isCompleted -eq $true -and $r6.Status -eq 200)
        $othC = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.D)" (DonationJson 'Org B donation' $ptB '1' $dm1) $adminBToken
        $lockOther = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.C)" (DonationJson 'Intruder' $ptB '1' $dm1) $adminBToken
        Add-Case 'The Completed lock is per event: the event D of organisation B is unaffected (201); organisation B writing into the Completed event C of organisation A gets 404, not 409 (the state of A''s event is not disclosed)' '201; 404' "$(S $othC) | $(S $lockOther)" ($othC.Status -eq 201 -and (E $lockOther 404 'No Record Found.'))
        $reopen = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $plannedStatusId } $adminToken
        $again = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.C)" (DonationJson 'After reopen' $ptC '1' $dm1) $adminToken
        $againI = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.C)" (ItemJson 'After reopen' '1') $adminToken
        Add-Case 'A reopened event (status Planned again) takes donation and item writes again (201)' '200; 201; 201' "$($reopen.Status); $($again.Status); $($againI.Status)" ($reopen.Status -eq 200 -and $again.Status -eq 201 -and $againI.Status -eq 201)
        $null = Api 'PUT' 'Event/UpdateEventStatus' "id=$($ev.C)" @{ statusId = $completedStatusId } $adminToken
    }
    catch { Add-Case 'Completed lock (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region MODULE SWITCHES (event E: Donation off, then In-Kind Gifts off, through the EventSetting API) and the deleted / unknown event
    try
    {
        $eD = [int](Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.E)" (DonationJson 'Switch donation' $ptCash '10' $dm1) $adminToken).Data
        $eItems = Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.E)" $null $adminToken
        $eI = [int](@($eItems.Data.items | Where-Object { $_.name -ceq 'Folding Chairs' })[0].id)
        $eG = [int](Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.E)&itemId=$eI" (GiftJson 'Switch donor' $null '2' $dm1) $adminToken).Data
        $sw1 = Api 'PUT' 'EventSetting/UpdateEventSetting' "eventId=$($ev.E)" (Settings-Body $false $true) $adminToken
        $snap0 = Snap
        $dm = 'The Donation Module Is Switched Off For This Event.'
        $swd = [ordered]@{
            'SaveDonation'   = (Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.E)" (DonationJson 'Off' $ptCash '1' $dm1) $adminToken)
            'UpdateDonation' = (Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.E)&id=$eD" (DonationJson 'Off' $ptCash '1' $dm1) $adminToken)
            'DeleteDonation' = (Api 'DELETE' 'Donation/DeleteDonation' "eventId=$($ev.E)&id=$eD" $null $adminToken)
        }
        $swRead = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.E)" $null $adminToken
        $swForm = Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.E)&id=$eD" $null $adminToken
        $swInKindOk = Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.E)" (ItemJson 'Allowed while donation is off' '1') $adminToken
        Add-Case 'Donation switch off (Event Settings, through the API): SaveDonation, UpdateDonation and DeleteDonation are 409 The Donation Module Is Switched Off For This Event. (-9) and change nothing; the list and the form still read (200, isModuleEnabled false); the In-Kind Gifts module is independent (an item is still 201)' '409 x3; reads 200 false; in-kind 201' "$(S $sw1); $(($swd.Keys | ForEach-Object { "$_=$($swd[$_].Status)" }) -join ' '); reads $($swRead.Status)/$($swRead.Data.isModuleEnabled) $($swForm.Status)/$($swForm.Data.isModuleEnabled); in-kind $($swInKindOk.Status)" ($sw1.Status -eq 200 -and @($swd.Keys | Where-Object { -not (E $swd[$_] 409 $dm) }).Count -eq 0 -and (Cnt "SELECT COUNT(*) FROM Event.Donation WHERE Id = $eD") -eq 1 -and $swRead.Status -eq 200 -and $swRead.Data.isModuleEnabled -eq $false -and $swForm.Status -eq 200 -and $swForm.Data.isModuleEnabled -eq $false -and $swInKindOk.Status -eq 201)
        $sw2 = Api 'PUT' 'EventSetting/UpdateEventSetting' "eventId=$($ev.E)" (Settings-Body $true $false) $adminToken
        $okD = Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.E)" (DonationJson 'Donation back on' $ptCash '1' $dm1) $adminToken
        $km = 'The In-Kind Gifts Module Is Switched Off For This Event.'
        $swk = [ordered]@{
            'SaveInKindItem'      = (Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.E)" (ItemJson 'Off item' '1') $adminToken)
            'UpdateInKindItem'    = (Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.E)&id=$eI" (ItemJson 'Folding Chairs' '9') $adminToken)
            'DeleteInKindItem'    = (Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.E)&id=$([int]$swInKindOk.Data)" $null $adminToken)
            'SetInKindItemActive' = (Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.E)&id=$eI&isActive=false" $null $adminToken)
            'SaveInKindGift'      = (Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.E)&itemId=$eI" (GiftJson 'Off donor' $null '1' $dm1) $adminToken)
            'UpdateInKindGift'    = (Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.E)&id=$eG" (GiftJson 'Off donor' $null '3' $dm1) $adminToken)
            'DeleteInKindGift'    = (Api 'DELETE' 'InKindItem/DeleteInKindGift' "eventId=$($ev.E)&id=$eG" $null $adminToken)
        }
        $kRead = Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.E)" $null $adminToken
        $kGifts = Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.E)&itemId=$eI" $null $adminToken
        Add-Case 'In-Kind Gifts switch off: all 7 write actions of items and gifts are 409 The In-Kind Gifts Module Is Switched Off For This Event. and change nothing; the item list and the gift list still read (200, isModuleEnabled false); the Donation module is independent again (201)' '409 x7; reads 200 false; donation 201' "$(S $sw2); $(($swk.Keys | ForEach-Object { "$_=$($swk[$_].Status)" }) -join ' '); reads $($kRead.Status)/$($kRead.Data.isModuleEnabled) $($kGifts.Status)/$($kGifts.Data.isModuleEnabled); donation $($okD.Status)" ($sw2.Status -eq 200 -and @($swk.Keys | Where-Object { -not (E $swk[$_] 409 $km) }).Count -eq 0 -and $kRead.Status -eq 200 -and $kRead.Data.isModuleEnabled -eq $false -and $kGifts.Status -eq 200 -and $kGifts.Data.isModuleEnabled -eq $false -and $okD.Status -eq 201 -and (Cnt "SELECT COUNT(*) FROM Event.InKindGift WHERE Id = $eG") -eq 1 -and (Cnt "SELECT COUNT(*) FROM Event.InKindItem WHERE Id = $([int]$swInKindOk.Data)") -eq 1)
        $null = Api 'PUT' 'EventSetting/UpdateEventSetting' "eventId=$($ev.E)" (Settings-Body $true $true) $adminToken

        # a deleted event and an event that does not exist: every endpoint is 404, nothing is written
        $snapX = Snap
        $xs = [ordered]@{
            'GetDonations'        = (Api 'GET' 'Donation/GetDonations' "eventId=$($ev.X)" $null $adminToken)
            'GetDonationById'     = (Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.X)&id=0" $null $adminToken)
            'SaveDonation'        = (Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.X)" (DonationJson 'X' $ptCash '1' $dm1) $adminToken)
            'GetInKindItems'      = (Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.X)" $null $adminToken)
            'SaveInKindItem'      = (Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.X)" (ItemJson 'X' '1') $adminToken)
            'GetInKindGifts'      = (Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.X)&itemId=$eI" $null $adminToken)
            'SaveInKindGift'      = (Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.X)&itemId=$eI" (GiftJson 'X' $null '1' $dm1) $adminToken)
            'unknown GetDonations' = (Api 'GET' 'Donation/GetDonations' 'eventId=999999999' $null $adminToken)
            'unknown SaveInKindItem' = (Api 'POST' 'InKindItem/SaveInKindItem' 'eventId=999999999' (ItemJson 'X' '1') $adminToken)
            'unknown GetInKindItems' = (Api 'GET' 'InKindItem/GetInKindItems' 'eventId=999999999' $null $adminToken)
        }
        Add-Case 'A deleted event (X) and an unknown event are 404 No Record Found. on the list, form and write endpoints of both controllers and nothing is written' '404 x10; snapshot same' "$(($xs.Keys | ForEach-Object { "$_=$($xs[$_].Status)" }) -join ' '); snapshot same=$($snapX -eq (Snap))" (@($xs.Keys | Where-Object { -not (E $xs[$_] 404 'No Record Found.') }).Count -eq 0 -and $snapX -eq (Snap))
    }
    catch { Add-Case 'Module switches / deleted event (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region TENANCY: organisation B against organisation A's data (every endpoint of both controllers)
    try
    {
        $snapT = Snap
        $bItemId = [int](Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.D)" (ItemJson 'Org B item' '3') $adminBToken).Data
        $bGiftId = [int](Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.D)&itemId=$bItemId" (GiftJson 'Org B donor' $null '1' $dm1) $adminBToken).Data
        $snapT = Snap
        $evA = $ev.A; $itemA = [int](@((Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.G)" $null $adminToken).Data.items)[0].id)
        $donA = [int](@((Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)&pageSize=1" $null $adminToken).Data.items)[0].id)
        $giftA = [int](@((Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.G)&itemId=$bulkItem&pageSize=1" $null $adminToken).Data.items)[0].id)
        $bt = [ordered]@{
            'GetDonations'        = (Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)" $null $adminBToken)
            'GetDonationById'     = (Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.A)&id=$donA" $null $adminBToken)
            'SaveDonation'        = (Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Intruder' $ptB '1' $dm1) $adminBToken)
            'UpdateDonation'      = (Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.A)&id=$donA" (DonationJson 'Intruder' $ptB '1' $dm1) $adminBToken)
            'DeleteDonation'      = (Api 'DELETE' 'Donation/DeleteDonation' "eventId=$($ev.A)&id=$donA" $null $adminBToken)
            'GetInKindItems'      = (Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.G)" $null $adminBToken)
            'GetInKindItemById'   = (Api 'GET' 'InKindItem/GetInKindItemById' "eventId=$($ev.G)&id=$itemA" $null $adminBToken)
            'SaveInKindItem'      = (Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.G)" (ItemJson 'Intruder' '1') $adminBToken)
            'UpdateInKindItem'    = (Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.G)&id=$itemA" (ItemJson 'Intruder' '1') $adminBToken)
            'DeleteInKindItem'    = (Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.G)&id=$itemA" $null $adminBToken)
            'SetInKindItemActive' = (Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.G)&id=$itemA&isActive=false" $null $adminBToken)
            'GetInKindGifts'      = (Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.G)&itemId=$bulkItem" $null $adminBToken)
            'GetInKindGiftById'   = (Api 'GET' 'InKindItem/GetInKindGiftById' "eventId=$($ev.G)&id=$giftA" $null $adminBToken)
            'SaveInKindGift'      = (Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.G)&itemId=$bulkItem" (GiftJson 'Intruder' $null '1' $dm1) $adminBToken)
            'UpdateInKindGift'    = (Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.G)&id=$giftA" (GiftJson 'Intruder' $null '1' $dm1) $adminBToken)
            'DeleteInKindGift'    = (Api 'DELETE' 'InKindItem/DeleteInKindGift' "eventId=$($ev.G)&id=$giftA" $null $adminBToken)
        }
        Add-Case 'Tenancy: organisation B calling all 16 endpoints on the events and rows of organisation A (event, row ids of A in the query) gets 404 No Record Found. everywhere and nothing of A is read, changed or deleted (snapshot of the three tables is identical)' '404 x16; snapshot same' "$(@($bt.Keys | Where-Object { -not (E $bt[$_] 404 'No Record Found.') } | ForEach-Object { "$_=$($bt[$_].Status)" }) -join '; ')ok=$(@($bt.Keys | Where-Object { E $bt[$_] 404 'No Record Found.' }).Count)/16; snapshot same=$($snapT -eq (Snap))" (@($bt.Keys | Where-Object { -not (E $bt[$_] 404 'No Record Found.') }).Count -eq 0 -and $snapT -eq (Snap))
        $bl = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.D)" $null $adminBToken
        $bi = Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.D)" $null $adminBToken
        $bg = Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.D)&itemId=$bItemId" $null $adminBToken
        $aCross = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.D)" $null $adminToken
        Add-Case 'Organisation B sees only its own rows on its own event (its donation from the lock test, its item and gift) and organisation A cannot read the event of B (404)' 'B: 1 donation, 1 item, 1 gift; A -> B event 404' "B donations=$($bl.Data.totalCount) items=$(@($bi.Data.items).Count) gifts=$($bg.Data.totalCount); A reads B: $(S $aCross)" ($bl.Status -eq 200 -and $bl.Data.totalCount -eq 1 -and @($bi.Data.items).Count -eq 1 -and $bg.Data.totalCount -eq 1 -and (E $aCross 404 'No Record Found.'))
    }
    catch { Add-Case 'Tenancy (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region RIGHTS (Deny) with forged tokens of the fixture accounts on EVERY endpoint; Read Only is N/A by design
    try
    {
        $calls = [ordered]@{
            'Donation/GetDonations'          = { param($t) Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)" $null $t }
            'Donation/GetDonationById'       = { param($t) Api 'GET' 'Donation/GetDonationById' "eventId=$($ev.A)&id=$donA" $null $t }
            'Donation/SaveDonation'          = { param($t) Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Denied' $ptCash '1' $dm1) $t }
            'Donation/UpdateDonation'        = { param($t) Api 'PUT' 'Donation/UpdateDonation' "eventId=$($ev.A)&id=$donA" (DonationJson 'Denied' $ptCash '1' $dm1) $t }
            'Donation/DeleteDonation'        = { param($t) Api 'DELETE' 'Donation/DeleteDonation' "eventId=$($ev.A)&id=$donA" $null $t }
            'InKindItem/GetInKindItems'      = { param($t) Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.G)" $null $t }
            'InKindItem/GetInKindItemById'   = { param($t) Api 'GET' 'InKindItem/GetInKindItemById' "eventId=$($ev.G)&id=$itemA" $null $t }
            'InKindItem/SaveInKindItem'      = { param($t) Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.G)" (ItemJson 'Denied' '1') $t }
            'InKindItem/UpdateInKindItem'    = { param($t) Api 'PUT' 'InKindItem/UpdateInKindItem' "eventId=$($ev.G)&id=$itemA" (ItemJson 'Denied' '1') $t }
            'InKindItem/DeleteInKindItem'    = { param($t) Api 'DELETE' 'InKindItem/DeleteInKindItem' "eventId=$($ev.G)&id=$itemA" $null $t }
            'InKindItem/SetInKindItemActive' = { param($t) Api 'PUT' 'InKindItem/SetInKindItemActive' "eventId=$($ev.G)&id=$itemA&isActive=false" $null $t }
            'InKindItem/GetInKindGifts'      = { param($t) Api 'GET' 'InKindItem/GetInKindGifts' "eventId=$($ev.G)&itemId=$bulkItem" $null $t }
            'InKindItem/GetInKindGiftById'   = { param($t) Api 'GET' 'InKindItem/GetInKindGiftById' "eventId=$($ev.G)&id=$giftA" $null $t }
            'InKindItem/SaveInKindGift'      = { param($t) Api 'POST' 'InKindItem/SaveInKindGift' "eventId=$($ev.G)&itemId=$bulkItem" (GiftJson 'Denied' $null '1' $dm1) $t }
            'InKindItem/UpdateInKindGift'    = { param($t) Api 'PUT' 'InKindItem/UpdateInKindGift' "eventId=$($ev.G)&id=$giftA" (GiftJson 'Denied' $null '1' $dm1) $t }
            'InKindItem/DeleteInKindGift'    = { param($t) Api 'DELETE' 'InKindItem/DeleteInKindGift' "eventId=$($ev.G)&id=$giftA" $null $t }
        }
        $tokens = [ordered]@{
            'roleThree-claims-2' = (New-ForgedToken $uid.deny3 $mail.deny3 2 $orgA)
            'roleThree-claims-3' = (New-ForgedToken $uid.deny3 $mail.deny3 3 $orgA)
            'noAccess-claims-2'  = (New-ForgedToken $uid.deny1 $mail.deny1 2 $orgA)
        }
        $ctl2 = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)" $null (New-ForgedToken $uid.admin $mail.admin 2 $orgA)
        $ctl3 = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)" $null (New-ForgedToken $uid.admin $mail.admin 3 $orgA)
        Add-Case 'Control: a forged token with the real shape and key of the ACTIVE organiser is accepted on the donation list when it claims role 2 and refused when it claims role 3 (the claim grants nothing; the right is read from the account)' '200 and 403' "$($ctl2.Status) and $($ctl3.Status)" ($ctl2.Status -eq 200 -and $ctl3.Status -eq 403)
        $snapR = Snap
        $denyRes = @{}
        foreach ($tk in $tokens.Keys) { foreach ($ck in $calls.Keys) { $denyRes["$tk|$ck"] = (& ($calls[$ck]) $tokens[$tk]).Status } }
        $snapR2 = Snap
        foreach ($ctrl in 'Donation', 'InKindItem')
        {
            $keys = @($calls.Keys | Where-Object { $_ -like "$ctrl/*" })
            $badD = @(foreach ($tk in $tokens.Keys) { foreach ($ck in $keys) { if ($denyRes["$tk|$ck"] -ne 403) { "$tk|$ck=$($denyRes["$tk|$ck"])" } } })
            $featureName = @{ Donation = 'Donations (13)'; InKindItem = 'In-Kind Gifts (14)' }[$ctrl]
            Add-Case "Deny on $ctrl (real): all $($keys.Count) actions are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2) - the feature $featureName is checked on every verb, reads and writes" "all $($keys.Count * 3) calls 403" "$($keys.Count * 3 - $badD.Count)/$($keys.Count * 3) refused$(if ($badD.Count) { '; NOT refused: ' + ($badD -join ', ') })" ($badD.Count -eq 0)
        }
        $dInv = foreach ($tk in $tokens.Keys) { "$tk=$((Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" '{}' $tokens[$tk]).Status)/$((Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.G)" '{}' $tokens[$tk]).Status)" }
        Add-Case 'Deny with an INVALID (empty) body: the right is checked before the body is validated, so a Deny account gets 403 and not 400 (donation save / item save)' '403/403 x3' ($dInv -join ' ') (@($dInv | Where-Object { $_ -notlike '*=403/403' }).Count -eq 0)
        Add-Case 'The refused (Deny) calls changed nothing: the count and checksum of every row of Event.Donation, InKindItem and InKindGift of the run are identical before and after the 96 refused calls' 'identical' "before=[$snapR] after=[$snapR2]" ($snapR -eq $snapR2)
        foreach ($c in @(@('Donations', 'Donation', 'Donation/SaveDonation'), @('In-Kind Gifts', 'InKindItem', 'InKindItem/SaveInKindItem')))
        {
            Add-NA "Read Only on $($c[0]) (AccessRight 2): every GET answers 200 and POST, PUT, DELETE answer 403 (original case, controller $($c[1]))" "N/A by design: the legacy rights model of optionccom_ed has Read/Write or Deny only (there is no Event.ModuleRight table, AccessRight 2 does not exist), so a Read Only account cannot be built. Covering unit tests: Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests/Controllers/{Donation,InKindItem}/*ControllerTests.cs (Class_RequiresATokenAnd...Right, Actions_HaveTheExpectedVerbs) and Security/SecurityTests.cs (FeatureAccessFilter generic tests)."
        }
    }
    catch { Add-Case 'Rights (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region TOKENS: no token, another key, expired, alg none, a participant token on every controller
    try
    {
        $reads = [ordered]@{ 'Donation' = @('Donation/GetDonations', "eventId=$($ev.A)"); 'InKindItem' = @('InKindItem/GetInKindItems', "eventId=$($ev.G)") }
        $writes = [ordered]@{ 'Donation' = @('POST', 'Donation/SaveDonation', "eventId=$($ev.A)", (DonationJson 'Anon' $ptCash '1' $dm1)); 'InKindItem' = @('DELETE', 'InKindItem/DeleteInKindGift', "eventId=$($ev.G)&id=$giftA", $null) }
        $snapK = Snap
        $variants = [ordered]@{
            'no token'      = ''
            'other key'     = (New-ForgedToken $uid.admin $mail.admin 2 $orgA 'a-completely-different-signing-key-0123456789')
            'expired'       = (New-ForgedToken $uid.admin $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey -3600)
            'alg none'      = (New-ForgedToken $uid.admin $mail.admin 2 $orgA $settings.JWTSetting.SecurityKey 1800 'none')
            'garbage'       = 'not.a.jwt'
            'participant'   = (New-ForgedParticipantToken 1 "$tag.p1$domain")
        }
        $kres = foreach ($vk in $variants.Keys) { foreach ($ck in $reads.Keys) { $r = Api 'GET' $reads[$ck][0] $reads[$ck][1] $null $variants[$vk]; $w = Api $writes[$ck][0] $writes[$ck][1] $writes[$ck][2] $writes[$ck][3] $variants[$vk]; [pscustomobject]@{ k = "$vk/$ck"; r = $r.Status; w = $w.Status } } }
        Add-Case 'Tokens on both controllers (a read and a write each): no token, a token signed with ANOTHER key, an expired token, an unsigned (alg none) token, garbage and a PARTICIPANT token (the other scheme) are all 401 and change nothing' '401 x24; snapshot same' "$(@($kres | Where-Object { $_.r -ne 401 -or $_.w -ne 401 } | ForEach-Object { "$($_.k) r=$($_.r) w=$($_.w)" }) -join '; ')ok=$(@($kres | Where-Object { $_.r -eq 401 -and $_.w -eq 401 }).Count)/12 pairs; snapshot same=$($snapK -eq (Snap))" (@($kres | Where-Object { $_.r -ne 401 -or $_.w -ne 401 }).Count -eq 0 -and $snapK -eq (Snap))
    }
    catch { Add-Case 'Tokens (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region LICENCE of the organisation, deleted account (the one allowed UPDATE: DMSEndDate of the script's own organisation A)
    try
    {
        $snapL = Snap
        Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, -1, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
        $lic = [ordered]@{
            'Donation read'    = (Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)" $null $adminToken)
            'Donation write'   = (Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Expired' $ptCash '1' $dm1) $adminToken)
            'InKind read'      = (Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.A)" $null $adminToken)
            'InKind write'     = (Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson 'Expired' '1') $adminToken)
        }
        $licSign = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.admin; password = $passAdmin } ''
        $licB = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.D)" $null $adminBToken
        $snapL2 = Snap
        Invoke-Sql "UPDATE dbo.Organizations SET DMSEndDate = DATEADD(day, 30, CAST(GETDATE() AS date)) WHERE OrganizationId = $orgA;" | Out-Null
        $licBack = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)" $null $adminToken
        Add-Case 'Expired licence of the organisation (DMSEndDate of organisation A set to yesterday by SQL): the STAFF side is refused 403 on both controllers (reads and writes) with a token issued before; a new staff sign-in is not 200; organisation B is unaffected (200); nothing is written; after the licence is restored the same token works again (200)' '403 x4; sign-in refused; B 200; same; restored 200' "$(($lic.Keys | ForEach-Object { "$_=$($lic[$_].Status)" }) -join ' '); sign-in $($licSign.Status); B $($licB.Status); snapshot same=$($snapL -eq $snapL2); restored $($licBack.Status)" (@($lic.Keys | Where-Object { $lic[$_].Status -ne 403 }).Count -eq 0 -and $licSign.Status -ne 200 -and $licB.Status -eq 200 -and $snapL -eq $snapL2 -and $licBack.Status -eq 200)

        $gb = Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)" $null $goneToken
        Invoke-Sql "DELETE FROM dbo.UserDetails WHERE Email = '$($mail.gone)';" | Out-Null
        $snapG = Snap
        $gone = [ordered]@{
            'Donation read'  = (Api 'GET' 'Donation/GetDonations' "eventId=$($ev.A)" $null $goneToken)
            'Donation write' = (Api 'POST' 'Donation/SaveDonation' "eventId=$($ev.A)" (DonationJson 'Gone' $ptCash '1' $dm1) $goneToken)
            'InKind read'    = (Api 'GET' 'InKindItem/GetInKindItems' "eventId=$($ev.A)" $null $goneToken)
            'InKind write'   = (Api 'POST' 'InKindItem/SaveInKindItem' "eventId=$($ev.A)" (ItemJson 'Gone' '1') $goneToken)
        }
        $goneSign = Invoke-Api 'POST' 'Authentication' 'SignIn' '' @{ email = $mail.gone; password = $passAdmin } ''
        Add-Case 'A staff account deleted afterwards (fixture row DELETEd): its still-valid token is refused 403 on both controllers (reads and writes), nothing is written, no call is a 5xx, and a new sign-in fails; the same token worked before (200)' 'before 200; after 403 x4; sign-in not 200; unchanged' "before $($gb.Status); $(($gone.Keys | ForEach-Object { "$_=$($gone[$_].Status)" }) -join ' '); sign-in $($goneSign.Status); unchanged=$($snapG -eq (Snap))" ($gb.Status -eq 200 -and @($gone.Keys | Where-Object { $gone[$_].Status -ne 403 }).Count -eq 0 -and $goneSign.Status -ne 200 -and $snapG -eq (Snap))
    }
    catch { Add-Case 'Licence / deleted account (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion

    #region DONOR SEPARATION (decision P8-1): no Donor table was read or written
    try
    {
        $donorTouched = Cnt "SELECT COUNT(*) FROM sys.sql_modules m WHERE m.object_id IN (OBJECT_ID(N'Event.usp_Donation_Manage'), OBJECT_ID(N'Event.usp_InKindItem_Manage')) AND (m.definition LIKE N'%Donor.%' OR m.definition LIKE N'%dbo.Donation%' OR m.definition LIKE N'%EMS.Donation%')"
        $fkOut = Cnt "SELECT COUNT(*) FROM sys.foreign_keys fk WHERE fk.parent_object_id IN (OBJECT_ID(N'Event.Donation'), OBJECT_ID(N'Event.InKindItem'), OBJECT_ID(N'Event.InKindGift')) AND OBJECT_SCHEMA_NAME(fk.referenced_object_id) NOT IN (N'Event', N'dbo')"
        $fkDbo = @(Rows "SELECT DISTINCT OBJECT_NAME(fk.referenced_object_id) FROM sys.foreign_keys fk WHERE fk.parent_object_id IN (OBJECT_ID(N'Event.Donation'), OBJECT_ID(N'Event.InKindItem'), OBJECT_ID(N'Event.InKindGift')) AND OBJECT_SCHEMA_NAME(fk.referenced_object_id) = N'dbo'" | ForEach-Object { $_.Trim() })
        Add-Case 'Own tables, no Donor dependency (decision P8-1): the two procedures contain no reference to a Donor-schema, dbo.Donation or EMS.Donation table, and the foreign keys of the three tables point only into the Event schema and to dbo.Event' '0 references; FKs to Event and dbo.Event only' "procedure references=$donorTouched; foreign keys outside Event/dbo=$fkOut; dbo targets=$($fkDbo -join ',')" ($donorTouched -eq 0 -and $fkOut -eq 0 -and ($fkDbo -join ',') -eq 'Event')
    }
    catch { Add-Case 'Donor separation (script error)' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    #endregion
}
catch
{
    Add-Case 'The script stopped on an error' 'no error' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false
}
finally
{
    #region Cleanup: rows by this run's own organisations / events
    $left = '?'
    try
    {
        $cleanup = @"
DELETE FROM Event.InKindGift WHERE EventId IN ($evSel);
DELETE FROM Event.InKindItem WHERE EventId IN ($evSel);
DELETE FROM Event.Donation WHERE EventId IN ($evSel);
DELETE FROM Event.EventSetting WHERE EventId IN ($evSel);
DELETE FROM Event.EventDetail WHERE EventId IN ($evSel);
DELETE FROM dbo.Event WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportData WHERE OrgId IN ($orgSel);
DELETE FROM Event.SupportDataSeed WHERE OrgId IN ($orgSel);
DELETE FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain';
DELETE FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P8 $tag %';
SELECT CAST((SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'$tag.%$domain') + (SELECT COUNT(*) FROM dbo.Organizations WHERE OrganizationName LIKE 'E2E Org P8 $tag %') + (SELECT COUNT(*) FROM dbo.Event WHERE Name LIKE '$prefix %') + (SELECT COUNT(*) FROM Event.SupportData WHERE Name LIKE N'E2E % $tag') + (SELECT COUNT(*) FROM Event.Donation WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.InKindItem WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) + (SELECT COUNT(*) FROM Event.InKindGift WHERE EventId NOT IN (SELECT Id FROM dbo.Event)) AS varchar(12));
"@
        $left = Get-Scalar $cleanup
    }
    catch { $left = "cleanup failed: $($_.Exception.Message)" }
    Add-Case 'Cleanup: the test organisations, accounts, events (settings, details), donations, items, gifts and support data are removed and no row of this run (or orphan of the phase 8 tables) is left' '0 rows left' "$left rows left" ($left -eq '0')
    $env:SQLCMDPASSWORD = $null
    #endregion
}

foreach ($c in $results) { if ($c.Status -eq 'Pass') { "{0,-8} Pass  {1}" -f $c.Id, $c.Case; if ($ShowActual) { "           actual:   $($c.Actual)" } } else { "{0,-8} {1}  {2}`n           expected: {3}`n           actual:   {4}" -f $c.Id, $c.Status, $c.Case, $c.Expected, $c.Actual } }
$failed = @($results | Where-Object { $_.Status -eq 'Fail' }).Count
$na = @($results | Where-Object { $_.Status -eq 'N/A' }).Count
"Base URL: $BaseUrl    Tag: $tag    Cases: $($results.Count)    Passed: $($results.Count - $failed - $na)    Failed: $failed    N/A: $na"
if ($failed -gt 0) { exit 1 }
